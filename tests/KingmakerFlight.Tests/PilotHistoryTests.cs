using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 07 owner review: the bend history follows the turns actually reached and the distance actually flown, so
    /// stopping, cancelling or splitting orders never refreshes, forgets or unlocks a bend.
    /// </summary>
    public static class PilotHistoryTests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static float Rad(float d) => (float)(d * Math.PI / 180.0);

        // Heading north (+Z); a turn of `degrees` to the right gives this direction.
        private static RoutePoint Dir(float degrees, float metres) => P((float)Math.Sin(Rad(degrees)) * metres, (float)Math.Cos(Rad(degrees)) * metres);

        // Records the history as the native side does: each reached turn in order, then the distance flown.
        private static void Fly(TurnTravel travel, BendPlan plan, float flownAfterLastTurn)
        {
            foreach (ReachedTurn turn in plan.Reached) travel.Reach(turn);
            travel.AddFlight(flownAfterLastTurn);
        }

        public static void AStraightOrderStoppedEarlyLeavesTheEarlierBendToBeContinued()
        {
            foreach (float stoppedAfter in new[] { 0f, 0.1f })
            {
                var travel = new TurnTravel("valerie", new object(), 9.144f);
                // A 40-degree turn to the right at the start of an order, then 0.8 m flown.
                BendPlan first = PilotRules.Plan(new[] { P(0, 0), Dir(40, 3) }, 0f, 1f, null, 0f);
                Assert.Equal(1, first.Reached.Count, "the start turn");
                Assert.True(first.Bends.Count == 1 && first.Bends[0].Dc == null, "40 degrees: a bend, no check");
                Fly(travel, first, 0.8f);
                // A straight continuation, stopped before moving or after 0.1 m: no turn reached, history unchanged.
                BendPlan straight = PilotRules.Plan(new[] { P(0, 0), Dir(40, 3) }, (float)Math.Sin(Rad(40)), (float)Math.Cos(Rad(40)), travel.Prior, travel.MetresSincePrior);
                Assert.Equal(0, straight.Reached.Count, "no turn in a straight continuation");
                Assert.True(straight.Bends.Count == 0, "nothing charged");
                travel.AddFlight(stoppedAfter);
                Assert.True(travel.Prior != null && Math.Abs(travel.MetresSincePrior - (0.8f + stoppedAfter)) < 0.0001f, "the bend is still to be continued");
                // A further 40 degrees the same way: one 80-degree bend, DC 15, no second 5 ft.
                ManeuverCost more = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Plan(new[] { P(0, 0), Dir(80, 3) }, (float)Math.Sin(Rad(40)), (float)Math.Cos(Rad(40)), travel.Prior, travel.MetresSincePrior));
                Assert.Equal(15, more.CheckDc ?? 0, "the combined turn needs DC 15 (stopped after " + stoppedAfter + " m)");
                Assert.Near(0f, more.TurnFeeMetres, "its 5 ft was paid by the first part");
            }
        }

        public static void CancellingAnOrderDoesNotUnlockAFailedManeuver()
        {
            var travel = new TurnTravel("valerie", new object(), 9.144f);
            travel.MarkFailed("sharp turn");
            travel.SetPrior(null, 0f); // whatever the history does after a cancelled order
            travel.AddFlight(0.1f);
            Assert.True(travel.HasFailed("sharp turn") && travel.FailedManeuvers.Contains("sharp turn"), "still failed for the turn");
        }

        public static void TheHistoryAfterEachReachedTurnIsWhatWasMadeAndPaidByThen()
        {
            // Two 30-degree turns to the right 1 m apart: a bend at the first (5 ft), sharp at the second (no more fee, DC 15).
            var route = new List<RoutePoint> { P(0, 0), P(0, 3) };
            route.Add(new RoutePoint(route[1].X + Dir(30, 1).X, 0f, route[1].Z + Dir(30, 1).Z));
            route.Add(new RoutePoint(route[2].X + Dir(60, 3).X, 0f, route[2].Z + Dir(60, 3).Z));
            BendPlan plan = PilotRules.Plan(route, null, null, null, 0f);
            Assert.Equal(2, plan.Reached.Count, "two turns");
            Assert.True(plan.Reached[0].Vertex == 1 && Math.Abs(plan.Reached[0].State.SignedDegrees) > 29f && plan.Reached[0].State.DcCovered == null
                && Math.Abs(plan.Reached[0].State.FeePaidMetres - 1.524f) < 0.001f, "after the first: 30 degrees, 5 ft paid, no check");
            Assert.True(plan.Reached[1].Vertex == 2 && Math.Abs(plan.Reached[1].State.SignedDegrees) > 59f && plan.Reached[1].State.DcCovered == 15
                && Math.Abs(plan.Reached[1].State.FeePaidMetres - 1.524f) < 0.001f, "after the second: 60 degrees, still 5 ft, DC 15");
            Assert.True(plan.Bends.Count == 2 && plan.Bends[0].Vertex == 1 && Math.Abs(plan.Bends[0].FeeMetres - 1.524f) < 0.001f && plan.Bends[0].Dc == null
                && plan.Bends[1].Vertex == 2 && plan.Bends[1].FeeMetres == 0f && plan.Bends[1].Dc == 15 && plan.Bends[1].Kind == BendKind.Sharp,
                "5 ft charged at the first turn (a bend by then), DC 15 at the second (sharp by then)");
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, plan);
            Assert.True(Math.Abs(cost.TurnFeeMetres - 1.524f) < 0.001f && cost.CheckDc == 15, "one bend's 5 ft and its DC 15 in all");
        }

        public static void TwoRightAnglesAreTwoBendsAndAFortyFiveDegreeJogIsNone()
        {
            var corners = new[] { P(0, 0), P(0, 3), P(1.2f, 3), P(1.2f, 6) };
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(corners), 2f, 2f, PilotRules.Bends(corners));
            Assert.Equal(2, cost.Bends.Count, "two corners");
            Assert.Near(2f * 1.524f, cost.TurnFeeMetres, "each 5 ft");
            Assert.Equal(15, cost.CheckDc ?? 0, "DC 15");
            Assert.Equal(0, PilotRules.Bends(new[] { P(0, 0), P(0, 3), P(0.8f, 3.8f), P(0.8f, 7) }).Count, "a 45-degree jog adds to nothing");
        }

        public static void ANegligibleStartTurnNeitherJoinsNorRestartsABend()
        {
            BendPlan first = PilotRules.Plan(new[] { P(0, 0), P(1, 0) }, 0f, 1f, null, 0f); // 90 degrees at the start
            BendPlan straight = PilotRules.Plan(new[] { P(0, 0), P(1, 0.01f) }, 1f, 0f, first.Tail, first.TailMetresToEnd); // 0.6 degrees
            Assert.Equal(0, straight.Reached.Count, "no turn");
            Assert.True(straight.Tail == null && Math.Abs(straight.TailMetresToEnd - 2f) < 0.01f, "2 m since the turn: beyond 5 ft, nothing carried");
        }

        public static void AnUnreadableMoveIsUnknownNotZero()
        {
            Assert.Equal(SustainKind.SlowFlight, SustainRules.Classify(true, 12f, null, false), "any flight with the threshold unknown: slow flight, never routine");
            Assert.Equal(SustainKind.Hover, SustainRules.Classify(true, 0f, null, false), "no flight: hover, threshold or not");
            var travel = new TurnTravel("valerie", new object(), null);
            Assert.True(travel.NormalMoveMetres == null && travel.HalfSpeedMetres == null, "unknown stays unknown");
            Assert.True(new TurnTravel("valerie", new object(), 0f).NormalMoveMetres == null, "a zero reading is unknown too");
        }

        public static void AReplacedTurnObjectKeepsTheTurnsRecord()
        {
            var book = new TravelBook();
            object first = new object(), replacement = new object(), next = new object();
            TurnTravel travel = book.For("valerie", first, () => 9.144f);
            travel.AddFlight(2f);
            travel.MarkFailed("steep climb");
            Assert.True(ReferenceEquals(book.Rebind("valerie", replacement), travel), "the same record");
            TurnTravel again = book.For("valerie", replacement, () => 9.144f);
            Assert.True(ReferenceEquals(again, travel) && Math.Abs(again.AirborneMetres - 2f) < 0.0001f && again.HasFailed("steep climb"), "travel and the failure kept");
            TurnTravel fresh = book.For("valerie", next, () => 9.144f);
            Assert.True(!ReferenceEquals(fresh, travel) && fresh.AirborneMetres == 0f && !fresh.HasFailed("steep climb"), "a real next turn starts clean");
        }

        public static void AJogStoppedAfterItsFirstCornerSettlesThatCornerAtTheNextOrder()
        {
            // Planned: +50 then -50 within 5 ft (a jog: nothing charged). Stopped after the first corner, then straight on.
            var route = new List<RoutePoint> { P(0, 0), P(0, 3) };
            route.Add(new RoutePoint(route[1].X + Dir(50, 1).X, 0f, route[1].Z + Dir(50, 1).Z));
            route.Add(new RoutePoint(route[2].X, 0f, route[2].Z + 3f));
            BendPlan jog = PilotRules.Plan(route, null, null, null, 0f);
            Assert.True(jog.Bends.Count == 0, "the whole jog: nothing charged");
            var travel = new TurnTravel("valerie", new object(), 9.144f);
            travel.Reach(jog.Reached[0]);
            travel.AddFlight(0.3f);
            Assert.True(travel.Prior != null && travel.Prior.FeePaidMetres == 0f && Math.Abs(travel.Prior.SignedDegrees) > 49f, "50 degrees made, nothing paid");
            ManeuverCost straight = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Plan(new[] { P(0, 0), Dir(50, 3) }, travel.HeadingX, travel.HeadingZ, travel.Prior, travel.MetresSincePrior));
            Assert.Near(1.524f, straight.TurnFeeMetres, "the 50-degree corner made is charged as the straight order begins");
            Assert.Equal(15, straight.CheckDc ?? 0, "and its DC 15 is required");
        }

        public static void RetryingTheSameCourseAfterAStopDoesNotCountTheTurnTwice()
        {
            var travel = new TurnTravel("valerie", new object(), 9.144f);
            travel.SetHeading(0f, 1f); // arrived heading north
            BendPlan east = PilotRules.Plan(new[] { P(0, 0), P(3, 0) }, 0f, 1f, null, 0f);
            Assert.Equal(15, ManeuverCost.Of(3f, 2f, 2f, east).CheckDc ?? 0, "a right angle");
            travel.Reach(east.Reached[0]); // the turn at the start is made; stopped before 25 cm
            Assert.True(travel.HasHeading && Math.Abs(travel.HeadingX - 3f) < 0.01f && Math.Abs(travel.HeadingZ) < 0.01f, "the heading is the new course");
            ManeuverCost retry = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Plan(new[] { P(0, 0), P(3, 0) }, travel.HeadingX, travel.HeadingZ, travel.Prior, travel.MetresSincePrior));
            Assert.True(retry.CheckDc == null && retry.TurnFeeMetres == 0f, "the same course again: no second turn, no reversal");
        }

        public static void ATurnSplitIntoTwoOrdersIsJudgedOnItsSingleTurnsLikeOneOrder()
        {
            // +35, +35, -35 within 5 ft: one order and the same split before -35 cost the same.
            var route = new List<RoutePoint> { P(0, 0), P(0, 3) };
            route.Add(new RoutePoint(route[1].X + Dir(35, 1).X, 0f, route[1].Z + Dir(35, 1).Z));
            route.Add(new RoutePoint(route[2].X + Dir(70, 1).X, 0f, route[2].Z + Dir(70, 1).Z));
            route.Add(new RoutePoint(route[3].X + Dir(35, 3).X, 0f, route[3].Z + Dir(35, 3).Z));
            ManeuverCost whole = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, PilotRules.Plan(route, null, null, null, 0f));
            var first = route.Take(4).ToList();
            BendPlan a = PilotRules.Plan(first, null, null, null, 0f);
            PilotRules.FinalHeading(first, out float hx, out float hz);
            var second = route.Skip(3).ToList();
            ManeuverCost b = ManeuverCost.Of(AimRoute.Length(second), 2f, 2f, PilotRules.Plan(second, hx, hz, a.Tail, a.TailMetresToEnd));
            ManeuverCost costA = ManeuverCost.Of(AimRoute.Length(first), 2f, 2f, a);
            Assert.Near(whole.TurnFeeMetres, costA.TurnFeeMetres + b.TurnFeeMetres, "split or not, the same turn charges");
            // The checks follow each order's own course: in one order the closing -35 makes the whole bend 35 degrees (no
            // check); ordered on its own, the first part is a 70-degree sharp turn (DC 15), and the second needs nothing more.
            Assert.True(whole.CheckDc == null && costA.CheckDc == 15 && b.CheckDc == null, "checks per order's own course");
        }

        public static void AnUnpaidCornerIsSettledAlsoAfterTheFlyerMovedOnMoreThanFiveFeet()
        {
            var unpaid = new PriorBend(50f, 0f, null);
            ManeuverCost next = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Plan(new[] { P(0, 0), P(0, 3) }, 0f, 1f, unpaid, 3f));
            Assert.Near(1.524f, next.TurnFeeMetres, "the 50-degree corner made is charged, though the flyer is 3 m past it");
            Assert.Equal(15, next.CheckDc ?? 0, "and its DC 15 required");
            ManeuverCost paid = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Plan(new[] { P(0, 0), P(0, 3) }, 0f, 1f, new PriorBend(50f, 1.524f, 15), 3f));
            Assert.True(paid.TurnFeeMetres == 0f && paid.CheckDc == null, "a corner already paid and checked is not charged again");
        }
    }
}
