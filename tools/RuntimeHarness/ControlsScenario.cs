using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S01-B native scenario ("s01b-controls"): the player's flight controls on the selected character. Takeoff and
    /// altitude steps through the product's keys (window messages posted to the game's own window while it holds the
    /// foreground; recorded not_run otherwise) and through the same control path called directly (API-driven); the
    /// altitude readout; a short native move order while airborne, measured on every frame against the carrier height and
    /// the sampled ground; the minimum-altitude refusal; landing by key (or API) and an ordinary grounded move afterwards.
    /// The common teardown lands the unit through the product on every outcome.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float KeyWait = 1.5f;

        private static bool Near(float? a, float b, float tolerance) => a.HasValue && Math.Abs(a.Value - b) <= tolerance;

        /// <summary>The outcome of one control key press under the shared rule.</summary>
        private sealed class KeyStepResult
        {
            public string Status = "not_run";
            public int? Handled;
            public bool Reached;
        }

        /// <summary>
        /// One control key press: the foreground is checked (and requested from the game's own window) immediately
        /// before; without it the press is withheld (not_run). Otherwise the pair is posted, the product's handled-key
        /// counter and the expected state are measured after the wait, and the press is classified by ControlKeyVerdict.
        /// Every observation is recorded on the step before the wait that follows the dispatch.
        /// </summary>
        private IEnumerator KeyStep(byte key, string name, float wait, Func<bool> expectedState, JObject step, KeyStepResult outcome)
        {
            bool foregroundBefore = NativeKeyboard.IsGameForeground() || NativeKeyboard.EnsureForeground();
            step["foregroundBeforeDispatch"] = foregroundBefore;
            if (!foregroundBefore)
            {
                step["route"] = "window-message withheld (the game did not hold the foreground)";
                step["status"] = outcome.Status = "not_run";
                yield break;
            }

            int handledBefore = product.HandledKeys;
            IntPtr window = NativeKeyboard.GameWindow;
            KeyPress press = NativeKeyboard.Press(key);
            press.Press();
            step["route"] = "window-message";
            step["eventsPosted"] = press.EventsPosted;
            step["sent"] = press.Sent;
            step["recipientWindowIsGameWindow"] = press.RecipientWindow.HasValue && press.RecipientWindow.Value == window && window != IntPtr.Zero;
            step["recipientProcess"] = press.RecipientProcess;
            step["gameProcess"] = NativeKeyboard.GameProcess;
            step["foregroundAtDispatch"] = press.ForegroundAtPress;
            step["status"] = outcome.Status = press.EventsPosted == 0 ? "not_run" : "fail"; // until the reaction is measured
            yield return Seconds(wait);
            outcome.Handled = product.HandledKeys - handledBefore;
            outcome.Reached = expectedState();
            step["keysHandled"] = outcome.Handled;
            step["expectedStateReached"] = outcome.Reached;
            step["status"] = outcome.Status = ControlKeyVerdict.ClassifyPress(press, window, NativeKeyboard.GameProcess, outcome.Handled, outcome.Reached);
            evidence.Event("key-" + name, step);
        }

        private bool ReachedStep(UnitEntityData unit, float expected) => ReachedStep(unit, expected, NativeProbe.Unit(unit, product));

        private static bool ReachedStep(UnitEntityData unit, float expected, JObject o) =>
            Near(F(o["entityAboveSurface"]), expected, 0.05f) && Near(F(o["flyHeight"]), expected) && Near(F(o["productOwnedAltitude"]), expected) && F(o["entityViewDelta"]) < 0.01f;

        private bool LandedState(UnitEntityData unit)
        {
            JObject o = NativeProbe.Unit(unit, product);
            return ScenarioChecks.Grounded(F(o["flyHeight"]), F(o["entityAboveSurface"])) && product.OwnedCount == 0;
        }

        private IEnumerator Controls(UnitEntityData unit, UnitEntityData ally)
        {
            // Keys are window messages to the game's own window, sent only while it holds the foreground; the foreground is
            // requested first, right after the fixture loads (as the elevation scenario does), and checked again per key.
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            // Select only the flyer, as a player would before using the keys.
            Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, true, false);
            yield return Seconds(1f);
            var selected = Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName).ToList();
            Check("controls setup: only the flyer is selected", selected.Count == 1 && selected[0] == unit.CharacterName, new JArray(selected));
            WriterTrace.Stage("controls-before");
            JObject before = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = "controls-before", ["flyer"] = before });
            Check("controls baseline: flyer is grounded", ScenarioChecks.Grounded(F(before["flyHeight"]), F(before["entityAboveSurface"])), before);
            yield return Shot("b01-before");

            // Every key press follows one evidence rule (ControlKeyVerdict): a complete key-down/key-up pair queued to the
            // game's window and process, the foreground observed at dispatch, exactly one handling by the product, and the
            // expected state measured afterwards. The foreground is checked (and requested from the game's own window only)
            // before each press; a press is withheld without it. Once a press does not pass, no further key is sent and the
            // sequence finishes through the same control path called directly, labelled "api". The aggregate is decided
            // after End, never before.
            var keySteps = new JArray();
            var pressKeys = new List<string>();
            var pressStatuses = new List<string>();
            bool keysUsable = foreground;

            // Takeoff, climb, descend: by key when possible, otherwise through the same control path directly.
            float[] expected = { 3f, 4f, 3f };
            string[] commands = { "ascend", "ascend", "descend" };
            byte[] keys = { NativeKeyboard.PageUp, NativeKeyboard.PageUp, NativeKeyboard.PageDown };
            for (int i = 0; i < commands.Length; i++)
            {
                // The first step is the takeoff: its writer evidence is the verdict's "takeoff" stage.
                WriterTrace.Stage(i == 0 ? "takeoff" : "controls-" + commands[i] + "-" + i);
                JObject step = new JObject { ["key"] = ControlKeyVerdict.Sequence[i], ["command"] = commands[i], ["expected"] = expected[i] };
                float target = expected[i];
                bool byKey = false;
                if (keysUsable)
                {
                    var keyStep = new KeyStepResult();
                    yield return KeyStep(keys[i], ControlKeyVerdict.Sequence[i], KeyWait, () => ReachedStep(unit, target), step, keyStep);
                    pressKeys.Add(ControlKeyVerdict.Sequence[i]);
                    pressStatuses.Add(keyStep.Status);
                    byKey = keyStep.Status == "pass";
                    if (!byKey)
                    {
                        keysUsable = false; // no further key is sent
                        if (keyStep.Handled == 0 && !keyStep.Reached)
                        {
                            step["api"] = product.Command(unit, commands[i]);
                            step["route"] = (string)step["route"] + ", then api";
                            yield return Seconds(KeyWait);
                        }
                    }
                }
                else
                {
                    step["route"] = "api";
                    step["api"] = product.Command(unit, commands[i]);
                    yield return Seconds(KeyWait);
                }

                JObject o = NativeProbe.Unit(unit, product);
                step["flyer"] = o;
                bool reached = ReachedStep(unit, target, o);
                step["reached"] = reached;
                keySteps.Add(step);
                Check("controls: " + commands[i] + " #" + (i + 1) + " reached " + expected[i].ToString("0.0") + " m (carrier, entity above its surface, owned altitude, view on entity)", reached, step);
                if (i == 0) yield return Shot("b02-takeoff");
            }

            // The same control path called directly (API-driven), independently of key delivery.
            WriterTrace.Stage("controls-api");
            string apiUp = product.Command(unit, "ascend");
            yield return Seconds(1f);
            JObject afterApiUp = NativeProbe.Unit(unit, product);
            string apiDown = product.Command(unit, "descend");
            yield return Seconds(1f);
            JObject afterApiDown = NativeProbe.Unit(unit, product);
            Check("api controls: ascend then descend step the altitude 4 m then 3 m", Near(F(afterApiUp["entityAboveSurface"]), 4f, 0.05f) && Near(F(afterApiDown["entityAboveSurface"]), 3f, 0.05f)
                && Near(F(afterApiDown["productOwnedAltitude"]), 3f), new JObject { ["ascend"] = apiUp, ["descend"] = apiDown, ["afterAscend"] = afterApiUp, ["afterDescend"] = afterApiDown });

            // The altitude readout the product draws for the selected flyer.
            yield return Seconds(0.5f);
            string[] readout = product.ReadoutLines();
            Check("readout: the selected flyer's altitude is shown (3.0 m)", readout.Any(l => l.StartsWith(unit.CharacterName + " flying at 3.0 m", StringComparison.Ordinal)), new JArray(readout));
            yield return Shot("b03-readout");

            // A short native move order while airborne.
            WriterTrace.Stage("airborne-move");
            yield return AirborneMove(unit, 3f, 3f);
            yield return Shot("b04-after-airborne-move");

            // Descend to the minimum, then the refusal there (the unit stays airborne; landing is its own command).
            WriterTrace.Stage("controls-minimum");
            var descents = new JArray();
            for (int i = 0; i < 4; i++) descents.Add(product.Command(unit, "descend"));
            yield return Seconds(1f);
            string atMinimum = product.Command(unit, "descend");
            JObject minimum = NativeProbe.Unit(unit, product);
            Check("controls: descent stops at the 0.5 m minimum, airborne, and a further descent is refused (land instead)",
                Near(F(minimum["entityAboveSurface"]), 0.5f, 0.05f) && Near(F(minimum["productOwnedAltitude"]), 0.5f) && atMinimum.Contains("land instead"),
                new JObject { ["descents"] = descents, ["atMinimum"] = atMinimum, ["flyer"] = minimum });

            // Land: by the End key while every earlier press passed, otherwise through the control path ("api").
            WriterTrace.Stage("landing");
            StartRecording("landing");
            JObject landStep = new JObject { ["key"] = "End", ["command"] = "land" };
            bool landedByKey = false;
            if (keysUsable)
            {
                var keyStep = new KeyStepResult();
                yield return KeyStep(NativeKeyboard.End, "End", 2.5f, () => LandedState(unit), landStep, keyStep);
                pressKeys.Add("End");
                pressStatuses.Add(keyStep.Status);
                landedByKey = keyStep.Status == "pass";
                if (!landedByKey && keyStep.Handled == 0 && !keyStep.Reached)
                {
                    landStep["api"] = product.Command(unit, "land");
                    landStep["route"] = (string)landStep["route"] + ", then api";
                    yield return Seconds(2.5f);
                }
            }
            else
            {
                landStep["route"] = "api";
                landStep["api"] = product.Command(unit, "land");
                yield return Seconds(2.5f);
            }

            StopRecording();
            JObject landed = NativeProbe.Unit(unit, product);
            landStep["flyer"] = landed;
            int records = product.OwnedCount;
            keySteps.Add(landStep);

            // The aggregate window-message result, decided only now that End has been handled (or withheld).
            string inputStatus = ControlKeyVerdict.ClassifySequence(pressKeys, pressStatuses);
            var windowInput = new JObject
            {
                ["status"] = inputStatus,
                ["kind"] = WindowInputKind + "; navigation keys carry the extended-key flag",
                ["rule"] = "per press: complete key-down/key-up pair to the game's window and process, foreground observed at dispatch, handled exactly once, expected state measured",
                ["keys"] = new JArray(pressKeys),
                ["pressStatuses"] = new JArray(pressStatuses),
                ["steps"] = keySteps,
            };
            if (inputStatus == "not_run")
            {
                windowInput["reason"] = foreground
                    ? "no key event was dispatched (the foreground was not observed at the first press); the API-driven control path covered every step"
                    : "Windows did not give the game window the foreground; no key was sent; the API-driven control path covered every step";
                windowInput["route"] = "api";
            }

            result["windowInput"] = windowInput;
            evidence.Event("window-input", windowInput);
            if (inputStatus != "not_run")
            {
                Check("window-message input: PageUp, PageUp, PageDown, End each passed the per-press rule (complete pair to the game's window, foreground at dispatch, handled once, expected state)",
                    inputStatus == "pass", windowInput);
            }

            Check("controls: land restored the ground (carrier 0, entity on its surface, nothing owned)" + (landedByKey ? " by the End key" : ""),
                ScenarioChecks.Grounded(F(landed["flyHeight"]), F(landed["entityAboveSurface"])) && records == 0, landStep);
            yield return Shot("b05-landed");
            WriterTrace.Stage("grounded-move-after");
            yield return GroundedMove(unit, "after-landing", 2.5f);
            result["productEvents"] = new JArray(product.RecentEvents());
            result["writerTrace"] = WriterTrace.Snapshot();
        }

        /// <summary>
        /// A native move order while airborne, sampled every frame: height above the ground found under the entity, the
        /// carrier and the product's ownership.
        /// </summary>
        private IEnumerator AirborneMove(UnitEntityData unit, float altitude, float distance)
        {
            Vector3 start = unit.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + unit.View.transform.forward * distance).clampedPosition;
            StartRecording("airborne-move");
            unit.Commands.Run(new UnitMoveTo(target, 0.3f));
            float began = Time.realtimeSinceStartup;
            float maxDeviation = 0f, maxCarrierError = 0f;
            int samples = 0, withoutGround = 0;
            bool moved = false, stopped = false, owned = true;
            while (Time.realtimeSinceStartup - began < 12f)
            {
                float? g = NativeProbe.GroundBelow(unit.Position);
                if (g.HasValue)
                {
                    maxDeviation = Mathf.Max(maxDeviation, Mathf.Abs(unit.Position.y - g.Value - altitude));
                    samples++;
                }
                else
                {
                    withoutGround++;
                }

                maxCarrierError = Mathf.Max(maxCarrierError, Mathf.Abs(unit.FlyHeight - altitude));
                float? ownedAltitude = product.OwnedAltitude(unit);
                owned &= ownedAltitude.HasValue && Math.Abs(ownedAltitude.Value - altitude) < 0.002f;
                bool moving = unit.View.MovementAgent.IsReallyMoving;
                moved |= moving;
                if (moved && !moving)
                {
                    stopped = true;
                    break;
                }

                yield return null;
            }

            StopRecording();
            float travelled = (unit.Position - start).To2D().magnitude;
            float remaining = (unit.Position - target).To2D().magnitude;
            var data = new JObject
            {
                ["altitude"] = altitude, ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(target), ["end"] = NativeProbe.V(unit.Position), ["moved"] = moved, ["stopped"] = stopped,
                ["travelled"] = travelled, ["remaining"] = remaining, ["maxDeviationFromAltitude"] = maxDeviation, ["maxCarrierError"] = maxCarrierError, ["ownedThroughout"] = owned,
                ["samples"] = samples, ["framesWithoutGround"] = withoutGround,
            };
            yield return Seconds(0.5f);
            data["afterStop"] = NativeProbe.Unit(unit, product);
            evidence.Event("airborne-move", data);
            stages.Add(new JObject { ["label"] = "airborne-move", ["move"] = data });
            Check("airborne move: a native move order travelled at the carrier height over sampled ground, stopped near its target, ownership kept",
                ScenarioChecks.AirborneMove(moved, stopped, samples, withoutGround, maxDeviation, travelled, remaining, maxCarrierError, owned), data);
        }
    }
}
