using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 07 PR B: route bends, climb classification, the pilot's cost and the end-of-turn sustain rule.</summary>
    public static class PilotRulesTests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static List<RoutePoint> Route(params float[] xz)
        {
            var route = new List<RoutePoint>();
            for (int i = 0; i + 1 < xz.Length; i += 2) route.Add(P(xz[i], xz[i + 1]));
            return route;
        }

        // Sprint 08 (revised): one continuous flight, max(H, V) + V, so 4 m forward and 2 m up costs 6 m with the pilot on,
        // no longer 8 m (4 m + 2 x 2 m for separate legs).
        public static void AStraightFourMetreRouteWithATwoMetreRiseCostsSixWithThePilotOnAndOff()
        {
            List<RoutePoint> route = Route(0, 0, 0, 4);
            IList<RouteBend> bends = PilotRules.Bends(route);
            Assert.Equal(0, bends.Count, "no bend on a straight route");
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(route), 1.5f, 3.5f, bends);
            Assert.Near(6f, cost.TotalMetres, "max(4, 2) + 2");
            Assert.Near(2f, cost.AscentMetres, "the climb's share beyond the route");
            Assert.True(cost.Climb == ClimbKind.Ascent && cost.CheckDc == null, "a rise under 45 degrees needs no check");
            Assert.Near(8f, ManeuverCost.Ordinary(4f, 1.5f, 3.5f), "pilot off: 4 m + twice the climb");
        }

        public static void ARealNinetyDegreeBendAddsFiveFeetAndNeedsDc15()
        {
            List<RoutePoint> route = Route(0, 0, 0, 3, 3, 3);
            IList<RouteBend> bends = PilotRules.Bends(route);
            Assert.Equal(1, bends.Count, "one bend");
            Assert.Near(90f, bends[0].Degrees, "a right angle");
            Assert.True(bends[0].Kind == BendKind.Sharp && bends[0].Dc == 15, "sharp: DC 15");
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, bends);
            Assert.Near(6f + 1.524f, cost.TotalMetres, "6 m of route + 1.524 m (5 ft)");
            Assert.Equal(15, cost.CheckDc, "one check, DC 15");
            Assert.Near(3f, bends[0].AlongMetres, "reached after the first 3 m");
        }

        public static void FortyFourDegreesIsABendAndFortySixIsSharp()
        {
            foreach (float degrees in new[] { 44f, 46f })
            {
                double r = degrees * Math.PI / 180d;
                List<RoutePoint> route = Route(0, 0, 0, 3, (float)(3 * Math.Sin(r)), (float)(3 + 3 * Math.Cos(r)));
                IList<RouteBend> bends = PilotRules.Bends(route);
                Assert.Equal(1, bends.Count, degrees + " degrees: one bend");
                Assert.Near(degrees, (float)Math.Round(bends[0].Degrees, 3), degrees + " measured");
                Assert.Equal(degrees < 45f ? BendKind.Bend : BendKind.Sharp, bends[0].Kind, degrees + " degrees");
                Assert.Near(1.524f, bends[0].FeeMetres, "5 ft either way");
                Assert.Equal(degrees < 45f ? (int?)null : 15, bends[0].Dc, degrees + " degrees: check");
            }
        }

        public static void AnExactReversalCostsTenFeetAndDc20InsteadOfTheOrdinaryCharge()
        {
            List<RoutePoint> route = Route(0, 0, 0, 3, 0, 1);
            IList<RouteBend> bends = PilotRules.Bends(route);
            Assert.Equal(1, bends.Count, "one bend");
            Assert.True(bends[0].Kind == BendKind.Reversal && bends[0].Dc == 20, "a reversal: DC 20");
            Assert.Near(3.048f, bends[0].FeeMetres, "10 ft, replacing the 5 ft");
            ManeuverCost cost = ManeuverCost.Of(5f, 2f, 2f, bends);
            Assert.Near(5f + 3.048f, cost.TotalMetres, "route + 10 ft");
        }

        public static void RedundantNodesAndNavigationNoiseAreNotCorners()
        {
            List<RoutePoint> straight = Route(0, 0, 0, 1, 0, 1, 0, 2, 0, 2.005f, 0, 3, 0, 4);
            Assert.Equal(0, PilotRules.Bends(straight).Count, "collinear subdivisions and a zero-length piece");
            List<RoutePoint> jitter = Route(0, 0, 0.05f, 1, -0.06f, 2, 0.04f, 3, 0, 4);
            Assert.Equal(0, PilotRules.Bends(jitter).Count, "points within 15 cm of the line are smoothing, not corners");
            List<RoutePoint> corner = Route(0, 0, 0, 3, 0.05f, 3.02f, 3, 3);
            IList<RouteBend> kept = PilotRules.Bends(corner);
            Assert.True(kept.Count == 1 && kept[0].Kind == BendKind.Sharp, "a genuine corner with a noisy point next to it stays one sharp bend");
        }

        public static void RepeatedSmallBendsAddUpToTheCornerTheyMake()
        {
            // A 90-degree arc drawn as nine 10-degree turns 0.5 m apart: one sharp bend, not nine free ones.
            var route = new List<RoutePoint> { P(0, 0) };
            double heading = 0d, x = 0d, z = 0d;
            for (int i = 0; i < 10; i++)
            {
                x += 0.5 * Math.Sin(heading);
                z += 0.5 * Math.Cos(heading);
                route.Add(P((float)x, (float)z));
                heading += 10d * Math.PI / 180d;
            }

            route.Add(P((float)(x + 3 * Math.Sin(heading - 10d * Math.PI / 180d)), (float)(z + 3 * Math.Cos(heading - 10d * Math.PI / 180d))));
            IList<RouteBend> bends = PilotRules.Bends(route);
            // One bend: its 5 ft charged where the arc first makes a bend, its DC 15 where it first becomes sharp.
            ManeuverCost arc = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, bends);
            Assert.Near(1.524f, arc.TurnFeeMetres, "the arc is one bend: 5 ft once");
            Assert.Equal(15, arc.CheckDc ?? 0, "one sharp bend: DC 15");
            Assert.True(bends.Count(b => b.Dc.HasValue) == 1, "one check point");
            RouteBend sharp = bends.First(b => b.Dc.HasValue);
            Assert.True(sharp.Degrees > 70f && sharp.Kind == BendKind.Sharp, "a sharp bend (measured on the arc's chords, about 80 to 90 degrees): " + sharp.Degrees);
            bends = new List<RouteBend> { sharp };
            // Small bends separated by straight stretches longer than 5 ft stay separate, and under 20 degrees are straight.
            List<RoutePoint> gentle = Route(0, 0, 0, 3, 0.5f, 6, 1.5f, 9);
            Assert.Equal(0, PilotRules.Bends(gentle).Count, "two 10-degree drifts 3 m apart are straight travel");
        }

        public static void TheSameRouteSplitIntoTwoOrdersChargesItsBendOnce()
        {
            List<RoutePoint> whole = Route(0, 0, 0, 3, 3, 3);
            ManeuverCost wholeCost = ManeuverCost.Of(AimRoute.Length(whole), 2f, 2f, PilotRules.Bends(whole));
            List<RoutePoint> first = Route(0, 0, 0, 3);
            List<RoutePoint> second = Route(0, 3, 3, 3);
            Assert.True(PilotRules.FinalHeading(first, out float hx, out float hz), "the first order's heading is kept");
            ManeuverCost firstCost = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Bends(first));
            IList<RouteBend> secondBends = PilotRules.Bends(second, hx, hz);
            ManeuverCost secondCost = ManeuverCost.Of(3f, 2f, 2f, secondBends);
            Assert.True(secondBends.Count == 1 && secondBends[0].AtStart && secondBends[0].Kind == BendKind.Sharp, "the bend is at the second order's start");
            Assert.Near(wholeCost.TotalMetres, firstCost.TotalMetres + secondCost.TotalMetres, "the same total either way");
            Assert.Equal(0, PilotRules.Bends(second).Count, "with no incoming heading (a new turn) the initial heading is free");
        }

        public static void TheClimbAngleIsTheRiseAgainstTheHorizontalRoute()
        {
            Assert.Equal(ClimbKind.Ascent, PilotRules.Climb(2f, 4f, 2f), "exactly 45 degrees is not steep");
            Assert.Equal(ClimbKind.SteepAscent, PilotRules.Climb(2f, 4.01f, 2f), "just over 45 degrees is steep");
            Assert.Equal(ClimbKind.SteepAscent, PilotRules.Climb(2f, 3f, 0f), "a vertical-only climb is steep");
            Assert.Equal(ClimbKind.Descent, PilotRules.Climb(4f, 2f, 0f), "a descent needs no check");
            Assert.Equal(ClimbKind.Level, PilotRules.Climb(2f, 2f, 5f), "level");
            ManeuverCost vertical = ManeuverCost.Of(0f, 2f, 3f, (IList<RouteBend>)null);
            Assert.True(vertical.CheckDc == 20 && vertical.Reasons[0].What == "vertical climb", "a vertical climb: DC 20");
            Assert.Near(2f, vertical.TotalMetres, "2 x 1 m");
            // Sprint 08 (revised): a descent with a move costs max(H, V), here max(3, 2) = 3 m (Sprint 07: 3 + 2 = 5 m).
            ManeuverCost down = ManeuverCost.Of(3f, 4f, 2f, (IList<RouteBend>)null);
            Assert.Near(3f, down.TotalMetres, "descent at normal speed: no more than its route");
        }

        public static void TheOrderCheckIsOneRollAgainstTheHighestReason()
        {
            List<RoutePoint> route = Route(0, 0, 0, 1, 1, 1);
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(route), 1f, 4f, PilotRules.Bends(route));
            Assert.Equal(2, cost.Reasons.Count, "a sharp turn and a steep climb");
            Assert.Equal(20, cost.CheckDc, "one roll against DC 20");
            Assert.True(cost.Breakdown().Contains("half speed") && cost.Breakdown().Contains("sharp"), cost.Breakdown());
        }

        public static void TheEndOfTurnOutcomeFollowsTheActualFlightAtThirtyFeet()
        {
            float move = 30f * 0.3048f; // a 30 ft move; half is 15 ft
            Assert.Equal(SustainKind.Hover, SustainRules.Classify(true, 0f, move, false), "0 ft: hover");
            Assert.Equal(15, SustainRules.Dc(SustainKind.Hover), "DC 15");
            Assert.Equal(SustainKind.SlowFlight, SustainRules.Classify(true, 5f * 0.3048f, move, false), "5 ft: slow flight");
            Assert.Equal(SustainKind.SlowFlight, SustainRules.Classify(true, 15f * 0.3048f, move, false), "exactly 15 ft: slow flight (pilot boundary)");
            Assert.Equal(10, SustainRules.Dc(SustainKind.SlowFlight), "DC 10");
            Assert.Equal(SustainKind.Routine, SustainRules.Classify(true, 15f * 0.3048f + 0.01f, move, false), "just over 15 ft: routine");
            Assert.Equal(SustainKind.None, SustainRules.Classify(false, 0f, move, false), "landed: nothing pending");
            Assert.Equal(SustainKind.HoverExempt, SustainRules.Classify(true, 0f, move, true), "an explicit hover source: no roll");
        }

        public static void ATurnsTravelRecordCannotBeResetWithinTheTurn()
        {
            var book = new TravelBook();
            object turn1 = new object(), turn2 = new object();
            int samples = 0;
            TurnTravel travel = book.For("a", turn1, () => { samples++; return 9.144f; });
            travel.AddFlight(1.5f);
            travel.AddFlight(-3f);
            travel.AddFlight(float.NaN);
            Assert.Near(1.5f, travel.AirborneMetres, "negative or invalid travel is never added");
            Assert.True(ReferenceEquals(travel, book.For("a", turn1, () => { samples++; return 1f; })), "the same turn: the same record");
            Assert.Equal(1, samples, "the threshold is sampled once per turn");
            travel.MarkFailed("steep climb");
            Assert.True(book.For("a", turn1, null).HasFailed("steep climb"), "a failed maneuver stays failed for the turn");
            TurnTravel next = book.For("a", turn2, () => 9.144f);
            Assert.True(next.AirborneMetres == 0f && !next.HasFailed("steep climb") && !next.HasHeading, "a new turn starts clean");
            Assert.Null(book.Peek("a", turn1), "the old turn's record is gone");
        }

        public static void TheAimQuoteUnderThePilotCostsThePilotsTotalAndShowsItsCheck()
        {
            List<RoutePoint> route = Route(0, 0, 0, 3, 3, 3);
            ManeuverCost pilot = ManeuverCost.Of(AimRoute.Length(route), 2f, 3f, PilotRules.Bends(route));
            AimQuote quote = AimPlan.Quote(2f, 3f, 6f, null, CombatMode.TurnBased, true, 12f, null, pilot);
            // Sprint 08 (revised): max(6, 1) + 1 + one bend = 8.524 m (Sprint 07: route + 2 x rise + bend = 9.524 m).
            Assert.Near(6f + 1f + 1.524f, quote.CostMetres, "max(route, rise) + rise + one bend");
            Assert.True(quote.Allowed && ReferenceEquals(quote.Pilot, pilot), "allowed, with the pilot's cost");
            Assert.Contains("Fly check DC 15", AimPlan.Label(quote), "the label names the check");
            Assert.Contains("sharp turn", AimPlan.Label(quote), "and why");
            AimQuote tight = AimPlan.Quote(2f, 3f, 6f, null, CombatMode.TurnBased, true, 8.5f, null, pilot);
            Assert.Contains("not enough movement left", tight.Refusal, "8.5 m does not cover 8.524 m");
            AimQuote off = AimPlan.Quote(2f, 3f, 6f, null, CombatMode.TurnBased, true, 9f, null, null);
            Assert.True(off.Allowed && off.Pilot == null, "pilot off: 8 m fits");
            Assert.Near(8f, off.CostMetres, "pilot off: route + twice the rise");
            AimQuote free = AimPlan.Quote(2f, 3f, 6f, null, CombatMode.OutOfCombat, false, 0f, null, pilot);
            Assert.True(free.Pilot == null && free.CostMetres == 0f, "out of combat nothing is charged and the pilot does not apply");
        }

        public static void UnderThePilotAClimbKeyCostsTwiceTheRiseAndATakeoffAndADescentDoNot()
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 3f, 1f);
            var body = new FakeBody("valerie");
            Assert.True(controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true }).Accepted, "takeoff out of combat");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f };
            ControlResult up = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(up.Accepted, "climb: " + up);
            Assert.Near(2f / 3f, budget.Spent.Sum(), "1 m up costs 2 m (2/3 s at 3 m/s)");
            budget.Spent.Clear();
            ControlResult down = controls.Execute(body, FlightCommand.Descend, context);
            Assert.True(down.Accepted, "descent: " + down);
            Assert.Near(1f / 3f, budget.Spent.Sum(), "1 m down costs 1 m");
            budget.Spent.Clear();
            context.AscentFactor = 0f;
            controls.Execute(body, FlightCommand.Ascend, context);
            Assert.Near(1f / 3f, budget.Spent.Sum(), "pilot off: 1 m up costs 1 m");
        }

        public static void ABendIsChargedAtTheCornerItIsMadeAtNotAtTheStart()
        {
            // Arriving heading north (+Z), 1 m on north, then east: the corner is 1 m in, and the start turn is 0 degrees.
            List<RoutePoint> route = Route(0, 0, 0, 1, 3, 1);
            IList<RouteBend> bends = PilotRules.Bends(route, 0f, 1f);
            Assert.Equal(1, bends.Count, "one bend");
            Assert.Equal(1, bends[0].Vertex, "charged at the corner (route point 1), not at the start");
            Assert.True(!bends[0].AtStart && bends[0].Kind == BendKind.Sharp && bends[0].Dc == 15, "a sharp turn at the corner");
            Assert.Near(1f, bends[0].AlongMetres, "reached after 1 m");
        }

        public static void SplittingARouteAtACornerNeitherAvoidsTheCheckNorPaysTwice()
        {
            // Two 40-degree turns to the right, 1 m apart, in one order: one 80-degree bend, 5 ft and DC 15.
            float c = (float)Math.Cos(40 * Math.PI / 180), d = (float)Math.Sin(40 * Math.PI / 180);
            float c2 = (float)Math.Cos(80 * Math.PI / 180), d2 = (float)Math.Sin(80 * Math.PI / 180);
            var whole = new List<RoutePoint> { P(0, 0), P(0, 3), P(d, 3 + c), P(d + 3 * d2, 3 + c + 3 * c2) };
            ManeuverCost one = ManeuverCost.Of(AimRoute.Length(whole), 2f, 2f, PilotRules.Plan(whole, null, null, null, 0f));
            Assert.Near(1.524f, one.TurnFeeMetres, "one bend in one order: 5 ft");
            Assert.Equal(15, one.CheckDc ?? 0, "an 80-degree bend: DC 15");

            // The same flight as two orders, the first ending at the second corner.
            var first = new List<RoutePoint> { P(0, 0), P(0, 3), P(d, 3 + c) };
            BendPlan a = PilotRules.Plan(first, null, null, null, 0f);
            ManeuverCost costA = ManeuverCost.Of(AimRoute.Length(first), 2f, 2f, a);
            Assert.True(costA.CheckDc == null && Math.Abs(costA.TurnFeeMetres - 1.524f) < 0.001f, "the first order: a 40-degree bend, 5 ft, no check");
            Assert.True(a.Tail != null && Math.Abs(a.TailMetresToEnd - 1f) < 0.01f, "it ends 1 m after that bend, which the next order may continue");
            var second = new List<RoutePoint> { P(d, 3 + c), P(d + 3 * d2, 3 + c + 3 * c2) };
            PilotRules.FinalHeading(first, out float hx, out float hz);
            ManeuverCost costB = ManeuverCost.Of(AimRoute.Length(second), 2f, 2f, PilotRules.Plan(second, hx, hz, a.Tail, a.TailMetresToEnd));
            Assert.Near(0f, costB.TurnFeeMetres, "the second order continues the bend: nothing more to pay");
            Assert.Equal(15, costB.CheckDc ?? 0, "but the whole bend is now sharp: DC 15");
            Assert.Near(one.TotalMetres, costA.TotalMetres + costB.TotalMetres, "split or not, the same total");

            // Started more than 5 ft after that bend, the next order's turn is a bend of its own.
            ManeuverCost far = ManeuverCost.Of(AimRoute.Length(second), 2f, 2f, PilotRules.Plan(second, hx, hz, a.Tail, 2f));
            Assert.True(far.CheckDc == null && Math.Abs(far.TurnFeeMetres - 1.524f) < 0.001f, "a new 40-degree bend: 5 ft, no check");
        }

        public static void AJogThatTurnsBackWithinFiveFeetIsStraightTravel()
        {
            List<RoutePoint> route = Route(0, 0, 0, 3, 0.8f, 3.8f, 0.8f, 7);
            Assert.Equal(0, PilotRules.Bends(route).Count, "+45 then -45 within 5 ft adds to nothing");
        }

        public static void AClickNeedingACheckTheLabelDidNotShowIsRefused()
        {
            List<RoutePoint> route = Route(0, 0, 0, 2);
            AimQuote shown = AimPlan.Quote(2f, 4f, 2f, null, CombatMode.TurnBased, true, 12f, null, ManeuverCost.Of(2f, 2f, 4f, PilotRules.Bends(route)));
            Assert.True(shown.Pilot.CheckDc == null, "2 m route, 2 m rise: exactly 45 degrees, no check");
            AimApproval approval = AimApproval.Of(shown);
            AimQuote now = AimPlan.Quote(2f, 4f, 1.96f, null, CombatMode.TurnBased, true, 12f, null, ManeuverCost.Of(1.96f, 2f, 4f, new List<RouteBend>()));
            Assert.True(now.Pilot.CheckDc == 20, "4 cm closer the climb is steep");
            Assert.Contains("Fly check of DC 20", approval.Refusal(now, 2f, false), "a check that was not shown is not approved");
        }

        public static void UnderThePilotATakeoffInTurnBasedCombatStillCostsHalfAMetre()
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 0.5f, 1f);
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f };
            var context = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, AscentFactor = 2f };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(takeoff.Accepted && takeoff.Action == "takeoff", "takeoff: " + takeoff);
            Assert.Near(0.5f / 3f, budget.Spent.Sum(), "0.5 m, not doubled");
        }

        public static void AFiveFootStepAlreadyTakenIsTheReasonEvenWhileTheGameKeepsItsStepModeOn()
        {
            // Native run 20261213T171935Z: after 1.2 m of a five-foot step the game itself held the turn in its step mode,
            // and the aim's label told the player to release a mode that cannot be released.
            Assert.Equal(PilotRules.AfterFiveFootStep, PilotRules.StepRefusal(true, true), "a step taken, the mode still on");
            Assert.Equal(PilotRules.AfterFiveFootStep, PilotRules.StepRefusal(true, false), "a step taken, the mode off");
            Assert.Equal(PilotRules.FiveFootStepModeOn, PilotRules.StepRefusal(false, true), "the mode on, no step yet: release it");
            Assert.Null(PilotRules.StepRefusal(false, false), "neither");
            Assert.Contains("release it", PilotRules.FiveFootStepModeOn, "only the mode's own reason says to release it");
            Assert.True(!PilotRules.AfterFiveFootStep.Contains("release"), "the step's reason does not");
        }
    }
}
