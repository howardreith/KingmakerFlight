using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FloorSafetyTests
    {
        public static void APlaneInReachOfAMovementOrStandingRayDoesNotBecomeSupport()
        {
            Assert.True(FloorSafety.Support(-1.9792f, -1.9792f, 4.0662f, 0f) == FloorSafety.Rebase, "Tomb");
            Assert.True(FloorSafety.Support(1.3827f, 1.3827f, 9.0348f, 0f) == FloorSafety.Rebase, "chandelier");
            Assert.True(FloorSafety.Support(4f, 4f, 0f, 0f) == FloorSafety.Rebase, "lower story");
            Assert.True(FloorSafety.Support(4f, 0f, 0f, 0f) == FloorSafety.Missing, "lost support");
        }

        public static void EachStairUsesThePreviousContactInsteadOfAFlatTakeoffPlane()
        {
            float y = -1.2f;
            foreach (float rise in new[] { 0.11f, 0.16f, 0.3f, 0.31f, -0.24f, -0.28f })
            {
                float next = y + rise;
                Assert.True(FloorSafety.Support(y, next, next, 0.06f) == null, "ordinary step");
                y = next;
            }
        }

        public static void MissingContactsAndUnknownHeadroomAreNotClearance()
        {
            Assert.True(FloorSafety.Support(1f, null, 1f, 0f) != null, "low contact");
            Assert.True(FloorSafety.Support(1f, 1f, null, 0f) != null, "native fallback");
            Assert.True(FloorSafety.Support(1f, 1f, 1f, null) != null, "sphere");
            Assert.True(FloorSafety.Support(1f, float.NaN, 1f, 0f) != null, "invalid measurement");
            Assert.True(FloorSafety.Body(false, 2.3f, false) == null, "low flight");
            Assert.True(FloorSafety.Body(false, 3.1f, false) == FloorSafety.Unknown, "unknown");
            Assert.True(FloorSafety.Body(true, 10.8f, false) == null, "open sky");
            Assert.True(FloorSafety.Body(true, 2.3f, true) == FloorSafety.Blocked, "obstacle along a route");
        }
    }
}
