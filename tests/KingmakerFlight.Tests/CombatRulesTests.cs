using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 19 (A1, A2): the combat reliability cells' verdicts, with the cases S17 left open: a cutscene-stopped approach,
    /// a "spent" flyer that still had movement, a moving enemy the walker does not follow either, and free recasts.
    /// </summary>
    public static class CombatRulesTests
    {
        public static void TheSiteNeedsClearanceFromEveryActiveScriptZone()
        {
            Assert.True(CombatRules.SiteClear(24f, true, 0), "24 m from the nearest contained point, footprint qualified");
            Assert.True(!CombatRules.SiteClear(8f, true, 0), "the camp's open spot: the dialogue zone contains ground within 9 m (base-4)");
            Assert.True(!CombatRules.SiteClear(30f, false, 0), "an unqualified footprint");
            Assert.True(!CombatRules.SiteClear(30f, true, 1), "a party member standing in a zone");
            Assert.True(CombatRules.Uninterrupted(0, 0), "no lock, no zone entry");
            Assert.True(!CombatRules.Uninterrupted(1, 0), "the cutscene lock of s17-r2b");
            Assert.True(!CombatRules.Uninterrupted(0, 1), "a zone entered during the cell");
        }

        public static void TheCombatFootprintAllowsNaturalGroundButNotObstacles()
        {
            Assert.True(CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .4f, 2.2f, .7f, 30f, 0), "gentle outdoor ground");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 20, 9, 0, .4f, 2.2f, .7f, 30f, 0), "a fifth not walkable");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 1, 6, 9, 0, .4f, 2.2f, .7f, 30f, 0), "ground missing under a sample");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 1, .4f, 2.2f, .7f, 30f, 0), "an unwalkable core");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .9f, 2.2f, .7f, 30f, 0), "a sloped core");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .4f, 3.4f, .7f, 30f, 0), "a hillside");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .4f, 2.2f, 1.3f, 30f, 0), "a ledge");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .4f, 2.2f, .7f, 4f, 0), "a canopy over the core");
            Assert.True(!CombatRules.CombatFootprint(95, 95, 0, 6, 9, 0, .4f, 2.2f, .7f, 30f, 1), "an enemy nearby");
            Assert.True(!CombatRules.CombatFootprint(95, 90, 0, 6, 9, 0, .4f, 2.2f, .7f, 30f, 0), "not fully measured");
            Assert.True(CombatRules.CombatFootprintMiss(95, 95, 0, 6, 9, 0, .4f, 3.4f, .7f, 4f, 1) == "ground span", "the first limit missed is named");
            Assert.True(CombatRules.CombatFootprintMiss(95, 95, 0, 6, 9, 0, .4f, 2.2f, .7f, 30f, 0) == null, "none missed");
        }

        public static void InRangeAndApproachCastOnceAtTheirHeight()
        {
            Assert.True(CombatRules.InRangeCast(true, true, 1, .02f), "in range, one cast, no move");
            Assert.True(!CombatRules.InRangeCast(true, true, 2, .02f), "a free recast");
            Assert.True(!CombatRules.InRangeCast(true, true, 1, .8f), "walked first though in range");
            Assert.True(!CombatRules.InRangeCast(false, true, 1, 0f), "not the unit's own turn");
            Assert.True(!CombatRules.InRangeCast(true, false, 1, 0f), "the target was not in range");
            Assert.True(CombatRules.ApproachCast(true, true, 1, 3.1f, 10.2f, 10.144f, .5f, .5f), "approached 3.1 m, cast at 10.2 m of 10.144");
            Assert.True(CombatRules.ApproachCast(true, true, 1, 3.1f, 10.2f, 10.144f, null, null), "a walker's approach");
            Assert.True(!CombatRules.ApproachCast(true, true, 1, 3.1f, 10.2f, 10.144f, .5f, null), "landed on the way");
            Assert.True(!CombatRules.ApproachCast(true, true, 1, 3.1f, 10.2f, 10.144f, .5f, .3f), "lowered on the way");
            Assert.True(!CombatRules.ApproachCast(true, true, 1, 3.1f, 10.6f, 10.144f, .5f, .5f), "cast from beyond legal range");
            Assert.True(!CombatRules.ApproachCast(true, true, 0, 2.0f, 12.1f, 10.144f, .5f, .5f), "stopped by the cutscene, 2 m moved, no cast");
            Assert.True(!CombatRules.ApproachCast(true, true, 1, .4f, 10.1f, 10.144f, .5f, .5f), "no real approach");
        }

        public static void TheMovingEnemyIsFollowedOrExplainedAgainstTheWalker()
        {
            Assert.True(CombatRules.MovingShown(true, .34f), "moved after 0.34 m of approach");
            Assert.True(!CombatRules.MovingShown(true, .15f), "moved before a real approach");
            Assert.True(!CombatRules.MovingShown(true, null), "the enemy never moved (the approach stopped first)");
            Assert.True(CombatRules.MovingMatchesOrExplains(0, 1, 1, false, 0), "the flyer pursued and cast where the walker did not");
            Assert.True(CombatRules.MovingMatchesOrExplains(0, 1, 0, true, 1), "neither cast; the flyer said why and the re-order cast");
            Assert.True(!CombatRules.MovingMatchesOrExplains(1, 0, 0, true, 1), "the walker cast, the flyer did not: a Flight veto");
            Assert.True(!CombatRules.MovingMatchesOrExplains(0, 1, 0, false, 1), "silent: no new message (the S17 flyer)");
            Assert.True(!CombatRules.MovingMatchesOrExplains(0, 1, 0, true, 0), "the walker's re-order cast, the flyer's did not");
            Assert.True(!CombatRules.MovingMatchesOrExplains(0, 1, 2, false, 0), "two casts from one order");
            Assert.True(!CombatRules.MovingMatchesOrExplains(0, 1, 0, true, 2), "two casts from the re-order");
        }

        public static void TheSpentCellNeedsARealSpentTurnAndCostsNothing()
        {
            Assert.True(CombatRules.SpentShown(true, .01f, true), "the move action spent through play, standard action kept");
            Assert.True(!CombatRules.SpentShown(true, 5.35f, true), "s17-r2a's walk left 5.35 m");
            Assert.True(!CombatRules.SpentShown(true, 0f, false), "the standard action gone too (a double move)");
            Assert.True(!CombatRules.SpentShown(false, 0f, true), "a stale turn object");
            Assert.True(CombatRules.SpentShown(true, .1003f, true), "cand-1: the Wings flyer's 0.10 m that orders under 0.2 m do not move");
            Assert.True(!CombatRules.SpentShown(true, .25f, true), "a quarter metre left");
            Assert.True(CombatRules.SpentRefusal(0, 0f, true, 9.14f, 9.14f, true, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "no move, no cast, nothing lost, a reason, then the in-range cast");
            Assert.True(!CombatRules.SpentRefusal(0, 2.3f, true, 9.14f, 6.84f, true, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "the S16 flyer moved 2.3 m");
            Assert.True(!CombatRules.SpentRefusal(0, 0f, false, 9.14f, 9.14f, true, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "the standard action lost");
            Assert.True(!CombatRules.SpentRefusal(0, 0f, true, 9.14f, 0f, true, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "the remaining time taken without travel");
            Assert.True(!CombatRules.SpentRefusal(0, 0f, true, .01f, .01f, false, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "silent");
            Assert.True(!CombatRules.SpentRefusal(1, 0f, true, .01f, .01f, true, 1, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "an illegal cast out of range");
            Assert.True(!CombatRules.SpentRefusal(0, 0f, true, .01f, .01f, true, 0, "Flight Tester: Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)."), "the in-range target then got nothing");
            Assert.True(!CombatRules.SpentRefusal(0, 0f, true, 9.14f, 9.14f, true, 1, "Flight Tester: Acid Splash was not used: the approach ended out of reach or sight of the target."), "the generic approach message, not the reason");
            Assert.True(CombatRules.SpentGroundedMatches(0, 1.63f, false, 0, 0, 1.50f, false, 0), "base-11: both walkers spend the standard on the approach, nothing cast");
            Assert.True(!CombatRules.SpentGroundedMatches(0, 1.63f, false, 0, 0, 0f, true, 1), "Flight changed the grounded walker's outcome");
        }

        public static void AGroundOrderIsCarriedWhenItTravelsAsAsked()
        {
            Assert.True(CombatRules.OrderCarried(2f, 1.95f), "2 m asked, 1.95 m travelled");
            Assert.True(!CombatRules.OrderCarried(2f, 0f), "refused or held: nothing travelled");
            Assert.True(!CombatRules.OrderCarried(2f, 1.2f), "stopped short");
            Assert.True(!CombatRules.OrderCarried(2f, 11.87f), "the stale turn-based path (base-10's 6.07 m order walked 11.87 m)");
            Assert.True(!CombatRules.OrderCarried(0f, 0f), "nothing asked");
        }

        public static void PauseAndGroundedComparisons()
        {
            Assert.True(CombatRules.PauseHeld(true, .01f, 1), "held through the pause, then one cast");
            Assert.True(!CombatRules.PauseHeld(true, .4f, 1), "moved during the pause");
            Assert.True(!CombatRules.PauseHeld(false, 0f, 1), "the pause was lifted early");
            Assert.True(!CombatRules.PauseHeld(true, 0f, 0), "no cast after the pause");
            Assert.True(CombatRules.GroundedMatches(1, 3.0f, 1, 3.1f), "same cast, 0.1 m apart");
            Assert.True(!CombatRules.GroundedMatches(1, 3.0f, 0, 3.0f), "Flight active took the cast away");
            Assert.True(!CombatRules.GroundedMatches(0, 0f, 0, 2.3f), "Flight active moved where the walker did not");
            Assert.True(CombatRules.SameHeight(null, null) && CombatRules.SameHeight(.5f, .51f) && !CombatRules.SameHeight(null, .5f), "height identity");
        }
    }
}
