using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The owner's review of candidate 2, as supplied, with the two adaptations the review invites: the projected turn end
    /// is now a quote field, so both quotes are given it (with an unchanged-risk control added), and the walk cases supply the
    /// walk's own tick evidence (the reservation now attributes movement), with an unrelated-debit control added.
    /// </summary>
    public static class ReviewS07Candidate2Tests
    {
        private static FlyModifier Fly2 => FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0, Size = CreatureSize.Medium },
            ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"));

        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        public static void TheSameMeasuredArcKeepsItsFeeAndCheckWhenSplit()
        {
            var route = new[] { P(0, 0), P(0, 2), P(0.5f, 2.58f), P(0.75f, 3.31f), P(2.5f, 4.31f) };
            var first = route.Take(4).ToArray();
            var last = route.Skip(3).ToArray();
            var whole = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, PilotRules.Plan(route, null, null, null, 0f));
            var a = PilotRules.Plan(first, null, null, null, 0f);
            var travel = new TurnTravel("valerie", new object(), 9.144f);
            Assert.True(a.Reached.Count == 1 && a.Reached[0].Vertex == 1, "first corner");
            travel.Reach(a.Reached[0]);
            travel.AddFlight(AimRoute.Length(first.Skip(1).ToArray()));
            PilotRules.FinalHeading(first, out float hx, out float hz);
            var b = PilotRules.Plan(last, hx, hz, travel.Prior, travel.MetresSincePrior);
            var left = ManeuverCost.Of(AimRoute.Length(first), 2f, 2f, a);
            var right = ManeuverCost.Of(AimRoute.Length(last), 2f, 2f, b);
            float splitFee = left.TurnFeeMetres + right.TurnFeeMetres;
            int splitDc = Math.Max(left.CheckDc ?? 0, right.CheckDc ?? 0);
            Assert.True(Math.Abs(whole.TurnFeeMetres - splitFee) < 0.0001f && (whole.CheckDc ?? 0) == splitDc,
                "spacing " + travel.MetresSincePrior + " m, whole fee/DC " + whole.TurnFeeMetres + "/" + (whole.CheckDc ?? 0)
                + ", split " + splitFee + "/" + splitDc);
        }

        public static void AnUnflownReturnCannotAuthorizeALockedSharpTurn()
        {
            // Same shape as PilotHistoryTests.AJogStoppedAfterItsFirstCornerSettlesThatCornerAtTheNextOrder.
            var route = new[] { P(0, 0), P(0, 3), P(0.76604444f, 3.6427876f), P(0.76604444f, 6.6427876f) };
            var travel = new TurnTravel("valerie", new object(), 9.144f);
            travel.MarkFailed("sharp turn");
            var check = new PilotCheckContext
            {
                FailedThisTurn = travel.FailedManeuvers,
                Modifier = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2, ArmorCheckPenalty = 0,
                    Size = CreatureSize.Medium }, ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"))
            };
            var cost = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, PilotRules.Plan(route, null, null, null, 0f));
            Assert.True(cost.Reached.Count == 2 && Math.Abs(cost.Reached[0].State.SignedDegrees) > 49f, "two real turns");
            var offer = AimPlan.Quote(2f, 2f, cost.RouteMetres, null, CombatMode.TurnBased, true, 15f, null, cost, check);
            Assert.True(!offer.Allowed && offer.Refusal.Contains("failed sharp turn"),
                "a stoppable 50-degree prefix was allowed despite the lock, fee " + cost.TurnFeeMetres + ", DC " + (cost.CheckDc ?? 0));
        }

        private static AimQuote Level(float length)
        {
            var line = new[] { P(0, 0), P(0, 4.59f) };
            AimRoute.StartAt(line, P(0, 4.59f - length));
            length = AimRoute.Length(line);
            var cost = ManeuverCost.Of(length, 2f, 2f, PilotRules.Bends(line));
            return AimPlan.Quote(2f, 2f, length, null, CombatMode.TurnBased, true, 15f, null, cost, null);
        }

        public static void AWorseProjectedTurnEndNeedsFreshApproval()
        {
            // Character shifted 4 cm during recheck without voluntary travel credit.
            // Once projection is a quote field, populate both quotes with the same actor and normal move here.
            var shown = Level(4.59f);
            var now = Level(4.55f);
            // Adaptation: the projection is a quote field; both quotes get it for the same actor (no travel yet, 30 ft).
            AimPlan.Project(ref shown, 0f, 9.144f, false, Fly2);
            AimPlan.Project(ref now, 0f, 9.144f, false, Fly2);
            Assert.True(shown.Allowed && now.Allowed, "eligible");
            Assert.Equal(SustainKind.Routine, SustainRules.Classify(true, shown.Pilot.RouteMetres, 9.144f, false), "shown");
            Assert.Equal(SustainKind.SlowFlight, SustainRules.Classify(true, now.Pilot.RouteMetres, 9.144f, false), "actual recheck");
            Assert.True(AimApproval.Of(shown).Refusal(now, 2f, false) != null,
                "a cheaper move changed no check to possible forced landing");
        }

        private static FlightControls Hover(out FakeBody body)
        {
            body = new FakeBody("valerie");
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            Assert.True(controls.ExecuteTo(body, 3f, new ControlContext { PartyControllable = true }).Accepted, "setup");
            return controls;
        }

        public static void AnUnaffordableOneMetreClimbMustNotDescribeATwoMetreRise()
        {
            var controls = Hover(out FakeBody body);
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true,
                Budget = new FakeBudget { Remaining = 0.1f }, AscentFactor = 2f };
            var order = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(!order.Accepted && order.Refusal.Contains("6.6 ft") && !order.Refusal.Contains("6.6 ft of altitude"), order.Refusal);
        }

        // Model the reported walk as the only movement debit. Check the final height and total.
        private static void Walk(float factor, float spare = 0f)
        {
            var controls = Hover(out FakeBody body);
            float speed = 3.048f;
            var budget = new FakeBudget { Speed = speed, Remaining = (3f + factor + spare) / speed };
            var reservation = new OrderReservation(3f, factor, speed, budget.Remaining);
            budget.Spend("valerie", 3.0507f / speed);
            // Adaptation: the walk's own evidence, as the native side observes it (a 60 fps tick of the engine's movement,
            // and the engine's own count of the walk's movement time: the whole debit is the walk).
            reservation.ObserveWalkTick(1f / 60f);
            reservation.RecordWalkTime(3.0507f / speed);
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true,
                Budget = budget, AscentFactor = factor };
            var result = ApprovedOrder.Arrive(controls, body, 4f, context, reservation, out OrderSettlement settlement);
            Assert.True(result.Accepted && Math.Abs((result.Altitude ?? 0f) - 4f) < 0.0001f && budget.Remaining * speed >= spare - 0.0001f,
                settlement.Outcome + " / " + result.Refusal + " / height " + body.NativeHeight + " / left " + budget.Remaining * speed);
        }

        public static void ACheaperOrderWithTheSameForecastIsStillApproved()
        {
            var shown = Level(4.59f);
            var now = Level(4.58f);
            AimPlan.Project(ref shown, 0f, 9.144f, false, Fly2);
            AimPlan.Project(ref now, 0f, 9.144f, false, Fly2);
            Assert.True(shown.ProjectedSustain == SustainKind.Routine && now.ProjectedSustain == SustainKind.Routine, "routine both");
            Assert.True(AimApproval.Of(shown).Refusal(now, 2f, false) == null, "a cheaper order with the same forecast stands");
        }

        public static void ARefusedOrderShowsNoProjectedTurnEnd()
        {
            var line = new[] { P(0, 0), P(0, 4f) };
            var cost = ManeuverCost.Of(4f, 2f, 2f, PilotRules.Bends(line));
            var refused = AimPlan.Quote(2f, 2f, 4f, null, CombatMode.TurnBased, true, 1f, null, cost, null);
            AimPlan.Project(ref refused, 0f, 9.144f, false, Fly2);
            Assert.True(!refused.Allowed && refused.ProjectedSustain == null && AimPlan.ProjectionText(refused) == null, "no hypothetical outcome for a refused order");
        }

        public static void AnUnrelatedDebitDuringTheWalkIsNotForgiven()
        {
            var controls = Hover(out FakeBody body);
            float speed = 3.048f;
            var budget = new FakeBudget { Speed = speed, Remaining = 5f / speed };
            var reservation = new OrderReservation(3f, 2f, speed, budget.Remaining);
            budget.Spend("valerie", 3.0507f / speed);
            budget.Spend("valerie", 0.2f / speed); // spent by something else meanwhile
            reservation.ObserveWalkTick(1f / 60f);
            reservation.RecordWalkTime(3.0507f / speed); // the engine counted only the walk
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f };
            var result = ApprovedOrder.Arrive(controls, body, 4f, context, reservation, out OrderSettlement settlement);
            Assert.True(!result.Accepted && (settlement.Outcome == OrderSettlement.BeyondBound || settlement.Outcome == OrderSettlement.Unexplained) && Math.Abs(body.NativeHeight - 3f) < 0.0001f,
                "the other debit is not restored: " + settlement.Outcome + " / " + result.Refusal);
        }

        public static void AfterAFiveFootStepNoHeightChangeButALanding()
        {
            var controls = Hover(out FakeBody body);
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = new FakeBudget(), AscentFactor = 2f,
                PilotMovementRefusal = "after a five-foot step this turn the character cannot move further" };
            Assert.Contains("five-foot step", controls.Execute(body, FlightCommand.Ascend, context).Refusal, "no climb");
            Assert.Contains("five-foot step", controls.Execute(body, FlightCommand.Descend, context).Refusal, "no descent");
            Assert.True(controls.Execute(body, FlightCommand.Land, context).Accepted, "a landing is still possible");
        }

        public static void AConfirmedNativeWalkAtThirtyFeetLeavesTheApprovedClimbWithPilot() => Walk(2f);
        public static void AConfirmedNativeWalkAtThirtyFeetLeavesTheApprovedClimbWithoutPilot() => Walk(1f);
        public static void TheSameWalkWithBudgetToSpareCannotExceedTheQuote() => Walk(2f, 1f);
    }
}
