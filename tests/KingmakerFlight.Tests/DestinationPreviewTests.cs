using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class DestinationPreviewTests
    {
        public static void ForecastUsesTheCompleteQuoteAndRoundsOnlyOnce()
        {
            AimQuote q = AimPlan.Quote(3f, 4f, 3.5f, null, CombatMode.TurnBased, true, 12f);
            Assert.Equal("4.0 m · Cost 14.8 ft · Est. left 24.6 ft", AimPlan.Label(q, true), "combined flight");
            q = AimPlan.Quote(3f, 4f, 0f, null, CombatMode.TurnBased, true, 1f);
            Assert.Equal("4.0 m · Cost 3.3 ft · Left 0 ft", AimPlan.Label(q, true), "exact vertical");
            q = AimPlan.Quote(3f, 3f, 1f, null, CombatMode.TurnBased, true, 1.2f);
            Assert.Contains("Est. left 0.7 ft", AimPlan.Label(q, true), "subtract metres before rounding to feet");
        }

        public static void UnknownOrRefusedOrdersHaveNoInventedRemainder()
        {
            foreach (AimQuote q in new[]
            {
                AimPlan.Quote(2f, 3f, 0f, AimRoute.Pending, CombatMode.TurnBased, true, 12f),
                AimPlan.Quote(2f, 3f, 4f, null, CombatMode.TurnBased, false, 0f),
                AimPlan.Quote(2f, 2f, 0f, null, CombatMode.TurnBased, true, 10f),
                AimPlan.Quote(2f, 2f, 4f, null, CombatMode.TurnBased, true, 2f),
                AimPlan.Quote(2f, 3f, 4f, null, CombatMode.OutOfCombat, false, 0f)
            })
            {
                string s = AimPlan.Label(q, true);
                Assert.True(!s.Contains("Est. left") && !s.Contains("Left ") && !s.Contains("Cost "), s);
            }
        }

        public static void BendPriceIncludesTheFeeExactlyOnceAndUnknownChanceIsExplicit()
        {
            var route = new List<RoutePoint> { new RoutePoint(0, 0, 0), new RoutePoint(0, 0, 3) };
            var cost = ManeuverCost.Of(3f, 2f, 2f, PilotRules.Bends(route, 1f, 0f));
            AimQuote q = AimPlan.Quote(2f, 2f, 3f, null, CombatMode.TurnBased, true, 5f, null, cost);
            string s = AimPlan.Label(q, true);
            Assert.Contains("Cost 14.8 ft · Est. left 1.6 ft", s, "3 m plus one five-foot fee");
            Assert.True(s.Contains("DC 15") && s.Contains("chance unavailable") && !s.Contains("0%"), s);
        }

        public static void EdgeCaptionsAvoidTheToolbarPortraitsAndReadout()
        {
            foreach (bool pad in new[] { false, true })
            foreach (bool combat in new[] { false, true })
            foreach (float side in new[] { -50f, 0f, 400f, 1650f })
            foreach (float top in new[] { -800f, 100f, 780f })
            {
                float x = side, y = top;
                AimPreview.PlaceLabel(1600f, 900f, combat, pad, pad ? 171f : 4f, 560f, 126f,
                    new[] { 171f, 120f, 520f, 80f }, ref x, ref y);
                Assert.True(x >= (pad ? 171f : 4f) && x + 560f <= 1596f, "screen sides");
                Assert.True(y >= (combat && !pad ? 99f : 4f) && y + 126f <= (combat ? 630f : 684f), "bars");
                Assert.True(x > 691f || y > 200f, "readout");
            }
        }
    }
}
