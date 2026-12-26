using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Codex round 3 (R2-F6, R2-F8, R2-F10): the qualification cells' event-time rules, driven with the cases the review named:
    /// a missing first move, a landing completed before the Stop, a decisive hit outside the intended stage, a direct selection
    /// or handler click, and a five-foot step whose casts match at zero or with another spell.
    /// </summary>
    public static class QualifyRulesTests
    {
        public static void TheArchCreditsOnlyTheGamesOrThePointersSelectionAndThePointersClickAtThePress()
        {
            Assert.True(QualifyRules.ArchPlayerInput("game", false, "ClickGroundHandler", true, true, false, null), "the game's own selection, the pointer's click");
            Assert.True(QualifyRules.ArchPlayerInput("pointer", false, "ClickGroundHandler", true, true, true, "ClickGroundHandler", true, true), "a pointer selection and two pointer clicks");
            Assert.True(!QualifyRules.ArchPlayerInput("pointer", false, "ClickGroundHandler", true, true, true, "ClickGroundHandler", false, true), "a confirmation with another unit selected at its press");
            Assert.True(!QualifyRules.ArchPlayerInput("pointer", false, "ClickGroundHandler", true, true, true, "ClickGroundHandler", null, null), "a confirmation whose press was not witnessed");
            Assert.True(!QualifyRules.ArchPlayerInput("none", false, "ClickGroundHandler", true, true, false, null), "selected by the lab's call (the credited runs of s17-r2a and s17-r2c)");
            Assert.True(!QualifyRules.ArchPlayerInput("game", true, null, true, true, false, null), "the off-screen handler call");
            Assert.True(!QualifyRules.ArchPlayerInput("game", false, "ClickUnitHandler", true, true, false, null), "the press found a unit, not the ground");
            Assert.True(!QualifyRules.ArchPlayerInput("game", false, "ClickGroundHandler", false, true, false, null), "another unit selected at the press");
            Assert.True(!QualifyRules.ArchPlayerInput("game", false, "ClickGroundHandler", true, false, false, null), "not her turn at the press");
            Assert.True(!QualifyRules.ArchPlayerInput("game", false, "ClickGroundHandler", null, null, false, null), "the press not witnessed");
            Assert.True(!QualifyRules.ArchPlayerInput("game", false, "ClickGroundHandler", true, true, true, null), "a second click not through the pointer");
        }

        public static void TheHeldStopNeedsALiveLandingHoldOfTheIdentifiedFirstMove()
        {
            Assert.True(QualifyRules.HeldStopShown(1, true, true, 8.3f, true), "held live at the Stop, ended by it 8.3 m short");
            Assert.True(!QualifyRules.HeldStopShown(1, false, true, 8.3f, true), "a missing first move (or another move running) at the Stop");
            Assert.True(!QualifyRules.HeldStopShown(1, true, false, 8.3f, true), "the landing completed (no longer held) before the Stop");
            Assert.True(!QualifyRules.HeldStopShown(0, true, true, 8.3f, true), "no landing hold began");
            Assert.True(!QualifyRules.HeldStopShown(1, true, true, .4f, true), "the first move nearly arrived");
            Assert.True(!QualifyRules.HeldStopShown(1, true, true, 8.3f, false), "the Stop did not end the first move");
            Assert.True(QualifyRules.SecondCarried(true, 7.7f, .58f, 8.28f), "a second move of its own that walked 7.7 m and arrived");
            Assert.True(!QualifyRules.SecondCarried(false, 7.7f, .58f, 8.28f), "the same move (or none) after the second click");
            Assert.True(!QualifyRules.SecondCarried(true, .1f, .58f, 8.28f), "the arrival made by something other than the second move");
        }

        public static void TheKnockOutIsJudgedAtTheDecisiveHit()
        {
            // s17-r2b's shape: 418 taken (416 to -2) by the second hit.
            Assert.True(QualifyRules.DecisiveHit(new[] { 334, 84 }, new[] { 82, -2 }) == 1, "the second hit took her below zero");
            Assert.True(QualifyRules.DecisiveHit(new[] { 0, 0 }, new[] { 416, 416 }) == -1, "no hit took anything");
            Assert.True(QualifyRules.KnockedOut(false, false, 418, true), "alive, unconscious, damaged, in combat at the decisive hit");
            Assert.True(!QualifyRules.KnockedOut(false, false, 418, false), "out of combat at the decisive hit (s17-r2a)");
            Assert.True(!QualifyRules.KnockedOut(true, false, 418, true), "dead is not knocked out");
            Assert.True(!QualifyRules.KnockedOut(false, false, 0, true), "unconscious without damage taken");
            Assert.True(QualifyRules.KnockOutShown(true, "walking", "walking", "walking"), "the decisive hit during the walk");
            Assert.True(!QualifyRules.KnockOutShown(true, "flying", "walking", "walking"), "a decisive hit outside the intended stage");
            Assert.True(!QualifyRules.KnockOutShown(true, null, "walking", "walking"), "a stage not read at the hit");
        }

        public static void TheSillReadsTheFlightsBindingNotAnAvailableSource()
        {
            Assert.True(QualifyRules.BoundToIntendedSource(true, "BuffWingsDraconicRed", true, true, "BuffWings"), "bound to the flyer's active Wings");
            Assert.True(!QualifyRules.BoundToIntendedSource(true, "FlyBuff", true, true, "BuffWings"), "Wings available, the flight bound to another source");
            Assert.True(!QualifyRules.BoundToIntendedSource(false, null, false, false, "BuffWings"), "no token: an available source names nothing about the flight");
            Assert.True(!QualifyRules.BoundToIntendedSource(true, "BuffWingsDraconicRed", false, true, "BuffWings"), "a buff owned by another unit");
            Assert.True(!QualifyRules.BoundToIntendedSource(true, "BuffWingsDraconicRed", true, false, "BuffWings"), "the bound buff no longer active");
        }

        public static void TheFiveFootStepNeedsBothControlsAndOneIntendedCastEach()
        {
            Assert.True(QualifyRules.StepShown(false, true, true, true, true, true, true, true, true), "both steps taken, in reach, under the pointer");
            Assert.True(!QualifyRules.StepShown(true, true, true, true, true, true, true, true, true), "the walker with Flight active");
            Assert.True(!QualifyRules.StepShown(false, true, true, false, true, true, true, true, true), "the walker's enemy out of reach");
            Assert.True(!QualifyRules.StepShown(false, true, true, true, true, true, false, true, true), "the flyer's step not taken (s17-r2c on Call of the Wild)");
            Assert.True(!QualifyRules.StepShown(false, true, true, true, false, true, true, true, true), "the flyer with Flight disabled");
            Assert.True(QualifyRules.StepCastsAsTheWalker(1, 1, 0f, 0f), "one intended cast each, no approach");
            Assert.True(!QualifyRules.StepCastsAsTheWalker(0, 0, 0f, 0f), "zero against zero is no match");
            Assert.True(!QualifyRules.StepCastsAsTheWalker(1, 0, 0f, 0f), "the flyer's cast another spell or failed");
            Assert.True(!QualifyRules.StepCastsAsTheWalker(1, 1, 0f, 1.2f), "the flyer approached");
        }
    }
}
