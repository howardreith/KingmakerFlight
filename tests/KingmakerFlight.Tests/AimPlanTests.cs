using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The mouse elevation gesture and the combined order's quote.</summary>
    public static class AimPlanTests
    {
        private static readonly AltitudeLimits Limits = new AltitudeLimits(0.5f, 9f);

        public static void VerticalMotionStepsWholeMetresAfterADeadZone()
        {
            Assert.Equal(3f, AimGesture.TargetHeight(3f, 0f, Limits), "no motion");
            Assert.Equal(3f, AimGesture.TargetHeight(3f, 12f, Limits), "inside the dead zone");
            Assert.Equal(3f, AimGesture.TargetHeight(3f, -11f, Limits), "inside the dead zone, down");
            Assert.Equal(4f, AimGesture.TargetHeight(3f, 13f, Limits), "just past it: one metre up");
            Assert.Equal(4f, AimGesture.TargetHeight(3f, 51f, Limits), "still one metre (stable steps)");
            Assert.Equal(5f, AimGesture.TargetHeight(3f, 53f, Limits), "two metres");
            Assert.Equal(2f, AimGesture.TargetHeight(3f, -13f, Limits), "down lowers");
        }

        public static void TheTargetStaysWithinTheAltitudeLimits()
        {
            Assert.Equal(9f, AimGesture.TargetHeight(8f, 400f, Limits), "ceiling");
            Assert.Equal(0.5f, AimGesture.TargetHeight(1f, -400f, Limits), "lowest airborne height, never the ground");
            Assert.Equal(0.5f, AimGesture.TargetHeight(0.5f, -13f, Limits), "already lowest");
        }

        public static void TheOwnersExampleQuotesSixMetresAndNeedsAllOfThem()
        {
            // A 4 m ordinary route and a climb from 3 m to 5 m, on the flyer's own turn.
            AimQuote five = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 5f);
            Assert.Equal(6f, five.CostMetres, "route plus the climb");
            Assert.True(!five.Allowed && five.Refusal.Contains("not enough movement left"), "5 m left: refused before either leg: " + five.Refusal);
            Assert.True(!AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 5.995f).Allowed, "no slack: 5.995 m does not cover 6 m");
            AimQuote six = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 6f);
            Assert.True(six.Allowed, "6 m left: allowed");
            Assert.Equal(AimSequence.MoveThenClimb, six.Sequence, "in turn-based combat the move first, then the climb");
            Assert.Equal("5.0 m (climbs on arrival) · costs 19.7 ft of 19.7 ft left", AimPlan.Label(six), "label names the sequence");
            Assert.Equal(AimSequence.ClimbThenMove, AimPlan.Quote(3f, 5f, 4f, null, CombatMode.OutOfCombat, false, 0f).Sequence, "out of combat the climb first");
        }

        public static void TheLegOrderFollowsTheHeightChange()
        {
            Assert.Equal(AimSequence.MoveThenDescend, AimPlan.SequenceFor(4f, 5f, 3f), "descent after the move");
            Assert.Equal(AimSequence.MoveOnly, AimPlan.SequenceFor(4f, 3f, 3f), "level move");
            Assert.Equal(AimSequence.VerticalOnly, AimPlan.SequenceFor(0f, 3f, 6f), "above its own ground point");
            Assert.Equal(3f, AimPlan.Quote(3f, 6f, 0f, null, CombatMode.TurnBased, true, 10f).CostMetres, "a vertical-only order costs its height");
        }

        public static void OutOfCombatIsFreeAndOtherTurnsOrBadRoutesAreRefused()
        {
            AimQuote free = AimPlan.Quote(3f, 5f, 12f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.True(free.Allowed && !free.Charged && free.CostMetres == 0f, "free out of combat");
            Assert.True(AimPlan.Label(free).Contains("free out of combat"), AimPlan.Label(free));
            AimQuote notMine = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, false, 30f);
            Assert.True(!notMine.Allowed && notMine.Refusal.Contains("not this character's turn"), "out of turn");
            AimQuote unreachable = AimPlan.Quote(3f, 5f, 0f, "no route to that point", CombatMode.TurnBased, true, 30f);
            Assert.True(!unreachable.Allowed && AimPlan.Label(unreachable).Contains("refused: no route to that point"), "unreachable");
            AimQuote nothing = AimPlan.Quote(3f, 3f, 0f, null, CombatMode.OutOfCombat, false, 0f);
            Assert.True(!nothing.Allowed, "no route and no height change is nothing to do");
            AimQuote blocked = AimPlan.Quote(3f, 5f, 4f, null, CombatMode.TurnBased, true, 30f, "the character is not airborne");
            Assert.True(blocked.Refusal == "the character is not airborne", "another refusal comes first");
        }
    }
}
