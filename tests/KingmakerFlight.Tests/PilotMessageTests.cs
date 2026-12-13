using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// A roll is printed once (owner review of candidate 4): the check rolled for a command goes before its result unless the
    /// result already quotes that roll, and the pinned roll on the display is not repeated over a message that carries it.
    /// </summary>
    public static class PilotMessageTests
    {
        private const string Success = "Fly d20 15 +2 = 17 vs DC 15: success";
        private const string Failure = "Fly d20 3 +2 = 5 vs DC 15: failure";

        // The display's rule (FlightInput.Show): the pinned roll goes above a message unless that message carries it.
        private static string Shown(string pinned, string text)
        {
            string roll = FlyCheckText.RollOf(pinned);
            return roll != null && text.Contains(roll) ? text : pinned + "\n" + text;
        }

        private static int Rolls(string text)
        {
            int count = 0;
            for (int i = text.IndexOf("Fly d20 ", StringComparison.Ordinal); i >= 0; i = text.IndexOf("Fly d20 ", i + 1, StringComparison.Ordinal)) count++;
            return count;
        }

        public static void ASuccessfulClimbPrintsItsDieOnce()
        {
            string pinned = "Valerie: vertical climb: " + Success + ".";
            string line = "Valerie: " + FlyCheckText.WithCheck("Fly check: vertical climb: " + Success + ".", "now 3 m up (2 m of movement).");
            string shown = Shown(pinned, line);
            Assert.Equal(1, Rolls(shown), shown);
            Assert.Contains("now 3 m up", shown, "the result kept");
        }

        public static void AFailedClimbPrintsItsDieOnce()
        {
            string pinned = "Valerie: vertical climb: " + Failure + "; the climb was not made, and cannot be tried again this turn.";
            string refusal = "the Fly check for the climb failed (" + Failure + "); it cannot be tried again this turn";
            string line = "Valerie: " + FlyCheckText.WithCheck("Fly check: vertical climb: " + Failure + "; the climb was not made.", refusal);
            Assert.Equal("Valerie: " + refusal, line, "the refusal alone: it already quotes the roll");
            string shown = Shown(pinned, line);
            Assert.Equal(1, Rolls(shown), shown);
        }

        public static void ADifferentMessageNextKeepsThePinnedRoll()
        {
            string pinned = "Valerie: vertical climb: " + Failure + ".";
            string shown = Shown(pinned, "Valerie: aim cancelled.");
            Assert.Equal(1, Rolls(shown), shown);
            Assert.True(shown.StartsWith(pinned + "\n", StringComparison.Ordinal), "the roll stays above: " + shown);
        }

        public static void ADifferentRollIsNotSwallowed()
        {
            string other = "Fly d20 4 +2 = 6 vs DC 15: failure";
            string line = FlyCheckText.WithCheck("Fly check: " + Failure + ".", "an earlier check (" + other + ")");
            Assert.Equal(2, Rolls(line), line);
            Assert.Equal("text", FlyCheckText.WithCheck(null, "text"), "no check: the result alone");
            Assert.Equal(Failure, FlyCheckText.RollOf("x: " + Failure + "; more"), "the roll extracted");
            Assert.True(FlyCheckText.RollOf("no roll here") == null, "no roll");
        }
    }
}
