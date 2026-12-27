using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// A planned height for the one unit the flight panel shows: chosen first, inspected (its quote shows what it would
    /// cost), then confirmed or cancelled. Choosing and cancelling change nothing in the game. A plan belongs to its unit
    /// and to the altitude it was made at: another unit, or any change to the unit's owned altitude (another command, a
    /// landing, a release), discards it.
    /// </summary>
    public sealed class FlightPlan
    {
        public FlightPlan(AltitudeLimits limits, float takeoffAltitude, float step)
        {
            if (!limits.Contains(takeoffAltitude)) throw new ArgumentOutOfRangeException(nameof(takeoffAltitude), "The takeoff altitude must be within the limits.");
            if (!(step > 0f)) throw new ArgumentOutOfRangeException(nameof(step), "The step must be positive.");
            Limits = limits;
            TakeoffAltitude = takeoffAltitude;
            Step = step;
        }

        public AltitudeLimits Limits { get; }

        public float TakeoffAltitude { get; }

        public float Step { get; }

        /// <summary>The unit the plan is for (null before the panel shows one).</summary>
        public string UnitId { get; private set; }

        /// <summary>The planned altitude; null when nothing is planned.</summary>
        public float? Target { get; private set; }

        /// <summary>The unit's owned altitude when the plan was made (null when grounded).</summary>
        public float? Basis { get; private set; }

        public bool Pending => Target.HasValue;

        /// <summary>
        /// Follows the unit the panel shows. A different unit, or a change in the unit's owned altitude since the plan
        /// was made, discards the plan. Returns true when a plan was discarded.
        /// </summary>
        public bool Follow(string unitId, float? owned)
        {
            bool discarded = false;
            if (!string.Equals(unitId, UnitId, StringComparison.Ordinal) || !Same(owned, Basis))
            {
                discarded = Target.HasValue;
                Target = null;
            }

            UnitId = unitId;
            Basis = owned;
            return discarded;
        }

        /// <summary>
        /// Plans one step higher: in the air, one step above the plan (or the current altitude), up to the maximum. From
        /// the ground the only plan is the takeoff, to the takeoff altitude: raising it again changes nothing, so a
        /// takeoff is never planned straight to a higher altitude (charter 1.2: activating flight raises the character
        /// only to the minimum airborne height; the climb is its own order afterwards). Returns true when the plan changed.
        /// </summary>
        public bool Raise()
        {
            float next = !Basis.HasValue ? TakeoffAltitude : (Target ?? Basis.Value) + Step;
            return Set(Math.Min(next, Limits.Maximum));
        }

        /// <summary>
        /// Plans one step lower, down to the minimum altitude (landing is its own order). On the ground with nothing
        /// planned there is nothing lower. Returns true when the plan changed.
        /// </summary>
        public bool Lower()
        {
            if (!Target.HasValue && !Basis.HasValue) return false;
            float from = Target ?? Basis.Value;
            return Set(Math.Max(from - Step, Limits.Minimum));
        }

        /// <summary>Discards the plan; nothing in the game changes. Returns true when there was one.</summary>
        public bool Cancel()
        {
            bool had = Target.HasValue;
            Target = null;
            return had;
        }

        private bool Set(float next)
        {
            float? before = Target;
            // Planning the altitude the unit already holds is no plan at all.
            Target = Basis.HasValue && next == Basis.Value ? (float?)null : next;
            return !Same(before, Target);
        }

        private static bool Same(float? a, float? b) => a.HasValue == b.HasValue && (!a.HasValue || a.Value == b.Value);
    }

    /// <summary>
    /// What the flight panel showed for one button: the character, its owned altitude, the planned altitude, and the
    /// order and cost lines that button acts on. A mouse press records it, and the click that ends the press acts only if
    /// the panel still shows the same: between press and release the panel refreshes, so a held click could otherwise
    /// land another character, or spend a different amount of movement, than the one it was pressed on (Pro S04-9-F1).
    /// </summary>
    public sealed class PanelView
    {
        public PanelView(string unitId, float? altitude, float? planned, string quote, string terms = null, string situation = null)
        {
            UnitId = unitId;
            Altitude = altitude;
            Planned = planned;
            Quote = quote ?? "";
            Terms = terms;
            Situation = situation;
        }

        /// <summary>
        /// The character's command and combat-mode epochs when shown (Sprint 18, Codex R2), or null when not read: a command,
        /// a replacing order or a mode change between press and release is a change though everything shown is the same.
        /// </summary>
        public string Situation { get; }

        /// <summary>The order's terms when shown (speed, source, flight, turn: Sprint 13), or null when not read.</summary>
        public string Terms { get; }

        public string UnitId { get; }

        public float? Altitude { get; }

        public float? Planned { get; }

        /// <summary>The order and cost text the button acts on, as shown.</summary>
        public string Quote { get; }

        /// <summary>
        /// Why a click released on <paramref name="released"/> must not act on a press made on <paramref name="pressed"/>,
        /// or null when the panel shows the same order. Nothing is compared approximately: any change is a reason.
        /// </summary>
        public static string Changed(PanelView pressed, PanelView released)
        {
            if (pressed == null || released == null) return "the panel changed";
            if (!string.Equals(pressed.UnitId, released.UnitId, StringComparison.Ordinal)) return "the selection changed";
            if (!Same(pressed.Altitude, released.Altitude)) return "the character's height changed";
            if (!Same(pressed.Planned, released.Planned)) return "the planned order changed";
            if (!string.Equals(pressed.Quote, released.Quote, StringComparison.Ordinal)) return "the cost shown changed";
            if (!string.Equals(pressed.Terms, released.Terms, StringComparison.Ordinal)) return "the order's speed, source or turn changed";
            if (!string.Equals(pressed.Situation, released.Situation, StringComparison.Ordinal)) return "another order or combat mode began";
            return null;
        }

        private static bool Same(float? a, float? b) => a.HasValue == b.HasValue && (!a.HasValue || a.Value == b.Value);
    }

    /// <summary>
    /// Where the flight panel is shown (Sprint 06, charter 1.2). Ordinary mouse-and-keyboard play has no panel: the
    /// character's Wings icon takes off and lands, Ctrl with the mouse chooses a destination and a height, and PageUp,
    /// PageDown and End remain as keys; their quotes and refusals reach the player through the icon's hint, the aerial
    /// preview's label and Flight's messages. On a controller the panel is flight mode's own overlay and nothing else
    /// (owner review of Sprint 06): it is shown only while gamepad flight mode is open (its buttons are then the
    /// gamepad's flight actions and its hint line names them), and goes away in the call that closes the mode. With the
    /// mode closed, the controller's game shows one compact line in Flight's readout that says how to open it
    /// (<see cref="GamepadHints.Closed"/>), never the panel. A diagnostic option, off by default, shows the panel
    /// whatever the input. Showing or hiding it never changes a flight: it only stops offering its buttons, and a hidden
    /// panel keeps no plan.
    /// </summary>
    public static class PanelDisplay
    {
        /// <summary>
        /// Whether the full panel is shown. <paramref name="flightModeOpen"/> is gamepad flight mode being open, not the
        /// game merely being in its gamepad mode.
        /// </summary>
        public static bool Shown(bool flightModeOpen, bool diagnosticPanel) => flightModeOpen || diagnosticPanel;

        /// <summary>The diagnostic option's label in the mod manager.</summary>
        public const string DiagnosticLabel = "Show the diagnostic flight panel with mouse and keyboard (off by default: normal play uses the Wings icon, Ctrl + mouse, and PageUp / PageDown / End)";
    }

    /// <summary>The flight panel's wording (no game types), shared by the mouse panel and the gamepad hints.</summary>
    public static class FlightPanelText
    {
        /// <summary>Metres as the game shows distance, in feet.</summary>
        /// <summary>Metres in one foot (the exact international foot): distances are kept in metres and shown in feet.</summary>
        public const float MetresPerFoot = 0.3048f;

        public static string Feet(float metres) => (metres / MetresPerFoot).ToString("0.#") + " ft";

        /// <summary>A blueprint name made readable: "BuffWingsDraconicRed" becomes "Wings Draconic Red".</summary>
        public static string Readable(string blueprintName)
        {
            if (string.IsNullOrEmpty(blueprintName)) return "Wings";
            string name = blueprintName.StartsWith("Buff", StringComparison.Ordinal) ? blueprintName.Substring(4) : blueprintName;
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) text.Append(' ');
                text.Append(name[i]);
            }

            return text.Length == 0 ? "Wings" : text.ToString();
        }

        /// <summary>A height as the panel shows it: metres with feet.</summary>
        public static string Height(float? metres) => metres.HasValue ? metres.Value.ToString("0.0") + " m" : "ground";

        /// <summary>The order line: what confirming the plan does.</summary>
        public static string Order(FlightQuote quote) =>
            quote.Action == "land" ? "Land from " + Height(quote.From)
            : quote.Action == "takeoff" ? "Take off to " + Height(quote.To)
            : (quote.To > quote.From ? "Climb" : "Descend") + " to " + Height(quote.To);

        /// <summary>
        /// A carried-out order's message with what it spent, for the controls that show no quote beforehand (the keys):
        /// "flying at 0.5 m (1.6 ft of movement spent; 38.4 ft left this turn)." Unchanged when nothing was spent.
        /// </summary>
        public static string WithSpent(string message, float spentMetres, float remainingMetres)
        {
            if (string.IsNullOrEmpty(message) || !(spentMetres > 0f)) return message;
            string body = message.EndsWith(".", StringComparison.Ordinal) ? message.Substring(0, message.Length - 1) : message;
            return body + " (" + Feet(spentMetres) + " of movement spent; " + Feet(Math.Max(0f, remainingMetres)) + " left this turn).";
        }

        /// <summary>What a command did, as the keys and the aim report it (no cost).</summary>
        public static string Describe(ControlResult result)
        {
            if (!result.Accepted) return "cannot " + (result.Action == "altitude" ? "change altitude" : result.Action) + ": " + result.Refusal + ".";
            if (result.Action == "land") return result.Pending ? "landing..." : "landed.";
            if (result.Pending) return result.Action == "takeoff" ? "taking off..." : "changing altitude...";
            return "flying at " + result.Altitude.GetValueOrDefault().ToString("0.0") + " m.";
        }

        /// <summary>
        /// The message a flight key shows for its command: what it did and, in turn-based combat, what it cost. The cost is
        /// the command's own receipt (<see cref="MovementReceipt"/>: the speed and the movement left it was decided on),
        /// never a reading of the unit after the command. Whatever was charged is said, also for an outcome that is not a
        /// completed order (a landing another effect took over after its descent was paid); a landing still finishing
        /// says what it will be charged.
        /// </summary>
        public static string KeyMessage(ControlResult result)
        {
            string text = Describe(result);
            MovementReceipt receipt = result.Receipt;
            if (receipt.Charged) return WithSpent(text, receipt.SpentMetres, receipt.RemainingMetres);
            if (!receipt.Due) return text;
            string body = text.EndsWith("...", StringComparison.Ordinal) ? text : text.EndsWith(".", StringComparison.Ordinal) ? text.Substring(0, text.Length - 1) : text;
            return body + " (" + Feet(receipt.DueMetres) + " of movement is spent when it completes this turn).";
        }

        /// <summary>A timed key command reports only what its own motion actually earned.</summary>
        public static string KeyMessage(VerticalMotion motion)
        {
            string text = motion.Reason == "arrived"
                ? (motion.Landing ? "landed." : "flying at " + Height(motion.Height) + ".")
                : (motion.Reason == "transferred" ? "flight interrupted" : motion.Reason) + ".";
            if (!(motion.SpentMetres > 0f)) return text;
            float? remaining = motion.RemainingMetres;
            return remaining.HasValue ? WithSpent(text, motion.SpentMetres, remaining.Value)
                : text.TrimEnd('.') + " (" + Feet(motion.SpentMetres) + " of movement spent).";
        }

        /// <summary>The cost line: what the order spends, or why it would be refused.</summary>
        public static string Cost(FlightQuote quote)
        {
            if (!quote.Allowed) return "Refused: " + quote.Refusal + ".";
            if (quote.Mode == CombatMode.OutOfCombat) return "Free out of combat.";
            if (!quote.Charged) return "No movement cost.";
            return "Costs " + Feet(quote.CostMetres) + " of movement; " + Feet(quote.RemainingMetres) + " left this turn.";
        }
    }
}
