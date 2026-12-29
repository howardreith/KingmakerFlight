using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 18 (A; Codex R1-F4): a climb confirmed over a moving walk follows that walk's one stopping step, measured in its
    /// movement tick along its heading, and nothing else.
    /// </summary>
    public static class StoppingStepTests
    {
        public static void TheWalksStoppingStepIsFollowedAndOtherDisplacementsAreNot()
        {
            Assert.True(StoppingStep.Follows(.12192f, 0f, 1f, 0f, 3.048f, .04f), "s18-c2: the direct key's 0.122 m step along the walk");
            Assert.True(StoppingStep.Follows(0f, -.1524f, 0f, -1f, 3.81f, .04f), "s18-c3: the D-pad column's 0.152 m step at 3.81 m/s");
            Assert.True(StoppingStep.Follows(.1f, 0f, 1f, 0f, 3.048f, .0328f), "a shorter frame, its own step");
            Assert.True(!StoppingStep.Follows(.12192f, 0f, 1f, 0f, 3.048f, .025f), "the same step against a shorter tick's delta: too long for that tick");
            Assert.True(!StoppingStep.Follows(.04f, 0f, 1f, 0f, 3.048f, .04f), "within the 5 cm tolerance: nothing to follow");
            Assert.True(!StoppingStep.Follows(0f, .12f, 1f, 0f, 3.048f, .04f), "a lateral shove of the same size");
            Assert.True(!StoppingStep.Follows(-.12f, 0f, 1f, 0f, 3.048f, .04f), "a reverse shove of the same size");
            Assert.True(!StoppingStep.Follows(.3f, 0f, 1f, 0f, 3.048f, .04f), "more than one step");
            Assert.True(!StoppingStep.Follows(2f, 0f, 1f, 0f, 3.048f, .04f), "a teleport");
            Assert.True(!StoppingStep.Follows(.12f, 0f, 0f, 0f, 3.048f, .04f), "no heading recorded");
            Assert.True(!StoppingStep.Follows(.12f, 0f, 1f, 0f, 3.048f, 0f), "no time passed (paused)");
        }
    }
}
