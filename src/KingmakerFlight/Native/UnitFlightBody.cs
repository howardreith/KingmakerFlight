using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The native carrier is <see cref="UnitEntityData.FlyHeight"/> (on the entity, and saved with it). The engine adds it
    /// above the ground its own placement raycast finds: <c>UnitEntityView.ForcePlaceAboveGround</c> (standing, teleports)
    /// and <c>UnitMovementAgentBase.Move</c> (moving) both write the view transform and the entity position at that height,
    /// so gameplay position and the visible model stay one value. Unity's Y axis is up; units are metres.
    /// </summary>
    internal sealed class UnitFlightBody : IFlightBody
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

        public void Place() => Unit.View.ForcePlaceAboveGround();
    }
}
