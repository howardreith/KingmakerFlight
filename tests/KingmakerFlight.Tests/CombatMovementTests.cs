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

        public bool IsActing(string unitId) => unitId == ActingId;

        public float RemainingSeconds(string unitId) => IsActing(unitId) ? Remaining : 0f;

        public float SpeedMetresPerSecond(string unitId) => Speed;

        public void Spend(string unitId, float seconds)
        {
            Spent.Add(seconds);
            Remaining -= seconds;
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
        }

        public static void RealTimeCombatRefusesFlightButOutOfCombatNothingIsCharged()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            ControlResult realTime = controls.Execute(body, FlightCommand.Ascend, new ControlContext { PartyControllable = true, InCombat = true, TurnBased = false });
            Assert.True(!realTime.Accepted && realTime.Refusal.Contains("turn-based"), "real-time combat refused: " + realTime);
            var budget = new FakeBudget();
            var outside = new ControlContext { PartyControllable = true, InCombat = false, TurnBased = true, Budget = budget };
            Assert.True(controls.Execute(body, FlightCommand.Ascend, outside).Accepted, "out of combat");
            Assert.Equal(0, budget.Spent.Count, "no movement budget outside combat");
        }

        public static void TheAutomaticReleasePathsAreNeverBudgeted()
        {
            FlightControls controls = NewControls();
            var body = new FakeBody("valerie");
            controls.Execute(body, FlightCommand.Ascend, Party);
            Assert.Equal(0, controls.OnCombatModeChanged(false, true), "the switch to real time lands without a budget");
            Assert.True(body.Grounded, "grounded");
        }
    }
}
