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
        private void LateUpdate()
        {
            try { HoverPoseOverlay.Apply(); }
            catch (Exception exception) { HoverPoseOverlay.Fault(exception); }
        }
    }

    /// <summary>
    /// The hover stance (<see cref="HoverPose"/>) on the native humanoid rig: presentation only. For each unit Flight holds
    /// airborne whose avatar has the named leg bones (Pelvis, L_/R_Up_leg, L_/R_leg, L_/R_foot), the thigh and lower leg
    /// are turned so the knee and foot sit at the stance's targets, blending in over the first 0.3 s of flight; when the
    /// animation crouches the hips so low that the hanging feet would sink below the unit's own height, the pelvis bone is
    /// raised by the shortfall (at most 0.8 m). Nothing else is written: not the entity, its position, the view's
    /// transform or the carrier, so mechanical height, reach and
    /// movement cost are unchanged. Once the unit lands, nothing is written and the animator's next frame restores the
    /// legs. A rig without the bones (a non-humanoid body) is left as it is and recorded as unsupported.
    /// </summary>
    internal static class HoverPoseOverlay
    {
        private static readonly Dictionary<string, Rig> rigs = new Dictionary<string, Rig>(StringComparer.Ordinal);

        /// <summary>The stance is shown (default). Off, airborne units keep the animator's legs (for comparison).</summary>
        public static bool Enabled { get; set; } = true;

        public static long FramesApplied { get; private set; }

        public static string LastFailure { get; private set; }

        internal static void Apply()
        {
            FlightController controller = FlightApi.ControllerForPose;
            if (controller == null)
            {
                rigs.Clear();
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (FlightRecord record in controller.Owned)
            {
                if (!(record.Body is UnitFlightBody body) || !controller.IsAirborne(body.Id)) continue;
                UnitEntityView view = body.Unit?.View;
                if (view == null) continue;
                seen.Add(body.Id);
                if (!rigs.TryGetValue(body.Id, out Rig rig) || rig.View != view)
                {
                    rig = Rig.Build(view);
                    rigs[body.Id] = rig;
                }

                if (rig.Unsupported != null || !Enabled) continue;
                float weight = HoverPose.Weight(Time.time - rig.AirborneSince);
                Transform t = view.transform;
                // Keep the hanging feet clear of the unit's own height whatever the animation does with the hips (a combat
                // crouch): raise the pelvis bone, a visual-only write under the avatar, by the shortfall.
                float lift = HoverPose.PelvisLift(body.Unit.Position.y, Math.Min(FootTargetY(rig.Left, t), FootTargetY(rig.Right, t))) * weight;
                if (lift > 0f) rig.Pelvis.position += t.up * lift;
                rig.LastLift = lift;
                PoseLeg(rig.Left, t, weight);
                PoseLeg(rig.Right, t, weight);
                rig.Frames++;
                FramesApplied++;
            }

            // Landed or released units: forget them (their legs return to the animator's on its next frame).
            var stale = new List<string>();
            foreach (string id in rigs.Keys) if (!seen.Contains(id)) stale.Add(id);
            foreach (string id in stale) rigs.Remove(id);
        }

        internal static void Fault(Exception exception) => LastFailure = exception.GetType().Name + ": " + exception.Message;

        /// <summary>Diagnostics for one unit: frames posed, the bones found, or why it is unsupported.</summary>
        internal static string Status(UnitEntityData unit)
        {
            if (unit == null || !rigs.TryGetValue(unit.UniqueId, out Rig rig)) return "not posed";
            return rig.Unsupported != null ? "unsupported: " + rig.Unsupported : "posed frames=" + rig.Frames + "; enabled=" + Enabled + "; pelvisLift=" + rig.LastLift.ToString("0.000");
        }

        /// <summary>Where the stance would put this leg's foot, from where its hip is now.</summary>
        private static float FootTargetY(Leg leg, Transform character)
        {
            Vector3 hip = leg.Thigh.position;
            LegTargets targets = HoverPose.Targets(P(hip), P(character.up), P(character.forward), P(character.right),
                Vector3.Distance(hip, leg.Calf.position), Vector3.Distance(leg.Calf.position, leg.Foot.position), leg.Side);
            return targets.Foot.Y;
        }

        private static void PoseLeg(Leg leg, Transform character, float weight)
        {
            if (weight <= 0f) return;
            Vector3 hip = leg.Thigh.position;
            float thighLength = Vector3.Distance(hip, leg.Calf.position);
            float shinLength = Vector3.Distance(leg.Calf.position, leg.Foot.position);
            LegTargets targets = HoverPose.Targets(P(hip), P(character.up), P(character.forward), P(character.right), thighLength, shinLength, leg.Side);
            Vector3 knee = Vector3.Lerp(leg.Calf.position, V(targets.Knee), weight);
            leg.Thigh.rotation = Quaternion.FromToRotation(leg.Calf.position - hip, knee - hip) * leg.Thigh.rotation;
            // The foot target follows from where the knee now is, at the stance's lower-leg direction.
            Vector3 shinDirection = (V(targets.Foot) - V(targets.Knee)).normalized;
            Vector3 foot = Vector3.Lerp(leg.Foot.position, leg.Calf.position + shinDirection * shinLength, weight);
            leg.Calf.rotation = Quaternion.FromToRotation(leg.Foot.position - leg.Calf.position, foot - leg.Calf.position) * leg.Calf.rotation;
        }

        private static PoseVector P(Vector3 v) => new PoseVector(v.x, v.y, v.z);

        private static Vector3 V(PoseVector v) => new Vector3(v.X, v.Y, v.Z);

        private sealed class Leg
        {
            public Transform Thigh;
            public Transform Calf;
            public Transform Foot;
            public float Side;
        }

        private sealed class Rig
        {
            public UnitEntityView View;
            public Transform Pelvis;
            public float LastLift;
            public Leg Left;
            public Leg Right;
            public float AirborneSince;
            public long Frames;
            public string Unsupported;

            public static Rig Build(UnitEntityView view)
            {
                var rig = new Rig { View = view, AirborneSince = Time.time };
                Transform root = view.CharacterAvatar != null ? view.CharacterAvatar.transform : view.transform;
                Transform pelvis = Find(root, "Pelvis");
                Leg left = BuildLeg(root, "L_");
                Leg right = BuildLeg(root, "R_");
                if (pelvis == null || left == null || right == null)
                {
                    rig.Unsupported = "the avatar has no unique Pelvis, L_/R_Up_leg, L_/R_leg and L_/R_foot bones";
                    return rig;
                }

                // The side of each leg is where its thigh actually is (a mirrored avatar swaps the named sides).
                left.Side = Math.Sign(Vector3.Dot(left.Thigh.position - pelvis.position, view.transform.right));
                right.Side = Math.Sign(Vector3.Dot(right.Thigh.position - pelvis.position, view.transform.right));
                if (left.Side == 0f || right.Side == 0f || left.Side == right.Side)
                {
                    rig.Unsupported = "the legs' sides could not be told apart";
                    return rig;
                }

                rig.Pelvis = pelvis;
                rig.Left = left;
                rig.Right = right;
                return rig;
            }

            private static Leg BuildLeg(Transform root, string prefix)
            {
                Transform thigh = Find(root, prefix + "Up_leg"), calf = Find(root, prefix + "leg"), foot = Find(root, prefix + "foot");
                if (thigh == null || calf == null || foot == null || calf == thigh || !calf.IsChildOf(thigh) || foot == calf || !foot.IsChildOf(calf)) return null;
                return new Leg { Thigh = thigh, Calf = calf, Foot = foot };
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
