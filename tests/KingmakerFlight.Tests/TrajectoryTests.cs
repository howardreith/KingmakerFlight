using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// A combined order's height along its route (Sprint 08, <see cref="Trajectory"/>): altitude = start + p × (target −
    /// start), p from confirmed horizontal progress along the approved pieces, from the flyer's own movement only.
    /// </summary>
    public static class TrajectoryTests
    {
        private static void Near(float expected, float actual, float tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance) throw new Exception(message + ": expected " + expected + " but was " + actual);
        }

        // Walks the flyer along a piece in small steps, as its own move would, observing each step.
        private static void Walk(Trajectory t, int piece, float fromX, float fromZ, float toX, float toZ, int steps)
        {
            for (int i = 1; i <= steps; i++)
            {
                float f = i / (float)steps;
                t.Observe(piece, fromX + (toX - fromX) * f, fromZ + (toZ - fromZ) * f, true);
            }
        }

        public static void TheAcceptanceClimbFollowsDistanceAlongTheRoute()
        {
            // 8 m forward on level ground, 0.5 m to 4.5 m: 1.5, 2.5, 3.5 at 2, 4, 6 m.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            float[] expected = { 0.5f, 1.5f, 2.5f, 3.5f, 4.5f };
            for (int k = 1; k <= 4; k++)
            {
                Walk(t, 1, 0f, (k - 1) * 2f, 0f, k * 2f, 20);
                Near(expected[k], t.Altitude, 0.0005f, "at " + (k * 2) + " m");
            }

            Near(8f, t.ProgressMetres, 0.0005f, "the whole route flown");
        }

        public static void TheAcceptanceDescentIsTheReverse()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 8f), new RoutePoint(0f, 0f, 0f) }, 4.5f, 0.5f);
            t.Observe(1, 0f, 8f, false);
            Walk(t, 1, 0f, 8f, 0f, 4f, 40);
            Near(2.5f, t.Altitude, 0.0005f, "halfway down");
            Walk(t, 1, 0f, 4f, 0f, 0f, 40);
            Near(0.5f, t.Altitude, 0.0005f, "at the end");
        }

        public static void ACornerKeepsTheHeightContinuousAlongTheRoute()
        {
            // 4 m north, then 4 m east: at the corner the altitude is halfway, with no reset.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f), new RoutePoint(4f, 0f, 4f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            Near(2.5f, t.Altitude, 0.0005f, "at the corner");
            float before = t.Altitude;
            t.Observe(2, 0f, 4f, true);
            Near(before, t.Altitude, 0.0001f, "the next piece starts where the first ended");
            Walk(t, 2, 0f, 4f, 2f, 4f, 20);
            Near(3.5f, t.Altitude, 0.0005f, "6 m along the route, 2 m past the corner");
        }

        public static void ProgressNeedsTheFlyersOwnMovement()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            // Displaced 3 m along the route without its own move (a knockback, a teleport): nothing.
            t.Observe(1, 0f, 3f, false);
            Near(0f, t.ProgressMetres, 0.0001f, "a displacement is not progress");
            // Moved back by its own move after being displaced: the progress is where it actually flew to, no more.
            t.Observe(1, 0f, 3.5f, true);
            Near(0.5f, t.ProgressMetres, 0.0001f, "only the distance actually moved since the last observation");
        }

        public static void ProgressNeverGoesBackAndStopsAtThePieceEnd()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f), new RoutePoint(4f, 0f, 4f) }, 1f, 5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 2f, 10);
            Near(2f, t.ProgressMetres, 0.0005f, "2 m flown");
            t.Observe(1, 0f, 1f, true);
            Near(2f, t.ProgressMetres, 0.0005f, "moving back takes nothing away");
            // Overshooting the piece's end (the walk's stopping variance) counts up to the corner only.
            Walk(t, 1, 0f, 1f, 0f, 4.3f, 30);
            Near(4f, t.ProgressMetres, 0.0005f, "no progress beyond the active piece's end");
        }

        public static void MovementNotYetConfirmedIsCountedOnceConfirmed()
        {
            // The order's own move ran 0.5 m in a frame whose engine movement time had not grown yet: held, then counted.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            t.Observe(1, 0f, 0.5f, false, true);
            Near(0f, t.ProgressMetres, 0.0001f, "not counted while unconfirmed");
            t.Observe(1, 0f, 0.6f, true);
            Near(0.6f, t.ProgressMetres, 0.0001f, "counted with the next confirmed frame");
        }

        public static void SidewaysMotionAfterADisplacementEarnsNothing()
        {
            // Shoved 2 m forward (not its own movement), then its own move drifts 0.5 m sideways: nothing is earned.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            t.Observe(1, 0f, 2f, false);
            t.Observe(1, 0.5f, 2f, true);
            Near(0f, t.ProgressMetres, 0.0001f, "sideways is not along the route");
        }

        public static void ShortfallsAtCornersAreCreditedAsTheFlyerMovesOn()
        {
            // Two right angles each reached 10 cm short: the progress catches up on the next pieces, not at the corners.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f), new RoutePoint(4f, 0f, 4f), new RoutePoint(4f, 0f, 8f) }, 0f, 12f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 3.9f, 39);
            float atCorner = t.ProgressMetres;
            t.CornerReached(1, Trajectory.ArrivalRadiusMetres, 0f, 3.9f);
            Near(atCorner, t.ProgressMetres, 0.0001f, "nothing credited while standing at the corner");
            Walk(t, 2, 0f, 3.9f, 3.9f, 3.9f, 39);
            t.CornerReached(2, Trajectory.ArrivalRadiusMetres, 3.9f, 3.9f);
            Walk(t, 3, 3.9f, 3.9f, 4f, 8f, 41);
            Near(12f, t.ProgressMetres, 0.002f, "the whole route counted by the end");
        }

        public static void ADisplacementIsNotGivenBackAtTheNextCorner()
        {
            // Shoved 10 cm along the route (not its own movement), then it flies to the exact corner: no credit is owed.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f), new RoutePoint(4f, 0f, 4f) }, 0f, 8f);
            t.Observe(1, 0f, 0f, false);
            t.Observe(1, 0f, 0.1f, false);
            Walk(t, 1, 0f, 0.1f, 0f, 4f, 39);
            t.CornerReached(1, Trajectory.ArrivalRadiusMetres, 0f, 4f);
            Near(0f, t.CornerCredit, 0.0001f, "the flyer stands at the corner: nothing to give back");
        }

        public static void AStopHalfwayKeepsTheHeightReached()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 2f, 20);
            // Stopped: later observations without the flyer's own movement change nothing however long it waits.
            for (int i = 0; i < 100; i++) t.Observe(1, 0f, 2f, false);
            Near(2.5f, t.Altitude, 0.0005f, "halfway: 2.5 m, and it stays there");
        }

        public static void TheFinalCorrectionIsBoundedByTheProgressLeft()
        {
            // A long shallow route arriving 10 cm short: the 2.5 cm left of the climb is made on arrival.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 2.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.9f, 80);
            float bound = t.CorrectionBound(t.HorizontalMetres - t.ProgressMetres);
            float? correction = t.FinalCorrection(bound);
            Assert.True(correction.HasValue && Math.Abs(correction.Value - 0.025f) < 0.001f, "the 2.5 cm left: " + correction);
            // A short steep route that ended 15 cm short with most of its climb left: no large snap.
            var steep = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 0.5f) }, 0.5f, 4.5f);
            steep.Observe(1, 0f, 0f, false);
            Walk(steep, 1, 0f, 0f, 0f, 0.35f, 10);
            float steepBound = steep.CorrectionBound(Trajectory.ArrivalRadiusMetres);
            Assert.True(steepBound <= Trajectory.MaxFinalCorrectionMetres + 1e-6f, "the bound is capped: " + steepBound);
            Assert.True(!steep.FinalCorrection(steepBound).HasValue, "1.2 m left is not snapped: " + (steep.TargetAltitude - steep.Altitude));
        }

        public static void ARouteWithNoLengthIsAtItsTarget()
        {
            var t = new Trajectory(new[] { new RoutePoint(1f, 0f, 1f) }, 2f, 3f);
            Near(1f, t.Fraction, 0f, "no horizontal length: p is 1");
            Near(3f, t.Altitude, 0f, "at the target");
        }

        public static void CompletingAPieceMovesProgressOnlyWithinTheRadius()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 4f), new RoutePoint(4f, 0f, 4f) }, 0f, 8f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 3.9f, 39);
            Near(0.1f, t.CompletePiece(1, Trajectory.ArrivalRadiusMetres), 0.0005f, "the last 10 cm of the piece");
            Near(4f, t.ProgressMetres, 0.0005f, "at the corner");
            Near(0f, t.CompletePiece(1, Trajectory.ArrivalRadiusMetres), 0.0001f, "nothing twice");
            Near(0.15f, t.CompletePiece(2, Trajectory.ArrivalRadiusMetres), 0.0005f, "a piece not flown is not completed beyond the radius");
        }

        public static void AJumpIsNotAPlausibleStepOfTheFlyersOwnMovement()
        {
            // Review of S08-B on DESKTOP: blocked at 4.0 m of the 8 m climb, the flyer is moved to 7.9 m without a new command.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            Assert.True(t.PlausibleStep(0f, 7.9f, 0.2f), "before the first observation any position is a start");
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            Assert.True(t.PlausibleStep(0f, 4.1f, 0.2f), "one frame's flight");
            Assert.True(!t.PlausibleStep(0f, 7.9f, 0.2f), "the 3.9 m jump");
            // The jump is recorded without credit; the flyer's own last 10 cm after it count.
            t.Displaced(0f, 7.9f);
            Near(4f, t.ProgressMetres, 0.0005f, "the displacement earns nothing");
            Assert.True(t.PlausibleStep(0f, 8f, 0.2f), "the next step counts from where it was put");
            Near(0.1f, t.Observe(1, 0f, 8f, true), 0.0005f, "its own last 10 cm");
            Assert.True(t.FinalCorrection(t.CorrectionBound(Math.Min(t.HorizontalMetres - t.ProgressMetres, Trajectory.ArrivalRadiusMetres))) == null, "no arrival correction makes up the rest");
        }

        public static void AJumpWhileTheAnchorIsHeldIsNotCountedAsTheLastStep()
        {
            // Blocked near nothing, then teleported into the end of the route while the anchor would be held there.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            Assert.True(!t.PlausibleStep(0f, 7.95f, 0.2f), "the jump is seen as one");
            t.Displaced(0f, 7.95f);
            Near(0f, t.Observe(1, 0f, 7.95f, false, true), 0.0001f, "held there: nothing");
            Near(0.05f, t.Observe(1, 0f, 8f, true), 0.0005f, "the arrival counts only the 5 cm flown after the jump");
        }

        public static void ABacklogOfSmallStepsBehindAHeldAnchorCountsAtTheArrival()
        {
            // The move reported finished early: the anchor is held while the flyer still glides 6 frames of 5 cm each.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.7f, 77);
            for (int i = 1; i <= 6; i++)
            {
                float z = 7.7f + 0.05f * i;
                Assert.True(t.PlausibleStep(0f, z, 0.2f), "each frame's step is plausible against the frame before");
                t.Observe(1, 0f, z, false, true);
            }

            Assert.True(t.PlausibleStep(0f, 8f, 0.2f), "the arrival's position against the last frame");
            Near(0.3f, t.Observe(1, 0f, 8f, true), 0.0005f, "the 30 cm behind the anchor count");
        }

        public static void AGenuineLastStepHeldOverAFrameStillCountsOnce()
        {
            // The move stopped at its end between two polls: the anchor is held one frame and the arrival counts the step.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.9f, 79);
            Near(0f, t.Observe(1, 0f, 8f, false, true), 0.0001f, "held: nothing yet");
            Assert.True(t.PlausibleStep(0f, 8f, 0.2f), "10 cm from the anchor is one plausible step");
            Near(0.1f, t.Observe(1, 0f, 8f, true), 0.0005f, "the arrival counts it");
            Near(0f, t.Observe(1, 0f, 8f, true), 0.0001f, "and only once");
            Near(4.5f, t.Altitude, 0.0005f, "at the target");
        }

        public static void TheArrivalCorrectionIsRefusedWhenTheHeldAltitudeFellBehind()
        {
            // The trajectory reached 4.48 m; the flyer holds 4.44 m (this frame's write not made yet), or only 2.5 m.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.96f, 80);
            float bound = t.CorrectionBound(t.HorizontalMetres - t.ProgressMetres);
            Near(4.48f, t.Altitude, 0.0005f, "the trajectory's altitude");
            Near(0.02f, t.ArrivalCorrection(4.44f, bound).Value, 0.0005f, "the ordinary lag of the frame's write: the last 2 cm");
            Assert.True(t.ArrivalCorrection(2.5f, bound) == null, "2 m behind: no correction makes it up at once");
        }

        public static void AfterAHeldPressTheRestOfTheChangeIsSpreadOverTheRestOfTheRoute()
        {
            // Held at 2.5 m from 4 m along; the flyer flies on to 6 m (where 3.5 m would be earned); then released.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            Near(2.5f, t.Altitude, 0.0005f, "at the press");
            Walk(t, 1, 0f, 4f, 0f, 6f, 20);
            Near(3.5f, t.Altitude, 0.0005f, "what the distance flown would earn");
            t.Rebase(2.5f);
            Near(2.5f, t.Altitude, 0.0005f, "released: no jump");
            Walk(t, 1, 0f, 6f, 0f, 7f, 10);
            Near(3.5f, t.Altitude, 0.0005f, "half the rest of the route, half the rest of the climb");
            Walk(t, 1, 0f, 7f, 0f, 8f, 10);
            Near(4.5f, t.Altitude, 0.0005f, "at the target at the route's end");
            Near(0.5f, t.StartAltitude, 0.0001f, "the start is unchanged for the record");
        }

        public static void TheExtraIsChargedByTheHeightMadeNotAheadOfItAfterAHeldPress()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            Near(t.Fraction, t.ChangeFraction, 0.0001f, "without a press the two fractions agree");
            Walk(t, 1, 0f, 4f, 0f, 6f, 20);
            t.Rebase(2.5f);
            Near(0.75f, t.Fraction, 0.0001f, "three quarters of the route flown");
            Near(0.5f, t.ChangeFraction, 0.0001f, "half the height change made: the extra is charged for half");
            Walk(t, 1, 0f, 6f, 0f, 8f, 20);
            Near(1f, t.ChangeFraction, 0.0001f, "all of it at the end");
            var level = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 3f, 3f);
            level.Observe(1, 0f, 0f, false);
            Walk(level, 1, 0f, 0f, 0f, 2f, 20);
            Near(0.25f, level.ChangeFraction, 0.0001f, "an order changing no height falls back to the route fraction");
        }

        public static void AReleaseAtTheEndOfTheRouteLeavesTheArrivalToTheCorrection()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 8f, 80);
            t.Rebase(2.5f);
            Near(4.5f, t.Altitude, 0.0005f, "at the route's end the target stands");
            Assert.True(t.ArrivalCorrection(2.5f, t.CorrectionBound(0f)) == null, "but the 2 m from the height held is no correction");
        }
    }
}
