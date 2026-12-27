using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 16 continuation (Pro review R8), `s16-passage-turn` (pilot on) and `s16-passage-turn-off` (pilot off), with
    /// destination controls on and a Wings flyer:
    /// <list type="bullet">
    /// <item>The owner's pictured start, in exploration: a flyer at 0.5 m already standing in the tavern's inner doorway is
    /// given a level order into the back room; it is carried out (descending or landing where it is) instead of refused.</item>
    /// <item>Turn-based combat in the tavern: an order through the doorway is charged what it was quoted (descent, landing
    /// and walk included); a Stop during such an order ends it where it is; a redirect replaces it; a plan the turn cannot
    /// afford is refused with its price.</item>
    /// <item>Turn-based combat at Vordakai's arch: a high level order through the arch is charged what it was quoted.</item>
    /// </list>
    /// Clicks are the game's resolved ground handler with an injected pointer and floor point (no physical mouse).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private bool passagePilot;

        private const string PassageSillName = "passage sill: on the flyer's turn, a level order at the indoor limit across a sill or ramp reaches its destination, a few centimetres lower at most";

        private IEnumerator PlaytestPassageTurn(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "injected pointer and floor point, resolved game ground click", ["pilot"] = passagePilot, ["destinations"] = true };
            stages.Add(new JObject { ["label"] = "passage-turn", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("passage turn", () =>
            {
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetPilot(false);
                product.SetDestinationControls(initialDestinations);
            }));
            var site = CeilingPoints.All.Single(p => p.Id == "TV5");
            yield return VisitPoint(site, record);
            if (!(bool)record["loaded"]) { Check("passage setup: tavern loaded", false, record); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            Vector3 Floor(string id)
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var at = new Vector3(point.X, point.Y, point.Z);
                return Beneath(at, point.Y, out RaycastHit hit) ? hit.point : at;
            }
            Vector3 doorSide = Floor("TV5"), doorway = Floor("TV3"), backSide = Floor("TV6"), backRoom = Floor("TV2"), common = Floor("TV1");
            record["diceInstalled"] = ForcedDice.Install(harmony);
            ForcedDice.Always = 20;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("fixed dice", () => ForcedDice.Uninstall(harmony)));
            // R48: the offensive actions the game counts, from here to the first turn.
            var offensive = new OffensiveActionLog();
            EventBus.Subscribe(offensive);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("offensive action log", () => EventBus.Unsubscribe(offensive)));
            record["pilotSwitch"] = product.SetPilot(passagePilot);
            product.SetDestinationControls(true);
            StartDestinationInput();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;

            // 1 · The pictured start (exploration): already in the doorway at 0.5 m, a level order into the back room.
            var pictured = new JObject();
            record["pictured"] = pictured;
            // The doorway itself is too low to take off in: the nearest point outside it, on the common-room side, where a
            // takeoff is allowed (the distance is recorded).
            var tries = new JArray();
            pictured["tries"] = tries;
            foreach (float d in new[] { .8f, 1.2f, 1.6f, 2f, 2.5f })
            {
                Vector3 outside = doorway + (doorSide - doorway).normalized * d;
                if (Beneath(outside, doorway.y, out RaycastHit outsideHit)) outside = outsideHit.point;
                yield return WorldStart(a, outside, "pictured");
                var up = Outcome(a, "ascend");
                tries.Add(d + ": " + (up?.Accepted == true ? "ok" : up?.Refusal));
                yield return Seconds(1.5f);
                if (product.OwnedAltitude(a).HasValue) { pictured["fromDoorway"] = d; break; }
            }
            pictured["height"] = product.OwnedAltitude(a);
            yield return PlaytestPassageClick(a, input, backRoom, null, pictured);
            // Pro review R26: the course's walk is judged by its own move (out of combat the game walks to the point as near as
            // its floor allows), so the course completes; the rest is recorded and bounded by a metre.
            // S2-1: the takeoff is beside the doorway (no takeoff fits in it), within 1.6 m; every message is read.
            Check("passage pictured: a flyer beside the low doorway (within 1.6 m, where a takeoff fits) is carried into the back room instead of refused",
                (int)pictured["committed"] == 1 && (string)pictured["stage"] == "done" && (float)pictured["rest"] < 1f && ((float?)pictured["fromDoorway"] ?? 9f) <= 1.6f
                && !(((JArray)pictured["messages"]) ?? new JArray()).Any(m => ((string)m).Contains("clearance")), pictured);

            // 2 · Turn-based combat in the tavern.
            yield return WorldStart(a, doorSide, "passage-turn");
            Outcome(a, "ascend", record, "takeoff");
            yield return Seconds(1.5f);
            // r2b (20261226T080016Z, 084239Z): the enemy 2 m away began the fight on sight during the settle below, inside the
            // game's surprise window, and the first round held at 0. The window is waited out before the enemy appears too.
            var beforeSpawn = new JObject();
            record["settleBeforeSpawn"] = beforeSpawn;
            yield return SurpriseActionsSettle(a, beforeSpawn);
            UnitEntityData enemy = SpawnEnemy(MeleeEnemyName, doorSide + (common - doorSide).normalized * 2f);
            if (enemy == null) { Check("passage setup: native opponent", false, record); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            EnableTurnBased();
            // R48: the first round has held at 0 with no current unit (7 of 12 frozen runs). Before combat starts, the flyer
            // settles: what it still had running is recorded (its commands, Flight's legs, course stage, a pending order).
            var beforeCombat = new JArray();
            record["beforeCombat"] = beforeCombat;
            for (float w = 0f; w < 6f; w += .25f)
            {
                bool busy = !a.Commands.Empty || product.AimLegCount > 0 || product.AimCommitPending || PlaytestStaged() || a.View?.AgentASP?.IsReallyMoving == true || product.WingsTakeoffPending(a);
                if (w == 0f || busy)
                    beforeCombat.Add(new JObject
                    {
                        ["t"] = w,
                        ["commands"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsStarted ? " started" : "") + (c.IsFinished ? " finished" : "")).Cast<object>().ToArray()),
                        ["legs"] = product.AimLegCount,
                        ["stage"] = product.Optional("LandWalkStage") as string,
                        ["moving"] = a.View?.AgentASP?.IsReallyMoving,
                        ["takeoffPending"] = product.WingsTakeoffPending(a),
                        ["height"] = product.OwnedAltitude(a),
                    });
                if (!busy) break;
                yield return Seconds(.25f);
            }
            yield return SurpriseActionsSettle(a, record);
            record["offensiveActions"] = new JArray(offensive.Rows.ToArray());
            StartCombat(enemy, a);
            var wait = new JArray();
            record["combat"] = wait;
            int refusalsBefore = (int?)product.Optional("AttackRefusals") ?? 0;
            yield return WaitForTurnBased(45f, wait);
            // R48: attacks Flight's reach guard refused while the first round was starting (a refused surprise attack).
            record["attackRefusals"] = ((int?)product.Optional("AttackRefusals") ?? 0) - refusalsBefore;
            record["attackRefusalLog"] = new JArray(((product.Optional("AttackRefusalLog") as string[]) ?? new string[0]).Cast<object>().ToArray());
            record["offensiveActionsToTurn"] = new JArray(offensive.Rows.ToArray());
            TurnController turn = null;
            for (int round = 0; round < 4 && turn?.Unit != a; round++)
                yield return FlyerTurn(a, turn, found => turn = found);
            enemy.Position = common;
            Select(a);
            yield return Seconds(.5f);
            bool ready = TurnBasedReady() && turn?.Unit == a && product.OwnedAltitude(a).HasValue;
            Check("passage setup: a Wings flyer in the tavern on its own turn with destination controls on, the pilot " + (passagePilot ? "on" : "off"), ready, record);
            if (!ready) yield break;

            var door = new JObject();
            record["door"] = door;
            yield return PlaytestPassageClick(a, input, backSide, turn, door);
            float quoted = (float?)door["quoted"] ?? -1f, spent = (float?)door["spent"] ?? -1f;
            Check("passage door: an order through the doorway on the flyer's turn is charged what it was quoted (descent, landing, walk)",
                (int)door["committed"] == 1 && (float)door["rest"] < .6f && quoted > 0f && Math.Abs(spent - quoted) <= .35f, door);

            // 3 · Next turn: a Stop during an order through the doorway ends it where it is.
            yield return PlaytestNextFlyerTurn(a, turn, t => turn = t);
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend", record, "retake"); yield return Seconds(1.5f); }
            var stop = new JObject();
            record["stop"] = stop;
            yield return PlaytestPassageClick(a, input, doorSide, turn, stop, stopAfter: .6f);
            Check("passage stop: Stop during an order through the doorway ends it there, with nothing more carried out",
                (int)stop["committed"] == 1 && (float)stop["rest"] > .8f && ((float?)stop["afterStop"] ?? 9f) < .3f && (int?)stop["coursesDroppedByStop"] == 1
                && (float?)stop["spent"] <= (float?)stop["quoted"] + .35f, stop);

            // 4 · A redirect replaces a course under way (on the flyer's own turn: up to three turn changes, the fight restarted
            // where it ended).
            yield return PassageOwnTurn(a, enemy, common, turn, t => turn = t);
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend", record, "retake2"); yield return Seconds(1.5f); }
            var redirect = new JObject();
            record["redirect"] = redirect;
            // Through the doorway to the other side, then, on the way, a point on this side instead.
            Vector3 here = GroundOf(a);
            Vector3 otherSide = (here - backSide).magnitude < (here - doorSide).magnitude ? doorSide : backSide;
            Vector3 away = here - doorway;
            away.y = 0f;
            Vector3 aside = here + away.normalized * 1.5f;
            aside.y = FloorAt(aside, here.y);
            yield return PlaytestPassageClick(a, input, otherSide, turn, redirect, redirectTo: aside);
            Check("passage redirect: a new order during a course replaces it and is carried out", (int)redirect["committed"] >= 2
                && (float)redirect["rest"] < .6f && ((string)redirect["stage"] ?? "").StartsWith("dropped"), redirect);

            // 5 · A plan the turn cannot afford: refused with its price, nothing spent. Pro review R26: the flyer's own turn
            // waited for (up to three turn changes; a burn move used to end it), and most of its movement used up by test
            // setup (the move-action cooldown), leaving 1.5 m.
            TurnController own = null;
            // The fight may have ended with the course (the enemy out of sight): started again beside the flyer.
            if (!Game.Instance.Player.IsInCombat)
            {
                record["restarted"] = true;
                enemy.Position = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(GroundOf(a) + (common - GroundOf(a)).normalized * 3f).clampedPosition;
                StartCombat(enemy, a);
                yield return WaitForTurnBased(45f, new JArray());
                turn = null;
            }
            for (int tries2 = 0; tries2 < 3 && (own == null || own.Unit != a || !ReferenceEquals(CurrentTurn, own)); tries2++)
                yield return PlaytestNextFlyerTurn(a, turn, t => { turn = t; own = t; });
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend", record, "retake3"); yield return Seconds(1.5f); }
            var poor = new JObject();
            record["unaffordable"] = poor;
            poor["ownTurn"] = own != null && own.Unit == a && ReferenceEquals(CurrentTurn, own);
            if (own != null)
            {
                // The move-action cooldown the game's remaining time reads, raised to leave 1.5 m.
                float leave = 1.5f / Math.Max(.1f, a.CurrentSpeedMps);
                a.CombatState.Cooldown.MoveAction += Math.Max(0f, own.GetRemainingTime() - leave);
            }
            yield return Seconds(.3f);
            poor["remaining"] = turn.GetRemainingTime() * a.CurrentSpeedMps;
            Vector3 across = (GroundOf(a) - backSide).magnitude < (GroundOf(a) - doorSide).magnitude ? common : backRoom;
            yield return PlaytestPassageClick(a, input, across, turn, poor);
            Check("passage unaffordable: a course the turn cannot afford is refused with its price and spends nothing",
                (bool)poor["ownTurn"] && (int)poor["committed"] == 0 && (((string)poor["drawnLabel"] ?? "") + " " + ((string)poor["message"] ?? "")).Contains("not enough movement")
                && Math.Abs((float?)poor["spent"] ?? 1f) < .05f, poor);
            // Pro review R20 · at the indoor limit across a sill, turn-based, with the pilot off (with it on, the climb to the limit
            // is a DC 20 vertical climb the test flyer cannot make): on the flyer's next turn.
            if (!passagePilot)
            {
                TurnController sillTurn = null;
                yield return PassageOwnTurn(a, enemy, common, turn, t => { turn = t; sillTurn = t; });
                var sill = new JObject();
                record["sill"] = sill;
                sill["ownTurn"] = sillTurn != null && sillTurn.Unit == a && ReferenceEquals(CurrentTurn, sillTurn);
                if ((bool)sill["ownTurn"]) yield return PlaytestSill(a, input, sillTurn, sill);
                CheckWhen((bool)sill["ownTurn"] && (bool?)sill["found"] == true, "the flyer's own turn and a sill line found from where it stands",
                    PassageSillName, () => ((float?)sill["cap"] ?? 0f) > 1f && SillCrossed(sill), sill);
            }
            else
            {
                // R44 with the pilot on. The second freeze's review, finding 3: the cell asked to turn the pilot off for the climb,
                // which Flight refuses in combat and while anyone is airborne, and recorded the height it reached as the limit.
                // Now the pilot stays on throughout. In combat the climb to the limit is a DC 20 vertical check this flyer cannot
                // make, so the height is reached lawfully out of combat: the fight is ended, the flyer climbs to the indoor limit
                // where it is, and a new fight starts. Before the order the pilot's actual state, the limit, the height, the
                // acting turn and the movement are read; a missing prerequisite is not shown.
                var sill = new JObject();
                record["sill"] = sill;
                yield return EndCombatHere(enemy);
                sill["combatEnded"] = !Game.Instance.Player.IsInCombat;
                var setupClimbs = new JArray();
                sill["setupClimb"] = setupClimbs;
                yield return ClimbToLimit(a, setupClimbs);
                float? atLimit = product.OwnedAltitude(a);
                string limitText = setupClimbs.Select(c => (string)c).LastOrDefault(c => c != null && c.Contains("indoor limit"));
                sill["heightBeforeCombat"] = atLimit;
                sill["limitText"] = limitText;
                enemy = SpawnEnemy(MeleeEnemyName, GroundOf(a) + (common - GroundOf(a)).normalized * 3f);
                TurnController sillTurn = null;
                if (enemy != null)
                {
                    enemy.IsBrainActive = false;
                    RaiseHitPoints(enemy);
                    yield return SurpriseActionsSettle(a, sill);
                    StartCombat(enemy, a);
                    yield return WaitForTurnBased(45f, new JArray());
                    yield return PassageOwnTurn(a, enemy, common, null, t => { turn = t; sillTurn = t; });
                }
                bool ownTurn = sillTurn != null && sillTurn.Unit == a && ReferenceEquals(CurrentTurn, sillTurn);
                float? height = product.OwnedAltitude(a);
                float movement = ownTurn ? sillTurn.GetRemainingTime() * a.CurrentSpeedMps : 0f;
                sill["ownTurn"] = ownTurn;
                sill["pilotAtTurn"] = product.PilotEnabled;
                sill["heightAtTurn"] = height;
                sill["movementAtTurn"] = movement;
                // Codex round 3 (R3-F5): the flight source Flight holds is a prerequisite, observed (this scenario runs without
                // the source watch), and read again at the order.
                string sourceAtTurn = product.ActiveFlightSource(a);
                sill["sourceAtTurn"] = sourceAtTurn;
                // Round 4 (R3-F5): the flight's own binding, not the source a takeoff would pick.
                JObject bindingAtTurn = FlightBinding(a);
                sill["bindingAtTurn"] = bindingAtTurn;
                bool sillReady = ownTurn && product.PilotEnabled && BoundWings(bindingAtTurn) && limitText != null && atLimit.HasValue && atLimit.Value > 1f
                    && height.HasValue && Math.Abs(height.Value - atLimit.Value) <= .02f && movement >= 4f;
                sill["ready"] = sillReady;
                if (sillReady) yield return PlaytestSill(a, input, sillTurn, sill, false);
                JObject atOrder = sill["atOrder"] as JObject;
                JObject atConfirm = sill["atConfirm"] as JObject;
                bool confirmReady = atConfirm == null || (BoundWings(atConfirm["binding"] as JObject) && (bool?)atConfirm["pilot"] == true && (bool?)atConfirm["ownTurn"] == true);
                bool orderReady = atOrder != null && BoundWings(atOrder["binding"] as JObject) && confirmReady && (bool?)atOrder["pilot"] == true
                    && (bool?)atOrder["ownTurn"] == true && ((float?)atOrder["movement"] ?? 0f) >= 4f
                    && atLimit.HasValue && atOrder["height"].Type != JTokenType.Null && Math.Abs((float)atOrder["height"] - atLimit.Value) <= .02f;
                CheckWhen(sillReady && (bool?)sill["found"] == true && orderReady,
                    "the pilot on, a flight source held, the flyer at the indoor limit reached out of combat, on its own turn with movement to spare, a sill line found from where it stands, all read again at the order",
                    PassageSillName, () => ((float?)sill["cap"] ?? 0f) > 1f && (bool?)sill["pilot"] == true && SillCrossed(sill), sill);
            }
            yield return EndCombatHere(enemy);
            // S17-1 · the pictured course again, the Stop given once it is on its landing: she lands where she is and nothing
            // more of the course runs (no walk after it). A landing below the minimum hover cannot be stopped; before
            // cfc464e its walk followed. Last in the scenario: after it the next fight's turn-based start was held (probe 3dde6ef).
            var landStop = new JObject();
            record["landStop"] = landStop;
            if (pictured["fromDoorway"] != null)
            {
                Vector3 again = doorway + (doorSide - doorway).normalized * (float)pictured["fromDoorway"];
                if (Beneath(again, doorway.y, out RaycastHit againHit)) again = againHit.point;
                yield return WorldStart(a, again, "landStop");
                Outcome(a, "ascend", landStop, "takeoff");
                yield return Seconds(1.5f);
                yield return PlaytestPassageClick(a, input, backRoom, null, landStop, stopAtStep: "landing");
            }
            Check("passage stop landing: Stop during a course's landing ends the course; she lands where she is and walks no further",
                (string)landStop["stepAtStop"] == "landing" && ((float?)landStop["afterStop"] ?? 9f) < .3f
                && (int?)landStop["coursesDroppedByStop"] == 1 && !product.OwnedAltitude(a).HasValue, landStop);

            // R50 (R41, 6c9fa6d: a held passage belongs to its own move): the game's own move through the low doorway with
            // destination controls off, held while she lands for it; the game's Stop during that landing; then a second click to
            // the same point. The second click is a move of its own and is carried out (a walk once she is down, or held again
            // for its own landing), never refused as the stopped one.
            var heldSecond = new JObject();
            record["heldSecond"] = heldSecond;
            if (pictured["fromDoorway"] != null)
            {
                bool destinations = product.DestinationControls;
                product.SetDestinationControls(false);
                Vector3 again = doorway + (doorSide - doorway).normalized * (float)pictured["fromDoorway"];
                if (Beneath(again, doorway.y, out RaycastHit againHit)) again = againHit.point;
                yield return WorldStart(a, again, "heldSecond");
                Outcome(a, "ascend", heldSecond, "takeoff");
                yield return Seconds(1.5f);
                Select(a);
                int landings = (int?)product.Optional("NativePassageLandings") ?? 0, descents = (int?)product.Optional("NativePassageDescents") ?? 0;
                Vector3 target = backRoom;
                target.y = FloorAt(target, GroundOf(a).y);
                var ground = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
                ground.OnClick(null, target, 0, false, false);
                yield return null;
                var firstMove = a.Commands.Move;
                string firstId = CommandId(firstMove);
                for (float w = 0f; w < 6f && (int?)product.Optional("NativePassageLandings") == landings && (int?)product.Optional("NativePassageDescents") == descents; w += .05f)
                    yield return Seconds(.05f);
                heldSecond["firstHeld"] = new JObject
                {
                    ["landings"] = ((int?)product.Optional("NativePassageLandings") ?? 0) - landings,
                    ["descents"] = ((int?)product.Optional("NativePassageDescents") ?? 0) - descents,
                    ["decision"] = (string)product.Optional("LastNativePassage"),
                    ["height"] = product.OwnedAltitude(a),
                    ["firstMove"] = firstId,
                };
                yield return Seconds(.1f);
                // Codex round 3 (R2-F10): in the frame of the Stop, the hold is read live: the first move (identified at the click)
                // is still the flyer's running move, and Flight still holds it for a landing.
                string heldNow = (string)product.Optional("HeldPassagesNow") ?? "";
                heldSecond["atStop"] = new JObject
                {
                    ["heldNow"] = heldNow,
                    ["move"] = CommandId(a.Commands.Move),
                    ["firstRunning"] = firstMove != null && ReferenceEquals(a.Commands.Move, firstMove) && !firstMove.IsFinished,
                    ["landingHeld"] = firstMove != null && heldNow.Contains(" landing move " + firstId),
                    ["airborne"] = product.OwnedAltitude(a).HasValue,
                    ["frame"] = Time.frameCount,
                };
                Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(1.5f);
                // R2-F10: the Stop interrupted the first move short of its point.
                heldSecond["afterStop"] = new JObject { ["airborne"] = product.OwnedAltitude(a).HasValue, ["rest"] = (GroundOf(a) - target).To2D().magnitude, ["message"] = product.PlayerMessage,
                    ["firstMoveFinished"] = firstMove != null && firstMove.IsFinished, ["firstMoveResult"] = firstMove == null ? null : (JToken)firstMove.Result.ToString() };
                landings = (int?)product.Optional("NativePassageLandings") ?? 0;
                descents = (int?)product.Optional("NativePassageDescents") ?? 0;
                ground.OnClick(null, target, 0, false, false);
                yield return null;
                var secondMove = a.Commands.Move;
                heldSecond["secondMove"] = CommandId(secondMove);
                heldSecond["secondDistinct"] = secondMove != null && firstMove != null && !ReferenceEquals(secondMove, firstMove);
                // The second move's own progress: how far it took her while it was the running move.
                float restAtSecond = (GroundOf(a) - target).To2D().magnitude, progressBySecond = 0f;
                for (float w = 0f; w < 14f && (GroundOf(a) - target).To2D().magnitude > .6f; w += .1f)
                {
                    yield return Seconds(.1f);
                    if (secondMove != null && ReferenceEquals(a.Commands.Move, secondMove)) progressBySecond = restAtSecond - (GroundOf(a) - target).To2D().magnitude;
                }
                heldSecond["progressBySecond"] = progressBySecond;
                yield return Seconds(.5f);
                heldSecond["second"] = new JObject
                {
                    ["rest"] = (GroundOf(a) - target).To2D().magnitude,
                    ["airborne"] = product.OwnedAltitude(a).HasValue,
                    ["landings"] = ((int?)product.Optional("NativePassageLandings") ?? 0) - landings,
                    ["descents"] = ((int?)product.Optional("NativePassageDescents") ?? 0) - descents,
                    ["decision"] = (string)product.Optional("LastNativePassage"),
                    ["message"] = product.PlayerMessage,
                };
                product.SetDestinationControls(destinations);
            }
            JObject firstHeld = heldSecond["firstHeld"] as JObject;
            // R2-F10: a held landing (not a descent), a Stop that left her short of the point with the first move ended, and a
            // second move of its own that made progress.
            JObject afterStop = heldSecond["afterStop"] as JObject;
            JObject atStop = heldSecond["atStop"] as JObject;
            // Codex round 3 (R2-F10): the Stop on a live landing hold of the identified first move (read in the Stop's frame), that
            // move ended by it short of the point; a second move of its own whose own progress is observed.
            CheckWhen(firstHeld != null && atStop != null && afterStop != null && QualifyRules.HeldStopShown((int)firstHeld["landings"],
                (bool)atStop["firstRunning"], (bool)atStop["landingHeld"], (float)afterStop["rest"], (bool)afterStop["firstMoveFinished"]),
                "the game's own move, identified at the click, held live for a landing before the low doorway when the game's Stop came, and ended by it short of the point",
                "passage held second click: after the game's Stop during a held passage, a second click to the same point is a move of its own and is carried out",
                () => QualifyRules.SecondCarried((bool?)heldSecond["secondDistinct"] == true, (float)heldSecond["progressBySecond"],
                    (float)heldSecond["second"]["rest"], (float)afterStop["rest"]), heldSecond);
            evidence.WriteJson("passage-turn", record);
        }

        // A command's type and identity, as Flight's own HeldPassagesNow names it (the same object reads the same).
        private static string CommandId(object command) =>
            command == null ? "none" : command.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);

        // One destination click: the drawn quote, the click, the order carried out (or stopped / redirected), and the debit.
        private IEnumerator PlaytestPassageClick(UnitEntityData a, DestinationSample input, Vector3 point, TurnController turn, JObject row,
            float stopAfter = -1f, Vector3? redirectTo = null, string stopAtStep = null)
        {
            point.y = FloorAt(point, GroundOf(a).y);
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(point);
            input.Ui = false;
            input.Ground = point;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Seconds(.8f);
            row["drawnLabel"] = product.AimLabel;
            row["quoted"] = product.AimCostMetres;
            row["drawnAllowed"] = product.AimAllowed;
            float before = turn?.GetRemainingTime() ?? 0f;
            float speed = a.CurrentSpeedMps;
            int committed = product.AimOrdersCommitted;
            Vector3 start = a.Position;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, point, 0, false, false);
            if (stopAtStep != null)
            {
                // S17-1: the Stop lands in a named stage of the course (its landing: a landing below the minimum hover runs on).
                for (float w = 0f; w < 10f && (string)product.Optional("CourseStepNow") != stopAtStep; w += .05f)
                    yield return Seconds(.05f);
                row["stepAtStop"] = (string)product.Optional("CourseStepNow");
                stopAfter = .01f;
            }
            if (stopAfter > 0f)
            {
                yield return Seconds(stopAfter);
                int droppedBefore = (int?)product.Optional("CoursesDropped") ?? 0;
                Game.Instance.UI.SelectionManager.Stop();
                yield return Seconds(.3f);
                row["stoppedAt"] = new JArray(a.Position.x, a.Position.z);
                row["droppedBefore"] = droppedBefore;
            }
            if (redirectTo.HasValue)
            {
                // Pro review R26: redirected while the course's flight stage is under way (the flyer airborne, so Flight's
                // destination controls take the Ctrl edit); during the walk the game's own click follows its path display.
                yield return Seconds(.2f);
                for (float w = 0f; w < 3f && ((string)product.Optional("CourseStepNow") != "flying" || (a.Position - start).To2D().magnitude < .3f); w += .05f)
                    yield return Seconds(.05f);
                row["stepAtRedirect"] = (string)product.Optional("CourseStepNow");
                row["airborneAtRedirect"] = product.OwnedAltitude(a).HasValue;
                row["committedBeforeRedirect"] = product.AimOrdersCommitted - committed;
                Vector3 r = redirectTo.Value;
                Vector3 rs = Game.GetCamera().WorldToScreenPoint(r);
                input.Ground = r;
                input.X = rs.x;
                input.Y = rs.y;
                input.Ctrl = true;
                // Within a few frames: the flight stage before a landing is short, and a landing under way is not redirected.
                yield return Frames(4);
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, r, 0, false, false);
                yield return Frames(3);
                row["messageAtRedirect"] = product.PlayerMessage;
                row["notReplaceable"] = (string)product.Optional("LastNotReplaceable");
                row["groundClick"] = (string)product.Optional("LastGroundClick");
                row["traceAtRedirect"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(14).Reverse().Cast<object>().ToArray());
                input.Ctrl = false;
                // A redirect whose price changed asks for one more confirmation (the destination controls' rule).
                yield return Seconds(.4f);
                if ((product.PlayerMessage ?? "").Contains("click again"))
                {
                    Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, r, 0, false, false);
                    row["confirmedAgain"] = true;
                }
                point = r;
            }
            var seen = new JArray();
            row["messages"] = seen;
            // R33: the course's walk, watched until its move ends (the pictured walk ended with Interrupt 0.56 m from its goal
            // on all four frozen runs): the move's result and target, where its forced path ends, the agent, the nearest other
            // unit, the commands then and the turn's remaining movement.
            Kingmaker.UnitLogic.Commands.UnitMoveTo walk = null;
            Vector3? walkStart = null;
            var walkEnd = new JObject();
            row["walkEnd"] = walkEnd;
            void WatchWalk()
            {
                var move = a.Commands.Move as Kingmaker.UnitLogic.Commands.UnitMoveTo;
                if (move != null && !move.IsFinished && !ReferenceEquals(move, walk) && product.OwnedAltitude(a) == null) { walk = move; walkStart = a.Position; }
                if (walk == null || walkEnd["result"] != null || !walk.IsFinished) return;
                walkEnd["result"] = walk.Result.ToString();
                walkEnd["target"] = walk.Target.ToString("F2");
                walkEnd["toTarget"] = (a.Position - walk.Target).To2D().magnitude;
                walkEnd["approachRadius"] = walk.ApproachRadius;
                var path = walk.ForcedPath?.vectorPath;
                walkEnd["forcedPathEnd"] = path == null || path.Count == 0 ? null : (JToken)(path.Last().ToString("F2") + ", " + Math.Round((path.Last() - walk.Target).To2D().magnitude, 3) + " m from the target");
                walkEnd["agent"] = a.View?.AgentASP == null ? null : (JToken)a.View.AgentASP.transform.position.ToString("F2");
                UnitEntityData nearest = Game.Instance.State.Units.Where(u => u != a && !u.Descriptor.State.IsDead && u.IsInGame)
                    .OrderBy(u => (u.Position - a.Position).To2D().magnitude).FirstOrDefault();
                walkEnd["nearestUnit"] = nearest == null ? null : (JToken)(nearest.CharacterName + " at " + Math.Round((nearest.Position - a.Position).To2D().magnitude, 2) + " m, "
                    + Math.Round((nearest.Position - walk.Target).To2D().magnitude, 2) + " m from the target");
                walkEnd["commands"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(" + c.Result + ")" : "")).Cast<object>().ToArray());
                walkEnd["turnLeftMetres"] = turn == null ? (JToken)null : turn.GetRemainingTime() * a.CurrentSpeedMps;
                // Who interrupted the walk: the command log now includes a character with a course under way.
                walkEnd["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(8).Reverse().Cast<object>().ToArray());
            }
            yield return PlaytestSettle(a, 20f, seen, WatchWalk);
            // R33 control: a walk the game interrupted short of its point, walked again by the grounded character from the same
            // start with the game's own click (no Flight course). Does the game alone stop the same distance short?
            if ((string)walkEnd["result"] == "Interrupt" && walkStart.HasValue && walk != null && product.OwnedAltitude(a) == null && turn == null)
            {
                var control = new JObject();
                walkEnd["control"] = control;
                Vector3 goal = walk.Target;
                a.Position = walkStart.Value;
                yield return Seconds(.5f);
                Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, goal, 0, false, false);
                yield return Frames(2);
                var controlMove = a.Commands.Move as Kingmaker.UnitLogic.Commands.UnitMoveTo;
                control["command"] = controlMove == null ? null : (JToken)(controlMove.GetType().Name + (controlMove.CreatedByPlayer ? " player" : ""));
                for (float w = 0f; w < 12f && controlMove != null && !controlMove.IsFinished; w += .1f) yield return Seconds(.1f);
                control["result"] = controlMove == null ? null : (JToken)controlMove.Result.ToString();
                control["toTarget"] = (a.Position - goal).To2D().magnitude;
                control["commandEvents"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(4).Reverse().Cast<object>().ToArray());
            }
            if (row["stoppedAt"] is JArray at)
            {
                row["afterStop"] = new Vector2(a.Position.x - (float)at[0], a.Position.z - (float)at[1]).magnitude;
                row["coursesDroppedByStop"] = ((int?)product.Optional("CoursesDropped") ?? 0) - (int)row["droppedBefore"];
            }
            row["committed"] = product.AimOrdersCommitted - committed;
            row["message"] = product.PlayerMessage;
            row["stage"] = (string)product.Optional("LandWalkStage");
            row["passage"] = (string)product.Optional("PassageDecision");
            row["walkResult"] = (string)product.Optional("LastWalkResult");
            row["rest"] = (a.Position - point).To2D().magnitude;
            row["moved"] = (a.Position - start).To2D().magnitude;
            row["height"] = product.OwnedAltitude(a);
            row["spent"] = turn == null ? 0f : (before - turn.GetRemainingTime()) * speed;
            input.Ui = true;
        }

        // The flyer's own next turn: up to three turn changes; a fight that ended (the enemy out of sight after a course) is
        // started again beside the flyer.
        private IEnumerator PassageOwnTurn(UnitEntityData a, UnitEntityData enemy, Vector3 common, TurnController turn, Action<TurnController> found)
        {
            if (!Game.Instance.Player.IsInCombat && enemy != null)
            {
                enemy.Position = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(GroundOf(a) + (common - GroundOf(a)).normalized * 3f).clampedPosition;
                StartCombat(enemy, a);
                yield return WaitForTurnBased(45f, new JArray());
                turn = null;
            }
            TurnController own = null;
            for (int tries = 0; tries < 3 && (own == null || own.Unit != a || !ReferenceEquals(CurrentTurn, own)); tries++)
                yield return PlaytestNextFlyerTurn(a, own ?? turn, t => own = t);
            if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend"); yield return Seconds(1.5f); }
            found(own ?? turn);
        }

        // Ends the flyer's turn and waits for its next one.
        private IEnumerator PlaytestNextFlyerTurn(UnitEntityData a, TurnController turn, Action<TurnController> found)
        {
            yield return EndTurn(turn);
            TurnController next = null;
            yield return FlyerTurn(a, turn, t => next = t);
            Select(a);
            yield return Seconds(.5f);
            found(next ?? turn);
        }

        // The fight ends (test damage).
        private IEnumerator EndCombatHere(UnitEntityData enemy)
        {
            foreach (var foe in Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList())
                foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f) yield return SecondsRealtime(.25f);
        }
    }
}
