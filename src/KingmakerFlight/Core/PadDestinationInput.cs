namespace KingmakerFlight.Core
{
    // Decisions at the edge of a single pad poll. Only a new press can approve a
    // preview, and the stick must be released before a new context can aim.
    public sealed class PadDestinationInput
    {
        public const float DeadZone = 0.22f;
        private bool armed;
        private bool moving;
        private bool cancelled;
        public bool Closing { get; private set; }
        public bool NeedsNeutral => !armed;
        public bool CanLand => armed && !Closing && !cancelled;
        public bool BeginsAim { get; private set; }
        public bool Retarget { get; private set; }
        public int HeightSteps { get; private set; }
        public bool Confirm { get; private set; }

        public void Reset()
        {
            armed = cancelled = Closing = moving = BeginsAim = Retarget = Confirm = false;
            HeightSteps = 0;
        }

        /// <summary>
        /// A fresh press made with the stick centred and no height step while nothing it could approve was on screen (Codex
        /// round 7, R7-F1: an offer older than the hold window while the route is still found again). Nothing is confirmed;
        /// the adapter tells the player to press again. A held button (no new press), a press with an edit and a press while
        /// a commit is pending are not this.
        /// </summary>
        public bool Unapproved { get; private set; }

        public bool Sample(float magnitude, bool held, bool up, bool down, bool confirmDown, bool shownAllowed, bool waiting)
        {
            bool stick = magnitude > DeadZone;
            BeginsAim = Retarget = Confirm = Unapproved = false;
            HeightSteps = 0;
            if (!armed)
            {
                armed = !stick && !held && !up && !down && !confirmDown;
                return false;
            }

            // Cancel retires the plan, not the input context. A fresh Back is still
            // owned even if the same stick gesture has not reached neutral yet.
            if (cancelled || Closing)
            {
                if (!stick && !held) cancelled = false;
                return true;
            }
            if (waiting) { moving = false; return true; }
            BeginsAim = stick && !moving;
            Retarget = moving = stick;
            HeightSteps = up == down ? 0 : up ? 1 : -1;
            Confirm = confirmDown && shownAllowed && !stick && !up && !down;
            Unapproved = confirmDown && !shownAllowed && !stick && !up && !down;
            return true;
        }

        // Keep the layer until the stick is neutral. Releasing it while deflected
        // would immediately feed the game's ordinary exploration walk.
        public bool Back(bool pressed, bool plan, float magnitude)
        {
            if (Closing) return magnitude <= DeadZone;
            if (!pressed || !armed) return false;
            moving = false;
            if (plan)
            {
                cancelled = true;
                return false;
            }

            Closing = magnitude > DeadZone;
            return !Closing;
        }

        public static bool SameLanding(FlightQuote shown, FlightQuote current) =>
            shown.Allowed && current.Allowed && shown.From.HasValue && shown.From == current.From
            && !shown.To.HasValue && !current.To.HasValue && shown.Mode == current.Mode
            && shown.Charged == current.Charged && shown.CostSeconds == current.CostSeconds
            && shown.SpeedMetresPerSecond == current.SpeedMetresPerSecond;

        public static string Hint(PadStyle style, bool plan, bool waiting, bool actionable = false, bool closing = false, bool needsNeutral = false)
        {
            if (needsNeutral) return "Flight open · release the left stick and buttons";
            if (closing) return "Closing Flight · release the left stick";
            string ok = GamepadHints.Name(style, PadButton.Confirm, "");
            string back = GamepadHints.Name(style, PadButton.Decline, "");
            string land = GamepadHints.Name(style, PadButton.Land, "");
            return (waiting ? "Checking route" : !plan ? "Left stick to aim" : actionable ? ok + " fly" : "Choose a valid destination")
                + "   " + back + (plan ? " cancel" : " close") + "   " + land + " land";
        }
    }
}
