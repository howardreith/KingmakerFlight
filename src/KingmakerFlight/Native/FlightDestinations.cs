using System;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        internal static bool DestinationMode => Main.Settings.DestinationControls && DestinationBindings.Ready;
        internal static bool DestinationExplicit => aim?.Destination?.Explicit == true;
        private static long nextDestinationGeneration;
        private static bool needNeutral;
        private static bool waitForIntent;
        private static Vector2 recoveryPointer;
        private static int enterOwnedFrame = -1, escapeOwnedFrame = -1, mouseOwnedFrame = -1;
        private static bool enterOwned, escapeOwned, mouseOwned;

        internal static UnitEntityData DestinationFlyer()
        {
            var selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits;
            if (selected == null || selected.Count != 1) return null;
            UnitEntityData unit = selected[0];
            if (!FlightInput.PartyControllable(unit) || !FlightPilot.PlayerDirected(unit) || !FlightApi.IsHeldAirborne(unit)) return null;
            string source = FlightApi.SourcedFlightOf(unit);
            return source != null && FlightSourceRegistry.IsActive(unit, source) ? unit : null;
        }

        private static bool DestinationContext(AimInput input) =>
            DestinationMode && Ready && FlightApi.Active && input.Focused && !GamepadMode() && PointerModeDefault()
            && FlightInput.InOrdinaryPlay() && !FlightInput.TextFieldFocused() && !ModManagerWindowOpen();

        private static bool MatchesDestination(UnitEntityData unit) =>
            aim?.Destination != null && ReferenceEquals(unit, aim.Unit) && aim.Destination.Matches(FlightApi.FlightSerialOf(unit), FlightApi.SourcedFlightOf(unit), CurrentTurn())
            && FlightInput.CurrentCombatMode() == aim.Mode;

        private static void ReadDestinationInput(ref AimInput input)
        {
            input.Focused = Application.isFocused;
            input.EnterDown = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            input.EnterHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
            input.EscapeHeld = Input.GetKey(KeyCode.Escape);
            input.PageSteps = Input.GetKeyDown(FlightInput.AscendKey) ? 1 : Input.GetKeyDown(FlightInput.DescendKey) ? -1 : 0;
            input.PageHeld = Input.GetKey(FlightInput.AscendKey) || Input.GetKey(FlightInput.DescendKey);
            input.Shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            input.OtherClick = Input.GetMouseButtonDown(1);
            input.WheelSteps = Mathf.RoundToInt(Input.mouseScrollDelta.y);
            input.Ground = null;
            if (!input.OverUi && DestinationContext(input) && DestinationFlyer() != null && Game.Instance?.ClickEventsController != null && Game.GetCamera() != null)
            {
                Game.Instance.ClickEventsController.SelectClickObject(input.Pointer, out var hit, out var at, out var handler);
                if (handler is ClickGroundHandler) input.Ground = at;
            }
        }

        // Keep a consumed edge through the release frame, regardless of whether the game's tick or Flight's runs first.
        private static void UpdateOwned(ref bool owned, ref int frame, bool held)
        {
            if (!owned) return;
            frame = Time.frameCount;
            if (!held) owned = false;
        }

        private static bool HasInjectedFrame => injected.HasValue || Time.frameCount - lastInjectedFrame <= 1;

        internal static bool OwnsDestinationKey(KeyCode key)
        {
            if (key != KeyCode.Escape && key != KeyCode.Return && key != KeyCode.KeypadEnter) return false;
            bool escape = key == KeyCode.Escape;
            if (escape ? escapeOwned || escapeOwnedFrame == Time.frameCount : enterOwned || enterOwnedFrame == Time.frameCount) return true;
            if (!DestinationMode || (!HasInjectedFrame && !Input.GetKeyDown(key))) return false;
            AimInput input = Peek();
            if (!(escape ? input.CancelPressed : input.EnterDown) || !DestinationContext(input) || needNeutral
                || !MatchesDestination(DestinationFlyer())) return false;
            return escape ? aim.Destination.OwnsCancel(aim.CommitRequested) : aim.Destination.Explicit;
        }

        internal static bool OwnsDestinationSubmit() => OwnsDestinationKey(KeyCode.Return) || OwnsDestinationKey(KeyCode.KeypadEnter) || OwnsDestinationKey(KeyCode.Escape);

        internal static bool OwnsDestinationWheel()
        {
            if (!DestinationMode || (!HasInjectedFrame && Input.mouseScrollDelta.y == 0f)) return false;
            var input = Peek();
            return !needNeutral && DestinationPlan.HeightWheel(input.ModifierHeld, input.WheelSteps, input.Ground.HasValue, input.OverUi, input.Shift)
                && DestinationContext(input) && DestinationFlyer() != null;
        }

        private static bool DestinationCapturesMouse()
        {
            if (mouseOwned || mouseOwnedFrame == Time.frameCount) return true;
            if (!HasInjectedFrame && !Input.GetMouseButtonDown(0)) return false;
            AimInput input = Peek();
            return input.ConfirmPressed && DestinationPlan.WorldMove(input.Ground.HasValue, input.OverUi, input.Shift, NativeStepSelected())
                && DestinationContext(input) && DestinationFlyer() != null;
        }

        private static bool NativeStepSelected() => Game.Instance?.TurnBasedCombatController?.CurrentTurn?.EnabledFiveFootStep == true;

        internal static void ChangeDestinationMode()
        {
            Clear(null);
            ResetDestinationInput();
            lastModifier = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            heldAfterConfirm = admitted = false;
        }

        private static void ResetDestinationInput()
        {
            needNeutral = true;
            waitForIntent = false;
            mouseOwned = enterOwned = escapeOwned = false;
            mouseOwnedFrame = enterOwnedFrame = escapeOwnedFrame = -1;
        }

        private static bool GestureHeld(AimInput input) =>
            input.ModifierHeld || input.ConfirmHeld || input.EnterHeld || input.EscapeHeld || input.PageHeld;

        private static void RecoverDestination(AimInput input)
        {
            needNeutral = GestureHeld(input);
            waitForIntent = true;
            recoveryPointer = input.Pointer;
            Clear(null);
        }

        // Supplies only the endpoint, height and confirmation to the existing aim/approval pipeline.
        private static bool PrepareDestination(ref AimInput input)
        {
            bool repeatMouse = mouseOwned && input.ConfirmPressed, repeatEnter = enterOwned && input.EnterDown;
            UpdateOwned(ref mouseOwned, ref mouseOwnedFrame, input.ConfirmHeld || input.ConfirmPressed);
            UpdateOwned(ref enterOwned, ref enterOwnedFrame, input.EnterHeld || input.EnterDown);
            UpdateOwned(ref escapeOwned, ref escapeOwnedFrame, input.EscapeHeld || input.CancelPressed);
            if (repeatMouse) input.ConfirmPressed = false;
            if (repeatEnter) input.EnterDown = false;
            UnitEntityData flyer = DestinationContext(input) ? DestinationFlyer() : null;
            bool movementClick = flyer != null && input.ConfirmPressed
                && DestinationPlan.WorldMove(input.Ground.HasValue, input.OverUi, input.Shift, NativeStepSelected());
            if (movementClick) { mouseOwned = true; mouseOwnedFrame = Time.frameCount; }
            if (flyer == null || (aim != null && !MatchesDestination(flyer)))
            {
                RecoverDestination(input);
                return false;
            }
            if (needNeutral)
            {
                if (GestureHeld(input)) return false;
                needNeutral = false;
            }
            if (waitForIntent)
            {
                if (input.PageSteps == 0 && !(input.ModifierHeld && input.WheelSteps != 0) && !input.ConfirmPressed
                    && (recoveryPointer - input.Pointer).sqrMagnitude <= DestinationPlan.RetargetPixels * DestinationPlan.RetargetPixels) return false;
                waitForIntent = false;
            }
            if (input.Shift || input.OtherClick || (input.ConfirmPressed && !DestinationPlan.WorldMove(input.Ground.HasValue, input.OverUi, input.Shift, NativeStepSelected())))
            {
                Clear(null);
                return false;
            }

            bool world = !input.OverUi && input.Ground.HasValue;
            if (aim != null && input.CancelPressed && aim.Destination.OwnsCancel(aim.CommitRequested))
            {
                escapeOwned = true;
                escapeOwnedFrame = Time.frameCount;
                RecoverDestination(input);
                return false;
            }
            if (input.CancelPressed) { Clear(null); return false; }
            if (input.EnterDown && aim?.Destination?.Explicit == true) { enterOwned = true; enterOwnedFrame = Time.frameCount; }
            if (aim?.CommitRequested == true) return true;

            float height = FlightApi.OwnedAltitude(flyer).Value;
            DestinationPlan plan = aim?.Destination ?? new DestinationPlan(height, FlightApi.FlightSerialOf(flyer), FlightApi.SourcedFlightOf(flyer), CurrentTurn());
            bool wheel = DestinationPlan.HeightWheel(input.ModifierHeld, input.WheelSteps, input.Ground.HasValue, input.OverUi, input.Shift);
            int steps = input.PageSteps != 0 ? input.PageSteps : wheel ? input.WheelSteps : 0;
            bool startHere = plan.StartOverFlyer(input.PageSteps != 0);
            bool edit = steps != 0;
            bool track = plan.TrackPointer(world, input.Pointer.x, input.Pointer.y, edit);
            if (edit) plan.EditHeight(height, steps, Main.Limits);
            if (!world && !plan.Explicit) { Clear(null); return false; }

            Vector3? point = startHere ? flyer.Position - Vector3.up * height : world ? input.Ground : null;
            bool newColumn = aim == null || startHere || (track && point.HasValue && (aim.DestinationPoint - point.Value).To2D().magnitude > 0.02f);
            if (newColumn)
            {
                if (!point.HasValue) return false;
                Start(flyer, point.Value, input.Pointer.y, plan, startHere);
            }
            if (aim == null) return false;
            bool enter = input.EnterDown && plan.AcceptsEnter(aim.QuoteShown && aim.Quote.Allowed, edit || newColumn);
            if (edit) aim.QuoteShown = false;
            aim.Target = plan.Explicit ? plan.Height : height;
            input.ConfirmPressed = (input.ConfirmPressed && world) || enter;
            if (enter) input.OverUi = false; // Keyboard confirmation does not use the hovered UI element.
            return true;
        }
    }
}
