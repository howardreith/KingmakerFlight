using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 20 (B3): only a descent that follows the game's walk to an exit keeps going while it is moved sideways.</summary>
    public static class VerticalAnchorTests
    {
        public static void AnOrdinaryHeightChangeEndsWhenMovedAway()
        {
            Assert.True(!VerticalAnchor.MovedAway(false, .05f), "5 cm is within the anchor");
            Assert.True(VerticalAnchor.MovedAway(false, .0501f), "just past 5 cm ends it (the 0.1.6 rule)");
            Assert.True(VerticalAnchor.MovedAway(false, .07f), "the s20-6 per-tick drift of the walk ends an ordinary order");
        }

        public static void AnExitDescentFollowsItsWalk()
        {
            Assert.True(!VerticalAnchor.MovedAway(true, .07f), "the exit walk's per-tick drift");
            Assert.True(!VerticalAnchor.MovedAway(true, 12f), "the whole walk to the exit");
        }
    }
}
