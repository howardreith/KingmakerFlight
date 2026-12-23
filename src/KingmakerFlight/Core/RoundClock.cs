using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 (owner item 7), Pro review R18: a flyer's real-time combat round under the pilot, an explicit game-time
    /// equivalent of a turn (no per-creature round hook exists in real time): six game seconds of real-time combat, its clock
    /// standing still while paused or while combat runs turn-based (switching modes never restarts a round, and never ends
    /// one early), counting only the flyer's own airborne movement, at most its speed allows per frame plus 10 cm.
    /// </summary>
    public sealed class RoundClock
    {
        public const float RoundSeconds = 6f;

        /// <summary>A gap between two frames longer than this (game seconds) was spent outside real time and is not counted.</summary>
        public const double GapSeconds = 0.25;

        public RoundClock(double now)
        {
            Start = now;
            Seen = now;
        }

        public double Start { get; private set; }

        public double Seen { get; private set; }

        public float Airborne { get; private set; }

        /// <summary>One real-time frame: the airborne metres of a round it completed, or null.</summary>
        public float? Tick(double now, float delta, float step, bool moving, float speedMetresPerSecond)
        {
            double gap = now - Seen - delta;
            if (gap > GapSeconds) Start += gap;
            Seen = now;
            if (moving) Airborne += Math.Min(step, speedMetresPerSecond * delta + 0.1f);
            if (now - Start < RoundSeconds) return null;
            float airborne = Airborne;
            Start = now;
            Airborne = 0f;
            return airborne;
        }
    }
}
