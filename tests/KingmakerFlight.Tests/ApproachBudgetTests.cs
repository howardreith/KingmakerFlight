using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 19 (A2): the spent cast's refusal, with the readings of run 20261229T044955Z.</summary>
    public static class ApproachBudgetTests
    {
        public static void AnApproachPastTheMoveActionIsRefusedWithTheTravelInFeet()
        {
            string refusal = ApproachBudget.Refusal(1.5f, .058f, true, true);
            Assert.True(refusal == "not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)", refusal);
            Assert.True(ApproachBudget.Refusal(1.5f, -1f, true, true).Contains("0 ft left"), "a negative remainder reads as none");
        }

        public static void AnAffordableApproachAndEveryOtherCaseRunAsTheEngineDecides()
        {
            Assert.True(ApproachBudget.Refusal(3f, 6.096f, true, true) == null, "the approach cell: 3 m of a 6.1 m move action");
            Assert.True(ApproachBudget.Refusal(.1f, .058f, true, true) == null, "within the 5 cm tolerance");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, false, true) == null, "no standard action to keep: the engine's own outcome");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, true, false) == null, "an order that does not act with the standard action");
            Assert.True(ApproachBudget.Refusal(float.NaN, .058f, true, true) == null, "an unknown distance is never refused");
            Assert.True(ApproachBudget.Refusal(1.5f, float.PositiveInfinity, true, true) == null, "an unknown remainder is never refused");
        }
    }
}
