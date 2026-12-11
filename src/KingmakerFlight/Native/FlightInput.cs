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
            List<UnitEntityData> selected = SelectedUnits();
            if (selected.Count == 0)
            {
                Show("Flight: select a party character first.");
                return;
            }

            var lines = new List<string>();
            foreach (UnitEntityData unit in selected)
            {
                ControlResult result = FlightApi.Execute(unit, command.Value);
                lines.Add(unit.CharacterName + ": " + Describe(result));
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
                // The mouse gesture is named in the line of the character it would aim for, and while aiming the readout
                // says how to finish or cancel. (These hints were drawn above the game's bar and lay across its
                // turn-based movement and action bar: owner review of Sprint 06.)
                if (altitude.HasValue) lines.Add(unit.CharacterName + " flying at " + altitude.Value.ToString("0.0") + " m  " + AimGesture.ReadoutKeys(FlightAim.AimsFor(unit)));
            }

            if (keyHints && FlightAim.AwaitingRoute)
            {
                lines.Add(AimGesture.HintWaiting);
            }
            else if (keyHints && FlightAim.Aiming)
            {
                lines.Add(AimGesture.Hint);
                lines.Add(AimGesture.HintConfirm);
            }

            if (message != null && Time.realtimeSinceStartup < messageUntil) lines.Add(message);
            if (lines.Count == 0)
            {
                LastDrawnLines = new string[0];
                return;
            }

            string text = string.Join("\n", lines.ToArray());
            // Lines of different lengths (a flyer's line, the aim's two hints, a message) read as a list from the left.
            var style = new GUIStyle(GUI.skin.box) { fontSize = 15, wordWrap = false, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 3, 3) };
            Vector2 size = style.CalcSize(new GUIContent(text));
            var box = new Rect(12f, 120f, size.x + 16f, size.y + 8f);
            GUI.Box(box, text, style);
            LastDrawnRect = new[] { box.x, box.y, box.width, box.height };
            LastDrawnFrame = Time.frameCount;
            LastDrawnLines = lines.ToArray();
        }

        /// <summary>Where the readout was last drawn (x, y, width, height in pixels from the top left) and on which frame.</summary>
        internal static float[] LastDrawnRect { get; private set; }

        internal static int LastDrawnFrame { get; private set; } = -1;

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

        /// <summary>
        /// Adds a line under the message on the display, which stays as it is (a command's cost or refusal is not replaced
        /// by what it ended); with no message showing, the line is the message. The line names its own character, so it
        /// reads rightly under a message about another one.
        /// </summary>
        internal static void AppendMessage(string text)
        {
            if (CurrentMessage == null)
            {
                Show(text);
                return;
            }

            if (message.EndsWith(text, StringComparison.Ordinal)) return;
            message = message + "\n" + text;
            messageUntil = Time.realtimeSinceStartup + MessageSeconds;
            Main.Log(text);
        }

        /// <summary>
        /// Adds <paramref name="line"/> under the message of the command that has just been given (shown in this frame
        /// or the one before: the command whose result it is about). If the message on the display is an older one, about
        /// something else, the line is not attached to it: <paramref name="standalone"/> is shown in its place, as any
        /// new message is.
        /// </summary>
        internal static void AppendToFresh(string line, string standalone)
        {
            if (CurrentMessage != null && Time.frameCount - messageFrame <= 1) AppendMessage(line);
            else Show(standalone);
        }

        // The frame the message on the display was shown in.
        private static int messageFrame = -10;

        private static void Show(string text)
        {
            message = text;
            messageFrame = Time.frameCount;
            messageUntil = Time.realtimeSinceStartup + MessageSeconds;
            Main.Log(text.Replace("\n", "; "));
        }
    }
}
