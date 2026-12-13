using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The mouse elevation gesture and the combined order's quote.</summary>
    public static class AimPlanTests
    {
        private static readonly AltitudeLimits Limits = new AltitudeLimits(0.5f, 9f);

        public static void VerticalMotionStepsWholeMetresAfterADeadZone()
        {
            Assert.Equal(3f, AimGesture.TargetHeight(3f, 0f, Limits), "no motion");
            Assert.Equal(3f, AimGesture.TargetHeight(3f, 12f, Limits), "inside the dead zone");
            Assert.Equal(3f, AimGesture.TargetHeight(3f, -11f, Limits), "inside the dead zone, down");
            Assert.Equal(4f, AimGesture.TargetHeight(3f, 13f, Limits), "just past it: one metre up");
            Assert.Equal(4f, AimGesture.TargetHeight(3f, 51f, Limits), "still one metre (stable steps)");
            Assert.Equal(5f, AimGesture.TargetHeight(3f, 53f, Limits), "two metres");
            Assert.Equal(2f, AimGesture.TargetHeight(3f, -13f, Limits), "down lowers");
        }

        public static void TheTargetStaysWithinTheAltitudeLimits()
        {
            Assert.Equal(9f, AimGesture.TargetHeight(8f, 400f, Limits), "ceiling");
            Assert.Equal(0.5f, AimGesture.TargetHeight(1f, -400f, Limits), "lowest airborne height, never the ground");
            Assert.Equal(0.5f, AimGesture.TargetHeight(0.5f, -13f, Limits), "already lowest");
        }

        // One second of frames with the pointer where it is (no pointer motion), at 60 frames a second.
        private static float Hold(float offset, float pointerY, float screenHeight, float startHeight, float seconds)
        {
            for (int frame = 0; frame < (int)(seconds * 60f); frame++) offset = AimGesture.Advance(offset, 0f, pointerY, screenHeight, 1f / 60f, startHeight, Limits);
            return offset;
        }

        public static void APointPinnedNearTheTopEdgeStillReachesTheCeiling()
        {
            // The owner review's example: a 1080 px screen, Ctrl down at y = 1000 while flying at 3 m. The pointer can rise
            // only to y = 1079: 79 px, which is two steps (5 m).
            float offset = AimGesture.Advance(0f, 79f, 1079f, 1080f, 0f, 3f, Limits);
            Assert.Equal(5f, AimGesture.TargetHeight(3f, offset, Limits), "the pointer's own travel reaches 5 m");
            // Pushed against the top edge, the motion keeps accumulating: the ceiling is reached, and no farther.
            offset = Hold(offset, 1079f, 1080f, 3f, 3f);
            Assert.Equal(9f, AimGesture.TargetHeight(3f, offset, Limits), "held at the top edge: 9 m");
            // Moving back down responds at once: the motion never ran past the ceiling's reach.
            float back = AimGesture.Advance(offset, -20f, 1059f, 1080f, 1f / 60f, 3f, Limits);
            Assert.Equal(8f, AimGesture.TargetHeight(3f, back, Limits), "20 px back down: one metre lower at once");
        }

        public static void APointPinnedNearTheBottomEdgeStillReachesTheLowestHeight()
        {
            // Ctrl down at y = 60 while flying at 9 m: the pointer can fall only 60 px (two steps, 7 m).
            float offset = AimGesture.Advance(0f, -60f, 0f, 1080f, 0f, 9f, Limits);
            Assert.Equal(7f, AimGesture.TargetHeight(9f, offset, Limits), "the pointer's own travel reaches 7 m");
            offset = Hold(offset, 0f, 1080f, 9f, 5f);
            Assert.Equal(0.5f, AimGesture.TargetHeight(9f, offset, Limits), "held at the bottom edge: the lowest airborne height");
        }

        public static void AwayFromTheEdgesOnlyThePointersOwnMotionCounts()
        {
            float offset = AimGesture.Advance(0f, 53f, 353f, 1080f, 1f / 60f, 3f, Limits);
            Assert.Equal(53f, offset, "the pointer's motion, as before");
            Assert.Equal(53f, Hold(offset, 353f, 1080f, 3f, 5f), "holding still in mid-screen changes nothing");
            Assert.Equal(5f, AimGesture.TargetHeight(3f, offset, Limits), "two steps");
            // A long frame never jumps: the edge's push is capped at a tenth of a second per frame.
            float jump = AimGesture.Advance(0f, 0f, 1079f, 1080f, 5f, 3f, Limits);
            Assert.True(jump <= 8.01f, "one long frame at the edge adds at most 8 px: " + jump);
            Assert.True(AimGesture.Hint.Contains("edge"), "the hint says how to keep going: " + AimGesture.Hint);
            // The gesture's key is Ctrl (the owner's change: Shift is the game's five-foot step and add-to-selection key).
            Assert.Equal("Ctrl", AimGesture.Modifier, "the key the hints name");
            Assert.True(AimGesture.HintConfirm.Contains("Release Ctrl") && !(AimGesture.Hint + AimGesture.HintConfirm).Contains("Shift"), "the aiming hint names it: " + AimGesture.HintConfirm);
            // The hints are lines of the altitude readout (second review round): the persistent one is short.
            Assert.Equal("Ctrl + mouse to aim", AimGesture.SelectedHint, "the persistent hint");
            Assert.Equal("(PgUp/PgDn altitude, End land, Ctrl + mouse to aim)", AimGesture.ReadoutKeys(true), "in the line of the character the gesture would aim for");
            Assert.Equal("(PgUp/PgDn altitude, End land)", AimGesture.ReadoutKeys(false), "and not in any other character's line");
            // While a click waits for its route, releasing Ctrl no longer cancels: the readout does not say it does.
            Assert.True(AimGesture.HintWaiting.Contains("Esc") && !AimGesture.HintWaiting.Contains("Release"), "the waiting line names the one way to cancel: " + AimGesture.HintWaiting);
        }

        public static void ABusyCharacterIsRefusedInThePreviewAsAtTheClick()
        {
            AimQuote quote = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.OutOfCombat, false, 0f, AimPlan.Busy);
            Assert.True(!quote.Allowed && quote.Refusal == AimPlan.Busy, "the previous order refuses the new one");
            Assert.True(AimPlan.Label(quote).Contains("refused") && AimPlan.Label(quote).Contains("still being carried out"), "the label says so before the click: " + AimPlan.Label(quote));
        }

        // Two navmesh nodes one above the other: the destination is the lower floor's node; the upper floor's node is
        // connected to the flyer.
        private static readonly object LowerFloorNode = new object(), UpperFloorNode = new object();
        private static readonly RoutePoint Pinned = new RoutePoint(10f, 0f, 4f);

        private static List<RoutePoint> PathEndingAt(float y) => new List<RoutePoint>
        {
            new RoutePoint(0f, y, 0f), new RoutePoint(5f, y, 1f), new RoutePoint(10f, y, 4f),
        };

        public static void ARouteMustEndOnTheDestinationsOwnNodeNotOnOneAboveOrBelowIt()
        {
            // The search ended on the upper floor, 4 m straight above the pinned point: horizontally it is exactly there.
            string refusal = AimRoute.Accept(true, PathEndingAt(4f), UpperFloorNode, LowerFloorNode, 4f, Pinned, out List<RoutePoint> route);
            Assert.Equal(AimRoute.NoRoute, refusal, "a path ending on the floor above is not the route to the pinned point");
            Assert.True(route == null, "and no route is produced");
            // A resolver that looks the end point up without regard to floor would prefer the upper node (it is the one the
            // path ends on); the decision does not consult one, so it cannot be led to the wrong node.
            Func<RoutePoint, object> unrestrictedNearest = point => UpperFloorNode;
            Assert.True(!ReferenceEquals(unrestrictedNearest(Pinned), LowerFloorNode), "the unrestricted lookup prefers the wrong node here");
            // The search's end node unknown, and the last point 4 m off the destination node's surface: still refused.
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, PathEndingAt(4f), null, LowerFloorNode, 4f, Pinned, out route), "an unknown end node far from the destination's surface");
        }

        public static void AnAcceptedRouteKeepsThePathfindersPointsAndEndsAtThePinnedPoint()
        {
            List<RoutePoint> path = PathEndingAt(0.02f);
            string refusal = AimRoute.Accept(true, path, LowerFloorNode, LowerFloorNode, 0.02f, Pinned, out List<RoutePoint> route);
            Assert.Null(refusal, "the search ended on the destination's own node");
            Assert.Equal(3, route.Count, "every point of the path is kept");
            Assert.True(route[0].X == 0f && route[0].Y == 0.02f && route[1].X == 5f && route[1].Y == 0.02f && route[1].Z == 1f, "the pathfinder's own points, not looked up again");
            Assert.True(route[2].X == Pinned.X && route[2].Y == Pinned.Y && route[2].Z == Pinned.Z, "the last point is the pinned point itself");
            // The end node unknown, but the last point lies on the destination node's own surface (a shared edge or corner).
            Assert.Null(AimRoute.Accept(true, PathEndingAt(0f), null, LowerFloorNode, 0f, Pinned, out route), "a last point on the destination node itself");
            Assert.Null(AimRoute.Accept(true, PathEndingAt(0f), UpperFloorNode, LowerFloorNode, 0.03f, Pinned, out route), "another node's name, the same place on the destination node");
            // A pinned point given a little above the terrain: the last point is within the tolerance of the node's surface.
            Assert.Null(AimRoute.Accept(true, PathEndingAt(0.2f), null, LowerFloorNode, 0.2f, Pinned, out route), "0.2 m off the surface is still that node");
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, PathEndingAt(0.3f), null, LowerFloorNode, 0.3f, Pinned, out route), "0.3 m off the surface is not");
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, PathEndingAt(2f), null, LowerFloorNode, 2f, Pinned, out route), "2 m off the surface is another level");
        }

        public static void AnIncompleteOrMisplacedPathIsNoRoute()
        {
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(false, PathEndingAt(0f), LowerFloorNode, LowerFloorNode, 0f, Pinned, out List<RoutePoint> route), "an incomplete search");
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, new List<RoutePoint> { Pinned }, LowerFloorNode, LowerFloorNode, 0f, Pinned, out route), "a path of one point");
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, PathEndingAt(0f), LowerFloorNode, null, 0f, Pinned, out route), "no destination node");
            var elsewhere = new List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(9.5f, 0f, 4f) };
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(true, elsewhere, LowerFloorNode, LowerFloorNode, 0f, Pinned, out route), "a path that ends half a metre from the pinned point");
        }

        public static void TheOwnersExampleQuotesSixMetresAndNeedsAllOfThem()
        {
            // A 4 m ordinary route and a climb from 3 m to 5 m, on the flyer's own turn.
            AimQuote five = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 5f);
            Assert.Equal(6f, five.CostMetres, "route plus the climb");
            Assert.True(!five.Allowed && five.Refusal.Contains("not enough movement left"), "5 m left: refused before either leg: " + five.Refusal);
            Assert.True(!AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 5.995f).Allowed, "no slack: 5.995 m does not cover 6 m");
            AimQuote six = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 6f);
            Assert.True(six.Allowed, "6 m left: allowed");
            Assert.Equal(AimSequence.MoveThenClimb, six.Sequence, "in turn-based combat the move first, then the climb");
            Assert.Equal("5.0 m (climbs on arrival) · costs 19.7 ft of 19.7 ft left", AimPlan.Label(six), "label names the sequence");
            // Sprint 08: out of combat the climb is flown along the route (one continuous flight), no longer first.
            Assert.Equal(AimSequence.Diagonal, AimPlan.Quote(3f, 5f, 4f, null, CombatMode.OutOfCombat, false, 0f).Sequence, "out of combat one continuous flight");
        }

        public static void TheLegOrderFollowsTheHeightChange()
        {
            // Sprint 08: out of combat a descent is flown along the route; in turn-based combat (this build) after the move.
            Assert.Equal(AimSequence.Diagonal, AimPlan.SequenceFor(4f, 5f, 3f), "out of combat the descent along the way");
            Assert.Equal(AimSequence.Diagonal, AimPlan.SequenceFor(4f, 3f, 5f), "out of combat the climb along the way");
            Assert.Equal(AimSequence.MoveThenDescend, AimPlan.SequenceFor(4f, 5f, 3f, true), "turn-based: descent after the move");
            Assert.Equal(AimSequence.MoveOnly, AimPlan.SequenceFor(4f, 3f, 3f), "level move");
            Assert.Equal(AimSequence.VerticalOnly, AimPlan.SequenceFor(0f, 3f, 6f), "above its own ground point");
            Assert.Equal(3f, AimPlan.Quote(3f, 6f, 0f, null, CombatMode.TurnBased, true, 10f).CostMetres, "a vertical-only order costs its height");
        }

        public static void OutOfCombatIsFreeAndOtherTurnsOrBadRoutesAreRefused()
        {
            AimQuote free = AimPlan.Quote(3f, 5f, 12f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.True(free.Allowed && !free.Charged && free.CostMetres == 0f, "free out of combat");
            Assert.True(AimPlan.Label(free).Contains("free out of combat"), AimPlan.Label(free));
            AimQuote notMine = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, false, 30f);
            Assert.True(!notMine.Allowed && notMine.Refusal.Contains("not this character's turn"), "out of turn");
            AimQuote unreachable = AimPlan.Quote(3f, 5f, 0f, "no route to that point", CombatMode.TurnBased, true, 30f);
            Assert.True(!unreachable.Allowed && AimPlan.Label(unreachable).Contains("refused: no route to that point"), "unreachable");
            AimQuote nothing = AimPlan.Quote(3f, 3f, 0f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.True(!nothing.Allowed, "no route and no height change is nothing to do");
            AimQuote blocked = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 30f, "the character is not airborne");
            Assert.True(blocked.Refusal == "the character is not airborne", "another refusal comes first");
        }

        // An approved order at 3 m/s: a 5.004 m route and a 1 m climb, with exactly the displayed total left.
        private static OrderReservation Approved(FakeBudget budget, float route = 5.004f, float vertical = 1f)
        {
            budget.Speed = 3f;
            budget.Remaining = (route + vertical) / 3f;
            return new OrderReservation(route, vertical, budget.Speed, budget.Remaining);
        }

        // The product's own arrival path (FlightApi.ExecuteTo calls exactly this).
        private static ControlResult Arrive(FlightControls controls, FakeBody body, FakeBudget budget, OrderReservation reservation, float target) =>
            ApprovedOrder.Arrive(controls, body, target, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget }, reservation, out OrderSettlement _);

        private static FlightControls Airborne(FakeBody body, float altitude)
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            ControlResult up = controls.ExecuteTo(body, altitude, new ControlContext { PartyControllable = true });
            Assert.True(up.Accepted, "airborne for the order: " + up);
            return controls;
        }

        public static void AnApprovedOrderWhoseWalkCostsAFewMillimetresMoreStillCompletesWithinItsDisplayedTotal()
        {
            // The owner-review regression (run 20261210T025517Z): exactly the quote left; the native walk is charged 5.011 m
            // for the previewed 5.004 m. Before, 0.993 m was left and the 1 m climb was refused after the move.
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            OrderReservation approved = Approved(budget);
            float total = budget.Remaining;
            budget.Spend("valerie", 5.011f / 3f); // the game's own charge for the walk
            ControlResult climb = Arrive(controls, body, budget, approved, 6f);
            Assert.True(climb.Accepted && climb.Altitude == 6f, "the approved climb is carried out: " + climb);
            Assert.True(budget.Remaining >= -1e-5f, "never more than the turn had: " + budget.Remaining);
            Assert.Near(total, total - budget.Remaining, "the order as a whole cost exactly the displayed total");
            Assert.True(total - budget.Remaining <= approved.TotalMetres / 3f + 1e-5f, "and never more than it");
        }

        public static void AWalkAtOrUnderItsPreviewedRouteIsChargedAsBeforeAndTheOrderCostsLess()
        {
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            OrderReservation approved = Approved(budget);
            float total = budget.Remaining;
            budget.Spend("valerie", 4.95f / 3f); // stopped 5 cm short, as most walks do
            ControlResult climb = Arrive(controls, body, budget, approved, 6f);
            Assert.True(climb.Accepted && climb.Altitude == 6f, "carried out: " + climb);
            Assert.Near(1f / 3f, climb.SpentSeconds, "the climb is charged in full");
            Assert.Near((4.95f + 1f) / 3f, total - budget.Remaining, "the order cost the walk plus the climb, under the displayed total");
        }

        public static void AWalkChargedFarMoreThanItsRouteIsNotSettledAndTheOrdinaryRuleDecides()
        {
            // 7 cm over a route of one piece: beyond the bound. Nothing is forgiven, and with exactly the total approved
            // the movement left does not cover the climb: refused by the ordinary rule, nothing written or charged.
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            OrderReservation approved = Approved(budget);
            budget.Spend("valerie", (5.004f + OrderReservation.RouteVarianceMetres + 0.02f) / 3f);
            Assert.Equal(OrderSettlement.BeyondBound, approved.Settle(budget.Remaining, budget.Speed).Outcome, "not settled");
            float left = budget.Remaining;
            int writes = body.Writes;
            ControlResult climb = Arrive(controls, body, budget, approved, 6f);
            Assert.True(!climb.Accepted && climb.Refusal.Contains("not enough movement"), "refused by the ordinary rule: " + climb);
            Assert.Equal(5f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "the height is unchanged");
            Assert.Equal(writes, body.Writes, "nothing written");
            Assert.Near(left, budget.Remaining, "nothing more charged");

            // The same walk with movement to spare: the climb is made at its ordinary cost. (A first version of this
            // rule refused it outright, with movement left for it: run 20261210T180535Z.)
            budget.Remaining = 2f;
            ControlResult paid = Arrive(controls, body, budget, approved, 6f);
            Assert.True(paid.Accepted && paid.Altitude == 6f, "carried out: " + paid);
            Assert.Near(1f / 3f, paid.SpentSeconds, "at its ordinary cost");
        }

        public static void ARouteOfSeveralPiecesIsAllowedTheBoundForEachPiece()
        {
            // Run 20261210T180535Z: a route walked in six pieces, each a new start, charged about 6 cm more than its
            // length. One piece allows 5 cm; six allow 30 cm, and never more than the height change.
            var one = new OrderReservation(3f, 1f, 3f, 2f);
            var six = new OrderReservation(3f, 1f, 3f, 2f, 6);
            Assert.Near(0.05f, one.SettledUpToMetres, "one piece");
            Assert.Near(0.30f, six.SettledUpToMetres, "six pieces");
            Assert.Near(0.5f, new OrderReservation(3f, 0.5f, 3f, 2f, 20).SettledUpToMetres, "never more than the height change");
            // Exactly at the bound in metres, a hair over it in floats (review of the corrections: three pieces, 4.05 m,
            // 2.4 m/s, the turn from 2.25 s to 0.5 s): within the bound.
            var three = new OrderReservation(4.05f, 1f, 2.4f, 2.25f, 3);
            Assert.Equal(OrderSettlement.Settled, three.Settle(0.5f, 2.4f).Outcome, "an excess at the bound is settled");
            Assert.Equal(OrderSettlement.BeyondBound, three.Settle(0.5f - 0.001f, 2.4f).Outcome, "2.4 mm past it is not");
            float after = 2f - 3.0585f / 3f;
            Assert.Equal(OrderSettlement.BeyondBound, one.Settle(after, 3f).Outcome, "5.85 cm over one piece is beyond its bound");
            OrderSettlement settled = six.Settle(after, 3f);
            Assert.Equal(OrderSettlement.Settled, settled.Outcome, "over six pieces it is settled");
            Assert.Near(0.0585f / 3f, settled.ForgivenSeconds, "the excess, in seconds");

            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget { Speed = 3f, Remaining = 4f / 3f };
            var approved = new OrderReservation(3f, 1f, 3f, budget.Remaining, 6);
            budget.Spend("valerie", 3.0585f / 3f);
            ControlResult climb = Arrive(controls, body, budget, approved, 6f);
            Assert.True(climb.Accepted && climb.Altitude == 6f, "the climb is made: " + climb);
            Assert.Near(0f, budget.Remaining, "and the order cost exactly its displayed total");
        }

        public static void TheAcceptedRouteBeginsAtTheFlyerAndIsMeasuredFromThere()
        {
            // The pathfinder's first point is where it snapped the start: here 13 cm along the way from the flyer, on a
            // straight 3 m line. Measured from the snapped start the route is 2.87 m; from the flyer, the 3 m that is walked.
            var flyer = new RoutePoint(0f, 0f, 0f);
            var path = new List<RoutePoint> { new RoutePoint(0f, 0f, 0.13f), new RoutePoint(0f, 0f, 1.5f), new RoutePoint(Pinned.X, Pinned.Y, Pinned.Z) };
            float pathLength = (float)Math.Sqrt(Math.Pow(Pinned.X, 2) + Math.Pow(Pinned.Z - 0.13, 2));
            Assert.Null(AimRoute.Accept(true, path, LowerFloorNode, LowerFloorNode, 0f, Pinned, flyer, out List<RoutePoint> route), "accepted");
            Assert.True(route[0].X == flyer.X && route[0].Z == flyer.Z, "the route begins at the flyer");
            Assert.Equal(path.Count, route.Count, "with the pathfinder's other points");
            Assert.Null(AimRoute.Accept(true, path, LowerFloorNode, LowerFloorNode, 0f, Pinned, out List<RoutePoint> asFound), "without a flyer's point the path is kept as found");
            Assert.True(asFound[0].Z == 0.13f, "as before");
            Assert.True(pathLength > 0f, "the snapped path is shorter than the walk by the 13 cm");
        }

        public static void ASearchThatAnotherSearchOnTheAgentTookThePlaceOfIsAskedAgainNotBelieved()
        {
            // The game's pathfinder serves one search per movement agent: the game's own click prediction for the acting
            // character cancels Flight's or leaves it unsmoothed and unanswered. Believed, that was "no route to that
            // point" on open ground (reproduced in run 20261211T073252Z).
            Assert.Equal(AimRoute.Unanswered.AskAgain, AimRoute.OnUnanswered(true, 0), "it is asked again");
            Assert.Equal(AimRoute.Unanswered.AskAgain, AimRoute.OnUnanswered(true, AimRoute.MaxAskAgain - 1), "up to a bound");
            Assert.Equal(AimRoute.Unanswered.TakeAsItStands, AimRoute.OnUnanswered(true, AimRoute.MaxAskAgain), "after which the last answer is judged as it stands");
            Assert.Equal(AimRoute.Unanswered.TakeAsItStands, AimRoute.OnUnanswered(false, 0), "a search of its own that simply was not answered is judged as it stands");
            // A request the agent did not take at all (it waits for a path of its own) is repeated for a while, then said.
            Assert.True(AimRoute.RepeatNotTaken(0) && AimRoute.RepeatNotTaken(AimRoute.MaxNotTaken - 1), "repeated on the following frames");
            Assert.True(!AimRoute.RepeatNotTaken(AimRoute.MaxNotTaken) && AimRoute.AgentBusy.Contains("try again"), "and given up with a reason instead of waiting for ever");
            // Judging is unchanged: a failed search is no route, whoever asked how often.
            Assert.Equal(AimRoute.NoRoute, AimRoute.Accept(false, null, null, LowerFloorNode, float.MaxValue, Pinned, out List<RoutePoint> none), "an incomplete search is still no route");
            Assert.True(none == null, "and gives no route");
        }

        // --- the click's approval (second review round) -----------------------------------------------------------------

        public static void AHeightKeyWhileTheClickWaitsCancelsTheClickInsteadOfBeingUndone()
        {
            // The owner's review: flying at 1.5 m, a level move of 3 m is clicked (quoted 3 m); while the route is checked
            // again Page Up takes the flyer to 2.5 m. Made from the situation as it then is, the order would be the move
            // and a descent back to 1.5 m for 4 m: the newer instruction undone, and paid for.
            AimQuote shown = AimPlan.Quote(1.5f, 1.5f, 3f, null, CombatMode.TurnBased, true, 9f);
            Assert.True(shown.Allowed && shown.Sequence == AimSequence.MoveOnly, "the click approved a level move");
            Assert.Near(3f, shown.CostMetres, "for 3 m");
            AimApproval approval = AimApproval.Of(shown);
            AimQuote afterPageUp = AimPlan.Quote(2.5f, 1.5f, 3f, null, CombatMode.TurnBased, true, 8f);
            Assert.True(afterPageUp.Allowed && afterPageUp.Sequence == AimSequence.MoveThenDescend, "what the order would have become");
            Assert.Near(4f, afterPageUp.CostMetres, "at 4 m");
            string refusal = approval.Refusal(afterPageUp, 2.5f, true);
            Assert.Equal(AimApproval.HeightInstructed, refusal, "it is not carried out");
            Assert.True(AimApproval.Cancels(refusal), "and the click is cancelled, not offered again");
            // The height alone says it too, should the instruction have gone unseen.
            Assert.Equal(AimApproval.HeightChanged, approval.Refusal(afterPageUp, 2.5f, false), "a height that is not the approved one cancels");
            // Up and down again before the route came back: the same height, the same quote, but a newer instruction.
            Assert.Equal(AimApproval.HeightInstructed, approval.Refusal(shown, 1.5f, true), "away and back is still a newer instruction");
            Assert.Null(approval.Refusal(shown, 1.5f, false), "untouched, the approved order goes ahead");
            // A refused key is told to the approval like any other (Page Up at the ceiling against a move that descends):
            // the height and the quote are what they were, and the click is cancelled all the same.
            AimApproval descending = AimApproval.Of(AimPlan.Quote(9f, 8f, 3f, null, CombatMode.TurnBased, true, 9f));
            string refusedKey = descending.Refusal(AimPlan.Quote(9f, 8f, 3f, null, CombatMode.TurnBased, true, 9f), 9f, true);
            Assert.Equal(AimApproval.HeightInstructed, refusedKey, "a refused height key is still the newer instruction");
            // What is said about it claims nothing the key did not do: the height never changed (third owner review).
            Assert.True(AimApproval.Cancels(refusedKey) && !refusedKey.Contains("changed") && !AimApproval.PendingCancelled.Contains("height"), "neither wording says the height changed: " + refusedKey + " / " + AimApproval.PendingCancelled);
            Assert.True(AimApproval.Cancels(AimApproval.HeightChanged) && AimApproval.HeightChanged.Contains("changed"), "a height that really is another one is said as that");
        }

        public static void TheClickApprovesOneSequenceAndItsCostAsAMaximum()
        {
            AimQuote shown = AimPlan.Quote(1.5f, 2.5f, 3f, null, CombatMode.TurnBased, true, 9f);
            AimApproval approval = AimApproval.Of(shown);
            Assert.Null(approval.Refusal(AimPlan.Quote(1.5f, 2.5f, 2.95f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "a cost that fell is still the approved order");
            Assert.Null(approval.Refusal(AimPlan.Quote(1.5f, 2.5f, 3f + AimApproval.CostRounding / 2f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "arithmetic is not a change");
            string dearer = approval.Refusal(AimPlan.Quote(1.5f, 2.5f, 3.09f, null, CombatMode.TurnBased, true, 9f), 1.5f, false);
            Assert.True(dearer != null && dearer.Contains("cost more than was shown") && !AimApproval.Cancels(dearer), "a cost that rose needs approval again: " + dearer);
            Assert.Equal(AimApproval.OrderChanged, approval.Refusal(AimPlan.Quote(1.5f, 3.5f, 3f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "another target is another order");
            // A click is made on the label as it stood: if the target moved a step in the click's own frame, the order
            // on the label was the old one, and the new one is not carried out on that click.
            AimApproval labelled = AimApproval.Of(AimPlan.Quote(1.5f, 2.5f, 3f, null, CombatMode.TurnBased, true, 9f));
            Assert.Equal(AimApproval.OrderChanged, labelled.Refusal(AimPlan.Quote(1.5f, 3.5f, 3f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "the label said 2.5 m");
            // A click on a label that said "refused" approves nothing, also when the reason has gone as the click is read
            // (the route arrived in the click's own frame; the previous order finished in it).
            AimApproval finding = AimApproval.Of(AimPlan.Quote(1.5f, 1.5f, 0f, "finding the route...", CombatMode.TurnBased, true, 9f));
            Assert.Equal("finding the route...", finding.Refusal(AimPlan.Quote(1.5f, 1.5f, 3f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "the reason that was shown refuses the click");
            AimApproval busyLabel = AimApproval.Of(AimPlan.Quote(1.5f, 2.5f, 3f, null, CombatMode.TurnBased, true, 9f, AimPlan.Busy));
            string stillRefused = busyLabel.Refusal(AimPlan.Quote(1.5f, 2.5f, 3f, null, CombatMode.TurnBased, true, 9f), 1.5f, false);
            Assert.True(stillRefused == AimPlan.Busy && !AimApproval.Cancels(stillRefused), "the same order, free to go now, still was not what the label offered");
            // Approved free out of combat, charged now (combat began): not the order that was shown.
            AimApproval free = AimApproval.Of(AimPlan.Quote(1.5f, 1.5f, 3f, null, CombatMode.OutOfCombat, false, 0f));
            Assert.Equal(AimApproval.OrderChanged, free.Refusal(AimPlan.Quote(1.5f, 1.5f, 3f, null, CombatMode.TurnBased, true, 9f), 1.5f, false), "a free order that would now be charged is not carried out unasked");
        }

        public static void AFlyerThatDriftedNineCentimetresIsQuotedFromWhereItIsAndNeedsApprovalAgain()
        {
            // The review's counterexample: one straight piece of 3 m and a metre's climb, approved with exactly 4 m left.
            // The flyer then stands 9 cm farther from the destination (inside the 10 cm the click's position check
            // allows). Walked from there the route is 3.09 m: more than the 5 cm a single piece is settled for, so with
            // the old route length kept the climb would be lost after the move.
            var route = new List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 3f) };
            Assert.Near(3f, AimRoute.Length(route), "as approved");
            AimQuote shown = AimPlan.Quote(1.5f, 2.5f, AimRoute.Length(route), null, CombatMode.TurnBased, true, 4f);
            Assert.True(shown.Allowed, "exactly affordable");
            AimApproval approval = AimApproval.Of(shown);
            AimRoute.StartAt(route, new RoutePoint(0f, 7f, -0.09f));
            Assert.Near(3.09f, AimRoute.Length(route), "the first piece is measured from the flyer as it stands");
            Assert.Equal(0f, route[0].Y, "the route's own height on the navmesh is kept");
            AimQuote now = AimPlan.Quote(1.5f, 2.5f, AimRoute.Length(route), null, CombatMode.TurnBased, true, 4f);
            Assert.True(!now.Allowed && now.Refusal.Contains("not enough movement left"), "with exactly the quote left the order is refused before anything moves: " + now.Refusal);
            // With movement to spare it is still not the cost that was approved.
            AimQuote spare = AimPlan.Quote(1.5f, 2.5f, AimRoute.Length(route), null, CombatMode.TurnBased, true, 9f);
            string refusal = approval.Refusal(spare, 1.5f, false);
            Assert.True(spare.Allowed && refusal != null && refusal.Contains("13.4 ft") && refusal.Contains("shown 13.1 ft"), "and needs approval again at its new cost: " + refusal);
            // Drifted towards the destination the order costs less and goes ahead, settled against what it now is.
            AimRoute.StartAt(route, new RoutePoint(0f, 0f, 0.09f));
            AimQuote nearer = AimPlan.Quote(1.5f, 2.5f, AimRoute.Length(route), null, CombatMode.TurnBased, true, 4f);
            Assert.Null(approval.Refusal(nearer, 1.5f, false), "a nearer start is within the approval");
            Assert.Near(2.91f, nearer.RouteMetres, "and the reservation is made for the route that is walked");
        }

        public static void AHeightCommandDuringTheWalkCancelsTheHeightChangeOnArrivalEvenWhenUndone()
        {
            Assert.Null(AimPlan.ArrivalHeightRefusal(1.5f, 1.5f, false), "untouched: the approved change is made");
            Assert.Equal(AimPlan.ArrivalHeightInstructed, AimPlan.ArrivalHeightRefusal(2.5f, 1.5f, true), "a climb on the way stands");
            // Page Up and Page Down during the walk: the same height on arrival, but the newer instruction was to be there.
            Assert.Equal(AimPlan.ArrivalHeightInstructed, AimPlan.ArrivalHeightRefusal(1.5f, 1.5f, true), "away and back is still newer");
            Assert.True(!AimPlan.ArrivalHeightInstructed.Contains("changed"), "said without claiming the height changed (the key may have been refused): " + AimPlan.ArrivalHeightInstructed);
            Assert.Equal(AimPlan.ArrivalHeightChanged, AimPlan.ArrivalHeightRefusal(null, 1.5f, false), "no longer airborne");
            Assert.Equal(AimPlan.ArrivalHeightChanged, AimPlan.ArrivalHeightRefusal(2.5f, 1.5f, false), "another height, however it came about");
        }

        public static void WithoutTheApprovalTheSameArrivalIsRefusedAfterTheMove()
        {
            // The defect itself, on the same path with no approval passed: 0.993 m left for the 1 m climb.
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            Approved(budget);
            budget.Spend("valerie", 5.011f / 3f);
            ControlResult climb = Arrive(controls, body, budget, null, 6f);
            Assert.True(!climb.Accepted && climb.Refusal.Contains("not enough movement"), "the old outcome: " + climb);
        }

        public static void TheSettlementForgivesOnlyTheExcessOnceAndOnlyWithinItsBound()
        {
            var budget = new FakeBudget { Speed = 3f, Remaining = 2f };
            var approved = new OrderReservation(3f, 1f, 3f, 2f);
            OrderSettlement exact = approved.Settle(2f - 3f / 3f, 3f);
            Assert.True(exact.ForgivenSeconds == 0f && exact.Outcome == OrderSettlement.AsWalked, "the route's own cost needs no settlement");
            OrderSettlement some = approved.Settle(2f - 3.03f / 3f, 3f);
            Assert.True(some.Outcome == OrderSettlement.Settled, "3 cm over is within the bound");
            Assert.Near(0.03f / 3f, some.ForgivenSeconds, "exactly the excess, in seconds");
            OrderSettlement beyond = approved.Settle(2f - (3f + OrderReservation.RouteVarianceMetres + 0.001f) / 3f, 3f);
            Assert.True(beyond.Outcome == OrderSettlement.BeyondBound && beyond.ForgivenSeconds == 0f, "past the bound nothing is forgiven");
            Assert.True(OrderReservation.RouteVarianceMetres <= 0.05f, "the bound stays tight (measured 1.4 cm at most on one piece, in 117 orders)");

            var settled = new SettledBudget(budget, 0.01f);
            Assert.Near(2.01f, settled.RemainingSeconds("valerie"), "the forgiven seconds count for affordability");
            settled.Spend("valerie", 0.3f);
            Assert.Near(0.29f, budget.Spent[0], "and are taken off the charge");
            settled.Spend("valerie", 0.3f);
            Assert.Near(0.3f, budget.Spent[1], "once only");
            Assert.Near(0.01f, settled.ForgivenSeconds, "the total not charged again");
        }

        public static void TheExcessSettledIsNeverMoreThanTheHeightChangeSoTheTotalIsNeverExceeded()
        {
            // Review of the corrections: a 3 m route with a 1 cm height change, the walk charged 3.03 m. Waiving the
            // whole 1 cm could not bring the order back under its 3.01 m total; it is not settled.
            var small = new OrderReservation(3f, 0.01f, 3f, 2f);
            Assert.Near(0.01f, small.SettledUpToMetres, "the bound is the height change when that is smaller");
            Assert.Equal(OrderSettlement.BeyondBound, small.Settle(2f - 3.03f / 3f, 3f).Outcome, "3 cm over a 1 cm height change is not settled");
            Assert.True(small.Settle(2f - 3.005f / 3f, 3f).Outcome == OrderSettlement.Settled, "5 mm over it is settled");

            // Every settled arrival costs at most the displayed total, whatever the excess within the bound.
            foreach (float over in new[] { 0.0001f, 0.0074f, 0.02f, 0.049f })
            {
                var body = new FakeBody("valerie");
                FlightControls controls = Airborne(body, 5f);
                var budget = new FakeBudget();
                OrderReservation approved = Approved(budget);
                float total = budget.Remaining;
                budget.Spend("valerie", (5.004f + over) / 3f);
                ControlResult climb = Arrive(controls, body, budget, approved, 6f);
                Assert.True(climb.Accepted, "settled at " + over + ": " + climb);
                Assert.True(total - budget.Remaining <= total + 1e-5f && budget.Remaining >= -1e-5f, "the total is not exceeded at " + over + ": left " + budget.Remaining);
                Assert.Near(1f / 3f - over / 3f, climb.SpentSeconds, "the result reports what the turn was charged for the climb");
            }
        }

        public static void ASpeedChangedSinceTheApprovalIsNotSettledAndTheOrdinaryRuleDecides()
        {
            // Approved at 3 m/s; on arrival the character moves at 1.5 m/s (an effect on the way). The approval's metres
            // no longer measure the turn: nothing is forgiven, and the climb is decided afresh at the new speed.
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            OrderReservation approved = Approved(budget);
            budget.Spend("valerie", 5.004f / 3f);
            budget.Speed = 1.5f;
            Assert.Equal(OrderSettlement.SpeedChanged, approved.Settle(budget.Remaining, budget.Speed).Outcome, "not settled");
            float left = budget.Remaining;
            ControlResult climb = Arrive(controls, body, budget, approved, 6f);
            Assert.True(!climb.Accepted && climb.Refusal.Contains("not enough movement"), "one third of a second does not cover 1 m at 1.5 m/s: " + climb);
            Assert.Near(left, budget.Remaining, "nothing charged");
            Assert.Equal(5f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "the height is unchanged");

            // With movement to spare the same arrival is carried out at the ordinary price for the new speed.
            budget.Remaining = 2f;
            ControlResult paid = Arrive(controls, body, budget, approved, 6f);
            Assert.True(paid.Accepted, "carried out: " + paid);
            Assert.Near(1f / 1.5f, paid.SpentSeconds, "a metre at 1.5 m/s");
        }

        public static void AnApprovalDoesNotApplyOutsideTheUnitsOwnTurn()
        {
            var body = new FakeBody("valerie");
            FlightControls controls = Airborne(body, 5f);
            var budget = new FakeBudget();
            OrderReservation approved = Approved(budget);
            budget.Spend("valerie", 5.011f / 3f);
            budget.NextTurn("someone else");
            ControlResult climb = ApprovedOrder.Arrive(controls, body, 6f, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget }, approved, out OrderSettlement settlement);
            Assert.True(settlement.Outcome == null, "nothing is settled on another unit's turn");
            Assert.True(!climb.Accepted, "and the ordinary rule refuses it: " + climb);
        }

        public static void OutOfCombatThePreviewDrawsTheAerialDestinationAndNoRouteLine()
        {
            AimPresentation free = AimPreview.For(CombatMode.OutOfCombat);
            Assert.True(!free.Route, "no route polyline from the flyer out of combat");
            Assert.True(free.Footprint && free.Vertical && free.Endpoint, "the footprint, the vertical cue and the aerial endpoint");
            Assert.True(AimPreview.FootprintOpacity < AimPreview.VerticalOpacity && AimPreview.VerticalOpacity < 1f, "the footprint is the faintest; the endpoint is the primary marker");
        }

        public static void InTurnBasedCombatTheVerifiedRouteIsStillDrawn()
        {
            AimPresentation turn = AimPreview.For(CombatMode.TurnBased);
            Assert.True(turn.Route, "the route's shape and cost are tactically material in turn-based combat");
            Assert.True(turn.Footprint && turn.Vertical && turn.Endpoint, "with the same aerial destination");
            // Real-time combat refuses the order; its refused preview draws no route either.
            Assert.True(!AimPreview.For(CombatMode.RealTime).Route, "no route line in real-time combat");
        }

        public static void ThePresentationNeverChangesTheQuote()
        {
            // The same plan out of combat and in turn-based combat keeps its route length in the quote whatever is drawn.
            AimQuote free = AimPlan.Quote(3f, 5f, 12f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.Equal(12f, free.RouteMetres, "the hidden route is still the order's route");
            Assert.Equal(AimSequence.Diagonal, free.Sequence, "and still decides how the order is flown");
            AimQuote noRoute = AimPlan.Quote(3f, 5f, 0f, AimRoute.NoRoute, CombatMode.OutOfCombat, false, 0f);
            Assert.True(!noRoute.Allowed && AimPlan.Label(noRoute).Contains("refused: " + AimRoute.NoRoute), "a destination without a route is refused out of combat as before");
        }

        public static void TheConfirmationMarkerStaysWhileItsOrderRunsAndNeverOutlivesItsSituation()
        {
            Assert.Null(AimPreview.MarkerEnds(true, true, 30f, true, true, true, true), "it stays while a later leg is pending, however long");
            Assert.Equal("the order is over", AimPreview.MarkerEnds(true, false, 0.1f, true, true, true, true), "it goes with the order (arrived, stopped or replaced)");
            Assert.Null(AimPreview.MarkerEnds(false, false, 0.5f, true, true, true, true), "a height change alone is confirmed for a moment");
            Assert.Equal("shown", AimPreview.MarkerEnds(false, false, AimPreview.ConfirmationSeconds, true, true, true, true), "and then removed");
            Assert.Equal("the selection changed", AimPreview.MarkerEnds(true, true, 0.1f, false, true, true, true), "a selection change removes it");
            Assert.Equal("the combat mode changed", AimPreview.MarkerEnds(true, true, 0.1f, true, false, true, true), "a mode change removes it");
            Assert.Equal("the game left ordinary play", AimPreview.MarkerEnds(true, true, 0.1f, true, true, false, true), "leaving ordinary play removes it");
            Assert.Equal("the flight ended", AimPreview.MarkerEnds(true, true, 0.1f, true, true, true, false), "a landing or forced release removes it");
            Assert.Equal("the game switched to the gamepad", AimPreview.MarkerEnds(true, true, 0.1f, true, true, true, true, false), "a switch to the gamepad removes it");
            Assert.Equal("the character was stopped", AimPreview.MarkerStopped("stopped"), "the game's Stop or Hold ends it where it is heard");
            Assert.Equal("the character was given another order", AimPreview.MarkerStopped("replaced by a newer order"), "and so does any newer order");
        }
    }
}
