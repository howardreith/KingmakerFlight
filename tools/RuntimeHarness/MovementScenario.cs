using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02-2 native scenario ("s02-movement"): vertical movement cost and a floor hazard in native turn-based combat.
    /// Every altitude command goes through the product's controls path, the same command the keys issue, and is judged
    /// by its structured outcome together with the engine's own movement budget.
    /// <list type="number">
    /// <item>On the flyer's first turn: take off (0 to 3 m), climb (3 to 4 m) and descend (4 to 3 m). Each must be
    /// accepted, measured at its height, and charged exactly its metres of movement, both by the product's report and by
    /// the engine's debit of the turn's remaining movement. Then, with less movement left than one step needs, a climb
    /// while airborne at 3 m is refused, with nothing charged and nothing changed.</item>
    /// <item>On another unit's turn, with the flyer still airborne at 3 m: a climb is refused, with the flyer's altitude and
    /// movement budget unchanged. Grease (the installed area blueprint the product names) is spawned centred between
    /// the airborne flyer and the grounded ally, both within its radius. The ally must be inside and the flyer excluded.
    /// Saving throws caused by the hazard are recorded for both.</item>
    /// <item>On the flyer's next turn (a fresh budget): an ordinary landing by command, charged 3 m of movement and
    /// grounded and released. After it the flyer is inside the hazard like the ally.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private SaveLog saveLog;

        /// <summary>Every saving throw (any unit), with the blueprint whose effect caused it.</summary>
        private sealed class SaveLog : IGlobalRulebookHandler<RuleSavingThrow>
        {
            public readonly List<JObject> Saves = new List<JObject>();

            public void OnEventAboutToTrigger(RuleSavingThrow evt)
            {
            }

            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                try
                {
                    MechanicsContext context = evt.Reason?.Context;
                    Saves.Add(new JObject
                    {
                        ["unitId"] = evt.Initiator?.UniqueId,
                        ["unit"] = evt.Initiator?.CharacterName,
                        ["type"] = evt.Type.ToString(),
                        ["dc"] = evt.DifficultyClass,
                        ["passed"] = evt.IsPassed,
                        ["contextBlueprint"] = context?.AssociatedBlueprint?.name,
                        ["contextBlueprintGuid"] = context?.AssociatedBlueprint?.AssetGuid,
                        ["sourceAbility"] = context?.SourceAbility?.name,
                        ["unitFlyHeight"] = evt.Initiator?.FlyHeight,
                        ["frame"] = Time.frameCount,
                    });
                }
                catch (Exception)
                {
                }
            }
        }

        /// <summary>The product's structured outcome of one control command (the keys' path).</summary>
        private CommandOutcome Outcome(UnitEntityData unit, string command, JObject into = null, string label = null)
        {
            object result = product.CommandOutcome(unit, command);
            CommandOutcome outcome = null;
            if (result != null)
            {
                Type type = result.GetType();
                object P(string name) => type.GetProperty(name)?.GetValue(result, null);
                outcome = new CommandOutcome
                {
                    Action = (string)P("Action"),
                    Accepted = (bool)P("Accepted"),
                    Refusal = (string)P("Refusal"),
                    AltitudeBefore = (float?)P("AltitudeBefore"),
                    AltitudeAfter = (float?)P("Altitude"),
                    SpentSeconds = (float)P("SpentSeconds"),
                    Mode = P("Mode")?.ToString(),
                    Text = result.ToString(),
                };
            }

            if (into != null && label != null) into[label] = OutcomeJson(outcome);
            return outcome;
        }

        private static JObject OutcomeJson(CommandOutcome o) => o == null ? null : new JObject
        {
            ["action"] = o.Action,
            ["accepted"] = o.Accepted,
            ["refusal"] = o.Refusal,
            ["altitudeBefore"] = o.AltitudeBefore,
            ["altitudeAfter"] = o.AltitudeAfter,
            ["spentSeconds"] = o.SpentSeconds,
            ["mode"] = o.Mode,
            ["text"] = o.Text,
        };

        private IEnumerator Movement(UnitEntityData flyer, UnitEntityData ally)
        {
            var setup = new JObject();
            setup["hazardGuard"] = new JObject { ["ready"] = product.GroundHazardGuardReady, ["status"] = product.GroundHazardGuardStatus, ["guids"] = new JArray(product.GroundHazardGuids) };
            Check("product ground-hazard guard ready", product.GroundHazardGuardReady, setup["hazardGuard"]);
            UnitEntityData melee = SpawnEnemy(MeleeEnemyName, flyer.Position + flyer.View.transform.forward * 8f);
            UnitEntityData ranged = SpawnEnemy(RangedEnemyName, flyer.Position + flyer.View.transform.forward * 12f);
            bool spawned = melee != null && ranged != null;
            Check("movement setup: kobold enemies spawned away from the party", spawned, setup);
            if (!spawned) yield break;
            yield return Seconds(1f);
            foreach (UnitEntityData unit in new[] { flyer, ally, melee, ranged }) RaiseHitPoints(unit);
            melee.IsBrainActive = false;
            ranged.IsBrainActive = false;
            saveLog = new SaveLog();
            EventBus.Subscribe(saveLog);
            EnableTurnBased();
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);

            bool started = TurnBasedReady() && product.OwnedCount == 0;
            Check("movement setup: native turn-based combat started with the flyer grounded", started, setup);
            if (!started) yield break;

            var steps = new JObject();
            var hazard = new JObject();
            int flyerTurns = 0;
            bool outOfTurnDone = false, landed = false;
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 180f;
            while (Time.realtimeSinceStartup < deadline && !landed)
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                if (turn.Unit == flyer)
                {
                    flyerTurns++;
                    if (flyerTurns == 1)
                    {
                        float speed = flyer.CurrentSpeedMps;
                        steps["speedMps"] = speed;
                        yield return PaidStep(flyer, turn, "ascend", null, 3f, speed, "takeoff", steps);
                        yield return PaidStep(flyer, turn, "ascend", 3f, 4f, speed, "climb", steps);
                        yield return PaidStep(flyer, turn, "descend", 4f, 3f, speed, "descend", steps);
                        // Leave less movement than one step needs (a test-only adjustment of the engine's own budget field).
                        float excess = turn.GetRemainingTime() - 0.5f / speed;
                        if (excess > 0f) flyer.CombatState.Cooldown.MoveAction += excess;
                        float before = turn.GetRemainingTime();
                        CommandOutcome refused = Outcome(flyer, "ascend", steps, "unaffordable");
                        steps["unaffordableBudget"] = new JObject { ["before"] = before, ["after"] = turn.GetRemainingTime() };
                        steps["unaffordableVerdict"] = MovementChecks.RefusedWhileAirborne(refused, "not enough movement", before, turn.GetRemainingTime());
                    }
                    else if (outOfTurnDone)
                    {
                        // A fresh own turn: an ordinary landing paid from movement, then the hazard after landing.
                        // The engine debit is read in the same frame as the command (the charge is synchronous): the
                        // flyer lands into Grease, whose own effect (a fall and getting up) may spend movement afterwards,
                        // which is recorded separately (run 20261205T212937Z).
                        float before = turn.GetRemainingTime();
                        CommandOutcome land = Outcome(flyer, "land", steps, "landing");
                        float debit = before - turn.GetRemainingTime();
                        yield return Seconds(1f);
                        JObject after = NativeProbe.Unit(flyer, product);
                        steps["landingAfter"] = after;
                        steps["landingEngineDebit"] = debit;
                        steps["debitWithinOneSecondAfterLanding"] = before - turn.GetRemainingTime();
                        steps["flyerProneAfterLanding"] = flyer.Descriptor.State.Prone.Active;
                        steps["landingVerdict"] = MovementChecks.PaidStep(land, 3f, null, F(after["entityAboveSurface"]), debit, 3f / flyer.CurrentSpeedMps)
                            && ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])) && product.OwnedCount == 0;
                        yield return Seconds(1.5f);
                        hazard["flyerInsideAfterLanding"] = hazardArea != null && hazardArea.UnitsInside.Contains(flyer);
                        hazard["flyerHazardSavesAfterLanding"] = HazardSaves(flyer.UniqueId, hazard["blueprintGuid"]);
                        landed = true;
                    }
                }
                else if (flyerTurns >= 1 && !outOfTurnDone && product.OwnedAltitude(flyer).HasValue)
                {
                    // Another unit's turn with the flyer airborne: an out-of-turn climb, then the hazard.
                    float budgetBefore = flyer.CombatState.Cooldown.MoveAction;
                    CommandOutcome refused = Outcome(flyer, "ascend", steps, "outOfTurn");
                    steps["outOfTurnActingUnit"] = turn.Unit.CharacterName;
                    steps["outOfTurnVerdict"] = MovementChecks.RefusedWhileAirborne(refused, "own turn", budgetBefore, flyer.CombatState.Cooldown.MoveAction);
                    outOfTurnDone = true;
                    yield return Hazard(flyer, ally, ranged, hazard);
                }

                if (!landed) yield return EndTurn(turn);
            }

            stages.Add(new JObject { ["label"] = "movement", ["steps"] = steps, ["hazard"] = hazard });
            Check("movement: takeoff to 3 m in combat spends 3 m of movement (product report and engine debit)", (bool?)steps["takeoff"]?["verdict"] == true, steps["takeoff"]);
            Check("movement: climbing 1 m spends 1 m of movement", (bool?)steps["climb"]?["verdict"] == true, steps["climb"]);
            Check("movement: descending 1 m spends 1 m of movement", (bool?)steps["descend"]?["verdict"] == true, steps["descend"]);
            Check("movement: a climb the remaining movement does not cover is refused while airborne, nothing charged or changed", (bool?)steps["unaffordableVerdict"] == true, steps["unaffordable"]);
            Check("movement: a climb on another unit's turn is refused while airborne, altitude and budget unchanged", (bool?)steps["outOfTurnVerdict"] == true, steps["outOfTurn"]);
            Check("movement: an ordinary landing on a fresh own turn spends 3 m of movement and leaves the flyer grounded and released", (bool?)steps["landingVerdict"] == true, steps["landing"]);
            Check("hazard: the pinned Grease area holds the grounded ally and excludes the airborne flyer at the same footprint", (bool?)hazard["membershipVerdict"] == true, hazard);
            Check("hazard: after the ordinary landing the flyer is inside the hazard like the ally", (bool?)hazard["flyerInsideAfterLanding"] == true, hazard);
            // The gameplay effect is reported, not required: a save is evidence only when one was observed.
            hazard["effectVerdict"] = MovementChecks.EffectExcluded((int?)hazard["allyHazardSaves"] ?? 0, (int?)hazard["flyerHazardSavesWhileAirborne"] ?? 0);
        }

        /// <summary>One paid command on the flyer's own turn, judged against the expected altitudes and charge.</summary>
        private IEnumerator PaidStep(UnitEntityData flyer, TurnController turn, string command, float? before, float after, float speed, string label, JObject into)
        {
            float remainingBefore = turn.GetRemainingTime();
            CommandOutcome outcome = Outcome(flyer, command);
            float debit = remainingBefore - turn.GetRemainingTime(); // same frame: the charge is synchronous
            yield return Seconds(0.5f);
            float? measured = F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]);
            float expected = Math.Abs(after - (before ?? 0f)) / speed;
            JObject record = OutcomeJson(outcome) ?? new JObject();
            record["remainingBefore"] = remainingBefore;
            record["engineDebit"] = debit;
            record["expectedSeconds"] = expected;
            record["measuredAfter"] = measured;
            record["verdict"] = MovementChecks.PaidStep(outcome, before, after, measured, debit, expected);
            into[label] = record;
        }

        /// <summary>Saves caused by the hazard (its area blueprint, or a context naming Grease) for one unit.</summary>
        private int HazardSaves(string unitId, JToken areaGuid)
        {
            string guid = (string)areaGuid;
            return saveLog?.Saves.Count(s => (string)s["unitId"] == unitId
                && (((string)s["contextBlueprintGuid"]) == guid || (((string)s["contextBlueprint"]) ?? "").IndexOf("Grease", StringComparison.OrdinalIgnoreCase) >= 0
                    || (((string)s["sourceAbility"]) ?? "").IndexOf("Grease", StringComparison.OrdinalIgnoreCase) >= 0)) ?? 0;
        }

        /// <summary>Grease centred between the airborne flyer and the grounded ally; membership read from the area itself.</summary>
        private IEnumerator Hazard(UnitEntityData flyer, UnitEntityData ally, UnitEntityData caster, JObject hazard)
        {
            string pinned = product.GroundHazardGuids.FirstOrDefault();
            BlueprintAbilityAreaEffect blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityAreaEffect>(pinned ?? "");
            hazard["pinnedGuid"] = pinned;
            hazard["blueprint"] = blueprint?.name;
            if (blueprint == null) yield break;
            Vector3 centre = (flyer.Position + ally.Position) / 2f;
            centre.y = ally.Position.y;
            int exclusionsBefore = product.GroundHazardExclusions;
            int savesBefore = saveLog.Saves.Count;
            var context = new MechanicsContext(caster, null, blueprint, null, new TargetWrapper(centre));
            AreaEffectEntityData area = AreaEffectsController.Spawn(context, blueprint, new TargetWrapper(centre), TimeSpan.FromSeconds(60));
            hazardArea = area;
            yield return Seconds(2f);
            hazard["blueprintGuid"] = area?.Blueprint?.AssetGuid;
            hazard["radiusMeters"] = blueprint.Size.Meters;
            hazard["flyerHorizontal"] = HorizontalDistance(flyer.Position, centre);
            hazard["allyHorizontal"] = HorizontalDistance(ally.Position, centre);
            hazard["flyerAltitude"] = product.OwnedAltitude(flyer);
            hazard["allyInside"] = area != null && area.UnitsInside.Contains(ally);
            hazard["flyerInside"] = area != null && area.UnitsInside.Contains(flyer);
            hazard["exclusions"] = product.GroundHazardExclusions - exclusionsBefore;
            hazard["saves"] = new JArray(saveLog.Saves.Skip(savesBefore));
            hazard["allyHazardSaves"] = HazardSaves(ally.UniqueId, hazard["blueprintGuid"]);
            hazard["flyerHazardSavesWhileAirborne"] = HazardSaves(flyer.UniqueId, hazard["blueprintGuid"]);
            hazard["allyBuffs"] = new JArray(ally.Buffs.Enumerable.Select(b => b.Blueprint.name));
            hazard["flyerBuffs"] = new JArray(flyer.Buffs.Enumerable.Select(b => b.Blueprint.name));
            hazard["membershipVerdict"] = MovementChecks.AirborneExcluded(area != null && area.Blueprint.AssetGuid == pinned, (bool)hazard["allyInside"], (bool)hazard["flyerInside"],
                product.OwnedAltitude(flyer).HasValue, (int)hazard["exclusions"], (float)hazard["flyerHorizontal"], (float)hazard["allyHorizontal"], blueprint.Size.Meters);
        }
    }
}
