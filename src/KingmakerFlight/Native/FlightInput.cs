using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Gameplay controls for the selected party characters: PageUp takes off (or climbs one step), PageDown descends one
    /// step, End lands. Keys are read only in ordinary play (default or paused game mode) and never while a text field has
    /// the focus. Every command goes through <see cref="FlightControls"/>; a refusal is shown to the player.
    /// </summary>
    internal static class FlightInput
    {
        internal const KeyCode AscendKey = KeyCode.PageUp;
        internal const KeyCode DescendKey = KeyCode.PageDown;
        internal const KeyCode LandKey = KeyCode.End;

        private const float MessageSeconds = 4f;
        private static string message;
        private static float messageUntil;

        /// <summary>Total key commands handled (diagnostics for native tests).</summary>
        internal static int HandledKeys { get; private set; }

        internal static void Poll()
        {
            if (!InOrdinaryPlay() || TextFieldFocused()) return;
            FlightCommand? command = Input.GetKeyDown(AscendKey) ? FlightCommand.Ascend
                : Input.GetKeyDown(DescendKey) ? FlightCommand.Descend
                : Input.GetKeyDown(LandKey) ? FlightCommand.Land
                : (FlightCommand?)null;
            if (!command.HasValue) return;
            HandledKeys++;
            Issue(command.Value);
        }

        /// <summary>
        /// What a flight key does once it is read: the command for every selected character, and the message. The keys
        /// reach it from <see cref="Poll"/>; a native test without key delivery calls it directly (FlightApi.KeyCommand),
        /// reported as its own tier.
        /// </summary>
        internal static void Issue(FlightCommand command)
        {
            List<UnitEntityData> selected = SelectedUnits();
            if (selected.Count == 0)
            {
                Show("Flight: select a party character first.");
                return;
            }

            var lines = new List<string>();
            foreach (UnitEntityData unit in selected)
            {
                ControlResult result = FlightApi.Execute(unit, command);
                lines.Add(unit.CharacterName + ": " + DescribeWithSpent(result));
            }

            Show(string.Join("\n", lines.ToArray()));
        }

        /// <summary>Altitude readout and the latest control message, drawn over the game.</summary>
        /// <summary>
        /// Draws the readout: with <paramref name="keyHints"/>, each selected flyer's height with its keys; always, the
        /// current message (in the game's gamepad mode only the message, Pro S04-10-F2).
        /// </summary>
        internal static void Draw(bool keyHints = true)
        {
            if (Game.Instance?.Player == null || !InOrdinaryPlay()) return;
            var lines = new List<string>();
            foreach (UnitEntityData unit in keyHints ? SelectedUnits() : new List<UnitEntityData>())
            {
                float? altitude = FlightApi.OwnedAltitude(unit);
                if (altitude.HasValue) lines.Add(unit.CharacterName + " flying at " + altitude.Value.ToString("0.0") + " m  (PgUp/PgDn altitude, End land)");
            }

            // On a controller with flight mode closed: one line that says who can fly and how to open flight mode. It
            // replaces the panel that used to stay on screen in the game's gamepad mode (owner review of Sprint 06).
            string closedHint = keyHints ? null : GamepadFlightInput.ClosedHint();
            if (closedHint != null) lines.Add(closedHint);
            if (message != null && Time.realtimeSinceStartup < messageUntil) lines.Add(message);
            if (lines.Count == 0)
            {
                LastDrawnLines = new string[0];
                return;
            }

            string text = string.Join("\n", lines.ToArray());
            var style = new GUIStyle(GUI.skin.box) { fontSize = 15, wordWrap = false };
            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect(12f, 120f, size.x + 16f, size.y + 8f), text, style);
            LastDrawnLines = lines.ToArray();
        }

        /// <summary>The lines the readout drew most recently (diagnostics for native tests).</summary>
        internal static string[] LastDrawnLines { get; private set; } = new string[0];

        internal static bool InOrdinaryPlay()
        {
            GameModeType? mode = Game.Instance?.CurrentMode;
            return mode == GameModeType.Default || mode == GameModeType.Pause;
        }

        internal static bool InCombat() => Game.Instance?.Player?.IsInCombat ?? false;

        /// <summary>
        /// The combat situation from one native signal: not in combat (Player.IsInCombat false), the game's native
        /// turn-based combat (CombatController.IsInTurnBasedCombat), or real-time combat otherwise.
        /// </summary>
        internal static CombatMode CurrentCombatMode()
        {
            if (!InCombat()) return CombatMode.OutOfCombat;
            try { return TurnBased.Controllers.CombatController.IsInTurnBasedCombat() ? CombatMode.TurnBased : CombatMode.RealTime; }
            catch (Exception) { return CombatMode.RealTime; }
        }

        internal static bool PartyControllable(UnitEntityData unit) =>
            unit != null && Game.Instance?.Player != null && Game.Instance.Player.Party.Contains(unit) && unit.IsDirectlyControllable;

        private static List<UnitEntityData> SelectedUnits() =>
            Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Where(u => u != null).ToList() ?? new List<UnitEntityData>();

        // UGUI's EventSystem (UnityEngine.UI) is read by reflection so the product needs no further game reference.
        private static readonly PropertyInfo EventSystemCurrent = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI")?.GetProperty("current", BindingFlags.Public | BindingFlags.Static);
        private static readonly PropertyInfo SelectedObject = EventSystemCurrent?.PropertyType.GetProperty("currentSelectedGameObject", BindingFlags.Public | BindingFlags.Instance);

        /// <summary>A UI text field (UGUI or TextMeshPro) or an IMGUI control such as the loader's window has the keyboard.</summary>
        private static bool TextFieldFocused()
        {
            if (GUIUtility.keyboardControl != 0) return true;
            object system = EventSystemCurrent?.GetValue(null, null);
            var focused = system == null ? null : SelectedObject?.GetValue(system, null) as GameObject;
            if (focused == null) return false;
            foreach (Component component in focused.GetComponents<Component>())
            {
                if (component != null && component.GetType().Name.Contains("InputField")) return true;
            }

            return false;
        }

        /// <summary>
        /// The keys show no quote before the order (the Wings icon's hint and the aerial label do), so their message says
        /// what a turn-based order spent and what is left: a character without a Wings icon is flown by the keys alone.
        /// Both figures are the order's own receipt (the speed and the movement left it was decided on), never a reading
        /// of the unit afterwards: a landing can change the speed within the same frame (owner review of Sprint 06).
        /// </summary>
        internal static string DescribeWithSpent(ControlResult result)
        {
            string text = Describe(result);
            return result.Accepted && result.Receipt.Charged ? FlightPanelText.WithSpent(text, result.Receipt.SpentMetres, result.Receipt.RemainingMetres) : text;
        }

        internal static string Describe(ControlResult result)
        {
            if (!result.Accepted) return "cannot " + (result.Action == "altitude" ? "change altitude" : result.Action) + ": " + result.Refusal + ".";
            if (result.Action == "land") return result.Pending ? "landing..." : "landed.";
            return "flying at " + result.Altitude.GetValueOrDefault().ToString("0.0") + " m.";
        }

        /// <summary>The message the display shows now, or null once it has expired.</summary>
        internal static string CurrentMessage => message != null && Time.realtimeSinceStartup < messageUntil ? message : null;

        /// <summary>Shows a message to the player on the flight display (for example why an attack was refused).</summary>
        internal static void ShowMessage(string text) => Show(text);

        private static void Show(string text)
        {
            message = text;
            messageUntil = Time.realtimeSinceStartup + MessageSeconds;
            Main.Log(text.Replace("\n", "; "));
        }
    }
}
