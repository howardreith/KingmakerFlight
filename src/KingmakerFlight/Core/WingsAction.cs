namespace KingmakerFlight.Core
{
    /// <summary>What a click on a recognized Wings action does (Sprint 05, the action bar's Wings icon).</summary>
    public enum WingsClick
    {
        /// <summary>Flight does not handle the click: the game's own toggle runs (Flight disabled, or not the player's character).</summary>
        Native,

        /// <summary>A takeoff or landing is already under way for this character: nothing new is ordered.</summary>
        Busy,

        /// <summary>Refused with a reason; nothing changes.</summary>
        Refuse,

        /// <summary>Grounded with active Wings: a validated takeoff to the minimum airborne height.</summary>
        TakeOff,

        /// <summary>Grounded with the Wings toggled off: turn the Wings on, then take off once Flight recognizes them.</summary>
        ActivateThenTakeOff,

        /// <summary>Airborne: a voluntary landing at the quoted cost (the Wings stay on).</summary>
        Land,
    }

    public enum WingsActivation { Wait, Keep, RollBack }

    /// <summary>Owns just the interval from enabling Wings to submitting the launch.</summary>
    public sealed class WingsLaunch
    {
        private object commands;
        public WingsLaunch(object commands) { this.commands = commands; }

        // Prediction temporarily swaps the character's list. Only the original
        // list can cancel this request or claim its one submission.
        /// <summary>Whether this request still belongs to the list (read only; Sprint 21's interruption observer).</summary>
        public bool Concerns(object list) => commands != null && ReferenceEquals(commands, list);

        public bool Claim(object list)
        {
            if (commands == null || !ReferenceEquals(commands, list)) return false;
            commands = null;
            return true;
        }
    }

    /// <summary>The facts one Wings click is decided on, read from the game at the click.</summary>
    public struct WingsClickState
    {
        /// <summary>
        /// Airborne on another source than the Wings (Sprint 13: the Fly spell): the refusal the Wings action gives, which
        /// neither lands nor changes that flight (Codex R1-F4). Null otherwise.
        /// </summary>
        public string OtherSourceFlight;

        /// <summary>
        /// The Fly spell's descent of this character (Sprint 13 stage C, Codex R1-F2): its refusal, which the Wings action gives
        /// before any other (no toggle, no order, nothing spent). Null otherwise.
        /// </summary>
        public string Descent;

        /// <summary>Flight accepts new orders (the mod is enabled and its controls exist).</summary>
        public bool FlightActive;

        /// <summary>The character is a party member the player controls now.</summary>
        public bool PartyControllable;

        /// <summary>Flight holds the character airborne.</summary>
        public bool Airborne;

        /// <summary>A takeoff waiting for the Wings to activate, or a landing still being completed.</summary>
        public bool TransitionPending;

        /// <summary>The words for the pending transition ("taking off" or "landing").</summary>
        public string PendingWhat;

        /// <summary>Flight recognizes an active, unsuppressed Wings source on the character now.</summary>
        public bool SourceActive;

        /// <summary>The Wings toggle is on.</summary>
        public bool ToggleOn;

        /// <summary>Why the game would not turn the Wings toggle on now (its restrictions or resources), or null.</summary>
        public string ToggleUnavailable;

        /// <summary>When the toggle is on but no source is recognized: the reason (the source diagnosis).</summary>
        public string SourceProblem;
    }

    /// <summary>What a press on the Wings icon showed the player: the order a click would give, from what height, at what cost.</summary>
    public struct WingsPress
    {
        public WingsClick Decision;

        /// <summary>The order's terms at the press (speed, source, flight, turn: Codex R1-F3), or null when not read.</summary>
        public string Terms;

        /// <summary>The owned altitude at the press (null: on the ground).</summary>
        public float? From;

        /// <summary>
        /// Whether the press showed an order that would be carried out: a takeoff or landing whose quote was allowed. False
        /// for a quote that was refused (real-time combat, too little movement, another writer), and for busy or refused.
        /// </summary>
        public bool Allowed;

        /// <summary>Whether the order was charged movement (native turn-based combat), and how much (metres).</summary>
        public bool Charged;

        public float CostMetres;

        /// <summary>
        /// The Fly spell's descent refusal the press showed (Sprint 13 stage C, Codex R1-F2), or null. The descent moves the
        /// character down between the press and its release; that change alone is not a change of what the click does.
        /// </summary>
        public string Descent;
    }

    /// <summary>
    /// The Wings action's decision and wording, with no game types. The icon is lit exactly when Flight holds the character
    /// airborne. A grounded click takes off to the minimum airborne height (turning the Wings on first if they are off and
    /// the game allows it); an airborne click lands at the quoted cost; the underlying Wings buff is never removed to land.
    /// </summary>
    public static class WingsAction
    {
        /// <summary>Only an activation made by this click enters this path. Acceptance precedes the first write.</summary>
        public static WingsActivation AfterSubmission(VerticalMotion motion, string source, bool cancelling = false)
        {
            if (motion == null || source == null || !motion.TakingOff || motion.Source != source) return WingsActivation.RollBack;
            if (motion.Acquired) return WingsActivation.Keep;
            return cancelling || motion.Finished ? WingsActivation.RollBack : WingsActivation.Wait;
        }

        /// <summary>How long a takeoff waits for Wings it turned on to become a recognized source before it is refused.</summary>
        public const float ActivationWaitSeconds = 1.5f;

        public static WingsClick Decide(WingsClickState state, out string refusal)
        {
            refusal = null;
            if (!state.FlightActive || !state.PartyControllable) return WingsClick.Native;
            if (state.Descent != null)
            {
                refusal = state.Descent;
                return WingsClick.Refuse;
            }

            if (state.TransitionPending)
            {
                refusal = "already " + (state.PendingWhat ?? "changing height") + "; wait for it to finish";
                return WingsClick.Busy;
            }

            if (state.Airborne && state.OtherSourceFlight != null)
            {
                refusal = state.OtherSourceFlight;
                return WingsClick.Refuse;
            }

            if (state.Airborne) return WingsClick.Land;
            if (state.SourceActive) return WingsClick.TakeOff;
            if (state.ToggleOn)
            {
                refusal = FlightControls.NoSource + (string.IsNullOrEmpty(state.SourceProblem) ? "" : " (" + state.SourceProblem + ")");
                return WingsClick.Refuse;
            }

            if (state.ToggleUnavailable != null)
            {
                refusal = "the Wings cannot be turned on now: " + state.ToggleUnavailable;
                return WingsClick.Refuse;
            }

            return WingsClick.ActivateThenTakeOff;
        }

        /// <summary>The refusal of a release whose press showed another order, height or cost.</summary>
        public const string HeldChanged = "what the Wings button would do changed while it was held; nothing was done. Click it again";

        /// <summary>
        /// Whether a held press still stands at its release: the same order, shown as allowed or as refused then as now,
        /// from the same height, at the same cost. A press is bound to what it showed, so a takeoff press never lands, a
        /// landing never starts from another height, and a press that showed a refusal never carries the order out
        /// because the refusal cleared while the button was held. The movement left is not compared as a number: the
        /// order's own check decides whether an order shown as allowed can still be paid.
        /// </summary>
        public static bool PressHolds(WingsPress pressed, WingsPress now) =>
            pressed.Decision == now.Decision && pressed.Allowed == now.Allowed
            // The same descent shown at the press and at the release (Codex R1-F2): its own steps down between the two do not
            // change what the click does (it refuses with the descent's reason); every other term still has to match, and a
            // press across the descent's end, or onto another one, is compared in full.
            && (SameDescent(pressed, now) || pressed.From.HasValue == now.From.HasValue && (!pressed.From.HasValue || pressed.From.Value == now.From.Value))
            && pressed.Charged == now.Charged && System.Math.Abs(pressed.CostMetres - now.CostMetres) <= 0.01f
            && string.Equals(pressed.Terms, now.Terms, System.StringComparison.Ordinal);

        /// <summary>
        /// Whether a press may hold the flight's height while it lasts: only a press whose click would land that flight from
        /// its own source (Pro's W1 of Sprint 13). A refusal (another source's flight, a descent, busy), a takeoff or the
        /// game's own toggle holds nothing, so the order under it goes on untouched.
        /// </summary>
        public static bool HoldsFlight(WingsPress shown) => shown.Decision == WingsClick.Land && shown.Allowed;

        /// <summary>
        /// Whether a press still stands at its click. A press that held the flight is bound to the height it held
        /// (<see cref="PressHolds"/>); a press that held nothing is bound to everything it showed except a height it never
        /// held: the order under it went on meanwhile, and its click shows its own refusal without ending that order.
        /// </summary>
        public static bool PressStands(WingsPress pressed, WingsPress now)
        {
            if (HoldsFlight(pressed)) return PressHolds(pressed, now);
            WingsPress same = now;
            if (pressed.From.HasValue && now.From.HasValue) same.From = pressed.From;
            return PressHolds(pressed, same);
        }

        private static bool SameDescent(WingsPress pressed, WingsPress now) =>
            pressed.Descent != null && string.Equals(pressed.Descent, now.Descent, System.StringComparison.Ordinal)
            && pressed.From.HasValue && now.From.HasValue && now.From.Value <= pressed.From.Value;

        /// <summary>The icon's light: on exactly when Flight holds the character airborne.</summary>
        public static bool Lit(bool flightActive, bool airborne) => flightActive && airborne;

        /// <summary>
        /// The hover hint for the next click: the order and its cost line, or why it would be refused, or the pending
        /// status. <paramref name="quote"/> is the order's quote (a takeoff to the minimum airborne height, or the landing).
        /// </summary>
        public static string Hint(WingsClickState state, FlightQuote quote)
        {
            WingsClick click = Decide(state, out string refusal);
            switch (click)
            {
                case WingsClick.Native:
                    return null;
                case WingsClick.Busy:
                    return char.ToUpperInvariant(refusal[0]) + refusal.Substring(1) + ".";
                case WingsClick.Refuse:
                    // Airborne on another source the Wings action neither lands nor takes off: it names itself (Codex R1-F4).
                    return (state.Descent != null || (state.Airborne && state.OtherSourceFlight != null) ? "Wings: refused: " : "Take off: refused: ") + refusal + ".";
                case WingsClick.Land:
                    return "Click to land from " + FlightPanelText.Height(quote.From) + ". " + FlightPanelText.Cost(quote);
                default:
                    return "Click to take off to " + FlightPanelText.Height(quote.To) + (click == WingsClick.ActivateThenTakeOff ? " (turns the Wings on)" : "") + ". "
                        + FlightPanelText.Cost(quote);
            }
        }
    }
}
