using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Log;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 (owner item 8): Flight's decisions in the game's own scrollable combat log (the battle log's Combat channel),
    /// next to attack and saving throw entries, so a roll can still be read after the brief on-screen message expires. Each
    /// pilot roll writes exactly one entry; a refusal that a failed maneuver causes is explained once per turn.
    /// </summary>
    internal static class FlightCombatLog
    {
        private static readonly List<string> recent = new List<string>();
        private static readonly List<string> recentTooltips = new List<string>();
        private static readonly HashSet<string> explained = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Entries written since load, and how many of them reached the game's log view.</summary>
        public static int Written { get; private set; }

        public static int Delivered { get; private set; }

        /// <summary>The latest entries (oldest first, at most 32), for the lab.</summary>
        public static string[] Recent => recent.ToArray();

        /// <summary>The tooltips of those entries (empty where none), for the lab.</summary>
        public static string[] RecentTooltips => recentTooltips.ToArray();

        internal static void Write(string text, string tooltip = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            Written++;
            recent.Add(text);
            recentTooltips.Add(tooltip ?? "");
            if (recent.Count > 32)
            {
                recent.RemoveAt(0);
                recentTooltips.RemoveAt(0);
            }
            Main.Log("Combat log: " + text);
            try
            {
                BattleLogView view = Game.Instance?.UI?.BattleLogManager?.LogView;
                if (view == null) return;
                // A default colour is the log's own text colour.
                view.AddLogEntry(text, default(Color32), LogChannel.Combat, tooltip);
                Delivered++;
            }
            catch (Exception exception)
            {
                Main.Log("Combat log entry not written: " + exception.Message);
            }
        }

        /// <summary>A refusal caused by this turn's failed maneuver, written once per unit, turn and refusal.</summary>
        internal static void ExplainOnce(UnitEntityData unit, object turn, string refusal)
        {
            if (unit == null || turn == null || string.IsNullOrEmpty(refusal)) return;
            string key = unit.UniqueId + "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(turn) + "|" + refusal;
            if (!explained.Add(key)) return;
            if (explained.Count > 256) explained.Clear();
            Write(unit.CharacterName + " · " + refusal + ".");
        }

        internal static void Reset()
        {
            recent.Clear();
            recentTooltips.Clear();
            explained.Clear();
        }
    }
}
