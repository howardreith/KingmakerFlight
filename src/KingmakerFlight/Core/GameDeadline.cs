namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R21): a rule deadline in game time. The mission keeps pause absolute for motion,
    /// cost and rule deadlines, so a deadline is measured in game seconds as motion is (the game's delta time, summed frame by
    /// frame): a pause adds nothing, however long it lasts in real time, and a turn-based turn's frames count as its moves do.
    /// </summary>
    public struct GameDeadline
    {
        public GameDeadline(double startGameSeconds, double seconds)
        {
            Start = startGameSeconds;
            Seconds = seconds;
        }

        /// <summary>When it started (game seconds) and how long it allows.</summary>
        public double Start { get; }

        public double Seconds { get; }

        public double Waited(double nowGameSeconds) => nowGameSeconds - Start;

        public bool Passed(double nowGameSeconds) => nowGameSeconds - Start > Seconds;
    }

    /// <summary>The deadlines a flight order keeps (game seconds).</summary>
    public static class RuleDeadlines
    {
        /// <summary>A native move held for a passage's descent or landing gives up when it has not finished in this long.</summary>
        public const double NativePassageHoldSeconds = 8.0;

        /// <summary>A planned landing still unfinished after this long ends the course (CourseRules.LandingSeconds).</summary>
        public const double LandingSeconds = CourseRules.LandingSeconds;

        /// <summary>How long after its delivery starts a point teleport may still place its units (its projectiles fly first).</summary>
        public const double TeleportWindowSeconds = 6.0;
    }
}
