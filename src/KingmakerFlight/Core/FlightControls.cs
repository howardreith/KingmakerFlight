using System;

namespace KingmakerFlight.Core
{
    /// <summary>A player's flight request for one unit.</summary>
    public enum FlightCommand
    {
        /// <summary>Take off to the takeoff altitude (the minimum airborne height in the product) when grounded; otherwise climb one step.</summary>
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

        /// <summary>The unit's active, unsuppressed flight source (its Wings buff), or null.</summary>
        public string Source;

        /// <summary>
        /// A takeoff needs a flight source (the player's controls). False only under the developer override the native
        /// test scenarios of Sprints 01-02 use for a unit without wings.
        /// </summary>
        public bool SourceRequired;

        /// <summary>
        /// The game supplies two metres of movement per metre climbed with either source.
        /// Unspecified rates keep the generic control's unit price. Minimum takeoff is separate.
        /// </summary>
        public float AscentFactor;

        /// <summary>The climb cost factor in effect (at least 1).</summary>
        public float ClimbFactor => AscentFactor > 1f ? AscentFactor : 1f;

        /// <summary>
        /// Movement per metre of descent, from the flight's source (Sprint 13): 1 for the Wings, 0.5 for the Fly spell's
        /// double-speed descent. Zero (the default) means 1. It prices every voluntary descent and a turn-based landing.
        /// </summary>
        public float DescentFactor;

        /// <summary>
        /// Why the chosen source cannot carry the character off the ground now (Sprint 13: an overload on the Fly spell), or
        /// null: a takeoff is refused with it, nothing else is.
        /// </summary>
        public string TakeoffRefusal;

        /// <summary>
        /// Rate for the part of a higher takeoff above the minimum. Zero retains
        /// unit pricing for callers that have no separate climb component.
        /// </summary>
        public float TakeoffClimbFactor;

        /// <summary>The descent cost factor in effect (1 when unset).</summary>
        public float DescentShare => DescentFactor > 0f ? DescentFactor : 1f;

        /// <summary>
        /// The maneuverability pilot's check for a climb from the air (Sprint 07), or null when none applies: given the
        /// rise in metres, it returns null to let the climb go on, or why it does not (a confirmation still to come, a
        /// check that cannot be made, a failed check). It is asked only once the climb is otherwise possible (in range,
        /// affordable), so a roll is never spent on a climb refused for another reason; nothing is changed or charged
        /// when it refuses.
        /// </summary>
        public Func<float, string> PilotClimbGate;

        /// <summary>
        /// Why no movement at all is possible now under the maneuverability pilot (a five-foot step taken or its mode on), or
        /// null: a takeoff, climb or descent is refused with it; a landing never is.
        /// </summary>
        public string PilotMovementRefusal;

        // The game schedules voluntary changes on its clock. Immediate operations remain
        // available to recovery, archive restoration and the headless controller.
        public Func<IFlightBody, FlightQuote, ControlContext, ControlResult> BeginMotion;
        public float OutstandingMetres;

        /// <summary>
        /// Sprint 16 (owner item 10): the headroom over the flyer's own support, when known. A climb step stops at its cap
        /// instead of being refused by the clearance sweep.
        /// </summary>
        public Headroom Headroom;

        /// <summary>The combat situation these fields describe.</summary>
        public CombatMode Mode => !InCombat ? CombatMode.OutOfCombat : TurnBased ? CombatMode.TurnBased : CombatMode.RealTime;
    }

    /// <summary>The outcome of one command: null <see cref="Refusal"/> means it was carried out.</summary>
    public struct ControlResult
    {
        public ControlResult(string action, string refusal, float? altitude, float? altitudeBefore = null, float spentSeconds = 0f, CombatMode mode = CombatMode.OutOfCombat, bool pending = false, DescentCharge charge = null,
            MovementReceipt receipt = default(MovementReceipt))
        {
            Receipt = receipt;
            Action = action;
            Refusal = refusal;
            Altitude = altitude;
            AltitudeBefore = altitudeBefore;
            SpentSeconds = spentSeconds;
            Mode = mode;
            Pending = pending;
            Charge = charge;
        }

        /// <summary>
        /// Accepted but not finished: a landing whose carrier write or placement later frames complete. Distinct from a
        /// completed command; <see cref="SpentSeconds"/> then reports only what was charged so far.
        /// </summary>
        public bool Pending { get; }

        /// <summary>A turn-based landing's charge: it shows whether a pending landing was charged later, or not at all.</summary>
        public DescentCharge Charge { get; }

        /// <summary>The owned altitude before the command (null when grounded).</summary>
        public float? AltitudeBefore { get; }

        /// <summary>The movement this command charged, in seconds (turn-based combat only).</summary>
        public float SpentSeconds { get; }

        /// <summary>
        /// The charge with the speed and the movement left it was decided on (see <see cref="MovementReceipt"/>); not
        /// charged for a refusal, a free change, or a landing whose charge is still pending.
        /// </summary>
        public MovementReceipt Receipt { get; }

        /// <summary>The same outcome with part of its charge waived (an approved order's settlement).</summary>
        public ControlResult WithWaived(float waivedSeconds) =>
            new ControlResult(Action, Refusal, Altitude, AltitudeBefore, Math.Max(0f, SpentSeconds - waivedSeconds), Mode, Pending, Charge, Receipt.Less(waivedSeconds));

        /// <summary>The combat situation the command was decided in.</summary>
        public CombatMode Mode { get; }

        /// <summary>What was attempted: takeoff, altitude or land.</summary>
        public string Action { get; }

        public string Refusal { get; }

        /// <summary>The owned altitude after the command (null when grounded).</summary>
        public float? Altitude { get; }

        public bool Accepted => Refusal == null;

        public override string ToString() => Action + (Accepted ? Pending ? " pending" : " ok" : " refused: " + Refusal) + (Altitude.HasValue ? " at " + Altitude.Value.ToString("0.##") + " m" : "")
            + (SpentSeconds > 0f ? " (" + SpentSeconds.ToString("0.##") + " s of movement)" : "")
            + (Pending && Charge != null && Charge.State == DescentChargeState.Pending ? " (movement is charged when the descent completes)" : "");
    }

    /// <summary>
    /// What confirming a planned flight order would do now, and what it would cost: decided by the same rules, in the same
    /// order, as carrying it out (<see cref="FlightControls.Quote"/>, <see cref="FlightControls.ExecuteTo"/>). Nothing is
    /// changed by asking.
    /// </summary>
    public struct FlightQuote
    {
        /// <summary>What the order is: takeoff, altitude or land.</summary>
        public string Action;

        /// <summary>The owned altitude now (null when grounded).</summary>
        public float? From;

        /// <summary>The planned altitude (null for the ground).</summary>
        public float? To;

        /// <summary>The size of the height change, in metres.</summary>
        public float Metres;

        // Keep the split point in this quote so Stop can settle the actual rise.
        internal float MinimumTakeoff;

        /// <summary>The combat situation the quote was decided in.</summary>
        public CombatMode Mode;

        /// <summary>The order spends movement (turn-based combat, on the unit's own turn).</summary>
        public bool Charged;

        /// <summary>The movement the order spends, in seconds (0 when it is not charged).</summary>
        public float CostSeconds;

        /// <summary>The unit's movement left this turn, in seconds (0 when it is not charged).</summary>
        public float RemainingSeconds;

        /// <summary>The unit's movement speed, metres per second (0 when it is not charged).</summary>
        public float SpeedMetresPerSecond;

        /// <summary>Why the order would be refused now; null when it would be carried out.</summary>
        public string Refusal;

        public bool Allowed => Refusal == null;

        /// <summary>The movement the order spends, as walking distance in metres (one metre per metre of height).</summary>
        public float CostMetres => Charged ? CostSeconds * SpeedMetresPerSecond : 0f;

        /// <summary>The walking distance left this turn, in metres.</summary>
        public float RemainingMetres => Charged ? Math.Max(0f, RemainingSeconds) * SpeedMetresPerSecond : 0f;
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

        private const string EndedByAnotherEffect = FlightController.AnotherEffectEnded;

        /// <summary>The refusal of a takeoff without an active flight source.</summary>
        public const string NoSource = "no flight source: this character needs active wings or a Fly spell to fly";

        /// <summary>The flight source a held flight took off with (on the controller's own record), or null.</summary>
        public string SourceOf(string unitId) => Controller.Find(unitId)?.Source;

        public ControlResult Execute(IFlightBody body, FlightCommand command, ControlContext context)
        {
            if (body == null) return new ControlResult(Name(command, false), "no unit selected", null);
            bool airborne = Controller.IsAirborne(body.Id);
            string action = Name(command, airborne);
            float? current = Controller.OwnedAltitude(body.Id);
            CombatMode mode = context.Mode;
            ControlResult Result(string refusal, float spent = 0f) => new ControlResult(action, refusal, Controller.OwnedAltitude(body.Id), current, spent, mode);

            if (command == FlightCommand.Land)
            {
                if (!airborne)
                {
                    // A remaining record is either a landing Flight is still finishing, or a unit another writer took over
                    // (observed by the setter hook, relinquished on the next tick): nothing is written in either case.
                    FlightRecord remaining = Controller.Find(body.Id);
                    if (remaining == null) return Result("the unit is not flying");
                    if (remaining.ForeignWriteSeen.HasValue) return Result(EndedByAnotherEffect);
                    return Result("the unit's landing is still finishing");
                }
                if (context.BeginMotion != null) return Begin(body, null, context);

                // Out of combat and in real-time combat landing only restores, and is free. In turn-based combat it is a
                // descent on the unit's own turn, paid from its movement. The charge goes with the landing and is settled
                // exactly once, against this turn only, when Flight's restore write puts the ground value in the carrier:
                // now, or on a later frame after a write that threw. A prevented descent cancels it.
                // Issued from inside another Flight operation (another writer's hook): refused, never reported as pending.
                if (Controller.Busy) return Result(FlightController.NestedCommand);
                DescentCharge charge = null;
                float landingSpeed = 0f, landingRemaining = 0f;
                if (mode == CombatMode.TurnBased)
                {
                    string unaffordable = CombatMovement.TurnRefusal(mode, context.Budget, body.Id);
                    if (unaffordable != null) return Result(unaffordable);
                    // One reading of the speed and of the movement left decides affordability and the charge (Codex round 2),
                    // and is what the landing's receipt reports (owner review of Sprint 06).
                    float speed = context.Budget.SpeedMetresPerSecond(body.Id);
                    float remaining = context.Budget.RemainingSeconds(body.Id);
                    // The descent to the ground at the source's rate (the Fly spell descends at double speed: half the drop).
                    float drop = current.Value * context.DescentShare;
                    unaffordable = CombatMovement.Affordability(drop, speed, remaining, current.Value);
                    if (unaffordable != null) return Result(unaffordable);
                    charge = new DescentCharge(context.Budget, body.Id, CombatMovement.CostSeconds(drop, speed));
                    landingSpeed = speed;
                    landingRemaining = remaining;
                }

                // Charged: what was spent, on the readings above. Still finishing: what it will be charged when it completes.
                MovementReceipt Receipt(float seconds) =>
                    seconds > 0f ? new MovementReceipt(landingSpeed, landingRemaining, seconds)
                    : charge != null && charge.State == DescentChargeState.Pending ? new MovementReceipt(landingSpeed, landingRemaining, 0f, charge.Seconds)
                    : default(MovementReceipt);

                FlightRecord landing = Controller.Find(body.Id);
                bool done = Controller.Land(body, charge, out string freeRelease);
                // The source had ended, or Flight was disabled: the landing is a free release (finishing now or on later
                // frames), never reported as a charged or pending paid landing.
                if (freeRelease != null)
                {
                    charge?.Cancel();
                    return new ControlResult(action, freeRelease, Controller.OwnedAltitude(body.Id), current, 0f, mode, false, charge);
                }

                float spent = charge?.SpentSeconds ?? 0f;
                if (done) return new ControlResult(action, null, Controller.OwnedAltitude(body.Id), current, spent, mode, false, charge, Receipt(spent));
                // Not restored by Flight: either the landing is still finishing (the record stays and later frames finish
                // it; reported as pending, not as done) or another writer had taken the unit's height, which is left as it
                // is and ends Flight's control.
                FlightRecord pending = Controller.Find(body.Id);
                if (pending != null) return new ControlResult(action, null, pending.Altitude, current, spent, mode, true, charge, Receipt(spent));
                // The record finished on a release pass queued during this landing (Codex round 8): reported by how that pass
                // ended (Codex round 9), not by the charge. Restored by Flight: the landing completed (and was paid if the
                // restore took effect on this turn). Yielded to another writer: another effect, with any movement already
                // spent reported as spent.
                spent = charge?.SpentSeconds ?? 0f;
                if (landing != null && landing.RestoredByFlight == true) return new ControlResult(action, null, null, current, spent, mode, false, charge, Receipt(spent));
                return new ControlResult(action, EndedByAnotherEffect, null, current, spent, mode, false, charge, Receipt(spent));
            }

            if (!context.PartyControllable) return Result(NotControllable);

            if (!airborne)
            {
                if (command == FlightCommand.Descend) return Result("the unit is not flying");
                return ChangeTo(body, TakeoffAltitude, context);
            }

            float maximum = context.Headroom.Limits(Controller.Limits).Maximum;
            float target = command == FlightCommand.Ascend
                ? Math.Min(current.Value + Step, maximum)
                : Math.Max(current.Value - Step, Controller.Limits.Minimum);
            if (command == FlightCommand.Ascend && target <= current.Value)
            {
                return Result(maximum < Controller.Limits.Maximum
                    ? "already at the " + context.Headroom.Reason + " (" + maximum.ToString("0.00") + " m)"
                    : "already at the maximum altitude");
            }
            if (target == current.Value) return Result("already at the minimum altitude; land instead");

            return ChangeTo(body, target, context);
        }

        /// <summary>The refusal for a unit outside this build's support boundary.</summary>
        public const string NotControllable = "only controllable party members can fly in this build";

        /// <summary>
        /// Carries out a planned order: take off to, or move to, the altitude <paramref name="target"/>; null lands. The
        /// same rules as the step commands, and as <see cref="Quote"/>, decide it.
        /// </summary>
        public ControlResult ExecuteTo(IFlightBody body, float? target, ControlContext context)
        {
            if (!target.HasValue) return Execute(body, FlightCommand.Land, context);
            if (body == null) return new ControlResult("takeoff", "no unit selected", null);
            if (!context.PartyControllable)
            {
                float? now = Controller.OwnedAltitude(body.Id);
                return new ControlResult(now.HasValue ? "altitude" : "takeoff", NotControllable, now, now, 0f, context.Mode);
            }

            return ChangeTo(body, target.Value, context);
        }

        private ControlResult Begin(IFlightBody body, float? target, ControlContext context)
        {
            FlightQuote quote = Quote(body, target, context);
            if (!quote.Allowed)
                return new ControlResult(quote.Action, quote.Refusal, quote.From, quote.From, 0f, quote.Mode);
            return context.BeginMotion(body, quote, context);
        }

        /// <summary>A takeoff to, or an altitude change to, <paramref name="target"/> for a controllable unit.</summary>
        private ControlResult ChangeTo(IFlightBody body, float target, ControlContext context)
        {
            if (context.BeginMotion != null) return Begin(body, target, context);
            float? current = Controller.OwnedAltitude(body.Id);
            CombatMode mode = context.Mode;
            string action = current.HasValue ? "altitude" : "takeoff";
            ControlResult Result(string refusal, float spent = 0f, MovementReceipt receipt = default(MovementReceipt)) =>
                new ControlResult(action, refusal, Controller.OwnedAltitude(body.Id), current, spent, mode, false, null, receipt);
            if (context.PilotMovementRefusal != null) return Result(context.PilotMovementRefusal);
            if (!current.HasValue)
            {
                if (context.SourceRequired && context.Source == null) return Result(NoSource);
                if (context.TakeoffRefusal != null) return Result(context.TakeoffRefusal);
                // Above the minimum height a takeoff on the Fly spell is also a climb: under the pilot it meets the climb's rules
                // (its check, DC 20 for a vertical climb, and a failure's block), after the controller's own read-only check,
                // before any charge (Codex R2-F3). The minimum takeoff never rolls, and a takeoff on Wings keeps its own rules
                // (Codex R3-F2): the spell is the source exactly when its takeoff climb factor is set.
                Func<float, string> takeoffGate = target > TakeoffAltitude && context.TakeoffClimbFactor > 0f ? context.PilotClimbGate : null;
                string refusal = CombatMovement.Apply(mode, context.Budget, body.Id, TakeoffMetres(target, context), () =>
                {
                    if (takeoffGate != null)
                    {
                        string pre = Controller.TakeOffPrecheck(body, target, context.Source);
                        if (pre != null) return pre;
                        string refused = takeoffGate(target - TakeoffAltitude);
                        if (refused != null) return refused;
                    }

                    return Controller.TryTakeOff(body, target, context.Source);
                }, out float takeoffSpent, out MovementReceipt takeoffReceipt, target);
                return Result(refusal, takeoffSpent, takeoffReceipt);
            }

            if (target == current.Value) return Result(AlreadyAt(target));
            // Apply the chosen source's rate once.
            float charged = target > current.Value ? (target - current.Value) * context.ClimbFactor : (target - current.Value) * context.DescentShare;
            Func<float, string> gate = target > current.Value ? context.PilotClimbGate : null;
            float rise = target - current.Value;
            string change = CombatMovement.Apply(mode, context.Budget, body.Id, charged, () =>
            {
                if (gate != null)
                {
                    // In range first (the controller's own read-only check), then the pilot's check: a roll is never spent
                    // on a climb that would be refused for another reason.
                    string pre = Controller.AltitudePrecheck(body, target);
                    if (pre != null) return pre;
                    string refused = gate(rise);
                    if (refused != null) return refused;
                }

                return Controller.TrySetAltitude(body, target);
            }, out float stepSpent, out MovementReceipt stepReceipt, target - current.Value);
            return Result(change, stepSpent, stepReceipt);
        }

        private static string AlreadyAt(float altitude) => "already flying at " + altitude.ToString("0.0") + " m";

        /// <summary>The movement a takeoff to <paramref name="target"/> costs (see <see cref="ControlContext.TakeoffClimbFactor"/>).</summary>
        private float TakeoffMetres(float target, ControlContext context) =>
            context.TakeoffClimbFactor <= 0f || target <= TakeoffAltitude ? target : TakeoffAltitude + (target - TakeoffAltitude) * context.TakeoffClimbFactor;

        /// <summary>
        /// What <see cref="ExecuteTo"/> would do with <paramref name="target"/> now (null lands), and what it would cost,
        /// without changing anything. The refusals and their order are those of the command itself; the controller's own
        /// checks are made from reads (<see cref="FlightController.TakeOffPrecheck"/>,
        /// <see cref="FlightController.AltitudePrecheck"/>), so only a change between the quote and the command can refuse
        /// a quoted order.
        /// </summary>
        public FlightQuote Quote(IFlightBody body, float? target, ControlContext context)
        {
            float? current = body == null ? null : Controller.OwnedAltitude(body.Id);
            var quote = new FlightQuote
            {
                Action = !target.HasValue ? "land" : current.HasValue ? "altitude" : "takeoff",
                From = current,
                To = target,
                Mode = context.Mode,
                MinimumTakeoff = TakeoffAltitude,
            };
            if (body == null)
            {
                quote.Refusal = "no unit selected";
                return quote;
            }

            quote.Metres = !target.HasValue ? current.GetValueOrDefault() : current.HasValue ? Math.Abs(target.Value - current.Value) : TakeoffMetres(target.Value, context);
            // Higher takeoff quotes already include their climb above the minimum.
            if (target.HasValue && current.HasValue && target.Value > current.Value) quote.Metres *= context.ClimbFactor;
            else if (current.HasValue && (!target.HasValue || target.Value < current.Value)) quote.Metres *= context.DescentShare;
            // The command's earlier refusals come first, before any budget is read.
            // Under the pilot after a five-foot step no height change is offered (a landing still is).
            string early = !target.HasValue ? LandRefusal(body, current) : context.PilotMovementRefusal ?? ChangeRefusal(current, target.Value, context);
            if (early != null)
            {
                quote.Refusal = early;
                return quote;
            }

            // The movement rule (a landing is charged only in turn-based combat), affordability and the cost shown from one
            // reading of the budget.
            string movement = null;
            if (target.HasValue || context.Mode == CombatMode.TurnBased)
            {
                if (context.Mode == CombatMode.TurnBased && context.Budget != null && context.Budget.IsActing(body.Id))
                {
                    quote.Charged = true;
                    quote.SpeedMetresPerSecond = context.Budget.SpeedMetresPerSecond(body.Id);
                    float outstanding = quote.SpeedMetresPerSecond > 0f ? context.OutstandingMetres / quote.SpeedMetresPerSecond : 0f;
                    quote.RemainingSeconds = Math.Max(0f, context.Budget.RemainingSeconds(body.Id) - outstanding);
                    quote.CostSeconds = CombatMovement.CostSeconds(quote.Metres, quote.SpeedMetresPerSecond);
                    movement = CombatMovement.Affordability(quote.Metres, quote.SpeedMetresPerSecond, quote.RemainingSeconds,
                        !target.HasValue ? current : current.HasValue ? target.Value - current.Value : target.Value,
                        VerticalMotion.BalanceTolerance);
                }
                else
                {
                    movement = CombatMovement.Refusal(context.Mode, context.Budget, body.Id, quote.Metres);
                }
            }

            quote.Refusal = movement
                ?? (!target.HasValue ? Controller.LandPrecheck(body)
                    : current.HasValue ? Controller.AltitudePrecheck(body, target.Value)
                    : Controller.TakeOffPrecheck(body, target.Value, context.Source));
            return quote;
        }

        private string LandRefusal(IFlightBody body, float? current)
        {
            if (!current.HasValue)
            {
                FlightRecord remaining = Controller.Find(body.Id);
                if (remaining == null) return "the unit is not flying";
                if (remaining.ForeignWriteSeen.HasValue) return EndedByAnotherEffect;
                return "the unit's landing is still finishing";
            }

            return Controller.Busy ? FlightController.NestedCommand : null;
        }

        private static string ChangeRefusal(float? current, float target, ControlContext context)
        {
            if (!context.PartyControllable) return NotControllable;
            if (!current.HasValue) return context.SourceRequired && context.Source == null ? NoSource : context.TakeoffRefusal;
            return target == current.Value ? AlreadyAt(target) : null;
        }

        /// <summary>
        /// The defined outcome of losing the flight source (Sprint 03), run before the controller's per-frame upkeep. For
        /// every held record that took off on a source, <paramref name="sourceActive"/> is asked whether that exact source
        /// (the one recorded at takeoff, not any other Wings the unit may also have) is still active; when it is not, or
        /// cannot be confirmed, <see cref="FlightController.OnSourceLost"/> releases the flight or turns its pending
        /// landing into a free SourceLost release. Returns the releases still pending.
        /// </summary>
        public int OnSourceCheck(Func<string, string, bool> sourceActive)
        {
            int pending = 0;
            foreach (FlightRecord record in new System.Collections.Generic.List<FlightRecord>(Controller.Owned))
            {
                string source = record.Source;
                if (source == null || record.ForeignWriteSeen.HasValue) continue;
                bool active;
                try { active = sourceActive != null && sourceActive(record.Body.Id, source); }
                catch (Exception) { active = false; } // the source cannot be confirmed: flight cannot continue on it
                if (active) continue;
                if (Controller.OnSourceLost(record.Body.Id, record.Serial)) pending++;
            }

            return pending;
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
