using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Continuation 2 (Pro review R46): a click while a moving flyer's preview is finding its route was lost. The route of a
    /// reversal is kept while the flyer moves backwards along the line of its first piece, and a click made while the route
    /// is being found again is held for its search with the price last shown.
    /// </summary>
    public static class MovingPreviewTests
    {
        private static RoutePoint P(float x, float z) => new RoutePoint(x, 0f, z);

        public static void AReversalKeepsItsRouteWhileTheFlyerMovesAwayAlongItsLine()
        {
            // The return was found from (0, 0) back to (-5, 0); the outbound carries the flyer on towards +x.
            RoutePoint start = P(0f, 0f), next = P(-5f, 0f);
            for (float travelled = 0f; travelled <= 4f; travelled += 0.1f)
                Assert.True(AimRoute.KeepsFirstPiece(start, next, P(travelled, 0.05f)),
                    "kept " + travelled.ToString("0.0") + " m on along the line (before R46 the route was searched again after 0.3 m)");
            Assert.True(AimRoute.KeepsFirstPiece(start, next, P(-2f, 0.2f)), "a flyer between the start and the next point, near the line");
        }

        public static void ARouteIsSearchedAgainOffItsLineOrPastItsNextPoint()
        {
            RoutePoint start = P(0f, 0f), next = P(-5f, 0f);
            Assert.True(!AimRoute.KeepsFirstPiece(start, next, P(1f, 0.35f)), "0.35 m to the side of the line");
            Assert.True(!AimRoute.KeepsFirstPiece(start, next, P(-5.2f, 0f)), "past the next point");
            Assert.True(!AimRoute.KeepsFirstPiece(start, P(0.01f, 0f), P(0f, 0f)), "a first piece too short to have a line");
        }

        public static void AClickWhileTheRouteIsFoundAgainIsHeldWithThePriceLastShown()
        {
            Assert.True(AimApproval.HoldsForSearch(true, 10f, 10.3f), "an allowed price shown 0.3 s before the click: the click is held");
            Assert.True(!AimApproval.HoldsForSearch(true, 10f, 10.6f), "shown 0.6 s before: the click approves nothing (asked to click again)");
            Assert.True(!AimApproval.HoldsForSearch(true, null, 10f), "no allowed price shown: nothing to approve");
            Assert.True(!AimApproval.HoldsForSearch(false, 10f, 10.1f), "a refusal that is not the search: decided as it stands");
        }
    }
}
