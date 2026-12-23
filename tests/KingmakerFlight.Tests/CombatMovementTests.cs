using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>A turn-based budget for one acting unit, in seconds, as the engine keeps it.</summary>
    internal sealed class FakeBudget : IMovementBudget
    {
        public string ActingId = "valerie";
        public float Remaining = 6f;
        public float Speed = 3f; // 30 ft per 3 s
        public readonly List<float> Spent = new List<float>();

        /// <summary>Who each charge was spent from, and in which turn.</summary>
        public readonly List<string> SpentBy = new List<string>();

        /// <summary>The acting unit's current turn; <see cref="NextTurn"/> starts another.</summary>
        public object Turn = new object();

        public bool IsActing(string unitId) => unitId == ActingId;

        public float RemainingSeconds(string unitId) => IsActing(unitId) ? Remaining : 0f;

        public float SpeedMetresPerSecond(string unitId) => Speed;

        public void Spend(string unitId, float seconds)
        {
            Spent.Add(seconds);
            SpentBy.Add(unitId + "@" + Turn.GetHashCode());
            Remaining -= seconds;
        }

        public object TurnIdentity(string unitId) => IsActing(unitId) ? Turn : null;

        /// <summary>A new turn begins for <paramref name="actingId"/> with a fresh allowance.</summary>
        public void NextTurn(string actingId)
        {
            ActingId = actingId;
            Turn = new object();
            Remaining = 6f;
        }
    }

    public static class CombatMovementTests
    {
        private static readonly ControlContext Party = new ControlContext { PartyControllable = true };

        private static ControlContext TurnBased(FakeBudget budget) => new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = budget };

        private static FlightControls NewControls() => new FlightControls(new FlightController(new AltitudeLimits(0.5f, 9f)), 3f, 1f);

        public static void EachMetreOfAltitudeCostsTheSameAsAMetreOfGroundMovement()
        {
            Assert.Near(1f, CombatMovement.CostSeconds(3f, 3f), "3 m at 3 m/s");
            Assert.Near(1f, CombatMovement.CostSeconds(-3f, 3f), "descent costs the same");
            Assert.True(float.IsPositiveInfinity(CombatMovement.CostSeconds(1f, 0f)), "a unit that cannot move cannot change altitude");
        }

        public static void TakeoffClimbAndDescentSpendMovementOnTheUnitsTurn()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget();
            Assert.True(controls.Execute(body, FlightCommand.Ascend, TurnBased(budget)).Accepted, "takeoff");
            Assert.True(controls.Execute(body, FlightCommand.Ascend, TurnBased(budget)).Accepted, "climb");
            Assert.True(controls.Execute(body, FlightCommand.Descend, TurnBased(budget)).Accepted, "descend");
            Assert.Equal(3, budget.Spent.Count, "three changes spent movement");
            Assert.Near(1f, budget.Spent[0], "takeoff 3 m: 1 s");
            Assert.Near(1f / 3f, budget.Spent[1], "climb 1 m");
            Assert.Near(1f / 3f, budget.Spent[2], "descend 1 m");
            Assert.Equal(3f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "back at 3 m");
        }

        // The product's configuration (charter 1.2): the takeoff height is the limits' minimum itself.
        private static FlightControls MinimumTakeoffControls()
        {
            var controller = new FlightController(new AltitudeLimits(0.5f, 9f));
            return new FlightControls(controller, controller.Limits.Minimum, 1f);
        }

        public static void AMinimumHeightTakeoffIsQuotedAndChargedExactlyItsHalfMetre()
        {
            FlightControls controls = MinimumTakeoffControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 6f, Speed = 3f }; // 18 m left
            FlightQuote quote = controls.Quote(body, controls.TakeoffAltitude, TurnBased(budget));
            Assert.True(quote.Allowed && quote.Charged && quote.Action == "takeoff", "quoted as a paid takeoff: " + quote.Refusal);
            Assert.Near(0.5f, quote.Metres, "half a metre of height");
            Assert.Near(0.5f, quote.CostMetres, "half a metre of movement, not three");
            Assert.Near(0.5f / 3f, quote.CostSeconds, "0.5 m at 3 m/s");
            Assert.Equal("Costs 1.6 ft of movement; 59.1 ft left this turn.", FlightPanelText.Cost(quote), "the cost line");
            Assert.Equal(0, budget.Spent.Count, "the quote spent nothing");

            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(takeoff.Accepted && takeoff.AltitudeBefore == null && takeoff.Altitude == 0.5f, "takeoff 0 -> 0.5: " + takeoff);
            Assert.Near(quote.CostSeconds, takeoff.SpentSeconds, "the command reports the quoted charge");
            Assert.Equal(1, budget.Spent.Count, "charged once");
            Assert.Near(0.5f / 3f, budget.Spent[0], "exactly half a metre of movement was spent");
            Assert.Near(6f - 0.5f / 3f, budget.Remaining, "the rest of the turn's movement is left");

            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(climb.Accepted && climb.AltitudeBefore == 0.5f && climb.Altitude == 1.5f, "climb 0.5 -> 1.5: " + climb);
            Assert.Near(1f / 3f, budget.Spent[1], "the later climb is the ordinary one-metre step");
            Assert.True(controls.Execute(body, FlightCommand.Descend, TurnBased(budget)).Accepted, "descend 1.5 -> 0.5");
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.True(land.Accepted && body.Grounded, "landing: " + land);
            Assert.Near(0.5f / 3f, land.SpentSeconds, "the landing from the minimum is charged half a metre");
        }

        public static void AMinimumHeightTakeoffWithLessThanHalfAMetreOfMovementLeftIsRefusedAndChangesNothing()
        {
            FlightControls controls = MinimumTakeoffControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { Remaining = 0.4f / 3f, Speed = 3f }; // 0.4 m left
            FlightQuote quote = controls.Quote(body, controls.TakeoffAltitude, TurnBased(budget));
            Assert.True(!quote.Allowed && quote.Refusal.Contains("not enough movement left"), "quoted as refused: " + quote.Refusal);
            Assert.Contains("Refused: not enough movement left", FlightPanelText.Cost(quote), "the cost line shows the refusal");

            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(!takeoff.Accepted && takeoff.Refusal == quote.Refusal, "refused as quoted: " + takeoff);
            Assert.True(takeoff.SpentSeconds == 0f && takeoff.AltitudeBefore == null && takeoff.Altitude == null, "nothing charged, still on the ground: " + takeoff);
            Assert.True(body.Grounded && body.Writes == 0 && body.Placements == 0, "nothing written or placed");
            Assert.True(!controls.Controller.IsAirborne("valerie") && controls.Controller.OwnedCount == 0, "not airborne, nothing owned");
            Assert.Equal(0, budget.Spent.Count, "nothing spent");
            Assert.Near(0.4f / 3f, budget.Remaining, "the movement left is untouched");

            // The same turn with exactly the half metre left: the takeoff is carried out and takes all of it.
            budget.Remaining = 0.5f / 3f;
            ControlResult exact = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(exact.Accepted && exact.Altitude == 0.5f, "exactly enough movement: " + exact);
            Assert.Near(0f, budget.Remaining, "all of it spent");
        }

        public static void AChangeTheRemainingMovementDoesNotCoverIsRefusedAndSpendsNothing()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            budget.Remaining = 0.2f; // 0.6 m left at 3 m/s
            int writes = body.Writes;
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(!climb.Accepted && climb.Refusal.Contains("not enough movement"), "refused: " + climb);
            Assert.Equal(1, budget.Spent.Count, "nothing more spent");
            Assert.Equal(writes, body.Writes, "nothing written");
            Assert.Equal(3f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "altitude unchanged");
        }

        public static void AltitudeChangesOnAnotherUnitsTurnAreRefused()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget { ActingId = "kobold" };
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(!takeoff.Accepted && takeoff.Refusal.Contains("turn"), "refused out of turn: " + takeoff);
            Assert.True(body.Grounded && budget.Spent.Count == 0, "nothing changed or spent");
        }

        public static void LandingInTurnBasedCombatIsADescentPaidFromMovement()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(controls.Execute(body, FlightCommand.Land, TurnBased(budget)).Accepted, "landing");
            Assert.True(body.Grounded, "grounded");
            Assert.Near(1f, budget.Spent[1], "3 m of descent: 1 s");
            Assert.Equal(2, budget.Spent.Count, "charged once");
        }

        public static void RealTimeCombatFliesOnGameTimeAndOutOfCombatNothingIsCharged()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var unused = new FakeBudget();
            ControlResult realTime = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = false, Budget = unused });
            Assert.True(realTime.Accepted && realTime.SpentSeconds == 0f, "real-time combat takes off with no turn budget: " + realTime);
            Assert.Equal(0, unused.Spent.Count, "no budget is debited in real time");
            controls.Execute(body, FlightCommand.Land, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = false });
            var budget = new FakeBudget();
            var outside = new ControlContext { PartyControllable = true, InCombat = false, TurnBased = true, Budget = budget };
            Assert.True(controls.Execute(body, FlightCommand.Ascend, outside).Accepted, "out of combat");
            Assert.Equal(0, budget.Spent.Count, "no movement budget outside combat");
        }

        public static void TheResultReportsTheMovementChargedAndTheAltitudesBeforeAndAfter()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget();
            ControlResult takeoff = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(takeoff.Accepted && takeoff.AltitudeBefore == null && takeoff.Altitude == 3f, "takeoff 0 -> 3: " + takeoff);
            Assert.Near(1f, takeoff.SpentSeconds, "the takeoff's charge is reported");
            Assert.Equal(CombatMode.TurnBased, takeoff.Mode, "decided in turn-based combat");
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            Assert.True(climb.AltitudeBefore == 3f && climb.Altitude == 4f, "climb 3 -> 4: " + climb);
            ControlResult refused = controls.Execute(body, FlightCommand.Ascend, TurnBased(new FakeBudget { ActingId = "kobold" }));
            Assert.True(!refused.Accepted && refused.SpentSeconds == 0f && refused.AltitudeBefore == 4f && refused.Altitude == 4f, "a refusal charges nothing: " + refused);
            Assert.True(climb.ToString().Contains("altitude ok"), "the player still sees the text: " + climb);
        }

        public static void TurnBasedCombatWithoutALiveTurnIsRefusedNotFree()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var noBudget = new ControlContext { PartyControllable = true, InCombat = true, TurnBased = true, Budget = null };
            ControlResult result = controls.Execute(body, FlightCommand.Ascend, noBudget);
            Assert.True(!result.Accepted && result.Refusal.Contains("own turn"), "a missing budget is no licence for free altitude: " + result);
            Assert.True(body.Grounded, "nothing changed");
            Assert.Null(CombatMovement.Refusal(CombatMode.RealTime, new FakeBudget(), "valerie", 1f), "real-time combat takes game time, not a turn budget");
            Assert.Null(CombatMovement.Refusal(CombatMode.OutOfCombat, null, "valerie", 1f), "out of combat is free");
        }

        public static void AFailedLandingWriteThenATakeoverChargesNothing()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            body.SetterHook = controls.Controller.ObserveCarrierWrite;
            body.StoreGate = controls.Controller.AllowCarrierStore;
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            body.FailWrites = 1; // the restore write fails before it takes effect
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.Equal(0f, land.SpentSeconds, "no descent happened, nothing charged");
            Assert.Equal(1, budget.Spent.Count, "only the takeoff was ever charged");
            body.HookedAssignment(body.NativeHeight); // another writer takes over before the retry
            controls.Controller.Tick();
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished to the other writer");
            Assert.Equal(1, budget.Spent.Count, "still nothing charged for the landing");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "the charge was cancelled, not left pending");
        }

        public static void AnActualDescentWithItsPlacementPendingIsChargedOnce()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            var budget = new FakeBudget();
            controls.Execute(body, FlightCommand.Ascend, TurnBased(budget));
            body.HasView = false; // the carrier is restored, the placement waits for the view
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.True(land.Accepted && land.Pending, "the landing was started, its placement pending: " + land);
            Assert.Near(1f, land.SpentSeconds, "the 3 m descent happened and is charged");
            Assert.Equal(2, budget.Spent.Count, "takeoff and one landing charge");
            body.HasView = true;
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the placement finished on the tick");
            Assert.Equal(2, budget.Spent.Count, "finishing the placement charges nothing more");
        }

        private static FakeBody Airborne(FlightControls controls, FakeBudget budget)
        {
            var body = new FakeBody("valerie");
            body.SetterHook = controls.Controller.ObserveCarrierWrite;
            body.StoreGate = controls.Controller.AllowCarrierStore;
            Assert.True(controls.Execute(body, FlightCommand.Ascend, TurnBased(budget)).Accepted, "takeoff");
            Assert.Equal(1, budget.Spent.Count, "the takeoff was charged");
            return body;
        }

        public static void ALandingWriteThatStoresTheGroundThenThrowsIsChargedOnceWhenTheRetryCompletesIt()
        {
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            body.FailWritesAfterEffect = 1; // the restore write stores the ground value, then the setter throws
            controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.Equal(1, controls.Controller.OwnedCount, "the landing is still finishing");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the retry completed the landing");
            Assert.Equal(2, budget.Spent.Count, "the achieved descent was charged");
            Assert.Near(1f, budget.Spent[1], "3 m of descent: 1 s");
            controls.Controller.Tick();
            controls.Controller.Tick();
            Assert.Equal(2, budget.Spent.Count, "charged exactly once across repeated ticks");
        }

        public static void ALandingWriteThatThrowsBeforeStoringIsChargedOnceWhenALaterTickSucceeds()
        {
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            body.FailWrites = 1; // the restore write throws before it stores anything
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.Equal(1, budget.Spent.Count, "nothing charged while the descent has not happened");
            // The key's message for a landing still finishing says what it will be charged, from the decision's readings.
            budget.Speed = 1f; // whatever the speed is afterwards
            Assert.True(land.Accepted && land.Pending && !land.Receipt.Charged && land.Receipt.Due, "pending, nothing charged yet, a charge due: " + land);
            Assert.Near(3f, land.Receipt.DueMetres, "3 m due, at the speed the landing was decided on");
            Assert.Equal("landing... (9.8 ft of movement is spent when it completes this turn).", FlightPanelText.KeyMessage(land), "the message");
            budget.Speed = 3f;
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "the next tick landed the unit");
            Assert.Equal(2, budget.Spent.Count, "the achieved descent was charged");
            Assert.Near(1f, budget.Spent[1], "3 m of descent: 1 s, as the message said");
            controls.Controller.Tick();
            Assert.Equal(2, budget.Spent.Count, "charged exactly once");
        }

        public static void RepeatedLandingWriteFailuresChargeOnlyTheFinalAchievedDescentOnce()
        {
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            body.FailWrites = 3;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            Assert.True(land.Accepted && land.Pending && land.SpentSeconds == 0f, "pending, not completed, and nothing charged yet: " + land);
            Assert.Equal(DescentChargeState.Pending, land.Charge.State, "the charge waits for the outcome");
            Assert.Contains("pending", land.ToString(), "the player is not told it is done: " + land);
            controls.Controller.Tick();
            controls.Controller.Tick();
            Assert.Equal(1, budget.Spent.Count, "two more failed writes, nothing charged");
            controls.Controller.Tick();
            Assert.True(body.Grounded, "the fourth write landed the unit");
            for (int i = 0; i < 3; i++) controls.Controller.Tick();
            Assert.Equal(2, budget.Spent.Count, "one charge in all");
            Assert.Equal(DescentChargeState.Settled, land.Charge.State, "settled");
            Assert.Near(1f, land.Charge.SpentSeconds, "1 s");
        }

        public static void ALandingCompletedAfterTheOrderingTurnEndedChargesNoTurn()
        {
            foreach (string next in new[] { "kobold", "valerie" })
            {
                FlightControls controls = NewControls();
                var budget = new FakeBudget();
                FakeBody body = Airborne(controls, budget);
                body.FailWrites = 1;
                ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
                budget.NextTurn(next); // another actor's turn, or the same unit's next turn, before the retry
                controls.Controller.Tick();
                Assert.True(body.Grounded, "the landing still completes (" + next + ")");
                Assert.Equal(1, budget.Spent.Count, "neither another actor nor a later turn pays (" + next + ")");
                Assert.Equal(DescentChargeState.Forfeited, land.Charge.State, "reported as not charged (" + next + ")");
                Assert.Near(6f, budget.Remaining, "the new turn's allowance is untouched (" + next + ")");
            }
        }

        public static void APreventedDescentAfterAStoreThenThrowIsFree()
        {
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            body.FailWritesAfterEffect = 1;
            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));
            body.HookedAssignment(2f); // another writer takes the height before the retry
            controls.Controller.Tick();
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished to the other writer");
            Assert.Equal(1, budget.Spent.Count, "the prevented descent charged nothing");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "cancelled");
        }

        public static void APaidLandingWhoseStoreAnotherWriterSuppressesChargesNothing()
        {
            // Pro's reproducer through the player's paid command: while Flight lands from 3 m, a second setter callback,
            // running before Flight's store, copies the marked 3 m back; the store gate withholds Flight's zero, and
            // nothing throws.
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            int marked3 = FlightController.FloatBits(FlightController.CarrierValue(3f));
            int placements = body.Placements, writes = body.Writes;
            body.BeforeSetterStore = () => body.HookedAssignment(body.NativeHeight);

            ControlResult land = controls.Execute(body, FlightCommand.Land, TurnBased(budget));

            Assert.True(!land.Accepted, "the landing is refused: " + land);
            Assert.Equal(1, budget.Spent.Count, "no movement spent for a landing that did not happen");
            Assert.Equal(0f, land.SpentSeconds, "nothing reported as charged");
            Assert.Near(5f, budget.Remaining, "the allowance is untouched after the takeoff");
            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "the foreign 3 m value is preserved");
            Assert.Equal(1, body.StoresWithheld, "Flight's ground store was withheld");
            Assert.Equal(writes, body.Writes, "Flight stored nothing");
            Assert.Equal(placements, body.Placements, "no Flight placement");
            Assert.Equal(0, controls.Controller.OwnedCount, "relinquished");
            Assert.Equal(DescentChargeState.Cancelled, land.Charge.State, "the charge is cancelled, not settled");
            controls.Controller.Tick();
            controls.Controller.ReleaseAll(ReleaseReason.Unloaded);
            Assert.Equal(1, budget.Spent.Count, "no delayed charge");
            Assert.Equal(marked3, FlightController.FloatBits(body.NativeHeight), "still the foreign value");
            Assert.Equal(placements, body.Placements, "still no placement");
        }

        public static void AnEmergencyReleaseInTurnBasedCombatIsFreeEvenAfterAWriteFault()
        {
            FlightControls controls = NewControls();
            var budget = new FakeBudget();
            FakeBody body = Airborne(controls, budget);
            body.FailWrites = 1;
            Assert.Equal(1, controls.Controller.ReleaseAll(ReleaseReason.CombatModeChanged), "the emergency release leaves one landing pending");
            controls.Controller.Tick();
            Assert.True(body.Grounded && controls.Controller.OwnedCount == 0, "landed");
            Assert.Equal(1, budget.Spent.Count, "the emergency release charged nothing");
        }

        public static void TheAutomaticReleasePathsAreNeverBudgeted()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.Equal(0, controls.Controller.ReleaseAll(ReleaseReason.CombatModeChanged), "an emergency release lands without a budget");
            Assert.True(body.Grounded, "grounded");
        }
    }
}
