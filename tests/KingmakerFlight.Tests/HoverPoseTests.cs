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

        private static float LowerFootAt(PoseVector hip, float fold) =>
            HoverPose.Targets(hip, Up, Forward, Right, 0.45f, 0.45f, 1f, fold).Foot.Y;

        public static void HipsHighEnoughNeedNoFold()
        {
            // Unit at y 1.35; the relaxed legs from a hip at 2.25 hang well above it.
            var hip = new PoseVector(0.1f, 2.25f, 0f);
            Assert.Equal(0f, HoverPose.Fold(k => LowerFootAt(hip, k), 1.35f), "no fold");
        }

        public static void CrouchedHipsFoldTheLegsJustEnoughToKeepTheFeetAboveTheUnit()
        {
            // Run 20261206T193547Z: the combat crouch put the relaxed feet below the unit at 0.5 m altitude.
            var hip = new PoseVector(0.1f, 1.95f, 0f);
            float fold = HoverPose.Fold(k => LowerFootAt(hip, k), 1.35f);
            Assert.True(fold > 0f && fold < 1f, "a partial fold: " + fold);
            Assert.True(LowerFootAt(hip, fold) >= 1.35f + HoverPose.MinFootAboveRoot - 1e-4f, "the feet sit at the margin");
            Assert.True(LowerFootAt(hip, fold - 0.01f) < 1.35f + HoverPose.MinFootAboveRoot, "and no more fold than that");
        }

        public static void FullFoldIsTheLimitAndTheFeetStillTrail()
        {
            var hip = new PoseVector(0.1f, 1.40f, 0f);
            Assert.Equal(1f, HoverPose.Fold(k => LowerFootAt(hip, k), 1.35f), "never past full fold");
            LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, 0.45f, 0.45f, 1f, 1f);
            Assert.True(t.Foot.Z < hip.Z, "the foot still trails the hip at full fold");
            Assert.Near(0.45f, (t.Knee - hip).Length, "thigh length kept");
            Assert.Near(0.45f, (t.Foot - t.Knee).Length, "lower leg length kept");
        }

        public static void ALongThighOverAShortShinStillTrailsAtFullFold()
        {
            // Codex round 4: a 0.50 m thigh over a 0.40 m shin put the foot about 4 cm ahead of the hip at 60 degrees.
            var hip = new PoseVector(0.1f, 1.4f, 0f);
            foreach (float[] lengths in new[] { new[] { 0.50f, 0.40f }, new[] { 0.55f, 0.35f }, new[] { 0.40f, 0.50f }, new[] { 0.55f, 0.14f } })
            {
                LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, lengths[0], lengths[1], 1f, 1f);
                Assert.True(t.Foot.Z <= hip.Z - HoverPose.MinFoldedTrail + 1e-4f, "the foot trails the hip (" + lengths[0] + "/" + lengths[1] + "): " + (t.Foot.Z - hip.Z));
                Assert.Near(lengths[0], (t.Knee - hip).Length, "thigh length kept");
                Assert.Near(lengths[1], (t.Foot - t.Knee).Length, "shin length kept");
            }

            Assert.Equal(HoverPose.FoldedThighForwardDegrees, HoverPose.FoldedThighForward(0.45f, 0.45f), "equal lengths keep the full fold");
        }

        public static void UnusualProportionsTrailAtEveryFold()
        {
            var hip = new PoseVector(0.1f, 1.4f, 0f);
            foreach (float[] lengths in new[] { new[] { 0.55f, 0.14f }, new[] { 0.50f, 0.40f }, new[] { 0.45f, 0.45f } })
                foreach (float fold in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
                {
                    LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, lengths[0], lengths[1], 1f, fold);
                    Assert.True(t.Foot.Z <= hip.Z - HoverPose.MinFoldedTrail + 1e-4f,
                        "the foot trails the hip (" + lengths[0] + "/" + lengths[1] + " at fold " + fold + "): " + (t.Foot.Z - hip.Z));
                }

            Assert.Equal(HoverPose.ThighForwardDegrees, HoverPose.ThighForwardAt(0f, 0.45f, 0.45f), "equal legs keep the relaxed tilt");
        }

        public static void OnlyExactlyUniformPositiveScalesAreAccepted()
        {
            Assert.True(HoverPose.IsUniformScale(1f, 1f, 1f) && HoverPose.IsUniformScale(100f, 100f, 100.005f), "uniform within noise");
            Assert.True(!HoverPose.IsUniformScale(1f, 1.009f, 1f), "a 0.9% stretch is refused");
            Assert.True(!HoverPose.IsUniformScale(1f, 1f, -1f), "a mirrored axis is refused");
            Assert.True(!HoverPose.IsUniformScale(0f, 0f, 0f), "a zero scale is refused");
            // Codex round 11: eight ancestors each within the old 1% tolerance accumulated a 7.4% stretch; now each is refused.
            float stretch = 1f;
            for (int i = 0; i < 8; i++) { Assert.True(!HoverPose.IsUniformScale(1f, 1.009f, 1f), "level " + i); stretch *= 1.009f; }
            Assert.True(stretch > 1.07f, "the accumulated stretch the old tolerance allowed");
        }

        public static void FoldingRaisesTheFeet()
        {
            var hip = new PoseVector(0.1f, 2f, 0f);
            float previous = float.MinValue;
            for (int i = 0; i <= 10; i++)
            {
                float y = LowerFootAt(hip, i / 10f);
                Assert.True(y > previous, "the foot rises as the fold grows");
                previous = y;
            }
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
