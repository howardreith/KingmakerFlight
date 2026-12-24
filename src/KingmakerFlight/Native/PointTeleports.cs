using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R14, R15): the game's own point teleports a flyer may take part in. The game's
    /// Dimension Door logic (AbilityCustomDimensionDoor, which Dimension Door and its party form use) moves its caster and
    /// the party members beside it; when its delivery starts, those units are marked for a few game seconds (a pause adds none). Only a marked unit's
    /// relocation is followed to another floor level, so a scripted move or a cutscene placement stays the game's alone, and
    /// every marked relocation, on the same floor level or another, gets the destination's headroom check.
    /// </summary>
    internal static class PointTeleports
    {
        /// <summary>How far from the caster a party member may be carried along (metres, beyond the component's own radius).</summary>
        internal const float CarriedMetres = 15f;

        private static readonly Dictionary<string, GameDeadline> marked = new Dictionary<string, GameDeadline>(StringComparer.Ordinal);

        // The altitude a caster pinned for its teleport's arrival (FlightAim's teleport height), until it arrives.
        private static readonly Dictionary<string, float> arrivals = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>Teleports seen since load, and the latest: its ability and how many units it marked (the lab).</summary>
        internal static int Seen { get; private set; }

        internal static string Last { get; private set; }

        internal static void Delivering(AbilityExecutionContext context)
        {
            UnitEntityData caster = context?.Caster;
            if (caster == null) return;
            Seen++;
            int count = 0;
            var until = new GameDeadline(FlightAim.GameSeconds(), RuleDeadlines.TeleportWindowSeconds);
            foreach (UnitEntityData unit in Game.Instance.State.Units)
            {
                if (unit == null || unit.Destroyed || !unit.IsInGame) continue;
                if (unit != caster && !(unit.IsPlayerFaction && unit.DistanceTo(caster) <= CarriedMetres)) continue;
                marked[unit.UniqueId] = until;
                // S17-1: a carried member arrives at its own height, never at a pin left by a cast of its own that never arrived.
                if (unit != caster) arrivals.Remove(unit.UniqueId);
                count++;
            }
            float? pin = arrivals.TryGetValue(caster.UniqueId, out float pinned) ? pinned : FlightAim.TeleportPinFor(caster);
            if (pin.HasValue) arrivals[caster.UniqueId] = pin.Value;
            Last = (context.AbilityBlueprint?.name ?? "?") + " by " + caster.CharacterName + ": " + count + " marked" + (pin.HasValue ? ", arrival pinned at " + pin.Value.ToString("0.00") + " m" : "");
            Main.Log("Point teleport: " + Last);
        }

        /// <summary>Whether a teleport's delivery may be placing this unit now.</summary>
        internal static bool Expected(UnitEntityData unit) =>
            unit != null && marked.TryGetValue(unit.UniqueId, out GameDeadline until) && !until.Passed(FlightAim.GameSeconds());

        /// <summary>The caster's cast of a verified teleport was issued with this arrival height pinned.</summary>
        internal static void Pin(UnitEntityData caster, float altitude)
        {
            if (caster != null) arrivals[caster.UniqueId] = altitude;
        }

        /// <summary>A verified teleport was cast without a pin: an earlier one left by a cast that never arrived is dropped.</summary>
        internal static void Unpin(UnitEntityData caster)
        {
            if (caster != null) arrivals.Remove(caster.UniqueId);
        }

        /// <summary>The pinned arrival altitude for the unit's teleport, taken once (null when none was pinned).</summary>
        internal static float? TakeArrival(UnitEntityData unit)
        {
            if (unit == null || !arrivals.TryGetValue(unit.UniqueId, out float pin)) return null;
            arrivals.Remove(unit.UniqueId);
            return pin;
        }

        internal static void Reset()
        {
            marked.Clear();
            arrivals.Clear();
        }
    }
}
