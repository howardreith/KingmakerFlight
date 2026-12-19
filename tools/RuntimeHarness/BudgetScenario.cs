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
    /// S07 owner review of candidate 2, narrowed by the review of candidate 3 ("s07-budget", run as "s07-budget-open" with
    /// the pilot on and "s07-budget-off-open" with it off): from one home point at 3.0 m heading forward every time, an
    /// order to walk and then climb 1 m, approved with its displayed total, at 20, 30 and 40 ft (the unarmoured flyer's
    /// speed moved by a test modifier, and measured), on one route piece (3 m) and on several (a natural obstacle route,
    /// searched for; unobserved if none), with exactly the total, with a metre to spare and (one piece) 10 cm short; at
    /// 30 ft also with an unrelated 0.2 m debit during the walk and with a speed change during the walk. Every order's account
    /// (Sprint 08: walked, route, base, extra, Flight's extra and bend charges, progress, residual, outcome) is recorded. Pilot dice are fixed to succeed (harness only).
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

            // A natural obstacle route (several pieces), searched for from the home point every case starts at.
            var search = new JObject();
            record["search"] = search;
            Vector3? obstacle = null;
            yield return FindObstacleRoute(a, turn, forward, right, search, p => obstacle = p);
            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f), hop = Node(GroundOf(a) + forward * 1f);
            record["home"] = new JArray(home.x, home.z);
            var cases = new JArray();
            record["cases"] = cases;
            // Every case starts at the home point, at 3.0 m, heading forward (owner review of candidate 3): the flyer is put
            // back there between cases (test setup: placed, its height set by the ordinary command, and with the pilot on its
            // heading set by a short straight hop forward when the last case did not end flying forward).
            bool headingForward = true;
            foreach (int feet in new[] { 20, 30, 40 })
            {
                ModifiableValue.Modifier speedMod = feet == 30 ? null : a.Stats.Speed.AddModifier(feet - 30, null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
                yield return Seconds(0.3f);
                foreach (string kind in new[] { "exact", "spare", "short", "severalExact", "severalSpare" })
                {
                    bool several = kind.StartsWith("several", StringComparison.Ordinal);
                    var c = new JObject { ["feet"] = feet, ["kind"] = kind };
                    cases.Add(c);
                    if (several && !obstacle.HasValue)
                    {
                        c["observed"] = false;
                        c["why"] = "no obstacle route found near the home point";
                        continue;
                    }

                    float spare = kind.EndsWith("pare", StringComparison.Ordinal) ? 1f : kind == "short" ? -0.1f : 0f;
                    yield return BudgetCase(a, home, hop, pilot && !headingForward, several ? obstacle.Value : away, spare, null, c);
                    headingForward = !several || (int?)c["committed"] != 1;
                }

                if (speedMod != null) a.Stats.Speed.RemoveModifier(speedMod);
                yield return Seconds(0.3f);
            }

            // At 30 ft, one piece with a metre to spare: an unrelated debit during the walk, and a speed change during it.
            foreach (string kind in new[] { "unrelatedDebit", "speedChange" })
            {
                var c = new JObject { ["feet"] = 30, ["kind"] = kind };
                cases.Add(c);
                yield return BudgetCase(a, home, hop, pilot && !headingForward, away, 1f, kind, c);
                headingForward = true;
            }

            List<JObject> all = cases.OfType<JObject>().ToList();
            // What every row measured: its speed, start (home, 3.0 m), movement available at confirmation (its displayed
            // total plus the case's spare), pieces and rise, then endpoint, height, commit count and a
            // spend between the walk's allowance below and the displayed total above.
            Func<JObject, int, bool, bool> shape = (c, feet, several) => (bool?)c["observed"] == true
                && Math.Abs((float)c["speedMps"] / 0.1016f - feet) < 0.5f && Math.Abs((float)c["startHeight"] - 3f) < 0.02f && (float)c["startFromHome"] < 0.05f
                && Math.Abs((float)c["availableBeforeConfirmMetres"] - ((float)c["displayedTotalMetres"] + (float)c["spareMetres"])) < 0.005f
                && (float)c["rise"] > 0.9f && (float)c["rise"] < 1.1f && (several ? (int)c["routePieces"] >= 2 : (int)c["routePieces"] == 1);
            Func<JObject, bool> completedWithin = c => (int?)c["committed"] == 1 && (bool?)c["atPoint"] == true && (bool?)c["atHeight"] == true
                && (float)c["spentMetres"] <= (float)c["displayedTotalMetres"] + 0.001f && (float)c["spentMetres"] >= (float)c["displayedTotalMetres"] - 0.15f;
            Func<int, string, bool, bool> row = (feet, kind, several) => all.Any(c => (int)c["feet"] == feet && (string)c["kind"] == kind && shape(c, feet, several) && completedWithin(c));
            var coverage = new JObject();
            foreach (JObject c in all) coverage[c["feet"] + " ft " + c["kind"]] = (bool?)c["observed"] == true ? "observed" : "unobserved: " + c["why"];
            record["coverage"] = coverage;
            string mode = pilot ? "pilot on" : "pilot off";
            Check("budget exact: at 20, 30 and 40 ft by measured speed (" + mode + "), a one-piece 3 m walk with a 1 m climb from 3.0 m, approved with exactly its displayed total, completes at its endpoint and height, one order committed, spending no more than that total and no less than 15 cm under it",
                new[] { 20, 30, 40 }.All(f => row(f, "exact", false)), cases);
            Check("budget spare: with a metre to spare the same one-piece orders complete and are charged their displayed total, within the same bounds (" + mode + ")",
                new[] { 20, 30, 40 }.All(f => row(f, "spare", false)), cases);
            Check("budget short: 10 cm short of the displayed total, the same one-piece order is refused before the click and nothing is spent, at 20, 30 and 40 ft by measured speed (" + mode + ")",
                new[] { 20, 30, 40 }.All(f => all.Any(c => (int)c["feet"] == f && (string)c["kind"] == "short" && shape(c, f, false) && (bool?)c["previewAllowed"] == false
                    && (int?)c["committed"] == 0 && Math.Abs((float)c["spentMetres"]) < 0.001f)), cases);
            Check("budget several pieces: on a natural obstacle route measured at two or more pieces, a climb of 1 m from 3.0 m with exactly its total and with a metre to spare completes within the same bounds at 20, 30 and 40 ft (" + mode + "; fails, as unobserved, when no obstacle route is found)",
                obstacle.HasValue && new[] { 20, 30, 40 }.All(f => row(f, "severalExact", true) && row(f, "severalSpare", true)),
                new JObject { ["found"] = obstacle.HasValue, ["cases"] = new JArray(all.Where(c => ((string)c["kind"]).StartsWith("several", StringComparison.Ordinal))) });
            JObject debit = all.First(c => (string)c["kind"] == "unrelatedDebit"), speed = all.First(c => (string)c["kind"] == "speedChange");
            // Sprint 08 (revised expectations): the order's extra is charged as it is earned against the walk's own movement
            // time, so a debit by something else is never part of the walk and never absorbed (charged on top of the total);
            // a speed change ends the reconciling (the extra is then charged in proportion to the progress).
            Check("budget unrelated and speed: at 30 ft on one piece, a 0.2 m debit by something else during the walk is never forgiven (charged beyond the total) and a speed change during the walk ends the reconciling; both arrive (" + mode + ")",
                shape(debit, 30, false) && (int?)debit["committed"] == 1 && (bool?)debit["atPoint"] == true
                    && ((string)debit["settlement"] ?? "").Contains("outcome=") && (float)debit["spentMetres"] > (float)debit["displayedTotalMetres"] + 0.1f
                    && shape(speed, 30, false) && (int?)speed["committed"] == 1 && (bool?)speed["atPoint"] == true && (bool?)speed["atHeight"] == true
                    && ((string)speed["settlement"] ?? "").Contains("outcome=the speed changed"), new JArray(debit, speed));
        }

        // Spending an exact budget can end A's turn. Each independent case starts on A's acting turn.
        private IEnumerator BudgetCase(UnitEntityData a, Vector3 home, Vector3 hop, bool resetHeading, Vector3 point, float spare, string during, JObject c)
        {
            TurnController turn = null;
            yield return FlyerTurn(a, null, t => turn = t);
            c["observed"] = false;
            if (turn == null || !ReferenceEquals(turn, CurrentTurn) || turn.Unit != a)
            {
                c["why"] = "no acting turn of the flyer for this case";
                yield break;
            }

            Select(a);
            yield return BudgetStart(a, turn, home, hop, resetHeading, c);
            yield return BudgetOrder(a, turn, point, 13f, spare, during, c);
        }

        /// <summary>
        /// Puts the flyer back at the home point at 3.0 m before a case (test setup), first flying a short straight hop forward
        /// when its heading must be reset; records where and how high the case starts.
        /// </summary>
        private IEnumerator BudgetStart(UnitEntityData a, TurnController turn, Vector3 home, Vector3 hop, bool resetHeading, JObject c)
        {
            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.2f);
            if (resetHeading)
            {
                var h = new JObject();
                c["headingHop"] = h;
                a.Position = new Vector3(home.x, a.Position.y, home.z);
                yield return Seconds(0.3f);
                yield return AimTo(a, hop, 0f, h, "probe");
                yield return CommitAim(a, hop, 0f, h);
                for (float w = 0f; w < 6f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
                yield return Seconds(0.5f);
                SetRemainingMetres(a, turn, 12f);
            }

            a.Position = new Vector3(home.x, a.Position.y, home.z);
            yield return Seconds(0.3f);
            float? now = product.OwnedAltitude(a);
            if (now.HasValue && Math.Abs(now.Value - 3f) > 0.01f)
            {
                c["heightReset"] = product.TrySetAltitude(a, 3f) ?? "ok";
                yield return Seconds(1.2f);
            }

            SetRemainingMetres(a, turn, 12f);
            yield return Seconds(0.3f);
            c["startHeight"] = product.OwnedAltitude(a) ?? 0f;
            c["startFromHome"] = (a.Position - home).To2D().magnitude;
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
            c["rise"] = target - from;
            SetRemainingMetres(a, turn, total + spare + 0.0002f);
            yield return Frames(6);
            c["label"] = product.AimLabel;
            c["previewAllowed"] = product.AimAllowed;
            c["displayedTotalMetres"] = total;
            c["routePieces"] = Math.Max(1, product.AimRouteLinePoints - 1);
            float speed = a.CurrentSpeedMps;
            c["speedMps"] = speed;
            c["speedStat"] = a.Stats.Speed.ModifiedValue;
            // An unexpected speed (not the case's own feet) is explained by what the flyer carries then.
            if (Math.Abs(speed / 0.1016f - (int)c["feet"]) >= 0.5f)
            {
                c["buffsAtUnexpectedSpeed"] = new JArray(a.Buffs.Enumerable.Select(bf => (object)(bf.Blueprint?.name ?? "?")).ToArray());
                // The weather named first when it is the cause (it should have been cleared at the open area's setup).
                c["environmentalBuffsAtUnexpectedSpeed"] = EnvironmentalBuffs(a);
            }
            if (!ReferenceEquals(turn, CurrentTurn) || turn.Unit != a)
            {
                c["why"] = "the flyer's acting turn changed before confirmation";
                yield return ReleaseAim();
                yield break;
            }

            c["observed"] = true;
            float before = turn.GetRemainingTime();
            // The movement actually available as the order is confirmed: its displayed total plus the case's spare.
            c["spareMetres"] = spare;
            c["availableBeforeConfirmMetres"] = before * speed;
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
