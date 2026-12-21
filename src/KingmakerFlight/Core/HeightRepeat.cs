using System;

namespace KingmakerFlight.Core
{
    /// <summary>A coarse press followed by fine movement in an existing destination editor.</summary>
    public sealed class HeightRepeat
    {
        private int direction;
        private float remaining;

        public void Reset() => direction = 0;

        public float Read(int pressed, int held, float delta)
        {
            if (pressed != 0)
            {
                direction = Math.Sign(pressed);
                remaining = .45f;
                return pressed * FlightDefaults.Step;
            }
            if (held == 0 || held != direction) { Reset(); return 0f; }
            // Never catch up a whole menu pause as a burst of edits.
            remaining -= Math.Min(.1f, Math.Max(0f, delta));
            if (remaining > .00001f) return 0f;
            remaining += .12f;
            return .1f * direction;
        }
    }
}
