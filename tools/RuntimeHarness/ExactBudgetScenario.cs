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
    /// straight route of about 3 m with a 1 m height change, aimed and committed by the injected gesture, with the turn's
    /// movement set to the order's own displayed total (to 0.2 mm, by the engine's movement cooldown, test setup).
    /// <list type="bullet">
    /// <item>Three orders as they come: whatever the native walk is charged (in this area it stops short and is charged
    /// less than the previewed route), the order arrives at its point and height and the turn is charged no more than
    /// the displayed total.</item>
    /// <item>Four orders whose walk is made to have cost more than the previewed route, by 5 mm, 7.4 mm (the excess
    /// measured in run 20261210T025517Z), 30 mm and 49 mm: the walk is the game's own; halfway along it the test spends the
    /// turn's movement by the excess and grows the engine's movement time by the same (test instrumentation), as such a
    /// walk would leave them. Sprint 08: the order is one continuous flight whose extra is charged as it is earned, so each
    /// overrun is absorbed by a smaller extra charge and the turn is charged exactly the displayed total.</item>
    /// <item>One order whose walk is made to have cost the order's whole extra and 5 cm more: Flight charges no extra, the
    /// 5 cm are the order's residual (recorded with its account, never waived from anything else), and the flight still
    /// reaches its point and height.</item>
    /// <item>One order during which the game's own click prediction is run on the flyer, as the turn-based controller
    /// runs it whenever the acting character is idle and the pointer has moved: a temporary command list is put in the
    /// flyer's place and interrupted, then the real one is put back (UnitCommands.Temporary, the game's own class, made
    /// and disposed by the harness while the flyer is on its way). Run 20261210T164909Z showed what that did between two
    /// segments of a route: Flight took it for the player's Stop, the move was made and the climb was not. The order
    /// must now complete, with the call recorded as not the flyer's own.</item>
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

            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f);
            var orders = new JArray();
            record["orders"] = orders;
            // Sprint 08 (revised): the order is one continuous flight whose extra is charged as it is earned. The walk as it
            // comes (3), then made to have cost more than the route (4: 5, 7.4, 30 and 49 mm, absorbed by the extra), then
            // more than the whole extra (1: the extra and 5 cm more, the order's residual). The height change alternates up
            // and down between 3 m and 4 m, the point between the two ends of the line.
            float?[] over = { null, null, null, null, 0.005f, 0.0074f, 0.03f, 0.049f, float.NaN };
            const int predictionOrder = 3; // the fourth order as it comes, with the game's click prediction run on the way
            for (int i = 0; i < over.Length; i++)
            {
                if (!ReferenceEquals(Game.Instance.TurnBasedCombatController?.CurrentTurn, turn)) break;
                Vector3 point = i % 2 == 0 ? away : home;
                float height = i % 2 == 0 ? 4f : 3f;
                var order = new JObject { ["index"] = i, ["forcedOverRouteMetres"] = over[i], ["toHeight"] = height, ["prediction"] = i == predictionOrder };
                orders.Add(order);
                yield return OneExactOrder(a, turn, point, height, over[i], order, i == predictionOrder);
                // A comfortable budget between orders (test setup): nothing rides on what the last one left.
                SetRemainingMetres(a, turn, 9f);
                yield return Seconds(0.5f);
                if (!(bool)order["atHeightBefore"]) break;
            }

            List<JObject> all = orders.OfType<JObject>().ToList();
            List<JObject> natural = all.Where(o => o["forcedOverRouteMetres"].Type == JTokenType.Null && !(bool)o["prediction"]).ToList();
            List<JObject> predicted = all.Where(o => (bool)o["prediction"]).ToList();
            List<JObject> forced = all.Where(o => o["forcedOverRouteMetres"].Type != JTokenType.Null && (bool?)o["beyondTheBound"] != true).ToList();
            List<JObject> beyond = all.Where(o => (bool?)o["beyondTheBound"] == true).ToList();
            // Approved with exactly its displayed total: the aim that was clicked showed this route and this total with the
            // turn holding just that, and the approval the arrival was settled against is for the same route and total.
            Func<JObject, bool> approvedExactly = o => (bool?)o["previewAllowed"] == true && (bool?)o["sameAimAsMeasured"] == true && (int?)o["committed"] == 1
                && Math.Abs((float)o["remainingAtClickMetres"] - (float)o["displayedTotalMetres"]) <= 0.001f
                && o["settledTotalMetres"] != null && Math.Abs((float)o["settledTotalMetres"] - (float)o["displayedTotalMetres"]) <= 0.001f
                && Math.Abs((float)o["settledRouteMetres"] - (float)o["routeMetres"]) <= 0.001f;
            Func<JObject, bool> completed = o => (bool?)o["atPoint"] == true && (bool?)o["atHeight"] == true && (float)o["spentMetres"] <= (float)o["displayedTotalMetres"] + 0.001f;
            Check("exact budget: with exactly the displayed total left, three orders (a route of about 3 m and a 1 m height change) each arrived at the point and at the height, and the turn was charged the height change and the walk, no more than the displayed total",
                natural.Count == 3 && natural.All(o => approvedExactly(o) && completed(o) && (int?)o["settlements"] == 1 && (float)o["spentMetres"] > 1f), new JArray(natural));
            // Sprint 08 (revised expectations): the overrun is forced halfway along the walk, and the continuous order's extra
            // charged as it is earned absorbs it; more than the whole extra is the order's residual, recorded, never waived.
            Check("exact budget: with exactly the displayed total left and the native walk charged more than the previewed route (by 5 mm, 7.4 mm, 30 mm and 49 mm halfway along it: the turn's movement and the engine's movement time as such a walk would leave them), four continuous orders each reached their point and height, the overrun absorbed by the extra charged as it was earned, and the turn was charged exactly the displayed total, never more",
                // Native run 20261213T103116Z: the natural walk here ends 2-4 cm short of the route, so a small forced excess
                // can leave the walk under the route; whatever of it is over the route is absorbed, the turn is never charged
                // more than the total, and the larger excesses cost exactly the total.
                forced.Count == 4 && forced.All(o => approvedExactly(o) && completed(o) && (int?)o["settlements"] == 1 && (int?)o["forcedSets"] == 1
                    && ((string)o["settlement"] ?? "").EndsWith("outcome=reconciled", StringComparison.Ordinal)
                    && (float)o["absorbedMetres"] >= Math.Max(0f, (float)o["walkOverRouteMetres"]) - 0.002f)
                    && forced.Where(o => (float)o["forcedOverRouteMetres"] >= 0.03f).All(o => (float)o["walkOverRouteMetres"] > 0f
                        && Math.Abs((float)o["spentMetres"] - (float)o["displayedTotalMetres"]) <= 0.001f), new JArray(forced));
            // Native run 20261213T071730Z: with exactly the total left, the engine itself stops the turn's movement at zero, so
            // the walk cannot be charged beyond the turn's movement; Flight must charge no more of the extra once the overrun
            // came, and the account must be recorded.
            Check("exact budget: a walk charged more than the bound the order can absorb (the extra still to charge, and 5 cm more) gets no more extra from Flight; with exactly its total left the engine stops the turn's movement at zero, so the turn is charged no more than that total, the order's account is recorded, and the flight still reached its point and height",
                beyond.Count == 1 && beyond.All(o => approvedExactly(o) && (bool?)o["atPoint"] == true && (bool?)o["atHeight"] == true && (int?)o["forcedSets"] == 1
                    && ((string)o["settlement"] ?? "").Contains("outcome=") && (float)o["chargedMetres"] - ((float?)o["chargedAtForce"] ?? 9f) < 0.01f
                    && (float)o["spentMetres"] <= (float)o["displayedTotalMetres"] + 0.001f), new JArray(beyond));
            Check("exact budget: the game's own click prediction run on the flyer during an order (a temporary command list put in its place and interrupted, as the turn-based controller does when the acting character is idle) ended nothing: the order arrived at its point and height within its total, and Flight recorded the calls as not the flyer's own",
                predicted.Count == 1 && predicted.All(o => approvedExactly(o) && completed(o) && (int?)o["settlements"] == 1 && (int?)o["superseded"] == 0
                    && (bool?)o["predictionRun"] == true && (bool?)o["predictionWhileOrderRunning"] == true && (bool?)o["commandsRestored"] == true && (int?)o["foreignListCalls"] >= 1), new JArray(predicted));
            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            Check("exact budget: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        /// <summary>One order approved with exactly its displayed total, flown, and measured.</summary>
        private IEnumerator OneExactOrder(UnitEntityData a, TurnController turn, Vector3 point, float height, float? overRoute, JObject order, bool prediction = false)
        {
            float speed = a.CurrentSpeedMps;
            float from = product.OwnedAltitude(a) ?? 0f;
            order["atHeightBefore"] = ReachedStep(a, height > from ? height - 1f : height + 1f);
            float pixels = height > from ? 13f : -13f;
            SetRemainingMetres(a, turn, 9f);
            yield return AimTo(a, point, pixels, order, "probe");
            float route = (float?)order["probe"]["routeMetres"] ?? 0f, total = (float?)order["probe"]["costMetres"] ?? 0f;
            // Exactly the displayed total (0.2 mm over, for the float arithmetic of the engine's cooldown), given while
            // the same aim is still held: the route the click approves is the one this aim shows. (A second aim at the
            // same point can find a route some 14 cm longer or shorter: run 20261210T160858Z, where the total taken from a
            // first aim was not the total of the aim that was clicked.) The held aim is read again with the turn so set.
            SetRemainingMetres(a, turn, total + 0.0002f);
            yield return Frames(6);
            order["preview"] = new JObject
            {
                ["active"] = product.AimActive, ["routeMetres"] = product.AimRouteMetres, ["costMetres"] = product.AimCostMetres, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel,
            };
            order["sameAimAsMeasured"] = product.AimActive && product.AimRouteMetres.HasValue && Math.Abs(product.AimRouteMetres.Value - route) < 0.0001f
                && product.AimCostMetres.HasValue && Math.Abs(product.AimCostMetres.Value - total) < 0.0001f;
            // The straight pieces of the route the aim shows (in turn-based combat its line is drawn point for point).
            int pieces = Math.Max(1, product.AimRouteLinePoints - 1);
            order["routePieces"] = pieces;
            if (overRoute.HasValue && float.IsNaN(overRoute.Value))
            {
                overRoute = Math.Max(0f, total - route) + 0.05f;
                order["forcedOverRouteMetres"] = overRoute;
                order["beyondTheBound"] = true;
            }

            order["routeMetres"] = route;
            order["displayedTotalMetres"] = total;
            order["previewAllowed"] = (bool?)order["preview"]["allowed"];
            order["label"] = (string)order["preview"]["label"];
            order["remainingAtClickMetres"] = turn.GetRemainingTime() * speed;
            float before = turn.GetRemainingTime();
            int settlementsBefore = product.Settlements;
            int supersededBefore = product.AimOrdersSuperseded;
            int foreignBefore = product.AimForeignListCalls;
            Vector3 startedFrom = a.Position;
            yield return CommitAim(a, point, pixels, order);
            order["committed"] = (int?)order["commit"]["committed"];
            if (prediction)
            {
                // On its way (a metre from where it started, or a second at most), the game's own prediction context.
                for (float w = 0f; w < 1f && (a.Position - startedFrom).To2D().magnitude < 1f; w += Time.unscaledDeltaTime) yield return null;
                order["predictionWhileOrderRunning"] = product.AimDescentPending;
                order["predictionAtMetres"] = (a.Position - startedFrom).To2D().magnitude;
                Kingmaker.UnitLogic.Commands.UnitCommands real = a.Commands;
                try
                {
                    Type temporary = typeof(Kingmaker.UnitLogic.Commands.UnitCommands).GetNestedType("Temporary", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    System.Reflection.ConstructorInfo make = temporary?.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                        .FirstOrDefault(x => x.GetParameters().Length == 2);
                    order["predictionContextFound"] = make != null;
                    if (make != null)
                    {
                        object context = make.Invoke(new object[] { null, a });
                        order["temporaryListInPlace"] = !ReferenceEquals(a.Commands, real);
                        ((IDisposable)context).Dispose();
                        order["predictionRun"] = true;
                    }
                }
                catch (Exception exception)
                {
                    order["predictionError"] = (exception.InnerException ?? exception).GetType().Name + ": " + (exception.InnerException ?? exception).Message;
                }

                order["commandsRestored"] = ReferenceEquals(a.Commands, real);
            }

            // The forced overrun, halfway along the walk (test instrumentation): the turn's movement is spent and the engine's
            // own movement time grown by the excess, as a walk that cost that much more would leave them.
            bool forced = false;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += Time.unscaledDeltaTime)
            {
                yield return null;
                if (overRoute.HasValue && !forced && (a.Position - startedFrom).To2D().magnitude >= route * 0.5f && product.AimDescentPending)
                {
                    forced = true;
                    order["forcedAtMetres"] = (a.Position - startedFrom).To2D().magnitude;
                    // Beyond what the order can still absorb (independent review): the extra not yet charged at this point,
                    // read from the order's own account, and 5 cm more.
                    if ((bool?)order["beyondTheBound"] == true)
                    {
                        string state = product.AimGlideChargeState ?? "";
                        float extra = Field(state, "extra="), charged = Field(state, "charged=");
                        order["chargedAtForce"] = charged;
                        if (!float.IsNaN(extra) && !float.IsNaN(charged)) overRoute = Math.Max(0f, extra - charged) + 0.05f;
                        order["forcedOverRouteMetres"] = overRoute;
                    }

                    order["forcedSets"] = WalkOverrun(a, turn, overRoute.Value) ? 1 : 0;
                }
            }

            float walkedAtSettlement = float.NaN;
            yield return Seconds(0.7f);
            string settlement = product.Settlements > settlementsBefore ? product.LastSettlement : null;
            order["settlements"] = product.Settlements - settlementsBefore;
            order["settlement"] = settlement;
            if (settlement != null)
            {
                walkedAtSettlement = Field(settlement, "walked=");
                order["settledRouteMetres"] = Field(settlement, "route=");
                order["settledTotalMetres"] = Field(settlement, "base=") + Field(settlement, "bends=");
                order["extraMetres"] = Field(settlement, "extra=");
                order["chargedMetres"] = Field(settlement, "charged=");
                order["residualMetres"] = Field(settlement, "residual=");
                order["walkOverRouteMetres"] = walkedAtSettlement - route;
                order["absorbedMetres"] = Field(settlement, "extra=") - Field(settlement, "charged=");
            }

            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["remainingAfterMetres"] = turn.GetRemainingTime() * speed;
            order["lastOrder"] = product.AimLastOrder;
            // Whether anything but Flight asked something of the flyer during the order, and who (the product's own record).
            order["superseded"] = product.AimOrdersSuperseded - supersededBefore;
            order["supersededBy"] = product.AimOrdersSuperseded > supersededBefore ? product.AimLastSuperseded : null;
            order["legState"] = product.AimLegState;
            order["foreignListCalls"] = product.AimForeignListCalls - foreignBefore;
            JObject arrival = Arrival(a, point, height);
            order["atPoint"] = arrival["atPoint"];
            order["atHeight"] = arrival["atHeight"];
            order["heightUnchanged"] = product.OwnedAltitude(a) == from;
            if (order["forcedSets"] == null) order["forcedSets"] = 0;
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
        /// Test only: makes the native walk have cost more than its previewed route, halfway along it: the turn's movement is
        /// spent by the excess through the engine's movement cooldown, and the engine's movement time for the turn grows by
        /// the same (as the engine records a walk that cost that much more). True when it was set.
        /// </summary>
        private static bool WalkOverrun(UnitEntityData unit, TurnController turn, float excessMetres)
        {
            if (unit == null || turn == null || !ReferenceEquals(Game.Instance.TurnBasedCombatController?.CurrentTurn, turn)) return false;
            float speed = Math.Max(0.01f, unit.CurrentSpeedMps);
            float seconds = excessMetres / speed;
            unit.CombatState.Cooldown.MoveAction += seconds;
            turn.ActionsStates.UpdateMoveDistance();
            System.Reflection.PropertyInfo timeMoved = typeof(TurnController).GetProperty("TimeMoved", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            System.Reflection.MethodInfo setter = timeMoved?.GetSetMethod(true);
            if (setter == null) return false;
            setter.Invoke(turn, new object[] { turn.TimeMoved + seconds });
            return true;
        }
    }
}
