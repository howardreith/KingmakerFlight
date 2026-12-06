using System;
using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The S02 reach verdicts reject incomplete, unrelated or wrong evidence (the old false passes).</summary>
    public static class EncounterVerdictTests
    {
        private static AttackRuleRecord Rule(string from, string to, bool? ranged, float? distance = 1.5f, float? radius = 1.61f, bool? hit = false, bool? sight = true, float? flyerHeight = 3f) =>
            new AttackRuleRecord
            {
                InitiatorId = from, TargetId = to, Ranged = ranged, Hit = hit, MechanicsDistance = distance, ReachRadius = radius, SightClear = sight,
                InitiatorAboveGround = from == "flyer" ? flyerHeight : 0f, TargetAboveGround = to == "flyer" ? flyerHeight : 0f,
            };

        private static AttackAttempt Attempt(bool ranged, params AttackRuleRecord[] rules) => new AttackAttempt
        {
            AttackerId = "flyer", TargetId = "warrior", CommandId = 7, ExpectRanged = ranged, Finished = true, Result = "Success",
            Rules = new List<AttackRuleRecord>(rules), MaxHorizontalDisplacement = 0f, FlyerId = "flyer", FlyerAltitude = 3f,
        };

        private static AttackAttempt Refusal(float? moved, params RefusalRecord[] refusals) => new AttackAttempt
        {
            AttackerId = "flyer", TargetId = "warrior", CommandId = 7, ExpectRanged = false, Finished = true, Result = "Interrupt",
            Refusals = new List<RefusalRecord>(refusals), MaxHorizontalDisplacement = moved,
        };

        private static RefusalRecord Refused(string from = "flyer", string to = "warrior", int command = 7) =>
            new RefusalRecord { AttackerId = from, TargetId = to, CommandId = command, Reason = "target is beyond vertical reach" };

        public static void AMissedLegalMeleeAttackIsStillAnAttack()
        {
            Assert.True(EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, hit: false))), "a miss on the dice is an attack");
        }

        public static void AnAttackRuleWithTheWrongWeaponKindIsNotTheAttemptedAttack()
        {
            Assert.True(!EncounterChecks.AttackMade(Attempt(true, Rule("flyer", "warrior", false))), "a melee rule for a ranged attempt");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", true))), "a ranged rule for a melee attempt");
        }

        public static void AnAttackRuleWithMissingDetailOrAnotherPairIsRejected()
        {
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", null))), "no weapon on the event");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, distance: null))), "no distance");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("ally", "warrior", false))), "another attacker's rule");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "ally", false))), "another target");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false)), "no rule at all");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, distance: 2.5f))), "a rule beyond the weapon's reach");
            AttackAttempt unfinished = Attempt(false, Rule("flyer", "warrior", false));
            unfinished.Finished = false;
            Assert.True(!EncounterChecks.AttackMade(unfinished), "an unfinished command");
        }

        public static void ARangedAttackCountsOnlyWithClearNativeSight()
        {
            Assert.True(EncounterChecks.AttackMade(Attempt(true, Rule("flyer", "warrior", true, sight: true))), "clear sight");
            Assert.True(!EncounterChecks.AttackMade(Attempt(true, Rule("flyer", "warrior", true, sight: false))), "a shot recorded as blocked");
            Assert.True(!EncounterChecks.AttackMade(Attempt(true, Rule("flyer", "warrior", true, sight: null))), "sight not measured");
            Assert.True(EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, sight: false))), "a melee attack does not need the sight test");
        }

        public static void TheFlyerMustBeMeasuredAtTheIntendedHeightAtTheEvent()
        {
            Assert.True(EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, flyerHeight: 3.2f))), "within tolerance of 3 m");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, flyerHeight: 5f))), "the attack happened at 5 m, not the 3 m case");
            Assert.True(!EncounterChecks.AttackMade(Attempt(false, Rule("flyer", "warrior", false, flyerHeight: null))), "height not measured");
            AttackAttempt noFlyer = Attempt(false, Rule("flyer", "warrior", false));
            noFlyer.FlyerId = null;
            Assert.True(!EncounterChecks.AttackMade(noFlyer), "no flyer named for the case");
            AttackAttempt otherFlyer = Attempt(false, Rule("flyer", "warrior", false));
            otherFlyer.FlyerId = "someone-else";
            Assert.True(!EncounterChecks.AttackMade(otherFlyer), "the named flyer is not one of the two units");
            AttackAttempt asTarget = Attempt(true, Rule("warrior", "flyer", true, flyerHeight: 5.1f));
            asTarget.AttackerId = "warrior";
            asTarget.TargetId = "flyer";
            asTarget.FlyerAltitude = 5f;
            Assert.True(EncounterChecks.AttackMade(asTarget), "the flyer as the target, measured at 5 m");
        }

        private static AttackRuleRecord Observed(Func<string> initiator, Func<bool?> sight)
        {
            var reads = new ObservationReads();
            var record = new AttackRuleRecord
            {
                InitiatorId = reads.Read("initiatorId", initiator),
                TargetId = reads.Read("targetId", () => "warrior"),
                Ranged = reads.Read("ranged", () => (bool?)true),
                MechanicsDistance = reads.Read("mechanicsDistance", () => (float?)9f),
                ReachRadius = reads.Read("reachRadius", () => (float?)13.19f),
                SightClear = reads.Read("sightClear", sight),
                InitiatorAboveGround = reads.Read("initiatorAboveGround", () => (float?)3f),
                TargetAboveGround = reads.Read("targetAboveGround", () => (float?)0f),
            };
            record.ObservationError = reads.Errors;
            return record;
        }

        public static void AnObservedEventWhoseDiagnosticReadFailsIsKeptAndProvesNothing()
        {
            AttackRuleRecord good = Observed(() => "flyer", () => true);
            Assert.True(good.Complete && good.ObservationError == null, "every read succeeded");
            AttackRuleRecord noSight = Observed(() => "flyer", () => { throw new InvalidOperationException("line of sight unavailable"); });
            Assert.True(noSight.InitiatorId == "flyer" && noSight.MechanicsDistance == 9f, "the event and its other fields are kept");
            Assert.Contains("sightClear", noSight.ObservationError, "the failed read is named");
            Assert.True(!noSight.Complete, "incomplete");
            Assert.True(!EncounterChecks.AttackMade(Attempt(true, noSight)), "an incomplete observation does not prove a legal attack");
            AttackRuleRecord noIdentity = Observed(() => { throw new InvalidOperationException("unit gone"); }, () => true);
            Assert.True(!noIdentity.IdentityKnown && noIdentity.ObservationError != null, "kept with its units unknown");
            AttackAttempt refused = Refusal(0f, Refused());
            refused.Rules.Add(noIdentity);
            Assert.True(!EncounterChecks.MeleeRefused(refused, 0.1f), "an unidentified attack event during the command cannot be ruled out as this pair's attack");
            AttackAttempt otherPair = Refusal(0f, Refused());
            otherPair.Rules.Add(Rule("ally", "warrior", false));
            Assert.True(EncounterChecks.MeleeRefused(otherPair, 0.1f), "an identified attack by another pair does not matter");
            Assert.True(!EncounterChecks.EveryEventIdentified(null), "no record list is not evidence of absence");
        }

        public static void ARefusalCountsOnlyForThisAttackerTargetAndCommand()
        {
            Assert.True(EncounterChecks.MeleeRefused(Refusal(0.02f, Refused()), 0.1f), "the matching refusal");
            Assert.True(!EncounterChecks.MeleeRefused(Refusal(0.02f, Refused(from: "warrior", to: "flyer")), 0.1f), "an unrelated attacker's refusal");
            Assert.True(!EncounterChecks.MeleeRefused(Refusal(0.02f, Refused(command: 8)), 0.1f), "another command's refusal");
            Assert.True(!EncounterChecks.MeleeRefused(Refusal(0.02f), 0.1f), "no refusal at all (a global counter elsewhere does not count)");
        }

        public static void ARefusedAttackMustNotMoveOrFireARule()
        {
            Assert.True(!EncounterChecks.MeleeRefused(Refusal(0.4f, Refused()), 0.1f), "the attacker walked during the command");
            Assert.True(!EncounterChecks.MeleeRefused(Refusal(null, Refused()), 0.1f), "displacement not measured");
            AttackAttempt fired = Refusal(0.0f, Refused());
            fired.Rules.Add(Rule("flyer", "warrior", false));
            Assert.True(!EncounterChecks.MeleeRefused(fired, 0.1f), "an attack rule fired after all");
            AttackAttempt success = Refusal(0.0f, Refused());
            success.Result = "Success";
            Assert.True(!EncounterChecks.MeleeRefused(success, 0.1f), "a command that ended as a success was not refused");
        }

        private static ReachRole[] Order(string pattern)
        {
            var roles = new List<ReachRole>();
            foreach (char c in pattern) roles.Add(c == 'F' ? ReachRole.Flyer : c == 'W' ? ReachRole.Warrior : c == 'R' ? ReachRole.Ranged : ReachRole.Other);
            return roles.ToArray();
        }

        /// <summary>Drives the progression over repeated rounds of one initiative order; returns the cases in order.</summary>
        private static List<string> Drive(string initiative, int rounds)
        {
            var progress = new ReachProgress();
            var log = new List<string>();
            for (int round = 0; round < rounds && !progress.Complete; round++)
            {
                foreach (ReachRole role in Order(initiative))
                {
                    if (progress.ClimbDue(role))
                    {
                        progress.MarkRaised();
                        log.Add("climb");
                    }

                    ReachCase? next = progress.Next(role);
                    if (next.HasValue)
                    {
                        progress.Record(next.Value);
                        log.Add(next.Value.ToString());
                    }
                }
            }

            if (progress.Complete) log.Add("complete");
            return log;
        }

        public static void EveryInitiativeOrderMakesAllSixCasesWithTheClimbBetweenThePhases()
        {
            foreach (string order in new[] { "FWRA", "WRFA", "RAWF", "AFRW", "WFAR" })
            {
                List<string> log = Drive(order, 6);
                int climb = log.IndexOf("climb");
                Assert.True(log.Contains("complete"), order + ": not complete: " + string.Join(",", log));
                Assert.True(climb > log.IndexOf("FlyerMeleeLow") && climb > log.IndexOf("WarriorMeleeLow") && climb > log.IndexOf("RangedLow"), order + ": climb before a low case");
                Assert.True(climb < log.IndexOf("FlyerMeleeHigh") && climb < log.IndexOf("WarriorMeleeHigh") && climb < log.IndexOf("RangedHigh"), order + ": a high case before the climb");
                Assert.Equal(8, log.Count, order + ": six cases, one climb, complete");
            }
        }

        public static void RecordedMetadataWithoutTheEnemyCasesIsNotComplete()
        {
            var progress = new ReachProgress();
            progress.Record(ReachCase.FlyerMeleeLow);
            Assert.True(!progress.LowComplete && !progress.ClimbDue(ReachRole.Flyer), "no climb with the enemies' low cases missing");
            Assert.True(progress.Next(ReachRole.Flyer) == null, "the flyer waits for the enemies");
            progress.Record(ReachCase.WarriorMeleeLow);
            progress.Record(ReachCase.RangedLow);
            progress.MarkRaised();
            progress.Record(ReachCase.FlyerMeleeHigh);
            Assert.True(!progress.Complete, "the flyer's high case alone does not finish the scenario");
            bool threw = false;
            try { new ReachProgress().Record(ReachCase.RangedHigh); } catch (InvalidOperationException) { threw = true; }
            Assert.True(threw, "a high case cannot be recorded before the climb");
        }
    }
}
