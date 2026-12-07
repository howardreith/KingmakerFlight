using System;

namespace KingmakerFlight.Core
{
    /// <summary>A minimal 3D vector for the pose geometry (Core has no engine types).</summary>
    public struct PoseVector
    {
        public PoseVector(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }
        public float Y { get; }
        public float Z { get; }

        public static PoseVector operator +(PoseVector a, PoseVector b) => new PoseVector(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static PoseVector operator -(PoseVector a, PoseVector b) => new PoseVector(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static PoseVector operator *(PoseVector a, float s) => new PoseVector(a.X * s, a.Y * s, a.Z * s);

        public static float Dot(PoseVector a, PoseVector b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public float Length => (float)Math.Sqrt(Dot(this, this));

        public PoseVector Normalized => Length > 1e-6f ? this * (1f / Length) : this;
    }

    /// <summary>The leg targets of the hover stance for one leg, in world space.</summary>
    public struct LegTargets
    {
        public LegTargets(PoseVector knee, PoseVector foot)
        {
            Knee = knee;
            Foot = foot;
        }

        public PoseVector Knee { get; }
        public PoseVector Foot { get; }
    }

    /// <summary>
    /// The hover stance (Sprint 03, charter M2): presentation only. While a humanoid is airborne its legs hang relaxed
    /// instead of standing or walking: the thigh tilts slightly forward from the hip, the knee bends so the lower leg
    /// trails behind it, and the legs part slightly. The stance is defined against the character's own axes and its bone
    /// lengths, so it is the same every frame whatever the animation does (the legs do not cycle while travelling), and it
    /// never moves the unit: only leg bones under the visual avatar are turned. Mechanical height, reach and movement cost
    /// come from the entity, which the stance does not touch.
    /// </summary>
    public static class HoverPose
    {
        /// <summary>Forward tilt of the thigh from straight down, in degrees.</summary>
        public const float ThighForwardDegrees = 15f;

        /// <summary>Backward tilt of the lower leg from straight down, in degrees (the knee bend is the sum, 45°).</summary>
        public const float ShinBackDegrees = 30f;

        /// <summary>Outward tilt of each leg from straight down, in degrees.</summary>
        public const float SpreadDegrees = 4f;

        /// <summary>Seconds over which the stance blends in after takeoff.</summary>
        public const float BlendInSeconds = 0.3f;

        /// <summary>The posed feet are kept at least this far above the unit's own position (its mechanical height).</summary>
        public const float MinFootAboveRoot = 0.05f;

        /// <summary>Forward tilt of the thigh at full fold, in degrees.</summary>
        public const float FoldedThighForwardDegrees = 60f;

        /// <summary>Backward tilt of the lower leg at full fold, in degrees (knee bend 140°; the foot still trails the hip).</summary>
        public const float FoldedShinBackDegrees = 80f;

        /// <summary>
        /// The knee and foot targets for one leg. <paramref name="side"/> is +1 for the leg on the character's right, -1
        /// for the left; the axes are the character's own (unit length, mutually perpendicular). <paramref name="fold"/>
        /// (0 to 1) draws the legs up from the relaxed stance toward the folded one: thigh further forward, lower leg
        /// further back.
        /// </summary>
        public static LegTargets Targets(PoseVector hip, PoseVector up, PoseVector forward, PoseVector right, float thighLength, float shinLength, float side, float fold = 0f)
        {
            float k = fold <= 0f ? 0f : fold >= 1f ? 1f : fold;
            PoseVector down = up * -1f;
            PoseVector thighDirection = Direction(down, forward, right, ThighForwardAt(k, thighLength, shinLength), side * SpreadDegrees);
            PoseVector knee = hip + thighDirection * thighLength;
            PoseVector shinDirection = Direction(down, forward, right, -(ShinBackDegrees + (FoldedShinBackDegrees - ShinBackDegrees) * k), side * SpreadDegrees);
            return new LegTargets(knee, knee + shinDirection * shinLength);
        }

        /// <summary>How far the feet trail the hips, at least, at full fold (metres).</summary>
        public const float MinFoldedTrail = 0.02f;

        /// <summary>
        /// The thigh's forward tilt at full fold for these bone lengths: <see cref="FoldedThighForwardDegrees"/>, reduced
        /// when a long thigh over a short shin would otherwise bring the feet ahead of the hips (the knee's forward reach
        /// may not exceed the shin's backward reach less <see cref="MinFoldedTrail"/>), below the relaxed tilt if need be.
        /// </summary>
        public static float FoldedThighForward(float thighLength, float shinLength) => ThighForwardAt(1f, thighLength, shinLength);

        /// <summary>
        /// The thigh's forward tilt at a fold (0 relaxed, 1 full) for these bone lengths: the stance's tilt for that fold,
        /// capped at every fold so the knee's forward reach never exceeds the shin's backward reach less
        /// <see cref="MinFoldedTrail"/> (Codex round 7: a 0.55 m thigh over a 0.14 m shin put the relaxed foot 7 cm ahead).
        /// </summary>
        public static float ThighForwardAt(float fold, float thighLength, float shinLength)
        {
            float k = fold <= 0f ? 0f : fold >= 1f ? 1f : fold;
            double wanted = ThighForwardDegrees + (FoldedThighForwardDegrees - ThighForwardDegrees) * k;
            if (thighLength <= 1e-4f) return (float)wanted;
            double shinBack = ShinBackDegrees + (FoldedShinBackDegrees - ShinBackDegrees) * k;
            double back = shinLength * Math.Sin(shinBack * Math.PI / 180.0) - MinFoldedTrail;
            double limit = back <= 0 ? 0 : back >= thighLength ? 90 : Math.Asin(back / thighLength) * 180.0 / Math.PI;
            return (float)Math.Max(0.0, Math.Min(wanted, limit));
        }

        /// <summary>
        /// The least fold (0 to 1) that reaches the target of the lower posed foot at least <see cref="MinFootAboveRoot"/>
        /// above the unit's own height, given the lower foot's target height at a fold; 1 when even full fold falls short (a
        /// target, not a guarantee). Zero while the
        /// animation holds the hips high enough. Run 20261206T193547Z: in turn-based combat the animated combat stance
        /// lowered the hips so far that the relaxed legs reached 0.06 m from the floor at 0.5 m altitude. The fold replaces
        /// the earlier pelvis lift, which moved the whole upper body and a held weapon's collider with it (Codex round 3).
        /// </summary>
        public static float Fold(Func<float, float> lowerFootHeightAtFold, float rootHeight)
        {
            float wanted = rootHeight + MinFootAboveRoot;
            if (lowerFootHeightAtFold(0f) >= wanted) return 0f;
            if (lowerFootHeightAtFold(1f) < wanted) return 1f;
            float low = 0f, high = 1f;
            for (int i = 0; i < 20; i++)
            {
                float mid = (low + high) * 0.5f;
                if (lowerFootHeightAtFold(mid) >= wanted) high = mid; else low = mid;
            }

            return high;
        }

        /// <summary>
        /// A local scale the rigid leg aim can use: every axis positive and equal to within floating-point noise (1e-4
        /// relative), so even many ancestors together leave no measurable stretch, shear or mirror.
        /// </summary>
        public static bool IsUniformScale(float x, float y, float z)
        {
            if (!(x > 0f && y > 0f && z > 0f)) return false;
            float max = Math.Max(x, Math.Max(y, z)), min = Math.Min(x, Math.Min(y, z));
            return (max - min) <= 1e-4f * max;
        }

        /// <summary>The blend weight of the stance a given time after takeoff (0 to 1).</summary>
        public static float Weight(float secondsAirborne) =>
            secondsAirborne <= 0f ? 0f : secondsAirborne >= BlendInSeconds ? 1f : secondsAirborne / BlendInSeconds;

        private static PoseVector Direction(PoseVector down, PoseVector forward, PoseVector right, float forwardDegrees, float outwardDegrees)
        {
            double f = forwardDegrees * Math.PI / 180.0, o = outwardDegrees * Math.PI / 180.0;
            PoseVector v = down * (float)(Math.Cos(f) * Math.Cos(o)) + forward * (float)Math.Sin(f) + right * (float)(Math.Cos(f) * Math.Sin(o));
            return v.Normalized;
        }
    }
}
