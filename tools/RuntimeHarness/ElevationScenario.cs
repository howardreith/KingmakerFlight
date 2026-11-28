using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Controllers.Combat;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S01-A native scenario: load the fixture in the isolated profile, prove real input, then raise one humanoid with
    /// the product, hold, sweep altitude while querying the native melee path, land, and verify ordinary grounded movement
    /// plus every interruption release (disable, fault, foreign writer, area unload). Each check records pass/fail with
    /// independent engine observations; the run result lists every check.
    /// </summary>
    internal sealed class ElevationScenario
    {
        private const float HoldAltitude = 3f;
        private static readonly float[] Sweep = { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f };

        private readonly HarnessRequest request;
        private readonly Evidence evidence;
        private readonly JObject result;
        private readonly JArray checks = new JArray();
        private readonly HarmonyInstance harmony;
        private ProductAccess product;
        private bool recording;
        private string recordingSegment;

        public ElevationScenario(HarnessRequest request, Evidence evidence, JObject result, HarmonyInstance harmony)
        {
            this.request = request;
            this.evidence = evidence;
            this.result = result;
            this.harmony = harmony;
            result["checks"] = checks;
        }

        public bool Finished { get; private set; }

        /// <summary>Called every rendered frame by the host while recording.</summary>
        public void OnFrame()
        {
            if (recording && request.RecordEveryFrames > 0 && Time.frameCount % request.RecordEveryFrames == 0) evidence.Frame(recordingSegment);
        }

        public IEnumerator Run()
        {
            yield return WaitFor("main menu", 240, () => UnityEngine.Object.FindObjectOfType<MainMenu>() != null && Game.Instance?.SaveManager != null);
            product = ProductAccess.Find();
            result["product"] = new JObject { ["version"] = product.Version, ["assembly"] = product.Assembly.Location, ["active"] = product.Active };
            Check("product loaded and enabled", product.Active, null);

            string savePath = Path.Combine(Game.Instance.SaveManager.SavePath, request.Save);
            Check("fixture is inside the isolated profile", File.Exists(savePath) && savePath.StartsWith(request.ProfileDir, StringComparison.OrdinalIgnoreCase), new JObject { ["path"] = savePath });
            SaveInfo save = Game.Instance.SaveManager.LoadZipSave(savePath);
            evidence.Event("load", new JObject { ["save"] = save?.Name });
            UnityEngine.Object.FindObjectOfType<MainMenu>().LoadGame(save); // EnterGame loads BaseMechanics first
            yield return WaitForLoaded();

            // The native melee query needs a melee threat hand on each side: fly the first melee-armed humanoid (the main
            // character when armed for melee) and use another melee-armed party member as the reference unit.
            List<UnitEntityData> armed = Game.Instance.Player.Party.Where(u => u.View != null && u.GetThreatHand() != null).ToList();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData flyer = armed.Contains(main) ? main : armed.FirstOrDefault() ?? main;
            UnitEntityData ally = armed.Where(u => u != flyer).OrderBy(u => u.DistanceTo(flyer)).FirstOrDefault()
                ?? Game.Instance.Player.Party.Where(u => u != flyer && u.View != null).OrderBy(u => u.DistanceTo(flyer)).First();
            evidence.Event("pair", new JObject { ["melee-armed"] = new JArray(armed.Select(u => u.CharacterName)), ["flyer"] = flyer.CharacterName, ["ally"] = ally.CharacterName });
            result["environment"] = Environment(flyer, ally);
            Focus(flyer);
            yield return Seconds(2);

            yield return RealInput();
            yield return GroundedMove(flyer, "before-flight", 2.5f);

            // Reference unit beside the flyer for the reach queries (a test-only teleport inside the disposable scene).
            Vector3 beside = ObstacleAnalyzer.GetNearestNode(flyer.Position + flyer.View.transform.right * 1.3f).clampedPosition;
            ally.Translocate(beside, null);
            ally.Commands.InterruptAll();
            Focus(flyer);
            yield return Seconds(2);

            JObject before = Observe("grounded-baseline", flyer, ally);
            evidence.Shot("01-before");
            yield return Seconds(1);
            Check("baseline: flyer is grounded (carrier 0, entity on its surface)", Near((float)before["flyer"]["flyHeight"], 0f) && Near(Val(before["flyer"]["entityAboveSurface"]), 0f, 0.1f), before["flyer"]);
            Check("baseline: ally is within native melee reach of the flyer", (bool?)before["reach"]["attackerToTarget"]["isReach"] == true, before["reach"]);

            // Takeoff and hold.
            StartRecording("takeoff");
            string refusal = product.TryTakeOff(flyer, HoldAltitude);
            Check("takeoff accepted", refusal == null, new JObject { ["refusal"] = refusal });
            yield return Seconds(3f);
            StopRecording();
            JObject raised = Observe("raised", flyer, ally);
            evidence.Shot("02-elevated");
            Check("raised: carrier, entity and view all at the requested altitude", Near((float)raised["flyer"]["flyHeight"], HoldAltitude)
                && Near(Val(raised["flyer"]["entityAboveSurface"]), HoldAltitude, 0.05f) && (float)raised["flyer"]["entityViewDelta"] < 0.01f, raised["flyer"]);
            Check("raised: rendered model lifted with the entity (not a view-only offset)", Val(raised["flyer"]["modelLowestAboveSurface"]) > HoldAltitude - 0.5f, raised["flyer"]);
            Check("raised: grounded ally unaffected", Near((float)raised["ally"]["flyHeight"], 0f) && Near(Val(raised["ally"]["entityAboveSurface"]), 0f, 0.1f), raised["ally"]);

            yield return Hold(flyer, HoldAltitude, 6f);

            // Altitude sweep: the native melee query consumes the entity's vertical position.
            var sweep = new JArray();
            foreach (float altitude in Sweep)
            {
                string r = product.TrySetAltitude(flyer, altitude);
                yield return Seconds(0.75f);
                JObject o = Observe("sweep-" + altitude.ToString("0.0"), flyer, ally);
                o["refusal"] = r;
                sweep.Add(o);
                if (Math.Abs(altitude - 6f) < 0.01f) evidence.Shot("03-elevated-6m");
            }

            evidence.WriteJson("reach-sweep.json", sweep);
            JToken ground = before["reach"]["attackerToTarget"]["isReach"];
            JToken highest = sweep.Last["reach"]["attackerToTarget"]["isReach"];
            Check("attack query: native IsReach changes with mechanical altitude (true grounded, false at 8 m)", (bool?)ground == true && (bool?)highest == false,
                new JObject { ["grounded"] = ground, ["at8m"] = highest });
            var bothArmed = sweep.Where(x => x["reach"]["targetToAttacker"]["isReach"] != null && x["reach"]["attackerToTarget"]["isReach"] != null).ToList();
            Check("attack query: reciprocal native query agrees at every sampled altitude", bothArmed.Count == sweep.Count
                && bothArmed.All(x => (bool)x["reach"]["attackerToTarget"]["isReach"] == (bool)x["reach"]["targetToAttacker"]["isReach"]),
                new JArray(sweep.Select(x => new JObject { ["label"] = x["label"], ["vertical"] = x["reach"]["vertical"], ["mechanicsDistance"] = x["reach"]["mechanicsDistance"],
                    ["flyerToAlly"] = x["reach"]["attackerToTarget"]["isReach"], ["allyToFlyer"] = x["reach"]["targetToAttacker"]["isReach"] })));

            // Land and restore.
            product.TrySetAltitude(flyer, HoldAltitude);
            yield return Seconds(0.75f);
            StartRecording("landing");
            bool landed = product.Land(flyer);
            yield return Seconds(3f);
            StopRecording();
            JObject restored = Observe("landed", flyer, ally);
            evidence.Shot("04-restored");
            Check("landed: carrier 0, entity back on its surface, product owns nothing", landed && Near((float)restored["flyer"]["flyHeight"], 0f)
                && Near(Val(restored["flyer"]["entityAboveSurface"]), 0f, 0.1f) && restored["flyer"]["productOwnedAltitude"].Type == JTokenType.Null, restored["flyer"]);
            Check("landed: native melee reach restored", (bool?)restored["reach"]["attackerToTarget"]["isReach"] == true, restored["reach"]);
            yield return GroundedMove(flyer, "after-landing", 2.5f);

            yield return Interruptions(flyer, ally, save);

            result["productEvents"] = new JArray(product.RecentEvents());
            Finished = true;
        }

        private IEnumerator Hold(UnitEntityData flyer, float altitude, float seconds)
        {
            var samples = new JArray();
            float start = Time.realtimeSinceStartup;
            float minY = float.MaxValue, maxY = float.MinValue, maxDelta = 0f, maxCarrierError = 0f;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                float y = flyer.Position.y;
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
                maxDelta = Mathf.Max(maxDelta, (flyer.Position - flyer.View.transform.position).magnitude);
                maxCarrierError = Mathf.Max(maxCarrierError, Mathf.Abs(flyer.FlyHeight - altitude));
                if (Time.frameCount % 10 == 0) samples.Add(new JObject { ["f"] = Time.frameCount, ["entityY"] = y, ["viewY"] = flyer.View.transform.position.y, ["flyHeight"] = flyer.FlyHeight });
                yield return null;
            }

            var summary = new JObject { ["seconds"] = seconds, ["entityYRange"] = maxY - minY, ["maxEntityViewDelta"] = maxDelta, ["maxCarrierError"] = maxCarrierError, ["samples"] = samples };
            evidence.WriteJson("hold.json", summary);
            summary.Remove("samples");
            Check("hold: stable raised idle for " + seconds + " s (no drift, snap or competing writer)", maxY - minY < 0.01f && maxDelta < 0.01f && maxCarrierError < 0.001f
                && Near(product.OwnedAltitude(flyer) ?? -1f, altitude), summary);
        }

        private IEnumerator GroundedMove(UnitEntityData unit, string label, float distance)
        {
            Vector3 start = unit.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + unit.View.transform.forward * distance).clampedPosition;
            unit.Commands.Run(new UnitMoveTo(target, 0.3f));
            float began = Time.realtimeSinceStartup;
            float maxAbove = 0f;
            int samples = 0;
            bool moved = false;
            while (Time.realtimeSinceStartup - began < 12f)
            {
                float? g = NativeProbe.GroundBelow(unit.Position);
                if (g.HasValue)
                {
                    maxAbove = Mathf.Max(maxAbove, Mathf.Abs(unit.Position.y - g.Value));
                    samples++;
                }

                moved |= unit.View.MovementAgent.IsReallyMoving;
                if (moved && !unit.View.MovementAgent.IsReallyMoving) break;
                yield return null;
            }

            float travelled = (unit.Position - start).To2D().magnitude;
            float remaining = (unit.Position - target).To2D().magnitude;
            var data = new JObject { ["label"] = label, ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(target), ["end"] = NativeProbe.V(unit.Position),
                ["travelled"] = travelled, ["remaining"] = remaining, ["maxDistanceFromSurfaceWhileMoving"] = maxAbove, ["samples"] = samples, ["flyHeight"] = unit.FlyHeight };
            evidence.Event("grounded-move", data);
            Check("grounded move (" + label + "): native move order completes on the ground", moved && remaining < 0.6f && travelled > 1f && maxAbove < 0.15f && Near(unit.FlyHeight, 0f), data);
            yield return Seconds(0.5f);
        }

        private IEnumerator Interruptions(UnitEntityData flyer, UnitEntityData ally, SaveInfo save)
        {
            // 1. Disabled through the loader while airborne.
            product.TryTakeOff(flyer, 4f);
            yield return Seconds(1f);
            product.SetEnabled(false);
            yield return Seconds(1f);
            JObject disabled = NativeProbe.Unit(flyer, null);
            Check("interruption: disabling the mod while airborne lands the unit", !product.Active && Near(flyer.FlyHeight, 0f) && Near(Val(disabled["entityAboveSurface"]), 0f, 0.1f), disabled);
            product.SetEnabled(true);
            yield return Seconds(0.5f);
            Check("interruption: re-enabled cleanly", product.Active && product.OwnedAltitude(flyer) == null, null);

            // 2. A fault inside a product write: one placement throws after the carrier is written.
            product.TryTakeOff(flyer, 4f);
            yield return Seconds(1f);
            MethodInfo place = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
            HarmonyMethod fault = new HarmonyMethod(typeof(FaultInjection).GetMethod(nameof(FaultInjection.Prefix), BindingFlags.Static | BindingFlags.NonPublic));
            harmony.Patch(place, fault, null);
            FaultInjection.ArmFor(flyer.View);
            string faultMessage = null;
            try { product.TrySetAltitude(flyer, 5f); }
            catch (Exception exception) { faultMessage = exception.Message; }
            harmony.Unpatch(place, HarmonyPatchType.Prefix, harmony.Id);
            yield return Seconds(1f);
            JObject faulted = NativeProbe.Unit(flyer, product);
            Check("interruption: a fault during a product write releases the unit to the ground", faultMessage != null && Near(flyer.FlyHeight, 0f)
                && Near(Val(faulted["entityAboveSurface"]), 0f, 0.1f) && product.OwnedAltitude(flyer) == null, new JObject { ["fault"] = faultMessage, ["after"] = faulted });

            // 3. Another native writer takes the carrier (as a jump ability or pit would).
            product.TryTakeOff(flyer, 3f);
            yield return Seconds(1f);
            flyer.FlyHeight = 1.25f;
            yield return Seconds(0.5f);
            bool yielded = product.OwnedAltitude(flyer) == null && Near(flyer.FlyHeight, 1.25f);
            Check("interruption: a foreign height writer is never overridden; ownership is relinquished", yielded, NativeProbe.Unit(flyer, product));
            flyer.FlyHeight = 0f; // the foreign writer finishing
            flyer.View.ForcePlaceAboveGround();
            yield return Seconds(0.5f);

            // 4. Area unload while airborne (reloading the fixture unloads the area).
            product.TryTakeOff(flyer, 3f);
            yield return Seconds(1f);
            Game.Instance.LoadGame(save);
            yield return WaitForLoaded();
            UnitEntityData reloaded = Game.Instance.Player.Party.First(u => u.UniqueId == flyer.UniqueId);
            bool released = product.RecentEvents().Any(e => e.Contains("AreaUnloading"));
            Check("interruption: area unload while airborne releases ownership; reloaded unit grounded", released && Near(reloaded.FlyHeight, 0f) && product.OwnedAltitude(reloaded) == null,
                NativeProbe.Unit(reloaded, product));

            // Repeated cycles leave nothing owned.
            for (int i = 0; i < 5; i++)
            {
                product.TryTakeOff(reloaded, 1f + i);
                yield return Seconds(0.3f);
                product.Land(reloaded);
                yield return Seconds(0.3f);
            }

            JObject final = NativeProbe.Unit(reloaded, product);
            Check("repeat: five takeoff/land cycles end grounded with nothing owned", Near(reloaded.FlyHeight, 0f) && Near(Val(final["entityAboveSurface"]), 0f, 0.1f) && product.OwnedAltitude(reloaded) == null, final);
            Focus(reloaded);
            yield return Seconds(1f);
            evidence.Shot("05-final");
            yield return Seconds(1f);
        }

        private IEnumerator RealInput()
        {
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            if (!foreground)
            {
                // Windows gives the foreground only to the process that last received input; input is never sent to
                // another application to force it. Recorded as not run (an environment condition), never as a pass.
                result["realInput"] = new JObject { ["status"] = "not_run", ["reason"] = "Windows did not give the game window the foreground; no key was sent" };
                evidence.Event("real-input", (JObject)result["realInput"]);
                yield break;
            }

            bool before = Game.Instance.IsPaused;
            bool sentDown = NativeKeyboard.Send(NativeKeyboard.Space, true);
            yield return Seconds(0.1f);
            bool sentUp = NativeKeyboard.Send(NativeKeyboard.Space, false);
            yield return Seconds(0.75f);
            bool afterFirst = Game.Instance.IsPaused;
            NativeKeyboard.Send(NativeKeyboard.Space, true);
            yield return Seconds(0.1f);
            NativeKeyboard.Send(NativeKeyboard.Space, false);
            yield return Seconds(0.75f);
            bool afterSecond = Game.Instance.IsPaused;
            var data = new JObject { ["foreground"] = foreground, ["sent"] = sentDown && sentUp, ["pausedBefore"] = before, ["afterFirstSpace"] = afterFirst, ["afterSecondSpace"] = afterSecond };
            bool passed = sentDown && sentUp && afterFirst != before && afterSecond == before;
            result["realInput"] = new JObject { ["status"] = passed ? "pass" : "fail", ["data"] = data };
            Check("real input: OS Space key events reach the game's native pause binding", passed, data);
            if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
            yield return Seconds(0.5f);
        }

        private JObject Observe(string label, UnitEntityData flyer, UnitEntityData ally)
        {
            var o = new JObject { ["label"] = label, ["flyer"] = NativeProbe.Unit(flyer, product), ["ally"] = NativeProbe.Unit(ally, product), ["reach"] = NativeProbe.Reach(flyer, ally) };
            evidence.Event("observe", o);
            return o;
        }

        private JObject Environment(UnitEntityData flyer, UnitEntityData ally)
        {
            return new JObject
            {
                ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["areaGuid"] = Game.Instance.CurrentlyLoadedArea?.AssetGuid,
                ["mode"] = Game.Instance.CurrentMode.ToString(),
                ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["inTurnBasedCombat"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(),
                ["flyer"] = flyer.CharacterName,
                ["flyerBlueprint"] = flyer.Blueprint.name,
                ["flyerRace"] = flyer.Descriptor.Progression.Race?.name,
                ["flyerCorpulence"] = flyer.View.Corpulence,
                ["ally"] = ally.CharacterName,
                ["party"] = new JArray(Game.Instance.Player.Party.Select(u => u.CharacterName)),
                ["screen"] = Screen.width + "x" + Screen.height,
            };
        }

        private IEnumerator WaitForLoaded()
        {
            yield return Seconds(1f);
            yield return WaitFor("area loaded", 300, () => Game.Instance.Player?.MainCharacter.Value?.View != null && LoadingProcess.Instance != null
                && !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive && Game.Instance.CurrentMode == GameModeType.Default);
            yield return Seconds(3f);
            evidence.Event("loaded", new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea?.name });
        }

        private static IEnumerator WaitFor(string what, double seconds, Func<bool> condition)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > seconds) throw new TimeoutException("Timed out waiting for " + what);
                yield return null;
            }
        }

        private static IEnumerator Seconds(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private void StartRecording(string segment)
        {
            recordingSegment = segment;
            recording = true;
        }

        private void StopRecording() => recording = false;

        private static void Focus(UnitEntityData unit) => Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);

        private void Check(string name, bool passed, JToken data)
        {
            var check = new JObject { ["name"] = name, ["passed"] = passed, ["data"] = data };
            checks.Add(check);
            evidence.Event("check", check);
        }

        private static bool Near(float a, float b, float tolerance = 0.002f) => Math.Abs(a - b) <= tolerance;

        private static float Val(JToken token) => token == null || token.Type == JTokenType.Null ? float.NaN : (float)token;

        /// <summary>One-shot exception from the engine placement call the product makes, for its fault-release path.</summary>
        internal static class FaultInjection
        {
            private static UnitEntityView target;

            public static void ArmFor(UnitEntityView view) => target = view;

            internal static void Prefix(UnitEntityView __instance)
            {
                if (target == null || !ReferenceEquals(__instance, target)) return;
                target = null;
                throw new InvalidOperationException("harness controlled placement fault");
            }
        }
    }
}
