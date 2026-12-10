using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One attack rule (RuleAttackWithWeapon) as it fired, with the geometry the engine used at that moment.</summary>
    public sealed class AttackRuleRecord
    {
        public string InitiatorId;
        public string TargetId;

        /// <summary>The rule came from a command the observer identified as the issued one (null when nobody asked).</summary>
        public bool? FromIssuedCommand;

        /// <summary>The weapon's kind; null when the event carried no weapon (an incomplete record).</summary>
        public bool? Ranged;

        /// <summary>The attack roll's outcome; a miss on the dice is still an attack.</summary>
        public bool? Hit;

        /// <summary>GeometryUtils.MechanicsDistance between the two units when the rule fired.</summary>
        public float? MechanicsDistance;

        /// <summary>The command's approach radius for this weapon (both corpulences plus the weapon's attack range).</summary>
        public float? ReachRadius;

        /// <summary>The engine's own sight test from the attacker's eye to the target (no blocker).</summary>
        public bool? SightClear;

        public float? InitiatorY;
        public float? TargetY;

        /// <summary>Each unit's height above the ground directly below it when the rule fired (position minus a ground raycast).</summary>
        public float? InitiatorAboveGround;

        /// <summary>The initiator's height above the ground as the rule began (before it resolved).</summary>
        public float? InitiatorAboveGroundAtEntry;
        public float? TargetAboveGround;

        public int Frame;

        /// <summary>
        /// The diagnostic reads that threw while this event was recorded (null when none did). The event was received
        /// and is kept: an observer failure leaves the record incomplete, never absent.
        /// </summary>
        public string ObservationError;

        /// <summary>Both units of the event are known.</summary>
        public bool IdentityKnown => InitiatorId != null && TargetId != null;

        /// <summary>A record with everything a legality verdict needs, every read having succeeded.</summary>
        public bool Complete => ObservationError == null && IdentityKnown && Ranged.HasValue && MechanicsDistance.HasValue && ReachRadius.HasValue
            && SightClear.HasValue && InitiatorAboveGround.HasValue && TargetAboveGround.HasValue;
    }

    /// <summary>
    /// The diagnostic reads for one observed event, each isolated: a read that throws leaves its field null and is named
    /// in <see cref="Errors"/>, so the event is still recorded (as incomplete) instead of being lost.
    /// </summary>
    public sealed class ObservationReads
    {
        private readonly List<string> errors = new List<string>();

        public T Read<T>(string field, Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception)
            {
                errors.Add(field + ": " + exception.GetType().Name + ": " + exception.Message);
                return default(T);
            }
        }

        /// <summary>The failed reads, or null when every read succeeded.</summary>
        public string Errors => errors.Count == 0 ? null : string.Join("; ", errors.ToArray());
    }

    /// <summary>One attack the product refused for vertical reach, identified by both units and the command.</summary>
    public sealed class RefusalRecord
    {
        public string AttackerId;
        public string TargetId;
        public int CommandId;
        public bool PlayerIssued;
        public string Reason;
    }

    /// <summary>One attack command the harness issued, with everything observed while it ran.</summary>
    public sealed class AttackAttempt
    {
        public string AttackerId;
        public string TargetId;
        public int CommandId;

        /// <summary>Whether the attempt is meant to use a ranged weapon (true) or a melee weapon (false).</summary>
        public bool ExpectRanged;

        /// <summary>The airborne flyer taking part (attacker or target) and its intended height above the ground.</summary>
        public string FlyerId;
        public float? FlyerAltitude;

        public bool Finished;
        public string Result;

        /// <summary>Attack rules that fired while the command ran.</summary>
        public List<AttackRuleRecord> Rules = new List<AttackRuleRecord>();

        /// <summary>Reach refusals recorded while the command ran (any attacker).</summary>
        public List<RefusalRecord> Refusals = new List<RefusalRecord>();

        /// <summary>The attacker's largest horizontal distance from its start position, sampled every frame of the command.</summary>
        public float? MaxHorizontalDisplacement;
    }

    /// <summary>
    /// Verdicts for the S02 encounter scenarios, kept free of game types so the offline suite can show that incomplete
    /// or unrelated evidence is rejected. Every verdict requires a measurement; a missing one is unproven, never a pass.
    /// </summary>
    public static class EncounterChecks
    {
        /// <summary>The rules that belong to this attempt: the same attacker and target.</summary>
        public static IEnumerable<AttackRuleRecord> Matching(AttackAttempt attempt) =>
            attempt?.Rules?.Where(r => r != null && r.InitiatorId == attempt.AttackerId && r.TargetId == attempt.TargetId) ?? Enumerable.Empty<AttackRuleRecord>();

        /// <summary>The product's refusals that belong to this attempt: the same attacker, target and command.</summary>
        public static IEnumerable<RefusalRecord> MatchingRefusals(AttackAttempt attempt) =>
            attempt?.Refusals?.Where(r => r != null && r.AttackerId == attempt.AttackerId && r.TargetId == attempt.TargetId && r.CommandId == attempt.CommandId)
            ?? Enumerable.Empty<RefusalRecord>();

        /// <summary>How far the flyer's measured height at the event may be from its intended altitude (surveyed level ground).</summary>
        public const float AltitudeTolerance = 0.25f;

        /// <summary>The named flyer's height above the ground at the event, when it is one of the two units.</summary>
        public static float? FlyerAboveGround(AttackRuleRecord rule, string flyerId) =>
            rule == null || flyerId == null ? null : rule.InitiatorId == flyerId ? rule.InitiatorAboveGround : rule.TargetId == flyerId ? rule.TargetAboveGround : null;

        /// <summary>
        /// One rule shows a legal attack of the expected kind at the intended height: complete; the expected weapon kind;
        /// within the weapon's reach by the engine's distance; clear native sight for a ranged attack; and the named
        /// flyer, one of the two units, measured within <see cref="AltitudeTolerance"/> of its intended altitude at the
        /// event.
        /// </summary>
        public static bool Legal(AttackRuleRecord rule, bool expectRanged, string flyerId, float? flyerAltitude)
        {
            if (rule == null || !rule.Complete || rule.Ranged != expectRanged || rule.MechanicsDistance.Value > rule.ReachRadius.Value + 1e-3f) return false;
            if (expectRanged && rule.SightClear != true) return false;
            float? height = FlyerAboveGround(rule, flyerId);
            return flyerAltitude.HasValue && height.HasValue && Math.Abs(height.Value - flyerAltitude.Value) <= AltitudeTolerance;
        }

        /// <summary>
        /// A legal attack was made: the command finished, at least one attack rule of this attacker on this target is
        /// <see cref="Legal"/> at the attempt's intended flyer altitude, and the product refused nothing for this
        /// command. Hit or miss does not matter. An incomplete record proves nothing.
        /// </summary>
        public static bool AttackMade(AttackAttempt attempt)
        {
            if (attempt == null || !attempt.Finished || MatchingRefusals(attempt).Any()) return false;
            return Matching(attempt).Any(r => Legal(r, attempt.ExpectRanged, attempt.FlyerId, attempt.FlyerAltitude));
        }

        /// <summary>
        /// Every attack event in the window was observed well enough to identify both units: only then can the absence
        /// of a pair's attack be concluded. An event whose units could not be read might have been that attack.
        /// </summary>
        public static bool EveryEventIdentified(IEnumerable<AttackRuleRecord> rules) => rules != null && rules.All(r => r != null && r.IdentityKnown);

        /// <summary>
        /// A melee attack the product refused: one refusal for this attacker, target and command, no attack rule of
        /// this pair, every attack event during the command identified (an unreadable event could have been this
        /// pair's), the command ended interrupted, and the attacker never moved further than the tolerance (sampled
        /// every frame of the command). A missing displacement measurement is not a pass.
        /// </summary>
        public static bool MeleeRefused(AttackAttempt attempt, float tolerance)
        {
            if (attempt == null || attempt.ExpectRanged || !attempt.Finished || attempt.Result != "Interrupt") return false;
            if (MatchingRefusals(attempt).Count() != 1 || Matching(attempt).Any() || !EveryEventIdentified(attempt.Rules)) return false;
            return attempt.MaxHorizontalDisplacement.HasValue && attempt.MaxHorizontalDisplacement.Value < tolerance;
        }
    }

    /// <summary>The product's structured outcome of one control command (its ControlResult), as the harness reads it.</summary>
    public sealed class CommandOutcome
    {
        public string Action;
        public bool Accepted;
        public string Refusal;
        public float? AltitudeBefore;
        public float? AltitudeAfter;
        public float SpentSeconds;
        public string Mode;

        /// <summary>The text the player sees.</summary>
        public string Text;
    }

    /// <summary>Verdicts for s02-movement (vertical movement cost and the floor hazard).</summary>
    public static class MovementChecks
    {
        private static bool Near(float? a, float? b, float tolerance) => a.HasValue && b.HasValue && Math.Abs(a.Value - b.Value) <= tolerance;

        /// <summary>
        /// A paid altitude step: accepted in turn-based combat; owned altitude from the expected value to the expected
        /// value (null means grounded) and the measured height there; the product's reported charge and the engine's own
        /// debit of the turn's remaining movement both equal the expected seconds.
        /// </summary>
        public static bool PaidStep(CommandOutcome outcome, float? expectedBefore, float? expectedAfter, float? measuredAfter, float? engineDebit, float expectedSeconds)
        {
            if (outcome == null || !outcome.Accepted || outcome.Mode != "TurnBased") return false;
            if (expectedBefore.HasValue ? !Near(outcome.AltitudeBefore, expectedBefore, 0.001f) : outcome.AltitudeBefore.HasValue) return false;
            if (expectedAfter.HasValue ? !Near(outcome.AltitudeAfter, expectedAfter, 0.001f) : outcome.AltitudeAfter.HasValue) return false;
            if (!Near(measuredAfter, expectedAfter ?? 0f, 0.05f)) return false;
            return Near(outcome.SpentSeconds, expectedSeconds, 0.02f) && Near(engineDebit, expectedSeconds, 0.02f);
        }

        /// <summary>
        /// A free altitude step out of combat: accepted and decided out of combat; owned altitude from the expected value to
        /// the expected value (null means grounded) and the measured height there; nothing charged.
        /// </summary>
        public static bool FreeStep(CommandOutcome outcome, float? expectedBefore, float? expectedAfter, float? measuredAfter)
        {
            if (outcome == null || !outcome.Accepted || outcome.Mode != "OutOfCombat" || outcome.SpentSeconds != 0f) return false;
            if (expectedBefore.HasValue ? !Near(outcome.AltitudeBefore, expectedBefore, 0.001f) : outcome.AltitudeBefore.HasValue) return false;
            if (expectedAfter.HasValue ? !Near(outcome.AltitudeAfter, expectedAfter, 0.001f) : outcome.AltitudeAfter.HasValue) return false;
            return Near(measuredAfter, expectedAfter ?? 0f, 0.05f);
        }

        /// <summary>
        /// A descent refused at the minimum altitude: refused with the "land instead" reason, the unit at the minimum before
        /// and after by the product's outcome and still measured there, nothing charged.
        /// </summary>
        public static bool RefusedAtMinimum(CommandOutcome outcome, float minimum, float? measured) =>
            outcome != null && !outcome.Accepted && outcome.Refusal != null && outcome.Refusal.Contains("land instead") && outcome.SpentSeconds == 0f
            && Near(outcome.AltitudeBefore, minimum, 0.001f) && Near(outcome.AltitudeAfter, minimum, 0.001f) && Near(measured, minimum, 0.05f);

        /// <summary>
        /// A refusal while airborne: refused with the expected reason, the unit airborne before and still at the same
        /// altitude, nothing charged and the unit's movement budget unchanged.
        /// </summary>
        public static bool RefusedWhileAirborne(CommandOutcome outcome, string reasonPart, float? budgetBefore, float? budgetAfter)
        {
            if (outcome == null || outcome.Accepted || outcome.Refusal == null || !outcome.Refusal.Contains(reasonPart)) return false;
            if (!outcome.AltitudeBefore.HasValue || !Near(outcome.AltitudeAfter, outcome.AltitudeBefore, 0.0001f)) return false;
            return outcome.SpentSeconds == 0f && Near(budgetBefore, budgetAfter, 0.001f);
        }

        /// <summary>
        /// A takeoff refused atomically for want of movement, on the unit's own turn in turn-based combat: refused with the
        /// expected reason; the unit on the ground before and after by the product's own outcome; nothing charged; and
        /// nothing changed by the command (<see cref="UnchangedOnTheGround"/>). A missing measurement is a failure.
        /// </summary>
        public static bool RefusedWhileGrounded(CommandOutcome outcome, string reasonPart, float takeoffMetres, float? metresLeft, float? remainingBefore, float? remainingAfter,
            float? cooldownBefore, float? cooldownAfter, float? carrier, float? entityAboveSurface, float? ownedAltitude, int? ownedRecords, int? carrierWrites)
        {
            if (outcome == null || outcome.Accepted || outcome.Refusal == null || !outcome.Refusal.Contains(reasonPart) || outcome.Mode != "TurnBased") return false;
            if (outcome.AltitudeBefore.HasValue || outcome.AltitudeAfter.HasValue || outcome.SpentSeconds != 0f) return false;
            return UnchangedOnTheGround(takeoffMetres, metresLeft, remainingBefore, remainingAfter, cooldownBefore, cooldownAfter, carrier, entityAboveSurface, ownedAltitude, ownedRecords, carrierWrites);
        }

        /// <summary>
        /// What an unaffordable takeoff must leave behind, whichever control asked for it: less movement left than the
        /// takeoff costs (so a refusal is the rule's own, at the takeoff height stated); the turn's movement left and the
        /// engine's move cooldown both exactly as before the order; and, measured at the refusal, the carrier exactly 0 with
        /// the entity on its surface, no owned altitude, no product record, and no carrier write at all during the order.
        /// </summary>
        public static bool UnchangedOnTheGround(float takeoffMetres, float? metresLeft, float? remainingBefore, float? remainingAfter, float? cooldownBefore, float? cooldownAfter,
            float? carrier, float? entityAboveSurface, float? ownedAltitude, int? ownedRecords, int? carrierWrites)
        {
            if (!metresLeft.HasValue || metresLeft.Value < 0f || !(metresLeft.Value < takeoffMetres)) return false;
            if (!remainingBefore.HasValue || !remainingAfter.HasValue || remainingBefore.Value != remainingAfter.Value) return false;
            if (!cooldownBefore.HasValue || !cooldownAfter.HasValue || cooldownBefore.Value != cooldownAfter.Value) return false;
            return ScenarioChecks.Grounded(carrier, entityAboveSurface) && !ownedAltitude.HasValue && ownedRecords == 0 && carrierWrites == 0;
        }

        /// <summary>
        /// Membership in the named ground hazard: the area is the pinned blueprint; the grounded ally inside; the flyer,
        /// airborne and horizontally within the same footprint, outside with the product's exclusion counted.
        /// </summary>
        public static bool AirborneExcluded(bool pinnedBlueprint, bool? allyInside, bool? flyerInside, bool flyerAirborne, int exclusions, float? flyerHorizontal, float? allyHorizontal, float radius) =>
            pinnedBlueprint && allyInside == true && flyerInside == false && flyerAirborne && exclusions > 0
            && flyerHorizontal.HasValue && allyHorizontal.HasValue && flyerHorizontal.Value <= radius && allyHorizontal.Value <= radius;

        /// <summary>
        /// The hazard's gameplay effect: at least one saving throw caused by the hazard for the grounded ally, none for
        /// the airborne flyer. Without an observed save the effect stays unproven, whatever the membership shows.
        /// </summary>
        public static bool EffectExcluded(int allyHazardSaves, int flyerHazardSavesWhileAirborne) => allyHazardSaves >= 1 && flyerHazardSavesWhileAirborne == 0;
    }

    /// <summary>One observation of the flyer's heights around its attack.</summary>
    public sealed class HeightSample
    {
        /// <summary>"before" (ahead of the command), "during" (while it runs) or "after".</summary>
        public string Phase;
        public float? Ground;
        public float? EntityY;
        public float? ViewY;

        /// <summary>The altitude the product reports owning (null when it owns none).</summary>
        public float? OwnedAltitude;
    }

    /// <summary>One enemy turn under the enemy's own AI.</summary>
    /// <summary>The s02-encounter phases: the flyer at 3 m, at 5 m, then landed.</summary>
    public static class EncounterPhase
    {
        public const string Low = "low";
        public const string High = "high";
        public const string Landed = "landed";
    }

    public sealed class EnemyTurnRecord
    {
        public string UnitId;
        public string Role;

        /// <summary>The encounter phase the turn ran in (<see cref="EncounterPhase"/>).</summary>
        public string Phase;

        /// <summary>The turn came after the flyer's climb beyond melee reach.</summary>
        public bool AfterClimb;

        /// <summary>The engine ended the turn by itself within the limit.</summary>
        public bool EndedByItself;

        /// <summary>The harness had to end the turn (a stall): always a failure.</summary>
        public bool WatchdogIntervened;

        public float? Moved;
        public List<AttackRuleRecord> Attacks = new List<AttackRuleRecord>();

        /// <summary>The product's refusals of this enemy's attacks during the turn.</summary>
        public List<RefusalRecord> Refusals = new List<RefusalRecord>();

        /// <summary>
        /// Attack events received during the turn whose units could not be read: any of them may have been this enemy's
        /// attack, so the turn cannot support a claim about all of its attacks or the absence of one.
        /// </summary>
        public int UnidentifiedEvents;
    }

    /// <summary>One move order of the encounter, as dispatched and as it ended.</summary>
    public sealed class MoveRecord
    {
        /// <summary>The order was issued (a precondition, such as combat ending, may have stopped it).</summary>
        public bool Dispatched;

        /// <summary>The party was in combat, and in turn-based combat, when the order was issued.</summary>
        public bool? InCombatAtDispatch;
        public bool? TurnBasedAtDispatch;

        /// <summary>A cutscene held the game's controls (Game.CutsceneLock) when the order was issued.</summary>
        public bool? ControlLockedAtDispatch;

        /// <summary>Horizontal distance from the start to the commanded destination (after snapping to the navigation grid).</summary>
        public float? Commanded;

        /// <summary>Horizontal distance from the start to where the unit ended.</summary>
        public float? Travelled;

        public bool Finished;
        public string Result;
        public float? DistanceToDestination;

        /// <summary>The unit was on the ground (carrier 0, entity on its surface) when the order ended.</summary>
        public bool Grounded;

        /// <summary>Flight's owned records and this unit's owned altitude when the order ended.</summary>
        public int? OwnedRecords;
        public float? OwnedAltitude;
    }

    /// <summary>Verdicts for s02-encounter.</summary>
    public static class EncounterCompletionChecks
    {
        private const float HeightTolerance = 0.05f;

        private static bool Valid(HeightSample s) => s != null && s.Ground.HasValue && s.EntityY.HasValue && s.ViewY.HasValue;

        private static bool AtAltitude(HeightSample s, float intended) =>
            Valid(s) && Math.Abs(s.EntityY.Value - s.Ground.Value - intended) <= HeightTolerance && Math.Abs(s.ViewY.Value - s.EntityY.Value) <= HeightTolerance
            && s.OwnedAltitude.HasValue && Math.Abs(s.OwnedAltitude.Value - intended) <= 0.001f;

        /// <summary>
        /// The flyer's displayed and mechanical heights agree at the intended altitude through its actual attack: a
        /// matched, complete attack rule of this flyer on this target with the expected weapon kind, whose own moment
        /// shows the flyer at the intended height above its ground, and at least <paramref name="minPerPhase"/> valid
        /// samples before, during and after the command, every sample valid and at the intended altitude (entity above
        /// ground, view equal to entity, and the product owning that altitude). A missing measurement is a failure.
        /// </summary>
        public static bool HeightsThroughAttack(IList<HeightSample> samples, AttackRuleRecord rule, string flyerId, string targetId, bool expectRanged,
            float? groundAtRule, float? viewYAtRule, float intended, int minPerPhase)
        {
            if (rule == null || !rule.Complete || rule.InitiatorId != flyerId || rule.TargetId != targetId || rule.Ranged != expectRanged) return false;
            if (!rule.InitiatorY.HasValue || !groundAtRule.HasValue || !viewYAtRule.HasValue) return false;
            if (Math.Abs(rule.InitiatorY.Value - groundAtRule.Value - intended) > HeightTolerance || Math.Abs(viewYAtRule.Value - rule.InitiatorY.Value) > HeightTolerance) return false;
            if (samples == null) return false;
            foreach (string phase in new[] { "before", "during", "after" })
            {
                List<HeightSample> inPhase = samples.Where(s => s != null && s.Phase == phase).ToList();
                if (inPhase.Count < minPerPhase || !inPhase.All(s => AtAltitude(s, intended))) return false;
            }

            return true;
        }

        /// <summary>
        /// The legality of one enemy attack when made: a complete record; for a ranged weapon the engine's distance within
        /// the weapon's range radius and the engine's sight clear; for a melee weapon the distance within reach.
        /// </summary>
        public static bool AttackLegal(AttackRuleRecord r) =>
            r != null && r.Complete && r.MechanicsDistance.Value <= r.ReachRadius.Value + 1e-3f && (r.Ranged == false || r.SightClear == true);

        /// <summary>
        /// Every listed enemy completed at least one turn after the climb, and every turn of every enemy ended by itself
        /// (no watchdog intervention).
        /// </summary>
        public static bool EachEnemyCompletedTurnsAfterClimb(IList<EnemyTurnRecord> turns, IEnumerable<string> enemyIds)
        {
            if (turns == null || enemyIds == null) return false;
            List<string> ids = enemyIds.ToList();
            if (ids.Count == 0 || turns.Any(t => t.WatchdogIntervened || !t.EndedByItself)) return false;
            return ids.All(id => turns.Any(t => t.UnitId == id && t.AfterClimb));
        }

        /// <summary>What an enemy turn did: "attacked", "repositioned" (moved at least 0.3 m without attacking) or "no action".</summary>
        /// <summary>
        /// What an enemy did in a turn: "attacked" (any attack rule of its own, a miss included), "repositioned" (moved at
        /// least 0.3 m), "refused" (an attack of its own refused by the product, and neither of the others), or "no
        /// action". A refused attempt is not an attack and not a move.
        /// </summary>
        public static string Action(EnemyTurnRecord t) =>
            t == null ? "no action" : t.Attacks.Count > 0 ? "attacked" : t.Moved.HasValue && t.Moved.Value >= 0.3f ? "repositioned"
            : t.Refusals != null && t.Refusals.Count > 0 ? "refused" : "no action";

        /// <summary>Whether the turn counts as acting: an attack or a reposition. A refusal alone does not.</summary>
        public static bool Acted(EnemyTurnRecord t)
        {
            string action = Action(t);
            return action == "attacked" || action == "repositioned";
        }

        /// <summary>Every listed enemy took an action (attacked or repositioned) in some turn after the climb.</summary>
        public static bool EachEnemyActedAfterClimb(IList<EnemyTurnRecord> turns, IEnumerable<string> enemyIds) =>
            turns != null && enemyIds != null && enemyIds.Any() && enemyIds.All(id => turns.Any(t => t.UnitId == id && t.AfterClimb && Acted(t)));

        /// <summary>
        /// The high phase may end: every listed enemy has had at least one turn there, and each has either acted in one
        /// of them or had <paramref name="maxTurns"/> of them.
        /// </summary>
        public static bool HighPhaseDone(IList<EnemyTurnRecord> turns, IEnumerable<string> enemyIds, int maxTurns) =>
            turns != null && enemyIds != null && enemyIds.Any() && enemyIds.All(id =>
            {
                List<EnemyTurnRecord> high = turns.Where(t => t.UnitId == id && t.Phase == EncounterPhase.High).ToList();
                return high.Count > 0 && (high.Any(Acted) || high.Count >= maxTurns);
            });

        /// <summary>
        /// At least one enemy attack was observed after the climb, and every enemy attack in the scenario was legal when
        /// made. An empty collection is not evidence of an attack, and a turn with an unidentified attack event cannot
        /// show that all attacks were legal (an incomplete record of an identified attack is itself not legal).
        /// </summary>
        public static bool ObservedAttacksLegal(IList<EnemyTurnRecord> turns) =>
            turns != null && turns.Any(t => t.AfterClimb && t.Attacks.Count > 0) && turns.All(t => t.UnidentifiedEvents == 0)
            && turns.SelectMany(t => t.Attacks).All(AttackLegal);

        /// <summary>
        /// An ordinary move after landing: the order finished successfully, the unit ended within the commanded arrival
        /// tolerance of the destination, grounded, and Flight owns nothing.
        /// </summary>
        /// <summary>
        /// The enemy's own AI attacked the airborne flyer with a melee weapon while the flyer was at 3 m, and the attack
        /// was legal (complete rule, distance within the weapon's reach).
        /// </summary>
        public static bool AiAttackedFlyerInReach(IList<EnemyTurnRecord> turns, string enemyId, string flyerId, float flyerAltitude) =>
            turns != null && turns.Any(t => t.UnitId == enemyId && t.Phase == EncounterPhase.Low
                && t.Attacks.Any(a => a.InitiatorId == enemyId && a.TargetId == flyerId && a.Ranged == false && AttackLegal(a)
                    && EncounterChecks.FlyerAboveGround(a, flyerId) is float h && Math.Abs(h - flyerAltitude) <= EncounterChecks.AltitudeTolerance));

        /// <summary>
        /// With the flyer beyond its reach, the enemy had at least one turn, every such turn ended by itself, and no
        /// melee attack of its own reached the flyer. A missing high-phase turn is not evidence.
        /// </summary>
        public static bool NoMeleeOnFlyerBeyondReach(IList<EnemyTurnRecord> turns, string enemyId, string flyerId)
        {
            if (turns == null) return false;
            List<EnemyTurnRecord> high = turns.Where(t => t.UnitId == enemyId && t.Phase == EncounterPhase.High).ToList();
            return high.Count > 0 && high.All(t => t.EndedByItself && !t.WatchdogIntervened && t.UnidentifiedEvents == 0 && !t.Attacks.Any(a => a.TargetId == flyerId && a.Ranged != true));
        }

        /// <summary>
        /// The harness's attack command ended within its wait and its matching attack rule fired inside the command's
        /// window (from issue to completion): a timed-out command, no matching rule in the window, or a matching rule
        /// that arrived only after completion is a failure.
        /// </summary>
        public static bool AttackCompletedInWindow(bool completed, int matchesInWindow, int matchesAfterCompletion) =>
            completed && matchesInWindow >= 1 && matchesAfterCompletion == 0;

        /// <summary>
        /// Landing by the controls command, judged at the landing observation itself (before any later move or the
        /// enemies' removal): accepted, the flyer on the ground, and Flight owning neither this flyer's altitude nor any
        /// record.
        /// </summary>
        public static bool LandedAndReleased(bool accepted, bool grounded, float? ownedAltitudeAtLanding, int? ownedRecordsAtLanding) =>
            accepted && grounded && !ownedAltitudeAtLanding.HasValue && ownedRecordsAtLanding == 0;

        /// <summary>The least commanded displacement and travel a move must show to count as one (a snapped-in-place destination does not).</summary>
        public const float MinMoveDistance = 1f;

        /// <summary>
        /// A move order arrived as claimed: issued, in the stated combat state at dispatch (in turn-based combat, or out of
        /// combat), commanded at least <see cref="MinMoveDistance"/> from the start and travelled that far, finished
        /// successfully within the arrival tolerance of its destination, on the ground, with Flight owning nothing. The
        /// controls must have been the player's at dispatch (no cutscene lock).
        /// </summary>
        public static bool MoveArrived(MoveRecord move, bool inTurnBasedCombat, float arrivalTolerance)
        {
            if (move == null || !move.Dispatched) return false;
            bool state = (inTurnBasedCombat ? move.InCombatAtDispatch == true && move.TurnBasedAtDispatch == true : move.InCombatAtDispatch == false)
                && move.ControlLockedAtDispatch == false;
            return state && move.Commanded.HasValue && move.Commanded.Value >= MinMoveDistance && move.Travelled.HasValue && move.Travelled.Value >= MinMoveDistance
                && move.Finished && move.Result == "Success" && move.DistanceToDestination.HasValue && move.DistanceToDestination.Value <= arrivalTolerance
                && move.Grounded && move.OwnedRecords == 0 && !move.OwnedAltitude.HasValue;
        }

        /// <summary>How far displayed and mechanical heights may differ from the intended altitude while the flyer travels.</summary>
        public const float TravelHeightTolerance = 0.1f;

        /// <summary>
        /// Horizontal travel while airborne: a move order on the flyer's turn in turn-based combat that finished
        /// successfully after at least <see cref="MinMoveDistance"/> of travel, and every sample of the move (at least
        /// <paramref name="minSamples"/>) valid, with the entity at the intended height above the ground found under it,
        /// the view (what is displayed) at the entity's height, and the product owning the intended altitude, each within
        /// <see cref="TravelHeightTolerance"/>.
        /// </summary>
        public static bool AirborneTravel(MoveRecord move, IList<HeightSample> samples, float intended, int minSamples)
        {
            if (move == null || !move.Dispatched || move.InCombatAtDispatch != true || move.TurnBasedAtDispatch != true) return false;
            if (!move.Finished || move.Result != "Success" || !move.Travelled.HasValue || move.Travelled.Value < MinMoveDistance) return false;
            if (move.OwnedAltitude != intended || samples == null || samples.Count < minSamples) return false;
            return samples.All(s => Valid(s) && Math.Abs(s.EntityY.Value - s.Ground.Value - intended) <= TravelHeightTolerance
                && Math.Abs(s.ViewY.Value - s.EntityY.Value) <= TravelHeightTolerance && s.OwnedAltitude == intended);
        }
    }

    /// <summary>The six named reach cases of s02-reach.</summary>
    public enum ReachCase
    {
        FlyerMeleeLow,
        WarriorMeleeLow,
        RangedLow,
        FlyerMeleeHigh,
        WarriorMeleeHigh,
        RangedHigh,
    }

    public enum ReachRole
    {
        Flyer,
        Warrior,
        Ranged,
        Other,
    }

    /// <summary>
    /// The progression of s02-reach whatever the initiative order. At the low altitude each attacker makes its case on
    /// its own turn. The flyer climbs only on its own turn after all three low cases are recorded, and the high cases
    /// count only once that climb was accepted and measured. The scenario is complete only when all six named cases are
    /// recorded; other recorded data never stands in for a case.
    /// </summary>
    public sealed class ReachProgress
    {
        private readonly HashSet<ReachCase> recorded = new HashSet<ReachCase>();

        /// <summary>The climb to the high altitude was accepted and measured.</summary>
        public bool Raised { get; private set; }

        public bool LowComplete => recorded.Contains(ReachCase.FlyerMeleeLow) && recorded.Contains(ReachCase.WarriorMeleeLow) && recorded.Contains(ReachCase.RangedLow);

        public bool Complete => Enum.GetValues(typeof(ReachCase)).Cast<ReachCase>().All(recorded.Contains);

        public bool Has(ReachCase reachCase) => recorded.Contains(reachCase);

        /// <summary>Whether the flyer must climb now, on its own turn, before its high case.</summary>
        public bool ClimbDue(ReachRole role) => role == ReachRole.Flyer && LowComplete && !Raised;

        /// <summary>The case this unit makes on its turn now, or null when it has nothing to do yet.</summary>
        public ReachCase? Next(ReachRole role)
        {
            if (!LowComplete)
            {
                ReachCase low = role == ReachRole.Flyer ? ReachCase.FlyerMeleeLow : role == ReachRole.Warrior ? ReachCase.WarriorMeleeLow : ReachCase.RangedLow;
                return role != ReachRole.Other && !recorded.Contains(low) ? low : (ReachCase?)null;
            }

            if (!Raised) return role == ReachRole.Flyer ? ReachCase.FlyerMeleeHigh : (ReachCase?)null; // the flyer climbs first
            ReachCase high = role == ReachRole.Flyer ? ReachCase.FlyerMeleeHigh : role == ReachRole.Warrior ? ReachCase.WarriorMeleeHigh : ReachCase.RangedHigh;
            return role != ReachRole.Other && !recorded.Contains(high) ? high : (ReachCase?)null;
        }

        /// <summary>Records the accepted, measured climb (only after the low cases).</summary>
        public void MarkRaised()
        {
            if (!LowComplete) throw new InvalidOperationException("the climb comes after the three low cases");
            Raised = true;
        }

        /// <summary>Records a case that was attempted (its verdict is decided separately). High cases need the climb.</summary>
        public void Record(ReachCase reachCase)
        {
            bool high = reachCase >= ReachCase.FlyerMeleeHigh;
            if (high && !Raised) throw new InvalidOperationException("a high case before the accepted climb");
            if (!high && Raised) throw new InvalidOperationException("a low case after the climb");
            recorded.Add(reachCase);
        }
    }

    /// <summary>One candidate spot for the encounter in a loaded area, as the harness measured it.</summary>
    public sealed class OpenAreaRecord
    {
        public string Area;
        public bool? Indoor;

        /// <summary>The game stayed in ordinary play (no dialog, cutscene or loading) after the area loaded.</summary>
        public bool OrdinaryPlay;

        /// <summary>Footprint samples measured, of those expected (a circle around the spot).</summary>
        public int Samples;
        public int Expected;
        public int MissingGround;

        /// <summary>Samples whose nearest walkable navigation point is not at the sample (a wall, water, a cliff).</summary>
        public int Unwalkable;

        public float? GroundSpan;

        /// <summary>The largest ground step between neighbouring samples (2 m apart).</summary>
        public float? MaxNeighbourStep;

        /// <summary>The core: the samples within 3 m of the spot, where the flyer and the melee warrior stand.</summary>
        public int CoreSamples;
        public int CoreUnwalkable;
        public float? CoreSpan;

        /// <summary>The lowest overhead clearance over the flyer's column (the samples within 3 m of the spot).</summary>
        public float? MinColumnClearance;

        /// <summary>Living enemies of the party within the hostile radius, before anything is spawned.</summary>
        public int? HostilesNearby;

        /// <summary>
        /// Any other living unit (not in the party) within the same radius: a neutral NPC there may join the combat
        /// (run 20261206T005857Z: a camp NPC was attacked by the spawned ranged enemy).
        /// </summary>
        public int? OthersNearby;
    }

    /// <summary>
    /// What "a qualified open area" means for the S02 scenarios: outdoors and in ordinary play; a fully measured
    /// footprint (radius 11 m, every encounter unit inside it) with ground everywhere, gentle natural terrain (span and
    /// neighbour step) and almost all of it walkable; a level, fully walkable core within 3 m of the spot, where the flyer
    /// and the melee warrior stand and the reach rule is claimed (level terrain only); open sky over the flyer's column
    /// well above its highest test altitude; and no enemy or other non-party unit nearby before the encounter is spawned.
    /// </summary>
    public static class OpenAreaChecks
    {
        public const float MaxGroundSpan = 1.5f;
        public const float MaxNeighbourStep = 0.5f;
        public const float MaxUnwalkableFraction = 0.05f;
        public const float MaxCoreSpan = 0.3f;
        public const float MinColumnClearance = 10f;

        public static string Disqualification(OpenAreaRecord r)
        {
            if (r == null) return "not measured";
            if (r.Indoor != false) return r.Indoor == true ? "indoor" : "indoor flag unknown";
            if (!r.OrdinaryPlay) return "not in ordinary play after loading";
            if (r.Expected <= 0 || r.Samples < r.Expected) return "footprint not fully measured";
            if (r.MissingGround > 0) return "ground missing under " + r.MissingGround + " samples";
            if (r.CoreSamples <= 0) return "core not measured";
            if (r.CoreUnwalkable > 0) return r.CoreUnwalkable + " core samples not walkable";
            if (r.Unwalkable > MaxUnwalkableFraction * r.Expected) return r.Unwalkable + " samples not walkable (more than " + MaxUnwalkableFraction * 100f + "%)";
            if (!r.CoreSpan.HasValue || r.CoreSpan.Value > MaxCoreSpan) return "core span unmeasured or above " + MaxCoreSpan + " m";
            if (!r.GroundSpan.HasValue || r.GroundSpan.Value > MaxGroundSpan) return "ground span unmeasured or above " + MaxGroundSpan + " m";
            if (!r.MaxNeighbourStep.HasValue || r.MaxNeighbourStep.Value > MaxNeighbourStep) return "neighbour step unmeasured or above " + MaxNeighbourStep + " m";
            if (!r.MinColumnClearance.HasValue || r.MinColumnClearance.Value < MinColumnClearance) return "overhead clearance unmeasured or below " + MinColumnClearance + " m";
            if (!r.HostilesNearby.HasValue || r.HostilesNearby.Value > 0) return r.HostilesNearby.HasValue ? r.HostilesNearby + " enemies nearby" : "enemies nearby unknown";
            if (!r.OthersNearby.HasValue || r.OthersNearby.Value > 0) return r.OthersNearby.HasValue ? r.OthersNearby + " other units nearby" : "other units nearby unknown";
            return null;
        }

        public static bool Qualified(OpenAreaRecord r) => Disqualification(r) == null;
    }
}
