using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.UI.ActionBar;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S08-C native scenario ("s08-combat", run as "s08-combat-open" with the maneuverability pilot on and
    /// "s08-combat-off-open" with it off): one continuous flight in native turn-based combat, on A's own turn, charged as it
    /// is earned. Input tier: injected gesture reads; the flights are the game's own moves; pilot dice fixed by the harness
    /// where an outcome is needed. Cases: the 8 m climb from 0.5 m to 4.5 m with enough movement, sampled every frame (the
    /// altitude follows the distance flown, and the turn is charged the quote); a Stop halfway on 4 m forward and 4 m up
    /// (about 4 m spent before bends, the height reached kept); an ascent (3 m and 1 m up) and a shallow descent (4 m and
    /// 2 m down) each approved with exactly its total (completed, the account and any residual recorded); with the pilot,
    /// a rise just under 45° (no check) and just over it (DC 20: a forced success flies, a forced failure moves nothing,
    /// spends nothing and locks steep climbs); the 8 m climb with the Wings button held from 2 m to 6.5 m and the press
    /// abandoned, then stopped at 7 m (owner amendment of 2026-12-14, F1: charged the route and the height actually made);
    /// and the next actor's own movement untouched. Every order's actor, turn, speed, quote and movement are read on the
    /// committing click itself, after the re-aim, and its price is computed independently from its route and height
    /// (owner amendment, F4).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float HeldClimbSpareMetres = 0.05f;

        private IEnumerator CombatGlide(UnitEntityData a, UnitEntityData b, bool pilot, bool destinations = false, bool preview = false, bool corner = false, bool loss = false, bool flySpell = false)
        {
            var record = new JObject { ["pilot"] = pilot };
            stages.Add(new JObject { ["label"] = "combat-glide", ["combatGlide"] = record });
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            // On the Fly spell (Sprint 13 D round 3) the caller has cast it on A, which has no Wings: nothing is granted.
            ActivatableAbility wingsA = flySpell ? null : GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landCombatGlideParticipants", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            yield return Seconds(1f);
            Unarmour(a, record);
            record["pilotSwitch"] = pilot ? product.SetPilot(true) ?? "ok" : "off";
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            bool tookOff;
            if (destinations)
            {
                yield return DestinationExploration(a);
                tookOff = ReachedStep(a, PlayerTakeoffAltitude);
            }
            else
            {
                tookOff = Outcome(a, "ascend", record, "takeoff")?.Accepted == true;
                if (preview)
                {
                    yield return MousePreview(a, null);
                    yield return MovingColumn(a, null, GroundOf(a), AwayFromCamera(a));
                }
                else if (loss) yield return PauseDestination(a);
                else if (!corner) StartInjector();
            }
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
            if (flySpell) setup["onSpellAtTakeoff"] = product.FlyingOnSpell(a);
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 home = GroundOf(a), dir = Vector3.zero;
            foreach (Vector3 candidate in Directions(AwayFromCamera(a)))
            {
                Vector3 point = Node(home + candidate * GlideLength);
                if ((point - (home + candidate * GlideLength)).To2D().magnitude > 0.2f) continue;
                Vector3 back = Node(home - candidate * 6f);
                if ((back - (home - candidate * 6f)).To2D().magnitude > 0.2f) continue;
                dir = candidate;
                break;
            }

            EnableTurnBased();
            UnitEntityData enemy = dir == Vector3.zero ? null : SpawnEnemy(MeleeEnemyName, home - Vector3.Cross(Vector3.up, dir).normalized * 8f);
            string setupName = "combat glide setup: the pilot " + (pilot ? "on" : "off") + ", A unarmoured on " + (flySpell ? "the Fly spell" : "its Wings") + " with an open straight course, native turn-based combat on A's turn";
            if (enemy == null || !tookOff || !ClimbedToStageAltitude(setup) || (pilot && (string)record["pilotSwitch"] != "ok") || (flySpell && (bool?)setup["onSpellAtTakeoff"] != true))
            {
                Check(setupName, false, record);
                yield break;
            }

            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            var wait = new JArray();
            setup["turnBasedWait"] = wait;
            yield return WaitForTurnBased(45f, wait);
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check(setupName, TurnBasedReady() && turn?.Unit == a && product.PilotEnabled == pilot, record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);
            if (preview)
            {
                yield return MousePreview(a, turn);
                yield return MovingColumn(a, turn, home, dir);
                yield break;
            }
            if (destinations)
            {
                yield return DestinationCases(a, b, enemy, turn, home, dir, pilot, record);
                if (flySpell) yield return FlyPriceTable(a, turn, home, dir, pilot, record);
                yield break;
            }
            if (loss)
            {
                yield return InterruptedDestination(a, wingsA, turn, home, dir);
                yield break;
            }

            if (corner)
            {
                yield return TurnCorner(a, turn, record);
                yield break;
            }

            var cases = new JObject();
            record["cases"] = cases;
            float speed = a.CurrentSpeedMps;
            record["wingsSlot"] = EnsureWingsSlot(a, wingsA);

            // 1. The 8 m climb, 0.5 m to 4.5 m, with the quote and 5 cm more.
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            JObject climb = null;
            yield return CombatOrder(a, turn, Node(home + dir * GlideLength), GlideUpPixels, 0.05f, cases, "climb8", true, c => climb = c);
            Check("combat glide climb: on A's turn the 8 m climb from 0.5 m to 4.5 m followed the distance flown (1.5, 2.5, 3.5 m at 2, 4, 6 m), arrived at its point and height; quoted 12 m (8 m forward and 4 m up, computed from its route and height), committed on A's turn at A's speed with the quote and 5 cm more available, charged its quote once (" + (pilot ? "pilot on" : "pilot off") + ")",
                climb != null && GlideFollowed(climb["flight"], GlideStart, GlideTarget) && Priced(climb, pilot, 12f) && CommittedAsSet(climb, 0.05f) && ChargedQuote(climb), climb);

            // 2. A Stop halfway on 4 m forward and 4 m up: about 4 m spent before bends, the height reached kept.
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 1f);
            JObject half = null;
            yield return CombatStop(a, turn, Node(home + dir * 4f), 135f, cases, "stopHalfway", c => half = c);
            Check("combat glide stop: stopped halfway along 4 m forward and 4 m up, A kept the height reached (about 3 m) and the turn was charged about half the 8 m quote, no prepayment for the rest; committed on A's turn at A's speed with 12 m available, the balance 12 m less the spend (" + (pilot ? "pilot on" : "pilot off") + ")",
                half != null && Priced(half, pilot, 8f) && CommittedAsSet(half, null) && Math.Abs((float)half["spentMetres"] - 4f) <= 0.3f
                    && Math.Abs((float)half["heightAtStop"] - 3f) <= 0.3f && (float)half["heightChangeAfter"] < 0.01f && ((string)half["lastOrder"] ?? "").Contains("stopped"), half);

            // 2b. The 8 m climb with the Wings button held from 2 m to 6.5 m, the press abandoned (pointer up, no click), the
            // climb resumed and stopped at 7 m: charged the route flown and the height actually made (owner amendment, F1).
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            JObject held = null;
            yield return CombatHeldOrder(a, wingsA, turn, Node(home + dir * GlideLength), cases, HeldEnd.ReleaseThenStop, c => held = c);
            Check("combat glide held press: the 8 m climb held at its height by the Wings button from 2 m to 6.5 m, the press abandoned and the flight stopped at 7 m: the height stayed while held, the resumed climb kept " + (pilot ? "the approved 45 degrees at most" : "2 m a metre at most") + ", and the turn was charged the route flown and the height made, settled once (" + (pilot ? "pilot on" : "pilot off") + ")",
                held != null && Priced(held, pilot, 12f) && CommittedAsSet(held, HeldClimbSpareMetres) && HeldThenStopped(held, pilot), held);

            // Termination while the press remains down, on both pilot settings.
            foreach (HeldEnd ending in new[] { HeldEnd.Stop, HeldEnd.Arrival })
            {
                yield return FlyerTurnNow(a, t => turn = t);
                yield return CombatPosition(a, turn, home, GlideStart);
                JObject measured = null;
                yield return CombatHeldOrder(a, wingsA, turn, Node(home + dir * GlideLength), cases, ending, c => measured = c);
                bool stop = ending == HeldEnd.Stop;
                Check((stop ? "combat glide stop while held:" : "combat glide arrive while held:")
                    + " the press spans settlement, the same turn pays verified travel and only the height made",
                    measured != null && Priced(measured, pilot, stop ? 9f : 12f) && CommittedAsSet(measured, HeldClimbSpareMetres)
                    && SettledWhileHeld(measured, stop), measured);
            }

            if (!pilot)
            {
                foreach (bool accept in new[] { false, true })
                {
                    yield return FlyerTurnNow(a, t => turn = t);
                    yield return CombatPosition(a, turn, home, GlideStart);
                    yield return LateHeightCommand(a, turn, Node(home + dir * GlideLength), accept, cases);
                }
            }

            // 3. Exactly the total: an ascent (3 m forward, 1 m up) and a shallow descent (4 m forward, 2 m down).
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 3f);
            JObject ascent = null, descent = null;
            yield return CombatOrder(a, turn, Node(home + dir * 3f), 13f, 0.0002f, cases, "exactAscent", false, c => ascent = c);
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 3f);
            yield return CombatOrder(a, turn, Node(home + dir * 4f), -53f, 0.0002f, cases, "exactDescent", false, c => descent = c);
            Check("combat glide exact: approved with exactly its total, an ascent (3 m forward, 1 m up: 4 m under both settings) and a shallow descent (4 m forward, 2 m down: " + (pilot ? "4 m" : "6 m") + ") each reached its point and height, charged its quote (plus any recorded residual, never more), with the order's account recorded",
                ascent != null && descent != null && Priced(ascent, pilot, 4f) && Priced(descent, pilot, pilot ? 4f : 6f)
                    && Exact(ascent) && Exact(descent), new JObject { ["ascent"] = ascent, ["descent"] = descent });

            // 4. With the pilot: a rise just under 45 degrees, and just over it with a forced success and a forced failure.
            if (pilot)
            {
                yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 1f);
                JObject under = null, over = null, failed = null;
                yield return CombatOrder(a, turn, Node(home + dir * 3.15f), 93f, 1f, cases, "under45", false, c => under = c);
                yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 1f);
                ForcedDice.Always = null;
                ForcedDice.Queue(20);
                yield return CombatOrder(a, turn, Node(home + dir * 2.85f), 93f, 1f, cases, "over45Success", false, c => over = c);
                yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 1f);
                ForcedDice.Queue(1);
                yield return CombatOrder(a, turn, Node(home + dir * 2.85f), 93f, 1f, cases, "over45Failure", false, c => failed = c);
                ForcedDice.DropQueued();
                ForcedDice.Always = 20;
                Check("combat glide 45: a 3 m rise over 3.15 m needs no check; over 2.85 m it needs DC 20: with a 20 it flies and is charged its quote, with a 1 it moves nothing, spends nothing and the next steep climb is refused (pilot on)",
                    under != null && over != null && failed != null && under["checkDc"].Type == JTokenType.Null && Priced(under, true, 6.15f) && CommittedAsSet(under, 1f) && ChargedQuote(under)
                        && (int?)over["checkDc"] == 20 && Priced(over, true, 6f) && CommittedAsSet(over, 1f) && ChargedQuote(over) && (int?)over["rolled"] == 1
                        && (int?)failed["checkDc"] == 20 && Priced(failed, true, 6f) && ClickAsSet(failed, 1f)
                        && (int?)failed["rolled"] == 1 && (int?)failed["committed"] == 0 && (int?)failed["settlements"] == 0 && (float)failed["movedMetres"] < 0.05f
                        && Math.Abs((float)failed["spentMetres"]) < 0.001f && ((string)failed["refusedAfter"] ?? "").Contains("failed steep climb"), new JObject { ["under"] = under, ["over"] = over, ["failed"] = failed });
            }

            // 5. The next actor's own movement: untouched by A's orders.
            ForcedDice.Always = 20;
            yield return FlyerTurnNow(a, t => turn = t);
            record["turnsResumed"] = TurnsResumed;
            yield return EndTurn(turn);
            TurnController next = null;
            for (float w = 0f; w < 10f && (CurrentTurn == null || CurrentTurn == turn || CurrentTurn.Unit == a); w += 0.1f) yield return Seconds(0.1f);
            next = CurrentTurn;
            var nextActor = new JObject { ["found"] = next != null && next.Unit != a, ["name"] = next?.Unit?.CharacterName };
            if (next != null && next.Unit != null && next.Unit != a)
            {
                nextActor["remainingMetres"] = next.GetRemainingTime() * next.Unit.CurrentSpeedMps;
                nextActor["remainingSeconds"] = next.GetRemainingTime();
            }
            record["nextActor"] = nextActor;
            Check("combat glide next actor: the next actor's turn starts with its own full movement, untouched by A's flights (" + (pilot ? "pilot on" : "pilot off") + ")",
                // A fresh turn holds its full 6 s of movement (docs/NATIVE-CONTRACT.md).
                (bool)nextActor["found"] && (float?)nextActor["remainingSeconds"] >= 5.9f, nextActor);
        }

        // The flyer's live turn for the next case: an order that spent the movement to zero can end A's turn (native run
        // 20261213T070324Z); then the round goes on to A's next turn (others' end-of-turn checks forced to succeed).
        private IEnumerator FlyerTurnNow(UnitEntityData a, Action<TurnController> found)
        {
            TurnController live = CurrentTurn;
            if (live != null && live.Unit == a)
            {
                found(live);
                yield break;
            }

            int? always = ForcedDice.Always;
            ForcedDice.Always = 20;
            TurnController next = null;
            yield return FlyerTurn(a, live, t => next = t);
            ForcedDice.Always = always;
            TurnsResumed++;
            Select(a);
            yield return Seconds(0.7f);
            found(next ?? CurrentTurn);
        }

        private static int TurnsResumed;

        // Test positioning on A's turn: back at the home point at the given height, with a comfortable budget.
        private IEnumerator CombatPosition(UnitEntityData a, TurnController turn, Vector3 home, float height)
        {
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            if ((GroundOf(a) - home).To2D().magnitude > 0.2f)
            {
                a.Position = new Vector3(home.x, a.Position.y, home.z);
                yield return Seconds(0.3f);
            }

            if (Math.Abs((product.OwnedAltitude(a) ?? 0f) - height) > 0.01f)
            {
                product.TrySetAltitude(a, height);
                yield return Seconds(1.2f);
            }

            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.3f);
        }

        /// <summary>
        /// One continuous order on A's turn: aimed, its budget set to its quote plus <paramref name="spare"/>, committed and
        /// flown; spend, arrival, account, roll and (with <paramref name="sampled"/>) the frame-by-frame trajectory recorded.
        /// </summary>
        private IEnumerator CombatOrder(UnitEntityData a, TurnController turn, Vector3 point, float pixels, float spare, JObject into, string name, bool sampled, Action<JObject> done)
        {
            var c = new JObject();
            into[name] = c;
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            yield return AimTo(a, point, pixels, c, "probe");
            float quote = product.AimCostMetres ?? 0f;
            float target = product.AimTarget ?? 0f;
            c["quote"] = quote;
            c["routeMetres"] = RouteLength(product.AimPreviewRoute);
            c["startHeight"] = product.OwnedAltitude(a);
            c["target"] = target;
            float[] parts = product.AimPilotParts;
            c["checkDc"] = parts == null || parts[5] < 0f ? null : (JToken)(int)parts[5];
            SetRemainingMetres(a, turn, Math.Min(12.15f, quote + spare));
            yield return Frames(6);
            c["previewAllowed"] = product.AimAllowed;
            c["label"] = product.AimLabel;
            c["intendedAvailable"] = Math.Min(12.15f, quote + spare);
            float speed = a.CurrentSpeedMps;
            c["speedBefore"] = speed;
            float before = LiveRemainingSeconds(a, turn);
            int settlements = product.Settlements, rolled = product.PilotCheckCounts[0];
            Vector3 start = a.Position;
            TurnController atClick = null;
            AtClick(a, turn, c, t => atClick = t);
            if (sampled)
            {
                // The order is committed by the trajectory sampler (Glide), which also records the frames.
                yield return ReleaseAim(3);
                var flights = new JObject();
                yield return Glide(a, start, point, product.OwnedAltitude(a) ?? 0f, pixels, flights, "flight", null);
                c["flight"] = flights["flight"];
                c["committed"] = (int?)flights["flight"]?["commit"]?["committed"];
            }
            else
            {
                yield return CommitAim(a, point, pixels, c);
                c["committed"] = (int?)c["commit"]["committed"];
                for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
                yield return Seconds(0.7f);
            }

            AimInjector.OnConfirm = null;
            c["rolled"] = product.PilotCheckCounts[0] - rolled;
            Spent(c, atClick, a, turn, before, speed);
            c["movedMetres"] = (a.Position - start).To2D().magnitude;
            c["settlements"] = product.Settlements - settlements;
            c["settlement"] = product.Settlements > settlements ? product.LastSettlement : null;
            // A null string is a string-typed JValue in this Newtonsoft version (review round 2): test the text itself.
            c["residualMetres"] = string.IsNullOrEmpty((string)c["settlement"]) ? 0f : Field((string)c["settlement"], "residual=");
            c["lastOrder"] = product.AimLastOrder;
            c["heightAfter"] = product.OwnedAltitude(a);
            JObject arrival = Arrival(a, point, target);
            c["atPoint"] = arrival["atPoint"];
            c["atHeight"] = arrival["atHeight"];
            c["fromPoint"] = arrival["horizontalFromPoint"];
            if ((int?)c["committed"] != 1)
            {
                // After a refusal or failure: what the same steep climb says now (a failed maneuver locks it this turn).
                yield return ReleaseAim(3);
                var again = new JObject();
                yield return AimTo(a, point, pixels, again, "again");
                c["refusedAfter"] = (string)again["again"]["label"];
                yield return ReleaseAim(3);
            }

            done(c);
        }

        // A climb stopped halfway along its route by the game's Stop.
        private IEnumerator CombatStop(UnitEntityData a, TurnController turn, Vector3 point, float pixels, JObject into, string name, Action<JObject> done)
        {
            var c = new JObject();
            into[name] = c;
            yield return AimTo(a, point, pixels, c, "probe");
            float quote = product.AimCostMetres ?? 0f;
            c["quote"] = quote;
            float[] route = product.AimPreviewRoute;
            float length = RouteLength(route);
            c["routeMetres"] = length;
            c["startHeight"] = product.OwnedAltitude(a);
            c["target"] = product.AimTarget;
            c["intendedAvailable"] = 12f;
            float speed = a.CurrentSpeedMps, before = LiveRemainingSeconds(a, turn);
            c["speedBefore"] = speed;
            int settlements = product.Settlements;
            TurnController atClick = null;
            AtClick(a, turn, c, t => atClick = t);
            yield return CommitAim(a, point, pixels, c);
            AimInjector.OnConfirm = null;
            for (float w = 0f; w < 10f && product.AimDescentPending && AlongRoute(route, a.Position) < length * 0.5f; w += Time.unscaledDeltaTime) yield return null;
            c["alongAtStop"] = AlongRoute(route, a.Position);
            Game.Instance.UI.SelectionManager.Stop();
            yield return Frames(2);
            float heightAtStop = product.OwnedAltitude(a) ?? -1f;
            c["heightAtStop"] = heightAtStop;
            yield return Seconds(3f);
            c["heightChangeAfter"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAtStop);
            Spent(c, atClick, a, turn, before, speed);
            c["settlements"] = product.Settlements - settlements;
            c["settlement"] = product.LastSettlement;
            c["lastOrder"] = product.AimLastOrder;
            done(c);
        }

        // Send a real height command after a measurable part of the old ascent remains unpaid.
        // Measure travel, key cost and native walk independently of the final settlement.
        private IEnumerator LateHeightCommand(UnitEntityData a, TurnController turn, Vector3 point, bool accept, JObject cases)
        {
            var c = new JObject();
            cases[accept ? "lateKeyAccepted" : "lateKeyRefused"] = c;
            float budget = accept ? 11f : 9.05f;
            SetRemainingMetres(a, turn, budget);
            yield return Seconds(0.2f);
            yield return AimTo(a, point, 13f, c, "probe");
            float[] route = product.AimPreviewRoute;
            c["quote"] = product.AimCostMetres;
            c["routeMetres"] = RouteLength(route);
            c["target"] = product.AimTarget;
            c["startHeight"] = product.OwnedAltitude(a);
            c["intendedAvailable"] = budget;
            float speed = a.CurrentSpeedMps, before = LiveRemainingSeconds(a, turn);
            c["speedBefore"] = speed;
            int settlements = product.Settlements, orders = MoveOrderCounter.Count;
            float chargedBefore = product.AimGlideChargedMetres;
            TurnController atClick = null;
            AtClick(a, turn, c, captured => atClick = captured);
            yield return CommitAim(a, point, 13f, c);
            AimInjector.OnConfirm = null;
            for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < 7.72f; w += Time.unscaledDeltaTime) yield return null;
            bool running = product.AimDescentPending;
            float atKey = AlongRoute(route, a.Position), rise = (product.OwnedAltitude(a) ?? -1f) - (float)c["startHeight"];
            float paid = product.AimGlideChargedMetres - chargedBefore;
            float keyBudget = turn.GetRemainingTime() * speed;
            JObject key = PressHeightKey(a, "ascend");
            float keyCost = keyBudget - turn.GetRemainingTime() * speed;
            c["key"] = key;
            c["atKeyMetres"] = atKey;
            c["ascentBeforeKey"] = rise;
            c["ascentPaidBeforeKey"] = paid;
            c["availableAtKey"] = keyBudget;
            c["keyCost"] = keyCost;
            c["pendingAtKey"] = running;
            float maxHeightChange = 0f;
            for (float w = 0f; w < 15f && product.AimDescentPending; w += Time.unscaledDeltaTime)
            {
                yield return null;
                maxHeightChange = Math.Max(maxHeightChange, Math.Abs((product.OwnedAltitude(a) ?? -1f) - (float)key["heightAfter"]));
            }
            Spent(c, atClick, a, turn, before, speed);
            c["settlements"] = product.Settlements - settlements;
            c["settlement"] = product.LastSettlement;
            float along = AlongRoute(route, a.Position);
            float walk = (turn.TimeMoved - ((float?)c["atClick"]?["timeMoved"] ?? turn.TimeMoved)) * speed;
            float residual = Math.Max(0f, walk + paid - along - rise);
            float expected = along + rise + keyCost + residual;
            c["alongAfter"] = along;
            c["nativeWalk"] = walk;
            c["expectedResidual"] = residual;
            c["expectedSpend"] = expected;
            c["heightChangeAfterKey"] = maxHeightChange;
            c["lastOrder"] = product.AimLastOrder;
            c["playerMessage"] = product.PlayerMessage;
            string message = (string)key["messageAtOnce"] ?? "";
            bool witnessed = running && atKey >= 7.65f && atKey < 7.93f && rise - paid > 0.015f && along - atKey > 0.04f;
            c["lateWindowObserved"] = witnessed;
            Check((accept ? "combat glide accepted late key:" : "combat glide refused late key:")
                + " the native turn paid for verified level travel, the delivered ascent and the key once",
                Priced(c, false, 9f) && CommittedAsSet(c, budget - 9f) && witnessed && (bool?)key["byTheKeysOwnHandler"] == true
                && (bool?)key["accepted"] == accept && Math.Abs(keyCost - (accept ? 1f : 0f)) < 0.001f
                && Math.Abs((float)key["heightAfter"] - (float)key["heightBefore"] - (accept ? 1f : 0f)) < 0.001f
                && maxHeightChange < 0.001f && Math.Abs(along - 8f) < 0.03f && MoveOrderCounter.Count == orders + 1
                && !product.AimDescentPending && (product.AimLastOrder ?? "").Contains("arrived")
                && message.Length > 0 && (product.PlayerMessage ?? "").Contains(message)
                && Math.Abs(((float?)c["spentMetres"] ?? -1f) - expected) < 0.0015f, c);
        }

        private enum HeldEnd { ReleaseThenStop, Stop, Arrival }

        // All three held cases use the same button, click budget and turn. Only the gesture after the press differs.
        private IEnumerator CombatHeldOrder(UnitEntityData a, ActivatableAbility wingsA, TurnController turn, Vector3 point, JObject into, HeldEnd ending, Action<JObject> done)
        {
            var c = new JObject();
            into[ending == HeldEnd.ReleaseThenStop ? "heldThenStopped" : ending == HeldEnd.Stop ? "stopWhileHeld" : "arriveWhileHeld"] = c;
            bool releaseFirst = ending == HeldEnd.ReleaseThenStop;
            // Near 7.55 m this tight budget cannot buy a landing. Capture the real hold
            // halfway instead, keeping the original late Stop and arrival measurements.
            float pressAt = releaseFirst ? 2f : 4f;
            float pixels = ending == HeldEnd.Stop ? 13f : GlideUpPixels;
            ActionBarSlot slot = WingsSlot(a, wingsA);
            c["slotFound"] = slot != null;
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            yield return AimTo(a, point, pixels, c, "probe");
            float quote = product.AimCostMetres ?? 0f;
            c["quote"] = quote;
            float[] route = product.AimPreviewRoute;
            c["routeMetres"] = RouteLength(route);
            float start = product.OwnedAltitude(a) ?? -1f;
            c["startHeight"] = start;
            c["target"] = product.AimTarget;
            float intendedAvailable = Math.Min(12.15f, quote + HeldClimbSpareMetres);
            SetRemainingMetres(a, turn, intendedAvailable);
            yield return Frames(6);
            c["intendedAvailable"] = intendedAvailable;
            float speed = a.CurrentSpeedMps, before = LiveRemainingSeconds(a, turn);
            c["speedBefore"] = speed;
            int settlements = product.Settlements;
            TurnController atClick = null;
            AtClick(a, turn, c, t => atClick = t);
            yield return CommitAim(a, point, pixels, c);
            AimInjector.OnConfirm = null;
            for (float w = 0f; w < 15f && product.AimDescentPending && AlongRoute(route, a.Position) < pressAt; w += Time.unscaledDeltaTime) yield return null;
            PointerEventData press = slot == null ? null : SlotDown(slot);
            c["pressed"] = press != null;
            float heightAtPress = product.OwnedAltitude(a) ?? -1f;
            c["alongAtPress"] = AlongRoute(route, a.Position);
            c["heightAtPress"] = heightAtPress;
            c["chargeAtPress"] = product.AimGlideChargeState;
            c["availableAtPress"] = LiveRemainingSeconds(a, turn) * speed;
            GameObject target = slot?.Button?.gameObject;
            float heldChange = 0f;
            try
            {
                float threshold = releaseFirst ? 6.5f : 7.75f;
                for (float w = 0f; w < 15f && product.AimDescentPending
                    && (ending == HeldEnd.Arrival || AlongRoute(route, a.Position) < threshold); w += Time.unscaledDeltaTime)
                {
                    yield return null;
                    heldChange = Math.Max(heldChange, Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAtPress));
                }

                if (releaseFirst)
                {
                    c["alongAtRelease"] = AlongRoute(route, a.Position);
                    c["heightAtRelease"] = product.OwnedAltitude(a);
                    if (target != null && press != null) ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
                    c["released"] = target != null && press != null;
                    press = null;
                    c["wingsOnAfterRelease"] = wingsA.IsOn;
                    for (float w = 0f; w < 10f && product.AimDescentPending && AlongRoute(route, a.Position) < 7f; w += Time.unscaledDeltaTime) yield return null;
                }

                if (ending != HeldEnd.Arrival)
                {
                    c["pendingAtStop"] = product.AimDescentPending;
                    c["alongAtStop"] = AlongRoute(route, a.Position);
                    c["timeMovedAtStop"] = turn.TimeMoved;
                    Game.Instance.UI.SelectionManager.Stop();
                }
                yield return Seconds(3f);
                c["settledBeforeRelease"] = press != null && !product.AimDescentPending && product.Settlements == settlements + 1;
                if (!releaseFirst) heldChange = Math.Max(heldChange, Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAtPress));
                c["heightChangeWhileHeld"] = heldChange;
            }
            finally
            {
                if (target != null && press != null) ExecuteEvents.Execute(target, press, ExecuteEvents.pointerUpHandler);
            }
            c["alongAfter"] = AlongRoute(route, a.Position);
            c["heightAfter"] = product.OwnedAltitude(a);
            c["wingsOnAfter"] = wingsA.IsOn;
            c["timeMovedAfter"] = turn.TimeMoved;
            Spent(c, atClick, a, turn, before, speed);
            c["settlements"] = product.Settlements - settlements;
            c["settlement"] = product.Settlements > settlements ? product.LastSettlement : null;
            c["residualMetres"] = string.IsNullOrEmpty((string)c["settlement"]) ? 0f : Field((string)c["settlement"], "residual=");
            c["lastOrder"] = product.AimLastOrder;
            done(c);
        }

        // Reads, on the committing click's own frame (after any re-aim), whose turn it is, its speed, the quote shown and the
        // movement left: the state the order is committed on (owner amendment of 2026-12-14, F4).
        private void AtClick(UnitEntityData a, TurnController intendedTurn, JObject c, Action<TurnController> found)
        {
            AimInjector.OnConfirm = () =>
            {
                TurnController live = CurrentTurn;
                float speed = a.CurrentSpeedMps;
                found(live);
                c["atClick"] = new JObject
                {
                    ["frame"] = Time.frameCount, ["actor"] = live?.Unit?.CharacterName, ["actorIsFlyer"] = live != null && live.Unit == a,
                    ["sameTurn"] = live != null && ReferenceEquals(live, intendedTurn),
                    ["speed"] = speed, ["timeMoved"] = live?.TimeMoved, ["quote"] = product.AimCostMetres, ["allowed"] = product.AimAllowed,
                    ["availableMetres"] = live == null ? (float?)null : live.GetRemainingTime() * speed,
                };
            };
        }

        // The spend, measured on the turn the click committed on (the turn object read at the click): the movement available
        // then less what is left on it now. The balance is what is left.
        private static void Spent(JObject c, TurnController atClick, UnitEntityData a, TurnController turn, float before, float speed)
        {
            c["spentMetresLive"] = (before - LiveRemainingSeconds(a, turn)) * speed;
            float? available = (float?)c["atClick"]?["availableMetres"];
            if (atClick == null || !available.HasValue) return;
            c["balanceMetres"] = atClick.GetRemainingTime() * speed;
            c["spentMetres"] = available.Value - (float)c["balanceMetres"];
        }

        /// <summary>
        /// The order's quote against its price computed here from its route and height (the pilot's rule: the larger of the
        /// route and the height change, plus the height change for a climb; without the pilot, the route plus the height
        /// change) and against the round figure the case is named for (8 m forward and 4 m up: 12 m).
        /// </summary>
        private static bool Priced(JObject c, bool pilot, float named)
        {
            float? quote = (float?)c?["quote"], route = (float?)c?["routeMetres"], from = (float?)c?["startHeight"], to = (float?)c?["target"];
            if (!quote.HasValue || !route.HasValue || !from.HasValue || !to.HasValue) return false;
            float v = Math.Abs(to.Value - from.Value);
            float price = pilot ? Math.Max(route.Value, v) + (to.Value > from.Value ? v : 0f) : route.Value + v;
            c["independentPrice"] = price;
            return Math.Abs(quote.Value - price) <= 0.01f && Math.Abs(quote.Value - named) <= 0.06f;
        }

        /// <summary>
        /// Committed as the case set it: on the click's own frame it was A's turn, at the speed read before, with the quote of
        /// the aim (unchanged by the re-aim), and the movement available was the case's intended starting budget
        /// (<paramref name="spare"/> beyond the quote; null: the case's own spare budget, 12 m).
        /// </summary>
        private static bool ClickAsSet(JObject c, float? spare)
        {
            JToken click = c?["atClick"];
            if (click == null || (bool?)click["actorIsFlyer"] != true || (bool?)click["sameTurn"] != true || (bool?)click["allowed"] != true
                || (float?)click["availableMetres"] == null || (float?)click["quote"] == null) return false;
            float quote = (float)c["quote"], available = (float)click["availableMetres"];
            float intended = spare.HasValue ? Math.Min(12.15f, quote + spare.Value) : 12f;
            return Math.Abs((float)click["speed"] - (float)c["speedBefore"]) <= 0.0001f && Math.Abs((float)click["quote"] - quote) <= 0.001f
                && Math.Abs(available - intended) <= 0.002f && c["balanceMetres"] != null;
        }

        private static bool CommittedAsSet(JObject c, float? spare) => ClickAsSet(c, spare) && (int?)c["settlements"] == 1;

        // Charged the quote once: the spend on the click's turn is the quote, less only the route the flyer measurably did not
        // walk to its point (the walk is the game's), plus only a recorded residual; the order settled once, at its base and
        // route; the balance is what was available less the spend.
        private static bool ChargedQuote(JObject c)
        {
            if ((int?)c["committed"] != 1 || c["spentMetres"] == null || (int?)c["settlements"] != 1) return false;
            float spent = (float)c["spentMetres"], quote = (float)c["quote"], residual = (float?)c["residualMetres"] ?? 0f;
            float shortfall = Math.Max(0f, (float?)c["fromPoint"] ?? 0f);
            string settlement = (string)c["settlement"] ?? "";
            return spent <= quote + residual + 0.002f && spent >= quote - shortfall - 0.01f
                && Math.Abs(Field(settlement, "base=") - quote) <= 0.002f && Math.Abs(Field(settlement, "route=") - (float)c["routeMetres"]) <= 0.05f;
        }

        private static bool Exact(JObject c) =>
            c != null && (bool?)c["previewAllowed"] == true && CommittedAsSet(c, 0.0002f) && ChargedQuote(c) && (float)c["balanceMetres"] <= 0.01f
            && (bool?)c["atPoint"] == true && (bool?)c["atHeight"] == true && ((string)c["settlement"] ?? "").Contains("outcome=");

        // The held press and stop: held at its height (under 1 cm) while the button was down; resumed no steeper than the
        // approved climb (45 degrees with the pilot, 2 m a metre without); stopped short of the end; charged the route flown
        // and the height made (the walk's own overrun only as a recorded residual), settled once.
        private static bool HeldThenStopped(JObject c, bool pilot)
        {
            if ((int?)c["commit"]?["committed"] != 1 || (bool?)c["pendingAtStop"] != true || (bool?)c["pressed"] != true
                || (bool?)c["released"] != true || (bool?)c["wingsOnAfter"] != true || c["spentMetres"] == null || (int?)c["settlements"] != 1) return false;
            float start = (float)c["startHeight"], along = (float)c["alongAfter"], height = (float?)c["heightAfter"] ?? -1f;
            float resumedRun = along - (float)c["alongAtRelease"], resumedRise = height - (float)c["heightAtRelease"];
            float made = along + (height - start), spent = (float)c["spentMetres"], residual = (float?)c["residualMetres"] ?? 0f;
            c["routeAndHeightMade"] = made;
            return (bool?)c["wingsOnAfterRelease"] == true && (int?)c["moveOrders"] == 1 && (float)c["heightChangeWhileHeld"] < 0.01f
                && Math.Abs((float)c["alongAtPress"] - 2f) <= 0.3f && Math.Abs((float)c["alongAtRelease"] - 6.5f) <= 0.3f && Math.Abs((float)c["alongAtStop"] - 7f) <= 0.3f
                && resumedRise >= 0.1f && resumedRise <= (pilot ? 1f : 2f) * Math.Max(0f, resumedRun) + 0.03f && along < (float)c["routeMetres"] - 0.3f
                && spent >= made - 0.05f && spent <= made + residual + 0.05f && ((string)c["lastOrder"] ?? "").Contains("stopped");
        }

        private static bool SettledWhileHeld(JObject c, bool stop)
        {
            if ((bool?)c["settledBeforeRelease"] != true || (bool?)c["wingsOnAfter"] != true
                || (int?)c["commit"]?["committed"] != 1 || (int?)c["moveOrders"] != 1 || (float?)c["heightAfter"] == null) return false;
            float along = (float)c["alongAfter"], rise = (float)c["heightAfter"] - (float)c["startHeight"];
            float length = (float)c["routeMetres"], press = (float)c["alongAtPress"], spent = (float)c["spentMetres"];
            float confirmed = Field((string)c["settlement"], "p=") * length;
            c["settledTravelMetres"] = confirmed;
            c["actualRiseMetres"] = rise;
            // Stop ends Flight's order synchronously. Kingmaker can coast one more movement tick
            // afterward. Measure that debit on the same native turn, independently of Flight.
            float end = stop ? (float)c["alongAtStop"] : along;
            float speed = (float)c["atClick"]["speed"];
            float clickTime = (float)c["atClick"]["timeMoved"], after = (float)c["timeMovedAfter"];
            float endTime = stop ? (float)c["timeMovedAtStop"] : after;
            float coast = (after - endTime) * speed, nativeWalk = (endTime - clickTime) * speed;
            float precharged = Field((string)c["chargeAtPress"], "charged=");
            float overrun = Math.Max(0f, nativeWalk + precharged - end - rise);
            c["orderTravelMetres"] = end;
            c["postStopNativeDebitMetres"] = coast;
            c["nativeWalkAtEndMetres"] = nativeWalk;
            c["expectedResidualMetres"] = overrun;
            c["expectedSpendMetres"] = end + rise + overrun + coast;
            string last = (string)c["lastOrder"] ?? "";
            return Math.Abs(press - 4f) <= 0.3f && end > press + 0.04f && rise > 0f
                && (float)c["availableAtPress"] >= (float)c["heightAtPress"]
                && (float)c["heightChangeWhileHeld"] <= 0.001f && Math.Abs(confirmed - end) <= 0.001f
                && Math.Abs((float)c["residualMetres"] - overrun) <= 0.001f
                && Math.Abs(spent - (float)c["expectedSpendMetres"]) <= 0.001f
                && (stop ? (bool?)c["pendingAtStop"] == true && Math.Abs((float)c["alongAtStop"] - 7.8f) < 0.15f
                    && end < length - 0.02f && last.Contains("stopped")
                    : length - along <= 0.15f && last.Contains("arrived while a press"));
        }

        // The movement left on the unit's live turn, in seconds (the kept turn object may have been replaced).
        private static float LiveRemainingSeconds(UnitEntityData unit, TurnController turn)
        {
            TurnController live = CurrentTurn;
            return (live != null && live.Unit == unit ? live : turn).GetRemainingTime();
        }
    }
}
