using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Stands in for a game unit. The carrier lives on the entity; placement (which needs a view) moves the visible and
    /// gameplay position to surface + carrier, as the engine's placement does. Tests assert the resulting carrier,
    /// elevation and ownership, not call sequences.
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
        public bool Exists { get; set; } = true;
        public bool HasView { get; set; } = true;
        public bool InScene { get; set; } = true;
        public bool CanPlace => Exists && InScene && HasView;
        public float NativeHeight { get; set; }
        public float Surface { get; }
        public float Elevation { get; private set; }
        public int Placements { get; private set; }
        public int FailWrites { get; set; }
        public int FailPlacements { get; set; }

        /// <summary>Runs once, after a placement throws: lets a test model another writer acting in that gap.</summary>
        public System.Action AfterFailedPlacement { get; set; }

        public void WriteCarrier(float metres)
        {
            if (FailWrites > 0)
            {
                FailWrites--;
                throw new System.InvalidOperationException("carrier write failed");
            }

            NativeHeight = metres;
        }

        public void Place()
        {
            if (!CanPlace) throw new System.InvalidOperationException("no view");
            if (FailPlacements > 0)
            {
                FailPlacements--;
                System.Action gap = AfterFailedPlacement;
                AfterFailedPlacement = null;
                gap?.Invoke();
                throw new System.InvalidOperationException("placement failed");
            }

            Elevation = Surface + NativeHeight;
            Placements++;
        }

        /// <summary>Another native writer (a jump ability, a pit) changing the carrier and placing the unit.</summary>
        public void ForeignWrite(float metres)
        {
            NativeHeight = metres;
            Elevation = Surface + metres;
        }

        public bool Grounded => System.Math.Abs(NativeHeight) < 1e-6f && System.Math.Abs(Elevation - Surface) < 1e-6f;
    }

    public static class FlightControllerTests
    {
        private static FlightController NewController(List<FlightEvent> events = null)
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            if (events != null) controller.Changed += events.Add;
            return controller;
        }

        private static void Throws(System.Action action, string message)
        {
            try { action(); }
            catch (System.InvalidOperationException) { return; }
            throw new System.Exception(message + ": expected an exception");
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

            Assert.True(controller.Land(body), "land completed");

            Assert.True(body.Grounded, "carrier 0 and back on the surface");
            Assert.True(!controller.IsAirborne("ranger") && controller.OwnedCount == 0, "released");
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

        public static void ASmallPreExistingCarrierIsRestoredExactly()
        {
            var body = new FakeBody("ranger");
            body.NativeHeight = 0.0004f; // within tolerance: accepted as ground, but restored exactly
            var controller = NewController();

            Assert.Null(controller.TryTakeOff(body, 2f), "takeoff");
            Assert.True(controller.Land(body), "land");

            Assert.Equal(0.0004f, body.NativeHeight, "baseline restored bit for bit");
        }

        public static void InvalidOrDuplicateTakeOffIsRefused()
        {
            var controller = NewController();
            var gone = new FakeBody("gone") { Exists = false };
            Assert.Contains("not in the loaded scene", controller.TryTakeOff(gone, 2f), "no entity");
            var viewless = new FakeBody("viewless") { HasView = false };
            Assert.Contains("not in the loaded scene", controller.TryTakeOff(viewless, 2f), "no view");
            Assert.Equal(0, gone.Placements + viewless.Placements, "untouched");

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

            Assert.True(controller.OwnedCount == 0, "ownership relinquished");
            Assert.Near(0.75f, body.NativeHeight, "foreign value not overwritten");
            Assert.Equal(placements, body.Placements, "no write after yielding");
            Assert.Contains("ForeignWriter", events[events.Count - 1].Detail, "reason");
        }

        public static void EntityLeavingTheGameIsDroppedWithoutWriting()
        {
            var body = new FakeBody("ranger");
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;

            body.Exists = false;
            controller.Tick();

            Assert.True(controller.OwnedCount == 0, "dropped");
            Assert.Equal(placements, body.Placements, "never touches a unit that is gone");
        }

        public static void ViewLossRestoresTheCarrierAndPlacementFollowsWhenTheViewReturns()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 4f);

            body.HasView = false;
            controller.Tick();

            Assert.Near(0f, body.NativeHeight, "carrier restored on the surviving entity without a view");
            Assert.True(!controller.IsAirborne("ranger") && controller.PendingReleaseCount == 1, "release pending its placement");
            Assert.Contains("previous landing", controller.TryTakeOff(new FakeBody("ranger"), 1f), "the same unit cannot take off while its landing is pending");

            body.HasView = true;
            controller.Tick();

            Assert.True(body.Grounded, "placed on the surface once the view returned");
            Assert.Equal(0, controller.OwnedCount, "release completed");
            Assert.Contains("ViewLost", events[events.Count - 1].Detail, "reason");
            Assert.Null(controller.TryTakeOff(body, 1.5f), "takeoff succeeds afterwards");
            Assert.Near(3.5f, body.Elevation, "and flies normally");
        }

        public static void AnEntityLeavingTheSceneKeepsItsCarrierRestoredAndReturns()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 4f);

            body.InScene = false; // out of the scene, entity not destroyed
            controller.Tick();

            Assert.Near(0f, body.NativeHeight, "carrier restored on the surviving off-scene entity");
            Assert.Equal(1, controller.PendingReleaseCount, "placement pending");

            body.InScene = true; // the same entity re-enters the scene
            controller.Tick();

            Assert.True(body.Grounded, "placed on its surface once back in the scene");
            Assert.Equal(0, controller.OwnedCount, "ownership released");
            Assert.Null(controller.TryTakeOff(body, 1f), "it can take off again");
        }

        public static void AForeignCarrierWithinTheGeometryToleranceIsStillForeign()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.FailPlacements = 1;
            body.AfterFailedPlacement = () => body.ForeignWrite(5.0005f); // 0.0005 from the attempted 5 m write

            Throws(() => controller.TrySetAltitude(body, 5f), "placement failure propagates");
            controller.ReleaseAll(ReleaseReason.Fault);

            Assert.Equal(5.0005f, body.NativeHeight, "the nearby foreign value survives bit for bit");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
        }

        public static void ATakeoverBetweenLandingAttemptsIsLeftAlone()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            body.FailPlacements = 1;

            Assert.True(!controller.Land(body), "landing pending after a placement failure");
            int placements = body.Placements;
            body.ForeignWrite(2f); // another writer takes the unit before the retry

            controller.Tick();

            Assert.Equal(2f, body.NativeHeight, "foreign carrier kept");
            Assert.Equal(placements, body.Placements, "no placement over the foreign writer");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.Contains("taken by another writer", events[events.Count - 1].Detail, "recorded");
        }

        public static void AFailedLandingKeepsItsRecordAndFinishesLater()
        {
            var body = new FakeBody("ranger", surface: 1f);
            var other = new FakeBody("valerie", surface: 5f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            controller.TryTakeOff(other, 2f);
            body.FailPlacements = 1;

            Assert.True(!controller.Land(body), "landing did not complete");
            Assert.Near(0f, body.NativeHeight, "carrier already restored");
            Assert.True(controller.Find("ranger") != null && controller.PendingReleaseCount == 1, "record kept for completion");
            Assert.True(controller.IsAirborne("valerie"), "the healthy body is unaffected");

            controller.Tick();

            Assert.True(body.Grounded, "placement retried and completed");
            Assert.True(controller.Find("ranger") == null, "record removed only now");
            Assert.True(controller.IsAirborne("valerie") && System.Math.Abs(other.Elevation - 7f) < 1e-4f, "other unit still flying");
        }

        public static void ReleaseAllHandlesEachRecordIndependentlyAndReportsUnresolved()
        {
            var a = new FakeBody("a", surface: 0f);
            var b = new FakeBody("b", surface: 2f) { };
            var c = new FakeBody("c", surface: 5f);
            var controller = NewController();
            controller.TryTakeOff(a, 1f);
            controller.TryTakeOff(b, 4f);
            controller.TryTakeOff(c, 2f);
            b.FailWrites = 1;
            c.ForeignWrite(0.5f); // taken over but not yet noticed by a tick

            int unresolved = controller.ReleaseAll(ReleaseReason.Disabled);

            Assert.Equal(1, unresolved, "b could not be restored yet");
            Assert.True(a.Grounded, "a landed despite b's failure");
            Assert.Near(0.5f, c.NativeHeight, "c's foreign value left alone");
            Assert.Near(4f, b.NativeHeight, "b still at altitude, still owned");
            Assert.Equal(1, controller.OwnedCount, "only b remains");

            controller.Tick();
            Assert.True(b.Grounded && controller.OwnedCount == 0, "b completed on the next frame");
        }

        public static void FaultCleanupRestoresAPartialWrite()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.FailPlacements = 1;

            Throws(() => controller.TrySetAltitude(body, 5f), "placement failure propagates");
            Assert.Near(5f, body.NativeHeight, "carrier holds the partial write");

            Assert.Equal(0, controller.ReleaseAll(ReleaseReason.Fault), "fault release completes");
            Assert.True(body.Grounded, "partial write restored, not mistaken for a foreign writer");
        }

        public static void AForeignWriteAfterAPlacementFaultSurvivesTheFaultCleanup()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            body.FailPlacements = 1;
            body.AfterFailedPlacement = () => body.ForeignWrite(1.25f); // a pit grabs the unit in the gap

            Throws(() => controller.TrySetAltitude(body, 5f), "placement failure propagates");
            controller.ReleaseAll(ReleaseReason.Fault);

            Assert.Near(1.25f, body.NativeHeight, "foreign value survives");
            Assert.Equal(0, controller.OwnedCount, "ownership relinquished");
            Assert.Contains("another writer", events[events.Count - 1].Detail, "recorded as foreign");
        }

        public static void AnotherWriterRestoringTheSupersededValueAfterAConfirmedWriteIsForeign()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;
            body.FailPlacements = 1;
            body.AfterFailedPlacement = () => body.ForeignWrite(3f); // the confirmed 5 m write is followed by a foreign 3 m

            Throws(() => controller.TrySetAltitude(body, 5f), "placement failure propagates");
            controller.ReleaseAll(ReleaseReason.Fault);

            Assert.Equal(3f, body.NativeHeight, "the foreign 3 m survives");
            Assert.Equal(placements, body.Placements, "no placement over the foreign writer");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
        }

        public static void AForeignReturnToTheBaselineBeforeLandingIsLeftAlone()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;
            body.ForeignWrite(0f); // another writer grounds the unit first

            controller.Land(body);

            Assert.Equal(placements, body.Placements, "landing did not write or place over the foreign writer");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.Contains("another writer", events[events.Count - 1].Detail, "recorded as foreign");
        }

        public static void AFailedCarrierWriteIsReleasedFromEitherPossibleValue()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.FailWrites = 1;

            Throws(() => controller.TrySetAltitude(body, 5f), "write failure propagates");
            controller.ReleaseAll(ReleaseReason.Fault);

            Assert.True(body.Grounded, "the unknown-outcome write was restored from the old value");
        }

        public static void InterruptedWriteNoticedByTickIsReleasedAsAFault()
        {
            var body = new FakeBody("ranger");
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            body.FailPlacements = 1;
            Throws(() => controller.TrySetAltitude(body, 4f), "placement failure propagates");

            controller.Tick();

            Assert.True(body.Grounded, "restored");
            Assert.Contains("Fault", events[events.Count - 1].Detail, "reason");
        }

        public static void FailedTakeOffPlacementIsRestoredByTheFaultRelease()
        {
            var body = new FakeBody("ranger") { FailPlacements = 1 };
            var controller = NewController();

            Throws(() => controller.TryTakeOff(body, 3f), "placement failure propagates");
            Assert.True(controller.Find("ranger") != null, "still tracked for the fault release");
            controller.ReleaseAll(ReleaseReason.Fault);

            Assert.True(body.Grounded, "restored");
            Assert.Equal(0, controller.OwnedCount, "released");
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

            Assert.True(body.Grounded, "grounded");
            Assert.Equal(0, controller.OwnedCount, "no owned residue");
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
