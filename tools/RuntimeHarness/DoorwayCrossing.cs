using System;
using System.Collections.Generic;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The pad passage's own observations (Codex round 14, R13-F3), on the floor plane (x, z): whether a point lies in the back
    /// room (beyond the doorway on the back room's side, and within a distance of the lab's point), and where the flyer's
    /// trajectory crossed the doorway's line from the door side to the back room's (its lateral offset from the doorway's
    /// centre; null when it never crossed). A cursor that missed the back room, or a path that went round by another opening
    /// (crossing the line far from the doorway) or never crossed, cannot qualify from where the flyer ended.
    /// </summary>
    internal static class DoorwayCrossing
    {
        public const float HalfWidth = .75f;

        private static float[] Axis(float[] doorSide, float[] backRoom)
        {
            float dx = backRoom[0] - doorSide[0], dz = backRoom[1] - doorSide[1];
            float n = (float)Math.Sqrt(dx * dx + dz * dz);
            return n < 1e-4f ? new[] { 1f, 0f } : new[] { dx / n, dz / n };
        }

        private static float Along(float[] p, float[] doorway, float[] axis) => (p[0] - doorway[0]) * axis[0] + (p[1] - doorway[1]) * axis[1];

        private static float Across(float[] p, float[] doorway, float[] axis) => Math.Abs(-(p[0] - doorway[0]) * axis[1] + (p[1] - doorway[1]) * axis[0]);

        /// <summary>Beyond the doorway on the back room's side and within <paramref name="within"/> of the lab's point.</summary>
        public static bool InBackRoom(float[] point, float[] doorSide, float[] doorway, float[] backRoom, float within)
        {
            if (point == null) return false;
            float dx = point[0] - backRoom[0], dz = point[1] - backRoom[1];
            return Along(point, doorway, Axis(doorSide, backRoom)) > 0f && Math.Sqrt(dx * dx + dz * dz) <= within;
        }

        /// <summary>The lateral offset where the path first crossed the doorway's line toward the back room, or null.</summary>
        public static float? Lateral(IList<float[]> path, float[] doorSide, float[] doorway, float[] backRoom)
        {
            if (path == null) return null;
            float[] axis = Axis(doorSide, backRoom);
            for (int i = 1; i < path.Count; i++)
            {
                float a = Along(path[i - 1], doorway, axis), b = Along(path[i], doorway, axis);
                if (a > 0f || b <= 0f) continue;
                float t = a / (a - b);
                var at = new[] { path[i - 1][0] + t * (path[i][0] - path[i - 1][0]), path[i - 1][1] + t * (path[i][1] - path[i - 1][1]) };
                return Across(at, doorway, axis);
            }
            return null;
        }

        public static bool ThroughTheDoorway(IList<float[]> path, float[] doorSide, float[] doorway, float[] backRoom) =>
            Lateral(path, doorSide, doorway, backRoom) is float lateral && lateral <= HalfWidth;

        /// <summary>
        /// The doorway observed on the walk itself: some sample, taken while the flyer was on the ground, had an overhead (the
        /// distance up to the first surface; negative: none within reach) of <paramref name="maxLintel"/> or less, the low lintel
        /// the course lands for. The lab's doorway point is an estimate (s17-r14a), so its line alone does not place the doorway.
        /// </summary>
        /// <summary>
        /// The pad passage's traversal, the one rule the cell and the tests use (Codex rounds 15 and 16, R13-F3): the trajectory
        /// crossed the line between the rooms toward the back room within <see cref="HalfWidth"/> of the doorway point (the
        /// intended opening's place), and at that crossing (within <paramref name="near"/>) the flyer walked on the ground under an
        /// overhead of <paramref name="maxLintel"/> or less, the opening's low lintel. A crossing elsewhere on the line, a low
        /// overhead elsewhere, or no lintel observed does not qualify; when the doorway point is not a supported location, a
        /// failure here is a traversal not shown, not a bypass shown. <paramref name="path"/>, <paramref name="overheads"/> and
        /// <paramref name="grounded"/> are the same samples.
        /// </summary>
        public static bool Traversal(IList<float[]> path, IList<float> overheads, IList<bool> grounded, float[] doorSide, float[] doorway,
            float[] backRoom, float maxLintel = 1.6f, float near = 1f)
        {
            if (path == null || overheads == null || grounded == null || path.Count != overheads.Count || path.Count != grounded.Count) return false;
            float[] axis = Axis(doorSide, backRoom);
            for (int i = 1; i < path.Count; i++)
            {
                float a = Along(path[i - 1], doorway, axis), b = Along(path[i], doorway, axis);
                if (a > 0f || b <= 0f) continue;
                float t = a / (a - b);
                var at = new[] { path[i - 1][0] + t * (path[i][0] - path[i - 1][0]), path[i - 1][1] + t * (path[i][1] - path[i - 1][1]) };
                if (Across(at, doorway, axis) > HalfWidth) return false;
                for (int k = 0; k < path.Count; k++)
                {
                    float dx = path[k][0] - at[0], dz = path[k][1] - at[1];
                    if (grounded[k] && overheads[k] > 0f && overheads[k] <= maxLintel && Math.Sqrt(dx * dx + dz * dz) <= near) return true;
                }
                return false;
            }
            return false;
        }

        public static bool UnderLowLintel(IList<float> overheads, IList<bool> grounded, float maxLintel)
        {
            if (overheads == null || grounded == null) return false;
            for (int i = 0; i < Math.Min(overheads.Count, grounded.Count); i++)
                if (grounded[i] && overheads[i] > 0f && overheads[i] <= maxLintel) return true;
            return false;
        }
    }
}
