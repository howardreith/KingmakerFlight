using System;

namespace KingmakerFlight.Core
{
    /// <summary>A player's flight request for one unit.</summary>
    public enum FlightCommand
    {
        /// <summary>Take off to the default altitude when grounded; otherwise climb one step.</summary>
        Ascend,

        /// <summary>Descend one step, never below the minimum altitude (landing is its own command).</summary>
        Descend,

        /// <summary>Return to the ground.</summary>
        Land,
    }

    /// <summary>What the game reports about a unit when a command arrives (no game types).</summary>
    public struct ControlContext
    {
        /// <summary>The unit is a controllable member of the player's party.</summary>
        public bool PartyControllable;

        /// <summary>The party is in combat.</summary>
        public bool InCombat;

        /// <summary>Combat runs in the game's native turn-based mode (the supported combat mode).</summary>
        public bool TurnBased;

        /// <summary>The acting unit's movement budget in turn-based combat; null outside it (no cost applies).</summary>
        public IMovementBudget Budget;
    }

    /// <summary>The outcome of one command: null <see cref="Refusal"/> means it was carried out.</summary>
    public struct ControlResult
    {
        public ControlResult(string action, string refusal, float? altitude)
        {
            Action = action;
            Refusal = refusal;
            Altitude = altitude;
        }

        /// <summary>What was attempted: takeoff, altitude or land.</summary>
        public string Action { get; }

        public string Refusal { get; }

        /// <summary>The owned altitude after the command (null when grounded).</summary>
        public float? Altitude { get; }

        public bool Accepted => Refusal == null;

        public override string ToString() => Action + (Accepted ? " ok" : " refused: " + Refusal) + (Altitude.HasValue ? " at " + Altitude.Value.ToString("0.##") + " m" : "");
    }

    /// <summary>
    /// The Sprint 1 flight controls: take off, step altitude up and down, land. Every change goes through the single
    /// <see cref="FlightController"/>, so its ownership and restoration rules apply unchanged. Support boundary of this
    /// build: controllable party members; the supported combat mode is the game's native turn-based combat, where flyers
    /// stay airborne. A unit flying when real-time combat starts is landed (<see cref="OnCombatStarted"/>), and so is every
    /// flyer when combat switches from turn-based to real time (<see cref="OnCombatModeChanged"/>).
    /// Movement while airborne uses the native move order, which keeps the unit at its carrier height over the ground route.
    /// </summary>
    public sealed class FlightControls
    {
        public FlightControls(FlightController controller, float takeoffAltitude, float step)
        {
            Controller = controller ?? throw new ArgumentNullException(nameof(controller));
            if (!controller.Limits.Contains(takeoffAltitude)) throw new ArgumentOutOfRangeException(nameof(takeoffAltitude), "The takeoff altitude must be within the controller's limits.");
            if (!(step > 0f)) throw new ArgumentOutOfRangeException(nameof(step), "The altitude step must be positive.");
            TakeoffAltitude = takeoffAltitude;
            Step = step;
        }

        public FlightController Controller { get; }

        public float TakeoffAltitude { get; }

        public float Step { get; }

        private const string EndedByAnotherEffect = "another effect holds the unit's height; flight control has ended";

        public ControlResult Execute(IFlightBody body, FlightCommand command, ControlContext context)
        {
            if (body == null) return new ControlResult(Name(command, false), "no unit selected", null);
            bool airborne = Controller.IsAirborne(body.Id);
            string action = Name(command, airborne);
            float? current = Controller.OwnedAltitude(body.Id);

            if (command == FlightCommand.Land)
            {
                // Landing is always allowed for an owned unit, whatever the context: it only restores.
                if (!airborne)
                {
                    // A remaining record is either a landing Flight is still finishing, or a unit another writer took over
                    // (observed by the setter hook, relinquished on the next tick): nothing is written in either case.
                    FlightRecord remaining = Controller.Find(body.Id);
                    if (remaining == null) return new ControlResult(action, "the unit is not flying", null);
                    if (remaining.ForeignWriteSeen.HasValue) return new ControlResult(action, EndedByAnotherEffect, null);
                    return new ControlResult(action, "the unit's landing is still finishing", null);
                }

                // In turn-based combat landing is a descent: on the unit's own turn, paid from its movement.
                IMovementBudget landingBudget = context.InCombat ? context.Budget : null;
                string unaffordable = CombatMovement.Refusal(landingBudget, body.Id, current ?? 0f);
                if (unaffordable != null) return new ControlResult(action, unaffordable, current);
                bool done = Controller.Land(body);
                if (landingBudget != null && (done || Controller.Find(body.Id) != null)) landingBudget.Spend(body.Id, CombatMovement.CostSeconds(current ?? 0f, landingBudget.SpeedMetresPerSecond(body.Id)));
                if (done) return new ControlResult(action, null, null);
                // Not restored by Flight: either the landing is still finishing (the record stays and later frames finish
                // it) or another writer had taken the unit's height, which is left as it is and ends Flight's control.
                if (Controller.Find(body.Id) != null) return new ControlResult(action, null, Controller.Find(body.Id).Altitude);
                return new ControlResult(action, EndedByAnotherEffect, null);
            }

            if (!context.PartyControllable) return new ControlResult(action, "only controllable party members can fly in this build", current);
            if (context.InCombat && !context.TurnBased) return new ControlResult(action, "flight in combat needs the game's turn-based mode in this build", current);
            IMovementBudget budget = context.InCombat ? context.Budget : null;

            if (!airborne)
            {
                if (command == FlightCommand.Descend) return new ControlResult(action, "the unit is not flying", null);
                string refusal = CombatMovement.Apply(budget, body.Id, TakeoffAltitude, () => Controller.TryTakeOff(body, TakeoffAltitude));
                return new ControlResult(action, refusal, Controller.OwnedAltitude(body.Id));
            }

            float target = command == FlightCommand.Ascend
                ? Math.Min(current.Value + Step, Controller.Limits.Maximum)
                : Math.Max(current.Value - Step, Controller.Limits.Minimum);
            if (target == current.Value)
            {
                string limit = command == FlightCommand.Ascend ? "already at the maximum altitude" : "already at the minimum altitude; land instead";
                return new ControlResult(action, limit, current);
            }

            string change = CombatMovement.Apply(budget, body.Id, target - current.Value, () => Controller.TrySetAltitude(body, target));
            return new ControlResult(action, change, Controller.OwnedAltitude(body.Id));
        }

        /// <summary>The defined combat outcome of this build: every airborne unit is landed. Returns pending landings.</summary>
        public int OnCombatStarted(bool turnBased) => turnBased ? 0 : Controller.ReleaseAll(ReleaseReason.CombatStarted);

        /// <summary>
        /// The defined outcome of switching combat mode while flying: switching to real time during combat lands every
        /// airborne unit (real-time combat is outside this build's support); switching to turn-based changes nothing.
        /// Returns pending landings.
        /// </summary>
        public int OnCombatModeChanged(bool turnBased, bool inCombat) => !turnBased && inCombat ? Controller.ReleaseAll(ReleaseReason.CombatModeChanged) : 0;

        private static string Name(FlightCommand command, bool airborne) =>
            command == FlightCommand.Land ? "land" : command == FlightCommand.Ascend && !airborne ? "takeoff" : "altitude";
    }
}
