using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// What the aim's preview shows (Sprint 08, <see cref="AimPlan.Shown"/>): allowed (green), a neutral cue while nothing
    /// has decided the order (its route still being found, or no change asked), or refused (red) for a confirmed refusal.
    /// </summary>
    public static class AimShownTests
    {
        private static AimQuote OutOfCombat(float from, float to, float route, string problem, string other = null) =>
            AimPlan.Quote(from, to, route, problem, CombatMode.OutOfCombat, false, 0f, other);

        public static void APendingRouteIsNeutralNotRefused()
        {
            AimQuote quote = OutOfCombat(3f, 5f, 0f, AimRoute.Pending);
            Assert.True(!quote.Allowed && quote.Unsettled, "not allowed, but nothing refused it");
            Assert.Equal(AimShown.Neutral, AimPlan.Shown(quote), "drawn neutral");
            Assert.True(!AimPlan.Label(quote).Contains("refused"), "the label does not say refused: " + AimPlan.Label(quote));
            Assert.Contains(AimRoute.Pending, AimPlan.Label(quote), "it says the route is being found");
        }

        public static void AnAgentBusyWithItsOwnSearchIsNeutral()
        {
            Assert.Equal(AimShown.Neutral, AimPlan.Shown(OutOfCombat(3f, 4f, 0f, AimRoute.AgentBusy)), "a route not asked yet is unknown, not refused");
        }

        public static void TheFlyersOwnPointAndHeightIsNeutral()
        {
            AimQuote quote = OutOfCombat(3f, 3f, 0f, null);
            Assert.Equal(AimShown.Neutral, AimPlan.Shown(quote), "crossing the current height above the flyer is not a refusal");
            Assert.True(!quote.Allowed, "a click on it still does nothing");
            Assert.Contains(AimPlan.CurrentHeightHint, AimPlan.Label(quote), "the label says it is the current height");
            Assert.Equal(AimShown.Allowed, AimPlan.Shown(OutOfCombat(3f, 4f, 0f, null)), "a metre up is allowed");
            Assert.Equal(AimShown.Allowed, AimPlan.Shown(OutOfCombat(3f, 2f, 0f, null)), "a metre down is allowed");
        }

        public static void ADistantPointAtTheCurrentHeightIsLevelTravel()
        {
            AimQuote quote = OutOfCombat(3f, 3f, 8f, null);
            Assert.True(quote.Allowed && quote.Sequence == AimSequence.MoveOnly, "level travel is a legal order");
            Assert.Equal(AimShown.Allowed, AimPlan.Shown(quote), "drawn allowed");
        }

        public static void AConfirmedRefusalIsRed()
        {
            Assert.Equal(AimShown.Refused, AimPlan.Shown(OutOfCombat(3f, 5f, 0f, AimRoute.NoRoute)), "no route is a refusal");
            AimQuote other = OutOfCombat(3f, 5f, 0f, AimRoute.Pending, "the character is not airborne");
            Assert.Equal(AimShown.Refused, AimPlan.Shown(other), "another refusal wins over a pending route");
            Assert.True(!other.Unsettled, "and is not neutral");
            AimQuote dear = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 1f);
            Assert.Equal(AimShown.Refused, AimPlan.Shown(dear), "not enough movement is a refusal");
        }

        public static void KnownRefusalsAreNotHiddenByAPendingRoute()
        {
            AimQuote otherTurn = AimPlan.Quote(3f, 5f, 0f, AimRoute.Pending, CombatMode.TurnBased, false, 9f);
            Assert.Equal(AimShown.Refused, AimPlan.Shown(otherTurn), "another character's turn is known whatever the route");
            AimQuote tooHigh = AimPlan.Quote(3f, 8f, 0f, AimRoute.Pending, CombatMode.TurnBased, true, 4f);
            Assert.Equal(AimShown.Refused, AimPlan.Shown(tooHigh), "5 m of height alone does not fit 4 m left");
            Assert.Contains("not enough movement left", tooHigh.Refusal, "and says so");
            Assert.Equal(AimShown.Neutral, AimPlan.Shown(AimPlan.Quote(3f, 5f, 0f, AimRoute.Pending, CombatMode.TurnBased, true, 9f)), "an affordable height with the route pending stays neutral");
        }

        public static void AClickOnANeutralAimApprovesNothing()
        {
            AimApproval approval = AimApproval.Of(OutOfCombat(3f, 5f, 0f, AimRoute.Pending));
            Assert.Equal(AimRoute.Pending, approval.Refusal(OutOfCombat(3f, 5f, 4f, null), 3f, false), "the order found afterwards was never shown");
        }
    }
}
