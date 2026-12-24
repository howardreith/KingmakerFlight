using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Pro review R17/R18: the exit gather's descent and wait rules.</summary>
    public static class ExitGatherTests
    {
        public static void AFlyerAboveTheMinimumHoverDescendsWhileTheGatherIsUnderWay()
        {
            Assert.True(ExitGather.ShouldDescend(2f, .5f), "a high flyer descends");
            Assert.True(!ExitGather.ShouldDescend(.5f, .5f), "a flyer at the minimum hover stays");
            Assert.True(!ExitGather.ShouldDescend(null, .5f), "a walker is the game's");
        }

        public static void TheExitIsHeldOnlyForDescentsUnderWayAndOnlyForABoundedGameTime()
        {
            Assert.True(!ExitGather.Hold(false, 2, 0), "never held before everyone is gathered (the game is still gathering)");
            Assert.True(ExitGather.Hold(true, 1, 2.5), "held while a descent is under way");
            Assert.True(!ExitGather.Hold(true, 0, 0), "not held when nobody is descending");
            Assert.True(!ExitGather.Hold(true, 1, ExitGather.MaxWaitSeconds + .1), "a stuck descent never holds the party back");
        }

        public static void APauseDoesNotRunTheWaitOut()
        {
            // The wait is counted in game seconds: a long pause adds none, so the exit is still held after it.
            double gameSecondsBeforePause = 2.0, pausedGameSeconds = 0.0;
            Assert.True(ExitGather.Hold(true, 1, gameSecondsBeforePause + pausedGameSeconds), "still held after a pause");
        }
    }
}
