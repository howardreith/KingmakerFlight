using Kingmaker;
using Kingmaker.View;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The native carrier is <see cref="UnitEntityData.FlyHeight"/> (on the entity, and saved with it). The engine adds it
    /// above the ground its own placement raycast finds: <c>UnitEntityView.ForcePlaceAboveGround</c> (standing, teleports)
    /// and <c>UnitMovementAgentBase.Move</c> (moving) both write the view transform and the entity position at that height,
    /// so gameplay position and the visible model stay one value. Unity's Y axis is up; units are metres.
    /// </summary>
    internal sealed class UnitFlightBody : IFlightBody, IFloorClearance
    {
        public UnitFlightBody(UnitEntityData unit)
        {
            Unit = unit;
            Id = unit.UniqueId;
        }

        public UnitEntityData Unit { get; }

        public string Id { get; }

        // Entity lifetime: an undestroyed entity keeps its (saved) carrier even while it is out of the scene.
        public bool Exists => Unit != null && !Unit.Destroyed;

        // Scene participation and a live view (Unity's overloaded null check: a destroyed view compares equal to null).
        public bool CanPlace => Exists && Unit.IsInGame && Unit.View != null
            && (!anchor.Bound || Support.HasValue || NativeHeight == 0f);

        public float NativeHeight => Unit.FlyHeight;

        public void WriteCarrier(float metres) => Unit.FlyHeight = metres;

        // This instance lives exactly as long as the controller's flight.
        private readonly FloorReference anchor = new FloorReference();
        private static object Scene => Game.Instance?.State?.LoadedAreaState;
        internal float? Support
        {
            get => anchor.At(Unit.View, Scene);
            set { if (value.HasValue) anchor.Bind(Unit.View, Scene, value.Value); }
        }

        /// <summary>Native relocations this flight followed to a new floor (Sprint 16, owner item 5), and whether one awaits its headroom check.</summary>
        internal int Relocations { get; private set; }

        internal bool RelocationPending { get; set; }

        // Where the feet were at the last placement (a teleport is a jump between two placements).
        private Vector3? placedAt;

        internal bool ResolveSupport()
        {
            var p = Unit.View.transform.position;
            float? prior = Support;
            // Pro review R14/R15: only a verified point teleport (PointTeleports) is followed, and each of its jumps, on the
            // same floor level or another, gets the destination's headroom check.
            bool expected = prior.HasValue && NativeHeight > 0f && PointTeleports.Expected(Unit);
            bool jumped = expected && placedAt.HasValue && new Vector2(p.x - placedAt.Value.x, p.z - placedAt.Value.z).magnitude > 1f;
            placedAt = p;
            if (!FloorProbe.Low(p, prior ?? p.y, out var low))
            {
                // Sprint 16 (owner item 5): a native point teleport (Dimension Door, its party form) puts the entity on its
                // target floor, which can be far above or below the old support. Only that relocation is followed: the feet
                // stand at a walkable contact while Flight owns a height, which no flight or walk of its own produces.
                if (!expected || !Relocated(p, out low)) return false;
                jumped = true;
            }
            if (jumped)
            {
                Relocations++;
                RelocationPending = true;
            }
            if (!prior.HasValue && anchor.Bound)
            {
                // The controller has to restore the carrier first. Verify the
                // replacement independently of the old floor and of high casts.
                if (NativeHeight != 0f || Scene == null) return false;
                var nearest = ObstacleAnalyzer.GetNearestNode(low.point);
                if (nearest.node == null || !nearest.node.Walkable
                    || !FloorReference.Grounded(p.y, low.point.y, low.normal.y,
                        (nearest.clampedPosition - low.point).magnitude)) return false;
            }

            Support = low.point.y;
            return true;
        }
        private static bool Relocated(Vector3 feet, out RaycastHit low)
        {
            if (!FloorProbe.Low(feet, feet.y, out low)) return false;
            var nearest = ObstacleAnalyzer.GetNearestNode(low.point);
            return nearest.node != null && nearest.node.Walkable
                && FloorReference.Grounded(feet.y, low.point.y, low.normal.y, (nearest.clampedPosition - low.point).magnitude);
        }

        internal string StopReason { get; set; }

        public string CheckHeight(float target) => FloorProbe.Route(this, NativeHeight, target);

        public string CheckLanding() => FloorProbe.Landing(this);

        public void Place()
        {
            if (!ResolveSupport()) throw new System.InvalidOperationException(FloorSafety.Missing);
            Unit.View.ForcePlaceAboveGround();
        }

        /// <summary>
        /// The engine's only other writers of <see cref="UnitEntityData.FlyHeight"/>, detected on this unit:
        /// <c>UnitInPitController</c> acts on every unit that has a <see cref="UnitPartInPit"/> (falling in, lying in,
        /// climbing out of a pit), and <see cref="AbilityCustomFly"/> writes the caster's height while its ability runs,
        /// that is while the unit's standard command is a started, unfinished <see cref="UnitUseAbility"/> of an ability
        /// with that component (the command lasts until the ability's engage-unit delivery has ended).
        /// </summary>
        public bool NativeWriterActive
        {
            get
            {
                if (!Exists) return false;
                if (Unit.Get<UnitPartInPit>() != null) return true;
                var ability = Unit.Commands?.Standard as UnitUseAbility;
                return ability != null && ability.IsStarted && !ability.IsFinished && ability.Spell?.Blueprint.GetComponent<AbilityCustomFly>() != null;
            }
        }
    }
}
