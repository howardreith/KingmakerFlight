using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07-C native qualification ("s07-checks", run as "s07-checks-open"): the maneuverability pilot's Fly checks in
    /// native turn-based combat on Red Draconic Wings. The game's own d20 is fixed by the harness where a case needs a
    /// given outcome (ForcedDice, a Harmony prefix on RuleRollD20.Roll in the harness; the product has no such control),
    /// and every forced value is recorded.
    /// <list type="bullet">
    /// <item>Aimed orders: a straight order (no check, no roll); a right angle with a 1 rolled (DC 15 fails: the order is
    /// not carried out, nothing is charged); the same maneuver again (refused before the click, no roll); a reversal with
    /// a 20 rolled (DC 20 succeeds: carried out). The label shows the DC and the chance before the click.</item>
    /// <item>A climb by key: the first press previews the check and changes nothing; the second press within 5 s rolls it
    /// (20: the climb is made, charged twice the rise); a later climb with a 1 rolled is not made and not charged, and a
    /// further press is refused without a roll.</item>
    /// <item>The ends of three turns: after more than half a normal move, no check; after no travel, a hover check (DC 15,
    /// a 20 rolled: still aloft); after a short flight, a slow-flight check (DC 10, a 1 rolled: a controlled landing).</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Checks(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "checks", ["checks"] = record });
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landChecksParticipants", () => LandIfHeld(a, b)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilotOff", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            Unarmour(a, record);
            yield return Seconds(0.5f);
            string pilotOn = product.SetPilot(true) ?? "ok";
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady, ["pilotOn"] = pilotOn };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);

            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 6f);
            const string setupName = "checks setup: the pilot on, native turn-based combat on A's turn, A at 3.0 m on its Red Wings, the harness's die control installed";
            int? modifier = (int?)record["flyModifierTotal"];
            if (enemy == null || takeoff == null || !takeoff.Accepted || !ClimbedToStageAltitude(setup) || pilotOn != "ok" || !(bool)record["diceInstalled"] || !modifier.HasValue || modifier.Value < 0 || modifier.Value > 8)
            {
                Check(setupName, false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 3 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            // With a modifier from 0 to +8, a fixed 20 passes DC 20 and a fixed 1 fails DC 10.
            Check(setupName + ", its Fly modifier 0 to +8 unarmoured", TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady, record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            // --- aimed orders ---
            var orders = new JArray();
            record["orders"] = orders;
            JObject straight = new JObject { ["name"] = "straight" };
            orders.Add(straight);
            yield return CheckedOrder(a, turn, Node(GroundOf(a) + forward * 3f), straight, null);
            // A reversal (DC 20) before the failed sharp turn: a reversal turns through a sharp turn on its way, so after a
            // failed sharp turn it is refused (candidate 2 review). A success blocks nothing.
            JObject reversal = new JObject { ["name"] = "reversal" };
            orders.Add(reversal);
            yield return CheckedOrder(a, turn, Node(GroundOf(a) - forward * 3f), reversal, 20);
            JObject sharpFail = new JObject { ["name"] = "sharpFail" };
            orders.Add(sharpFail);
            yield return CheckedOrder(a, turn, Node(GroundOf(a) + right * 3f), sharpFail, 1);
            JObject sharpAgain = new JObject { ["name"] = "sharpAgain" };
            orders.Add(sharpAgain);
            yield return CheckedOrder(a, turn, Node(GroundOf(a) - right * 3f + forward * 0.2f), sharpAgain, null);

            Func<JObject, int, int> Count = (o, i) => (int)((JArray)o["countsAfter"])[i] - (int)((JArray)o["countsBefore"])[i];
            Check("checks order: a straight order needs no check: no roll, carried out",
                (int?)straight["committed"] == 1 && Count(straight, 0) == 0 && (bool?)straight["atPoint"] == true && ((string)straight["label"] ?? "").IndexOf("Fly check", StringComparison.Ordinal) < 0, straight);
            Check("checks order: a right angle shows Fly check DC 15 and its chance before the click; with a 1 rolled it fails, the order is not carried out (the flyer where it was, nothing charged) and the player is told the roll",
                ((string)sharpFail["label"] ?? "").Contains("Fly check DC 15") && ((string)sharpFail["label"] ?? "").Contains("% to succeed") && Count(sharpFail, 0) == 1 && Count(sharpFail, 1) == 1 && Count(sharpFail, 5) == 1
                    && (float)sharpFail["movedMetres"] < 0.05f && Math.Abs((float)sharpFail["spentMetres"]) < 0.001f && ((string)sharpFail["messageAfterClick"] ?? "").Contains("d20 1 ") && ((string)sharpFail["messageAfterClick"] ?? "").Contains("failure"), sharpFail);
            Check("checks order: the same maneuver again this turn is refused before the click (\"a failed sharp turn cannot be tried again this turn\") with no roll and nothing charged",
                ((string)sharpAgain["label"] ?? "").Contains("a failed sharp turn cannot be tried again this turn") && Count(sharpAgain, 0) == 0 && (int?)sharpAgain["committed"] == 0
                    && (float)sharpAgain["movedMetres"] < 0.05f && Math.Abs((float)sharpAgain["spentMetres"]) < 0.001f, sharpAgain);
            Check("checks order: a reversal (a different maneuver) shows DC 20 (flown before the failed sharp turn, which it would turn through); with a 20 rolled it succeeds and the order is carried out, charged its total within the walk's variance",
                ((string)reversal["label"] ?? "").Contains("Fly check DC 20") && Count(reversal, 0) == 1 && Count(reversal, 1) == 0 && (int?)reversal["committed"] == 1 && (bool?)reversal["atPoint"] == true
                    && ((string)reversal["messageAfterClick"] ?? "").Contains("Fly check:") && ((string)reversal["messageAfterClick"] ?? "").Contains("d20 20 ")
                    && (float)reversal["spentMetres"] <= (float)reversal["displayedTotalMetres"] + 0.1f && (float)reversal["spentMetres"] >= (float)reversal["displayedTotalMetres"] - 0.15f, reversal);

            // --- a climb by key ---
            var keys = new JObject();
            record["keys"] = keys;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.3f);
            float speed = a.CurrentSpeedMps;
            float h0 = product.OwnedAltitude(a) ?? 0f, r0 = turn.GetRemainingTime() * speed;
            int[] c0 = product.PilotCheckCounts;
            ForcedDice.Queue(20);
            CommandOutcome first = Outcome(a, "ascend", keys, "firstPress");
            yield return Seconds(0.3f);
            keys["afterFirst"] = new JObject { ["height"] = product.OwnedAltitude(a), ["remainingMetres"] = turn.GetRemainingTime() * speed, ["rolled"] = product.PilotCheckCounts[0] - c0[0], ["message"] = first?.Refusal };
            // The second press through the flight keys' own handler (the message the player sees: the roll and the result).
            bool second = product.KeyCommand("ascend");
            yield return Seconds(0.7f);
            float h1 = product.OwnedAltitude(a) ?? 0f, r1 = turn.GetRemainingTime() * speed;
            int[] c1 = product.PilotCheckCounts;
            keys["afterSecond"] = new JObject { ["height"] = h1, ["spentMetres"] = r0 - r1, ["rolled"] = c1[0] - c0[0], ["confirmations"] = c1[2] - c0[2], ["lastCheck"] = product.PilotLastCheck, ["keyHandled"] = second, ["message"] = product.PlayerMessage, ["rollsInMessage"] = RollsIn(product.PlayerMessage) };
            Check("checks key: the first climb key press previews the Fly check (DC 20, vertical climb, its chance, press again) and changes nothing: no roll, the same height, nothing charged",
                first != null && !first.Accepted && (first.Refusal ?? "").Contains("DC 20") && (first.Refusal ?? "").Contains("Press again") && (first.Refusal ?? "").Contains("% to succeed")
                    && (int)keys["afterFirst"]["rolled"] == 0 && Math.Abs((float)keys["afterFirst"]["height"] - h0) < 0.001f && Math.Abs((float)keys["afterFirst"]["remainingMetres"] - r0) < 0.001f, keys);
            Check("checks key: the second press rolls it (a 20: success), the climb is made and charged twice the rise, and the player's message prints the die once",
                c1[0] - c0[0] == 1 && c1[2] - c0[2] == 1 && h1 - h0 > 0.9f && Math.Abs((r0 - r1) - 2f * (h1 - h0)) < 0.01f && (product.PilotLastCheck ?? "").Contains("d20 20 ")
                    && (product.PlayerMessage ?? "").Contains("Fly check:") && (product.PlayerMessage ?? "").Contains("d20 20 ") && RollsIn(product.PlayerMessage) == 1, keys);

            ForcedDice.Queue(1);
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.3f);
            float r2 = turn.GetRemainingTime() * speed;
            Outcome(a, "ascend", keys, "failPreview");
            yield return Seconds(0.3f);
            // The confirmation through the flight keys' own handler, as the player presses it (owner review of candidate 4: a
            // failed climb printed its die twice there and on the panel).
            bool failKey = product.KeyCommand("ascend");
            yield return Seconds(0.5f);
            int[] c2 = product.PilotCheckCounts;
            string failMessage = product.PlayerMessage;
            CommandOutcome again = Outcome(a, "ascend", keys, "afterFailure");
            yield return Seconds(0.3f);
            int[] c3 = product.PilotCheckCounts;
            keys["failure"] = new JObject { ["height"] = product.OwnedAltitude(a), ["spentMetres"] = r2 - turn.GetRemainingTime() * speed, ["rolled"] = c2[0] - c1[0], ["failed"] = c2[1] - c1[1], ["againRolled"] = c3[0] - c2[0], ["againRefusal"] = again?.Refusal,
                ["keyHandled"] = failKey, ["message"] = failMessage, ["rollsInMessage"] = RollsIn(failMessage) };
            Check("checks key: with a 1 rolled the climb is not made and not charged, the player's message prints the die once, and a further climb key this turn is refused (\"a failed steep climb cannot be tried again this turn\") without a roll",
                c2[0] - c1[0] == 1 && c2[1] - c1[1] == 1 && Math.Abs((product.OwnedAltitude(a) ?? 0f) - h1) < 0.001f && Math.Abs(r2 - turn.GetRemainingTime() * speed) < 0.001f
                    && RollsIn(failMessage) == 1 && (failMessage ?? "").Contains("d20 1 ") && (failMessage ?? "").Contains("failure")
                    && again != null && !again.Accepted && (again.Refusal ?? "").Contains("a failed steep climb cannot be tried again this turn") && c3[0] == c2[0], keys);

            // --- the game's own move order ---
            var native = new JObject();
            record["nativeMove"] = native;
            int stoppedBefore = product.PilotNativeMovesStopped + product.PilotGuardCounts[0];
            Vector3 nativeFrom = a.Position;
            float nativeRemaining = turn.GetRemainingTime() * speed;
            a.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(GroundOf(a) + right * 3f), 0.3f));
            yield return Seconds(0.8f);
            native["stopped"] = product.PilotNativeMovesStopped + product.PilotGuardCounts[0] - stoppedBefore;
            native["refusedBeforeStart"] = product.PilotGuardCounts[0];
            native["movedMetres"] = (a.Position - nativeFrom).To2D().magnitude;
            native["spentMetres"] = nativeRemaining - turn.GetRemainingTime() * speed;
            native["message"] = product.PlayerMessage;
            Check("checks native move: the game's own move order for the airborne flyer under the pilot is stopped at once (moved under 20 cm), and the player is told to fly with Ctrl and the mouse",
                (int)native["stopped"] >= 1 && (float)native["movedMetres"] < 0.01f && Math.Abs((float)native["spentMetres"]) < 0.001f && ((string)native["message"] ?? "").Contains("fly with Ctrl and the mouse"), native);

            // --- the ends of turns ---
            var ends = new JObject();
            record["turnEnds"] = ends;
            ends["noteBeforeEnd"] = product.PilotTurnNote(a);
            int[] e0 = product.PilotCheckCounts;
            yield return EndTurn(turn);
            yield return Seconds(0.5f);
            int[] e1 = product.PilotCheckCounts;
            ends["routine"] = new JObject { ["sustainChecks"] = e1[3] - e0[3], ["airborne"] = product.OwnedAltitude(a).HasValue };
            Check("checks turn end: after more than half a normal move flown, the panel says no check is needed, and the turn ends with no check, still aloft",
                ((string)ends["noteBeforeEnd"] ?? "").Contains("no check needed") && e1[3] - e0[3] == 0 && product.OwnedAltitude(a).HasValue, ends);

            TurnController hoverTurn = null;
            yield return FlyerTurn(a, turn, t => hoverTurn = t);
            if (hoverTurn == null || hoverTurn.Unit != a)
            {
                Check("checks turn end: a turn with no travel needs a hover check", false, ends);
                yield break;
            }

            Select(a);
            yield return Seconds(1f);
            ends["hoverNote"] = product.PilotTurnNote(a);
            ForcedDice.Queue(20);
            int[] h0c = product.PilotCheckCounts;
            yield return EndTurn(hoverTurn);
            yield return Seconds(0.7f);
            int[] h1c = product.PilotCheckCounts;
            ends["hover"] = new JObject { ["sustainChecks"] = h1c[3] - h0c[3], ["rolled"] = h1c[0] - h0c[0], ["failed"] = h1c[1] - h0c[1], ["airborne"] = product.OwnedAltitude(a).HasValue, ["lastCheck"] = product.PilotLastCheck };
            Check("checks turn end: a turn with no travel shows a hover check DC 15 in the panel; at its end the check is rolled (a 20: success) and the flyer stays aloft, told so",
                ((string)ends["hoverNote"] ?? "").Contains("hover check DC 15") && h1c[3] - h0c[3] == 1 && h1c[0] - h0c[0] == 1 && h1c[1] == h0c[1] && product.OwnedAltitude(a).HasValue
                    && (product.PilotLastCheck ?? "").Contains("still aloft"), ends);

            TurnController slowTurn = null;
            yield return FlyerTurn(a, hoverTurn, t => slowTurn = t);
            if (slowTurn == null || slowTurn.Unit != a)
            {
                Check("checks turn end: a short flight needs a slow-flight check", false, ends);
                yield break;
            }

            Select(a);
            yield return Seconds(1f);
            JObject shortHop = new JObject { ["name"] = "shortHop" };
            yield return CheckedOrder(a, slowTurn, Node(GroundOf(a) + forward * 1.5f), shortHop, null);
            ends["shortHop"] = shortHop;
            ends["slowNote"] = product.PilotTurnNote(a);
            ForcedDice.Queue(1);
            int[] s0 = product.PilotCheckCounts;
            yield return EndTurn(slowTurn);
            // Until the landing has completed (not only begun): grounded, no release pending.
            for (float w = 0f; w < 8f && (product.OwnedAltitude(a).HasValue || product.PendingReleaseCount > 0 || !IsGrounded(a)); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            int[] s1 = product.PilotCheckCounts;
            ends["slow"] = new JObject { ["sustainChecks"] = s1[3] - s0[3], ["failed"] = s1[1] - s0[1], ["landings"] = s1[4] - s0[4], ["airborne"] = product.OwnedAltitude(a).HasValue, ["lastCheck"] = product.PilotLastCheck,
                ["grounded"] = IsGrounded(a) };
            Check("checks turn end: after a short flight (more than nothing, up to half a normal move) the panel shows a slow-flight check DC 10; with a 1 rolled at the turn's end the flyer makes a controlled landing through the ordinary release and is told so",
                (int?)shortHop["committed"] == 1 && ((string)ends["slowNote"] ?? "").Contains("slow flight check DC 10") && s1[3] - s0[3] == 1 && s1[1] - s0[1] == 1 && s1[4] - s0[4] == 1
                    && !product.OwnedAltitude(a).HasValue && product.PendingReleaseCount == 0 && (bool)ends["slow"]["grounded"] && (product.PilotLastCheck ?? "").Contains("lands"), ends);

            record["forcedDice"] = new JArray(ForcedDice.Record.Cast<object>().ToArray());
            record["naturalRolls"] = ForcedDice.Natural;
            Check("checks: every die the cases depended on was fixed by the harness and used (20, 1, 20, 1, 20, 1), none left queued",
                ForcedDice.Record.SequenceEqual(new[] { 20, 1, 20, 1, 20, 1 }) && ForcedDice.Pending == 0, record);
        }

        /// <summary>
        /// Test setup: the flyer's body armour and off-hand item are taken off (restored at cleanup), so its Fly modifier
        /// is its Dexterity alone (the pregenerated character's scale mail and shield give -5, and a fixed 20 against DC 20
        /// would then rightly fail). Records the modifier the product reads afterwards.
        /// </summary>
        private void Unarmour(UnitEntityData a, JObject into)
        {
            var armourBefore = a.Body.Armor.MaybeItem;
            var secondaryBefore = a.Body.CurrentHandsEquipmentSet.SecondaryHand.MaybeItem;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restorePilotEquipment", () =>
            {
                try
                {
                    if (armourBefore != null && !a.Body.Armor.HasItem) a.Body.Armor.InsertItem(armourBefore);
                    var set = a.Body.CurrentHandsEquipmentSet;
                    if (secondaryBefore != null && !set.SecondaryHand.HasItem) set.SecondaryHand.InsertItem(secondaryBefore);
                }
                catch (Exception)
                {
                }
            }));
            try
            {
                if (a.Body.Armor.HasItem) a.Body.Armor.RemoveItem();
                if (a.Body.CurrentHandsEquipmentSet.SecondaryHand.HasItem) a.Body.CurrentHandsEquipmentSet.SecondaryHand.RemoveItem();
            }
            catch (Exception exception)
            {
                into["unarmourError"] = exception.GetType().Name + ": " + exception.Message;
            }

            into["armourRemoved"] = armourBefore?.Blueprint?.name;
            into["offHandRemoved"] = secondaryBefore?.Blueprint?.name;
            into["flyModifier"] = product.FlyModifierText(a);
            into["flyModifierTotal"] = product.FlyModifierTotal(a);
        }

        private bool IsGrounded(UnitEntityData unit)
        {
            try
            {
                return unit.View != null && Mathf.Abs(unit.Position.y - GroundOf(unit).y) < 0.2f;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>One aimed order with the pilot's check (a die queued when <paramref name="die"/> is set), measured.</summary>
        private IEnumerator CheckedOrder(UnitEntityData a, TurnController turn, Vector3 point, JObject order, int? die, float pixels = 0f)
        {
            float speed = a.CurrentSpeedMps;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.2f);
            yield return AimTo(a, point, pixels, order, "probe");
            order["label"] = product.AimLabel;
            order["displayedTotalMetres"] = product.AimCostMetres;
            order["previewAllowed"] = product.AimAllowed;
            order["countsBefore"] = new JArray(product.PilotCheckCounts.Cast<object>().ToArray());
            float before = turn.GetRemainingTime();
            Vector3 startedAt = a.Position;
            if (die.HasValue) ForcedDice.Queue(die.Value);
            yield return CommitAim(a, point, pixels, order);
            order["committed"] = (int?)order["commit"]["committed"];
            // What the player sees on screen right after the click (the roll, with the order's own result).
            order["messageAfterClick"] = product.PlayerMessage;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(0.7f);
            order["countsAfter"] = new JArray(product.PilotCheckCounts.Cast<object>().ToArray());
            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["movedMetres"] = (a.Position - startedAt).To2D().magnitude;
            order["lastCheck"] = product.PilotLastCheck;
            order["lastOrder"] = product.AimLastOrder;
            JObject arrival = Arrival(a, point, product.OwnedAltitude(a) ?? 0f);
            order["atPoint"] = arrival["atPoint"];
        }

        // How many rolls a message prints ("Fly d20 " occurrences).
        private static int RollsIn(string text)
        {
            int count = 0;
            for (int i = text == null ? -1 : text.IndexOf("Fly d20 ", StringComparison.Ordinal); i >= 0; i = text.IndexOf("Fly d20 ", i + 1, StringComparison.Ordinal)) count++;
            return count;
        }
    }
}
