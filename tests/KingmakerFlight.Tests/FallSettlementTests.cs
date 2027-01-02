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

        public static void AnUnsafeOrFailedPlacementEndsTheDamageEvenIfTheRestoreLaterSucceeds()
        {
            foreach (string detail in new[]
            {
                Restored + "; placement failed: no floor",
                Restored + "; carrier restore failed: x",
                Restored + "; placement state unreadable: x",
                Restored + "; carrier restored, placement waits for the unit to return to the scene",
            })
            {
                var fall = new FallSettlement(7, 10.0);
                fall.ReleaseStarting(7, FallSettlement.LandingReason);
                fall.Event("release-pending", detail, -1);
                Assert.True(!fall.Live && !fall.Contact, "ended at once: " + detail);
                fall.Event("released", Restored, -1);
                Assert.True(!fall.Settle(10.5, true, false, 5.0) && !fall.Settled, "a later restore cannot revive it: " + detail);
            }
        }

        public static void AfterContactAnyFurtherFlightEventEndsTheDamage()
        {
            var flown = Landed();
            flown.Event("altitude", null, 9);
            Assert.True(!flown.Live && !flown.Settle(10.1, true, false, 5.0), "a new flight between contact and the damage");
            var released = Landed();
            released.ReleaseStarting(9, FallSettlement.LandingReason);
            Assert.True(!released.Live && !released.Settled, "another release between contact and the damage");
            var again = Landed();
            again.Event("released", Restored, -1);
            Assert.True(!again.Live && !again.Settled, "a second released event");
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
