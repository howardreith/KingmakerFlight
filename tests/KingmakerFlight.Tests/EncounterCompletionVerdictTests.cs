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
