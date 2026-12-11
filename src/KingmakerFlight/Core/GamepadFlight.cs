using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>The gamepad buttons the flight controls use, by their role in the game's own gamepad actions.</summary>
    public enum PadButton
    {
        /// <summary>Opens (and closes) flight mode from ordinary play.</summary>
        Open,
        DPadUp,
        DPadDown,

        /// <summary>The game's confirm button (A on Xbox, Cross on PlayStation).</summary>
        Confirm,

        /// <summary>The game's decline button (B, Circle).</summary>
        Decline,

        /// <summary>The game's second function button (Y, Triangle).</summary>
        Land,
    }

    /// <summary>What a gamepad press asks the flight panel to do.</summary>
    public enum PanelAction
    {
        None,
        OpenMode,
        CloseMode,
        Raise,
        Lower,
        Confirm,
        Cancel,
        Land,
    }

    /// <summary>
    /// Gamepad flight mode (Sprint 04): the flight panel's actions on a gamepad, without the keyboard or the mouse. In
    /// ordinary play one button opens flight mode for the selected character that can fly (the panel is not shown until
    /// the mode is open: Sprint 06); while it is open the panel is shown, the D-pad chooses
    /// a height, Confirm carries the plan out, Decline cancels a plan (or, with nothing planned, closes the mode), and the
    /// Land button lands. Closing the mode returns every button to the game, so destinations are chosen with the game's
    /// own gamepad controls. Pure logic: the native adapter binds these buttons through the game's input layers.
    /// </summary>
    public sealed class GamepadFlightMode
    {
        /// <summary>Flight mode is open: the flight buttons belong to the panel.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>
        /// The panel action for a press. <paramref name="flyerSelected"/>: a selected character can fly (the one the
        /// mode opens for, and the panel then shows); <paramref name="planPending"/>: a height is planned;
        /// <paramref name="airborne"/>: the character is flying.
        /// </summary>
        public PanelAction Press(PadButton button, bool flyerSelected, bool planPending, bool airborne)
        {
            if (!flyerSelected)
            {
                // Nobody selected can fly any more (selection, mode, Wings): the mode closes and the press is the game's.
                bool wasOpen = IsOpen;
                IsOpen = false;
                return wasOpen ? PanelAction.CloseMode : PanelAction.None;
            }

            if (!IsOpen)
            {
                if (button != PadButton.Open) return PanelAction.None;
                IsOpen = true;
                return PanelAction.OpenMode;
            }

            switch (button)
            {
                case PadButton.Open:
                    IsOpen = false;
                    return PanelAction.CloseMode;
                case PadButton.DPadUp:
                    return PanelAction.Raise;
                case PadButton.DPadDown:
                    return PanelAction.Lower;
                case PadButton.Confirm:
                    return planPending ? PanelAction.Confirm : PanelAction.None;
                case PadButton.Decline:
                    if (planPending) return PanelAction.Cancel;
                    IsOpen = false;
                    return PanelAction.CloseMode;
                case PadButton.Land:
                    return airborne ? PanelAction.Land : PanelAction.None;
                default:
                    return PanelAction.None;
            }
        }

        /// <summary>Closes the mode (the panel was hidden, or Flight was disabled). Returns whether it was open.</summary>
        public bool Close()
        {
            bool was = IsOpen;
            IsOpen = false;
            return was;
        }
    }

    /// <summary>The gamepad's button names as the player's controller labels them.</summary>
    public enum PadStyle
    {
        Xbox,
        PlayStation,
        Switch,
    }

    /// <summary>The flight panel's gamepad hints (no game types).</summary>
    public static class GamepadHints
    {
        private static readonly Dictionary<PadStyle, Dictionary<PadButton, string>> Names = new Dictionary<PadStyle, Dictionary<PadButton, string>>
        {
            [PadStyle.Xbox] = new Dictionary<PadButton, string> { [PadButton.Confirm] = "A", [PadButton.Decline] = "B", [PadButton.Land] = "Y", [PadButton.DPadUp] = "D-pad up", [PadButton.DPadDown] = "D-pad down" },
            [PadStyle.PlayStation] = new Dictionary<PadButton, string> { [PadButton.Confirm] = "Cross", [PadButton.Decline] = "Circle", [PadButton.Land] = "Triangle", [PadButton.DPadUp] = "D-pad up", [PadButton.DPadDown] = "D-pad down" },
            [PadStyle.Switch] = new Dictionary<PadButton, string> { [PadButton.Confirm] = "B", [PadButton.Decline] = "A", [PadButton.Land] = "X", [PadButton.DPadUp] = "D-pad up", [PadButton.DPadDown] = "D-pad down" },
        };

        /// <summary>A button's label for this pad; <paramref name="openName"/> names the button that opens flight mode.</summary>
        public static string Name(PadStyle style, PadButton button, string openName) =>
            button == PadButton.Open ? openName : Names[style][button];

        /// <summary>
        /// The hint line for the panel: closed, how to open flight mode; open, what each button does now (only the
        /// buttons that do something).
        /// </summary>
        public static string Line(PadStyle style, string openName, bool open, bool planPending, bool airborne)
        {
            if (!open) return openName + ": flight controls";
            var parts = new List<string> { Name(style, PadButton.DPadUp, openName) + "/down: height" };
            if (planPending) parts.Add(Name(style, PadButton.Confirm, openName) + ": confirm");
            parts.Add(Name(style, PadButton.Decline, openName) + (planPending ? ": cancel" : ": close"));
            if (airborne) parts.Add(Name(style, PadButton.Land, openName) + ": land");
            return string.Join("   ", parts.ToArray());
        }

        /// <summary>
        /// The one line shown on a controller while flight mode is closed (in Flight's readout, never the panel): who the
        /// mode would open for, the height if flying, and the gesture that opens it. <paramref name="openName"/> is the
        /// gesture as the player's controller labels it ("Hold D-pad right").
        /// </summary>
        public static string Closed(string openName, string characterName, float? altitude) =>
            altitude.HasValue
                ? characterName + " flying at " + altitude.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m  (" + openName + " for Flight)"
                : characterName + ": " + openName + " for Flight";
    }
}
