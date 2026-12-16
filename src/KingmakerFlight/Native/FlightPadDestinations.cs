using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        private static readonly PadDestinationInput pad = new PadDestinationInput();
        private static UnitEntityData padUnit;
        private static DestinationPlan padSession;
        private static CombatMode padCombat;
        private static DestinationPlan offFloorPlan;
        private static Vector2 padPointer;
        private static bool OffFloor => offFloorPlan != null;
        internal static bool PadPlan => aim?.Pad == true || OffFloor;

        internal static string PadHint(PadStyle style) =>
            PadDestinationInput.Hint(style, PadPlan, CommitPending,
                aim?.Pad == true && aim.QuoteShown && aim.Quote.Allowed && !pad.Retarget, pad.Closing, pad.NeedsNeutral);

        private static void CancelPadPlan()
        {
            if (aim?.Pad == true) Clear(null);
            offFloorPlan = null;
        }

        internal static void EndPadAim()
        {
            CancelPadPlan();
            pad.Reset();
            padUnit = null;
            padSession = null;
        }

        private static void BeginPadAim(UnitEntityData flyer, float height)
        {
            EndPadAim();
            padUnit = flyer;
            padCombat = FlightInput.CurrentCombatMode();
            padSession = new DestinationPlan(height, FlightApi.FlightSerialOf(flyer), FlightApi.SourcedFlightOf(flyer), CurrentTurn());
        }

        // The controller cursor's normal confirm also feeds PointerController independently
        // of the layer stack. Leave its click channel disabled. Move the native cursor and
        // ask the normal hit dispatcher for the floor only on deliberate left stick input.
        private static Vector3? MovePadCursor(UnitEntityData flyer, Vector2 stick, float height)
        {
            var cursor = RewiredCursorController.Instance;
            var camera = Game.GetCamera();
            if (pad.BeginsAim && !OffFloor)
            {
                Vector3 point = aim?.Ground ?? flyer.Position - Vector3.up * height;
                Vector3 projected = camera.WorldToScreenPoint(point);
                padPointer = projected.z > 0 && camera.pixelRect.Contains(projected)
                    ? (Vector2)projected : camera.pixelRect.center;
            }
            float strength = Mathf.InverseLerp(PadDestinationInput.DeadZone, 1f, stick.magnitude);
            // MoveCameraAndCursor integrates from the Rewired mouse even when its
            // click channel is disabled. Keep the last stick position instead.
            padPointer += stick.normalized * (strength * Screen.height * 0.6f * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            padPointer.x = Mathf.Clamp(padPointer.x, 1f, Screen.width - 1f);
            padPointer.y = Mathf.Clamp(padPointer.y, 1f, Screen.height - 1f);
            cursor.SetCursorPosition(padPointer);
            return MovementGroundAt(RewiredCursorController.CursorPos);
        }

        private static bool PadContextMatches(UnitEntityData flyer) =>
            flyer != null && ReferenceEquals(flyer, padUnit) && ReferenceEquals(flyer, DestinationFlyer())
            && padCombat == FlightInput.CurrentCombatMode() && padSession != null
            && padSession.Matches(FlightApi.FlightSerialOf(flyer), FlightApi.SourcedFlightOf(flyer), CurrentTurn());

        private static bool PadOrdinary() => PointerModeDefault() && FlightInput.InOrdinaryPlay() && Application.isFocused
            && !ModManagerWindowOpen() && !FlightInput.TextFieldFocused() && !GamePad.Instance.CursorEnabled;

        private static bool ReadPadLanding(out UnitEntityData landing)
        {
            landing = null;
            if (!pad.CanLand || !PadOrdinary() || !PadContextMatches(padUnit)) return false;
            var player = GamePad.Instance.Player;
            if (!player.GetButtonDown((int)RewiredActionType.Func02) || player.GetButtonDown((int)RewiredActionType.Decline)) return false;
            FlightQuote quote = FlightApi.Quote(padUnit, null);
            if (FlightPanel.PadLandingMatches(padUnit, quote)) landing = padUnit;
            else RefusePadLanding(padUnit, quote);
            return true;
        }

        // Quote alone never notifies the order machinery. Retire the same
        // flyer's approval before a delayed answer can resume it, and stop a
        // running climb at its written height without abandoning its walk.
        private static void RefusePadLanding(UnitEntityData flyer, FlightQuote quote)
        {
            FlightInput.ShowMessage(quote.Refusal ?? "Landing changed. Check the height and cost and press again.");
            HeightInstructed(flyer);
            if (aim != null && ReferenceEquals(aim.Unit, flyer) && aim.CommitRequested && aim.HeightInstructed)
                CancelSupersededApproval();
        }

        private static bool PreparePad(ref AimInput input)
        {
            input = default(AimInput);
            var flyer = DestinationFlyer();
            if (flyer == null || !PadOrdinary())
            {
                GamepadFlightInput.Close("destination input left ordinary play", finishRelease: true);
                return false;
            }

            float height = FlightApi.OwnedAltitude(flyer).Value;
            if (aim != null && !aim.Pad) Clear(null);
            if (!PadContextMatches(flyer))
                BeginPadAim(flyer, height);

            var player = GamePad.Instance.Player;
            bool Down(RewiredActionType action) => player.GetButtonDown((int)action);
            bool Held(RewiredActionType action) => player.GetButton((int)action);
            Vector2 left = player.GetAxis2D((int)RewiredActionType.LeftStickX, (int)RewiredActionType.LeftStickY);
            Vector2 right = player.GetAxis2D((int)RewiredActionType.RightStickX, (int)RewiredActionType.RightStickY);
            bool held = Held(RewiredActionType.DPadUp) || Held(RewiredActionType.DPadDown) || Held(RewiredActionType.Confirm)
                || Held(RewiredActionType.Decline) || Held(RewiredActionType.Func02);
            if (!pad.Sample(left.magnitude, held, Down(RewiredActionType.DPadUp), Down(RewiredActionType.DPadDown),
                Down(RewiredActionType.Confirm), aim != null && aim.QuoteShown && aim.Quote.Allowed, CommitPending)) return false;

            bool back = Down(RewiredActionType.Decline);
            if (pad.Back(back, PadPlan, left.magnitude))
            {
                GamepadFlightInput.Handle(PadButton.Decline, "gamepad");
                return false;
            }
            if (back || pad.Closing)
            {
                CancelPadPlan();
                return false;
            }
            if (right.magnitude > PadDestinationInput.DeadZone)
                InGameInputLayer.OnMoveCamera(default(Rewired.InputActionEventData), right);
            if (CommitPending) return true;
            if (aim == null && !OffFloor && !pad.Retarget && pad.HeightSteps == 0) return false;

            DestinationPlan plan = aim?.Destination ?? offFloorPlan ?? new DestinationPlan(height, FlightApi.FlightSerialOf(flyer),
                FlightApi.SourcedFlightOf(flyer), CurrentTurn());
            if (pad.Retarget)
            {
                Vector3? hit = MovePadCursor(flyer, left, height);
                if (!hit.HasValue)
                {
                    RememberCommands(flyer);
                    offFloorPlan = plan;
                    Clear(null);
                }
                else
                {
                    offFloorPlan = null;
                    if (aim == null || (aim.DestinationPoint - hit.Value).sqrMagnitude > 0.0001f)
                        Start(flyer, hit.Value, 0f, plan);
                }
            }
            // A miss retains one editable plan. It has no executable endpoint,
            // even if a height key arrives on the same frame or while stationary.
            if (OffFloor)
            {
                plan.EditHeight(height, pad.HeightSteps, Main.Limits);
                return false;
            }
            if (pad.HeightSteps != 0)
            {
                if (aim == null)
                {
                    Start(flyer, flyer.Position - Vector3.up * height, 0f, plan, true);
                }
                plan.EditHeight(height, pad.HeightSteps, Main.Limits);
                aim.QuoteShown = false;
            }
            if (aim == null) return false;
            aim.Pad = true;
            aim.Target = plan.Explicit ? plan.Height : height;
            input.ConfirmPressed = pad.Confirm;
            return true;
        }

        private static void DrawPadCursor()
        {
            if (!OffFloor) return;
            Vector2 point = padPointer;
            GUI.Box(new Rect(point.x - 10, Screen.height - point.y - 10, 20, 20), "+");
        }
    }
}
