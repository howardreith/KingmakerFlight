using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The hover stance's leg geometry (Sprint 06): the legs hang beneath the hips, are drawn up only for clearance over
    /// the reference surface, sweep rearward in travel, keep their bone lengths and never depend on the animation.
    /// </summary>
    public static class HoverPoseTests
    {
        private static readonly PoseVector Up = new PoseVector(0f, 1f, 0f);
        private static readonly PoseVector Forward = new PoseVector(0f, 0f, 1f);
        private static readonly PoseVector Right = new PoseVector(1f, 0f, 0f);
        private static readonly PoseVector Hip = new PoseVector(0.1f, 1f, 0f);

        private static float Degrees(PoseVector a, PoseVector b) =>
            (float)(Math.Acos(Math.Max(-1.0, Math.Min(1.0, PoseVector.Dot(a.Normalized, b.Normalized)))) * 180.0 / Math.PI);

        private static float KneeBend(PoseVector hip, LegTargets t) => Degrees(t.Knee - hip, t.Foot - t.Knee);

        private static float FromStraightDown(PoseVector direction) => Degrees(direction, new PoseVector(0f, -1f, 0f));

        public static void TheLegsHangBeneathTheHipsWithOnlySlightlyRelaxedKnees()
        {
            foreach (float side in new[] { 1f, -1f })
            {
                LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, side);
                Assert.True(FromStraightDown(t.Knee - Hip) <= 10f, "the thigh hangs mostly downward (" + side + "): " + FromStraightDown(t.Knee - Hip));
                Assert.True(FromStraightDown(t.Foot - t.Knee) <= 20f, "the lower leg continues generally downward (" + side + "): " + FromStraightDown(t.Foot - t.Knee));
                float bend = KneeBend(Hip, t);
                Assert.True(bend >= 8f && bend <= 25f, "the knee is only slightly relaxed (" + side + "): " + bend);
                Assert.True(t.Foot.Y < t.Knee.Y - 0.4f, "the foot hangs well below the knee");
                Assert.True(Hip.Y - t.Knee.Y > 0.44f, "the knee is not lifted toward a seat");
            }
        }

        public static void TheHangingStanceIsNotTheOldSeatedOne()
        {
            // Sprint 03's relaxed stance bent the knees 45 degrees and its fold 140; the owner read both as sitting.
            LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            Assert.True(KneeBend(Hip, t) < 20f, "far less than the old 45 degree knee");
            Assert.True(Hip.Y - t.Foot.Y > 0.88f, "the legs hang nearly their full 0.9 m: " + (Hip.Y - t.Foot.Y));
        }

        public static void TheKneeIsSlightlyForwardAndTheFootTrailsTheHip()
        {
            LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            Assert.True(t.Knee.Y < Hip.Y && t.Knee.Z > Hip.Z, "the knee is below the hip and slightly forward");
            Assert.True(t.Foot.Y < t.Knee.Y && t.Foot.Z < t.Knee.Z, "the foot hangs below and behind the knee");
            Assert.True(t.Foot.Z < Hip.Z && t.Foot.Z > Hip.Z - 0.12f, "the foot trails the hip only slightly: " + (t.Foot.Z - Hip.Z));
        }

        public static void OneLegHangsALittleMoreRelaxedThanTheOther()
        {
            LegTargets right = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            LegTargets left = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, -1f);
            Assert.True(KneeBend(Hip, left) > KneeBend(Hip, right) + 5f, "the left knee is a little more relaxed");
            Assert.True(KneeBend(Hip, left) <= 25f, "and still only slightly bent: " + KneeBend(Hip, left));
        }

        public static void TheBoneLengthsAreKept()
        {
            foreach (float fold in new[] { 0f, 0.3f, 1f })
                foreach (float travel in new[] { 0f, 1f })
                {
                    LegTargets t = HoverPose.Targets(Hip, Up, Forward, Right, 0.42f, 0.47f, -1f, fold, travel);
                    Assert.Near(0.42f, (t.Knee - Hip).Length, "thigh length");
                    Assert.Near(0.47f, (t.Foot - t.Knee).Length, "lower leg length");
                }
        }

        public static void TheLegsPartOutwardOnTheirOwnSide()
        {
            LegTargets right = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f);
            LegTargets left = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, -1f);
            Assert.True(right.Foot.X > Hip.X && left.Foot.X < Hip.X, "each foot moves out on its own side");
        }

        public static void TheStanceFollowsTheCharactersOwnAxes()
        {
            // Turned 90 degrees: forward is +x, right is -z.
            LegTargets t = HoverPose.Targets(new PoseVector(0f, 1f, 0f), Up, new PoseVector(1f, 0f, 0f), new PoseVector(0f, 0f, -1f), 0.45f, 0.45f, 1f);
            Assert.True(t.Knee.X > 0f && t.Foot.X < 0f, "forward and trailing along the character's forward axis");
            Assert.True(t.Foot.Z < 0f, "parted along the character's right axis");
        }

        public static void TravelSweepsTheLegsModestlyRearwardWithoutFoldingThem()
        {
            foreach (float side in new[] { 1f, -1f })
            {
                LegTargets still = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, side);
                LegTargets moving = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, side, 0f, 1f);
                Assert.True(moving.Knee.Z < still.Knee.Z && moving.Knee.Z <= Hip.Z + 0.01f, "the thigh swings back to or behind the hip");
                Assert.True(moving.Foot.Z < still.Foot.Z - 0.1f, "the feet trail further");
                Assert.True(FromStraightDown(moving.Knee - Hip) <= 12f && FromStraightDown(moving.Foot - moving.Knee) <= 30f, "a modest sweep, the legs still hanging down");
                Assert.True(KneeBend(Hip, moving) <= 30f, "the knees stay nearly straight: " + KneeBend(Hip, moving));
                Assert.True(Hip.Y - moving.Foot.Y > 0.82f, "the feet stay low under the body (no walk or run pose): " + (Hip.Y - moving.Foot.Y));
            }

            LegTargets half = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f, 0f, 0.5f);
            LegTargets none = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f), full = HoverPose.Targets(Hip, Up, Forward, Right, 0.45f, 0.45f, 1f, 0f, 1f);
            Assert.True(half.Foot.Z < none.Foot.Z && half.Foot.Z > full.Foot.Z, "the sweep grows with the travel weight");
        }

        public static void TheTravelWeightEasesInAndOutWithSpeedAndHoldsWhilePaused()
        {
            float weight = 0f;
            weight = HoverPose.TravelWeight(weight, 3f, HoverPose.TravelBlendSeconds / 2f);
            Assert.Near(0.5f, weight, "half way in after half the blend time at speed");
            weight = HoverPose.TravelWeight(weight, 3f, 10f);
            Assert.Equal(1f, weight, "full, and never past it");
            Assert.Equal(1f, HoverPose.TravelWeight(weight, 0f, 0f), "a frame without game time changes nothing");
            weight = HoverPose.TravelWeight(weight, HoverPose.TravelSpeed * 0.5f, HoverPose.TravelBlendSeconds / 2f);
            Assert.Near(0.5f, weight, "easing out below the travel speed");
            Assert.Equal(0f, HoverPose.TravelWeight(weight, 0f, 10f), "back to the hanging stance, never below it");
            Assert.Equal(0f, HoverPose.TravelWeight(0f, HoverPose.TravelSpeed * 0.99f, 1f), "a drift under the travel speed is not travel");
        }

        private const float Thigh = 0.45f, Shin = 0.45f;

        // The lower ankle's height less what it must reach, as the overlay asks HoverPose.Fold.
        private static Func<float, float> AnkleOver(PoseVector hip, float surface, float footDrop, float travel = 0f) => fold =>
            Math.Min(HoverPose.Targets(hip, Up, Forward, Right, Thigh, Shin, 1f, fold, travel).Foot.Y, HoverPose.Targets(hip, Up, Forward, Right, Thigh, Shin, -1f, fold, travel).Foot.Y)
            - HoverPose.RequiredAnkleHeight(surface, footDrop);

        public static void AtComfortableAltitudeTheLegsNeverFoldWhateverTheHipsDo()
        {
            // The unit at 3 m over a surface at 0: standing hips (1.0 m above the unit) and a deep combat crouch (0.4 m).
            foreach (float hipAboveUnit in new[] { 1.0f, 0.7f, 0.4f })
            {
                var hip = new PoseVector(0.1f, 3f + hipAboveUnit, 0f);
                Assert.Equal(0f, HoverPose.Fold(AnkleOver(hip, 0f, 0.1f), 0f), "no fold at 3 m with hips " + hipAboveUnit + " m above the unit");
            }
        }

        public static void AtTheLowestHoverStandingHipsNeedNoFold()
        {
            // 0.5 m above the surface, hips at standing height: the hanging feet clear the ground by half a metre.
            var hip = new PoseVector(0.1f, 0.5f + 1.0f, 0f);
            Assert.Equal(0f, HoverPose.Fold(AnkleOver(hip, 0f, 0.1f), 0f), "no fold");
        }

        public static void ACrouchAtTheLowestHoverFoldsOnlyAsMuchAsClearanceNeeds()
        {
            // Run 20261206T193547Z: in turn-based combat the hips sat about 0.38 m above the unit at 0.5 m altitude.
            var hip = new PoseVector(0.1f, 0.5f + 0.38f, 0f);
            Func<float, float> over = AnkleOver(hip, 0f, 0.1f);
            float fold = HoverPose.Fold(over, 0f);
            Assert.True(fold > 0f && fold < 0.75f, "a partial fold: " + fold);
            Assert.True(over(fold) >= -1e-4f, "the feet reach the clearance");
            Assert.True(over(fold - 0.01f) < 0f, "and no more fold than that");
            // What that fold looks like: lower legs trailing, thighs still mostly down, nothing like a seat.
            LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, Thigh, Shin, 1f, fold);
            Assert.True(FromStraightDown(t.Knee - hip) <= 20f, "the thighs stay mostly down: " + FromStraightDown(t.Knee - hip));
            Assert.True(t.Foot.Y < t.Knee.Y, "the feet stay below the knees");
            Assert.True(t.Foot.Z < hip.Z, "the feet trail");
        }

        public static void TheClearanceIsMeasuredFromTheSurfaceForTheWholeFoot()
        {
            Assert.Near(2f + HoverPose.MinFootClearance + 0.12f + HoverPose.SoleBelowBone, HoverPose.RequiredAnkleHeight(2f, 0.12f), "surface, clearance, toe drop and sole");
            Assert.Near(HoverPose.MinFootClearance + HoverPose.DefaultFootDrop, HoverPose.RequiredAnkleHeight(0f, -1f), "a foot without toe bones uses the default drop");
            Assert.Near(HoverPose.MinFootClearance + HoverPose.DefaultFootDrop, HoverPose.RequiredAnkleHeight(0f, float.NaN), "an unmeasured foot uses the default drop");
            Assert.Near(HoverPose.MaxFootDrop, HoverPose.FootDrop(5f), "a far attachment is not the foot");
            // A longer foot needs a little more fold at the same hips.
            var hip = new PoseVector(0.1f, 0.5f + 0.38f, 0f);
            Assert.True(HoverPose.Fold(AnkleOver(hip, 0f, 0.2f), 0f) > HoverPose.Fold(AnkleOver(hip, 0f, 0.05f), 0f), "more drop, more fold");
        }

        public static void ASmallFoldTrailsTheLowerLegsBeforeTheThighsComeForward()
        {
            // At a third of the fold the lower leg has swung well back while the thigh has barely moved.
            float thigh = HoverPose.ThighForwardAt(0.33f, Thigh, Shin), shin = HoverPose.ShinBackAt(0.33f);
            Assert.True(thigh < 10f, "the thigh is still nearly straight down: " + thigh);
            Assert.True(shin > 30f, "the lower leg trails: " + shin);
        }

        public static void WhenEvenFullFoldCannotClearTheGroundNoStanceIsWritten()
        {
            // Owner review of Sprint 06: hips 0.30 m above the surface. At full fold the ankles would still be inside the
            // clearance, so the frame's decision is "not clear" and the overlay writes nothing (the animator's legs stay).
            var hip = new PoseVector(0.1f, 0.30f, 0f);
            Func<float, float> over = AnkleOver(hip, 0f, 0.1f);
            FoldDecision impossible = HoverPose.Resolve(over);
            Assert.Equal(1f, impossible.Fold, "the fold is at its limit");
            Assert.True(over(1f) < 0f, "and the feet would still be inside the clearance there: " + over(1f));
            Assert.True(!impossible.Clear, "so the decision is not clear: no stance may be written");

            // The same rule passes everything that can be met: free hang, a partial fold, and a fold just short of the limit.
            Assert.True(HoverPose.Resolve(AnkleOver(new PoseVector(0.1f, 1.5f, 0f), 0f, 0.1f)).Clear, "standing hips at 0.5 m");
            FoldDecision partial = HoverPose.Resolve(AnkleOver(new PoseVector(0.1f, 0.88f, 0f), 0f, 0.1f));
            Assert.True(partial.Clear && partial.Fold > 0f && partial.Fold < 1f, "a crouch that a partial fold answers");
            float limitHip = 0f;
            for (float y = 0.9f; y > 0.3f; y -= 0.005f)
            {
                if (!HoverPose.Resolve(AnkleOver(new PoseVector(0.1f, y, 0f), 0f, 0.1f)).Clear) break;
                limitHip = y;
            }

            Assert.True(limitHip > 0.55f && limitHip < 0.65f, "the lowest hips the stance can answer for these legs: " + limitHip);
            // Every decision the rule calls clear really is: the lower ankle is at or above what its foot needs.
            for (float y = limitHip; y < 1.6f; y += 0.05f)
            {
                Func<float, float> o = AnkleOver(new PoseVector(0.1f, y, 0f), 0f, 0.1f);
                FoldDecision d = HoverPose.Resolve(o);
                Assert.True(d.Clear && o(d.Fold) >= HoverPose.SolveMargin, "clear, with the margin, at hips " + y);
            }
        }

        public static void TheWrittenFootIsJudgedAsAWholeFoot()
        {
            // The ankle at 0.30 m with a toe bone 0.12 m below it: the sole is taken 4 cm lower still.
            Assert.Near(0.30f - 0.12f - HoverPose.SoleBelowBone, HoverPose.FootLowest(0.30f, 0.18f), "toe bone and sole");
            Assert.Near(0.30f - HoverPose.DefaultFootDrop, HoverPose.FootLowest(0.30f, float.NaN), "no toe bones: the default reach");
            Assert.Near(0.30f - HoverPose.SoleBelowBone, HoverPose.FootLowest(0.30f, 0.45f), "bones above the ankle do not raise the foot's lowest point");
            // Nothing caps the measurement (review of the corrections: a 30 cm cap reported a toe 33 cm under its ankle as
            // 5.1 cm clear when it was 2.1 cm over the surface before its sole): whatever hangs under the ankle counts.
            Assert.Near(0.351f - 0.33f - HoverPose.SoleBelowBone, HoverPose.FootLowest(0.351f, 0.021f), "a deep foot is measured as deep as it is");
            Assert.True(!HoverPose.FootClear(HoverPose.FootLowest(0.351f, 0.021f), 0f), "and is not clear");
            Assert.True(HoverPose.FootClear(0.05f, 0f), "exactly 5 cm is clear");
            Assert.True(!HoverPose.FootClear(1.0495f, 1f), "4.95 cm is not: the written feet are judged with no tolerance");
            Assert.True(!HoverPose.FootClear(0.04f, 0f), "4 cm is not");
            Assert.True(!HoverPose.FootClear(-0.2f, 0f), "below the surface is not");
        }

        public static void AStanceMeasuredShortIsSolvedDeeperByWhatWasShortOrWithheld()
        {
            // Review of the corrections: the solve assumes the toes as the stance poses them. If the feet as written
            // reach 2 cm lower (the animation moved a toe), the measured clearance is 3.5 cm for a stance solved at 5.5 cm.
            // The next solve asks for that 1.5 cm more and the margin, and so writes feet that measure clear.
            var hip = new PoseVector(0.1f, 0.80f, 0f);
            Func<float, float> solved = AnkleOver(hip, 0f, 0.1f);
            const float toeLower = 0.02f;
            Func<float, float> measuredClearance = k => HoverPose.MinFootClearance + solved(k) - toeLower;
            FoldDecision first = HoverPose.Resolve(solved);
            Assert.True(first.Clear && first.Fold > 0f && first.Fold < 1f, "a fold answers these hips: " + first.Fold);
            float measured = measuredClearance(first.Fold);
            Assert.True(measured < HoverPose.MinFootClearance, "the feet as written are short of the 5 cm: " + measured);
            float extra = HoverPose.Deeper(measured, 0f);
            Assert.Near(HoverPose.MinFootClearance - measured + HoverPose.SolveMargin, extra, "what was short, and the margin again");
            FoldDecision second = HoverPose.Resolve(solved, extra);
            Assert.True(second.Clear && second.Fold > first.Fold, "a deeper fold: " + second.Fold);
            Assert.True(measuredClearance(second.Fold) >= HoverPose.MinFootClearance, "whose feet measure clear: " + measuredClearance(second.Fold));

            // Where no fold can make up the shortfall, the deeper solve says so and nothing is written.
            float limitHip = 0f;
            for (float y = 0.9f; y > 0.3f; y -= 0.005f)
            {
                if (!HoverPose.Resolve(AnkleOver(new PoseVector(0.1f, y, 0f), 0f, 0.1f)).Clear) break;
                limitHip = y;
            }

            Func<float, float> atLimit = AnkleOver(new PoseVector(0.1f, limitHip, 0f), 0f, 0.1f);
            Assert.True(HoverPose.Resolve(atLimit).Clear && !HoverPose.Resolve(atLimit, 0.03f).Clear, "at the limit there is no deeper fold: withheld");
            Assert.True(HoverPose.WithholdSeconds >= 0.2f, "and a withheld stance is not tried again at once");
        }

        public static void FullFoldIsTheLimitAndTheFeetStillTrailBelowTheKnees()
        {
            var hip = new PoseVector(0.1f, 0.30f, 0f);
            Assert.Equal(1f, HoverPose.Fold(AnkleOver(hip, 0f, 0.1f), 0f), "never past full fold");
            foreach (float side in new[] { 1f, -1f })
            {
                LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, Thigh, Shin, side, 1f);
                Assert.True(t.Foot.Z < hip.Z, "the foot still trails the hip at full fold");
                Assert.True(t.Foot.Y < t.Knee.Y, "the foot is still below the knee at full fold");
                Assert.True(FromStraightDown(t.Knee - hip) <= 36f, "even full fold keeps the thigh nearer down than level: " + FromStraightDown(t.Knee - hip));
                Assert.Near(Thigh, (t.Knee - hip).Length, "thigh length kept");
                Assert.Near(Shin, (t.Foot - t.Knee).Length, "lower leg length kept");
            }
        }

        public static void ALongThighOverAShortShinStillTrailsAtFullFold()
        {
            // Codex round 4 of Sprint 03: a 0.50 m thigh over a 0.40 m shin put the foot about 4 cm ahead of the hip.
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

        public static void UnusualProportionsTrailAtEveryFoldAndTravelOnBothLegs()
        {
            var hip = new PoseVector(0.1f, 1.4f, 0f);
            foreach (float[] lengths in new[] { new[] { 0.55f, 0.14f }, new[] { 0.50f, 0.40f }, new[] { 0.45f, 0.45f } })
                foreach (float fold in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
                    foreach (float travel in new[] { 0f, 0.5f, 1f })
                        foreach (float side in new[] { 1f, -1f })
                        {
                            LegTargets t = HoverPose.Targets(hip, Up, Forward, Right, lengths[0], lengths[1], side, fold, travel);
                            Assert.True(t.Foot.Z <= hip.Z - HoverPose.MinFoldedTrail + 1e-4f,
                                "the foot trails the hip (" + lengths[0] + "/" + lengths[1] + " at fold " + fold + ", travel " + travel + ", side " + side + "): " + (t.Foot.Z - hip.Z));
                            Assert.True(t.Foot.Y < t.Knee.Y, "the foot is below the knee");
                        }

            Assert.Equal(HoverPose.ThighForwardDegrees, HoverPose.ThighForwardAt(0f, 0.45f, 0.45f), "equal legs keep the hanging tilt");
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

        public static void FoldingRaisesTheFeetOnBothLegsAtRestAndInTravel()
        {
            var hip = new PoseVector(0.1f, 2f, 0f);
            foreach (float side in new[] { 1f, -1f })
                foreach (float travel in new[] { 0f, 1f })
                {
                    float previous = float.MinValue;
                    for (int i = 0; i <= 20; i++)
                    {
                        float y = HoverPose.Targets(hip, Up, Forward, Right, Thigh, Shin, side, i / 20f, travel).Foot.Y;
                        Assert.True(y > previous, "the foot rises as the fold grows (side " + side + ", travel " + travel + ", step " + i + ")");
                        previous = y;
                    }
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

        public static void ACastStartingMidGlideEasesThePelvisSteadyingOutInsteadOfDroppingIt()
        {
            // Pro review R19: one 0.04 s frame after the cast starts, most of the steadying is still there.
            float share = HoverPose.PelvisShare(1f, 0f, .04f);
            Assert.True(share > .6f && share < .9f, "eased, not dropped: " + share);
            for (int i = 0; i < 25; i++) share = HoverPose.PelvisShare(share, 0f, .04f);
            Assert.True(share < .01f, "gone within a second: " + share);
            Assert.Equal(.5f, HoverPose.PelvisShare(.5f, 1f, 0f), "unchanged while paused");
            Assert.True(HoverPose.PelvisShare(0f, 2f, 10f) <= 1f, "never beyond the full share");
        }
    }
}
