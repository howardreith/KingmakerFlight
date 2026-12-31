using System;
using System.Collections.Generic;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// When the maneuverability pilot's Fly checks apply to a flyer's order (Sprint 18, A): the pilot is on, the flight
    /// source has a qualified or profiled profile, and it is either the flyer's own turn-based turn or real-time combat.
    /// Every way of giving an order (an aimed order, a height key, the flight panel and the controller through it) asks
    /// this one rule, so a steep climb is checked whichever control made it. Turn budgets, five-foot steps and the
    /// refusal of the game's own moves stay with the turn-based turn.
    /// </summary>
    public static class ManeuverEligibility
    {
        public static bool ChecksApply(bool pilotOn, bool profileApplies, CombatMode mode, bool ownTurn) =>
            pilotOn && profileApplies && (mode == CombatMode.TurnBased && ownTurn || mode == CombatMode.RealTime);

        /// <summary>When a failed maneuver may be tried again, after "cannot be tried again ": the turn's end, or a real-time round's.</summary>
        public static string RetryAfter(CombatMode mode) => mode == CombatMode.RealTime ? "until this flyer completes a round of combat time" : "this turn";

        /// <summary>How long a failure blocks the maneuver, after "blocked ".</summary>
        public static string BlockedFor(CombatMode mode) => mode == CombatMode.RealTime ? "until this flyer completes a round of combat time" : "for the rest of this turn";
    }

    /// <summary>
    /// A climb by key under the pilot (Sprint 18, A3 and A4): the first press offers the check (its chance and how to
    /// confirm) and changes nothing; a second press within the window confirms that offer and rolls it once. Each flyer
    /// has its own offer, so one press over several selected flyers offers each its own risk and the next press confirms
    /// each unchanged one, never another flyer's. An offer does not survive a different combat mode, turn, flight, terms
    /// (speed and source), height, rise, any genuine command or Stop given to the flyer since (its command epoch), any combat-
    /// mode change since (the mode epoch), or a replaced order (an order that merely ended is not a replacement), and a worse
    /// risk (a lower modifier or a higher DC) needs a new offer.
    /// </summary>
    public sealed class ClimbConfirmations
    {
        public sealed class Offer
        {
            public string UnitId;
            public long Flight;
            public CombatMode Mode;

            /// <summary>The turn-based turn it was offered in (null in real time).</summary>
            public object Turn;

            /// <summary>The flight order the flyer was under when it was offered (null at rest).</summary>
            public object Order;

            /// <summary>
            /// The flyer's command epoch when offered (R1-F1): it counts every command run or interruption of the flyer's own
            /// command list that was not Flight's own issuing, so a replaced native walk, a Stop or a new order lapses the offer.
            /// </summary>
            public long CommandEpoch;

            /// <summary>The combat-mode epoch when offered: a mode change since, even a round trip back, lapses the offer.</summary>
            public long ModeEpoch;

            public string Terms;
            public float From;
            public float Rise;
            public int Modifier;
            public int Dc;

            /// <summary>Until when (real seconds) a press confirms it; set when it is offered.</summary>
            public float Until;
        }

        public enum Answer
        {
            /// <summary>A new offer: shown, nothing changed.</summary>
            Offered,

            /// <summary>The same climb, but its risk is now worse than offered: offered again with the new risk.</summary>
            Changed,

            /// <summary>The flyer's own unchanged offer, confirmed and used up: roll it.</summary>
            Confirmed,
        }

        private readonly Dictionary<string, Offer> offers = new Dictionary<string, Offer>(StringComparer.Ordinal);

        /// <summary>The offers waiting for a confirming press.</summary>
        public int Count => offers.Count;

        /// <summary>Whether the flyer <paramref name="unitId"/> has an offer a press at real time <paramref name="time"/> could still confirm.</summary>
        public bool Waiting(string unitId, float time) => unitId != null && offers.TryGetValue(unitId, out Offer offer) && time <= offer.Until;

        /// <summary>
        /// A press for the climb <paramref name="now"/> describes, at real time <paramref name="time"/>. Confirmed uses the
        /// flyer's offer up; otherwise <paramref name="now"/> becomes its offer until <paramref name="time"/> +
        /// <paramref name="window"/>. <paramref name="earlier"/> is the flyer's previous offer, if any.
        /// </summary>
        public Answer Press(Offer now, float time, float window, out Offer earlier)
        {
            if (now == null || now.UnitId == null) throw new ArgumentNullException(nameof(now));
            offers.TryGetValue(now.UnitId, out earlier);
            bool same = earlier != null && time <= earlier.Until && Same(earlier, now);
            bool worse = same && (now.Modifier < earlier.Modifier || now.Dc > earlier.Dc);
            if (same && !worse)
            {
                offers.Remove(now.UnitId);
                return Answer.Confirmed;
            }

            now.Until = time + window;
            offers[now.UnitId] = now;
            return worse ? Answer.Changed : Answer.Offered;
        }

        /// <summary>Whether <paramref name="later"/> is the climb <paramref name="offered"/> was offered for (its risk aside).</summary>
        public static bool Same(Offer offered, Offer later) =>
            offered.UnitId == later.UnitId && offered.Flight == later.Flight && offered.Mode == later.Mode && ReferenceEquals(offered.Turn, later.Turn)
            && offered.CommandEpoch == later.CommandEpoch && offered.ModeEpoch == later.ModeEpoch
            && (later.Order == null || ReferenceEquals(offered.Order, later.Order))
            && string.Equals(offered.Terms, later.Terms, StringComparison.Ordinal)
            && Math.Abs(offered.From - later.From) < 0.001f && Math.Abs(offered.Rise - later.Rise) < 0.001f;

        public void Clear() => offers.Clear();
    }
}
