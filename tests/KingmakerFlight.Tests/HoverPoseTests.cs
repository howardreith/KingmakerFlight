using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>The hover stance's leg geometry: relaxed, trailing, bone lengths kept, and independent of the animation.</summary>
    public static class HoverPoseTests
    {
        private static readonly PoseVector Up = new PoseVector(0f, 1f, 0f);
        private static readonly PoseVector Forward = new PoseVector(0f, 0f, 1f);
        private static readonly PoseVector Right = new PoseVector(1f, 0f, 0f);
        private static readonly PoseVector Hip = new PoseVector(0.1f, 1f, 0f);

        public static void TheThighTiltsForwardAndTheLowerLegTrailsBehindTheKnee()
        {
            LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            Assert.True(t.Knee.Y < Hip.Y && t.Knee.Z > Hip.Z, "the knee is below the hip and slightly forward");
            Assert.True(t.Foot.Y < t.Knee.Y && t.Foot.Z < t.Knee.Z, "the foot hangs below and behind the knee");
            Assert.True(t.Foot.Z < Hip.Z, "the foot trails behind the hip");
        }

        public static void TheBoneLengthsAreKept()
        {
            LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.42f, 0.47f, -1f);
            Assert.Near(0.42f, (t.Knee - Hip).Length, "thigh length");
            Assert.Near(0.47f, (t.Foot - t.Knee).Length, "lower leg length");
        }

        public static void TheLegsPartOutwardOnTheirOwnSide()
        {
            LegTargets right = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            LegTargets left = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, -1f);
            Assert.True(right.Foot.X > Hip.X && left.Foot.X < Hip.X, "each foot moves out on its own side");
        }

        public static void TheFeetHangHigherThanAStraightStandingLeg()
        {
            LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            float drop = Hip.Y - t.Foot.Y;
            Assert.True(drop < 0.9f - 0.05f, "the bent legs lift the feet by more than 5 cm relative to a straight 0.9 m leg: drop " + drop);
        }

        public static void TheStanceFollowsTheCharactersOwnAxes()
        {
            // Turned 90 degrees: forward is +x, right is -z.
            LegTargets t = HoverPose.Targets(new PoseVector(0f, 1f, 0f), Up, new PoseVector(1f, 0f, 0f), new PoseVector(0f, 0f, -1f), 0.45f, 0.45f, 1f);
            Assert.True(t.Knee.X > 0f && t.Foot.X < 0f, "forward and trailing along the character's forward axis");
            Assert.True(t.Foot.Z < 0f, "parted along the character's right axis");
        }

        public static void APelvisHighEnoughIsNotRaised()
        {
            Assert.Equal(0f, HoverPose.PelvisLift(1.35f, 1.48f), "the feet already hang above the unit");
            Assert.Equal(0f, HoverPose.PelvisLift(1.35f, 1.41f), "just above the margin");
        }

        public static void ACrouchedPelvisIsRaisedByTheShortfallUpToTheLimit()
        {
            // Run 20261206T193547Z: unit at y 1.35 (0.5 m above ground 0.85), feet would hang at 0.91.
            Assert.Near(0.49f, HoverPose.PelvisLift(1.35f, 0.91f), "raised so the feet sit 5 cm above the unit");
            Assert.Equal(HoverPose.MaxPelvisLift, HoverPose.PelvisLift(1.35f, -1f), "never more than the limit");
        }

        public static void TheStanceBlendsInOverItsFirstThreeTenthsOfASecond()
        {
            Assert.Equal(0f, HoverPose.Weight(0f), "not at takeoff");
            Assert.Near(0.5f, HoverPose.Weight(0.15f), "halfway");
            Assert.Equal(1f, HoverPose.Weight(0.3f), "full");
            Assert.Equal(1f, HoverPose.Weight(10f), "stays full");
            Assert.Equal(0f, HoverPose.Weight(-1f), "never negative");
        }
    }
}
