using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// A bend is measured as the largest heading change between any two of its headings (owner review of candidate 3): the
    /// individual corner and the turning from the start both count, the same for the quote, the check's place, the reached
    /// history, the carried bend and the label.
    /// </summary>
    public static class PilotBendMeasureTests
    {
        // Headings in degrees, positive to the left (0: north, +z); one leg of the given length per heading.
        private static RoutePoint[] Legs(params float[] headingAndLength)
        {
            var points = new List<RoutePoint> { new RoutePoint(0f, 0f, 0f) };
            float x = 0f, z = 0f;
            for (int i = 0; i + 1 < headingAndLength.Length; i += 2)
            {
                double r = headingAndLength[i] * Math.PI / 180.0;
                x += (float)(-Math.Sin(r) * headingAndLength[i + 1]);
                z += (float)(Math.Cos(r) * headingAndLength[i + 1]);
                points.Add(new RoutePoint(x, 0f, z));
            }

            return points.ToArray();
        }

        private static ManeuverCost Price(RoutePoint[] route, float? hx = null, float? hz = null, PriorBend prior = null, float since = 0f) =>
            ManeuverCost.Of(AimRoute.Length(route), 2f, 2f, PilotRules.Plan(route, hx, hz, prior, since));

        public static void TheMirroredOppositeCornerIsCheckedToo()
        {
            ManeuverCost cost = Price(Legs(0f, 3f, 25f, 1f, -25f, 3f));
            Assert.Equal(15, cost.CheckDc ?? 0, "left 25 then right 50: a 50-degree turn");
            Assert.Near(1.524f, cost.TurnFeeMetres, "one merged bend, one fee");
            Assert.True(cost.Bends.Any(b => b.Vertex == 2 && b.Dc == 15) && cost.Breakdown().Contains("50°"), cost.Breakdown());
        }

        public static void AReturnSplitOverSmallerCornersIsMeasuredWhole()
        {
            // Right 25, back 25, on 25 more: no single corner over 25 degrees, but the heading swung through 50 within 5 ft.
            ManeuverCost cost = Price(Legs(0f, 3f, -25f, 1f, 0f, 1f, 25f, 3f));
            Assert.Equal(15, cost.CheckDc ?? 0, cost.Breakdown());
            Assert.Near(1.524f, cost.TurnFeeMetres, "one fee");
            Assert.Contains("50°", cost.Breakdown(), "the turn it checks");
        }

        public static void TheFortyFiveDegreeBoundaryHoldsForTheWholeSwing()
        {
            // Right 22.5 then left 45: a 45-degree swing is a bend (no check); its net turn of 22.5 is not a return.
            ManeuverCost bend = Price(Legs(0f, 3f, -22.5f, 1f, 22.5f, 3f));
            Assert.True(!bend.CheckDc.HasValue, "45 degrees is a bend: " + bend.Breakdown());
            Assert.Near(1.524f, bend.TurnFeeMetres, "a bend's fee");
            // A 45-degree jog back to the course is still waived.
            ManeuverCost jog = Price(Legs(0f, 3f, 45f, 1f, 0f, 3f));
            Assert.True(!jog.CheckDc.HasValue && jog.TurnFeeMetres < 0.001f, "shallow return waived: " + jog.Breakdown());
            // Just over 45 degrees of swing is sharp.
            ManeuverCost sharp = Price(Legs(0f, 3f, -23f, 1f, 23f, 3f));
            Assert.Equal(15, sharp.CheckDc ?? 0, "46 degrees: " + sharp.Breakdown());
        }

        public static void AMixedTwentyFiveAndEightyFiveDegreePairStaysTwoBends()
        {
            // Right 25, then left 85 (absolute headings 0, -25, +60): two genuine corners, each judged alone.
            ManeuverCost cost = Price(Legs(0f, 3f, -25f, 1f, 60f, 3f));
            Assert.Equal(15, cost.CheckDc ?? 0, "the 85-degree corner alone is sharp: " + cost.Breakdown());
            Assert.Near(3.048f, cost.TurnFeeMetres, "a bend and a sharp turn: two fees");
            // Two independent right angles: two sharp turns, one check.
            ManeuverCost square = Price(Legs(0f, 3f, -90f, 3f, 0f, 3f));
            Assert.Equal(15, square.CheckDc ?? 0, "one roll");
            Assert.Near(3.048f, square.TurnFeeMetres, "two sharp fees");
        }

        public static void AStopBeforeTheSecondCornerLeavesItToTheNextOrderPaidOnce()
        {
            // Order one flies 1 m at +25 degrees from a northward heading and stops; order two turns -50 degrees.
            RoutePoint[] first = Legs(-25f, 1f);
            BendPlan a = PilotRules.Plan(first, 0f, 1f, null, 0f);
            ManeuverCost paid = ManeuverCost.Of(AimRoute.Length(first), 2f, 2f, a);
            Assert.True(!paid.CheckDc.HasValue && Math.Abs(paid.TurnFeeMetres - 1.524f) < 0.01f, "a bend: " + paid.Breakdown());
            PriorBend prior = a.Reached.Last().State;
            Assert.True(Math.Abs(prior.MaxDegrees - 25f) < 0.5f, "history: 25 degrees so far, was " + prior.MaxDegrees);
            double h = -25.0 * Math.PI / 180.0;
            float hx = (float)-Math.Sin(h), hz = (float)Math.Cos(h);
            ManeuverCost second = Price(Legs(25f, 3f), hx, hz, prior, 1f);
            Assert.Equal(15, second.CheckDc ?? 0, "the carried bend swings 50 degrees: " + second.Breakdown());
            Assert.True(second.TurnFeeMetres < 0.001f, "its fee was already paid: " + second.TurnFeeMetres);
            Assert.Contains("50°", second.Breakdown(), "named by the swing that checks it");
        }

        // Exact thresholds hold however the course is placed (owner review of candidate 4): a heading measured from rotated
        // or translated coordinates can miss an exact angle by a few millionths of a degree.
        public static void OppositeSixtiesKeepBothFeesAfterRotation()
        {
            foreach (float h in new[] { 0f, 10f })
            {
                var pair = Price(Legs(h, 3f, h - 60f, 1f, h, 3f));
                Assert.Near(3.048f, pair.TurnFeeMetres, pair.Breakdown());
            }
        }

        public static void ReversalKeepsItsDcAndFeeAfterTranslation()
        {
            var legs = Legs(60f, 3f, 230f, 3f);
            foreach (float dz in new[] { 0f, 30f })
            {
                var cost = Price(legs.Select(p => new RoutePoint(p.X, 0f, p.Z + dz)).ToArray());
                Assert.Equal(20, cost.CheckDc ?? 0, cost.Breakdown());
                Assert.Near(3.048f, cost.TurnFeeMetres, cost.Breakdown());
            }
        }

        public static void ExactTwentyIsABendAtEveryHeading()
        {
            for (int h = 0; h < 360; h++)
            {
                var cost = Price(Legs(h, 3f, h + 20f, 3f));
                Assert.Near(1.524f, cost.TurnFeeMetres, "heading " + h + " / " + cost.Breakdown());
            }
        }

        public static void AnExactFiveDegreeReturnStaysExempt()
        {
            for (int h = 0; h < 360; h++)
            {
                var cost = Price(Legs(h, 3f, h + 30f, 1f, h + 5f, 3f));
                Assert.Near(0f, cost.TurnFeeMetres, "heading " + h + " / " + cost.Breakdown());
            }
        }

        public static void ExactSixtyCornersAreTwoBendsAtEveryHeading()
        {
            for (int h = 0; h < 360; h += 5)
            {
                var cost = Price(Legs(h, 3f, h + 60f, 1f, h, 3f));
                Assert.Near(3.048f, cost.TurnFeeMetres, "heading " + h + " / " + cost.Breakdown());
                Assert.Equal(15, cost.CheckDc ?? 0, "heading " + h + " / " + cost.Breakdown());
            }
        }

        public static void ACarriedExactFiveDegreeJogSettlesFreeAtEveryHeading()
        {
            // Order one turns 30 degrees, returns 25 and stops 1 m later; order two flies straight on. The carried jog is
            // settled by the second order and still owes nothing.
            for (int h = 0; h < 360; h += 7)
            {
                RoutePoint[] first = Legs(h, 3f, h + 30f, 1f, h + 5f, 1f);
                BendPlan one = PilotRules.Plan(first, null, null, null, 0f);
                Assert.Near(0f, ManeuverCost.Of(AimRoute.Length(first), 2f, 2f, one).TurnFeeMetres, "heading " + h + ": the planned jog");
                RoutePoint end = first[first.Length - 1];
                RoutePoint[] second = Legs(h + 5f, 3f).Select(p => new RoutePoint(p.X + end.X, 0f, p.Z + end.Z)).ToArray();
                double r = (h + 5f) * Math.PI / 180.0;
                var cost = Price(second, (float)-Math.Sin(r), (float)Math.Cos(r), one.Tail, one.TailMetresToEnd);
                Assert.Near(0f, cost.TurnFeeMetres, "heading " + h + " / " + cost.Breakdown());
            }
        }

        public static void NearThresholdControlsStillDistinguishRealDifferences()
        {
            Assert.Near(0f, Price(Legs(0f, 3f, 19.99f, 3f)).TurnFeeMetres, "under 20");
            Assert.Near(1.524f, Price(Legs(0f, 3f, 30f, 1f, 5.01f, 3f)).TurnFeeMetres, "outside jog");
            Assert.Near(1.524f, Price(Legs(0f, 3f, -59.99f, 1f, 0f, 3f)).TurnFeeMetres, "under 60");
            Assert.Equal(15, Price(Legs(0f, 3f, 169.99f, 3f)).CheckDc ?? 0, "under reversal");
        }
    }
}
