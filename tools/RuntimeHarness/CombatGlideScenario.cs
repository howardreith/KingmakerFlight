using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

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
    /// spends nothing and locks steep climbs); and the next actor's own movement untouched.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator CombatGlide(UnitEntityData a, UnitEntityData b, bool pilot)
        {
            var record = new JObject { ["pilot"] = pilot };
            stages.Add(new JObject { ["label"] = "combat-glide", ["combatGlide"] = record });
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landCombatGlideParticipants", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            yield return Seconds(1f);
            Unarmour(a, record);
            record["pilotSwitch"] = pilot ? product.SetPilot(true) ?? "ok" : "off";
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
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
            string setupName = "combat glide setup: the pilot " + (pilot ? "on" : "off") + ", A unarmoured on its Wings with an open straight course, native turn-based combat on A's turn";
            if (enemy == null || takeoff == null || !takeoff.Accepted || !ClimbedToStageAltitude(setup) || (pilot && (string)record["pilotSwitch"] != "ok"))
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
            var cases = new JObject();
            record["cases"] = cases;
            float speed = a.CurrentSpeedMps;

            // 1. The 8 m climb, 0.5 m to 4.5 m, with the quote and 5 cm more.
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, GlideStart);
            JObject climb = null;
            yield return CombatOrder(a, turn, Node(home + dir * GlideLength), GlideUpPixels, 0.05f, cases, "climb8", true, c => climb = c);
            Check("combat glide climb: on A's turn the 8 m climb from 0.5 m to 4.5 m followed the distance flown (1.5, 2.5, 3.5 m at 2, 4, 6 m), arrived at its point and height, and the turn was charged its quote (" + (pilot ? "pilot on" : "pilot off") + ")",
                climb != null && GlideFollowed(climb["flight"], GlideStart, GlideTarget) && ChargedQuote(climb), climb);

            // 2. A Stop halfway on 4 m forward and 4 m up: about 4 m spent before bends, the height reached kept.
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 1f);
            JObject half = null;
            yield return CombatStop(a, turn, Node(home + dir * 4f), 135f, cases, "stopHalfway", c => half = c);
            Check("combat glide stop: stopped halfway along 4 m forward and 4 m up, A kept the height reached (about 3 m) and the turn was charged about half the 8 m quote, no prepayment for the rest (" + (pilot ? "pilot on" : "pilot off") + ")",
                half != null && (float?)half["quote"] is float q8 && Math.Abs(q8 - 8f) < 0.05f && Math.Abs((float)half["spentMetres"] - 4f) <= 0.3f
                    && Math.Abs((float)half["heightAtStop"] - 3f) <= 0.3f && (float)half["heightChangeAfter"] < 0.01f && ((string)half["lastOrder"] ?? "").Contains("stopped"), half);

            // 3. Exactly the total: an ascent (3 m forward, 1 m up) and a shallow descent (4 m forward, 2 m down).
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 3f);
            JObject ascent = null, descent = null;
            yield return CombatOrder(a, turn, Node(home + dir * 3f), 13f, 0.0002f, cases, "exactAscent", false, c => ascent = c);
            yield return FlyerTurnNow(a, t => turn = t);
            yield return CombatPosition(a, turn, home, 3f);
            yield return CombatOrder(a, turn, Node(home + dir * 4f), -53f, 0.0002f, cases, "exactDescent", false, c => descent = c);
            Check("combat glide exact: approved with exactly its total, an ascent (3 m forward, 1 m up: 4 m under both settings) and a shallow descent (4 m forward, 2 m down: " + (pilot ? "4 m" : "6 m") + ") each reached its point and height, charged its quote (plus any recorded residual, never more), with the order's account recorded",
                ascent != null && descent != null && Math.Abs((float)ascent["quote"] - 4f) < 0.06f && Math.Abs((float)descent["quote"] - (pilot ? 4f : 6f)) < 0.06f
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
                    under != null && over != null && failed != null && under["checkDc"].Type == JTokenType.Null && Exact(under)
                        && (int?)over["checkDc"] == 20 && Exact(over) && (int?)over["rolled"] == 1
                        && (int?)failed["checkDc"] == 20 && (int?)failed["rolled"] == 1 && (int?)failed["committed"] == 0 && (float)failed["movedMetres"] < 0.05f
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
            float[] parts = product.AimPilotParts;
            c["checkDc"] = parts == null || parts[5] < 0f ? null : (JToken)(int)parts[5];
            SetRemainingMetres(a, turn, Math.Min(12.15f, quote + spare));
            yield return Frames(6);
            c["previewAllowed"] = product.AimAllowed;
            c["label"] = product.AimLabel;
            float speed = a.CurrentSpeedMps;
            float before = LiveRemainingSeconds(a, turn);
            int settlements = product.Settlements, rolled = product.PilotCheckCounts[0];
            Vector3 start = a.Position;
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

            c["rolled"] = product.PilotCheckCounts[0] - rolled;
            c["spentMetres"] = (before - LiveRemainingSeconds(a, turn)) * speed;
            c["movedMetres"] = (a.Position - start).To2D().magnitude;
            c["settlement"] = product.Settlements > settlements ? product.LastSettlement : null;
            // A null string is a string-typed JValue in this Newtonsoft version (review round 2): test the text itself.
            c["residualMetres"] = string.IsNullOrEmpty((string)c["settlement"]) ? 0f : Field((string)c["settlement"], "residual=");
            c["lastOrder"] = product.AimLastOrder;
            JObject arrival = Arrival(a, point, target);
            c["atPoint"] = arrival["atPoint"];
            c["atHeight"] = arrival["atHeight"];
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
            float speed = a.CurrentSpeedMps, before = LiveRemainingSeconds(a, turn);
            yield return CommitAim(a, point, pixels, c);
            for (float w = 0f; w < 10f && product.AimDescentPending && AlongRoute(route, a.Position) < length * 0.5f; w += Time.unscaledDeltaTime) yield return null;
            c["alongAtStop"] = AlongRoute(route, a.Position);
            Game.Instance.UI.SelectionManager.Stop();
            yield return Frames(2);
            float heightAtStop = product.OwnedAltitude(a) ?? -1f;
            c["heightAtStop"] = heightAtStop;
            yield return Seconds(3f);
            c["heightChangeAfter"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - heightAtStop);
            c["spentMetres"] = (before - LiveRemainingSeconds(a, turn)) * speed;
            c["settlement"] = product.LastSettlement;
            c["lastOrder"] = product.AimLastOrder;
            done(c);
        }

        private static bool ChargedQuote(JObject c) =>
            (int?)c["committed"] == 1 && (float)c["spentMetres"] <= (float)c["quote"] + (float)c["residualMetres"] + 0.001f && (float)c["spentMetres"] >= (float)c["quote"] - 0.15f;

        private static bool Exact(JObject c) =>
            c != null && (bool?)c["previewAllowed"] == true && ChargedQuote(c) && (bool?)c["atPoint"] == true && (bool?)c["atHeight"] == true
            && ((string)c["settlement"] ?? "").Contains("outcome=");

        // The movement left on the unit's live turn, in seconds (the kept turn object may have been replaced).
        private static float LiveRemainingSeconds(UnitEntityData unit, TurnController turn)
        {
            TurnController live = CurrentTurn;
            return (live != null && live.Unit == unit ? live : turn).GetRemainingTime();
        }
    }
}
