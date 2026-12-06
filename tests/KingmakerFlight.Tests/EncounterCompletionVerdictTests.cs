using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The s02-encounter verdicts reject missing heights, absent enemy events, illegal attacks and interrupted moves.</summary>
    public static class EncounterCompletionVerdictTests
    {
        private static AttackRuleRecord FlyerRule() => new AttackRuleRecord
        {
            InitiatorId = "flyer", TargetId = "warrior", Ranged = false, Hit = false, MechanicsDistance = 1.5f, ReachRadius = 1.61f, SightClear = true, InitiatorY = 4.408f,
        };

        private static List<HeightSample> Samples(int perPhase, float entityY = 4.408f, float? ground = 1.408f)
        {
            var list = new List<HeightSample>();
            foreach (string phase in new[] { "before", "during", "after" })
                for (int i = 0; i < perPhase; i++) list.Add(new HeightSample { Phase = phase, Ground = ground, EntityY = entityY, ViewY = entityY, OwnedAltitude = 3f });
            return list;
        }

        private static EnemyTurnRecord WarriorTurn(string phase, params AttackRuleRecord[] attacks) =>
            new EnemyTurnRecord { UnitId = "warrior", Role = "melee", Phase = phase, AfterClimb = phase == EncounterPhase.High, EndedByItself = true, Moved = 0f, Attacks = new List<AttackRuleRecord>(attacks) };

        private static AttackRuleRecord WarriorOnFlyer(float distance = 1.5f, bool? ranged = false) => new AttackRuleRecord
        {
            InitiatorId = "warrior", TargetId = "flyer", Ranged = ranged, Hit = false, MechanicsDistance = distance, ReachRadius = 1.61f, SightClear = true,
        };

        public static void TheWarriorsOwnLegalMeleeAttackOnTheFlyerAtThreeMetresCounts()
        {
            var turns = new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer()) };
            Assert.True(EncounterCompletionChecks.AiAttackedFlyerInReach(turns, "warrior", "flyer"), "a missed legal melee attack is still the AI's attack");
        }

        public static void AnAiAttackOnTheFlyerNeedsTheLowPhaseMeleeAndLegality()
        {
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low) }, "warrior", "flyer"), "no attack");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.High, WarriorOnFlyer()) }, "warrior", "flyer"), "not at 3 m");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(ranged: true)) }, "warrior", "flyer"), "a ranged attack");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(distance: 2.5f)) }, "warrior", "flyer"), "beyond reach");
            AttackRuleRecord onAlly = WarriorOnFlyer();
            onAlly.TargetId = "ally";
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, onAlly) }, "warrior", "flyer"), "another target");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(null, "warrior", "flyer"), "nothing recorded");
        }

        public static void BeyondReachTheWarriorMakesNoMeleeAttackOnTheFlyerAndEndsItsTurns()
        {
            var turns = new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer()), WarriorTurn(EncounterPhase.High) };
            Assert.True(EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(turns, "warrior", "flyer"), "a high turn without a melee attack on the flyer");
        }

        public static void BeyondReachNeedsATurnAndRejectsAMeleeAttackOrAWatchdog()
        {
            Assert.True(!EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low) }, "warrior", "flyer"), "no turn at 5 m is not evidence");
            Assert.True(!EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.High, WarriorOnFlyer(distance: 2.5f)) }, "warrior", "flyer"), "a melee attack reached the flyer at 5 m");
            EnemyTurnRecord stalled = WarriorTurn(EncounterPhase.High);
            stalled.EndedByItself = false;
            stalled.WatchdogIntervened = true;
            Assert.True(!EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(new List<EnemyTurnRecord> { stalled }, "warrior", "flyer"), "a stalled turn");
        }

        public static void HeightsAgreeThroughTheMatchedAttackAtThreeMetres()
        {
            Assert.True(EncounterCompletionChecks.HeightsThroughAttack(Samples(6), FlyerRule(), "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "valid samples around the matched attack");
        }

        public static void AMissingInAttackHeightIsNotAPass()
        {
            List<HeightSample> noDuring = Samples(6);
            noDuring.RemoveAll(s => s.Phase == "during");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(noDuring, FlyerRule(), "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "no sample during the attack");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(Samples(6, ground: null), FlyerRule(), "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "ground readings missing");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(Samples(6), FlyerRule(), "flyer", "warrior", false, null, 4.408f, 3f, 5), "no height at the attack itself");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(Samples(6), null, "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "no matched attack rule");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(Samples(6, entityY: 1.408f), FlyerRule(), "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "at ground level, not 3 m");
            AttackRuleRecord other = FlyerRule();
            other.TargetId = "ally";
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(Samples(6), other, "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "another pair's attack");
        }

        private static EnemyTurnRecord Turn(string id, bool afterClimb, float moved, params AttackRuleRecord[] attacks) =>
            new EnemyTurnRecord { UnitId = id, Role = id, AfterClimb = afterClimb, EndedByItself = true, Moved = moved, Attacks = new List<AttackRuleRecord>(attacks) };

        private static AttackRuleRecord Shot(float distance, float radius, bool sight) =>
            new AttackRuleRecord { InitiatorId = "ranged", TargetId = "flyer", Ranged = true, MechanicsDistance = distance, ReachRadius = radius, SightClear = sight };

        public static void AbsentEnemyEventsAreNotEvidence()
        {
            var turns = new List<EnemyTurnRecord> { Turn("melee", true, 0f), Turn("ranged", true, 0f) };
            Assert.True(!EncounterCompletionChecks.ObservedAttacksLegal(turns), "no attack observed: an empty list is not legal attacks");
            Assert.True(!EncounterCompletionChecks.EachEnemyActedAfterClimb(turns, new[] { "melee", "ranged" }), "nobody acted");
            Assert.True(!EncounterCompletionChecks.EachEnemyCompletedTurnsAfterClimb(new List<EnemyTurnRecord> { Turn("melee", true, 1f) }, new[] { "melee", "ranged" }), "the ranged enemy never had a turn after the climb");
            var stalled = Turn("melee", true, 0f);
            stalled.EndedByItself = false;
            stalled.WatchdogIntervened = true;
            Assert.True(!EncounterCompletionChecks.EachEnemyCompletedTurnsAfterClimb(new List<EnemyTurnRecord> { stalled, Turn("ranged", true, 0f) }, new[] { "melee", "ranged" }), "a watchdog end is a failure");
        }

        public static void RepositioningCountsAsAnActionButNotAsAnAttack()
        {
            var turns = new List<EnemyTurnRecord> { Turn("melee", true, 2.4f), Turn("ranged", true, 0f, Shot(8f, 31f, true)) };
            Assert.Equal("repositioned", EncounterCompletionChecks.Action(turns[0]), "the melee enemy moved");
            Assert.True(EncounterCompletionChecks.EachEnemyActedAfterClimb(turns, new[] { "melee", "ranged" }), "both acted");
            Assert.True(EncounterCompletionChecks.ObservedAttacksLegal(turns), "one legal ranged attack observed");
        }

        private static RefusalRecord Refused() =>
            new RefusalRecord { AttackerId = "melee", TargetId = "flyer", CommandId = 7, PlayerIssued = false, Reason = "target is beyond vertical reach" };

        public static void ARefusedAttemptIsNeitherAnAttackNorAMove()
        {
            EnemyTurnRecord refused = Turn("melee", true, 0f);
            refused.Refusals.Add(Refused());
            Assert.Equal("refused", EncounterCompletionChecks.Action(refused), "the AI's attack was refused before it moved");
            Assert.True(!EncounterCompletionChecks.Acted(refused), "a refusal alone is not acting");
            var turns = new List<EnemyTurnRecord> { refused, Turn("ranged", true, 0f, Shot(8f, 31f, true)) };
            Assert.True(!EncounterCompletionChecks.EachEnemyActedAfterClimb(turns, new[] { "melee", "ranged" }), "the warrior only had a refused attempt");
            EnemyTurnRecord refusedThenMoved = Turn("melee", true, 6f);
            refusedThenMoved.Refusals.Add(Refused());
            Assert.Equal("repositioned", EncounterCompletionChecks.Action(refusedThenMoved), "refused, then steered elsewhere");
            Assert.Equal("no action", EncounterCompletionChecks.Action(Turn("melee", true, 0.2f)), "a 0.2 m shuffle with no refusal");
        }

        private static EnemyTurnRecord High(string id, float moved = 0f, params AttackRuleRecord[] attacks)
        {
            EnemyTurnRecord t = Turn(id, true, moved, attacks);
            t.Phase = EncounterPhase.High;
            return t;
        }

        public static void TheHighPhaseEndsOnceEachEnemyActedOrHadItsTurns()
        {
            string[] ids = { "melee", "ranged" };
            Assert.True(!EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord>(), ids, 3), "no high turns yet");
            Assert.True(!EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord> { High("ranged", 0f, Shot(8f, 31f, true)) }, ids, 3), "the warrior has not had a high turn");
            Assert.True(!EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord> { High("melee"), High("ranged", 0f, Shot(8f, 31f, true)) }, ids, 3), "the idle warrior gets more turns");
            Assert.True(EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord> { High("melee", 4f), High("ranged", 0f, Shot(8f, 31f, true)) }, ids, 3), "both acted");
            Assert.True(EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord> { High("melee"), High("melee"), High("melee"), High("ranged", 0f, Shot(8f, 31f, true)) }, ids, 3), "the warrior's three turns are used");
            Assert.True(!EncounterCompletionChecks.HighPhaseDone(null, ids, 3), "nothing recorded");
            var lowOnly = Turn("melee", false, 4f);
            lowOnly.Phase = EncounterPhase.Low;
            Assert.True(!EncounterCompletionChecks.HighPhaseDone(new List<EnemyTurnRecord> { lowOnly, High("ranged", 0f, Shot(8f, 31f, true)) }, ids, 3), "a low-phase move does not end the high phase");
        }

        public static void AWrongOrOverRangeAttackIsIllegal()
        {
            Assert.True(!EncounterCompletionChecks.AttackLegal(Shot(35f, 31f, true)), "beyond the bow's range");
            Assert.True(!EncounterCompletionChecks.AttackLegal(Shot(8f, 31f, false)), "a ranged attack without sight");
            Assert.True(!EncounterCompletionChecks.AttackLegal(new AttackRuleRecord { InitiatorId = "melee", TargetId = "flyer", Ranged = false, MechanicsDistance = 2.5f, ReachRadius = 1.61f }), "melee beyond reach");
            Assert.True(!EncounterCompletionChecks.AttackLegal(new AttackRuleRecord { InitiatorId = "melee", TargetId = "flyer", Ranged = null, MechanicsDistance = 1f, ReachRadius = 1.61f }), "unknown weapon kind");
            var turns = new List<EnemyTurnRecord> { Turn("ranged", true, 0f, Shot(8f, 31f, true), Shot(40f, 31f, true)) };
            Assert.True(!EncounterCompletionChecks.ObservedAttacksLegal(turns), "one illegal attack fails the set");
        }

        public static void AnInterruptedOrShortGroundMoveIsNotArrival()
        {
            Assert.True(EncounterCompletionChecks.OrdinaryMoveArrived(true, "Success", 0.2f, 0.45f, true, 0), "arrived on the ground");
            Assert.True(!EncounterCompletionChecks.OrdinaryMoveArrived(true, "Interrupt", 0.2f, 0.45f, true, 0), "interrupted");
            Assert.True(!EncounterCompletionChecks.OrdinaryMoveArrived(false, "None", 0.9f, 0.45f, true, 0), "timed out after about 1 m of 2 m");
            Assert.True(!EncounterCompletionChecks.OrdinaryMoveArrived(true, "Success", 0.9f, 0.45f, true, 0), "stopped short of the destination");
            Assert.True(!EncounterCompletionChecks.OrdinaryMoveArrived(true, "Success", 0.2f, 0.45f, false, 0), "not grounded");
            Assert.True(!EncounterCompletionChecks.OrdinaryMoveArrived(true, "Success", null, 0.45f, true, 0), "arrival not measured");
        }
    }
}
