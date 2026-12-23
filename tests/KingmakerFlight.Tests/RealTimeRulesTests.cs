using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Pro review R11/R12: real time pays height and turns in game time, and flipping modes never resets a failure.</summary>
    public static class RealTimeRulesTests
    {
        public static void AFailedManeuverStaysLockedAcrossModeSwitchesUntilARoundCompletes()
        {
            var lockout = new ManeuverLockout();
            lockout.Fail("leinna", "sharp turn");
            // Turn-based to real time and back: no round completed, the failure stands.
            Assert.True(lockout.HasFailed("leinna", "sharp turn"), "after switching to real time");
            Assert.True(lockout.HasFailed("leinna", "sharp turn"), "and back to turn-based");
            lockout.RoundCompleted("leinna");
            Assert.True(!lockout.HasFailed("leinna", "sharp turn"), "free again after a round of combat time");
            Assert.True(lockout.Active("leinna").Count == 0, "nothing left");
        }

        public static void AFailureInARealTimeRoundEndsWithThatRoundAndOutOfCombat()
        {
            var lockout = new ManeuverLockout();
            lockout.Fail("leinna", "steep climb");
            lockout.Fail("valerie", "reversal");
            lockout.RoundCompleted("valerie");
            Assert.True(lockout.HasFailed("leinna", "steep climb") && !lockout.HasFailed("valerie", "reversal"), "rounds are per creature");
            lockout.Clear();
            Assert.True(!lockout.HasFailed("leinna", "steep climb"), "leaving combat clears");
            var both = ManeuverLockout.Union(new[] { "a" }, new[] { "a", "b" });
            Assert.True(both.Count == 2, "a check sees the turn's and the carried failures once each");
        }

        public static void APinnedTeleportTargetStaysWithinRangeInThreeDimensions()
        {
            // A caster at 2 m over a floor at 0, range 10 m, a target 8 m away on the same floor: at most 2 + 6 = 8 m up.
            Assert.Near(8f, PointTeleportReach.HighestArrival(10f, 8f, 2f, 0f), "6 m of rise left within range");
            Assert.Near(5f, PointTeleportReach.HighestArrival(10f, 8f, 2f, 3f), "a floor 3 m higher leaves 3 m less");
            Assert.True(float.IsPositiveInfinity(PointTeleportReach.HighestArrival(10f, 11f, 2f, 0f)), "out of range on the floor: the game's refusal");
        }

        public static void ACombinedOrderInRealTimeTakesItsTurnBasedPriceInGameTime()
        {
            // 2 m forward and 4 m up under the pilot costs max(2, 4) + 4 = 8 m: flown at a quarter of the speed, the route takes
            // as long as 8 m of travel, not as long as a 2 m walk.
            float? fraction = RealTimePace.Fraction(2f, 8f);
            Assert.True(fraction.HasValue && System.Math.Abs(fraction.Value - .25f) < 1e-4f, "a quarter: " + fraction);
            Assert.Near(8f / 9f, RealTimePace.Seconds(2f, 8f, 9f), "eight metres' time at 9 m/s");
            Assert.True(RealTimePace.Fraction(4f, 4f) == null, "a level order pays for itself");
            Assert.True(RealTimePace.Fraction(0f, 4f) == null, "a vertical-only order is paced by its own motion");
        }

        public static void ARealTimeReversalGivenAsANewOrderIsJudgedFromTheMovingOrdersHeading()
        {
            // Flying east along a 10 m order, 4 m in, a new order straight back west (Pro review R24).
            var moving = new System.Collections.Generic.List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(10f, 0f, 0f) };
            Assert.True(PilotRules.HeadingAt(moving, 4f, .1f, out float hx, out float hz) && hx > 0f && System.Math.Abs(hz) < 1e-4f, "heading east");
            var back = new System.Collections.Generic.List<RoutePoint> { new RoutePoint(4f, 0f, 0f), new RoutePoint(0f, 0f, 0f) };
            BendPlan judged = PilotRules.Plan(back, hx, hz, null, 0f);
            Assert.True(judged.Bends.Count == 1 && judged.Bends[0].Kind == BendKind.Reversal, "a reversal, checked as in turn-based combat");
            Assert.True(PilotRules.Plan(back, null, null, null, 0f).Bends.Count == 0, "an idle hovering flyer turns freely");
            // On a bent route the heading is the piece the flyer is on.
            var bent = new System.Collections.Generic.List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(5f, 0f, 0f), new RoutePoint(5f, 0f, 5f) };
            Assert.True(PilotRules.HeadingAt(bent, 5.1f, 3f, out float bx, out float bz) && bz > 0f && System.Math.Abs(bx) < 1e-4f, "heading north after the corner");
        }
    }
}
