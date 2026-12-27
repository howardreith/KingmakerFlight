using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class FlightControlsTests
    {
        private static readonly ControlContext Party = new ControlContext { PartyControllable = true, InCombat = false };

        private static FlightControls NewControls() => new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 3f, 1f);

        public static void AscendFromTheGroundTakesOffToTheDefaultAltitude()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            ControlResult result = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(result.Accepted, "takeoff refused: " + result);
            Assert.Equal("takeoff", result.Action, "action");
            Assert.Near(3f, body.NativeHeight, "carrier");
            Assert.Near(body.Surface + 3f, body.Elevation, "elevation");
            Assert.Equal((float?)3f, controls.Controller.OwnedAltitude("valerie"), "owned altitude");
        }

        // The product's configuration (charter 1.2): the takeoff height is the limits' minimum itself, never a cruise height.
        private static FlightControls MinimumTakeoffControls()
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            return new FlightControls(controller, controller.Limits.Minimum, 1f);
        }

        public static void ATakeoffAtTheMinimumHeightReachesHalfAMetreAndTheNextAscendClimbsOneStep()
        {
            FlightControls controls = MinimumTakeoffControls();
            var body = new FakeBody("valerie");
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(takeoff.Accepted && takeoff.Action == "takeoff" && takeoff.AltitudeBefore == null, "takeoff: " + takeoff);
            Assert.Near(0.5f, body.NativeHeight, "carrier at the minimum airborne height");
            Assert.Near(body.Surface + 0.5f, body.Elevation, "elevation at the minimum airborne height");
            Assert.Equal((float?)0.5f, controls.Controller.OwnedAltitude("valerie"), "owned altitude");
            Assert.Equal(0f, takeoff.SpentSeconds, "free out of combat");

            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(climb.Accepted && climb.Action == "altitude" && climb.AltitudeBefore == 0.5f, "climb: " + climb);
            Assert.Near(1.5f, body.NativeHeight, "one step above the takeoff height");
            Assert.Equal((float?)1.5f, controls.Controller.OwnedAltitude("valerie"), "owned altitude after the climb");

            ControlResult down = controls.Execute(body, FlightCommand.Descend, Party);
            Assert.True(down.Accepted, "descent: " + down);
            Assert.Near(0.5f, body.NativeHeight, "back at the takeoff height");
            int writes = body.Writes, placements = body.Placements;
            ControlResult floor = controls.Execute(body, FlightCommand.Descend, Party);
            Assert.Contains("land instead", floor.Refusal, "the takeoff height is the minimum: nothing lower but the ground");
            Assert.True(body.Writes == writes && body.Placements == placements, "a refused descent wrote nothing");
            Assert.True(controls.Controller.IsAirborne("valerie"), "still airborne at the minimum");
            Assert.True(controls.Execute(body, FlightCommand.Land, Party).Accepted && body.Grounded, "landed from the minimum");
        }

        public static void AscendAndDescendStepTheOwnedAltitudeAndPlaceTheUnit()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            ControlResult up = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(up.Accepted && up.Action == "altitude", "climb: " + up);
            Assert.Near(4f, body.NativeHeight, "carrier after climb");
            Assert.Near(body.Surface + 4f, body.Elevation, "elevation after climb");
            controls.Execute(body, FlightCommand.Descend, Party);
            ControlResult down = controls.Execute(body, FlightCommand.Descend, Party);
            Assert.True(down.Accepted, "descent: " + down);
            Assert.Near(2f, body.NativeHeight, "carrier after two descents");
            Assert.Near(body.Surface + 2f, body.Elevation, "elevation after two descents");
        }

        public static void TheLimitsClampTheLastStepAndThenRefuseWithoutWriting()
        {
            var controls = new FlightControls(new FlightController(new AltitudeLimits(0.5f, 4.5f)), 3f, 1f);
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            controls.Execute(body, FlightCommand.Ascend, Party);
            ControlResult clamped = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(clamped.Accepted, "clamped climb: " + clamped);
            Assert.Near(4.5f, body.NativeHeight, "clamped to the maximum");
            int placements = body.Placements;
            ControlResult refused = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.Contains("maximum", refused.Refusal, "refusal at the maximum");
            Assert.Equal(placements, body.Placements, "nothing placed at the maximum");
            Assert.Near(4.5f, body.NativeHeight, "carrier unchanged at the maximum");

            for (int i = 0; i < 6; i++) controls.Execute(body, FlightCommand.Descend, Party);
            Assert.Near(0.5f, body.NativeHeight, "descent stops at the minimum, airborne");
            ControlResult floor = controls.Execute(body, FlightCommand.Descend, Party);
            Assert.Contains("land instead", floor.Refusal, "refusal at the minimum");
            Assert.True(controls.Controller.IsAirborne("valerie"), "still airborne at the minimum");
        }

        public static void LandRestoresTheGroundAndOrdinaryState()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            ControlResult land = controls.Execute(body, FlightCommand.Land, Party);
            Assert.True(land.Accepted && land.Altitude == null, "land: " + land);
            Assert.True(body.Grounded, "unit not grounded");
            Assert.Equal(0, controls.Controller.OwnedCount, "ownership kept after landing");
            ControlResult again = controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.True(again.Accepted && again.Action == "takeoff", "takeoff after landing: " + again);
        }

        public static void DescendOrLandOnAGroundedUnitIsRefusedWithoutWriting()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            Assert.Contains("not flying", controls.Execute(body, FlightCommand.Descend, Party).Refusal, "descend grounded");
            Assert.Contains("not flying", controls.Execute(body, FlightCommand.Land, Party).Refusal, "land grounded");
            Assert.Equal(0, body.Placements, "a grounded unit was placed");
            Assert.True(body.Grounded, "grounded unit changed");
        }

        // Sprint 16 (owner item 7): real-time combat allows takeoff, climbs and landing on game time, with no turn budget.
        public static void RealTimeCombatAllowsTakeoffClimbAndLandingWithoutABudget()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var combat = new ControlContext { PartyControllable = true, InCombat = true };
            Assert.True(controls.Execute(body, FlightCommand.Ascend, combat).Accepted, "takeoff in real-time combat");
            Assert.True(controls.Execute(body, FlightCommand.Ascend, combat).Accepted, "climb in real-time combat");
            Assert.Near(4f, body.NativeHeight, "climbed one step");
            Assert.True(controls.Execute(body, FlightCommand.Land, combat).Accepted, "landing in combat");
            Assert.True(body.Grounded, "grounded after landing in combat");
        }

        // Sprint 16 (owner item 7): real-time combat with pause is supported; nobody is grounded when it starts.
        public static void RealTimeCombatStartingKeepsEveryFlyerAirborne()
        {
            FlightControls controls = NewControls();
            var valerie = new FakeBody("valerie");
            var amiri = new FakeBody("amiri", 2f);
            controls.Execute(valerie, FlightCommand.Ascend, Party);
            controls.Execute(amiri, FlightCommand.Ascend, Party);
            Assert.Equal(0, controls.OnCombatStarted(false), "nothing to land");
            Assert.True(!valerie.Grounded && !amiri.Grounded, "both flyers stay airborne into real-time combat");
            Assert.Equal(2, controls.Controller.OwnedCount, "ownership kept");
        }

        public static void TurnBasedCombatStartingKeepsFlyersAirborne()
        {
            FlightControls controls = NewControls();
            var valerie = new FakeBody("valerie");
            controls.Execute(valerie, FlightCommand.Ascend, Party);
            Assert.Equal(0, controls.OnCombatStarted(true), "nothing to land");
            Assert.Equal(3f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "still flying at 3 m in turn-based combat");
        }

        public static void SwitchingCombatModesBothWaysKeepsFlyersAirborne()
        {
            FlightControls controls = NewControls();
            var valerie = new FakeBody("valerie");
            controls.Execute(valerie, FlightCommand.Ascend, Party);
            Assert.Equal(0, controls.OnCombatModeChanged(true, true), "switching to turn-based changes nothing");
            Assert.Equal(0, controls.OnCombatModeChanged(false, true), "switching to real time in combat lands nobody");
            Assert.Equal(0, controls.OnCombatModeChanged(true, true), "and back again");
            Assert.True(controls.Controller.IsAirborne("valerie"), "still flying");
            Assert.Equal(3f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "at the same height");
        }

        public static void NonPartyUnitsCannotBeFlown()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("bandit");
            ControlResult result = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = false });
            Assert.Contains("party", result.Refusal, "non-party takeoff");
            Assert.True(body.Grounded, "non-party unit raised");
        }

        public static void AForeignHeightRefusesTakeoffAndAForeignTakeoverEndsControl()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            body.ForeignWrite(1.25f);
            Assert.Contains("another writer", controls.Execute(body, FlightCommand.Ascend, Party).Refusal, "takeoff over a foreign height");
            Assert.Near(1.25f, body.NativeHeight, "foreign height overwritten");

            var other = new FakeBody("linzi");
            controls.Execute(other, FlightCommand.Ascend, Party);
            other.ForeignWrite(6f);
            ControlResult climb = controls.Execute(other, FlightCommand.Ascend, Party);
            Assert.True(!climb.Accepted, "climb over a foreign writer accepted: " + climb);
            Assert.Near(6f, other.NativeHeight, "foreign carrier overwritten by a climb");
            Assert.Contains("not flying", controls.Execute(other, FlightCommand.Land, Party).Refusal, "landing a unit Flight no longer owns");
            Assert.Near(6f, other.NativeHeight, "foreign carrier overwritten by a landing");
        }

        public static void LandingAfterAForeignTakeoverIsReportedAsEndedNotLanded()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            body.ForeignWrite(5f);
            ControlResult land = controls.Execute(body, FlightCommand.Land, Party);
            Assert.True(!land.Accepted, "a landing Flight did not perform was reported as landed: " + land);
            Assert.Contains("flight control has ended", land.Refusal, "refusal");
            Assert.Near(5f, body.NativeHeight, "the foreign height was overwritten");
            Assert.Equal(0, controls.Controller.OwnedCount, "ownership kept after a foreign takeover");
        }

        public static void EndRightAfterAHookObservedCopyBackReportsEndedControlWithoutWriting()
        {
            // Without a tick: the setter hook observed an exact-bit copy-back, so the record remains but is no longer owned.
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            body.SetterHook = controls.Controller.ObserveCarrierWrite;
            body.StoreGate = controls.Controller.AllowCarrierStore;
            Assert.True(controls.Execute(body, FlightCommand.Ascend, Party).Accepted, "takeoff");
            int bits = FlightController.FloatBits(body.NativeHeight), writes = body.Writes, placements = body.Placements;
            body.HookedAssignment(body.NativeHeight);

            ControlResult end = controls.Execute(body, FlightCommand.Land, Party);

            Assert.True(!end.Accepted, "not reported as landed: " + end);
            Assert.Equal("another effect holds the unit's height; flight control has ended", end.Refusal, "ended control, not a pending landing");
            Assert.Equal(bits, FlightController.FloatBits(body.NativeHeight), "the carrier is unchanged");
            Assert.Equal(writes, body.Writes, "no Flight write");
            Assert.Equal(placements, body.Placements, "no Flight placement");
            controls.Controller.Tick();
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished on the next tick");
            Assert.Equal(bits, FlightController.FloatBits(body.NativeHeight), "still unchanged after the tick");
        }

        public static void EndDuringAGenuinelyPendingLandingSaysTheLandingIsStillFinishing()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            body.SetterHook = controls.Controller.ObserveCarrierWrite;
            body.StoreGate = controls.Controller.AllowCarrierStore;
            Assert.True(controls.Execute(body, FlightCommand.Ascend, Party).Accepted, "takeoff");
            body.HasView = false; // the restore is written, its placement waits for the unit's view
            ControlResult first = controls.Execute(body, FlightCommand.Land, Party);
            Assert.True(first.Accepted, "the landing was started: " + first);
            int writes = body.Writes, placements = body.Placements;

            ControlResult again = controls.Execute(body, FlightCommand.Land, Party);

            Assert.Equal("the unit's landing is still finishing", again.Refusal, "a real pending landing");
            Assert.Equal(writes, body.Writes, "no second write");
            Assert.Equal(placements, body.Placements, "no placement yet");
            body.HasView = true;
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the pending landing finishes on the tick");
        }

        public static void ConstructionRejectsATakeoffAltitudeOutsideTheLimitsOrANonPositiveStep()
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            bool threw = false;
            try { new FlightControls(controller, 12f, 1f); } catch (System.ArgumentOutOfRangeException) { threw = true; }
            Assert.True(threw, "takeoff altitude outside the limits accepted");
            threw = false;
            try { new FlightControls(controller, 3f, 0f); } catch (System.ArgumentOutOfRangeException) { threw = true; }
            Assert.True(threw, "zero step accepted");
        }
    }
}
