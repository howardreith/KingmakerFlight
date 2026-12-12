using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Each flyer's actual voluntary horizontal flight during its own turn (Sprint 07, the pilot's travel accounting).
    /// <para>
    /// The distance comes from the engine's own movement accounting: TurnController.TickMovement adds the seconds a unit
    /// actually moved in each tick to the turn's TimeMoved (a five-foot step included, and only movement the unit made
    /// itself: a teleport, a knockback, a preview agent, an animation or the camera never pass through it). Each frame, the
    /// increase of TimeMoved while Flight holds the acting unit airborne is added at the unit's speed in that frame; while
    /// it is on the ground the baseline follows without adding. Vertical changes and turn charges are spent on the
    /// movement cooldown directly and never appear in TimeMoved. A turn's record is made when the game starts the turn
    /// (TurnLifecycle.TurnStarted), with TimeMoved's baseline at zero and one normal move sampled then.
    /// </para>
    /// <para>
    /// The heading for a following order is the direction of the last horizontal movement the unit itself made this
    /// turn, airborne (a Flight route's last piece, or the game's own move).
    /// </para>
    /// </summary>
    internal static class FlightTravel
    {
        private static readonly TravelBook book = new TravelBook();

        private sealed class Tracking
        {
            public object Turn;
            public float LastTimeMoved;
            public Vector3 LastPosition;
            public bool LastAirborne;
        }

        private static readonly Dictionary<string, Tracking> tracking = new Dictionary<string, Tracking>(StringComparer.Ordinal);

        private static bool subscribed;

        internal static void Start()
        {
            if (subscribed) return;
            TurnLifecycle.TurnStarted += OnTurnStarted;
            subscribed = true;
        }

        internal static void Stop()
        {
            if (subscribed) TurnLifecycle.TurnStarted -= OnTurnStarted;
            subscribed = false;
            Reset();
        }

        internal static void Reset()
        {
            book.Clear();
            tracking.Clear();
        }

        private static void OnTurnStarted(UnitEntityData unit, TurnController turn)
        {
            if (unit == null || turn == null) return;
            book.For(unit.UniqueId, turn, () => FlyReadings.NormalMoveMetres(unit) ?? 0f);
            tracking[unit.UniqueId] = new Tracking { Turn = turn, LastTimeMoved = turn.TimeMoved, LastPosition = unit.Position, LastAirborne = FlightApi.IsHeldAirborne(unit) };
        }

        /// <summary>The acting unit's record for its current turn, or null (outside its own turn-based turn).</summary>
        internal static TurnTravel Current(UnitEntityData unit)
        {
            TurnController turn = Acting(unit);
            if (turn == null) return null;
            // A turn first seen here (Flight enabled mid-turn): its record starts now, from what the engine has counted.
            if (!tracking.TryGetValue(unit.UniqueId, out Tracking t) || !ReferenceEquals(t.Turn, turn))
            {
                book.For(unit.UniqueId, turn, () => FlyReadings.NormalMoveMetres(unit) ?? 0f);
                tracking[unit.UniqueId] = new Tracking { Turn = turn, LastTimeMoved = turn.TimeMoved, LastPosition = unit.Position, LastAirborne = FlightApi.IsHeldAirborne(unit) };
            }

            return book.Peek(unit.UniqueId, turn);
        }

        /// <summary>Per frame: adds the acting unit's airborne movement since the last frame.</summary>
        internal static void Tick()
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            if (unit == null || !FlightInput.PartyControllable(unit)) return;
            TurnTravel travel = Current(unit);
            if (travel == null || !tracking.TryGetValue(unit.UniqueId, out Tracking t)) return;
            float moved = turn.TimeMoved;
            bool airborne = FlightApi.IsHeldAirborne(unit);
            float delta = moved - t.LastTimeMoved;
            if (delta > 0f && airborne && t.LastAirborne)
            {
                travel.AddFlight(delta * unit.CurrentSpeedMps);
                Vector3 step = unit.Position - t.LastPosition;
                step.y = 0f;
                if (step.magnitude > 0.01f) travel.SetHeading(step.x, step.z);
            }

            t.LastTimeMoved = moved;
            t.LastPosition = unit.Position;
            t.LastAirborne = airborne;
        }

        /// <summary>The flyer's flight this turn, for the readout and tests: (airborne metres, normal move, has heading), or null.</summary>
        internal static TurnTravel Peek(UnitEntityData unit)
        {
            TurnController turn = Acting(unit);
            return turn == null ? null : book.Peek(unit.UniqueId, turn);
        }

        private static TurnController Acting(UnitEntityData unit)
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            return unit != null && turn?.Unit != null && string.Equals(turn.Unit.UniqueId, unit.UniqueId, StringComparison.Ordinal)
                && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting) ? turn : null;
        }
    }
}
