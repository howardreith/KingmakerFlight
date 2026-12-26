using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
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
        internal static bool DestinationDecision => aim?.Destination?.NeedsDecision == true;
        private static long nextDestinationGeneration;
        private static bool needNeutral;
        private static bool waitForIntent;

        // The wait was armed by an order Flight carried out (not by a cancel or an Escape): only such a wait ends by itself
        // once that order is over in turn-based combat (Pro review R19).
        private static bool waitAfterOrder;

        // The turn the wait was armed in: on a later turn a still pointer previews again whatever armed it (owner item 6).
        private static object waitTurn;
        private static Vector2 recoveryPointer;
        private static readonly HeightRepeat pageRepeat = new HeightRepeat();
        private static readonly DestinationPress enterPress = new DestinationPress();
        private static readonly CtrlClick ctrlClick = new CtrlClick();
        private static readonly DestinationPress escapePress = new DestinationPress();

        internal static UnitEntityData DestinationFlyer()
        {
            var selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits;
            if (selected == null || selected.Count != 1) return null;
            UnitEntityData unit = selected[0];
            if (!FlightInput.PartyControllable(unit) || !FlightPilot.PlayerDirected(unit) || !FlightApi.IsHeldAirborne(unit)) return null;
            string source = FlightApi.SourcedFlightOf(unit);
            return source != null && FlightSourceRegistry.IsActive(unit, source) ? unit : null;
        }

        // Why no single selected flyer could be aimed for (the lab's record of a ground click; Sprint 17).
        // Continuation 2 (R48 diagnostics, the lab): the mouse gates that can leave a Ctrl press without an aim.
        internal static string MouseGates() =>
            "flyer " + (MouseFlyer()?.CharacterName ?? "none (" + NoFlyerWhy() + ")") + "; needNeutral " + needNeutral + "; editingBlocked " + editingBlocked
            + "; waitForIntent " + waitForIntent + "; heldAfterConfirm " + heldAfterConfirm + "; lastModifier " + lastModifier + "; aim " + (aim == null ? "none" : aim.Unit.CharacterName);

        private static string NoFlyerWhy()
        {
            var selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits;
            if (GroupSelected) return "group of " + (selected?.Count ?? 0) + ", none eligible";
            if (selected == null || selected.Count != 1) return (selected?.Count ?? 0) + " selected";
            UnitEntityData unit = selected[0];
            if (!FlightInput.PartyControllable(unit)) return "not controllable";
            if (!FlightPilot.PlayerDirected(unit)) return "not player-directed";
            if (!FlightApi.IsHeldAirborne(unit)) return "not held airborne";
            string source = FlightApi.SourcedFlightOf(unit);
            return source == null ? "no source" : !FlightSourceRegistry.IsActive(unit, source) ? "source " + source + " inactive" : "eligible now";
        }

        private static bool DestinationContext(AimInput input) =>
            Ready && FlightApi.Active && input.Focused && !GamepadMode() && PointerModeDefault()
            && FlightInput.InOrdinaryPlay() && !FlightInput.TextFieldFocused() && !ModManagerWindowOpen();

        private static bool MatchesDestination(UnitEntityData unit) =>
            aim?.Destination != null && ReferenceEquals(unit, aim.Unit) && aim.Destination.Matches(FlightApi.FlightSerialOf(unit), FlightApi.SourcedFlightOf(unit), CurrentTurn())
            && FlightInput.CurrentCombatMode() == aim.Mode;

        private static void ReadDestinationInput(ref AimInput input)
        {
            input.Focused = RawInput.Focused;
            input.EnterDown = RawInput.GetKeyDown(KeyCode.Return) || RawInput.GetKeyDown(KeyCode.KeypadEnter);
            input.EnterHeld = RawInput.GetKey(KeyCode.Return) || RawInput.GetKey(KeyCode.KeypadEnter);
            input.EscapeHeld = RawInput.GetKey(KeyCode.Escape);
            input.PageSteps = RawInput.GetKeyDown(FlightInput.AscendKey) ? 1 : RawInput.GetKeyDown(FlightInput.DescendKey) ? -1 : 0;
            bool up = RawInput.GetKey(FlightInput.AscendKey), down = RawInput.GetKey(FlightInput.DescendKey);
            input.PageHeld = up || down;
            input.PageDirection = up == down ? 0 : up ? 1 : -1;
            input.Shift = RawInput.GetKey(KeyCode.LeftShift) || RawInput.GetKey(KeyCode.RightShift);
            input.OtherClick = RawInput.GetMouseButton(1);
            input.Ground = null;
            if (!input.OverUi && DestinationContext(input) && MouseFlyer() != null)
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
            input.EnterDown = enterPress.FreshDown(frame, input.EnterDown, input.EnterHeld);
            input.CancelPressed = escapePress.FreshDown(frame, input.CancelPressed, input.EscapeHeld);
        }

        private static bool HasInjectedFrame => injected.HasValue || Time.frameCount - lastInjectedFrame <= 1;

        internal static bool OwnsDestinationKey(KeyCode key)
        {
            if (key != KeyCode.Escape && key != KeyCode.Return && key != KeyCode.KeypadEnter) return false;
            bool escape = key == KeyCode.Escape;
            if ((escape ? escapePress : enterPress).Owns(Time.frameCount)) return true;
            if ((!escape && !DestinationMode) || (!HasInjectedFrame && !Input.GetKeyDown(key))) return false;
            AimInput input = Peek();
            if (!(escape ? input.CancelPressed : input.EnterDown) || !DestinationContext(input) || needNeutral
                || !MatchesDestination(MouseFlyer())) return false;
            return escape ? aim.Destination.OwnsCancel(aim.CommitRequested) : aim.Destination.Explicit;
        }

        internal static bool OwnsDestinationSubmit() => OwnsDestinationKey(KeyCode.Return) || OwnsDestinationKey(KeyCode.KeypadEnter) || OwnsDestinationKey(KeyCode.Escape);

        private static bool NativeStepSelected() => Game.Instance?.TurnBasedCombatController?.CurrentTurn?.EnabledFiveFootStep == true;

        internal static void ChangeDestinationMode()
        {
            EndPadAim();
            pageRepeat.Reset();
            Clear(null);
            // Changing the option invalidates the plan. An already-consumed physical key or button
            // stays ours through release even if the owner switches back to the legacy scheme.
            needNeutral = true;
            waitForIntent = waitAfterOrder = false;
            lastModifier = RawInput.GetKey(KeyCode.LeftControl) || RawInput.GetKey(KeyCode.RightControl);
            ctrlClick.Release();
            heldAfterConfirm = editingBlocked = false;
        }

        private static void ResetDestinationInput()
        {
            needNeutral = true;
            waitForIntent = waitAfterOrder = false;
            pressedSelection = null;
            editingBlocked = false;
            ctrlClick.Release();
            enterPress.Reset();
            escapePress.Reset();
        }

        private static bool GestureHeld(AimInput input) =>
            input.ModifierHeld || input.ConfirmHeld || input.EnterHeld || input.EscapeHeld || input.PageHeld;

        // `dismissed`: the player's own Escape, Shift or other click ended the preview, which then stays away under a still
        // pointer even once no order is running (Pro review R19). Any other recovery (another unit's turn, a selection
        // change) keeps an order's wait as it was, so the preview still returns once that order is over (owner item 6).
        private static void RecoverDestination(AimInput input, bool dismissed = false, string why = null)
        {
            // R2-F9 diagnostics (the lab): why the destination input last recovered, and whether a held gesture then had to be
            // released (needNeutral) before it could aim again.
            LastRecovery = (why ?? (dismissed ? "dismissed by the player" : "context changed")) + (GestureHeld(input) ? ", a gesture held" : "") + " @ frame " + Time.frameCount;
            pageRepeat.Reset();
            needNeutral = GestureHeld(input);
            waitForIntent = true;
            if (dismissed)
            {
                waitAfterOrder = false;
                waitTurn = CurrentTurn();
            }
            recoveryPointer = input.Pointer;
            Clear(null);
        }
        /// <summary>Why the destination input last recovered (R2-F9; the lab).</summary>
        internal static string LastRecovery { get; private set; }

        // The one headroom decision (owner item 10). A route still needs a full physical sweep.
        private static AltitudeLimits EndpointLimits(UnitEntityData unit, Vector3 ground) => HeadroomOf(unit, ground).Limits(Main.Limits);

        // One reading per aim and support point: the label, the drag, the handoff and the commit use the same answer.
        private static Headroom HeadroomOf(UnitEntityData unit, Vector3 ground)
        {
            var state = aim;
            if (state != null && ReferenceEquals(state.Unit, unit) && state.HeadroomRead && (state.HeadroomAt - ground).sqrMagnitude < .0001f) return state.Headroom;
            Headroom room = FloorProbe.HeadroomAt(unit, ground);
            if (state != null && ReferenceEquals(state.Unit, unit))
            {
                state.Headroom = room;
                state.HeadroomAt = ground;
                state.HeadroomRead = true;
            }
            return room;
        }

        // The aim's target height within the headroom over its endpoint: a level click at a height the endpoint cannot
        // hold becomes a priced descent to the cap instead of a refusal.
        private static float WithinHeadroom(AimState state, float target) => HeadroomOf(state.Unit, state.Ground).Clamp(target);


        // Native Tick resolves the press, drag duration, selection rectangle, UI and button-up.
        // Observe the owner at press only. The ground handler is the first unambiguous move.
        private static string pressedSelection;
        private static int pressedFrame;
        private static bool editingBlocked;

        private static void PointerTickPrefix()
        {
            if (!Ready || !FlightApi.Active || GamepadMode()) return;
            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                pressedSelection = SelectionKey();
                pressedFrame = Time.frameCount;
            }
            else if (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0)
                && !Input.GetMouseButton(1) && !Input.GetMouseButtonUp(1)) pressedSelection = null;
        }

        /// <summary>Errors inside Flight's ground-click patches since load, after which the game's click ran unchanged (the lab).</summary>
        internal static int GroundClickErrors { get; private set; }

        /// <summary>The latest of those errors (the lab).</summary>
        internal static string LastGroundClickError { get; private set; }

        // R39: never lets a failure escape into the game's click. On any error the game's own click runs unchanged and the
        // error is counted.
        private static bool GroundClickPrefix(Vector3 worldPosition, int button, bool simulate, ref bool __result, ref NativeWalk __state)
        {
            try { return GroundClickPrefixUnguarded(worldPosition, button, simulate, ref __result, ref __state); }
            catch (Exception exception)
            {
                __state = null;
                NoteGroundClickError("prefix", exception);
                return true;
            }
        }

        private static void NoteGroundClickError(string where, Exception exception)
        {
            GroundClickErrors++;
            LastGroundClickError = where + ": " + exception.GetType().Name + ": " + exception.Message;
            LastGroundClick = "the game's: Flight's " + where + " failed";
            Main.Log("Ground click " + LastGroundClickError);
        }

        private static bool GroundClickPrefixUnguarded(Vector3 worldPosition, int button, bool simulate, ref bool __result, ref NativeWalk __state)
        {
            __state = null;
            // Where a click went (the lab): the gate that left it to the game, or Flight's.
            LastGroundClick = "the game's: not a plain left click, or Flight inactive";
            if (button != 0 || simulate || !Ready || !FlightApi.Active || GamepadMode()) return true;
            var input = Peek();
            LastGroundClick = "the game's: no destination context, or not a world move";
            if (!DestinationContext(input) || !DestinationPlan.WorldMove(true, input.OverUi, input.Shift, NativeStepSelected())) return true;
            LastGroundClick = "the game's: pressed for another selection";
            if (pressedSelection != null && pressedFrame <= Time.frameCount && pressedSelection != SelectionKey()) return true;
            var flyer = MouseFlyer();
            if (flyer == null)
            {
                LastGroundClick = "the game's: no flyer to aim for (" + NoFlyerWhy() + ")";
                return true;
            }
            LastGroundClick = "the game's: Ctrl editing blocked";
            if (input.ModifierHeld && (editingBlocked || needNeutral)) return true;
            LastGroundClick = "the game's: another aim";
            if (aim != null && !MatchesDestination(flyer)) return true;
            LastGroundClick = "native walk or Flight's";
            bool edit = MatchesDestination(flyer) && aim.Destination.NeedsDecision && !aim.CommitRequested;
            bool pilot = FlightApi.PilotEnabled && FlightInput.CurrentCombatMode() == CombatMode.TurnBased;
            if (!GroupSelected && !DestinationMode && !edit && !input.ModifierHeld && !pilot && !legs.ContainsKey(flyer.UniqueId) && !vertical.ContainsKey(flyer.UniqueId)
                && aim?.CommitRequested != true && !slots.ContainsKey(flyer.UniqueId))
            {
                // Turn-based movement without the pilot keeps the game's path price,
                // step selection and cursor action. A native exploration move can
                // start immediately from rest. Validate a redirect before replacing it.
                if (FlightInput.CurrentCombatMode() != CombatMode.OutOfCombat)
                {
                    // Observe only an ordinary acting-turn click from rest.
                    // Kingmaker still decides whether to run it and how to walk.
                    var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                    if (turn != null && turn.Unit == flyer && FlightInput.CurrentCombatMode() == CombatMode.TurnBased
                        && flyer.Commands.Empty && flyer.Commands.Queue.Count == 0 && !flyer.Commands.HasAiCommand())
                        __state = new NativeWalk(flyer, turn);
                    return true;
                }
                if (!GamePaused() && flyer.Commands.Empty && flyer.Commands.Queue.Count == 0 && flyer.Descriptor.State.CanMove)
                {
                    __result = false;
                    NativeLevel(flyer, worldPosition);
                    return false;
                }
            }
            LastGroundClick = "Flight's";
            __result = false; // no duplicate ground confirmation
            if (ctrlClick.Duplicate(input.ModifierHeld, SelectionKey())) return false;
            input.Ground = worldPosition;
            input.ConfirmPressed = true;
            PrepareMouse(input, true);
            return false;
        }

        /// <summary>Where the latest ground click went (the lab).</summary>
        internal static string LastGroundClick { get; private set; }

        private static void NativeLevel(UnitEntityData unit, Vector3 point)
        {
            // The stock OnMovementStarted projects onto the floor. Keep the game's
            // formation helper, command and pathfinder, replacing its two ground marks.
            long flight = FlightApi.FlightSerialOf(unit);
            Game.Instance.UI.Common.UISound.Play(Kingmaker.UI.UISoundType.AddPoint);
            ClickGroundHandler.MoveSelectedUnitsToPoint(point, showTargetMarker: false);
            var move = unit.Commands.Move ?? unit.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault();
            float? height = FlightApi.OwnedAltitude(unit);
            if (!height.HasValue || flight != FlightApi.FlightSerialOf(unit) || move == null || move.IsFinished
                || !move.CreatedByPlayer || move.ShowTargetMarker || !FloorProbe.Low(move.Target, move.Target.y, out var floor)) return;
            ShowOrderMarker(unit, floor.point, height.Value, false);
        }

        private static bool PrepareMouse(AimInput input, bool resolved)
        {
            bool ctrl = input.ModifierHeld;
            bool pin = ctrl && !lastModifier;
            lastModifier = ctrl;
            if (!ctrl)
            {
                ctrlClick.Release();
                heldAfterConfirm = editingBlocked = false;
                if (aim != null) aim.CtrlReleasedSinceClick = true;
            }
            UnitEntityData flyer = DestinationContext(input) ? MouseFlyer() : null;
            if (flyer == null || (aim != null && (!MatchesDestination(flyer) || SelectionKey() != aim.Selection)))
            {
                editingBlocked = ctrl;
                RecoverDestination(input);
                return false;
            }
            if (needNeutral)
            {
                if (GestureHeld(input) && !resolved) return false;
                needNeutral = false;
            }
            if (input.CancelPressed || input.Shift || input.OtherClick || NativeStepSelected())
            {
                if (input.CancelPressed && aim?.Destination?.OwnsCancel(aim.CommitRequested) == true)
                    escapePress.Claim(Time.frameCount);
                RecoverDestination(input, true);
                return false;
            }
            if (aim?.CommitRequested == true && !resolved && !pin) return true;
            if (heldAfterConfirm && ctrlClick.Duplicate(ctrl, SelectionKey())) return false;
            // Once the confirmed turn-based order is over, a still pointer previews again: otherwise the first click after an
            // arrival always found no drawn offer and asked for another confirmation (owner item 6).
            bool orderOver = (waitAfterOrder || !ReferenceEquals(CurrentTurn(), waitTurn)) && FlightInput.CurrentCombatMode() == CombatMode.TurnBased && aim == null
                && !legs.ContainsKey(flyer.UniqueId) && !vertical.ContainsKey(flyer.UniqueId) && !stagedRuns.ContainsKey(flyer.UniqueId);
            if (waitForIntent && !resolved && !pin && input.PageSteps == 0 && !orderOver
                && (recoveryPointer - input.Pointer).sqrMagnitude <= DestinationPlan.RetargetPixels * DestinationPlan.RetargetPixels) return false;
            waitForIntent = waitAfterOrder = false;
            if (aim?.CommitRequested == true) Clear(null);
            bool world = !input.OverUi && input.Ground.HasValue;
            if (pin && !world) editingBlocked = true;
            if (editingBlocked) return false;
            if (!DestinationMode || GroupSelected || ctrl || resolved)
            {
                input.PageSteps = 0;
                pageRepeat.Reset();
            }
            float nudge = pageRepeat.Read(input.PageSteps, input.PageDirection, Time.unscaledDeltaTime);
            bool pilot = FlightApi.PilotEnabled && FlightInput.CurrentCombatMode() == CombatMode.TurnBased;
            if (!GroupSelected && !DestinationMode && !pilot && !pin && !resolved && !DestinationDecision) { Clear(null); return false; }
            float height = FlightApi.OwnedAltitude(flyer).Value;
            var plan = aim?.Destination ?? new DestinationPlan(height, FlightApi.FlightSerialOf(flyer), FlightApi.SourcedFlightOf(flyer), CurrentTurn());
            bool startHere = plan.StartOverFlyer(nudge != 0f);
            bool released = plan.Pinned && !ctrl;
            if (released) plan.Release(input.Pointer.x, input.Pointer.y);
            bool follow = !released && !plan.Pinned && plan.TrackPointer(world, input.Pointer.x, input.Pointer.y, nudge != 0f);
            if (pin && world)
            {
                follow |= plan.OverFlyer;
                plan.Pin(height, input.Pointer.x, input.Pointer.y);
            }
            if (plan.Pinned) plan.Adjust(input.Pointer.y, Screen.height, Time.unscaledDeltaTime,
                GroupSelected ? Main.Limits : EndpointLimits(flyer, pin && follow ? input.Ground.Value : aim?.Ground ?? input.Ground.Value));
            if (nudge != 0f)
            {
                Vector3 column = startHere || plan.OverFlyer ? flyer.Position - Vector3.up * height : aim.Ground;
                plan.Nudge(height, nudge, EndpointLimits(flyer, column));
            }
            if (!world && !plan.Explicit) { Clear(null); return false; }
            Vector3 foot = flyer.Position - Vector3.up * height;
            bool retarget = follow || (resolved && !plan.Explicit);
            Vector3? point = startHere ? foot : retarget ? input.Ground : aim?.DestinationPoint;
            // A pointer wobble, a settling camera or the mouse-down hit of the click itself must not replace a drawn
            // level offer with an unseen one (each replacement needed another confirmation: owner item 6).
            bool anchored = retarget && !startHere && point.HasValue && aim != null && aim.Anchored
                && plan.KeepsDrawnPoint(aim.AnchorPointer.x, aim.AnchorPointer.y, input.Pointer.x, input.Pointer.y, (aim.DestinationPoint - point.Value).magnitude);
            if (anchored) point = aim.DestinationPoint;
            bool changed = point.HasValue && (aim == null || (aim.DestinationPoint - point.Value).sqrMagnitude > .0001f);
            if (aim == null || startHere || changed || plan.NeedsColumnRefresh(aim.VerticalOnly,
                (aim.SnappedPoint - foot).To2D().magnitude, aim.SnappedPoint.y - foot.y))
            {
                if (!point.HasValue) return false;
                if (changed) plan.ChangePoint();
                Start(flyer, point.Value, plan, startHere);
                aim.AnchorPointer = input.Pointer;
                aim.Anchored = !startHere && !plan.Explicit;
            }
            // Only an unretargeted Page edit follows a moving footprint. A Ctrl
            // pin retains its original hit, even if the old course moves away.
            if (plan.OverFlyer) aim.SnappedPoint = aim.DestinationPoint = foot;
            if (aim.VerticalOnly) aim.Ground = foot;
            float target = WithinHeadroom(aim, plan.Explicit ? plan.Height : height);
            bool changedHeight = target != aim.Target && (plan.Explicit || MovingOwner(aim) == null);
            if (changedHeight || ((input.Pointer - aim.Pointer).sqrMagnitude > 0.01f && !anchored))
            {
                aim.Search.Motion(Time.unscaledTime);
                aim.Pointer = input.Pointer;
            }
            if (changedHeight)
            {
                aim.QuoteShown = false;
                aim.Offer.Edited();
            }
            aim.Target = target;
            aim.Offset = plan.Offset;
            if (DestinationMode && input.EnterDown && plan.Explicit)
            {
                enterPress.Claim(Time.frameCount);
                bool ready = aim.QuoteShown && aim.Quote.Allowed;
                bool deferred = aim.Mode == CombatMode.OutOfCombat && (GroupSelected || aim.RouteProblem == AimRoute.Pending);
                resolved = plan.AcceptsEnter(ready || deferred, nudge != 0f);
            }
            if (resolved)
            {
                if (ctrl) ctrlClick.Consume(SelectionKey());
                if (GroupSelected)
                {
                    OrderFormation(aim, input.Pointer);
                    return false;
                }
                slots.Remove(flyer.UniqueId);
                // Codex round 9 (R9-F1): the click's one reading of the clock, carried to the held offer's note.
                PressSnapshot snapshot = PressAt(aim, aim.QuoteShown && aim.Quote.Allowed);
                PressApproves press = snapshot.Approves;
                if (press == PressApproves.HeldOffer)
                {
                    NoteHeld(aim, snapshot.HeldSince.Value);
                    // R46: the price last shown, its route and owner, held for the search.
                    aim.Approval = PressFlow.Approve(press, aim.Quote, aim.AllowedQuote);
                    aim.ApprovedOwner = aim.AllowedOwner;
                    aim.ApprovedMovement = aim.AllowedMovement;
                    aim.ShownRoute = new List<Vector3>(aim.AllowedRoute);
                    aim.ShownFoundRoute = aim.AllowedFoundRoute == null ? null : new List<Vector3>(aim.AllowedFoundRoute);
                    aim.ShownFrom = aim.AllowedFrom;
                }
                else
                {
                    aim.Approval = PressFlow.Approve(press == PressApproves.ShownOffer ? press : PressApproves.Nothing, aim.Quote, aim.AllowedQuote);
                    aim.ApprovedOwner = aim.DrawnOwner;
                    aim.ApprovedMovement = aim.DrawnMovement;
                    aim.ShownRoute = aim.DrawnRoute;
                    aim.ShownFoundRoute = aim.DrawnFoundRoute;
                    aim.ShownFrom = aim.DrawnFrom;
                }
                aim.CommitRequested = true;
                aim.CtrlReleasedSinceClick = !ctrl;
                aim.Refreshes = 0;
                aim.Search.Recheck(aim.ApprovedOwner, Time.realtimeSinceStartup);
                RememberCommands(flyer);
                if (aim.Window.Open(Time.realtimeSinceStartup, GamePaused(), !aim.VerticalOnly)) RequestNewRoute();
                Draw();
            }
            return true;
        }

        private static void PollMouse(AimInput input)
        {
            if (!PrepareMouse(input, false) || aim == null) return;
            string invalid = Invalidated();
            if (invalid != null) { Clear(invalid); return; }
            AimState state = aim;
            float from = FlightApi.OwnedAltitude(state.Unit).Value;
            if (state.CommitRequested)
            {
                if (state.HeightInstructed) { CancelSupersededApproval(); return; }
                if (state.Superseded != null) { Clear(null); return; }
                if (state.VerticalOnly)
                {
                    if (GamePaused()) return;
                }
                bool samePath = state.VerticalOnly;
                if (!state.VerticalOnly)
                {
                    if (AwaitVerification(state)) return;
                    SettleEndedOwner(state);
                    samePath = SameApprovedPath(state);
                    // An order from rest flies the route that was drawn once the fresh search confirms it, as the
                    // original mouse path does: pathfinder variance alone never changes its price (owner item 6).
                    if (samePath && !Continuing(state) && state.ShownRoute != null && state.ShownRoute.Count >= 2)
                        state.Route = new List<Vector3>(state.ShownRoute);
                    if (state.Route != null) FollowFlyer(state);
                }
                state.Target = WithinHeadroom(state, state.Destination.AtHandoff(from));
                state.CommitRequested = false;
                state.Quote = Quote(from);
                bool needsTerms = state.Quote.Charged || state.Quote.Pilot?.CheckDc != null;
                if (needsTerms && state.Quote.Allowed && (!state.Approval.HasValue ||
                    ApprovalProblem(state, state.Quote, from) != null || !samePath))
                {
                    state.Approval = null;
                    state.Destination.OfferTerms();
                    ReviewRedirect(state);
                    state.QuoteShown = true;
                    Draw();
                    FlightInput.ShowMessage("Check the movement cost and click again to fly.");
                    return;
                }
                if (!needsTerms) state.Approval = null;
                state.Search.EndReview();
                Commit(input.Pointer);
                return;
            }

            // Tracking a pointer never competes with the native agent. Only a stationary
            // combat preview needs a speculative route. Height edits reuse its polyline.
            if (GroupSelected)
            {
                // The anchor is not a member's slot. Never paint its personal quote across the party.
                state.Quote = default(AimQuote);
                Draw();
                return;
            }
            PreviewRouteWhenStill(state);
            FollowFlyer(state);
            state.Quote = Quote(from);
            if (!state.Quote.Allowed) state.Search.EndReview();
            Draw();
            state.QuoteShown = state.Quote.Allowed;
        }

        private static bool Replaceable(UnitEntityData unit)
        {
            string why = ReplaceRefusal(unit);
            if (why != null) LastNotReplaceable = unit.CharacterName + ": " + why;
            return why == null;
        }

        /// <summary>Why the latest order could not be replaced (the lab).</summary>
        internal static string LastNotReplaceable { get; private set; }

        private static string ReplaceRefusal(UnitEntityData unit)
        {
            if (vertical.TryGetValue(unit.UniqueId, out var rise) && !rise.Motion.CanRedirect) return "a height change that cannot be redirected";
            var move = unit.Commands.Move;
            if (!legs.TryGetValue(unit.UniqueId, out var previous))
                return move == null || move.IsFinished || (move.CreatedByPlayer && !unit.Commands.HasAiCommand()) ? null
                    : "another move (" + move.GetType().Name + (move.CreatedByPlayer ? ", the player's" : "") + (unit.Commands.HasAiCommand() ? ", an AI command" : "") + ")";
            if (previous.Cancelled != null) return "the order was cancelled: " + previous.Cancelled;
            if (previous.FlightSerial != FlightApi.FlightSerialOf(unit)) return "another flight";
            if (!ReferenceEquals(previous.Turn, CurrentTurn())) return "another turn";
            if (previous.Mode != FlightInput.CurrentCombatMode()) return "another combat mode";
            if (!FlightPilot.PlayerDirected(unit)) return "not directed by the player";
            if (move != null && !ReferenceEquals(move, previous.Move)) return "the move under way is not the order's (" + move.GetType().Name + ")";
            return null;
        }

        internal static float InterruptionDue(UnitEntityData unit)
        {
            if (!legs.TryGetValue(unit.UniqueId, out var old) || old.Charge == null || old.GlideSettled || old.GlideArrived) return 0f;
            return old.Charge.DueOnInterruption(old.Travel, out float _);
        }

        private static void RetireCourse(UnitEntityData unit)
        {
            if (ReferenceEquals(nativeWalk?.Unit, unit)) nativeWalk = null;
            slots.Remove(unit.UniqueId);
            EndSlotMarker(unit.UniqueId);
            StopVertical(unit.UniqueId, false);
            if (!legs.TryGetValue(unit.UniqueId, out var old)) return;
            legs.Remove(unit.UniqueId);
            bool running = old.Move != null && !old.Move.IsFinished;
            issuing++;
            try { Abandon(old); }
            finally { issuing--; }
            // R34 (item 6): interrupting the old leg's move alone leaves its native movement running a little further
            // (FloorStop's note), and in turn-based combat that movement is charged: every combat reversal was charged
            // 0.2-0.9 m over its quote, the flyer first carrying on 9-24 cm away from home (s17-j 20261224T165553Z,
            // 165811Z). The agent is stopped as well, so the new order starts from where its quote was measured. Out of
            // combat nothing is charged and the motion is left as it was.
            if (running && FlightInput.CurrentCombatMode() == CombatMode.TurnBased)
            {
                try { unit.View?.AgentASP?.Stop(); }
                catch (Exception) { }
            }
        }
    }
}
