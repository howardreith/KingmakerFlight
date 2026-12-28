using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 18 (A), `s18-climb-checks-open`: the same Fly checks for a climb by key as for an aimed climb, in both combat
    /// modes. Two Wings flyers, the pilot on, destination controls off, the harness's die fixed for Flight's own checks only
    /// (other d20s are the game's). Cells:
    /// <list type="bullet">
    /// <item>exploration: a climb key climbs at once (no check, unchanged);</item>
    /// <item>realtime offer: during real-time combat, with A flying an old level course, the first Page Up shows the DC 20
    /// climb, its chance, what a failure does and how to confirm, and changes nothing (no roll, the same height, the course
    /// still moving);</item>
    /// <item>realtime success: a second press within 5 s rolls once (a 20) and makes one timed climb;</item>
    /// <item>two selected: one press offers both flyers their own climb, the next confirms each once;</item>
    /// <item>realtime failure: with a 1 the climb is not made, one combat log line, and a further press is refused without a
    /// roll; B (second flyer) still climbs;</item>
    /// <item>lock to turn-based: A's real-time failure still refuses the key and the aimed climb on A's next turn-based turn,
    /// a descent (another maneuver) is allowed, and once that turn ends the first retry rolls and climbs;</item>
    /// <item>lock to real time: a turn-based failure refuses the key and the aimed climb right after switching to real time,
    /// survives 8 s of pause with no round counted, and the first retry after the round completes rolls and climbs.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator ClimbChecks(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "climb-checks", ["record"] = record });
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("climbChecks", () =>
            {
                Game.Instance.IsPaused = false;
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
                turnBased.CurrentValue = turnBasedBefore;
            }));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            record["diceInstalled"] = ForcedDice.Install(harmony);
            // Codex R5 (R1-F5): every move order the game dispatches, by executor, so an aimed click's fallback is seen.
            EnsureMoveOrderCounter();
            ForcedDice.Only = ForcedDice.FlightChecksOnly;
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            ActivatableAbility wingsB = GrantWingsAbility(b, DiagnoseWings[0][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            var armour = new JObject();
            record["unarmoured"] = armour;
            var armourB = new JObject();
            record["unarmouredB"] = armourB;
            Unarmour(a, armour);
            Unarmour(b, armourB);
            yield return Seconds(1f);
            record["pilotSwitch"] = product.SetPilot(true);
            // The injected Ctrl gesture reaches Flight through the destination input sample; the controls themselves stay off
            // (the keys are then direct orders, the Ctrl gesture still aims).
            StartDestinationInput();
            product.SetDestinationControls(false);
            // Lab control: the party AI would take an idle flyer into an attack on the enemy (Pro review R10), a move of the
            // game's that refuses height keys. The game's brain tick is skipped for the two flyers during the cell (their brains
            // stay active: an inactive brain makes the tick interrupt the unit's commands, base attempt 2, 20261227T144240Z).
            record["flyerAiHeld"] = AiHold.Install(harmony, a, b);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("flyerAi", () => AiHold.Uninstall(harmony)));
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            Focus(a);
            yield return Seconds(.5f);

            // 0 · Exploration: a climb key with the pilot on climbs at once (no offer, no roll).
            var explore = new JObject();
            record["exploration"] = explore;
            Outcome(a, "ascend", explore, "takeoff");
            yield return Seconds(1.5f);
            int[] e0 = ManeuverCounts();
            float? eh0 = product.OwnedAltitude(a);
            CommandOutcome eClimb = Outcome(a, "ascend", explore, "climb");
            yield return Seconds(1.5f);
            explore["rolled"] = ManeuverCounts()[0] - e0[0];
            explore["before"] = eh0;
            explore["after"] = product.OwnedAltitude(a);
            Check("climb checks exploration: out of combat a climb key with the pilot on climbs at once, with no offer and no roll",
                eh0.HasValue && eClimb != null && eClimb.Accepted && (int)explore["rolled"] == 0 && (product.OwnedAltitude(a) ?? 0f) > eh0.Value + .9f, explore);
            Select(b);
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            Outcome(b, "ascend", explore, "takeoffB");
            yield return Seconds(1.5f);
            Outcome(b, "ascend", explore, "climbB");
            yield return Seconds(1.5f);
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);

            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            // As s16-realtime-open, whose fight stays in real time: an acting melee enemy 5 m to the side (12 m let the fight end).
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 5f);
            const string setupName = "climb checks setup: two airborne Wings flyers, the pilot on, destination controls off, Flight's die fixed, real-time combat against an acting enemy";
            if (enemy == null || !(bool)record["diceInstalled"] || !product.OwnedAltitude(a).HasValue || !product.OwnedAltitude(b).HasValue)
            {
                Check(setupName, false, record);
                yield break;
            }
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            RaiseHitPoints(b);
            StartCombat(enemy, a);
            yield return SecondsRealtime(2f);
            Game.Instance.IsPaused = false;
            yield return Seconds(3f);
            record["combatAfter3s"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            record["modifierA"] = armour["flyModifierTotal"];
            record["modifierB"] = armourB["flyModifierTotal"];
            int? modA = (int?)armour["flyModifierTotal"], modB = (int?)armourB["flyModifierTotal"];
            bool ready = Game.Instance.Player.IsInCombat && !TurnBasedReady() && modA.HasValue && modA.Value >= 0 && modA.Value <= 8 && modB.HasValue && modB.Value >= 0 && modB.Value <= 8;
            Check(setupName + ", Fly modifiers 0 to +8", ready, record);
            if (!ready) yield break;

            // 1 · Real time: an old level course, then Page Up while it flies.
            var offer = new JObject();
            record["offer"] = offer;
            // The old course: an ordinary click with destination controls off, the game's own walk at the flyer's height (the
            // Ctrl aim did not start in real time with the controls off, base attempt 2).
            Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler>().OnClick(null, Node(home - forward * 9f), 0, false, false);
            yield return Seconds(.4f);
            Vector3 movingFrom = GroundOf(a);
            var oldWalk = a.Commands.Move;
            offer["oldWalk"] = oldWalk == null ? null : oldWalk.GetType().Name + (oldWalk.CreatedByPlayer ? " player" : "");
            int legsBefore = oldWalk != null && !oldWalk.IsFinished ? 1 : 0;
            int[] c0 = ManeuverCounts();
            float h0 = product.OwnedAltitude(a) ?? -1f;
            CommandOutcome first = Outcome(a, "ascend", offer, "firstPress");
            yield return Seconds(.4f);
            offer["legsBefore"] = legsBefore;
            offer["legsAfter"] = oldWalk != null && !oldWalk.IsFinished && ReferenceEquals(oldWalk, a.Commands.Move) ? 1 : 0;
            offer["movedAfterPress"] = (GroundOf(a) - movingFrom).To2D().magnitude;
            offer["rolled"] = ManeuverCounts()[0] - c0[0];
            offer["heightAfter"] = product.OwnedAltitude(a);
            offer["message"] = first?.Refusal ?? first?.Text;
            string firstText = first?.Refusal ?? "";
            Check("climb checks realtime offer: the first climb key in real-time combat shows the DC 20 climb, its chance, what a failure does and how to confirm, and changes nothing (no roll, the same height, the old course still flying)",
                first != null && first.Mode == "RealTime" && !first.Accepted && firstText.Contains("DC 20") && firstText.Contains("% to succeed") && firstText.Contains("Press again") && firstText.Contains("blocked")
                && (int)offer["rolled"] == 0 && Math.Abs((product.OwnedAltitude(a) ?? -1f) - h0) < .005f && legsBefore == 1 && (int)offer["legsAfter"] == 1 && (float)offer["movedAfterPress"] > .3f, offer);

            // 1b · Codex R1-F1: walk A replaced by walk B (an ordinary click at the same height and speed) between the presses.
            // The next press is a fresh offer (no roll) and B keeps walking; the press after that is B's own confirmation (2).
            var stale = new JObject();
            record["staleOffers"] = stale;
            Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler>().OnClick(null, Node(home + right * 6f), 0, false, false);
            yield return Seconds(.3f);
            var walkB = a.Commands.Move;
            stale["walkB"] = walkB == null ? null : walkB.GetType().Name + (ReferenceEquals(walkB, oldWalk) ? " (A)" : " (B)");
            int[] st0 = ManeuverCounts();
            CommandOutcome afterB = Outcome(a, "ascend", stale, "pressAfterB");
            yield return Seconds(.3f);
            stale["rolled"] = ManeuverCounts()[0] - st0[0];
            stale["bStillRunning"] = walkB != null && !walkB.IsFinished && ReferenceEquals(walkB, a.Commands.Move);
            stale["height"] = product.OwnedAltitude(a);
            Check("climb checks stale offer: after walk A is replaced by walk B between the presses, the next press offers again (no roll, no climb) and walk B keeps walking",
                walkB != null && !ReferenceEquals(walkB, oldWalk) && afterB != null && afterB.Mode == "RealTime" && !afterB.Accepted && (afterB.Refusal ?? "").Contains("Press again")
                && (int)stale["rolled"] == 0 && (bool)stale["bStillRunning"] && Math.Abs((product.OwnedAltitude(a) ?? -1f) - h0) < .005f, stale);

            // 2 · The second press within 5 s: one roll (a 20) and one timed climb.
            var success = new JObject();
            record["success"] = success;
            float s0 = product.OwnedAltitude(a) ?? -1f;
            ForcedDice.Queue(20);
            bool handled = product.KeyCommand("ascend");
            yield return null;
            float early = product.OwnedAltitude(a) ?? -1f;
            yield return Seconds(2.5f);
            int[] c1 = ManeuverCounts();
            success["keyHandled"] = handled;
            success["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            success["rolled"] = c1[0] - c0[0];
            success["confirmations"] = c1[2] - c0[2];
            success["heightNextFrame"] = early;
            success["heightAfter"] = product.OwnedAltitude(a);
            success["from"] = s0;
            success["lastCheck"] = product.PilotLastCheck;
            success["message"] = product.PlayerMessage;
            Check("climb checks realtime success: a second press within 5 s rolls once (a 20) and makes one climb on game time (not at once)",
                (bool)success["realTime"] && c1[0] - c0[0] == 1 && c1[2] - c0[2] == 1 && early < s0 + .5f && (product.OwnedAltitude(a) ?? 0f) > s0 + .9f && (product.PilotLastCheck ?? "").Contains("d20 20 "), success);

            // 3 · Two selected flyers: one press offers each its own climb, the next confirms each once (a single kept offer
            // let the second flyer's overwrite the first's).
            var both = new JObject();
            record["twoSelected"] = both;
            yield return HoldAt(a, 1.6f, both);
            Select(b);
            Game.Instance.UI.SelectionManager.UnselectUnit(a);
            yield return HoldAt(b, 1.6f, both);
            Select(a);
            Game.Instance.UI.SelectionManager.SelectUnit(b.View, false, true, false);
            yield return Frames(3);
            both["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            both["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            int[] t0 = ManeuverCounts();
            float ta = product.OwnedAltitude(a) ?? -1f, tb = product.OwnedAltitude(b) ?? -1f;
            product.KeyCommand("ascend");
            yield return Seconds(.3f);
            int[] t1 = ManeuverCounts();
            both["firstMessage"] = product.PlayerMessage;
            both["heightAfterFirstA"] = product.OwnedAltitude(a);
            both["heightAfterFirstB"] = product.OwnedAltitude(b);
            ForcedDice.Queue(20, 20);
            product.KeyCommand("ascend");
            yield return Seconds(2.5f);
            int[] t2 = ManeuverCounts();
            both["fromA"] = ta;
            both["fromB"] = tb;
            both["firstRolled"] = t1[0] - t0[0];
            both["secondRolled"] = t2[0] - t1[0];
            both["secondConfirmations"] = t2[2] - t1[2];
            both["heightA"] = product.OwnedAltitude(a);
            both["heightB"] = product.OwnedAltitude(b);
            both["message"] = product.PlayerMessage;
            // Codex R2 (R1-F5): each flyer's own offer is displayed, each with that flyer's own Fly modifier.
            string[] firstLines = ((string)both["firstMessage"] ?? "").Split('\n');
            bool OfferShown(UnitEntityData u) => firstLines.Count(l => l.StartsWith(u.CharacterName + ": cannot change altitude: climbing", StringComparison.Ordinal)
                && l.Contains("DC 20") && l.Contains("Press again") && l.Contains("Fly " + ((product.FlyModifierTotal(u) ?? 0) >= 0 ? "+" : "") + (product.FlyModifierTotal(u) ?? 0) + ",")) == 1;
            both["offerShownA"] = OfferShown(a);
            both["offerShownB"] = OfferShown(b);
            Check("climb checks two selected: with both flyers selected the first press offers each its own climb and changes nothing; the second confirms each flyer's own offer once (two rolls) and both climb",
                (int)both["selected"] == 2 && (bool)both["realTime"] && (bool)both["offerShownA"] && (bool)both["offerShownB"] && t1[0] == t0[0] && Math.Abs((float)both["heightAfterFirstA"] - ta) < .005f && Math.Abs((float)both["heightAfterFirstB"] - tb) < .005f
                && t2[0] - t1[0] == 2 && t2[2] - t1[2] == 2 && (product.OwnedAltitude(a) ?? 0f) > ta + .9f && (product.OwnedAltitude(b) ?? 0f) > tb + .9f, both);
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);

            // 3b · The flight panel in real time (A3): its note shows the climb's check, and its confirmation rolls it once.
            var panel = new JObject();
            record["panel"] = panel;
            yield return HoldAt(a, 1.6f, panel);
            product.DiagnosticPanel = true;
            yield return Seconds(.7f);
            float pFrom = product.OwnedAltitude(a) ?? -1f;
            panel["pressHigher"] = product.PanelPress("higher");
            yield return Seconds(.5f);
            panel["lines"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            int[] p0 = ManeuverCounts();
            ForcedDice.Queue(20);
            panel["confirm"] = product.PanelPress("confirm");
            yield return Seconds(2.5f);
            panel["rolled"] = ManeuverCounts()[0] - p0[0];
            panel["from"] = pFrom;
            panel["heightAfter"] = product.OwnedAltitude(a);
            panel["message"] = product.PlayerMessage;
            panel["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            product.DiagnosticPanel = false;
            string panelLines = string.Join(" | ", product.PanelLines ?? new string[0]) + " | " + string.Join(" | ", ((JArray)panel["lines"]).Select(t => (string)t).ToArray());
            Check("climb checks panel: in real-time combat the flight panel's planned climb shows its Fly check (DC 20) and its confirmation rolls it once and climbs",
                (bool)panel["realTime"] && (bool)panel["pressHigher"] && panelLines.Contains("Fly DC 20") && (int)panel["rolled"] == 1 && (product.OwnedAltitude(a) ?? 0f) > pFrom + .9f, panel);

            // 3c · Codex R2 (R1-F5): the original controller path in real time: gamepad flight mode opened by its own button, the
            // plan raised with the D-pad and confirmed with the controller's Confirm, through the product's own button reads.
            var pad = new JObject();
            record["controller"] = pad;
            pad["hook"] = VirtualPad.Install(harmony);
            // The game's controller mode for this cell only (s18-r2a: in mouse mode the flight mode button opens nothing).
            var modeBefore = Game.Instance.ControllerMode;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("climbControllerMode", () => Game.Instance.ControllerMode = modeBefore));
            Game.Instance.ControllerMode = Kingmaker.Game.ControllerModeType.Gamepad;
            yield return Frames(5);
            pad["controllerMode"] = Game.Instance.ControllerMode.ToString();
            yield return HoldAt(a, 1.6f, pad);
            float cFrom = product.OwnedAltitude(a) ?? -1f;
            // Codex R4 (R1-F5): the controller's input available and A the character its flight mode would open for.
            pad["gamepadAvailable"] = (bool?)product.Optional("GamepadAvailable") ?? false;
            pad["candidate"] = (string)product.Optional("PanelCandidate");
            if (!product.GamepadModeOpen) yield return VirtualPad.Hold(PadOpen, .8f);
            pad["open"] = product.GamepadModeOpen;
            yield return VirtualPad.Press(PadUp);
            yield return Frames(5);
            pad["planned"] = product.PanelPlannedAltitude;
            pad["lines"] = new JArray((product.PanelLines ?? new string[0]).Cast<object>().ToArray());
            int[] g0 = ManeuverCounts();
            ForcedDice.Queue(20);
            yield return VirtualPad.Press(PadOk);
            yield return Seconds(2.5f);
            pad["rolled"] = ManeuverCounts()[0] - g0[0];
            pad["from"] = cFrom;
            pad["heightAfter"] = product.OwnedAltitude(a);
            pad["message"] = product.PlayerMessage;
            pad["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
            yield return Frames(3);
            Game.Instance.ControllerMode = modeBefore;
            yield return Frames(5);
            string padLines = string.Join(" | ", ((JArray)pad["lines"]).Select(t => (string)t).ToArray());
            CheckWhen((bool)pad["gamepadAvailable"] && (string)pad["candidate"] == a.UniqueId && (bool)pad["open"] && pad["hook"].Type == JTokenType.Null,
                "the controller's input available, A its flight mode's character, and gamepad flight mode opened in real-time combat",
                "climb checks controller: in real-time combat the controller's flight mode shows the planned climb's Fly check (DC 20) and its Confirm rolls it once and climbs",
                () => (bool)pad["realTime"] && padLines.Contains("Fly DC 20") && (int)pad["rolled"] == 1 && ((float?)pad["heightAfter"] ?? 0f) > cFrom + .9f, pad);

            // 4 · A failure: a 1, no climb, one log line, a further press refused without a roll; B still climbs.
            var failure = new JObject();
            record["failure"] = failure;
            yield return HoldAt(a, 1.6f, failure);
            // At the start of a fresh real-time round (s18-c3: a round can genuinely complete during the switch that follows).
            int freshFrom = (int?)product.Optional("PilotRealTimeRounds") ?? 0;
            for (float w = 0f; w < 10f && ((int?)product.Optional("PilotRealTimeRounds") ?? 0) == freshFrom; w += Time.unscaledDeltaTime)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return null;
            }
            failure["freshRound"] = ((int?)product.Optional("PilotRealTimeRounds") ?? 0) > freshFrom;
            int logBefore = CombatLines().Length;
            int deliveredBefore = (int?)product.Optional("CombatLogDelivered") ?? 0;
            float f0 = product.OwnedAltitude(a) ?? -1f;
            Outcome(a, "ascend", failure, "offer");
            yield return Seconds(.2f);
            int[] c2 = ManeuverCounts();
            ForcedDice.Queue(1);
            product.KeyCommand("ascend");
            yield return Seconds(1f);
            int[] c3 = ManeuverCounts();
            string[] newLines = CombatLines().Skip(logBefore).ToArray();
            CommandOutcome again = Outcome(a, "ascend", failure, "again");
            yield return Seconds(.2f);
            int[] c4 = ManeuverCounts();
            failure["rolled"] = c3[0] - c2[0];
            failure["failed"] = c3[1] - c2[1];
            failure["heightAfter"] = product.OwnedAltitude(a);
            failure["from"] = f0;
            failure["logLines"] = new JArray(newLines.Cast<object>().ToArray());
            // Delivered to the game's own combat log (FlightCombatLog.Delivered counts lines handed to it), not only recorded.
            failure["delivered"] = ((int?)product.Optional("CombatLogDelivered") ?? 0) - deliveredBefore;
            failure["againRolled"] = c4[0] - c3[0];
            failure["againRefusal"] = again?.Refusal;
            failure["message"] = product.PlayerMessage;
            Check("climb checks realtime failure: with a 1 the climb is not made, one combat log line says so, and a further climb key is refused without a roll",
                c3[0] - c2[0] == 1 && c3[1] - c2[1] == 1 && Math.Abs((product.OwnedAltitude(a) ?? -1f) - f0) < .005f
                && newLines.Count(l => l.Contains("vertical climb")) == 1 && (int)failure["delivered"] >= 1 && again != null && again.Mode == "RealTime" && !again.Accepted && (again.Refusal ?? "").Contains("a failed steep climb cannot be tried again") && c4[0] == c3[0], failure);

            // 5 · The real-time failure carried into turn-based combat. A's flight is read before the switch (Codex R2, R1-F5).
            long flightA = product.FlightSerialOf(a);
            var toTurn = new JObject();
            record["lockToTurnBased"] = toTurn;
            turnBased.CurrentValue = true;
            var wait = new JArray();
            toTurn["wait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            toTurn["ownTurn"] = turn?.Unit == a;
            toTurn["clearsAtTurn"] = new JArray(((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Cast<object>().ToArray());
            if (turn?.Unit != a) { Check("climb checks lock to turn-based: A's turn-based turn after its real-time failure", false, toTurn); yield break; }
            Select(a);
            yield return Seconds(.5f);
            SetRemainingMetres(a, turn, 9f);
            toTurn["flightBeforeSwitch"] = flightA;
            toTurn["flightOnTurn"] = product.FlightSerialOf(a);
            int[] l0 = ManeuverCounts();
            CommandOutcome lockedKey = Outcome(a, "ascend", toTurn, "key");
            var aimed = new JObject();
            toTurn["aimed"] = aimed;
            yield return DestinationAim(a, GroundOf(a), 1f, aimed, "preview");
            // Codex R2 (R1-F5): the click itself is refused (its own message), starts no move and charges nothing.
            float aimedBalance = turn.GetRemainingTime(), aimedHeight = product.OwnedAltitude(a) ?? -1f;
            var aimedMove = a.Commands.Move;
            StillSampler.Begin(a);
            yield return DestinationCommit(GroundOf(a), aimed);
            yield return Frames(5);
            yield return WatchStill(a, aimedMove, aimed);
            aimed["still"] = StillSampler.Stop();
            aimed["balanceChange"] = turn.GetRemainingTime() - aimedBalance;
            aimed["heightChange"] = (product.OwnedAltitude(a) ?? -1f) - aimedHeight;
            aimed["moveStarted"] = a.Commands.Move != null && !ReferenceEquals(a.Commands.Move, aimedMove) && !a.Commands.Move.IsFinished;
            aimed["clickRefusal"] = (string)aimed["commit"]?["lastOrder"];
            int[] l1 = ManeuverCounts();
            CommandOutcome other = Outcome(a, "descend", toTurn, "descent");
            yield return Seconds(1.5f);
            toTurn["rolled"] = l1[0] - l0[0];
            toTurn["descended"] = other?.Accepted;
            toTurn["flight"] = flightA;
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            toTurn["nextTurn"] = next?.Unit == a && !ReferenceEquals(next, turn);
            bool retried = false;
            if (next?.Unit == a)
            {
                Select(a);
                yield return Seconds(.5f);
                SetRemainingMetres(a, next, 9f);
                float r0 = product.OwnedAltitude(a) ?? -1f;
                int[] l2 = ManeuverCounts();
                CommandOutcome retryOffer = Outcome(a, "ascend", toTurn, "retryOffer");
                ForcedDice.Queue(20);
                product.KeyCommand("ascend");
                yield return Seconds(2f);
                toTurn["retryRolled"] = ManeuverCounts()[0] - l2[0];
                toTurn["retryFrom"] = r0;
                toTurn["retryHeight"] = product.OwnedAltitude(a);
                toTurn["retryFlight"] = product.FlightSerialOf(a);
                retried = retryOffer != null && !retryOffer.Accepted && ManeuverCounts()[0] - l2[0] == 1 && (product.OwnedAltitude(a) ?? 0f) > r0 + .9f && product.FlightSerialOf(a) == flightA;
            }
            string aimedLabel = (string)aimed["preview"]?["label"] ?? "";
            Check("climb checks lock to turn-based: after A failed a climb in real time, on its next turn-based turn the climb key and the aimed climb are refused with no roll, a descent is allowed, and after that turn ends the first retry (same flight) rolls once and climbs",
                lockedKey != null && lockedKey.Mode == "TurnBased" && !lockedKey.Accepted && (lockedKey.Refusal ?? "").Contains("a failed steep climb") && aimedLabel.Contains("a failed steep climb")
                && (int?)aimed["commit"]?["committed"] == 0 && ((string)aimed["clickRefusal"] ?? "").Contains("cannot fly there: a failed steep climb")
                && ((string)aimed["clickRefusal"] ?? "").Contains("this turn") && (int?)aimed["commit"]?["refused"] == 1 && (int?)aimed["commit"]?["moveOrders"] == 0 && (bool)aimed["stillAfter"]
                && (int?)aimed["still"]?["moveOrders"] == 0 && ((float?)aimed["still"]?["drift"] ?? 1f) < .01f && ((int?)aimed["still"]?["frames"] ?? 0) > 10
                && !(bool)aimed["moveStarted"] && Math.Abs((float)aimed["balanceChange"]) < 1e-4f && Math.Abs((float)aimed["heightChange"]) < .001f
                && (long)toTurn["flightOnTurn"] == flightA && l1[0] == l0[0] && other != null && other.Accepted && retried, toTurn);

            // 6 · A turn-based failure carried into real time: refused at once, through 8 s of pause, until the round completes.
            var toReal = new JObject();
            record["lockToRealTime"] = toReal;
            if (next?.Unit == a)
            {
                yield return HoldAt(a, 1.6f, toReal, next);
                SetRemainingMetres(a, next, 9f);
                int[] m0 = ManeuverCounts();
                Outcome(a, "ascend", toReal, "offer");
                // Codex R3 (R1-F5): the failure itself moves nothing and charges nothing.
                float failBalance = next.GetRemainingTime(), failHeight = product.OwnedAltitude(a) ?? -1f;
                var failMove = a.Commands.Move;
                ForcedDice.Queue(1);
                product.KeyCommand("ascend");
                yield return Seconds(.5f);
                int[] m1 = ManeuverCounts();
                toReal["failRolled"] = m1[0] - m0[0];
                toReal["failFailed"] = m1[1] - m0[1];
                toReal["failBalanceChange"] = next.GetRemainingTime() - failBalance;
                toReal["failHeightChange"] = (product.OwnedAltitude(a) ?? -1f) - failHeight;
                toReal["failMoveStarted"] = a.Commands.Move != null && !ReferenceEquals(a.Commands.Move, failMove) && !a.Commands.Move.IsFinished;
                turnBased.CurrentValue = false;
                for (float w = 0f; w < 10f && TurnBasedReady(); w += .1f) yield return SecondsRealtime(.1f);
                Game.Instance.IsPaused = false;
                // Codex R3 (R1-F5): A alone selected again after the switch (s18-r3a: the game's change out of turn-based combat
                // left both selected a few frames on), re-selected until it holds, for up to a second.
                for (float w = 0f; w < 1f; w += Time.unscaledDeltaTime)
                {
                    Select(a);
                    Game.Instance.UI.SelectionManager.UnselectUnit(b);
                    yield return Frames(3);
                    var held = Game.Instance.UI.SelectionManager.SelectedUnits;
                    if (held.Count == 1 && held[0] == a) break;
                }
                toReal["selectedAtKey"] = string.Join("+", Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.UniqueId).ToArray());
                toReal["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
                // A's own real-time round as the switch leaves it (its clock stood still in turn-based combat).
                toReal["aRoundAtSwitch"] = product.PilotRoundOf(a);
                // Codex R2 (R1-F5): the game clock from the switch into real time to A's own clear (a round is 6 s of it).
                double gameAtSwitch = Game.Instance.TimeController.GameTime.TotalSeconds;
                toReal["flightAtSwitch"] = product.FlightSerialOf(a);
                toReal["clearsAtKey"] = new JArray(((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Cast<object>().ToArray());
                CommandOutcome rtKey = Outcome(a, "ascend", toReal, "key");
                var rtAimed = new JObject();
                toReal["aimed"] = rtAimed;
                // The aimed climb in real time with destination controls on for this attempt only (keys stay direct orders).
                product.SetDestinationControls(true);
                yield return DestinationAim(a, GroundOf(a), 1f, rtAimed, "preview");
                float rtAimHeight = product.OwnedAltitude(a) ?? -1f;
                var rtAimMove = a.Commands.Move;
                StillSampler.Begin(a);
                yield return DestinationCommit(GroundOf(a), rtAimed);
                yield return Frames(5);
                yield return WatchStill(a, rtAimMove, rtAimed);
                rtAimed["still"] = StillSampler.Stop();
                rtAimed["clickRefusal"] = (string)rtAimed["commit"]?["lastOrder"];
                rtAimed["moveStarted"] = a.Commands.Move != null && !ReferenceEquals(a.Commands.Move, rtAimMove) && !a.Commands.Move.IsFinished;
                rtAimed["heightChange"] = (product.OwnedAltitude(a) ?? -1f) - rtAimHeight;
                product.SetDestinationControls(false);
                int roundsBefore = (int?)product.Optional("PilotRealTimeRounds") ?? 0;
                // Codex R3 (R1-F5): a genuine pause: the game paused throughout, and A's round and the game clock standing still.
                toReal["aRoundBeforePause"] = product.PilotRoundOf(a);
                Game.Instance.IsPaused = true;
                int pauseSamples = 0, pausedSamples = 0;
                for (float w = 0f; w < 8f; w += .5f)
                {
                    yield return SecondsRealtime(.5f);
                    pauseSamples++;
                    if (Game.Instance.IsPaused) pausedSamples++;
                }
                toReal["pauseSamples"] = pauseSamples;
                toReal["pausedSamples"] = pausedSamples;
                toReal["aRoundAfterPause"] = product.PilotRoundOf(a);
                int roundsPaused = ((int?)product.Optional("PilotRealTimeRounds") ?? 0) - roundsBefore;
                Game.Instance.IsPaused = false;
                CommandOutcome afterPause = Outcome(a, "ascend", toReal, "afterPause");
                int[] m2 = ManeuverCounts();
                toReal["roundsWhilePaused"] = roundsPaused;
                toReal["rolledWhileLocked"] = m2[0] - m1[0];
                // A's lockout clears counted here, before B's climb (s18-c4: A's round could complete during it).
                int clearsBefore = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Count(l => l.Contains(" " + a.UniqueId + ":"));
                var control = new JObject();
                record["secondFlyer"] = control;
                Select(b);
                Game.Instance.UI.SelectionManager.UnselectUnit(a);
                yield return HoldAt(b, 1.6f, control);
                yield return Frames(3);
                float b0 = product.OwnedAltitude(b) ?? -1f;
                int[] d0 = ManeuverCounts();
                CommandOutcome bOffer = Outcome(b, "ascend", control, "offer");
                ForcedDice.Queue(20);
                // Codex R3 (R1-F5): A still locked as B confirms.
                control["aAtConfirm"] = product.PilotRoundOf(a);
                product.KeyCommand("ascend");
                yield return Seconds(2.5f);
                control["aAfterClimb"] = product.PilotRoundOf(a);
                control["rolled"] = ManeuverCounts()[0] - d0[0];
                control["from"] = b0;
                control["heightAfter"] = product.OwnedAltitude(b);
                Check("climb checks second flyer: while A is locked out, B's climb key is offered and confirmed with one roll, and B climbs",
                    bOffer != null && bOffer.Mode == "RealTime" && !bOffer.Accepted && (int)control["rolled"] == 1 && (product.OwnedAltitude(b) ?? 0f) > b0 + .9f, control);

                Select(a);
                Game.Instance.UI.SelectionManager.UnselectUnit(b);
                yield return Frames(3);
                toReal["aRoundBeforeClear"] = product.PilotRoundOf(a);

                // Until A's own lockout is cleared by a completed round (PilotRealTimeRounds also counts B's rounds).
                double gameStart = Game.Instance.TimeController.GameTime.TotalSeconds;
                bool cleared = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Count(l => l.Contains(" " + a.UniqueId + ":")) > clearsBefore;
                for (float w = 0f; w < 30f && !cleared; w += .1f)
                {
                    Game.Instance.IsPaused = false;
                    yield return SecondsRealtime(.1f);
                    cleared = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Count(l => l.Contains(" " + a.UniqueId + ":")) > clearsBefore;
                }
                toReal["roundCompleted"] = cleared && ((int?)product.Optional("PilotRealTimeRounds") ?? 0) > roundsBefore;
                toReal["clearsAtRetry"] = new JArray(((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Cast<object>().ToArray());
                toReal["gameSecondsToRound"] = Game.Instance.TimeController.GameTime.TotalSeconds - gameStart;
                toReal["gameSecondsSwitchToClear"] = Game.Instance.TimeController.GameTime.TotalSeconds - gameAtSwitch;
                // Codex R3 (R1-F5): A's clear at A's own round boundary: the game time the product logged for it, six seconds after
                // the start of the round A carried (read after B's climb, and no earlier than at the switch).
                string aClear = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).LastOrDefault(l => l.Contains(" " + a.UniqueId + ":"));
                var clearMatch = aClear == null ? null : System.Text.RegularExpressions.Regex.Match(aClear, @"game ([0-9.]+)\)$");
                double clearGame = clearMatch != null && clearMatch.Success ? double.Parse(clearMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1;
                double RoundStart(string reading)
                {
                    string[] parts = (reading ?? "").Split('|');
                    return parts.Length >= 2 && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double start) ? start : -1;
                }
                // The round A carried: the start in its last reading that still showed the lock (s18-r3a: the reading after B's climb
                // was already the next round's).
                bool StillLocked(string reading) => ((reading ?? "").Split('|').LastOrDefault() ?? "").Contains("steep climb");
                string lastLocked = new[] { (string)toReal["aRoundBeforeClear"], (string)control["aAfterClimb"], (string)control["aAtConfirm"], (string)toReal["aRoundAfterPause"], (string)toReal["aRoundAtSwitch"] }
                    .FirstOrDefault(StillLocked);
                double startAtSwitch = RoundStart((string)toReal["aRoundAtSwitch"]), startBeforeClear = RoundStart(lastLocked);
                toReal["lastLockedRound"] = lastLocked;
                toReal["clearGame"] = clearGame;
                toReal["roundStartAtSwitch"] = startAtSwitch;
                toReal["roundStartBeforeClear"] = startBeforeClear;
                bool LockedOut(string reading) => ((reading ?? "").Split('|').LastOrDefault() ?? "").Contains("steep climb");
                string RoundElapsed(string reading) => (reading ?? "").Split('|')[0];
                toReal["clockQualifies"] = clearGame > 0 && startBeforeClear > 0 && (startAtSwitch < 0 || startBeforeClear >= startAtSwitch - .001)
                    && clearGame >= startBeforeClear + 6.0 - .001 && clearGame <= startBeforeClear + 6.0 + .3;
                toReal["pauseGenuine"] = (int)toReal["pausedSamples"] == (int)toReal["pauseSamples"] && (int)toReal["pauseSamples"] >= 15
                    && RoundElapsed((string)toReal["aRoundBeforePause"]) == RoundElapsed((string)toReal["aRoundAfterPause"]);
                toReal["lockedAtBConfirm"] = LockedOut((string)control["aAtConfirm"]);
                yield return Frames(3);
                float q0 = product.OwnedAltitude(a) ?? -1f;
                int[] m3 = ManeuverCounts();
                CommandOutcome retry = Outcome(a, "ascend", toReal, "retryOffer");
                ForcedDice.Queue(20);
                product.KeyCommand("ascend");
                yield return Seconds(2.5f);
                toReal["retryRolled"] = ManeuverCounts()[0] - m3[0];
                toReal["retryFrom"] = q0;
                toReal["retryHeight"] = product.OwnedAltitude(a);
                toReal["retryFlight"] = product.FlightSerialOf(a);
                Check("climb checks lock to real time: after A failed a climb on its turn-based turn, in real time the climb key is refused with no roll, 8 s of pause count no round and keep the lock, and after A's round completes the first retry (same flight) rolls once and climbs",
                    m1[0] - m0[0] == 1 && m1[1] - m0[1] == 1 && (bool)toReal["realTime"] && rtKey != null && rtKey.Mode == "RealTime" && !rtKey.Accepted && (rtKey.Refusal ?? "").Contains("a failed steep climb")
                    && roundsPaused == 0 && afterPause != null && !afterPause.Accepted && (long)toReal["flightAtSwitch"] == flightA
                    && Math.Abs((float)toReal["failBalanceChange"]) < 1e-4f && Math.Abs((float)toReal["failHeightChange"]) < .001f && !(bool)toReal["failMoveStarted"]
                    && (string)toReal["selectedAtKey"] == a.UniqueId && (bool)toReal["clockQualifies"] && (bool)toReal["pauseGenuine"] && (bool)toReal["lockedAtBConfirm"]
                    && (afterPause.Refusal ?? "").Contains("a failed steep climb") && m2[0] == m1[0] && (bool)toReal["roundCompleted"]
                    && retry != null && !retry.Accepted && (int)toReal["retryRolled"] == 1 && (product.OwnedAltitude(a) ?? 0f) > q0 + .9f && product.FlightSerialOf(a) == flightA, toReal);
            }
            else Check("climb checks lock to real time: A's turn-based turn to fail on", false, toReal);
            // The aimed climb in real time, judged on its own (s18-c2: the real-time Ctrl aim did not become active, as the pace
            // cell's Ctrl pin was lost in Sprint 17): not shown unless the aim was shown.
            JObject aimedRt = (JObject)toReal["aimed"];
            bool aimedShown = aimedRt?["preview"]?["active"]?.Type == JTokenType.Boolean && (bool)aimedRt["preview"]["active"];
            CheckWhen(aimedShown, "the real-time aimed climb shown", "climb checks lock to real time aimed: during the same lock the aimed climb in real time is refused (its label names the failed steep climb), the click itself is refused, no move starts and nothing is committed",
                () => ((string)aimedRt["preview"]["label"] ?? "").Contains("a failed steep climb") && (int?)aimedRt["commit"]?["committed"] == 0
                    && ((string)aimedRt["clickRefusal"] ?? "").Contains("cannot fly there: a failed steep climb") && aimedRt["moveStarted"]?.Type == JTokenType.Boolean
                    && ((string)aimedRt["clickRefusal"] ?? "").Contains("round of combat time") && (int?)aimedRt["commit"]?["refused"] == 1 && (int?)aimedRt["commit"]?["moveOrders"] == 0
                    && aimedRt["stillAfter"]?.Type == JTokenType.Boolean && (bool)aimedRt["stillAfter"]
                    && (int?)aimedRt["still"]?["moveOrders"] == 0 && ((float?)aimedRt["still"]?["drift"] ?? 1f) < .01f && ((int?)aimedRt["still"]?["frames"] ?? 0) > 10
                    && !(bool)aimedRt["moveStarted"] && Math.Abs((float?)aimedRt["heightChange"] ?? 1f) < .001f, toReal);
            // 7 · Codex R1-F2: a fresh real-time lock (A fails at the start of a round), a climb planned on the panel while locked
            // (shown refused), a confirmation in the very frame the lock is seen cleared (not rolled: never shown allowed), then a
            // confirmation after an allowed frame (one roll, one climb).
            var panelLock = new JObject();
            record["panelAfterLock"] = panelLock;
            if (Game.Instance.Player.IsInCombat && !TurnBasedReady())
            {
                Select(a);
                Game.Instance.UI.SelectionManager.UnselectUnit(b);
                yield return HoldAt(a, 1.6f, panelLock);
                int fresh7 = (int?)product.Optional("PilotRealTimeRounds") ?? 0;
                for (float w = 0f; w < 10f && ((int?)product.Optional("PilotRealTimeRounds") ?? 0) == fresh7; w += Time.unscaledDeltaTime)
                {
                    if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                    yield return null;
                }
                int clears7 = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Count(l => l.Contains(" " + a.UniqueId + ":"));
                Outcome(a, "ascend", panelLock, "offer");
                ForcedDice.Queue(1);
                product.KeyCommand("ascend");
                yield return Seconds(.3f);
                panelLock["locked"] = ((string)Outcome(a, "ascend", panelLock, "lockedKey")?.Refusal ?? "").Contains("a failed steep climb");
                product.DiagnosticPanel = true;
                yield return Seconds(.3f);
                panelLock["planned"] = product.PanelPress("higher");
                yield return Seconds(.3f);
                panelLock["linesWhileLocked"] = new JArray(product.PanelLines.Cast<object>().ToArray());
                bool clear7 = false;
                for (float w = 0f; w < 30f && !clear7; w += Time.unscaledDeltaTime)
                {
                    if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                    yield return null;
                    clear7 = ((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Count(l => l.Contains(" " + a.UniqueId + ":")) > clears7;
                }
                int[] pl0 = ManeuverCounts();
                float plFrom = product.OwnedAltitude(a) ?? -1f;
                panelLock["cleared"] = clear7;
                panelLock["firstConfirm"] = clear7 && product.PanelPress("confirm");
                panelLock["firstMessage"] = product.PlayerMessage;
                panelLock["rolledFirst"] = ManeuverCounts()[0] - pl0[0];
                yield return Seconds(.4f);
                ForcedDice.Queue(20);
                panelLock["secondConfirm"] = product.PanelPress("confirm");
                yield return Seconds(2.5f);
                panelLock["rolledSecond"] = ManeuverCounts()[0] - pl0[0] - (int)panelLock["rolledFirst"];
                panelLock["from"] = plFrom;
                panelLock["height"] = product.OwnedAltitude(a);
                product.DiagnosticPanel = false;
            }
            Check("climb checks panel after lock: a climb planned on the panel during the lockout and confirmed in the frame the lock clears is not rolled (it was shown refused); a confirmation after an allowed frame rolls it once and climbs",
                panelLock["planned"]?.Type == JTokenType.Boolean && (bool)panelLock["planned"] && (bool)panelLock["locked"] && (bool)panelLock["cleared"]
                && (int)panelLock["rolledFirst"] == 0 && (int)panelLock["rolledSecond"] == 1 && (product.OwnedAltitude(a) ?? 0f) > (float)panelLock["from"] + .9f, panelLock);
            record["combatLog"] = new JArray(CombatLines().Cast<object>().ToArray());
            record["aiTicksSkipped"] = AiHold.Skipped;
            record["stoppingStepsFollowed"] = (int?)product.Optional("StoppingStepsFollowed");
            record["lockoutClears"] = new JArray(((string[])product.Optional("PilotLockoutClears") ?? new string[0]).Cast<object>().ToArray());
            record["verticalEnds"] = (string)product.Optional("LastVerticalEnd");
            record["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Cast<object>().ToArray());
            record["forced"] = new JArray(ForcedDice.Record.Cast<object>().ToArray());
        }

        // The two flyers' party AI held during the climb-checks cell (a harness prefix on AiBrainController.TickBrain).
        private static class AiHold
        {
            private static UnitEntityData[] held = new UnitEntityData[0];
            private static System.Reflection.MethodInfo patched;
            public static int Skipped;

            public static bool Install(Harmony12.HarmonyInstance harmony, params UnitEntityData[] units)
            {
                held = units;
                if (patched != null) return true;
                patched = typeof(Kingmaker.Controllers.Brain.AiBrainController).GetMethod("TickBrain", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (patched == null) return false;
                harmony.Patch(patched, new Harmony12.HarmonyMethod(typeof(AiHold).GetMethod(nameof(Prefix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)), null);
                return true;
            }

            public static void Uninstall(Harmony12.HarmonyInstance harmony)
            {
                if (patched != null) harmony.Unpatch(patched, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                patched = null;
                held = new UnitEntityData[0];
            }

            private static bool Prefix(UnitEntityData unit)
            {
                if (!held.Contains(unit)) return true;
                Skipped++;
                return false;
            }
        }

        // The pilot's counts with [0] and [1] limited to maneuver checks: the round-end hover checks and wing-hit checks also roll
        // (base attempt 2 counted Baron's round-end hover as a climb roll).
        private int[] ManeuverCounts()
        {
            int[] c = (int[])product.PilotCheckCounts.Clone();
            int[] wing = (int[])product.Optional("WingHitCounts") ?? new int[4];
            c[0] -= c[3] + wing[0];
            c[1] -= wing[1];
            return c;
        }

        private string[] CombatLines() => (string[])product.Optional("CombatLogRecent") ?? new string[0];

        // Brings the flyer to a height by key (descents need no check), so a later climb has room.
        // Codex R4 (R1-F5): for half a second after an aimed click, frame by frame: the flyer moves no more than 1 cm and no
        // command other than the one running before the click appears (a short fallback move that finished is caught).
        private IEnumerator WatchStill(UnitEntityData unit, UnitCommand before, JObject into)
        {
            Vector3 at = unit.Position;
            float drift = 0f;
            int others = 0;
            for (float w = 0f; w < .5f; w += Time.unscaledDeltaTime)
            {
                yield return null;
                drift = Math.Max(drift, (unit.Position - at).magnitude);
                var move = unit.Commands.Move;
                if (move != null && !ReferenceEquals(move, before)) others++;
            }
            into["driftAfter"] = drift;
            into["otherCommandFrames"] = others;
            into["stillAfter"] = drift < .01f && others == 0;
        }

        private IEnumerator HoldAt(UnitEntityData unit, float height, JObject into, TurnController turn = null)
        {
            for (int i = 0; i < 6 && (product.OwnedAltitude(unit) ?? 0f) > height + .05f; i++)
            {
                if (turn != null) SetRemainingMetres(unit, turn, 9f);
                Outcome(unit, "descend");
                yield return Seconds(1.2f);
            }
            into["heldAt"] = product.OwnedAltitude(unit);
        }
    }
}
