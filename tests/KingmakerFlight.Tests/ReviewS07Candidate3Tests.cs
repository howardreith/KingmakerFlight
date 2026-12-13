using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    // The owner's candidate 3 review reproductions, as supplied.
    public static class ReviewS07Candidate3Tests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        private static ManeuverCost Price(RoutePoint[] route, BendPlan plan) =>
            ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, plan);

        private static PilotCheckContext Failed(TurnTravel travel) => new PilotCheckContext
        {
            FailedThisTurn = travel.FailedManeuvers,
            Modifier = FlyModifier.Compose(new FlyCheckInputs { DexterityModifier = 2,
                ArmorCheckPenalty = 0, Size = CreatureSize.Medium },
                ManeuverProfiles.ForBuffName("BuffWingsDraconicRed"))
        };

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

        public static void AnEarlierShallowTurnCannotUnlockANewSharpTurn()
        {
            var t = new TurnTravel("valerie", new object(), 9.144f);
            t.SetHeading(0f, 1f);
            t.MarkFailed("sharp turn");
            var first = new[] { P(0, 0), P(0.42261826f, 0.9063078f) };
            var a = PilotRules.Plan(first, t.HeadingX, t.HeadingZ, null, 0f);
            var paid = Price(first, a);
            Assert.True(paid.CheckDc == null && a.Reached.Count == 1, "legal first bend");
            t.Reach(a.Reached[0]);
            t.AddFlight(AimRoute.Length(first));
            var second = new[] { P(0, 0), P(-1.2678548f, 2.7189233f) };
            var alone = Price(second, PilotRules.Plan(second, t.HeadingX, t.HeadingZ, null, 0f));
            Assert.True(alone.CheckDc == 15, "control, same turn from the same heading");
            var combined = Price(second, PilotRules.Plan(second, t.HeadingX, t.HeadingZ, t.Prior, t.MetresSincePrior));
            var offer = AimPlan.Quote(2f, 2f, combined.RouteMetres, null, CombatMode.TurnBased, true, 10f, null, combined, Failed(t));
            Assert.True(!offer.Allowed && offer.Refusal.Contains("failed sharp turn"),
                "50 degree turn allowed, DC " + (combined.CheckDc ?? 0) + ", fee " + combined.TurnFeeMetres);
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
