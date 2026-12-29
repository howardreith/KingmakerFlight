using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 18 (A, block s18-c2; Codex R1-F4): a height change that interrupts a moving walk. The game's agent takes that
    /// walk's stopping step on its next movement tick (one tick at the walk's speed: 0.122 m at 3.048 m/s and 0.04 s), after
    /// the height change began where the flyer stood. That one step is followed instead of ending the height change: it is
    /// measured inside the movement tick itself (the agent's position before and after it, with that tick's own delta), it
    /// must continue the interrupted walk's heading, it is followed once, and only within <see cref="Ticks"/> frames of the
    /// interrupt. Any other displacement (a shove, a second step, a new walk, a teleport) still ends the height change.
    /// </summary>
    public static class StoppingStep
    {
        /// <summary>Frames after the interrupt in which the stopping step may be observed.</summary>
        public const int Ticks = 3;

        /// <summary>The sideways move a height change tolerates without one.</summary>
        public const float Tolerance = .05f;

        /// <summary>The least cosine between the step and the interrupted walk's heading (about 25 degrees).</summary>
        public const float HeadingCosine = .9f;

        /// <summary>
        /// Whether one movement tick's step (<paramref name="dx"/>, <paramref name="dz"/>) is the interrupted walk's stopping
        /// step: longer than the tolerance, no longer than that tick at <paramref name="speed"/>, along the walk's heading.
        /// </summary>
        public static bool Follows(float dx, float dz, float headingX, float headingZ, float speed, float deltaSeconds)
        {
            float moved = (float)Math.Sqrt(dx * dx + dz * dz);
            float heading = (float)Math.Sqrt(headingX * headingX + headingZ * headingZ);
            if (!(moved > Tolerance) || !(speed > 0f) || !(deltaSeconds > 0f) || !(heading > 1e-4f)) return false;
            if (moved > speed * deltaSeconds + .01f) return false;
            return (dx * headingX + dz * headingZ) / (moved * heading) >= HeadingCosine;
        }
    }
}
