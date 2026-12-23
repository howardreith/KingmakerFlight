using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R14, R15): the game's own point teleports a flyer may take part in. The game's
    /// Dimension Door logic (AbilityCustomDimensionDoor, which Dimension Door and its party form use) moves its caster and
    /// the party members beside it; when its delivery starts, those units are marked for a few seconds. Only a marked unit's
    /// relocation is followed to another floor level, so a scripted move or a cutscene placement stays the game's alone, and
    /// every marked relocation, on the same floor level or another, gets the destination's headroom check.
    /// </summary>
    internal static class PointTeleports
    {
        /// <summary>How long after its delivery starts a teleport may still place its units (real seconds; its projectiles fly first).</summary>
        internal const float WindowSeconds = 6f;

        /// <summary>How far from the caster a party member may be carried along (metres, beyond the component's own radius).</summary>
        internal const float CarriedMetres = 15f;

        private static readonly Dictionary<string, float> marked = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>Teleports seen since load, and the latest: its ability and how many units it marked (the lab).</summary>
        internal static int Seen { get; private set; }

        internal static string Last { get; private set; }

        internal static void Delivering(AbilityExecutionContext context)
        {
            UnitEntityData caster = context?.Caster;
            if (caster == null) return;
            Seen++;
            int count = 0;
            float until = Time.realtimeSinceStartup + WindowSeconds;
            foreach (UnitEntityData unit in Game.Instance.State.Units)
            {
                if (unit == null || unit.Destroyed || !unit.IsInGame) continue;
                if (unit != caster && !(unit.IsPlayerFaction && unit.DistanceTo(caster) <= CarriedMetres)) continue;
                marked[unit.UniqueId] = until;
                count++;
            }
            Last = (context.AbilityBlueprint?.name ?? "?") + " by " + caster.CharacterName + ": " + count + " marked";
            Main.Log("Point teleport: " + Last);
        }

        /// <summary>Whether a teleport's delivery may be placing this unit now.</summary>
        internal static bool Expected(UnitEntityData unit) =>
            unit != null && marked.TryGetValue(unit.UniqueId, out float until) && Time.realtimeSinceStartup <= until;

        internal static void Reset() => marked.Clear();
    }
}
