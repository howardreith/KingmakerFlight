using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A unit's movement budget in the supported combat mode (native turn-based), as the native layer reads it. The engine
    /// budgets turn-based movement in seconds (a move action is 3 s; a standard action spent on movement another 3 s), so
    /// the budget answers in seconds and converts with the unit's own speed.
    /// </summary>
    public interface IMovementBudget
    {
        /// <summary>Whether the unit is the one acting now (its own turn).</summary>
        bool IsActing(string unitId);

        /// <summary>The unit's movement left this turn, in seconds (0 when it is not acting).</summary>
        float RemainingSeconds(string unitId);

        /// <summary>The unit's movement speed in metres per second.</summary>
        float SpeedMetresPerSecond(string unitId);

        /// <summary>Spends movement from the unit's turn, exactly as the engine's own movement does.</summary>
        void Spend(string unitId, float seconds);

        /// <summary>
        /// Identifies the unit's current turn: the same object for the whole of one turn, a different one for every other
        /// turn (its own later turns included); null when the unit is not acting. A charge settled later is spent only
        /// while this is still the turn that incurred it.
        /// </summary>
        object TurnIdentity(string unitId);
    }

    /// <summary>Where an ordinary paid descent's charge stands.</summary>
    public enum DescentChargeState
    {
        /// <summary>The descent has not yet been achieved or prevented.</summary>
        Pending,

        /// <summary>Flight achieved the descent (the carrier holds the ground value) and the initiating turn paid for it.</summary>
        Settled,

        /// <summary>Flight achieved the descent after the initiating turn had ended: nothing was charged to any turn.</summary>
        Forfeited,

        /// <summary>The descent did not happen (another writer took the unit's height, or the entity was gone): free.</summary>
        Cancelled,

        /// <summary>Flight achieved the descent but spending threw; not retried, so it can never be charged twice.</summary>
        Failed,
    }

    /// <summary>
    /// The movement cost of one ordinary landing in turn-based combat, bound to the unit and the turn that ordered it. The
    /// controller settles it exactly once, at the moment its own restore write puts the ground value in the carrier (in
    /// the ordering call, or on a later frame after a write that threw), and cancels it if the descent is prevented.
    /// Settlement spends only from the initiating unit's same turn (<see cref="IMovementBudget.TurnIdentity"/>): never
    /// another actor's, never a later turn's.
    /// </summary>
    public sealed class DescentCharge
    {
        private readonly IMovementBudget budget;
        private readonly object turn;

        public DescentCharge(IMovementBudget budget, string unitId, float seconds)
        {
            this.budget = budget ?? throw new ArgumentNullException(nameof(budget));
            UnitId = unitId ?? throw new ArgumentNullException(nameof(unitId));
            turn = budget.TurnIdentity(unitId) ?? throw new InvalidOperationException("a descent is charged only on the unit's own turn");
            Seconds = seconds;
        }

        public string UnitId { get; }

        /// <summary>The cost, in seconds of movement.</summary>
        public float Seconds { get; }

        public DescentChargeState State { get; private set; }

        /// <summary>The movement spent on settlement, bounded by the remaining balance on the original turn.</summary>
        public float SpentSeconds { get; private set; }

        /// <summary>The descent was achieved: spend once from the initiating turn if it is still current.</summary>
        internal void Settle()
        {
            if (State != DescentChargeState.Pending) return;
            object current = budget.IsActing(UnitId) ? budget.TurnIdentity(UnitId) : null;
            if (current == null || !ReferenceEquals(current, turn))
            {
                State = DescentChargeState.Forfeited;
                return;
            }

            State = DescentChargeState.Failed; // a Spend that throws is never repeated
            // A retry may follow an independent debit on the same turn.
            float available = Math.Max(0f, budget.RemainingSeconds(UnitId));
            float due = Math.Min(Seconds, available);
            if (due > 0f) budget.Spend(UnitId, due);
            SpentSeconds = due;
            State = DescentChargeState.Settled;
        }

        /// <summary>The descent will not happen: nothing is charged.</summary>
        internal void Cancel()
        {
            if (State == DescentChargeState.Pending) State = DescentChargeState.Cancelled;
        }
    }

    /// <summary>
    /// What an order was charged, with the readings it was decided on: the unit's speed and its movement left before the
    /// charge, both read once when the order was decided, and the seconds then spent. Distances told to the player are
    /// computed from these, so they are the order's own cost whatever happens to the unit's speed afterwards.
    /// </summary>
    public struct MovementReceipt
    {
        public MovementReceipt(float speedMetresPerSecond, float remainingSecondsBefore, float spentSeconds, float dueSeconds = 0f)
        {
            SpeedMetresPerSecond = speedMetresPerSecond;
            RemainingSecondsBefore = remainingSecondsBefore;
            SpentSeconds = spentSeconds;
            DueSeconds = dueSeconds;
        }

        /// <summary>
        /// A charge decided but not yet made (seconds): a landing still finishing is charged when it completes, if that
        /// is still on the turn that ordered it. 0 once charged, and for every other order.
        /// </summary>
        public float DueSeconds { get; }

        public bool Due => DueSeconds > 0f && SpeedMetresPerSecond > 0f;

        public float DueMetres => Due ? DueSeconds * SpeedMetresPerSecond : 0f;

        public float SpeedMetresPerSecond { get; }

        public float RemainingSecondsBefore { get; }

        public float SpentSeconds { get; }

        /// <summary>Something was charged (turn-based combat, on the unit's own turn).</summary>
        public bool Charged => SpentSeconds > 0f && SpeedMetresPerSecond > 0f;

        public float SpentMetres => Charged ? SpentSeconds * SpeedMetresPerSecond : 0f;

        /// <summary>The movement left after the charge, in metres at the speed the order was decided at.</summary>
        public float RemainingMetres => Charged ? Math.Max(0f, RemainingSecondsBefore - SpentSeconds) * SpeedMetresPerSecond : 0f;

        /// <summary>The same order with part of its charge waived (an approved order's settlement): spent and "before" both less by it.</summary>
        public MovementReceipt Less(float waivedSeconds) =>
            new MovementReceipt(SpeedMetresPerSecond, RemainingSecondsBefore - waivedSeconds, Math.Max(0f, SpentSeconds - waivedSeconds), DueSeconds);
    }

    /// <summary>The combat situation a discretionary altitude change happens in, read from one native signal.</summary>
    public enum CombatMode
    {
        /// <summary>The party is not in combat: altitude changes are free.</summary>
        OutOfCombat,

        /// <summary>Real-time combat: outside this build's support, so discretionary flight is refused.</summary>
        RealTime,

        /// <summary>The game's native turn-based combat: each change needs this unit's live, payable turn.</summary>
        TurnBased,
    }

    /// <summary>
    /// Vertical movement in combat (Sprint 02, charter M1; an experimental rule, not the final flight rules), applied the
    /// same way to the player's keys and to the public takeoff and altitude calls.
    /// <list type="bullet">
    /// <item>Out of combat, a change is free.</item>
    /// <item>In real-time combat, discretionary flight is refused.</item>
    /// <item>In turn-based combat, a change needs this unit's own live turn and remaining movement that covers it. Each
    /// metre up or down spends a metre of movement. Movement is spent only for a change that was carried out; a refusal
    /// spends and changes nothing.</item>
    /// </list>
    /// An ordinary landing in turn-based combat is charged through a <see cref="DescentCharge"/> settled when Flight
    /// achieves the descent. Emergency release (the automatic landings and the API's release path) never goes through here
    /// and stays free.
    /// </summary>
    public static class CombatMovement
    {
        /// <summary>The movement, in seconds, an altitude change of this size costs at this speed.</summary>
        public static float CostSeconds(float metres, float speedMetresPerSecond) =>
            speedMetresPerSecond > 0f ? Math.Abs(metres) / speedMetresPerSecond : float.PositiveInfinity;

        /// <summary>Null when the change is allowed now; otherwise why it is refused.</summary>
        public static string Refusal(CombatMode mode, IMovementBudget budget, string unitId, float metres) =>
            TurnRefusal(mode, budget, unitId) ?? (mode == CombatMode.TurnBased ? Affordability(metres, budget.SpeedMetresPerSecond(unitId), budget.RemainingSeconds(unitId)) : null);

        /// <summary>
        /// The mode and turn part of <see cref="Refusal"/>: null out of combat, in real-time combat and on the unit's own turn.
        /// Sprint 16 (owner item 7): real-time combat has no turn budget; a change takes game time at its rates, as out of combat.
        /// </summary>
        public static string TurnRefusal(CombatMode mode, IMovementBudget budget, string unitId)
        {
            if (mode == CombatMode.OutOfCombat || mode == CombatMode.RealTime) return null;
            if (budget == null || !budget.IsActing(unitId)) return "in turn-based combat, altitude changes only on this character's own turn";
            return null;
        }

        /// <summary>
        /// Null when a change of <paramref name="metres"/> fits the movement left at this speed; otherwise the refusal. The
        /// turn and mode checks of <see cref="Refusal(CombatMode, IMovementBudget, string, float)"/> come first.
        /// </summary>
        public static string Affordability(float metres, float speedMetresPerSecond, float remainingSeconds) => Affordability(metres, speedMetresPerSecond, remainingSeconds, null);

        /// <summary>As 0.1.2's three-argument form, naming the height change apart from its cost (the maneuverability pilot's climbs).</summary>
        public static string Affordability(float metres, float speedMetresPerSecond, float remainingSeconds, float? altitudeMetres) =>
            Affordability(metres, speedMetresPerSecond, remainingSeconds, altitudeMetres, 1e-4f);

        internal static string Affordability(float metres, float speedMetresPerSecond, float remainingSeconds,
            float? altitudeMetres, float tolerance)
        {
            float cost = CostSeconds(metres, speedMetresPerSecond);
            if (cost <= remainingSeconds + tolerance) return null;
            // The altitude is the height change itself; the movement is what it costs (twice the rise for a climb under the
            // maneuverability pilot). They are the same number otherwise, as in 0.1.2.
            float altitude = Math.Abs(altitudeMetres ?? metres);
            return "not enough movement left: " + Feet(altitude) + " ft of altitude needs " + Feet(Math.Abs(metres)) + " ft of movement, "
                + Feet(Math.Max(0f, remainingSeconds) * speedMetresPerSecond) + " ft left";
        }

        /// <summary>
        /// Carries out an altitude change under the rule above. <paramref name="spent"/> is the movement charged, in seconds:
        /// non-zero only for a change carried out in turn-based combat.
        /// </summary>
        public static string Apply(CombatMode mode, IMovementBudget budget, string unitId, float metres, Func<string> change, out float spent) =>
            Apply(mode, budget, unitId, metres, change, out spent, out MovementReceipt _);

        /// <summary>
        /// <see cref="Apply(CombatMode, IMovementBudget, string, float, Func{string}, out float)"/> with its receipt: the
        /// speed and the movement left as they were read to decide the change, and what was charged. Whatever is told to
        /// the player about the cost comes from this receipt, never from a later reading of the unit (owner review of
        /// Sprint 06: the change itself, or what follows it, may alter the speed).
        /// </summary>
        public static string Apply(CombatMode mode, IMovementBudget budget, string unitId, float metres, Func<string> change, out float spent, out MovementReceipt receipt) =>
            Apply(mode, budget, unitId, metres, change, out spent, out receipt, null);

        /// <summary><see cref="Apply(CombatMode, IMovementBudget, string, float, Func{string}, out float, out MovementReceipt)"/> with the height change named apart from its cost in a refusal.</summary>
        public static string Apply(CombatMode mode, IMovementBudget budget, string unitId, float metres, Func<string> change, out float spent, out MovementReceipt receipt, float? altitudeMetres)
        {
            spent = 0f;
            receipt = default(MovementReceipt);
            string refusal = TurnRefusal(mode, budget, unitId);
            if (refusal != null) return refusal;
            // In turn-based combat the cost is decided once, from one reading of the speed and the movement left, and that
            // approved cost is what is spent (Codex round 2: a speed changed by the change itself must not alter the charge).
            float cost = 0f;
            float decidedSpeed = 0f, decidedRemaining = 0f;
            if (mode == CombatMode.TurnBased)
            {
                float speed = budget.SpeedMetresPerSecond(unitId);
                float remaining = budget.RemainingSeconds(unitId);
                refusal = Affordability(metres, speed, remaining, altitudeMetres);
                if (refusal != null) return refusal;
                cost = CostSeconds(metres, speed);
                decidedSpeed = speed;
                decidedRemaining = remaining;
            }

            string result = change();
            if (result == null && mode == CombatMode.TurnBased && Math.Abs(metres) > 0f)
            {
                spent = cost;
                budget.Spend(unitId, spent);
                receipt = new MovementReceipt(decidedSpeed, decidedRemaining, spent);
            }

            return result;
        }

        private static string Feet(float metres) => (metres / 0.3048f).ToString("0.#");
    }
}
