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
        private float nativeHeight;

        /// <summary>Runs inside every carrier read, before it returns (a getter hook of another component).</summary>
        public System.Action OnRead { get; set; }

        public float NativeHeight
        {
            get
            {
                OnRead?.Invoke();
                if (FailReads > 0)
                {
                    FailReads--;
                    throw new System.InvalidOperationException("carrier read failed");
                }

                return nativeHeight;
            }

            set => nativeHeight = value;
        }

        public float Surface { get; }
        public float Elevation { get; private set; }
        public int Placements { get; private set; }

        /// <summary>Completed carrier writes by the controller.</summary>
        public int Writes { get; private set; }

        /// <summary>One of the engine's own height writers (a pit, a flight ability) is acting on the unit.</summary>
        public bool NativeWriterActive { get; set; }
        public int FailWrites { get; set; }
        public int FailPlacements { get; set; }

        /// <summary>Carrier reads that throw (one per count) before any value is returned.</summary>
        public int FailReads { get; set; }

        /// <summary>Carrier writes that take effect and then throw (one per count); checked before <see cref="FailWrites"/>.</summary>
        public int FailWritesAfterEffect { get; set; }

        /// <summary>Runs once, after a placement throws: lets a test model another writer acting in that gap.</summary>
        public System.Action AfterFailedPlacement { get; set; }

        /// <summary>The native setter hook: sees every carrier write, the controller's own and any other writer's.</summary>
        public System.Action<string, float> SetterHook { get; set; }

        /// <summary>The setter's store gate (the transpiled check immediately before the store); null stores always.</summary>
        public System.Func<string, float, bool> StoreGate { get; set; }

        /// <summary>Stores the gate withheld.</summary>
        public int StoresWithheld { get; private set; }

        /// <summary>
        /// Runs once inside the next controller write, after the hook observed it and before the value is stored (another
        /// component's setter callback ordered after Flight's prefix, which reaches the store gate only afterwards).
        /// </summary>
        public System.Action BeforeSetterStore { get; set; }

        public void WriteCarrier(float metres)
        {
            SetterHook?.Invoke(Id, metres);
            System.Action prefix = BeforeSetterStore;
            BeforeSetterStore = null;
            prefix?.Invoke();
            if (StoreGate != null && !StoreGate(Id, metres))
            {
                StoresWithheld++;
                return;
            }

            if (FailWritesAfterEffect > 0)
            {
                FailWritesAfterEffect--;
                nativeHeight = metres;
                throw new System.InvalidOperationException("carrier write failed after taking effect");
            }

            if (FailWrites > 0)
            {
                FailWrites--;
                throw new System.InvalidOperationException("carrier write failed");
            }

            nativeHeight = metres;
            Writes++;
            System.Action postfix = AfterSetterCall; // one-shot: another component acting from inside this setter call
            AfterSetterCall = null;
            postfix?.Invoke();
        }

        /// <summary>Runs once inside the next controller write, after the value is stored (a setter postfix of another component).</summary>
        public System.Action AfterSetterCall { get; set; }

        /// <summary>Runs inside every placement, before it takes effect (a placement hook of another component).</summary>
        public System.Action OnPlace { get; set; }

        public void Place()
        {
            if (!CanPlace) throw new System.InvalidOperationException("no view");
            OnPlace?.Invoke();
            if (FailPlacements > 0)
            {
                FailPlacements--;
                System.Action gap = AfterFailedPlacement;
                AfterFailedPlacement = null;
                gap?.Invoke();
                throw new System.InvalidOperationException("placement failed");
            }

            Elevation = Surface + nativeHeight;
            Placements++;
        }

        /// <summary>Another native writer (a jump ability, a pit) changing the carrier and placing the unit.</summary>
        public void ForeignWrite(float metres)
        {
            nativeHeight = metres;
            Elevation = Surface + metres;
        }

        /// <summary>Another writer's plain assignment through the setter, which the hook sees (no placement).</summary>
        public void HookedAssignment(float metres)
        {
            SetterHook?.Invoke(Id, metres);
            if (StoreGate != null && !StoreGate(Id, metres))
            {
                StoresWithheld++;
                return;
            }

            nativeHeight = metres;
        }

        public bool Grounded => System.Math.Abs(nativeHeight) < 1e-6f && System.Math.Abs(Elevation - Surface) < 1e-6f;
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

        public static void AMagicalDescentWritesBelowThePlayersMinimumDownToTheGround()
        {
            // Sprint 13 stage C (Codex R1-F3): the descent's own write goes through the last half metre; an ordinary
            // altitude change still stops at the minimum.
            var body = new FakeBody("ranger", surface: 4.25f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            Assert.True(controller.TrySetAltitude(body, 0.2f) != null, "an ordinary change below the minimum is refused");
            Assert.Null(controller.TryDescendTo(body, 0.2f), "the descent's write to 0.2 m");
            Assert.Near(0.2f, body.NativeHeight, "carrier at 0.2 m");
            Assert.Null(controller.TryDescendTo(body, 0f), "the descent's write to the ground");
            Assert.Near(0f, body.NativeHeight, "carrier at contact");
            Assert.True(controller.IsAirborne("ranger"), "still owned until the release");
            Assert.True(controller.TryDescendTo(body, -0.1f) != null, "never below the ground");
            Assert.True(FlightController.DescentContactMetres > 0f && FlightController.DescentContactMetres < 0.5f, "contact is only near the ground");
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

        private static void AssertSubMillimetreBaselineRefused(float baseline)
        {
            var body = new FakeBody("ranger", surface: 2f);
            body.NativeHeight = baseline; // another writer's height, however small
            var controller = NewController();

            Assert.Contains("another writer", controller.TryTakeOff(body, 2f), "refusal");

            Assert.Equal(baseline, body.NativeHeight, "foreign carrier untouched bit for bit");
            Assert.Equal(0, body.Placements, "nothing placed");
            Assert.Near(2f, body.Elevation, "elevation unchanged");
            Assert.True(controller.OwnedCount == 0 && controller.Find("ranger") == null, "not owned");
        }

        public static void ATakeOffOverAPositiveSubMillimetreCarrierIsRefused() => AssertSubMillimetreBaselineRefused(0.0004f);

        public static void ATakeOffOverANegativeSubMillimetreCarrierIsRefused() => AssertSubMillimetreBaselineRefused(-0.0004f);

        public static void AnExactZeroBaselineTakesOffAndLandsBackOnIt()
        {
            var body = new FakeBody("ranger", surface: 2f);
            body.NativeHeight = 0f;
            var controller = NewController();

            Assert.Null(controller.TryTakeOff(body, 2f), "takeoff over an exact zero");
            Assert.Near(4f, body.Elevation, "airborne");
            Assert.True(controller.Land(body), "land");

            Assert.Equal(0f, body.NativeHeight, "baseline restored exactly");
            Assert.True(body.Grounded && controller.OwnedCount == 0, "grounded and released");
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

        public static void AnUncertainRestoreAfterAnUncertainAltitudeWriteIsFinishedByALaterTick()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.FailWritesAfterEffect = 1; // the 5 m write lands in the carrier, then throws
            body.FailWrites = 1; // the first restore write throws before changing anything

            Throws(() => controller.TrySetAltitude(body, 5f), "write failure propagates");
            Assert.Equal(FlightController.CarrierValue(5f), body.NativeHeight, "the uncertain write took effect");

            controller.Tick(); // fault release: the restore write throws
            Assert.Equal(FlightController.CarrierValue(5f), body.NativeHeight, "carrier still holds our uncertain value");
            Assert.Equal(1, controller.PendingReleaseCount, "release pending");

            controller.Tick();

            Assert.True(body.Grounded, "carrier back to the baseline and placed on the surface");
            Assert.Equal(0, controller.OwnedCount, "no records left");
        }

        public static void AForeignWriteAfterAnUncertainRestoreIsLeftAlone()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            body.FailWritesAfterEffect = 1;
            body.FailWrites = 1;

            Throws(() => controller.TrySetAltitude(body, 5f), "write failure propagates");
            controller.Tick(); // the restore write throws before changing anything
            int placements = body.Placements;
            body.ForeignWrite(1.25f); // another writer takes the unit before the retry

            controller.Tick();

            Assert.Equal(1.25f, body.NativeHeight, "foreign carrier kept bit for bit");
            Assert.Near(3.25f, body.Elevation, "foreign placement kept");
            Assert.Equal(placements, body.Placements, "no placement over the foreign writer");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.Contains("another writer", events[events.Count - 1].Detail, "recorded as foreign");
        }

        public static void AReadFaultOnOneUnitDoesNotStopReleaseAllLandingTheOthers()
        {
            var first = new FakeBody("first", surface: 1f);
            var second = new FakeBody("second", surface: 3f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(first, 2f);
            controller.TryTakeOff(second, 4f);
            first.FailReads = 1; // its carrier read throws once

            int unresolved = controller.ReleaseAll(ReleaseReason.Disabled);

            Assert.Equal(1, unresolved, "the faulted unit counts as unresolved");
            Assert.True(second.Grounded, "the second unit landed in the same call");
            FlightRecord pending = controller.Find("first");
            Assert.True(pending != null && pending.Releasing == ReleaseReason.Disabled, "first kept with its release request");
            Assert.True(!controller.IsAirborne("first"), "first no longer counts as airborne");

            controller.Tick();

            Assert.True(first.Grounded, "a later tick finished the first unit");
            Assert.Equal(0, controller.OwnedCount, "no records left");
            Assert.Contains("Disabled", events[events.Count - 1].Detail, "released for the original reason");
        }

        public static void AReadFaultOnOneUnitDoesNotStopTickUpkeepOfTheOthers()
        {
            var first = new FakeBody("first", surface: 1f);
            var second = new FakeBody("second", surface: 3f);
            var controller = NewController();
            controller.TryTakeOff(first, 2f);
            controller.TryTakeOff(second, 4f);
            first.FailReads = 1;
            second.ForeignWrite(1f);

            controller.Tick();

            Assert.Equal(1f, second.NativeHeight, "the other unit's foreign writer was still noticed");
            Assert.True(controller.Find("second") == null, "and yielded to");
            Assert.True(controller.Find("first") != null, "the faulted unit is kept");

            controller.Tick();

            Assert.True(first.Grounded, "released as a fault on the next tick");
            Assert.Equal(0, controller.OwnedCount, "no records left");
        }

        public static void LandReportsFalseWhenAForeignWriterTookTheCarrierFirst()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;
            body.ForeignWrite(2f); // a jump ability holds the unit at 2 m

            Assert.True(!controller.Land(body), "Flight did not ground the unit");

            Assert.Equal(2f, body.NativeHeight, "foreign carrier kept");
            Assert.Near(4f, body.Elevation, "foreign placement kept");
            Assert.Equal(placements, body.Placements, "no placement over the foreign writer");
            Assert.Equal(0, controller.OwnedCount, "ownership relinquished");
            Assert.Contains("another writer", events[events.Count - 1].Detail, "recorded as foreign");

            var normal = new FakeBody("valerie", surface: 1f);
            controller.TryTakeOff(normal, 2f);
            Assert.True(controller.Land(normal), "a normal landing still reports true");
            Assert.True(normal.Grounded, "and grounds the unit");
        }

        public static void TheCarrierHoldsAMarkedValueOneUnitInTheLastPlaceFromTheRequestedAltitude()
        {
            foreach (float altitude in new[] { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f, 9f, 0.1f, 2.75f })
            {
                float carrier = FlightController.CarrierValue(altitude);
                Assert.True(carrier != altitude, "marked value differs from " + altitude);
                Assert.True(System.Math.Abs(carrier - altitude) <= altitude * 1.2e-7f, "within one unit in the last place of " + altitude);
                Assert.Equal(altitude, FlightController.CarrierValue(carrier), "the mark is its own inverse at " + altitude);
            }

            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            Assert.Null(controller.TryTakeOff(body, 3f), "takeoff");
            Assert.Equal(FlightController.CarrierValue(3f), body.NativeHeight, "the carrier holds the marked 3 m");
            Assert.Equal(3f, controller.OwnedAltitude("ranger").Value, "the owned altitude is the requested 3 m exactly");
            Assert.Null(controller.TrySetAltitude(body, 4f), "adjust");
            Assert.Equal(FlightController.CarrierValue(4f), body.NativeHeight, "the carrier holds the marked 4 m");
            Assert.Equal(4f, controller.OwnedAltitude("ranger").Value, "the owned altitude is the requested 4 m");
            controller.Tick();
            Assert.Equal(1, controller.OwnedCount, "Flight's own marked value is still recognised as its own");
            Assert.True(controller.Land(body), "landing");
            Assert.Equal(0f, body.NativeHeight, "baseline restored exactly");
        }

        public static void AnUnmarkedWriterAssigningExactlyFlightsAltitudeIsYieldedToOnTheNextTick()
        {
            // R3-F3: a distinct writer with no native-writer marker assigns exactly the requested 3 m.
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            int writes = body.Writes, placements = body.Placements;
            body.NativeHeight = 3f;

            controller.Tick();

            Assert.Equal(0, controller.OwnedCount, "ownership relinquished on the next tick");
            Assert.True(!controller.Land(body), "a later landing request has nothing to restore");
            Assert.Equal(3f, body.NativeHeight, "the foreign 3 m survives bit for bit");
            Assert.Equal(writes, body.Writes, "no carrier write");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Contains("ForeignWriter", events[events.Count - 1].Detail, "recorded as a takeover");
        }

        public static void AnUnmarkedWriterAssigningExactlyFlightsAltitudeIsYieldedToByLandAndSetAltitude()
        {
            var landing = new FakeBody("ranger", surface: 2f);
            var adjusting = new FakeBody("valerie", surface: 1f);
            var controller = NewController();
            controller.TryTakeOff(landing, 3f);
            controller.TryTakeOff(adjusting, 2f);
            int landingWrites = landing.Writes, landingPlacements = landing.Placements;
            landing.NativeHeight = 3f; // assigned before any tick: the landing request itself must see it
            adjusting.NativeHeight = 2f;

            Assert.True(!controller.Land(landing), "Flight did not restore over the foreign 3 m");
            Assert.True(controller.TrySetAltitude(adjusting, 4f) != null, "an altitude change over the foreign 2 m is refused");
            Assert.Equal(3f, landing.NativeHeight, "landing: the foreign 3 m survives");
            Assert.Equal(landingWrites, landing.Writes, "landing: no write");
            Assert.Equal(landingPlacements, landing.Placements, "landing: no placement");
            Assert.Equal(2f, adjusting.NativeHeight, "adjusting: the foreign 2 m survives");
            Assert.Equal(0, controller.OwnedCount, "both relinquished");
        }

        public static void WithoutTheSetterHookACopyBackOfFlightsMarkedValueCannotBeToldApart()
        {
            // By the value alone (no setter hook report), a writer that writes back the carrier's own bit pattern (a
            // read-and-write-back, which leaves the carrier unchanged) cannot be told from Flight's value; this is why
            // takeoff needs the hook (FlightApi refuses flight while it is not ready).
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.NativeHeight = body.NativeHeight;
            controller.Tick();
            Assert.Equal(1, controller.OwnedCount, "still owned");
            Assert.True(controller.Land(body), "landing restores the baseline");
            Assert.Equal(0f, body.NativeHeight, "baseline restored");
        }

        private static FakeBody Hooked(FlightController controller, string id, float surface)
        {
            var body = new FakeBody(id, surface);
            body.SetterHook = controller.ObserveCarrierWrite;
            body.StoreGate = controller.AllowCarrierStore;
            return body;
        }

        public static void ACopyBackOfFlightsExactMarkedValueSeenByTheSetterHookIsYieldedTo()
        {
            // R3-F3, the exact-bits case: another writer reads the carrier and writes the same bits back.
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            Assert.Equal(0, controller.ForeignWritesObserved, "Flight's own takeoff write is not reported as foreign");
            int writes = body.Writes, placements = body.Placements;
            float marked = body.NativeHeight;

            body.HookedAssignment(body.NativeHeight);
            controller.Tick();

            Assert.Equal(1, controller.ForeignWritesObserved, "the copy-back was observed");
            Assert.Equal(0, controller.OwnedCount, "ownership relinquished on the next tick");
            Assert.True(!controller.Land(body), "a later landing has nothing to restore");
            Assert.Equal(marked, body.NativeHeight, "the copied-back bits survive");
            Assert.Equal(writes, body.Writes, "no carrier write");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Contains("a write by another writer was observed", events[events.Count - 1].Detail, "recorded as an observed takeover");
        }

        public static void AnIndependentWriteOfTheExactMarkedBitsIsYieldedToByLandAndSetAltitude()
        {
            var controller = NewController();
            var landing = Hooked(controller, "ranger", 2f);
            var adjusting = Hooked(controller, "valerie", 1f);
            controller.TryTakeOff(landing, 3f);
            controller.TryTakeOff(adjusting, 2f);
            int landingWrites = landing.Writes, landingPlacements = landing.Placements, adjustingWrites = adjusting.Writes;

            // Before any tick: the landing request and the altitude change must see the observed writes themselves.
            landing.HookedAssignment(FlightController.CarrierValue(3f));
            adjusting.HookedAssignment(FlightController.CarrierValue(2f));

            Assert.True(!controller.Land(landing), "Flight did not restore over the foreign marked bits");
            Assert.True(controller.TrySetAltitude(adjusting, 4f) != null, "an altitude change over them is refused");
            Assert.Equal(FlightController.CarrierValue(3f), landing.NativeHeight, "landing: the foreign value survives");
            Assert.Equal(landingWrites, landing.Writes, "landing: no write");
            Assert.Equal(landingPlacements, landing.Placements, "landing: no placement");
            Assert.Equal(adjustingWrites, adjusting.Writes, "adjusting: no write");
            Assert.Equal(0, controller.OwnedCount, "both relinquished");
        }

        public static void FlightsOwnWritesAndWritesOnUnitsItDoesNotOwnAreNotForeign()
        {
            var controller = NewController();
            var flyer = Hooked(controller, "ranger", 2f);
            var other = Hooked(controller, "valerie", 1f);
            controller.TryTakeOff(flyer, 3f);
            controller.TrySetAltitude(flyer, 5f);
            other.HookedAssignment(1.5f); // another writer on a unit Flight does not own
            controller.Tick();
            Assert.Equal(0, controller.ForeignWritesObserved, "no foreign write on an owned unit");
            Assert.Equal(1, controller.OwnedCount, "still owned");
            Assert.True(controller.Land(flyer), "the ordinary landing restores the ground");
            Assert.True(flyer.Grounded, "grounded by Flight's placement");
            Assert.Equal(0, controller.ForeignWritesObserved, "the restore write is Flight's own");
        }

        public static void AnObservedWriteOfTheBaselineDuringAPendingPlacementIsYieldedTo()
        {
            // The restore wrote the baseline, the placement waits for a view, and another writer assigns 0 (exactly the
            // restored value): the pending placement must not be completed over it.
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            body.HasView = false;
            Assert.True(!controller.Land(body), "the landing is pending without a view");
            int placements = body.Placements;
            body.HookedAssignment(0f);
            body.HasView = true;
            controller.Tick();
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.Equal(placements, body.Placements, "no placement over the observed write");
            Assert.Contains("before placement", events[events.Count - 1].Detail, "recorded as taken before placement");
        }

        public static void ANestedCopyBackDuringFlightsTakeoffWriteIsYieldedToWithoutPlacingOrSuccess()
        {
            // Another component copies the same bits back from inside Flight's own setter call, before it returns: two
            // calls with identical bits on one unit, and only the first is Flight's.
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            var body = Hooked(controller, "ranger", 2f);
            body.AfterSetterCall = () => body.HookedAssignment(body.NativeHeight);

            string refusal = controller.TryTakeOff(body, 3f);

            Assert.True(refusal != null && refusal.Contains("another writer"), "the takeoff is not reported as successful: " + refusal);
            Assert.Equal(1, controller.ForeignWritesObserved, "exactly the nested call is foreign");
            Assert.Equal(0, body.Placements, "nothing placed over the copied-back value");
            Assert.Equal(0, controller.OwnedCount, "relinquished at once");
            Assert.True(!controller.Land(body), "a later landing has nothing to restore");
            Assert.Equal(FlightController.CarrierValue(3f), body.NativeHeight, "the copied-back bits survive");
            Assert.Contains("during Flight's takeoff", events[events.Count - 1].Detail, "recorded as a takeover during the write");
        }

        public static void ANestedCopyBackDuringAnAltitudeChangeIsYieldedToWithoutPlacingOrSuccess()
        {
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements, writes = body.Writes;
            body.AfterSetterCall = () => body.HookedAssignment(body.NativeHeight);

            string refusal = controller.TrySetAltitude(body, 5f);

            Assert.True(refusal != null, "the altitude change is not reported as successful");
            Assert.Equal(placements, body.Placements, "nothing placed after the nested copy-back");
            Assert.Equal(writes + 1, body.Writes, "only Flight's single write (no restore over the foreign value)");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.True(!controller.Land(body), "no later landing over it");
            Assert.Equal(FlightController.CarrierValue(5f), body.NativeHeight, "the copied-back bits survive");
            Assert.True(controller.OwnedAltitude("ranger") == null, "not reported as owned");
        }

        public static void ANestedCopyBackDuringFlightsLandingWriteLeavesThePlacementToTheOtherWriter()
        {
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;
            body.AfterSetterCall = () => body.HookedAssignment(body.NativeHeight);
            Assert.True(!controller.Land(body), "the landing is not reported as restored");
            Assert.Equal(placements, body.Placements, "no placement after the restore write was copied back");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
        }

        public static void ANestedCopyBackBeforeTheStoreOfAClimbKeepsTheForeignBits()
        {
            // Pro's reproducer: at Flight's marked 3 m, request 5 m; a second setter callback, running before the outer
            // setter stores 5, reads the still-current marked 3 and writes exactly that back once.
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            var body = Hooked(controller, "ranger", 2f);
            Assert.Null(controller.TryTakeOff(body, 3f), "the ordinary takeoff");
            int marked3 = FlightController.FloatBits(FlightController.CarrierValue(3f));
            int placements = body.Placements, writes = body.Writes;
            body.BeforeSetterStore = () => body.HookedAssignment(body.NativeHeight);

            string refusal = controller.TrySetAltitude(body, 5f);

            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "the final carrier holds the foreign copy-back bits, not Flight's 5 m");
            Assert.True(refusal != null && refusal.Contains("another writer"), "the climb is not reported as successful: " + refusal);
            Assert.Equal(1, body.StoresWithheld, "Flight's own store was withheld");
            Assert.Equal(writes, body.Writes, "Flight stored nothing");
            Assert.Equal(placements, body.Placements, "no placement after the takeover");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            Assert.True(!controller.Land(body), "no later landing");
            controller.Tick();
            controller.ReleaseAll(ReleaseReason.Unloaded);
            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "no later Flight restoration over the foreign bits");
            Assert.Equal(placements, body.Placements, "still no placement");
            Assert.Contains("during Flight's altitude change", events[events.Count - 1].Detail, "recorded as a takeover during the write");
        }

        public static void AReleaseQueuedFromInsideAnOperationAnnouncesItsStartAtOnceAndOnlyOnceWhileItStaysPending()
        {
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            var starts = new List<FlightEvent>();
            controller.ReleaseStarting += starts.Add;
            var climber = new FakeBody("valerie");
            var other = new FakeBody("octavia");
            Assert.Null(controller.TryTakeOff(climber, 3f), "the climber takes off");
            Assert.Null(controller.TryTakeOff(other, 3f), "the other flyer takes off");
            // The other flyer cannot be placed (out of the scene): its release can restore the carrier and must then wait.
            other.InScene = false;
            // The outer operation is the climber's altitude change. Inside its carrier write, another component asks for
            // every flight to be released (a disable): that request is queued, not run.
            int startsWhenTheRequestReturned = -1, pendingWhenTheRequestReturned = -1;
            int outcomeEventsForTheOtherThen = -1;
            climber.AfterSetterCall = () =>
            {
                controller.ReleaseAll(ReleaseReason.Disabled);
                startsWhenTheRequestReturned = starts.Count;
                pendingWhenTheRequestReturned = controller.PendingReleaseCount;
                outcomeEventsForTheOtherThen = events.FindAll(e => e.UnitId == "octavia" && (e.Kind == "released" || e.Kind == "release-pending")).Count;
            };
            controller.TrySetAltitude(climber, 5f);

            // The start of both releases was announced inside the re-entrant request itself, before the outer operation
            // returned, although nothing had been restored yet and no outcome event had been raised.
            Assert.Equal(2, startsWhenTheRequestReturned, "both flights' release starts were announced before the request returned");
            Assert.Equal(2, pendingWhenTheRequestReturned, "both were marked releasing by the queued request");
            Assert.Equal(0, outcomeEventsForTheOtherThen, "no outcome event had been raised for the flyer that cannot be placed");
            FlightEvent start = starts.Find(e => e.UnitId == "octavia");
            Assert.True(start != null && start.Kind == "release-starting" && start.Detail == "Disabled", "the start event names the flight and the reason");

            // The flyer that cannot be placed stays legitimately pending through later retries, with no second start event.
            controller.Tick();
            controller.Tick();
            controller.ReleaseAll(ReleaseReason.Unloaded);
            Assert.Equal(1, controller.PendingReleaseCount, "the release of the flyer out of the scene is still pending");
            Assert.True(!events.Exists(e => e.UnitId == "octavia" && e.Kind == "released"), "it has not been released");
            Assert.Equal(1, starts.FindAll(e => e.UnitId == "octavia").Count, "one start event across the retries");
            Assert.Equal(1, starts.FindAll(e => e.UnitId == "valerie").Count, "and one for the flight that was released");

            // Back in the scene, the release completes; still one start event.
            other.InScene = true;
            controller.Tick();
            Assert.Equal(0, controller.PendingReleaseCount, "the release completes once the unit can be placed");
            Assert.True(events.Exists(e => e.UnitId == "octavia" && e.Kind == "released"), "released");
            Assert.Equal(2, starts.Count, "two flights, two start events in all");
        }

        public static void AnOrdinaryReleaseAnnouncesItsStartBeforeItsOutcome()
        {
            var order = new List<string>();
            var controller = NewController();
            controller.ReleaseStarting += e => order.Add(e.Kind + ":" + e.Detail);
            controller.Changed += e => { if (e.Kind == "released") order.Add(e.Kind); };
            var body = new FakeBody("valerie");
            controller.TryTakeOff(body, 3f);
            Assert.True(controller.Land(body), "the landing completes");
            Assert.Equal(2, order.Count, "one start and one outcome");
            Assert.Equal("release-starting:Landed", order[0], "the start is announced first, with the reason");
            Assert.Equal("released", order[1], "then the outcome");
        }

        public static void ANestedCopyBackBeforeTheStoreOfALandingKeepsTheForeignBits()
        {
            // The landing analogue: the outer value is the zero baseline, the copy-back is the marked 3 m.
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            Assert.Null(controller.TryTakeOff(body, 3f), "the ordinary takeoff");
            int marked3 = FlightController.FloatBits(FlightController.CarrierValue(3f));
            int placements = body.Placements, writes = body.Writes;
            body.BeforeSetterStore = () => body.HookedAssignment(body.NativeHeight);

            Assert.True(!controller.Land(body), "the landing is not reported as restored");

            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "the final carrier holds the foreign bits, not Flight's zero");
            Assert.Equal(1, body.StoresWithheld, "Flight's restore store was withheld");
            Assert.Equal(writes, body.Writes, "Flight stored nothing");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
            controller.Tick();
            Assert.True(!controller.Land(body), "nothing left to land");
            controller.ReleaseAll(ReleaseReason.Unloaded);
            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "no later restoration over the foreign bits");
            Assert.Equal(placements, body.Placements, "still no placement");
        }

        public static void ANestedWriteOfFlightsOwnBitsBeforeTheStoreLetsThatStoreProceed()
        {
            // The other writer stored exactly Flight's bits: Flight's store changes nothing, so it is not withheld, and the
            // write is still another writer's (no placement, no success).
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            int placements = body.Placements;
            body.BeforeSetterStore = () => body.HookedAssignment(FlightController.CarrierValue(5f));
            Assert.True(controller.TrySetAltitude(body, 5f) != null, "not reported as successful");
            Assert.Equal(0, body.StoresWithheld, "nothing withheld");
            Assert.Equal(FlightController.FloatBits(FlightController.CarrierValue(5f)), FlightController.FloatBits(body.NativeHeight), "the carrier holds those bits");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Equal(0, controller.OwnedCount, "relinquished");
        }

        public static void TheStoreGateNeverWithholdsAnotherWritersStoreOrAnOrdinaryWrite()
        {
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            Assert.Null(controller.TryTakeOff(body, 3f), "an ordinary takeoff stores");
            Assert.Null(controller.TrySetAltitude(body, 4f), "an ordinary change stores");
            Assert.True(controller.Land(body) && body.Grounded, "an ordinary landing stores");
            Assert.True(controller.AllowCarrierStore("ranger", 7f), "another writer's store outside Flight's write proceeds");
            Assert.Equal(0, body.StoresWithheld, "nothing withheld");
            Assert.Equal(0, controller.CarrierStoresWithheld, "nothing withheld by the controller");
        }

        public static void AWriteToASecondOwnedUnitDuringFlightsWriteIsForeignForThatUnit()
        {
            var controller = NewController();
            var flyer = Hooked(controller, "ranger", 2f);
            var other = Hooked(controller, "valerie", 1f);
            controller.TryTakeOff(flyer, 3f);
            controller.TryTakeOff(other, 2f);
            int otherWrites = other.Writes, otherPlacements = other.Placements;
            // During Flight's write to the flyer, another component writes exactly the second unit's marked bits.
            flyer.AfterSetterCall = () => other.HookedAssignment(FlightController.CarrierValue(2f));

            Assert.Null(controller.TrySetAltitude(flyer, 4f), "the flyer's own change is Flight's and succeeds");
            Assert.Equal(1, controller.ForeignWritesObserved, "the write to the second unit is foreign");
            Assert.True(controller.OwnedAltitude("valerie") == null, "the second unit is no longer reported as owned");
            Assert.True(controller.TrySetAltitude(other, 3f) != null, "no altitude change over it");
            Assert.True(!controller.Land(other), "no landing over it");
            Assert.Equal(FlightController.CarrierValue(2f), other.NativeHeight, "its foreign bits survive");
            Assert.Equal(otherWrites, other.Writes, "no write to it");
            Assert.Equal(otherPlacements, other.Placements, "no placement of it");
            Assert.Equal(4f, controller.OwnedAltitude("ranger") ?? -1f, "the flyer is still Flight's");
            Assert.True(controller.Land(flyer) && flyer.Grounded, "the flyer's ordinary landing completes");
        }

        public static void AnObservedTakeoverIsNotReportedAsOwnedBeforeTheNextTick()
        {
            var controller = NewController();
            var body = Hooked(controller, "ranger", 2f);
            controller.TryTakeOff(body, 3f);
            Assert.Equal(3f, controller.OwnedAltitude("ranger") ?? -1f, "the untouched marked value is owned");
            body.HookedAssignment(body.NativeHeight); // an exact-bit copy-back, no tick
            Assert.True(!controller.IsAirborne("ranger") && controller.OwnedAltitude("ranger") == null, "not owned from the observation on");
            Assert.Equal(1, controller.OwnedCount, "the record stays until the next tick relinquishes it");
            Assert.Contains("another writer", controller.TryTakeOff(body, 3f), "a takeoff over it is refused as another writer's");
            controller.Tick();
            Assert.Equal(0, controller.OwnedCount, "relinquished on the tick");
        }

        public static void ANativeWriterAtFlightsOwnValueIsYieldedToWithoutWriting()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var events = new List<FlightEvent>();
            var controller = NewController(events);
            controller.TryTakeOff(body, 3f);
            int writes = body.Writes, placements = body.Placements;
            body.NativeWriterActive = true; // a flight ability starts acting and happens to hold exactly 3 m

            controller.Tick();

            Assert.Equal(0, controller.OwnedCount, "ownership relinquished although the carrier still equals Flight's value");
            Assert.Equal(FlightController.CarrierValue(3f), body.NativeHeight, "carrier left to the native writer");
            Assert.Near(5f, body.Elevation, "placement left to the native writer");
            Assert.Equal(writes, body.Writes, "no carrier write");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Contains("ForeignWriter", events[events.Count - 1].Detail, "recorded as a takeover");
        }

        public static void ANativeWriterAtFlightsOwnValueIsYieldedToByLandAndSetAltitude()
        {
            var landing = new FakeBody("ranger", surface: 2f);
            var adjusting = new FakeBody("valerie", surface: 1f);
            var controller = NewController();
            controller.TryTakeOff(landing, 3f);
            controller.TryTakeOff(adjusting, 2f);
            int landingWrites = landing.Writes, landingPlacements = landing.Placements;
            int adjustingWrites = adjusting.Writes, adjustingPlacements = adjusting.Placements;
            landing.NativeWriterActive = true; // a pit captures the unit at exactly Flight's value
            adjusting.NativeWriterActive = true;

            Assert.True(!controller.Land(landing), "Flight did not ground a unit a native writer holds");
            Assert.True(controller.TrySetAltitude(adjusting, 4f) != null, "an altitude change under a native writer is refused");

            Assert.Equal(FlightController.CarrierValue(3f), landing.NativeHeight, "landing: carrier left unchanged");
            Assert.Equal(landingWrites, landing.Writes, "landing: no write");
            Assert.Equal(landingPlacements, landing.Placements, "landing: no placement");
            Assert.Equal(FlightController.CarrierValue(2f), adjusting.NativeHeight, "adjusting: carrier left unchanged");
            Assert.Equal(adjustingWrites, adjusting.Writes, "adjusting: no write");
            Assert.Equal(adjustingPlacements, adjusting.Placements, "adjusting: no placement");
            Assert.Equal(0, controller.OwnedCount, "both relinquished");
        }

        public static void ANativeWriterDuringAPendingPlacementIsYieldedTo()
        {
            var body = new FakeBody("ranger", surface: 2f);
            var controller = NewController();
            controller.TryTakeOff(body, 3f);
            body.HasView = false;
            controller.Tick(); // carrier restored, placement waits for the view
            Assert.Equal(0f, body.NativeHeight, "carrier restored while the view is missing");
            int placements = body.Placements;
            body.NativeWriterActive = true; // a pit captures the unit (carrier still 0, Flight's value)
            body.HasView = true;

            controller.Tick();

            Assert.Equal(placements, body.Placements, "no placement over the native writer");
            Assert.Equal(0, controller.OwnedCount, "ownership relinquished");
        }

        public static void TakeOffIsRefusedWhileANativeWriterIsActive()
        {
            var body = new FakeBody("ranger", surface: 2f) { NativeWriterActive = true }; // carrier 0, yet a pit holds it
            var controller = NewController();

            Assert.True(controller.TryTakeOff(body, 3f) != null, "takeoff accepted under a native writer");
            Assert.Equal(0f, body.NativeHeight, "nothing written");
            Assert.Equal(0, body.Writes, "no write");
            Assert.Equal(0, body.Placements, "no placement");
            Assert.Equal(0, controller.OwnedCount, "nothing owned");

            body.NativeWriterActive = false; // the writer finished: normal flight is unaffected
            Assert.Null(controller.TryTakeOff(body, 3f), "takeoff once the writer finished");
            Assert.Null(controller.TrySetAltitude(body, 4f), "altitude change");
            controller.Tick();
            Assert.True(controller.IsAirborne("ranger"), "still owned after upkeep");
            Assert.True(controller.Land(body), "landing");
            Assert.True(body.Grounded, "grounded");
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
