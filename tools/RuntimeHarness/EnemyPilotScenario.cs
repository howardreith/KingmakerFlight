using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 28 (J1, harness-confined), `s28-pilot-open`. No creature is held by Flight in play (S27's census and observation), so the
    /// pilot exists only in this disposable harness: nothing in the product gives any unit an AI controller. The S27 lead, a Soul Eater on
    /// its own AI, is given the Wings in the lab and lifted to 6 m by Flight before combat; both party members stay on the ground, beyond
    /// its reach by Flight's rule (6 m counts 3 m against a 2.01 m approach). Three of its turns are recorded:
    /// control (the pilot off: its own AI alone at 6 m); pilot (at its turn's start the harness replays the live snapshot through the
    /// game-free AerialShadow and carries out the chosen height change through Flight's own TrySetAltitude, charged to its turn; the
    /// attack, if any, is still the creature's own AI); and Flight disabled (it lands; its own AI). The checks record what each turn did;
    /// the pilot's plan, its execution and the outcome are measured, not prescribed.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float PilotStartAltitude = 6f;

        private IEnumerator EnemyPilot(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the creature's own AI; in the pilot turn only, one height change from the shadow plan through Flight; the party's turns ended by the harness", ["lead"] = ObservedLead };
            stages.Add(new JObject { ["label"] = "pilot28", ["record"] = record });
            UnitEntityData creature = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilot28", () => { product.SetEnabled(true); if (creature != null && product.OwnedAltitude(creature).HasValue) product.Land(creature); LandIfHeld(a, b); }));
            EnableTurnBased();
            // Spawned 9 m away, where it does not notice the party (s28-4: spawned at 6 m it started combat before the lab takeoff, which
            // Flight then refused outside its turn); the party walks 3 m closer after the takeoff (from 9 m the walk and the descent
            // exceed one move: s28-3, now a test).
            creature = SpawnEnemy(ObservedLead, GroundOf(a) - AwayFromCamera(a) * 9f);
            record["spawned"] = creature != null;
            if (creature == null) { Check("pilot setup: the lead could not be spawned", false, record); yield break; }
            yield return Seconds(1f);
            foreach (var unit in new[] { creature, a, b }) RaiseHitPoints(unit);
            var wings = GrantWingsAbility(creature, DiagnoseWings[0][2], "pilot28");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(.5f);
            record["takeoff"] = product.TryTakeOff(creature, PilotStartAltitude);
            for (float w = 0f; w < 8f && Math.Abs((product.OwnedAltitude(creature) ?? 0f) - PilotStartAltitude) > .02f; w += .1f) yield return Seconds(.1f);
            record["creatureHeight"] = product.OwnedAltitude(creature);
            if (!creature.IsInCombat)
            {
                var toward = creature.Position - a.Position;
                toward.y = 0f;
                toward = toward.normalized * 3f;
                a.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(a.Position + toward), 0.3f));
                b.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(b.Position + toward), 0.3f));
                for (float w = 0f; w < 5f && !creature.IsInCombat && (a.Commands.HasUnfinished() || b.Commands.HasUnfinished()); w += .1f) yield return Seconds(.1f);
            }
            record["separationAtCombat"] = HorizontalDistance(creature.Position, a.Position);
            // Its flight's own source (s28-1: the party's source watch does not follow it): the bound Wings buff, active, owned by it.
            var bound = product.BoundSourceBuff(creature) as Kingmaker.UnitLogic.Buffs.Buff;
            record["creatureSource"] = new JObject
            {
                ["bound"] = bound?.Blueprint?.name, ["ownedByCreature"] = bound?.Owner?.Unit == creature, ["active"] = bound != null && product.ActiveSourceBuffs(creature).Any(x => ReferenceEquals(x, bound)),
                ["sourced"] = product.SourcedFlightOf(creature) != null, ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
            };
            StartCombat(creature, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait);
            record["creatureId"] = creature.UniqueId;
            record["flyerId"] = a.UniqueId;
            record["allyId"] = b.UniqueId;
            record["creature"] = new JObject
            {
                ["name"] = creature.CharacterName, ["blueprint"] = creature.Blueprint.name, ["corpulence"] = creature.View?.Corpulence, ["brain"] = creature.IsBrainActive,
                ["inParty"] = Kingmaker.Game.Instance.Player.Party.Contains(creature), ["heldByFlight"] = product.OwnedAltitude(creature).HasValue,
                ["carrier"] = creature.FlyHeight, ["pilotOption"] = product.PilotEnabled,
            };
            var src = (JObject)record["creatureSource"];
            bool ready = TurnBasedReady() && creature.IsInCombat && wings != null && creature.IsBrainActive && !product.PilotEnabled && (string)record["takeoff"] == null
                && (string)src["bound"] != null && (bool?)src["ownedByCreature"] == true && (bool?)src["active"] == true && (bool?)src["sourced"] == true && (bool?)src["allowUnsourcedFlight"] == false
                && Math.Abs((product.OwnedAltitude(creature) ?? 0f) - PilotStartAltitude) < .05f && product.OwnedAltitude(a) == null && product.OwnedAltitude(b) == null;
            Check("pilot setup: the lead fights on its own AI, held by Flight at 6 m on its own bound lab Wings (override off), the party on the ground", ready, record);
            if (!ready) yield break;
            var attacks = new AttackRollLog();
            SubscribeForScenario(attacks);
            TurnController turn = null;

            // 1 · Control: its own AI at 6 m, the pilot off.
            var control = new JArray();
            record["control"] = control;
            yield return EnemyRound(a, b, new[] { creature }, attacks, control, t => turn = t);
            JObject controlRow = PilotRow(control, creature);
            Check("pilot control: the lead's own turn at 6 m is recorded without any pilot step", controlRow != null && controlRow["pilot"] == null
                && Math.Abs(((float?)controlRow["enemyHeight"] ?? 0f) - PilotStartAltitude) < .05f, record);

            // 2 · The pilot: one height change from the shadow plan at its turn's start, through Flight.
            var piloted = new JArray();
            record["piloted"] = piloted;
            yield return EnemyRound(a, b, new[] { creature }, attacks, piloted, t => turn = t, PilotStep);
            JObject pilotRow = PilotRow(piloted, creature);
            JObject step = pilotRow?["pilot"] as JObject;
            Check("pilot step: the shadow's plan at the turn's start is recorded with its execution through Flight", step != null && step["plan"] != null
                && step["executed"] != null && pilotRow["enemyHeightEnd"] != null, record);

            // 3 · Flight disabled: it lands; its own AI.
            var absent = new JArray();
            record["absent"] = absent;
            product.SetEnabled(false);
            yield return Seconds(1.5f);
            record["creatureCarrierDisabled"] = creature.FlyHeight;
            yield return EnemyRound(a, b, new[] { creature }, attacks, absent, t => turn = t);
            product.SetEnabled(true);
            JObject absentRow = PilotRow(absent, creature);
            Check("pilot absent: the lead's own turn with Flight disabled is recorded on the ground", absentRow != null && absentRow["enemyHeight"]?.Type == JTokenType.Null
                && Math.Abs(creature.FlyHeight) < .001f, record);
            record["creatureHeldAtEnd"] = product.OwnedAltitude(creature).HasValue;
            evidence.WriteJson("pilot28", record);
        }

        private static JObject PilotRow(JArray rows, UnitEntityData creature) =>
            rows.OfType<JObject>().FirstOrDefault(r => (string)r["snapshot"]?["enemyId"] == creature.UniqueId);

        // The lab pilot: the live snapshot replayed through AerialShadow (a hypothetical Wings flyer already airborne, the pilot off), and
        // a ChangeHeightAndAttack plan carried out as one Flight height order; any other plan changes nothing.
        private JObject PilotStep(UnitEntityData enemy, JObject row)
        {
            var snap = (JObject)row["snapshot"];
            ShadowBody Body(string id, JToken feet, JToken corpulence, bool airborne) => new ShadowBody
            {
                Id = id, X = (float)feet[0], Y = (float)feet[1], Z = (float)feet[2], Corpulence = (float?)corpulence ?? .5f, Hostile = true, Airborne = airborne,
            };
            var actor = Body(enemy.UniqueId, snap["enemyFeet"], snap["enemyCorpulence"], true);
            actor.Hostile = false;
            var situation = new ShadowSituation
            {
                Actor = actor, MoveMetres = ((float?)snap["speedMps"] ?? 0f) * 3f, WeaponRange = (float?)snap["weaponRange"] ?? 0f, HypotheticalFlyer = true, Rates = FlightRates.Wings,
                ActorGroundY = enemy.Position.y - (product.OwnedAltitude(enemy) ?? 0f),
            };
            situation.Others.Add(Body((string)snap["aId"], snap["aFeet"], snap["aCorpulence"], (bool?)snap["aAirborne"] == true));
            situation.Others.Add(Body((string)snap["bId"], snap["bFeet"], snap["bCorpulence"], (bool?)snap["bAirborne"] == true));
            ShadowPlan plan = AerialShadow.Choose(situation);
            var step = new JObject
            {
                ["plan"] = plan.ToString(), ["action"] = plan.Action.ToString(), ["target"] = plan.Target, ["travel"] = plan.Travel, ["price"] = plan.PriceMetres,
                ["toFeet"] = plan.ToHeight, ["moveMetres"] = situation.MoveMetres,
                ["rejected"] = new JArray(AerialShadow.Plans(situation).Where(p => !p.Legal).Select(p => (object)p.ToString()).ToArray()),
            };
            if (plan.Action != ShadowAction.ChangeHeightAndAttack) { step["executed"] = "no height change (plan " + plan.Action + ")"; return step; }
            float owned = product.OwnedAltitude(enemy) ?? 0f;
            // The altitude over the ground at the approach (s28-3: ordering by the spawn ground arrived too high).
            float altitude = plan.ToAltitude;
            step["altitudeBefore"] = owned;
            step["groundUnderActor"] = enemy.Position.y - owned;
            step["altitudeOrdered"] = altitude;
            string refusal = product.TrySetAltitude(enemy, altitude);
            step["executed"] = refusal ?? "ordered";
            return step;
        }
    }
}
