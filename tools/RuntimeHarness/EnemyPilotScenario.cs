using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 28 (J1, harness-confined), `s28-pilot-open`. No creature is held by Flight in play (S27's census and observation), so the
    /// pilot exists only in this disposable harness: nothing in the product gives any unit an AI controller. The S27 lead, a Soul Eater on
    /// its own AI, spawned 9 m from the party (where it does not notice it), is given the Wings in the lab and lifted to 5 m by Flight
    /// before combat; the party (on the ground) then walks 4 m closer. Three of its turns are recorded: control (the pilot off: its own AI
    /// alone at 5 m); pilot (once its turn is Preparing or Acting the harness checks its eligibility, takes a fresh snapshot with its
    /// move action's travel left and standard action, replays it through the game-free AerialShadow, calls the player's descend command
    /// once through Flight's command API, as the height key does, without any key input (this build refuses it for a creature) and carries out the chosen height change as 1 m lab orders (TrySetAltitude), each charged
    /// by Flight's turn budget and landing at once; the attack, if any, is still the creature's own AI's); and Flight disabled (it lands; its
    /// own AI). The checks record what each turn did; the AI's choices are measured, not prescribed.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // 5 m (s28-10: the creature notices the party at 8.49 m and combat starts there, whatever the party walk; from 6 m the walk and the
        // 3 m whole-step descent, 9.49 m, exceed the move action's 9.144 m and the shadow ends the turn on both stacks). At 5 m the control
        // is still out of Flight's vertical reach (about 4.7 m counts 2.35 m against 2.01 m).
        private const float PilotStartAltitude = 5f;
        private const string PilotWingsBuff = "BuffWingsDraconicRed";
        private const float PilotStep1m = 1f;
        // The S27 census identity of the lead (docs/evidence/s27/CENSUS.csv): the spawn selects by name, the pilot binds to this.
        private const string PilotLeadGuid = "2fa5425c75b55b5488bfc99d81538cca";

        private IEnumerator EnemyPilot(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "the creature's own AI; in the pilot turn only, the player's descend command called once through Flight's command API, no key input (refused for a creature) and the shadow plan's height change as 1 m lab orders (TrySetAltitude, charged, immediate); the party's turns ended by the harness", ["lead"] = ObservedLead };
            stages.Add(new JObject { ["label"] = "pilot28", ["record"] = record });
            UnitEntityData creature = null;
            // The activation change is recorded (activationChange) and restored and verified at teardown; only the landing is cleaned here.
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilot28", () => { if (creature != null && product.Active && product.OwnedAltitude(creature).HasValue) product.Land(creature); LandIfHeld(a, b); }));
            EnableTurnBased();
            // Spawned 9 m away, where it does not notice the party (s28-4: spawned at 6 m it started combat before the lab takeoff, which
            // Flight then refused outside its turn); the party walks 4 m closer after the takeoff (from 9 m the walk and the descent
            // exceed one move: s28-3, now a test; after a 3 m walk, priced by the move action alone, the walk and the whole-step descent
            // were 8.92 m on CotW but 9.49 m on FA in s28-9; s28-10 showed the walk is cut where the creature notices the party, 8.49 m, so
            // the start altitude was lowered instead: see PilotStartAltitude).
            creature = SpawnEnemy(ObservedLead, GroundOf(a) - AwayFromCamera(a) * 9f);
            record["spawned"] = creature != null;
            if (creature == null) { Check("pilot setup: the lead could not be spawned", false, record); yield break; }
            record["creatureGuid"] = creature.Blueprint.AssetGuid;
            yield return Seconds(1f);
            foreach (var unit in new[] { creature, a, b }) RaiseHitPoints(unit);
            var wings = GrantWingsAbility(creature, DiagnoseWings[0][2], "pilot28");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(.5f);
            record["takeoff"] = product.TryTakeOff(creature, PilotStartAltitude);
            for (float w = 0f; w < 8f && Math.Abs((product.OwnedAltitude(creature) ?? 0f) - PilotStartAltitude) > .02f; w += .1f) yield return Seconds(.1f);
            record["creatureHeight"] = product.OwnedAltitude(creature);
            // Its flight's own source (s28-1: the party's source watch does not follow it): the granted Wings ability and the bound buff.
            var bound = product.BoundSourceBuff(creature) as Kingmaker.UnitLogic.Buffs.Buff;
            // The bound instance's identity for this process (Codex S28 R1-F8): each active turn reads it again at its start and end.
            Func<object, int?> token = o => o == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
            record["creatureSource"] = new JObject
            {
                ["boundToken"] = token(bound),
                ["grantedAbility"] = wings?.Blueprint?.AssetGuid, ["bound"] = bound?.Blueprint?.name, ["ownedByCreature"] = bound?.Owner?.Unit == creature,
                ["active"] = bound != null && product.ActiveSourceBuffs(creature).Any(x => ReferenceEquals(x, bound)),
                ["sourced"] = product.SourcedFlightOf(creature) != null, ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
            };
            if (!creature.IsInCombat)
            {
                var toward = creature.Position - a.Position;
                toward.y = 0f;
                toward = toward.normalized * 4f;
                a.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(a.Position + toward), 0.3f));
                b.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(Node(b.Position + toward), 0.3f));
                for (float w = 0f; w < 5f && !creature.IsInCombat && (a.Commands.HasUnfinished() || b.Commands.HasUnfinished()); w += .1f) yield return Seconds(.1f);
            }
            record["separationAtCombat"] = HorizontalDistance(creature.Position, a.Position);
            StartCombat(creature, a);
            var wait = new JArray();
            record["combat"] = wait;
            yield return WaitForTurnBased(45f, wait, () => pauseChange.Record(true, false));
            record["creatureId"] = creature.UniqueId;
            record["flyerId"] = a.UniqueId;
            record["allyId"] = b.UniqueId;
            record["creature"] = new JObject
            {
                ["name"] = creature.CharacterName, ["blueprint"] = creature.Blueprint.name, ["corpulence"] = creature.View?.Corpulence, ["brain"] = creature.IsBrainActive,
                ["inParty"] = Game.Instance.Player.Party.Contains(creature), ["hostile"] = Game.Instance.Player.Group.IsEnemy(creature), ["heldByFlight"] = product.OwnedAltitude(creature).HasValue,
                ["carrier"] = creature.FlyHeight, ["pilotOption"] = product.PilotEnabled,
            };
            var src = (JObject)record["creatureSource"];
            bool ready = TurnBasedReady() && creature.IsInCombat && wings != null && (string)record["creatureGuid"] == PilotLeadGuid && creature.IsBrainActive && !product.PilotEnabled && (string)record["takeoff"] == null
                && Game.Instance.Player.Group.IsEnemy(creature) && (string)src["bound"] == PilotWingsBuff && (bool?)src["ownedByCreature"] == true && (bool?)src["active"] == true
                && (bool?)src["sourced"] == true && (bool?)src["allowUnsourcedFlight"] == false
                && Math.Abs((product.OwnedAltitude(creature) ?? 0f) - PilotStartAltitude) < .05f && product.OwnedAltitude(a) == null && product.OwnedAltitude(b) == null;
            Check("pilot setup: the hostile lead fights on its own AI, held by Flight at 5 m on its own bound lab Wings (override off), the party on the ground", ready, record);
            if (!ready) yield break;
            var attacks = new AttackRollLog();
            SubscribeForScenario(attacks);
            // Every weapon attack rule with its identities, distance, reach, sight and heights (Codex S28 R1-F6), per phase.
            var rules = new AttackLog();
            Kingmaker.PubSubSystem.EventBus.Subscribe(rules);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilot28 rules", () => Kingmaker.PubSubSystem.EventBus.Unsubscribe(rules)));
            Action<UnitEntityData, JObject, string> annotate = (e, r, when) =>
            {
                if (e != creature) return;
                object now = product.BoundSourceBuff(e);
                r["boundToken" + when] = token(now);
                r["boundActive" + when] = now != null && product.ActiveSourceBuffs(e).Any(x => ReferenceEquals(x, now));
            };
            Action<JArray, int> ruled = (rows, from) =>
            {
                JObject r = PilotRow(rows, creature);
                if (r != null) r["attackRules"] = new JArray(rules.Attacks.Skip(from).Where(x => (string)x["initiatorId"] == creature.UniqueId).Cast<object>().ToArray());
            };
            TurnController turn = null;

            // 1 · Control: its own AI at 5 m, the pilot off.
            var control = new JArray();
            record["control"] = control;
            int ruleStart = rules.Attacks.Count;
            yield return EnemyRound(a, b, new[] { creature }, attacks, control, t => turn = t, null, annotate);
            ruled(control, ruleStart);
            JObject controlRow = PilotRow(control, creature);
            Check("pilot control: the lead's own turn at 5 m is recorded without any pilot step and ends by itself", controlRow != null && controlRow["pilot"] == null
                && Math.Abs(((float?)controlRow["enemyHeight"] ?? 0f) - PilotStartAltitude) < .05f && TurnEndedItself(controlRow), record);

            // 2 · The pilot: at dispatch, eligibility, a fresh snapshot and the plan's height change through the player's height key.
            var piloted = new JArray();
            record["piloted"] = piloted;
            ruleStart = rules.Attacks.Count;
            yield return EnemyRound(a, b, new[] { creature }, attacks, piloted, t => turn = t, (e, r) => PilotStep(e, r, a, b, creature), annotate);
            ruled(piloted, ruleStart);
            JObject pilotRow = PilotRow(piloted, creature);
            JObject step = pilotRow?["pilot"] as JObject;
            Check("pilot step: in its acting turn the eligible creature's plan was carried out step by step through Flight, reaching the planned altitude, and the turn ended by itself",
                step != null && (string)step["executed"] == "ordered" && step["altitudeOrdered"] != null && pilotRow["enemyHeightEnd"] != null
                && Math.Abs((float)pilotRow["enemyHeightEnd"] - (float)step["altitudeOrdered"]) < .05f && TurnEndedItself(pilotRow), record);

            // 3 · Flight disabled (a recorded harness change, restored and verified at teardown): it lands; its own AI.
            var absent = new JArray();
            record["absent"] = absent;
            activationChange.Record(product.Active, false);
            product.SetEnabled(false);
            yield return Seconds(1.5f);
            record["creatureCarrierDisabled"] = creature.FlyHeight;
            ruleStart = rules.Attacks.Count;
            yield return EnemyRound(a, b, new[] { creature }, attacks, absent, t => turn = t, null, annotate);
            ruled(absent, ruleStart);
            product.SetEnabled(activationChange.Before);
            if (product.Active == activationChange.Before) activationChange.Settled();
            record["flightRestored"] = product.Active;
            JObject absentRow = PilotRow(absent, creature);
            Check("pilot absent: the lead's own turn with Flight disabled is recorded on the ground and ends by itself; Flight is restored", absentRow != null
                && absentRow["enemyHeight"]?.Type == JTokenType.Null && Math.Abs(creature.FlyHeight) < .001f && TurnEndedItself(absentRow) && product.Active, record);
            record["creatureHeldAtEnd"] = product.OwnedAltitude(creature).HasValue;
            evidence.WriteJson("pilot28", record);
        }

        private static JObject PilotRow(JArray rows, UnitEntityData creature) =>
            rows.OfType<JObject>().FirstOrDefault(r => (string)r["snapshot"]?["enemyId"] == creature.UniqueId);

        // Codex S28 R1-F7: a turn the harness had to end (25 s) is a stall, not a completed turn.
        private static bool TurnEndedItself(JObject row) => (bool?)row["endedByItself"] == true && row["harnessEnded"] == null;

        // The lab pilot, at dispatch (Codex S28 R1-F1, R1-F2, R1-F3): eligibility now; a fresh snapshot (positions, Flight's holds, the
        // side of each unit, the move action's own travel left, the standard action); the shadow's plan in whole 1 m steps. The player's
        // own height key is tried once and recorded: this build refuses it for any unit outside the controllable party (s28-8:
        // FlightControls.NotControllable), and opening it to a creature is the product pilot left to the owner. Each step is then one lab
        // order (TrySetAltitude, charged by Flight's turn budget at the Wings' rates), waited until it settles. Any other plan, or an
        // ineligible creature, changes nothing.
        // The confined pilot's eligibility (Codex S28 R1-F1): the verified creature itself, on its own turn and AI, alive, in combat, outside
        // the party, hostile to it, held by Flight, the maneuverability pilot off, with no command already committed. Read at dispatch and
        // again before every step.
        private string PilotIneligible(UnitEntityData enemy, UnitEntityData creature, TurnController turn) =>
            enemy != creature || enemy.Blueprint.AssetGuid != PilotLeadGuid ? "not the verified creature" : CurrentTurn != turn || turn?.Unit != enemy ? "not its turn"
                : !enemy.IsBrainActive ? "its AI is off" : enemy.Descriptor.State.IsDead ? "dead" : !enemy.IsInCombat ? "not in combat"
                : Game.Instance.Player.Party.Contains(enemy) ? "a party member" : !Game.Instance.Player.Group.IsEnemy(enemy) ? "not hostile to the party"
                : !product.OwnedAltitude(enemy).HasValue ? "not held by Flight" : product.PilotEnabled ? "the maneuverability pilot is on" : null;

        // A command the creature has already committed (its own AI's) makes the decision stale (Codex S28 R1-F1): read at dispatch and before every step.
        private static string Committed(UnitEntityData enemy) => enemy.Commands.Raw.Any(c => c != null && !c.IsFinished) ? "a command is already committed" : null;

        // A target is eligible on its own relationship to the creature (Codex S28 R1-F1): alive, in combat, and an enemy of the creature's group.
        private static bool PilotTarget(UnitEntityData enemy, UnitEntityData u) => u != null && !u.Descriptor.State.IsDead && u.IsInCombat && enemy.Group.IsEnemy(u);

        private IEnumerator PilotStep(UnitEntityData enemy, JObject row, UnitEntityData a, UnitEntityData b, UnitEntityData creature)
        {
            var step = new JObject();
            row["pilot"] = step;
            TurnController turn = CurrentTurn;
            string ineligible = PilotIneligible(enemy, creature, turn) ?? Committed(enemy);
            step["eligibility"] = ineligible ?? "eligible";
            if (ineligible != null) { step["executed"] = "not eligible: " + ineligible; yield break; }
            float owned = product.OwnedAltitude(enemy).Value;
            var limb = enemy.Body.AdditionalLimbs.Select(l => l?.MaybeWeapon).FirstOrDefault(w => w != null) ?? enemy.Body.PrimaryHand?.MaybeWeapon;
            ShadowBody Body(UnitEntityData u, bool hostile) => new ShadowBody
            {
                Id = u.UniqueId, X = u.Position.x, Y = u.Position.y, Z = u.Position.z, Corpulence = u.View != null ? u.View.Corpulence : .5f,
                Hostile = hostile, Airborne = product.OwnedAltitude(u).HasValue,
            };
            var situation = new ShadowSituation
            {
                // The move action's own travel left, as the product's approach budget reads it (ReachGuard; Sprint 19): none under a move
                // restriction; the turn's remaining time also holds the standard action's movement, which an attack after the move cannot use
                // (s28-8 read 18.288 m).
                Actor = Body(enemy, false), MoveMetres = enemy.IsMoveActionRestricted() ? 0f : Math.Max(0f, 3f - enemy.CombatState.Cooldown.MoveAction) * enemy.CurrentSpeedMps, WeaponRange = limb != null ? limb.AttackRange.Meters : 0f,
                HypotheticalFlyer = true, Rates = FlightRates.Wings, ActorGroundY = enemy.Position.y - owned, StepMetres = PilotStep1m, StandardAction = enemy.HasStandardAction(),
            };
            foreach (var u in new[] { a, b }) situation.Others.Add(Body(u, PilotTarget(enemy, u)));
            step["snapshot"] = new JObject
            {
                ["status"] = turn.Status.ToString(), ["moveMetres"] = situation.MoveMetres, ["moveRestricted"] = enemy.IsMoveActionRestricted(), ["speedMps"] = enemy.CurrentSpeedMps,
                ["standardAction"] = situation.StandardAction, ["altitude"] = owned, ["ground"] = situation.ActorGroundY,
                ["feet"] = new JArray(enemy.Position.x, enemy.Position.y, enemy.Position.z), ["weaponRange"] = situation.WeaponRange,
                ["others"] = new JArray(situation.Others.Select(o => (object)new JObject { ["id"] = o.Id, ["hostile"] = o.Hostile, ["airborne"] = o.Airborne, ["feet"] = new JArray(o.X, o.Y, o.Z) }).ToArray()),
            };
            ShadowPlan plan = AerialShadow.Choose(situation);
            step["plan"] = plan.ToString();
            step["action"] = plan.Action.ToString();
            step["target"] = plan.Target;
            step["travel"] = plan.Travel;
            step["price"] = plan.PriceMetres;
            step["rejected"] = new JArray(AerialShadow.Plans(situation).Where(p => !p.Legal).Select(p => (object)p.ToString()).ToArray());
            if (plan.Action != ShadowAction.ChangeHeightAndAttack) { step["executed"] = "no height change (plan " + plan.Action + ")"; yield break; }
            step["altitudeBefore"] = owned;
            step["altitudeOrdered"] = plan.ToAltitude;
            var steps = new JArray();
            step["steps"] = steps;
            var during = new JArray();
            step["commandsDuring"] = during;
            var seen = new HashSet<int>();
            int count = (int)Math.Round(Math.Abs(plan.ToAltitude - owned) / PilotStep1m);
            string key = plan.ToAltitude < owned ? "descend" : "ascend";
            string failure = null;
            // The player's key, once: refused for a creature in this build (nothing moves, nothing is charged).
            float keyMovement = turn.GetRemainingTime();
            CommandOutcome keyOutcome = Outcome(enemy, key);
            step["playerKey"] = new JObject
            {
                ["key"] = key, ["accepted"] = keyOutcome?.Accepted, ["refusal"] = keyOutcome?.Refusal, ["altitudeAfter"] = product.OwnedAltitude(enemy),
                ["movementBefore"] = keyMovement, ["movementAfter"] = turn.GetRemainingTime(),
            };
            if (keyOutcome == null || keyOutcome.Accepted) failure = "the player's key was not refused for a creature";
            UnitEntityData chosen = new[] { a, b }.FirstOrDefault(u => u.UniqueId == plan.Target);
            for (int i = 0; i < count && failure == null; i++)
            {
                // Before every step: the creature still eligible and its target still one (control, faction, death or turn changes stop it).
                string invalid = PilotIneligible(enemy, creature, turn) ?? Committed(enemy) ?? (!PilotTarget(enemy, chosen) ? "the target is no longer eligible" : null);
                if (invalid != null) { failure = "invalidated: " + invalid; break; }
                float before = product.OwnedAltitude(enemy) ?? 0f;
                float remainingBefore = turn.GetRemainingTime();
                float expected = before + (key == "descend" ? -PilotStep1m : PilotStep1m);
                string refusal = product.TrySetAltitude(enemy, expected);
                float w = 0f;
                for (; w < 6f && refusal == null && Math.Abs((product.OwnedAltitude(enemy) ?? 0f) - expected) > .02f; w += Time.unscaledDeltaTime)
                {
                    foreach (var c in enemy.Commands.Raw.Where(c => c != null))
                        if (seen.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(c))) during.Add(c.GetType().Name + "->" + (c.TargetUnit?.CharacterName ?? "point"));
                    if (Game.Instance.IsPaused) { pauseChange.Record(true, false); Game.Instance.IsPaused = false; }
                    yield return null;
                }
                steps.Add(new JObject
                {
                    ["order"] = "TrySetAltitude", ["accepted"] = refusal == null, ["refusal"] = refusal, ["altitudeBefore"] = before,
                    ["altitudeAfter"] = product.OwnedAltitude(enemy), ["settleSeconds"] = Math.Round(w, 2), ["movementBefore"] = remainingBefore, ["movementAfter"] = turn.GetRemainingTime(),
                });
                if (refusal != null) failure = refusal;
                else if (Math.Abs((product.OwnedAltitude(enemy) ?? 0f) - expected) > .02f) failure = "the step did not settle";
            }
            step["executed"] = failure ?? "ordered";
        }
    }
}
