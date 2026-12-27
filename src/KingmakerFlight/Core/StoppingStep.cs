namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 18 (A, block s18-c2): a height change that interrupts a moving walk. The game's agent takes that walk's stopping
    /// step on its next tick (one tick at the walk's speed: 0.122 m at 3.048 m/s and 0.04 s), after the height change began
    /// where the flyer stood. Over the first <see cref="Ticks"/> ticks a move no longer than one such step (and more than the
    /// 5 cm a height change tolerates) is that stopping step: the height change follows it instead of ending. Anything
    /// longer (a teleport, a shove, a new walk) still ends it.
    /// </summary>
    public static class StoppingStep
    {
        /// <summary>Ticks after the interrupt in which the stopping step is followed.</summary>
        public const int Ticks = 3;

        /// <summary>The sideways move a height change tolerates without one.</summary>
        public const float Tolerance = .05f;

        /// <summary>Whether a move of <paramref name="moved"/> metres is the interrupted walk's stopping step at its speed and this tick's delta.</summary>
        public static bool Follows(float moved, float speed, float deltaSeconds) =>
            moved > Tolerance && speed > 0f && deltaSeconds > 0f && moved <= speed * deltaSeconds + .01f;
    }
}
