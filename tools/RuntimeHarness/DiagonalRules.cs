using System;
using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The judgements of the s08-diagonal scenario that need nothing of the game, as pure rules (offline tests cover them):
    /// whether a frame's placement is a terrain step the navmesh shows or an unexplained placement error, whether a trace
    /// covered what it judges, what a held interval (a pause, a block) did from its first held frame, and how steeply a
    /// released press may resume.
    /// </summary>
    public static class DiagonalRules
    {
        /// <summary>The steepest climb a released press may resume at (Trajectory.MaxReleaseSlope; a test checks they agree).</summary>
        public const float ReleaseSlopeLimit = 2f;

        /// <summary>How far the game's walking surface or the entity may be from the physics ground before it counts (metres).</summary>
        public const float SurfaceStepMetres = 0.1f;

        /// <summary>How close the entity must stand to the navmesh surface for a step there to explain it (metres).</summary>
        public const float OnSurfaceMetres = 0.03f;

        /// <summary>
        /// One frame's placement: "ok" (the entity, less the carrier, stands on the physics ground within 10 cm), "step" (it
        /// does not, but a surface observed on its own there, the game's navmesh triangle or the ground under the unit's own
        /// footprint (a cast of its corpulence radius), departs from the ground by more than 10 cm and the entity stands on it
        /// within 3 cm: a terrain step the game walks too), or "placement" (an error nothing observed explains; it counts
        /// against the flight).
        /// </summary>
        public static string Placement(float entityLessCarrier, float physicsGround, float? navmeshSurface, float? footprintGround = null)
        {
            if (Math.Abs(entityLessCarrier - physicsGround) <= SurfaceStepMetres) return "ok";
            foreach (float? surface in new[] { navmeshSurface, footprintGround })
                if (surface.HasValue && Math.Abs(surface.Value - physicsGround) > SurfaceStepMetres && Math.Abs(entityLessCarrier - surface.Value) <= OnSurfaceMetres) return "step";
            return "placement";
        }

        /// <summary>
        /// Whether a flight's per-frame trace covered what it judges: no probe failure, and its last frame at most 20 cm
        /// short of the route's end (so a trace that stopped halfway cannot pass on the frames it kept).
        /// </summary>
        public static bool Covered(string probeFailure, float lastProbeAlong, float routeMetres) =>
            probeFailure == null && routeMetres > 0f && lastProbeAlong >= routeMetres - 0.2f;

        /// <summary>
        /// A held interval read from the engine's own state per frame (<paramref name="held"/>: paused, or unable to move):
        /// from the first held frame, the largest height change against that frame's height and the largest horizontal
        /// movement against its position, over every later held frame; {first held index, height change, movement}, the
        /// index -1 (and the changes infinite) when no frame was held.
        /// </summary>
        public static float[] HeldInterval(IList<bool> held, IList<float> x, IList<float> z, IList<float> altitude)
        {
            int first = -1;
            float change = 0f, moved = 0f;
            for (int i = 0; i < held.Count; i++)
            {
                if (!held[i]) continue;
                if (first < 0)
                {
                    first = i;
                    continue;
                }

                change = Math.Max(change, Math.Abs(altitude[i] - altitude[first]));
                float dx = x[i] - x[first], dz = z[i] - z[first];
                moved = Math.Max(moved, (float)Math.Sqrt(dx * dx + dz * dz));
            }

            return first < 0 ? new[] { -1f, float.PositiveInfinity, float.PositiveInfinity } : new[] { first, change, moved };
        }

        /// <summary>
        /// The height at (<paramref name="x"/>, <paramref name="z"/>) of the plane through a navmesh triangle's three vertices,
        /// or null for a vertical or degenerate triangle. It depends on the vertices only, never on the height a lookup was
        /// asked at (review of S08-B on DESKTOP: the nearest node's clamped position kept the query's own height).
        /// </summary>
        public static float? PlaneHeight(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, float x, float z)
        {
            // Only inside the triangle (its horizontal projection, 1 cm of slack): beside an edge the plane is extrapolated
            // and supports nothing (review of S08-B on DESKTOP).
            if (!InsideXZ(ax, az, bx, bz, cx, cz, x, z, 0.01f)) return null;
            float ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az;
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            if (Math.Abs(ny) < 1e-6f) return null;
            return ay - (nx * (x - ax) + nz * (z - az)) / ny;
        }

        // Whether (x, z) lies in the triangle's horizontal projection or within slack metres of it (its distance to the
        // nearest edge, a physical bound whatever the triangle's shape; review of S08-B on DESKTOP).
        private static bool InsideXZ(float ax, float az, float bx, float bz, float cx, float cz, float x, float z, float slack)
        {
            float area = (bx - ax) * (cz - az) - (cx - ax) * (bz - az);
            if (Math.Abs(area) < 1e-8f) return false;
            float d1 = Cross(ax, az, bx, bz, x, z), d2 = Cross(bx, bz, cx, cz, x, z), d3 = Cross(cx, cz, ax, az, x, z);
            bool inside = area > 0f ? d1 >= 0f && d2 >= 0f && d3 >= 0f : d1 <= 0f && d2 <= 0f && d3 <= 0f;
            if (inside) return true;
            float nearest = Math.Min(SegmentDistance(ax, az, bx, bz, x, z), Math.Min(SegmentDistance(bx, bz, cx, cz, x, z), SegmentDistance(cx, cz, ax, az, x, z)));
            return nearest <= slack;
        }

        private static float Cross(float ax, float az, float bx, float bz, float x, float z) => (bx - ax) * (z - az) - (bz - az) * (x - ax);

        private static float SegmentDistance(float ax, float az, float bx, float bz, float x, float z)
        {
            float dx = bx - ax, dz = bz - az, length = dx * dx + dz * dz;
            float t = length < 1e-12f ? 0f : Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (z - az) * dz) / length));
            float px = ax + t * dx - x, pz = az + t * dz - z;
            return (float)Math.Sqrt(px * px + pz * pz);
        }

        /// <summary>
        /// A frame's placement for both what is judged: "ok" (the entity and the model, each less the carrier, both within
        /// 10 cm of the physics ground), "step" (one surface observed on its own, the navmesh triangle or the footprint ground,
        /// departs from the ground by more than 10 cm and holds both the entity and the model within 3 cm) or "placement"
        /// (anything else: no common surface explains both; review of S08-B on DESKTOP).
        /// </summary>
        public static string PlacementOfFrame(float entityLessCarrier, float modelLessCarrier, float physicsGround, float? navmeshSurface, float? footprintGround = null)
        {
            if (Math.Abs(entityLessCarrier - physicsGround) <= SurfaceStepMetres && Math.Abs(modelLessCarrier - physicsGround) <= SurfaceStepMetres) return "ok";
            foreach (float? surface in new[] { navmeshSurface, footprintGround })
                if (surface.HasValue && Math.Abs(surface.Value - physicsGround) > SurfaceStepMetres
                    && Math.Abs(entityLessCarrier - surface.Value) <= OnSurfaceMetres && Math.Abs(modelLessCarrier - surface.Value) <= OnSurfaceMetres) return "step";
            return "placement";
        }

        /// <summary>
        /// Whether a held press's trace ran to the order's completion: no probe failure, a frame after the release, and its
        /// last frame one on which the order was no longer pending (so the completion write is among the frames judged).
        /// </summary>
        public static bool HeldTraceComplete(string probeFailure, bool sawRelease, bool lastFramePending) => probeFailure == null && sawRelease && !lastFramePending;

        /// <summary>
        /// The accepted limitation for a shift made as a block clears (owner amendment of 2026-12-14): the product may credit
        /// up to one plausible step of its own movement at the block's boundary, the largest bound recorded on the frames after
        /// the release (<paramref name="boundaryStepMetres"/>: speed × frame time + 1 cm), and never more than the shift
        /// itself. Anything larger is still a credited displacement.
        /// </summary>
        public static bool WithinBoundaryStep(float creditedMetres, float shiftMetres, float boundaryStepMetres) =>
            !float.IsNaN(creditedMetres) && boundaryStepMetres > 0f && creditedMetres <= Math.Min(shiftMetres, boundaryStepMetres) + 0.002f;

        /// <summary>
        /// After a released press: the largest excess, over the frames after the release on which the order was still
        /// pending, of the height gained since the release over the resumed slope times the distance flown since the
        /// release, both measured from where and how high the flyer was when the press was released
        /// (<paramref name="originAlong"/>, <paramref name="originHeight"/>; review of S08-B on DESKTOP: the last held sample
        /// could lie farther back). Metres, at most 0 within the slope; infinite when a height is missing. The completion's own
        /// correction is judged apart.
        /// </summary>
        public static float ResumedExcess(IList<bool> held, IList<bool> pending, IList<float> along, IList<float> altitude, float originAlong, float originHeight, float slope)
        {
            float excess = 0f;
            bool released = false;
            for (int i = 0; i < held.Count; i++)
            {
                if (held[i]) continue;
                released = true;
                if (!pending[i]) break;
                if (altitude[i] < 0f) return float.PositiveInfinity;
                excess = Math.Max(excess, Math.Abs(altitude[i] - originHeight) - slope * Math.Max(0f, along[i] - originAlong));
            }

            return released ? excess : float.PositiveInfinity;
        }

        /// <summary>
        /// The slope a released press resumes at: the rest of the change over the rest of the route, at most the limit or
        /// the order's own slope if steeper (metres of height per metre of route).
        /// </summary>
        public static float ReleaseSlope(float heldAltitude, float targetAltitude, float restMetres, float ownSlope)
        {
            float needed = restMetres > 1e-5f ? Math.Abs(targetAltitude - heldAltitude) / restMetres : float.PositiveInfinity;
            return Math.Min(needed, Math.Max(ownSlope, ReleaseSlopeLimit));
        }

        /// <summary>
        /// The largest height change between consecutive frames from the last frame the press was held (inclusive), so the
        /// release's own frame counts, through the end of the trace (the completion included); -1 when the trace has no frame
        /// after the release, infinite when a height is missing on the way (review of S08-B on DESKTOP: a missing height
        /// once ended the measurement before a large completion write).
        /// </summary>
        public static float LargestChangeFromRelease(IList<bool> held, IList<float> altitude)
        {
            int release = -1;
            for (int i = 1; i < held.Count; i++)
            {
                if (held[i - 1] && !held[i])
                {
                    release = i;
                    break;
                }
            }

            if (release < 0) return -1f;
            float largest = 0f;
            for (int i = release; i < altitude.Count; i++)
            {
                if (altitude[i] < 0f || altitude[i - 1] < 0f) return float.PositiveInfinity;
                largest = Math.Max(largest, Math.Abs(altitude[i] - altitude[i - 1]));
            }

            return largest;
        }
    }
}
