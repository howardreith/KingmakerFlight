using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Stands in for a game unit: a native height carrier plus the placement it implies. Placement models the engine
    /// contract (world elevation = reference surface + carrier), so tests assert the resulting elevation, not calls.
    /// </summary>
    internal sealed class FakeBody : IFlightBody
    {
        public FakeBody(string id, float surface = 10f)
        {
            Id = id;
            Surface = surface;
            Elevation = surface;
        }

        public string Id { get; }
        public bool IsValid { get; set; } = true;
        public float NativeHeight { get; set; }
        public float Surface { get; }
        public float Elevation { get; private set; }
        public int Placements { get; private set; }
        public bool FailNextApply { get; set; }

        /// <summary>Like the game adapter: the carrier is written, then placement throws.</summary>
        public bool FailAfterWriteNextApply { get; set; }

        public void ApplyHeight(float metres)
        {
            if (FailNextApply)
            {
                FailNextApply = false;
                throw new System.InvalidOperationException("placement failed");
            }

            NativeHeight = metres;
            if (FailAfterWriteNextApply)
            {
                FailAfterWriteNextApply = false;
                throw new System.InvalidOperationException("placement failed after write");
            }

            Elevation = Surface + metres;
            Placements++;
        }

        /// <summary>Another native writer (a jump ability, a pit) changing the carrier.</summary>
        public void ForeignWrite(float metres)
        {
            NativeHeight = metres;
            Elevation = Surface + metres;
        }
    }

    public static class FlightControllerTests
    {
        private static FlightController NewController(List<FlightEvent> events = null)
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            if (events != null) controller.Changed += events.Add;
            return controller;
        }

        public static void TakeOffRaisesTheBodyAboveItsSurfaceAndOwnsIt()
        {
            var body = new FakeBody("ranger", surface: 4.25f);
            var controller = NewController();

            Assert.Null(controller.TryTakeOff(body, 3f), "takeoff refused");

            Assert.Near(3f, body.NativeHeight, "carrier");
            Assert.Near(7.25f, body.Elevation, "world elevation is surface plus altitude");
            Assert.True(controller.IsAirborne("ranger"), "owned after takeoff");
            Assert.Near(3f, controller.OwnedAltitude("ranger").Value, "owned altitude");
        }

        public static void LandRestoresTheSurfaceAndReleasesOwnership()
        {
            var body = new FakeBody("ranger", surface: 4.25f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);

            Assert.True(controller.Land(body), "land");

            Assert.Near(0f, body.NativeHeight, "carrier cleared");
            Assert.Near(4.25f, body.Elevation, "back on the surface");
            Assert.True(!controller.IsAirborne("ranger"), "released");
            Assert.Contains("Landed", events[events.Count - 1].Detail, "release reason");
            Assert.True(!controller.Land(body), "a second land is a no-op");
        }

        public static void AltitudeOutsideLimitsIsRefusedWithoutWriting()
        {
            var body = new FakeBody("ranger");
            var controller = NewController();

            Assert.Contains("outside", controller.TryTakeOff(body, 12f), "too high");
            Assert.Contains("outside", controller.TryTakeOff(body, 0.1f), "too low");
            Assert.Equal(0, body.Placements, "nothing placed");
            Assert.True(!controller.IsAirborne("ranger"), "not owned");

            controller.TryTakeOff(body, 2f);
            Assert.Contains("outside", controller.TrySetAltitude(body, 9.5f), "adjust beyond max");
            Assert.Near(2f, body.NativeHeight, "altitude unchanged after refused adjust");
        }

        public static void AdjustingAltitudeMovesTheBodyAndTheOwnedValue()
        {
            var body = new FakeBody("ranger", surface: 1f);
            var controller = NewController();
            controller.TryTakeOff(body, 2f);

            Assert.Null(controller.TrySetAltitude(body, 6f), "adjust");

            Assert.Near(7f, body.Elevation, "elevation follows");
            Assert.Near(6f, controller.OwnedAltitude("ranger").Value, "owned altitude follows");
        }

        public static void TakeOffOverAForeignHeightIsRefused()
        {
            var body = new FakeBody("ranger");
            body.ForeignWrite(1.5f);
            var controller = NewController();

            Assert.Contains("another writer", controller.TryTakeOff(body, 3f), "refusal");
            Assert.Near(1.5f, body.NativeHeight, "foreign value untouched");
        }

        public static void InvalidOrDuplicateTakeOffIsRefused()
        {
            var controller = NewController();
            var gone = new FakeBody("gone") { IsValid = false };
            Assert.Contains("not in the loaded scene", controller.TryTakeOff(gone, 2f), "invalid body");
            Assert.Equal(0, gone.Placements, "invalid body untouched");

            var body = new FakeBody("ranger");
            controller.TryTakeOff(body, 2f);
            Assert.Contains("already airborne", controller.TryTakeOff(body, 3f), "duplicate");
            Assert.Near(2f, body.NativeHeight, "first altitude kept");
        }

        public static void ForeignWriterTakesOverAndTheControllerYieldsWithoutWriting()
        {
            var body = new FakeBody("ranger");
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;

            body.ForeignWrite(0.75f);
            controller.Tick();

            Assert.True(!controller.IsAirborne("ranger"), "ownership relinquished");
            Assert.Near(0.75f, body.NativeHeight, "foreign value not overwritten");
            Assert.Equal(placements, body.Placements, "no write after yielding");
            Assert.Contains("ForeignWriter", events[events.Count - 1].Detail, "reason");
        }

        public static void UnitLeavingTheSceneIsDroppedWithoutWriting()
        {
            var body = new FakeBody("ranger");
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;

            body.IsValid = false;
            controller.Tick();

            Assert.True(!controller.IsAirborne("ranger"), "dropped");
            Assert.Equal(placements, body.Placements, "never touches a unit outside the scene");
        }

        public static void ReleaseAllLandsEveryOwnedUnitAndOnlyRestoresWhatItWrote()
        {
            var a = new FakeBody("a", surface: 0f);
            var b = new FakeBody("b", surface: 2f);
            var c = new FakeBody("c", surface: 5f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(a, 1f);
            controller.TryTakeOff(b, 4f);
            controller.TryTakeOff(c, 2f);
            c.ForeignWrite(0.5f); // taken over but not yet noticed by a tick

            controller.ReleaseAll(ReleaseReason.Disabled);

            Assert.Equal(0, controller.OwnedCount, "nothing owned");
            Assert.Near(0f, a.Elevation, "a landed");
            Assert.Near(2f, b.Elevation, "b landed");
            Assert.Near(0.5f, c.NativeHeight, "c's foreign value left alone");
            Assert.Equal(3, events.FindAll(e => e.Kind == "released" && e.Detail.StartsWith("Disabled")).Count, "three disabled releases");
        }

        public static void RepeatedTakeOffAndLandCyclesLeaveNoResidue()
        {
            var body = new FakeBody("ranger", surface: 3f);
            var controller = NewController();
            for (int i = 0; i < 25; i++)
            {
                Assert.Null(controller.TryTakeOff(body, 0.5f + i * 0.3f), "takeoff " + i);
                controller.Tick();
                Assert.True(controller.Land(body), "land " + i);
            }

            Assert.Near(0f, body.NativeHeight, "carrier");
            Assert.Near(3f, body.Elevation, "surface");
            Assert.Equal(0, controller.OwnedCount, "no owned residue");
        }

        public static void FailedPlacementDuringTakeOffStaysOwnedSoAFaultReleaseCanRestoreIt()
        {
            var body = new FakeBody("ranger") { FailNextApply = true };
            var controller = NewController();

            try
            {
                controller.TryTakeOff(body, 3f);
                Assert.True(false, "placement failure should propagate");
            }
            catch (System.InvalidOperationException)
            {
            }

            Assert.True(controller.IsAirborne("ranger"), "still tracked for the fault release");
            controller.ReleaseAll(ReleaseReason.Fault);
            Assert.Near(0f, body.NativeHeight, "restored");
            Assert.Equal(0, controller.OwnedCount, "released");
        }

        public static void AltitudeChangeThatFailsAfterWritingIsStillRestoredByTheFaultRelease()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.FailAfterWriteNextApply = true;

            try
            {
                controller.TrySetAltitude(body, 5f);
                Assert.True(false, "placement failure should propagate");
            }
            catch (System.InvalidOperationException)
            {
            }

            Assert.Near(5f, body.NativeHeight, "carrier holds the partial write");
            controller.ReleaseAll(ReleaseReason.Fault);
            Assert.Near(0f, body.NativeHeight, "partial write restored, not mistaken for a foreign writer");
            Assert.Near(2f, body.Elevation, "back on the surface");
        }

        public static void InterruptedWriteNoticedByTickIsReleasedAsAFault()
        {
            var body = new FakeBody("ranger");
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            body.FailAfterWriteNextApply = true;
            try { controller.TrySetAltitude(body, 4f); } catch (System.InvalidOperationException) { }

            controller.Tick();

            Assert.Near(0f, body.NativeHeight, "restored");
            Assert.Contains("Fault", events[events.Count - 1].Detail, "reason");
        }

        public static void LimitsRejectNonPositiveOrInvertedBounds()
        {
            foreach (float[] bounds in new[] { new[] { 0f, 5f }, new[] { -1f, 5f }, new[] { 3f, 2f }, new[] { float.NaN, 2f } })
            {
                bool threw = false;
                try { new AltitudeLimits(bounds[0], bounds[1]); }
                catch (System.ArgumentOutOfRangeException) { threw = true; }
                Assert.True(threw, "bounds " + bounds[0] + ".." + bounds[1]);
            }
        }
    }
}
