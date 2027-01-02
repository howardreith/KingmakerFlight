using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 19 A3 (`s19-next-open`) and A4 (`s19-height-open`), on the fight of `s19-combat-open` (the same site clear of
    /// script zones, default controls, Acid Splash as the auto-use ability, players' clicks through the game's pointer).
    /// <para>
    /// A3, the next order: the walker with Flight disabled and then the flyer at 0.5 m each play, one turn per cell: two
    /// affordable ground orders (the second a right-angle turn) and then a click on an enemy in range; a Stop during an
    /// approach and then the same click again; the target killed during an approach and then a click on another enemy in
    /// range; an approach that fails on a retreating enemy and then a sharp turn (a ground order back the way it came) and a
    /// straight continuation; the game's five-foot step and then a click on an enemy in range.
    /// </para>
    /// <para>
    /// A4, height: the flyer's own weapon (no auto-use ability) on a melee enemy beside it at 0.5 m, then at 5 m; the
    /// enemies' own AI (a melee and a ranged kobold) on their turns with the flyer at 5 m, then with the grounded ally
    /// airborne too; the flyer's landing on its own turn and its weapon on the next.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator CombatNextOrders(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "players' clicks through the game's pointer (ground and units)", ["controls"] = "pilot off, destination controls off (the defaults)" };
            stages.Add(new JObject { ["label"] = "next19", ["record"] = record });
            combatBearings.Clear();
            combatHome = null;
            CombatFight fight = null;
            yield return CombatOpening(a, b, record, "next", true, f => fight = f);
            if (fight == null) yield break;
            TurnController turn = fight.Turn;
            var rows = new JObject();
            record["actors"] = rows;
            foreach (string actor in new[] { "walker off", "flyer" })
            {
                var cells = new JObject();
                rows[actor] = cells;
                if (actor == "walker off")
                {
                    activationChange.Record(product.Active, false);
                    product.SetEnabled(false);
                    yield return Seconds(1f);
                }
                else
                {
                    yield return CellsNextTurn(a, turn, t => turn = t);
                    product.SetEnabled(activationChange.Before);
                    if (product.Active == activationChange.Before) activationChange.Settled();
                    yield return Seconds(1f);
                    cells["takeoff"] = Outcome(a, "ascend")?.Text;
                    yield return Seconds(2f);
                    cells["height"] = product.OwnedAltitude(a);
                    if (!product.OwnedAltitude(a).HasValue) { Check("next flyer setup: airborne at 0.5 m", false, cells); break; }
                    // The takeoff spent movement: the cells start on the next turn.
                    yield return CellsNextTurn(a, turn, t => turn = t);
                }
                cells["flightActive"] = product.Active;
                // The target of the death cell: the walker kills the third opponent, the flyer the first (the second stays the
                // in-range target throughout, so the fight goes on).
                UnitEntityData doomed = actor == "walker off" ? fight.Third : fight.Enemy;
                yield return NextActorCells(a, fight, doomed, cells, t => turn = t, turn);
                turn = CurrentTurn?.Unit == a ? CurrentTurn : turn;
            }
            NextVerdicts(rows);
            var interruptions = new JObject
            {
                ["cutsceneLocks"] = new JArray(rows.Descendants().OfType<JProperty>().Where(p => p.Name == "cutsceneLocks").SelectMany(p => p.Value.Values<string>()).Cast<object>().ToArray()),
                ["zoneEntries"] = new JArray(zoneWatch.Rows.Cast<object>().ToArray()),
            };
            record["interruptions"] = interruptions;
            Check("next no interruption: no cutscene lock and no script zone entered during any cell",
                CombatRules.Uninterrupted(((JArray)interruptions["cutsceneLocks"]).Count, zoneWatch.Rows.Count), interruptions);
            evidence.WriteJson("next19", record);
        }

        private IEnumerator NextActorCells(UnitEntityData a, CombatFight fight, UnitEntityData doomed, JObject cells, Action<TurnController> turnFound, TurnController turn)
        {
            float range = fight.Range;
            Vector3 right = fight.Right, forward = fight.Forward;

            // 1 · Two affordable ground orders (2 m, then 2 m at a right angle), then a click on an enemy in range.
            var twoMoves = new JObject();
            cells["two moves"] = twoMoves;
            yield return CombatGroundOrder(a, -right, 2f, twoMoves, "first");
            yield return CombatGroundOrder(a, forward, 2f, twoMoves, "second");
            yield return CombatPlace(a, fight.Second, Math.Max(1.5f, range - 1.5f), right, twoMoves);
            yield return CombatCell(a, fight.Second, fight.Counter, fight.Swings, twoMoves);

            // 2 · Stop during an approach (0.3 m in), then the same click again.
            yield return CellsNextTurn(a, turn, t => { turn = t; turnFound(t); });
            var stop = new JObject();
            cells["stop"] = stop;
            yield return CombatPlace(a, fight.Enemy, range + 3f, right, stop);
            yield return CombatCell(a, fight.Enemy, fight.Counter, fight.Swings, stop, () => Game.Instance.UI.SelectionManager.Stop());
            var again = new JObject();
            stop["again"] = again;
            yield return CombatCell(a, fight.Enemy, fight.Counter, fight.Swings, again);

            // 3 · An approach that fails on a retreating enemy, then a sharp turn (back the way it came) and a straight continuation.
            yield return CellsNextTurn(a, turn, t => { turn = t; turnFound(t); });
            var turnAfter = new JObject();
            cells["turn after failure"] = turnAfter;
            yield return CombatPlace(a, fight.Enemy, range + 3f, right, turnAfter);
            Vector3 towards = fight.Enemy.Position - a.Position;
            towards.y = 0f;
            towards.Normalize();
            yield return CombatCell(a, fight.Enemy, fight.Counter, fight.Swings, turnAfter, () => MoveAway(a, fight.Enemy));
            yield return CombatGroundOrder(a, -towards, 1.5f, turnAfter, "sharp");
            yield return CombatGroundOrder(a, -towards, 1.5f, turnAfter, "straight");

            // 4 · The target killed during an approach, then a click on another enemy in range.
            yield return CellsNextTurn(a, turn, t => { turn = t; turnFound(t); });
            var death = new JObject();
            cells["death"] = death;
            yield return CombatPlace(a, doomed, range + 3f, right, death);
            yield return CombatCell(a, doomed, fight.Counter, fight.Swings, death, () => doomed.Descriptor.Damage = doomed.Descriptor.Stats.HitPoints.ModifiedValue + 100);
            death["targetDead"] = doomed.Descriptor.State.IsDead;
            var next = new JObject();
            death["next"] = next;
            yield return CombatPlace(a, fight.Second, Math.Max(1.5f, range - 1.5f), -right, next);
            yield return CombatCell(a, fight.Second, fight.Counter, fight.Swings, next);

            // 5 · The game's five-foot step, then a click on an enemy in range.
            yield return CellsNextTurn(a, turn, t => { turn = t; turnFound(t); });
            var step = new JObject();
            cells["five-foot step"] = step;
            if (CurrentTurn?.Unit == a) yield return FiveFootStepThenAttack(a, fight.Second, CurrentTurn, fight.Counter, fight.Swings, step, right, range);

            // 6 · Codex R1-F11: after the five-foot step, a direct order (Page Up through the game window's key messages, the
            // default controls' height key): the game allows no other movement after the step, so a climb must either be charged
            // as movement or refused with the reason, never silently dropped. The flyer only (the walker has no height order).
            if (product.Active && product.OwnedAltitude(a).HasValue && CurrentTurn?.Unit == a)
            {
                var direct = new JObject();
                step["directAfterStep"] = direct;
                direct["heightBefore"] = product.OwnedAltitude(a);
                direct["moveActionLeftBefore"] = MoveActionLeft(a);
                direct["standardBefore"] = a.HasStandardAction();
                direct["stepModeBefore"] = CurrentTurn.EnabledFiveFootStep;
                string before = product.PlayerMessage;
                float h0 = product.OwnedAltitude(a) ?? 0f;
                var keyStep = new KeyStepResult();
                yield return KeyStep(NativeKeyboard.PageUp, "PageUp", KeyWait, () => Math.Abs((product.OwnedAltitude(a) ?? h0) - h0) > .05f, direct, keyStep);
                yield return Seconds(1f);
                direct["delivered"] = keyStep.EventsPosted > 0;
                direct["handled"] = keyStep.Handled;
                direct["heightAfter"] = product.OwnedAltitude(a);
                direct["moveActionLeftAfter"] = MoveActionLeft(a);
                direct["standardAfter"] = a.HasStandardAction();
                direct["message"] = product.PlayerMessage;
                direct["messageNew"] = !string.IsNullOrEmpty(product.PlayerMessage) && product.PlayerMessage != before;
            }
        }

        // A player's ground order through the game's pointer `metres` along `dir` (test setup: the point, not the click),
        // watched until the unit stops; the asked and travelled distances are recorded under `key`.
        private IEnumerator CombatGroundOrder(UnitEntityData a, Vector3 dir, float metres, JObject row, string key)
        {
            var order = new JObject { ["asked"] = metres };
            row[key] = order;
            Vector3 to = GroundOf(a) + dir.normalized * metres;
            if (Physics.Raycast(to + Vector3.up * 5f, Vector3.down, out RaycastHit floor, 12f, NativeProbe.GroundMask)) to = floor.point;
            to = ObstacleAnalyzer.GetNearestNode(to).clampedPosition;
            order["zoneFree"] = !InsideActiveZone(to, CombatRules.LineBuffer);
            Vector3 from = a.Position;
            float moveBefore = MoveActionLeft(a);
            Kingmaker.TurnBasedMode.PathVisualizer.Instance?.ClearPath();
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately((a.Position + to) * .5f);
            yield return Seconds(.4f);
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(to);
            bool onScreen = screen.z > 0f && Game.GetCamera().pixelRect.Contains(screen);
            string sees = onScreen ? (string)PointerSees(screen)["handler"] : null;
            order["pointerSees"] = sees ?? "off screen";
            if (onScreen && sees == "ClickGroundHandler" && (bool)order["zoneFree"]) yield return PlayerClickAt(screen, .4f, order);
            yield return Seconds(.5f);
            for (float w = 0f; w < 12f && (a.View?.AgentASP?.IsReallyMoving == true || product.AimLegCount > 0); w += .1f) yield return Seconds(.1f);
            yield return Seconds(.4f);
            order["travelled"] = (a.Position - from).To2D().magnitude;
            order["moveActionSpent"] = moveBefore - MoveActionLeft(a);
            order["height"] = product.OwnedAltitude(a);
            order["message"] = product.PlayerMessage;
            order["standardAfter"] = a.HasStandardAction();
        }

        private void NextVerdicts(JObject rows)
        {
            JObject Cell(string actor, string cell) => rows[actor]?[cell] as JObject;
            int I(JToken c, string k) => (int?)c?[k] ?? -1;
            float F(JToken c, string k, float d) => (float?)c?[k] ?? d;
            bool B(JToken c, string k) => (bool?)c?[k] == true;
            foreach (string actor in new[] { "walker off", "flyer" })
            {
                if (rows[actor] == null) continue;
                JObject two = Cell(actor, "two moves"), stop = Cell(actor, "stop"), turnAfter = Cell(actor, "turn after failure"), death = Cell(actor, "death"),
                    step = Cell(actor, "five-foot step");
                CheckWhen(two != null && B(two, "placed"), "the enemy placed in range after the two orders",
                    "next " + actor + " two moves: two affordable ground orders each travel as asked (the second a right-angle turn), then a click on an enemy in range casts once",
                    () => CombatRules.OrderCarried(F(two["first"], "asked", 0f), F(two["first"], "travelled", 0f)) && CombatRules.OrderCarried(F(two["second"], "asked", 0f), F(two["second"], "travelled", 0f))
                        && CombatRules.InRangeCast(B(two, "ownTurn"), B(two, "inRange"), I(two, "intendedCasts"), F(two, "moved", 9f))
                        && CombatRules.SameHeight((float?)two["heightBefore"], (float?)two["heightAfter"]), two);
                CheckWhen(stop != null && B(stop, "placed") && (float?)stop["shiftAt"] >= .3f, "the Stop given 0.3 m into the approach",
                    "next " + actor + " stop: a Stop during an approach ends it with nothing cast, and the same click again approaches and casts once",
                    () => I(stop, "intendedCasts") == 0 && F(stop, "moved", 9f) < F(stop, "startDistance", 0f) - F(stop, "approachRadius", 0f) - .3f
                        && B(stop, "standardAfter") && I(stop["again"], "intendedCasts") == 1, stop);
                CheckWhen(turnAfter != null && B(turnAfter, "placed") && I(turnAfter, "intendedCasts") == 0 && (float?)turnAfter["shiftAt"] >= .3f,
                    "an approach on a retreating enemy that ended without a cast",
                    "next " + actor + " turn after failure: after a failed approach a sharp turn and a straight continuation each travel as asked",
                    () => CombatRules.OrderCarried(F(turnAfter["sharp"], "asked", 0f), F(turnAfter["sharp"], "travelled", 0f))
                        && CombatRules.OrderCarried(F(turnAfter["straight"], "asked", 0f), F(turnAfter["straight"], "travelled", 0f)), turnAfter);
                CheckWhen(death != null && B(death, "placed") && B(death, "targetDead"), "the target dead during the approach",
                    "next " + actor + " death: the target's death ends the approach with nothing cast and the standard action kept; another enemy in range is then cast at once",
                    () => I(death, "intendedCasts") == 0 && B(death, "standardAfter") && I(death["next"], "intendedCasts") == 1, death);
                CheckWhen(step != null && B(step, "stepTaken") && B(step, "inReach"), "the game's five-foot step taken and the enemy in reach",
                    "next " + actor + " five-foot step: after the game's five-foot step a click on an enemy in range casts once with no approach",
                    () => I(step, "intendedCasts") == 1 && F(step, "moved", 9f) < .3f, step);
                if (actor == "flyer")
                {
                    JObject direct = step?["directAfterStep"] as JObject;
                    CheckWhen(direct != null && B(direct, "delivered"), "Page Up delivered to the game window after the flyer's five-foot step",
                        "next flyer direct after step: a direct height order after the five-foot step is either carried out and charged as movement or refused with the reason, never silently dropped",
                        () => CombatRules.DirectOrderExplained((float?)direct["heightBefore"], (float?)direct["heightAfter"], F(direct, "moveActionLeftBefore", 0f),
                            F(direct, "moveActionLeftAfter", 0f), B(direct, "messageNew")), direct);
                }
            }
        }

        private IEnumerator CombatHeight(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "players' clicks through the game's pointer; enemies under their own AI", ["controls"] = "pilot off, destination controls off (the defaults)" };
            stages.Add(new JObject { ["label"] = "height19", ["record"] = record });
            combatBearings.Clear();
            combatHome = null;
            CombatFight fight = null;
            yield return CombatOpening(a, b, record, "height", false, f => fight = f, true);
            if (fight == null) yield break;
            TurnController turn = fight.Turn;
            Vector3 right = fight.Right;
            UnitEntityData melee = fight.Enemy;
            // The flyer's own weapon: no auto-use ability.
            combatAutoUse.Record(a.AutoUseAbility, null);
            a.AutoUseAbility = null;
            record["weapon"] = a.Body?.PrimaryHand?.MaybeWeapon?.Blueprint?.name;
            UnitEntityData ranged = fight.Third;
            record["ranged"] = ranged?.CharacterName;
            var attacks = new AttackRollLog();
            SubscribeForScenario(attacks);
            var cells = new JObject();
            record["cells"] = cells;

            // 1 · Takeoff; next turn the flyer's weapon on the melee enemy placed beside it (1.2 m), at 0.5 m.
            cells["takeoff"] = Outcome(a, "ascend")?.Text;
            yield return Seconds(2f);
            yield return CellsNextTurn(a, turn, t => turn = t);
            var low = new JObject();
            cells["low"] = low;
            yield return CombatPlace(a, melee, 1.2f, right, low);
            yield return CombatCell(a, melee, fight.Counter, fight.Swings, low);

            // 1b · Codex R1-F12 (engagement): on the next turn at 0.5 m, a ground order 4 m away out of the melee kobold's reach.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var aooLow = new JObject();
            cells["opportunity low"] = aooLow;
            yield return OpportunityCell(a, melee, right, attacks, aooLow);

            // 2 · Climb to 5 m (test setup through Flight's own altitude command, paid from movement); next turn the same click.
            yield return CellsNextTurn(a, turn, t => turn = t);
            cells["climb"] = product.TrySetAltitude(a, 5f);
            for (float w = 0f; w < 8f && Math.Abs((product.OwnedAltitude(a) ?? 0f) - 5f) > .02f; w += .1f) yield return Seconds(.1f);
            yield return CellsNextTurn(a, turn, t => turn = t);
            var high = new JObject();
            cells["high"] = high;
            yield return CombatPlace(a, melee, 1.2f, right, high);
            yield return CombatCell(a, melee, fight.Counter, fight.Swings, high);

            // 2b · At 5 m, on the next turn, the same order out of the kobold's (horizontal) reach.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var aooHigh = new JObject();
            cells["opportunity high"] = aooHigh;
            yield return OpportunityCell(a, melee, right, attacks, aooHigh);

            // 3 · The enemies' own AI for a round with the flyer at 5 m and the ally on the ground.
            melee.IsBrainActive = true;
            if (ranged != null) ranged.IsBrainActive = true;
            var round1 = new JArray();
            cells["enemyTurnsFlyerHigh"] = round1;
            yield return EnemyRound(a, b, new[] { melee, ranged }, attacks, round1, t => turn = t);

            // 4 · The ally airborne too: Wings granted (test setup), the takeoff and the climb on the ally's own turns (next-1: a
            // takeoff on another character's turn is refused, as it should be), then another enemy round.
            var allyWings = GrantWingsAbility(b, DiagnoseWings[0][2], "B");
            if (allyWings != null && !allyWings.IsOn) allyWings.IsOn = true;
            TurnController allyTurn = null;
            cells["allyBeforeTakeoff"] = new JObject { ["inCombat"] = b.IsInCombat, ["dead"] = b.Descriptor.State.IsDead, ["canAct"] = b.IsAbleToAct(), ["turn"] = CurrentTurn?.Unit?.CharacterName };
            yield return FlyerTurn(b, CurrentTurn, t => allyTurn = t);
            cells["allyTakeoff"] = allyTurn?.Unit == b ? Outcome(b, "ascend")?.Text : "the ally's turn did not come";
            yield return Seconds(2f);
            if (allyTurn != null) yield return EndTurn(allyTurn);
            allyTurn = null;
            yield return FlyerTurn(b, CurrentTurn, t => allyTurn = t);
            cells["allyClimb"] = allyTurn?.Unit == b ? product.TrySetAltitude(b, 5f) : "the ally's turn did not come";
            for (float w = 0f; w < 8f && Math.Abs((product.OwnedAltitude(b) ?? 0f) - 5f) > .02f; w += .1f) yield return Seconds(.1f);
            cells["allyHeight"] = product.OwnedAltitude(b);
            cells["flyerHeightWithAlly"] = product.OwnedAltitude(a);
            var round2 = new JArray();
            cells["enemyTurnsPartyHigh"] = round2;
            yield return EnemyRound(a, b, new[] { melee, ranged }, attacks, round2, t => turn = t);
            melee.IsBrainActive = false;
            if (ranged != null) ranged.IsBrainActive = false;

            // 5 · The flyer lands on its own turn; on the next the weapon on the melee enemy beside it.
            if (CurrentTurn?.Unit != a) yield return CellsNextTurn(a, CurrentTurn, t => turn = t);
            cells["land"] = Outcome(a, "land")?.Text;
            for (float w = 0f; w < 12f && product.OwnedAltitude(a).HasValue; w += .1f) yield return Seconds(.1f);
            cells["landed"] = !product.OwnedAltitude(a).HasValue;
            yield return CellsNextTurn(a, turn, t => turn = t);
            var landed = new JObject();
            cells["afterLanding"] = landed;
            yield return CombatPlace(a, melee, 1.2f, right, landed);
            yield return CombatCell(a, melee, fight.Counter, fight.Swings, landed);
            // 6 · The control: the landed character (Flight active, grounded), next turn, the same order out of reach.
            yield return CellsNextTurn(a, turn, t => turn = t);
            var aooGround = new JObject();
            cells["opportunity ground"] = aooGround;
            yield return OpportunityCell(a, melee, right, attacks, aooGround);
            LandIfHeld(b);

            HeightVerdicts(cells, a, b);
            evidence.WriteJson("height19", record);
        }

        // Every attack roll in the fight: "attacker->target (hit|miss)".
        private sealed class AttackRollLog : Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackRoll>
        {
            public readonly List<string> Rows = new List<string>();

            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackRoll evt) { }

            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackRoll evt)
            {
                if (Rows.Count < 200) Rows.Add(evt.Initiator?.CharacterName + "->" + evt.Target?.CharacterName + (evt.IsHit ? " (hit)" : " (miss)"));
            }
        }

        private void SubscribeForScenario(AttackRollLog attacks)
        {
            Kingmaker.PubSubSystem.EventBus.Subscribe(attacks);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("height attacks", () => Kingmaker.PubSubSystem.EventBus.Unsubscribe(attacks)));
        }

        // The engagement comparison: the melee kobold placed beside the unit (1.2 m), then a player's ground order 4 m straight away
        // from it; every attack roll the kobold makes on the unit during the move is recorded (the game's attack of opportunity).
        private IEnumerator OpportunityCell(UnitEntityData a, UnitEntityData melee, Vector3 right, AttackRollLog attacks, JObject row)
        {
            row["height"] = product.OwnedAltitude(a);
            row["ownTurn"] = CurrentTurn?.Unit == a;
            yield return CombatPlace(a, melee, 1.2f, right, row);
            if ((bool?)row["placed"] != true) yield break;
            Vector3 away = a.Position - melee.Position;
            away.y = 0f;
            int before = attacks.Rows.Count;
            yield return CombatGroundOrder(a, away, 4f, row, "leave");
            yield return Seconds(1f);
            string prefix = melee.CharacterName + "->" + a.CharacterName;
            row["attacksOnUnit"] = new JArray(attacks.Rows.Skip(before).Where(r => r.StartsWith(prefix, StringComparison.Ordinal)).Cast<object>().ToArray());
            row["heightAfter"] = product.OwnedAltitude(a);
        }

        // One round of the enemies' turns under their own AI: the party's turns are ended, each enemy turn is watched until the
        // engine ends it (25 s, the harness ends it only after that and records it), with its commands, its attacks and on whom.
        private IEnumerator EnemyRound(UnitEntityData a, UnitEntityData b, UnitEntityData[] enemies, AttackRollLog attacks, JArray rows, Action<TurnController> found,
            Func<UnitEntityData, JObject, IEnumerator> pilot = null, Action<UnitEntityData, JObject, string> annotate = null)
        {
            var pending = new HashSet<UnitEntityData>(enemies.Where(e => e != null && !e.Descriptor.State.IsDead));
            // r2-2 (20261229T072731Z): one enemy acted per round and the ally's turn never came; every turn passed is recorded.
            var order = new JArray();
            rows.Add(new JObject { ["turnOrder"] = order, ["enemies"] = new JArray(enemies.Where(e => e != null).Select(e => (object)(e.CharacterName + "#" + e.UniqueId.Substring(0, 8)
                + (e.IsInCombat ? "" : " (not in combat)") + (e.Descriptor.State.IsDead ? " (dead)" : ""))).ToArray()) });
            for (int guard = 0; guard < 16 && pending.Count > 0; guard++)
            {
                TurnController current = CurrentTurn;
                if (current == null) { yield return Seconds(.5f); continue; }
                order.Add(current.Unit?.CharacterName + "#" + current.Unit?.UniqueId.Substring(0, 8));
                if (!pending.Contains(current.Unit))
                {
                    yield return EndTurn(current);
                    yield return Seconds(.3f);
                    continue;
                }
                UnitEntityData enemy = current.Unit;
                pending.Remove(enemy);
                var row = new JObject { ["unit"] = enemy.CharacterName, ["flyerHeight"] = product.OwnedAltitude(a), ["allyHeight"] = product.OwnedAltitude(b) };
                // Sprint 27 (Codex R1-F8): the decision snapshot at the enemy turn's start, for a direct game-free replay.
                var limb = enemy.Body.AdditionalLimbs.Select(l => l?.MaybeWeapon).FirstOrDefault(w => w != null) ?? enemy.Body.PrimaryHand?.MaybeWeapon;
                row["snapshot"] = new JObject
                {
                    ["enemyId"] = enemy.UniqueId, ["enemyFeet"] = new JArray(enemy.Position.x, enemy.Position.y, enemy.Position.z), ["enemyCorpulence"] = enemy.View?.Corpulence,
                    ["aId"] = a.UniqueId, ["aFeet"] = new JArray(a.Position.x, a.Position.y, a.Position.z), ["aCorpulence"] = a.View?.Corpulence, ["aAirborne"] = product.OwnedAltitude(a).HasValue,
                    ["bId"] = b.UniqueId, ["bFeet"] = new JArray(b.Position.x, b.Position.y, b.Position.z), ["bCorpulence"] = b.View?.Corpulence, ["bAirborne"] = product.OwnedAltitude(b).HasValue,
                    ["weapon"] = limb?.Blueprint?.name, ["weaponRange"] = limb?.AttackRange.Meters, ["speedMps"] = enemy.CurrentSpeedMps, ["flightActive"] = product.Active,
                    ["aCarrier"] = a.FlyHeight, ["bCarrier"] = b.FlyHeight, ["enemyBrain"] = enemy.IsBrainActive,
                    ["enemyAirborne"] = product.OwnedAltitude(enemy).HasValue, ["enemyCarrier"] = enemy.FlyHeight,
                };
                row["enemyHeight"] = product.OwnedAltitude(enemy);
                row["statusAtStart"] = current.Status.ToString();
                // Sprint 28 (Codex R1-F6): the turn's action account at its start and its end (the move action's cooldown, a move
                // restriction, the standard action).
                row["moveCooldownStart"] = enemy.CombatState.Cooldown.MoveAction;
                row["moveRestrictedStart"] = enemy.IsMoveActionRestricted();
                row["standardActionStart"] = enemy.HasStandardAction();
                annotate?.Invoke(enemy, row, "Start");
                rows.Add(row);
                int before = attacks.Rows.Count;
                var commands = new JArray();
                var seen = new HashSet<int>();
                float waited = 0f;
                Vector3 start = enemy.Position;
                bool piloted = false;
                float moveCooldown = enemy.CombatState.Cooldown.MoveAction;
                bool standard = enemy.HasStandardAction();
                while (CurrentTurn == current && current.Status != TurnController.TurnStatus.Ended && waited < 25f)
                {
                    moveCooldown = enemy.CombatState.Cooldown.MoveAction;
                    standard = enemy.HasStandardAction();
                    // Sprint 28 (harness only): the lab pilot's one step, once the turn is the unit's to act in (Flight's turn budget accepts
                    // only Preparing or Acting; s28-1 called it at the switch and was refused), with the commands the AI had issued by then.
                    if (pilot != null && !piloted && (current.Status == TurnController.TurnStatus.Preparing || current.Status == TurnController.TurnStatus.Acting))
                    {
                        piloted = true;
                        row["statusAtPilot"] = current.Status.ToString();
                        row["secondsAtPilot"] = Math.Round(waited, 2);
                        row["commandsBeforePilot"] = new JArray(enemy.Commands.Raw.Where(c => c != null).Select(c => (object)(c.GetType().Name + "->" + (c.TargetUnit?.CharacterName ?? "point"))).ToArray());
                        float pilotStart = Time.unscaledTime;
                        yield return pilot(enemy, row);
                        waited += Time.unscaledTime - pilotStart;
                        continue;
                    }
                    foreach (var c in enemy.Commands.Raw.Where(c => c != null))
                        if (seen.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(c)))
                            commands.Add(c.GetType().Name + "->" + (c.TargetUnit?.CharacterName ?? "point"));
                    // Clearing the pause is a recorded harness change, restored and verified at teardown (Codex S28 R1-F9).
                    if (Game.Instance.IsPaused) { pauseChange.Record(true, false); Game.Instance.IsPaused = false; }
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                bool ended = CurrentTurn != current || current.Status == TurnController.TurnStatus.Ended;
                row["endedByItself"] = ended;
                row["seconds"] = Math.Round(waited, 1);
                // The last reading inside the turn (the next turn resets the cooldowns).
                row["moveCooldownEnd"] = moveCooldown;
                row["standardActionEnd"] = standard;
                annotate?.Invoke(enemy, row, "End");
                row["commands"] = commands;
                row["attackRolls"] = new JArray(attacks.Rows.Skip(before).Cast<object>().ToArray());
                row["moved"] = HorizontalDistance(start, enemy.Position);
                row["endFeet"] = new JArray(enemy.Position.x, enemy.Position.y, enemy.Position.z);
                row["enemyHeightEnd"] = product.OwnedAltitude(enemy);
                row["enemyCarrierEnd"] = enemy.FlyHeight;
                row["refusalsOfThisEnemy"] = product.AttackRefusalLog.Count(r => r.StartsWith(enemy.UniqueId + "|"));
                row["lastRefusals"] = new JArray(product.AttackRefusalLog.Where(r => r.StartsWith(enemy.UniqueId + "|")).Reverse().Take(3).Select(r => (object)r.Substring(enemy.UniqueId.Length + 1)).ToArray());
                if (!ended) { yield return EndTurn(current); row["harnessEnded"] = true; }
            }
            found(CurrentTurn);
        }

        private void HeightVerdicts(JObject cells, UnitEntityData a, UnitEntityData b)
        {
            int I(JToken c, string k) => (int?)c?[k] ?? -1;
            float F(JToken c, string k, float d) => (float?)c?[k] ?? d;
            bool B(JToken c, string k) => (bool?)c?[k] == true;
            JObject low = cells["low"] as JObject, high = cells["high"] as JObject, landed = cells["afterLanding"] as JObject;
            CheckWhen(low != null && B(low, "placed") && Math.Abs(F(low, "heightBefore", -1f) - .5f) < .02f, "the flyer at 0.5 m with the melee enemy placed beside it",
                "height low: at 0.5 m the flyer's own weapon attacks the melee enemy beside it", () => I(low, "attacks") >= 1, low);
            // next-1 (20261229T064726Z): at 5 m the game's own turn-based click prediction found the attack impossible and issued
            // no command, so nothing reached Flight and the game's cursor is the feedback; a command that is issued and then
            // refused by Flight's vertical reach guard must say why.
            CheckWhen(high != null && B(high, "placed") && Math.Abs(F(high, "heightBefore", -1f) - 5f) < .05f, "the flyer at 5 m with the melee enemy placed below it",
                "height high: at 5 m the flyer's weapon cannot reach the enemy below: no attack, no travel, the standard action kept, and an issued attack is refused with the reason",
                () => I(high, "attacks") == 0 && F(high, "moved", 9f) < .1f && B(high, "standardAfter")
                    && CombatRules.HeightRefusalTold((string)high["issuedStandard"], (string)high["message"]), high);
            JArray r1 = cells["enemyTurnsFlyerHigh"] as JArray, r2 = cells["enemyTurnsPartyHigh"] as JArray;
            CheckWhen(r1 != null && r1.Count(t => t["unit"] != null) >= 2, "both enemies' turns (melee and ranged) under their own AI with the flyer at 5 m",
                "height enemy turns: with the flyer at 5 m every enemy turn under its own AI ends by itself within 25 s",
                () => r1.Where(t => t["unit"] != null).All(t => (bool?)t["endedByItself"] == true), new JObject { ["turns"] = r1 });
            CheckWhen(r2 != null && r2.Count(t => t["unit"] != null) >= 2 && Math.Abs(F(cells, "allyHeight", -1f) - 5f) < .05f && Math.Abs(F(cells, "flyerHeightWithAlly", -1f) - 5f) < .05f,
                "both enemies' turns (melee and ranged) under their own AI with the whole party at 5 m",
                "height party airborne: with the whole party at 5 m every enemy turn under its own AI ends by itself within 25 s",
                () => r2.Where(t => t["unit"] != null).All(t => (bool?)t["endedByItself"] == true), new JObject { ["turns"] = r2 });
            JObject aooGround = cells["opportunity ground"] as JObject, aooLow = cells["opportunity low"] as JObject, aooHigh = cells["opportunity high"] as JObject;
            int Rolls(JObject c) => (c?["attacksOnUnit"] as JArray)?.Count ?? -1;
            bool Left(JObject c) => c != null && B(c, "placed") && CombatRules.OrderCarried(F(c["leave"], "asked", 0f), F(c["leave"], "travelled", 0f));
            CheckWhen(Left(aooGround) && Rolls(aooGround) >= 1 && Left(aooLow) && Left(aooHigh) && Math.Abs(F(aooLow, "height", -1f) - .5f) < .02f
                    && Math.Abs(F(aooHigh, "height", -1f) - 5f) < .05f,
                "the grounded control leaving the melee kobold's reach drew the game's attack of opportunity, and the flyer left it at 0.5 m and at 5 m",
                "height opportunity: leaving a melee enemy's reach at 0.5 m draws its attack of opportunity as on the ground, and at 5 m it draws none",
                () => Rolls(aooLow) >= 1 && Rolls(aooHigh) == 0, new JObject { ["ground"] = aooGround, ["low"] = aooLow, ["high"] = aooHigh });
            CheckWhen(landed != null && B(cells, "landed") && B(landed, "placed"), "the flyer landed on its own turn",
                "height landing: after a landing on its own turn the flyer's weapon attacks the melee enemy beside it on the next",
                () => I(landed, "attacks") >= 1, landed);
        }
    }
}
