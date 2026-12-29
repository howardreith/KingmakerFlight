using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 19 (A2): the spent cast's refusal, with the readings of run 20261229T044955Z and Codex R1-F2 and R2-F1.</summary>
    public static class ApproachBudgetTests
    {
        public static void AnApproachPastTheMoveActionIsRefusedWithTheTravelInFeet()
        {
            string refusal = ApproachBudget.Refusal(1.5f, .058f, true, true);
            Assert.True(refusal == "not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)", refusal);
            Assert.True(ApproachBudget.Refusal(1.5f, -1f, true, true).Contains("0 ft left"), "a negative remainder reads as none");
        }

        public static void NoUnaffordableStartAndNoAffordableStepIsStopped()
        {
            Assert.True(ApproachBudget.Refusal(.100f, .058f, true, true) != null, "R1-F2: 0.100 m needed with 0.058 m left is refused before any debit");
            Assert.True(ApproachBudget.Refusal(.04f, .09f, true, true) == null, "R2-F1: 0.04 m needed with 0.09 m left is affordable and goes on");
            Assert.True(ApproachBudget.Refusal(.09f, .09f, true, true) == null, "exactly the remainder");
            Assert.True(ApproachBudget.Refusal(.094f, .09f, true, true) == null, "within float noise");
            Assert.True(ApproachBudget.Refusal(.1f, .09f, true, true) != null, "1 cm past the remainder");
            Assert.True(ApproachBudget.Refusal(.29f, .239f, true, true) != null, "r2-4: the bent path's remaining travel past the remainder is stopped on the way");
        }

        public static void AnAffordableApproachAndEveryOtherCaseRunAsTheEngineDecides()
        {
            Assert.True(ApproachBudget.Refusal(3f, 6.096f, true, true) == null, "the approach cell: 3 m of a 6.1 m move action");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, false, true) == null, "no standard action to keep: the engine's own outcome");
            Assert.True(ApproachBudget.Refusal(1.5f, .058f, true, false) == null, "an order that does not act with the standard action");
            Assert.True(ApproachBudget.Refusal(float.NaN, .058f, true, true) == null, "an unknown distance is never refused");
            Assert.True(ApproachBudget.Refusal(1.5f, float.PositiveInfinity, true, true) == null, "an unknown remainder is never refused");
        }
    }
}
