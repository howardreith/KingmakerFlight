using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UI.Log;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 A1/A2 (owner items 6 and 8), `s16-orders-open`: the owner's configuration (destination controls and the
    /// maneuverability pilot on) on an acting turn with ample movement. A level offer clicked after a small pointer wobble
    /// is carried out by that one click; a second straight click after arrival and a bend are each carried out once; a
    /// forced failed sharp turn spends nothing, leaves exactly one combat log line, is then refused without a roll and
    /// explained once, while a straight continuation still flies; the next turn allows the sharp turn again. Clicks are the
    /// game's resolved ground handler with an injected pointer and floor point (no physical mouse).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PlaytestOrders(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected pointer and floor point, resolved game ground click", ["pilot"] = true, ["destinations"] = true };
            stages.Add(new JObject { ["label"] = "orders", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("orders", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
            }));
            ActivatableAbility wings = null;
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r, w => wings = w);
            if (!sourced) { Check("orders setup: the flight source", false, record); yield break; }
            Select(a);
            yield return Frames(6);
            record["wingsSlot"] = wings != null ? EnsureWingsSlot(a, wings) : (JToken)"spell";
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            yield return Seconds(.5f);
            Unarmour(a, record);
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            record["pilotSwitch"] = product.SetPilot(true);
            product.SetDestinationControls(true);
            Focus(a);
            yield return Seconds(.5f);
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            // C1 · The game's own ground pointer for a walker and Flight's indicator for the flyer, at one camera pose.
            var compare = new JObject();
            record["markerCompare"] = compare;
            yield return PlaytestMarkerCompare(a, b, home + forward * 2.5f - right * 1.5f, home + forward * 2.5f + right * 1.5f, compare);
            Check("orders marker compare: a walker's game pointer and the flyer's indicator photographed at one camera pose", (bool?)compare["nativeVisible"] == true
                && (compare["flightClover"] as JArray)?.Count >= 6 && (float)compare["flightClover"][1] == 1f && (bool?)compare["flyerGroundPointer"] == false, compare);
            home = GroundOf(a);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, home + right * 8f);
            if (enemy == null) { Check("orders setup: native opponent", false, record); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            Select(a);
            yield return Seconds(.5f);
            record["setupState"] = new JObject { ["turnBased"] = TurnBasedReady(), ["actor"] = turn?.Unit?.CharacterName, ["pilot"] = product.PilotEnabled,
                ["destinations"] = product.DestinationControls, ["height"] = product.OwnedAltitude(a), ["inCombat"] = Game.Instance.Player.IsInCombat };
            bool ready = TurnBasedReady() && turn?.Unit == a && ReferenceEquals(CurrentTurn, turn) && product.PilotEnabled
                && product.DestinationControls && ReachedStep(a, .5f);
            Check("orders setup: " + PlaytestSourceName + " at 0.5 m on its own turn with pilot and destinations on", ready, record);
            if (!ready) yield break;

            var input = new DestinationSample();
            StartInjector();
            AimInjector.Destination = input;
            var clip = new ClipRecorder(720, .95f);
            ClipRecorder.CloseHoverTooltips();
            var orders = new JArray();
            record["orders"] = orders;
            float speed = product.FlightSpeedOf(a);
            Vector3 at = home;

            // 1 · A drawn level offer, then a click two pixels and four centimetres away (pointer wobble and the
            // mouse-down hit): one click, one order.
            Vector3 first = at + forward * 2.5f;
            var wobble = new JObject { ["case"] = "wobble" };
            orders.Add(wobble);
            yield return PlaytestOrder(a, turn, input, first, first + right * .04f, new Vector2(2f, 0f), speed, wobble, clip);
            bool wobbled = OrderOnce(wobble, 0);
            Check("orders wobble: a drawn level offer clicked after a 2 px wobble is carried out by that one click", wobbled, wobble);
            Check("orders marker: the accepted order shows the game's four-part indicator alone at its aerial endpoint, gone after arrival",
                CloverShown(wobble), wobble);
            at = GroundOf(a);

            // 2 · After the arrival, a straight click at a still pointer: carried out once.
            Vector3 second = at + forward * 2.5f;
            var again = new JObject { ["case"] = "after arrival" };
            orders.Add(again);
            yield return PlaytestOrder(a, turn, input, second, second, Vector2.zero, speed, again, clip);
            Check("orders again: a straight click after the arrival is carried out once in the same turn", OrderOnce(again, 0), again);
            at = GroundOf(a);

            // 3 · An affordable bend (a right angle, DC 15, the die fixed at 20): one roll, one combat log line, carried out.
            Vector3 bend = at + right * 2f;
            var turnRight = new JObject { ["case"] = "bend" };
            orders.Add(turnRight);
            yield return PlaytestOrder(a, turn, input, bend, bend, Vector2.zero, speed, turnRight, clip);
            Check("orders bend: an affordable sharp turn rolls once, logs once and is carried out once", OrderOnce(turnRight, 1)
                && (int?)turnRight["logged"] == 1 && ((string)turnRight["logLast"] ?? "").Contains("succeeded"), turnRight);
            // FINAL R3 (R1-F6): the price. The turn's debit is within the passage price rule's 0.35 m of the price shown before the
            // click, and that price holds the 5 ft sharp-turn fee on top of the move (an omitted fee, in the quote or in the debit,
            // fails: 1.524 m is more than the tolerance).
            Check("orders bend price: the sharp turn's debit matches its shown price, and the price includes the 5 ft sharp-turn fee",
                ChargedAsShown(turnRight) && ShownWithSharpFee(turnRight), turnRight);
            at = GroundOf(a);

            // 4 · The owner's 154° failure: the die fixed at 1. Nothing moves or is spent, one log line; the same turn again
            // is refused with no roll and explained once; a straight continuation still flies.
            ForcedDice.Always = 1;
            Vector3 back = at - right * 1.8f + forward * .88f; // 154° from the heading the bend left
            var failed = new JObject { ["case"] = "failed sharp turn" };
            orders.Add(failed);
            yield return PlaytestOrder(a, turn, input, back, back, Vector2.zero, speed, failed, clip);
            bool failedOk = (int?)failed["rolled"] == 1 && (int?)failed["committed"] == 0 && (int?)failed["logged"] == 1
                && ((string)failed["logLast"] ?? "").Contains("failed") && ((string)failed["logLast"] ?? "").Contains("No movement spent")
                && Math.Abs(((float?)failed["spent"] ?? 1f)) < .001f && ((float?)failed["moved"] ?? 1f) < .05f;
            Check("orders failed: a failed sharp turn spends nothing, moves nothing and leaves one combat log line", failedOk, failed);

            var retry = new JObject { ["case"] = "retry" };
            orders.Add(retry);
            yield return PlaytestOrder(a, turn, input, back + right * .1f, back + right * .1f, Vector2.zero, speed, retry, clip);
            var retry2 = new JObject { ["case"] = "retry again" };
            orders.Add(retry2);
            yield return PlaytestOrder(a, turn, input, back, back, Vector2.zero, speed, retry2, clip);
            bool refusedOk = (int?)retry["rolled"] == 0 && (int?)retry2["rolled"] == 0 && (int?)retry["committed"] == 0 && (int?)retry2["committed"] == 0
                && (int?)retry["logged"] + (int?)retry2["logged"] == 1 && ((string)retry["message"] ?? "").Contains("within 45° of your heading")
                && Math.Abs(((float?)retry["spent"] ?? 1f)) < .001f && Math.Abs(((float?)retry2["spent"] ?? 1f)) < .001f;
            Check("orders refused: the same maneuver again is refused without a roll, explains its alternatives and is logged once", refusedOk, new JArray(retry, retry2));

            ForcedDice.Always = 20;
            Vector3 straight = at + right * 2f;
            var onward = new JObject { ["case"] = "straight after failure" };
            orders.Add(onward);
            yield return PlaytestOrder(a, turn, input, straight, straight, Vector2.zero, speed, onward, clip);
            Check("orders onward: a straight continuation after the failure is carried out", OrderOnce(onward, 0), onward);

            // 5 · The next turn clears the failure: the sharp turn is offered and flown again.
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            Select(a);
            yield return Seconds(.5f);
            at = GroundOf(a);
            var cleared = new JObject { ["case"] = "next turn" };
            orders.Add(cleared);
            var opening = new JObject { ["case"] = "next turn opening" };
            orders.Add(opening);
            if (next != null && next.Unit == a)
            {
                // A turn's first order has a free heading: fly straight on first, then make the sharp turn.
                Vector3 ahead = at + right * 2f;
                yield return PlaytestOrder(a, next, input, ahead, ahead, Vector2.zero, speed, opening, clip);
                at = GroundOf(a);
                Vector3 left = at + forward * 2f;
                yield return PlaytestOrder(a, next, input, left, left, Vector2.zero, speed, cleared, clip);
            }
            Check("orders next turn: the sharp turn is available again and carried out once", next != null && OrderOnce(opening, 0) && OrderOnce(cleared, 1), new JArray(opening, cleared));

            AimInjector.Destination = null;
            record["combatLog"] = new JArray(((string[])product.Optional("CombatLogRecent") ?? new string[0]).Cast<object>().ToArray());
            record["combatChannel"] = new JArray(CombatChannel().Cast<object>().ToArray());
            record["delivered"] = (int?)product.Optional("CombatLogDelivered");
            var flightLines = ((string[])product.Optional("CombatLogRecent") ?? new string[0]).Where(l => l.Contains("· Fly ")).ToArray();
            // Each roll's line as often in the game's channel as Flight wrote it (two turns can roll an identical line).
            List<string> combat = CombatChannel();
            bool channel = flightLines.Length > 0 && flightLines.Distinct().All(l => combat.Count(m => m == l) == flightLines.Count(f => f == l));
            Check("orders log: every pilot roll is in the game's scrollable combat channel exactly once", channel
                && flightLines.Length == product.PilotCheckCounts[0], record);
            if (playtestSpell)
            {
                // On the spell (R1): a roll's tooltip carries the spell's own parts, its Good maneuverability and its caster-level bonus.
                string[] tips = (string[])product.Optional("CombatLogRecentTooltips") ?? new string[0];
                record["tooltips"] = new JArray(tips.Cast<object>().ToArray());
                Check("orders spell: a pilot roll's combat log breakdown names the spell's Good maneuverability and its caster-level bonus",
                    tips.Any(x => x.Contains("good +4") && x.Contains("Fly CL 5 (half) +2")), record);
            }
            yield return PlaytestLockout(a, next, input, right, forward, speed, record, clip);
            record["frames"] = clip.FrameCount;
            record["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "second-click.gif"));
            evidence.WriteJson("orders", record);
        }

        // Pro review R24 · a failed maneuver stays locked across a switch to real time: a sharp turn (154°) failed in turn-based
        // combat; in real time the same maneuver, given as a new order that turns a moving flyer, is refused with no roll until a
        // 6 s round of combat time completes, and taken after it.
        private IEnumerator PlaytestLockout(UnitEntityData a, TurnController turn, DestinationSample input, Vector3 right, Vector3 forward, float speed, JObject record, ClipRecorder clip)
        {
            var lockout = new JObject();
            record["lockout"] = lockout;
            // The scenario's input was given back after the log check: injected again for this cell.
            AimInjector.Destination = input;
            if (turn == null || turn.Unit != a || !ReferenceEquals(CurrentTurn, turn))
            {
                Check("orders lockout: a sharp turn failed in turn-based combat stays refused in real time until a 6 s round completes, then is taken", false, lockout);
                yield break;
            }
            // A fresh turn: its first order (free heading) straight along `forward`, then 154 degrees from it, the die at 1.
            yield return EndTurn(turn);
            TurnController fresh = null;
            yield return FlyerTurn(a, turn, t => fresh = t);
            Select(a);
            yield return Seconds(.5f);
            if (fresh == null || fresh.Unit != a) { Check("orders lockout: a sharp turn failed in turn-based combat stays refused in real time until a 6 s round completes, then is taken", false, lockout); yield break; }
            turn = fresh;
            Vector3 at = GroundOf(a);
            var straight = new JObject { ["case"] = "turn-based straight" };
            lockout["straight"] = straight;
            yield return PlaytestOrder(a, turn, input, at + forward * 1.5f, at + forward * 1.5f, Vector2.zero, speed, straight, clip);
            ForcedDice.Always = 1;
            at = GroundOf(a);
            Vector3 sharp = at - forward * 1.8f + right * .88f;
            var failed = new JObject { ["case"] = "turn-based sharp turn, failed" };
            lockout["failed"] = failed;
            yield return PlaytestOrder(a, turn, input, sharp, sharp, Vector2.zero, speed, failed, clip);
            ForcedDice.Always = 20;

            // To real time (the game's own setting), combat going on.
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
            for (float w = 0f; w < 10f && TurnBasedReady(); w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
            Game.Instance.IsPaused = false;
            yield return SecondsRealtime(1f);
            lockout["realTime"] = Game.Instance.Player.IsInCombat && !TurnBasedReady();
            // S17: the switch to real time selects the whole party again (final5 run 20261224T060323Z recorded two units
            // selected, and Flight took the clicks as a group order): the flyer alone, as a player would select it.
            lockout["selectedAfterSwitch"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            // R2-F8: selected as a player does, a click on the flyer through the game's own pointer at a point where its hit test
            // finds her; the selection manager's calls only as a labelled fallback.
            var selectTries = new JArray();
            lockout["selectTries"] = selectTries;
            if (UnitUnderPointer(a, out Vector2 selectAt, selectTries))
            {
                lockout["select"] = "player";
                yield return PlayerClickAt(selectAt, .2f, lockout);
            }
            else
            {
                lockout["select"] = "direct select (control): the flyer not under the game's pointer";
                foreach (var other in Game.Instance.UI.SelectionManager.SelectedUnits.Where(u => u != a).ToList())
                    Game.Instance.UI.SelectionManager.UnselectUnit(other);
                Select(a);
            }
            yield return SecondsRealtime(.3f);
            lockout["selectedForCell"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count;
            lockout["flyerAloneSelected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Count == 1 && Game.Instance.UI.SelectionManager.SelectedUnits[0] == a;
            int roundsBefore = (int?)product.Optional("PilotRealTimeRounds") ?? 0;

            var refused = new JObject { ["case"] = "real time: the same turn from a moving order" };
            lockout["refused"] = refused;
            yield return RealTimeTurnPair(a, right, forward, input, refused);
            lockout["roundsWhenRefused"] = ((int?)product.Optional("PilotRealTimeRounds") ?? 0) - roundsBefore;

            // A round of combat time completes.
            int roundsNow = (int?)product.Optional("PilotRealTimeRounds") ?? 0;
            for (float w = 0f; w < 12f && ((int?)product.Optional("PilotRealTimeRounds") ?? 0) == roundsNow; w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
            lockout["roundCompleted"] = ((int?)product.Optional("PilotRealTimeRounds") ?? 0) > roundsNow;
            yield return SecondsRealtime(.5f);

            var taken = new JObject { ["case"] = "real time: the same turn after the round" };
            lockout["taken"] = taken;
            yield return RealTimeTurnPair(a, right, forward, input, taken);
            SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
            AimInjector.Destination = null;
            string refusal = (string)refused["message"] ?? "";
            // Codex round 3 (R2-F8): the verdict needs the player's selection of the flyer alone. The cell's orders are the lab's
            // direct ground clicks (a control of Flight's rule, not of the player's input), recorded as such.
            lockout["orderInput"] = "the lab's direct ground clicks";
            CheckWhen((string)lockout["select"] == "player" && (bool)lockout["flyerAloneSelected"], "the flyer alone selected through the game's pointer",
                "orders lockout: a sharp turn failed in turn-based combat stays refused in real time until a 6 s round completes, then is taken", () =>
                (int?)failed["rolled"] == 1 && (int?)failed["committed"] == 0 && (bool)lockout["realTime"]
                && (int?)refused["turnCommitted"] == 0 && (int?)refused["turnRolled"] == 0 && refusal.Contains("within 45°")
                && (int)lockout["roundsWhenRefused"] == 0 && (bool)lockout["roundCompleted"]
                && (int?)taken["turnCommitted"] == 1 && (int?)taken["turnRolled"] == 1, lockout);
        }

        // In real time: a straight order along `forward`, and 0.6 s into it, a new order 154° from its heading. Records the second order's
        // commit, its rolls and the message.
        private IEnumerator RealTimeTurnPair(UnitEntityData a, Vector3 right, Vector3 forward, DestinationSample input, JObject row)
        {
            var first = new JObject();
            row["first"] = first;
            // s17-h7 (20261225T104607Z): a 4 m order had arrived by the turn's click, so the turn was given from rest (no roll,
            // no refusal). The first order is 10 m.
            yield return PlaytestRealTimeClick(a, GroundOf(a) + forward * 10f, first, input);
            Vector3 moving = GroundOf(a);
            for (float w = 0f; w < .6f; w += .05f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.05f); }
            int rolled = product.PilotCheckCounts[0];
            var second = new JObject();
            row["second"] = second;
            Vector3 at = GroundOf(a);
            // s17-h8 (20261225T121831Z): the first order's route bent (three points), so a turn aimed from `forward` was within
            // 45 degrees of the flyer's real heading and took no roll. The turn is aimed from the heading measured over the
            // 0.6 s (`forward` if it moved under 0.2 m).
            Vector3 heading = (at - moving).To2D().To3D();
            second["headingMoved"] = heading.magnitude;
            second["headingOff"] = heading.magnitude < .2f ? 0f : Vector3.Angle(heading, forward);
            if (heading.magnitude >= .2f)
            {
                forward = heading.normalized;
                right = Vector3.Cross(Vector3.up, forward);
            }
            // S17 (s17-b 20261224T093242Z): the click came while the preview was still finding its route, and an order with a
            // check asks for one more click. The pointer rests on the turn until the preview has decided (as a player sees
            // it), the preview's own refusal is what the player reads, and a "click again" is answered once.
            Vector3 turnPoint = at - forward * 1.8f + right * .88f;
            if (Physics.Raycast(turnPoint + Vector3.up * 3f, Vector3.down, out RaycastHit turnHit, 6f, NativeProbe.GroundMask)) turnPoint = turnHit.point;
            Vector3 turnScreen = Game.GetCamera().WorldToScreenPoint(turnPoint);
            input.X = turnScreen.x;
            input.Y = turnScreen.y;
            input.Ground = turnPoint;
            // Continuation 2 (R48): in real time the product finds the route only at the click (no speculative preview while the
            // first order moves), so the frozen passes waited the whole 1.5 s for a price that never came, the first order
            // arrived, and the turn was given from rest. The pointer rests 0.3 s, as a player aiming at the turn does.
            for (float w = 0f; w < .3f; w += .05f)
            {
                string last = (product.AimTrace ?? new string[0]).LastOrDefault() ?? "";
                if (last.Contains("drawn allowed") || last.Contains("drawn refused")) break;
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.05f);
            }
            second["drawnAllowed"] = product.AimAllowed;
            second["drawnLabel"] = product.AimLabel;
            second["firstMoving"] = product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true;
            yield return PlaytestRealTimeClick(a, turnPoint, second, input);
            if ((int)second["committed"] == 0 && ((string)second["message"] ?? "").Contains("click again"))
            {
                second["clickedAgain"] = true;
                yield return PlaytestRealTimeClick(a, turnPoint, second, input);
            }
            row["turnCommitted"] = (int)second["committed"];
            row["turnRolled"] = product.PilotCheckCounts[0] - rolled;
            row["message"] = (string)second["message"] + " | " + (string)second["drawnLabel"];
            for (float w = 0f; w < 6f && product.AimLegCount > 0; w += .1f) { Game.Instance.IsPaused = false; yield return SecondsRealtime(.1f); }
        }

        // An order offered at `drawn` (pointer still for 0.7 s), then clicked at `clicked` with the pointer moved by
        // `wobble` pixels. Records commit, roll, log, spend and movement deltas.
        private IEnumerator PlaytestOrder(UnitEntityData a, TurnController turn, DestinationSample input, Vector3 drawn, Vector3 clicked,
            Vector2 wobble, float speed, JObject row, ClipRecorder clip)
        {
            drawn.y = FloorAt(drawn, GroundOf(a).y);
            clicked.y = FloorAt(clicked, GroundOf(a).y);
            Camera camera = Game.GetCamera();
            Vector3 screen = camera != null ? camera.WorldToScreenPoint(drawn) : new Vector3(Screen.width * .5f, Screen.height * .45f, 1f);
            input.X = screen.x;
            input.Y = screen.y;
            input.Ground = drawn;
            int committed = product.AimOrdersCommitted, rolled = product.PilotCheckCounts[0];
            int logged = (int?)product.Optional("CombatLogWritten") ?? 0;
            float before = turn.GetRemainingTime();
            Vector3 start = a.Position;
            yield return clip.Record(.7f);
            row["drawnAllowed"] = product.AimAllowed;
            row["drawnLabel"] = product.AimLabel;
            row["drawnCost"] = product.AimCostMetres;
            input.X += wobble.x;
            input.Y += wobble.y;
            input.Ground = clicked;
            yield return Frames(2);
            var prompts = new JArray();
            row["prompts"] = prompts;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, clicked, 0, false, false);
            float until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until && product.AimOrdersCommitted == committed)
            {
                yield return null;
                string message = product.PlayerMessage ?? "";
                if (message.Contains("click again") && !prompts.Any(p => (string)p == message)) prompts.Add(message);
                if (product.PilotCheckCounts[0] != rolled && product.AimOrdersCommitted == committed && product.AimLegCount == 0 && Time.realtimeSinceStartup > until - 1.5f) break;
            }
            row["message"] = product.PlayerMessage;
            row["committed"] = product.AimOrdersCommitted - committed;
            row["rolled"] = product.PilotCheckCounts[0] - rolled;
            if (product.AimOrdersCommitted != committed)
            {
                // The confirmation as drawn a moment into the order: the game's indicator, no line ring, no floor pointer.
                yield return Seconds(.3f);
                row["clover"] = Floats((float[])product.Optional("OrderCloverLive"));
                row["lines"] = Floats(product.AimOrderMarkerLive);
                row["endpoint"] = Floats((float[])product.Optional("AimOrderMarker"));
                row["groundPointer"] = NativePointerVisible(a);
                if (row["case"]?.ToString() == "wobble") evidence.Shot("order-clover");
                float end = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < end && (product.AimLegCount > 0 || a.View?.AgentASP?.IsReallyMoving == true))
                {
                    yield return new WaitForEndOfFrame();
                    yield return clip.Capture();
                }
                yield return Frames(6);
            }
            row["arrived"] = product.AimLegCount == 0;
            row["cloverAfter"] = Floats((float[])product.Optional("OrderCloverLive"));
            row["balanceBefore"] = before * speed;
            row["balanceAfter"] = turn.GetRemainingTime() * speed;
            row["spent"] = (before - turn.GetRemainingTime()) * speed;
            row["moved"] = (a.Position - start).magnitude;
            int written = (int?)product.Optional("CombatLogWritten") ?? 0;
            row["logged"] = written - logged;
            string[] recent = (string[])product.Optional("CombatLogRecent") ?? new string[0];
            row["logLast"] = written > logged && recent.Length > 0 ? recent[recent.Length - 1] : null;
            row["lastOrder"] = product.AimLastOrder;
            row["sameTurn"] = ReferenceEquals(turn, CurrentTurn);
        }

        private static JArray Floats(float[] values) => values == null ? null : new JArray(values.Cast<object>().ToArray());

        // Whether the game's own floor pointer for this unit is visible (it must not be under an aerial order).
        private static bool NativePointerVisible(UnitEntityData unit) =>
            Kingmaker.UI.ClickPointerManager.Instance != null && Kingmaker.UI.ClickPointerManager.Instance.UnitMarks.TryGetValue(unit, out var pointer)
            && pointer != null && pointer.IsVisible;

        // The game's indicator at the order's aerial endpoint while it runs, alone, and gone after the arrival.
        private static bool CloverShown(JObject row)
        {
            var clover = row["clover"] as JArray;
            var lines = row["lines"] as JArray;
            var endpoint = row["endpoint"] as JArray;
            var after = row["cloverAfter"] as JArray;
            if (clover == null || clover.Count < 6 || endpoint == null || endpoint.Count < 3) return false;
            float dx = (float)clover[2] - (float)endpoint[0], dy = (float)clover[3] - (float)endpoint[1], dz = (float)clover[4] - (float)endpoint[2];
            return (float)clover[0] >= 2 && (float)clover[1] == 1f && dx * dx + dy * dy + dz * dz < .0004f && (float)clover[5] > .5f
                && (lines == null || ((float)lines[0] == 0f && (float)lines[1] == 0f && (float)lines[2] == 0f))
                && (bool?)row["groundPointer"] == false && after != null && (float)after[1] == 0f;
        }

        // FINAL R3 (R1-F6): the passage price rule (PlaytestPassageTurnScenario: |spent - quoted| <= 0.35 m) on the shown price.
        private const float PriceTolerance = .35f;
        private const float SharpTurnFeeMetres = 5f * .3048f;

        private static bool ChargedAsShown(JObject row)
        {
            float? spent = (float?)row["spent"], shown = (float?)row["drawnCost"];
            return spent.HasValue && shown.HasValue && shown.Value > 0f && Math.Abs(spent.Value - shown.Value) <= PriceTolerance;
        }

        // The shown price is at least the distance moved plus the sharp-turn fee, less the tolerance.
        private static bool ShownWithSharpFee(JObject row)
        {
            float? shown = (float?)row["drawnCost"], moved = (float?)row["moved"];
            return shown.HasValue && moved.HasValue && shown.Value >= moved.Value + SharpTurnFeeMetres - PriceTolerance;
        }

        // Carried out by exactly one click, with no request to click again, the expected rolls and a real, paid move.
        private static bool OrderOnce(JObject row, int rolls) =>
            (int?)row["committed"] == 1 && ((JArray)row["prompts"])?.Count == 0 && (int?)row["rolled"] == rolls && (bool?)row["arrived"] == true
            && (bool?)row["sameTurn"] == true && ((float?)row["spent"] ?? 0f) > .05f && ((float?)row["moved"] ?? 0f) > .5f;

        // Out of combat: the walker is sent by the game's own ground click (its pointer appears), then the flyer by Flight's.
        private IEnumerator PlaytestMarkerCompare(UnitEntityData flyer, UnitEntityData walker, Vector3 walkTo, Vector3 flyTo, JObject row)
        {
            walkTo.y = FloorAt(walkTo, GroundOf(flyer).y);
            flyTo.y = FloorAt(flyTo, GroundOf(flyer).y);
            Vector3 middle = (walkTo + flyTo) * .5f;
            Focus(flyer);
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(middle);
            yield return Frames(10);
            AimInjector.Destination = null;
            Select(walker);
            Game.Instance.UI.SelectionManager.UnselectUnit(flyer);
            yield return Frames(4);
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, walkTo, 0, false, false);
            yield return Seconds(.35f);
            row["nativeVisible"] = NativePointerVisible(walker);
            evidence.Shot("marker-native-ground");
            yield return Seconds(2f);
            Select(flyer);
            Game.Instance.UI.SelectionManager.UnselectUnit(walker);
            yield return Frames(4);
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(middle);
            yield return Frames(6);
            var input = new DestinationSample();
            StartInjector();
            AimInjector.Destination = input;
            Camera camera = Game.GetCamera();
            Vector3 screen = camera.WorldToScreenPoint(flyTo);
            input.X = screen.x;
            input.Y = screen.y;
            input.Ground = flyTo;
            yield return Seconds(.4f);
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, flyTo, 0, false, false);
            yield return Seconds(.35f);
            row["flightClover"] = Floats((float[])product.Optional("OrderCloverLive"));
            row["cloverPieces"] = new JArray(((string[])product.Optional("OrderCloverDescribe") ?? new string[0]).Cast<object>().ToArray());
            row["flightLines"] = Floats(product.AimOrderMarkerLive);
            row["flyerGroundPointer"] = NativePointerVisible(flyer);
            evidence.Shot("marker-flight-aerial");
            yield return PlaytestSettle(flyer, 6f);
            AimInjector.Destination = null;
        }

        // The floor the game's pointer would hit at this point (the product's ground mask), or the fallback height.
        private static float FloorAt(Vector3 point, float fallback) =>
            Physics.Raycast(new Vector3(point.x, fallback + 3f, point.z), Vector3.down, out RaycastHit hit, 6f, 2097409) ? hit.point.y : fallback;

        // The game's own combat channel of the battle log, as its view holds it.
        private static List<string> CombatChannel()
        {
            var lines = new List<string>();
            try
            {
                FieldInfo field = typeof(BattleLogView).GetField("m_LogDataList", BindingFlags.NonPublic | BindingFlags.Static);
                var data = field?.GetValue(null) as LogDataManager;
                if (data == null) return lines;
                foreach (LogItemData item in data.GetChannelData((int)LogChannel.Combat)) if (item?.Msg != null) lines.Add(item.Msg);
            }
            catch (Exception) { }
            return lines;
        }
    }
}
