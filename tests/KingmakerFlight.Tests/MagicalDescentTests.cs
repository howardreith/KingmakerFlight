using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 13 stage C: the Fly spell's end descends at 60 ft per round only on expiry or a successful dispel.</summary>
    public static class MagicalDescentTests
    {
        public static void ExpiryAndASuccessfulDispelDescendAndNothingElseDoes()
        {
            Assert.Equal(SpellEnd.Dispelled, MagicalDescent.Classify(true, false, false), "a dispel naming this effect");
            Assert.Equal(SpellEnd.Dispelled, MagicalDescent.Classify(true, false, true), "a dispel at the very end of its time is still a dispel");
            Assert.Equal(SpellEnd.Expired, MagicalDescent.Classify(false, false, true), "its own expiry, no rule running");
            Assert.Equal(SpellEnd.Other, MagicalDescent.Classify(false, true, true), "removed under another rule (a recast replacing it)");
            Assert.Equal(SpellEnd.Other, MagicalDescent.Classify(false, false, false), "removed early by anything else (death, rest, a removal effect)");
            Assert.True(MagicalDescent.Descends(SpellEnd.Expired) && MagicalDescent.Descends(SpellEnd.Dispelled) && !MagicalDescent.Descends(SpellEnd.Other), "only the spell's own endings descend");
        }

        public static void TheDescentIsSixtyFeetPerRoundOfGameTime()
        {
            Assert.Near(3.048f, MagicalDescent.MetresPerSecond, "60 ft per 6 s round");
            Assert.Near(2.9528f, MagicalDescent.Seconds(9f), "9 m takes about 2.95 s of game time");
            Assert.Near(9f - 3.048f, MagicalDescent.HeightAfter(9f, 1f), "one second down");
            Assert.Equal(0f, MagicalDescent.HeightAfter(9f, 10f), "never below the ground");
            Assert.Equal(9f, MagicalDescent.HeightAfter(9f, -1f), "no time, no descent (a paused game)");
            Assert.True(MagicalDescent.WithinGrace(9f) && MagicalDescent.GraceMetres > 18.28f, "the 1d6-round grace covers at least 60 ft, more than the 9 m envelope");
        }

        public static void DescentDisplayCannotMoveToASiblingOrANewFlight()
        {
            Assert.True(MagicalDescent.OwnsDisplay("expired", 4, "expired", 4), "explain the bound effect");
            Assert.True(!MagicalDescent.OwnsDisplay("expired", 4, "live", 4), "another source");
            Assert.True(!MagicalDescent.OwnsDisplay("expired", 4, "expired", 5), "new flight");
            Assert.True(!MagicalDescent.OwnsDisplay("expired", 4, null, -1), "grounded");
        }

        public static void TheCommandNamesTheDescentAndOrdersNothing()
        {
            var state = new FlyClickState { FlightActive = true, PartyControllable = true, Airborne = true, OnThisEffect = true, Descending = true };
            Assert.Equal(WingsClick.Busy, FlyAction.Decide(state, out string refusal), "nothing is ordered while it drifts down");
            Assert.Equal(MagicalDescent.Refusal, refusal, "the reason");
            Assert.True(FlyAction.Hint(state, default(FlightQuote)).StartsWith("The Fly spell has ended"), FlyAction.Hint(state, default(FlightQuote)));
        }
    }
}
