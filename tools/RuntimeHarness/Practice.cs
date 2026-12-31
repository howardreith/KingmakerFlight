using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Manual acceptance aid in the disposable fixture only. A successful
        // receipt certifies setup and teardown, never keyboard or pad input.
        private sealed class PracticeClock : MonoBehaviour
        {
            public string Place;
            public int Draws;
            public int Pairs;

            // Disposable practice only. Place each caption just above its
            // ground point and leave the actual click target unobstructed.
            private static bool Caption(Camera camera, Vector3 floor, string label)
            {
                Vector3 q = camera.WorldToScreenPoint(floor);
                float y = Screen.height - q.y;
                if (q.z <= 0f || q.x < 41f || q.x > Screen.width - 41f || y < 92f || y > Screen.height - 12f)
                    return false;
                Box(new Rect(q.x - 40f, y - 36f, 80f, 25f), label);
                return true;
            }
            // Resolve the existing game UI method once. The harness never
            // ships the GUI module or needs a separate UI reference.
            private static readonly Action<Rect, string> Box = (Action<Rect, string>)Delegate.CreateDelegate(
                typeof(Action<Rect, string>), Type.GetType("UnityEngine.GUI, UnityEngine.IMGUIModule", true)
                    .GetMethod("Box", new[] { typeof(Rect), typeof(string) }));
            public float Until;
            private void OnGUI()
            {
                if (Place == null) return;
                int seconds = Mathf.Max(0, Mathf.CeilToInt(Until - Time.realtimeSinceStartup));
                string text = seconds <= 30 ? "Land now and close menus" : "Land before the timer expires. Do not save.";
                Box(new Rect(Screen.width / 2f - 220f, 6f, 440f, 46f),
                    "Flight lab   /   " + Place + "   /   " + seconds + " s\n" + text);
                if (Place.StartsWith("Aisle", StringComparison.Ordinal))
                {
                    var camera = Game.GetCamera();
                    if (camera != null)
                    {
                        bool home = Caption(camera, AisleHome, "South");
                        bool far = Caption(camera, AisleGoal, "North");
                        if (home && far) Pairs++;
                    }
                }
                Draws++;
            }
        }

        private IEnumerator Practice(UnitEntityData a, UnitEntityData b)
        {
            bool prior = product.DestinationControls;
            var clock = UnityEngine.Object.FindObjectOfType<HarnessHost>().gameObject.AddComponent<PracticeClock>();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("end owner session", () =>
            {
                UnityEngine.Object.Destroy(clock);
                LandIfHeld(a, b);
                product.SetDestinationControls(prior);
            }));
            foreach (bool aisle in new[] { false, true })
            {
                var destination = CeilingPoints.All.Single(p => p.Id == (aisle ? "TR2" : "PA1"));
                var setup = new JObject();
                yield return VisitPoint(destination, setup);
                if (!(bool)setup["loaded"] || a.View == null || product.OwnedCount != 0 || product.PilotEnabled)
                {
                    Check("practice: load", false, setup);
                    yield break;
                }

                foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
                {
                    clearedBystanders.Add(u);
                    u.IsInGame = false;
                }
                product.SetDestinationControls(aisle);
                yield return WithSourceWatch(HandsOn(a, aisle, clock), a, b);
                if (clock.Place != null || product.OwnedCount != 0 || !LandedState(a)) yield break;
            }
        }

        // Waits until the condition holds or the real-time limit passes (the caller judges the outcome).
        private static IEnumerator Until(float seconds, Func<bool> condition)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !condition()) yield return null;
        }

        private IEnumerator HandsOn(UnitEntityData a, bool aisle, PracticeClock clock)
        {
            string name = aisle ? "Aisle" : "Gallery";
            Vector3 start = aisle ? AisleHome : HallBegin;
            yield return WorldStart(a, start, "practice-" + name);
            // Establish an actual source-bound launch before offering control. FINAL k3 (20261231T011853Z, both stacks): the
            // landing is no longer immediate as it was when this passed in S12, so each step is awaited (at most 3 s) instead of
            // a fixed 10 and 8 frames; the ready conditions are unchanged.
            // FINAL r2 (20261231T061432Z, Aisle on Flight alone): the landing did not start within 3 s; each part of the setup
            // is now recorded (the conditions are unchanged).
            var up = Outcome(a, "ascend");
            yield return Frames(2);
            float upAt = Time.realtimeSinceStartup;
            // FINAL r2b (20261231T093119Z, 093537Z): at 0.4996 m the takeoff's own leg was still finishing (one leg, its descent
            // pending) and the landing was refused "wait for a safe height"; the takeoff is now awaited until it has settled.
            yield return Until(3f, () => ReachedStep(a, 0.5f) && product.AimLegCount == 0 && !product.AimDescentPending && !product.AimCommitPending);
            float upSeconds = Time.realtimeSinceStartup - upAt;
            bool bound = up.Accepted && ReachedStep(a, 0.5f);
            var state = new JObject
            {
                ["altitudeBeforeLand"] = product.OwnedAltitude(a), ["legsBeforeLand"] = product.AimLegCount,
                ["commitPendingBeforeLand"] = product.AimCommitPending, ["descentPendingBeforeLand"] = product.AimDescentPending,
            };
            var land = Outcome(a, "land");
            yield return Frames(2);
            float landAt = Time.realtimeSinceStartup;
            yield return Until(3f, () => LandedState(a));
            float landSeconds = Time.realtimeSinceStartup - landAt;
            bool ready = bound && land.Accepted && LandedState(a) && product.DestinationControls == aisle
                && !product.PilotEnabled && (a.Position - start).magnitude <= 0.05f;
            Check("practice: " + name + " ready", ready, new JObject
            {
                ["point"] = NativeProbe.V(a.Position), ["destinations"] = product.DestinationControls,
                ["pilot"] = product.PilotEnabled, ["hardwareAssessed"] = false,
                ["up"] = up?.Text, ["upAccepted"] = up?.Accepted, ["upSeconds"] = Math.Round(upSeconds, 2), ["bound"] = bound,
                ["land"] = land?.Text, ["landAccepted"] = land?.Accepted, ["landRefusal"] = land?.Refusal,
                ["landSeconds"] = Math.Round(landSeconds, 2), ["landed"] = LandedState(a), ["altitudeAfterLand"] = product.OwnedAltitude(a),
                ["fromStart"] = Math.Round((a.Position - start).magnitude, 3), ["state"] = state,
            });
            if (!ready) { clock.Place = "Setup incomplete"; yield break; }

            var area = Game.Instance.CurrentlyLoadedArea;
            clock.Until = Time.realtimeSinceStartup + (aisle ? 240f : 180f);
            clock.Draws = 0;
            clock.Place = name + (aisle ? "   /   Destinations on" : "   /   Default controls");
            yield return Frames(5);
            evidence.Shot("practice-" + name);
            while (Time.realtimeSinceStartup < clock.Until && Game.Instance.CurrentlyLoadedArea == area)
                yield return null;
            float grace = Time.realtimeSinceStartup + 45f;
            bool Safe() => Game.Instance.CurrentlyLoadedArea == area && a.View != null
                && Game.Instance.CurrentMode.ToString() == "Default" && !Game.Instance.Player.IsInCombat
                && !a.View.MovementAgent.IsReallyMoving && !product.AimCapturing && !product.GamepadModeOpen
                && product.OwnedCount == 0 && product.PendingReleaseCount == 0 && LandedState(a);
            while (Time.realtimeSinceStartup < grace && Game.Instance.CurrentlyLoadedArea == area && !Safe()) yield return null;
            bool safe = Safe() && clock.Draws > 0 && (!aisle || clock.Pairs > 0);
            Check("practice: " + name + " clear", safe,
                new JObject { ["draws"] = clock.Draws, ["bothLabels"] = clock.Pairs, ["released"] = product.OwnedCount == 0, ["hardwareAssessed"] = false });
            if (safe) clock.Place = null;
        }
    }
}
