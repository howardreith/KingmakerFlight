using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 18 (A): a climb confirmed over a moving walk follows the walk's stopping step and nothing larger.</summary>
    public static class StoppingStepTests
    {
        public static void TheWalksStoppingStepIsFollowedAndATeleportIsNot()
        {
            Assert.True(StoppingStep.Follows(.12192f, 3.048f, .04f), "s18-c2: 0.122 m, one tick at 3.048 m/s");
            Assert.True(!StoppingStep.Follows(.04f, 3.048f, .04f), "within the 5 cm tolerance: nothing to follow");
            Assert.True(!StoppingStep.Follows(.3f, 3.048f, .04f), "more than one step: ends the climb");
            Assert.True(!StoppingStep.Follows(2f, 3.048f, .04f), "a teleport ends it");
            Assert.True(!StoppingStep.Follows(.12f, 0f, .04f), "no speed: nothing to follow");
            Assert.True(!StoppingStep.Follows(.12f, 3.048f, 0f), "no time passed (paused): nothing to follow");
        }
    }
}
