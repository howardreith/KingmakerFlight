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
        private static List<string> keyLines;

        /// <summary>Total key commands handled (diagnostics for native tests).</summary>
        internal static int HandledKeys { get; private set; }

        // True when the original controls took this Page edge. Takeoff can make the
        // selected unit airborne before the destination reader runs in the same update.
        internal static bool Poll()
        {
            if (!InOrdinaryPlay() || TextFieldFocused()) return false;
            FlightCommand? command = Input.GetKeyDown(AscendKey) ? FlightCommand.Ascend
                : Input.GetKeyDown(DescendKey) ? FlightCommand.Descend
                : Input.GetKeyDown(LandKey) ? FlightCommand.Land
                : (FlightCommand?)null;
            if (!command.HasValue) return false;
            bool page = command != FlightCommand.Land;
            if (page && FlightAim.DestinationMode && FlightAim.DestinationFlyer() != null && !GamepadFlightInput.Available && !Game.Instance.IsControllerGamepad) return false;
            HandledKeys++;
            Issue(command.Value);
            return page;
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

            // A group height nudge adjusts only flyers. Takeoff is an individual action
            // for walkers in a mixed formation, even if one also has an available source.
            if (selected.Count > 1 && selected.Any(FlightApi.IsHeldAirborne))
                selected.RemoveAll(u => !FlightApi.IsHeldAirborne(u));
            var lines = new List<string>();
            foreach (UnitEntityData unit in selected)
            {
                ControlResult result = FlightApi.Execute(unit, command);
                int index = lines.Count;
                string name = unit.CharacterName + ": ";
                lines.Add(name + FlightPilot.WithCheck(unit, DescribeWithSpent(result)));
                if (result.Accepted && result.Pending)
                {
                    FlightAim.BindKeyReceipt(unit, motion =>
                    {
                        // A newer command owns the display. Older completions must stay silent.
                        if (!ReferenceEquals(keyLines, lines)) return;
                        lines[index] = name + FlightPanelText.KeyMessage(motion);
                        ShowKeys(lines);
                    });
                }
            }

            ShowKeys(lines);
        }

        private static void ShowKeys(List<string> lines)
        {
            Show(string.Join("\n", lines.ToArray()));
            keyLines = lines;
        }

        /// <summary>Altitude readout and the latest control message, drawn over the game.</summary>
        /// <summary>
        /// Draws the readout: with <paramref name="keyHints"/>, each selected flyer's height with its keys; always, the
        /// current message (in the game's gamepad mode only the message, Pro S04-10-F2).
        /// </summary>
        internal static void Draw(bool keyHints = true)
        {
            if (Game.Instance?.Player == null || !InOrdinaryPlay()) return;
            // Sprint 17 (S17-5): the readout is a box without controls, so it is built and drawn on the repaint only, not
            // again for the layout and input events of the same frame.
            if (Event.current != null && Event.current.type != EventType.Repaint) return;
            // Sprint 17 continuation (R42): the readout allocates nothing while its text is unchanged. The line list is reused,
            // each flyer's line is kept while its name, height and keys are, and the text is joined only when a line changed.
            List<string> lines = readoutLines;
            lines.Clear();
            if (FlySpell.MassRequested)
            {
                string recipients = MassFlyArea.Preview();
                if (recipients != null) lines.Add(recipients);
            }
            var selected = keyHints ? Game.Instance?.UI?.SelectionManager?.SelectedUnits : null;
            for (int i = 0; selected != null && i < selected.Count; i++)
            {
                UnitEntityData unit = selected[i];
                if (unit == null) continue;
                float? altitude = FlightApi.OwnedAltitude(unit);
                // The mouse gesture is named in the line of the character it would aim for, and while aiming the readout
                // says how to finish or cancel. (These hints were drawn above the game's bar and lay across its
                // turn-based movement and action bar: owner review of Sprint 06.)
                if (altitude.HasValue) lines.Add(FlyerLine(unit, altitude.Value, keyHints && FlightAim.DestinationMode && FlightAim.AimsFor(unit) ? 0 : FlightAim.AimsFor(unit) ? 1 : 2));
            }

            if (keyHints && FlightAim.AwaitingRoute)
            {
                lines.Add(AimGesture.HintWaiting);
            }
            else if (keyHints && FlightAim.DestinationDecision && !FlightAim.DestinationExplicit)
            {
                lines.Add("Check the current price · Click to fly · Esc to cancel");
            }
            else if (keyHints && FlightAim.DestinationMode && FlightAim.Aiming)
            {
                lines.Add(FlightAim.DestinationExplicit ? "Click or Enter to fly · Esc to cancel" : "Click to fly · Ctrl + mouse to set height");
            }
            else if (keyHints && FlightAim.Aiming)
            {
                lines.Add(AimGesture.Hint);
                lines.Add(AimGesture.HintConfirm);
            }

            // Under the maneuverability pilot: the acting flyer's end-of-turn risk, in every mode (panel hidden, controller
            // overlay closed or open), so the decision is visible during normal play (owner review of S07).
            string pilotLine = FlightPilot.ReadoutLine(Game.Instance?.TurnBasedCombatController?.CurrentTurn?.Unit);
            if (pilotLine != null) lines.Add(pilotLine);

            // On a controller with flight mode closed: one line that says who can fly and how to open flight mode. It
            // replaces the panel that used to stay on screen in the game's gamepad mode (owner review of Sprint 06).
            string closedHint = keyHints ? null : GamepadFlightInput.ClosedHint();
            if (closedHint != null) lines.Add(closedHint);
            if (!keyHints && GamepadFlightInput.DestinationLayer)
            {
                lines.Add(FlightPanel.PadStatus);
                lines.Add("Left stick aim · D-pad up/down height · Right stick camera");
                lines.Add(FlightAim.PadHint(GamepadFlightInput.Style));
                lines.Add(FlightPanel.PadLanding);
            }
            if (message != null && Time.realtimeSinceStartup < messageUntil) lines.Add(message);
            if (lines.Count == 0)
            {
                LastDrawnLines = NoLines;
                readoutLinesText = null;
                shownLines.Clear();
                return;
            }

            if (!SameLines(lines, shownLines))
            {
                ReadoutJoins++;
                joinedText = string.Join("\n", lines.ToArray());
                shownLines.Clear();
                shownLines.AddRange(lines);
            }
            string text = joinedText;
            // Lines of different lengths (a flyer's line, the aim's two hints, a message) read as a list from the left.
            if (readoutStyle == null) readoutStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, wordWrap = false, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 3, 3) };
            GUIStyle style = readoutStyle;
            // Under the pilot, long lines (a roll and its result) wrap within half the screen rather than run off it, while
            // the panel is hidden (so they never grow down into it); otherwise the readout is as in 0.1.2.
            float widest = Mathf.Max(240f, Screen.width * 0.5f);
            bool mayWrap = (FlightApi.PilotEnabled && !FlightPanel.Visible) || GamepadFlightInput.DestinationLayer;
            // Sprint 17 (S17-5): the style is made once and the box measured only when its text or wrapping changes; a
            // hovering flyer's unchanged readout otherwise allocated a style and two measurements on every GUI call.
            if (!string.Equals(text, readoutText, StringComparison.Ordinal) || mayWrap != readoutMayWrap || widest != readoutWidest)
            {
                readoutContent.text = text;
                style.wordWrap = false;
                Vector2 measured = style.CalcSize(readoutContent);
                readoutWrapped = mayWrap && measured.x > widest;
                if (readoutWrapped)
                {
                    style.wordWrap = true;
                    measured = new Vector2(widest, style.CalcHeight(readoutContent, widest));
                }
                readoutText = text;
                readoutMayWrap = mayWrap;
                readoutWidest = widest;
                readoutSize = measured;
            }
            style.wordWrap = readoutWrapped;
            Vector2 size = readoutSize;
            // With mouse and keyboard the readout sits at the left edge. The game's controller interface has the party's
            // portraits there (a column about a sixth of the screen's height wide), so in its gamepad mode the readout
            // starts to the right of them, where the flight panel also opens (run 20261210T054846Z drew the line across
            // the portraits).
            // Wherever the controller interface is up (also before its input layers have loaded), and never so far right
            // that the box leaves the screen.
            bool controllerInterface = !keyHints || (Game.Instance != null && Game.Instance.IsControllerGamepad);
            float left = controllerInterface ? Mathf.Max(12f, Screen.height * GamepadReadoutLeft) : 12f;
            left = Mathf.Max(12f, Mathf.Min(left, Screen.width - (size.x + 16f) - 12f));
            var box = new Rect(left, 120f, size.x + 16f, size.y + 8f);
            GUI.Box(box, text, style);
            LastDrawnLeft = left;
            if (LastDrawnRect == null) LastDrawnRect = new float[4];
            LastDrawnRect[0] = box.x; LastDrawnRect[1] = box.y; LastDrawnRect[2] = box.width; LastDrawnRect[3] = box.height;
            if (!ReferenceEquals(readoutLinesText, readoutText)) { LastDrawnLines = lines.ToArray(); readoutLinesText = readoutText; }
            LastDrawnFrame = Time.frameCount;
        }

        private static readonly string[] NoLines = new string[0];
        private static readonly List<string> readoutLines = new List<string>();
        private static readonly List<string> shownLines = new List<string>();
        private static string joinedText;

        private sealed class KeptLine
        {
            public string Name;
            public float Altitude;
            public int Keys;
            public string Line;
        }

        private static readonly Dictionary<string, KeptLine> keptLines = new Dictionary<string, KeptLine>(StringComparer.Ordinal);

        // A flyer's line, made again only when its name, height or keys changed (keys: 0 while aiming destinations for it,
        // 1 when the mouse would aim for it, 2 otherwise).
        private static string FlyerLine(UnitEntityData unit, float altitude, int keys)
        {
            string name = unit.CharacterName;
            if (!keptLines.TryGetValue(unit.UniqueId, out KeptLine kept))
            {
                if (keptLines.Count > 64) keptLines.Clear();
                keptLines[unit.UniqueId] = kept = new KeptLine();
            }
            if (kept.Line == null || !ReferenceEquals(kept.Name, name) || kept.Altitude != altitude || kept.Keys != keys)
            {
                string before = kept.Line;
                kept.Line = name + " flying at " + altitude.ToString("0.00") + " m  " + (keys == 0
                    ? "(PgUp/PgDn preview · Ctrl + mouse height · End land)" : AimGesture.ReadoutKeys(keys == 1));
                if (string.Equals(before, kept.Line, StringComparison.Ordinal)) ReadoutUnchangedBuilds++;
                kept.Name = name;
                kept.Altitude = altitude;
                kept.Keys = keys;
            }
            return kept.Line;
        }

        private static bool SameLines(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!ReferenceEquals(a[i], b[i]) && !string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
            return true;
        }

        private static GUIStyle readoutStyle;
        private static readonly GUIContent readoutContent = new GUIContent();
        private static string readoutText, readoutLinesText;
        private static bool readoutMayWrap, readoutWrapped;
        private static float readoutWidest;
        private static Vector2 readoutSize;

        /// <summary>Where the readout starts in the game's gamepad mode, as a fraction of the screen's height from the left edge.</summary>
        internal const float GamepadReadoutLeft = 0.19f;

        /// <summary>The left edge the readout was last drawn at, in pixels (diagnostics for native tests).</summary>
        internal static float LastDrawnLeft { get; private set; }

        /// <summary>Where the readout was last drawn (x, y, width, height in pixels from the top left) and on which frame.</summary>
        internal static float[] LastDrawnRect { get; private set; }

        internal static int LastDrawnFrame { get; private set; } = -1;

        // Lab diagnostics for the readout's allocation rule (Q3): text joins, and lines built again with the same text.
        internal static int ReadoutJoins { get; private set; }
        internal static int ReadoutUnchangedBuilds { get; set; }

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
        internal static bool TextFieldFocused()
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
        /// The wording and the figures are Core's (<see cref="FlightPanelText.KeyMessage"/>): the order's own receipt,
        /// never a reading of the unit afterwards (owner review of Sprint 06).
        /// </summary>
        internal static string DescribeWithSpent(ControlResult result) => FlightPanelText.KeyMessage(result);

        internal static string Describe(ControlResult result) => FlightPanelText.Describe(result);

        /// <summary>The message the display shows now, or null once it has expired.</summary>
        internal static string CurrentMessage => message != null && Time.realtimeSinceStartup < messageUntil ? message : null;

        /// <summary>Shows a message to the player on the flight display (for example why an attack was refused).</summary>
        internal static void ShowMessage(string text) => Show(text);

        internal static void ClearFeedback()
        {
            keyLines = null;
            message = pinned = pinnedRoll = null;
            messageUntil = pinnedUntil = 0;
            messageFrame = -10;
        }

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
            keyLines?.Add(text);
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

        // A pilot roll kept on screen for its time: later messages go under it (owner review of candidate 2).
        private static string pinned;
        private static float pinnedUntil;

        // The roll itself ("Fly d20 … success" or "… failure"): a message that already carries it does not get it again,
        // however the rest is worded (owner review of candidate 3: a key or panel climb printed the die twice).
        private static string pinnedRoll;

        internal static void Pin(string text)
        {
            pinned = text;
            pinnedRoll = RollOf(text);
            pinnedUntil = Time.realtimeSinceStartup + MessageSeconds;
        }

        internal static string RollOf(string text) => FlyCheckText.RollOf(text);

        private static void Show(string text)
        {
            keyLines = null;
            // The log gets each message once: the pinned roll above it is display only (it was logged when rolled).
            string logged = text;
            if (pinned != null && Time.realtimeSinceStartup < pinnedUntil && text != null && !text.Contains(pinned) && (pinnedRoll == null || !text.Contains(pinnedRoll)))
                text = pinned + "\n" + text;
            message = text;
            messageFrame = Time.frameCount;
            messageUntil = Time.realtimeSinceStartup + MessageSeconds;
            if (logged != null) Main.Log(logged.Replace("\n", "; "));
        }
    }
}
