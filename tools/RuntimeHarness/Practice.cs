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
            foreach (bool fort in new[] { false, true })
            {
                var destination = CeilingPoints.All.Single(p => p.Id == (fort ? "SL5" : "PA1"));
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
                product.SetDestinationControls(fort);
                yield return WithSourceWatch(HandsOn(a, fort, clock), a, b);
                if (clock.Place != null || product.OwnedCount != 0 || !LandedState(a)) yield break;
            }
        }

        private IEnumerator HandsOn(UnitEntityData a, bool fort, PracticeClock clock)
        {
            string name = fort ? "Watchtower" : "Gallery";
            Vector3 start = fort ? new Vector3(15f, 0.07034f, 0.5f) : HallBegin;
            yield return WorldStart(a, start, "practice-" + name);
            // Establish an actual source-bound launch before offering control.
            var up = Outcome(a, "ascend");
            yield return Frames(10);
            bool bound = up.Accepted && ReachedStep(a, 0.5f);
            var land = Outcome(a, "land");
            yield return Frames(8);
            bool ready = bound && land.Accepted && LandedState(a) && product.DestinationControls == fort
                && !product.PilotEnabled && (a.Position - start).magnitude <= 0.05f;
            Check("practice: " + name + " ready", ready, new JObject
            {
                ["point"] = NativeProbe.V(a.Position), ["destinations"] = product.DestinationControls,
                ["pilot"] = product.PilotEnabled, ["hardwareAssessed"] = false
            });
            if (!ready) { clock.Place = "Setup incomplete"; yield break; }

            var area = Game.Instance.CurrentlyLoadedArea;
            clock.Until = Time.realtimeSinceStartup + (fort ? 240f : 180f);
            clock.Draws = 0;
            clock.Place = name + (fort ? "   /   Destinations on" : "   /   Default controls");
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
            bool safe = Safe() && clock.Draws > 0;
            Check("practice: " + name + " clear", safe,
                new JObject { ["draws"] = clock.Draws, ["released"] = product.OwnedCount == 0, ["hardwareAssessed"] = false });
            if (safe) clock.Place = null;
        }
    }
}
