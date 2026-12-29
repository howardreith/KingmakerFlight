using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 19 (Codex R1-F8): the approach-ended message names the actual end, and invites a re-order only when one can act.</summary>
    public static class ApproachOutcomeTests
    {
        public static void TheMovedTargetIsNamedAndTheReorderOffered()
        {
            string m = ApproachOutcome.Message("Flight Tester", "Acid Splash", false, true, true, true);
            Assert.True(m == "Flight Tester: Acid Splash was not used: the target was out of range when the approach ended. Click the target again to act from here.", m);
        }

        public static void SightAndActionsAreToldApart()
        {
            Assert.True(ApproachOutcome.Message("A", "Acid Splash", true, false, true, true).Contains("out of sight"), "in range but blocked");
            Assert.True(ApproachOutcome.Message("A", "Acid Splash", true, true, false, true).Contains("no action was left"), "out of actions");
            Assert.True(!ApproachOutcome.Message("A", "Acid Splash", true, true, false, true).Contains("Click the target again"), "no action: no invitation");
            Assert.True(!ApproachOutcome.Message("A", "Acid Splash", false, true, true, false).Contains("Click the target again"), "out of range with no movement: no invitation");
            Assert.True(ApproachOutcome.Message("A", "the attack", true, true, true, false).Contains("Click the target again"), "in range and sight with the action: it can act without moving");
            Assert.True(!ApproachOutcome.Message("A", "Acid Splash", true, false, true, true).Contains("Click the target again"), "out of sight: no promise that a click will act");
        }
    }
}
