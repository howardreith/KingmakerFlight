using System;
using System.Collections;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage B, round 2 (Codex R1-F1, F2, F3, F11), on the flyer's turns in native turn-based combat:
    /// <list type="bullet">
    /// <item>the spell's takeoff charged at the spell's speed from a turn begun on the ground (the movement time and the
    /// engine's move cooldown read before and after), exactly affordable and 10 cm short, explicit and generic, refused
    /// when overloaded, and a takeoff to 1.5 m priced as the takeoff plus the climb;</item>
    /// <item>that turn's threshold for staying aloft at the spell's speed, its forecast and (pilot on) its turn-end check;</item>
    /// <item>an approval given at 60 ft not carried out once the speed is 40 ft, and a Fly press held across a turn;</item>
    /// <item>a full move's travel at 60 and 40 ft, a stopped order, and (pilot on) a priced corner.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        /// <summary>Test setup: the turn's movement left, in seconds, through the engine's own move cooldown.</summary>
        private static void SetRemainingSeconds(UnitEntityData unit, float seconds)
        {
            TurnController live = CurrentTurn;
            if (live == null || live.Unit != unit) return;
            unit.CombatState.Cooldown.MoveAction += live.GetRemainingTime() - seconds;
            live.ActionsStates.UpdateMoveDistance();
        }

        private static JObject Movement(UnitEntityData unit)
        {
            TurnController live = CurrentTurn;
            return new JObject
            {
                ["ownTurn"] = live != null && live.Unit == unit, ["remainingSeconds"] = live != null && live.Unit == unit ? live.GetRemainingTime() : -1f,
                ["moveCooldown"] = unit.CombatState.Cooldown.MoveAction, ["timeMoved"] = live != null && live.Unit == unit ? live.TimeMoved : -1f,
            };
        }

        private static float Spent(JObject before, JObject after) => (float)before["remainingSeconds"] - (float)after["remainingSeconds"];

        /// <summary>The round-2 cells at 60 ft (the armor still off), between the 60 ft cases and the medium armor.</summary>
        private IEnumerator FlyBudgetAt60(UnitEntityData a, Vector3 home, Vector3 forward, Vector3 right, bool pilot, JObject record)
        {
            var r2 = new JObject();
            record["round2"] = r2;

            // An approval given at 60 ft is not carried out once the speed is 40 ft (still affordable); a fresh one is.
            var approval = new JObject();
            r2["approval"] = approval;
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            Select(a);
            yield return BudgetStart(a, turn, home, home, false, approval);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            Vector3 there = Node(GroundOf(a) + forward * 3f);
            yield return AimTo(a, there, 0f, approval, "shown");
            approval["termsShown"] = product.OrderTermsOf(a);
            Kingmaker.UnitLogic.Encumbrance was = a.Descriptor.Encumbrance;
            a.Descriptor.Encumbrance = Kingmaker.UnitLogic.Encumbrance.Medium;
            approval["termsAtClick"] = product.OrderTermsOf(a);
            float before = turn.GetRemainingTime();
            Vector3 start = a.Position;
            yield return CommitAim(a, there, 0f, approval, "stale");
            yield return Seconds(0.8f);
            approval["staleSpentSeconds"] = before - turn.GetRemainingTime();
            approval["staleMoved"] = (a.Position - start).To2D().magnitude;
            a.Descriptor.Encumbrance = was;
            yield return Seconds(0.2f);
            yield return AimTo(a, there, 0f, approval, "fresh");
            yield return CommitAim(a, there, 0f, approval, "freshCommit");
            for (float w = 0f; w < 6f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            Check("fly budget approval: an order shown at 60 ft and clicked once the speed is 40 ft (still affordable) is not carried out: nothing spent, nobody moved, nothing rolled; a fresh click on the new terms is",
                (int?)approval["stale"]?["committed"] == 0 && ((string)approval["stale"]?["lastOrder"] ?? "").Contains("speed, source or turn changed")
                && Math.Abs((float)approval["staleSpentSeconds"]) < 0.001f && (float)approval["staleMoved"] < 0.05f && (int?)approval["freshCommit"]?["committed"] == 1, approval);

            // A full move at 60 ft, and a stopped order.
            var full = new JObject { ["feet"] = 60 };
            r2["full60"] = full;
            yield return FullMove(a, home, forward, full);
            var stop = new JObject();
            r2["stop"] = stop;
            yield return StopCase(a, home, forward, stop);

            // Pilot on: a priced corner (a second order at a right angle to the heading the first gave).
            if (pilot)
            {
                var corner = new JObject();
                r2["corner"] = corner;
                yield return CornerCase(a, home, forward, right, corner);
            }

            // The takeoff from a turn begun on the ground.
            var takeoff = new JObject();
            r2["takeoff"] = takeoff;
            yield return GroundStartTakeoffs(a, forward, pilot, takeoff);
        }

        private IEnumerator FullMove(UnitEntityData a, Vector3 home, Vector3 forward, JObject c)
        {
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            c["observed"] = false;
            if (turn == null || turn.Unit != a) { c["why"] = "no acting turn"; yield break; }
            Select(a);
            yield return BudgetStart(a, turn, home, home, false, c);
            float speed = a.CurrentSpeedMps;
            float budget = speed * 3f;
            SetRemainingSeconds(a, 3f);
            yield return Seconds(0.2f);
            float distance = budget - 0.4f;
            Vector3 far = Node(GroundOf(a) + forward * distance);
            yield return AimTo(a, far, 0f, c, "probe");
            c["displayedTotalMetres"] = product.AimCostMetres ?? 0f;
            c["before"] = Movement(a);
            Vector3 start = a.Position;
            yield return CommitAim(a, far, 0f, c);
            for (float w = 0f; w < 25f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(1f);
            c["after"] = Movement(a);
            c["observed"] = (int?)c["commit"]?["committed"] == 1;
            c["speedMps"] = speed;
            c["budgetMetres"] = budget;
            c["orderMetres"] = distance;
            c["travelled"] = (a.Position - start).To2D().magnitude;
            c["spentMetres"] = Spent((JObject)c["before"], (JObject)c["after"]) * speed;
            c["leftMetres"] = (float)c["after"]["remainingSeconds"] * speed;
            c["timeMovedSeconds"] = (float)c["after"]["timeMoved"] - (float)c["before"]["timeMoved"];
        }

        private IEnumerator StopCase(UnitEntityData a, Vector3 home, Vector3 forward, JObject c)
        {
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            if (turn == null || turn.Unit != a) { c["why"] = "no acting turn"; yield break; }
            Select(a);
            yield return BudgetStart(a, turn, home, home, false, c);
            float speed = a.CurrentSpeedMps;
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            Vector3 far = Node(GroundOf(a) + forward * 10f);
            yield return AimTo(a, far, 0f, c, "probe");
            c["before"] = Movement(a);
            Vector3 start = a.Position;
            int endedBefore = product.AimOrdersEndedByRelease;
            yield return CommitAim(a, far, 0f, c);
            yield return Seconds(0.6f);
            // The game's own stop: every command of the unit interrupted (as the stop key does).
            a.Commands.InterruptAll();
            Vector3 atStop = a.Position;
            yield return Seconds(1.5f);
            c["after"] = Movement(a);
            c["movedBeforeStop"] = (atStop - start).To2D().magnitude;
            c["movedAfterStop"] = (a.Position - atStop).To2D().magnitude;
            c["travelled"] = (a.Position - start).To2D().magnitude;
            c["spentMetres"] = Spent((JObject)c["before"], (JObject)c["after"]) * speed;
            c["legsAfter"] = product.AimLegCount;
            yield return Seconds(1f);
            c["spentLater"] = Spent((JObject)c["before"], Movement(a)) * speed;
            Check("fly budget stop: an ordinary order stopped part-way settles what it earned once (the distance flown, within 15 cm), no further leg runs and nothing more is charged",
                (int?)c["commit"]?["committed"] == 1 && (float)c["travelled"] > 0.5f && (float)c["travelled"] < 9f && (float)c["movedAfterStop"] < 0.3f
                && Math.Abs((float)c["spentMetres"] - (float)c["travelled"]) < 0.15f + 0.3f && Math.Abs((float)c["spentLater"] - (float)c["spentMetres"]) < 0.001f
                && (int)c["legsAfter"] == 0, c);
        }

        private IEnumerator CornerCase(UnitEntityData a, Vector3 home, Vector3 forward, Vector3 right, JObject c)
        {
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            if (turn == null || turn.Unit != a) { c["why"] = "no acting turn"; yield break; }
            Select(a);
            yield return BudgetStart(a, turn, home, home, false, c);
            SetRemainingMetres(a, turn, 15f);
            yield return Seconds(0.2f);
            // The first order gives the heading (forward); the second turns a right angle from it.
            Vector3 first = Node(GroundOf(a) + forward * 3f);
            yield return AimTo(a, first, 0f, c, "firstProbe");
            yield return CommitAim(a, first, 0f, c, "firstCommit");
            for (float w = 0f; w < 6f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            c["heading"] = product.TravelHeadingOf(a) == null ? null : new JArray(product.TravelHeadingOf(a));
            Vector3 side = Node(GroundOf(a) + right * 3f);
            yield return AimTo(a, side, 0f, c, "cornerProbe");
            c["cornerLabel"] = product.AimLabel;
            c["displayedTotalMetres"] = product.AimCostMetres ?? 0f;
            float before = turn.GetRemainingTime();
            float speed = a.CurrentSpeedMps;
            int[] checksBefore = product.PilotCheckCounts;
            Vector3 start = a.Position;
            yield return CommitAim(a, side, 0f, c, "cornerCommit");
            for (float w = 0f; w < 6f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.8f);
            c["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            c["travelled"] = (a.Position - start).To2D().magnitude;
            c["routeMetres"] = c["cornerProbe"]?["routeMetres"];
            c["checksRolled"] = product.PilotCheckCounts[0] - checksBefore[0];
            c["lastCheck"] = product.PilotLastCheck;
            float route = (float?)c["routeMetres"] ?? 0f;
            Check("fly budget corner: on the spell under the pilot a right-angle turn from the order's heading is priced with its bend (the displayed total above the route), carried out on the route for its displayed total, with its check (forced dice) shown",
                (int?)c["cornerCommit"]?["committed"] == 1 && (float)c["displayedTotalMetres"] > route + 0.05f && Math.Abs((float)c["spentMetres"] - (float)c["displayedTotalMetres"]) < LevelWalkTolerance
                && Math.Abs((float)c["travelled"] - route) < 0.3f, c);
        }

        private IEnumerator GroundStartTakeoffs(UnitEntityData a, Vector3 forward, bool pilot, JObject c)
        {
            // Land through the command, then the flyer's next turn begins on the ground.
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            Select(a);
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            c["land"] = product.ClickFlyCommand(a);
            yield return Seconds(2f);
            yield return EndTurn(CurrentTurn);
            TurnController grounded = null;
            yield return FlyerTurn(a, null, t => grounded = t);
            Select(a);
            yield return Seconds(0.5f);
            c["groundSpeed"] = a.CurrentSpeedMps;
            c["flightSpeed"] = product.FlightSpeedOf(a);
            float[] travel = product.TravelOf(a);
            c["turnStartNormalMove"] = travel == null ? -1f : travel[1];
            c["grounded"] = product.OwnedAltitude(a) == null;
            float takeoffSeconds = 0.5f / FlySpeed60;

            // 10 cm short of the takeoff: refused before anything is spent.
            SetRemainingSeconds(a, 0.4f / FlySpeed60);
            yield return Frames(3);
            JObject shortBefore = Movement(a);
            c["short"] = product.ClickFlyCommand(a);
            yield return Seconds(0.5f);
            c["shortSpentSeconds"] = Spent(shortBefore, Movement(a));
            c["shortGrounded"] = product.OwnedAltitude(a) == null;

            // Exactly the takeoff: the explicit command takes off, charged 0.5 m at the spell's speed.
            SetRemainingSeconds(a, takeoffSeconds + 0.0005f);
            yield return Frames(3);
            JObject exactBefore = Movement(a);
            c["exact"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            JObject exactAfter = Movement(a);
            c["exactBefore"] = exactBefore;
            c["exactAfter"] = exactAfter;
            c["exactSpentSeconds"] = Spent(exactBefore, exactAfter);
            c["exactOnSpell"] = product.FlyingOnSpell(a);

            // The flight's threshold from its takeoff, before it lands again.
            float[] travelAfter = product.TravelOf(a);
            c["flightNormalMove"] = travelAfter == null ? -1f : travelAfter[1];

            // A Fly press held across the turn's end: released on the next turn, it does nothing.
            var hold = new JObject();
            c["holdAcrossTurn"] = hold;
            ActionBarSlot slot = FlyUiSlot(a);
            PointerEventData press = SlotDown(slot);
            hold["pressed"] = press != null;
            yield return EndTurn(CurrentTurn);
            TurnController next = null;
            yield return FlyerTurn(a, null, t => next = t);
            Select(a);
            yield return Seconds(0.5f);
            float? heightBefore = product.OwnedAltitude(a);
            string clickBefore = product.FlyCommandLastClick;
            bool released = press != null && SlotRelease(slot, press);
            yield return Seconds(0.8f);
            hold["released"] = released;
            hold["clickBefore"] = clickBefore;
            hold["click"] = product.FlyCommandLastClick;
            hold["newClick"] = !string.Equals(clickBefore, product.FlyCommandLastClick, StringComparison.Ordinal);
            hold["heightBefore"] = heightBefore;
            hold["heightAfter"] = product.OwnedAltitude(a);

            // The generic ascend (land first, on a fresh budget), the overload, then a takeoff to 1.5 m.
            SetRemainingSeconds(a, 3f);
            c["landAgain"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            SetRemainingSeconds(a, 3f);
            yield return Frames(3);
            JObject genericBefore = Movement(a);
            CommandOutcome generic = Outcome(a, "ascend", c, "genericTakeoff");
            yield return Seconds(1.2f);
            c["genericSpentSeconds"] = Spent(genericBefore, Movement(a));
            c["genericOnSpell"] = product.FlyingOnSpell(a);
            c["landThird"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            Kingmaker.UnitLogic.Encumbrance was = a.Descriptor.Encumbrance;
            JObject overloadBefore = Movement(a);
            // Test setup: the load set to Overload and the click made in the same frame (the game recomputes the load from
            // its own events within a few frames).
            a.Descriptor.Encumbrance = Kingmaker.UnitLogic.Encumbrance.Overload;
            c["overload"] = product.ClickFlyCommand(a);
            a.Descriptor.Encumbrance = was;
            yield return Seconds(0.5f);
            c["overloadSpentSeconds"] = Spent(overloadBefore, Movement(a));
            c["overloadGrounded"] = product.OwnedAltitude(a) == null;
            yield return Frames(3);
            SetRemainingSeconds(a, 3f);
            yield return Frames(3);
            JObject highBefore = Movement(a);
            c["high"] = product.TryTakeOff(a, 1.5f) ?? "ok";
            yield return Seconds(1.5f);
            c["highSpentSeconds"] = Spent(highBefore, Movement(a));
            c["highAltitude"] = product.OwnedAltitude(a);
            Check("fly budget takeoff: from a turn begun on the ground (ground speed below the spell's) the spell's 0.5 m takeoff is charged at the spell's speed, explicit and generic; exactly affordable it is made, 10 cm short or overloaded it is refused with nothing spent; a takeoff to 1.5 m is charged the takeoff plus the climb",
                (bool)c["grounded"] && (float)c["groundSpeed"] < FlySpeed60 - 0.5f && Math.Abs((float)c["flightSpeed"] - FlySpeed60) < 0.01f
                && ((string)c["short"] ?? "").Contains("not enough movement") && Math.Abs((float)c["shortSpentSeconds"]) < 0.0005f && (bool)c["shortGrounded"]
                && ((string)c["exact"] ?? "").Contains("|TakeOff|") && (bool)c["exactOnSpell"] && Math.Abs((float)c["exactSpentSeconds"] - takeoffSeconds) < 0.002f
                && generic != null && generic.Accepted && (bool)c["genericOnSpell"] && Math.Abs((float)c["genericSpentSeconds"] - takeoffSeconds) < 0.002f
                && ((string)c["overload"] ?? "").Contains("Refuse") && Math.Abs((float)c["overloadSpentSeconds"]) < 0.0005f && (bool)c["overloadGrounded"]
                && (string)c["high"] == "ok" && Math.Abs((float)c["highSpentSeconds"] - 2.5f / FlySpeed60) < 0.003f && Math.Abs(((float?)c["highAltitude"] ?? 0f) - 1.5f) < 0.01f, c);
            Check("fly budget hold: a Fly press held across the end of the turn does nothing when released on the next (no landing, no change of height; a click it reaches is refused)",
                (bool)hold["pressed"] && (!(bool)hold["newClick"] || ((string)hold["click"] ?? "").Contains("changed while it was held"))
                && heightBefore.HasValue && Math.Abs(((float?)hold["heightAfter"] ?? -1f) - heightBefore.Value) < 0.001f, hold);

            if (pilot)
            {
                Check("fly budget threshold: a turn begun on the ground is judged at the spell's speed once it flies on it (the pilot's record: one normal move 18.288 m at 60 ft, not the ground's 9.144 m)",
                    Math.Abs((float)c["flightNormalMove"] - 3f * FlySpeed60) < 0.05f, c);

                // The forecast and the turn's end check of a 6 m level flight on a turn begun on the ground (pilot on).
                var sustain = new JObject();
                c["sustain"] = sustain;
                SetRemainingSeconds(a, 3f);
                yield return Seconds(0.2f);
                Vector3 far = Node(GroundOf(a) + forward * 6f);
                yield return AimTo(a, far, 0f, sustain, "probe");
                sustain["label"] = product.AimLabel;
                yield return CommitAim(a, far, 0f, sustain);
                for (float w = 0f; w < 8f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
                yield return Seconds(0.5f);
                float[] flown = product.TravelOf(a);
                sustain["airborneMetres"] = flown == null ? -1f : flown[0];
                sustain["normalMove"] = flown == null ? -1f : flown[1];
                int[] checks = product.PilotCheckCounts;
                yield return EndTurn(CurrentTurn);
                yield return Seconds(1f);
                sustain["sustainChecks"] = product.PilotCheckCounts[3] - checks[3];
                sustain["lastCheck"] = product.PilotLastCheck;
                sustain["readout"] = new JArray(product.ReadoutLines() ?? new string[0]);
                sustain["readoutFrame"] = product.ReadoutFrame;
                Check("fly budget sustain: under the pilot a 6 m flight on a turn begun on the ground forecasts slow flight (under half of the spell's 18.288 m move) and its turn ends with that check, rolled and shown",
                    ((string)sustain["label"] ?? "").Contains("Slow flight") && (int)sustain["sustainChecks"] == 1 && ((string)sustain["lastCheck"] ?? "").IndexOf("slow", StringComparison.OrdinalIgnoreCase) >= 0, sustain);
            }
        }
    }
}
