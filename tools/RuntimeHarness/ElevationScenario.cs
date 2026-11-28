using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S01-A native scenario: load the fixture in the isolated profile, record real input, then raise one humanoid with
    /// the product, hold, sweep altitude while querying the native melee path, land, and verify ordinary grounded movement
    /// plus every interruption release (disable, fault, foreign writer, area unload, repeated cycles). Each check passes
    /// only on measured preconditions and outcomes (ScenarioChecks). Stage observations and the writer trace are recorded
    /// for review. The "s01a-teardown" variant aborts right after a confirmed takeoff to prove the harness teardown.
    /// </summary>
    internal sealed class ElevationScenario
    {
        private const float HoldAltitude = 3f;
        private static readonly float[] Sweep = { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f };

        private readonly HarnessRequest request;
        private readonly Evidence evidence;
        private readonly JObject result;
        private readonly JArray checks = new JArray();
        private readonly JArray stages = new JArray();
        private readonly HarmonyInstance harmony;
        private ProductAccess product;
        private UnitEntityData flyer;
        private bool recording;
        private string recordingSegment;

        public ElevationScenario(HarnessRequest request, Evidence evidence, JObject result)
        {
            this.request = request;
            this.evidence = evidence;
            this.result = result;
            // Scenario-only patches (writer trace, fault injection) live in their own instance, so teardown can remove
            // them without touching the profile-isolation patches that stay for the whole process.
            harmony = HarmonyInstance.Create("howardreith.kingmaker.flight.runtimeharness.scenario");
            result["checks"] = checks;
            result["stages"] = stages;
        }

        /// <summary>Called every rendered frame by the host while recording.</summary>
        public void OnFrame()
        {
            if (recording && request.RecordEveryFrames > 0 && Time.frameCount % request.RecordEveryFrames == 0) evidence.Frame(recordingSegment);
        }

        public IEnumerator Run()
        {
            yield return WaitFor("main menu", 240, () => UnityEngine.Object.FindObjectOfType<MainMenu>() != null && Game.Instance?.SaveManager != null);
            product = ProductAccess.Find();
            WriterTrace.Install(harmony);
            result["product"] = new JObject { ["version"] = product.Version, ["assemblySha256"] = Evidence.Sha256(product.Assembly.Location), ["active"] = product.Active };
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
            flyer = armed.Contains(main) ? main : armed.FirstOrDefault() ?? main;
            UnitEntityData ally = armed.Where(u => u != flyer).OrderBy(u => u.DistanceTo(flyer)).FirstOrDefault()
                ?? Game.Instance.Player.Party.Where(u => u != flyer && u.View != null).OrderBy(u => u.DistanceTo(flyer)).First();
            evidence.Event("pair", new JObject { ["melee-armed"] = new JArray(armed.Select(u => u.CharacterName)), ["flyer"] = flyer.CharacterName, ["ally"] = ally.CharacterName });
            result["environment"] = Environment(flyer, ally);
            WriterTrace.Trace(flyer.View);
            Focus(flyer);
            yield return Seconds(2);

            if (request.Scenario == "s01a-teardown")
            {
                yield return AbortAfterTakeoff(flyer);
                yield break;
            }

            yield return RealInput();
            WriterTrace.Stage("grounded-move-before");
            yield return GroundedMove(flyer, "before-flight", 2.5f);

            // Reference unit beside the flyer for the reach queries (a test-only teleport inside the disposable scene).
            Vector3 beside = ObstacleAnalyzer.GetNearestNode(flyer.Position + flyer.View.transform.right * 1.3f).clampedPosition;
            ally.Translocate(beside, null);
            ally.Commands.InterruptAll();
            Focus(flyer);
            yield return Seconds(2);

            WriterTrace.Stage("before");
            JObject before = Observe("before", flyer, ally);
            yield return Shot("01-before");
            Check("baseline: flyer is grounded (carrier 0, entity on its surface)", ScenarioChecks.Grounded(F(before["flyer"]["flyHeight"]), F(before["flyer"]["entityAboveSurface"])), before["flyer"]);
            Check("baseline: ally is within native melee reach of the flyer", B(before["reach"]["attackerToTarget"]["isReach"]) == true, before["reach"]);

            // Takeoff and hold.
            WriterTrace.Stage("takeoff");
            StartRecording("takeoff");
            string refusal = product.TryTakeOff(flyer, HoldAltitude);
            yield return Seconds(3f);
            StopRecording();
            WriterTrace.Stage("raised");
            JObject raised = Observe("raised", flyer, ally);
            yield return Shot("02-elevated");
            Check("raised: takeoff accepted and carrier, entity and view measured at the requested altitude", ScenarioChecks.ReachedAltitude(refusal, F(raised["flyer"]["entityAboveSurface"]), HoldAltitude)
                && Near(F(raised["flyer"]["flyHeight"]), HoldAltitude) && F(raised["flyer"]["entityViewDelta"]) < 0.01f, new JObject { ["refusal"] = refusal, ["flyer"] = raised["flyer"] });
            Check("raised: rendered model lifted with the entity (not a view-only offset)", F(raised["flyer"]["modelLowestAboveSurface"]) > HoldAltitude - 0.5f, raised["flyer"]);
            Check("raised: grounded ally unaffected", ScenarioChecks.Grounded(F(raised["ally"]["flyHeight"]), F(raised["ally"]["entityAboveSurface"])), raised["ally"]);

            WriterTrace.Stage("hold");
            yield return Hold(flyer, HoldAltitude, 6f);

            // Altitude sweep: the native melee query consumes the entity's vertical position.
            WriterTrace.Stage("sweep");
            var sweep = new JArray();
            var points = new List<ScenarioChecks.SweepPoint>();
            foreach (float altitude in Sweep)
            {
                string r = product.TrySetAltitude(flyer, altitude);
                yield return Seconds(0.75f);
                JObject o = Observe("sweep-" + altitude.ToString("0.0"), flyer, ally);
                o["refusal"] = r;
                sweep.Add(o);
                points.Add(new ScenarioChecks.SweepPoint
                {
                    Label = altitude,
                    Refusal = r,
                    MeasuredAboveSurface = F(o["flyer"]["entityAboveSurface"]),
                    FlyerReaches = B(o["reach"]["attackerToTarget"]["isReach"]),
                    ReferenceReaches = B(o["reach"]["targetToAttacker"]["isReach"]),
                });
                if (Math.Abs(altitude - 6f) < 0.01f) yield return Shot("03-elevated-6m");
            }

            evidence.WriteJson("reach-sweep.json", sweep);
            Check("sweep: every labelled altitude was accepted and measured at that height", ScenarioChecks.SweepMeasured(points, Sweep), null);
            Check("attack query: native IsReach changes with mechanical altitude; reciprocal at every point; in reach at 0.5 m, not at 8 m", ScenarioChecks.ReachChangesWithAltitude(points),
                new JArray(points.Select(p => new JObject { ["altitude"] = p.Label, ["measured"] = p.MeasuredAboveSurface, ["flyerToRef"] = p.FlyerReaches, ["refToFlyer"] = p.ReferenceReaches })));

            // Land and restore.
            string back = product.TrySetAltitude(flyer, HoldAltitude);
            yield return Seconds(0.75f);
            WriterTrace.Stage("landing");
            StartRecording("landing");
            bool landed = product.Land(flyer);
            yield return Seconds(3f);
            StopRecording();
            WriterTrace.Stage("restored");
            JObject restored = Observe("restored", flyer, ally);
            yield return Shot("04-restored");
            Check("landed: landing from a measured 3 m completed; carrier 0, entity on its surface, nothing owned", back == null && landed
                && ScenarioChecks.Grounded(F(restored["flyer"]["flyHeight"]), F(restored["flyer"]["entityAboveSurface"])) && restored["flyer"]["productOwnedAltitude"].Type == JTokenType.Null, restored["flyer"]);
            Check("landed: native melee reach restored", B(restored["reach"]["attackerToTarget"]["isReach"]) == true, restored["reach"]);
            WriterTrace.Stage("grounded-move-after");
            yield return GroundedMove(flyer, "after-landing", 2.5f);

            yield return Interruptions(flyer, save);

            result["productEvents"] = new JArray(product.RecentEvents());
            result["writerTrace"] = WriterTrace.Snapshot();
        }

        /// <summary>Teardown proof: abort the scenario (outside any product call) right after a confirmed takeoff.</summary>
        private IEnumerator AbortAfterTakeoff(UnitEntityData unit)
        {
            WriterTrace.Stage("takeoff");
            string refusal = product.TryTakeOff(unit, HoldAltitude);
            yield return Seconds(2f);
            JObject raised = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = "raised-before-abort", ["flyer"] = raised });
            bool airborne = ScenarioChecks.ReachedAltitude(refusal, F(raised["entityAboveSurface"]), HoldAltitude);
            Check("teardown setup: takeoff confirmed airborne before the abort", airborne, raised);
            yield return Shot("01-airborne-before-abort");
            throw new InvalidOperationException("harness controlled abort after a confirmed takeoff");
        }

        /// <summary>
        /// Common teardown for success, error and timeout: lands the flyer through the product when it still owns it,
        /// otherwise restores a raised carrier directly; removes the harness's own patches; unpauses; records what it saw.
        /// </summary>
        public JObject Teardown()
        {
            var record = new JObject();
            try
            {
                harmony.UnpatchAll(harmony.Id);
                record["harnessPatchesRemoved"] = true;
            }
            catch (Exception exception)
            {
                record["harnessPatchesRemoved"] = "failed: " + exception.Message;
            }

            try
            {
                if (Game.Instance != null && Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                if (flyer != null && flyer.View != null)
                {
                    record["before"] = NativeProbe.Unit(flyer, product);
                    if (product != null && product.OwnedAltitude(flyer).HasValue) record["productLanding"] = product.Land(flyer);
                    if (Math.Abs(flyer.FlyHeight) > 0.002f)
                    {
                        flyer.FlyHeight = 0f;
                        flyer.View.ForcePlaceAboveGround();
                        record["harnessRestoredCarrier"] = true;
                    }

                    JObject after = NativeProbe.Unit(flyer, product);
                    record["after"] = after;
                    record["grounded"] = ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])) && after["productOwnedAltitude"].Type == JTokenType.Null;
                }
                else
                {
                    record["grounded"] = flyer == null ? (JToken)"no flyer selected yet" : "flyer has no view";
                }

                if (product != null) record["productEvents"] = new JArray(product.RecentEvents());
            }
            catch (Exception exception)
            {
                record["error"] = exception.ToString();
            }

            result["teardown"] = record;
            result["stills"] = evidence.VerifyStills();
            if (result["writerTrace"] == null) result["writerTrace"] = WriterTrace.Snapshot();
            return record;
        }

        private IEnumerator Hold(UnitEntityData unit, float altitude, float seconds)
        {
            var samples = new JArray();
            float start = Time.realtimeSinceStartup;
            float minY = float.MaxValue, maxY = float.MinValue, maxDelta = 0f, maxCarrierError = 0f;
            int count = 0;
            bool moved = false;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                float y = unit.Position.y;
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
                maxDelta = Mathf.Max(maxDelta, (unit.Position - unit.View.transform.position).magnitude);
                maxCarrierError = Mathf.Max(maxCarrierError, Mathf.Abs(unit.FlyHeight - altitude));
                moved |= unit.View.MovementAgent != null && unit.View.MovementAgent.IsReallyMoving;
                count++;
                if (Time.frameCount % 10 == 0) samples.Add(new JObject { ["f"] = Time.frameCount, ["entityY"] = y, ["viewY"] = unit.View.transform.position.y, ["flyHeight"] = unit.FlyHeight });
                yield return null;
            }

            float? owned = product.OwnedAltitude(unit);
            var summary = new JObject { ["seconds"] = seconds, ["frames"] = count, ["moved"] = moved, ["entityYRange"] = maxY - minY, ["maxEntityViewDelta"] = maxDelta, ["maxCarrierError"] = maxCarrierError, ["ownedAltitude"] = owned };
            evidence.WriteJson("hold.json", new JObject(summary) { ["samples"] = samples });
            stages.Add(new JObject { ["label"] = "hold", ["summary"] = summary });
            Check("hold: idle unit stable at the owned altitude for " + seconds + " s (no drift, snap or competing writer)",
                ScenarioChecks.Hold(count, moved, maxY - minY, maxDelta, maxCarrierError, owned, altitude), summary);
        }

        private IEnumerator GroundedMove(UnitEntityData unit, string label, float distance)
        {
            Vector3 start = unit.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + unit.View.transform.forward * distance).clampedPosition;
            unit.Commands.Run(new UnitMoveTo(target, 0.3f));
            float began = Time.realtimeSinceStartup;
            float maxAbove = 0f;
            int samples = 0, withoutGround = 0;
            bool moved = false, stopped = false;
            while (Time.realtimeSinceStartup - began < 12f)
            {
                float? g = NativeProbe.GroundBelow(unit.Position);
                if (g.HasValue)
                {
                    maxAbove = Mathf.Max(maxAbove, Mathf.Abs(unit.Position.y - g.Value));
                    samples++;
                }
                else
                {
                    withoutGround++;
                }

                bool moving = unit.View.MovementAgent.IsReallyMoving;
                moved |= moving;
                if (moved && !moving)
                {
                    stopped = true;
                    break;
                }

                yield return null;
            }

            float travelled = (unit.Position - start).To2D().magnitude;
            float remaining = (unit.Position - target).To2D().magnitude;
            var data = new JObject { ["label"] = label, ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(target), ["end"] = NativeProbe.V(unit.Position), ["moved"] = moved, ["stopped"] = stopped,
                ["travelled"] = travelled, ["remaining"] = remaining, ["maxDistanceFromSurfaceWhileMoving"] = maxAbove, ["samples"] = samples, ["framesWithoutGround"] = withoutGround, ["flyHeight"] = unit.FlyHeight };
            evidence.Event("grounded-move", data);
            stages.Add(new JObject { ["label"] = "grounded-move-" + label, ["move"] = data });
            Check("grounded move (" + label + "): native move order moved, stopped near its target and stayed on sampled ground",
                ScenarioChecks.GroundedMove(moved, stopped, samples, withoutGround, maxAbove, travelled, remaining, unit.FlyHeight), data);
            yield return Seconds(0.5f);
        }

        private IEnumerator Interruptions(UnitEntityData unit, SaveInfo save)
        {
            // 1. Disabled through the loader while airborne.
            WriterTrace.Stage("interrupt-disable");
            yield return Airborne(unit, 4f, "disable");
            product.SetEnabled(false);
            yield return Seconds(1f);
            JObject disabled = NativeProbe.Unit(unit, product);
            Check("interruption: disabling the mod while airborne lands the unit", !product.Active && ScenarioChecks.Grounded(F(disabled["flyHeight"]), F(disabled["entityAboveSurface"])) && product.OwnedCount == 0, disabled);
            product.SetEnabled(true);
            yield return Seconds(0.5f);
            Check("interruption: re-enabled cleanly", product.Active && product.OwnedCount == 0, null);

            // 2. A fault inside a product write: the engine placement throws once after the carrier is written.
            WriterTrace.Stage("interrupt-fault");
            yield return Airborne(unit, 4f, "fault");
            MethodInfo place = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
            HarmonyMethod fault = new HarmonyMethod(typeof(FaultInjection).GetMethod(nameof(FaultInjection.Prefix), BindingFlags.Static | BindingFlags.NonPublic));
            harmony.Patch(place, fault, null);
            FaultInjection.ArmFor(unit.View);
            string faultMessage = null;
            try { product.TrySetAltitude(unit, 5f); }
            catch (Exception exception) { faultMessage = exception.Message; }
            finally { harmony.Unpatch(place, HarmonyPatchType.Prefix, harmony.Id); }
            yield return Seconds(1f);
            JObject faulted = NativeProbe.Unit(unit, product);
            Check("interruption: a fault during a product write releases the unit to the ground", faultMessage != null && ScenarioChecks.Grounded(F(faulted["flyHeight"]), F(faulted["entityAboveSurface"])) && product.OwnedCount == 0,
                new JObject { ["fault"] = faultMessage, ["after"] = faulted });

            // 3. Another native writer takes the carrier (as a jump ability or pit would).
            WriterTrace.Stage("interrupt-foreign");
            yield return Airborne(unit, 3f, "foreign");
            unit.FlyHeight = 1.25f;
            yield return Seconds(0.5f);
            JObject foreign = NativeProbe.Unit(unit, product);
            Check("interruption: a foreign height writer is never overridden; ownership is relinquished", product.OwnedCount == 0 && Near(unit.FlyHeight, 1.25f), foreign);
            unit.FlyHeight = 0f; // the foreign writer finishing
            unit.View.ForcePlaceAboveGround();
            yield return Seconds(0.5f);

            // 4. Area unload while airborne (reloading the fixture unloads the area).
            WriterTrace.Stage("interrupt-area-unload");
            bool airborne = false;
            yield return Airborne(unit, 3f, "area-unload", ok => airborne = ok);
            int eventsBefore = product.RecentEvents().Length;
            string flyerId = unit.UniqueId;
            Game.Instance.LoadGame(save);
            yield return WaitForLoaded();
            UnitEntityData reloaded = Game.Instance.Player.Party.First(u => u.UniqueId == flyerId);
            flyer = reloaded;
            WriterTrace.Trace(reloaded.View);
            string[] events = product.RecentEvents();
            var since = events.Skip(Math.Min(eventsBefore, events.Length)).ToList();
            JObject after = NativeProbe.Unit(reloaded, product);
            Check("interruption: area unload while airborne released this unit; reloaded unit grounded and unowned",
                ScenarioChecks.AreaUnloadReleased(since, flyerId, airborne, F(after["flyHeight"]), product.OwnedAltitude(reloaded).HasValue) && ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])),
                new JObject { ["eventsSinceReload"] = new JArray(since), ["after"] = after });

            // 5. Repeated cycles: each takeoff measured airborne, each landing measured grounded.
            WriterTrace.Stage("cycles");
            var cycles = new JArray();
            bool allCycles = true;
            for (int i = 0; i < 5; i++)
            {
                float altitude = 1f + i;
                string r = product.TryTakeOff(reloaded, altitude);
                yield return Seconds(0.4f);
                JObject up = NativeProbe.Unit(reloaded, product);
                bool landedCycle = product.Land(reloaded);
                yield return Seconds(0.4f);
                JObject down = NativeProbe.Unit(reloaded, product);
                bool ok = ScenarioChecks.ReachedAltitude(r, F(up["entityAboveSurface"]), altitude) && landedCycle && ScenarioChecks.Grounded(F(down["flyHeight"]), F(down["entityAboveSurface"])) && product.OwnedCount == 0;
                allCycles &= ok;
                cycles.Add(new JObject { ["altitude"] = altitude, ["refusal"] = r, ["measuredUp"] = up["entityAboveSurface"], ["landed"] = landedCycle, ["measuredDown"] = down["entityAboveSurface"], ["ok"] = ok });
            }

            Check("repeat: five measured takeoff/land cycles end grounded with nothing owned", allCycles, cycles);
            Focus(reloaded);
            yield return Seconds(1f);
            yield return Shot("05-final");
            yield return Seconds(1.5f); // stills are written asynchronously; let the last one land before teardown
        }

        /// <summary>Takes off and records the measured airborne state as the interruption's precondition check.</summary>
        private IEnumerator Airborne(UnitEntityData unit, float altitude, string label, Action<bool> observed = null)
        {
            string refusal = product.TryTakeOff(unit, altitude);
            yield return Seconds(1f);
            JObject state = NativeProbe.Unit(unit, product);
            bool ok = ScenarioChecks.ReachedAltitude(refusal, F(state["entityAboveSurface"]), altitude);
            Check("interruption precondition (" + label + "): takeoff accepted and measured at " + altitude + " m", ok, new JObject { ["refusal"] = refusal, ["state"] = state });
            observed?.Invoke(ok);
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
            var presses = new List<KeyPress>();
            bool afterFirst, afterSecond;
            try
            {
                KeyPress first = NativeKeyboard.Press(NativeKeyboard.Space);
                presses.Add(first);
                first.Down();
                yield return Seconds(0.1f);
                first.Up();
                yield return Seconds(0.75f);
                afterFirst = Game.Instance.IsPaused;
                KeyPress second = NativeKeyboard.Press(NativeKeyboard.Space);
                presses.Add(second);
                second.Down();
                yield return Seconds(0.1f);
                second.Up();
                yield return Seconds(0.75f);
                afterSecond = Game.Instance.IsPaused;
            }
            finally
            {
                foreach (KeyPress press in presses) press.Dispose(); // never leave a key down (focus loss, cancellation)
            }

            var data = new JObject
            {
                ["foreground"] = foreground, ["pausedBefore"] = before, ["afterFirstSpace"] = afterFirst, ["afterSecondSpace"] = afterSecond,
                ["presses"] = new JArray(presses.Select(p => new JObject { ["downSent"] = p.DownSent, ["upSent"] = p.UpSent, ["balanced"] = p.Balanced })),
            };
            bool sent = presses.Count == 2 && presses.All(p => p.DownSent && p.UpSent);
            bool passed = sent && afterFirst != before && afterSecond == before;
            result["realInput"] = new JObject { ["status"] = passed ? "pass" : "fail", ["data"] = data };
            Check("real input: balanced OS Space key events reach the game's native pause binding", passed, data);
            if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
            yield return Seconds(0.5f);
        }

        private JObject Observe(string label, UnitEntityData unit, UnitEntityData ally)
        {
            var o = new JObject { ["label"] = label, ["flyer"] = NativeProbe.Unit(unit, product), ["ally"] = NativeProbe.Unit(ally, product), ["reach"] = NativeProbe.Reach(unit, ally), ["writers"] = WriterTrace.Snapshot() };
            evidence.Event("observe", o);
            stages.Add(o);
            return o;
        }

        private JObject Environment(UnitEntityData unit, UnitEntityData ally)
        {
            return new JObject
            {
                ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["areaGuid"] = Game.Instance.CurrentlyLoadedArea?.AssetGuid,
                ["mode"] = Game.Instance.CurrentMode.ToString(),
                ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["inTurnBasedCombat"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(),
                ["flyer"] = unit.CharacterName,
                ["flyerBlueprint"] = unit.Blueprint.name,
                ["flyerRace"] = unit.Descriptor.Progression.Race?.name,
                ["flyerCorpulence"] = unit.View.Corpulence,
                ["ally"] = ally.CharacterName,
                ["party"] = new JArray(Game.Instance.Player.Party.Select(u => u.CharacterName)),
                ["screen"] = Screen.width + "x" + Screen.height,
            };
        }

        private IEnumerator Shot(string name)
        {
            evidence.Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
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

        private static float? F(JToken token) => token == null || token.Type == JTokenType.Null ? (float?)null : (float)token;

        private static bool Near(float? a, float b) => a.HasValue && Near(a.Value, b);

        private static bool? B(JToken token) => token == null || token.Type == JTokenType.Null ? (bool?)null : (bool)token;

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
