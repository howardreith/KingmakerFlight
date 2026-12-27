namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 (owner item 3), Pro review R17/R18: how an area exit gathers its flyers. From the moment the game's own
    /// gather for the exit is under way, each participating flyer above the minimum hover descends to it (or lands, when it
    /// may not descend), so a flyer converging on the exit is low by the time it arrives. Once everyone is gathered, the
    /// exit waits only for descents still under way, and only for a bounded stretch of game time: a pause never runs it
    /// out, and a stuck descent never holds the party back (the area change then lands everyone, as before).
    /// </summary>
    public static class ExitGather
    {
        /// <summary>The longest the exit waits for descents once everyone is gathered (game seconds).</summary>
        public const double MaxWaitSeconds = 6.0;

        /// <summary>A flyer this far above the minimum hover descends for the exit (metres).</summary>
        public const float Tolerance = 0.01f;

        public static bool ShouldDescend(float? height, float minimum) => height.HasValue && height.Value > minimum + Tolerance;

        /// <summary>
        /// Whether the gathered exit is held this tick: only while descents are under way and the wait (game seconds since
        /// everyone was first gathered) has not run out.
        /// </summary>
        public static bool Hold(bool gathered, int descending, double waitedGameSeconds) =>
            gathered && descending > 0 && waitedGameSeconds <= MaxWaitSeconds;
    }
}
