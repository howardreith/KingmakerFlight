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
            Assert.Equal(Wings, controls.SourceOf("valerie"), "the flight is recorded against its source");
        }

        public static void TheDeveloperOverrideTakesOffWithoutASourceAndIsNeverReleasedForOne()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true, SourceRequired = false });
            Assert.True(takeoff.Accepted, "developer override: " + takeoff);
            Assert.Null(controls.SourceOf("valerie"), "an unsourced flight is not a sourced one");
            Assert.Equal(0, controls.OnSourceCheck((id, source) => false), "nothing to release");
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
            Assert.Equal(0, controls.OnSourceCheck((id, source) => source == Wings), "the source is still active");
            Assert.True(controls.Controller.IsAirborne("valerie"), "still flying");
            Assert.Equal(0, controls.OnSourceCheck((id, source) => false), "released now, nothing pending");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "on the ground and released");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff was charged; losing the source is free");
            Assert.Contains("SourceLost", events[events.Count - 1].Detail, "recorded as a lost source");
            Assert.Null(controls.SourceOf("valerie"), "forgotten");
        }

        public static void LosingTheSourceNeverWritesOverAnotherWritersHeight()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            int placements = body.Placements;
            body.HookedAssignment(2f); // another writer (a pit, a jump) takes the height first
            controls.OnSourceCheck((id, source) => false);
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
            Assert.Equal(1, controls.OnSourceCheck((id, source) => false), "the release is pending, not abandoned");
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
            controls.OnSourceCheck((id, source) => { throw new System.InvalidOperationException("buff collection unavailable"); });
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released when the source cannot be read");
        }

        public static void APendingPaidLandingWhoseSourceEndsIsFreeAndBecomesASourceLostRelease()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1; // the paid landing's first restore write fails: the landing stays pending
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            Assert.True(land.Pending && land.Charge.State == DescentChargeState.Pending, "pending, charge unsettled: " + land);
            controls.OnSourceCheck((id, source) => false); // the Wings end before the retry
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release still completes");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "the unsettled charge was cancelled");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff was charged");
            Assert.Contains("SourceLost", events[events.Count - 1].Detail, "completed as a SourceLost release");
        }

        public static void ALandingWhoseGroundStoreTookEffectBeforeItsWriteThrewStaysPaidWhenTheSourceEnds()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store reaches the carrier, then the write throws: still pending
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            Assert.True(land.Pending, "pending after the throwing write: " + land);
            controls.OnSourceCheck((id, source) => false); // the Wings end before the retry
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "the achieved descent is charged once");
            Assert.Equal(2, budget.Spent.Count, "takeoff and landing charged");
            Assert.True(events[events.Count - 1].Detail.EndsWith("Landed"), "completed as Landed: " + events[events.Count - 1].Detail);
        }

        public static void AnotherWritersGroundValueAfterAnUncertainRestoreIsNotTakenAsFlightsWhenTheSourceEnds()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1; // the restore throws before storing: the carrier still holds Flight's height
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            int placements = body.Placements;
            body.HookedAssignment(0f); // another writer stores the ground value itself
            controls.OnSourceCheck((id, source) => false);
            controls.Controller.Tick();
            Assert.Equal(0f, body.NativeHeight, "the other writer's value stands");
            Assert.Equal(placements, body.Placements, "nothing placed over it");
            Assert.Equal(1, budget.Spent.Count, "the landing is not charged for another writer's descent");
            Assert.True(land.Charge.State != DescentChargeState.Settled, "not settled: " + land.Charge.State);
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished");
        }

        public static void AnUncertainRestoreCompletedAfterTheOrderingTurnEndedChargesNoTurnWhenTheSourceEnds()
        {
            foreach (string next in new[] { "kobold", "valerie" })
            {
                var events = new List<FlightEvent>();
                FlightControls controls = NewControls(events);
                FakeBody body = Hooked(controls);
                var budget = new FakeBudget();
                controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
                body.FailWritesAfterEffect = 1; // the ground store reaches the carrier, then the write throws
                ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
                budget.NextTurn(next); // the ordering turn ends before the retry
                controls.OnSourceCheck((id, source) => false);
                controls.Controller.Tick();
                Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes (" + next + ")");
                Assert.Equal(1, budget.Spent.Count, "no later turn pays (" + next + ")");
                Assert.Near(6f, budget.Remaining, "the new turn's allowance is untouched (" + next + ")");
            }
        }

        public static void AnUnreadableCarrierAtSourceLossLeavesThePaidLandingUndecidedNotFree()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store reaches the carrier, then the write throws
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.FailReads = 1; // the carrier cannot be read when the source is lost
            controls.OnSourceCheck((id, source) => false);
            Assert.True(land.Charge.State != DescentChargeState.Cancelled, "not made free while unreadable: " + land.Charge.State);
            controls.Controller.Tick(); // readable again: Flight's own store took effect, so the landing stays paid
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "charged once");
            Assert.Equal(2, budget.Spent.Count, "takeoff and landing charged");
            Assert.True(events[events.Count - 1].Detail.EndsWith("Landed"), "completed as Landed: " + events[events.Count - 1].Detail);
        }

        public static void AConfirmedGroundStoreSettlesAndPlacesWithoutAnotherWriteWhenTheSourceEnds()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store reaches the carrier, then the write throws
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.FailWrites = 99; // every later setter call throws
            int writes = body.Writes;
            controls.OnSourceCheck((id, source) => false);
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "settled as soon as the store is confirmed");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "placed without another carrier write");
            Assert.Equal(writes, body.Writes, "no further write");
            Assert.Equal(2, budget.Spent.Count, "charged once");
            Assert.True(events[events.Count - 1].Detail.EndsWith("Landed"), "completed as Landed: " + events[events.Count - 1].Detail);
        }

        public static void AVanishedUnitIsReleasedEvenWhileItsLostSourceLandingIsUndecided()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1;
            controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.FailReads = 1; // undecided
            controls.OnSourceCheck((id, source) => false);
            body.Exists = false; // the unit vanishes while the carrier stays unreadable
            body.FailReads = 99;
            controls.Controller.Tick();
            Assert.Equal(0, controls.Controller.OwnedCount, "forgotten, not held pending");
            Assert.True(controls.Controller.ReleaseAll(ReleaseReason.Unloaded) == 0, "unload is not refused");
        }

        public static void ANativeWriterAtSourceLossTakesTheUndecidedLandingWithoutAnyCharge()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store reaches the carrier, then the write throws
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.NativeWriterActive = true; // a native writer has taken the unit before the decision
            controls.OnSourceCheck((id, source) => false);
            Assert.Equal(0, controls.Controller.OwnedCount, "yielded to the native writer");
            Assert.Equal(1, budget.Spent.Count, "the landing is not charged");
            Assert.True(land.Charge.State != DescentChargeState.Settled, "not settled: " + land.Charge.State);
        }

        public static void ASourceCheckFromInsideFlightsOwnWriteIsLatchedAndEndsTheFlightAfterTheWrite()
        {
            // Codex round 9: another writer's hook on the carrier setter loses the Wings and runs a source check during
            // Flight's own takeoff write.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            bool armed = true;
            System.Action<string, float> observe = body.SetterHook;
            body.SetterHook = (id, metres) =>
            {
                observe(id, metres);
                if (armed && metres > 0f)
                {
                    armed = false;
                    controls.OnSourceCheck((unit, source) => false);
                }
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            // The loss is latched during the write (the record is never removed mid-write) and consumed as the takeoff
            // completes: the command is refused and the unit released onto the ground, with nothing left held.
            Assert.True(!takeoff.Accepted, "the takeoff is refused: " + takeoff);
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground, nothing held");
        }

        public static void ASourceCheckDuringTheTakeoffsPlacementRefusesTheTakeoffWithoutChargeAndReleasesIt()
        {
            // Codex round 10: a hook on placement loses the Wings and runs a source check during the takeoff.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool armed = true;
            body.OnPlace = () =>
            {
                if (!armed) return;
                armed = false;
                controls.OnSourceCheck((unit, source) => false);
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(!takeoff.Accepted, "the takeoff is refused: " + takeoff);
            Assert.Equal(0, budget.Spent.Count, "and not charged");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the unit is back on the ground, nothing held");
        }

        public static void ALatchedLossIsConsumedEvenIfTheSameWingsRecoverBeforeTheNextCheck()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            bool armed = true;
            System.Action<string, float> observe = body.SetterHook;
            body.SetterHook = (id, metres) =>
            {
                observe(id, metres);
                if (armed) { armed = false; controls.OnSourceCheck((unit, source) => false); }
            };
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, Player(Wings)); // the loss is seen during this write
            Assert.True(!climb.Accepted, "the climb is refused: " + climb);
            controls.OnSourceCheck((unit, source) => true); // the same Wings report active again
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the latched loss still ended the flight");
        }

        public static void AReentrantCommandFromAHookCannotEndTheOuterTakeoffsFlight()
        {
            // Codex round 11: a placement hook loses the Wings and issues another Flight command for the same unit.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            string nested = null;
            bool armed = true;
            body.OnPlace = () =>
            {
                if (!armed) return;
                armed = false;
                controls.OnSourceCheck((unit, source) => false);
                nested = controls.Controller.TrySetAltitude(body, 4f);
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.Equal(FlightController.NestedCommand, nested, "the nested command is refused");
            Assert.True(!takeoff.Accepted, "the outer takeoff resolves the loss and is refused: " + takeoff);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void ASourceCheckInsideAPaidLandingsPlacementKeepsItLandedWithOneCharge()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            bool armed = true;
            body.OnPlace = () =>
            {
                if (!armed || body.NativeHeight != 0f) return; // the landing's placement, after its ground store
                armed = false;
                controls.OnSourceCheck((unit, source) => false);
            };
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "landed");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "charged");
            Assert.Equal(2, budget.Spent.Count, "exactly once for the landing");
            Assert.True(events.Exists(e => e.Detail != null && e.Detail.EndsWith("Landed")), "a Landed release");
        }

        public static void ALossSeenBeforeARetrysGroundStoreMakesTheLandingFree()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1; // the first restore throws before storing
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            bool armed = true;
            System.Action<string, float> observe = body.SetterHook;
            body.SetterHook = (id, metres) =>
            {
                observe(id, metres);
                if (armed && metres == 0f) { armed = false; controls.OnSourceCheck((unit, source) => false); } // a setter prefix of the retry
            };
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "free: the store had not taken effect when the loss was seen");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void ADisableFromAHookDuringATakeoffQueuesTheReleaseAndNothingStaysAirborne()
        {
            // Codex round 12: a placement hook disables Flight during a takeoff.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            int pending = -1;
            bool armed = true;
            body.OnPlace = () =>
            {
                if (!armed) return;
                armed = false;
                pending = controls.Controller.ReleaseAll(ReleaseReason.Disabled);
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.Equal(1, pending, "the nested pass reports the held flight pending");
            Assert.True(!takeoff.Accepted, "the takeoff is refused: " + takeoff);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground, nothing left airborne");
        }

        public static void ALaterCheckInTheSettersPostfixDoesNotReclassifyAFreeLossAsPaid()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1; // the first restore throws before storing
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            bool armed = true;
            System.Action<string, float> observe = body.SetterHook;
            body.SetterHook = (id, metres) =>
            {
                observe(id, metres);
                if (!armed || metres != 0f) return;
                armed = false;
                controls.OnSourceCheck((unit, source) => false); // the prefix sees the loss before the store
                body.AfterSetterCall = () => controls.OnSourceCheck((unit, source) => false); // and the postfix checks again
            };
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "still free: the first observation preceded the store");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void ADisableDuringATakeoffsPreparationStopsItBeforeAnyWrite()
        {
            // Codex round 13: a getter hook (the carrier read before the record exists) disables Flight.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            int writesBefore = body.Writes;
            bool armed = true;
            body.OnRead = () =>
            {
                if (!armed) return;
                armed = false;
                controls.Controller.ReleaseAll(ReleaseReason.Unloaded);
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            Assert.True(!takeoff.Accepted, "the takeoff is refused: " + takeoff);
            Assert.Equal(writesBefore, body.Writes, "nothing written");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "nothing airborne");
        }

        public static void ASavedFreeObservationIsConsumedAtTheNextCheckInsteadOfARereadThatWouldCharge()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            bool armed = true;
            System.Action<string, float> observe = body.SetterHook;
            body.SetterHook = (id, metres) =>
            {
                observe(id, metres);
                if (armed && metres == 0f) { armed = false; controls.OnSourceCheck((unit, source) => false); } // seen before the store
            };
            body.FailWritesAfterEffect = 1; // the retry stores ground, then throws
            controls.Controller.Tick();
            controls.OnSourceCheck((unit, source) => false); // the next native check, before any further retry
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the release completes");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "free: the saved observation preceded the store");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void ANestedLandingFromAHookIsRefusedNotReportedPending()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            ControlResult? nested = null;
            bool armed = true;
            body.OnPlace = () =>
            {
                if (!armed) return;
                armed = false;
                nested = controls.Execute(body, FlightCommand.Land, Player(Wings));
            };
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            Assert.True(nested.HasValue && !nested.Value.Accepted && !nested.Value.Pending, "the nested landing is refused: " + nested);
        }

        public static void ATakeoffWhoseSourceEndsDuringItsPreparationIsRefusedBeforeAnyWrite()
        {
            // Codex round 14: a preparation getter loses the exact Wings the takeoff was granted for.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wingsActive = true;
            controls.Controller.SourceStillActive = (b, source) => wingsActive;
            int writes = body.Writes;
            bool armed = true;
            body.OnRead = () => { if (armed) { armed = false; wingsActive = false; } };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(!takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(writes, body.Writes, "nothing written");
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "nothing airborne");
        }

        public static void AGetterHooksGroundWriteDuringTheRetryIsNotTakenAsFlightsStore()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWrites = 1; // the restore throws before storing
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            bool armed = true;
            body.OnRead = () => { if (armed) { armed = false; body.HookedAssignment(0f); } }; // another writer, inside the read
            controls.OnSourceCheck((unit, source) => false);
            controls.Controller.Tick();
            Assert.Equal(1, budget.Spent.Count, "not charged for another writer's descent");
            Assert.True(land.Charge.State != DescentChargeState.Settled, "not settled: " + land.Charge.State);
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished");
        }

        public static void ADisableDuringTheLandingsSourceLookupIsFree()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            bool disabled = false;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (!disabled) { disabled = true; controls.Controller.ReleaseAll(ReleaseReason.Disabled); }
                return true;
            };
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            controls.Controller.Tick();
            Assert.True(disabled && !land.Accepted && land.SpentSeconds == 0f, "refused, not paid: " + land);
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the disable's release grounded the unit");
        }

        public static void ADisableDuringTheLandingsPreWriteSourceLookupIsFree()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            bool afterRead = false, disabled = false;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                // The lookup after the landing's carrier read, immediately before its ground write.
                if (afterRead && !disabled) { disabled = true; controls.Controller.ReleaseAll(ReleaseReason.Disabled); }
                return true;
            };
            body.OnRead = () => afterRead = true;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.OnRead = null;
            controls.Controller.Tick();
            Assert.True(disabled && !land.Accepted && land.SpentSeconds == 0f, "refused, not paid: " + land);
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "grounded");
        }

        public static void TheFirstTakeoffsWatchAsksForTheSetterReports()
        {
            // The native setter hook forwards reports only while the controller observes writes: during the first takeoff's
            // candidate watch it must, though no flight is owned yet (Codex round 21).
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            bool? observedDuringLookup = null;
            body.SetterHook = (id, v) => { if (controls.Controller.ObservesWrites) controls.Controller.ObserveCarrierWrite(id, v); }; // the native filter
            body.StoreGate = (id, v) => !controls.Controller.ObservesWrites || controls.Controller.AllowCarrierStore(id, v);
            var budget = new FakeBudget();
            Assert.True(!controls.Controller.ObservesWrites, "nothing observed while idle");
            controls.Controller.SourceStillActive = (b, source) =>
            {
                observedDuringLookup = controls.Controller.ObservesWrites;
                body.HookedAssignment(2f); // a peer's write inside the final lookup, through the filtered hook
                return true;
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(observedDuringLookup == true, "observing during the watch");
            Assert.True(!takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(2f, body.NativeHeight, "the peer's height stands");
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
        }

        public static void ADisableOnTheRetryOfAnAchievedLandingKeepsItPaid()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store takes effect, then the setter throws
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            int writes = body.Writes;
            bool disabled = false;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (!disabled) { disabled = true; controls.Controller.ReleaseAll(ReleaseReason.Disabled); } // on the retry's lookup
                return true;
            };
            controls.Controller.Tick();
            controls.Controller.Tick();
            Assert.True(disabled, "the retry's lookup disabled Flight");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "grounded");
            Assert.Equal(writes, body.Writes, "no second ground write");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "the achieved descent settles once");
            Assert.Equal(2, budget.Spent.Count, "takeoff and the landing charged once each");
        }

        public static void ALossLatchedInsideTheClimbsLastLookupIsNotCharged()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            bool written = false, latched = false;
            body.SetterHook = (id, v) => { controls.Controller.ObserveCarrierWrite(id, v); written = true; };
            controls.Controller.SourceStillActive = (b, source) =>
            {
                // After the write: a nested source check latches the loss, while this lookup still reports the Wings active.
                if (written && !latched) { latched = true; controls.Controller.OnSourceLost(body.Id); }
                return true;
            };
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            controls.Controller.Tick();
            Assert.True(latched && !climb.Accepted, "refused: " + climb);
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void ALossLatchedInsideTheTakeoffsLastLookupIsNotCharged()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool written = false, latched = false;
            body.SetterHook = (id, v) => { controls.Controller.ObserveCarrierWrite(id, v); written = true; };
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (written && !latched) { latched = true; controls.Controller.OnSourceLost(body.Id); }
                return true;
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            controls.Controller.Tick();
            Assert.True(latched && !takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void AHeightWrittenDuringTheClimbsSourceRecheckIsLeftStanding()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool afterRead = false, done = false;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (afterRead && !done) { done = true; body.HookedAssignment(2f); } // another writer, inside the lookup after the carrier read
                return true;
            };
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = () => afterRead = true;
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = null;
            controls.Controller.Tick();
            Assert.True(done && !climb.Accepted, "refused: " + climb);
            Assert.Equal(2f, body.NativeHeight, "the other writer's height stands");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void AHeightWrittenDuringTheLandingsSourceRecheckIsLeftStanding()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool afterRead = false, done = false;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (afterRead && !done) { done = true; body.HookedAssignment(2f); }
                return true;
            };
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = () => afterRead = true;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.OnRead = null;
            controls.Controller.Tick();
            Assert.True(done, "the lookup wrote");
            Assert.Equal(2f, body.NativeHeight, "the other writer's height stands");
            Assert.Equal(1, budget.Spent.Count, "the landing is not charged");
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished");
        }

        public static void ADisableDuringTheClimbsLastSourceLookupIsNotCharged()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            bool written = false;
            body.SetterHook = (id, v) => { controls.Controller.ObserveCarrierWrite(id, v); written = true; };
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (written) controls.Controller.ReleaseAll(ReleaseReason.Disabled); // after the climb's write
                return true;
            };
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(written && !climb.Accepted, "refused: " + climb);
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void ADisableDuringTheTakeoffsLastSourceLookupIsNotCharged()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool written = false;
            body.SetterHook = (id, v) => { controls.Controller.ObserveCarrierWrite(id, v); written = true; };
            controls.Controller.SourceStillActive = (b, source) =>
            {
                if (written) controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                return true;
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(written && !takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void ALandingWhoseStoreTookEffectBeforeTheWingsEndedStaysPaidOnRetry()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wings = true;
            controls.Controller.SourceStillActive = (b, source) => wings;
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.FailWritesAfterEffect = 1; // the ground store takes effect, then the setter throws
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            int writes = body.Writes;
            body.OnRead = () => wings = false; // on the retry, a getter hook ends the Wings without calling Flight
            controls.Controller.Tick();
            body.OnRead = null;
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "grounded");
            Assert.Equal(writes, body.Writes, "no second ground write");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "the achieved descent settles once");
            Assert.Equal(2, budget.Spent.Count, "takeoff and the landing charged once each");
        }

        public static void ADisableDuringTheTakeoffsCarrierReadRefusesIt()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            int writes = body.Writes;
            body.OnRead = () => { body.OnRead = null; controls.Controller.ReleaseAll(ReleaseReason.Disabled); };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(!takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(writes, body.Writes, "no carrier write");
            Assert.Equal(0, budget.Spent.Count, "no debit");
            Assert.Equal(0, controls.Controller.OwnedCount, "no owned flight");
        }

        public static void WingsEndingInsideTheAltitudeChangesCarrierReadMakeItFree()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wings = true;
            controls.Controller.SourceStillActive = (b, source) => wings;
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = () => wings = false; // a getter hook ends the Wings without calling Flight
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = null;
            controls.Controller.Tick();
            Assert.True(!climb.Accepted, "refused: " + climb);
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
        }

        public static void WingsEndingInsideTheLandingsCarrierReadMakeItFree()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wings = true;
            controls.Controller.SourceStillActive = (b, source) => wings;
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.OnRead = () => wings = false;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            body.OnRead = null;
            controls.Controller.Tick();
            Assert.True(!land.Accepted && land.SpentSeconds == 0f, "not a paid landing: " + land);
            Assert.True(land.Charge == null || land.Charge.State != DescentChargeState.Settled, "never settled");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "grounded");
        }

        public static void AFreeSourceLossLandingThatRetriesReportsNoCharge()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wings = true;
            controls.Controller.SourceStillActive = (b, source) => wings;
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            wings = false;
            body.FailWrites = 1; // the free release needs a retry
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            Assert.True(!land.Accepted && !land.ToString().Contains("charged"), "no pending paid landing reported: " + land);
            Assert.True(land.Charge == null || land.Charge.State == DescentChargeState.Cancelled, "the unused charge is cancelled");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the unit is not stranded");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void ADisableDuringTheTakeoffsFinalSourceLookupRefusesThePaidTakeoff()
        {
            // Pro rereview of bf341e0: the last Wings lookup itself disables Flight, then reports the Wings active.
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            int writes = body.Writes, placements = body.Placements;
            controls.Controller.SourceStillActive = (b, source) =>
            {
                controls.Controller.ReleaseAll(ReleaseReason.Disabled);
                return true;
            };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(!takeoff.Accepted, "the takeoff is refused: " + takeoff);
            Assert.Equal(writes, body.Writes, "no carrier write");
            Assert.Equal(placements, body.Placements, "no placement");
            Assert.Equal(0, budget.Spent.Count, "no debit");
            Assert.Equal(0, controls.Controller.OwnedCount, "no owned flight");
        }

        public static void AnOrdinaryPaidTakeoffWithAnActiveSourceStillSucceeds()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Controller.SourceStillActive = (b, source) => true;
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(takeoff.Accepted, "accepted: " + takeoff);
            Assert.Equal(1, budget.Spent.Count, "charged once");
            Assert.Equal(1, controls.Controller.OwnedCount, "airborne");
        }

        public static void AHeightWrittenDuringTheFinalSourceLookupStopsTheTakeoff()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Controller.SourceStillActive = (b, source) => { body.HookedAssignment(2f); return true; }; // another writer, inside the lookup
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            Assert.True(!takeoff.Accepted, "refused: " + takeoff);
            Assert.Equal(2f, body.NativeHeight, "the other writer's height stands");
            Assert.Equal(0, budget.Spent.Count, "nothing charged");
            Assert.Equal(0, controls.Controller.OwnedCount, "no owned flight");
        }

        public static void ASourceLostDuringALandingsPreparationMakesItFreeInsideTheCommand()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            bool wings = true;
            controls.Controller.SourceStillActive = (b, source) => wings;
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            wings = false; // lost after the API's source check, during the command's preparation
            controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released onto the ground");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff charged");
        }

        public static void AStaleSourceResultDoesNotReleaseAReplacementFlight()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            long first = controls.Controller.Find(body.Id).Serial;
            controls.Execute(body, FlightCommand.Land, Player(Wings));
            controls.Execute(body, FlightCommand.Ascend, Player(Wings)); // a new flight on valid Wings
            Assert.True(!controls.Controller.OnSourceLost(body.Id, first), "the old flight's result is ignored");
            Assert.Equal(1, controls.Controller.OwnedCount, "the replacement flight stays");
        }

        public static void AnAchievedPaidLandingStaysLandedWhenTheSourceEndsDuringItsPlacement()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget, Wings));
            body.HasView = false; // the carrier is restored (the descent is achieved and charged); the placement waits
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget, Wings));
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "the achieved descent was charged");
            controls.OnSourceCheck((id, source) => false);
            body.HasView = true;
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "placed");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "still the paid landing");
            Assert.Equal(2, budget.Spent.Count, "charged once");
            Assert.True(events[events.Count - 1].Detail.EndsWith("Landed"), "completed as Landed, not SourceLost: " + events[events.Count - 1].Detail);
        }

        public static void AnotherWingsBuffDoesNotMaskTheLossOfTheRecordedSource()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            // The unit also has other Wings, but the red Wings it took off on have ended.
            controls.OnSourceCheck((id, source) => source == "BuffWingsAngel");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released: only the recorded source counts");
        }

        public static void AReplacementInstanceOfTheSameWingsDoesNotSustainTheFlight()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player("BuffWingsDraconicRed#1"));
            // The instance it took off on is gone; a new instance of the same blueprint (#2) is active instead.
            controls.OnSourceCheck((id, source) => source == "BuffWingsDraconicRed#2");
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "released: only the exact instance it took off on counts");
        }

        public static void ALostViewAndALostSourceInTheSameTickAreRecordedAsTheLostSource()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            body.HasView = false;
            controls.OnSourceCheck((id, source) => false); // the source check runs before upkeep
            controls.Controller.Tick();
            Assert.True(events.Exists(e => e.Detail != null && e.Detail.Contains("SourceLost")), "recorded as SourceLost, not ViewLost");
            body.HasView = true;
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "placed once the view returns");
        }

        public static void AnUnsourcedFlightAfterASourcedOneDoesNotInheritItsSource()
        {
            FlightControls controls = NewControls();
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            controls.Execute(body, FlightCommand.Land, Player(Wings));
            Assert.True(body.Grounded, "landed");
            ControlResult developer = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true, SourceRequired = false });
            Assert.True(developer.Accepted && controls.SourceOf("valerie") == null, "a new, unsourced flight");
            controls.OnSourceCheck((id, source) => false);
            Assert.True(controls.Controller.IsAirborne("valerie"), "not released for the previous flight's source");
        }

        public static void AFlightThatEndedOtherwiseIsForgotten()
        {
            var events = new List<FlightEvent>();
            FlightControls controls = NewControls(events);
            FakeBody body = Hooked(controls);
            controls.Execute(body, FlightCommand.Ascend, Player(Wings));
            Assert.True(controls.Execute(body, FlightCommand.Land, Player(Wings)).Accepted, "landed by the player");
            int count = events.Count;
            Assert.Equal(0, controls.OnSourceCheck((id, source) => false), "nothing to release");
            Assert.Equal(count, events.Count, "no further event");
            Assert.Null(controls.SourceOf("valerie"), "forgotten");
        }
    }
}
