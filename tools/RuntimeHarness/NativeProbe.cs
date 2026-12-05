using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items.Slots;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Independent observations of the engine's own state for one unit, taken by the harness rather than reported by the
    /// product: gameplay (entity) position, view transform, native height carrier, reference surface under the unit,
    /// overhead clearance, navigation anchor, the rendered model's lowest point and movement-agent state.
    /// </summary>
    internal static class NativeProbe
    {
        // The engine's placement/ground layer mask (UnitMovementAgentBase.Move, UnitEntityView.ForcePlaceAboveGround).
        public const int GroundMask = 2097409;

        public static float? GroundBelow(Vector3 p)
        {
            return Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 100f, GroundMask) ? hit.point.y : (float?)null;
        }

        /// <summary>
        /// The harness's own reading of the engine's other carrier writers on a unit, by the same rule the product's body
        /// uses: a <see cref="UnitPartInPit"/> (UnitInPitController acts on it), or a started, unfinished
        /// <see cref="UnitUseAbility"/> standard command of an ability with <see cref="AbilityCustomFly"/>.
        /// </summary>
        public static bool NativeWriterActive(UnitEntityData unit)
        {
            if (unit == null || unit.Destroyed) return false;
            if (unit.Get<UnitPartInPit>() != null) return true;
            var ability = unit.Commands?.Standard as UnitUseAbility;
            return ability != null && ability.IsStarted && !ability.IsFinished && ability.Spell?.Blueprint.GetComponent<AbilityCustomFly>() != null;
        }

        /// <summary>Test hook: the next Unit() read throws once (the teardown scenario proves cleanup does not depend on it).</summary>
        public static bool FailNextRead;

        public static JObject Unit(UnitEntityData unit, ProductAccess product)
        {
            if (FailNextRead)
            {
                FailNextRead = false;
                throw new System.InvalidOperationException("harness injected diagnostic read failure");
            }

            Vector3 entity = unit.Position;
            Vector3 view = unit.View.transform.position;
            float? ground = GroundBelow(entity);
            var result = new JObject
            {
                ["unit"] = unit.CharacterName,
                ["id"] = unit.UniqueId,
                ["entity"] = V(entity),
                ["view"] = V(view),
                ["entityViewDelta"] = (entity - view).magnitude,
                ["flyHeight"] = unit.FlyHeight,
                ["productOwnedAltitude"] = product?.OwnedAltitude(unit),
                ["referenceSurfaceY"] = ground,
                ["entityAboveSurface"] = ground.HasValue ? entity.y - ground.Value : (float?)null,
                ["moving"] = unit.View.MovementAgent != null && unit.View.MovementAgent.IsReallyMoving,
                ["canMove"] = unit.Descriptor.State.CanMove,
            };

            if (ground.HasValue)
            {
                Vector3 floor = new Vector3(entity.x, ground.Value + 0.2f, entity.z);
                result["overheadClearanceGroundMask"] = Physics.Raycast(floor, Vector3.up, out RaycastHit up, 60f, GroundMask) ? up.distance + 0.2f : (float?)null;
                // First non-unit collider straight up (units' own soft colliders are skipped).
                RaycastHit[] hits = Physics.RaycastAll(floor, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore);
                RaycastHit? ceiling = hits.Where(h => h.collider.GetComponentInParent<UnitEntityView>() == null).OrderBy(h => h.distance).Cast<RaycastHit?>().FirstOrDefault();
                result["overheadClearanceAnyLayer"] = ceiling.HasValue ? ceiling.Value.distance + 0.2f : (float?)null;
                if (ceiling.HasValue) result["overheadFirstCollider"] = ceiling.Value.collider.name + " (layer " + ceiling.Value.collider.gameObject.layer + ")";
            }

            var node = ObstacleAnalyzer.GetNearestNode(entity);
            result["navAnchor"] = node.node != null ? V(node.clampedPosition) : null;
            Renderer[] renderers = unit.View.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r is SkinnedMeshRenderer).ToArray();
            if (renderers.Length > 0)
            {
                result["modelBoundsMinY"] = renderers.Min(r => r.bounds.min.y);
                result["modelBoundsMaxY"] = renderers.Max(r => r.bounds.max.y);
                if (ground.HasValue) result["modelLowestAboveSurface"] = renderers.Min(r => r.bounds.min.y) - ground.Value;
            }

            return result;
        }

        /// <summary>The native melee query in both directions (UnitEngagementExtension.IsReach -> MechanicsDistance).</summary>
        public static JObject Reach(UnitEntityData attacker, UnitEntityData target)
        {
            Vector3 a = attacker.Position;
            Vector3 b = target.Position;
            return new JObject
            {
                ["attacker"] = attacker.CharacterName,
                ["target"] = target.CharacterName,
                ["horizontal"] = (a - b).To2D().magnitude,
                ["vertical"] = Mathf.Abs(a.y - b.y),
                ["mechanicsDistance"] = GeometryUtils.MechanicsDistance(a, b),
                ["attackerToTarget"] = OneWay(attacker, target),
                ["targetToAttacker"] = OneWay(target, attacker),
            };
        }

        private static JObject OneWay(UnitEntityData from, UnitEntityData to)
        {
            WeaponSlot hand = from.GetThreatHand();
            if (hand == null) return new JObject { ["threatHand"] = null };
            float limit = from.View.Corpulence + to.View.Corpulence + hand.Weapon.AttackRange.Meters;
            return new JObject
            {
                ["weapon"] = hand.Weapon.Blueprint.name,
                ["reachLimit"] = limit,
                ["distanceTo"] = from.DistanceTo(to),
                ["hasLos"] = from.HasLOS(to),
                ["isReach"] = from.IsReach(to, hand),
                ["isEngage"] = from.IsEngage(to),
            };
        }

        public static JArray V(Vector3 v) => new JArray(Round(v.x), Round(v.y), Round(v.z));

        private static double Round(float f) => System.Math.Round(f, 4);
    }
}
