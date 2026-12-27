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
    /// Which frames count comes from the engine's own movement accounting: TurnController.TickMovement adds the seconds a
    /// unit actually moved in each tick to the turn's TimeMoved (a five-foot step included, and only movement the unit made
    /// itself: a teleport, a knockback, a preview agent, an animation or the camera never pass through it). In a frame in
    /// which TimeMoved grew while Flight held the acting unit airborne at the start of the frame, the unit's actual
    /// horizontal displacement is added (Codex review of S07-B: the engine moves a tick after counting it and snaps the
    /// last centimetres to the waypoint, so the time at the speed is not the distance), but never more than that time at
    /// the speed and 10 cm (anything beyond is not the unit's own movement). Vertical changes and turn charges are spent
    /// on the movement cooldown directly and never appear in TimeMoved. A turn's record is made when the game starts the
    /// turn (TurnLifecycle.TurnStarted), with one normal move sampled then. Nothing is tracked while the pilot is off.
    /// </para>
    /// <para>
    /// The heading for a following order is the direction of the last horizontal movement the unit itself made this
    /// turn, airborne, measured over at least 25 cm (whatever the frame rate), and set from a Flight route's last piece
    /// when the order arrives. A landing or a new takeoff clears it and any bend to continue.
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

            // Where the heading's measurement started (the unit's own airborne movement since then).
            public Vector3 HeadingAnchor;
        }

        /// <summary>Turn objects that replaced the same turn's and continued its record, since load (diagnostics and tests).</summary>
        public static int TurnsRebound { get; private set; }

        /// <summary>The unit's own airborne movement over which a heading is measured (metres).</summary>
        public const float HeadingSpanMetres = 0.25f;

        /// <summary>More displacement than the movement time at the speed allows, beyond this, is not the unit's own movement.</summary>
        public const float DisplacementSlackMetres = 0.1f;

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

        /// <summary>Only the per-frame tracking starts again (Flight disabled): each turn's record stays.</summary>
        internal static void ResetTracking() => tracking.Clear();

        private static void OnTurnStarted(UnitEntityData unit, TurnController turn)
        {
            if (unit == null || turn == null || !FlightApi.PilotEnabled) return;
            Begin(unit, turn);
        }

        private static void Begin(UnitEntityData unit, TurnController turn)
        {
            // A turn object the game did not start (it replaced the same turn's object outside StartTurn) continues the
            // record of the turn it replaced: its travel and failures are not reset (owner review of S07).
            if (!TurnLifecycle.WasStarted(turn) && !TurnLifecycle.InsideStartTurn && tracking.TryGetValue(unit.UniqueId, out Tracking before) && before.Turn != null && !ReferenceEquals(before.Turn, turn))
            {
                if (book.Rebind(unit.UniqueId, turn) != null)
                {
                    TurnsRebound++;
                    before.Turn = turn;
                    // The replacement's own movement counter starts from nothing: whatever it has counted is this turn's.
                    before.LastTimeMoved = 0f;
                    return;
                }
            }

            book.For(unit.UniqueId, turn, () => FlyReadings.NormalMoveMetres(unit), () => FlyReadings.OwnNormalMoveMetres(unit));
            tracking[unit.UniqueId] = new Tracking { Turn = turn, LastTimeMoved = turn.TimeMoved, LastPosition = unit.Position, HeadingAnchor = unit.Position, LastAirborne = FlightApi.IsHeldAirborne(unit) };
        }

        /// <summary>The acting unit's record for its current turn, or null (outside its own turn-based turn).</summary>
        internal static TurnTravel Current(UnitEntityData unit)
        {
            TurnController turn = Acting(unit);
            if (turn == null || !FlightApi.PilotEnabled) return null;
            // A turn first seen here (Flight enabled mid-turn): its record starts now, from what the engine has counted.
            if (!tracking.TryGetValue(unit.UniqueId, out Tracking t) || !ReferenceEquals(t.Turn, turn)) Begin(unit, turn);

            return book.Peek(unit.UniqueId, turn);
        }

        /// <summary>Per frame: adds the acting unit's airborne movement since the last frame.</summary>
        internal static void Tick()
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            if (unit == null || !FlightApi.IsHeldAirborne(unit) && !tracking.ContainsKey(unit.UniqueId)) return;
            TurnTravel travel = Current(unit);
            if (travel == null || !tracking.TryGetValue(unit.UniqueId, out Tracking t)) return;
            Advance(unit, turn, travel, t);
        }

        /// <summary>
        /// Whether the unit's movement now is its own voluntary movement: under the player's direct control and not panicked.
        /// A frightened flyer's flight is the game's: its baseline follows without adding travel or setting a heading
        /// (correction-round review).
        /// </summary>
        private static bool Voluntary(UnitEntityData unit)
        {
            try
            {
                return unit.IsDirectlyControllable && !unit.Descriptor.State.IsPanicked;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The unit's own airborne movement since the last sample, into its record.
        private static void Advance(UnitEntityData unit, TurnController turn, TurnTravel travel, Tracking t)
        {
            float moved = turn.TimeMoved;
            bool airborne = FlightApi.IsHeldAirborne(unit);
            float delta = moved - t.LastTimeMoved;
            Vector3 position = unit.Position;
            Vector3 step = position - t.LastPosition;
            step.y = 0f;
            // Movement in an interval that began airborne is flight, also when the flyer landed before this sample.
            if (delta > 0f && t.LastAirborne && Voluntary(unit))
            {
                float most = delta * unit.CurrentSpeedMps + DisplacementSlackMetres;
                travel.AddFlight(Math.Min(step.magnitude, most));
                Vector3 span = position - t.HeadingAnchor;
                span.y = 0f;
                if (span.magnitude >= HeadingSpanMetres)
                {
                    travel.SetHeading(span.x, span.z);
                    t.HeadingAnchor = position;
                }
            }
            else
            {
                // Displacement that was not the unit's own movement (or ground movement) starts a new heading measurement.
                t.HeadingAnchor = position;
            }

            // A landing or a takeoff: the flyer starts afresh (no incoming heading, no bend to continue). A takeoff also sets the
            // turn's threshold at the new flight's speed (Codex R1-F2: a turn begun on the ground, flown on the Fly spell).
            if (airborne != t.LastAirborne) travel.ClearHeading();
            if (airborne && !t.LastAirborne) travel.FlightBegan(FlyReadings.NormalMoveMetres(unit), FlightApi.FlyingOnSpell(unit));
            t.LastTimeMoved = moved;
            t.LastPosition = position;
            t.LastAirborne = airborne;
        }

        /// <summary>A Flight route arrived: the heading is its last piece (of the simplified course).</summary>
        internal static void Arrived(UnitEntityData unit, float headingX, float headingZ, bool hasHeading)
        {
            TurnTravel travel = Current(unit);
            if (travel == null) return;
            if (hasHeading) travel.SetHeading(headingX, headingZ);
            if (tracking.TryGetValue(unit.UniqueId, out Tracking t)) t.HeadingAnchor = unit.Position;
        }

        /// <summary>
        /// The flyer has made a turn of its route: the bend history is that turn's (its turning so far, what was paid, the
        /// check required), and the distance since it starts at zero and grows with the flight.
        /// </summary>
        /// <summary>The turn just recorded was made this far back along the flight (recorded late): the distance since it starts there.</summary>
        internal static void SinceTurnAlready(UnitEntityData unit, float metres)
        {
            TurnTravel travel = Current(unit);
            if (travel?.Prior != null && metres > 0f) travel.SetPrior(travel.Prior, metres);
        }

        internal static void TurnReached(UnitEntityData unit, ReachedTurn turn)
        {
            TurnTravel travel = Current(unit);
            if (travel == null) return;
            travel.Reach(turn);
            // The heading measurement starts again from here (the turn's own course is now the heading).
            if (tracking.TryGetValue(unit.UniqueId, out Tracking t)) t.HeadingAnchor = unit.Position;
        }

        /// <summary>
        /// The record of the unit's turn as that turn ends (TurnLifecycle.TurnEnding or TurnCleared): its movement up to
        /// this instant added first. A turn with no record (Flight was not tracking it) has flown nothing: a record is made
        /// with no travel.
        /// </summary>
        internal static TurnTravel Finish(UnitEntityData unit, TurnController turn)
        {
            if (unit == null || turn == null) return null;
            TurnTravel travel = book.Peek(unit.UniqueId, turn);
            // A replacement object that ends before Flight's next frame saw it continues the turn it replaced.
            if (travel == null && !TurnLifecycle.WasStarted(turn) && !TurnLifecycle.InsideStartTurn && tracking.TryGetValue(unit.UniqueId, out Tracking replaced) && replaced.Turn != null
                && !ReferenceEquals(replaced.Turn, turn) && book.Rebind(unit.UniqueId, turn) != null)
            {
                TurnsRebound++;
                replaced.Turn = turn;
                replaced.LastTimeMoved = 0f; // the replacement's own counter starts from nothing
                travel = book.Peek(unit.UniqueId, turn);
            }

            if (travel != null && tracking.TryGetValue(unit.UniqueId, out Tracking t) && ReferenceEquals(t.Turn, turn))
            {
                Advance(unit, turn, travel, t);
            }

            return travel ?? book.For(unit.UniqueId, turn, () => FlyReadings.NormalMoveMetres(unit), () => FlyReadings.OwnNormalMoveMetres(unit));
        }

        /// <summary>The flyer's flight this turn, for the readout and tests: (airborne metres, normal move, has heading), or null.</summary>
        internal static TurnTravel Peek(UnitEntityData unit)
        {
            TurnController turn = Acting(unit);
            return turn == null ? null : book.Peek(unit.UniqueId, turn);
        }

        private static TurnController Acting(UnitEntityData unit)
        {
            // Sprint 17: only while combat is turn-based. After a switch to real time the game can keep its last turn as current,
            // and that turn's record (its failed maneuvers) would refuse a real-time order after the lockout's round ended.
            if (FlightInput.CurrentCombatMode() != CombatMode.TurnBased) return null;
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            return unit != null && turn?.Unit != null && string.Equals(turn.Unit.UniqueId, unit.UniqueId, StringComparison.Ordinal)
                && (turn.Status == TurnController.TurnStatus.Preparing || turn.Status == TurnController.TurnStatus.Acting) ? turn : null;
        }
    }
}
