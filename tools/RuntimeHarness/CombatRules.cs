using System;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 19 (A1, A2): the verdicts of the combat reliability cells, without game types, so each can be driven offline.
    /// Every cell is judged on readings taken on the acting unit's own turn, from a player's click on the target; a walker
    /// with Flight disabled on the same unit, site and placement is the counterfactual an airborne result is compared with.
    /// </summary>
    public static class CombatRules
    {
        /// <summary>
        /// Horizontal clearance (m) the combat site's centre keeps from every point an active script zone contains. s19 base-4
        /// (20261229T034134Z): the camp's dialogue zone reports bounds 2.4 m across, 14.5 m from the open spot, yet contains
        /// ground within 9 m of it; clearance is measured from sampled membership, not bounds.
        /// </summary>
        public const float SiteClearance = 20f;

        /// <summary>Horizontal buffer (m) a placement or spending line keeps from every active script zone.</summary>
        public const float LineBuffer = 3f;

        /// <summary>
        /// The fight's footprint (11 m radius, samples 2 m apart): ground under every sample, at most 15% not walkable, a
        /// walkable core within 3 m of the site whose ground spans at most 0.6 m, natural terrain spanning at most 3 m with
        /// neighbour steps of at most 1 m, 6 m of open sky over the core, and no enemy nearby before the fight is spawned. The
        /// altitude scenarios' stricter level ground (1.5 m span, 0.3 m core) is met by one spot of the open area only, inside
        /// the dialogue zone's reach.
        /// </summary>
        public static bool CombatFootprint(int expected, int samples, int missingGround, int unwalkable, int coreSamples, int coreUnwalkable,
            float? coreSpan, float? groundSpan, float? neighbourStep, float? columnClearance, int? hostiles) =>
            CombatFootprintMiss(expected, samples, missingGround, unwalkable, coreSamples, coreUnwalkable, coreSpan, groundSpan, neighbourStep, columnClearance, hostiles) == null;

        /// <summary>The first limit of <see cref="CombatFootprint"/> a footprint misses, or null when it meets them all.</summary>
        public static string CombatFootprintMiss(int expected, int samples, int missingGround, int unwalkable, int coreSamples, int coreUnwalkable,
            float? coreSpan, float? groundSpan, float? neighbourStep, float? columnClearance, int? hostiles)
        {
            if (expected <= 0 || samples < expected) return "not fully measured";
            if (missingGround > 0) return "ground missing";
            if (unwalkable > .15f * expected) return "unwalkable";
            if (coreSamples <= 0 || coreUnwalkable > 0) return "core unwalkable";
            if (!coreSpan.HasValue || coreSpan.Value > .6f) return "core span";
            if (!groundSpan.HasValue || groundSpan.Value > 3f) return "ground span";
            if (!neighbourStep.HasValue || neighbourStep.Value > 1f) return "neighbour step";
            if (!columnClearance.HasValue || columnClearance.Value < 6f) return "overhead";
            if (hostiles != 0) return "enemies nearby";
            return null;
        }

        /// <summary>
        /// The combat site: a combat footprint whose centre is at least <see cref="SiteClearance"/> from every point an active
        /// script zone (a quest, conversation or cutscene trigger) contains, with no party member inside one.
        /// </summary>
        public static bool SiteClear(float zoneClearance, bool footprintQualified, int partyInsideZones) =>
            footprintQualified && zoneClearance >= SiteClearance && partyInsideZones == 0;

        /// <summary>No game cutscene lock, script zone entry or interruption from outside the cell during it.</summary>
        public static bool Uninterrupted(int cutsceneLocks, int zoneEntries) => cutsceneLocks == 0 && zoneEntries == 0;

        /// <summary>
        /// A player's ground order carried out: at least 85% of the asked travel and no more than 0.3 m beyond it (the game's
        /// approach stops short of the clicked point by its own approach radius).
        /// </summary>
        public static bool OrderCarried(float asked, float travelled) => asked > 0f && travelled >= .85f * asked && travelled <= asked + .3f;

        /// <summary>A target already in range: one cast of the intended ability at it, no walk or flight first.</summary>
        public static bool InRangeCast(bool ownTurn, bool inRange, int intended, float moved) =>
            ownTurn && inRange && intended == 1 && moved < .3f;

        /// <summary>
        /// A target out of range: an approach of more than a metre to legal range (0.25 m tolerance) and one cast of the
        /// intended ability; a flyer keeps its height (0.02 m), a walker stays on the ground.
        /// </summary>
        public static bool ApproachCast(bool ownTurn, bool startedOutOfRange, int intended, float moved, float finalDistance, float radius,
            float? heightBefore, float? heightAfter) =>
            ownTurn && startedOutOfRange && intended == 1 && moved > 1f && finalDistance <= radius + .25f && SameHeight(heightBefore, heightAfter);

        /// <summary>Both grounded, or both airborne within 0.02 m.</summary>
        public static bool SameHeight(float? before, float? after) =>
            before.HasValue ? after.HasValue && Math.Abs(before.Value - after.Value) < .02f : !after.HasValue;

        /// <summary>
        /// The moving enemy, judged against the walker with Flight disabled: never more than one cast per player order; either
        /// the order casts, or the walker's own order did not cast either and the player is told once why (a new message),
        /// and the immediate re-order does at least as well as the walker's re-order.
        /// </summary>
        public static bool MovingMatchesOrExplains(int walkerIntended, int walkerReorderIntended, int intended, bool messageNew, int reorderIntended) =>
            intended <= 1 && reorderIntended <= 1
            && (intended == 1 || (walkerIntended == 0 && messageNew && reorderIntended >= walkerReorderIntended));

        /// <summary>
        /// The moving cell was reached: the enemy was moved after at least 0.3 m of approach, on the acting unit's own turn.
        /// </summary>
        public static bool MovingShown(bool ownTurn, float? movedAtShift) => ownTurn && movedAtShift.HasValue && movedAtShift.Value >= .3f;

        /// <summary>
        /// The spent cell was reached: the turn's move action spent through play (under <see cref="SpentLeft"/> of it left; any further travel
        /// would take the standard action, as the game's own two-move rule counts it), the standard action still held, on the
        /// same turn the click is made in.
        /// </summary>
        public static bool SpentShown(bool sameTurn, float moveActionLeft, bool standardBefore) =>
            sameTurn && moveActionLeft < SpentLeft && standardBefore;

        /// <summary>
        /// The move action's travel (m) under which it counts as spent: a flyer's order under 0.2 m does not move it (cand-1,
        /// 20261229T050344Z: four such orders left the Wings flyer 0.10 m), and the spent cell's target is 1.5 m beyond
        /// range, an approach no remainder under this affords.
        /// </summary>
        public const float SpentLeft = .2f;

        /// <summary>
        /// The spent cell: an out-of-range click makes no approach (under 0.1 m), no cast and no resource loss (the standard
        /// action kept, the turn's remaining time unchanged), tells the player why (a new message), and a target in range on the same turn
        /// then gets one cast.
        /// </summary>
        public static bool SpentRefusal(int intended, float moved, bool standardAfter, float movementBefore, float movementAfter, bool messageNew,
            int nextIntended, string message) =>
            intended == 0 && moved < .1f && standardAfter && Math.Abs(movementAfter - movementBefore) < .05f && messageNew && SpecificSpentReason(message)
            && nextIntended == 1;

        /// <summary>
        /// The spent refusal names its reason: movement, not the generic end of an approach out of reach or sight (the message
        /// the flyer had before Sprint 19 for the same click).
        /// </summary>
        public static bool SpecificSpentReason(string message) => message != null && message.Contains("not enough movement left");

        /// <summary>
        /// The grounded walker with Flight active against the walker with Flight disabled on the spent turn: the same casts,
        /// travel within half a metre, the same standard action afterwards and the same result for the in-range target.
        /// </summary>
        public static bool SpentGroundedMatches(int walkerIntended, float walkerMoved, bool walkerStandardAfter, int walkerNext, int intended, float moved,
            bool standardAfter, int next) =>
            GroundedMatches(walkerIntended, walkerMoved, intended, moved) && walkerStandardAfter == standardAfter && walkerNext == next;

        /// <summary>
        /// Real time with pause: the game paused during the approach for two real seconds holds the unit (under 0.05 m moved,
        /// the pause still on), and the approach then goes on to one cast.
        /// </summary>
        public static bool PauseHeld(bool pausedThroughout, float movedWhilePaused, int intended) =>
            pausedThroughout && movedWhilePaused < .05f && intended == 1;

        /// <summary>
        /// A grounded unit with Flight active against the same unit with Flight disabled: the same number of intended casts,
        /// and travel within half a metre.
        /// </summary>
        public static bool GroundedMatches(int walkerIntended, float walkerMoved, int intended, float moved) =>
            intended == walkerIntended && Math.Abs(moved - walkerMoved) < .5f;
    }
}
