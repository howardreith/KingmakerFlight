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
            InitiatorAboveGround = 3f, TargetAboveGround = 0f,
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

        private static AttackRuleRecord WarriorOnFlyer(float distance = 1.5f, bool? ranged = false, float? flyerHeight = 3f) => new AttackRuleRecord
        {
            InitiatorId = "warrior", TargetId = "flyer", Ranged = ranged, Hit = false, MechanicsDistance = distance, ReachRadius = 1.61f, SightClear = true,
            InitiatorAboveGround = 0f, TargetAboveGround = flyerHeight,
        };

        public static void TheWarriorsOwnLegalMeleeAttackOnTheFlyerAtThreeMetresCounts()
        {
            var turns = new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer()) };
            Assert.True(EncounterCompletionChecks.AiAttackedFlyerInReach(turns, "warrior", "flyer", 3f), "a missed legal melee attack is still the AI's attack");
        }

        public static void AnAiAttackOnTheFlyerNeedsTheLowPhaseMeleeAndLegality()
        {
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low) }, "warrior", "flyer", 3f), "no attack");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.High, WarriorOnFlyer()) }, "warrior", "flyer", 3f), "not at 3 m");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(ranged: true)) }, "warrior", "flyer", 3f), "a ranged attack");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(distance: 2.5f)) }, "warrior", "flyer", 3f), "beyond reach");
            AttackRuleRecord onAlly = WarriorOnFlyer();
            onAlly.TargetId = "ally";
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, onAlly) }, "warrior", "flyer", 3f), "another target");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(null, "warrior", "flyer", 3f), "nothing recorded");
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
            new AttackRuleRecord { InitiatorId = "ranged", TargetId = "flyer", Ranged = true, MechanicsDistance = distance, ReachRadius = radius, SightClear = sight, InitiatorAboveGround = 0f, TargetAboveGround = 5f };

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

        private static MoveRecord Move(bool inCombat, float commanded = 2f, float travelled = 2f, float toDestination = 0.1f) => new MoveRecord
        {
            Dispatched = true, InCombatAtDispatch = inCombat, TurnBasedAtDispatch = inCombat, ControlLockedAtDispatch = false, Commanded = commanded, Travelled = travelled,
            Finished = true, Result = "Success", DistanceToDestination = toDestination, Grounded = true, OwnedRecords = 0, OwnedAltitude = null,
        };

        public static void AnInterruptedOrShortGroundMoveIsNotArrival()
        {
            Assert.True(EncounterCompletionChecks.MoveArrived(Move(false), false, 0.45f), "arrived on the ground after combat");
            MoveRecord interrupted = Move(false);
            interrupted.Result = "Interrupt";
            Assert.True(!EncounterCompletionChecks.MoveArrived(interrupted, false, 0.45f), "interrupted");
            MoveRecord timedOut = Move(false, travelled: 1.1f, toDestination: 0.9f);
            timedOut.Finished = false;
            timedOut.Result = "None";
            Assert.True(!EncounterCompletionChecks.MoveArrived(timedOut, false, 0.45f), "timed out after about 1 m of 2 m");
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(false, toDestination: 0.9f), false, 0.45f), "stopped short of the destination");
            MoveRecord airborne = Move(false);
            airborne.Grounded = false;
            Assert.True(!EncounterCompletionChecks.MoveArrived(airborne, false, 0.45f), "not grounded");
            MoveRecord unmeasured = Move(false);
            unmeasured.DistanceToDestination = null;
            Assert.True(!EncounterCompletionChecks.MoveArrived(unmeasured, false, 0.45f), "arrival not measured");
            MoveRecord stillOwned = Move(false);
            stillOwned.OwnedAltitude = 3f;
            Assert.True(!EncounterCompletionChecks.MoveArrived(stillOwned, false, 0.45f), "Flight still owns the unit");
        }

        public static void ADestinationSnappedToTheStartIsNotAMove()
        {
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(false, commanded: 0.05f, travelled: 0.02f, toDestination: 0.03f), false, 0.45f), "a zero-length destination 'arrives' at once");
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(true, commanded: 0.05f, travelled: 0.02f, toDestination: 0.03f), true, 0.45f), "the same in combat");
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(false, commanded: 2f, travelled: 0.3f, toDestination: 0.3f), false, 0.45f), "commanded 2 m but barely moved");
        }

        public static void TheCombatStateAtDispatchMustBeTheOneClaimed()
        {
            MoveRecord notDispatched = new MoveRecord { Dispatched = false, InCombatAtDispatch = true };
            Assert.True(!EncounterCompletionChecks.MoveArrived(notDispatched, false, 0.45f), "the combat-exit wait expired: no postcombat move was issued");
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(true), false, 0.45f), "a 'postcombat' move issued while combat continued");
            Assert.True(!EncounterCompletionChecks.MoveArrived(Move(false), true, 0.45f), "an 'in-combat' move issued out of combat");
            MoveRecord realTime = Move(true);
            realTime.TurnBasedAtDispatch = false;
            Assert.True(!EncounterCompletionChecks.MoveArrived(realTime, true, 0.45f), "in combat but not on the flyer's turn-based turn");
            Assert.True(EncounterCompletionChecks.MoveArrived(Move(true), true, 0.45f), "in turn-based combat as claimed");
            MoveRecord locked = Move(false);
            locked.ControlLockedAtDispatch = true;
            Assert.True(!EncounterCompletionChecks.MoveArrived(locked, false, 0.45f), "issued while a cutscene held the controls");
            MoveRecord unknownLock = Move(false);
            unknownLock.ControlLockedAtDispatch = null;
            Assert.True(!EncounterCompletionChecks.MoveArrived(unknownLock, false, 0.45f), "the control lock was not read");
        }

        public static void AnAttackCountsOnlyWhenTheCommandCompletedWithItsRuleInsideIt()
        {
            Assert.True(EncounterCompletionChecks.AttackCompletedInWindow(true, 1, 0), "completed, rule inside the command");
            Assert.True(!EncounterCompletionChecks.AttackCompletedInWindow(false, 1, 0), "a real hit followed by a stuck command (timeout)");
            Assert.True(!EncounterCompletionChecks.AttackCompletedInWindow(true, 0, 1), "the rule arrived only after completion");
            Assert.True(!EncounterCompletionChecks.AttackCompletedInWindow(true, 1, 1), "a further matching rule after completion");
            Assert.True(!EncounterCompletionChecks.AttackCompletedInWindow(true, 0, 0), "no rule at all");
            List<HeightSample> timedOut = Samples(6);
            timedOut.RemoveAll(s => s.Phase == "after");
            Assert.True(!EncounterCompletionChecks.HeightsThroughAttack(timedOut, FlyerRule(), "flyer", "warrior", false, 1.408f, 4.408f, 3f, 5), "frames after a timeout are not 'after' samples");
        }

        public static void ReleaseIsJudgedAtTheLandingObservation()
        {
            Assert.True(EncounterCompletionChecks.LandedAndReleased(true, true, null, 0), "grounded and released at the landing");
            Assert.True(!EncounterCompletionChecks.LandedAndReleased(true, true, 3f, 1), "still owned at the landing (a later count of 0 must not stand in)");
            Assert.True(!EncounterCompletionChecks.LandedAndReleased(true, true, null, null), "ownership not measured at the landing");
            Assert.True(!EncounterCompletionChecks.LandedAndReleased(true, false, null, 0), "not grounded");
            Assert.True(!EncounterCompletionChecks.LandedAndReleased(false, true, null, 0), "the command was refused");
        }

        public static void AnUnidentifiedAttackEventBlocksClaimsAboutAllAttacks()
        {
            EnemyTurnRecord shot = Turn("ranged", true, 0f, Shot(8f, 31f, true));
            shot.UnidentifiedEvents = 1;
            Assert.True(!EncounterCompletionChecks.ObservedAttacksLegal(new List<EnemyTurnRecord> { shot }), "an unreadable event may have been an illegal attack");
            EnemyTurnRecord high = WarriorTurn(EncounterPhase.High);
            high.UnidentifiedEvents = 1;
            Assert.True(!EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(new List<EnemyTurnRecord> { high }, "warrior", "flyer"), "an unreadable event may have been the melee attack");
            AttackRuleRecord incomplete = Shot(8f, 31f, true);
            incomplete.ObservationError = "sightClear: InvalidOperationException: unavailable";
            Assert.True(!EncounterCompletionChecks.ObservedAttacksLegal(new List<EnemyTurnRecord> { Turn("ranged", true, 0f, incomplete) }), "an incomplete record is not a legal attack");
        }

        public static void TheAiAttackAtThreeMetresNeedsTheFlyerMeasuredAtThreeMetres()
        {
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(flyerHeight: 0f)) }, "warrior", "flyer", 3f), "the flyer was on the ground at the event");
            Assert.True(!EncounterCompletionChecks.AiAttackedFlyerInReach(new List<EnemyTurnRecord> { WarriorTurn(EncounterPhase.Low, WarriorOnFlyer(flyerHeight: null)) }, "warrior", "flyer", 3f), "height not measured");
        }

        private static List<HeightSample> Travel(int count, float aboveGround = 5f, float viewDelta = 0f, float? owned = 5f)
        {
            var list = new List<HeightSample>();
            for (int i = 0; i < count; i++) list.Add(new HeightSample { Phase = "travel", Ground = 1f + 0.01f * i, EntityY = 1f + 0.01f * i + aboveGround, ViewY = 1f + 0.01f * i + aboveGround + viewDelta, OwnedAltitude = owned });
            return list;
        }

        private static MoveRecord AirMove(float travelled = 2.4f) => new MoveRecord
        {
            Dispatched = true, InCombatAtDispatch = true, TurnBasedAtDispatch = true, Commanded = 2.5f, Travelled = travelled, Finished = true, Result = "Success",
            DistanceToDestination = 0.1f, Grounded = false, OwnedRecords = 1, OwnedAltitude = 5f,
        };

        public static void AirborneTravelNeedsBothHeightsThroughoutAMeaningfulMove()
        {
            Assert.True(EncounterCompletionChecks.AirborneTravel(AirMove(), Travel(30), 5f, 10), "displayed and mechanical heights at 5 m over 2.4 m of travel");
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(), Travel(30, viewDelta: 0.3f), 5f, 10), "the view lagged the entity");
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(), Travel(30, aboveGround: 4.6f), 5f, 10), "the entity sank");
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(), Travel(30, owned: null), 5f, 10), "ownership lost during travel");
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(travelled: 0.2f), Travel(30), 5f, 10), "no meaningful travel");
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(), Travel(4), 5f, 10), "too few samples");
            List<HeightSample> gap = Travel(30);
            gap[12].ViewY = null;
            Assert.True(!EncounterCompletionChecks.AirborneTravel(AirMove(), gap, 5f, 10), "a frame without the view's height");
            MoveRecord landedAfter = AirMove();
            landedAfter.OwnedAltitude = null;
            Assert.True(!EncounterCompletionChecks.AirborneTravel(landedAfter, Travel(30), 5f, 10), "not still airborne at 5 m when the move ended");
            MoveRecord outOfCombat = AirMove();
            outOfCombat.InCombatAtDispatch = false;
            Assert.True(!EncounterCompletionChecks.AirborneTravel(outOfCombat, Travel(30), 5f, 10), "not on the flyer's turn in combat");
        }
    }
}
