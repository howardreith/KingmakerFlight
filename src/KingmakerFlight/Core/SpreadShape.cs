using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// Sprint 26 (H2): the vertical extent of a spread such as Glitterdust's 10 ft. The engine's range test for area spells
    /// (MechanicsDistance) ignores vertical differences up to 1.5 m and above that takes the larger of the horizontal distance and
    /// half the vertical one, so a flyer 3.5 m straight above the point counts as 1.75 m away (s26-0, both stacks). The spread here
    /// is a sphere of the spell's radius around the effect's centre, and a body is the space it occupies: a vertical segment from
    /// its feet to its eye with its corpulence as radius. A body is inside when the nearest point of that space is within the
    /// radius. Open space only: walls, floors and corner paths are the engine's line-of-sight test, which this does not replace.
    /// </summary>
    public static class SpreadShape
    {
        /// <summary>Glitterdust's spread: 10 feet.</summary>
        public const float GlitterdustMetres = 3.048f;

        /// <param name="dx">Body minus centre, east-west.</param>
        /// <param name="dz">Body minus centre, north-south.</param>
        /// <param name="centreY">The effect's centre height.</param>
        /// <param name="feetY">The body's feet height (raised by flight).</param>
        /// <param name="topY">The body's eye height.</param>
        /// <param name="bodyRadius">The body's corpulence.</param>
        /// <param name="radius">The spread's radius.</param>
        public static bool Inside(float dx, float dz, float centreY, float feetY, float topY, float bodyRadius, float radius)
        {
            if (float.IsNaN(dx) || float.IsNaN(dz) || float.IsNaN(centreY) || float.IsNaN(feetY) || float.IsNaN(topY)) return false;
            double horizontal = Math.Sqrt((double)dx * dx + (double)dz * dz);
            double across = Math.Max(0.0, horizontal - Math.Max(0f, bodyRadius));
            double low = Math.Min(feetY, topY), high = Math.Max(feetY, topY);
            double nearest = Math.Min(Math.Max(centreY, low), high);
            double up = nearest - centreY;
            return across * across + up * up <= (double)radius * radius + 1e-9;
        }

        /// <summary>The radius of the spread's horizontal section at a plane (the aiming slice), or null where the plane misses it.</summary>
        public static float? SectionRadius(float planeY, float centreY, float radius)
        {
            double d = (double)planeY - centreY;
            double r2 = (double)radius * radius - d * d;
            return r2 < 0 ? (float?)null : (float)Math.Sqrt(r2);
        }
    }
}
