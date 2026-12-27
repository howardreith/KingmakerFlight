using System;
using System.Collections.Generic;
using Kingmaker.View;
using Kingmaker.Visual.Animation.Kingmaker;
using UnityEngine;

namespace KingmakerFlight.Native
{
    // Undo the previous rendered upper body before game code and the next animation sample.
    // LateUpdate still checks ownership again in case no Update or FixedUpdate ran.
    [DefaultExecutionOrder(-32000)]
    internal sealed class FlightPoseReset : MonoBehaviour
    {
        private void Update() => HoverPoseOverlay.BeforeSimulation();
        private void FixedUpdate() => HoverPoseOverlay.BeforeSimulation();
    }

    internal static partial class HoverPoseOverlay
    {
        internal static void BeforeSimulation()
        {
            foreach (Rig rig in rigs.Values)
            {
                rig.Upper?.Restore();
                rig.Steady.Restore();
            }
        }

        private static bool Acting(UnitEntityView view)
        {
            var animation = view.AnimationManager;
            if (animation == null || animation.IsDead || animation.IsProne) return true;
            foreach (var current in animation.ActiveActions)
            {
                if (!(current is UnitAnimationActionHandle handle) || handle.Action == null) return true;
                switch (handle.Action.Type)
                {
                    case UnitAnimationType.None:
                    case UnitAnimationType.LocoMotion:
                    case UnitAnimationType.MicroIdle:
                    case UnitAnimationType.VariantIdle:
                        break;
                    default: return true;
                }
            }
            return false;
        }

        private sealed partial class Rig
        {
            public UpperBody Upper;

            // The game's humanoid IK chains. Unknown, ambiguous or physically interactive
            // upper rigs keep native animation and the existing supported-leg overlay.
            private static UpperBody TryUpper(Transform root, Transform character, Transform center)
            {
                string[] names =
                {
                    "Spine_1", "Spine_2", "Spine_3", "Neck", "Head",
                    "L_Clavicle", "L_Up_arm", "L_ForeArm", "L_WeaponBone",
                    "R_Clavicle", "R_Up_arm", "R_ForeArm", "R_WeaponBone",
                };
                var chain = new Transform[names.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    chain[i] = Find(root, names[i]);
                    if (chain[i] == null) return null;
                }
                if (center == null || (center.IsChildOf(chain[0]) && center.name != "Locator_HitFX_00")) return null;
                var result = new UpperBody(root, character, center, chain);
                return result.Valid(center) ? result : null;
            }

            public sealed class UpperBody
            {
                private readonly Transform pelvis, center;
                private readonly Transform[] chain;
                private readonly Bone[] bones;
                private readonly Vector3[] directions;
                private readonly bool protectCenter;
                private Vector3 local, written;
                private Quaternion rotation, rotated;
                private bool held;
                private readonly List<Component> components = new List<Component>();
                private static readonly int[] Parents = { -1, 0, 1, 2, 3, 2, 5, 6, 7, 2, 9, 10, 11 };

                public UpperBody(Transform root, Transform character, Transform locator, Transform[] joints)
                {
                    pelvis = root;
                    center = locator;
                    chain = joints;
                    protectCenter = center.IsChildOf(chain[0]);
                    bones = new Bone[chain.Length];
                    directions = new Vector3[chain.Length];
                    for (int i = 0; i < chain.Length; i++)
                    {
                        if (i == 8 || i == 12) continue; // the weapon is a reference only
                        bones[i] = new Bone(chain[i], character);
                        if (i == 6 || i == 7 || i == 10 || i == 11)
                            directions[i] = Quaternion.Inverse(character.rotation) * (chain[i + 1].position - chain[i].position).normalized;
                    }
                }

                public bool Valid(Transform locator)
                {
                    if (center == null || locator != center || chain[0] == null || center.IsChildOf(chain[0]) != protectCenter) return false;
                    for (int i = 0; i < chain.Length; i++)
                    {
                        if (chain[i] == null || !chain[i].gameObject.activeInHierarchy || !UniformLocal(chain[i])
                            || !chain[i].IsChildOf(i == 0 ? pelvis : chain[Parents[i]])
                            || (protectCenter && chain[i].IsChildOf(center))) return false;
                    }
                    if (!UniformChain(chain[0])) return false;
                    components.Clear();
                    chain[0].GetComponentsInChildren(true, components);
                    foreach (var c in components)
                    {
                        if (c == null) continue;
                        string kind = PhysicsKind(c.GetType());
                        if (kind == null || (kind == "Collider" && LayerMask.LayerToName(c.gameObject.layer) == CosmeticColliderLayer
                            && !AttachedToBody(c))) continue;
                        return false;
                    }
                    return true;
                }

                public void Restore()
                {
                    if (held && center != null)
                    {
                        if (center.localPosition.Equals(written)) center.localPosition = local;
                        if (Same(center.localRotation, rotated)) center.localRotation = rotation;
                    }
                    held = false;
                    foreach (var bone in bones) bone?.Restore();
                }

                private void Rotate(int index, Quaternion basis, float weight)
                {
                    Bone bone = bones[index];
                    bone.Transform.rotation = Quaternion.Slerp(bone.Transform.rotation, basis * bone.Reference, weight);
                }

                private void Arm(int shoulder, Quaternion basis, float side, float travel, float weight)
                {
                    Rotate(shoulder, basis, weight);
                    // Soft elbow bend and lateral clearance, with a little extra room for the weapon hand.
                    Vector3 upper = new Vector3(side * .23f, -1f, -.12f - .18f * travel);
                    Vector3 fore = new Vector3(side * .06f, -1f, .19f - .19f * travel);
                    Rotate(shoulder + 1, basis * Quaternion.FromToRotation(directions[shoulder + 1], upper), weight);
                    Rotate(shoulder + 2, basis * Quaternion.FromToRotation(directions[shoulder + 2], fore), weight);
                }

                public void Apply(Quaternion heading, float pitch, float bank, float travel, float weight)
                {
                    if (weight <= 0f) return;
                    Vector3 at = center.position;
                    Quaternion facing = center.rotation;
                    local = center.localPosition;
                    rotation = center.localRotation;
                    foreach (var bone in bones) bone?.Begin();
                    try
                    {
                        Quaternion roll = heading * Quaternion.AngleAxis(bank, Vector3.forward);
                        Quaternion basis = roll * Quaternion.AngleAxis(pitch, Vector3.right);
                        Rotate(0, basis, weight);
                        Rotate(1, basis, weight);
                        Rotate(2, basis, weight);
                        Rotate(3, roll * Quaternion.AngleAxis(pitch * .52f, Vector3.right), weight);
                        Rotate(4, roll * Quaternion.AngleAxis(pitch * .08f, Vector3.right), weight);
                        Arm(5, basis, -1f, travel, weight);
                        Arm(9, basis, 1f, travel, weight);
                        // UnitEntityView derives its soft collider from this locator. Preserve
                        // the animated game-space frame for the entire visual interval.
                        if (protectCenter)
                        {
                            center.position = at;
                            center.rotation = facing;
                            written = center.localPosition;
                            rotated = center.localRotation;
                            held = true;
                            if ((at - center.position).sqrMagnitude > .000001f || Quaternion.Angle(facing, center.rotation) > .1f)
                                throw new InvalidOperationException("Torso locator moved during the visual overlay.");
                        }
                        foreach (var bone in bones) bone?.End();
                    }
                    catch
                    {
                        foreach (var bone in bones) bone?.Revert();
                        if (protectCenter) { center.localPosition = local; center.localRotation = rotation; }
                        held = false;
                        throw;
                    }
                }
            }
        }
    }
}
