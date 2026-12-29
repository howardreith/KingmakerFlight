using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 21 (C3): an interruption against an empty predicate is not a Stop.</summary>
    public static class InterruptRuleTests
    {
        public static void PlainInterruptionsAlwaysEndTheOrder()
        {
            Assert.True(InterruptRule.EndsFlightOrder(false, 0, false), "the plain InterruptAll / InterruptMove, nothing to match");
            Assert.True(InterruptRule.EndsFlightOrder(false, 3, false), "the plain interruption with commands");
        }

        public static void TheGamesStopAndControlLockEndIt()
        {
            Assert.True(InterruptRule.EndsFlightOrder(true, 0, true), "Stop (c => !c.IsStarted) with no command: it would stop a player's unstarted move");
            Assert.True(InterruptRule.EndsFlightOrder(true, 0, true), "a cutscene's lock (c => !c.Cutscene)");
        }

        public static void AnEmptyAiOnlyInterruptionDoesNot()
        {
            Assert.True(!InterruptRule.EndsFlightOrder(true, 0, false), "an inactive brain's tick with no AI command on the character");
            Assert.True(InterruptRule.EndsFlightOrder(true, 1, false), "the same tick with an AI command to interrupt ends it");
        }
    }
}
