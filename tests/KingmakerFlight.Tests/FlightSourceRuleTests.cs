using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 03 source rule: the player's takeoff needs an active flight source, and losing it releases the unit for free
    /// without stranding it or writing over another writer's height.
    /// </summary>
    public static class FlightSourceRuleTests
    {
        private const string Wings = "BuffWingsDraconicRed";

        private static FlightControls NewControls(List<FlightEvent> events = null)
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            if (events != null) controller.Changed += events.Add;
            return new FlightControls(controller, 3f, 1f);
        }

        private static ControlContext Player(string source) => new ControlContext { PartyControllable = true, Source = source, SourceRequired = true };

        private static ControlContext TurnBased(FakeBudget budget, string source) =>
            new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget, Source = source, SourceRequired = true };

        private static FakeBody Hooked(FlightControls controls)
        {
            var body = new FakeBody("valerie");
            body.SetterHook = controls.Controller.ObserveCarrierWrite;
            body.StoreGate = controls.Controller.AllowCarrierStore;
            return body;
        }

        public static void ThePlayersTakeoffNeedsAnActiveFlightSource()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            ControlResult refused = controls.Execute(body, FlightCommand.Ascend, Player(null));
            Assert.True(!refused.Accepted && refused.Refusal == FlightControls.NoSource, "no wings, no takeoff: " + refused);
            Assert.True(body.Grounded && body.Writes == 0, "nothing written");
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            Assert.True(takeoff.Accepted && controls.Controller.IsAirborne("valerie"), "with active wings: " + takeoff);
            Assert.Equal(Wings, controls.SourcedFlights["valerie"], "the flight is recorded against its source");
        }

        public static void TheDeveloperOverrideTakesOffWithoutASourceAndIsNeverReleasedForOne()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true, SourceRequired = false });
            Assert.True(takeoff.Accepted, "developer override: " + takeoff);
            Assert.True(!controls.SourcedFlights.ContainsKey("valerie"), "an unsourced flight is not a sourced one");
            Assert.Equal(0, controls.OnSourceCheck(id => null), "nothing to release");
            Assert.True(controls.Controller.IsAirborne("valerie"), "the developer flight stays up");
            Assert.True(controls.Execute(body, FlightCommand.Ascend, Player(null)).Accepted, "altitude changes need no source");
        }

        public static void LosingTheSourceReleasesTheUnitForFreeOntoTheGround()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            Assert.True(controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings)).Accepted, "paid takeoff with wings");
            Assert.Equal(0, controls.OnSourceCheck(id => Wings), "the source is still active");
            Assert.True(controls.Controller.IsAirborne("valerie"), "still flying");
            Assert.Equal(0, controls.OnSourceCheck(id => null), "released now, nothing pending");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "on the ground and released");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff was charged; losing the source is free");
            Assert.Contains("SourceLost", events[events.Count - 1].Detail, "recorded as a lost source");
            Assert.True(!controls.SourcedFlights.ContainsKey("valerie"), "forgotten");
        }

        public static void LosingTheSourceNeverWritesOverAnotherWritersHeight()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            int placements = body.Placements;
            body.HookedAssignment(2f); // another writer (a pit, a jump) takes the height first
            controls.OnSourceCheck(id => null);
            controls.Controller.Tick(); // the observed takeover is relinquished by the controller's next tick
            Assert.Equal(2f, body.NativeHeight, "the other writer's height stands");
            Assert.Equal(placements, body.Placements, "no placement over it");
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished");
        }

        public static void ALostSourceLandingThatFailsIsRetriedUntilGrounded()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            body.FailWrites = 2;
            Assert.Equal(1, controls.OnSourceCheck(id => null), "the release is pending, not abandoned");
            controls.Controller.Tick();
            Assert.True(!body.Grounded, "still retrying after a second failure");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the unit is not stranded");
        }

        public static void ASourceThatCannotBeConfirmedEndsTheFlight()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            controls.OnSourceCheck(id => { throw new System.InvalidOperationException("buff collection unavailable"); });
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released when the source cannot be read");
        }

        public static void AFlightThatEndedOtherwiseIsForgotten()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            Assert.True(controls.Execute(body, FlightCommand.Land, Player(Wings)).Accepted, "landed by the player");
            int count = events.Count;
            Assert.Equal(0, controls.OnSourceCheck(id => null), "nothing to release");
            Assert.Equal(count, events.Count, "no further event");
            Assert.True(!controls.SourcedFlights.ContainsKey("valerie"), "forgotten");
        }
    }
}
