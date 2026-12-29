using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 19 (A2): the spent cast's refusal and boundary stop, with the readings of run 20261229T044955Z and Codex R1-F2.</summary>
    public static class ApproachBudgetTests
    {
        public static void AnApproachPastTheMoveActionIsRefusedWithTheTravelInFeet()
        {
            string refusal = ApproachBudget.Refusal(1.5f, .058f, .07f, true, true);
            Assert.True(refusal == "not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)", refusal);
            Assert.True(ApproachBudget.Refusal(1.5f, -1f, .07f, true, true).Contains("0 ft left"), "a negative remainder reads as none");
        }

        public static void AnApproachInsideTheToleranceIsStoppedBeforeItCrossesTheRemainder()
        {
            Assert.True(ApproachBudget.Refusal(.100f, .058f, .03f, true, true) == null, "R1-F2's example before it moves: inside the tolerance, it may go");
            string stop = ApproachBudget.Refusal(.042f, 0f, .03f, true, true);
            Assert.True(stop == "the move action ran out 0.1 ft short of range (going on would take the standard action)", "the same approach once the remainder is gone: " + stop);
            Assert.True(ApproachBudget.Refusal(.6f, .05f, .07f, true, true) != null, "a bent path: the straight estimate passed, the remainder is gone first");
            Assert.True(ApproachBudget.Refusal(.005f, 0f, .03f, true, true) == null, "reached within the engine's rounding: it acts");
            Assert.True(ApproachBudget.Refusal(.42f, .4f, .07f, true, true) == null, "inside the tolerance and the next tick cannot pass the remainder yet");
        }

        public static void AnAffordableApproachAndEveryOtherCaseRunAsTheEngineDecides()
        {
            Assert.True(ApproachBudget.Refusal(3f, 6.096f, .07f, true, true) == null, "the approach cell: 3 m of a 6.1 m move action");
            Assert.True(ApproachBudget.Refusal(.1f, .058f, 0f, true, true) == null, "within the 5 cm tolerance, before any travel");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, .07f, false, true) == null, "no standard action to keep: the engine's own outcome");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, .07f, true, false) == null, "an order that does not act with the standard action");
            Assert.True(ApproachBudget.Refusal(float.NaN, .058f, .07f, true, true) == null, "an unknown distance is never refused");
            Assert.True(ApproachBudget.Refusal(1.5f, float.PositiveInfinity, .07f, true, true) == null, "an unknown remainder is never refused");
        }
    }
}
