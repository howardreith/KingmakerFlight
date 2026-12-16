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
        internal static bool DestinationReady => DestinationPlan.Available(Ready, DestinationBindings.Ready);
        internal static bool DestinationMode => Main.Settings.DestinationControls && DestinationReady;
        internal static bool DestinationExplicit => aim?.Destination?.Explicit == true;
        private static long nextDestinationGeneration;
        private static bool needNeutral;
        private static bool waitForIntent;
        private static Vector2 recoveryPointer;
        private static readonly DestinationPress enterPress = new DestinationPress();
        private static readonly DestinationPress escapePress = new DestinationPress();
        private static readonly DestinationPress mousePress = new DestinationPress();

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
            DestinationMode && FlightApi.Active && input.Focused && !GamepadMode() && PointerModeDefault()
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
            input.WheelSteps = DestinationPlan.WheelSteps(Input.mouseScrollDelta.y);
            input.Ground = null;
            if (!input.OverUi && DestinationContext(input) && DestinationFlyer() != null)
                input.Ground = MovementGroundAt(input.Pointer);
        }

        // Ask the same controller that will dispatch the click. Unit and map-object handlers
        // keep the click even if a piece of walkable floor lies behind their collider.
        internal static Vector3? MovementGroundAt(Vector2 pointer)
        {
            if (Game.Instance?.ClickEventsController == null || Game.GetCamera() == null) return null;
            Game.Instance.ClickEventsController.SelectClickObject(pointer, out var hit, out var at, out var handler);
            return handler is ClickGroundHandler ? at : (Vector3?)null;
        }

        private static void ReadOwnedEdges(ref AimInput input)
        {
            int frame = Time.frameCount;
            input.ConfirmPressed = mousePress.FreshDown(frame, input.ConfirmPressed, input.ConfirmHeld);
            input.EnterDown = enterPress.FreshDown(frame, input.EnterDown, input.EnterHeld);
            input.CancelPressed = escapePress.FreshDown(frame, input.CancelPressed, input.EscapeHeld);
        }

        private static bool HasInjectedFrame => injected.HasValue || Time.frameCount - lastInjectedFrame <= 1;

        internal static bool OwnsDestinationKey(KeyCode key)
        {
            if (key != KeyCode.Escape && key != KeyCode.Return && key != KeyCode.KeypadEnter) return false;
            bool escape = key == KeyCode.Escape;
            if ((escape ? escapePress : enterPress).Owns(Time.frameCount)) return true;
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
            if (!HasInjectedFrame && !Input.GetMouseButtonDown(0)) return false;
            AimInput input = Peek();
            return input.ConfirmPressed && DestinationPlan.WorldMove(input.Ground.HasValue, input.OverUi, input.Shift, NativeStepSelected())
                && DestinationContext(input) && DestinationFlyer() != null;
        }

        private static bool NativeStepSelected() => Game.Instance?.TurnBasedCombatController?.CurrentTurn?.EnabledFiveFootStep == true;

        internal static void ChangeDestinationMode()
        {
            EndPadAim();
            Clear(null);
            // Changing the option invalidates the plan. An already-consumed physical key or button
            // stays ours through release even if the owner switches back to the legacy scheme.
            needNeutral = true;
            waitForIntent = false;
            lastModifier = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            heldAfterConfirm = admitted = false;
        }

        private static void ResetDestinationInput()
        {
            needNeutral = true;
            waitForIntent = false;
            mousePress.Reset();
            enterPress.Reset();
            escapePress.Reset();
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
            UnitEntityData flyer = DestinationContext(input) ? DestinationFlyer() : null;
            bool movementClick = flyer != null && input.ConfirmPressed
                && DestinationPlan.WorldMove(input.Ground.HasValue, input.OverUi, input.Shift, NativeStepSelected());
            if (movementClick) mousePress.Claim(Time.frameCount);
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
                escapePress.Claim(Time.frameCount);
                RecoverDestination(input);
                return false;
            }
            if (input.CancelPressed) { Clear(null); return false; }
            if (input.EnterDown && aim?.Destination?.Explicit == true) enterPress.Claim(Time.frameCount);
            if (aim?.CommitRequested == true) return true;

            float height = FlightApi.OwnedAltitude(flyer).Value;
            DestinationPlan plan = aim?.Destination ?? new DestinationPlan(height, FlightApi.FlightSerialOf(flyer), FlightApi.SourcedFlightOf(flyer), CurrentTurn());
            bool wheel = DestinationPlan.HeightWheel(input.ModifierHeld, input.WheelSteps, input.Ground.HasValue, input.OverUi, input.Shift);
            int steps = input.PageSteps != 0 ? input.PageSteps : wheel ? input.WheelSteps : 0;
            bool startHere = plan.StartOverFlyer(input.PageSteps != 0);
            bool firstWheel = wheel && !plan.Explicit;
            bool edit = steps != 0;
            bool track = plan.TrackPointer(world, input.Pointer.x, input.Pointer.y, edit);
            if (edit) plan.EditHeight(height, steps, Main.Limits);
            if (!world && !plan.Explicit) { Clear(null); return false; }

            Vector3? point = startHere ? flyer.Position - Vector3.up * height : world ? input.Ground : null;
            // Resolve the first detent again even at an identical raw hit.
            // Only the passive hover has the 2 cm tolerance. Further edits
            // stay pinned until a deliberate retarget.
            bool resolve = aim == null || startHere || (track && point.HasValue
                && (firstWheel || (aim.DestinationPoint - point.Value).To2D().magnitude > 0.02f
                    || plan.NeedsColumnRefresh(aim.VerticalOnly, (aim.SnappedPoint - flyer.Position).To2D().magnitude)));
            if (resolve)
            {
                if (!point.HasValue) return false;
                Start(flyer, point.Value, input.Pointer.y, plan, startHere, firstWheel && !startHere);
            }
            else if (!plan.Explicit && aim.VerticalOnly)
            {
                // Still inside the same column. Follow the flyer without a
                // search or a new generation. Explicit pins stay where aimed.
                aim.Ground = flyer.Position - Vector3.up * height;
                aim.RouteFrom = flyer.Position;
            }
            if (aim == null) return false;
            bool enter = input.EnterDown && plan.AcceptsEnter(aim.QuoteShown && aim.Quote.Allowed, edit || resolve);
            if (edit) aim.QuoteShown = false;
            aim.Target = plan.Explicit ? plan.Height : height;
            // The world press is already owned through release. Editing on
            // this sample cannot confirm a height the player has not seen.
            input.ConfirmPressed = !edit && ((input.ConfirmPressed && world) || enter);
            if (enter) input.OverUi = false; // Keyboard confirmation does not use the hovered UI element.
            return true;
        }
    }
}
