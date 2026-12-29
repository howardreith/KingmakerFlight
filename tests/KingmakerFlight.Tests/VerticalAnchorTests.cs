using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 20 (B3, Codex R1-F2): only a descent following the game's walk to an exit keeps going while that walk moves the flyer,
    /// and only by a step the walk can make in one tick.
    /// </summary>
    public static class VerticalAnchorTests
    {
        public static void AnOrdinaryHeightChangeEndsWhenMovedAway()
        {
            Assert.True(!VerticalAnchor.MovedAway(false, .05f, 9f), "5 cm is within the anchor");
            Assert.True(VerticalAnchor.MovedAway(false, .0501f, 9f), "just past 5 cm ends it (the 0.1.6 rule), whatever the walk step");
            Assert.True(VerticalAnchor.MovedAway(false, .07f, 9f), "the s20-6 per-tick drift of the walk ends an ordinary order");
        }

        public static void AnExitDescentFollowsOnlyAWalkStep()
        {
            float step = VerticalAnchor.WalkStep(3.048f, 1f / 30f);
            Assert.True(System.Math.Abs(step - (3.048f * 2f / 30f + .1f)) < 1e-5f, "twice the speed over the tick plus 10 cm: " + step);
            Assert.True(!VerticalAnchor.MovedAway(true, .07f, step), "the exit walk's per-tick drift");
            Assert.True(!VerticalAnchor.MovedAway(true, step, step), "a full walk step");
            Assert.True(VerticalAnchor.MovedAway(true, 1.2f, step), "a 1.2 m jump in one tick is not the walk (a relocation)");
            Assert.True(VerticalAnchor.MovedAway(true, .11f, VerticalAnchor.WalkStep(0f, 1f / 30f)), "a stopped walker allows 10 cm");
        }

        public static void ABadTickNeverWidensTheStep()
        {
            Assert.True(VerticalAnchor.WalkStep(-3f, .1f) == .1f, "no negative speed");
            Assert.True(VerticalAnchor.WalkStep(3f, -.1f) == .1f, "no negative time");
        }
    }
}
