using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 07 owner review, route geometry (the reviewer's tests, unchanged).</summary>
    public static class ReviewS07RouteTests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static ManeuverCost NorthAfterEast(params float[] lengths)
        {
            BendPlan prior = null;
            foreach (float metres in lengths)
            {
                bool first = prior == null;
                prior = PilotRules.Plan(new[] { P(0, 0), P(metres, 0) }, first ? 0f : 1f, first ? 1f : 0f,
                    prior?.Tail, prior?.TailMetresToEnd ?? 0f);
            }

            BendPlan north = PilotRules.Plan(new[] { P(0, 0), P(0, 3) }, 1f, 0f, prior.Tail, prior.TailMetresToEnd);
            return ManeuverCost.Of(3f, 2f, 2f, north);
        }

        public static void SplittingStraightTravelCannotRefreshAnOldBend()
        {
            ManeuverCost whole = NorthAfterEast(2f);
            ManeuverCost split = NorthAfterEast(1f, 1f);
            Assert.True(whole.CheckDc == 15 && Math.Abs(whole.TurnFeeMetres - 1.524f) < 0.0001f, "control");
            Assert.True(split.CheckDc == whole.CheckDc && Math.Abs(split.TurnFeeMetres - whole.TurnFeeMetres) < 0.0001f,
                "north after two 1 m orders costs " + split.TurnFeeMetres + " m in fees and DC " + (split.CheckDc?.ToString() ?? "none"));
        }

        public static void TwoRealRightAnglesAroundAnObstacleCannotCancelEachOther()
        {
            var route = new[] { P(0, 0), P(0, 3), P(1.2f, 3), P(1.2f, 6) };
            ManeuverCost cost = ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, PilotRules.Bends(route));
            Assert.True(cost.CheckDc == 15 && cost.TurnFeeMetres >= PilotRules.BendFeeMetres,
                "two 90 degree turns gave " + cost.TurnFeeMetres + " m of fees and DC " + (cost.CheckDc?.ToString() ?? "none"));
        }

        public static void NoiseDiscardedOnTheRouteCannotInventANewSharpTurnAtTheNextOrder()
        {
            var route = new[] { P(0, 0), P(0, 3), P(0.05f, 3) };
            Assert.Equal(0, PilotRules.Bends(route).Count, "5 cm end kink is classed as noise");
            Assert.True(PilotRules.FinalHeading(route, out float hx, out float hz), "arrived");
            var forward = new[] { P(0.05f, 3), P(0.05f, 6) };
            var cost = ManeuverCost.Of(AimRoute.Length(forward), 2f, 2f, PilotRules.Bends(forward, hx, hz));
            Assert.True(!cost.CheckDc.HasValue && cost.TurnFeeMetres == 0f,
                "the next forward order charges " + cost.TurnFeeMetres + " m and DC " + cost.CheckDc);
        }
    }
}
