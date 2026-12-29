namespace KingmakerFlight.Core
{
    /// <summary>
    /// When a height change in place is interrupted by sideways movement. An ordinary height change ends once the flyer has been
    /// moved more than 5 cm sideways from where it began (something else is moving it). Sprint 20 (B3): a descent the exit
    /// gather starts under the game's own walk to the exit goes on while that walk moves the flyer, so it follows the walk
    /// instead (in s20-6 the sideways rule ended each such descent within two frames and the gather re-issued it every tick,
    /// so the flyers sank only asymptotically and never reached the minimum hover before the exit).
    /// </summary>
    public static class VerticalAnchor
    {
        public const float Sideways = 0.05f;

        public static bool MovedAway(bool followsWalk, float movedMetres) => !followsWalk && movedMetres > Sideways;
    }
}
