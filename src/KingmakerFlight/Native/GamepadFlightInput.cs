using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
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
        /// <summary>
        /// The game action held to open flight mode. Every game action is bound in ordinary play (probe
        /// 20261208T044921Z: the base layer binds RT, LT and Options, the in-game layer the other seventeen), but the
        /// in-game layer binds D-pad right only on its release. Flight opens on a hold of <see cref="OpenHoldSeconds"/>,
        /// before the release, and pushes its own layer, which unbinds the in-game layer: the game never sees that
        /// release, while a short tap stays the game's.
        /// </summary>
        internal const RewiredActionType OpenAction = RewiredActionType.DPadRight;

        /// <summary>How long D-pad right is held to open flight mode.</summary>
        internal const float OpenHoldSeconds = 0.5f;

        /// <summary>How the open gesture is labelled on the player's controller.</summary>
        internal static string OpenName(PadStyle style) => "Hold D-pad right";

        /// <summary>
        /// When the current hold of the open button began (unscaled time): set only by a fresh press in ordinary play, and
        /// cleared whenever opening stops being possible (Codex gamepad round 2), so a hold begun under a game window or
        /// before the panel appeared never opens the mode.
        /// </summary>
        private static float? holdStarted;

        /// <summary>
        /// The player closed the mode while still holding the open button: Flight's layer stays until that release, which
        /// the game's in-game layer binds, so the release is never handed to the game (Codex gamepad round 2).
        /// </summary>
        private static bool releasePending;

        private static readonly KeyValuePair<PadButton, RewiredActionType>[] ModeButtons =
        {
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.DPadUp, RewiredActionType.DPadUp),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.DPadDown, RewiredActionType.DPadDown),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Confirm, RewiredActionType.Confirm),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Decline, RewiredActionType.Decline),
            new KeyValuePair<PadButton, RewiredActionType>(PadButton.Land, RewiredActionType.Func02),
        };

        internal static readonly GamepadFlightMode Mode = new GamepadFlightMode();

        internal static bool DestinationLayer => Mode.IsOpen && Available && FlightAim.DestinationMode
            && ReferenceEquals(GamePad.Instance.CurrentInputLayer, layer) && layer != null
            && Kingmaker.UI._ConsoleUI.RewiredCursorController.Instance != null && FlightAim.DestinationFlyer() != null;
        internal static int DestinationFrame { get; private set; } = -1;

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

        /// <summary>
        /// The readout's line while flight mode is closed in the game's gamepad mode (owner review of Sprint 06: the
        /// closed state's discoverability is this one line, never the panel): who the mode would open for and the gesture
        /// that opens it. Null when the gesture would do nothing now (not gamepad play, a game window has the input, the
        /// open button's release is still Flight's, nobody selected can fly), while the mode is open, and when the
        /// diagnostic panel is shown (its own hint line says the same).
        /// </summary>
        internal static string ClosedHint()
        {
            try
            {
                if (!Available || Mode.IsOpen || FlightPanel.Visible || !OrdinaryPlay()) return null;
                UnitEntityData candidate = FlightPanel.Candidate;
                return candidate == null ? null : GamepadHints.Closed(OpenName(Style), candidate.CharacterName, FlightApi.OwnedAltitude(candidate));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Reads the buttons once per frame (after the panel's refresh).</summary>
        internal static void Poll()
        {
            if (!Available)
            {
                // The game's gamepad input itself went away: nothing can report the release, so the layer leaves now and
                // is never stranded.
                Close("the game's gamepad mode went away");
                return;
            }

            // The selected character flight mode is, or would be, for: the mode needs no visible panel to open (owner
            // review of Sprint 06); the panel is the open mode's overlay.
            UnitEntityData candidate = FlightPanel.Candidate;
            if (candidate == null && !releasePending)
            {
                // A forced close (Pro S04-10-F1): the mode ends now (and its panel with it), but a hold of the open button
                // that is still down stays Flight's until it is released, so the game's release-only binding never receives it.
                Close("the panel went away", finishRelease: true);
                return;
            }

            // A layer whose removal failed earlier is removed again first, whatever the player's state (Codex gamepad round 4).
            if (!Mode.IsOpen && !releasePending && (layer != null || pushed != null))
            {
                Pop();
                return;
            }

            Rewired.Player player = GamePad.Instance.Player;
            if (player == null)
            {
                holdStarted = null;
                return;
            }

            // A pending release outlasts the panel (Codex gamepad round 3): the layer stays until the button is let go
            // while the game's gamepad input remains.
            if (releasePending)
            {
                // The open button's release is consumed by Flight's layer, then the input goes back to the game.
                if (player.GetButton((int)OpenAction)) return;
                releasePending = false;
                Pop();
                return;
            }

            if (!Mode.IsOpen)
            {
                // Only from ordinary play (the game's in-game layer, or its base layer, current): with a game window open its
                // own layer is current, and the press is its. A hold counts only from a fresh press seen in ordinary play.
                if (!OrdinaryPlay())
                {
                    holdStarted = null;
                    return;
                }

                if (player.GetButtonDown((int)OpenAction)) holdStarted = UnityEngine.Time.unscaledTime;
                if (!player.GetButton((int)OpenAction))
                {
                    holdStarted = null;
                    return;
                }

                if (holdStarted.HasValue && UnityEngine.Time.unscaledTime - holdStarted.Value >= OpenHoldSeconds)
                {
                    holdStarted = null;
                    Handle(PadButton.Open, "gamepad");
                }

                return;
            }

            if (candidate == null || candidate.UniqueId != openedFor)
            {
                // No command reaches the new character (the mode is closed); the open button's hold stays protected.
                Close("the panel's character changed", finishRelease: true);
                return;
            }

            if (!FlightPanel.Visible)
            {
                // An open mode whose panel is not shown (it could not be drawn) offers nothing: it closes.
                Close("the panel could not be shown", finishRelease: true);
                return;
            }

            // While open, Flight's layer is current. Anything else on top is a game window that opened meanwhile, whether
            // or not the game left ordinary play for it: the input is the window's, so the mode closes, and its panel and
            // plan go with it (review of the Sprint 06 corrections: the mode used to wait under the window, plan and all).
            if (!ReferenceEquals(GamePad.Instance.CurrentInputLayer, layer))
            {
                Close("a game window took the input", finishRelease: true);
                return;
            }

            // FlightAim consumes one complete sample after pending movement has ticked.
            // Do not also send its confirmation to the height panel.
            if (DestinationLayer)
            {
                DestinationFrame = UnityEngine.Time.frameCount;
                return;
            }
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
            // The panel would now be for another character (a new turn selected it, or the player did): the mode closes
            // before the press can act on that character, and the press is the game's.
            UnitEntityData candidate = FlightPanel.Candidate;
            if (Mode.IsOpen && (candidate == null || candidate.UniqueId != openedFor))
            {
                Close("the panel's character changed", finishRelease: true);
                Handled.Add(source + ": " + button + " -> None (mode closed: the panel's character changed)");
                return PanelAction.None;
            }

            bool wasOpen = Mode.IsOpen;
            PanelAction action = Mode.Press(button, candidate != null, FlightPanel.PlannedAltitude.HasValue, FlightPanel.ShownAirborne);
            switch (action)
            {
                case PanelAction.OpenMode:
                    Push(candidate);
                    // The full panel is the open mode's overlay: shown in the call that opened it. A mode whose panel
                    // cannot be shown closes at once (the hold that opened it keeps its release).
                    if (Mode.IsOpen)
                    {
                        FlightPanel.ShowNow();
                        if (!FlightPanel.Visible) Close("the panel could not be shown", finishRelease: true);
                    }

                    break;
                case PanelAction.CloseMode:
                    FlightAim.EndPadAim();
                    // Closed by the player: the panel goes in this call; if the open button is still held, its release
                    // stays Flight's.
                    FlightPanel.ModeClosed();
                    if (OpenButtonHeld()) releasePending = true;
                    else Pop();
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

        /// <summary>
        /// Ordinary play: the game's base layer current, or the first layer above it (the in-game layer the game pushes for
        /// play; probe 20261208T044921Z: InGameMainInputContext). A game window pushes its own layer above that.
        /// </summary>
        internal static bool OrdinaryPlay()
        {
            GamePad pad = GamePad.Instance;
            InputLayer current = pad.CurrentInputLayer;
            if (current == null) return false;
            if (ReferenceEquals(current, pad.BaseLayer)) return true;
            List<InputLayer> layers = pad.Layers;
            return layers != null && layers.Count > 0 && ReferenceEquals(current, layers[0]);
        }

        /// <summary>
        /// Closes flight mode, if open (the panel went away, Flight was disabled or unloaded), and gives the input back now.
        /// With <paramref name="finishRelease"/> (every forced close while the game's gamepad input remains: a disable, Codex
        /// gamepad round 5; panel loss, a change of character and unload, Pro S04-10-F1) a release the player is still
        /// holding stays protected: the mode and any pending hold end now, and Flight's layer leaves when the button is let
        /// go. Without it (the gamepad input or the host itself is gone) the layer leaves now.
        /// </summary>
        internal static void Close(string why, bool finishRelease = false)
        {
            holdStarted = null; // a hold begun before a disable never opens after it (Codex gamepad round 3)
            FlightAim.EndPadAim();
            bool wasOpen = Mode.Close();
            // The panel is the open mode's overlay: it goes in the call that closes the mode, whatever happens to the layer.
            if (wasOpen) FlightPanel.ModeClosed();
            if (finishRelease && (releasePending || wasOpen) && layer != null && OpenButtonHeld())
            {
                releasePending = true;
                Record(wasOpen, why);
                return;
            }

            releasePending = false;
            if (!wasOpen && layer == null && pushed == null) return;
            Pop();
            Record(wasOpen, why);
        }

        /// <summary>Recorded once, when the mode closes; retried removals are not receipts (Codex gamepad round 4).</summary>
        private static void Record(bool wasOpen, string why)
        {
            if (!wasOpen) return;
            Handled.Add("closed: " + why);
            if (Handled.Count > 128) Handled.RemoveAt(0);
        }

        private static bool OpenButtonHeld()
        {
            try { return GamePad.HasInstance && GamePad.Instance.Player != null && GamePad.Instance.Player.GetButton((int)OpenAction); }
            catch (Exception) { return false; }
        }

        private static void Push(UnitEntityData candidate)
        {
            if (layer != null || pushed != null) return;
            // The character is fixed before the push (Codex gamepad round 2, low): a hook in the push that changes the
            // selected flyer closes the mode instead of retargeting it.
            string target = candidate?.UniqueId;
            bool failed = false;
            pushing = true;
            try
            {
                // The layer is kept from creation until its absence from the stack is confirmed (Codex gamepad round 5): a
                // push that inserts it and then throws leaves it known, retried and counted by LayerHeld.
                layer = new InputLayer { ContextName = "KingmakerFlight" };
                pushed = GamePad.Instance.PushLayer(layer);
            }
            catch (Exception exception)
            {
                Main.Log("Gamepad flight mode could not take the input: " + exception.Message);
                failed = true;
            }
            finally
            {
                pushing = false;
            }

            if (failed)
            {
                // A push that inserted the layer and then threw (a hook in it may have asked an unload, which left a held
                // release pending): the mode ends, and the hold that opened it keeps its release, as in every forced close
                // (Codex round 2 of the rereview corrections). Without gamepad input the layer leaves at once.
                Close("the push failed", finishRelease: true);
                return;
            }

            openedFor = target;
            // A hook in the push that disabled Flight, closed the mode or changed the character (Codex gamepad round 5, low):
            // the mode ends now. The hold that opened it is still down, so its release stays Flight's, as in every forced
            // close (Codex review of the rereview corrections: a plain close here undid a pending release a hook's refused
            // unload had set); without gamepad input the layer leaves at once.
            if (!FlightApi.Active || !Mode.IsOpen || target == null || FlightPanel.Candidate?.UniqueId != target)
                Close("the mode could not stay open after its push", finishRelease: true);
        }

        /// <summary>
        /// Flight's layer is, or may be, on the game's stack: created and not yet confirmed gone (a removal failed and is
        /// being retried), or a push under way (a hook in the push may unload; Codex gamepad rounds 4 and 5).
        /// </summary>
        internal static bool LayerHeld => layer != null || pushed != null || pushing;

        private static bool pushing;

        private static bool popping;

        /// <summary>
        /// Removes Flight's layer from the game's stack. The layer and its handle are kept until the stack no longer holds
        /// the layer (Codex gamepad rounds 2 and 5): a failed removal is retried on later frames.
        /// </summary>
        private static void Pop()
        {
            openedFor = null;
            // A hook in the removal calling Close again waits for this one; a removal asked during the push (Codex gamepad round
            // 6, low) waits for the push to return, which then removes the layer it inserted.
            if ((layer == null && pushed == null) || popping || pushing) return;
            popping = true;
            try { PopOnce(); }
            finally { popping = false; }
        }

        private static void PopOnce()
        {
            bool removed;
            try
            {
                if (!GamePad.HasInstance || layer == null)
                {
                    removed = true;
                }
                else
                {
                    if (GamePad.Instance.Layers.Contains(layer)) GamePad.Instance.PopLayer(layer);
                    if (GamePad.Instance.Layers.Contains(layer)) pushed?.Dispose();
                    removed = !GamePad.Instance.Layers.Contains(layer);
                }
            }
            catch (Exception exception)
            {
                Main.Log("Gamepad flight mode could not return the input (retried): " + exception.Message);
                return;
            }

            if (!removed)
            {
                Main.Log("Gamepad flight mode's layer is still on the game's stack (retried)");
                return;
            }

            pushed = null;
            layer = null;
        }
    }
}
