using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S07 owner review of candidate 2 ("s07-budget", run as "s07-budget-open" with the pilot on and "s07-budget-off-open"
    /// with it off): an order to move and then change height, approved with its displayed total, at 20, 30 and 40 ft
    /// (the unarmoured flyer's speed moved by a test modifier), on one route piece and on several (a natural obstacle route,
    /// searched for), with exactly the total, with a metre to spare and 10 cm short; at 30 ft also with an unrelated 0.2 m
    /// debit during the walk and with a speed change during the walk. Every settlement line (walk, route, Flight's own
    /// charges, the walk's longest tick, the bound, the outcome) is recorded. Pilot dice are fixed to succeed (harness only).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Budget(UnitEntityData a, UnitEntityData b, bool pilot)
        {
            var record = new JObject { ["pilot"] = pilot };
            stages.Add(new JObject { ["label"] = "budget", ["budget"] = record });
            EnsureMoveOrderCounter();
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landBudgetParticipants", () => { LandIfHeld(a, b); product.SetPilot(false); }));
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
            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 8f);
            string setupName = "budget setup: the pilot " + (pilot ? "on" : "off") + ", A unarmoured at 3.0 m on its Red Wings, native turn-based combat on A's turn";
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

            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.PilotEnabled == pilot, record);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            // A natural obstacle route (several pieces), if the area has one near.
            var search = new JObject();
            record["search"] = search;
            Vector3? obstacle = null;
            yield return FindObstacleRoute(a, turn, forward, right, search, p => obstacle = p);
            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f);
            var cases = new JArray();
            record["cases"] = cases;
            bool atHome = true;
            float height = 3f;
            foreach (int feet in new[] { 20, 30, 40 })
            {
                ModifiableValue.Modifier speedMod = feet == 30 ? null : a.Stats.Speed.AddModifier(feet - 30, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
                yield return Seconds(0.3f);
                foreach (string kind in new[] { "exact", "spare", "short", "severalExact" })
                {
                    if (kind == "severalExact" && !obstacle.HasValue) continue;
                    Vector3 target = kind == "severalExact" ? (atHome ? obstacle.Value : home) : (atHome ? away : home);
                    var c = new JObject { ["feet"] = feet, ["kind"] = kind };
                    cases.Add(c);
                    float toHeight = height >= 4f ? 3f : 4f;
                    yield return BudgetOrder(a, turn, target, toHeight > height ? 13f : -13f, kind == "spare" ? 1f : kind == "short" ? -0.1f : 0f, null, c);
                    if ((bool?)c["atPoint"] == true) atHome = !atHome;
                    float? now = product.OwnedAltitude(a);
                    if (now.HasValue) height = now.Value;
                }

                if (speedMod != null) a.Stats.Speed.RemoveModifier(speedMod);
                yield return Seconds(0.3f);
            }

            // At 30 ft: an unrelated debit during the walk, and a speed change during the walk.
            foreach (string kind in new[] { "unrelatedDebit", "speedChange" })
            {
                var c = new JObject { ["feet"] = 30, ["kind"] = kind };
                cases.Add(c);
                float toHeight = height >= 4f ? 3f : 4f;
                yield return BudgetOrder(a, turn, atHome ? away : home, toHeight > height ? 13f : -13f, 1f, kind, c);
                if ((bool?)c["atPoint"] == true) atHome = !atHome;
                float? now = product.OwnedAltitude(a);
                if (now.HasValue) height = now.Value;
            }

            List<JObject> all = cases.OfType<JObject>().ToList();
            Func<JObject, bool> completedWithin = c => (int?)c["committed"] == 1 && (bool?)c["atPoint"] == true && (bool?)c["atHeight"] == true
                && (float)c["spentMetres"] <= (float)c["displayedTotalMetres"] + 0.001f;
            string mode = pilot ? "pilot on" : "pilot off";
            Check("budget exact: at 20, 30 and 40 ft (" + mode + "), an order to move and change height approved with exactly its displayed total completes, endpoint and height, within that total",
                new[] { 20, 30, 40 }.All(f => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "exact" && completedWithin(c))), cases);
            Check("budget spare: with a metre to spare the same orders complete and are charged no more than their displayed total (" + mode + ")",
                new[] { 20, 30, 40 }.All(f => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "spare" && completedWithin(c))), cases);
            Check("budget short: 10 cm short of the displayed total, the order is refused before the click and nothing is spent (" + mode + ")",
                all.Where(c => (string)c["kind"] == "short").All(c => (bool?)c["previewAllowed"] == false && (int?)c["committed"] == 0 && Math.Abs((float)c["spentMetres"]) < 0.001f)
                    && all.Count(c => (string)c["kind"] == "short") == 3, cases);
            Check("budget several pieces: on a natural obstacle route (several straight pieces) the exact orders complete within their totals (" + mode + "; recorded as not found if the area offers no obstacle route)",
                !obstacle.HasValue || all.Where(c => (string)c["kind"] == "severalExact").All(c => completedWithin(c)), new JObject { ["found"] = obstacle.HasValue, ["cases"] = new JArray(all.Where(c => (string)c["kind"] == "severalExact")) });
            JObject debit = all.First(c => (string)c["kind"] == "unrelatedDebit"), speed = all.First(c => (string)c["kind"] == "speedChange");
            Check("budget unrelated and speed: a 0.2 m debit by something else during the walk is never forgiven (not settled: the ordinary rule charges it), and a speed change during the walk is not settled either (" + mode + ")",
                (((string)debit["settlement"] ?? "").Contains("outcome=not settled: the walk was charged more") || ((string)debit["settlement"] ?? "").Contains("outcome=not settled: movement was spent on something else"))
                    && ((string)speed["settlement"] ?? "").Contains("outcome=not settled: the speed changed"), new JArray(debit, speed));
        }

        /// <summary>One order to move and change height, its budget set to its displayed total plus <paramref name="spare"/>.</summary>
        private IEnumerator BudgetOrder(UnitEntityData a, TurnController turn, Vector3 point, float pixels, float spare, string during, JObject c)
        {
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            float from = product.OwnedAltitude(a) ?? 0f;
            yield return AimTo(a, point, pixels, c, "probe");
            float total = product.AimCostMetres ?? 0f;
            float target = product.AimTarget ?? from;
            SetRemainingMetres(a, turn, total + spare + 0.0002f);
            yield return Frames(6);
            c["label"] = product.AimLabel;
            c["previewAllowed"] = product.AimAllowed;
            c["displayedTotalMetres"] = total;
            c["routePieces"] = Math.Max(1, product.AimRouteLinePoints - 1);
            float speed = a.CurrentSpeedMps;
            c["speedMps"] = speed;
            float before = turn.GetRemainingTime();
            int settlements = product.Settlements;
            Vector3 start = a.Position;
            yield return CommitAim(a, point, pixels, c);
            c["committed"] = (int?)c["commit"]["committed"];
            ModifiableValue.Modifier speedMod = null;
            if (during != null && (int)c["committed"] == 1)
            {
                for (float w = 0f; w < 3f && (a.Position - start).To2D().magnitude < 0.8f; w += 0.02f) yield return null;
                if (during == "unrelatedDebit")
                {
                    a.CombatState.Cooldown.MoveAction += 0.2f / Math.Max(0.01f, speed);
                    turn.ActionsStates.UpdateMoveDistance();
                }
                else speedMod = a.Stats.Speed.AddModifier(5, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
            }

            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(0.7f);
            if (speedMod != null) a.Stats.Speed.RemoveModifier(speedMod);
            c["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            c["settlement"] = product.Settlements > settlements ? product.LastSettlement : null;
            c["lastOrder"] = product.AimLastOrder;
            JObject arrival = Arrival(a, point, target);
            c["atPoint"] = arrival["atPoint"];
            c["atHeight"] = arrival["atHeight"];
            if ((int?)c["committed"] == 1 && !(bool)arrival["atHeight"] && product.OwnedAltitude(a).HasValue)
            {
                SetRemainingMetres(a, turn, 12f);
                c["correction"] = product.TrySetAltitude(a, target);
                yield return Seconds(0.7f);
            }

            if ((int?)c["committed"] != 1) yield return ReleaseAim();
        }
    }
}
