using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.UI._ConsoleUI.InputLayers.InGameLayer;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        private static readonly HeightRepeat padRepeat = new HeightRepeat();
        private static readonly PadDestinationInput pad = new PadDestinationInput();
        private static UnitEntityData padUnit;
        private static DestinationPlan padSession;
        private static CombatMode padCombat;
        private static DestinationPlan offFloorPlan;
        private static Vector2 padPointer;
        /// <summary>Pad presses that approved nothing and were answered (R7-F1; the lab).</summary>
        public static int PadPressesUnapproved { get; private set; }

        private static bool OffFloor => offFloorPlan != null;
        internal static bool PadPlan => aim?.Pad == true || OffFloor;

        internal static string PadHint(PadStyle style) =>
            PadDestinationInput.Hint(style, PadPlan, CommitPending,
                aim?.Pad == true && aim.QuoteShown && aim.Quote.Allowed && !pad.Retarget, pad.Closing, pad.NeedsNeutral);

        private static void CancelPadPlan()
        {
            padRepeat.Reset();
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

        private static bool PadLandPressed()
        {
            if (!pad.CanLand || !PadOrdinary() || !PadContextMatches(padUnit)) return false;
            var player = GamePad.Instance.Player;
            return player.GetButtonDown((int)RewiredActionType.Func02) && !player.GetButtonDown((int)RewiredActionType.Decline);
        }

        // Rewired's Down state belongs to the whole frame. Look ahead before TickVertical
        // changes the displayed price. Poll still owns input dispatch and final revalidation.
        private static bool KeepLandingPrice(UnitEntityData unit)
        {
            if (!ReferenceEquals(padUnit, unit)) return false;
            try { return GamepadFlightInput.DestinationLayer && PadLandPressed(); }
            catch (System.Exception) { return false; } // loss of the input layer must not abort a flight
        }

        private static bool ReadPadLanding(out UnitEntityData landing)
        {
            landing = null;
            if (!PadLandPressed()) return false;
            FlightQuote quote = FlightApi.Quote(padUnit, null);
            if (FlightPanel.PadLandingMatches(padUnit, quote)) landing = padUnit;
            else RefusePadLanding(quote);
            return true;
        }

        // A refused landing has no authority over a previous click, climb or glide.
        private static void RefusePadLanding(FlightQuote quote) =>
            FlightInput.ShowMessage(quote.Refusal ?? "Landing changed. Check the height and cost and press again.");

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
            // A press confirms what was last rendered: an allowed offer, or the searching cue within the held-click window of one
            // (the same question the mouse's click asks; the second freeze's review, finding 1: the press was dropped here).
            // Codex round 9 (R9-F1): the press's one reading, carried with the press to the confirmation.
            AimState pressAim = aim;
            PressSnapshot? padPress = aim == null ? (PressSnapshot?)null : PressAt(aim, aim.QuoteShown && aim.Quote.Allowed);
            if (!pad.Sample(left.magnitude, held, Down(RewiredActionType.DPadUp), Down(RewiredActionType.DPadDown),
                Down(RewiredActionType.Confirm), padPress?.Approved == true, CommitPending)) return false;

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
            // R7-F1: a fresh press that approved nothing (the route still being found, the last price shown too long ago) is
            // answered at once, so it is not taken for a lost press; nothing is ordered, approved, rolled or charged.
            string unapproved = aim?.C.PadUnapproved(pad);
            if (unapproved != null)
            {
                PadPressesUnapproved++;
                FlightInput.ShowMessage(aim.Unit.CharacterName + ": " + unapproved);
            }
            if (CommitPending) { padRepeat.Reset(); return true; }
            bool up = Held(RewiredActionType.DPadUp), down = Held(RewiredActionType.DPadDown);
            float nudge = padRepeat.Read(pad.HeightSteps, up == down ? 0 : up ? 1 : -1, Time.unscaledDeltaTime);
            if (aim == null && !OffFloor && !pad.Retarget && nudge == 0f) return false;

            DestinationPlan plan = aim?.Destination ?? offFloorPlan ?? new DestinationPlan(height, FlightApi.FlightSerialOf(flyer),
                FlightApi.SourcedFlightOf(flyer), CurrentTurn());
            if (pad.Retarget)
            {
                bool wasFollowing = plan.OverFlyer;
                plan.MarkWithStick();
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
                    if (aim == null || wasFollowing || (aim.DestinationPoint - hit.Value).sqrMagnitude > 0.0001f)
                        Start(flyer, hit.Value, plan);
                    aim.Search.Motion(Time.unscaledTime);
                }
            }
            // A miss retains one editable plan. It has no executable endpoint,
            // even if a height key arrives on the same frame or while stationary.
            if (OffFloor)
            {
                plan.Nudge(height, nudge, Main.Limits);
                return false;
            }
            if (nudge != 0f)
            {
                if (aim == null)
                {
                    Start(flyer, flyer.Position - Vector3.up * height, plan, true);
                }
                plan.Nudge(height, nudge, EndpointLimits(flyer, plan.OverFlyer || aim.VerticalOnly ? flyer.Position - Vector3.up * height : aim.Ground));
                aim.Search.Motion(Time.unscaledTime);
                aim.C.Edited();
            }
            if (aim == null) return false;
            Vector3 foot = flyer.Position - Vector3.up * height;
            if (plan.OverFlyer) aim.Ground = aim.SnappedPoint = aim.DestinationPoint = foot;
            else if (plan.NeedsColumnRefresh(aim.VerticalOnly,
                (aim.SnappedPoint - foot).To2D().magnitude, aim.SnappedPoint.y - foot.y))
                Start(flyer, aim.DestinationPoint, plan);
            aim.Pad = true;
            aim.Target = plan.Explicit ? plan.Height : height;
            input.ConfirmPressed = pad.Confirm && nudge == 0f;
            if (input.ConfirmPressed) NotePadConfirm(flyer, padPress);
            input.Press = padPress;
            input.PressAim = pressAim;
            return true;
        }

        /// <summary>Confirm presses Flight's own pad poll consumed (the lab).</summary>
        internal static int PadConfirms { get; private set; }

        /// <summary>
        /// The latest Confirm Flight's pad poll consumed (Codex R3, R1-F6; the lab): "frame|flyer|selected|command#hash|owner#hash
        /// |ownerRunning|target|cost|allowed|approved", read where Flight takes the press, not where any reader saw it first.
        /// </summary>
        internal static string LastPadConfirm { get; private set; }

        private static void NotePadConfirm(UnitEntityData flyer, PressSnapshot? press)
        {
            PadConfirms++;
            try
            {
                var plain = System.Globalization.CultureInfo.InvariantCulture;
                var move = flyer.Commands.Move;
                object owner = aim == null ? null : MovingOwner(aim);
                bool ownerRunning = owner is PendingLeg leg ? leg.Move != null && !leg.Move.IsFinished && leg.Cancelled == null
                    : owner != null && move != null && !move.IsFinished;
                var selected = Game.Instance.UI.SelectionManager.SelectedUnits;
                LastPadConfirm = Time.frameCount + "|" + flyer.UniqueId + "|" + string.Join("+", selected.Select(u => u.UniqueId).ToArray())
                    + "|" + (move == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(move))
                    + "|" + (owner == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner)) + "|" + (ownerRunning ? 1 : 0)
                    + "|" + (aim == null ? "-" : aim.Target.ToString("0.000", plain)) + "|" + (aim?.Quote.CostMetres.ToString("0.000", plain) ?? "-")
                    + "|" + (aim != null && aim.QuoteShown && aim.Quote.Allowed ? 1 : 0) + "|" + (press?.Approved == true ? 1 : 0);
            }
            catch (Exception) { }
        }

        private static void DrawPadCursor()
        {
            if (!OffFloor) return;
            Vector2 point = padPointer;
            GUI.Box(new Rect(point.x - 10, Screen.height - point.y - 10, 20, 20), "+");
        }
    }
}
