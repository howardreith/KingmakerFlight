using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FloorSafetyTests
    {
        private sealed class Body : IFlightBody, IFloorClearance
        {
            public string Id => "flyer";
            public bool Exists => true;
            public bool CanPlace => true;
            public bool NativeWriterActive { get; set; }
            public float NativeHeight { get; private set; }
            public int Writes { get; private set; }
            public string Risk { get; set; }
            public string CheckHeight(float target) => Risk;
            public void WriteCarrier(float metres) { NativeHeight = metres; Writes++; }
            public void Place() { }
        }

        public static void ClearanceIsFreshAtBothWritesAndDoesNotHoldLandingHostage()
        {
            var flight = new FlightController(new AltitudeLimits(0.5f, 10f));
            var body = new Body();
            Assert.True(flight.TakeOffPrecheck(body, 5f) == null, "an earlier quote was clear");
            body.Risk = FloorSafety.Rebase;
            Assert.True(flight.TakeOffPrecheck(body, 5f) == body.Risk && flight.TryTakeOff(body, 5f) == body.Risk
                && body.Writes == 0 && flight.OwnedCount == 0, "unsafe takeoff");
            body.Risk = null;
            Assert.True(flight.TryTakeOff(body, 0.5f) == null && flight.AltitudePrecheck(body, 5f) == null, "low flight");
            body.Risk = FloorSafety.Blocked;
            Assert.True(flight.AltitudePrecheck(body, 5f) == body.Risk && flight.TrySetAltitude(body, 5f) == body.Risk
                && flight.OwnedAltitude(body.Id) == 0.5f && body.Writes == 1, "refuse the change without a write");
            Assert.True(flight.Land(body) && body.NativeHeight == 0f && body.Writes == 2, "landing remains available");
        }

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
