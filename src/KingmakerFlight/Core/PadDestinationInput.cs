namespace KingmakerFlight.Core
{
    // Decisions at the edge of a single pad poll. Only a new press can approve a
    // preview, and the stick must be released before a new context can aim.
    public sealed class PadDestinationInput
    {
        public const float DeadZone = 0.22f;
        private bool armed;
        private bool moving;
        public bool BeginsAim { get; private set; }
        public bool Retarget { get; private set; }
        public int HeightSteps { get; private set; }
        public bool Confirm { get; private set; }

        public void Reset()
        {
            armed = moving = BeginsAim = Retarget = Confirm = false;
            HeightSteps = 0;
        }

        public bool Sample(float magnitude, bool held, bool up, bool down, bool confirmDown, bool shownAllowed, bool waiting)
        {
            bool stick = magnitude > DeadZone;
            BeginsAim = Retarget = Confirm = false;
            HeightSteps = 0;
            if (!armed)
            {
                armed = !stick && !held && !up && !down && !confirmDown;
                return false;
            }

            if (waiting) { moving = false; return true; }
            BeginsAim = stick && !moving;
            Retarget = moving = stick;
            HeightSteps = up == down ? 0 : up ? 1 : -1;
            Confirm = confirmDown && shownAllowed && !stick && !up && !down;
            return true;
        }

        public static string Hint(PadStyle style, bool plan, bool waiting)
        {
            string ok = GamepadHints.Name(style, PadButton.Confirm, "");
            string back = GamepadHints.Name(style, PadButton.Decline, "");
            string land = GamepadHints.Name(style, PadButton.Land, "");
            return (waiting ? "Checking route" : plan ? ok + " fly" : "Left stick to aim")
                + "   " + back + (plan ? " cancel" : " close") + "   " + land + " land";
        }
    }
}
