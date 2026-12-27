using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 17 continuation (Pro review R36): what ends a height change, and the player's line after a takeoff ends.</summary>
    public static class HeightChangeEndsTests
    {
        // Run 20261224T154831Z: the party AI's UnitAttack 0.3 s into a takeoff stopped it at 0.27 m and the flyer landed.
        public static void ThePartyAisCommandDoesNotEndThePlayersHeightChangeAndAnyOtherCommandDoes()
        {
            Assert.True(!HeightChangeEnds.EndsByCommand(aiDecision: true), "an AI decision is not the player's newer order");
            Assert.True(HeightChangeEnds.EndsByCommand(aiDecision: false), "the player's own command, the game's Stop or a script's command ends it");
        }

        public static void ATakeoffThatEndsShortTellsThePlayerWhetherTheFlyerLandedOrStillFlies()
        {
            string landed = HeightChangeEnds.TakeoffEnded("Flight Tester", null, 0.5f);
            Assert.True(landed == "Flight Tester: the takeoff stopped below the lowest hover (0.5 m); landed.", landed);
            string flying = HeightChangeEnds.TakeoffEnded("Flight Tester", 0.5f, 0.5f);
            Assert.True(flying == "Flight Tester: the takeoff stopped at 0.50 m; still flying.", flying);
            // A held height under the minimum is not a hover the player is left with: it reads as landed.
            string under = HeightChangeEnds.TakeoffEnded("Flight Tester", 0.27f, 0.5f);
            Assert.True(under.EndsWith("landed."), under);
        }
    }
}
