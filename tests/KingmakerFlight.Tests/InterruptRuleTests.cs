using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 21 (C3): an interruption that removed nothing and is no Stop is not an interruption of Flight's work.</summary>
    public static class InterruptRuleTests
    {
        public static void PlainInterruptionsAlwaysEndTheOrder()
        {
            Assert.True(InterruptRule.EndsFlightOrder(false, 0, false), "the plain InterruptAll / InterruptMove, nothing removed");
            Assert.True(InterruptRule.EndsFlightOrder(false, 3, false), "the plain interruption with commands removed");
        }

        public static void ThePlayersStopEndsIt()
        {
            Assert.True(InterruptRule.EndsFlightOrder(true, 0, true), "the player's Stop (c => !c.IsStarted) with nothing unstarted to remove");
            Assert.True(InterruptRule.EndsFlightOrder(true, 2, true), "the player's Stop removing two queued commands");
        }

        public static void ACutscenesControlLockEndsItOnAnEmptyList()
        {
            // Codex R3-F1: genuine control loss (CommandLockControls, c => !c.Cutscene) with nothing to remove still ends it; the
            // native adapter passes the lock's own hook as the third input.
            Assert.True(InterruptRule.EndsFlightOrder(true, 0, true), "a cutscene's control lock with nothing removed");
        }

        public static void AnInterruptionThatRemovedACommandEndsIt()
        {
            Assert.True(InterruptRule.EndsFlightOrder(true, 1, false), "a predicated interruption that removed a command (an AI command, a cutscene's lock)");
        }

        public static void AnEmptyInterruptionThatIsNoStopDoesNot()
        {
            Assert.True(!InterruptRule.EndsFlightOrder(true, 0, false), "an inactive brain's tick with no AI command on the character");
        }
    }
}
