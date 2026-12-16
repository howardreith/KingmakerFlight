using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02-1 native scenario ("s02-reach"): reach and targeting in the game's native turn-based combat, the build's
    /// named combat mode. A kobold melee warrior stands 1.2 m from the party flyer, and a kobold ranged fighter about
    /// 9 m away. Their AI brains are paused, so the harness issues every attack on the attacker's own turn. The flyer
    /// takes off to 3 m before combat starts and must stay airborne into turn-based combat.
    /// <para>
    /// Round A, at 3 m: a height difference of 3 m counts as 1.5 m, within the 1.61 m melee reach. The flyer's melee
    /// attack on the grounded warrior, the warrior's melee attack on the flyer and the ranged fighter's attack on the flyer
    /// are each made (an attack rule fires; hit or miss).
    /// Round B, at 5 m: 2.5 m is beyond melee reach. The flyer's melee attack and the warrior's melee attack are each
    /// refused by the product before the attacker moves, with no attack rule. The ranged fighter's attack is still made,
    /// because range and sight permit. Nothing is refused for an attack the engine would allow.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float ReachAltitudeIn = 3f;
        private const float ReachAltitudeOut = 5f;

        private IEnumerator Reach(UnitEntityData flyer, UnitEntityData ally, bool destination = false)
        {
            if (destination)
            {
                var wings = GrantWingsAbility(flyer, DiagnoseWings[0][2], "A");
                if (wings != null && !wings.IsOn) wings.IsOn = true;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("reachLanding", () => LandIfHeld(flyer, ally)));
                PadMoves.Watch(flyer, harmony);
                yield return Seconds(1f);
            }
            var setup = new JObject();
            setup["reachGuard"] = new JObject { ["ready"] = product.ReachGuardReady, ["status"] = product.ReachGuardStatus };
            Check("product attack reach guard ready", product.ReachGuardReady, setup["reachGuard"]);

            Vector3 side = flyer.View.transform.right;
            Vector3 forward = flyer.View.transform.forward;
            Vector3 ground = flyer.Position;
            // The nearby opponents can trigger combat on spawn. Finish the
            // sourced setup before introducing them, at the original floor.
            string takeoff = null;
            if (destination)
            {
                takeoff = product.TryTakeOff(flyer, ReachAltitudeIn);
                yield return Seconds(1f);
                EnableTurnBased();
            }
            UnitEntityData melee = SpawnEnemy(MeleeEnemyName, ground + side * 1.2f);
            UnitEntityData ranged = SpawnEnemy(RangedEnemyName, ground + forward * 9f);
            setup["melee"] = melee == null ? null : EncounterUnit(melee);
            setup["ranged"] = ranged == null ? null : EncounterUnit(ranged);
            bool spawned = melee != null && ranged != null;
            Check("reach setup: kobold melee warrior and ranged fighter spawned near the party", spawned, setup);
            if (!spawned) yield break;
            yield return Seconds(1f);
            setup["meleeHorizontal"] = HorizontalDistance(melee.Position, flyer.Position);
            setup["rangedHorizontal"] = HorizontalDistance(ranged.Position, flyer.Position);
            setup["rangedPrimaryIsRanged"] = ranged.Body.PrimaryHand.MaybeWeapon?.Blueprint.IsRanged;
            setup["meleePrimaryIsRanged"] = melee.Body.PrimaryHand.MaybeWeapon?.Blueprint.IsRanged;
            foreach (UnitEntityData unit in new[] { flyer, ally, melee, ranged }) RaiseHitPoints(unit);
            melee.IsBrainActive = false;
            ranged.IsBrainActive = false;
            attackLog = new AttackLog();
            EventBus.Subscribe(attackLog);

            if (!destination)
            {
                takeoff = product.TryTakeOff(flyer, ReachAltitudeIn);
                yield return Seconds(1f);
                EnableTurnBased();
            }
            setup["takeoffRefusal"] = takeoff;
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);

            setup["turnBasedCombat"] = CombatController.IsInTurnBasedCombat();
            setup["flyerAfterCombatStart"] = NativeProbe.Unit(flyer, product);
            setup["ownedAltitudeAfterCombatStart"] = product.OwnedAltitude(flyer);
            bool started = takeoff == null && TurnBasedReady() && product.OwnedAltitude(flyer) == ReachAltitudeIn;
            stages.Add(new JObject { ["label"] = "reach-setup", ["setup"] = setup });
            Check("reach setup: native turn-based combat started with the flyer still airborne at 3 m", started, setup);
            if (!started) yield break;

            // Each attacker makes its named case on its own turn, whatever the initiative order (ReachProgress); the
            // flyer climbs only on its own turn once all three low cases exist; every other turn is ended at once.
            var progress = new ReachProgress();
            var cases = new JObject();
            var attempts = new Dictionary<ReachCase, AttackAttempt>();
            JObject climb = null;
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 180f;
            bool climbFailed = false;
            while (Time.realtimeSinceStartup < deadline && !progress.Complete && !climbFailed)
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                UnitEntityData unit = turn.Unit;
                ReachRole role = unit == flyer ? ReachRole.Flyer : unit == melee ? ReachRole.Warrior : unit == ranged ? ReachRole.Ranged : ReachRole.Other;
                if (progress.ClimbDue(role))
                {
                    string refusal = null;
                    if (destination)
                    {
                        Select(flyer);
                        Focus(flyer);
                        StartDestinationInput();
                        var sample = new DestinationSample { Ui = true };
                        AimInjector.Destination = sample;
                        yield return Frames(10);
                        int orders = product.AimOrdersCommitted, moves = PadMoves.Count;
                        float balance = Balance(turn);
                        sample.Page = 1;
                        yield return Frames(4);
                        sample.Page = 1;
                        yield return Frames(6);
                        var detail = new JObject { ["height"] = product.OwnedAltitude(flyer), ["budget"] = balance,
                            ["quote"] = product.AimCostMetres, ["sequence"] = product.AimSequenceName, ["target"] = product.AimTarget };
                        bool shown = product.AimAllowed && product.AimSequenceName == "VerticalOnly" && product.AimTarget == ReachAltitudeOut
                            && product.OwnedAltitude(flyer) == ReachAltitudeIn && Math.Abs(Balance(turn) - balance) < 0.002f
                            && Math.Abs((product.AimCostMetres ?? -1f) - 2f) < 0.002f && Forecast(detail, balance, 2f, true);
                        evidence.Shot("reach-vertical");
                        sample.Enter = true;
                        yield return Frames(10);
                        detail["after"] = Balance(turn);
                        detail["end"] = product.OwnedAltitude(flyer);
                        detail["orders"] = product.AimOrdersCommitted - orders;
                        detail["moves"] = PadMoves.Count - moves;
                        Check("destination reach: one priced ascent in the same encounter", shown && ReferenceEquals(turn, CurrentTurn)
                            && Math.Abs(balance - Balance(turn) - 2f) < 0.002f && moves == PadMoves.Count
                            && orders + 1 == product.AimOrdersCommitted && product.OwnedAltitude(flyer) == ReachAltitudeOut, detail);
                    }
                    else refusal = product.TrySetAltitude(flyer, ReachAltitudeOut);
                    yield return Seconds(1f);
                    JObject measured = NativeProbe.Unit(flyer, product);
                    climb = new JObject { ["refusal"] = refusal, ["ownedAltitude"] = product.OwnedAltitude(flyer), ["flyer"] = measured };
                    bool accepted = refusal == null && product.OwnedAltitude(flyer) == ReachAltitudeOut && Near(F(measured["entityAboveSurface"]), ReachAltitudeOut, 0.05f);
                    climb["accepted"] = accepted;
                    if (accepted) progress.MarkRaised();
                    else climbFailed = true;
                }

                ReachCase? next = climbFailed ? null : progress.Next(role);
                if (next.HasValue)
                {
                    UnitEntityData attacker = role == ReachRole.Flyer ? flyer : role == ReachRole.Warrior ? melee : ranged;
                    UnitEntityData target = role == ReachRole.Flyer ? melee : flyer;
                    bool expectRanged = role == ReachRole.Ranged;
                    AttackAttempt attempt = null;
                    float intended = progress.Raised ? ReachAltitudeOut : ReachAltitudeIn;
                    yield return Attack(attacker, target, expectRanged, next.Value.ToString(), cases, a => attempt = a, flyer, intended);
                    attempts[next.Value] = attempt;
                    progress.Record(next.Value);
                }

                yield return EndTurn(turn);
            }

            stages.Add(new JObject { ["label"] = "reach-cases", ["cases"] = cases, ["climb"] = climb, ["complete"] = progress.Complete });
            evidence.WriteJson("reach-attacks.json", new JArray(attackLog.Attacks));
            Func<ReachCase, AttackAttempt> at = c => attempts.TryGetValue(c, out AttackAttempt x) ? x : null;
            Check("reach: the flyer at 3 m makes its melee attack on the grounded warrior (within vertical reach)", EncounterChecks.AttackMade(at(ReachCase.FlyerMeleeLow)), cases[nameof(ReachCase.FlyerMeleeLow)]);
            Check("reach: the grounded warrior makes its melee attack on the flyer at 3 m", EncounterChecks.AttackMade(at(ReachCase.WarriorMeleeLow)), cases[nameof(ReachCase.WarriorMeleeLow)]);
            Check("reach: the ranged fighter makes its ranged attack on the flyer at 3 m", EncounterChecks.AttackMade(at(ReachCase.RangedLow)), cases[nameof(ReachCase.RangedLow)]);
            Check("reach: the climb to 5 m on the flyer's own turn, after the three low cases, is accepted and measured", progress.Raised, climb);
            Check("reach: the flyer's melee attack from 5 m is refused before it moves, with no attack rule", EncounterChecks.MeleeRefused(at(ReachCase.FlyerMeleeHigh), RefusalMoveTolerance), cases[nameof(ReachCase.FlyerMeleeHigh)]);
            Check("reach: the grounded warrior's melee attack on the flyer at 5 m is refused before it moves, with no attack rule", EncounterChecks.MeleeRefused(at(ReachCase.WarriorMeleeHigh), RefusalMoveTolerance), cases[nameof(ReachCase.WarriorMeleeHigh)]);
            Check("reach: the ranged fighter's ranged attack on the flyer at 5 m is made (range and sight permit)", EncounterChecks.AttackMade(at(ReachCase.RangedHigh)), cases[nameof(ReachCase.RangedHigh)]);
            JToken message = cases[nameof(ReachCase.FlyerMeleeHigh)]?["playerMessage"];
            AttackAttempt flyerHigh = at(ReachCase.FlyerMeleeHigh);
            Check("reach: the player's display tells why the party flyer's melee attack stopped",
                flyerHigh != null && EncounterChecks.MatchingRefusals(flyerHigh).Any(r => r.PlayerIssued)
                && ((string)message ?? "").Contains("beyond vertical reach"), new JObject { ["message"] = message });
            AttackAttempt warriorHigh = at(ReachCase.WarriorMeleeHigh);
            Check("reach: the enemy's refused attack is not shown to the player",
                warriorHigh != null && EncounterChecks.MatchingRefusals(warriorHigh).Any() && EncounterChecks.MatchingRefusals(warriorHigh).All(r => !r.PlayerIssued), cases[nameof(ReachCase.WarriorMeleeHigh)]);
            Check("reach: the flyer stayed airborne at its altitude throughout", product.OwnedAltitude(flyer) == ReachAltitudeOut, NativeProbe.Unit(flyer, product));
        }

        // The refusal happens before any approach step: the attacker may only turn in place.
        private const float RefusalMoveTolerance = 0.1f;

        private static JObject EncounterUnit(UnitEntityData unit) => new JObject
        {
            ["name"] = unit.CharacterName,
            ["blueprint"] = unit.Blueprint.name,
            ["id"] = unit.UniqueId,
            ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z),
            ["weapon"] = unit.Body.PrimaryHand.MaybeWeapon?.Blueprint.name,
        };
    }
}
