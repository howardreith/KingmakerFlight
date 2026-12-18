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
    /// S07-B native measurements ("s07-travel", run as "s07-travel-open"): the maneuverability pilot's travel accounting
    /// and costs in native turn-based combat, on Red Draconic Wings (Qualified).
    /// <list type="bullet">
    /// <item>The pilot is switched on out of combat with everyone grounded; in combat a switch is refused and changes nothing.</item>
    /// <item>On A's own turn, aimed and committed by the injected gesture: a straight route with a climb (route + twice
    /// the rise); then a route at a right angle to the last movement (a sharp bend at the start: 5 ft, check DC 15); a
    /// route back the way it came (a reversal: 10 ft, DC 20); a route about 30 degrees off (a bend: 5 ft, no check). Each
    /// preview shows the pilot's breakdown; each committed order's charge to the turn is measured, and the bend charges
    /// the product made are counted.</item>
    /// <item>A height key from the air: 1 m costs 2 m.</item>
    /// <item>The travel record: the airborne horizontal distance this turn is the routes walked (the engine's own
    /// movement time at the flyer's speed), and what the turn's end would need follows the rule (more than half a normal
    /// move: routine).</item>
    /// <item>The flyer's next turn starts with no travel, and its first order has no bend at the start.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator Travel(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "travel", ["travel"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landTravelParticipants", () => LandIfHeld(a, b)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("pilotOff", () => { LandIfHeld(a, b); product.SetPilot(false); }));
            // The orders here are about cost and travel, not the checks (s07-checks): every check is made to succeed.
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            Unarmour(a, record); // a fixed 20 then passes every check (its Fly modifier is its Dexterity)
            scenarioCleanups.Add(new KeyValuePair<string, Action>("forcedDice", () => ForcedDice.Uninstall(harmony)));
            yield return Seconds(1f);
            Select(a);
            Focus(a);
            yield return Seconds(0.5f);

            var pilot = new JObject { ["before"] = product.PilotEnabled };
            pilot["switchOn"] = product.SetPilot(true) ?? "ok";
            pilot["after"] = product.PilotEnabled;
            record["pilot"] = pilot;

            CommandOutcome takeoff = Outcome(a, "ascend", record, "takeoff");
            StartInjector();
            yield return Seconds(2f);
            var setup = new JObject { ["aimReady"] = product.AimReady };
            yield return ClimbToStageAltitude(a, setup);
            record["setup"] = setup;
            Vector3 forward = AwayFromCamera(a);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            int injectedBefore = product.AimInjectedFrames, gameFramesBefore = product.AimGameFrames;

            EnableTurnBased();
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, a.Position - forward * 6f);
            const string setupName = "travel setup: the pilot switched on out of combat with everyone grounded; native turn-based combat on A's turn, A at 3.0 m on its Red Wings";
            if (enemy == null || takeoff == null || !takeoff.Accepted || !ClimbedToStageAltitude(setup))
            {
                Check(setupName, false, new JObject { ["setup"] = setup, ["pilot"] = pilot });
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

            Check(setupName, (string)pilot["switchOn"] == "ok" && (bool)pilot["after"] && TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady,
                new JObject { ["setup"] = setup, ["pilot"] = pilot });
            if (turn?.Unit != a) yield break;
            Select(a);
            yield return Seconds(1f);

            pilot["switchOffInCombat"] = product.SetPilot(false);
            pilot["afterRefusal"] = product.PilotEnabled;
            Check("travel pilot: in combat the switch is refused with its reason and the pilot stays on",
                ((string)pilot["switchOffInCombat"] ?? "").Contains("out of combat") && (bool)pilot["afterRefusal"], pilot);

            JObject start = Travelled(a, "turnStart");
            record["turnStart"] = start;
            var orders = new JArray();
            record["orders"] = orders;
            float pathMetres = 0f;

            // 1. A straight route forward with a climb (one step).
            Vector3 p1 = Node(GroundOf(a) + forward * 3f);
            JObject climb = new JObject { ["name"] = "climb" };
            orders.Add(climb);
            yield return PilotOrder(a, turn, p1, 26f, climb);
            pathMetres += Walked(climb);

            // 2. At a right angle to the last movement (a sharp bend at the start).
            Vector3 p2 = Node(GroundOf(a) + right * 3f);
            JObject sharp = new JObject { ["name"] = "sharp" };
            orders.Add(sharp);
            yield return PilotOrder(a, turn, p2, 0f, sharp);
            pathMetres += Walked(sharp);

            // 3. Back the way it came (a reversal).
            Vector3 p3 = Node(GroundOf(a) - right * 3f);
            JObject reversal = new JObject { ["name"] = "reversal" };
            orders.Add(reversal);
            yield return PilotOrder(a, turn, p3, 0f, reversal);
            pathMetres += Walked(reversal);

            // 4. About 30 degrees off the last movement (a bend, no check).
            Vector3 heading = -right;
            Vector3 thirty = (heading * Mathf.Cos(30f * Mathf.Deg2Rad) + forward * Mathf.Sin(30f * Mathf.Deg2Rad)).normalized;
            Vector3 p4 = Node(GroundOf(a) + thirty * 3f);
            JObject bend = new JObject { ["name"] = "bend" };
            orders.Add(bend);
            yield return PilotOrder(a, turn, p4, 0f, bend);
            pathMetres += Walked(bend);

            Func<JObject, bool> previewed = o => (bool?)o["previewAllowed"] == true && o["pilot"] is JArray;
            Func<JObject, int, float> P = (o, i) => (float)((JArray)o["pilot"])[i];
            // A charge within the native walk's variance of the displayed total: the game's own walk is charged up to a few
            // centimetres more or less than the previewed route (Sprint 06 measured up to 8 cm; run 20261212T011812Z, at
            // 30 ft unarmoured, 5.07 cm on one 3 m piece; a move with no height change after it has nothing to settle
            // against, as in 0.1.2): 10 cm.
            Func<JObject, bool> chargedTotal = o => (int?)o["committed"] == 1 && (float)o["spentMetres"] <= (float)o["displayedTotalMetres"] + 0.1f
                && (float)o["spentMetres"] >= (float)o["displayedTotalMetres"] - 0.15f && (bool?)o["atPoint"] == true;
            // Sprint 08 (revised expectation): one continuous flight costs max(H, V) + V with the pilot on (Sprint 07: route
            // plus twice the rise, for separate legs); the climb's share beyond the route is max(H, V) + V - H.
            float climbH = (float)climb["routeMetres"], climbV = (float)climb["riseMetres"];
            Check("travel climb: a straight route with a climb previews max(route, rise) plus the rise, one continuous flight (no bend, no check), and the committed order was charged that total, climb included",
                previewed(climb) && Math.Abs(P(climb, 1) - (Math.Max(climbH, climbV) + climbV - climbH)) < 0.001f && climbV >= 0.9f && P(climb, 3) == 0f && P(climb, 5) < 0f
                    && Math.Abs(P(climb, 4) - (Math.Max(climbH, climbV) + climbV)) < 0.001f && Math.Abs((float)climb["displayedTotalMetres"] - P(climb, 4)) < 0.001f
                    && chargedTotal(climb) && (bool?)climb["atHeight"] == true, climb);
            Check("travel sharp bend: a route at a right angle to the last movement this turn previews a bend at the start (over 45 degrees: 5 ft, Fly check DC 15), and the product charged 5 ft for it when the order began, within the displayed total",
                previewed(sharp) && P(sharp, 6) == 1f && P(sharp, 7) > 45f && P(sharp, 7) < 170f && Math.Abs(P(sharp, 3) - 1.524f) < 0.001f && P(sharp, 5) == 15f
                    && ((string)sharp["label"] ?? "").Contains("Fly check DC 15") && (int)sharp["bendCharges"] == 1 && Math.Abs((float)sharp["bendChargedMetres"] - 1.524f) < 0.001f && chargedTotal(sharp), sharp);
            Check("travel reversal: a route back the way it came previews a reversal at the start (10 ft, Fly check DC 20), charged 10 ft when the order began, within the displayed total",
                previewed(reversal) && P(reversal, 6) == 1f && P(reversal, 7) >= 170f && Math.Abs(P(reversal, 3) - 3.048f) < 0.001f && P(reversal, 5) == 20f
                    && (int)reversal["bendCharges"] == 1 && Math.Abs((float)reversal["bendChargedMetres"] - 3.048f) < 0.001f && chargedTotal(reversal), reversal);
            Check("travel bend: a route about 30 degrees off the last movement previews a bend (5 ft) with no check, charged 5 ft, within the displayed total",
                previewed(bend) && P(bend, 6) == 1f && P(bend, 7) >= 20f && P(bend, 7) <= 45f && Math.Abs(P(bend, 3) - 1.524f) < 0.001f && P(bend, 5) < 0f
                    && (int)bend["bendCharges"] == 1 && chargedTotal(bend), bend);

            // A height key from the air: one step up costs twice the step.
            var key = new JObject();
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.3f);
            float keyBefore = turn.GetRemainingTime() * a.CurrentSpeedMps;
            float keyFrom = product.OwnedAltitude(a) ?? 0f;
            // Under the pilot a climb by key is confirmed by a second press (the first previews its check).
            Outcome(a, "ascend", key, "preview");
            CommandOutcome up = Outcome(a, "ascend", key, "ascend");
            yield return Seconds(0.7f);
            key["spentMetres"] = keyBefore - turn.GetRemainingTime() * a.CurrentSpeedMps;
            key["riseMetres"] = (product.OwnedAltitude(a) ?? 0f) - keyFrom;
            record["key"] = key;
            Check("travel key: a height key from the air under the pilot costs twice the rise (1 m up: 2 m)",
                up != null && up.Accepted && (float)key["riseMetres"] > 0.9f && Math.Abs((float)key["spentMetres"] - 2f * (float)key["riseMetres"]) < 0.01f, key);

            JObject end = Travelled(a, "afterOrders");
            record["afterOrders"] = end;
            record["pathMetres"] = pathMetres;
            float displaced = orders.OfType<JObject>().Sum(o => Displaced(o));
            record["displacedMetres"] = displaced;
            Check("travel record: the airborne horizontal distance this turn is the four straight routes as the harness measured them (each flyer's displacement, within 5 cm an order), the climb and the turn charges add nothing to it, and with more than half a normal move flown the turn's end needs no check (routine)",
                start["metres"] != null && (float)start["metres"] < 0.001f && end["metres"] != null && Math.Abs((float)end["metres"] - pathMetres) <= 0.001f
                    && orders.OfType<JObject>().All(o => o["walkedMetres"] != null && Math.Abs(Walked(o) - Displaced(o)) <= 0.05f) && Math.Abs((float)end["metres"] - displaced) <= 0.2f
                    && (float)end["metres"] > (float)end["normalMove"] / 2f && (string)end["sustain"] == "Routine flight" && (float)end["hasHeading"] == 1f, record);

            // The next turn: no travel, no incoming heading. (Its end needs a hover check: made to succeed.)
            TurnController next = null;
            yield return EndTurn(turn);
            yield return FlyerTurn(a, turn, t => next = t);
            var nextTurn = new JObject { ["found"] = next != null && next.Unit == a && !ReferenceEquals(next, turn) };
            record["nextTurn"] = nextTurn;
            if (next != null && next.Unit == a)
            {
                Select(a);
                yield return Seconds(1f);
                JObject fresh = Travelled(a, "nextTurnStart");
                nextTurn["start"] = fresh;
                JObject first = new JObject { ["name"] = "nextFirst" };
                nextTurn["first"] = first;
                yield return PilotOrder(a, next, Node(GroundOf(a) + right * 3f), 0f, first);
                Check("travel next turn: the flyer's next turn starts with no travel and no heading, hovering would need DC 15, and its first order (at a right angle to the last turn's movement) has no bend at the start",
                    (bool)nextTurn["found"] && fresh["metres"] != null && (float)fresh["metres"] < 0.001f && (float)fresh["hasHeading"] == 0f && (string)fresh["sustain"] == "Hover"
                        && previewed(first) && P(first, 6) == 0f && P(first, 3) == 0f && (int)first["bendCharges"] == 0, nextTurn);

                // Sprint 13 (Codex R2-F2): a Wings flight landed and taken off again after a speed change in the same turn
                // keeps the turn's threshold, its forecast and the distance flown (only a flight on the Fly spell sets its
                // own). Test setup: the character's speed raised from 30 to 40 ft (the Wings make it immune to difficult
                // terrain), restored after and by the cleanup.
                var wingsAgain = new JObject();
                nextTurn["wingsRetakeoff"] = wingsAgain;
                SetRemainingMetres(a, next, 12f);
                yield return Seconds(0.2f);
                JObject kept = Travelled(a, "beforeSpeedChange");
                wingsAgain["before"] = kept;
                wingsAgain["speedBefore"] = a.ModifiedSpeedMps;
                int speedWas = a.Stats.Speed.BaseValue;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("travelSpeed", () => a.Stats.Speed.BaseValue = speedWas));
                a.Stats.Speed.BaseValue = speedWas + 10;
                wingsAgain["speedChanged"] = a.ModifiedSpeedMps;
                Outcome(a, "land", wingsAgain, "land");
                yield return Seconds(2f);
                Outcome(a, "ascend", wingsAgain, "takeoff");
                yield return Seconds(1.2f);
                wingsAgain["source"] = product.ActiveFlightSource(a);
                JObject again = Travelled(a, "afterRetakeoff");
                wingsAgain["after"] = again;
                a.Stats.Speed.BaseValue = speedWas;
                wingsAgain["speedRestored"] = a.ModifiedSpeedMps;
                Check("travel wings retakeoff: a Wings flight landed and taken off again after a speed change in the same turn keeps the turn's threshold, forecast and distance flown",
                    (bool?)wingsAgain["land"]?["accepted"] == true && (bool?)wingsAgain["takeoff"]?["accepted"] == true && ((string)wingsAgain["source"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal)
                        && (float)wingsAgain["speedChanged"] > (float)wingsAgain["speedBefore"] + 0.5f && kept["normalMove"] != null && again["normalMove"] != null
                        && Math.Abs((float)again["normalMove"] - (float)kept["normalMove"]) < 0.001f && (float)again["metres"] >= (float)kept["metres"] - 0.001f
                        && (string)again["sustain"] == (string)kept["sustain"], wingsAgain);
            }
            else
            {
                Check("travel next turn: the flyer's next turn starts with no travel and no heading", false, nextTurn);
            }

            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            Check("travel: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 30 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        private JObject Travelled(UnitEntityData a, string label)
        {
            float[] travel = product.TravelOf(a);
            return new JObject
            {
                ["label"] = label,
                ["metres"] = travel == null ? (float?)null : travel[0],
                ["normalMove"] = travel == null ? (float?)null : travel[1],
                ["hasHeading"] = travel == null ? (float?)null : travel[2],
                ["sustain"] = product.SustainOf(a),
            };
        }

        private static float Walked(JObject order) => (float?)order["walkedMetres"] ?? 0f;

        private static float Displaced(JObject order) => (float?)order["displacedMetres"] ?? 0f;

        /// <summary>One aimed order under the pilot: previewed, committed with a comfortable budget, and measured.</summary>
        private IEnumerator PilotOrder(UnitEntityData a, TurnController turn, Vector3 point, float pixels, JObject order)
        {
            float speed = a.CurrentSpeedMps;
            float from = product.OwnedAltitude(a) ?? 0f;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.2f);
            yield return AimTo(a, point, pixels, order, "probe");
            float[] parts = product.AimPilotParts;
            order["pilot"] = parts == null ? null : new JArray(parts.Cast<object>().ToArray());
            order["routeMetres"] = product.AimRouteMetres;
            order["displayedTotalMetres"] = product.AimCostMetres;
            order["previewAllowed"] = product.AimAllowed;
            order["label"] = product.AimLabel;
            float target = product.AimTarget ?? from;
            order["riseMetres"] = target - from;
            float[] travelBefore = product.TravelOf(a);
            int chargesBefore = product.BendCharges;
            float chargedBefore = product.BendChargedMetres;
            float before = turn.GetRemainingTime();
            Vector3 startedAt = a.Position;
            yield return CommitAim(a, point, pixels, order);
            order["committed"] = (int?)order["commit"]["committed"];
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            yield return Seconds(0.7f);
            order["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            order["bendCharges"] = product.BendCharges - chargesBefore;
            order["bendChargedMetres"] = product.BendChargedMetres - chargedBefore;
            float[] travelAfter = product.TravelOf(a);
            order["walkedMetres"] = travelBefore == null || travelAfter == null ? (float?)null : travelAfter[0] - travelBefore[0];
            // Measured by the harness itself, not by the product's counter: the straight route's horizontal displacement.
            order["displacedMetres"] = (a.Position - startedAt).To2D().magnitude;
            order["lastOrder"] = product.AimLastOrder;
            order["legState"] = product.AimLegState;
            JObject arrival = Arrival(a, point, target);
            order["atPoint"] = arrival["atPoint"];
            order["atHeight"] = arrival["atHeight"];
        }
    }
}
