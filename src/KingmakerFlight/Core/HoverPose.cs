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

    /// <summary>The fold chosen for one frame, and whether the stance at that fold keeps the feet clear.</summary>
    public struct FoldDecision
    {
        public FoldDecision(float fold, bool clear)
        {
            Fold = fold;
            Clear = clear;
        }

        /// <summary>0 hanging free to 1 fully drawn up.</summary>
        public float Fold { get; }

        /// <summary>False when even full fold leaves a foot within the clearance: the stance must not be written.</summary>
        public bool Clear { get; }
    }

    /// <summary>
    /// The hover stance (Sprint 03; reworked in Sprint 06 for charter 1.2): presentation only. While a humanoid is airborne
    /// its legs hang beneath the hips instead of standing or walking: the thighs point almost straight down, the knees are
    /// only slightly relaxed, the lower legs continue downward and trail a little, and the legs part slightly (one knee a
    /// touch more relaxed than the other, as hanging legs are). While the character travels the legs sweep a little
    /// rearward. Only when the animation lowers the hips so far that the feet would come within
    /// <see cref="MinFootClearance"/> of the reference surface (possible at the lowest altitudes) are the legs drawn up, by
    /// as little as clearance needs, the lower legs trailing back before the thighs come forward. The stance is defined
    /// against the character's own axes and its bone lengths, so the legs do not cycle while travelling, and it never moves
    /// the unit: only leg bones under the visual avatar are turned. Mechanical height, reach and movement cost come from
    /// the entity, which the stance does not touch.
    /// </summary>
    public static class HoverPose
    {
        /// <summary>Forward tilt of the thigh from straight down, in degrees, with the legs hanging free.</summary>
        public const float ThighForwardDegrees = 4f;

        /// <summary>Backward tilt of the lower leg from straight down, in degrees (the knee bend is the sum, 14 degrees).</summary>
        public const float ShinBackDegrees = 10f;

        /// <summary>The more relaxed leg (the character's left) hangs with its thigh this much further forward.</summary>
        public const float RelaxedLegThighDegrees = 3f;

        /// <summary>The more relaxed leg's lower leg trails this much further back (its knee bends 23 degrees in all).</summary>
        public const float RelaxedLegShinDegrees = 6f;

        /// <summary>Outward tilt of each leg from straight down, in degrees.</summary>
        public const float SpreadDegrees = 3f;

        /// <summary>The feet hang with the toes this far below level, in degrees (a standing foot is level).</summary>
        public const float FootDroopDegrees = 20f;

        /// <summary>At full travel the thighs swing this far back from their hanging tilt, in degrees.</summary>
        public const float TravelThighBackDegrees = 10f;

        /// <summary>At full travel the lower legs trail this much further back, in degrees.</summary>
        public const float TravelShinBackDegrees = 12f;

        /// <summary>The horizontal speed (metres per second) from which the character counts as travelling.</summary>
        public const float TravelSpeed = 0.5f;

        /// <summary>Seconds over which the travel sweep eases in and out.</summary>
        public const float TravelBlendSeconds = 0.35f;

        /// <summary>Seconds over which the stance blends in after takeoff.</summary>
        public const float BlendInSeconds = 0.3f;

        /// <summary>The lowest point of each posed foot is kept at least this far above the reference surface.</summary>
        public const float MinFootClearance = 0.05f;

        /// <summary>The sole and toe are taken to reach this far below the lowest foot bone (the skin around the bones).</summary>
        public const float SoleBelowBone = 0.04f;

        /// <summary>How far a foot is taken to reach below its ankle when it has no toe bones to measure.</summary>
        public const float DefaultFootDrop = 0.10f;

        /// <summary>The most a foot is taken to reach below its ankle (an attachment far below the foot is not the foot).</summary>
        public const float MaxFootDrop = 0.30f;

        /// <summary>Forward tilt of the thigh at full fold, in degrees.</summary>
        public const float FoldedThighForwardDegrees = 35f;

        /// <summary>Backward tilt of the lower leg at full fold, in degrees (knee bend 120 degrees; the foot still trails the hip).</summary>
        public const float FoldedShinBackDegrees = 85f;

        /// <summary>
        /// The knee and foot targets for one leg. <paramref name="side"/> is +1 for the leg on the character's right, -1
        /// for the left; the axes are the character's own (unit length, mutually perpendicular). <paramref name="fold"/>
        /// (0 to 1) draws the legs up from the hanging stance toward the folded one; <paramref name="travel"/> (0 to 1)
        /// sweeps the hanging legs rearward.
        /// </summary>
        public static LegTargets Targets(PoseVector hip, PoseVector up, PoseVector forward, PoseVector right, float thighLength, float shinLength, float side, float fold = 0f, float travel = 0f)
        {
            PoseVector down = up * -1f;
            PoseVector thighDirection = Direction(down, forward, right, ThighForwardAt(fold, thighLength, shinLength, side, travel), side * SpreadDegrees);
            PoseVector knee = hip + thighDirection * thighLength;
            PoseVector shinDirection = Direction(down, forward, right, -ShinBackAt(fold, side, travel), side * SpreadDegrees);
            return new LegTargets(knee, knee + shinDirection * shinLength);
        }

        /// <summary>How far the feet trail the hips, at least, at every fold (metres).</summary>
        public const float MinFoldedTrail = 0.02f;

        private static float Clamp01(float value) => value <= 0f ? 0f : value >= 1f ? 1f : value;

        /// <summary>
        /// The lower leg's backward tilt, in degrees: the hanging tilt of that leg (the left a little more), swept further
        /// back by travel, rising evenly with the fold to <see cref="FoldedShinBackDegrees"/> on both legs.
        /// </summary>
        public static float ShinBackAt(float fold, float side = 1f, float travel = 0f)
        {
            float k = Clamp01(fold), v = Clamp01(travel);
            float hanging = ShinBackDegrees + (side < 0f ? RelaxedLegShinDegrees : 0f) + v * TravelShinBackDegrees;
            return hanging + (FoldedShinBackDegrees - hanging) * k;
        }

        /// <summary>
        /// The thigh's forward tilt at full fold for these bone lengths: <see cref="FoldedThighForwardDegrees"/>, reduced
        /// when a long thigh over a short shin would otherwise bring the feet ahead of the hips.
        /// </summary>
        public static float FoldedThighForward(float thighLength, float shinLength) => ThighForwardAt(1f, thighLength, shinLength);

        /// <summary>
        /// The thigh's forward tilt, in degrees (negative: behind the hip), at a fold (0 hanging, 1 full) for these bone
        /// lengths. The wanted tilt is the leg's hanging tilt (the left a little more, less the travel sweep) rising with
        /// the square of the fold, so a small fold trails the lower legs before it brings the thighs forward (never a
        /// seated silhouette for a small correction). It is capped at every fold so the knee's forward reach never exceeds
        /// the lower leg's backward reach less <see cref="MinFoldedTrail"/>: the feet always trail the hips (Codex round 7
        /// of Sprint 03: a 0.55 m thigh over a 0.14 m shin put the foot 7 cm ahead).
        /// </summary>
        public static float ThighForwardAt(float fold, float thighLength, float shinLength, float side = 1f, float travel = 0f)
        {
            float k = Clamp01(fold), v = Clamp01(travel);
            double hanging = ThighForwardDegrees + (side < 0f ? RelaxedLegThighDegrees : 0f) - v * TravelThighBackDegrees;
            double wanted = hanging + (FoldedThighForwardDegrees - hanging) * k * k;
            if (wanted <= 0.0 || thighLength <= 1e-4f) return (float)wanted;
            double back = shinLength * Math.Sin(ShinBackAt(k, side, v) * Math.PI / 180.0) - MinFoldedTrail;
            double limit = back <= 0 ? 0 : back >= thighLength ? 90 : Math.Asin(back / thighLength) * 180.0 / Math.PI;
            return (float)Math.Max(0.0, Math.Min(wanted, limit));
        }

        /// <summary>
        /// The stance is solved for this much more than <see cref="MinFootClearance"/> (metres), so that what is written
        /// and then measured meets the 5 cm itself, with nothing allowed under it for rounding: the measurement of the
        /// written feet (<see cref="FootClear"/>) has no tolerance (review of the Sprint 06 corrections).
        /// </summary>
        public const float SolveMargin = 0.005f;

        /// <summary>After the stance was withheld, it is not tried again for this long (seconds), so it cannot flicker.</summary>
        public const float WithholdSeconds = 0.25f;

        /// <summary>
        /// The fold for a frame, and whether it meets the clearance. <paramref name="lowerAnkleOverRequirementAtFold"/> is
        /// the lower ankle's target height less what that foot needs for the 5 cm, at a fold. The fold is the least one
        /// that leaves <see cref="SolveMargin"/> and <paramref name="extra"/> over that. When even full fold falls short
        /// the decision says so (<see cref="FoldDecision.Clear"/> false) and the caller writes no stance that frame: the
        /// 5 cm is a rule, not a target, and a stance that would break it is not shown (owner review of Sprint 06).
        /// <paramref name="extra"/> is what a written stance was measured short by (<see cref="Deeper"/>).
        /// </summary>
        public static FoldDecision Resolve(Func<float, float> lowerAnkleOverRequirementAtFold, float extra = 0f)
        {
            float needed = SolveMargin + Math.Max(0f, extra);
            float fold = Fold(lowerAnkleOverRequirementAtFold, needed);
            return new FoldDecision(fold, lowerAnkleOverRequirementAtFold(fold) >= needed);
        }

        /// <summary>
        /// What to ask of the next solve when the stance as written was measured at <paramref name="measuredClearance"/>
        /// (the complete feet over the surface) with <paramref name="extraSoFar"/> already asked: the shortfall under the
        /// 5 cm more, and the margin again. The feet as they are (toes the animation moved, a bone the solve did not know)
        /// can reach lower than the solve assumed; the next solve draws the legs up by that much.
        /// </summary>
        public static float Deeper(float measuredClearance, float extraSoFar) =>
            Math.Max(0f, extraSoFar) + Math.Max(0f, MinFootClearance - measuredClearance) + SolveMargin;

        /// <summary>
        /// The lowest point of a complete foot as it is posed, measured: its lowest bone (the ankle, or any bone below it;
        /// pass NaN when the foot has no bones below the ankle, and the default reach is assumed) less the sole around the
        /// bones. Nothing caps it: whatever hangs under the ankle is the foot as far as the clearance is concerned, and a
        /// foot that reaches further than the stance can lift is a stance that is not written.
        /// </summary>
        public static float FootLowest(float ankleHeight, float lowestBoneHeight) =>
            float.IsNaN(lowestBoneHeight) ? ankleHeight - DefaultFootDrop : Math.Min(ankleHeight, lowestBoneHeight) - SoleBelowBone;

        /// <summary>
        /// Whether a posed foot whose lowest point is at <paramref name="footLowest"/> is clear of the surface by the
        /// rule: at least <see cref="MinFootClearance"/>, with no tolerance.
        /// </summary>
        public static bool FootClear(float footLowest, float surfaceHeight) => footLowest - surfaceHeight >= MinFootClearance;

        /// <summary>
        /// The least fold (0 to 1) that brings the lower posed ankle up to <paramref name="requiredHeight"/>, given the
        /// lower ankle's target height at a fold; 1 when even full fold falls short (<see cref="Resolve"/> then reports
        /// the clearance as not met, and no stance is written). Zero
        /// while the legs hang clear, which they do at every comfortable altitude: the required height is measured from the
        /// reference surface (<see cref="RequiredAnkleHeight"/>), not from the unit's own height, so the legs are drawn up
        /// only where the ground is actually close. (Sprint 03 kept the feet above the unit's own height, which folded the
        /// legs into a seated shape at any altitude whenever an animation lowered the hips; the owner rejected it.)
        /// </summary>
        public static float Fold(Func<float, float> lowerFootHeightAtFold, float requiredHeight)
        {
            if (lowerFootHeightAtFold(0f) >= requiredHeight) return 0f;
            if (lowerFootHeightAtFold(1f) < requiredHeight) return 1f;
            float low = 0f, high = 1f;
            for (int i = 0; i < 20; i++)
            {
                float mid = (low + high) * 0.5f;
                if (lowerFootHeightAtFold(mid) >= requiredHeight) high = mid; else low = mid;
            }

            return high;
        }

        /// <summary>
        /// The height an ankle must reach so its foot's lowest point stays <see cref="MinFootClearance"/> above the
        /// reference surface: the surface, the clearance, and how far that foot reaches below its ankle as posed.
        /// </summary>
        public static float RequiredAnkleHeight(float surfaceHeight, float footDrop) => surfaceHeight + MinFootClearance + FootDrop(footDrop);

        /// <summary>
        /// How far a posed foot reaches below its ankle: the lowest of its bones below the ankle (as measured; negative or
        /// missing means none was found) plus the sole around them, within sane bounds.
        /// </summary>
        public static float FootDrop(float lowestBoneBelowAnkle)
        {
            if (float.IsNaN(lowestBoneBelowAnkle) || lowestBoneBelowAnkle < 0f) return DefaultFootDrop;
            return Math.Min(MaxFootDrop, lowestBoneBelowAnkle + SoleBelowBone);
        }

        /// <summary>
        /// The travel sweep's weight one frame on: it eases toward 1 while the character's horizontal speed is at least
        /// <see cref="TravelSpeed"/> and toward 0 otherwise, over <see cref="TravelBlendSeconds"/>. A frame without game time
        /// (paused) changes nothing.
        /// </summary>
        public static float TravelWeight(float current, float horizontalSpeed, float deltaSeconds)
        {
            float now = Clamp01(current);
            if (!(deltaSeconds > 0f)) return now;
            float step = deltaSeconds / TravelBlendSeconds;
            return horizontalSpeed >= TravelSpeed ? Math.Min(1f, now + step) : Math.Max(0f, now - step);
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
        /// <summary>How quickly the pelvis steadying follows a change of its share (seconds of game time to ~63%).</summary>
        public const float PelvisBlendSeconds = 0.15f;

        /// <summary>
        /// Pro review R19: the share of the stride's rise and fall taken out of the pelvis, eased toward `target` (the travel
        /// weight, or 0 while casting or attacking) over game time, so an action starting mid-glide never drops the hips in one
        /// frame. Unchanged while paused.
        /// </summary>
        public static float PelvisShare(float share, float target, float seconds)
        {
            target = target < 0f ? 0f : target > 1f ? 1f : target;
            if (!(seconds > 0f)) return share;
            return share + (target - share) * (1f - (float)Math.Exp(-seconds / PelvisBlendSeconds));
        }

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
