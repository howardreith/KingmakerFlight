using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 26 (H2): the spread's vertical extent, the body convention and the aiming slice.</summary>
    public static class SpreadShapeTests
    {
        private const float R = SpreadShape.GlitterdustMetres;

        public static void PointBodiesMatchTheMissionsReferenceCases()
        {
            // A point body: feet = eye, no corpulence; the centre on the floor at 0.
            Assert.True(SpreadShape.Inside(2f, 0f, 0f, 2f, 2f, 0f, R), "across 2, up 2: inside");
            Assert.True(!SpreadShape.Inside(2f, 0f, 0f, 2.5f, 2.5f, 0f, R), "across 2, up 2.5: outside");
            Assert.True(!SpreadShape.Inside(0f, 0f, 0f, 3.5f, 3.5f, 0f, R), "straight up 3.5: outside");
            Assert.True(!SpreadShape.Inside(3.25f, 0f, 0f, 0f, 0f, 0f, R), "across 3.25 level: outside");
            Assert.True(SpreadShape.Inside(R, 0f, 0f, 0f, 0f, 0f, R) && !SpreadShape.Inside(R + .001f, 0f, 0f, 0f, 0f, 0f, R), "the boundary");
        }

        public static void TheSectionAtTwoMetresIsAbout2point30()
        {
            float? at2 = SpreadShape.SectionRadius(2f, 0f, R);
            Assert.True(at2.HasValue && Math.Abs(at2.Value - 2.300f) < .005f, "2.300 m at an offset of 2 m");
            Assert.True(SpreadShape.SectionRadius(3.5f, 0f, R) == null && SpreadShape.SectionRadius(0f, 0f, R) == R, "no section at 3.5 m; full at the centre");
        }

        public static void ABodyIsTheSpaceItOccupies()
        {
            // The s26-0 cases with a Medium body (corpulence 0.5, eye 1 m above the feet).
            Assert.True(SpreadShape.Inside(2f, 0f, 0f, 2.5f, 3.5f, .5f, R), "the high flyer (2 across, feet 2.5 up) reaches in with its body");
            Assert.True(!SpreadShape.Inside(0f, 0f, 0f, 3.5f, 4.5f, .5f, R), "the overhead flyer (feet 3.5 m straight up) stays out");
            Assert.True(SpreadShape.Inside(1.5f, 0f, 3.5f, -0.02f, .98f, .5f, R), "a raised centre reaches a grounded body whose eye is within it");
            Assert.True(SpreadShape.Inside(0f, 0f, 1f, 0f, 2f, .5f, R), "a centre inside the body");
            Assert.True(SpreadShape.Inside(3.4f, 0f, 0f, 0f, 1f, .5f, R) && !SpreadShape.Inside(3.6f, 0f, 0f, 0f, 1f, .5f, R), "the body's radius counts across");
            Assert.True(!SpreadShape.Inside(float.NaN, 0f, 0f, 0f, 1f, .5f, R), "an unreadable body is outside");
        }
    }
}
