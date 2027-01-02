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

        public static void TheArrivalChangeIsBoundedFromTheAltitudeTheFlyerHolds()
        {
            // 8 m, 0.5 m to 4.5 m: the flyer holds 4.44 m at the arrival (this frame's write not made yet), or only 2.5 m.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.96f, 80);
            float allowance = Trajectory.ArrivalRadiusMetres + 0.2f;
            Near(0.06f, t.ArrivalCorrection(4.44f, allowance, t.TargetAltitude).Value, 0.0005f, "the change actually made: 6 cm, the last 12 cm of the route's climb");
            Assert.True(t.ArrivalCorrection(2.5f, allowance, t.TargetAltitude) == null, "2 m behind: no correction makes it up at once");
        }

        public static void AFormationEndInsideTheMovesApproachRadiusCompletesTheClimb()
        {
            // Sprint 22 (Codex R1-F6), s22-3: a 2.1 m formation redirect climbing 1.37 -> 2.65 m ends 0.16 m short (the game ended
            // the move inside its 0.3 m approach radius). The flyer holds the height the progress earned; the remaining change is
            // made within the move's own radius and stays bounded.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 2.1f) }, 1.37f, 2.65f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 1.94f, 40);
            float held = t.Altitude;
            float? old = t.ArrivalCorrection(held, Trajectory.ArrivalRadiusMetres, t.TargetAltitude);
            float? now = t.ArrivalCorrection(held, Trajectory.NativeArrivalMetres, t.TargetAltitude);
            Assert.True(old == null, "the 0.15 m rule left it short (the s22-3 reading)");
            Assert.True(now.HasValue && Math.Abs(held + now.Value - 2.65f) < .001f && now.Value <= Trajectory.MaxFinalCorrectionMetres + .001f,
                "within the move's radius it reaches 2.65 m by a bounded change: " + now);
            Assert.True(t.ArrivalCorrection(held - .3f, Trajectory.NativeArrivalMetres, t.TargetAltitude) == null, "a flyer 30 cm behind its earned height still gets no catch-up");
        }

        public static void ASteepArrivalWithAnUnwrittenStepIsBoundedOnTheWholeWrite()
        {
            // Review of S08-B on DESKTOP: a 2 m route rising 4 m (0.5 to 4.5 m) ends 10 cm short, its last 10 cm step earned but
            // not written: the flyer holds 4.10 m, the trajectory 4.30 m. The write would be 40 cm, not the 20 cm it recorded.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 2f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 1.9f, 19);
            Near(4.3f, t.Altitude, 0.0005f, "the trajectory's altitude");
            Assert.True(t.ArrivalCorrection(4.1f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude) == null, "a 40 cm write from the flyer's 4.10 m is refused");
            Near(0.2f, t.ArrivalCorrection(4.3f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude).Value, 0.0005f, "from 4.30 m the 20 cm change (the last 10 cm at slope 2) is made");
        }

        public static void ASteepDescentWritesTheEarnedNativeStepBeforeTheBoundedArrival()
        {
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 3f) }, 9f, 0.5f);
            Assert.True(t.NeedsMovementTick, "the steep edge descent follows each native step from the start");
            var routine = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            Assert.True(!routine.NeedsMovementTick, "the ordinary climb keeps its regular sampling throughout the course");
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 2.875f, 25);
            float before = t.Altitude;
            Assert.True(t.ArrivalCorrection(before, 0.3f, t.TargetAltitude) == null, "the whole remaining drop exceeds 25 cm");
            Assert.True(!t.ObserveNativeStep(1, 0f, 2.8f, 0f, 2.965f, 0.14f), "a step from a different anchor is not credited");
            Assert.True(!t.ObserveNativeStep(1, 0f, 2.875f, 0f, 2.965f, 0.06f), "the native tick must cover the step");
            Assert.True(t.ObserveNativeStep(1, 0f, 2.875f, 0f, 2.965f, 0.14f), "follow the actual 9 cm of travel during movement");
            Assert.True(!t.ObserveNativeStep(1, 0f, 2.875f, 0f, 2.965f, 0.14f), "do not credit the same step twice");
            float? correction = t.ArrivalCorrection(t.Altitude, 0.15f, t.TargetAltitude);
            Assert.True(correction.HasValue && Math.Abs(correction.Value) < 0.10f, "the remaining physical shortfall needs less than 10 cm of height");
        }

        public static void AReleaseAtTheRouteEndKeepsTheHeightHeld()
        {
            // Review of S08-B on DESKTOP: a press held at 2.5 m to the end of the route, released before the leg closes. The
            // per-frame writer once wrote the 4.5 m target at once.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 8f, 80);
            t.Rebase(2.5f);
            Near(2.5f, t.Altitude, 0.0005f, "the height held stands");
            Near(0.5f, (t.Altitude - t.StartAltitude) / (t.TargetAltitude - t.StartAltitude), 0.0005f, "half the change made");
            Assert.True(t.ArrivalCorrection(2.5f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude) == null, "and no correction makes up the 2 m");
            t.Rebase(4.4f);
            Near(0.1f, t.ArrivalCorrection(4.4f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude).Value, 0.0005f, "10 cm short is a small correction");
        }

        public static void ALateReleaseResumesNoSteeperThanTheLimitAndEndsShort()
        {
            // Released at 2.5 m with 0.5 m of the 8 m route left: 2 m in 0.5 m would be slope 4; it resumes at slope 2.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.5f, 75);
            t.Rebase(2.5f);
            Walk(t, 1, 0f, 7.5f, 0f, 7.75f, 5);
            Near(3f, t.Altitude, 0.0005f, "0.25 m flown, 0.5 m of height (slope 2)");
            Walk(t, 1, 0f, 7.75f, 0f, 8f, 5);
            Near(3.5f, t.Altitude, 0.0005f, "it ends a metre short of the target");
            Assert.True(t.ArrivalCorrection(3.5f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude) == null, "and the arrival does not make the metre up");
            Near(2f, Trajectory.MaxReleaseSlope, 0f, "the limit");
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

        public static void AReachableSteeperResumedClimbKeepsItsArrivalCorrection()
        {
            // Review of S08-B on DESKTOP: 8 m from 0.5 to 1.5 m; released at 0.75 m with 0.5 m left, a reachable slope of 1.5.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 1.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 7.5f, 75);
            t.Rebase(0.75f);
            Walk(t, 1, 0f, 7.5f, 0f, 7.9f, 8);
            Near(1.35f, t.Altitude, 0.0005f, "10 cm short, at the resumed slope");
            Near(0.15f, t.ArrivalCorrection(1.35f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude).Value, 0.0005f, "the 15 cm correction is the last 10 cm at slope 1.5");
            Assert.True(t.ArrivalCorrection(1.0f, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude) == null, "50 cm short is refused (over 25 cm)");
            Assert.True(t.ArrivalCorrection(1.29f, 0.1f, t.TargetAltitude) == null, "21 cm is 14 cm of route at slope 1.5: within the 25 cm cap but beyond a 10 cm allowance");
        }

        public static void TheArrivalCompletesOnlyThePhysicalShortfall()
        {
            // Review of S08-B on DESKTOP: progress 7.774 m, a 12 cm shift while blocked, 8 cm flown after it to 7.974 m of 8 m.
            var shifted = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            shifted.Observe(1, 0f, 0f, false);
            Walk(shifted, 1, 0f, 0f, 0f, 7.774f, 80);
            shifted.Displaced(0f, 7.894f);
            Walk(shifted, 1, 0f, 7.894f, 0f, 7.974f, 4);
            Near(7.854f, shifted.ProgressMetres, 0.0005f, "progress: 7.774 m and the 8 cm flown");
            Near(0.026f, shifted.PhysicalShortfall(1, 0f, 7.974f), 0.0005f, "2.6 cm physically short of the end");
            Near(7.88f, shifted.ArrivalCompletion(1, 0f, 7.974f), 0.0005f, "the arrival completes those 2.6 cm, not the 12 cm shift");
            Near(4.44f, shifted.AltitudeAt(shifted.ArrivalCompletion(1, 0f, 7.974f)), 0.0005f, "and it completes at 4.44 m");
            // The same physical endpoint, no shift.
            var plain = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            plain.Observe(1, 0f, 0f, false);
            Walk(plain, 1, 0f, 0f, 0f, 7.974f, 80);
            Near(8f, plain.ArrivalCompletion(1, 0f, 7.974f), 0.0005f, "the unshifted flight completes the route");
            Near(0.06f, shifted.ArrivalCorrection(4.38f, Trajectory.ArrivalRadiusMetres + 0.2f, 4.44f).Value, 0.0005f, "the shifted correction is measured to 4.44 m");
        }

        public static void OpposingShiftsNeverTakeBackEarnedProgress()
        {
            // Review of S08-B on DESKTOP: at 4.00 m a stationary flyer is moved back to 3.80 m, then forward to 4.00 m, then flies on.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            t.Displaced(0f, 3.8f);
            t.Displaced(0f, 4f);
            Near(4f, t.ProgressMetres, 0.0005f, "the earned 4 m stands");
            Walk(t, 1, 0f, 4f, 0f, 7.98f, 40);
            Near(7.98f, t.ProgressMetres, 0.0005f, "the flight flown since counts");
            Near(8f, t.ArrivalCompletion(1, 0f, 7.98f), 0.0005f, "the arrival completes the 2 cm physically left");
            Near(4.5f, t.AltitudeAt(t.ArrivalCompletion(1, 0f, 7.98f)), 0.0005f, "and the target is reached");
            // Moved back and flown forward again over the same stretch: that stretch is not earned twice.
            var back = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            back.Observe(1, 0f, 0f, false);
            Walk(back, 1, 0f, 0f, 0f, 4f, 40);
            back.Displaced(0f, 3.8f);
            Walk(back, 1, 0f, 3.8f, 0f, 4.2f, 8);
            Near(4.2f, back.ProgressMetres, 0.0005f, "only the 20 cm beyond the earned 4 m count");
        }

        public static void AShiftWhileTheAgentIsIdleIsNotCompletedAtTheArrival()
        {
            // A pending move whose agent has not started: a 5 cm forward shift is recorded without credit and stays out.
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(0f, 0f, 8f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 0f, 4f, 40);
            t.Observe(1, 0f, 4.05f, false);
            Walk(t, 1, 0f, 4.05f, 0f, 7.98f, 40);
            Near(7.93f, t.ProgressMetres, 0.0005f, "the shift is not credited");
            Near(7.95f, t.ArrivalCompletion(1, 0f, 7.98f), 0.0005f, "and the arrival completes only the 2 cm physically left");
        }

        public static void UnderThePilotAReleasedShallowClimbStaysAShallowClimb()
        {
            // Owner amendment of 2026-12-14, F2: 8 m from 0.5 to 4.5 m (approved as an ordinary ascent); held at 1.5 m from 2 m
            // to 6.5 m; released with 1.5 m of route left and 3 m to climb (slope 2, a DC 20 steep climb).
            var t = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(8f, 0f, 0f) }, 0.5f, 4.5f);
            t.Observe(1, 0f, 0f, false);
            Walk(t, 1, 0f, 0f, 6.5f, 0f, 65);
            float? limit = PilotRules.ResumedClimbLimit(true, PilotRules.Climb(0.5f, 4.5f, 8f), true);
            Near(1f, limit.Value, 0f, "the ordinary ascent's limit: 45 degrees");
            t.Rebase(1.5f, limit);
            Walk(t, 1, 6.5f, 0f, 8f, 0f, 15);
            Near(3f, t.Altitude, 0.0005f, "1.5 m more over the last 1.5 m: it ends at 3 m, short of 4.5 m");
            Assert.True(PilotRules.Climb(1.5f, t.Altitude, 1.5f) != ClimbKind.SteepAscent, "the resumed course is no steep climb");
            Assert.True(t.ArrivalCorrection(t.Altitude, Trajectory.ArrivalRadiusMetres + 0.2f, t.TargetAltitude) == null, "and the arrival does not make up the 1.5 m");
        }

        public static void AnApprovedSteepClimbAndAFlightWithoutThePilotKeepTheirLimit()
        {
            // An order approved as a steep ascent (2 m forward, 4 m up): its own slope stands.
            Assert.True(PilotRules.ResumedClimbLimit(true, PilotRules.Climb(0.5f, 4.5f, 2f), true) == null, "approved steep: no further limit");
            var steep = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(2f, 0f, 0f) }, 0.5f, 4.5f);
            steep.Observe(1, 0f, 0f, false);
            Walk(steep, 1, 0f, 0f, 1f, 0f, 10);
            steep.Rebase(1.5f, null);
            Walk(steep, 1, 1f, 0f, 2f, 0f, 10);
            Near(3.5f, steep.Altitude, 0.0005f, "slope 2 resumed (its own): 1.5 m to 3.5 m over the last metre");
            // Without the pilot there is no maneuver check: the release keeps the 2 m a metre limit.
            Assert.True(PilotRules.ResumedClimbLimit(false, ClimbKind.Ascent, true) == null, "pilot off: no maneuver limit");
            var off = new Trajectory(new[] { new RoutePoint(0f, 0f, 0f), new RoutePoint(8f, 0f, 0f) }, 0.5f, 4.5f);
            off.Observe(1, 0f, 0f, false);
            Walk(off, 1, 0f, 0f, 6.5f, 0f, 65);
            off.Rebase(1.5f, null);
            Walk(off, 1, 6.5f, 0f, 8f, 0f, 15);
            Near(4.5f, off.Altitude, 0.0005f, "slope 2 reaches 4.5 m over the last 1.5 m");
            Assert.True(PilotRules.ResumedClimbLimit(true, ClimbKind.Descent, false) == null, "a descent keeps its limit");
        }

        public static void ADiscardedPressTakesNoHoldWhenTheCaptureFails()
        {
            // Review of S08-B on DESKTOP: a press whose snapshot threw was cleared and left a hold. The capture now comes first
            // (Pro's W1 of Sprint 13): a failed capture never takes the hold.
            int held = 0;
            bool threw = false;
            try
            {
                HeldPressCapture.Capture<int>(() => throw new InvalidOperationException("snapshot failed"), _ => true, () => held++);
            }
            catch (InvalidOperationException)
            {
                threw = true;
            }

            Assert.True(threw, "the failure still reaches the press handler (which discards the press)");
            Assert.Equal(0, held, "and no hold was taken");
            Assert.Equal(7, HeldPressCapture.Capture(() => 7, _ => true, () => held++), "a capture that works returns what it captured");
            Assert.Equal(1, held, "and takes the hold for a press entitled to it");
            Assert.Equal(8, HeldPressCapture.Capture(() => 8, _ => false, () => held++), "a press not entitled to hold");
            Assert.Equal(1, held, "takes none");
        }
    }
}
