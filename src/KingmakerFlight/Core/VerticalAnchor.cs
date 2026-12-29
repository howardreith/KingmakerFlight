namespace KingmakerFlight.Core
{
    /// <summary>
    /// When a height change in place is interrupted by sideways movement. An ordinary height change ends once the flyer has been
    /// moved more than 5 cm sideways from where it began (something else is moving it). Sprint 20 (B3): a descent the exit
    /// gather starts under the game's own walk to the exit goes on while that same walk moves the flyer (in s20-6 the sideways
    /// rule ended each such descent within two frames and the gather re-issued it every tick, so the flyers sank only
    /// asymptotically). Codex R1-F2: only while that walk is still the unit's own unfinished command, and only by a step the walk
    /// can make in one tick (at most twice the unit's speed over the tick, plus 10 cm); a larger jump in one tick (a script's
    /// relocation, a teleport) still ends it, and once the walk is over the ordinary rule applies from where the flyer stands.
    /// </summary>
    public static class VerticalAnchor
    {
        public const float Sideways = 0.05f;

        public static float WalkStep(float speedMetresPerSecond, float seconds) =>
            System.Math.Max(0f, speedMetresPerSecond) * System.Math.Max(0f, seconds) * 2f + 0.1f;

        public static bool MovedAway(bool followingWalk, float movedMetres, float walkStepMetres) =>
            followingWalk ? movedMetres > walkStepMetres : movedMetres > Sideways;
    }
}
