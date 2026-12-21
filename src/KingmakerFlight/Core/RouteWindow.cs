namespace KingmakerFlight.Core
{
    /// <summary>One horizontal destination. Only a new endpoint or a displaced
    /// start can earn another stationary preview. A click never waits for it.</summary>
    public sealed class RouteWindow
    {
        private const float Dwell = .15f;
        private float earliest;
        private bool offered;
        public int Generation { get; private set; }
        public RouteWindow(float now) { Motion(now); }

        // Cursor and height edits postpone the first preview without expiring a usable path.
        public void Motion(float now) => earliest = now + Dwell;

        public void StartMoved(float now, bool sameCourse = false)
        {
            Generation++;
            offered = false;
            // A stationary pointer or stick has already earned the dwell, even
            // when the unit is still following the player's earlier order.
            if (!sameCourse) Motion(now);
        }

        public bool PreviewDue(float now, bool horizontal, bool needsPreview) =>
            horizontal && needsPreview && !offered && now >= earliest;

        // Stamp before the agent call. An answer may arrive synchronously.
        public int Begin()
        {
            offered = true;
            return ++Generation;
        }

        public bool Accepts(int generation, bool stillOwned, bool waiting) =>
            stillOwned && waiting && generation > 0 && generation == Generation;
    }
}
