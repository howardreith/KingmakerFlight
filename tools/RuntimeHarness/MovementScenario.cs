using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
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
    /// <para>
    /// Movement: on the flyer's own turn the harness uses the product's controls path (the same command the keys issue):
    /// takeoff to 3 m, climb 1 m, descend 1 m. Each must spend exactly its metres of movement (seconds = metres / speed) from
    /// the turn's remaining movement. With less movement left than a step needs, a climb is refused and nothing changes.
    /// On another unit's turn a climb is refused.
    /// </para>
    /// <para>
    /// Hazard: Grease (the ground-hazard area blueprint the product names) is spawned centred between the airborne flyer
    /// and the grounded ally, which stand 1.3 m apart inside its radius. The ally is inside the area; the flyer is not
    /// (the product's exclusion is counted). After the flyer lands it is inside like the ally.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Movement(UnitEntityData flyer, UnitEntityData ally)
        {
            var setup = new JObject();
            setup["hazardGuard"] = new JObject { ["ready"] = product.GroundHazardGuardReady, ["status"] = product.GroundHazardGuardStatus };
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
            EnableTurnBased();
            StartCombat(melee, flyer);
            StartCombat(ranged, flyer);
            for (float w = 0f; w < 20f && !TurnBasedReady(); w += 0.1f)
            {
                if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                yield return new WaitForSecondsRealtime(0.1f);
            }

            bool started = TurnBasedReady() && product.OwnedCount == 0;
            Check("movement setup: native turn-based combat started with the flyer grounded", started, setup);
            if (!started) yield break;

            var steps = new JObject();
            bool flyerDone = false, outOfTurnDone = false;
            TurnController turn = null;
            float deadline = Time.realtimeSinceStartup + 120f;
            while (Time.realtimeSinceStartup < deadline && !(flyerDone && outOfTurnDone))
            {
                TurnController found = null;
                yield return NextActingTurn(turn, 20f, t => found = t);
                if (found == null) break;
                turn = found;
                if (turn.Unit == flyer && !flyerDone)
                {
                    float speed = flyer.CurrentSpeedMps;
                    steps["speedMps"] = speed;
                    yield return CostedStep(flyer, turn, "ascend", 3f, speed, "takeoff", steps);
                    yield return CostedStep(flyer, turn, "ascend", 1f, speed, "climb", steps);
                    yield return CostedStep(flyer, turn, "descend", 1f, speed, "descend", steps);
                    // Leave less movement than one step needs (a test-only adjustment of the engine's own budget field).
                    float leave = 0.5f / speed;
                    float excess = turn.GetRemainingTime() - leave;
                    if (excess > 0f) flyer.CombatState.Cooldown.MoveAction += excess;
                    float before = turn.GetRemainingTime();
                    float? altitudeBefore = product.OwnedAltitude(flyer);
                    string refusal = product.Command(flyer, "ascend");
                    steps["unaffordable"] = new JObject
                    {
                        ["remainingBefore"] = before,
                        ["result"] = refusal,
                        ["remainingAfter"] = turn.GetRemainingTime(),
                        ["altitudeBefore"] = altitudeBefore,
                        ["altitudeAfter"] = product.OwnedAltitude(flyer),
                    };
                    yield return Hazard(flyer, ally, ranged, steps);
                    flyerDone = true;
                }
                else if (turn.Unit != flyer && flyerDone && !outOfTurnDone)
                {
                    float? altitudeBefore = product.OwnedAltitude(flyer);
                    string refusal = product.Command(flyer, "ascend");
                    steps["outOfTurn"] = new JObject { ["actingUnit"] = turn.Unit.CharacterName, ["result"] = refusal, ["altitudeBefore"] = altitudeBefore, ["altitudeAfter"] = product.OwnedAltitude(flyer) };
                    outOfTurnDone = true;
                }

                yield return EndTurn(turn);
            }

            stages.Add(new JObject { ["label"] = "movement", ["steps"] = steps });
            Check("movement: takeoff to 3 m in combat spends 3 m of movement", Spent(steps["takeoff"]), steps["takeoff"]);
            Check("movement: climbing 1 m spends 1 m of movement", Spent(steps["climb"]), steps["climb"]);
            Check("movement: descending 1 m spends 1 m of movement", Spent(steps["descend"]), steps["descend"]);
            Check("movement: a climb the remaining movement does not cover is refused and changes nothing",
                steps["unaffordable"] is JObject u && ((string)u["result"] ?? "").Contains("not enough movement") && (float?)u["altitudeAfter"] == (float?)u["altitudeBefore"]
                && Math.Abs(((float?)u["remainingAfter"] ?? -1f) - ((float?)u["remainingBefore"] ?? -2f)) < 1e-3f, steps["unaffordable"]);
            Check("movement: a climb on another unit's turn is refused and changes nothing",
                steps["outOfTurn"] is JObject o && ((string)o["result"] ?? "").Contains("turn") && (float?)o["altitudeAfter"] == (float?)o["altitudeBefore"], steps["outOfTurn"]);
        }

        /// <summary>One controls command on the flyer's turn; records the movement spent against the expected metres.</summary>
        private IEnumerator CostedStep(UnitEntityData flyer, TurnController turn, string command, float metres, float speed, string label, JObject into)
        {
            float before = turn.GetRemainingTime();
            string result = product.Command(flyer, command);
            yield return Seconds(0.5f);
            float after = turn.GetRemainingTime();
            into[label] = new JObject
            {
                ["command"] = command,
                ["result"] = result,
                ["remainingBefore"] = before,
                ["remainingAfter"] = after,
                ["spentSeconds"] = before - after,
                ["expectedSeconds"] = metres / speed,
                ["altitude"] = product.OwnedAltitude(flyer),
                ["measured"] = F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]),
            };
        }

        private static bool Spent(JToken step) =>
            step is JObject s && s["result"]?.Type == JTokenType.Null
            && Math.Abs(((float?)s["spentSeconds"] ?? -1f) - ((float?)s["expectedSeconds"] ?? -2f)) < 0.02f;

        /// <summary>Grease centred between the airborne flyer and the grounded ally; membership read from the area itself.</summary>
        private IEnumerator Hazard(UnitEntityData flyer, UnitEntityData ally, UnitEntityData caster, JObject into)
        {
            var hazard = new JObject();
            into["hazard"] = hazard;
            BlueprintAbilityAreaEffect blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintAbilityAreaEffect>(product.GroundHazardGuids.FirstOrDefault() ?? "");
            hazard["blueprint"] = blueprint?.name;
            if (blueprint == null) yield break;
            Vector3 centre = (flyer.Position + ally.Position) / 2f;
            centre.y = ally.Position.y;
            int exclusionsBefore = product.GroundHazardExclusions;
            var context = new MechanicsContext(caster, null, blueprint, null, new TargetWrapper(centre));
            AreaEffectEntityData area = AreaEffectsController.Spawn(context, blueprint, new TargetWrapper(centre), TimeSpan.FromSeconds(30));
            hazardArea = area;
            yield return Seconds(1.5f);
            hazard["radiusMeters"] = blueprint.Size.Meters;
            hazard["flyerHorizontal"] = HorizontalDistance(flyer.Position, centre);
            hazard["allyHorizontal"] = HorizontalDistance(ally.Position, centre);
            hazard["flyerAltitude"] = product.OwnedAltitude(flyer);
            hazard["allyInside"] = area.UnitsInside.Contains(ally);
            hazard["flyerInside"] = area.UnitsInside.Contains(flyer);
            hazard["exclusions"] = product.GroundHazardExclusions - exclusionsBefore;
            hazard["allyBuffs"] = new JArray(ally.Buffs.Enumerable.Select(b => b.Blueprint.name));
            hazard["flyerBuffs"] = new JArray(flyer.Buffs.Enumerable.Select(b => b.Blueprint.name));
            Check("hazard: the grounded ally is inside the ground hazard and the airborne flyer is not",
                (bool)hazard["allyInside"] && !(bool)hazard["flyerInside"] && (int)hazard["exclusions"] > 0
                && (float)hazard["flyerHorizontal"] <= blueprint.Size.Meters && (float)hazard["allyHorizontal"] <= blueprint.Size.Meters, hazard);
            // Landing (an ordinary command on the flyer's own turn may be out of movement; the API's release path lands it).
            bool landed = product.Land(flyer);
            yield return Seconds(1.5f);
            hazard["flyerLanded"] = landed;
            hazard["flyerInsideAfterLanding"] = area.UnitsInside.Contains(flyer);
            Check("hazard: after landing the flyer is inside the hazard like the grounded ally", landed && (bool)hazard["flyerInsideAfterLanding"], hazard);
        }
    }
}
