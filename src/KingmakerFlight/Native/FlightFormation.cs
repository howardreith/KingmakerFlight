using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Formations;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        private sealed class FormationSlot
        {
            internal UnitEntityData Unit;
            internal Vector3 Ground;
            internal float? Speed;
            internal float Angle, Delay;
            internal bool Marker;
            internal AimState Order;

            internal void Apply(UnitMoveTo move, bool first, bool last)
            {
                move.SpeedLimit = Speed;
                if (first) move.MovementDelay = Delay;
                if (last) move.Orientation = Angle;
            }
        }

        internal static int FormationSubmissions { get; private set; }
        private static readonly Dictionary<string, FormationSlot> slots = new Dictionary<string, FormationSlot>();
        private static readonly Dictionary<string, DestinationMarker> slotMarkers = new Dictionary<string, DestinationMarker>();

        // Each slot's own copy of the game's indicator at its aerial endpoint (owner item 1; Pro review R19), kept for reuse.
        private static readonly Dictionary<string, OrderClover> slotClovers = new Dictionary<string, OrderClover>();

        // Marks a slot's confirmation: the game's indicator where it can be built, the line marker only where it cannot.
        private static void ShowSlot(string id, DestinationMarker marker, Vector3 ground, float height)
        {
            EnsurePreview();
            if (!slotClovers.TryGetValue(id, out OrderClover clover) || clover == null) slotClovers[id] = clover = OrderClover.Build(previewRoot.transform);
            if (clover == null)
            {
                marker.Show(ground, height, Confirmed);
                return;
            }
            marker.Mark(ground, height, Confirmed);
            clover.Show(ground + Vector3.up * height);
        }

        private static void TickSlotClovers()
        {
            var selected = Game.Instance?.UI?.SelectionManager?.SelectedUnits;
            foreach (KeyValuePair<string, OrderClover> entry in slotClovers)
                entry.Value?.Tick(selected != null && selected.Any(u => u.UniqueId == entry.Key));
        }
        private static readonly List<DestinationMarker> formationPreview = new List<DestinationMarker>();
        private static readonly List<DestinationMarker> spareMarkers = new List<DestinationMarker>();
        private static Action<UnitEntityData, Vector3, float?, float, float, bool> walkSlot;

        private static bool GroupSelected => FlightInput.CurrentCombatMode() == CombatMode.OutOfCombat
            && Game.Instance?.UI?.SelectionManager?.SelectedUnits?.Count > 1;

        private static bool EligibleFlyer(UnitEntityData unit)
        {
            if (unit == null || !FlightApi.IsHeldAirborne(unit) || !FlightInput.PartyControllable(unit)
                || !FlightPilot.PlayerDirected(unit) || FlyDescent.Descending(unit)) return false;
            var token = FlightApi.SourcedFlightOf(unit);
            return token != null && FlightSourceRegistry.IsActive(unit, token);
        }

        // One flyer supplies the initial value of the editor only. Position, support, height,
        // source, path ownership and movement are resolved separately for every selected slot.
        private static UnitEntityData MouseFlyer()
        {
            if (!GroupSelected) return DestinationFlyer();
            return Game.Instance.UI.SelectionManager.SelectedUnits.FirstOrDefault(EligibleFlyer);
        }

        private static bool SearchOwned(AimState state) => ReferenceEquals(aim, state)
            || (slots.TryGetValue(state.Unit.UniqueId, out var slot) && ReferenceEquals(slot.Order, state));

        // Kingmaker calls this overload only at the end of a right-button formation
        // drag. Preserve its latest accepted direction, including its short-drag fallback.
        private static readonly FieldInfo formationDirection = typeof(ClickGroundHandler).GetField("s_Direction",
            BindingFlags.Static | BindingFlags.NonPublic);

        private static bool GroundDragPrefix(Vector3 startDrag, ref bool __result)
        {
            if (!Ready || !FlightApi.Active || GamepadMode() || !GroupSelected || formationDirection == null) return true;
            var input = Peek();
            if (!DestinationContext(input) || input.OverUi || input.Shift || input.ModifierHeld
                || (pressedSelection != null && pressedSelection != SelectionKey())) return true;
            var flyer = MouseFlyer();
            if (flyer == null || !(formationDirection.GetValue(null) is Vector3 direction)) return true;
            var level = new DestinationPlan(FlightApi.OwnedAltitude(flyer).Value);
            __result = false;
            OrderFormation(startDrag, direction, level, input.Pointer);
            return false;
        }

        private static void OrderFormation(AimState anchor, Vector2 pointer) =>
            OrderFormation(anchor.DestinationPoint, ClickGroundHandler.GetDefaultDirection(anchor.DestinationPoint), anchor.Destination, pointer);

        private static void OrderFormation(Vector3 point, Vector3 direction, DestinationPlan edit, Vector2 pointer)
        {
            if (walkSlot == null)
            {
                var method = typeof(ClickGroundHandler).GetMethod("RunCommand", BindingFlags.NonPublic | BindingFlags.Static);
                if (method == null) { Clear("Formation control unavailable"); return; }
                walkSlot = (Action<UnitEntityData, Vector3, float?, float, float, bool>)Delegate.CreateDelegate(
                    typeof(Action<UnitEntityData, Vector3, float?, float, float, bool>), method);
            }
            var group = new List<FormationSlot>();
            ClickGroundHandler.MoveSelectedUnitsToPoint(point, direction, commandRunner:
                (unit, ground, speed, angle, delay, marker) => group.Add(new FormationSlot
                {
                    Unit = unit, Ground = ground, Speed = speed, Angle = angle, Delay = delay, Marker = marker,
                }));
            if (group.Count == 0) return;
            FormationSubmissions++;
            Clear(null);
            heldAfterConfirm = lastModifier;
            waitForIntent = waitAfterOrder = true;
            waitTurn = CurrentTurn();
            recoveryPointer = pointer;
            foreach (var slot in group)
            {
                var unit = slot.Unit;
                string id = unit.UniqueId;
                slots.Remove(id);
                if (!FlightApi.IsHeldAirborne(unit))
                {
                    if (vertical.ContainsKey(id) || FlightApi.LandingPending(unit)) continue;
                    if (GamePaused())
                    {
                        RememberCommands(unit);
                        slots[id] = slot;
                    }
                    else walkSlot(unit, slot.Ground, slot.Speed, slot.Angle, slot.Delay, slot.Marker);
                    continue;
                }
                if (!EligibleFlyer(unit) || !Replaceable(unit))
                {
                    BlockedSlot(unit, "cannot change course now");
                    continue;
                }
                float current = FlightApi.OwnedAltitude(unit).Value;
                var plan = edit.ForMember(current, FlightApi.FlightSerialOf(unit), FlightApi.SourcedFlightOf(unit), CurrentTurn());
                var state = BuildAim(unit, slot.Ground, plan, false);
                // Each member within the headroom over its own slot (owner item 10).
                state.Target = FloorProbe.HeadroomAt(unit, state.Ground).Clamp(plan.Height);
                state.CommitRequested = true;
                state.CommitDeadline = Time.realtimeSinceStartup + 1.5f;
                slot.Order = state;
                slots[id] = slot;
                if (!state.VerticalOnly && !GamePaused()) RequestRoute(state);
            }
        }

        private static void BlockedSlot(UnitEntityData unit, string reason)
        {
            OrdersRefused++;
            FlightInput.AppendToFresh(unit.CharacterName + ": " + reason, unit.CharacterName + ": " + reason);
        }

        private static void TickFormation()
        {
            if (slots.Count != 0)
            {
                foreach (var pair in slots.ToArray())
                {
                    FormationSlot slot = pair.Value;
                    if (!slots.TryGetValue(pair.Key, out var active) || active != slot) continue;
                    AimState state = slot.Order;
                    UnitEntityData unit = slot.Unit;
                    // A walker queued during a tactical pause still belongs to its original
                    // command list. A later Stop or Run removes just this unit's slot.
                    if (state == null)
                    {
                        if (!FlightInput.InOrdinaryPlay() || FlightInput.CurrentCombatMode() != CombatMode.OutOfCombat
                            || unit == null || unit.Destroyed || !FlightInput.PartyControllable(unit)
                            || !FlightPilot.PlayerDirected(unit) || FlightApi.IsHeldAirborne(unit)
                            || vertical.ContainsKey(pair.Key) || FlightApi.LandingPending(unit))
                        {
                            slots.Remove(pair.Key);
                            continue;
                        }
                        if (GamePaused()) continue;
                        slots.Remove(pair.Key);
                        if (unit.Descriptor.State.CanMove)
                            walkSlot(unit, slot.Ground, slot.Speed, slot.Angle, slot.Delay, slot.Marker);
                        else BlockedSlot(unit, "cannot walk now");
                        continue;
                    }
                    if (!EligibleFlyer(unit) || !state.Destination.Matches(FlightApi.FlightSerialOf(unit),
                        FlightApi.SourcedFlightOf(unit), CurrentTurn()) || !FlightInput.InOrdinaryPlay()
                        || FlightInput.CurrentCombatMode() != CombatMode.OutOfCombat)
                    {
                        slots.Remove(pair.Key);
                        continue;
                    }
                if (state.VerticalOnly)
                {
                    if (GamePaused()) continue;
                }
                else
                {
                    if (state.ResumeSearch || state.RouteRequest == 0)
                    {
                        if (GamePaused()) continue;
                        state.ResumeSearch = false;
                        state.CommitDeadline = Time.realtimeSinceStartup + 1.5f;
                        RequestRoute(state);
                    }
                    if (!VerificationExpired(state))
                    {
                        if (GamePaused()) { state.ResumeSearch = true; continue; }
                        ServeRouteSearch(state);
                    }
                    if (VerificationExpired(state))
                    {
                        slots.Remove(pair.Key);
                        BlockedSlot(unit, "route check timed out");
                        continue;
                    }
                    if (state.Waiting || RefreshMovingStart(state)) continue;
                }
                    slots.Remove(pair.Key);
                    float from = FlightApi.OwnedAltitude(unit).Value;
                    state.Target = FloorProbe.HeadroomAt(unit, state.Ground).Clamp(state.Destination.AtHandoff(from));
                    FollowFlyer(state);
                    AimQuote quote = Quote(from, state);
                    // A slot behind a low passage follows its planned course like the leader's own order (descend, pass low,
                    // climb back, or land and walk through), out of combat as every slot order (Pro review R3).
                    if (quote.Staged && quote.Allowed && !quote.Charged && quote.Pilot == null && state.Course != null)
                    {
                        RetireCourse(unit);
                        var run = new StagedRun
                        {
                            Unit = unit, Plan = state.Course, Pieces = state.CoursePieces, Quotes = state.CourseQuotes, Turn = CurrentTurn(),
                            Mode = FlightInput.CurrentCombatMode(), Flight = FlightApi.FlightSerialOf(unit),
                        };
                        stagedRuns.Remove(unit.UniqueId);
                        string refused = NextStage(run);
                        if (refused != null) { BlockedSlot(unit, refused); continue; }
                        stagedRuns[unit.UniqueId] = run;
                        OrdersCommitted++;
                        if (!slotMarkers.TryGetValue(pair.Key, out var planned)) slotMarkers[pair.Key] = planned = FormationMarker();
                        ShowSlot(pair.Key, planned, state.Ground, quote.ToHeight);
                        continue;
                    }
                    if (!quote.Allowed || quote.Charged || quote.Pilot != null)
                    {
                        if (quote.Refusal != AimPlan.NothingToDo)
                            BlockedSlot(unit, state.Waiting ? "route unavailable" : quote.Refusal ?? "requires an individual order");
                        continue;
                    }
                    if (quote.Sequence == AimSequence.VerticalOnly)
                    {
                        var result = OwnExecuteTo(unit, state.Target, from);
                        if (!result.Accepted) { BlockedSlot(unit, result.Refusal); continue; }
                    }
                    else
                    {
                        RetireCourse(unit);
                        LaunchCourse(unit, state.Route, state.Ground, quote.Passage != null ? quote.ToHeight : state.Target, from, quote, slot);
                    }
                    OrdersCommitted++;
                    if (!slotMarkers.TryGetValue(pair.Key, out var marker)) slotMarkers[pair.Key] = marker = FormationMarker();
                    ShowSlot(pair.Key, marker, state.Ground, state.Target);
                }
            }
            foreach (string id in slotMarkers.Keys.ToArray())
                if (!legs.ContainsKey(id) && !vertical.ContainsKey(id) && !stagedRuns.ContainsKey(id)) EndSlotMarker(id);
            TickSlotClovers();
        }

        // Recheck the actual first segment against the graph and the entire route against
        // physical clearance (Quote). Never keep retrying a search behind a moving actor.
        private static bool RefreshMovingStart(AimState state)
        {
            if (state.VerticalOnly || state.Route == null || state.Route.Count < 2
                || (state.Unit.Position - state.RouteFrom).To2D().magnitude <= 0.1f) return false;
            if (Reconnect(state)) return false;
            if (state.Refreshes++ >= 2 || Time.realtimeSinceStartup >= state.CommitDeadline) return false;
            RequestRoute(state);
            return true;
        }

        private static DestinationMarker FormationMarker()
        {
            EnsurePreview();
            if (spareMarkers.Count == 0) return new DestinationMarker("Formation");
            int last = spareMarkers.Count - 1;
            var marker = spareMarkers[last];
            spareMarkers.RemoveAt(last);
            return marker;
        }

        /// <summary>Formation markers and slot clovers shown now: planned slots, the formation preview, visible clovers (the lab).</summary>
        internal static int FormationMarkersShown => slotMarkers.Count + formationPreview.Count + slotClovers.Values.Count(c => c != null && c.Shown);

        private static void EndSlotMarker(string id)
        {
            if (slotClovers.TryGetValue(id, out OrderClover clover)) clover?.Hide();
            if (!slotMarkers.TryGetValue(id, out var marker)) return;
            marker.Hide();
            spareMarkers.Add(marker);
            slotMarkers.Remove(id);
        }

        private static void HideFormation()
        {
            foreach (var marker in formationPreview) { marker.Hide(); spareMarkers.Add(marker); }
            formationPreview.Clear();
        }

        private static void DrawFormation(AimState anchor)
        {
            int count = 0;
            var selected = Game.Instance.UI.SelectionManager.SelectedUnits;
            var party = Game.Instance.Player.ControllableCharacters.Where(u => u.IsDirectlyControllable).ToList();
            var point = anchor.DestinationPoint;
            PartyFormationHelper.FillFormationPositions(point, FormationAnchor.Front,
                ClickGroundHandler.GetDefaultDirection(point), party, selected);
            for (int i = 0; i < party.Count; i++)
            {
                var unit = party[i];
                if (!selected.Contains(unit)) continue;
                float height = FlightApi.OwnedAltitude(unit).GetValueOrDefault();
                if (height > 0 && anchor.Destination.Explicit) height = anchor.Target;
                if (formationPreview.Count == count) formationPreview.Add(FormationMarker());
                var marker = formationPreview[count++];
                marker.Show(PartyFormationHelper.ResultPositions[i], height, Neutral);
            }
            while (formationPreview.Count > count)
            {
                var marker = formationPreview[count];
                marker.Hide();
                spareMarkers.Add(marker);
                formationPreview.RemoveAt(count);
            }
        }
    }
}
