using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using KingmakerFlight.Core;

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
        public bool CanPlace => Exists && Unit.IsInGame && Unit.View != null;

        public float NativeHeight => Unit.FlyHeight;

        public void WriteCarrier(float metres) => Unit.FlyHeight = metres;

        // This instance lives exactly as long as the controller's flight.
        internal float? Support { get; set; }
        internal string StopReason { get; set; }

        public string CheckHeight(float target) => FloorProbe.Route(this, NativeHeight, target);

        public void Place()
        {
            var position = Unit.View.transform.position;
            if (!FloorProbe.Low(position, Support ?? position.y, out var low))
                throw new System.InvalidOperationException(FloorSafety.Missing);
            Support = low.point.y;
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
