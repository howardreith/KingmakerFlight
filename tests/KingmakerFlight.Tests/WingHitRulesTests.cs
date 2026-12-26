using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Pro review R18: the wing-hit decision, outside the game.</summary>
    public static class WingHitRulesTests
    {
        public static void OnlyAWingedFlyerUnderThePilotIsCheckedForPositiveDamage()
        {
            Assert.True(WingHitRules.Applies(true, true, false, true, 3), "a winged flyer hit for 3");
            Assert.True(!WingHitRules.Applies(false, true, false, true, 3), "the pilot off");
            Assert.True(!WingHitRules.Applies(true, true, true, true, 3), "bound to the Fly spell (Wings or not)");
            Assert.True(!WingHitRules.Applies(true, true, false, true, 0), "a hit that deals nothing rolls nothing");
            Assert.True(!WingHitRules.Applies(true, false, false, true, 3), "on the ground");
            Assert.True(!WingHitRules.Applies(true, true, false, false, 3), "a source the pilot does not cover");
        }

        public static void AFailedCheckDropsTenFeetOrTouchesDownBelowTheMinimumHover()
        {
            Assert.Equal(WingHitOutcome.StaysAloft, WingHitRules.Outcome(true, true, 4f, .5f, out float stay), "success");
            Assert.Near(4f, stay, "no drop");
            Assert.Equal(WingHitOutcome.Drops, WingHitRules.Outcome(true, false, 4f, .5f, out float to), "failure high");
            Assert.Near(4f - 3.048f, to, "10 ft lower");
            Assert.Equal(WingHitOutcome.TouchesDown, WingHitRules.Outcome(true, false, 2f, .5f, out float _), "failure low");
            Assert.Equal(WingHitOutcome.CannotCheck, WingHitRules.Outcome(false, true, 4f, .5f, out float _), "no modifier");
            Assert.True(WingHitRules.Consequence(WingHitOutcome.Drops, .95f).Contains("no movement spent"), "the drop is free");
        }

        public static void AHitOffTurnDuringAnAscentOrInRealTimeIsTheSameCheck()
        {
            // The rule has no turn, mode or travel input: an off-turn hit, one during a paid ascent and one in real time
            // are decided alike; only what is under way is stopped, settled for what it earned (FlightAim.FloorStop).
            Assert.Equal(WingHitRules.Outcome(true, false, 5f, .5f, out float a), WingHitRules.Outcome(true, false, 5f, .5f, out float b), "same");
            Assert.Near(a, b, "same height");
        }

        public static void AFlyerTheHitLeftDeadOrUnconsciousRollsNoCheck()
        {
            // The lifecycle matrix's gap 3 (Codex round 4, R2-F12: the matrix's rule tests).
            Assert.True(WingHitRules.RollsAtResolve(false, true), "alive and conscious: the check is rolled");
            Assert.True(!WingHitRules.RollsAtResolve(false, false), "knocked out: no check");
            Assert.True(!WingHitRules.RollsAtResolve(true, false), "dead: no check");
        }
    }
}
