using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>The end-of-turn outcome the pilot projects from a turn's actual flight (docs/MANEUVERABILITY.md).</summary>
    public enum SustainKind
    {
        /// <summary>Not aloft (landed, or the flight ended): no check is pending.</summary>
        None,

        /// <summary>More than half speed flown: no roll.</summary>
        Routine,

        /// <summary>More than zero and up to exactly half speed: DC 10 (pilot boundary: exactly half is DC 10).</summary>
        SlowFlight,

        /// <summary>No horizontal flight: DC 15, unless the source grants hover.</summary>
        Hover,

        /// <summary>No horizontal flight on a source that explicitly grants hover: no roll.</summary>
        HoverExempt,
    }

    /// <summary>The pilot's end-of-turn sustain rule.</summary>
    public static class SustainRules
    {
        /// <summary>Travel at or under this counts as none (the engine's own movement accounting has no jitter).</summary>
        public const float ZeroMetres = 0.001f;

        /// <summary>The comparison's own rounding (metres) at exactly half speed.</summary>
        public const float BoundaryRounding = 0.0001f;

        /// <summary>
        /// The outcome for a turn's actual flight. With the normal move unknown (<paramref name="normalMoveMetres"/> null:
        /// the game's speed could not be read) any flight short of none is slow flight, DC 10: the threshold is never taken
        /// as zero, which would make every flight routine (owner review of S07).
        /// </summary>
        public static SustainKind Classify(bool aloft, float airborneMetres, float? normalMoveMetres, bool automaticHover)
        {
            if (!aloft) return SustainKind.None;
            if (airborneMetres <= ZeroMetres) return automaticHover ? SustainKind.HoverExempt : SustainKind.Hover;
            if (!normalMoveMetres.HasValue) return SustainKind.SlowFlight;
            return airborneMetres <= normalMoveMetres.Value / 2f + BoundaryRounding ? SustainKind.SlowFlight : SustainKind.Routine;
        }

        /// <summary>How much an outcome risks: no check 0, slow flight 1, hover 2.</summary>
        public static int Severity(SustainKind kind) => kind == SustainKind.Hover ? 2 : kind == SustainKind.SlowFlight ? 1 : 0;

        public static int? Dc(SustainKind kind) => kind == SustainKind.Hover ? FlyRules.HoverDc : kind == SustainKind.SlowFlight ? FlyRules.SlowFlightDc : (int?)null;

        public static string Name(SustainKind kind)
        {
            switch (kind)
            {
                case SustainKind.Hover: return "Hover";
                case SustainKind.SlowFlight: return "Slow flight";
                case SustainKind.Routine: return "Routine flight";
                case SustainKind.HoverExempt: return "Hover (exempt)";
                default: return "Not aloft";
            }
        }
    }

    /// <summary>
    /// One unit's flight during one of its own turns (Sprint 07): the actual voluntary horizontal distance it has flown,
    /// the heading it arrived with from its last voluntary order, the threshold for staying aloft, and the maneuvers that
    /// have already failed this turn. A new turn is a new record: nothing carries over, and nothing in the turn (selection,
    /// splitting a move, cancelling, pausing, landing and taking off) can reset it.
    /// </summary>
    public sealed class TurnTravel
    {
        private readonly HashSet<string> failed = new HashSet<string>(StringComparer.Ordinal);

        public TurnTravel(string unitId, object turnIdentity, float? normalMoveMetres)
            : this(unitId, turnIdentity, normalMoveMetres, normalMoveMetres)
        {
        }

        /// <summary>
        /// A turn whose current threshold (<paramref name="normalMoveMetres"/>, at the speed a flight would use now) and the
        /// unit's own baseline (<paramref name="ownNormalMoveMetres"/>, at its own speed, as before Sprint 13) are read at its
        /// start; a flight other than on the Fly spell is judged at the baseline (Codex R3-F1).
        /// </summary>
        public TurnTravel(string unitId, object turnIdentity, float? normalMoveMetres, float? ownNormalMoveMetres)
        {
            UnitId = unitId;
            Turn = turnIdentity;
            NormalMoveMetres = normalMoveMetres.HasValue && normalMoveMetres.Value > 0f ? normalMoveMetres : null;
            OwnNormalMoveMetres = ownNormalMoveMetres.HasValue && ownNormalMoveMetres.Value > 0f ? ownNormalMoveMetres : null;
        }

        /// <summary>The unit's own normal move at the turn's start (its speed without the Fly spell): the Wings' threshold.</summary>
        public float? OwnNormalMoveMetres { get; }

        public string UnitId { get; }

        /// <summary>The turn this record belongs to (rebound when the game replaces the same turn's object: <see cref="TravelBook.Rebind"/>).</summary>
        public object Turn { get; internal set; }

        /// <summary>
        /// One normal move, sampled when the turn was first seen and again when a flight begins in it (the flight's own source
        /// decides its speed: a turn begun on the ground and flown on the Fly spell is judged at the spell's speed). Any other
        /// speed change in the turn does not move the threshold. Null when it could not be read: unknown, never zero.
        /// </summary>
        public float? NormalMoveMetres { get; private set; }

        /// <summary>
        /// A flight begins in this turn (a takeoff): its normal move, read at that flight's speed, becomes the threshold. The
        /// distance flown, the failures and the bends recorded so far are kept.
        /// </summary>
        public void FlightBegan(float? normalMoveMetres) => FlightBegan(normalMoveMetres, true);

        /// <summary>
        /// As <see cref="FlightBegan(float?)"/> for a flight on the Fly spell (<paramref name="onSpell"/>). Any other flight
        /// (the Wings) is judged at the turn's own baseline, read at its start, as before Sprint 13: a speed change before its
        /// takeoff does not move it (Codex R2-F2), and a Wings flight after a spell flight in the same turn returns to it (R3-F1).
        /// </summary>
        public void FlightBegan(float? normalMoveMetres, bool onSpell)
        {
            if (onSpell)
            {
                if (normalMoveMetres.HasValue && normalMoveMetres.Value > 0f) NormalMoveMetres = normalMoveMetres;
            }
            else if (OwnNormalMoveMetres.HasValue)
            {
                NormalMoveMetres = OwnNormalMoveMetres;
            }
        }

        public float? HalfSpeedMetres => NormalMoveMetres / 2f;

        /// <summary>The voluntary horizontal distance flown this turn while airborne, in metres.</summary>
        public float AirborneMetres { get; private set; }

        public bool HasHeading { get; private set; }

        public float HeadingX { get; private set; }

        public float HeadingZ { get; private set; }

        /// <summary>Adds flown distance (never negative).</summary>
        public void AddFlight(float metres)
        {
            if (!(metres > 0f) || float.IsNaN(metres) || float.IsInfinity(metres)) return;
            AirborneMetres += metres;
            MetresSincePrior += metres;
        }

        /// <summary>The bend the flyer's last order ended in (for the next order this turn), or null.</summary>
        public PriorBend Prior { get; private set; }

        /// <summary>The airborne distance flown since that bend's last turn.</summary>
        public float MetresSincePrior { get; private set; }

        /// <summary>An order arrived: the bend its route ended in, and how far before its end that bend's last turn was (or none).</summary>
        public void SetPrior(PriorBend prior, float metresSince)
        {
            Prior = prior;
            MetresSincePrior = prior == null ? 0f : Math.Max(0f, metresSince);
        }

        /// <summary>
        /// A turn of the flyer's route was reached: the bend history is that turn's, the distance since starts at zero (or
        /// goes on, for an earlier bend settled without a turn), and the heading is the course after it.
        /// </summary>
        public void Reach(ReachedTurn turn)
        {
            Prior = turn.State;
            if (!turn.KeepsDistance) MetresSincePrior = 0f;
            if (Math.Abs(turn.OutX) + Math.Abs(turn.OutZ) > 1e-6f) SetHeading(turn.OutX, turn.OutZ);
        }

        /// <summary>
        /// The flyer landed or took off again (Codex review of S07-B): it starts afresh, with no incoming heading and no
        /// bend to continue. Its distance flown this turn stays.
        /// </summary>
        public void ClearHeading()
        {
            HasHeading = false;
            HeadingX = HeadingZ = 0f;
            Prior = null;
            MetresSincePrior = 0f;
        }

        /// <summary>The heading the next voluntary order this turn starts from.</summary>
        public void SetHeading(float x, float z)
        {
            if (Math.Abs(x) + Math.Abs(z) < 1e-6f) return;
            HasHeading = true;
            HeadingX = x;
            HeadingZ = z;
        }

        /// <summary>A maneuver (its key, e.g. the plan's signature) failed this turn: it is not offered a free reroll.</summary>
        public void MarkFailed(string maneuverKey)
        {
            if (maneuverKey != null) failed.Add(maneuverKey);
        }

        public bool HasFailed(string maneuverKey) => maneuverKey != null && failed.Contains(maneuverKey);

        /// <summary>The maneuvers failed this turn (read-only view).</summary>
        public ICollection<string> FailedManeuvers => new List<string>(failed);

        /// <summary>Whether any maneuver failed this turn (a failed order blocks a reroll of the same maneuver by any input path).</summary>
        public bool AnyFailed => failed.Count > 0;

        public SustainKind Sustain(bool aloft, bool automaticHover) => SustainRules.Classify(aloft, AirborneMetres, NormalMoveMetres, automaticHover);
    }

    /// <summary>The current turn's travel record for each unit (a new turn identity starts a new record).</summary>
    public sealed class TravelBook
    {
        private readonly Dictionary<string, TurnTravel> records = new Dictionary<string, TurnTravel>(StringComparer.Ordinal);

        /// <summary>The record for this unit and turn, made (with the threshold sampled now) when the turn is new.</summary>
        public TurnTravel For(string unitId, object turnIdentity, Func<float?> normalMoveMetres) => For(unitId, turnIdentity, normalMoveMetres, null);

        /// <summary>As above, with the unit's own baseline read beside it (null: the same reading).</summary>
        public TurnTravel For(string unitId, object turnIdentity, Func<float?> normalMoveMetres, Func<float?> ownNormalMoveMetres)
        {
            if (unitId == null || turnIdentity == null) return null;
            if (records.TryGetValue(unitId, out TurnTravel existing) && ReferenceEquals(existing.Turn, turnIdentity)) return existing;
            float? normal = normalMoveMetres?.Invoke();
            var made = new TurnTravel(unitId, turnIdentity, normal, ownNormalMoveMetres == null ? normal : ownNormalMoveMetres());
            records[unitId] = made;
            return made;
        }

        /// <summary>
        /// The game replaced the object of the same turn (not a new turn): the unit's record moves to the new object, with its
        /// travel, heading, bend and failed maneuvers (owner review of S07). Returns the record, or null when there is none.
        /// </summary>
        public TurnTravel Rebind(string unitId, object newTurnIdentity)
        {
            if (unitId == null || newTurnIdentity == null || !records.TryGetValue(unitId, out TurnTravel existing)) return null;
            existing.Turn = newTurnIdentity;
            return existing;
        }

        /// <summary>The record for this unit's current turn if it exists (never made here).</summary>
        public TurnTravel Peek(string unitId, object turnIdentity) =>
            unitId != null && records.TryGetValue(unitId, out TurnTravel existing) && ReferenceEquals(existing.Turn, turnIdentity) ? existing : null;

        public void Clear() => records.Clear();

        public int Count => records.Count;
    }
}
