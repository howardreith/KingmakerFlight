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
        /// does not, but the game's navmesh surface there, observed on its own, departs from the ground by more than 10 cm and
        /// the entity stands on that surface within 3 cm: a terrain step the game walks too), or "placement" (an error nothing
        /// observed explains; it counts against the flight).
        /// </summary>
        public static string Placement(float entityLessCarrier, float physicsGround, float? navmeshSurface)
        {
            if (Math.Abs(entityLessCarrier - physicsGround) <= SurfaceStepMetres) return "ok";
            if (navmeshSurface.HasValue && Math.Abs(navmeshSurface.Value - physicsGround) > SurfaceStepMetres
                && Math.Abs(entityLessCarrier - navmeshSurface.Value) <= OnSurfaceMetres) return "step";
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
        /// release's own frame counts; -1 when the trace has no frame after the release.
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
                if (altitude[i] < 0f || altitude[i - 1] < 0f) break;
                largest = Math.Max(largest, Math.Abs(altitude[i] - altitude[i - 1]));
            }

            return largest;
        }
    }
}
