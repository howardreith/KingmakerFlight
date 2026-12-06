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

        /// <summary>The most the pelvis is raised to keep the feet clear (a deep animated crouch).</summary>
        public const float MaxPelvisLift = 0.8f;

        /// <summary>
        /// How far to raise the pelvis (presentation only) so the lower posed foot sits at least <see cref="MinFootAboveRoot"/>
        /// above the unit's own position: zero while the animation already holds the hips high enough, at most
        /// <see cref="MaxPelvisLift"/>. Run 20261206T193547Z: in turn-based combat the animated combat stance lowered the
        /// hips to 0.37 m above the unit, so the hanging legs reached 0.06 m from the floor at 0.5 m altitude.
        /// </summary>
        public static float PelvisLift(float rootHeight, float lowerFootTargetHeight)
        {
            float deficit = rootHeight + MinFootAboveRoot - lowerFootTargetHeight;
            return deficit <= 0f ? 0f : Math.Min(deficit, MaxPelvisLift);
        }

        /// <summary>
        /// The knee and foot targets for one leg. <paramref name="side"/> is +1 for the leg on the character's right, -1
        /// for the left; the axes are the character's own (unit length, mutually perpendicular).
        /// </summary>
        public static LegTargets Targets(PoseVector hip, PoseVector up, PoseVector forward, PoseVector right, float thighLength, float shinLength, float side)
        {
            PoseVector down = up * -1f;
            PoseVector thighDirection = Direction(down, forward, right, ThighForwardDegrees, side * SpreadDegrees);
            PoseVector knee = hip + thighDirection * thighLength;
            PoseVector shinDirection = Direction(down, forward, right, -ShinBackDegrees, side * SpreadDegrees);
            return new LegTargets(knee, knee + shinDirection * shinLength);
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
