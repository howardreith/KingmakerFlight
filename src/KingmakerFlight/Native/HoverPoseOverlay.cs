using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Runs the hover stance after the game's own late updates (execution order 32000): animation has already been applied
    /// to the bones this frame, and the stance is written on top of it, every frame, for the units Flight holds airborne.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    internal sealed class HoverPoseHost : MonoBehaviour
    {
        private void LateUpdate() => HoverPoseOverlay.Apply();
    }

    /// <summary>
    /// The hover stance (<see cref="HoverPose"/>) on the native humanoid rig: presentation only. For each unit Flight holds
    /// airborne whose character avatar (possibly on the view's own object) has the named leg bones (Pelvis, L_/R_Up_leg,
    /// L_/R_leg, L_/R_foot, each leg a chain under the pelvis), the thigh and lower leg are turned so the knee and foot sit
    /// at the stance's targets, blending in over the first 0.3 s of flight. CruiseOverlay adds a filtered travel lean.
    /// Only when the animation lowers the hips so far that a foot would come
    /// within 5 cm of the reference surface (the ground the flight's altitude is measured from) are the legs drawn up, by
    /// as little as that takes (<see cref="HoverPose.Resolve"/>); at comfortable altitudes they never are. When no fold can
    /// keep the feet clear, and whenever the pose as written measures short of the rule, nothing is written that frame:
    /// the animator's legs stay, and the pelvis is never moved to make room.
    /// <para>
    /// The overlay never writes to the pelvis, simulation root, carrier or view. The spine and arms are optional
    /// and preserve the animated torso locator throughout the render interval. Both leg subtrees are
    /// checked every frame before writing: a body with any joint, rigidbody, or collider other than one on the game's
    /// cosmetic <c>ClothCollider</c> layer anywhere in a leg is not posed. Height, reach and movement cost therefore come
    /// from the entity exactly as before.
    /// </para>
    /// <para>
    /// Each written bone keeps the animator's last rotation (compared exactly, component by component): one still holding
    /// the overlay's write when the next frame starts (the animator did not run, for example while culled or paused) is put
    /// back to that rotation before the stance is applied again, so nothing compounds; a failure part way through a frame
    /// reverts that frame's writes; when the stance stops (landing, switched off, rig replaced), bones still holding the
    /// overlay's writes are restored. A rig whose avatar changes or whose chain breaks is rebuilt; an unsupported body is
    /// left alone and looked at again later; a failure is isolated to its unit and reported.
    /// </para>
    /// </summary>
    internal static partial class HoverPoseOverlay
    {
        private const int RetryFrames = 60;

        /// <summary>The game's layer for colliders that only cloth simulation uses (the fixture's cape colliders on its legs).</summary>
        private const string CosmeticColliderLayer = "ClothCollider";

        private static readonly Dictionary<string, Rig> rigs = new Dictionary<string, Rig>(StringComparer.Ordinal);

        /// <summary>The stance is shown (default). Off, airborne units keep the animator's legs (for comparison).</summary>
        public static bool Enabled { get; set; } = true;

        public static long FramesApplied { get; private set; }

        public static string LastFailure { get; private set; }

        internal static void Apply()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            FlightController controller = FlightApi.ControllerForPose;
            if (controller != null)
            {
                foreach (FlightRecord record in SafeOwned(controller))
                {
                    try
                    {
                        if (!(record.Body is UnitFlightBody body) || !controller.IsAirborne(body.Id)) continue;
                        UnitEntityView view = body.Unit?.View;
                        if (view == null) continue;
                        seen.Add(body.Id);
                        ApplyTo(body, view, record.Serial, controller.OwnedAltitude(body.Id) ?? 0f);
                    }
                    catch (Exception exception)
                    {
                        LastFailure = exception.GetType().Name + ": " + exception.Message;
                    }
                }
            }

            // Units no longer held airborne (landed, released, the controller gone): restore and forget them.
            var stale = new List<string>();
            foreach (KeyValuePair<string, Rig> entry in rigs) if (!seen.Contains(entry.Key)) stale.Add(entry.Key);
            foreach (string id in stale)
            {
                Rig rig = rigs[id];
                rigs.Remove(id);
                rig.Restore();
            }
        }

        /// <summary>
        /// Diagnostics for one unit's written bones: each as "name:owned" (still holding the overlay's last write),
        /// "name:changed" (rewritten since by someone else) or "name:base" (no write outstanding).
        /// </summary>
        internal static string BoneOwnership(UnitEntityData unit)
        {
            if (unit == null || !rigs.TryGetValue(unit.UniqueId, out Rig rig) || rig.Unsupported != null || rig.Left == null) return "";
            var parts = new List<string>();
            foreach (Bone bone in new[] { rig.Left.Thigh, rig.Left.Calf, rig.Left.FootBone, rig.Right.Thigh, rig.Right.Calf, rig.Right.FootBone })
            {
                string state = bone.Transform == null ? "gone" : !bone.Written ? "base" : Same(bone.Transform.localRotation, bone.WrittenRotation) ? "owned" : "changed";
                parts.Add((bone.Transform != null ? bone.Transform.name : "?") + ":" + state);
            }

            return string.Join(",", parts.ToArray());
        }

        /// <summary>Rigs currently tracked (diagnostics; zero after <see cref="RestoreAll"/>).</summary>
        internal static int TrackedRigs => rigs.Count;


        /// <summary>
        /// Restores every tracked rig's still-owned leg rotations (a rotation another writer changed since is kept) and
        /// forgets all rigs, synchronously; safe to call again. Used on unload, before the host is destroyed.
        /// </summary>
        internal static void RestoreAll()
        {
            foreach (Rig rig in new List<Rig>(rigs.Values))
            {
                try { rig.Restore(); }
                catch (Exception exception) { LastFailure = exception.GetType().Name + ": " + exception.Message; }
            }

            rigs.Clear();
        }

        private static void ApplyTo(UnitFlightBody body, UnitEntityView view, long flight, float altitude)
        {
            rigs.TryGetValue(body.Id, out Rig rig);
            if (rig != null && rig.Flight != flight)
            {
                // A new flight (the unit landed and took off again between updates): its own blend and references.
                rig.Restore();
                rigs.Remove(body.Id);
                rig = null;
            }

            string invalid = rig?.Invalid(view);
            if (rig != null && invalid != null)
            {
                rig.Restore();
                // Every rebuild follows a release that showed the animated legs again, so its blend starts over (Codex round
                // 21: a rig acquired late, or rebuilt, would otherwise jump straight to the weight of the original takeoff).
                Transform avatarNow = view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                // A new view or avatar is built against at once; a broken chain or physics in a leg waits for the retry,
                // recorded against the current view and avatar (so the retry is not reset every frame).
                // A flight-long suppression, new or existing, survives a view or avatar rebuild while any suppressed bone is
                // still the same transform under the new avatar, by identity (Codex rounds 27 and 28: a rebuild that carries
                // the affected leg over, even with duplicate names for a while, must not clear it); it clears when those bones
                // are replaced or the flight ends.
                List<KeyValuePair<string, Transform>> suppress = invalid == Rig.OffsetsMoved ? rig.MovedBones : rig.SuppressedForFlight ? rig.SuppressedBones : null;
                bool sameBody = rig.View == view && rig.Avatar == avatarNow;
                bool keep = suppress != null && (sameBody || Rig.AnySurvives(suppress, avatarNow));
                rig = !sameBody && !keep
                    ? Rig.Build(view, Time.time)
                    : new Rig
                    {
                        View = view, BlendStart = Time.time, BuiltFrame = Time.frameCount, Unsupported = keep ? Rig.OffsetsMoved : invalid, Avatar = avatarNow,
                        SuppressedForFlight = keep,
                        SuppressedBones = keep ? suppress : null,
                    };
                rig.Flight = flight;
                rigs[body.Id] = rig;
            }

            // A suppression covers the chain whose segment moved: replacement bones under the same avatar are acquired at the
            // ordinary retry (Codex round 18).
            if (rig == null || (rig.Unsupported != null && Time.frameCount - rig.BuiltFrame >= RetryFrames
                && (!rig.SuppressedForFlight || rig.ChainReplaced())))
            {
                rig = Rig.Build(view, Time.time); // the blend starts when the rig can first pose
                rig.Flight = flight;
                rigs[body.Id] = rig;
            }

            if (rig.Unsupported != null) return;
            rig.BeginFrame(); // the animator's pose for this frame (or the last one, if it did not run)
            if (!Enabled)
            {
                rig.Paused = true;
                return;
            }

            if (rig.Paused)
            {
                // The animated legs were shown while the stance was off: it blends in again from them (Codex round 22).
                rig.Paused = false;
                rig.BlendStart = Time.time;
                // And the travel sweep starts over from rest: where the unit went while the stance was off is not travel
                // seen by the stance (review of S06-A: the first frame back measured the whole off period as one step).
                rig.ResetTravel();
            }

            try
            {
                float weight = HoverPose.Weight(Time.time - rig.BlendStart);
                Transform t = view.transform;
                // The travel sweep follows the character's own horizontal motion in game time (nothing moves it while paused).
                var cruise = rig.Cruise;
                var position = body.Unit.Position;
                bool acting = Acting(view);
                cruise.Observe(position.x, position.z, Kingmaker.Game.Instance?.TimeController?.GameDeltaTime ?? 0f, acting);
                bool canLean = !acting && rig.Upper != null && rig.Upper.Valid(view.CenterTorso);
                float travel = rig.LastTravel = cruise.Weight;
                // The stride's rise and fall is taken out of the pelvis before the legs are solved, so the feet stay clear
                // of the surface from where the hips then are; casting, hits and attacks keep their own motion.
                rig.Steady.Apply(t, acting ? 0f : travel, Kingmaker.Game.Instance?.TimeController?.GameDeltaTime ?? 0f);
                float posture = canLean ? cruise.UpperWeight : 0f;
                Quaternion heading = Quaternion.Slerp(t.rotation, Quaternion.AngleAxis(cruise.Yaw, Vector3.up), travel * posture);
                Quaternion legs = heading * Quaternion.AngleAxis(cruise.LegPitch * posture, Vector3.right);
                // The reference surface is the ground the flight's altitude is measured from: the unit's own height less
                // that altitude. Each foot's lowest point (its toe bones as posed, and the sole around them) is kept 5 cm
                // above it whatever the animation does with the hips, by drawing the legs up as little as that takes. At
                // comfortable altitudes nothing is near and the legs simply hang.
                float surface = body.Unit.Position.y - altitude;
                Quaternion droop = Quaternion.AngleAxis(HoverPose.FootDroopDegrees, legs * Vector3.right);
                // This frame's hips, segment lengths and axes, read once: the clearance search below asks for the ankle's
                // height at many folds, and nothing it reads changes until the stance is written.
                LegFrame leftNow = new LegFrame(rig.Left, legs), rightNow = new LegFrame(rig.Right, legs);
                float leftNeeds = HoverPose.RequiredAnkleHeight(surface, FootDrop(rig.Left, legs, droop)), rightNeeds = HoverPose.RequiredAnkleHeight(surface, FootDrop(rig.Right, legs, droop));
                Func<float, float> over = k => Math.Min(leftNow.AnkleHeight(k, travel) - leftNeeds, rightNow.AnkleHeight(k, travel) - rightNeeds);
                FoldDecision decision = HoverPose.Resolve(over);
                if (!decision.Clear)
                {
                    // No fold keeps the feet 5 cm clear (the animation has the hips too low): nothing is written this frame.
                    // The frame began at the animator's own legs and stays there; the pelvis is never moved to make room.
                    rig.Withhold("no fold keeps the feet clear of the surface (the hips are too low)", Time.time);
                    return;
                }

                if (rig.Withheld != null)
                {
                    // Not at once: a stance that was just withheld is not tried again for a moment, so it cannot flicker
                    // between the animated legs and itself (review of the Sprint 06 corrections).
                    if (Time.time < rig.WithheldUntil)
                    {
                        rig.StayWithheld();
                        return;
                    }

                    // The animated legs were shown while the stance was withheld: it blends in again from them.
                    rig.Withheld = null;
                    rig.BlendStart = Time.time;
                    weight = 0f;
                }

                // What is written is measured, both complete feet, from the bones as they then are: a blend between the
                // animated legs and the stance, toes the animation moved, or a bone the solve did not know, need not be what
                // was solved for. A written pose whose feet are not 5 cm clear is undone, and at most two more are tried:
                // the full stance instead of the blend (it was solved clear), then a fold deeper by what was measured short.
                // If none is clear, nothing is written this frame.
                float fold = decision.Fold, extra = 0f;
                bool written = false;
                for (int attempt = 0; attempt < 3 && !written; attempt++)
                {
                    if (attempt > 0)
                    {
                        rig.Revert();
                        if (weight < 1f)
                        {
                            rig.BlendStart = Time.time - HoverPose.BlendInSeconds;
                            weight = 1f;
                        }
                        else
                        {
                            extra = HoverPose.Deeper(rig.LastFootClearance, extra);
                            FoldDecision deeper = HoverPose.Resolve(over, extra);
                            if (!deeper.Clear) break;
                            fold = deeper.Fold;
                        }
                    }

                    // The live aims, both legs, before any write (Codex round 21: the build check samples the fold in tenths
                    // with the build's lengths; this frame's own corrections are checked here). Nearing a half-turn, the
                    // shortest arc is ambiguous: the rig is released and rebuilt at the ordinary retry, from the animator's
                    // pose then.
                    LegAim left = Aim(rig.Left, legs, leftNow.Hip, leftNow.ThighLength, leftNow.ShinLength, rig.Left.Side, fold, travel);
                    LegAim right = Aim(rig.Right, legs, rightNow.Hip, rightNow.ThighLength, rightNow.ShinLength, rig.Right.Side, fold, travel);
                    if (left.Angle > LiveAimLimitDegrees || right.Angle > LiveAimLimitDegrees)
                    {
                        // Nothing stays written this frame (the frame began at the animator's pose).
                        rig.Steady.Revert();
                        rigs[body.Id] = new Rig
                        {
                            View = view, Avatar = rig.Avatar, BlendStart = Time.time, BuiltFrame = Time.frameCount, Flight = flight,
                            Unsupported = "a leg bone's stance correction neared a half-turn",
                        };
                        return;
                    }

                    PoseLeg(rig.Left, legs, weight, left, droop);
                    PoseLeg(rig.Right, legs, weight, right, droop);
                    rig.LastFold = fold * weight;
                    rig.LastFootClearance = Math.Min(FootLowest(rig.Left), FootLowest(rig.Right)) - surface;
                    written = HoverPose.FootClear(rig.LastFootClearance + surface, surface);
                }

                if (!written)
                {
                    rig.Revert();
                    rig.Withhold("the stance as written would not keep the feet clear of the surface", Time.time);
                    return;
                }

                rig.LastLean = 0f;
                if (canLean && weight > 0f)
                {
                    rig.Upper.Apply(heading, cruise.Lean, cruise.Bank, travel, weight * posture);
                    rig.LastLean = cruise.Lean * weight * posture;
                }
                rig.EndFrame();
                rig.LastWeight = weight; // recorded once applied (with the frame's stamp below when positive; Codex round 22)
                if (weight > 0f) rig.AppliedFrame = Time.frameCount;
                rig.Frames++;
                FramesApplied++;
                rig.Failure = null;
            }
            catch (Exception exception)
            {
                rig.Failure = exception.GetType().Name + ": " + exception.Message;
                LastFailure = rig.Failure;
                rig.Revert(); // writes made before the failure were never recorded; the frame's base undoes them all
            }
        }

        private static IEnumerable<FlightRecord> SafeOwned(FlightController controller)
        {
            try { return new List<FlightRecord>(controller.Owned); }
            catch (Exception) { return new FlightRecord[0]; }
        }

        /// <summary>Diagnostics for one unit: frames posed and the fold, or why it is unsupported or failed.</summary>
        internal static string Status(UnitEntityData unit)
        {
            if (unit == null || !rigs.TryGetValue(unit.UniqueId, out Rig rig)) return "not posed";
            if (rig.Unsupported != null) return "unsupported: " + rig.Unsupported;
            return "posed frames=" + rig.Frames + "; enabled=" + Enabled + "; appliedFrame=" + rig.AppliedFrame + "; weight=" + rig.LastWeight.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "; fold=" + rig.LastFold.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + "; travel=" + rig.LastTravel.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + "; upper=" + (rig.Upper != null) + "; lean=" + rig.LastLean.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + "; clearance=" + rig.LastFootClearance.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + "; withheldFrame=" + rig.WithheldFrame + "; withheldFrames=" + rig.WithheldFrames + (rig.Withheld == null ? "" : "; withheld: " + rig.Withheld) + "; leg colliders=" + rig.LegColliders
                + (rig.Failure == null ? "" : "; failed: " + rig.Failure);
        }

        /// <summary>One leg as it is this frame, read from the transforms once: the hip, the segment lengths and the character's axes.</summary>
        private struct LegFrame
        {
            public readonly Vector3 Hip;
            public readonly float ThighLength, ShinLength;
            private readonly PoseVector hip, up, forward, right;
            private readonly float side;

            public LegFrame(Leg leg, Quaternion frame)
            {
                Hip = leg.Thigh.Transform.position;
                Vector3 knee = leg.Calf.Transform.position;
                ThighLength = Vector3.Distance(Hip, knee);
                ShinLength = Vector3.Distance(knee, leg.Foot.position);
                hip = P(Hip);
                up = P(frame * Vector3.up);
                forward = P(frame * Vector3.forward);
                right = P(frame * Vector3.right);
                side = leg.Side;
            }

            /// <summary>Where the stance at this fold and travel would put this leg's ankle, from where its hip is now.</summary>
            public float AnkleHeight(float fold, float travel) => HoverPose.Targets(hip, up, forward, right, ThighLength, ShinLength, side, fold, travel).Foot.Y;
        }

        /// <summary>
        /// The lowest point of this complete foot as its bones are now (the ankle and every bone below it, read live), by
        /// <see cref="HoverPose.FootLowest"/>.
        /// </summary>
        private static float FootLowest(Leg leg)
        {
            float ankle = leg.Foot.position.y, lowest = float.NaN;
            if (leg.FootChildren != null)
            {
                foreach (Transform child in leg.FootChildren)
                {
                    if (child == null) continue;
                    float y = child.position.y;
                    if (float.IsNaN(lowest) || y < lowest) lowest = y;
                }
            }

            return HoverPose.FootLowest(ankle, lowest);
        }

        /// <summary>
        /// How far below its ankle this foot's lowest bone hangs in the stance's foot orientation (the toes drooped), or -1
        /// when the foot has no bones below it to measure (<see cref="HoverPose.FootDrop"/> then assumes a default).
        /// </summary>
        private static float FootDrop(Leg leg, Quaternion frame, Quaternion droop)
        {
            if (leg.FootPoints == null || leg.FootPoints.Length == 0) return -1f;
            Quaternion posed = droop * (frame * leg.FootBone.Reference);
            float lowest = 0f;
            foreach (Vector3 point in leg.FootPoints) lowest = Math.Max(lowest, -(posed * point).y);
            return lowest;
        }

        /// <summary>Above this, a live correction is refused (the build admits at most 135 degrees at the tenths of the fold).</summary>
        private const float LiveAimLimitDegrees = 150f;

        /// <summary>A leg's two aim corrections at full weight, and the larger of their angles.</summary>
        private struct LegAim
        {
            public Quaternion Thigh;
            public Quaternion Calf;
            public float Angle;
        }

        /// <summary>
        /// Each aim correction, from the bone's reference direction (where the reference pose puts it, in the character's
        /// frame) to the stance's target, as the shortest arc: the thigh's to the knee target, then the lower leg's (after the
        /// full thigh correction) to the stance's lower-leg direction.
        /// </summary>
        private static LegAim Aim(Leg leg, Quaternion frame, Vector3 hip, float thighLength, float shinLength, float side, float fold, float travel)
        {
            LegTargets targets = HoverPose.Targets(P(hip), P(frame * Vector3.up), P(frame * Vector3.forward), P(frame * Vector3.right), thighLength, shinLength, side, fold, travel);
            Vector3 thighFrom = frame * leg.Thigh.Reference * leg.CalfInThigh, thighTo = V(targets.Knee) - hip;
            Quaternion thighAim = Quaternion.FromToRotation(thighFrom, thighTo);
            Vector3 shinFrom = thighAim * (frame * leg.Calf.Reference) * leg.FootInCalf, shinTo = V(targets.Foot) - V(targets.Knee);
            return new LegAim
            {
                Thigh = thighAim, Calf = Quaternion.FromToRotation(shinFrom, shinTo),
                Angle = Math.Max(Vector3.Angle(thighFrom, thighTo), Vector3.Angle(shinFrom, shinTo)),
            };
        }

        private static void PoseLeg(Leg leg, Quaternion frame, float weight, LegAim aim, Quaternion droop)
        {
            if (weight <= 0f) return;
            Transform thigh = leg.Thigh.Transform, calf = leg.Calf.Transform, foot = leg.Foot;
            // Each leg bone is first brought to its reference orientation in the character's own frame (the animator's pose
            // when the rig was built), so neither the leg's twist nor the ankle follows a walk or run cycle, nor the pelvis's
            // own sway (run 20261206T224607Z: a pelvis-relative reference left the feet turning 25 degrees in travel); the
            // thigh and lower leg are then aimed at the stance's targets, and the foot is set last.
            thigh.rotation = Quaternion.Slerp(thigh.rotation, frame * leg.Thigh.Reference, weight);
            calf.rotation = Quaternion.Slerp(calf.rotation, frame * leg.Calf.Reference, weight);
            // Each aim correction (Aim) is computed once, from the bone's reference direction (where the reference pose puts it, in
            // the character's frame) to the stance's target, as the shortest arc, and then blended in by the weight. At full
            // weight the bone is at its reference, so the correction aims it exactly (the construction of the earlier
            // verified runs); during the blend the correction does not depend on the animated direction, so it neither
            // snaps nor needs any history (Codex rounds 12 to 19: corrections computed from the animated direction needed
            // unwrapping, a fallback near the right axis and a band between the two, each with its own discontinuity).
            thigh.rotation = Quaternion.Slerp(Quaternion.identity, aim.Thigh, weight) * thigh.rotation;
            calf.rotation = Quaternion.Slerp(Quaternion.identity, aim.Calf, weight) * calf.rotation;
            // The foot hangs from the ankle: its reference orientation (level, as it stood) with the toes drooped.
            foot.rotation = Quaternion.Slerp(foot.rotation, droop * (frame * leg.FootBone.Reference), weight);
        }

        private static PoseVector P(Vector3 v) => new PoseVector(v.x, v.y, v.z);

        private static Vector3 V(PoseVector v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>Exact equality, component by component (Unity's == on quaternions is approximate).</summary>
        private static bool Same(Quaternion a, Quaternion b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;

        /// <summary>One written bone (rotation only): the animator's last rotation (base) and the overlay's last write.</summary>
        /// <summary>
        /// Sprint 16 (owner item 2): measured in game, the walking animation lifts and drops the pelvis about 12 cm each stride
        /// while the flyer glides (the root, placed by the one position writer, is steady to the millimetre). While travelling,
        /// the pelvis's height above the root follows a slow average of its animated height instead: the stride's sway and
        /// every other bone are left alone, nothing outside the rendered body moves, and the animated value is restored before
        /// the next simulation as the overlay's other writes are (a value the animator rewrote becomes the new base).
        /// </summary>
        internal sealed class PelvisSteady
        {
            /// <summary>The averaging time constant (seconds of game time): longer than a stride, short enough for a real slope.</summary>
            public const float Seconds = .45f;

            private Transform pelvis;
            private Vector3 baseLocal, writtenLocal;
            private bool written, started;
            private float average, share;

            /// <summary>The offset written this frame (metres, + up), for the lab.</summary>
            public float LastOffset { get; private set; }

            public void Begin(Transform bone)
            {
                if (pelvis != bone)
                {
                    pelvis = bone;
                    written = started = false;
                }
                if (pelvis == null) return;
                if (written && pelvis.localPosition == writtenLocal) pelvis.localPosition = baseLocal;
                else baseLocal = pelvis.localPosition;
                written = false;
                LastOffset = 0f;
            }

            public void Apply(Transform root, float travel, float seconds)
            {
                if (pelvis == null || root == null) return;
                float height = pelvis.position.y - root.position.y;
                if (!started)
                {
                    average = height;
                    started = true;
                }
                else if (seconds > 0f) average += (height - average) * (1f - Mathf.Exp(-seconds / Seconds));
                share = HoverPose.PelvisShare(share, travel, seconds);
                float offset = (average - height) * share;
                if (Mathf.Abs(offset) < .0001f) return;
                pelvis.position += Vector3.up * offset;
                writtenLocal = pelvis.localPosition;
                written = true;
                LastOffset = offset;
            }

            public void Revert()
            {
                if (pelvis != null && written) pelvis.localPosition = baseLocal;
                written = false;
                LastOffset = 0f;
            }

            public void Restore()
            {
                if (pelvis != null && written && pelvis.localPosition == writtenLocal) pelvis.localPosition = baseLocal;
                written = false;
                LastOffset = 0f;
            }

            public void Reset()
            {
                started = false;
                share = 0f;
            }
        }

        private sealed class Bone
        {
            public Bone(Transform transform, Transform character)
            {
                Transform = transform;
                BaseRotation = transform.localRotation;
                Reference = Quaternion.Inverse(character.rotation) * transform.rotation;
            }

            public Transform Transform { get; }




            /// <summary>
            /// The bone's orientation in the character's frame when the rig was built (the animator's pose then): the stance's
            /// fixed twist and ankle reference.
            /// </summary>
            public Quaternion Reference { get; }
            public Quaternion BaseRotation;
            public Quaternion WrittenRotation;
            public bool Written;

            /// <summary>
            /// A rotation still holding the overlay's last write (the animator did not rewrite it) goes back to the base; one
            /// the animator rewrote becomes the new base.
            /// </summary>
            public void Begin()
            {
                if (Written && Same(Transform.localRotation, WrittenRotation)) Transform.localRotation = BaseRotation;
                else BaseRotation = Transform.localRotation;
                Written = false;
            }

            /// <summary>Records the overlay's write this frame (a write that left the rotation unchanged is not one).</summary>
            public void End()
            {
                WrittenRotation = Transform.localRotation;
                Written = !Same(WrittenRotation, BaseRotation);
            }

            /// <summary>Within the frame that began: every write since <see cref="Begin"/> is the overlay's, so all are undone.</summary>
            public void Revert()
            {
                if (Transform == null) return;
                Transform.localRotation = BaseRotation;
                Written = false;
            }

            /// <summary>After the stance stops: only a rotation still holding the overlay's last write is put back.</summary>
            public void Restore()
            {
                if (Transform != null && Written && Same(Transform.localRotation, WrittenRotation)) Transform.localRotation = BaseRotation;
                Written = false;
            }
        }

        private sealed class Leg
        {
            public Bone Thigh;
            public Bone Calf;
            public Bone FootBone;
            public Transform Foot;
            public float Side;

            /// <summary>Thigh and lower-leg lengths when the rig was built.</summary>
            public float ThighLength;
            public float ShinLength;

            /// <summary>
            /// The knee in the thigh's own frame and the ankle in the lower leg's, when the rig was built: a rigid chain keeps
            /// both whatever the bones' rotations.
            /// </summary>
            public Vector3 CalfInThigh;
            public Vector3 FootInCalf;

            /// <summary>
            /// The foot's own bones (toes) relative to the ankle, in the foot bone's frame at world scale, when the rig was
            /// built: how far the foot reaches below the ankle in any orientation.
            /// </summary>
            public Vector3[] FootPoints;

            /// <summary>The same bones themselves, for measuring the foot as it is posed.</summary>
            public Transform[] FootChildren;
        }

        private sealed partial class Rig
        {
            public UnitEntityView View;
            public Transform Avatar;
            public Transform Pelvis;
            public float LastFold;

            /// <summary>
            /// Why the stance is withheld now (nothing written: the animator's legs show), or null; the last frame it was
            /// withheld on and how many frames in all; and the complete feet's clearance over the surface as last written.
            /// </summary>
            public string Withheld;
            public int WithheldFrame = -1;
            public long WithheldFrames;
            public float LastFootClearance;

            /// <summary>The game time before which a withheld stance is not tried again (HoverPose.WithholdSeconds).</summary>
            public float WithheldUntil;

            public void Withhold(string why, float now)
            {
                Steady.Revert();
                Withheld = why;
                WithheldUntil = now + HoverPose.WithholdSeconds;
                StayWithheld();
            }

            /// <summary>Another frame on which nothing is written (the reason and the time to try again stand).</summary>
            public void StayWithheld()
            {
                Steady.Revert();
                WithheldFrame = Time.frameCount;
                WithheldFrames++;
                LastFold = 0f;
                LastWeight = 0f;
            }

            /// <summary>The travel sweep's weight (0 to 1) and the position and game time it was last advanced from.</summary>
            public float LastTravel;
            public readonly CruisePose Cruise = new CruisePose();
            public float LastLean;

            public void ResetTravel()
            {
                LastTravel = LastLean = 0f;
                Cruise.Reset();
                Steady.Reset();
            }

            /// <summary>Sprint 16 (owner item 2): the pelvis's height held steady through the walking stride while gliding.</summary>
            public readonly PelvisSteady Steady = new PelvisSteady();

            public Leg Left;
            public Leg Right;
            /// <summary>When this rig's blend began: when it was built, so able to pose (every rebuild starts over).</summary>
            public float BlendStart;

            /// <summary>The blend weight of the last frame the stance completed (diagnostics).</summary>
            public float LastWeight;

            /// <summary>The stance was switched off since this rig last posed (its blend restarts when switched back on).</summary>
            public bool Paused;
            public int BuiltFrame;
            public long Frames;
            public string Unsupported;
            public string Failure;
            public string LegColliders;

            /// <summary>The flight (its serial) this rig was built for.</summary>
            public long Flight;

            /// <summary>The last frame on which the stance was applied with a positive weight (-1 before any).</summary>
            public int AppliedFrame = -1;

            private IEnumerable<Bone> Bones
            {
                get
                {
                    yield return Left.Thigh;
                    yield return Left.Calf;
                    yield return Left.FootBone;
                    yield return Right.Thigh;
                    yield return Right.Calf;
                    yield return Right.FootBone;
                }
            }

            public void BeginFrame()
            {
                Upper?.Restore();
                Steady.Begin(Pelvis);
                foreach (Bone bone in Bones) bone.Begin();
            }

            public void EndFrame()
            {
                foreach (Bone bone in Bones) bone.End();
            }

            public void Revert()
            {
                Upper?.Restore();
                if (Unsupported != null || Left == null) return;
                foreach (Bone bone in Bones)
                {
                    try { bone.Revert(); }
                    catch (Exception) { /* a destroyed bone has nothing left to restore */ }
                }
            }

            public void Restore()
            {
                Upper?.Restore();
                Steady.Restore();
                if (Unsupported != null || Left == null) return;
                foreach (Bone bone in Bones)
                {
                    try { bone.Restore(); }
                    catch (Exception) { /* a destroyed bone has nothing left to restore */ }
                }
            }

            /// <summary>
            /// Null while the rig may be written this frame: the same view and avatar; every bone alive, active and still in
            /// its chain (pelvis under the avatar, thigh under the pelvis, lower leg under the thigh, foot under the lower
            /// leg); and nothing in either leg that the stance's writes would move other than cosmetic colliders. Otherwise
            /// the reason (an unsupported body is valid as long as its view and avatar stay).
            /// </summary>
            public string Invalid(UnitEntityView view)
            {
                // A previously valid leg that loses its uniform scale is a moving segment too (Codex round 25): suppressed for
                // that leg for the flight, so an animated scale cannot drop and reacquire the stance at every retry. A brief
                // return to uniform scale, or a replacement of the other leg only, does not restart it. It is checked on each
                // leg whose own chain survives before any rebuild reason, a view or avatar swap included (Codex rounds 26 and
                // 28: a replacement on the same frame must not turn the scale loss into an ordinary retry).
                // Under the rig's avatar or the view's incoming one (Codex round 30: legs carried onto a new, nonuniformly
                // scaled avatar root are the same previously valid legs, not a fresh acquisition).
                Transform incoming = view != null && view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                bool leftScaleLost = Unsupported == null && (ScaleLost(Left, Avatar) || ScaleLost(Left, incoming));
                bool rightScaleLost = Unsupported == null && (ScaleLost(Right, Avatar) || ScaleLost(Right, incoming));
                if (leftScaleLost || rightScaleLost)
                {
                    // Both reasons on each surviving leg (Codex round 27: a spacer moving in the other leg on the same frame
                    // is suppressed with it, not taken as a new baseline once the scaled leg is replaced).
                    bool leftMovedToo = leftScaleLost || (Intact(Left) && !RigidLengths(Left)), rightMovedToo = rightScaleLost || (Intact(Right) && !RigidLengths(Right));
                    MovedBones = new List<KeyValuePair<string, Transform>>();
                    if (leftMovedToo) MovedBones.AddRange(LegBones(Left, "L_"));
                    if (rightMovedToo) MovedBones.AddRange(LegBones(Right, "R_"));
                    return OffsetsMoved;
                }

                if (View != view) return "the view changed";
                Transform avatar = view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                if (avatar != Avatar) return "the avatar changed";
                if (Unsupported != null) return null;

                if (Pelvis == null || !Pelvis.gameObject.activeInHierarchy || Pelvis == avatar || !Pelvis.IsChildOf(avatar)) return "the Pelvis left the avatar";
                if (!LegValid(Left, Pelvis) || !LegValid(Right, Pelvis)) return "a leg chain broke";
                // Bone identity first (Codex round 18: a rebuild that moves an outgoing knee must read as the bones changing,
                // not as a moving segment).
                if (!SameBones(avatar)) return "the avatar's leg bones changed";
                bool leftMoved = !RigidLengths(Left), rightMoved = !RigidLengths(Right);
                if (leftMoved || rightMoved)
                {
                    // The moved leg's bones, by name: the suppression covers that leg only (Codex round 19).
                    MovedBones = new List<KeyValuePair<string, Transform>>();
                    if (leftMoved) MovedBones.AddRange(LegBones(Left, "L_"));
                    if (rightMoved) MovedBones.AddRange(LegBones(Right, "R_"));
                    return OffsetsMoved;
                }
                if (!Disjoint(Left, Right)) return "the leg chains overlap";
                // (Every frame, in one traversal above, the cached bones must still be the unique bones of their seven names: a
                // body rebuild may add a competing chain, rename or replace bones, whatever the transform count; Codex rounds 14
                // and 15.)

                string physics = LegPhysics(Left, Right, out string colliders);
                LegColliders = colliders;
                return physics == null ? null : "physics in a leg (" + physics + ")";
            }

            private static readonly string[] BoneNames = { "Pelvis", "L_Up_leg", "L_leg", "L_foot", "R_Up_leg", "R_leg", "R_foot" };
            private readonly Transform[] found = new Transform[7];
            private readonly int[] counts = new int[7];
            private readonly Stack<Transform> walk = new Stack<Transform>();

            /// <summary>Each of the seven names occurs exactly once under the avatar, on the cached bone.</summary>
            private bool SameBones(Transform avatar)
            {
                Array.Clear(found, 0, 7);
                Array.Clear(counts, 0, 7);
                walk.Clear();
                walk.Push(avatar);
                while (walk.Count > 0)
                {
                    Transform current = walk.Pop();
                    int index = Array.IndexOf(BoneNames, current.name);
                    if (index >= 0)
                    {
                        found[index] = current;
                        counts[index]++;
                    }

                    for (int i = 0; i < current.childCount; i++) walk.Push(current.GetChild(i));
                }

                Transform[] expected = { Pelvis, Left.Thigh.Transform, Left.Calf.Transform, Left.Foot, Right.Thigh.Transform, Right.Calf.Transform, Right.Foot };
                for (int i = 0; i < 7; i++)
                {
                    if (counts[i] != 1 || found[i] != expected[i]) return false;
                }

                return true;
            }

            /// <summary>
            /// The rejection of a rig whose segment offsets moved (an animated spacer): kept for the rest of the flight, with no
            /// retry, unless the view or avatar is replaced (Codex rounds 15 and 16: a retry could pose a moving spacer near
            /// a peak of its motion, then be rejected again).
            /// </summary>
            public const string OffsetsMoved = "a leg segment moved against its bone, changed length or lost its uniform scale (an animated spacer or scale)";

            /// <summary>Set on a rejection that is not retried during this flight (for the same chain).</summary>
            public bool SuppressedForFlight;

            /// <summary>The bones (by name) of the leg or legs whose segment moved, recorded by Invalid.</summary>
            public List<KeyValuePair<string, Transform>> MovedBones;

            /// <summary>The bones of the suppressed leg or legs.</summary>
            public List<KeyValuePair<string, Transform>> SuppressedBones;

            private static IEnumerable<KeyValuePair<string, Transform>> LegBones(Leg leg, string prefix) => new[]
            {
                new KeyValuePair<string, Transform>(prefix + "Up_leg", leg.Thigh.Transform), new KeyValuePair<string, Transform>(prefix + "leg", leg.Calf.Transform),
                new KeyValuePair<string, Transform>(prefix + "foot", leg.Foot),
            };

            /// <summary>
            /// Every bone of the suppressed leg now resolves uniquely to a different bone of its name (that leg was replaced). A
            /// replacement elsewhere, or a change between the same named bones, keeps the suppression for the flight.
            /// </summary>
            public bool ChainReplaced()
            {
                if (SuppressedBones == null || Avatar == null) return true;
                // No suppressed bone may remain under the avatar at all, renamed or not (Codex round 29: a retained, renamed
                // thigh could still drive the replacement leg).
                if (AnySurvives(SuppressedBones, Avatar)) return false;
                foreach (KeyValuePair<string, Transform> bone in SuppressedBones)
                {
                    Transform now = Find(Avatar, bone.Key);
                    if (now == null || now == bone.Value) return false;
                }

                return true;
            }

            /// <summary>The leg's own chain (thigh, lower leg, foot) is still intact.</summary>
            private static bool Intact(Leg leg)
            {
                Transform thigh = leg.Thigh.Transform, calf = leg.Calf.Transform, foot = leg.Foot;
                return thigh != null && calf != null && foot != null && calf != thigh && calf.IsChildOf(thigh) && foot != calf && foot.IsChildOf(calf);
            }

            /// <summary>The leg's surviving bones are no longer uniformly scaled.</summary>
            /// <remarks>
            /// Checked from the deepest of the leg's own bones still under the avatar, so a replaced foot or lower leg does not
            /// hide a scale loss on the thigh or lower leg that remains (Codex round 29).
            /// </remarks>
            private static bool ScaleLost(Leg leg, Transform avatar)
            {
                if (avatar == null) return false;
                foreach (Transform bone in new[] { leg.Foot, leg.Calf.Transform, leg.Thigh.Transform })
                {
                    if (bone != null && bone != avatar && bone.IsChildOf(avatar)) return !UniformChain(bone);
                }

                return false;
            }

            /// <summary>Some of the bones is still the same transform (by identity, whatever its name's uniqueness) under the avatar.</summary>
            public static bool AnySurvives(List<KeyValuePair<string, Transform>> bones, Transform avatar)
            {
                if (bones == null || avatar == null) return false;
                foreach (KeyValuePair<string, Transform> bone in bones)
                {
                    if (bone.Value != null && bone.Value != avatar && bone.Value.IsChildOf(avatar)) return true;
                }

                return false;
            }

            private static bool LegValid(Leg leg, Transform pelvis)
            {
                Transform thigh = leg.Thigh.Transform, calf = leg.Calf.Transform, foot = leg.Foot;
                return thigh != null && calf != null && foot != null
                    && thigh.gameObject.activeInHierarchy && calf.gameObject.activeInHierarchy && foot.gameObject.activeInHierarchy
                    && thigh != pelvis && thigh.IsChildOf(pelvis) && calf != thigh && calf.IsChildOf(thigh) && foot != calf && foot.IsChildOf(calf);
            }

            public static Rig Build(UnitEntityView view, float blendStart)
            {
                var rig = new Rig { View = view, BlendStart = blendStart, BuiltFrame = Time.frameCount };
                rig.Avatar = view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                // The avatar may live on the view's own object (run 20261206T195639Z); only leg bones strictly below the
                // pelvis are ever written.
                if (rig.Avatar == null)
                {
                    rig.Unsupported = "no character avatar";
                    return rig;
                }

                Transform pelvis = Find(rig.Avatar, "Pelvis");
                if (pelvis == null || pelvis == view.transform || pelvis == rig.Avatar || !pelvis.gameObject.activeInHierarchy)
                {
                    rig.Unsupported = "the avatar has no unique, active Pelvis bone";
                    return rig;
                }

                Leg left = BuildLeg(rig.Avatar, pelvis, "L_", view.transform), right = BuildLeg(rig.Avatar, pelvis, "R_", view.transform);
                if (left == null || right == null || !Disjoint(left, right))
                {
                    rig.Unsupported = "the avatar has no unique, active, uniformly scaled L_/R_Up_leg, L_/R_leg and L_/R_foot chains under its Pelvis";
                    return rig;
                }

                string physics = LegPhysics(left, right, out string colliders);
                if (physics != null)
                {
                    rig.Unsupported = "physics in a leg (" + physics + ")";
                    return rig;
                }

                // The aim's shortest arcs are unambiguous only away from a half-turn: every reference direction must stay
                // within 135 degrees of its stance target over the whole fold range, hanging and at full travel (Codex round 20).
                if (!AimsClear(left, pelvis, view.transform) || !AimsClear(right, pelvis, view.transform))
                {
                    rig.Unsupported = "a reference leg bone points nearly opposite its stance target";
                    return rig;
                }

                // The side of each leg is where its thigh actually is (a mirrored avatar swaps the named sides).
                left.Side = Math.Sign(Vector3.Dot(left.Thigh.Transform.position - pelvis.position, view.transform.right));
                right.Side = Math.Sign(Vector3.Dot(right.Thigh.Transform.position - pelvis.position, view.transform.right));
                if (left.Side == 0f || right.Side == 0f || left.Side == right.Side)
                {
                    rig.Unsupported = "the legs' sides could not be told apart";
                    return rig;
                }

                rig.Pelvis = pelvis;
                rig.Left = left;
                rig.Right = right;
                rig.LegColliders = colliders;
                rig.Upper = TryUpper(pelvis, view.transform, view.CenterTorso);
                return rig;
            }

            /// <summary>
            /// The thigh's and lower leg's reference directions (as the aim uses them) are within 135 degrees of the stance's
            /// knee and lower-leg targets at every fold from 0 to 1 (sampled in tenths), on either side.
            /// </summary>
            private static bool AimsClear(Leg leg, Transform pelvis, Transform character)
            {
                Vector3 hip = leg.Thigh.Transform.position;
                foreach (float side in new[] { -1f, 1f })
                {
                    for (int i = 0; i <= 10; i++)
                    {
                        if (Aim(leg, character.rotation, hip, leg.ThighLength, leg.ShinLength, side, i / 10f, 0f).Angle > 135f) return false;
                        if (Aim(leg, character.rotation, hip, leg.ThighLength, leg.ShinLength, side, i / 10f, 1f).Angle > 135f) return false;
                    }
                }

                return true;
            }

            private static Leg BuildLeg(Transform root, Transform pelvis, string prefix, Transform character)
            {
                Transform thigh = Find(root, prefix + "Up_leg"), calf = Find(root, prefix + "leg"), foot = Find(root, prefix + "foot");
                if (thigh == null || calf == null || foot == null) return null;
                if (thigh == pelvis || !thigh.IsChildOf(pelvis) || calf == thigh || !calf.IsChildOf(thigh) || foot == calf || !foot.IsChildOf(calf)) return null;
                if (!thigh.gameObject.activeInHierarchy || !calf.gameObject.activeInHierarchy || !foot.gameObject.activeInHierarchy) return null;
                // The aim treats rotations as rigid: every transform from the foot up to the avatar must be uniformly scaled
                // (a scaled pelvis and a counter-scaled thigh would shear the chain once the thigh turns).
                if (!UniformChain(foot)) return null;
                // Segments of real length (Codex round 17). A failure here is an ordinary, retryable acquisition failure, never
                // the flight-long suppression of a moving segment.
                Vector3 thighDirection = calf.position - thigh.position, shinDirection = foot.position - calf.position;
                if (thighDirection.magnitude < 0.01f || shinDirection.magnitude < 0.01f) return null;
                return new Leg
                {
                    Thigh = new Bone(thigh, character), Calf = new Bone(calf, character), FootBone = new Bone(foot, character), Foot = foot,
                    ThighLength = Vector3.Distance(thigh.position, calf.position), ShinLength = Vector3.Distance(calf.position, foot.position),
                    CalfInThigh = thigh.InverseTransformPoint(calf.position), FootInCalf = calf.InverseTransformPoint(foot.position),
                    FootPoints = FootPointsOf(foot), FootChildren = FootChildrenOf(foot),
                };
            }

            /// <summary>
            /// The foot's own bones below the ankle (every transform under the foot bone), each as its offset from the ankle
            /// in the foot bone's frame at world scale. The rigid chain keeps them whatever the foot's rotation.
            /// </summary>
            private static Transform[] FootChildrenOf(Transform foot)
            {
                var children = new List<Transform>();
                foreach (Transform child in foot.GetComponentsInChildren<Transform>(true))
                {
                    if (child != foot) children.Add(child);
                }

                return children.ToArray();
            }

            private static Vector3[] FootPointsOf(Transform foot)
            {
                var points = new List<Vector3>();
                Quaternion inverse = Quaternion.Inverse(foot.rotation);
                foreach (Transform child in foot.GetComponentsInChildren<Transform>(true))
                {
                    if (child != foot) points.Add(inverse * (child.position - foot.position));
                }

                return points.ToArray();
            }

            /// <summary>
            /// Anything in either leg (each thigh and everything below it) that the stance's writes would move, other than a
            /// cosmetic collider, as "transform:Type" entries (up to eight); null when there is none. Every joint and
            /// rigidbody counts, and every collider not on the cosmetic layer or attached to a rigidbody. Types are matched
            /// by name so the product needs no physics-module reference. <paramref name="colliders"/> reports the cosmetic
            /// colliders that do move with the legs.
            /// </summary>
            private static string LegPhysics(Leg left, Leg right, out string colliders)
            {
                var found = new List<string>();
                int total = 0, cosmetic = 0;
                foreach (Leg leg in new[] { left, right })
                {
                    foreach (Component component in leg.Thigh.Transform.GetComponentsInChildren<Component>(true))
                    {
                        if (component == null) continue;
                        string kind = PhysicsKind(component.GetType());
                        if (kind == null) continue;
                        if (kind == "Collider" && LayerMask.LayerToName(component.gameObject.layer) == CosmeticColliderLayer && !AttachedToBody(component))
                        {
                            cosmetic++;
                            continue;
                        }

                        total++;
                        if (found.Count < 8) found.Add(component.transform.name + ":" + component.GetType().Name);
                    }
                }

                colliders = cosmetic + " on " + CosmeticColliderLayer;
                return total == 0 ? null : string.Join(", ", found.ToArray()) + (total > found.Count ? " and " + (total - found.Count) + " more" : "");
            }

            /// <summary>
            /// Every transform from <paramref name="from"/> up to the scene root has a uniform, positive local scale: no
            /// stretch, shear or mirror anywhere above a written bone (checked when the rig is built and before every write).
            /// </summary>
            private static bool UniformChain(Transform from)
            {
                for (Transform t = from; t != null; t = t.parent) if (!UniformLocal(t)) return false;
                // And the accumulated (world) scale of the written bones themselves, so tiny local differences cannot add up.
                for (Transform t = from; t != null && t.name != "Pelvis"; t = t.parent)
                {
                    // The full local-to-world basis: equal axis lengths and orthogonal axes (no rotated stretch or shear).
                    Vector3 x = t.TransformVector(Vector3.right), y = t.TransformVector(Vector3.up), z = t.TransformVector(Vector3.forward);
                    if (!HoverPose.IsUniformScale(x.magnitude, y.magnitude, z.magnitude)) return false;
                    float scale = x.magnitude;
                    if (Math.Abs(Vector3.Dot(x, y)) > 1e-4f * scale * scale || Math.Abs(Vector3.Dot(y, z)) > 1e-4f * scale * scale || Math.Abs(Vector3.Dot(x, z)) > 1e-4f * scale * scale) return false;
                }

                return true;
            }

            private static bool UniformLocal(Transform t)
            {
                Vector3 s = t.localScale;
                return HoverPose.IsUniformScale(s.x, s.y, s.z);
            }

            /// <summary>The transform's world scale is uniform to 1% (no stretch or shear the rigid aim would distort).</summary>
            private static bool UniformScale(Transform t)
            {
                Vector3 s = t.lossyScale;
                float max = Math.Max(Math.Abs(s.x), Math.Max(Math.Abs(s.y), Math.Abs(s.z))), min = Math.Min(Math.Abs(s.x), Math.Min(Math.Abs(s.y), Math.Abs(s.z)));
                return min > 1e-4f && (max - min) <= 0.01f * max;
            }

            /// <summary>
            /// The knee is still where it was in the thigh's own frame, and the ankle in the lower leg's, when the rig was built
            /// (to 1% of each segment's length): an animated spacer between the bones, which could move or swing a segment
            /// at constant length, and which the rotation-only aim cannot hold, releases the rig (Codex rounds 13 and 14). The
            /// segments' world lengths are held too, to 1% (Codex round 21: a uniformly scaled bone keeps its local offsets
            /// while its segment grows, which moves the targets the build checked).
            /// </summary>
            private static bool RigidLengths(Leg leg)
            {
                Transform thigh = leg.Thigh.Transform, calf = leg.Calf.Transform;
                Vector3 knee = thigh.InverseTransformPoint(calf.position), ankle = calf.InverseTransformPoint(leg.Foot.position);
                return leg.CalfInThigh.sqrMagnitude > 1e-8f && leg.FootInCalf.sqrMagnitude > 1e-8f
                    && (knee - leg.CalfInThigh).magnitude <= 0.01f * leg.CalfInThigh.magnitude
                    && (ankle - leg.FootInCalf).magnitude <= 0.01f * leg.FootInCalf.magnitude
                    && Math.Abs(Vector3.Distance(thigh.position, calf.position) - leg.ThighLength) <= 0.01f * leg.ThighLength
                    && Math.Abs(Vector3.Distance(calf.position, leg.Foot.position) - leg.ShinLength) <= 0.01f * leg.ShinLength;
            }

            /// <summary>Neither leg lies inside the other (posing one must not move the other's hip).</summary>
            private static bool Disjoint(Leg left, Leg right) =>
                !left.Thigh.Transform.IsChildOf(right.Thigh.Transform) && !right.Thigh.Transform.IsChildOf(left.Thigh.Transform);

            private static bool AttachedToBody(Component collider)
            {
                object body = collider.GetType().GetProperty("attachedRigidbody")?.GetValue(collider, null);
                return body is Component rigidbody && rigidbody != null;
            }

            private static string PhysicsKind(Type type)
            {
                for (; type != null && type != typeof(Component); type = type.BaseType)
                {
                    if (type.Name == "Collider" || type.Name == "Collider2D") return "Collider";
                    if (type.Name == "Rigidbody" || type.Name == "Rigidbody2D" || type.Name == "Joint" || type.Name == "Joint2D") return "Body";
                }

                return null;
            }

            /// <summary>The one transform with this exact name under the root, or null when there is none or more than one.</summary>
            private static Transform Find(Transform root, string name)
            {
                Transform found = null;
                int count = 0;
                var stack = new Stack<Transform>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    Transform current = stack.Pop();
                    if (current.name == name)
                    {
                        found = current;
                        count++;
                    }

                    for (int i = 0; i < current.childCount; i++) stack.Push(current.GetChild(i));
                }

                return count == 1 ? found : null;
            }
        }
    }
}
