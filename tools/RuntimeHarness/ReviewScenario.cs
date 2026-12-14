using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07 owner review ("s07-review", run as "s07-review-open"): the correction round's native evidence, with the
    /// maneuverability pilot on, A (Red Wings, unarmoured: Fly +2) and B (Red Wings) both flying in native turn-based
    /// combat. Dice are the game's own unless a case fixes one (ForcedDice, harness only, every forced value recorded).
    /// <list type="bullet">
    /// <item>The normal readout (diagnostic panel off) shows the acting flyer's end-of-turn risk.</item>
    /// <item>Repeated game move orders on a fresh stationary turn are refused before they start: no movement, no charge,
    /// no heading, no travel, still a hover check. A five-foot step (the turn's step mode) goes through and counts.</item>
    /// <item>A natural obstacle route (searched for around the flyer): Stop before its first interior turn charges no bend
    /// and leaves the bend history; flown in full it charges its bends within its displayed total.</item>
    /// <item>Exact and insufficient budgets under the pilot's cost.</item>
    /// <item>A failed roll, then a second click under the same Ctrl press: one roll, no game command, no new aim.</item>
    /// <item>Page Up confirmed after the Fly modifier fell: shown again, not rolled.</item>
    /// <item>One unforced roll, with its own result.</item>
    /// <item>B's turn: its own readout line and end-of-turn check; A untouched.</item>
    /// <item>A panel climb planned in one turn and confirmed in the next at the same height: refused once, then rolled.</item>
    /// <item>An automatic end after the last action: the check is settled, the next actor's budget is its own.</item>
    /// <item>A turn ending while a Ctrl aim is shown, with a failed hover check: the roll stays readable over the release.</item>
    /// <item>B's Wings lost inside the end of its turn: no roll, no pilot message, the source-lost landing.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Review(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "review", ["review"] = record });
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            ActivatableAbility wingsB = GrantWingsAbility(b, DiagnoseWings[0][2], "B");
            if (wingsB != null && !wingsB.IsOn) wingsB.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landReviewParticipants", () => LandIfHeld(a, b)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilotOff", () => { LandIfHeld(a, b); product.SetPilot(false); product.DiagnosticPanel = false; }));
            yield return Seconds(1f);
            Unarmour(a, record);
            var bArmour = new JObject();
            Unarmour(b, bArmour);
            record["bArmour"] = bArmour;
            product.DiagnosticPanel = false;
            // The switch first, with everyone on the ground (it is refused with anyone airborne).
            string pilotOn = product.SetPilot(true) ?? "ok";
            record["pilotOn"] = pilotOn;
            Select(b);
            yield return Seconds(0.3f);
            CommandOutcome bTakeoff = Outcome(b, "ascend", record, "bTakeoff");
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 8f);
            const string setupName = "review setup: the pilot on, A at 3.0 m and B at 0.5 m on Red Wings, native turn-based combat on A's turn";
            if (enemy == null || takeoff == null || !takeoff.Accepted || bTakeoff == null || !bTakeoff.Accepted || !ClimbedToStageAltitude(setup) || pilotOn != "ok")
            {
                Check(setupName, false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            RaiseHitPoints(b);
            // While waiting for turns, everyone's end-of-turn checks succeed (the cases fix their own dice).
            ForcedDice.Always = 20;
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            ForcedDice.Always = null;
            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.OwnedAltitude(b).HasValue && (int?)record["flyModifierTotal"] == 2, record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            float speed = a.CurrentSpeedMps;

            // 1. The normal readout, the panel hidden.
            var readout = new JObject { ["lines"] = new JArray(product.ReadoutLines().Cast<object>().ToArray()), ["panelVisible"] = product.PanelVisible };
            record["readout"] = readout;
            Check("review readout: with the diagnostic panel off the normal readout names the acting flyer's end-of-turn risk (Hover · DC 15 · 40% to stay up · failure lands here)",
                !(bool)readout["panelVisible"] && ((JArray)readout["lines"]).Any(l => ((string)l).Contains("Hover · DC 15 · 40% to stay up · failure lands here")), readout);

            // 2. Repeated game move orders on a fresh stationary turn.
            var invalid = new JObject();
            record["nativeClicks"] = invalid;
            int[] g0 = product.PilotGuardCounts;
            int stopped0 = product.PilotNativeMovesStopped;
            Vector3 from0 = a.Position;
            float rem0 = turn.GetRemainingTime() * speed;
            for (int i = 0; i < 3; i++)
            {
                a.Commands.Run(new UnitMoveTo(Node(GroundOf(a) + (i % 2 == 0 ? right : -right) * 3f), 0.3f));
                yield return Seconds(0.4f);
            }

            float[] travelAfterClicks = product.TravelOf(a);
            invalid["refused"] = product.PilotGuardCounts[0] - g0[0];
            invalid["stopped"] = product.PilotNativeMovesStopped - stopped0;
            invalid["movedMetres"] = (a.Position - from0).To2D().magnitude;
            invalid["spentMetres"] = rem0 - turn.GetRemainingTime() * speed;
            invalid["travel"] = travelAfterClicks == null ? null : new JArray(travelAfterClicks.Cast<object>().ToArray());
            invalid["sustain"] = product.SustainOf(a);
            invalid["message"] = product.PlayerMessage;
            Check("review native: three game move orders on a fresh stationary turn are each refused before they start: no movement, no movement charge, no travel credit, no heading, still a hover check",
                (int)invalid["refused"] == 3 && (int)invalid["stopped"] == 0 && (float)invalid["movedMetres"] < 0.01f && Math.Abs((float)invalid["spentMetres"]) < 0.001f
                    && travelAfterClicks != null && travelAfterClicks[0] < 0.001f && travelAfterClicks[2] == 0f && (string)invalid["sustain"] == "Hover"
                    && ((string)invalid["message"] ?? "").Contains("Nothing was moved or spent"), invalid);

            // A natural obstacle route: searched for around the flyer, flown in full; then another, stopped before its turn.
            var obstacle = new JObject();
            record["obstacle"] = obstacle;
            var search1 = new JObject();
            obstacle["search1"] = search1;
            Vector3? found = null;
            yield return FindObstacleRoute(a, turn, forward, right, search1, p => found = p);
            if (found.HasValue)
            {
                ForcedDice.Always = 20;
                var full = new JObject { ["name"] = "obstacleFull" };
                int charges1 = product.BendCharges;
                yield return PilotOrder(a, turn, found.Value, 0f, full);
                full["bendChargesMade"] = product.BendCharges - charges1;
                full["vertices"] = search1["vertices"];
                obstacle["full"] = full;
                ForcedDice.Always = null;
                Check("review obstacle: the natural obstacle route flown in full charges its turns as they are reached, within its displayed total",
                    (int?)full["committed"] == 1 && (bool?)full["atPoint"] == true && (int)full["bendChargesMade"] >= 1 && full["pilot"] is JArray fp && (float)fp[3] > 0f
                        && (float)full["spentMetres"] <= (float)full["displayedTotalMetres"] + 0.1f && (float)full["spentMetres"] >= (float)full["displayedTotalMetres"] - 0.3f, obstacle);
            }
            else
            {
                Check("review obstacle: the natural obstacle route flown in full charges its turns as they are reached", false, obstacle);
            }

            var search2 = new JObject();
            obstacle["search2"] = search2;
            Vector3? stopAt = null;
            yield return FindObstacleRoute(a, turn, forward, right, search2, p => stopAt = p);
            if (stopAt.HasValue)
            {
                ForcedDice.Always = 20;
                int firstInterior = (int)search2["firstInterior"];
                int charges0 = product.BendCharges;
                float chargedMetres0 = product.BendChargedMetres;
                float[] prior0 = product.TravelPriorOf(a);
                SetRemainingMetres(a, turn, 12f);
                yield return Seconds(0.2f);
                var stopOrder = new JObject();
                yield return AimTo(a, stopAt.Value, 0f, stopOrder, "probe");
                stopOrder["label"] = product.AimLabel;
                int[] vertices = product.AimPilotBendVertices;
                stopOrder["vertices"] = vertices == null ? null : new JArray(vertices.Cast<object>().ToArray());
                int startCharges = vertices == null ? 0 : vertices.Count(v => v == 0);
                float remStop = turn.GetRemainingTime() * speed;
                Vector3 stopFrom = a.Position;
                yield return CommitAim(a, stopAt.Value, 0f, stopOrder);
                for (float w = 0f; w < 3f && (a.Position - stopFrom).To2D().magnitude < 0.3f; w += 0.02f) yield return null;
                a.Commands.InterruptAll();
                yield return Seconds(0.8f);
                stopOrder["movedMetres"] = (a.Position - stopFrom).To2D().magnitude;
                stopOrder["spentMetres"] = remStop - turn.GetRemainingTime() * speed;
                stopOrder["bendCharges"] = product.BendCharges - charges0;
                stopOrder["bendChargedMetres"] = product.BendChargedMetres - chargedMetres0;
                stopOrder["startCharges"] = startCharges;
                stopOrder["firstInterior"] = firstInterior;
                stopOrder["priorBefore"] = prior0 == null ? null : new JArray(prior0.Cast<object>().ToArray());
                float[] prior1 = product.TravelPriorOf(a);
                stopOrder["priorAfter"] = prior1 == null ? null : new JArray(prior1.Cast<object>().ToArray());
                obstacle["stopBeforeBend"] = stopOrder;
                ForcedDice.Always = null;
                Check("review obstacle: an order on a natural obstacle route stopped before its first interior turn charges no turn there (only the movement walked, and the bend at its start if it had one), and the bend history is the turn reached with the distance actually flown since",
                    (int)stopOrder["bendCharges"] == startCharges && (float)stopOrder["movedMetres"] >= 0.2f && (float)stopOrder["movedMetres"] < 2.5f
                        && Math.Abs((float)stopOrder["spentMetres"] - (float)stopOrder["movedMetres"] - (float)stopOrder["bendChargedMetres"]) < 0.1f
                        && prior1 != null && Math.Abs(prior1[3] - (float)stopOrder["movedMetres"]) < 0.1f, obstacle);
            }
            else
            {
                Check("review obstacle: an order on a natural obstacle route stopped before its first interior turn charges no turn there", false, obstacle);
            }

            // 5. Exact and insufficient budgets.
            var budget = new JObject();
            record["budget"] = budget;
            ForcedDice.Always = 20;
            Vector3 budgetPoint = Node(GroundOf(a) - forward * 3f);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            yield return AimTo(a, budgetPoint, 13f, budget, "probe");
            float total = product.AimCostMetres ?? 0f;
            SetRemainingMetres(a, turn, total - 0.1f);
            yield return Frames(6);
            budget["shortLabel"] = product.AimLabel;
            budget["shortAllowed"] = product.AimAllowed;
            float remShort = turn.GetRemainingTime() * speed;
            int committed0 = product.AimOrdersCommitted;
            yield return CommitAim(a, budgetPoint, 13f, budget, "shortCommit");
            yield return Seconds(0.3f);
            budget["shortSpent"] = remShort - turn.GetRemainingTime() * speed;
            budget["shortCommitted"] = product.AimOrdersCommitted - committed0;
            var exact = new JObject { ["name"] = "exact" };
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            yield return AimTo(a, budgetPoint, 13f, exact, "probe");
            float exactTotal = product.AimCostMetres ?? 0f;
            SetRemainingMetres(a, turn, exactTotal + 0.0002f);
            yield return Frames(6);
            exact["label"] = product.AimLabel;
            exact["allowed"] = product.AimAllowed;
            float remExact = turn.GetRemainingTime() * speed;
            float h0 = product.OwnedAltitude(a) ?? 0f;
            yield return CommitAim(a, budgetPoint, 13f, exact);
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(0.7f);
            exact["spentMetres"] = remExact - turn.GetRemainingTime() * speed;
            exact["displayedTotalMetres"] = exactTotal;
            exact["rise"] = (product.OwnedAltitude(a) ?? 0f) - h0;
            budget["exact"] = exact;
            ForcedDice.Always = null;
            Check("review budget: under the pilot's cost an order 10 cm short of movement is refused before the click with the reason and costs nothing; with exactly its displayed total it completes (climb included) within that total",
                (bool?)budget["shortAllowed"] == false && ((string)budget["shortLabel"] ?? "").Contains("not enough movement") && Math.Abs((float)budget["shortSpent"]) < 0.001f && (int)budget["shortCommitted"] == 0
                    && (bool?)exact["allowed"] == true && (float)exact["rise"] > 0.9f && (float)exact["spentMetres"] <= exactTotal + 0.001f && (float)exact["spentMetres"] >= exactTotal - 0.15f, budget);

            // One unforced roll: a heading order first (its check made to succeed), then a turn left to the game's own d20.
            var natural = new JObject { ["name"] = "unforced" };
            record["unforced"] = natural;
            int forcedBefore = ForcedDice.Forced, naturalBefore = ForcedDice.Natural;
            JObject straightFirst = new JObject { ["name"] = "headingForUnforced" };
            ForcedDice.Always = 20;
            SetRemainingMetres(a, turn, 12f);
            yield return PilotOrder(a, turn, Node(GroundOf(a) + forward * 2f), 0f, straightFirst);
            natural["heading"] = straightFirst;
            ForcedDice.Always = null;
            forcedBefore = ForcedDice.Forced;
            naturalBefore = ForcedDice.Natural;
            // A slight turn either way the heading does not matter: any check this order needs is left to the dice.
            yield return PilotOrder(a, turn, Node(GroundOf(a) + right * 2.5f), 0f, natural);
            natural["forced"] = ForcedDice.Forced - forcedBefore;
            natural["naturalRolls"] = ForcedDice.Natural - naturalBefore;
            string lastCheck = product.PilotLastCheck ?? "";
            natural["lastCheck"] = lastCheck;
            int die = -1;
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(lastCheck, @"d20 (\d+) ([+-]\d+) = (-?\d+) vs DC (\d+): (success|failure)");
            int mod = 0, dcSeen = 0;
            if (m.Success)
            {
                die = int.Parse(m.Groups[1].Value);
                mod = int.Parse(m.Groups[2].Value);
                dcSeen = int.Parse(m.Groups[4].Value);
            }

            natural["die"] = die;
            bool success = m.Success && m.Groups[5].Value == "success";
            Check("review unforced: one Fly roll left to the game's own d20 (no die fixed) is reported with its own result, and the order follows it (carried out on a success, not on a failure)",
                (int)natural["forced"] == 0 && (int)natural["naturalRolls"] == 1 && m.Success && die >= 1 && die <= 20 && mod == 2 && (die + mod >= dcSeen) == success
                    && (success ? (int?)natural["committed"] == 1 && (bool?)natural["atPoint"] == true : (float?)natural["walkedMetres"] < 0.05f), natural);

            // A failed roll, then a second click under the same press of Ctrl, on the flyer's next turn (owner review of
            // candidate 4): the unforced roll above may have failed a maneuver this turn, and nothing of this turn's record
            // is cleared by the harness. The turn ends with its checks made to succeed; on the new turn a heading order
            // (no check: a first order's heading is free) sets the course, and a destination needing a check is searched
            // for. Not finding one fails the case with every probe recorded.
            var twice = new JObject();
            record["failedDoubleClick"] = twice;
            ForcedDice.Always = 20;
            yield return EndTurn(turn);
            TurnController freshTurn = null;
            yield return FlyerTurn(a, turn, t => freshTurn = t);
            twice["freshTurn"] = freshTurn != null && freshTurn.Unit == a;
            if (freshTurn == null || freshTurn.Unit != a)
            {
                ForcedDice.Always = null;
                Check("review Ctrl: after a failed roll (a 1) a second click under the same press of Ctrl makes no second roll, no game command (the game's pointer held on that click's frame) and no new aim, and the failure stays on screen", false, twice);
                yield break;
            }

            turn = freshTurn;
            Select(a);
            yield return Seconds(1f);
            var freshHeading = new JObject { ["name"] = "headingForDoubleClick" };
            twice["heading"] = freshHeading;
            SetRemainingMetres(a, turn, 12f);
            yield return PilotOrder(a, turn, Node(GroundOf(a) + forward * 2f), 0f, freshHeading);
            ForcedDice.Always = null;
            object freshTravel = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightTravel")?.GetMethod("Current", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, new object[] { a });
            HashSet<string> freshFailed = freshTravel?.GetType().GetField("failed", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(freshTravel) as HashSet<string>;
            twice["failedAtSearch"] = freshFailed == null ? "unavailable" : string.Join(",", freshFailed.ToArray());
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            var candidates = new JArray();
            twice["candidates"] = candidates;
            bool foundCheck = false;
            foreach (Vector3 dir in new[] { right, -right, -forward, forward })
            {
                Vector3 point = Node(GroundOf(a) + dir * 3f);
                yield return AimTo(a, point, 0f, twice, "probe");
                string probeLabel = product.AimLabel ?? "";
                candidates.Add(probeLabel);
                if (product.AimAllowed && probeLabel.Contains("Fly check DC"))
                {
                    foundCheck = true;
                    break;
                }

                yield return ReleaseAim();
                yield return Frames(4);
            }

            twice["foundCheck"] = foundCheck;
            twice["label"] = product.AimLabel;
            int[] c0 = product.PilotCheckCounts;
            int[] gd0 = product.PilotGuardCounts;
            int moves0 = MoveOrderCounter.Count, movesListed0 = MoveOrderCounter.Moves.Count;
            Vector3 twiceFrom = a.Position;
            ForcedDice.Queue(1);
            AimInjector.ConfirmOnce = true;
            yield return Frames(4);
            int firstFrame = AimInjector.ConfirmFrame;
            twice["firstClickFrame"] = firstFrame;
            twice["afterFirst"] = new JObject { ["rolled"] = product.PilotCheckCounts[0] - c0[0], ["message"] = product.PlayerMessage, ["aimActive"] = product.AimActive };
            // The mouse button is up again; Ctrl is still down: a second click. The game's pointer must be held on its frame.
            AimInjector.ConfirmOnce = true;
            yield return Frames(6);
            int secondFrame = AimInjector.ConfirmFrame;
            twice["secondClickFrame"] = secondFrame;
            twice["pointerHeldOnSecondClick"] = secondFrame > 0 && secondFrame != firstFrame && product.AimPointerHeldOnFrame(secondFrame);
            twice["afterSecond"] = new JObject { ["rolled"] = product.PilotCheckCounts[0] - c0[0], ["message"] = product.PlayerMessage, ["aimActive"] = product.AimActive };
            yield return ReleaseAim();
            yield return Seconds(0.5f);
            twice["droppedDice"] = ForcedDice.DropQueued();
            twice["movedMetres"] = (a.Position - twiceFrom).To2D().magnitude;
            // The flyer's own move orders (the counter sees every unit's: another unit's move in the window is not the flyer's
            // command; every executor is recorded).
            List<KeyValuePair<string, Vector3>> listed = MoveOrderCounter.Moves.Skip(movesListed0).ToList();
            twice["moveOrdersAnyUnit"] = MoveOrderCounter.Count - moves0;
            twice["moveExecutors"] = new JArray(listed.Select(mv => (object)(mv.Key == a.UniqueId ? "flyer" : "other")).ToArray());
            // A move of a type the counter cannot attribute (no executor listed) is counted as the flyer's (conservative).
            twice["moveOrders"] = listed.Count(mv => mv.Key == a.UniqueId) + Math.Max(0, (MoveOrderCounter.Count - moves0) - listed.Count);
            twice["nativeRefused"] = product.PilotGuardCounts[0] - gd0[0];
            Check("review Ctrl: after a failed roll (a 1) a second click under the same press of Ctrl makes no second roll, no game command (the game's pointer held on that click's frame) and no new aim, and the failure stays on screen",
                foundCheck && (string)twice["failedAtSearch"] == "" && ((string)twice["label"] ?? "").Contains("Fly check DC") && (bool)twice["pointerHeldOnSecondClick"] && (int)twice["afterFirst"]["rolled"] == 1 && (int)twice["afterSecond"]["rolled"] == 1 && (bool)twice["afterSecond"]["aimActive"] == false
                    && (float)twice["movedMetres"] < 0.01f && (int)twice["moveOrders"] == 0 && (int)twice["nativeRefused"] == 0
                    && ((string)twice["afterSecond"]["message"] ?? "").Contains("d20 1 "), twice);

            // Page Up confirmed after the Fly modifier fell.
            var stale = new JObject();
            record["staleKey"] = stale;
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            int[] k0 = product.PilotCheckCounts;
            int[] kg0 = product.PilotGuardCounts;
            CommandOutcome preview = Outcome(a, "ascend", stale, "preview");
            // The modifier falls (test setup: a -2 Dexterity modifier; armour cannot be changed in combat), and is restored.
            Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier dexPenalty = a.Stats.Dexterity.AddModifier(-2, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
            yield return Seconds(0.3f);
            stale["modifierNow"] = product.FlyModifierTotal(a);
            CommandOutcome confirmAfter = Outcome(a, "ascend", stale, "confirmAfterChange");
            stale["rolled"] = product.PilotCheckCounts[0] - k0[0];
            stale["droppedDice"] = ForcedDice.DropQueued();
            stale["staleRefused"] = product.PilotGuardCounts[2] - kg0[2];
            a.Stats.Dexterity.RemoveModifier(dexPenalty);
            yield return Seconds(0.3f);
            Check("review key: a climb previewed at Fly +2 and confirmed after the modifier fell (a Dexterity penalty) is shown again with the new chance, not rolled",
                preview != null && !preview.Accepted && (preview.Refusal ?? "").Contains("twice the rise") && (preview.Refusal ?? "").Contains("steep climbs are blocked")
                    && confirmAfter != null && !confirmAfter.Accepted && (confirmAfter.Refusal ?? "").Contains("changed since the last press") && (int)stale["rolled"] == 0 && (int)stale["staleRefused"] == 1
                    && (int?)stale["modifierNow"] < 2, stale);

            // The panel: a planned climb confirmed after its risk changed is refused once, then rolled; a plan does not
            // survive the turn.
            product.DiagnosticPanel = true;
            Select(a);
            yield return Seconds(0.7f);
            var panel = new JObject();
            record["panel"] = panel;
            SetRemainingMetres(a, turn, 12f);
            float panelFrom = product.OwnedAltitude(a) ?? 0f;
            panel["pressHigher"] = product.PanelPress("higher");
            yield return Seconds(0.5f);
            panel["linesPlanned"] = new JArray(product.PanelLines.Cast<object>().ToArray());
            Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier panelPenalty = a.Stats.Dexterity.AddModifier(-2, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
            yield return Seconds(0.2f);
            int[] p0 = product.PilotCheckCounts;
            float panelRem = turn.GetRemainingTime() * speed;
            panel["confirm1"] = product.PanelPress("confirm");
            yield return Seconds(0.5f);
            panel["afterConfirm1"] = new JObject { ["height"] = product.OwnedAltitude(a), ["rolled"] = product.PilotCheckCounts[0] - p0[0], ["message"] = product.PlayerMessage };
            ForcedDice.Queue(20);
            panel["confirm2"] = product.PanelPress("confirm");
            yield return Seconds(0.7f);
            panel["afterConfirm2"] = new JObject { ["height"] = product.OwnedAltitude(a), ["rolled"] = product.PilotCheckCounts[0] - p0[0], ["spentMetres"] = panelRem - turn.GetRemainingTime() * speed, ["message"] = product.PlayerMessage };
            a.Stats.Dexterity.RemoveModifier(panelPenalty);
            Check("review panel: a climb planned on the panel and confirmed after its Fly modifier fell is refused once with the new risk shown, then the next confirmation rolls it (a 20) and climbs 1 m for 2 m",
                (bool)panel["pressHigher"] && (int)panel["afterConfirm1"]["rolled"] == 0 && Math.Abs(((float?)panel["afterConfirm1"]["height"] ?? -1f) - panelFrom) < 0.001f
                    && ((string)panel["afterConfirm1"]["message"] ?? "").Contains("not the one shown")
                    && (int)panel["afterConfirm2"]["rolled"] == 1 && ((float?)panel["afterConfirm2"]["height"] ?? 0f) - panelFrom > 0.9f && Math.Abs((float)panel["afterConfirm2"]["spentMetres"] - 2f) < 0.02f, panel);
            product.DiagnosticPanel = false;
            ForcedDice.Always = 20;
            yield return EndTurn(turn);

            // 10. B's turn: its own readout line and check.
            TurnController bTurn = null;
            yield return FlyerTurn(b, turn, t => bTurn = t);
            var bCase = new JObject { ["found"] = bTurn != null && bTurn.Unit == b };
            record["b"] = bCase;
            if (bTurn != null && bTurn.Unit == b)
            {
                yield return Seconds(0.7f);
                bCase["readout"] = new JArray(product.ReadoutLines().Cast<object>().ToArray());
                int[] bc0 = product.PilotCheckCounts;
                bool aAloft = product.OwnedAltitude(a).HasValue;
                // A panel plan made on B's turn, with B selected (as the game selects it on its turn) and left pending.
                Select(b);
                product.DiagnosticPanel = true;
                yield return Seconds(0.5f);
                panel["bPressHigher"] = product.PanelPress("higher");
                yield return Seconds(0.3f);
                panel["bPlannedBeforeEnd"] = product.PanelPlannedAltitude;
                int droppedBefore = product.PanelPlansDroppedAtTurn;
                ForcedDice.Always = null;
                ForcedDice.Queue(20);
                yield return EndTurn(bTurn);
                yield return Seconds(0.7f);
                // The next actor is the kobold: the game selects nobody else, so B stays selected; the plan must be gone.
                for (float w = 0f; w < 5f && (CurrentTurn == null || CurrentTurn.Unit == b); w += 0.1f) yield return Seconds(0.1f);
                yield return Seconds(0.5f);
                panel["nextActor"] = CurrentTurn?.Unit?.CharacterName;
                panel["bStillSelected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(b);
                panel["plannedAtNextTurn"] = product.PanelPlannedAltitude;
                panel["droppedAtTurn"] = product.PanelPlansDroppedAtTurn - droppedBefore;
                panel["droppedFor"] = product.PanelLastPlanDroppedFor;
                product.DiagnosticPanel = false;
                // The game may select the next party actor by itself (which would drop the plan anyway): the product's own
                // record says the plan was dropped because the acting turn changed while it was still B's.
                Check("review panel turn: a climb planned on the panel on B's turn and left pending is dropped because the acting turn changed (the product's record: B's plan, dropped at the turn change, not by a change of selection)",
                    (bool)panel["bPressHigher"] && panel["bPlannedBeforeEnd"].Type != JTokenType.Null && panel["plannedAtNextTurn"].Type == JTokenType.Null
                        && (int)panel["droppedAtTurn"] >= 1 && (string)panel["droppedFor"] == b.UniqueId, panel);
                bCase["sustainChecks"] = product.PilotCheckCounts[3] - bc0[3];
                bCase["lastCheck"] = product.PilotLastCheck;
                bCase["bAloft"] = product.OwnedAltitude(b).HasValue;
                bCase["aStillAloft"] = aAloft && product.OwnedAltitude(a).HasValue;
            }

            Check("review two flyers: on B's turn the readout names B's own risk; B's stationary turn ends with B's own hover check (a 20: aloft) and A is untouched",
                (bool)bCase["found"] && bCase["readout"] is JArray br && br.Any(l => ((string)l).StartsWith(b.CharacterName + " · Hover · DC 15"))
                    && (int?)bCase["sustainChecks"] == 1 && ((string)bCase["lastCheck"] ?? "").StartsWith(b.CharacterName + ":") && (bool?)bCase["bAloft"] == true && (bool?)bCase["aStillAloft"] == true, bCase);

            ForcedDice.Always = 20;
            TurnController a2 = null;
            yield return FlyerTurn(a, bTurn ?? turn, t => a2 = t);
            ForcedDice.Always = null;
            if (a2 == null || a2.Unit != a)
            {
                Check("review A2: A's next turn was reached", false, record);
                yield break;
            }

            Select(a);
            yield return Seconds(1f);

            // A five-foot step in the turn's own step mode, first in a fresh turn (the game allows a step only before other
            // movement, and no other movement after it).
            var step = new JObject();
            record["fiveFootStep"] = step;
            FieldInfo limit = typeof(TurnController).GetField("m_MovementLimit", BindingFlags.Instance | BindingFlags.NonPublic);
            object limitBefore = limit?.GetValue(a2);
            step["limitFieldFound"] = limit != null;
            if (limit != null) limit.SetValue(a2, Enum.ToObject(limit.FieldType, 1));
            step["enabledFiveFootStep"] = a2.EnabledFiveFootStep;
            // With the step mode on, a Ctrl order is refused (the engine would walk it against the step's allowance).
            var inMode = new JObject();
            yield return AimTo(a, Node(GroundOf(a) + forward * 1f), 0f, inMode, "probe");
            step["orderInModeLabel"] = product.AimLabel;
            step["orderInModeAllowed"] = product.AimAllowed;
            yield return ReleaseAim();
            yield return Frames(4);
            int[] s0 = product.PilotGuardCounts;
            Vector3 stepFrom = a.Position;
            float[] travelBeforeStep = product.TravelOf(a);
            a.Commands.Run(new UnitMoveTo(Node(GroundOf(a) + forward * 1.2f), 0.3f));
            for (float w = 0f; w < 3f && (w < 0.3f || (a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving)); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.3f);
            if (limit != null && limitBefore != null) limit.SetValue(a2, limitBefore);
            float[] travelAfterStep = product.TravelOf(a);
            step["travelBefore"] = travelBeforeStep?[0];
            // After the step: no height change either (keys, vertical aim); a landing would still be possible.
            CommandOutcome upAfterStep = Outcome(a, "ascend", step, "pageUpAfterStep");
            CommandOutcome downAfterStep = Outcome(a, "descend", step, "pageDownAfterStep");
            var vertical = new JObject();
            yield return AimTo(a, Node(GroundOf(a)), 13f, vertical, "probe");
            step["verticalAimLabel"] = product.AimLabel;
            step["verticalAimAllowed"] = product.AimAllowed;
            yield return ReleaseAim();
            yield return Frames(4);
            step["heightAfterStepKeys"] = product.OwnedAltitude(a);
            // After the step: a flight order is refused before the click (the game would not walk it).
            var afterStep = new JObject();
            SetRemainingMetres(a, a2, 12f);
            yield return Seconds(0.2f);
            yield return AimTo(a, Node(GroundOf(a) + forward * 3f), 0f, afterStep, "probe");
            step["orderAfterStepLabel"] = product.AimLabel;
            step["orderAfterStepAllowed"] = product.AimAllowed;
            yield return ReleaseAim();
            yield return Frames(4);
            step["allowed"] = product.PilotGuardCounts[1] - s0[1];
            step["refused"] = product.PilotGuardCounts[0] - s0[0];
            step["movedMetres"] = (a.Position - stepFrom).To2D().magnitude;
            step["travelMetres"] = travelAfterStep?[0];
            step["sustain"] = product.SustainOf(a);
            Check("review step: a move in the turn's five-foot step mode goes through under the pilot and counts as flight (the turn's end then needs slow flight, not hover), and a flight order after it is refused before the click",
                (bool)step["enabledFiveFootStep"] && (int)step["allowed"] >= 1 && (int)step["refused"] == 0 && (float)step["movedMetres"] > 0.5f
                    && travelAfterStep != null && travelBeforeStep != null && travelBeforeStep[0] < 0.001f && Math.Abs(travelAfterStep[0] - travelBeforeStep[0] - (float)step["movedMetres"]) < 0.05f && (string)step["sustain"] == "Slow flight"
                    && (bool?)step["orderAfterStepAllowed"] == false && ((string)step["orderAfterStepLabel"] ?? "").Contains("after a five-foot step")
                    && (bool?)step["orderInModeAllowed"] == false && ((string)step["orderInModeLabel"] ?? "").Contains("step mode is on")
                    && upAfterStep != null && !upAfterStep.Accepted && (upAfterStep.Refusal ?? "").Contains("five-foot step")
                    && downAfterStep != null && !downAfterStep.Accepted && (downAfterStep.Refusal ?? "").Contains("five-foot step")
                    && (bool?)step["verticalAimAllowed"] == false, step);

            // 11. An automatic end after the last action.
            var auto = new JObject();
            record["autoEnd"] = auto;
            int[] ae0 = product.PilotCheckCounts;
            // Ctrl held over a destination as the turn ends by itself: the successful roll must stay readable.
            var autoAim = new JObject();
            yield return AimTo(a, Node(GroundOf(a) + forward * 2f), 0f, autoAim, "probe");
            auto["aimActiveBefore"] = product.AimActive;
            ForcedDice.Queue(20);
            var cooldown = a.CombatState.Cooldown;
            cooldown.StandardAction = 6f;
            cooldown.SwiftAction = 6f;
            cooldown.MoveAction = 6f;
            a2.ActionsStates.UpdateMoveDistance();
            float waited = 0f;
            for (; waited < 8f && ReferenceEquals(CurrentTurn, a2) && a2.Status != TurnController.TurnStatus.Ended; waited += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.7f);
            auto["endedBySelf"] = a2.Status == TurnController.TurnStatus.Ended;
            auto["waitedSeconds"] = waited;
            auto["sustainChecks"] = product.PilotCheckCounts[3] - ae0[3];
            auto["lastCheck"] = product.PilotLastCheck;
            auto["message"] = product.PlayerMessage;
            yield return ReleaseAim();
            TurnController afterAuto = CurrentTurn;
            for (float w = 0f; w < 5f && (afterAuto == null || ReferenceEquals(afterAuto, a2)); w += 0.1f)
            {
                yield return Seconds(0.1f);
                afterAuto = CurrentTurn;
            }

            auto["nextActor"] = afterAuto?.Unit?.CharacterName;
            auto["nextActorRemainingSeconds"] = afterAuto?.GetRemainingTime();
            Check("review auto end: after A spent its last action the game ended its turn by itself, with a Ctrl aim held; the end-of-turn check was settled (a 20: still aloft) and its roll stays first on screen, and the next actor's turn has its own full budget",
                (bool)auto["endedBySelf"] && (int)auto["sustainChecks"] == 1 && ((string)auto["lastCheck"] ?? "").Contains("still aloft") && product.OwnedAltitude(a).HasValue
                    && (bool?)auto["aimActiveBefore"] == true && ((string)auto["message"] ?? "").StartsWith((string)auto["lastCheck"] ?? "\u0000")
                    && afterAuto != null && !ReferenceEquals(afterAuto, a2) && afterAuto.GetRemainingTime() >= 5.9f, auto);

            // 12. A turn ending while a Ctrl aim is shown, with a failed hover check.
            ForcedDice.Always = 20;
            TurnController a3 = null;
            yield return FlyerTurn(a, afterAuto, t => a3 = t);
            ForcedDice.Always = null;
            var preview2 = new JObject();
            record["endWithPreview"] = preview2;
            var fear = new JObject();
            record["panickedMove"] = fear;
            if (a3 != null && a3.Unit == a)
            {
                Select(a);
                yield return Seconds(1f);
                // A queued order whose move does not start (held by the harness: a prefix on UnitMoveTo.OnRun for A, test
            // instrumentation standing in for a move the game keeps queued) while the flyer is displaced 20 cm by
            // something else: no voluntary movement, so no start charge (candidate 2 review). A heading order first, so
            // the order has a turn at its start; movement stays available, so the game does not end the turn.
            var queued = new JObject();
            record["queuedDisplaced"] = queued;
            {
                ForcedDice.Always = 20;
                SetRemainingMetres(a, a3, 12f);
                yield return Seconds(0.2f);
                yield return PilotOrder(a, a3, Node(GroundOf(a) + forward * 1.5f), 0f, new JObject());
                SetRemainingMetres(a, a3, 12f);
                yield return Seconds(0.3f);
                float[] hd = product.TravelHeadingOf(a);
                Vector3 perp = hd != null ? new Vector3(hd[1], 0f, -hd[0]).normalized : right;
                Vector3 qPoint = Node(GroundOf(a) + perp * 3f);
                yield return AimTo(a, qPoint, 0f, queued, "probe");
                queued["label"] = product.AimLabel;
                int[] qVertices = product.AimPilotBendVertices;
                queued["vertices"] = qVertices == null ? null : new JArray(qVertices.Cast<object>().ToArray());
                int qc0 = product.BendCharges;
                float qm0 = product.BendChargedMetres;
                float qRem0 = a3.GetRemainingTime() * a.CurrentSpeedMps;
                System.Reflection.MethodInfo onRun = typeof(Kingmaker.UnitLogic.Commands.UnitMoveTo).GetMethod("OnRun", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                System.Reflection.MethodInfo onAction = typeof(Kingmaker.UnitLogic.Commands.UnitMoveTo).GetMethod("OnAction", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                HeldMoves.Unit = a;
                if (onRun != null) harmony.Patch(onRun, new Harmony12.HarmonyMethod(typeof(HeldMoves).GetMethod(nameof(HeldMoves.Prefix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)), null);
                if (onAction != null) harmony.Patch(onAction, new Harmony12.HarmonyMethod(typeof(HeldMoves).GetMethod(nameof(HeldMoves.ActionPrefix), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)), null);
                queued["holdInstalled"] = onRun != null && onAction != null;
                int qCommitted0 = product.AimOrdersCommitted;
                AimInjector.ConfirmOnce = true;
                yield return Frames(2);
                // The game's own CantMove condition holds the order's move from starting (test setup, removed below).
                a.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.CantMove);
                yield return Frames(1);
                Vector3 qStart = a.Position;
                a.Position = new Vector3(qStart.x + perp.x * 0.2f, qStart.y, qStart.z + perp.z * 0.2f);
                yield return Seconds(1.5f);
                // The click's order commits once its fresh route search answers (a frame or two later).
                queued["committed"] = product.AimOrdersCommitted - qCommitted0;
                yield return ReleaseAim();
                queued["held"] = HeldMoves.Held;
                queued["displacedMetres"] = (a.Position - qStart).To2D().magnitude;
                queued["bendCharges"] = product.BendCharges - qc0;
                queued["bendChargedMetres"] = product.BendChargedMetres - qm0;
                queued["spentMetres"] = qRem0 - a3.GetRemainingTime() * a.CurrentSpeedMps;
                queued["stillHeld"] = product.OwnedAltitude(a).HasValue;
                queued["lastOrder"] = product.AimLastOrder;
                if (onRun != null) harmony.Unpatch(onRun, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                if (onAction != null) harmony.Unpatch(onAction, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                a.Descriptor.State.RemoveCondition(Kingmaker.UnitLogic.UnitCondition.CantMove);
                HeldMoves.Unit = null;
                a.Commands.InterruptAll();
                SetRemainingMetres(a, a3, 12f);
                ForcedDice.Always = null;
                yield return Seconds(0.5f);
                Check("review queued: an order with a turn at its start whose move did not start, the flyer displaced 20 cm meanwhile by something else, records no turn charge and spends nothing (no movement of its own)",
                    (bool)queued["holdInstalled"] && (int?)queued["committed"] == 1 && qVertices != null && qVertices.Contains(0) && (float)queued["displacedMetres"] >= 0.15f
                        && (int)queued["bendCharges"] == 0 && Math.Abs((float)queued["bendChargedMetres"]) < 0.001f && Math.Abs((float)queued["spentMetres"]) < 0.01f && (bool)queued["stillHeld"], queued);
            }

                // Ctrl and the click in the same frame toward a turn needing a check: the risk was never shown, so no roll.
                var together = new JObject();
                record["ctrlClickTogether"] = together;
                ForcedDice.Always = 20;
                SetRemainingMetres(a, a3, 12f);
                yield return PilotOrder(a, a3, Node(GroundOf(a) + forward * 2f), 0f, new JObject());
                ForcedDice.Always = null;
                SetRemainingMetres(a, a3, 12f);
                yield return Seconds(0.3f);
                float[] hd3 = product.TravelHeadingOf(a);
                Vector3 perp3 = hd3 != null ? new Vector3(hd3[1], 0f, -hd3[0]).normalized : right;
                Vector3 tPoint = Node(GroundOf(a) + perp3 * 3f);
                tPoint.y = a.Position.y - (product.OwnedAltitude(a) ?? 0f);
                int[] t0 = product.PilotCheckCounts;
                Vector3 tFrom = a.Position;
                AimInjector.Modifier = false;
                AimInjector.PointerY = AimPointerY;
                AimInjector.Ground = tPoint;
                yield return Frames(3);
                AimInjector.Modifier = true;
                AimInjector.ConfirmOnce = true;
                yield return Frames(8);
                together["label"] = product.AimLabel;
                yield return ReleaseAim();
                yield return Seconds(0.5f);
                together["rolled"] = product.PilotCheckCounts[0] - t0[0];
                together["movedMetres"] = (a.Position - tFrom).To2D().magnitude;
                together["lastOrder"] = product.AimLastOrder;
                together["message"] = product.PlayerMessage;
                // The route search may answer within the frame (the label then says the check was not shown before the click)
                // or later (the click meets "finding the route"): either way the click approves nothing.
                Check("review Ctrl+click: Ctrl and the click in the same frame toward a turn needing a check (its risk never shown) make no roll and no move; the click must be made again on the label that shows it",
                    (int)together["rolled"] == 0 && (float)together["movedMetres"] < 0.05f
                        && ((((string)together["lastOrder"] ?? "") + ((string)together["message"] ?? "")).Contains("not shown before the click")
                            || (((string)together["lastOrder"] ?? "") + ((string)together["message"] ?? "")).Contains("cannot fly there: finding the route")), together);

                // A frightened flyer (not under direct control) moves as the game makes it (its compulsory flight): not refused.
                int[] f0 = product.PilotGuardCounts;
                int fs0 = product.PilotNativeMovesStopped;
                Vector3 fearFrom = a.Position;
                a.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.Frightened);
                // The game's fear controller takes the flyer out of direct control on its own tick, when it acts at all (run
                // 20261212T080217Z: not within 2 s): its state is set as the controller sets it (test setup), then the move.
                for (float w = 0f; w < 1f && a.IsDirectlyControllable && !a.Descriptor.State.IsPanicked; w += 0.1f) yield return Seconds(0.1f);
                System.Reflection.PropertyInfo panickedProperty = typeof(Kingmaker.UnitLogic.UnitState).GetProperty("IsPanicked", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                fear["panicSetByHarness"] = false;
                if (!a.Descriptor.State.IsPanicked && panickedProperty != null && panickedProperty.GetSetMethod(true) != null)
                {
                    panickedProperty.GetSetMethod(true).Invoke(a.Descriptor.State, new object[] { true });
                    fear["panicSetByHarness"] = true;
                }
                fear["panicked"] = a.Descriptor.State.IsPanicked;
                fear["directlyControllable"] = a.IsDirectlyControllable;
                SetRemainingMetres(a, a3, 12f);
                a.Commands.Run(new UnitMoveTo(Node(GroundOf(a) - forward * 2f), 0.3f));
                for (float w = 0f; w < 3f && (w < 0.3f || (a.View?.MovementAgent != null && a.View.MovementAgent.IsReallyMoving)); w += 0.1f) yield return Seconds(0.1f);
                a.Commands.InterruptAll();
                a.Descriptor.State.RemoveCondition(Kingmaker.UnitLogic.UnitCondition.Frightened);
                if ((bool)fear["panicSetByHarness"]) panickedProperty.GetSetMethod(true).Invoke(a.Descriptor.State, new object[] { false });
                yield return Seconds(0.5f);
                fear["refused"] = product.PilotGuardCounts[0] - f0[0];
                fear["stopped"] = product.PilotNativeMovesStopped - fs0;
                fear["movedMetres"] = (a.Position - fearFrom).To2D().magnitude;
                Check("review panicked: a frightened flyer's move (not under direct control; the game's own, as its fear makes it flee) is neither refused nor stopped by the pilot (whether the game moves a panicked unit on that order is the game's; recorded)",
                    ((bool)fear["panicked"] || !(bool)fear["directlyControllable"]) && (int)fear["refused"] == 0 && (int)fear["stopped"] == 0, fear);
                yield return AimTo(a, Node(GroundOf(a) + forward * 3f), 0f, preview2, "probe");
                preview2["aimActive"] = product.AimActive;
                preview2["labelProjection"] = product.AimLabel;
                int[] l0 = product.PilotCheckCounts;
                ForcedDice.Queue(1);
                yield return EndTurn(a3);
                for (float w = 0f; w < 8f && (product.OwnedAltitude(a).HasValue || product.PendingReleaseCount > 0); w += 0.1f) yield return Seconds(0.1f);
                yield return ReleaseAim();
                yield return Seconds(0.3f);
                preview2["landings"] = product.PilotCheckCounts[4] - l0[4];
                preview2["message"] = product.PlayerMessage;
                preview2["lastCheck"] = product.PilotLastCheck;
                preview2["readout"] = new JArray(product.ReadoutLines().Cast<object>().ToArray());
            }

            Check("review end with preview: a turn ended while a Ctrl aim was shown (its label projecting the turn's end) and a failed hover check (a 1) lands the flyer, and the roll stays readable over the release's own message",
                a3 != null && (bool?)preview2["aimActive"] == true && ((string)preview2["labelProjection"] ?? "").Contains("after this order, turn end:") && (int?)preview2["landings"] == 1
                    && !product.OwnedAltitude(a).HasValue && preview2["lastCheck"] != null && ((string)preview2["message"] ?? "").StartsWith((string)preview2["lastCheck"])
                    && ((string)preview2["lastCheck"]).Contains("d20 1 ") && ((string)preview2["lastCheck"]).Contains("lands"), preview2);

            // 13. B's Wings lost inside the end of its turn.
            var loss = new JObject();
            record["sourceLossAtEnd"] = loss;
            ForcedDice.Always = 20;
            TurnController b2 = null;
            yield return FlyerTurn(b, a3, t => b2 = t);
            ForcedDice.Always = null;
            loss["found"] = b2 != null && b2.Unit == b;
            if (b2 != null && b2.Unit == b)
            {
                yield return Seconds(0.5f);
                long lossCursor = 0;
                float removedAt = 0f;
                bool removed = false;
                SourceLossAtEnd.Remove = actor =>
                {
                    if (actor != b || removed) return;
                    var buff = product.BoundSourceBuff(b) as Kingmaker.UnitLogic.Buffs.Buff;
                    if (buff == null || !product.OwnedAltitude(b).HasValue || !product.ActiveSourceBuffs(b).Any(s => ReferenceEquals(s, buff))) return;
                    lossCursor = product.EventsRecorded;
                    removedAt = Time.realtimeSinceStartup;
                    loss["removedSource"] = buff.Blueprint.name;
                    buff.Remove();
                    wingsB.IsOn = false;
                    removed = !product.ActiveSourceBuffs(b).Any(s => ReferenceEquals(s, buff));
                };
                MethodInfo end = typeof(TurnController).GetMethod("End", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                harmony.Patch(end, null, new Harmony12.HarmonyMethod(typeof(SourceLossAtEnd).GetMethod(nameof(SourceLossAtEnd.Postfix), BindingFlags.Static | BindingFlags.NonPublic)));
                int[] sl0 = product.PilotCheckCounts;
                string messageBefore = product.PilotLastCheck;
                try
                {
                    yield return EndTurn(b2);
                }
                finally
                {
                    SourceLossAtEnd.Remove = null;
                    harmony.Unpatch(end, Harmony12.HarmonyPatchType.Postfix, harmony.Id);
                }
                // The buff may disappear and Flight may release B between two LateUpdate samples.
                // Use the event cursor taken immediately before removal and measure B on the ground.
                string release = removed ? SourceLostReleaseSince(b, lossCursor) : null;
                while (removed && Time.realtimeSinceStartup - removedAt < SourceRules.LossLandingSeconds && (release == null || !LandedUnit(b)))
                {
                    yield return null;
                    release = SourceLostReleaseSince(b, lossCursor);
                }
                float elapsed = Time.realtimeSinceStartup - removedAt;
                bool grounded = LandedUnit(b);
                loss["wingsRemovedInEnd"] = removed;
                loss["secondsSinceRemoval"] = removed ? (JToken)elapsed : null;
                loss["sourceLostRelease"] = release;
                loss["grounded"] = grounded;
                loss["completed"] = removed && SourceRules.LossCompleted(elapsed, release != null, grounded);
                yield return Seconds(0.5f);
                loss["sustainChecks"] = product.PilotCheckCounts[3] - sl0[3];
                loss["rolled"] = product.PilotCheckCounts[0] - sl0[0];
                loss["landings"] = product.PilotCheckCounts[4] - sl0[4];
                loss["lastCheckUnchanged"] = product.PilotLastCheck == messageBefore;
                loss["bAloft"] = product.OwnedAltitude(b).HasValue;
            }

            Check("review source loss: B's Wings ended inside the end of its turn (stationary, so a hover check was due): no roll, no controlled landing, no pilot message; B came down by the source-lost release",
                (bool)loss["found"] && (bool?)loss["wingsRemovedInEnd"] == true && (int?)loss["sustainChecks"] == 0 && (int?)loss["rolled"] == 0 && (int?)loss["landings"] == 0
                    && (bool?)loss["lastCheckUnchanged"] == true && (bool?)loss["bAloft"] == false && (bool?)loss["completed"] == true, loss);

            record["forcedDice"] = new JArray(ForcedDice.Record.Cast<object>().ToArray());
            record["naturalRolls"] = ForcedDice.Natural;
        }

        /// <summary>
        /// Searches the area around the flyer for a destination whose previewed route has a turn inside it (a natural
        /// obstacle on the navmesh), recording every probe; calls back with the first one found.
        /// </summary>
        private IEnumerator FindObstacleRoute(UnitEntityData a, TurnController turn, Vector3 forward, Vector3 right, JObject into, Action<Vector3> found)
        {
            SetRemainingMetres(a, turn, 12f);
            var tried = new JArray();
            into["tried"] = tried;
            into["found"] = false;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * 22.5f * Mathf.Deg2Rad;
                Vector3 dir = forward * Mathf.Cos(angle) + right * Mathf.Sin(angle);
                foreach (float radius in new[] { 7f, 5f })
                {
                    Vector3 point = Node(GroundOf(a) + dir * radius);
                    var probe = new JObject();
                    yield return AimTo(a, point, 0f, probe, "probe");
                    int[] vertices = product.AimPilotBendVertices;
                    float? route = product.AimRouteMetres;
                    bool allowed = product.AimAllowed;
                    // With the pilot off there are no bend vertices: a route of several straight pieces is what counts.
                    int linePoints = product.AimRouteLinePoints;
                    tried.Add(new JObject { ["angle"] = i * 22.5f, ["radius"] = radius, ["routeMetres"] = route, ["vertices"] = vertices == null ? null : new JArray(vertices.Cast<object>().ToArray()), ["allowed"] = allowed });
                    yield return ReleaseAim();
                    yield return Frames(4);
                    bool interior = product.PilotEnabled ? vertices != null && vertices.Any(v => v > 0) : linePoints > 2;
                    if (allowed && interior && route.HasValue && route.Value > 2.5f)
                    {
                        into["found"] = true;
                        into["point"] = new JArray(point.x, point.y, point.z);
                        into["vertices"] = vertices == null ? null : new JArray(vertices.Cast<object>().ToArray());
                        into["linePoints"] = linePoints;
                        into["firstInterior"] = vertices != null && vertices.Any(v => v > 0) ? vertices.First(v => v > 0) : 1;
                        found(point);
                        yield break;
                    }
                }
            }
        }

        /// <summary>Test instrumentation: holds the target's move commands from starting (a prefix on UnitMoveTo.OnRun).</summary>
        private static class HeldMoves
        {
            public static UnitEntityData Unit;
            public static int Held;

            internal static bool Prefix(Kingmaker.UnitLogic.Commands.UnitMoveTo __instance)
            {
                if (Unit == null || __instance?.Executor != Unit) return true;
                Held++;
                return false;
            }

            // The held command keeps running without moving (its action never completes while held).
            internal static bool ActionPrefix(Kingmaker.UnitLogic.Commands.UnitMoveTo __instance, ref Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType __result)
            {
                if (Unit == null || __instance?.Executor != Unit) return true;
                __result = default(Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType);
                return false;
            }
        }

        /// <summary>Test instrumentation: removes the target's Wings buffs inside TurnController.End (its postfix), once.</summary>
        private static class SourceLossAtEnd
        {
            public static Action<UnitEntityData> Remove;

            internal static void Postfix(TurnController __instance) => Remove?.Invoke(__instance?.Unit);
        }
    }
}
