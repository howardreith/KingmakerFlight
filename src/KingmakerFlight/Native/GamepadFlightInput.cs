using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The flight panel on a gamepad, in the game's own gamepad mode (Game.IsControllerGamepad), with no keyboard or mouse:
    /// <list type="bullet">
    /// <item>In ordinary play (the game's base input layer current, so no game window is open) and with the panel showing a
    /// character that can fly, the open button opens flight mode.</item>
    /// <item>Flight mode pushes Flight's own input layer onto the game's layer stack, as the game's own windows do, so the
    /// game's bindings stand aside while it is open. The D-pad chooses a height, Confirm carries the plan out, Decline
    /// cancels it (or, with nothing planned, closes the mode), and the land button lands. Every action is the panel's own
    /// (<see cref="FlightPanel"/>), so it is revalidated and decided exactly as a mouse click on the panel is.</item>
    /// <item>Closing the mode pops the layer and every button is the game's again: destinations are chosen with the game's
    /// own gamepad controls.</item>
    /// </list>
    /// The buttons are read from the game's Rewired player by the game's own action ids (<see cref="RewiredActionType"/>),
    /// so they follow the player's controller and the game's mapping.
    /// </summary>
    internal static class GamepadFlightInput
    {
        /// <summary>The game action that opens flight mode: one the game's gameplay layer does not bind.</summary>
        internal const RewiredActionType OpenAction = RewiredActionType.RightStickButton;

        /// <summary>How the open button is labelled on the player's controller.</summary>
        internal static string OpenName(PadStyle style) => style == PadStyle.PlayStation ? "R3" : "RS";

        private static readonly KeyValuePair<PadButton, RewiredActionType>[] ModeButtons =
        {
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Open, OpenAction),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.DPadUp, RewiredActionType.DPadUp),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.DPadDown, RewiredActionType.DPadDown),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Confirm, RewiredActionType.Confirm),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Decline, RewiredActionType.Decline),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Land, RewiredActionType.Func02),
        };

        internal static readonly GamepadFlightMode Mode = new GamepadFlightMode();

        private static InputLayer layer;
        private static IDisposable pushed;

        /// <summary>The character the mode was opened for: it acts on that character only (Codex gamepad round 1).</summary>
        private static string openedFor;

        /// <summary>Gamepad presses handled, oldest first: source, button, panel action (diagnostics for native tests).</summary>
        internal static readonly List<string> Handled = new List<string>();

        /// <summary>
        /// The game is in its gamepad mode with its gamepad input layers loaded. A runtime switch to gamepad mode loads no
        /// layer until an area loads (run 20261208T034015Z); until then the game itself has no gamepad play.
        /// </summary>
        internal static bool Available
        {
            get
            {
                try { return Game.Instance != null && Game.Instance.IsControllerGamepad && GamePad.HasInstance && GamePad.Instance.BaseLayer != null; }
                catch (Exception) { return false; }
            }
        }

        /// <summary>The controller's button style, from the game's console type.</summary>
        internal static PadStyle Style
        {
            get
            {
                try
                {
                    ConsoleType type = GamePad.Instance.Type;
                    return type == ConsoleType.Ps4 ? PadStyle.PlayStation : type == ConsoleType.Switch ? PadStyle.Switch : PadStyle.Xbox;
                }
                catch (Exception)
                {
                    return PadStyle.Xbox;
                }
            }
        }

        /// <summary>The panel's gamepad hint line, or null when the game is not in gamepad mode.</summary>
        internal static string Hint(bool planPending, bool airborne) =>
            Available ? GamepadHints.Line(Style, OpenName(Style), Mode.IsOpen, planPending, airborne) : null;

        /// <summary>Reads the buttons once per frame (after the panel's refresh).</summary>
        internal static void Poll()
        {
            if (!Available || !FlightPanel.Visible)
            {
                Close("the panel or the game's gamepad mode went away");
                return;
            }

            Rewired.Player player = GamePad.Instance.Player;
            if (player == null) return;
            if (!Mode.IsOpen)
            {
                // Only from ordinary play: with a game window open its own layer is current, and the press is its.
                if (!ReferenceEquals(GamePad.Instance.CurrentInputLayer, GamePad.Instance.BaseLayer)) return;
                if (player.GetButtonDown((int)OpenAction)) Handle(PadButton.Open, "gamepad");
                return;
            }

            if (FlightPanel.Unit == null || FlightPanel.Unit.UniqueId != openedFor)
            {
                Close("the panel's character changed");
                return;
            }

            // While open, Flight's layer is current; anything else on top (a game window opened meanwhile) has the input.
            if (!ReferenceEquals(GamePad.Instance.CurrentInputLayer, layer)) return;
            foreach (KeyValuePair<PadButton, RewiredActionType> button in ModeButtons)
            {
                if (!player.GetButtonDown((int)button.Value)) continue;
                Handle(button.Key, "gamepad");
                if (!Mode.IsOpen) return;
            }
        }

        /// <summary>
        /// One press, from the gamepad (<see cref="Poll"/>) or from a test's direct exercise (source "api"): the mode decides
        /// the panel action and the panel carries it out.
        /// </summary>
        internal static PanelAction Handle(PadButton button, string source)
        {
            // The panel now shows another character (a new turn selected it, or the player did): the mode closes before
            // the press can act on that character, and the press is the game's.
            if (Mode.IsOpen && (FlightPanel.Unit == null || FlightPanel.Unit.UniqueId != openedFor))
            {
                Close("the panel's character changed");
                Handled.Add(source + ": " + button + " -> None (mode closed: the panel's character changed)");
                return PanelAction.None;
            }

            bool wasOpen = Mode.IsOpen;
            PanelAction action = Mode.Press(button, FlightPanel.Visible, FlightPanel.PlannedAltitude.HasValue, FlightPanel.ShownAirborne);
            switch (action)
            {
                case PanelAction.OpenMode:
                    Push();
                    break;
                case PanelAction.CloseMode:
                    Pop();
                    break;
                case PanelAction.Raise:
                    FlightPanel.Raise();
                    break;
                case PanelAction.Lower:
                    FlightPanel.Lower();
                    break;
                case PanelAction.Confirm:
                    FlightPanel.Confirm();
                    break;
                case PanelAction.Cancel:
                    FlightPanel.Cancel();
                    break;
                case PanelAction.Land:
                    FlightPanel.Land();
                    break;
            }

            Handled.Add(source + ": " + button + " -> " + action + (wasOpen != Mode.IsOpen ? (Mode.IsOpen ? " (mode open)" : " (mode closed)") : ""));
            if (Handled.Count > 128) Handled.RemoveAt(0);
            return action;
        }

        /// <summary>Closes flight mode, if open (the panel went away, Flight was disabled or unloaded).</summary>
        internal static void Close(string why)
        {
            if (!Mode.Close() && pushed == null) return;
            Pop();
            Handled.Add("closed: " + why);
        }

        private static void Push()
        {
            if (pushed != null) return;
            try
            {
                layer = new InputLayer { ContextName = "KingmakerFlight" };
                pushed = GamePad.Instance.PushLayer(layer);
                openedFor = FlightPanel.Unit?.UniqueId;
            }
            catch (Exception exception)
            {
                Main.Log("Gamepad flight mode could not take the input: " + exception.Message);
                Mode.Close();
                pushed = null;
                layer = null;
            }
        }

        private static void Pop()
        {
            IDisposable handle = pushed;
            pushed = null;
            openedFor = null;
            InputLayer popped = layer;
            layer = null;
            if (handle == null) return;
            try
            {
                if (GamePad.HasInstance && popped != null && GamePad.Instance.Layers.Contains(popped)) GamePad.Instance.PopLayer(popped);
                else handle.Dispose();
            }
            catch (Exception exception)
            {
                Main.Log("Gamepad flight mode could not return the input: " + exception.Message);
            }
        }
    }
}
