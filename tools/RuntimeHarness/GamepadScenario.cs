using Kingmaker.GameModes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Console;
using Kingmaker.Controllers.Brain.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S04-2 native scenario ("s04-gamepad", run as "s04-gamepad-open" in the qualified open area): the flight panel
    /// operated in the game's own gamepad mode, with no keyboard, mouse or panel button. Every flight action is a gamepad
    /// press delivered as an injected Rewired action read (<see cref="VirtualPad"/>), counted only when Flight's gamepad
    /// mode handled exactly that press from its gamepad poll; when the injection cannot be installed the press is the
    /// product's direct API exercise instead, recorded as such. The test flyer (the fixture's human with the vanilla Red
    /// Wings) is selected; the game is switched to gamepad mode. The open button opens flight mode, which takes the game's
    /// input (its own layer on the game's stack); out of combat D-pad up plans a free takeoff to 0.5 m (the minimum
    /// airborne height) and Confirm takes off; the flyer is then brought to 3.0 m by an explicit altitude, so the later
    /// stages keep their heights; D-pad up plans a climb that Decline cancels, and Decline with nothing planned closes the
    /// mode and gives every button back to the game. In native turn-based combat, after a walk has used most of the turn: a
    /// climb beyond the movement left is shown refused with its reason and Confirm refuses it, D-pad down recovers an
    /// affordable climb and Confirm spends exactly the quoted movement; on the next turn the land button lands the flyer
    /// for its quoted cost. No press may issue a move order or move the flyer.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private readonly List<JObject> padPresses = new List<JObject>();
        private string padInjectionError;

        private static readonly Dictionary<string, RewiredActionType> PadActions = new Dictionary<string, RewiredActionType>
        {
            ["Open"] = RewiredActionType.DPadRight, // held (GamepadFlightInput.OpenHoldSeconds); a tap stays the game's
            ["DPadUp"] = RewiredActionType.DPadUp,
            ["DPadDown"] = RewiredActionType.DPadDown,
            ["Confirm"] = RewiredActionType.Confirm,
            ["Decline"] = RewiredActionType.Decline,
            ["Land"] = RewiredActionType.Func02,
        };

        private IEnumerator GamepadFlight(UnitEntityData flyer, UnitEntityData ally)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var pad = new JObject();
            stages.Add(new JObject { ["label"] = "gamepad", ["gamepad"] = pad });
            EnsureMoveOrderCounter();
            padInjectionError = VirtualPad.Install(harmony);
            pad["injection"] = new JObject { ["tier"] = VirtualPad.Tier, ["error"] = padInjectionError };
            pad["physicalJoysticks"] = PhysicalJoysticks();

            // 1. The game's gamepad mode (switched before the area loaded), its gameplay input layers loaded, the flyer
            // selected and given its Wings. Without a loaded gamepad layer nothing here would be the game's gamepad play
            // (Codex gamepad round 1): the scenario stops.
            yield return Seconds(2f);
            JObject input = InputState();
            pad["inputAfterAreaLoad"] = input;
            bool layersLoaded = GamePad.HasInstance && GamePad.Instance.BaseLayer != null;
            Check("gamepad setup: the game is in gamepad mode with its gameplay input layers loaded", Game.Instance.IsControllerGamepad && layersLoaded, input);
            if (!layersLoaded) yield break;
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);
            ActivatableAbility wings = GrantWings(flyer);
            if (wings != null) wings.IsOn = true;
            yield return Seconds(1f);
            // Every frame from here to the end of the scenario: the full panel is shown exactly while flight mode is open.
            var watchHolder = new GameObject("FlightHarnessPanelModeWatch");
            PanelModeWatch watch = watchHolder.AddComponent<PanelModeWatch>();
            watch.Begin(() => product.PanelVisible, () => product.GamepadModeOpen, () => product.PanelPlannedAltitude.HasValue);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removePanelModeWatch", () => { if (watchHolder != null) UnityEngine.Object.Destroy(watchHolder); }));
            JObject ready = PadState(flyer);
            pad["ready"] = ready;
            yield return Shot("01-gamepad-mode-closed-hint");
            // Owner review of Sprint 06, proof 1: controller mode with flight mode closed has no full panel (none was even
            // built in this session yet) and the readout's one compact line says how to open flight mode.
            Check("gamepad: in the game's gamepad mode with flight mode closed there is no flight panel (none built) and the readout's one line names the selected flyer with its Wings and the open gesture",
                Game.Instance.IsControllerGamepad && product.GamepadAvailable && !product.PanelVisible && !product.PanelBuilt && product.PanelLines.Length == 0
                && product.ActiveFlightSource(flyer) == PlayBuff && ReadoutIs(ready, flyer.CharacterName + ": Hold D-pad right for Flight") && !product.GamepadModeOpen && (bool)ready["ordinaryLayerCurrent"]
                // Drawn clear of the controller interface's portrait column (a sixth of the screen's height wide at the left).
                && (float)ready["readoutLeft"] >= Screen.height * 0.18f, ready);
            if (product.ActiveFlightSource(flyer) == null || !Game.Instance.IsControllerGamepad) yield break;

            // 2. Out of combat: open, take off, plan and cancel, close.
            var outOfCombat = new JObject();
            pad["outOfCombat"] = outOfCombat;
            yield return PadPress(flyer, "Open", outOfCombat, "open");
            if (!LastPadPressReceived()) yield break;
            JObject opened = (JObject)outOfCombat["open"]["after"];
            yield return Shot("02-flight-mode-open");
            // The game's in-game layer is unbound while Flight's is on top (probe 20261208T044921Z): its buttons stand aside.
            // Proof 2: the hold opens the mode and the full, actionable panel appears (its buttons and the gamepad's hints).
            Check("gamepad: holding the open button opened flight mode, which took the game's input (Flight's layer current, the game's in-game layer unbound), showed the full panel for the flyer in place of the one-line hint, and changed nothing",
                product.GamepadModeOpen && (string)opened["currentLayer"] == "KingmakerFlight" && (string)opened["gameLayerBound"] == "False" && product.OwnedAltitude(flyer) == null && product.PanelPlannedAltitude == null
                && (bool)opened["visible"] && (bool)opened["showsFlyer"] && LinesContain(opened, "D-pad up/down: height") && LinesContain(opened, "[higher] Take off") && !ReadoutMentions(opened, "for Flight"), opened);

            yield return PadPress(flyer, "DPadUp", outOfCombat, "takeoffPlan");
            if (!LastPadPressReceived()) yield break;
            JObject planned = (JObject)outOfCombat["takeoffPlan"]["after"];
            yield return PadPress(flyer, "Confirm", outOfCombat, "takeoffConfirm");
            if (!LastPadPressReceived()) yield break;
            yield return Seconds(1f);
            JObject tookOff = PadState(flyer);
            tookOff["flyer"] = NativeProbe.Unit(flyer, product);
            outOfCombat["afterTakeoff"] = tookOff;
            yield return Shot("03-took-off");
            Check("gamepad: D-pad up planned a free takeoff to 0.5 m and Confirm took off to it",
                LinesContain(planned, "Take off to 0.5 m?") && LinesContain(planned, "Free out of combat.") && product.OwnedAltitude(flyer) == PlayerTakeoffAltitude
                && Raised(tookOff["flyer"], PlayerTakeoffAltitude) && product.PanelPlannedAltitude == null, tookOff);

            // Every stage below was built at 3.0 m (the cancelled climb, the refused melee order, the combat stages): the
            // flyer is brought there by an explicit altitude, free out of combat. It is no gamepad press, and flight mode
            // must stay open through it.
            var climbTo3 = new JObject();
            outOfCombat["climbTo3"] = climbTo3;
            yield return ClimbToStageAltitude(flyer, climbTo3);
            climbTo3["pad"] = PadState(flyer);
            Check("gamepad: from the 0.5 m takeoff an explicit altitude brought the flyer to 3.0 m for the later stages, with flight mode still open",
                ClimbedToStageAltitude(climbTo3) && product.OwnedAltitude(flyer) == 3f && product.PanelPlannedAltitude == null && product.GamepadModeOpen, climbTo3);

            yield return PadPress(flyer, "DPadUp", outOfCombat, "climbPlan");
            JObject climbPlanned = PadState(flyer);
            long eventsBefore = product.EventsRecorded;
            yield return PadPress(flyer, "Decline", outOfCombat, "climbCancel");
            if (!LastPadPressReceived()) yield break;
            JObject cancelled = PadState(flyer);
            cancelled["eventsDuringCancel"] = product.EventsRecorded - eventsBefore;
            outOfCombat["afterCancel"] = cancelled;
            Check("gamepad: Decline cancelled a planned climb, changed nothing, and kept flight mode open",
                product.PanelPlannedAltitude == null && product.OwnedAltitude(flyer) == 3f && product.EventsRecorded == eventsBefore && product.GamepadModeOpen
                && climbPlanned["planned"]?.Type == JTokenType.Float && (float)climbPlanned["planned"] > 3f, cancelled);

            yield return PadPress(flyer, "Decline", outOfCombat, "close");
            if (!LastPadPressReceived()) yield break;
            JObject closed = PadState(flyer);
            outOfCombat["afterClose"] = closed;
            // Ordinary control again: the game's in-game layer is current and bound, and the flight buttons, and a tap of the
            // open button, do nothing for Flight.
            int handledBefore = product.GamepadHandled.Length;
            float? altitudeBefore = product.OwnedAltitude(flyer);
            yield return VirtualPad.Press((int)RewiredActionType.DPadUp);
            yield return VirtualPad.Press((int)RewiredActionType.Func02);
            yield return VirtualPad.Press((int)RewiredActionType.DPadRight);
            for (int frame = 0; frame < 5; frame++) yield return null;
            closed["handledByFlightAfterClose"] = product.GamepadHandled.Length - handledBefore;
            closed["openAfterTap"] = product.GamepadModeOpen;
            closed["readoutAfterTaps"] = new JArray(product.ReadoutLines());
            closed["visibleAfterTaps"] = product.PanelVisible;
            // Proof 3: closed normally, the panel disappears and the one-line hint is back.
            Check("gamepad: Decline with nothing planned closed flight mode and every button is the game's again (the game's in-game layer current and bound; Flight ignores the D-pad, the land button and a tap of the open button); the panel went with the mode and the one-line hint is back",
                !product.GamepadModeOpen && (bool)closed["ordinaryLayerCurrent"] && (string)closed["gameLayerBound"] == "True" && product.GamepadHandled.Length == handledBefore && product.OwnedAltitude(flyer) == altitudeBefore
                && !(bool)closed["visible"] && ((JArray)closed["lines"]).Count == 0 && closed["planned"].Type == JTokenType.Null && !product.PanelVisible
                && ReadoutIs(closed, flyer.CharacterName + " flying at 3.0 m  (Hold D-pad right for Flight)"), closed);

            // Closing while the open button is still held (Codex gamepad round 2): Flight's layer stays until that release,
            // which the game's in-game layer binds, so the release is never handed to the game.
            var heldClose = new JObject();
            outOfCombat["closeWhileHeld"] = heldClose;
            // Recorded like every other press (Codex gamepad round 3): its receipt in Flight's poll, move orders and movement.
            int heldHandledBefore = product.GamepadHandled.Length;
            int heldOrdersBefore = MoveOrderCounter.Count;
            Vector3 heldPosition = flyer.Position;
            VirtualPad.BeginHold((int)RewiredActionType.DPadRight);
            yield return Seconds(0.8f);
            heldClose["openedByHold"] = product.GamepadModeOpen;
            heldClose["panelShownWhileOpen"] = product.PanelVisible;
            yield return VirtualPad.Press((int)RewiredActionType.Decline);
            for (int frame = 0; frame < 5; frame++) yield return null;
            JObject whileHeld = PadState(flyer);
            heldClose["whileHeld"] = whileHeld;
            VirtualPad.EndHold();
            for (int frame = 0; frame < 6; frame++) yield return null;
            JObject released = PadState(flyer);
            heldClose["afterRelease"] = released;
            string[] heldHandled = product.GamepadHandled.Skip(heldHandledBefore).ToArray();
            var heldRecord = new JObject
            {
                ["label"] = "closeWhileHeld",
                ["button"] = "Open (held) + Decline",
                ["tier"] = VirtualPad.Tier,
                ["handled"] = new JArray(heldHandled),
                ["received"] = heldHandled.Length == 2 && heldHandled[0].StartsWith("gamepad: Open -> OpenMode", StringComparison.Ordinal)
                    && heldHandled[1].StartsWith("gamepad: Decline -> CloseMode", StringComparison.Ordinal),
                ["moveOrders"] = MoveOrderCounter.Count - heldOrdersBefore,
                ["moved"] = new Vector2(flyer.Position.x - heldPosition.x, flyer.Position.z - heldPosition.z).magnitude,
            };
            padPresses.Add(heldRecord);
            heldClose["record"] = heldRecord;
            // Proof 4: closed while the open button is held, the panel is gone at once (the per-frame watch below counts
            // any frame it outlived the mode) while the release stays Flight's.
            Check("gamepad: closing flight mode while the open button is still held keeps Flight's layer (the game's in-game layer unbound) until the release, then gives the input back; the panel is gone while the button is still held",
                (bool)heldRecord["received"] && (bool)heldClose["openedByHold"] && (bool)heldClose["panelShownWhileOpen"] && !(bool)whileHeld["gamepadModeOpen"] && !(bool)whileHeld["visible"] && whileHeld["planned"].Type == JTokenType.Null
                && (string)whileHeld["currentLayer"] == "KingmakerFlight" && (string)whileHeld["gameLayerBound"] == "False"
                && !product.GamepadModeOpen && !(bool)released["visible"] && (bool)released["ordinaryLayerCurrent"] && (string)released["gameLayerBound"] == "True", heldClose);

            // A forced close while the open button is still held (Pro S04-10-F1): the panel goes away during the hold.
            yield return HeldForcedClose(flyer, outOfCombat);
            if (product.ActiveFlightSource(flyer) == null) yield break;
            // A refused melee order in the game's gamepad mode (Pro S04-10-F2): its reason must be drawn on screen.
            yield return GamepadMeleeRefusal(flyer, ally, outOfCombat);
            // Proof 5: a game window and a change of the flyer, each with a height planned, leave no panel and no plan.
            yield return ForcedClosesLeaveNothing(flyer, ally, outOfCombat);

            // 3. Turn-based combat on the flyer's turn.
            var combat = new JObject();
            pad["combat"] = combat;
            EnableTurnBased();
            Vector3 away = flyer.View.transform.forward;
            away.y = 0f;
            away.Normalize();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, flyer.Position - away * 4f);
            if (enemy == null)
            {
                Check("gamepad combat setup: native turn-based combat on the flyer's turn, at 3.0 m", false, combat);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(flyer);
            // Run 20261208T045609Z: in gamepad mode combat began with the UI wait held twice and never released. Who holds it
            // is recorded (GuardTrace), with a screenshot of the console UI during the wait.
            combat["guardTraceInstall"] = GuardTrace.Install(harmony);
            StartCombat(enemy, flyer);
            var wait = new JArray();
            combat["turnBasedWait"] = wait;
            // Run 20261208T050233Z: the console UI's "Get Ready for Battle" window (CombatStartWindow) holds the wait until
            // A is pressed, which only the game's event-driven layers receive. Its own Confirm binding is invoked by the
            // harness (GameBinds, recorded as that tier, never as a gamepad press); a dialog it opens is confirmed the
            // same way, at most three windows in all.
            var confirms = new JArray();
            combat["gameWindowConfirms"] = confirms;
            for (int step = 0; step < 15 && !TurnBasedReady(); step++)
            {
                yield return WaitForTurnBased(3f, wait);
                if (TurnBasedReady() || !GamePad.HasInstance) break;
                // Only the combat-start window itself (its layer as the trace and run 20261208T050942Z named it).
                InputLayer top = GamePad.Instance.CurrentInputLayer;
                if (top == null || top.ContextName != "CombatStartScreen" || confirms.Count >= 3) continue;
                if (confirms.Count == 0) yield return Shot("04-combat-start-window");
                confirms.Add(GameBinds.Invoke(top, (int)RewiredActionType.Confirm, "ButtonJustPressed"));
            }

            combat["guardTrace"] = GuardTrace.Events;
            TurnController turn = null;
            yield return FlyerTurn(flyer, null, t => turn = t);
            Check("gamepad combat setup: native turn-based combat on the flyer's turn, at 3.0 m", TurnBasedReady() && turn?.Unit == flyer && product.OwnedAltitude(flyer) == 3f, combat);
            if (turn?.Unit != flyer) yield break;
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);

            // The harness walks the flyer (setup, not a gamepad action) until less than 5 m of movement is left.
            var walks = new JArray();
            combat["walks"] = walks;
            for (int leg = 0; leg < 4 && turn.GetRemainingTime() * flyer.CurrentSpeedMps >= 5f; leg++)
            {
                Vector3 from = flyer.Position;
                float metres = Math.Min(4f, turn.GetRemainingTime() * flyer.CurrentSpeedMps - 3f);
                Vector3 destination = ObstacleAnalyzer.GetNearestNode(from + away * metres).clampedPosition;
                var walk = new UnitMoveTo(destination, 0.3f) { ForcedPath = new ForcedPath(new List<Vector3> { from, destination }) };
                flyer.Commands.Run(walk);
                for (float w = 0f; w < 10f && !walk.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                yield return Seconds(0.5f);
                walks.Add(new JObject { ["ordered"] = metres, ["walked"] = new Vector2(flyer.Position.x - from.x, flyer.Position.z - from.z).magnitude, ["remainingAfter"] = turn.GetRemainingTime() });
            }

            float metresLeft = turn.GetRemainingTime() * flyer.CurrentSpeedMps;
            int raises = Math.Min(6, (int)Math.Floor(metresLeft) + 1);
            combat["metresLeft"] = metresLeft;
            yield return PadPress(flyer, "Open", combat, "open");
            if (!LastPadPressReceived()) yield break;
            for (int i = 0; i < raises; i++) yield return PadPress(flyer, "DPadUp", combat, "raise" + (i + 1));
            if (!LastPadPressReceived()) yield break;
            float[] refusedQuote = product.PanelQuote();
            JObject refusedPlan = PadState(flyer);
            combat["refusedPlan"] = refusedPlan;
            yield return Shot("05-climb-refused");
            float remainingBeforeConfirm = turn.GetRemainingTime();
            yield return PadPress(flyer, "Confirm", combat, "refusedConfirm");
            if (!LastPadPressReceived()) yield break;
            string[] refusedActions = (string[])padPresses.Last()["newActions"].ToObject(typeof(string[]));
            Check("gamepad combat: a planned climb beyond the movement left is shown refused with the reason, and Confirm refuses it, spending nothing",
                metresLeft < 6f && refusedQuote != null && refusedQuote[6] == 0f && LinesContain(refusedPlan, "Refused: not enough movement left")
                && refusedActions.Any(a => a.Contains("cannot change altitude: not enough movement left")) && product.OwnedAltitude(flyer) == 3f
                && turn.GetRemainingTime() == remainingBeforeConfirm && product.GamepadModeOpen, (JObject)padPresses.Last()["after"]);

            for (int i = 0; i < 6 && (product.PanelQuote() == null || product.PanelQuote()[6] == 0f); i++) yield return PadPress(flyer, "DPadDown", combat, "lower" + (i + 1));
            float[] recovered = product.PanelQuote();
            JObject recoveredPlan = PadState(flyer);
            combat["recoveredPlan"] = recoveredPlan;
            yield return Shot("06-climb-recovered");
            float before = turn.GetRemainingTime();
            float liveSpeed = flyer.CurrentSpeedMps;
            float heightBefore = F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]) ?? float.NaN;
            float plannedChange = recovered == null ? float.NaN : recovered[0] - 3f;
            // The displayed cost line as the rule gives it from the game itself (Codex gamepad round 2, as the mouse
            // scenario does): a metre of movement per metre of height change, and the live turn's movement left.
            // Since 0.1.5 a Wings climb costs twice the rise (74875ce3).
            float climbPrice = 2f * plannedChange;
            string expectedCost = recovered == null ? null : "Costs " + FeetText(climbPrice) + " of movement; " + FeetText(before * liveSpeed) + " left this turn.";
            recoveredPlan["expectedCostLine"] = expectedCost;
            yield return PadPress(flyer, "Confirm", combat, "recoveredConfirm");
            if (!LastPadPressReceived()) yield break;
            yield return Seconds(0.5f);
            // The climb moves on game time since 0.1.5 (795bbbbd): read once it has ended.
            yield return HeightSettled(flyer, 6f);
            float after = turn.GetRemainingTime();
            JObject afterRecovered = PadState(flyer);
            afterRecovered["spentSeconds"] = before - after;
            afterRecovered["flyer"] = NativeProbe.Unit(flyer, product);
            float measuredChange = (F(afterRecovered["flyer"]["entityAboveSurface"]) ?? float.NaN) - heightBefore;
            afterRecovered["measuredHeightChange"] = measuredChange;
            combat["afterRecoveredConfirm"] = afterRecovered;
            Check("gamepad combat: D-pad down recovered an affordable climb, and Confirm spent exactly the quoted movement",
                recovered != null && recovered[6] == 1f && recovered[0] > 3f && Math.Abs(measuredChange - plannedChange) <= 0.05f
                && Near(before - after, climbPrice / liveSpeed, 0.01f) && Near(recovered[2], climbPrice / liveSpeed, 0.01f) && Near(before - after, 2f * measuredChange / liveSpeed, 0.05f)
                && LinesExactly(recoveredPlan, expectedCost) && product.OwnedAltitude(flyer) == recovered[0] && Raised(afterRecovered["flyer"], recovered[0]), afterRecovered);

            // 4. The next turn: the land button lands, for its quoted cost.
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(flyer, turn, t => next = t);
            if (next?.Unit != flyer)
            {
                Check("gamepad combat: the land button, with the landing cost shown, landed the flyer and spent exactly the quoted movement", false, combat);
                yield break;
            }

            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Focus(flyer);
            yield return Seconds(1f);
            float? altitudeBeforeLanding = product.OwnedAltitude(flyer);
            // The landing's cost is on the panel, and the panel is flight mode's: the mode is opened first.
            if (!product.GamepadModeOpen) yield return PadPress(flyer, "Open", combat, "reopen");
            JObject landShown = PadState(flyer);
            combat["landingShown"] = landShown;
            float landBefore = next.GetRemainingTime();
            float landSpeed = flyer.CurrentSpeedMps;
            yield return PadPress(flyer, "Land", combat, "land");
            if (!LastPadPressReceived()) yield break;
            yield return Seconds(1f);
            yield return HeightSettled(flyer, 6f);
            JObject landed = PadState(flyer);
            landed["spentSeconds"] = landBefore - next.GetRemainingTime();
            landed["flyer"] = NativeProbe.Unit(flyer, product);
            combat["afterLanding"] = landed;
            yield return Shot("07-landed");
            string expectedLand = altitudeBeforeLanding.HasValue ? "Landing: Costs " + FeetText(altitudeBeforeLanding.Value) + " of movement; " + FeetText(landBefore * landSpeed) + " left this turn." : null;
            landShown["expectedLandingLine"] = expectedLand;
            Check("gamepad combat: the land button, with the landing cost shown, landed the flyer and spent exactly the quoted movement",
                altitudeBeforeLanding.HasValue && LinesExactly(landShown, expectedLand) && product.OwnedAltitude(flyer) == null
                && ScenarioChecks.Grounded(F(landed["flyer"]["flyHeight"]), F(landed["flyer"]["entityAboveSurface"]))
                && Near(landBefore - next.GetRemainingTime(), altitudeBeforeLanding.Value / landSpeed, 0.01f), landed);

            yield return PadPress(flyer, "Decline", combat, "closeAfterLanding");
            JObject resumed = PadState(flyer);
            combat["resumed"] = resumed;
            Check("gamepad: after landing, Decline closed flight mode and the game's in-game layer has the input again", !product.GamepadModeOpen && !product.PanelVisible && (bool)resumed["ordinaryLayerCurrent"] && (string)resumed["gameLayerBound"] == "True", resumed);

            // Disable, then unload, while the open button is held (Pro S04-10-F1).
            yield return HeldDisableUnload(flyer, combat);

            JObject watched = watch.Result();
            pad["panelModeWatch"] = watched;
            Check("gamepad: on every frame of the run the full panel was shown exactly while flight mode was open (never with the mode closed, so it was gone in the frame of every close, by the player, held, forced, on disable and on the refused unload; never a plan kept without the panel)",
                (int)watched["frames"] > 1000 && (int)watched["framesModeOpen"] > 100 && (int)watched["panelShownWithModeClosed"] == 0 && (int)watched["modeOpenWithoutPanel"] == 0 && (int)watched["planKeptWithoutPanel"] == 0, watched);

            pad["presses"] = new JArray(padPresses);
            // Only injected reads reach the poll: API exercise never satisfies this check (Codex gamepad round 1), and is
            // reported by its own count. Selection and the walk are the harness's, never a gamepad action.
            Check("gamepad: every flight action was a gamepad press Flight's gamepad mode handled from its poll (tier recorded per press)",
                padPresses.Count >= 12 && padPresses.All(p => (bool)p["received"] && (string)p["tier"] == VirtualPad.Tier), new JObject
                {
                    ["presses"] = padPresses.Count,
                    ["injectedReadPresses"] = padPresses.Count(p => (string)p["tier"] == VirtualPad.Tier),
                    ["apiPresses"] = padPresses.Count(p => (string)p["tier"] == "api"),
                    ["physicalPresses"] = 0,
                    ["gameBindingsInvokedByHarness"] = (pad["combat"]?["gameWindowConfirms"] as JArray)?.Count(c => (bool)c["invoked"]) ?? 0,
                    ["selectionAndWalk"] = "harness (SelectUnit and UnitMoveTo), not gamepad input",
                });
            Check("gamepad: no gamepad press dispatched a move order or moved the flyer",
                padPresses.Count >= 12 && padPresses.All(p => (int)p["moveOrders"] == 0 && (float)p["moved"] < 0.05f), new JObject { ["moveOrders"] = padPresses.Sum(p => (int)p["moveOrders"]) });
        }

        /// <summary>
        /// Selects <paramref name="unit"/> and asks the game to unselect every other unit (harness setup; it need not end
        /// with the unit alone). In the game's gamepad mode SelectUnit added the unit to the
        /// selection instead of replacing it (run 20261208T180155Z: the flyer stayed selected and the panel stayed on it), so
        /// every other selected unit is unselected; in run T180802Z UnselectUnit left the flyer selected as well, so the
        /// checks do not rely on it. Returns the selected units' names afterwards.
        /// </summary>
        private static JArray SelectOnly(UnitEntityData unit)
        {
            var selection = Game.Instance.UI.SelectionManager;
            if (unit != null) selection.SelectUnit(unit.View, true, true, false);
            foreach (UnitEntityData other in selection.SelectedUnits.Where(u => u != null && u != unit).ToList()) selection.UnselectUnit(other);
            return new JArray(selection.SelectedUnits.Where(u => u != null).Select(u => u.CharacterName));
        }

        /// <summary>The pad state with whether Flight's layer is on the stack and whether the panel is shown.</summary>
        private JObject HeldState(UnitEntityData flyer)
        {
            JObject state = PadState(flyer);
            state["layerHeld"] = product.GamepadLayerHeld;
            state["panelVisible"] = product.PanelVisible;
            return state;
        }

        /// <summary>One held-open sequence as a press record (its receipt in Flight's poll, move orders and movement).</summary>
        private JObject HeldRecord(string label, string button, string[] handled, string closedBy, int ordersBefore, Vector3 position, UnitEntityData flyer)
        {
            var record = new JObject
            {
                ["label"] = label,
                ["button"] = button,
                ["tier"] = VirtualPad.Tier,
                ["handled"] = new JArray(handled),
                ["received"] = handled.Length == 2 && handled[0].StartsWith("gamepad: Open -> OpenMode", StringComparison.Ordinal) && handled[1] == "closed: " + closedBy,
                ["moveOrders"] = MoveOrderCounter.Count - ordersBefore,
                ["moved"] = new Vector2(flyer.Position.x - position.x, flyer.Position.z - position.z).magnitude,
            };
            padPresses.Add(record);
            return record;
        }

        /// <summary>
        /// Flight mode opened by holding the open button; while it is still held the flyer's Wings are turned off, so no
        /// selected character can fly and the panel goes away (selecting the ally alone was not possible in the game's
        /// gamepad mode: runs 20261208T180155Z and T180802Z kept the flyer selected). The mode must close at once and Flight's layer stay (the game's in-game layer
        /// unbound) until the release, then the game's layer is current and bound again. The release event itself is not
        /// observable here (injected reads; the game's layers listen for events): the layer state is.
        /// </summary>
        private IEnumerator HeldForcedClose(UnitEntityData flyer, JObject into)
        {
            var record = new JObject();
            into["forcedCloseWhileHeld"] = record;
            SelectOnly(flyer);
            yield return Seconds(0.5f);
            int handledBefore = product.GamepadHandled.Length;
            int ordersBefore = MoveOrderCounter.Count;
            Vector3 position = flyer.Position;
            VirtualPad.BeginHold((int)RewiredActionType.DPadRight);
            yield return Seconds(0.8f);
            record["openedByHold"] = product.GamepadModeOpen;
            record["panelShownWhileOpen"] = product.PanelVisible;
            ActivatableAbility wings = flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            record["wingsFound"] = wings != null;
            if (wings != null) wings.IsOn = false;
            // Sampled every frame (Codex round 2): the mode must already be closed on the first frame the panel is hidden,
            // and Flight's layer must stay current on every remaining held frame.
            JObject firstHidden = null;
            bool layerKept = true;
            for (int frame = 0; frame < 20; frame++)
            {
                yield return null;
                if (firstHidden == null && !product.PanelVisible) firstHidden = HeldState(flyer);
                if (firstHidden != null && !(GamePad.HasInstance && GamePad.Instance.CurrentInputLayer?.ContextName == "KingmakerFlight")) layerKept = false;
            }

            record["firstHiddenFrame"] = firstHidden;
            record["layerKeptEveryHeldFrame"] = layerKept;
            record["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Where(u => u != null).Select(u => u.CharacterName));
            JObject whileHeld = HeldState(flyer);
            record["whileHeld"] = whileHeld;
            VirtualPad.EndHold();
            for (int frame = 0; frame < 6; frame++) yield return null;
            JObject released = HeldState(flyer);
            record["afterRelease"] = released;
            JObject press = HeldRecord("forcedCloseWhileHeld", "Open (held), panel lost", product.GamepadHandled.Skip(handledBefore).ToArray(), "the panel went away", ordersBefore, position, flyer);
            record["record"] = press;
            Check("gamepad: when the panel goes away while the open button is held (the flyer's Wings turned off), flight mode closes at once and Flight's layer stays (the game's in-game layer unbound) until the release, then gives the input back",
                wings != null && (bool)press["received"] && (bool)record["openedByHold"] && (bool)record["panelShownWhileOpen"] && firstHidden != null && !(bool)firstHidden["gamepadModeOpen"]
                && (string)firstHidden["currentLayer"] == "KingmakerFlight" && layerKept && !(bool)whileHeld["gamepadModeOpen"] && !(bool)whileHeld["panelVisible"]
                && (string)whileHeld["currentLayer"] == "KingmakerFlight" && (string)whileHeld["gameLayerBound"] == "False" && (bool)whileHeld["layerHeld"]
                && !product.GamepadModeOpen && (bool)released["ordinaryLayerCurrent"] && (string)released["gameLayerBound"] == "True" && !(bool)released["layerHeld"], record);
            // Setup again (harness, not input): the Wings back on and the flyer back at 3 m.
            if (wings != null) wings.IsOn = true;
            yield return Seconds(1f);
            record["retakeoff"] = product.TryTakeOff(flyer, 3f);
            SelectOnly(flyer);
            Focus(flyer);
            yield return Seconds(1f);
            record["altitudeAfterSetup"] = product.OwnedAltitude(flyer);
        }

        /// <summary>
        /// The established out-of-reach melee case in the game's gamepad mode, out of combat: the flyer at 5 m (set by the
        /// harness), the grounded ally (no Wings, so no flight panel) selected and ordered to attack it. The refusal's reason
        /// must be drawn by the flight readout (what the player sees), fresh, with no keyboard hints; then the same order as an
        /// AI decision (an AI attack action on the command) is refused without anything drawn. The flyer returns to 3 m.
        /// </summary>
        private IEnumerator GamepadMeleeRefusal(UnitEntityData flyer, UnitEntityData ally, JObject into)
        {
            var record = new JObject();
            into["meleeRefusal"] = record;
            const string name = "gamepad: a player's melee order on a flyer out of height reach is refused with its reason drawn on screen, with no keyboard hints and no flight panel for the attacker; the same order as an AI decision draws nothing";
            if (ally == null)
            {
                Check(name, false, record);
                yield break;
            }

            record["climbTo5"] = product.TrySetAltitude(flyer, 5f);
            yield return Seconds(1f);
            // The attacker must have to approach (the guard refuses at the approach): at least 4 m away on the ground.
            if (HorizontalDistance(ally.Position, flyer.Position) < 4f)
            {
                Vector3 away = ally.Position - flyer.Position;
                away.y = 0f;
                if (away.magnitude < 0.5f) away = flyer.View.transform.right;
                Vector3 destination = ObstacleAnalyzer.GetNearestNode(flyer.Position + away.normalized * 5f).clampedPosition;
                var walk = new UnitMoveTo(destination, MoveApproach);
                ally.Commands.Run(walk);
                for (float w = 0f; w < 8f && !walk.IsFinished; w += Time.unscaledDeltaTime) yield return null;
            }

            record["allyDistance"] = HorizontalDistance(ally.Position, flyer.Position);
            record["selected"] = SelectOnly(ally);
            yield return Seconds(4.5f); // any earlier message has expired
            // In gamepad mode the flyer stays selected too (see HeldForcedClose), so the panel may show the flyer: what matters
            // is that the attacker has no flight panel of its own.
            record["panelShowsAttacker"] = product.PanelVisible && product.PanelUnitId == ally.UniqueId;
            record["flyerAltitude"] = product.OwnedAltitude(flyer);
            string[] drawnBefore = product.ReadoutLines();
            record["drawnBefore"] = new JArray(drawnBefore);

            IEnumerator Order(BlueprintAiAction aiAction, string label, Action<string[], string[]> seen)
            {
                int logBefore = product.AttackRefusalLog.Length;
                var attack = new UnitAttack(flyer);
                if (aiAction != null) attack.AiAction = aiAction;
                int id = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(attack);
                Vector3 start = ally.Position;
                ally.Commands.Run(attack);
                for (float w = 0f; w < 3f && !attack.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                for (int frame = 0; frame < 10; frame++) yield return null;
                string[] log = product.AttackRefusalLog;
                string[] mine = log.Skip(Math.Min(logBefore, log.Length)).Where(l => l.Split('|').Length >= 5 && l.Split('|')[2] == id.ToString()).ToArray();
                string[] drawn = product.ReadoutLines();
                record[label] = new JObject
                {
                    // Sampled when the refusal line is read (Codex round 2): the attacker selected, and no panel for it.
                    ["selectedAtOrder"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Where(u => u != null).Select(u => u.CharacterName)),
                    ["attackerSelected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(ally),
                    ["panelShowsAttacker"] = product.PanelVisible && product.PanelUnitId == ally.UniqueId,
                    ["aiAction"] = aiAction?.name,
                    ["refusals"] = new JArray(mine),
                    ["finished"] = attack.IsFinished,
                    ["moved"] = HorizontalDistance(start, ally.Position),
                    ["drawn"] = new JArray(drawn),
                    ["message"] = product.PlayerMessage,
                };
                seen(mine, drawn);
            }

            string[] playerRefusals = null, playerDrawn = null, aiRefusals = null, aiDrawn = null;
            yield return Order(null, "playerOrder", (r, d) => { playerRefusals = r; playerDrawn = d; });
            yield return Shot("05-melee-refusal-drawn");
            yield return Seconds(4.5f);
            record["drawnBeforeAi"] = new JArray(product.ReadoutLines());
            BlueprintAiAction aiAttack = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAiAction>().FirstOrDefault(b => b.GetType().Name == "BlueprintAiAttack");
            yield return Order(aiAttack, "aiOrder", (r, d) => { aiRefusals = r; aiDrawn = d; });

            string reason = playerRefusals != null && playerRefusals.Length == 1 ? playerRefusals[0].Split('|')[4] : null;
            string expected = reason == null ? null : ally.CharacterName + ": attack refused, " + reason + ".";
            record["expectedLine"] = expected;
            Check(name,
                product.OwnedAltitude(flyer) == 5f && !(bool)record["panelShowsAttacker"] && (bool)record["playerOrder"]["attackerSelected"] && !(bool)record["playerOrder"]["panelShowsAttacker"] && reason != null && reason.Contains("beyond vertical reach") && playerRefusals[0].Split('|')[3] == "1"
                && !drawnBefore.Contains(expected) && playerDrawn.Contains(expected) && !playerDrawn.Any(l => l.Contains("PgUp"))
                && aiAttack != null && aiRefusals.Length == 1 && aiRefusals[0].Split('|')[3] == "0" && !aiDrawn.Any(l => l.Contains("attack refused")), record);

            record["backTo3"] = product.TrySetAltitude(flyer, 3f);
            SelectOnly(flyer);
            Focus(flyer);
            yield return Seconds(1f);
        }

        /// <summary>
        /// Flight mode opened by holding the open button, then Flight disabled through the loader while it is still held:
        /// the mode closes at once and Flight's layer keeps the release; the registered unload is then refused while the
        /// layer holds it. After the release the layer is gone (an unload is no longer refused for it), and Flight is
        /// enabled again.
        /// </summary>
        private IEnumerator HeldDisableUnload(UnitEntityData flyer, JObject into)
        {
            var record = new JObject();
            into["disableUnloadWhileHeld"] = record;
            SelectOnly(flyer);
            yield return Seconds(0.5f);
            int handledBefore = product.GamepadHandled.Length;
            int ordersBefore = MoveOrderCounter.Count;
            Vector3 position = flyer.Position;
            VirtualPad.BeginHold((int)RewiredActionType.DPadRight);
            yield return Seconds(0.8f);
            record["openedByHold"] = product.GamepadModeOpen;
            record["panelShownWhileOpen"] = product.PanelVisible;
            product.SetEnabled(false);
            // In the same call: the panel is gone before any frame passes.
            record["panelVisibleRightAfterDisable"] = product.PanelVisible;
            record["plannedRightAfterDisable"] = product.PanelPlannedAltitude;
            for (int frame = 0; frame < 5; frame++) yield return null;
            JObject disabled = HeldState(flyer);
            record["whileDisabled"] = disabled;
            bool unloaded = product.InvokeRegisteredUnload();
            record["unloadAccepted"] = unloaded;
            for (int frame = 0; frame < 5; frame++) yield return null;
            JObject afterUnload = HeldState(flyer);
            record["afterUnloadAttempt"] = afterUnload;
            VirtualPad.EndHold();
            for (int frame = 0; frame < 6; frame++) yield return null;
            JObject released = HeldState(flyer);
            record["afterRelease"] = released;
            product.SetEnabled(true);
            yield return Seconds(1f);
            record["activeAgain"] = product.Active;
            JObject press = HeldRecord("disableUnloadWhileHeld", "Open (held), Flight disabled, unload asked", product.GamepadHandled.Skip(handledBefore).ToArray(), "Flight was disabled", ordersBefore, position, flyer);
            record["record"] = press;
            Check("gamepad: disabling Flight while the open button is held closes flight mode at once and keeps Flight's layer; the unload is refused until the release, after which the layer is gone",
                (bool)press["received"] && (bool)record["openedByHold"] && (bool)record["panelShownWhileOpen"] && !(bool)record["panelVisibleRightAfterDisable"] && record["plannedRightAfterDisable"].Type == JTokenType.Null
                && !(bool)disabled["gamepadModeOpen"] && !(bool)disabled["panelVisible"] && (string)disabled["currentLayer"] == "KingmakerFlight" && (string)disabled["gameLayerBound"] == "False"
                && !unloaded && (string)afterUnload["currentLayer"] == "KingmakerFlight" && (bool)afterUnload["layerHeld"] && !(bool)afterUnload["panelVisible"] && !(bool)released["panelVisible"]
                && (bool)released["ordinaryLayerCurrent"] && (string)released["gameLayerBound"] == "True" && !(bool)released["layerHeld"] && product.Active, record);
        }

        private Kingmaker.Game.ControllerModeType? gamepadModeBefore;

        /// <summary>Switches the isolated copy to the game's gamepad mode, restored at cleanup.</summary>
        private void EnterGamepadMode()
        {
            if (gamepadModeBefore.HasValue) return;
            gamepadModeBefore = Game.Instance.ControllerMode;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreControllerMode", () =>
            {
                if (Game.Instance.ControllerMode != gamepadModeBefore.Value) Game.Instance.ControllerMode = gamepadModeBefore.Value;
            }));
            Game.Instance.ControllerMode = Kingmaker.Game.ControllerModeType.Gamepad;
        }

        /// <summary>Grants the vanilla Red Wings feature (removed at cleanup) and returns its activatable ability.</summary>
        private ActivatableAbility GrantWings(UnitEntityData flyer)
        {
            ActivatableAbility existing = flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (existing != null) return existing;
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            Feature granted = feature == null ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility wings = granted == null ? null : flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (granted != null)
            {
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeGrantedWingsFeature", () =>
                {
                    if (wings != null && flyer.Descriptor.ActivatableAbilities.Enumerable.Contains(wings)) wings.IsOn = false;
                    flyer.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            return wings;
        }

        /// <summary>The readout shows exactly this one closed-state line (and at most Flight's own latest message besides).</summary>
        private static bool ReadoutIs(JObject state, string line) =>
            state?["readout"] is JArray lines && lines.Count(l => ((string)l).Contains("for Flight")) == 1 && lines.Any(l => (string)l == line);

        private static bool ReadoutMentions(JObject state, string fragment) =>
            state?["readout"] is JArray lines && lines.Any(l => ((string)l).Contains(fragment));

        /// <summary>
        /// Owner review of Sprint 06, proof 5: whatever closes flight mode leaves no full panel and no plan behind. Two
        /// forced closes, each with a height planned on the open panel (the Wings going away and Flight being disabled or
        /// unloaded, each while the open button is held, have their own stages):
        /// <list type="bullet">
        /// <item>a full-screen window: the inventory is opened by the game's own event; in the game's gamepad mode that
        /// event opened nothing (run 20261210T050505Z), so the full-screen game mode is then started directly, recorded
        /// as such. The mode must close and the panel and plan go; afterwards the mode is still closed, the one-line
        /// hint is back, and reopening shows no plan;</item>
        /// <item>a window that takes the controller without leaving ordinary play: an input layer pushed above Flight's
        /// own, which is how the game's controller windows and menus take the buttons (the harness's own layer: no
        /// particular game window is opened). The same must hold, the mode closing for that reason;</item>
        /// <item>a change of the flyer: both characters selected, on the ground, each with active Wings; the mode is
        /// opened (for whichever of the two the product chose, recorded) and a takeoff planned; then the other one takes
        /// off (harness), so the panel's character would change. The mode must close, the panel and the plan go, the
        /// planned takeoff must not have happened, and the hint must name the new flyer.</item>
        /// </list>
        /// Setup afterwards (harness): the flyer alone with Wings, back at 3 m.
        /// </summary>
        private IEnumerator ForcedClosesLeaveNothing(UnitEntityData flyer, UnitEntityData ally, JObject into)
        {
            var record = new JObject();
            into["forcedCloses"] = record;
            SelectOnly(flyer);
            yield return Seconds(0.5f);

            // A game window.
            var window = new JObject();
            record["window"] = window;
            yield return PadPress(flyer, "Open", window, "open");
            if (!LastPadPressReceived()) yield break;
            yield return PadPress(flyer, "DPadUp", window, "plan");
            if (!LastPadPressReceived()) yield break;
            JObject planned = (JObject)window["plan"]["after"];
            int handledBefore = product.GamepadHandled.Length;
            yield return OpenInventory(window, "window");
            if (Game.Instance.CurrentMode != GameModeType.FullScreenUi)
            {
                Game.Instance.StartMode(GameModeType.FullScreenUi);
                window["windowByGameModeOnly"] = true;
            }

            for (int frame = 0; frame < 5; frame++) yield return null;
            window["modeInWindow"] = Game.Instance.CurrentMode.ToString();
            JObject inWindow = HeldState(flyer);
            window["inWindow"] = inWindow;
            yield return Shot("08-window-no-panel");
            yield return CloseInventory(window, "windowClose");
            if (Game.Instance.CurrentMode == GameModeType.FullScreenUi) Game.Instance.StopMode(GameModeType.FullScreenUi);
            yield return Seconds(1.5f);
            window["modeAfterWindow"] = Game.Instance.CurrentMode.ToString();
            JObject afterWindow = HeldState(flyer);
            window["afterWindow"] = afterWindow;
            string[] closedBy = product.GamepadHandled.Skip(handledBefore).ToArray();
            window["handled"] = new JArray(closedBy);
            yield return PadPress(flyer, "Open", window, "reopen");
            JObject reopened = (JObject)window["reopen"]["after"];
            yield return PadPress(flyer, "Decline", window, "close");
            Check("gamepad: the game leaving ordinary play for a full-screen window while flight mode is open with a height planned closes the mode and leaves no panel and no plan; afterwards the mode is still closed with the one-line hint back, and reopening shows nothing planned",
                (bool)planned["visible"] && planned["planned"].Type == JTokenType.Float && (float)planned["planned"] > 3f && (string)window["modeInWindow"] == "FullScreenUi"
                && closedBy.Length == 1 && closedBy[0].StartsWith("closed: ", StringComparison.Ordinal)
                && !(bool)inWindow["gamepadModeOpen"] && !(bool)inWindow["panelVisible"] && inWindow["planned"].Type == JTokenType.Null && !(bool)inWindow["layerHeld"]
                && (string)window["modeAfterWindow"] != "FullScreenUi" && !(bool)afterWindow["gamepadModeOpen"] && !(bool)afterWindow["panelVisible"] && afterWindow["planned"].Type == JTokenType.Null
                && ReadoutIs(afterWindow, flyer.CharacterName + " flying at 3.0 m  (Hold D-pad right for Flight)")
                && (bool)reopened["visible"] && (bool)reopened["gamepadModeOpen"] && reopened["planned"].Type == JTokenType.Null && product.OwnedAltitude(flyer) == 3f && !product.GamepadModeOpen, window);

            // A window that takes the controller without leaving ordinary play.
            var layered = new JObject();
            record["windowLayer"] = layered;
            yield return PadPress(flyer, "Open", layered, "open");
            if (!LastPadPressReceived()) yield break;
            yield return PadPress(flyer, "DPadUp", layered, "plan");
            if (!LastPadPressReceived()) yield break;
            JObject plannedUnder = (JObject)layered["plan"]["after"];
            handledBefore = product.GamepadHandled.Length;
            var windowLayer = new InputLayer { ContextName = "FlightHarnessWindow" };
            IDisposable pushedWindow = null;
            Action removeWindowLayer = () =>
            {
                if (!GamePad.HasInstance) return;
                if (GamePad.Instance.Layers.Contains(windowLayer)) GamePad.Instance.PopLayer(windowLayer);
                if (GamePad.Instance.Layers.Contains(windowLayer)) pushedWindow?.Dispose();
            };
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeHarnessWindowLayer", removeWindowLayer));
            pushedWindow = GamePad.Instance.PushLayer(windowLayer);
            for (int frame = 0; frame < 5; frame++) yield return null;
            layered["gameModeUnderWindow"] = Game.Instance.CurrentMode.ToString();
            JObject under = HeldState(flyer);
            layered["underWindow"] = under;
            removeWindowLayer();
            yield return Seconds(1f);
            layered["windowLayerRemoved"] = !GamePad.Instance.Layers.Contains(windowLayer);
            JObject afterLayer = HeldState(flyer);
            layered["afterWindow"] = afterLayer;
            string[] layerClosedBy = product.GamepadHandled.Skip(handledBefore).ToArray();
            layered["handled"] = new JArray(layerClosedBy);
            yield return PadPress(flyer, "Open", layered, "reopen");
            JObject reopenedAfterLayer = (JObject)layered["reopen"]["after"];
            yield return PadPress(flyer, "Decline", layered, "close");
            Check("gamepad: a window that takes the controller's input without the game leaving ordinary play (an input layer pushed above Flight's) closes flight mode and leaves no panel and no plan; afterwards the mode is still closed with the one-line hint back, and reopening shows nothing planned",
                (bool)plannedUnder["visible"] && plannedUnder["planned"].Type == JTokenType.Float && (float)plannedUnder["planned"] > 3f && (string)layered["gameModeUnderWindow"] != "FullScreenUi"
                && layerClosedBy.Length == 1 && layerClosedBy[0] == "closed: a game window took the input"
                && !(bool)under["gamepadModeOpen"] && !(bool)under["panelVisible"] && under["planned"].Type == JTokenType.Null && (string)under["currentLayer"] == "FlightHarnessWindow" && !(bool)under["layerHeld"]
                && (bool)layered["windowLayerRemoved"] && !(bool)afterLayer["gamepadModeOpen"] && !(bool)afterLayer["panelVisible"] && afterLayer["planned"].Type == JTokenType.Null && (bool)afterLayer["ordinaryLayerCurrent"]
                && ReadoutIs(afterLayer, flyer.CharacterName + " flying at 3.0 m  (Hold D-pad right for Flight)")
                && (bool)reopenedAfterLayer["visible"] && (bool)reopenedAfterLayer["gamepadModeOpen"] && reopenedAfterLayer["planned"].Type == JTokenType.Null && product.OwnedAltitude(flyer) == 3f && !product.GamepadModeOpen, layered);

            // A change of the flyer.
            var change = new JObject();
            record["characterChange"] = change;
            change["landed"] = product.Command(flyer, "land");
            yield return Seconds(1f);
            ActivatableAbility allyWings = GrantWings(ally);
            if (allyWings != null) allyWings.IsOn = true;
            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            Game.Instance.UI.SelectionManager.SelectUnit(ally.View, false, true, false);
            yield return Seconds(1f);
            List<UnitEntityData> selected = Game.Instance.UI.SelectionManager.SelectedUnits.Where(u => u != null).ToList();
            change["selected"] = new JArray(selected.Select(u => u.CharacterName));
            bool bothReady = selected.Contains(flyer) && selected.Contains(ally) && product.ActiveFlightSource(flyer) != null && product.ActiveFlightSource(ally) != null
                && product.OwnedAltitude(flyer) == null && product.OwnedAltitude(ally) == null;
            change["bothSelectedGroundedWithWings"] = bothReady;
            change["hintBefore"] = new JArray(product.ReadoutLines());
            yield return PadPress(flyer, "Open", change, "open");
            string openedFor = product.PanelUnitId;
            UnitEntityData first = openedFor == flyer.UniqueId ? flyer : openedFor == ally.UniqueId ? ally : null;
            UnitEntityData other = first == flyer ? ally : flyer;
            change["openedFor"] = first?.CharacterName;
            yield return PadPress(flyer, "DPadUp", change, "plan");
            JObject plannedTakeoff = (JObject)change["plan"]["after"];
            handledBefore = product.GamepadHandled.Length;
            change["otherTakeoff"] = product.TryTakeOff(other, 3f);
            for (int frame = 0; frame < 5; frame++) yield return null;
            JObject changed = HeldState(flyer);
            change["afterChange"] = changed;
            string[] changeClosedBy = product.GamepadHandled.Skip(handledBefore).ToArray();
            change["handled"] = new JArray(changeClosedBy);
            change["firstAltitudeAfter"] = first == null ? null : product.OwnedAltitude(first);
            yield return Shot("09-character-changed-no-panel");
            Check("gamepad: when another selected character becomes the flyer while flight mode is open with a takeoff planned, the mode closes and leaves no panel and no plan, the planned takeoff has not happened, and the one-line hint names the new flyer",
                bothReady && first != null && (bool)plannedTakeoff["visible"] && plannedTakeoff["planned"].Type == JTokenType.Float && (string)change["otherTakeoff"] == null
                && changeClosedBy.Length == 1 && changeClosedBy[0] == "closed: the panel's character changed"
                && !(bool)changed["gamepadModeOpen"] && !(bool)changed["panelVisible"] && changed["planned"].Type == JTokenType.Null && !(bool)changed["layerHeld"]
                && product.OwnedAltitude(first) == null && product.OwnedAltitude(other) == 3f
                && ReadoutIs(changed, other.CharacterName + " flying at 3.0 m  (Hold D-pad right for Flight)"), change);

            // Setup again (harness, not input): the ally on the ground without Wings, the flyer alone at 3 m.
            if (product.OwnedAltitude(ally).HasValue) change["allyLanded"] = product.Command(ally, "land");
            yield return Seconds(1f);
            if (allyWings != null) allyWings.IsOn = false;
            yield return Seconds(1f);
            change["flyerBackTo3"] = product.OwnedAltitude(flyer).HasValue ? product.TrySetAltitude(flyer, 3f) : product.TryTakeOff(flyer, 3f);
            SelectOnly(flyer);
            Focus(flyer);
            yield return Seconds(1f);
            change["altitudeAfterSetup"] = product.OwnedAltitude(flyer);
        }

        /// <summary>
        /// Test only: counts, at the end of every frame (after Flight's own update), the frames on which the full panel
        /// and gamepad flight mode disagreed. The diagnostic option is off in this scenario, so the panel may be shown
        /// only while the mode is open, and a plan may exist only on a shown panel.
        /// </summary>
        private sealed class PanelModeWatch : MonoBehaviour
        {
            private Func<bool> panelVisible, modeOpen, planned;
            private int frames, framesModeOpen, shownClosed, openHidden, planHidden;
            private int firstShownClosedFrame = -1, startFrame;

            public void Begin(Func<bool> visible, Func<bool> open, Func<bool> plan)
            {
                panelVisible = visible;
                modeOpen = open;
                planned = plan;
                startFrame = Time.frameCount;
            }

            private void LateUpdate()
            {
                if (panelVisible == null) return;
                bool visible, open, plan;
                try
                {
                    visible = panelVisible();
                    open = modeOpen();
                    plan = planned();
                }
                catch (Exception)
                {
                    return;
                }

                frames++;
                if (open) framesModeOpen++;
                if (visible && !open)
                {
                    shownClosed++;
                    if (firstShownClosedFrame < 0) firstShownClosedFrame = Time.frameCount - startFrame;
                }

                if (open && !visible) openHidden++;
                if (plan && !visible) planHidden++;
            }

            public JObject Result() => new JObject
            {
                ["frames"] = frames, ["framesModeOpen"] = framesModeOpen, ["panelShownWithModeClosed"] = shownClosed, ["modeOpenWithoutPanel"] = openHidden,
                ["planKeptWithoutPanel"] = planHidden, ["firstFramePanelShownWithModeClosed"] = firstShownClosedFrame,
            };
        }

        /// <summary>The panel state with the gamepad mode and the game's current input layer.</summary>
        private JObject PadState(UnitEntityData flyer)
        {
            JObject state = PanelState(flyer);
            state["gamepadModeOpen"] = product.GamepadModeOpen;
            state["readout"] = new JArray(product.ReadoutLines());
            state["readoutLeft"] = product.ReadoutLeft;
            state["screenHeight"] = Screen.height;
            state["panelBuilt"] = product.PanelBuilt;
            state["controllerGamepad"] = Game.Instance.IsControllerGamepad;
            InputLayer current = GamePad.HasInstance ? GamePad.Instance.CurrentInputLayer : null;
            state["currentLayer"] = current?.ContextName;
            List<InputLayer> layers = GamePad.HasInstance ? GamePad.Instance.Layers : null;
            InputLayer gameLayer = layers != null && layers.Count > 0 ? layers[0] : null;
            state["ordinaryLayerCurrent"] = GamePad.HasInstance && current != null && (ReferenceEquals(current, GamePad.Instance.BaseLayer) || ReferenceEquals(current, gameLayer));
            state["gameLayer"] = gameLayer?.ContextName;
            object binded = gameLayer == null ? null : typeof(InputLayer).GetField("LayerBinded", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(gameLayer);
            state["gameLayerBound"] = binded?.GetType().GetProperty("Value")?.GetValue(binded, null)?.ToString();
            return state;
        }

        /// <summary>Joysticks Rewired sees (a physical gamepad), read by reflection.</summary>
        private static JToken PhysicalJoysticks()
        {
            try
            {
                Type reInput = Type.GetType("Rewired.ReInput, Rewired_Core", true);
                object controllers = reInput.GetProperty("controllers").GetValue(null, null);
                return (int)controllers.GetType().GetProperty("joystickCount").GetValue(controllers, null);
            }
            catch (Exception exception)
            {
                return exception.GetType().Name + ": " + exception.Message;
            }
        }

        /// <summary>
        /// One gamepad press: an injected Rewired action read of the button's game action, received only when Flight's
        /// gamepad mode recorded exactly that button from its poll ("gamepad: Button -> Action"). Without the injection the
        /// product's direct API exercise stands in, recorded as tier "api". Move orders and flyer movement are counted.
        /// </summary>
        private IEnumerator PadPress(UnitEntityData flyer, string button, JObject into, string label)
        {
            var record = new JObject { ["label"] = label, ["button"] = button, ["action"] = PadActions[button].ToString(), ["received"] = false, ["moveOrders"] = 0, ["moved"] = 0f };
            into[label] = record;
            padPresses.Add(record);
            int handledBefore = product.GamepadHandled.Length;
            int actionsBefore = product.PanelActions.Length;
            int ordersBefore = MoveOrderCounter.Count;
            Vector3 position = flyer.Position;
            int answeredBefore = VirtualPad.ReadsAnswered.TryGetValue((int)PadActions[button], out int a) ? a : 0;
            string source;
            if (padInjectionError == null)
            {
                record["tier"] = VirtualPad.Tier;
                source = "gamepad";
                if (button == "Open") yield return VirtualPad.Hold((int)PadActions[button], 0.75f);
                else yield return VirtualPad.Press((int)PadActions[button]);
            }
            else
            {
                record["tier"] = "api";
                source = "api";
                record["result"] = product.GamepadPress(button);
            }

            for (int frame = 0; frame < 6; frame++) yield return null;
            string[] handled = product.GamepadHandled;
            string[] fresh = handled.Length >= handledBefore ? handled.Skip(handledBefore).ToArray() : handled;
            string[] actions = product.PanelActions;
            record["handled"] = new JArray(fresh);
            record["newActions"] = new JArray(actions.Length >= actionsBefore ? actions.Skip(actionsBefore).ToArray() : actions);
            record["readsAnswered"] = (VirtualPad.ReadsAnswered.TryGetValue((int)PadActions[button], out int b) ? b : 0) - answeredBefore;
            record["received"] = fresh.Length == 1 && fresh[0].StartsWith(source + ": " + button + " -> ", StringComparison.Ordinal) && !fresh[0].Contains("-> None")
                && (source == "api" || (int)record["readsAnswered"] > 0);
            record["moveOrders"] = MoveOrderCounter.Count - ordersBefore;
            record["moved"] = new Vector2(flyer.Position.x - position.x, flyer.Position.z - position.z).magnitude;
            record["after"] = PadState(flyer);
        }

        private bool LastPadPressReceived()
        {
            JObject last = padPresses.LastOrDefault();
            bool received = last != null && (bool)last["received"];
            if (!received) Check("gamepad: every flight action was a gamepad press Flight's gamepad mode handled from its poll (tier recorded per press)", false, last);
            return received;
        }
    }
}
