using KingmakerFlight.Core;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The s08-diagonal scenario's own judgements (<see cref="DiagonalRules"/>): a placement offset counts unless the navmesh
    /// independently shows a terrain step, a trace cut short fails its judgement, a pause or block is judged from its first
    /// held frame, and a released press resumes no steeper than the product allows.
    /// </summary>
    public static class DiagonalRulesTests
    {
        public static void AnIsolatedEntityOffsetOnOrdinaryGroundIsAPlacementError()
        {
            // The ground at 0.77 m; the entity less the carrier at 1.01 m (0.24 m up); the navmesh agrees with the ground.
            Assert.Equal("placement", DiagonalRules.Placement(1.01f, 0.77f, 0.77f), "nothing observed explains the offset");
            Assert.Equal("placement", DiagonalRules.Placement(1.01f, 0.77f, null), "no navmesh observation: unexplained");
            Assert.Equal("step", DiagonalRules.Placement(1.01f, 0.77f, 1.00f), "the navmesh shows a 0.23 m step and the entity stands on it");
            Assert.Equal("placement", DiagonalRules.Placement(1.20f, 0.77f, 1.00f), "a step there, but the entity is 20 cm off it");
            Assert.Equal("ok", DiagonalRules.Placement(0.80f, 0.77f, 0.77f), "within 10 cm of the ground");
        }

        public static void AShiftAsABlockClearsIsAcceptedOnlyWithinOneStepAtTheBoundary()
        {
            // Run 20261214T050236Z: 11.8 cm of a 12 cm shove credited; the flyer covered about 12.2 cm a frame, so one step at
            // the boundary is about 13.2 cm (speed × frame time + 1 cm).
            Assert.True(DiagonalRules.WithinBoundaryStep(0.118f, 0.12f, 0.132f), "the recorded credit, within one boundary step");
            Assert.True(!DiagonalRules.WithinBoundaryStep(0.118f, 0.12f, 0.05f), "a slower or shorter frame: the same credit is beyond the step");
            Assert.True(!DiagonalRules.WithinBoundaryStep(0.30f, 0.40f, 0.132f), "a larger shove is not covered");
            Assert.True(!DiagonalRules.WithinBoundaryStep(0.15f, 0.12f, 0.20f), "never more than the shift itself");
            Assert.True(!DiagonalRules.WithinBoundaryStep(0.01f, 0.12f, 0f), "no recorded bound: not accepted");
            Assert.True(DiagonalRules.WithinBoundaryStep(0f, 0.12f, 0.132f), "nothing credited");
        }

        public static void ATraceThatStoppedHalfwayFailsEvenIfTheFlightArrived()
        {
            Assert.True(!DiagonalRules.Covered(null, 4.1f, 8f), "the probe's last frame 4.1 m along an 8 m route");
            Assert.True(!DiagonalRules.Covered("frame 1999: NullReferenceException: x", 7.99f, 8f), "a probe failure");
            Assert.True(DiagonalRules.Covered(null, 7.95f, 8f), "a complete trace");
            Assert.True(!DiagonalRules.Covered(null, 0f, 0f), "no route");
        }

        public static void AHoldIsJudgedFromItsFirstHeldFrameItsOwnIntervalIncluded()
        {
            // Run 20261214T005419Z: frames 2608 and 2609 both paused at 4.1016 m along, the altitude rising 2.5084 to 2.5622 m.
            bool[] paused = { false, true, true, true };
            float[] x = { 10.000f, 10.050f, 10.050f, 10.050f };
            float[] z = { 5f, 5f, 5f, 5f };
            float[] h = { 2.4500f, 2.5084f, 2.5622f, 2.5622f };
            float[] interval = DiagonalRules.HeldInterval(paused, x, z, h);
            Assert.Equal(1f, interval[0], "the first paused frame");
            Assert.True(interval[1] > 0.05f, "the 5.4 cm written between the first two paused frames is seen: " + interval[1]);
            float[] steady = DiagonalRules.HeldInterval(paused, x, z, new[] { 2.45f, 2.5084f, 2.5084f, 2.5084f });
            Assert.True(steady[1] < 0.001f && steady[2] < 0.001f, "a steady hold");
            Assert.Equal(-1f, DiagonalRules.HeldInterval(new[] { false, false }, new[] { 0f, 0f }, new[] { 0f, 0f }, new[] { 1f, 1f })[0], "never held");
        }

        public static void TheReleaseFramesOwnChangeCounts()
        {
            // Held at 2.5 m; the release frame writes 2 m at once, the next frames are small.
            bool[] held = { true, true, false, false, false };
            Assert.True(DiagonalRules.LargestChangeFromRelease(held, new[] { 2.5f, 2.5f, 4.5f, 4.5f, 4.5f }) > 1.9f, "the jump on the release frame is caught");
            Near(0.05f, DiagonalRules.LargestChangeFromRelease(held, new[] { 2.5f, 2.5f, 2.55f, 2.6f, 2.65f }), "steady steps");
            Near(-1f, DiagonalRules.LargestChangeFromRelease(new[] { true, true }, new[] { 2.5f, 2.5f }), "no frame after the release");
            Assert.True(float.IsPositiveInfinity(DiagonalRules.LargestChangeFromRelease(held, new[] { 2.5f, 2.5f, 2.55f, -1f, 4.5f })), "a missing height before a large completion write fails");
        }

        public static void AReleasedPressResumesNoSteeperThanTheProductsLimit()
        {
            Near(Trajectory.MaxReleaseSlope, DiagonalRules.ReleaseSlopeLimit, "the harness and the product agree");
            Near(0.5f, DiagonalRules.ReleaseSlope(2.5f, 4.5f, 4f, 0.5f), "2 m over 4 m");
            Near(2f, DiagonalRules.ReleaseSlope(2.5f, 4.5f, 0.5f, 0.5f), "2 m over 0.5 m is capped at 2");
            Near(3f, DiagonalRules.ReleaseSlope(0f, 9f, 1f, 3f), "an order steeper than the cap keeps its own slope");
        }

        public static void TheNavmeshHeightComesFromTheTrianglesOwnPlane()
        {
            // A flat triangle at 0.77 m: the height at any point of it is 0.77 m, whatever height a lookup was asked at.
            float? flat = DiagonalRules.PlaneHeight(0f, 0.77f, 0f, 2f, 0.77f, 0f, 0f, 0.77f, 2f, 0.5f, 0.5f);
            Near(0.77f, flat.Value, "a flat triangle");
            Assert.Equal("placement", DiagonalRules.Placement(1.01f, 0.77f, flat), "an entity 0.24 m above flat ground is a placement error");
            // A triangle rising 0.5 m per metre in x: at x = 0.4 the plane is 0.2 m above its low edge.
            float? sloped = DiagonalRules.PlaneHeight(0f, 0.77f, 0f, 1f, 1.27f, 0f, 0f, 0.77f, 1f, 0.4f, 0.3f);
            Near(0.97f, sloped.Value, "a sloped triangle at the point");
            Assert.True(DiagonalRules.PlaneHeight(0f, 0.77f, 0f, 1f, 1.27f, 0f, 0f, 0.77f, 1f, 1.5f, 0.3f) == null, "a point beside the triangle: its extrapolated plane supports nothing");
            Assert.Equal("placement", DiagonalRules.PlacementOfFrame(0.97f, 1.20f, 0.77f, 0.97f), "a step that explains the entity but not a model 23 cm off it");
            Assert.Equal("step", DiagonalRules.PlacementOfFrame(0.97f, 0.975f, 0.77f, 0.97f), "a step that explains both");
            Assert.Equal("placement", DiagonalRules.PlacementOfFrame(0.98f, 1.50f, 0.77f, 0.97f, 1.50f), "the entity on the triangle, the model on the footprint height: no common surface");
            Assert.True(DiagonalRules.PlaneHeight(0f, 0f, 0f, 10f, 0f, 0f, 0f, 0f, 0.1f, -0.08f, 0.05f) == null, "8 cm outside a long narrow triangle is outside");
            Assert.True(DiagonalRules.PlaneHeight(0f, 0f, 0f, 10f, 0f, 0f, 0f, 0f, 0.1f, -0.005f, 0.05f).HasValue, "within 1 cm of its edge is accepted");
            Assert.Equal("step", DiagonalRules.Placement(1.0f, 0.77f, 0.77f, 0.99f), "the ground under the unit's footprint explains it where the navmesh does not");
            Assert.Equal("placement", DiagonalRules.Placement(1.0f, 0.77f, 0.77f, 0.77f), "neither surface explains it");
            Assert.True(DiagonalRules.PlaneHeight(0f, 0f, 0f, 1f, 1f, 0f, 2f, 2f, 0f, 0f, 0f) == null, "a degenerate triangle gives no height");
        }

        public static void AHeldTraceMustEndOnTheCompletedOrder()
        {
            Assert.True(!DiagonalRules.HeldTraceComplete(null, true, true), "the trace ended with the order still pending, before the completion write");
            Assert.True(DiagonalRules.HeldTraceComplete(null, true, false), "the last frame after the completion");
            Assert.True(!DiagonalRules.HeldTraceComplete(null, false, false), "no frame after the release");
            Assert.True(!DiagonalRules.HeldTraceComplete("frame 3: x", true, false), "a probe failure");
        }

        public static void TheResumedClimbIsJudgedAgainstTheDistanceFlownSinceTheRelease()
        {
            // Review of S08-B on DESKTOP: released at 7.518 m and 2.4947 m; at 7.834 m (0.316 m flown) it was at 3.2254 m.
            bool[] held = { true, false, false, false };
            bool[] pending = { true, true, true, false };
            float[] along = { 7.452f, 7.6f, 7.834f, 7.99f };
            float[] height = { 2.4947f, 2.66f, 3.2254f, 3.5f };
            // Measured from the pointer-up at 7.518 m, though the last held sample was at 7.452 m.
            Assert.True(DiagonalRules.ResumedExcess(held, pending, along, height, 7.518f, 2.4947f, 2f) > 0.09f, "0.731 m for 0.316 m flown is 0.099 m over slope 2");
            float[] steady = { 2.4947f, 2.6587f, 3.1267f, 3.5f };
            Assert.True(DiagonalRules.ResumedExcess(held, pending, along, steady, 7.518f, 2.4947f, 2f) <= 0.0001f, "within the slope on every pending frame (the completion apart)");
            Assert.True(float.IsPositiveInfinity(DiagonalRules.ResumedExcess(held, pending, along, new[] { 2.4947f, -1f, 3.1f, 3.5f }, 7.518f, 2.4947f, 2f)), "a missing height is no measurement");
        }

        private static void Near(float expected, float actual, string message)
        {
            if (System.Math.Abs(expected - actual) > 0.0005f) throw new System.Exception(message + ": expected " + expected + " but was " + actual);
        }
    }
}
