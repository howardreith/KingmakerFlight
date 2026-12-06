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
    /// airborne whose character avatar (possibly on the view's own object) has the named leg bones (Pelvis, L_/R_Up_leg, L_/R_leg, L_/R_foot, both leg chains
    /// under the pelvis), the thigh and lower leg are turned so the knee and foot sit at the stance's targets, blending in
    /// over the first 0.3 s of flight; when the animation crouches the hips so low that the hanging feet would sink below
    /// the unit's own height, the pelvis bone is raised by the shortfall (at most 0.8 m).
    /// <para>
    /// Only those bones under the avatar are written: never the entity, its position, the view's transform, the avatar's
    /// root or the carrier, and never a bone that carries a collider or rigidbody, so mechanical height, reach and movement
    /// cost cannot change. Each bone keeps the animator's last pose: if a bone still holds the overlay's own write when the
    /// next frame starts (the animator did not run, for example while culled or paused), it is put back to that pose before
    /// the stance is applied again, so nothing compounds; when the stance stops (landing, switched off, rig replaced),
    /// bones still holding the overlay's writes are restored the same way. A rig whose avatar changes or whose bones die is
    /// rebuilt; an unsupported body is left alone and looked at again later; a failure is isolated to its unit and
    /// reported.
    /// </para>
    /// </summary>
    internal static class HoverPoseOverlay
    {
        private const int RetryFrames = 60;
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
                        ApplyTo(body, view);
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

        private static void ApplyTo(UnitFlightBody body, UnitEntityView view)
        {
            rigs.TryGetValue(body.Id, out Rig rig);
            if (rig != null && !rig.StillValid(view))
            {
                rig.Restore();
                rig = null;
            }

            if (rig == null || (rig.Unsupported != null && Time.frameCount - rig.BuiltFrame >= RetryFrames))
            {
                float since = rig?.AirborneSince ?? Time.time;
                rig = Rig.Build(view, since);
                rigs[body.Id] = rig;
            }

            if (rig.Unsupported != null) return;
            rig.BeginFrame(); // the animator's pose for this frame (or the last one, if it did not run)
            if (!Enabled) return;
            try
            {
                float weight = HoverPose.Weight(Time.time - rig.AirborneSince);
                Transform t = view.transform;
                // Keep the hanging feet clear of the unit's own height whatever the animation does with the hips (a combat
                // crouch): raise the pelvis bone, a visual-only write under the avatar, by the shortfall.
                float lift = HoverPose.PelvisLift(body.Unit.Position.y, Math.Min(FootTargetY(rig.Left, t), FootTargetY(rig.Right, t))) * weight;
                if (lift > 0f) rig.Pelvis.Transform.position += t.up * lift;
                rig.LastLift = lift;
                PoseLeg(rig.Left, t, weight);
                PoseLeg(rig.Right, t, weight);
                rig.EndFrame();
                rig.Frames++;
                FramesApplied++;
                rig.Failure = null;
            }
            catch (Exception exception)
            {
                rig.Failure = exception.GetType().Name + ": " + exception.Message;
                LastFailure = rig.Failure;
                rig.Restore();
            }
        }

        private static IEnumerable<FlightRecord> SafeOwned(FlightController controller)
        {
            try { return new List<FlightRecord>(controller.Owned); }
            catch (Exception) { return new FlightRecord[0]; }
        }

        /// <summary>Diagnostics for one unit: frames posed and the pelvis lift, or why it is unsupported or failed.</summary>
        internal static string Status(UnitEntityData unit)
        {
            if (unit == null || !rigs.TryGetValue(unit.UniqueId, out Rig rig)) return "not posed";
            if (rig.Unsupported != null) return "unsupported: " + rig.Unsupported;
            return "posed frames=" + rig.Frames + "; enabled=" + Enabled + "; pelvisLift=" + rig.LastLift.ToString("0.000") + (rig.Failure == null ? "" : "; failed: " + rig.Failure);
        }

        /// <summary>Where the stance would put this leg's foot, from where its hip is now.</summary>
        private static float FootTargetY(Leg leg, Transform character)
        {
            Vector3 hip = leg.Thigh.Transform.position;
            LegTargets targets = HoverPose.Targets(P(hip), P(character.up), P(character.forward), P(character.right),
                Vector3.Distance(hip, leg.Calf.Transform.position), Vector3.Distance(leg.Calf.Transform.position, leg.Foot.position), leg.Side);
            return targets.Foot.Y;
        }

        private static void PoseLeg(Leg leg, Transform character, float weight)
        {
            if (weight <= 0f) return;
            Transform thigh = leg.Thigh.Transform, calf = leg.Calf.Transform, foot = leg.Foot;
            Vector3 hip = thigh.position;
            float thighLength = Vector3.Distance(hip, calf.position);
            float shinLength = Vector3.Distance(calf.position, foot.position);
            LegTargets targets = HoverPose.Targets(P(hip), P(character.up), P(character.forward), P(character.right), thighLength, shinLength, leg.Side);
            Vector3 knee = Vector3.Lerp(calf.position, V(targets.Knee), weight);
            thigh.rotation = Quaternion.FromToRotation(calf.position - hip, knee - hip) * thigh.rotation;
            // The foot target follows from where the knee now is, at the stance's lower-leg direction.
            Vector3 shinDirection = (V(targets.Foot) - V(targets.Knee)).normalized;
            Vector3 footTarget = Vector3.Lerp(foot.position, calf.position + shinDirection * shinLength, weight);
            calf.rotation = Quaternion.FromToRotation(foot.position - calf.position, footTarget - calf.position) * calf.rotation;
        }

        private static PoseVector P(Vector3 v) => new PoseVector(v.x, v.y, v.z);

        private static Vector3 V(PoseVector v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>One written bone: the animator's last pose (base) and the overlay's last write.</summary>
        private sealed class Bone
        {
            public Bone(Transform transform)
            {
                Transform = transform;
                BaseRotation = transform.localRotation;
                BasePosition = transform.localPosition;
            }

            public Transform Transform { get; }
            public Quaternion BaseRotation;
            public Vector3 BasePosition;
            public Quaternion WrittenRotation;
            public Vector3 WrittenPosition;
            public bool Written;

            /// <summary>The bone still holds the overlay's last write: the animator did not rewrite it this frame.</summary>
            public bool HoldsOwnWrite => Written && Transform.localRotation == WrittenRotation && Transform.localPosition == WrittenPosition;

            public void Begin()
            {
                if (HoldsOwnWrite)
                {
                    Transform.localRotation = BaseRotation;
                    Transform.localPosition = BasePosition;
                }
                else
                {
                    BaseRotation = Transform.localRotation;
                    BasePosition = Transform.localPosition;
                }
            }

            public void End()
            {
                WrittenRotation = Transform.localRotation;
                WrittenPosition = Transform.localPosition;
                Written = true;
            }

            public void Restore()
            {
                if (Transform != null && HoldsOwnWrite)
                {
                    Transform.localRotation = BaseRotation;
                    Transform.localPosition = BasePosition;
                }

                Written = false;
            }
        }

        private sealed class Leg
        {
            public Bone Thigh;
            public Bone Calf;
            public Transform Foot;
            public float Side;
        }

        private sealed class Rig
        {
            public UnitEntityView View;
            public Transform Avatar;
            public Bone Pelvis;
            public float LastLift;
            public Leg Left;
            public Leg Right;
            public float AirborneSince;
            public int BuiltFrame;
            public long Frames;
            public string Unsupported;
            public string Failure;

            private IEnumerable<Bone> Bones
            {
                get
                {
                    yield return Pelvis;
                    yield return Left.Thigh;
                    yield return Left.Calf;
                    yield return Right.Thigh;
                    yield return Right.Calf;
                }
            }

            public void BeginFrame()
            {
                foreach (Bone bone in Bones) bone.Begin();
            }

            public void EndFrame()
            {
                foreach (Bone bone in Bones) bone.End();
            }

            public void Restore()
            {
                if (Unsupported != null || Pelvis == null) return;
                foreach (Bone bone in Bones)
                {
                    try { bone.Restore(); }
                    catch (Exception) { /* a destroyed bone has nothing left to restore */ }
                }
            }

            /// <summary>The same view and avatar, every bone alive and still in its chain.</summary>
            public bool StillValid(UnitEntityView view)
            {
                if (View != view) return false;
                Transform avatar = view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                if (avatar != Avatar) return false;
                if (Unsupported != null) return true;
                return Pelvis.Transform != null && Left.Thigh.Transform != null && Left.Calf.Transform != null && Left.Foot != null
                    && Right.Thigh.Transform != null && Right.Calf.Transform != null && Right.Foot != null
                    && Left.Thigh.Transform.IsChildOf(Pelvis.Transform) && Right.Thigh.Transform.IsChildOf(Pelvis.Transform);
            }

            public static Rig Build(UnitEntityView view, float airborneSince)
            {
                var rig = new Rig { View = view, AirborneSince = airborneSince, BuiltFrame = Time.frameCount };
                rig.Avatar = view.CharacterAvatar != null ? view.CharacterAvatar.transform : null;
                // The avatar may live on the view's own object (run 20261206T195639Z); only bones strictly below it are ever
                // written, never the view or avatar root.
                if (rig.Avatar == null)
                {
                    rig.Unsupported = "no character avatar";
                    return rig;
                }

                Transform pelvis = Find(rig.Avatar, "Pelvis");
                if (pelvis == null || pelvis == view.transform || pelvis == rig.Avatar || Physical(pelvis))
                {
                    rig.Unsupported = "the avatar has no unique, purely visual Pelvis bone";
                    return rig;
                }

                Leg left = BuildLeg(rig.Avatar, pelvis, "L_"), right = BuildLeg(rig.Avatar, pelvis, "R_");
                if (left == null || right == null)
                {
                    rig.Unsupported = "the avatar has no unique L_/R_Up_leg, L_/R_leg and L_/R_foot chains under its Pelvis";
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

                rig.Pelvis = new Bone(pelvis);
                rig.Left = left;
                rig.Right = right;
                return rig;
            }

            private static Leg BuildLeg(Transform root, Transform pelvis, string prefix)
            {
                Transform thigh = Find(root, prefix + "Up_leg"), calf = Find(root, prefix + "leg"), foot = Find(root, prefix + "foot");
                if (thigh == null || calf == null || foot == null) return null;
                if (thigh == pelvis || !thigh.IsChildOf(pelvis) || calf == thigh || !calf.IsChildOf(thigh) || foot == calf || !foot.IsChildOf(calf)) return null;
                if (Physical(thigh) || Physical(calf)) return null;
                return new Leg { Thigh = new Bone(thigh), Calf = new Bone(calf), Foot = foot };
            }

            /// <summary>
            /// A transform that carries physics (any collider or rigidbody, matched by type name so the product needs no
            /// physics-module reference) is never written.
            /// </summary>
            private static bool Physical(Transform t)
            {
                foreach (Component component in t.GetComponents<Component>())
                {
                    if (component == null) continue;
                    for (Type type = component.GetType(); type != null && type != typeof(Component); type = type.BaseType)
                        if (type.Name == "Collider" || type.Name == "Collider2D" || type.Name == "Rigidbody" || type.Name == "Rigidbody2D") return true;
                }

                return false;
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
