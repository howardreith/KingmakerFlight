using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    internal static partial class FlightAim
    {
        // The game's walk a ground click started, for the walk ownership (Core.WalkOwnership, Pro F1): its identity at the
        // click and the game's state read for it.
        private sealed class NativeWalk
        {
            internal readonly UnitEntityData Unit;
            internal readonly UnitCommands Commands;
            private readonly WalkIdentity identity;

            internal NativeWalk(UnitEntityData unit, object acting)
            {
                Unit = unit;
                Commands = unit.Commands;
                identity = new WalkIdentity(acting, FlightApi.FlightSerialOf(unit), unit.Commands);
            }

            internal UnitMoveTo Move
            {
                get => (UnitMoveTo)identity.Move;
                set => identity.Move = value;
            }

            internal bool Current => identity.Current(Read());

            private WalkReading Read()
            {
                bool present = Unit != null && !Unit.Destroyed;
                UnitCommands commands = present ? Unit.Commands : null;
                UnitMoveTo move = commands?.Move;
                return new WalkReading(present, CurrentTurn(), present ? FlightApi.FlightSerialOf(Unit) : -1, commands, move,
                    move != null && move.CreatedByPlayer, move == null || move.IsFinished, move?.ForcedPath != null, commands != null && commands.HasAiCommand());
            }
        }

        private static readonly WalkOwnership<NativeWalk> walks = new WalkOwnership<NativeWalk>(w => w.Unit, w => w.Commands, w => w.Move);

        private static NativeWalk nativeWalk => walks.Tracked;

        private static void GroundClickPostfix(NativeWalk __state)
        {
            try { GroundClickPostfixUnguarded(__state); }
            catch (Exception exception) { NoteGroundClickError("postfix", exception); }
        }

        private static void GroundClickPostfixUnguarded(NativeWalk __state)
        {
            if (__state == null) return;
            __state.Move = __state.Commands.Move;
            walks.AfterClick(__state, __state.Current);
            // The game's own turn-based move keeps its path and price, but its floor pointer gives way to the indicator at
            // the aerial endpoint (owner item 1; Pro review R19): the game hides its pointer for a move that shows no marker.
            float? height = nativeWalk == null ? null : FlightApi.OwnedAltitude(nativeWalk.Unit);
            if (height.HasValue && FloorProbe.Low(nativeWalk.Move.Target, nativeWalk.Move.Target.y, out var floor))
            {
                nativeWalk.Move.ShowTargetMarker = false;
                ShowOrderMarker(nativeWalk.Unit, floor.point, height.Value, false);
            }
        }

        // Capture the running order with the displayed quote, before an
        // asynchronous validation can advance the unit or replace the command.
        private static object MovingOwner(AimState state)
        {
            var unit = state.Unit;
            if (state.Mode == CombatMode.RealTime || !ReferenceEquals(state.Turn, CurrentTurn())
                || !Replaceable(unit)) return null;
            if (vertical.TryGetValue(unit.UniqueId, out var rise) && rise.Unit == unit && rise.Motion.CanRedirect
                && rise.Motion.Height == FlightApi.OwnedAltitude(unit) && (unit.Position - rise.Anchor).To2D().magnitude <= .05f)
                return rise;
            if (legs.TryGetValue(unit.UniqueId, out var leg) && ReferenceEquals(leg.Unit, unit)
                && leg.Move != null && !leg.Move.IsFinished && ReferenceEquals(leg.Move, unit.Commands.Move)
                && (leg.Exploration == null || leg.Exploration.At(unit.Position.x, unit.Position.z))
                && !leg.HeightInstructed && !leg.BlockedAt.HasValue && !leg.GlideHeld) return leg;
            if (state.Mode == CombatMode.TurnBased && !state.Pad && state.Destination?.Explicit == true
                && !DestinationMode && !FlightApi.PilotEnabled && !NativeStepSelected()
                // Continuation 2 (R46, s17-h8 20261225T120809Z): not the move's IsRunning. The game starts a UnitMoveTo only
                // when it has arrived (UnitCommand.Start needs the unit close enough), so a walk under way never reads as
                // running; Current already requires the move unfinished and the current one.
                && ReferenceEquals(nativeWalk?.Unit, unit) && nativeWalk.Current
                && FlightPilot.PlayerDirected(unit)) return nativeWalk;
            return null;
        }

        // R46 diagnostics (the lab): why the running order is not the aim's moving owner (the first condition that fails).
        internal static string MovingOwnerWhy()
        {
            AimState state = aim;
            if (state == null) return "no aim";
            var unit = state.Unit;
            if (MovingOwner(state) != null) return "owner: " + MovingOwner(state).GetType().Name;
            if (state.Mode == CombatMode.RealTime) return "real-time combat";
            if (!ReferenceEquals(state.Turn, CurrentTurn())) return "another turn";
            if (!Replaceable(unit)) return "not replaceable";
            if (!legs.TryGetValue(unit.UniqueId, out var leg)) return "no leg of Flight's (" + (nativeWalk == null ? "no native walk" : "native walk not eligible: " + NativeWalkWhy(state)) + ")";
            return !ReferenceEquals(leg.Unit, unit) ? "leg of another unit" : leg.Move == null ? "leg has no move" : leg.Move.IsFinished ? "leg move finished"
                : !ReferenceEquals(leg.Move, unit.Commands.Move) ? "leg move is not the current move"
                : leg.Exploration != null && !leg.Exploration.At(unit.Position.x, unit.Position.z) ? "exploration walk not at the flyer (" + leg.Exploration.Why(unit.Position.x, unit.Position.z) + ")"
                : leg.HeightInstructed ? "height instructed" : leg.BlockedAt.HasValue ? "blocked" : leg.GlideHeld ? "glide held" : "unknown";
        }

        // Which of the native walk's owner conditions fails (diagnostics, the lab).
        private static string NativeWalkWhy(AimState state)
        {
            var unit = state.Unit;
            var walk = nativeWalk;
            var move = walk?.Move;
            var reasons = new List<string>();
            if (state.Mode != CombatMode.TurnBased) reasons.Add("not turn-based");
            if (state.Pad) reasons.Add("pad");
            if (state.Destination?.Explicit != true) reasons.Add("no explicit height");
            if (DestinationMode) reasons.Add("destination controls on");
            if (FlightApi.PilotEnabled) reasons.Add("pilot on");
            if (NativeStepSelected()) reasons.Add("five-foot step");
            if (!ReferenceEquals(walk?.Unit, unit)) reasons.Add("another unit's walk");
            if (move == null) reasons.Add("no move");
            else
            {
                if (!move.CreatedByPlayer) reasons.Add("move not the player's");
                if (move.IsFinished) reasons.Add("move finished");
                if (move.ForcedPath != null) reasons.Add("move has a forced path");
                if (!ReferenceEquals(move, unit.Commands.Move)) reasons.Add("move not current");
            }
            if (unit.Commands.HasAiCommand()) reasons.Add("an AI command");
            if (walk != null && !walk.Current && reasons.Count == 0) reasons.Add("another turn or flight");
            if (!FlightPilot.PlayerDirected(unit)) reasons.Add("not player-directed");
            return reasons.Count == 0 ? "none found" : string.Join(", ", reasons.ToArray());
        }

        // Each tick checks the exact order. Ending this review cannot resume an
        // independent UI hold or stop a replacement on the same character.
        private static bool Reviewing(UnitEntityData unit, object order)
        {
            var state = aim;
            // The review's own conditions are AimConfirmation.Holds (round 12); the game's follow.
            return state != null && ReferenceEquals(unit, state.Unit) && state.C.Holds(order, Time.realtimeSinceStartup)
                && MatchesDestination(unit) && FlightSourceRegistry.IsActive(unit, FlightApi.SourcedFlightOf(unit))
                && ReferenceEquals(MovingOwner(state), order);
        }

        internal static bool ReviewingWalk(UnitEntityData unit) =>
            legs.TryGetValue(unit.UniqueId, out var leg) ? Reviewing(unit, leg) : Reviewing(unit, nativeWalk);

        // Exploration has no TimeMoved. Measure only steps made inside the
        // actual agent tick on this command. A teleport between ticks, an
        // oversized step or a command replacement breaks this continuity.
        // Sprint 18 (B): the tick is judged on the agent's own position. The game's movement controller copies the agent's
        // position into the unit's only after TickMovement returns, so the unit's position read around the tick is the
        // previous tick's: the whole step then appeared between ticks and was judged against the next frame's delta, and a
        // shorter next frame broke a genuine walk (s18-c1 trace).
        internal static void WalkTick(UnitEntityData unit, bool before, Vector3? agentAt = null)
        {
            if (!legs.TryGetValue(unit.UniqueId, out var leg) || leg.Exploration == null
                || !ReferenceEquals(leg.Unit, unit) || leg.Move == null) return;
            var data = unit.Position;
            var at = agentAt ?? data;
            bool owns = before && ReferenceEquals(unit.Commands.Move, leg.Move) && !leg.Move.IsFinished && leg.Cancelled == null;
            float allowance = before ? StepAllowanceMetres(leg, true) : StepAllowanceMetres(leg);
            float gap = leg.Exploration.Distance(at.x, at.z);
            if (before) leg.Exploration.Begin(at.x, at.z, owns, allowance);
            else leg.Exploration.End(at.x, at.z, allowance);
            NoteWalkTick(unit, before, owns, gap, allowance, leg.Exploration.Broken, agentAt.HasValue ? (agentAt.Value - data).To2D().magnitude : -1f);
        }

        // Sprint 18 (B), diagnostics for the lab: the latest ticks of exploration walks, in order, with the frame, the game's
        // and Unity's deltas, the move seen since the last followed point and the allowance it was judged against.
        internal static readonly List<string> WalkTicks = new List<string>();

        /// <summary>Whether walk ticks are traced (off unless the lab switches it on: no string per tick in ordinary play; R1-F15).</summary>
        internal static bool TraceWalkTicks;

        private static void NoteWalkTick(UnitEntityData unit, bool before, bool owns, float gap, float allowance, bool broken, float agentOff)
        {
            if (!TraceWalkTicks) return;
            try
            {
                var plain = System.Globalization.CultureInfo.InvariantCulture;
                WalkTicks.Add(Time.frameCount + " " + unit.CharacterName + (before ? " begin" : " end") + (before && !owns ? "(not owned)" : "")
                    + " gap=" + gap.ToString("0.0000", plain) + " allow=" + allowance.ToString("0.0000", plain)
                    + " gameDt=" + (Game.Instance?.TimeController?.DeltaTime ?? 0f).ToString("0.00000", plain) + " unityDt=" + Time.deltaTime.ToString("0.00000", plain)
                    + " speed=" + unit.CurrentSpeedMps.ToString("0.000", plain) + " agentOff=" + agentOff.ToString("0.0000", plain) + (broken ? " BROKEN" : ""));
                if (WalkTicks.Count > 48) WalkTicks.RemoveAt(0);
            }
            catch (Exception) { }
        }

        // Codex R2 (R1-F11), diagnostics for the lab: the handoff's events in the order they happen, each with a sequence
        // number, the frame, the unit, the turn's movement seconds and remaining time, and what happened: a movement tick of
        // the agent (begin and end, its command and position, whether the review held it or a confirmation was pending), a
        // tick the review held back, the aim's own notes, an expiry, a cancellation, the commit and the retired course. Off
        // unless the lab switches it on (no string per tick in ordinary play).
        internal static readonly List<string> HandoffEvents = new List<string>();

        internal static bool TraceHandoff;

        private static int handoffSequence;

        internal static void NoteHandoff(UnitEntityData unit, string what)
        {
            if (!TraceHandoff) return;
            try
            {
                var plain = System.Globalization.CultureInfo.InvariantCulture;
                var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                HandoffEvents.Add(++handoffSequence + "|" + Time.frameCount + "|" + (unit?.UniqueId ?? "-") + "|"
                    + (turn == null ? "-" : turn.TimeMoved.ToString("0.00000", plain)) + "|" + (turn == null ? "-" : turn.GetRemainingTime().ToString("0.00000", plain))
                    + "|" + what);
                if (HandoffEvents.Count > 400) HandoffEvents.RemoveAt(0);
            }
            catch (Exception) { }
        }

        /// <summary>A movement tick's event (the lab): its command, the agent's position, and the review's and the confirmation's state.</summary>
        internal static void NoteHandoffTick(UnitEntityData unit, string kind, Vector3 at)
        {
            if (!TraceHandoff || unit == null) return;
            var plain = System.Globalization.CultureInfo.InvariantCulture;
            NoteHandoff(unit, kind + " cmd=" + CommandId(unit.Commands.Move) + " at=" + at.x.ToString("0.0000", plain) + "," + at.z.ToString("0.0000", plain)
                + " review=" + (ReviewingWalk(unit) ? 1 : 0) + " pending=" + (CommitPending ? 1 : 0));
        }

        /// <summary>Whether a redirect's review holds the aimed flyer's moving order now (the lab; Codex R2, R1-F11).</summary>
        internal static bool HoldingForReview => aim?.Unit != null && ReviewingWalk(aim.Unit);

        private static float MovementSample(object owner) =>
            (owner as PendingLeg)?.Exploration?.Metres
            ?? Game.Instance?.TurnBasedCombatController?.CurrentTurn?.TimeMoved ?? 0f;

        private static bool Continuing(AimState state)
        {
            if (state.ApprovedOwner == null || !ReferenceEquals(state.ApprovedOwner, MovingOwner(state))) return false;
            float distance = (state.Unit.Position - state.ShownFrom).To2D().magnitude;
            if (state.ApprovedOwner is RiseOrDescent) return distance <= .05f;
            float elapsed = MovementSample(state.ApprovedOwner) - state.ApprovedMovement;
            if (state.Mode == CombatMode.OutOfCombat) return elapsed >= 0f && distance <= elapsed + .01f;
            return elapsed >= 0f && distance <= FlightTravel.DisplacementSlackMetres + elapsed * state.Unit.CurrentSpeedMps;
        }

        // An offer drawn in the last frames of an order that has since ended names that order as its owner. Once it is
        // over and the flyer stands where the offer was drawn, the offer is an order from rest (owner item 6).
        private static void SettleEndedOwner(AimState state)
        {
            object owner = state.ApprovedOwner;
            if (owner == null || ReferenceEquals(owner, MovingOwner(state))) return;
            string id = state.Unit.UniqueId;
            bool ended = owner is PendingLeg leg ? !legs.TryGetValue(id, out var current) || !ReferenceEquals(current, leg) || leg.Move == null || leg.Move.IsFinished
                : owner is RiseOrDescent rise ? !vertical.TryGetValue(id, out var running) || !ReferenceEquals(running, rise)
                : !(owner is NativeWalk walk) || !walk.Current;
            if (ended && (state.Unit.Position - state.ShownFrom).To2D().magnitude <= .1f) state.ApprovedOwner = null;
        }

        private static bool SameApprovedPath(AimState state)
        {
            if (!Continuing(state))
                return (state.Unit.Position - state.ShownFrom).To2D().magnitude <= .1f
                    && SameRoute(state.FoundRoute, state.ShownFoundRoute);
            if (state.ShownRoute == null || state.ShownRoute.Count < 2 || state.Route == null) return false;
            var start = state.Unit.Position - Vector3.up * (FlightApi.OwnedAltitude(state.Unit) ?? 0f);
            // A new search still has to match every remaining piece. Only the
            // initial connector can shorten while following the approved path.
            if (!ConnectorOnRoute(start, state.ShownRoute[1], state.ShownRoute)
                && !(state.ShownRoute.Count == 2 && DirectStickRoute(state, start))
                && !AlongFirstPiece(state, start, state.ShownRoute, state.ShownFoundRoute)) return false;
            var shown = new List<Vector3>(state.ShownRoute) { [0] = start };
            var fresh = new List<Vector3>(state.Route) { [0] = start };
            return SameRegion(state.Unit, state.GroundNode) && SameRoute(fresh, shown);
        }

        // A reversal can carry a moving start outside the old segment even
        // when there is no bend. Only a measured exploration walk may extend
        // this single segment. Check the full line from the current footprint.
        private static bool DirectStickRoute(AimState state, Vector3 start) =>
            state.Pad && state.Mode == CombatMode.OutOfCombat && state.Route.Count == 2
            && MovingOwner(state) is PendingLeg && SameRegion(state.Unit, state.GroundNode)
            && (ObstacleAnalyzer.TraceAlongNavmesh(start, state.Route[1]) - state.Route[1]).sqrMagnitude < .000001f;

        // R46: a moving flyer's route still holds while the flyer is on the line of the route's first piece (a reversal moves
        // backwards along it) and the straight line to the route's next point is walkable (AimRoute.KeepsFirstPiece). One rule
        // for the mouse and the pad, in combat and out of it.
        private static bool AlongFirstPiece(AimState state, Vector3 start, List<Vector3> route, List<Vector3> found)
        {
            if (route == null || route.Count < 2 || found == null || found.Count < 1) return false;
            Vector3 next = route[1], origin = found[0];
            return SameRegion(state.Unit, state.GroundNode)
                && AimRoute.KeepsFirstPiece(new RoutePoint(origin.x, origin.y, origin.z), new RoutePoint(next.x, next.y, next.z), new RoutePoint(start.x, start.y, start.z))
                && (ObstacleAnalyzer.TraceAlongNavmesh(start, next) - next).sqrMagnitude < .000001f;
        }

        private static bool Reconnect(AimState state)
        {
            if (state.Route == null || state.Route.Count < 2) return false;
            var start = state.Unit.Position - Vector3.up * (FlightApi.OwnedAltitude(state.Unit) ?? 0f);
            Vector3 next = state.Route[1];
            if (!DirectStickRoute(state, start) && !AlongFirstPiece(state, start, state.Route, state.FoundRoute) && (!SameRegion(state.Unit, state.GroundNode)
                || (ObstacleAnalyzer.TraceAlongNavmesh(start, next) - next).sqrMagnitude >= .000001f
                || !ConnectorOnRoute(start, next, state.Route))) return false;
            state.RouteFrom = state.Unit.Position;
            return true;
        }
    }
}
