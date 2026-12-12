using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    // The owner's candidate 3 review reproductions (on #20 without the second test and its helper, which need #21's
    // PilotCheckContext; #21 carries all three).
    public static class ReviewS07Candidate3Tests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static ManeuverCost Price(RoutePoint[] route, BendPlan plan) =>
            ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, plan);


        public static void AnOppositeFiftyDegreeCornerStillRequiresTheSharpTurnCheck()
        {
            // North 3 m, right 25 degrees for 1 m, then left 50 degrees for 3 m.
            var route = new[] { P(0, 0), P(0, 3), P(0.42261826f, 3.9063078f), P(-0.84523652f, 6.625231f) };
            var plan = PilotRules.Plan(route, null, null, null, 0f);
            var cost = Price(route, plan);
            Assert.True(plan.Reached.Count == 2 && Math.Abs(plan.Reached[1].State.LastTurnDegrees) > 49f,
                "the second corner is real and survives smoothing");
            Assert.True(cost.CheckDc == 15 && cost.Bends.Any(b => b.Vertex == 2 && b.Dc == 15),
                "second corner was not checked, DC " + (cost.CheckDc ?? 0) + " / " + cost.Breakdown());
            Assert.Near(1.524f, cost.TurnFeeMetres, "one merged bend, one fee");
        }


        public static void ASharpJogNamesTheTurnItChecks()
        {
            var route = new[] { P(0, 0), P(0, 3), P(0.76604444f, 3.6427876f), P(0.76604444f, 6.6427876f) };
            var cost = Price(route, PilotRules.Plan(route, null, null, null, 0f));
            Assert.True(cost.CheckDc == 15, "one sharp jog");
            Assert.True(cost.Reasons.Any(r => r.What.Contains("50°")) && cost.Breakdown().Contains("50°"),
                cost.Breakdown() + " / " + cost.Reasons[0].What);
        }
    }
}
