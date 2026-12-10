using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-C native regression ("s06-exact-budget", run as "s06-exact-budget-open"; owner review of Sprint 06): a combined
    /// order approved with exactly its displayed total must complete within that total, or be refused before it starts;
    /// it must never walk and then lose its height change. In native turn-based combat on A's turn, each order is a
    /// straight 3 m route with a 1 m height change, aimed and committed by the injected gesture, with the turn's movement
    /// set to the order's own displayed total (to 0.2 mm, by the engine's movement cooldown, test setup).
    /// <list type="bullet">
    /// <item>Three orders as they come: whatever the native walk is charged, the order arrives at its point and height
    /// and the turn is charged no more than the displayed total.</item>
    /// <item>Four orders whose walk is made to cost more than the previewed route: a test component (first among the
    /// frame's updates) sets the turn's movement left to "total less route less 5 mm" on every frame from the moment the
    /// flyer is within 0.3 m of its point, so that at the arrival the walk has been charged between 5 mm and about 40 mm
    /// more than the route (the last frame's own movement is charged after the component runs). Each must complete,
    /// settled against its approval, with the turn charged exactly the displayed total.</item>
    /// <item>One order whose walk is charged 10 cm or more over its route: beyond the bound an approved order allows for,
    /// the height change is refused with that reason and nothing else changes.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator ExactBudget(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "exact-budget", ["exactBudget"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landExactBudgetParticipants", () => LandIfHeld(a, b)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            int injectedBefore = product.AimInjectedFrames, gameFramesBefore = product.AimGameFrames;

            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 5f);
            const string setupName = "exact budget setup: native turn-based combat on A's turn, A at 3.0 m on its Wings";
            if (enemy == null || takeoff == null || !takeoff.Accepted || !ClimbedToStageAltitude(setup))
            {
                Check(setupName, false, setup);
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
            for (int round = 0; round < 3 && turn?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, turn, t => seen = t);
                if (seen != null) turn = seen;
            }

            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady, setup);
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            var holder = new GameObject("FlightHarnessWalkCharge");
            var charge = holder.AddComponent<WalkCharge>();
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeWalkCharge", () => { if (holder != null) UnityEngine.Object.Destroy(holder); }));
            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f);
            var orders = new JArray();
            record["orders"] = orders;
            // The walk as it comes (3), then charged 5 mm or more over the route (4), then far over it (1). The height
            // change alternates up and down between 3 m and 4 m, the point between the two ends of the 3 m line.
            float?[] over = { null, null, null, 0.005f, 0.005f, 0.005f, 0.005f, 0.10f };
            for (int i = 0; i < over.Length; i++)
            {
                if (!ReferenceEquals(Game.Instance.TurnBasedCombatController?.CurrentTurn, turn)) break;
                Vector3 point = i % 2 == 0 ? away : home;
                float height = i % 2 == 0 ? 4f : 3f;
                var order = new JObject { ["index"] = i, ["forcedOverRouteMetres"] = over[i], ["toHeight"] = height };
                orders.Add(order);
                yield return OneExactOrder(a, turn, point, height, over[i], charge, order);
                // A comfortable budget between orders (test setup): nothing rides on what the last one left.
                SetRemainingMetres(a, turn, 9f);
                yield return Seconds(0.5f);
                if (!(bool)order["atHeightBefore"]) break;
            }

            List<JObject> all = orders.OfType<JObject>().ToList();
            List<JObject> natural = all.Where(o => o["forcedOverRouteMetres"].Type == JTokenType.Null).ToList();
            List<JObject> forced = all.Where(o => o["forcedOverRouteMetres"].Type != JTokenType.Null && (float)o["forcedOverRouteMetres"] < 0.05f).ToList();
            List<JObject> beyond = all.Where(o => o["forcedOverRouteMetres"].Type != JTokenType.Null && (float)o["forcedOverRouteMetres"] >= 0.05f).ToList();
            Func<JObject, bool> approvedExactly = o => (bool?)o["previewAllowed"] == true && (int?)o["committed"] == 1 && Math.Abs((float)o["remainingAtClickMetres"] - (float)o["displayedTotalMetres"]) <= 0.001f;
            Func<JObject, bool> completed = o => (bool?)o["atPoint"] == true && (bool?)o["atHeight"] == true && (float)o["spentMetres"] <= (float)o["displayedTotalMetres"] + 0.001f;
            Check("exact budget: with exactly the displayed total left, three orders (a 3 m route and a 1 m height change) each arrived at the point and at the height, and the turn was charged no more than the displayed total",
                natural.Count == 3 && natural.All(o => approvedExactly(o) && completed(o) && (float)o["spentMetres"] >= (float)o["displayedTotalMetres"] - 0.25f), new JArray(natural));
            Check("exact budget: with exactly the displayed total left and the native walk charged more than the previewed route (5 mm to 45 mm, a test debit as the flyer reaches its point), four orders each completed their height change, settled against the approval, and the turn was charged exactly the displayed total, never more",
                forced.Count == 4 && forced.All(o => approvedExactly(o) && completed(o) && (int?)o["settlements"] == 1 && ((string)o["settlement"] ?? "").Contains("outcome=settled")
                    && (float)o["walkOverRouteMetres"] >= 0.004f && (float)o["walkOverRouteMetres"] <= 0.045f && (float)o["forgivenMetres"] > 0f
                    && Math.Abs((float)o["spentMetres"] - (float)o["displayedTotalMetres"]) <= 0.001f), new JArray(forced));
            Check("exact budget: a walk charged more than 5 cm over its previewed route is not the approved order: its height change was refused with that reason, the height and the movement left unchanged by the refusal",
                beyond.Count == 1 && beyond.All(o => approvedExactly(o) && (bool?)o["atPoint"] == true && (bool?)o["atHeight"] == false && (bool?)o["heightUnchanged"] == true
                    && ((string)o["settlement"] ?? "").Contains("outcome=refused") && ((string)o["lastOrder"] ?? "").Contains("more than its previewed route")
                    && (float)o["walkOverRouteMetres"] > 0.05f), new JArray(beyond));
            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            Check("exact budget: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        /// <summary>One order approved with exactly its displayed total, flown, and measured.</summary>
        private IEnumerator OneExactOrder(UnitEntityData a, TurnController turn, Vector3 point, float height, float? overRoute, WalkCharge charge, JObject order)
        {
            float speed = a.CurrentSpeedMps;
            float from = product.OwnedAltitude(a) ?? 0f;
            order["atHeightBefore"] = ReachedStep(a, height > from ? height - 1f : height + 1f);
            float pixels = height > from ? 13f : -13f;
            SetRemainingMetres(a, turn, 9f);
            yield return AimTo(a, point, pixels, order, "probe");
            float route = (float?)order["probe"]["routeMetres"] ?? 0f, total = (float?)order["probe"]["costMetres"] ?? 0f;
            yield return ReleaseAim();
            // Exactly the displayed total (0.2 mm over, for the float arithmetic of the engine's cooldown), then the same aim again.
            SetRemainingMetres(a, turn, total + 0.0002f);
            yield return AimTo(a, point, pixels, order);
            order["routeMetres"] = route;
            order["displayedTotalMetres"] = total;
            order["previewAllowed"] = (bool?)order["preview"]["allowed"];
            order["label"] = (string)order["preview"]["label"];
            order["remainingAtClickMetres"] = turn.GetRemainingTime() * speed;
            float before = turn.GetRemainingTime();
            int settlementsBefore = product.Settlements;
            if (overRoute.HasValue) charge.Arm(a, turn, point, total - route - overRoute.Value);
            yield return CommitAim(a, point, pixels, order);
            order["committed"] = (int?)order["commit"]["committed"];
            float lowestRemainingBeforeArrival = float.MaxValue;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f)
            {
                yield return Seconds(0.02f);
            }

            float walkedAtSettlement = float.NaN;
            charge.Disarm();
            yield return Seconds(0.7f);
            string settlement = product.Settlements > settlementsBefore ? product.LastSettlement : null;
            order["settlements"] = product.Settlements - settlementsBefore;
            order["settlement"] = settlement;
            if (settlement != null)
            {
                walkedAtSettlement = Field(settlement, "walked=");
                order["walkOverRouteMetres"] = walkedAtSettlement - route;
                order["forgivenMetres"] = Field(settlement, "forgivenSeconds=") * speed;
            }

            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["remainingAfterMetres"] = turn.GetRemainingTime() * speed;
            order["lastOrder"] = product.AimLastOrder;
            JObject arrival = Arrival(a, point, height);
            order["atPoint"] = arrival["atPoint"];
            order["atHeight"] = arrival["atHeight"];
            order["heightUnchanged"] = product.OwnedAltitude(a) == from;
            order["forcedSets"] = charge.Sets;
            order["lowestUsed"] = lowestRemainingBeforeArrival == float.MaxValue ? (float?)null : lowestRemainingBeforeArrival;
            // A refused height change leaves A at the old height: bring it to the height the next order starts from (free of
            // the rule under test: an ordinary altitude change with a comfortable budget).
            if (!(bool)arrival["atHeight"] && product.OwnedAltitude(a).HasValue)
            {
                SetRemainingMetres(a, turn, 9f);
                order["correction"] = product.TrySetAltitude(a, height);
                yield return Seconds(0.7f);
            }
        }

        private static float Field(string text, string key)
        {
            int at = text.IndexOf(key, StringComparison.Ordinal);
            if (at < 0) return float.NaN;
            int stop = text.IndexOf(' ', at);
            string value = stop < 0 ? text.Substring(at + key.Length) : text.Substring(at + key.Length, stop - at - key.Length);
            return float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed) ? parsed : float.NaN;
        }

        /// <summary>
        /// Test only: makes the native walk cost more than its previewed route. First among the frame's updates (before
        /// Flight's own tick), and on every frame from the moment the flyer is within 0.3 m of its point, it sets the turn's
        /// movement left to a fixed amount through the engine's movement cooldown. The frame's own movement is charged by
        /// the engine afterwards, so at the arrival the walk has been charged at least that much.
        /// </summary>
        [DefaultExecutionOrder(-10000)]
        private sealed class WalkCharge : MonoBehaviour
        {
            private UnitEntityData unit;
            private TurnController turn;
            private Vector3 point;
            private float remainingMetres;
            private bool armed;

            public int Sets { get; private set; }

            public void Arm(UnitEntityData flyer, TurnController current, Vector3 destination, float leaveMetres)
            {
                unit = flyer;
                turn = current;
                point = destination;
                remainingMetres = leaveMetres;
                Sets = 0;
                armed = true;
            }

            public void Disarm() => armed = false;

            private void Update()
            {
                if (!armed || unit == null || turn == null) return;
                if (!ReferenceEquals(Game.Instance.TurnBasedCombatController?.CurrentTurn, turn)) return;
                if ((unit.Position - point).To2D().magnitude > 0.3f) return;
                // Only ever downwards: the walk is made to cost more, never less.
                if (turn.GetRemainingTime() * unit.CurrentSpeedMps <= remainingMetres) return;
                SetRemainingMetres(unit, turn, remainingMetres);
                Sets++;
            }
        }
    }
}
