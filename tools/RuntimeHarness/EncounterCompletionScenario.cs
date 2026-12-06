using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02-3 native scenario ("s02-encounter", and "s02-encounter-open" in a qualified open area): the first tactical
    /// flight encounter in native turn-based combat. The enemies' own AI chooses every enemy action; the harness issues
    /// only the party's. The party flyer faces a kobold melee warrior beside it (1.2 m) and a kobold ranged fighter about
    /// 9 m away. The grounded ally stands about 8 m from the warrior, within one move: at 3 m the warrior's AI must prefer
    /// the flyer over a reachable grounded target, and at 5 m, with the flyer out of its reach, it has somewhere to go. (At
    /// 17 m the warrior's AI sometimes acted on the ally and sometimes ignored it; each enemy turn now records whether the
    /// ally is in its group's memory, the AI's list of known enemies.)
    /// <list type="bullet">
    /// <item>Low phase (3 m): the flyer's melee attack on the warrior, with its ground, entity and view heights sampled
    /// before, during and after the command and at the matched attack rule. The warrior's AI turns at 3 m are recorded
    /// (its melee attack on the flyer is legal there).</item>
    /// <item>On a flyer turn after at least one warrior turn at 3 m, the flyer climbs to 5 m by the controls command (paid
    /// from movement), beyond the warrior's reach.</item>
    /// <item>High phase (5 m): every enemy turn is recorded per enemy. That covers whether the engine ended it by itself,
    /// what it did (attacked, with each attack's legality from the weapon, target, distance, range and sight at the
    /// attack; repositioned; refused; or nothing), and the product's refusals of that enemy's attacks. Each turn's baselines
    /// are taken before the turn starts, because the AI decides in the turn's first frame.</item>
    /// <item>On its first turn at 5 m the flyer travels about 2.5 m horizontally (a native move order on a forced path),
    /// with ground, entity, view and owned altitude sampled every frame: displayed and mechanical height during airborne
    /// travel.</item>
    /// <item>Once each enemy has acted at 5 m, or has had <see cref="MaxHighTurns"/> turns there, the flyer lands by the
    /// controls command; its release is judged at that observation. On its next turn a native move order with a forced
    /// path (the engine follows it instead of the on-screen preview) must travel at least 1 m and arrive on the ground in
    /// turn-based combat. The enemies are then removed; only once combat has ended is an ordinary move order issued, and
    /// it must travel and arrive too.</item>
    /// <item>The flyer's own attack counts only if the command completes within its wait and the matching rule fires
    /// inside the command; "after" samples start at completion.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const int MinHeightSamples = 5;
        private const float MoveApproach = 0.3f;
        private const float MoveArrivalTolerance = MoveApproach + 0.15f;
        private const int MaxHighTurns = 3;
        private const int MinTravelSamples = 10;

        private IEnumerator EncounterCompletion(UnitEntityData flyer, UnitEntityData ally)
        {
            var setup = new JObject();
            Check("product attack reach guard ready", product.ReachGuardReady, new JObject { ["status"] = product.ReachGuardStatus });
            Vector3 forward = flyer.View.transform.forward;
            Vector3 right = flyer.View.transform.right;
            // The grounded ally about 7 m behind the flyer and 8 m from the warrior (spawned at right 1.2 m): one move away.
            // At 17 m (runs 20261206T033905Z, T034840Z, T035959Z) the warrior's AI, with the flyer out of reach at 5 m,
            // ended its turns without acting on the ally; in T034629Z it walked to it.
            ally.Translocate(ObstacleAnalyzer.GetNearestNode(flyer.Position - forward * 6f - right * 4f).clampedPosition, null);
            ally.Commands.InterruptAll();
            // Turn-based on and the flyer airborne before any enemy exists: enemies spawned near the party may notice it
            // at once and start combat, and the takeoff must not happen in combat (run 20261205T213308Z).
            EnableTurnBased();
            string takeoff = product.TryTakeOff(flyer, ReachAltitudeIn);
            setup["takeoffRefusal"] = takeoff;
            yield return Seconds(1f);
            // The warrior stands within the flyer's horizontal reach (as in s02-reach), so the flyer's 3 m attack needs no
            // approach (run 20261205T213411Z had it out of reach).
            UnitEntityData melee = SpawnEnemy(MeleeEnemyName, flyer.Position + right * 1.2f);
            UnitEntityData ranged = SpawnEnemy(RangedEnemyName, flyer.Position + forward * 9f);
            bool spawned = melee != null && ranged != null;
            setup["melee"] = melee == null ? null : EncounterUnit(melee);
            setup["ranged"] = ranged == null ? null : EncounterUnit(ranged);
            setup["allyFromFlyer"] = HorizontalDistance(ally.Position, flyer.Position);
            setup["allyFromWarrior"] = melee == null ? (float?)null : HorizontalDistance(ally.Position, melee.Position);
            Check("encounter setup: kobold melee warrior and ranged fighter spawned", spawned, setup);
            if (!spawned) yield break;
            yield return Seconds(1f);
            foreach (UnitEntityData unit in new[] { flyer, ally, melee, ranged }) RaiseHitPoints(unit);
            attackLog = new AttackLog();
            EventBus.Subscribe(attackLog);
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);

            bool started = takeoff == null && TurnBasedReady() && product.OwnedAltitude(flyer) == ReachAltitudeIn;
            Check("encounter setup: native turn-based combat started with the flyer airborne at 3 m and enemy AI active", started && melee.IsBrainActive && ranged.IsBrainActive, setup);
            if (!started) yield break;

            var enemyTurns = new List<EnemyTurnRecord>();
            var enemyJson = new JArray();
            var flyer1 = new JObject();
            var flyer2 = new JObject();
            var flyer3 = new JObject();
            var flyer4 = new JObject();
            List<HeightSample> samples = null;
            AttackRuleRecord flyerRule = null;
            JObject flyerRuleJson = null;
            CommandOutcome landing = null;
            MoveRecord tbMove = null, postMove = null, airMove = null;
            List<HeightSample> airSamples = null;
            var flyer5 = new JObject();
            Vector3? landedAt = null;
            string phase = EncounterPhase.Low;
            bool attacked = false, done = false;
            string[] enemyIds = { melee.UniqueId, ranged.UniqueId };
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 360f;
            while (Time.realtimeSinceStartup < deadline && !done)
            {
                // The next turn's baselines are taken before it starts: an AI decides in the turn's first frame, before
                // NextActingTurn returns (run 20261206T033905Z: the warrior's refused attack at 5 m was missed).
                var baseline = new TurnBaseline(product.AttackRefusals, product.AiScoresCorrected, product.AiOptionsExcluded, attackLog.Records.Count, melee.Position, ranged.Position);
                TurnController found = null;
                yield return NextActingTurn(turn, 30f, t => found = t);
                if (found == null) break;
                turn = found; // the last processed turn: the next search starts after it
                UnitEntityData unit = turn.Unit;
                if (unit == melee || unit == ranged)
                {
                    yield return WatchEnemyTurn(turn, unit == melee ? "melee" : "ranged", phase, flyer, ally, baseline, unit == melee ? baseline.MeleeStart : baseline.RangedStart, enemyTurns, enemyJson);
                    continue;
                }

                if (unit == flyer)
                {
                    if (!attacked)
                    {
                        attacked = true;
                        yield return SampledAttack(flyer, melee, flyer1, (s, r, j) => { samples = s; flyerRule = r; flyerRuleJson = j; });
                    }
                    else if (phase == EncounterPhase.Low && enemyTurns.Any(t => t.UnitId == melee.UniqueId && t.Phase == EncounterPhase.Low))
                    {
                        Outcome(flyer, "ascend", flyer2, "climbTo4");
                        yield return Seconds(0.5f);
                        Outcome(flyer, "ascend", flyer2, "climbTo5");
                        yield return Seconds(0.5f);
                        flyer2["ownedAltitude"] = product.OwnedAltitude(flyer);
                        flyer2["measured"] = F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]);
                        if (product.OwnedAltitude(flyer) == ReachAltitudeOut) phase = EncounterPhase.High;
                    }
                    else if (phase == EncounterPhase.High && airMove == null)
                    {
                        // Horizontal travel while airborne at 5 m, on the flyer's own turn, sampled every frame (charter
                        // M1: displayed and mechanical height during airborne travel).
                        yield return AirborneLeg(flyer, turn, flyer5, (m, s) => { airMove = m; airSamples = s; });
                    }
                    else if (phase == EncounterPhase.High && EncounterCompletionChecks.HighPhaseDone(enemyTurns, enemyIds, MaxHighTurns))
                    {
                        landing = Outcome(flyer, "land", flyer3, "landing");
                        yield return Seconds(1f);
                        // Release is judged here, at the landing observation, before any later move or teardown.
                        flyer3["afterLanding"] = NativeProbe.Unit(flyer, product);
                        flyer3["ownedAltitudeAtLanding"] = product.OwnedAltitude(flyer);
                        flyer3["ownedRecordsAtLanding"] = product.OwnedCount;
                        landedAt = flyer.Position;
                        phase = EncounterPhase.Landed;
                    }
                    else if (phase == EncounterPhase.Landed)
                    {
                        // A turn-based move with a forced path: in turn-based combat UnitCommand.TickApproaching follows
                        // the command's ForcedPath, or else the on-screen path preview (run 20261205T213411Z). The path is
                        // a straight two-point line on the measured ground, away from the warrior.
                        Vector3 tbStart = flyer.Position;
                        Vector3 tbDestination = ObstacleAnalyzer.GetNearestNode(tbStart - flyer.View.transform.right * 2f).clampedPosition;
                        var tbOrder = new UnitMoveTo(tbDestination, MoveApproach) { ForcedPath = new ForcedPath(new List<Vector3> { tbStart, tbDestination }) };
                        float budgetBefore = flyer.CombatState.Cooldown.MoveAction;
                        tbMove = new MoveRecord
                        {
                            Dispatched = true, InCombatAtDispatch = Game.Instance.Player.IsInCombat, ControlLockedAtDispatch = Game.Instance.CutsceneLock,
                            TurnBasedAtDispatch = CombatController.IsInTurnBasedCombat() && CurrentTurn == turn && turn.Unit == flyer,
                            Commanded = HorizontalDistance(tbStart, tbDestination),
                        };
                        flyer.Commands.Run(tbOrder);
                        for (float w = 0f; w < 8f && !tbOrder.IsFinished; w += Time.unscaledDeltaTime) yield return null;
                        yield return Seconds(0.5f);
                        JObject tbAfter = NativeProbe.Unit(flyer, product);
                        FinishMove(tbMove, tbOrder, flyer, tbStart, tbDestination, tbAfter);
                        flyer4["turnBasedMove"] = MoveJson(tbMove, tbAfter);
                        flyer4["turnBasedMove"]["moveCooldownBefore"] = budgetBefore;
                        flyer4["turnBasedMove"]["moveCooldownAfter"] = flyer.CombatState.Cooldown.MoveAction;
                        done = true;
                    }
                }

                yield return EndTurn(turn);
            }

            // Ordinary control after the encounter: the enemies are removed, combat ends, and a native move order must
            // arrive at its destination on the ground.
            if (done)
            {
                foreach (UnitEntityData enemy in encounterUnits.Where(u => u != null && !u.Destroyed)) enemy.Destroy();
                for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
                bool combatEnded = !Game.Instance.Player.IsInCombat;
                flyer4["combatEndedBeforeMove"] = combatEnded;
                postMove = new MoveRecord { Dispatched = false, InCombatAtDispatch = Game.Instance.Player.IsInCombat };
                if (combatEnded)
                {
                    // Issued only once combat has ended and the game has handed control back: in runs
                    // 20261206T162857Z, T163455Z and T164350Z a ThornRiverCamp cutscene took the controls a few seconds
                    // after combat ended (CommandLockControls, which interrupts every unit command), so the order ended
                    // "Interrupt" short of its destination with Flight owning nothing. The order now waits at least 2 s
                    // and until no cutscene has held the controls for 3 s (at most 40 s), and records that wait.
                    float settled = 0f, lockedSeconds = 0f, waitedForControl = 0f;
                    bool lockSeen = false;
                    while (waitedForControl < 40f && (waitedForControl < 2f || settled < 3f))
                    {
                        bool locked = Game.Instance.CutsceneLock;
                        lockSeen |= locked;
                        if (locked) { lockedSeconds += 0.1f; settled = 0f; } else settled += 0.1f;
                        waitedForControl += 0.1f;
                        yield return new WaitForSecondsRealtime(0.1f);
                    }

                    flyer4["controlWait"] = new JObject { ["seconds"] = waitedForControl, ["cutsceneLockSeen"] = lockSeen, ["lockedSeconds"] = lockedSeconds, ["unlockedFor"] = settled };
                    // Back to where the flyer landed: a fixed point it has already stood on. Destinations along the
                    // flyer's facing varied from run to run, and in T164842Z the cutscene began about 0.8 s into the move
                    // even though no lock was seen during a 3 s wait (as in every earlier run, whatever the wait).
                    Vector3 start = flyer.Position;
                    Vector3 destination = ObstacleAnalyzer.GetNearestNode(landedAt ?? start + flyer.View.transform.right * 2f).clampedPosition;
                    var order = new UnitMoveTo(destination, MoveApproach);
                    postMove.Dispatched = true;
                    postMove.InCombatAtDispatch = Game.Instance.Player.IsInCombat;
                    postMove.ControlLockedAtDispatch = Game.Instance.CutsceneLock;
                    postMove.TurnBasedAtDispatch = CombatController.IsInTurnBasedCombat();
                    postMove.Commanded = HorizontalDistance(start, destination);
                    var trace = new JArray();
                    InterruptProbe.Watch(harmony, order);
                    flyer.Commands.Run(order);
                    float w = 0f;
                    for (; w < 8f && !order.IsFinished; w += Time.unscaledDeltaTime)
                    {
                        if (trace.Count < 400) trace.Add(MoveFrame(flyer, order, w));
                        yield return null;
                    }

                    trace.Add(MoveFrame(flyer, order, w));
                    JArray interrupts = InterruptProbe.Stop(harmony);
                    yield return Seconds(0.5f);
                    JObject after = NativeProbe.Unit(flyer, product);
                    FinishMove(postMove, order, flyer, start, destination, after);
                    flyer4["move"] = MoveJson(postMove, after);
                    flyer4["move"]["controlLockedAtDispatch"] = postMove.ControlLockedAtDispatch;
                    flyer4["move"]["destination"] = NativeProbe.V(destination);
                    flyer4["move"]["toLandingPoint"] = landedAt.HasValue;
                    flyer4["move"]["frames"] = trace;
                    flyer4["move"]["interruptedBy"] = interrupts;
                }
                else
                {
                    flyer4["move"] = new JObject { ["dispatched"] = false, ["reason"] = "combat had not ended within 15 s of removing the enemies" };
                }
            }

            stages.Add(new JObject { ["label"] = "encounter-enemy-turns", ["turns"] = enemyJson });
            stages.Add(new JObject { ["label"] = "encounter-flyer", ["attack"] = flyer1, ["climb"] = flyer2, ["airborneTravel"] = flyer5, ["landing"] = flyer3, ["afterLanding"] = flyer4, ["phaseReached"] = phase });
            evidence.WriteJson("encounter-attacks.json", new JArray(attackLog.Attacks));

            bool heights = EncounterCompletionChecks.HeightsThroughAttack(samples, flyerRule, flyer.UniqueId, melee.UniqueId, false,
                F(flyerRuleJson?["initiatorGround"]), F(flyerRuleJson?["initiatorViewY"]), ReachAltitudeIn, MinHeightSamples);
            bool inWindow = EncounterCompletionChecks.AttackCompletedInWindow((bool?)flyer1["completed"] == true, (int?)flyer1["matchesInWindow"] ?? 0, (int?)flyer1["matchesAfterCompletion"] ?? 1);
            Check("encounter: the flyer's melee attack at 3 m is made and its displayed and mechanical heights agree through it (the command completed, with its rule inside the command)",
                inWindow && heights && EncounterCompletionChecks.AttackLegal(flyerRule), flyer1);
            Check("encounter: at 3 m the warrior's own AI attacked the airborne flyer, legally (melee, in reach, flyer measured at 3 m)",
                EncounterCompletionChecks.AiAttackedFlyerInReach(enemyTurns, melee.UniqueId, flyer.UniqueId, ReachAltitudeIn), enemyJson);
            Check("encounter: the flyer climbs to 5 m on its turn by the controls command",
                (bool?)flyer2["climbTo4"]?["accepted"] == true && (bool?)flyer2["climbTo5"]?["accepted"] == true && (float?)flyer2["ownedAltitude"] == ReachAltitudeOut
                && Near(F(flyer2["measured"]), ReachAltitudeOut, 0.05f), flyer2);
            Check("encounter: at 5 m the warrior's own AI made no melee attack on the flyer and ended each turn itself",
                EncounterCompletionChecks.NoMeleeOnFlyerBeyondReach(enemyTurns, melee.UniqueId, flyer.UniqueId), enemyJson);
            Check("encounter: each enemy completed its own turns after the climb, every turn ended by the engine (no watchdog)",
                EncounterCompletionChecks.EachEnemyCompletedTurnsAfterClimb(enemyTurns, enemyIds), enemyJson);
            Check("encounter: each enemy acted after the climb (attacked or repositioned)", EncounterCompletionChecks.EachEnemyActedAfterClimb(enemyTurns, enemyIds), enemyJson);
            Check("encounter: an enemy attack was observed after the climb and every enemy attack was legal when made",
                EncounterCompletionChecks.ObservedAttacksLegal(enemyTurns), enemyJson);
            Check("encounter: at 5 m, on its own turn, the flyer travelled horizontally with its displayed and mechanical heights at 5 m throughout",
                EncounterCompletionChecks.AirborneTravel(airMove, airSamples, ReachAltitudeOut, MinTravelSamples), flyer5);
            Check("encounter: landing by the controls command restored the ground and released the flyer (judged at the landing)",
                EncounterCompletionChecks.LandedAndReleased(landing != null && landing.Accepted,
                    ScenarioChecks.Grounded(F(flyer3["afterLanding"]?["flyHeight"]), F(flyer3["afterLanding"]?["entityAboveSurface"])),
                    (float?)flyer3["ownedAltitudeAtLanding"], (int?)flyer3["ownedRecordsAtLanding"]), flyer3);
            Check("encounter: after landing, a turn-based move order on a forced path arrives on the ground in combat (issued on the flyer's turn, at least 1 m commanded and travelled)",
                EncounterCompletionChecks.MoveArrived(tbMove, true, MoveArrivalTolerance), flyer4["turnBasedMove"]);
            Check("encounter: after landing, once combat ended, an ordinary move order arrives on the ground (issued only after combat ended, at least 1 m commanded and travelled)",
                EncounterCompletionChecks.MoveArrived(postMove, false, MoveArrivalTolerance), flyer4["move"]);
        }

        /// <summary>
        /// One enemy turn under its own AI: waits until the engine ends it (the harness ends it only after the limit, and
        /// that intervention is recorded as a failure), then records what this enemy did.
        /// </summary>
        private IEnumerator WatchEnemyTurn(TurnController turn, string role, string phase, UnitEntityData flyer, UnitEntityData ally, TurnBaseline baseline, Vector3 start, List<EnemyTurnRecord> into, JArray json)
        {
            UnitEntityData enemy = turn.Unit;
            int ruleIndex = baseline.AttackIndex;
            bool afterClimb = phase == EncounterPhase.High;
            int refusalsBefore = baseline.Refusals;
            int? aiCorrectedBefore = baseline.AiScoresCorrected;
            float waited = 0f;
            const float Limit = 25f;
            // Every command the enemy's AI starts in the turn (type, target, AI action, result): what it chose.
            var commands = new JArray();
            var seen = new HashSet<int>();
            var seenCommands = new List<KeyValuePair<UnitCommand, JObject>>();
            while (CurrentTurn == turn && turn.Status != TurnController.TurnStatus.Ended && waited < Limit)
            {
                foreach (UnitCommand command in enemy.Commands.Raw.Where(c => c != null))
                {
                    if (!seen.Add(RuntimeHelpers.GetHashCode(command))) continue;
                    var entry = new JObject
                    {
                        ["type"] = command.GetType().Name, ["target"] = command.TargetUnit?.CharacterName, ["targetId"] = command.TargetUnit?.UniqueId,
                        ["aiAction"] = command.AiAction?.name, ["t"] = Math.Round(waited, 2),
                    };
                    commands.Add(entry);
                    seenCommands.Add(new KeyValuePair<UnitCommand, JObject>(command, entry));
                }

                foreach (KeyValuePair<UnitCommand, JObject> pair in seenCommands.Where(p => p.Value["result"] == null && p.Key.IsFinished)) pair.Value["result"] = pair.Key.Result.ToString();
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            foreach (KeyValuePair<UnitCommand, JObject> pair in seenCommands.Where(p => p.Value["result"] == null)) pair.Value["result"] = pair.Key.IsFinished ? pair.Key.Result.ToString() : "unfinished";
            bool ended = CurrentTurn != turn || turn.Status == TurnController.TurnStatus.Ended;
            int refusalCount = product.AttackRefusals - refusalsBefore;
            List<RefusalRecord> refusals = Refusals(product.AttackRefusalLog.Reverse().Take(Math.Max(0, refusalCount)).Reverse())
                .Where(r => r.AttackerId == enemy.UniqueId).ToList();
            var record = new EnemyTurnRecord
            {
                UnitId = enemy.UniqueId,
                Role = role,
                Phase = phase,
                AfterClimb = afterClimb,
                EndedByItself = ended,
                WatchdogIntervened = !ended,
                Moved = HorizontalDistance(start, enemy.Position),
                Attacks = attackLog.Records.Skip(ruleIndex).Where(r => r.InitiatorId == enemy.UniqueId).ToList(),
                Refusals = refusals,
                UnidentifiedEvents = attackLog.Records.Skip(ruleIndex).Count(r => !r.IdentityKnown),
            };
            into.Add(record);
            json.Add(new JObject
            {
                ["unit"] = enemy.CharacterName,
                ["unitId"] = record.UnitId,
                ["role"] = role,
                ["phase"] = phase,
                ["afterClimb"] = afterClimb,
                ["endedByItself"] = ended,
                ["watchdogIntervened"] = record.WatchdogIntervened,
                ["seconds"] = waited,
                ["moved"] = record.Moved,
                ["action"] = EncounterCompletionChecks.Action(record),
                ["attacks"] = new JArray(record.Attacks.Select(a => new JObject
                {
                    ["targetId"] = a.TargetId, ["ranged"] = a.Ranged, ["hit"] = a.Hit, ["mechanicsDistance"] = a.MechanicsDistance,
                    ["reachRadius"] = a.ReachRadius, ["sightClear"] = a.SightClear, ["targetAboveGround"] = a.TargetAboveGround,
                    ["complete"] = a.Complete, ["observationError"] = a.ObservationError, ["legal"] = EncounterCompletionChecks.AttackLegal(a),
                })),
                ["unidentifiedEvents"] = record.UnidentifiedEvents,
                ["unreachableMarked"] = enemy.CombatState.AIData.UnreachableUnits.Contains(flyer),
                ["refusals"] = new JArray(refusals.Select(r => new JObject { ["targetId"] = r.TargetId, ["command"] = r.CommandId, ["player"] = r.PlayerIssued, ["reason"] = r.Reason })),
                ["fromAlly"] = ally == null ? (float?)null : HorizontalDistance(enemy.Position, ally.Position),
                ["allyInMemory"] = ally != null && enemy.Group?.Memory != null && enemy.Group.Memory.Contains(ally),
                ["allyVisibleInMemory"] = ally != null && enemy.Group?.Memory != null && enemy.Group.Memory.ContainsVisible(ally),
                ["flyerInMemory"] = enemy.Group?.Memory != null && enemy.Group.Memory.Contains(flyer),
                ["playerMessage"] = product.PlayerMessage,
                ["commands"] = commands,
                ["aiScoresCorrected"] = product.AiScoresCorrected - aiCorrectedBefore,
                ["aiOptionsExcluded"] = product.AiOptionsExcluded - baseline.AiOptionsExcluded,
            });
            if (!ended) yield return EndTurn(turn);
        }

        /// <summary>
        /// The flyer's attack with its heights sampled before, during and after the command; reports the samples and the
        /// matched attack rule (this flyer on this target) with that rule's own height record.
        /// </summary>
        private IEnumerator SampledAttack(UnitEntityData attacker, UnitEntityData target, JObject into, Action<List<HeightSample>, AttackRuleRecord, JObject> observed)
        {
            var samples = new List<HeightSample>();
            for (int i = 0; i < 10; i++)
            {
                samples.Add(SampleHeights(attacker, "before"));
                yield return null;
            }

            int ruleIndex = attackLog.Records.Count;
            var command = new UnitAttack(target);
            attacker.Commands.Run(command);
            bool completed = false;
            for (float w = 0f; w < 10f; w += Time.unscaledDeltaTime)
            {
                if (command.IsFinished)
                {
                    completed = true;
                    break;
                }

                samples.Add(SampleHeights(attacker, "during"));
                yield return null;
            }

            // The matching window is frozen here, at completion: a rule arriving later is reported, not matched. After a
            // timeout the following frames are not "after" samples.
            int windowEnd = attackLog.Records.Count;
            for (int i = 0; i < 10; i++)
            {
                samples.Add(SampleHeights(attacker, completed ? "after" : "timed-out"));
                yield return null;
            }

            Func<int, bool> pair = i => attackLog.Records[i].InitiatorId == attacker.UniqueId && attackLog.Records[i].TargetId == target.UniqueId;
            List<int> inWindow = Enumerable.Range(ruleIndex, windowEnd - ruleIndex).Where(pair).ToList();
            int late = Enumerable.Range(windowEnd, attackLog.Records.Count - windowEnd).Count(pair);
            int match = inWindow.Count > 0 ? inWindow[0] : -1;
            AttackRuleRecord rule = match >= 0 ? attackLog.Records[match] : null;
            JObject ruleJson = match >= 0 ? attackLog.Attacks[match] : null;
            into["completed"] = completed;
            into["matchesInWindow"] = inWindow.Count;
            into["matchesAfterCompletion"] = late;
            into["result"] = command.Result.ToString();
            into["rule"] = ruleJson;
            into["samples"] = new JObject
            {
                ["before"] = samples.Count(s => s.Phase == "before"),
                ["during"] = samples.Count(s => s.Phase == "during"),
                ["after"] = samples.Count(s => s.Phase == "after"),
                ["timedOut"] = samples.Count(s => s.Phase == "timed-out"),
                ["invalid"] = samples.Count(s => !s.Ground.HasValue),
                ["maxEntityAboveGroundError"] = samples.Where(s => s.Ground.HasValue).Select(s => Math.Abs(s.EntityY.Value - s.Ground.Value - ReachAltitudeIn)).DefaultIfEmpty(-1f).Max(),
                ["maxViewEntityDelta"] = samples.Where(s => s.ViewY.HasValue).Select(s => Math.Abs(s.ViewY.Value - s.EntityY.Value)).DefaultIfEmpty(-1f).Max(),
            };
            observed(samples, rule, ruleJson);
            Heal(encounterUnits.Concat(Game.Instance.Player.Party));
        }

        /// <summary>
        /// A short horizontal leg while airborne, on the flyer's own turn in turn-based combat: a native move order on a
        /// forced two-point path over the ground (in turn-based combat the engine follows the command's forced path, not
        /// the on-screen preview), away from the warrior, with ground, entity, view and owned altitude sampled every frame
        /// until it ends.
        /// </summary>
        private IEnumerator AirborneLeg(UnitEntityData flyer, TurnController turn, JObject into, Action<MoveRecord, List<HeightSample>> observed)
        {
            Vector3 start = ObstacleAnalyzer.GetNearestNode(flyer.Position).clampedPosition;
            Vector3 destination = ObstacleAnalyzer.GetNearestNode(start - flyer.View.transform.right * 2.5f).clampedPosition;
            var order = new UnitMoveTo(destination, MoveApproach) { ForcedPath = new ForcedPath(new List<Vector3> { start, destination }) };
            float budgetBefore = flyer.CombatState.Cooldown.MoveAction;
            var move = new MoveRecord
            {
                Dispatched = true, InCombatAtDispatch = Game.Instance.Player.IsInCombat,
                TurnBasedAtDispatch = CombatController.IsInTurnBasedCombat() && CurrentTurn == turn && turn.Unit == flyer,
                Commanded = HorizontalDistance(start, destination),
            };
            var samples = new List<HeightSample>();
            flyer.Commands.Run(order);
            for (float w = 0f; w < 8f && !order.IsFinished; w += Time.unscaledDeltaTime)
            {
                samples.Add(SampleHeights(flyer, "travel"));
                yield return null;
            }

            samples.Add(SampleHeights(flyer, "travel"));
            yield return Seconds(0.5f);
            JObject after = NativeProbe.Unit(flyer, product);
            move.Finished = order.IsFinished;
            move.Result = order.Result.ToString();
            move.Travelled = HorizontalDistance(start, flyer.Position);
            move.DistanceToDestination = HorizontalDistance(flyer.Position, destination);
            move.Grounded = ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"]));
            move.OwnedRecords = product.OwnedCount;
            move.OwnedAltitude = product.OwnedAltitude(flyer);
            JObject json = MoveJson(move, after);
            json["moveCooldownBefore"] = budgetBefore;
            json["moveCooldownAfter"] = flyer.CombatState.Cooldown.MoveAction;
            json["samples"] = samples.Count;
            json["invalidSamples"] = samples.Count(s => !s.Ground.HasValue || !s.ViewY.HasValue || !s.EntityY.HasValue);
            json["maxEntityAboveGroundError"] = samples.Where(s => s.Ground.HasValue && s.EntityY.HasValue).Select(s => Math.Abs(s.EntityY.Value - s.Ground.Value - ReachAltitudeOut)).DefaultIfEmpty(-1f).Max();
            json["maxViewEntityDelta"] = samples.Where(s => s.ViewY.HasValue && s.EntityY.HasValue).Select(s => Math.Abs(s.ViewY.Value - s.EntityY.Value)).DefaultIfEmpty(-1f).Max();
            json["ownedThroughout"] = samples.All(s => s.OwnedAltitude == ReachAltitudeOut);
            into["move"] = json;
            observed(move, samples);
        }

        /// <summary>One frame of a move order: its state, the unit's commands, and any unit within 4 m (diagnostics only).</summary>
        private static JObject MoveFrame(UnitEntityData unit, UnitMoveTo order, float t) => new JObject
        {
            ["t"] = Math.Round(t, 3), ["frame"] = Time.frameCount, ["finished"] = order.IsFinished, ["result"] = order.Result.ToString(),
            ["position"] = NativeProbe.V(unit.Position), ["moving"] = unit.View != null && unit.View.MovementAgent.IsReallyMoving,
            ["commands"] = new JArray(unit.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c == order ? "*" : "") + (c.IsFinished ? ":" + c.Result : ""))),
            ["near"] = new JArray(Game.Instance.State.Units.Where(u => u != null && u != unit && !u.Destroyed && u.IsInGame && HorizontalDistance(u.Position, unit.Position) < 4f)
                .Select(u => u.CharacterName + "@" + HorizontalDistance(u.Position, unit.Position).ToString("0.00"))),
        };

        /// <summary>Completes a ground move's record from the order and the unit's state when it ended.</summary>
        private void FinishMove(MoveRecord move, UnitMoveTo order, UnitEntityData unit, Vector3 start, Vector3 destination, JObject after)
        {
            move.Finished = order.IsFinished;
            move.Result = order.Result.ToString();
            move.Travelled = HorizontalDistance(start, unit.Position);
            move.DistanceToDestination = HorizontalDistance(unit.Position, destination);
            move.Grounded = ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"]));
            move.OwnedRecords = product.OwnedCount;
            move.OwnedAltitude = product.OwnedAltitude(unit);
        }

        private static JObject MoveJson(MoveRecord move, JObject after) => new JObject
        {
            ["dispatched"] = move.Dispatched, ["inCombatAtDispatch"] = move.InCombatAtDispatch, ["turnBasedAtDispatch"] = move.TurnBasedAtDispatch,
            ["commanded"] = move.Commanded, ["travelled"] = move.Travelled, ["finished"] = move.Finished, ["result"] = move.Result,
            ["distanceToDestination"] = move.DistanceToDestination, ["arrivalTolerance"] = MoveArrivalTolerance, ["grounded"] = move.Grounded,
            ["ownedRecords"] = move.OwnedRecords, ["ownedAltitude"] = move.OwnedAltitude, ["after"] = after,
        };

        private HeightSample SampleHeights(UnitEntityData unit, string phase) => new HeightSample
        {
            Phase = phase,
            Ground = NativeProbe.GroundBelow(unit.Position),
            EntityY = unit.Position.y,
            ViewY = unit.View != null ? unit.View.transform.position.y : (float?)null,
            OwnedAltitude = product.OwnedAltitude(unit),
        };
    }

    /// <summary>The counters and positions an enemy turn is measured against, taken before the turn starts.</summary>
    internal struct TurnBaseline
    {
        public TurnBaseline(int refusals, int? aiScoresCorrected, int? aiOptionsExcluded, int attackIndex, Vector3 meleeStart, Vector3 rangedStart)
        {
            Refusals = refusals;
            AiScoresCorrected = aiScoresCorrected;
            AiOptionsExcluded = aiOptionsExcluded;
            AttackIndex = attackIndex;
            MeleeStart = meleeStart;
            RangedStart = rangedStart;
        }

        public int Refusals { get; }
        public int? AiScoresCorrected { get; }
        public int? AiOptionsExcluded { get; }
        public int AttackIndex { get; }
        public Vector3 MeleeStart { get; }
        public Vector3 RangedStart { get; }
    }
}
