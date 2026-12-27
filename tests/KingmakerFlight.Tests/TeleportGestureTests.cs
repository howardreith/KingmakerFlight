using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R23): a point teleport's arrival height is chosen as a destination order's is.
    /// Ctrl pins the floor point, vertical mouse motion sets the height, the release keeps both until the pointer moves away,
    /// and no wheel is involved.
    /// </summary>
    public static class TeleportGestureTests
    {
        private static readonly AltitudeLimits Limits = new AltitudeLimits(.5f, 9f);

        public static void CtrlPinsTheFloorAndVerticalMotionSetsTheHeight()
        {
            var g = new TeleportGesture();
            g.Begin(1.5f, false);
            Assert.True(!g.Tick(false, true, 500f, 400f, 1080f, .016f, Limits), "no pin without Ctrl");
            Assert.True(g.Tick(true, true, 500f, 400f, 1080f, .016f, Limits) && g.Pinned, "a Ctrl press pins the floor point");
            // 125 px up: 5 px dead zone, then 60 px a metre.
            for (int i = 1; i <= 5; i++) g.Tick(true, true, 500f, 400f + 25f * i, 1080f, .016f, Limits);
            Assert.Near(3.5f, g.Height, "two metres higher");
            Assert.True(g.KeepsFloor(500f, 525f), "the floor stays pinned while Ctrl is held, wherever the pointer is");
            g.Tick(false, true, 500f, 525f, 1080f, .016f, Limits);
            Assert.True(!g.Pinned && g.KeepsFloor(503f, 527f), "released: the pin is kept while the pointer stays put");
            Assert.Near(3.5f, g.Height, "the height is kept");
            Assert.True(!g.KeepsFloor(520f, 540f), "moved away: the floor follows the pointer again");
            Assert.True(!g.KeepsFloor(503f, 527f), "and does not come back");
            Assert.Near(3.5f, g.Height, "still at the chosen height");
        }

        public static void ACtrlAlreadyHeldPinsNothingAndNoFloorPinsNothing()
        {
            var g = new TeleportGesture();
            g.Begin(2f, true);
            Assert.True(!g.Tick(true, true, 10f, 10f, 1080f, .016f, Limits) && !g.Pinned, "Ctrl held from before the targeting pins nothing");
            g.Tick(false, true, 10f, 10f, 1080f, .016f, Limits);
            Assert.True(!g.Tick(true, false, 10f, 10f, 1080f, .016f, Limits) && !g.Pinned, "over no floor a press pins nothing");
            g.Tick(false, true, 10f, 10f, 1080f, .016f, Limits);
            Assert.True(g.Tick(true, true, 10f, 10f, 1080f, .016f, Limits), "a fresh press over a floor pins");
        }

        public static void TheRangeLowersTheHeightAndTheLimitsBoundIt()
        {
            var g = new TeleportGesture();
            g.Begin(2f, false);
            g.Tick(true, true, 0f, 100f, 1080f, .016f, Limits);
            for (int i = 1; i <= 40; i++) g.Tick(true, true, 0f, 100f + 25f * i, 1080f, .016f, Limits);
            Assert.Near(9f, g.Height, "no higher than the maximum");
            g.Limit(PointTeleportReach.HighestArrival(10f, 8f, 0f, 0f), .5f);
            Assert.Near(6f, g.Height, "lowered to stay within 10 m in three dimensions");
        }
    }
}
