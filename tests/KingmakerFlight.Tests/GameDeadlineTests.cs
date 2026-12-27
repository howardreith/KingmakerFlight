using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R21): the three deadlines a flight order keeps (a native move held for a passage's
    /// descent, a planned landing, a point teleport's placement window) run on the game's clock, which a pause stops.
    /// </summary>
    public static class GameDeadlineTests
    {
        // Frames of 0.1 s real time; the game clock stands still while paused.
        private static bool PassedAfter(double seconds, double realBefore, double pausedReal, double realAfter)
        {
            double game = 100.0;
            var deadline = new GameDeadline(game, seconds);
            for (double t = 0; t < realBefore + pausedReal + realAfter - 1e-6; t += 0.1)
            {
                bool paused = t >= realBefore && t < realBefore + pausedReal;
                if (!paused) game += 0.1;
                if (deadline.Passed(game)) return true;
            }
            return false;
        }

        public static void ATenSecondPauseInsideEachDeadlineDoesNotRunItOut()
        {
            foreach (double seconds in new[] { RuleDeadlines.NativePassageHoldSeconds, RuleDeadlines.LandingSeconds, RuleDeadlines.TeleportWindowSeconds })
            {
                Assert.True(!PassedAfter(seconds, 1.0, 10.0, seconds - 1.5), "a 10 s pause adds nothing to the " + seconds + " s deadline");
                Assert.True(PassedAfter(seconds, 1.0, 10.0, seconds), "the deadline still passes after its own unpaused time: " + seconds);
            }
        }

        public static void ALandingPausedForTenSecondsIsStillUnderWay()
        {
            var deadline = new GameDeadline(50.0, RuleDeadlines.LandingSeconds);
            // The course's stage observation measures the landing on the game clock: 2 s in, paused 10 s, the clock reads 52.
            var seen = new StageObservation { Running = true, Seconds = (float)deadline.Waited(52.0) };
            Assert.True(CourseRules.Judge(CourseStep.Land, seen) == null, "still landing");
            seen.Seconds = (float)deadline.Waited(58.5);
            Assert.True(CourseRules.Judge(CourseStep.Land, seen) != null, "a landing that never finishes still ends the course");
        }
    }
}
