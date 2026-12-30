using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 23 (Codex R2-F2): only the same flight's completed landing authorises a fall's damage, once.</summary>
    public static class FallSettlementTests
    {
        private const string Restored = FallSettlement.LandingReason;

        private static FallSettlement Landed()
        {
            var fall = new FallSettlement(7, 10.0);
            fall.ReleaseStarting(7, FallSettlement.LandingReason);
            fall.Event("released", Restored, -1);
            return fall;
        }

        public static void TheSameFlightsCompletedLandingSettlesOnce()
        {
            var fall = Landed();
            Assert.True(fall.Contact && fall.Live, "contact after the restore");
            Assert.True(fall.Settle(10.1, true, false, 5.0), "settles once grounded");
            Assert.True(!fall.Settle(10.2, true, false, 5.0) && fall.Settled && fall.Cancelled == null, "never twice");
        }

        public static void APendingReleaseWaitsThenCompletes()
        {
            var fall = new FallSettlement(7, 10.0);
            fall.ReleaseStarting(7, FallSettlement.LandingReason);
            fall.Event("release-pending", Restored + "; placement failed: no floor", -1);
            Assert.True(fall.Live && !fall.Contact && !fall.Settle(12.0, true, false, 5.0), "a pending release is not contact");
            fall.Event("released", Restored, -1);
            Assert.True(fall.Settle(12.5, true, false, 5.0), "then the completed restore settles");
        }

        public static void APendingReleaseThatNeverCompletesEndsWithoutDamage()
        {
            var fall = new FallSettlement(7, 10.0);
            fall.ReleaseStarting(7, FallSettlement.LandingReason);
            fall.Event("release-pending", Restored + "; placement failed", -1);
            Assert.True(!fall.Settle(15.01, true, false, 5.0) && !fall.Live && !fall.Settled, "the time ran out: no damage");
            fall.Event("released", Restored, -1);
            Assert.True(!fall.Settle(15.2, true, false, 5.0) && !fall.Settled, "a late restore cannot revive it");
        }

        public static void YieldedForeignAndGoneReleasesNeverInjure()
        {
            foreach (string detail in new[]
            {
                Restored + "; carrier taken by another writer (3.1) before placement, left unchanged",
                Restored + "; a native writer is acting on the unit's height, left unchanged",
                Restored + "; entity gone, nothing written",
                Restored + "; another writer wrote during Flight's restore (2.0), nothing placed",
            })
            {
                var fall = new FallSettlement(7, 10.0);
                fall.ReleaseStarting(7, FallSettlement.LandingReason);
                fall.Event("released", detail, -1);
                Assert.True(!fall.Live && !fall.Contact && !fall.Settle(10.1, true, false, 5.0), "no damage: " + detail);
            }
        }

        public static void AnotherReasonOrFlightNeverInjures()
        {
            var lost = new FallSettlement(7, 10.0);
            lost.ReleaseStarting(7, "SourceLost");
            lost.Event("released", "SourceLost", -1);
            Assert.True(!lost.Settle(10.1, true, false, 5.0) && !lost.Settled, "a source loss first");

            var disabled = new FallSettlement(7, 10.0);
            disabled.ReleaseStarting(7, "Disabled");
            Assert.True(!disabled.Live, "disabled before the landing");

            var other = new FallSettlement(7, 10.0);
            other.ReleaseStarting(8, FallSettlement.LandingReason);
            Assert.True(!other.Live, "another flight's release");

            var later = new FallSettlement(7, 10.0);
            later.Event("altitude", null, 9);
            Assert.True(!later.Live, "a later flight of the same character");

            var unarmed = new FallSettlement(7, 10.0);
            unarmed.Event("released", Restored, -1);
            Assert.True(!unarmed.Live && !unarmed.Contact, "a release whose start was not seen is not contact");
        }

        public static void GoneOrAirborneAgainBeforeTheDamageNeverInjures()
        {
            var gone = Landed();
            Assert.True(!gone.Settle(10.1, false, false, 5.0) && !gone.Live && !gone.Settled, "the character gone");
            var again = Landed();
            Assert.True(!again.Settle(10.1, true, true, 5.0) && !again.Live && !again.Settled, "airborne again");
        }

        public static void NoLandingInTimeEndsWithoutDamage()
        {
            var fall = new FallSettlement(7, 10.0);
            Assert.True(!fall.Settle(14.9, true, true, 5.0) && fall.Live, "still waiting inside the time");
            Assert.True(!fall.Settle(15.1, true, true, 5.0) && !fall.Live && !fall.Settled, "ended at the time");
        }
    }
}
