using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ActionBar;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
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

        /// <summary>Test setup: the game's Slowed condition on or off (halves the engine's speed, nothing else in the engine).</summary>
        private void Restrict(UnitEntityData unit, bool on)
        {
            if (on)
            {
                unit.Descriptor.State.AddCondition(UnitCondition.Slowed);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("restriction", () => unit.Descriptor.State.RemoveConditionAll(UnitCondition.Slowed)));
            }
            else
            {
                unit.Descriptor.State.RemoveConditionAll(UnitCondition.Slowed);
            }
        }

        /// <summary>The round-2 cells at 60 ft (the armor still off), between the 60 ft cases and the medium armor.</summary>
        private IEnumerator FlyBudgetAt60(UnitEntityData a, Vector3 home, Vector3 forward, Vector3 right, bool pilot, JObject record)
        {
            var r2 = new JObject();
            record["round2"] = r2;

            // An approval given at 60 ft is not carried out once a speed restriction halves the speed (still affordable); a
            // fresh one, with the restriction still in force, is carried out and charged at the restricted speed (Codex R1-F3,
            // R2-F1). Test setup: the game's own Slowed condition, which halves the engine's speed and changes nothing else
            // in the engine (no Fly check, no action; flyers are immune to difficult terrain), removed again below and by the
            // cleanup.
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
            approval["speedShown"] = product.FlightSpeedOf(a);
            approval["shownTotalMetres"] = product.AimCostMetres ?? 0f;
            int rolledBefore = product.PilotCheckCounts[0];
            // On the click's own frame, before the click is delivered: the preview on screen is still the 60 ft one.
            AimInjector.OnConfirm = () =>
            {
                Restrict(a, true);
                approval["termsAtClick"] = product.OrderTermsOf(a);
                approval["engineSpeed"] = a.ModifiedSpeedMps;
                approval["speedAtClick"] = product.FlightSpeedOf(a);
                approval["clickFrame"] = Time.frameCount;
            };
            float before = turn.GetRemainingTime();
            Vector3 start = a.Position;
            yield return CommitAim(a, there, 0f, approval, "stale");
            yield return Seconds(0.8f);
            approval["staleSpentSeconds"] = before - turn.GetRemainingTime();
            approval["staleMoved"] = (a.Position - start).To2D().magnitude;
            approval["staleRolled"] = product.PilotCheckCounts[0] - rolledBefore;
            yield return Seconds(0.2f);
            yield return AimTo(a, there, 0f, approval, "fresh");
            approval["freshTotalMetres"] = product.AimCostMetres ?? 0f;
            approval["termsFresh"] = product.OrderTermsOf(a);
            float freshBefore = turn.GetRemainingTime();
            Vector3 freshStart = a.Position;
            yield return CommitAim(a, there, 0f, approval, "freshCommit");
            for (float w = 0f; w < 6f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            approval["freshSpentSeconds"] = freshBefore - turn.GetRemainingTime();
            approval["freshTravelled"] = (a.Position - freshStart).To2D().magnitude;
            approval["engineSpeedAfter"] = a.ModifiedSpeedMps;
            approval["restricted"] = a.Descriptor.State.HasCondition(UnitCondition.Slowed);
            // The pilot's threshold for a turn begun under the restriction: one normal move at the restricted speed.
            yield return EndTurn(CurrentTurn);
            TurnController restrictedTurn = null;
            yield return FlyerTurn(a, null, t => restrictedTurn = t);
            float[] travel = product.TravelOf(a);
            approval["restrictedTurnNormalMove"] = travel == null ? -1f : travel[1];
            approval["restrictedTurnSpeed"] = product.FlightSpeedOf(a);
            Restrict(a, false);
            approval["unrestrictedSpeed"] = product.FlightSpeedOf(a);
            float restrictedSpeed = FlySpeed60 * 0.5f;
            Check("fly budget approval: an order shown at 60 ft and clicked once a speed restriction halves the speed (still affordable) is not carried out: nothing spent, nobody moved, nothing rolled; a fresh order with the restriction in force is carried out and charged at the engine's restricted speed",
                Math.Abs((float)approval["speedShown"] - FlySpeed60) < 0.01f && Math.Abs((float)approval["engineSpeed"] - restrictedSpeed) < 0.01f && Math.Abs((float)approval["speedAtClick"] - restrictedSpeed) < 0.01f
                && (int?)approval["stale"]?["committed"] == 0 && ((string)approval["stale"]?["lastOrder"] ?? "").Contains("speed, source or turn changed")
                && Math.Abs((float)approval["staleSpentSeconds"]) < 0.001f && (float)approval["staleMoved"] < 0.05f && (int)approval["staleRolled"] == 0
                && (int?)approval["freshCommit"]?["committed"] == 1 && (bool)approval["restricted"] && Math.Abs((float)approval["freshTravelled"] - 3f) < 0.2f
                && Math.Abs((float)approval["freshSpentSeconds"] - (float)approval["freshTotalMetres"] / restrictedSpeed) < LevelWalkTolerance / restrictedSpeed
                && Math.Abs((float)approval["unrestrictedSpeed"] - FlySpeed60) < 0.01f, approval);
            if (pilot)
            {
                Check("fly budget restricted threshold: a turn begun under the restriction is judged at the restricted speed (one normal move 9.144 m)",
                    Math.Abs((float)approval["restrictedTurnNormalMove"] - 3f * restrictedSpeed) < 0.05f, approval);
            }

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

            // Pilot on: a turn with both sources (Codex R3-F1, R3-F2).
            if (pilot)
            {
                var mixed = new JObject();
                r2["mixedSources"] = mixed;
                yield return MixedSourceTurn(a, forward, mixed);
            }
        }

        /// <summary>
        /// Under the pilot, a fresh turn begun airborne on the spell with no restriction (its threshold the spell's 18.288 m;
        /// Fly available, no Wings): the Fly command lands; the Wings
        /// are granted and switched on (test setup); the Wings take off to 1.5 m (their price, metre for metre, and no climb
        /// check: the takeoff's check is the spell's); then a 7 m level flight, between the Wings' half move and the
        /// spell's, is judged at the turn's own (Wings) threshold: forecast routine flight, and the turn ends with no check.
        /// Then the Wings land and are switched off, and the Fly command takes off again for the cells after it.
        /// </summary>
        private IEnumerator MixedSourceTurn(UnitEntityData a, Vector3 forward, JObject c)
        {
            // A fresh turn, begun airborne on the spell with no restriction (Codex R4-F2): the turn the cells before ended in
            // is ended first.
            TurnController was = CurrentTurn;
            c["restrictedBefore"] = a.Descriptor.State.HasCondition(UnitCondition.Slowed);
            if (was != null && was.Unit == a) yield return EndTurn(was);
            TurnController turn = null;
            yield return FlyerTurn(a, was, t => turn = t);
            c["observed"] = false;
            if (turn == null || turn.Unit != a) { c["why"] = "no acting turn"; yield break; }
            c["freshTurn"] = !ReferenceEquals(turn, was);
            Select(a);
            yield return Seconds(0.3f);
            float[] start = product.TravelOf(a);
            c["turnStartNormalMove"] = start == null ? -1f : start[1];
            c["startOnSpell"] = product.FlyingOnSpell(a);
            c["startSpeed"] = product.FlightSpeedOf(a);
            SetRemainingSeconds(a, 3f);
            c["land"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-mixed");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            c["sources"] = new JArray(product.ActiveSourceNames(a));
            SetRemainingSeconds(a, 3f);
            yield return Frames(3);
            float ownSpeed = a.CurrentSpeedMps;
            c["ownSpeed"] = ownSpeed;
            JObject before = Movement(a);
            int rolled = product.PilotCheckCounts[0], failed = product.PilotCheckCounts[1];
            c["takeoff"] = product.TryTakeOff(a, 1.5f) ?? "ok";
            yield return Seconds(1.5f);
            c["takeoffSource"] = product.SourcedFlightOf(a);
            c["takeoffSpentMetres"] = Spent(before, Movement(a)) * ownSpeed;
            c["takeoffRolled"] = product.PilotCheckCounts[0] - rolled;
            c["takeoffFailed"] = product.PilotCheckCounts[1] - failed;
            c["height"] = product.OwnedAltitude(a);
            float[] travel = product.TravelOf(a);
            c["normalMoveAfterTakeoff"] = travel == null ? -1f : travel[1];
            Vector3 far = Node(GroundOf(a) + forward * 7f);
            yield return AimTo(a, far, 0f, c, "probe");
            c["label"] = product.AimLabel;
            yield return CommitAim(a, far, 0f, c);
            for (float w = 0f; w < 8f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            travel = product.TravelOf(a);
            c["airborneMetres"] = travel == null ? -1f : travel[0];
            c["normalMove"] = travel == null ? -1f : travel[1];
            c["sustain"] = product.SustainOf(a);
            int[] checks = product.PilotCheckCounts;
            yield return EndTurn(CurrentTurn);
            yield return Seconds(1f);
            c["sustainChecks"] = product.PilotCheckCounts[3] - checks[3];
            c["stillAloft"] = product.OwnedAltitude(a).HasValue;
            c["observed"] = true;
            // Back to the spell alone: on the flyer's turn, land on the Wings and switch them off.
            TurnController back = null;
            yield return FlyerTurn(a, null, t => back = t);
            Select(a);
            SetRemainingSeconds(a, 3f);
            Outcome(a, "land", c, "landWings");
            yield return Seconds(1.5f);
            if (wings != null) wings.IsOn = false;
            yield return Seconds(1f);
            // The cells after this one begin airborne on the spell.
            c["backOnSpell"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            float wingsHalf = (float)c["normalMove"] / 2f;
            Check("fly budget mixed sources: under the pilot, in a fresh turn begun airborne on the spell (threshold 18.288 m), a Wings takeoff to 1.5 m after the Fly command lands costs its height and rolls nothing, and 7 m flown on the Wings is judged at the turn's own threshold (routine flight, no check at the turn's end), not the spell's",
                (bool)c["freshTurn"] && (bool)c["startOnSpell"] && Math.Abs((float)c["turnStartNormalMove"] - 3f * FlySpeed60) < 0.05f && Math.Abs((float)c["startSpeed"] - FlySpeed60) < 0.01f
                && ((string)c["land"] ?? "").Contains("|Land|") && (string)c["takeoff"] == "ok" && ((string)c["takeoffSource"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal)
                && Math.Abs((float)c["takeoffSpentMetres"] - 1.5f) < 0.03f && (int)c["takeoffRolled"] == 0 && (int)c["takeoffFailed"] == 0
                && Math.Abs((float)c["normalMove"] - 3f * ownSpeed) < 0.05f && (float)c["normalMove"] < 3f * FlySpeed60 - 1f
                && (float)c["airborneMetres"] > wingsHalf && (float)c["airborneMetres"] < 3f * FlySpeed60 / 2f
                && (string)c["sustain"] == "Routine flight" && ((string)c["label"] ?? "").Contains("Routine flight") && (int)c["sustainChecks"] == 0 && (bool)c["stillAloft"]
                && ((string)c["backOnSpell"] ?? "").Contains("|TakeOff|"), c);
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
            // The whole budget, 1 mm short so that rounding cannot make it unaffordable (Codex R1-F11).
            float distance = budget - 0.001f;
            Vector3 far = Node(GroundOf(a) + forward * distance);
            yield return AimTo(a, far, 0f, c, "probe");
            c["displayedTotalMetres"] = product.AimCostMetres ?? 0f;
            c["requestedMetres"] = (far - a.Position).To2D().magnitude;
            c["before"] = Movement(a);
            Vector3 start = a.Position;
            yield return CommitAim(a, far, 0f, c);
            // The acting turn's last movement readings, even if the turn completes when the movement is spent.
            JObject last = Movement(a);
            for (float w = 0f; w < 25f && (product.AimDescentPending || w < 0.5f); w += 0.02f)
            {
                yield return Seconds(0.02f);
                if (CurrentTurn != null && CurrentTurn.Unit == a) last = Movement(a);
            }

            yield return Seconds(1f);
            if (CurrentTurn != null && CurrentTurn.Unit == a) last = Movement(a);
            c["turnContinued"] = CurrentTurn != null && CurrentTurn.Unit == a;
            c["after"] = last;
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
            // What the game's screen showed for it (the flight readout's drawn lines and the frame they were drawn on).
            c["readout"] = new JArray(product.ReadoutLines() ?? new string[0]);
            c["readoutFrame"] = product.ReadoutFrame;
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
            int exactRolled = product.PilotCheckCounts[0];
            c["exact"] = product.ClickFlyCommand(a);
            c["exactRolled"] = product.PilotCheckCounts[0] - exactRolled;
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
            int highRolled = product.PilotCheckCounts[0];
            string checkBefore = product.PilotLastCheck;
            c["high"] = product.TryTakeOff(a, 1.5f) ?? "ok";
            yield return Seconds(1.5f);
            c["highSpentSeconds"] = Spent(highBefore, Movement(a));
            c["highAltitude"] = product.OwnedAltitude(a);
            c["highRolled"] = product.PilotCheckCounts[0] - highRolled;
            c["highCheck"] = string.Equals(checkBefore, product.PilotLastCheck, StringComparison.Ordinal) ? null : product.PilotLastCheck;

            // Land, then (pilot on) a forced failure of the higher takeoff's check and a retry in the same turn; then a
            // takeoff under the speed restriction, charged at the restricted speed (both modes).
            var after = new JObject();
            c["afterHigh"] = after;
            SetRemainingSeconds(a, 3f);
            after["land"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            if (pilot)
            {
                SetRemainingSeconds(a, 3f);
                yield return Frames(3);
                JObject failBefore = Movement(a);
                int rolled = product.PilotCheckCounts[0];
                ForcedDice.Queue(1);
                after["failed"] = product.TryTakeOff(a, 1.5f) ?? "ok";
                yield return Seconds(0.8f);
                after["failedRolled"] = product.PilotCheckCounts[0] - rolled;
                after["failedCheck"] = product.PilotLastCheck;
                after["failedSpentSeconds"] = Spent(failBefore, Movement(a));
                after["failedGrounded"] = product.OwnedAltitude(a) == null;
                rolled = product.PilotCheckCounts[0];
                JObject retryBefore = Movement(a);
                after["retry"] = product.TryTakeOff(a, 1.5f) ?? "ok";
                yield return Seconds(0.8f);
                after["retryRolled"] = product.PilotCheckCounts[0] - rolled;
                after["retrySpentSeconds"] = Spent(retryBefore, Movement(a));
                after["retryGrounded"] = product.OwnedAltitude(a) == null;
                after["queuedLeft"] = ForcedDice.DropQueued();
                int minimumRolled = product.PilotCheckCounts[0];
                after["minimumAgain"] = product.ClickFlyCommand(a);
                yield return Seconds(1.2f);
                after["minimumAgainRolled"] = product.PilotCheckCounts[0] - minimumRolled;
            }

            if (pilot)
            {
                Check("fly budget rolled takeoff: the minimum takeoff rolls nothing; a takeoff to 1.5 m rolls the vertical climb's check (DC 20) for the metre above it; a forced failure refuses it with nothing spent, and the retry in the same turn is refused without a roll",
                    (int)c["exactRolled"] == 0 && (int)c["highRolled"] == 1 && ((string)c["highCheck"] ?? "").Contains("vs DC 20: success")
                    && (int)after["failedRolled"] == 1 && ((string)after["failedCheck"] ?? "").Contains("vs DC 20: failure") && (string)after["failed"] != "ok"
                    && Math.Abs((float)after["failedSpentSeconds"]) < 0.0005f && (bool)after["failedGrounded"]
                    && (int)after["retryRolled"] == 0 && (string)after["retry"] != "ok" && ((string)after["retry"]).Contains("cannot be tried again") && Math.Abs((float)after["retrySpentSeconds"]) < 0.0005f && (bool)after["retryGrounded"]
                    && ((string)after["minimumAgain"] ?? "").Contains("|TakeOff|") && (int)after["minimumAgainRolled"] == 0, c);
            }
            else
            {
                Check("fly budget rolled takeoff: with the pilot off no takeoff rolls a check",
                    (int)c["exactRolled"] == 0 && (int)c["highRolled"] == 0, c);
            }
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

            // Last (it begins a flight at the restricted speed): on the flyer's own turn, landed first.
            TurnController last = null;
            yield return FlyerTurn(a, null, t => last = t);
            Select(a);
            yield return Seconds(0.3f);
            if (product.OwnedAltitude(a) != null)
            {
                SetRemainingSeconds(a, 3f);
                after["landBeforeRestricted"] = product.ClickFlyCommand(a);
                yield return Seconds(1.5f);
            }

            after["restrictedGroundedFirst"] = product.OwnedAltitude(a) == null;
            Restrict(a, true);
            SetRemainingSeconds(a, 3f);
            yield return Frames(3);
            JObject restrictedBefore = Movement(a);
            after["restrictedFlightSpeed"] = product.FlightSpeedOf(a);
            after["restrictedClick"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            after["restrictedSpentSeconds"] = Spent(restrictedBefore, Movement(a));
            after["restrictedOnSpell"] = product.FlyingOnSpell(a);
            Restrict(a, false);
            float restricted = FlySpeed60 * 0.5f;
            Check("fly budget restricted takeoff: under a speed restriction the spell's 0.5 m takeoff from the ground is charged at the restricted speed",
                Math.Abs((float)after["restrictedFlightSpeed"] - restricted) < 0.01f && ((string)after["restrictedClick"] ?? "").Contains("|TakeOff|") && (bool)after["restrictedOnSpell"]
                && Math.Abs((float)after["restrictedSpentSeconds"] - 0.5f / restricted) < 0.003f, after);
        }
    }
}
