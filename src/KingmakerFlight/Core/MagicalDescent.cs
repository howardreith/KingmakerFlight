using System;

namespace KingmakerFlight.Core
{
    /// <summary>Why a flight's Fly spell effect went (Sprint 13 stage C).</summary>
    public enum SpellEnd
    {
        /// <summary>Its duration ran out (the game's own expiry, with no rule on the stack).</summary>
        Expired,

        /// <summary>A successful Dispel Magic removed this exact effect.</summary>
        Dispelled,

        /// <summary>Anything else (a recast replacing it, death, rest, a removal by another effect): not the spell's own ending.</summary>
        Other,
    }

    /// <summary>
    /// The Fly spell's end (PF1 Fly: "Should the spell duration expire while the subject is still aloft, the magic fails
    /// slowly. The subject floats downward 60 feet per round for 1d6 rounds"; a successful dispel ends it the same way).
    /// Flight's adaptation: on expiry or a successful dispel the flyer descends at 60 ft per round (3.048 m per second of
    /// game time) to the verified support under it, with no movement spent and no turn taken, and is then released. The
    /// 1d6-round grace allows at least 60 ft (18.288 m), more than the 9 m envelope Flight flies in, so the descent always
    /// reaches the ground and no fall is simulated. Every other end of the effect keeps its own existing release.
    /// </summary>
    public static class MagicalDescent
    {
        /// <summary>An ended effect can explain the descent only for the same flight.</summary>
        public static bool OwnsDisplay(string token, long serial, string bound, long current) =>
            token != null && serial == current && string.Equals(token, bound, StringComparison.Ordinal);

        /// <summary>
        /// Whether the descent's start stops the character's current move (Sprint 13 stage C, Codex R9-F1, R10): only a move
        /// Flight may cancel, by the ownership of the move running now: Flight's own leg command, or the player's own move (a
        /// character under the player's direct control, no AI command running). A compulsory move (frightened, panicked,
        /// confused, any other command the player did not give), including one that superseded a Flight leg, goes on; the
        /// descent only changes the height. The old leg's cleanup and single settlement do not depend on this.
        /// </summary>
        public static bool StopsMoveAtRemoval(bool currentMoveIsFlightsLeg, bool currentMoveIsPlayersOwn) => currentMoveIsFlightsLeg || currentMoveIsPlayersOwn;

        // Retiring the old order and interrupting its command can both run game callbacks.
        // Neither operation transfers our permission to stop an agent to a new command.
        public static bool EndOrderAtRemoval<T>(T observed, bool ownLeg, bool player, Action retire,
            Func<T> running, Action<T> interrupt, Action stopAgent) where T : class
        {
            retire();
            if (observed == null || !StopsMoveAtRemoval(ownLeg, player)) return false;
            T now = running();
            if (now != null && !ReferenceEquals(now, observed)) return false;
            if (now != null) interrupt(observed);
            now = running();
            if (now != null && !ReferenceEquals(now, observed)) return false;
            stopAgent();
            return true;
        }

        /// <summary>60 ft per round of 6 s, in metres per second.</summary>
        public const float MetresPerSecond = 60f * 0.3048f / 6f;

        /// <summary>The least height the 1d6-round grace allows (one round at 60 ft).</summary>
        public const float GraceMetres = 60f * 0.3048f;

        /// <summary>The cause from what was observed at the removal: a dispel rule naming this effect, any rule running, its end time reached.</summary>
        public static SpellEnd Classify(bool dispelRuleForThisEffect, bool otherRuleRunning, bool endTimeReached)
        {
            if (dispelRuleForThisEffect) return SpellEnd.Dispelled;
            if (!otherRuleRunning && endTimeReached) return SpellEnd.Expired;
            return SpellEnd.Other;
        }

        /// <summary>Whether this end descends (expiry or dispel), rather than taking the existing release.</summary>
        public static bool Descends(SpellEnd end) => end == SpellEnd.Expired || end == SpellEnd.Dispelled;

        /// <summary>The height the descent has reached after <paramref name="elapsedSeconds"/> of game time, never below zero.</summary>
        public static float HeightAfter(float fromHeight, float elapsedSeconds) => Math.Max(0f, fromHeight - MetresPerSecond * Math.Max(0f, elapsedSeconds));

        /// <summary>How long a descent from this height takes (game seconds): 9 m takes 2.953 s.</summary>
        public static float Seconds(float fromHeight) => Math.Max(0f, fromHeight) / MetresPerSecond;

        /// <summary>Whether the grace covers the drop (always, inside Flight's envelope).</summary>
        public static bool WithinGrace(float fromHeight) => fromHeight <= GraceMetres;

        /// <summary>The refusal of a player's order while the flyer drifts down.</summary>
        public const string Refusal = "the Fly spell has ended: the character is drifting down to the ground";
    }
}
