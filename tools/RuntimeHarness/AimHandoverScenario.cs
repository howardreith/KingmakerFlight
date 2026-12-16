using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-C native regression ("s06-aim-handover", run as "s06-aim-handover-open"; owner review of Sprint 06, second
    /// round): what a click approves, and whose the pointer is while the click's route is checked again. In native
    /// turn-based combat on A's turn, A at 3.0 m, with the gesture injected through the product's own input.
    /// <para>
    /// The route check's answer is delayed on purpose: a prefix on the product's own acceptance of a finished search
    /// (FlightAim.Accept, test instrumentation) withholds it while the scenario says so; the product then finds the
    /// finished search again on a later frame, as it does when the pathfinder's callback does not come. The game's
    /// ordinary ground click is the game's own handler for it (ClickGroundHandler.OnClick), called as the pointer
    /// controller calls it; no physical mouse button is pressed. A flyer that "drifts" is moved by setting its position,
    /// as the game's own teleport does, without stopping it.
    /// </para>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator AimHandover(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "aim-handover", ["aimHandover"] = record });
            EnsureMoveOrderCounter();
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wingsA != null && !wingsA.IsOn) wingsA.IsOn = true;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landAimHandoverParticipants", () => LandIfHeld(a, b)));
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
            const string setupName = "aim handover setup: native turn-based combat on A's turn, A at 3.0 m on its Wings, the route check's answer under the test's control";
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

            bool delayInstalled = InstallRouteAnswerDelay();
            setup["routeAnswerEntryFound"] = delayInstalled;

            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady && delayInstalled, setup);
            if (turn?.Unit != a || !delayInstalled) yield break;
            Select(a);
            yield return Seconds(1f);

            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f);
            Vector3 side = Node(GroundOf(a) + Vector3.Cross(Vector3.up, forward).normalized * 2.5f);

            // The product's own route requests are counted, and another search can be started in the call of one
            // (OtherSearch, test instrumentation), for the whole scenario.
            MethodInfo request = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "RequestRoute");
            record["routeRequestEntryFound"] = request != null;
            if (request == null)
            {
                Check("aim handover: the product's route request can be observed", false, record);
                yield break;
            }

            OtherSearch.Unit = a;
            OtherSearch.Point = Node(GroundOf(a) - forward * 2f);
            OtherSearch.Armed = 0;
            harmony.Patch(request, null, new Harmony12.HarmonyMethod(typeof(OtherSearch).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeOtherSearch", () =>
            {
                OtherSearch.Armed = 0;
                harmony.Unpatch(request, Harmony12.HarmonyPatchType.Postfix, harmony.Id);
            }));

            // --- 1. the pointer while the click waits, and the game's own click then ------------------------------------
            var handover = new JObject();
            record["pointerReleased"] = handover;
            yield return GameClickWhileWaiting(a, turn, away, side, false, handover);
            Check("aim handover: while a click waits for its route (the answer withheld), with the button and Ctrl up, Flight does not hold the game's pointer: on every frame of the wait the pointer's tick ran and the click was still waiting",
                (bool?)handover["waitedWithTheClickPending"] == true && (int?)handover["framesPointerHeld"] == 0 && (int?)handover["pointerTicksHeldDuringTheWait"] == 0
                    && (int?)handover["framesObserved"] >= 8 && (int?)handover["framesWaiting"] == (int?)handover["framesObserved"] && (bool?)handover["heldOnTheClickFrame"] == true
                    && (bool?)handover["readoutSaysWaiting"] == true, handover);
            Func<JObject, bool> replaced = o => (bool?)o["pendingAtGameClick"] == true && (bool?)o["gameClickHandled"] == true && (bool?)o["pendingAfterGameClick"] == false && (bool?)o["aimActiveAfterGameClick"] == false
                && ((string)o["lastOrder"] ?? "").Contains("given another order") && (bool?)o["gameMoveOrdered"] == true && (float?)o["movedByTheGamesOrderMetres"] > 0.5f
                && (int?)o["flightOrdersCommitted"] == 0 && (int?)o["superseded"] == 1 && (float?)o["heightAfter"] == 3f && (bool?)o["descentPending"] == false
                // Nothing more was asked of the pathfinder for the cancelled order, and the game's own order was carried through.
                && (int?)o["routeRequestsAfterTheGameClick"] == 0 && (int?)o["askedAgainAfterTheGameClick"] == 0
                // (Arrival by position: the game ends an airborne forced-path move that has arrived with "Interrupt".)
                && (bool?)o["stillMoving"] == false && (float?)o["fromTheTestsPointMetres"] <= 0.45f;
            Check("aim handover: the game's own ground click made during that wait is carried out and replaces the waiting flight order: the character walks to the game's point and reaches it (within its own approach distance), the flight order is cancelled as given another order, Flight asks the pathfinder for nothing more after the click, and nothing of the order is dispatched when the route's answer comes",
                replaced(handover) && (int?)handover["askedAgainBeforeTheGameClick"] == 0, handover);

            // The game's move can end A's turn (its movement is spent): what follows is on A's next turn.
            TurnController next = null;
            yield return NextFlyerTurn(a, turn, t => next = t);
            record["secondTurnIsTheFlyers"] = next?.Unit == a;
            if (next?.Unit != a) yield break;
            turn = next;
            home = Node(GroundOf(a));
            away = Node(GroundOf(a) + forward * 3f);
            side = Node(GroundOf(a) + Vector3.Cross(Vector3.up, forward).normalized * 2.5f);
            OtherSearch.Point = Node(GroundOf(a) - forward * 2f);

            // --- 1b. the same with Flight's waiting search pushed aside on the agent ------------------------------------
            // Another search is started on the flyer's agent in the call of the click's own route request, so Flight's
            // search is taken over and Flight asks again (as it should: the click is still the player's latest word).
            // Then the game's click comes, and the newer order's search is on the agent before Flight's next frame.
            // Flight must ask for nothing more: a repeat of its search now would take the place of the newer order's
            // own search on the same agent (third owner review).
            var displaced = new JObject();
            record["displacedThenReplaced"] = displaced;
            yield return GameClickWhileWaiting(a, turn, away, side, true, displaced);
            Check("aim handover: with the waiting click's search first taken over on the agent (and asked again), the game's own ground click then replaces the flight order, the newer order's search being on the agent before Flight looks again: after that click Flight asks the pathfinder for nothing more, the flight order is cancelled, and the character reaches the game's destination",
                replaced(displaced) && (int?)displaced["otherSearchesStarted"] == 1 && (int?)displaced["askedAgainBeforeTheGameClick"] >= 1 && (bool?)displaced["newerSearchStartedAtOnce"] == true, displaced);

            next = null;
            yield return NextFlyerTurn(a, turn, t => next = t);
            record["thirdTurnIsTheFlyers"] = next?.Unit == a;
            if (next?.Unit != a) yield break;
            turn = next;
            // The line the remaining orders fly along, from where A now is.
            home = Node(GroundOf(a));
            away = Node(GroundOf(a) + forward * 3f);
            record["line"] = new JObject { ["home"] = new JArray(home.x, home.y, home.z), ["away"] = new JArray(away.x, away.y, away.z), ["metres"] = (home - away).To2D().magnitude };

            // --- 2. the same wait with nothing else asked: the order is still made when the answer comes ---------------
            var kept = new JObject();
            record["waitingOrderKept"] = kept;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            yield return AimTo(a, away, 0f, kept, "preview");
            int committedBefore = product.AimOrdersCommitted;
            yield return ClickAndWait(kept, keepCtrl: false, frames: 24);
            kept["committedWhileWithheld"] = product.AimOrdersCommitted - committedBefore;
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.5f);
            kept["committed"] = product.AimOrdersCommitted - committedBefore;
            kept["lastOrder"] = product.AimLastOrder;
            kept["arrival"] = Arrival(a, away, 3f);
            Check("aim handover: with nothing else asked of the character, the click that waited without the pointer is carried out when the route's answer comes (the search does not need the pointer): one order, arrived at its point",
                (bool?)kept["waitedWithTheClickPending"] == true && (int?)kept["framesPointerHeld"] == 0 && (int?)kept["committedWhileWithheld"] == 0 && (int?)kept["committed"] == 1
                    && (bool?)kept["arrival"]["atPoint"] == true && (bool?)kept["arrival"]["atHeight"] == true, kept);

            // --- 3. a height key while the click waits -----------------------------------------------------------------
            var pageUp = new JObject();
            record["heightKeyWhileWaiting"] = pageUp;
            yield return HeightKeysWhileWaiting(a, turn, home, new[] { "ascend" }, pageUp);
            Func<JObject, string> shown = o => (string)o["message"] ?? "";
            // Nothing on the display may say that the height changed because of the cancellation.
            Func<JObject, bool> neutral = o => shown(o).Contains("Pending flight order cancelled") && !shown(o).Contains("height was changed") && !shown(o).Contains("height changed");
            Check("aim handover: Page Up while a level move's click waits for its route (the review's sequence): the click is cancelled, the climb stands, nothing moves, and the turn is charged the climb's metre alone (not the move and a descent back)",
                (string)pageUp["previewSequence"] == "MoveOnly" && (bool?)pageUp["pendingBeforeKeys"] == true && (bool?)pageUp["keysAccepted"] == true && (bool?)pageUp["pendingAfterKeys"] == false
                    && ((string)pageUp["lastOrder"] ?? "").Contains("a newer height command was given") && (int?)pageUp["committed"] == 0 && (int?)pageUp["flightMovesIssued"] == 0
                    && (float?)pageUp["movedMetres"] < 0.05f && (float?)pageUp["heightAfter"] == 4f && Math.Abs((float)pageUp["spentMetres"] - 1f) <= 0.01f && (int?)pageUp["heightSupersessions"] == 1, pageUp);

            var upAndDown = new JObject();
            record["heightKeysAwayAndBackWhileWaiting"] = upAndDown;
            yield return HeightKeysWhileWaiting(a, turn, home, new[] { "descend", "ascend" }, upAndDown);
            Check("aim handover: Page Down and Page Up while the click waits (the height changed away and back): the click is cancelled all the same; nothing moves and the turn is charged the two key presses alone",
                (bool?)upAndDown["pendingBeforeKeys"] == true && (bool?)upAndDown["keysAccepted"] == true && (bool?)upAndDown["pendingAfterKeys"] == false
                    && ((string)upAndDown["lastOrder"] ?? "").Contains("a newer height command was given") && (int?)upAndDown["committed"] == 0 && (int?)upAndDown["flightMovesIssued"] == 0
                    && (float?)upAndDown["movedMetres"] < 0.05f && (float?)upAndDown["heightAfter"] == (float?)upAndDown["heightBefore"] && Math.Abs((float)upAndDown["spentMetres"] - 2f) <= 0.01f
                    && (int?)upAndDown["heightSupersessions"] == 1, upAndDown);

            var refusedKey = new JObject();
            record["refusedHeightKeyWhileWaiting"] = refusedKey;
            yield return HeightKeysWhileWaiting(a, turn, home, new[] { "ascend" }, refusedKey, leaveBeforeKeysMetres: 0.5f);
            Check("aim handover: a Page Up that is refused while the click waits (too little movement left for the climb) cancels the click as well: nothing moves, the height stays, and nothing is charged",
                (bool?)refusedKey["pendingBeforeKeys"] == true && (bool?)refusedKey["keysAccepted"] == false && (bool?)refusedKey["pendingAfterKeys"] == false
                    && ((string)refusedKey["lastOrder"] ?? "").Contains("a newer height command was given") && (int?)refusedKey["committed"] == 0 && (int?)refusedKey["flightMovesIssued"] == 0
                    && (float?)refusedKey["movedMetres"] < 0.05f && (float?)refusedKey["heightAfter"] == (float?)refusedKey["heightBefore"] && Math.Abs((float)refusedKey["spentAfterKeysMetres"]) <= 0.001f, refusedKey);

            Check("aim handover: the display after a Page Up that was carried out while a click waited still shows that key's own message (the height it flew to and the movement it spent) from the keys' own handler, with one neutral line added, \"Pending flight order cancelled.\"; nothing says the height was changed by the cancellation",
                (bool?)pageUp["keysByTheirOwnHandler"] == true && shown(pageUp).Contains("flying at 4.0 m") && shown(pageUp).Contains("of movement spent") && neutral(pageUp), pageUp);
            Check("aim handover: the display after a Page Up that was refused while a click waited still shows the refusal itself (not enough movement left), with the same neutral line added; it does not say the height changed, which it did not",
                (bool?)refusedKey["keysByTheirOwnHandler"] == true && (bool?)refusedKey["keysAccepted"] == false && shown(refusedKey).Contains("not enough movement left") && neutral(refusedKey)
                    && (float?)refusedKey["heightAfter"] == (float?)refusedKey["heightBefore"], refusedKey);

            // --- 4. the height changed away and back during the walk ---------------------------------------------------
            var travel = new JObject();
            record["heightKeysDuringTheWalk"] = travel;
            yield return HeightKeysDuringTheWalk(a, turn, home, travel);
            // Sprint 08: the climb before the keys leaves A at a height that is not whole; the later cases count in whole
            // metres from 3.0 m (test positioning, with a comfortable budget).
            SetRemainingMetres(a, turn, 9f);
            travel["backTo3"] = product.TrySetAltitude(a, 3f) ?? "ok";
            yield return Seconds(1f);
            SetRemainingMetres(a, turn, 9f);
            // Sprint 08 (revised expectations): the climb is flown along the way, so part of it is made before the keys; the
            // first key ends the order's height following (the newer instruction stands) and the flight goes on level.
            float climbedBeforeKeys = ((float?)travel["heightAtKeys"] ?? 0f) - ((float?)travel["heightBefore"] ?? 0f);
            Check("aim handover: an order to move and climb a metre on the way, with Page Up and Page Down pressed during the flight: the flight is completed level from the height the keys left, the order's height following ends at the first key (the newer height instruction stands), its marker goes at the first key, and the turn is charged the walk, the climb earned before the keys and the two key presses",
                (string)travel["previewSequence"] == "Diagonal" && (int?)travel["committed"] == 1 && (bool?)travel["orderRunningAtKeys"] == true && (bool?)travel["keysAccepted"] == true
                    && ((string)travel["lastOrder"] ?? "").Contains("arrived")
                    // The last key's own receipt is still on the display when the order ends, with the order's line under it.
                    && (bool?)travel["keysByTheirOwnHandler"] == true && ((string)travel["messageAfterKeys"] ?? "").Contains("of movement spent")
                    && ((string)travel["messageAtArrival"] ?? "").Contains("of movement spent") && ((string)travel["messageAtArrival"] ?? "").Contains("arrived")
                    && (bool?)travel["arrival"]["atPoint"] == true && climbedBeforeKeys > 0.01f && climbedBeforeKeys < 0.99f
                    && Math.Abs(((float?)travel["heightAfter"] ?? 0f) - ((float?)travel["heightAtKeys"] ?? 9f)) < 0.01f && (int?)travel["settlements"] == 1
                    && (string)travel["markerEnd"] == "a newer height command" && (bool?)travel["markerGoneAfterFirstKey"] == true && (int?)travel["heightSupersessions"] == 1
                    && Math.Abs((float)travel["spentMetres"] - ((float)travel["routeMetres"] + 2f + climbedBeforeKeys)) <= 0.07f, travel);

            // --- 4b. a second click while Ctrl is still held ------------------------------------------------------------
            var second = new JObject();
            record["secondClickWhileCtrlHeld"] = second;
            yield return SecondClickWhileCtrlHeld(a, turn, home, away, second);

            // --- 5. a flyer that is not where its route was measured from ---------------------------------------------
            var drift = new JObject();
            record["drift"] = drift;
            yield return Drift(a, turn, home, away, drift);

            // --- 5b. another search on the flyer's own agent while Flight's is under way --------------------------------
            var competing = new JObject();
            record["competingSearch"] = competing;
            yield return CompetingSearch(a, turn, home, away, competing);

            // --- 6. the screen's edge with the game's edge scrolling on ----------------------------------------------
            var edge = new JObject();
            record["edgeScrolling"] = edge;
            yield return EdgeScrollWhileAiming(a, turn, home, away, edge);

            // --- 7. where the hints are -------------------------------------------------------------------------------
            var hints = new JObject();
            record["hints"] = hints;
            yield return HintsAtResolutions(a, turn, home, away, hints);

            record["turnReplacementsSeen"] = TurnReplacements;
            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            Check("aim handover: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
        }

        /// <summary>Ends the flyer's current turn and waits for its next one (other units' turns are ended).</summary>
        private IEnumerator NextFlyerTurn(UnitEntityData a, TurnController turn, Action<TurnController> found)
        {
            yield return EndTurn(turn);
            TurnController next = null;
            for (int round = 0; round < 3 && next?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, next ?? turn, t => seen = t);
                if (seen != null) next = seen;
            }

            if (next?.Unit == a)
            {
                Select(a);
                yield return Seconds(1f);
            }

            found(next?.Unit == a ? next : null);
        }

        private int AskedAgain()
        {
            float value = Field(product.AimRouteDeliveries ?? "", "askedAgain=");
            return float.IsNaN(value) ? 0 : (int)value;
        }

        /// <summary>
        /// A level flight order is clicked with the route check's answer withheld, the button and Ctrl come up, and the
        /// game's own ground click is made during the wait. With <paramref name="displaceFirst"/>, another search is
        /// started on the flyer's agent in the call of the click's route request, so that Flight's search has already
        /// been taken over once (and asked again) when the game's click comes.
        /// </summary>
        private IEnumerator GameClickWhileWaiting(UnitEntityData a, TurnController turn, Vector3 flightPoint, Vector3 gamePoint, bool displaceFirst, JObject into)
        {
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.3f);
            yield return AimTo(a, flightPoint, 0f, into, "preview");
            int askedBefore = AskedAgain(), fired = OtherSearch.Fired;
            if (displaceFirst) OtherSearch.Armed = 1;
            yield return ClickAndWait(into, keepCtrl: false, frames: 24);
            OtherSearch.Armed = 0;
            into["otherSearchesStarted"] = OtherSearch.Fired - fired;
            into["askedAgainBeforeTheGameClick"] = AskedAgain() - askedBefore;
            int committedBefore = product.AimOrdersCommitted, supersededBefore = product.AimOrdersSuperseded, movesBefore = MoveOrderCounter.Moves.Count;
            Vector3 beforeGameClick = a.Position;
            into["pendingAtGameClick"] = product.AimCommitPending;
            // In turn-based combat the game's move walks the acting character as far as the turn's movement goes, and
            // along the path the game itself has worked out for it (which can lead to its prediction for the desktop's
            // pointer rather than to the test's point: runs 20261211T180329Z-184813Z). The turn is left 9 m (test setup)
            // so the walk is never cut short by the budget, and arrival is judged at the end of that path.
            SetRemainingMetres(a, turn, 9f);
            int requestsAtClick = OtherSearch.Requests, askedAtClick = AskedAgain();
            Kingmaker.UnitLogic.Commands.UnitMoveTo gameOrder = null;
            try
            {
                // The player move the game's ground click gives one character: a UnitMoveTo to the point, created by
                // the player, run on its command list (what ClickGroundHandler.RunCommand does for each character).
                // The handler and its formation step are not called: in turn-based combat the handler walks to the end
                // of the path the game has predicted for the desktop's real pointer (run 20261211T175446Z: 9.4 m
                // elsewhere), and the formation step places the character on a formation position around the point
                // (run 20261211T180329Z: 5.3 m from the move it was given).
                // A straight forced path to the point: in turn-based combat a player move otherwise follows the path the
                // game has predicted for the desktop's pointer (runs 20261211T185223Z/185441Z: 9 m the other way).
                var playerMove = new Kingmaker.UnitLogic.Commands.UnitMoveTo(gamePoint, 0.3f)
                {
                    CreatedByPlayer = true,
                    ForcedPath = new Pathfinding.ForcedPath(new List<Vector3> { a.Position, gamePoint }),
                };
                into["gameClickBy"] = "UnitMoveTo created by the player on a straight forced path, run on the character's commands";
                a.Commands.Run(playerMove);
                gameOrder = playerMove;
                bool handled = MoveOrderCounter.Moves.Count > movesBefore;

                into["gameClickHandled"] = handled;
                if (displaceFirst)
                {
                    // The newer order's own search, started on the agent at once (the game starts it with the order's
                    // first tick, which can come before or after Flight's next frame): Flight's waiting search has been
                    // taken over by the time Flight looks again. Flight must cancel, and must not ask again first. In
                    // run 20261211T151209Z, without this, the game's search had not yet started when Flight looked, and
                    // the product before the correction passed.
                    a.View.AgentASP.FindPath(gamePoint, null, null, false, 0);
                    into["newerSearchStartedAtOnce"] = true;
                }
            }
            catch (Exception exception)
            {
                into["gameClickError"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Frames(4);
            into["pendingAfterGameClick"] = product.AimCommitPending;
            into["aimActiveAfterGameClick"] = product.AimActive;
            into["lastOrder"] = product.AimLastOrder;
            into["messageAfterGameClick"] = product.PlayerMessage;
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 8f && (w < 1f || a.View.MovementAgent.IsReallyMoving); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.6f); // past the route check's own 1.5 s: nothing of the waiting order is left to come
            // Measured from the order the test gave (the move counter also sees the game's click prediction, which runs
            // moves on a temporary command list towards the desktop's pointer).
            into["gameMoveOrdered"] = gameOrder != null;
            into["movedByTheGamesOrderMetres"] = (a.Position - beforeGameClick).To2D().magnitude;
            into["fromTheTestsPointMetres"] = gameOrder == null ? (float?)null : (a.Position - gamePoint).To2D().magnitude;
            // The end of the path the game's order walked (the movement agent's path), and how far the character stands from it.
            Vector3? walkedTo = null;
            try
            {
                List<Vector3> path = a.View.AgentASP.Path?.vectorPath;
                if (path != null && path.Count > 0) walkedTo = path[path.Count - 1];
            }
            catch (Exception)
            {
                walkedTo = null;
            }

            into["gameOrderPathEnd"] = walkedTo.HasValue ? new JArray(walkedTo.Value.x, walkedTo.Value.y, walkedTo.Value.z) : null;
            into["fromItsDestinationMetres"] = gameOrder == null ? (float?)null : walkedTo.HasValue ? (a.Position - walkedTo.Value).To2D().magnitude : (a.Position - gamePoint).To2D().magnitude;
            into["gameOrderResult"] = gameOrder?.Result.ToString();
            into["stillMoving"] = a.View.MovementAgent.IsReallyMoving;
            // Every route request the product made after the game's click (its own entry, counted by the test), and how
            // many searches it says it asked again.
            into["routeRequestsAfterTheGameClick"] = OtherSearch.Requests - requestsAtClick;
            into["askedAgainAfterTheGameClick"] = AskedAgain() - askedAtClick;
            into["flightOrdersCommitted"] = product.AimOrdersCommitted - committedBefore;
            into["superseded"] = product.AimOrdersSuperseded - supersededBefore;
            into["supersededBy"] = product.AimLastSuperseded;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["descentPending"] = product.AimDescentPending;
        }

        /// <summary>
        /// The click with the route check's answer withheld, then the button up and (unless kept) Ctrl up, and the given
        /// number of frames observed: on how many the click was still waiting, on how many Flight held the pointer's tick.
        /// </summary>
        private IEnumerator ClickAndWait(JObject into, bool keepCtrl, int frames)
        {
            RouteAnswer.Withheld = true;
            RouteAnswer.Calls = 0;
            int heldBefore = product.AimPointerTicksHeld;
            AimInjector.ConfirmOnce = true;
            yield return Frames(2);
            int clickFrame = AimInjector.ConfirmFrame;
            if (!keepCtrl) AimInjector.Modifier = false;
            // Two frames for the release to be read (the button was down for the click's frame only).
            yield return Frames(2);
            into["heldOnTheClickFrame"] = clickFrame > 0 && product.AimPointerHeldOnFrame(clickFrame);
            int heldAtRelease = product.AimPointerTicksHeld;
            int waiting = 0, held = 0, capturing = 0, observed = 0;
            // Well inside the 1.5 s the product gives the route check, whatever the frame rate.
            for (float t = 0f; observed < frames && t < 0.7f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                observed++;
                if (product.AimCommitPending) waiting++;
                if (product.AimCapturing) capturing++;
                if (product.AimPointerHeldOnFrame(Time.frameCount - 1)) held++;
            }

            into["framesObserved"] = observed;
            into["framesWaiting"] = waiting;
            into["framesCapturing"] = capturing;
            into["framesPointerHeld"] = held;
            into["pointerTicksHeldDuringTheWait"] = product.AimPointerTicksHeld - heldAtRelease;
            into["pointerTicksHeldAtTheClick"] = heldAtRelease - heldBefore;
            into["routeAnswersWithheld"] = RouteAnswer.Calls;
            into["waitedWithTheClickPending"] = product.AimCommitPending && RouteAnswer.Calls > 0;
            string[] readout = product.ReadoutLines() ?? new string[0];
            into["readoutWhileWaiting"] = new JArray(readout);
            // While the click waits the readout names the one way left to cancel it (not "release Ctrl").
            into["readoutSaysWaiting"] = readout.Any(l => l.Contains("checking the route") && l.Contains("Esc")) && !readout.Any(l => l.Contains("Release Ctrl"));
        }

        private IEnumerator HeightKeysWhileWaiting(UnitEntityData a, TurnController turn, Vector3 point, string[] keys, JObject into, float? leaveBeforeKeysMetres = null)
        {
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            into["heightBefore"] = product.OwnedAltitude(a);
            yield return AimTo(a, point, 0f, into, "preview");
            into["previewSequence"] = (string)into["preview"]["sequence"];
            into["previewCostMetres"] = (float?)into["preview"]["costMetres"];
            int committed = product.AimOrdersCommitted, moves = MoveOrderCounter.Count, heights = product.AimHeightSupersessions, segments = product.AimSegmentsIssued;
            Vector3 at = a.Position;
            float speed = a.CurrentSpeedMps, before = LiveRemaining(a, turn);
            yield return ClickAndWait(into, keepCtrl: false, frames: 6);
            into["pendingBeforeKeys"] = product.AimCommitPending;
            // For a key that is to be refused: the turn is left too little movement for it (test setup, after the click).
            if (leaveBeforeKeysMetres.HasValue) SetRemainingMetres(a, turn, leaveBeforeKeysMetres.Value);
            float beforeKeys = LiveRemaining(a, turn);
            var outcomes = new JArray();
            into["keys"] = outcomes;
            bool accepted = true;
            foreach (string key in keys)
            {
                JObject pressed = PressHeightKey(a, key);
                outcomes.Add(pressed);
                accepted &= (bool?)pressed["accepted"] == true;
                yield return Frames(3);
                // What the display shows once Flight has dealt with its waiting order: the key's own message must be there.
                pressed["messageThreeFramesLater"] = product.PlayerMessage;
            }

            into["keysAccepted"] = accepted;
            into["keysByTheirOwnHandler"] = outcomes.OfType<JObject>().All(o => (bool?)o["byTheKeysOwnHandler"] == true);
            into["message"] = product.PlayerMessage;
            into["pendingAfterKeys"] = product.AimCommitPending;
            into["lastOrder"] = product.AimLastOrder;
            RouteAnswer.Withheld = false;
            yield return Seconds(2f);
            into["committed"] = product.AimOrdersCommitted - committed;
            into["moveOrders"] = MoveOrderCounter.Count - moves;
            // Flight's own moves: none may be issued. (The counter above also counts the game's click prediction, which
            // runs a move on a temporary command list whenever the pointer is the game's and has moved.)
            into["flightMovesIssued"] = product.AimSegmentsIssued - segments;
            into["movedMetres"] = (a.Position.To2D() - at.To2D()).magnitude;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["spentMetres"] = (before - LiveRemaining(a, turn)) * speed;
            into["spentAfterKeysMetres"] = (beforeKeys - LiveRemaining(a, turn)) * speed;
            into["heightSupersessions"] = product.AimHeightSupersessions - heights;
            // Back to 3.0 m for what follows (an ordinary altitude change, test setup).
            if (product.OwnedAltitude(a) != 3f)
            {
                SetRemainingMetres(a, turn, 9f);
                into["backTo3"] = product.TrySetAltitude(a, 3f) ?? "ok";
                yield return Seconds(0.7f);
            }
        }

        private IEnumerator HeightKeysDuringTheWalk(UnitEntityData a, TurnController turn, Vector3 point, JObject into)
        {
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            into["heightBefore"] = product.OwnedAltitude(a);
            yield return AimTo(a, point, 13f, into, "preview");
            into["previewSequence"] = (string)into["preview"]["sequence"];
            into["routeMetres"] = (float?)into["preview"]["routeMetres"];
            int committed = product.AimOrdersCommitted, settlements = product.Settlements, heights = product.AimHeightSupersessions;
            float speed = a.CurrentSpeedMps, before = LiveRemaining(a, turn);
            Vector3 from = a.Position;
            yield return CommitAim(a, point, 13f, into);
            into["committed"] = product.AimOrdersCommitted - committed;
            for (float w = 0f; w < 1.5f && (a.Position - from).To2D().magnitude < 0.8f; w += Time.unscaledDeltaTime) yield return null;
            into["keysAtMetres"] = (a.Position - from).To2D().magnitude;
            into["orderRunningAtKeys"] = product.AimDescentPending;
            into["markerBeforeKeys"] = product.AimOrderMarker != null;
            into["heightAtKeys"] = product.OwnedAltitude(a);
            var outcomes = new JArray();
            into["keys"] = outcomes;
            bool accepted = true;
            foreach (string key in new[] { "ascend", "descend" })
            {
                JObject pressed = PressHeightKey(a, key);
                pressed["orderRunning"] = product.AimDescentPending;
                outcomes.Add(pressed);
                accepted &= (bool?)pressed["accepted"] == true;
                yield return Frames(2);
                if (key == "ascend") into["markerGoneAfterFirstKey"] = product.AimOrderMarker == null;
            }

            into["keysAccepted"] = accepted;
            into["keysByTheirOwnHandler"] = outcomes.OfType<JObject>().All(o => (bool?)o["byTheKeysOwnHandler"] == true);
            into["messageAfterKeys"] = product.PlayerMessage;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.02f) yield return Seconds(0.02f);
            // What the display shows as the order ends (before the key's message has run its four seconds).
            into["messageAtArrival"] = product.PlayerMessage;
            yield return Seconds(0.7f);
            into["lastOrder"] = product.AimLastOrder;
            into["markerEnd"] = product.AimLastOrderMarkerEnd;
            into["arrival"] = Arrival(a, point, 3f);
            into["heightAfter"] = product.OwnedAltitude(a);
            into["settlements"] = product.Settlements - settlements;
            into["spentMetres"] = (before - LiveRemaining(a, turn)) * speed;
            into["heightSupersessions"] = product.AimHeightSupersessions - heights;
        }

        private static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

        // The movement left on the unit's live turn (the kept turn object may have been replaced; SetRemainingMetres).
        private static float LiveRemaining(UnitEntityData unit, TurnController turn)
        {
            TurnController live = CurrentTurn;
            return (live != null && live.Unit == unit ? live : turn).GetRemainingTime();
        }

        /// <summary>
        /// After a confirmed click, Ctrl stays down and a second click is made (a double click, or a click after the
        /// mouse has moved on to another point): for a height change made at once, and for an order that is travelling.
        /// The second click must not reach the game (the pointer's tick is held on its frames, and on every frame until
        /// Ctrl comes up), must start no aim and no order, and the first order must be carried out untouched; with Ctrl
        /// up the pointer is the game's again on the next frame, and a new press of Ctrl aims again. No physical button
        /// is pressed: that the game sees nothing is shown by its pointer's tick not running.
        /// </summary>
        private IEnumerator SecondClickWhileCtrlHeld(UnitEntityData a, TurnController turn, Vector3 home, Vector3 away, JObject into)
        {
            Func<Vector3> farEnd = () => (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
            var cases = new JArray();
            into["cases"] = cases;
            foreach (bool travelling in new[] { false, true })
            {
                var one = new JObject { ["travelling"] = travelling };
                cases.Add(one);
                yield return ReleaseAim();
                SetRemainingMetres(a, turn, 9f);
                yield return Seconds(0.5f);
                float from = product.OwnedAltitude(a) ?? 3f;
                float height = from >= 4f ? from - 1f : from + 1f;
                Vector3 target = travelling ? farEnd() : a.Position;
                Vector3 elsewhere = Node(GroundOf(a) + Vector3.Cross(Vector3.up, Level(home - away)) * 2.5f);
                yield return AimTo(a, target, height > from ? 13f : -13f, one, "preview");
                one["previewSequence"] = (string)one["preview"]["sequence"];
                int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, superseded = product.AimOrdersSuperseded, segments = product.AimSegmentsIssued;
                int requests = OtherSearch.Requests;
                Vector3 start = a.Position;
                // The first click; Ctrl stays down.
                AimInjector.ConfirmOnce = true;
                int observed = 0, held = 0, aiming = 0;
                for (float w = 0f; w < 2.5f && product.AimOrdersCommitted == committed && product.AimOrdersRefused == refused; w += Time.unscaledDeltaTime) yield return null;
                one["committedByTheFirstClick"] = product.AimOrdersCommitted - committed;
                int firstFrame = AimInjector.ConfirmFrame;
                one["heldAfterConfirm"] = product.AimHeldAfterConfirm;
                // The mouse moves on to another point, and the button goes down again.
                AimInjector.Ground = new Vector3(elsewhere.x, a.Position.y - (product.OwnedAltitude(a) ?? 0f), elsewhere.z);
                AimInjector.PointerY = AimPointerY + 60f;
                for (int f = 0; f < 4; f++)
                {
                    yield return null;
                    observed++;
                    if (product.AimPointerHeldOnFrame(Time.frameCount - 1)) held++;
                    if (product.AimActive) aiming++;
                }

                one["orderRunningAtTheSecondClick"] = product.AimDescentPending;
                AimInjector.ConfirmOnce = true;
                for (int f = 0; f < 8; f++)
                {
                    yield return null;
                    observed++;
                    if (product.AimPointerHeldOnFrame(Time.frameCount - 1)) held++;
                    if (product.AimActive) aiming++;
                }

                int secondFrame = AimInjector.ConfirmFrame;
                one["secondClickAfterTheFirst"] = secondFrame > firstFrame;
                one["pointerHeldOnTheSecondClick"] = secondFrame > firstFrame && product.AimPointerHeldOnFrame(secondFrame) && product.AimPointerHeldOnFrame(secondFrame + 1);
                one["framesObserved"] = observed;
                one["framesPointerHeld"] = held;
                one["framesWithAnAim"] = aiming;
                one["stillHeldAfterConfirm"] = product.AimHeldAfterConfirm;
                // Ctrl stays down until the order is over (the travelling one arrives), then comes up.
                for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
                one["heldWhenTheOrderEnded"] = product.AimPointerHeldOnFrame(Time.frameCount - 1) && product.AimHeldAfterConfirm;
                AimInjector.Modifier = false;
                AimInjector.PointerY = AimPointerY;
                // Each of the first three frames after Ctrl comes up (the injector supplies "Ctrl up" from the next frame on).
                int upFrom = Time.frameCount + 1;
                yield return Frames(4);
                var heldAfterUp = new JArray();
                for (int f = upFrom; f < upFrom + 3; f++) heldAfterUp.Add(product.AimPointerHeldOnFrame(f));
                one["pointerHeldOnTheFramesAfterCtrlUp"] = heldAfterUp;
                // On the first of them the pointer's tick can still read the injected input of the frame before (the
                // injector supplies a frame's input in its own Update, which may come after the tick): only the second
                // and third frames tell what the product does with "Ctrl up". Real input is read in the frame itself.
                one["pointerFreeOnTheFirstFrameAfterCtrlUp"] = !(bool)heldAfterUp[0];
                one["pointerFreeOnceCtrlIsUp"] = !(bool)heldAfterUp[1] && !(bool)heldAfterUp[2] && !product.AimHeldAfterConfirm;
                yield return Seconds(0.5f);
                one["committed"] = product.AimOrdersCommitted - committed;
                one["refused"] = product.AimOrdersRefused - refused;
                one["superseded"] = product.AimOrdersSuperseded - superseded;
                one["flightMovesIssued"] = product.AimSegmentsIssued - segments;
                one["routeRequests"] = OtherSearch.Requests - requests;
                one["lastOrder"] = product.AimLastOrder;
                one["arrival"] = Arrival(a, travelling ? target : start, height);
                one["movedMetres"] = (a.Position - start).To2D().magnitude;
                // A new press of Ctrl is a new gesture.
                yield return AimTo(a, farEnd(), 0f, one, "newPress");
                one["aimsAgainOnANewPress"] = (bool?)one["newPress"]["active"] == true;
                yield return ReleaseAim();
            }

            List<JObject> all = cases.OfType<JObject>().ToList();
            Func<JObject, bool> owned = o => (int?)o["committedByTheFirstClick"] == 1 && (bool?)o["heldAfterConfirm"] == true && (bool?)o["secondClickAfterTheFirst"] == true
                && (bool?)o["pointerHeldOnTheSecondClick"] == true && (int?)o["framesPointerHeld"] == (int?)o["framesObserved"] && (int?)o["framesWithAnAim"] == 0
                && (bool?)o["stillHeldAfterConfirm"] == true && (bool?)o["heldWhenTheOrderEnded"] == true
                && (int?)o["committed"] == 1 && (int?)o["refused"] == 0 && (int?)o["superseded"] == 0 && (bool?)o["arrival"]["atPoint"] == true && (bool?)o["arrival"]["atHeight"] == true;
            Check("aim second click: after a height change confirmed and made at once, with Ctrl still down, a second click at another point does not reach the game (its pointer's tick is held on the click and on every frame until Ctrl comes up), starts no aim and no order, and the character stays where it is at the new height",
                all.Count == 2 && (string)all[0]["previewSequence"] == "VerticalOnly" && owned(all[0]) && (int?)all[0]["flightMovesIssued"] == 0 && (float?)all[0]["movedMetres"] < 0.05f, all.Count > 0 ? all[0] : into);
            Check("aim second click: during an order that is travelling, with Ctrl still down, a second click at another point does not reach the game either, starts no aim and no order, and replaces nothing: the first order arrives at its point and height",
                all.Count == 2 && (bool?)all[1]["orderRunningAtTheSecondClick"] == true && owned(all[1]), all.Count > 1 ? all[1] : into);
            Check("aim second click: once Ctrl is up the pointer is the game's again within one frame (its tick runs on the second and third frames after Ctrl comes up, sampled one by one; the first can still carry the test's injected input of the frame before), and a new press of Ctrl starts a new aim",
                all.Count == 2 && all.All(o => (bool?)o["pointerFreeOnceCtrlIsUp"] == true && (bool?)o["aimsAgainOnANewPress"] == true), cases);

            // Only the press the click was made with is kept. Here Ctrl comes up while the click's route is checked
            // (the answer withheld), and is pressed again over the interface, where it is no gesture of Flight's; then
            // the answer comes and the order is confirmed with that other press down.
            var other = new JObject();
            into["anotherPressDuringTheCheck"] = other;
            yield return ReleaseAim();
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            Vector3 point = farEnd();
            yield return AimTo(a, point, 0f, other, "preview");
            int before = product.AimOrdersCommitted;
            yield return ClickAndWait(other, keepCtrl: false, frames: 6);
            AimInjector.OverUi = true;
            AimInjector.Modifier = true;
            yield return Frames(3);
            other["waitingWithTheNewPress"] = product.AimCommitPending;
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 2.5f && product.AimOrdersCommitted == before; w += Time.unscaledDeltaTime) yield return null;
            yield return Frames(3);
            other["committed"] = product.AimOrdersCommitted - before;
            other["heldAfterConfirm"] = product.AimHeldAfterConfirm;
            other["pointerHeldOverTheInterface"] = product.AimPointerHeldOnFrame(Time.frameCount - 1);
            AimInjector.OverUi = false;
            yield return Frames(4);
            other["pointerHeldOverTheWorld"] = product.AimPointerHeldOnFrame(Time.frameCount - 1);
            other["aimStarted"] = product.AimActive;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            AimInjector.Modifier = false;
            yield return Seconds(0.5f);
            other["arrival"] = Arrival(a, point, product.OwnedAltitude(a) ?? 3f);
            Check("aim second click: a Ctrl pressed anew over the interface while the click's route is checked is not kept as Flight's when the order is then confirmed: with that Ctrl down the pointer's tick runs, over the interface and back over the world, no aim starts, and the order arrives",
                (bool?)other["waitedWithTheClickPending"] == true && (bool?)other["waitingWithTheNewPress"] == true && (int?)other["committed"] == 1 && (bool?)other["heldAfterConfirm"] == false
                    && (bool?)other["pointerHeldOverTheInterface"] == false && (bool?)other["pointerHeldOverTheWorld"] == false && (bool?)other["aimStarted"] == false
                    && (bool?)other["arrival"]["atPoint"] == true, other);

            // The same new press, but the click is refused: the flyer is 9 cm farther from the point when the route's
            // answer comes, so the order would cost more than was shown (the drift fixture). The old aim must not come
            // back under the new press: no preview, the pointer not held, and a further click approves nothing
            // (fourth owner review). With the original press kept down, the same refusal keeps its preview and a second
            // click approves the new cost: "aim drift: a second click on that preview approves the new cost".
            var refusedOther = new JObject();
            into["refusedUnderAnotherPress"] = refusedOther;
            yield return ReleaseAim();
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            point = farEnd();
            yield return AimTo(a, point, 13f, refusedOther, "preview");
            int committedR = product.AimOrdersCommitted, refusedR = product.AimOrdersRefused, segmentsR = product.AimSegmentsIssued, requestsR = OtherSearch.Requests;
            yield return ClickAndWait(refusedOther, keepCtrl: false, frames: 6);
            AimInjector.OverUi = true;
            AimInjector.Modifier = true;
            yield return Frames(3);
            refusedOther["waitingWithTheNewPress"] = product.AimCommitPending;
            refusedOther["nudgedMetres"] = Nudge(a, Level(a.Position - point), 0.09f);
            Vector3 stood = a.Position;
            yield return Frames(2);
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 2.5f && product.AimCommitPending; w += Time.unscaledDeltaTime) yield return null;
            refusedOther["refused"] = product.AimOrdersRefused - refusedR;
            refusedOther["lastOrder"] = product.AimLastOrder;
            refusedOther["aimAfterTheRefusal"] = product.AimActive;
            refusedOther["previewDrawnAfterTheRefusal"] = product.AimPreviewDrawn;
            refusedOther["pointerHeldOverTheInterface"] = product.AimPointerHeldOnFrame(Time.frameCount - 1);
            // Back over the world, the new press still down, and a click there.
            AimInjector.OverUi = false;
            yield return Frames(3);
            int heldBeforeClick = 0;
            for (int f = 0; f < 3; f++) { yield return null; if (product.AimPointerHeldOnFrame(Time.frameCount - 1)) heldBeforeClick++; }
            refusedOther["framesPointerHeldOverTheWorld"] = heldBeforeClick;
            AimInjector.ConfirmOnce = true;
            yield return Frames(4);
            int clickFrame = AimInjector.ConfirmFrame;
            refusedOther["pointerHeldOnTheFurtherClick"] = clickFrame > 0 && product.AimPointerHeldOnFrame(clickFrame);
            refusedOther["aimAfterTheFurtherClick"] = product.AimActive;
            refusedOther["commitPendingAfterTheFurtherClick"] = product.AimCommitPending;
            yield return Seconds(2f);
            AimInjector.Modifier = false;
            yield return Seconds(0.3f);
            refusedOther["committed"] = product.AimOrdersCommitted - committedR;
            refusedOther["flightMovesIssued"] = product.AimSegmentsIssued - segmentsR;
            refusedOther["routeRequestsAfterTheClick"] = OtherSearch.Requests - requestsR;
            refusedOther["movedSinceTheNudgeMetres"] = (a.Position - stood).To2D().magnitude;
            Check("aim second click: a click refused (the order would now cost more) while a Ctrl pressed anew over the interface is down leaves no aim and no preview; the pointer is not held, over the interface or back over the world, and a further click there approves nothing: no order, no move",
                (bool?)refusedOther["waitedWithTheClickPending"] == true && (bool?)refusedOther["waitingWithTheNewPress"] == true && (int?)refusedOther["refused"] == 1
                    && ((string)refusedOther["lastOrder"] ?? "").Contains("would cost more than was shown")
                    && (bool?)refusedOther["aimAfterTheRefusal"] == false && (bool?)refusedOther["previewDrawnAfterTheRefusal"] == false
                    && (bool?)refusedOther["pointerHeldOverTheInterface"] == false && (int?)refusedOther["framesPointerHeldOverTheWorld"] == 0
                    && (bool?)refusedOther["pointerHeldOnTheFurtherClick"] == false && (bool?)refusedOther["aimAfterTheFurtherClick"] == false
                    && (bool?)refusedOther["commitPendingAfterTheFurtherClick"] == false && (int?)refusedOther["committed"] == 0 && (int?)refusedOther["flightMovesIssued"] == 0
                    && (float?)refusedOther["movedSinceTheNudgeMetres"] < 0.02f, refusedOther);
        }

        /// <summary>
        /// One flight key for the selected flyer through the keys' own handler (FlightApi.KeyCommand: the command for the
        /// selection and the message the key shows; no key delivery), or, on a build without it, the bare command.
        /// Whether it was carried out is read from the height.
        /// </summary>
        private JObject PressHeightKey(UnitEntityData a, string key)
        {
            float? before = product.OwnedAltitude(a);
            bool? handled = product.TryKeyCommand(key);
            string text = null;
            if (!handled.HasValue) text = Outcome(a, key)?.Text;
            float? after = product.OwnedAltitude(a);
            return new JObject
            {
                ["key"] = key, ["byTheKeysOwnHandler"] = handled == true, ["heightBefore"] = before, ["heightAfter"] = after, ["accepted"] = before != after,
                ["text"] = text, ["messageAtOnce"] = product.PlayerMessage,
            };
        }

        /// <summary>The flyer's position set a few centimetres along <paramref name="direction"/> (as the game's own teleport sets it; nothing is stopped).</summary>
        private static float Nudge(UnitEntityData unit, Vector3 direction, float metres)
        {
            Vector3 before = unit.Position;
            Vector3 step = new Vector3(direction.x, 0f, direction.z).normalized * metres;
            unit.Position = before + step;
            return (unit.Position - before).To2D().magnitude;
        }

        private IEnumerator Drift(UnitEntityData a, TurnController turn, Vector3 home, Vector3 away, JObject into)
        {
            // Which end of the line A is at now, and so which it flies to.
            Func<Vector3> farEnd = () => (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
            Func<Vector3, Vector3> awayFrom = from => Level(a.Position - from);

            // (a) the shown quote follows the flyer.
            var shown = new JObject();
            into["shownQuoteFollows"] = shown;
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            Vector3 point = farEnd();
            yield return AimTo(a, point, 13f, shown, "before");
            float route0 = (float?)shown["before"]["routeMetres"] ?? 0f, cost0 = (float?)shown["before"]["costMetres"] ?? 0f;
            shown["nudgedMetres"] = Nudge(a, awayFrom(point), 0.09f);
            yield return Frames(6);
            float[] drawn = product.AimPreviewRoute;
            shown["after"] = new JObject { ["active"] = product.AimActive, ["routeMetres"] = product.AimRouteMetres, ["costMetres"] = product.AimCostMetres, ["label"] = product.AimLabel };
            shown["routeGrewMetres"] = (product.AimRouteMetres ?? 0f) - route0;
            shown["costGrewMetres"] = (product.AimCostMetres ?? 0f) - cost0;
            shown["routeStartsAtTheFlyerMetres"] = drawn == null || drawn.Length < 3 ? (float?)null : new Vector2(drawn[0] - a.Position.x, drawn[2] - a.Position.z).magnitude;
            shown["stillNudged"] = (a.Position - point).To2D().magnitude;
            yield return ReleaseAim();
            Check("aim drift: a flyer that stands 9 cm farther from the destination than where its route was found is shown the route and the cost from where it stands (9 cm more), before any click",
                (bool?)shown["after"]["active"] == true && Math.Abs((float)shown["nudgedMetres"] - 0.09f) < 0.002f && Math.Abs((float)shown["routeGrewMetres"] - 0.09f) <= 0.01f
                    && Math.Abs((float)shown["costGrewMetres"] - 0.09f) <= 0.01f && (float?)shown["routeStartsAtTheFlyerMetres"] <= 0.002f, shown);

            // (b) exactly the displayed total, then 9 cm farther while the click waits: refused before anything moves.
            var exact = new JObject();
            into["exactBudgetThenFarther"] = exact;
            yield return DriftOrder(a, turn, farEnd(), 13f, exactBudget: true, nudgeMetres: 0.09f, awayFromPoint: true, into: exact);
            Check("aim handover: while a click waits with Ctrl still held, the pointer stays Flight's: its tick was held on every frame of the wait",
                (bool?)exact["waitedWithTheClickPending"] == true && (int?)exact["framesObserved"] >= 3 && (int?)exact["framesPointerHeld"] == (int?)exact["framesObserved"], exact);
            Check("aim drift: approved with exactly its displayed total, then 9 cm farther from the destination while the click waits (the review's counterexample): the order is refused before anything moves, for the movement it would now need; no walk, no height change, nothing charged",
                (bool?)exact["previewAllowed"] == true && (bool?)exact["pendingAtNudge"] == true && Math.Abs((float)exact["nudgedMetres"] - 0.09f) < 0.002f && (int?)exact["committed"] == 0 && (int?)exact["refused"] == 1
                    && ((string)exact["lastOrder"] ?? "").Contains("not enough movement left") && (int?)exact["flightMovesIssued"] == 0 && (float?)exact["movedAfterNudgeMetres"] < 0.02f
                    && (float?)exact["heightAfter"] == (float?)exact["heightBefore"] && Math.Abs((float)exact["spentMetres"]) <= 0.001f, exact);
            yield return ReleaseAim();

            // (c) movement to spare, 9 cm farther while the click waits: approval is asked again, then given.
            var again = new JObject();
            into["dearerNeedsApprovalAgain"] = again;
            yield return DriftOrder(a, turn, farEnd(), 13f, exactBudget: false, nudgeMetres: 0.09f, awayFromPoint: true, into: again);
            again["previewAfterRefusal"] = new JObject { ["active"] = product.AimActive, ["routeMetres"] = product.AimRouteMetres, ["costMetres"] = product.AimCostMetres, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel };
            float dearer = product.AimCostMetres ?? 0f, dearerRoute = product.AimRouteMetres ?? 0f;
            int committedBefore = product.AimOrdersCommitted, settlementsBefore = product.Settlements;
            float speed = a.CurrentSpeedMps, before = LiveRemaining(a, turn);
            Vector3 target = farEnd();
            float heightTarget = (product.OwnedAltitude(a) ?? 3f) + 1f;
            yield return CommitAim(a, target, 13f, again, "secondClick");
            for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.7f);
            again["secondCommitted"] = product.AimOrdersCommitted - committedBefore;
            again["secondLastOrder"] = product.AimLastOrder;
            again["secondSpentMetres"] = (before - LiveRemaining(a, turn)) * speed;
            again["secondArrival"] = Arrival(a, target, heightTarget);
            again["secondSettlement"] = product.Settlements > settlementsBefore ? product.LastSettlement : null;
            again["secondSettledRouteMetres"] = product.Settlements > settlementsBefore ? Field(product.LastSettlement, "route=") : (float?)null;
            again["dearerCostMetres"] = dearer;
            again["dearerRouteMetres"] = dearerRoute;
            Check("aim drift: with movement to spare, 9 cm farther while the click waits: the order is not carried out at a cost that was never shown; it is refused as dearer than shown, nothing moves, and the preview shows the new cost",
                (bool?)again["previewAllowed"] == true && (bool?)again["pendingAtNudge"] == true && (int?)again["committed"] == 0 && (int?)again["refused"] == 1
                    && ((string)again["lastOrder"] ?? "").Contains("would cost more than was shown") && (int?)again["flightMovesIssued"] == 0 && (float?)again["movedAfterNudgeMetres"] < 0.02f
                    && Math.Abs((float)again["spentMetres"]) <= 0.001f && (bool?)again["previewAfterRefusal"]["active"] == true && (bool?)again["previewAfterRefusal"]["allowed"] == true
                    && Math.Abs(dearer - ((float)again["displayedTotalMetres"] + 0.09f)) <= 0.01f, again);
            Check("aim drift: a second click on that preview approves the new cost: the order is carried out from where the flyer stands, arrives at its point and height, is settled against the route as walked from there, and costs no more than the new total",
                (int?)again["secondCommitted"] == 1 && (bool?)again["secondArrival"]["atPoint"] == true && (bool?)again["secondArrival"]["atHeight"] == true
                    && (float?)again["secondSpentMetres"] <= dearer + 0.001f && (float?)again["secondSpentMetres"] > 1f
                    && again["secondSettledRouteMetres"].Type != JTokenType.Null && Math.Abs((float)again["secondSettledRouteMetres"] - dearerRoute) <= 0.001f, again);

            // (d) exactly the displayed total, then 9 cm nearer while the click waits: the approved order, cheaper.
            var nearer = new JObject();
            into["nearerIsStillApproved"] = nearer;
            yield return DriftOrder(a, turn, farEnd(), -13f, exactBudget: true, nudgeMetres: 0.09f, awayFromPoint: false, into: nearer);
            for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.7f);
            float[] nearerPoint = nearer.Value<JArray>("point").ToObject<float[]>();
            nearer["arrival"] = Arrival(a, new Vector3(nearerPoint[0], nearerPoint[1], nearerPoint[2]), (float)nearer["heightBefore"] - 1f);
            nearer["spentAfterArrivalMetres"] = ((float)nearer["remainingSecondsBefore"] - LiveRemaining(a, turn)) * a.CurrentSpeedMps;
            nearer["settlement"] = product.LastSettlement;
            nearer["settledRouteMetres"] = Field(product.LastSettlement ?? "", "route=");
            Check("aim drift: approved with exactly its displayed total, then 9 cm nearer the destination while the click waits: it is still the approved order; it is carried out, settled against the shorter route it walks, arrives at its point and height, and costs no more than was shown",
                (bool?)nearer["previewAllowed"] == true && (bool?)nearer["pendingAtNudge"] == true && (int?)nearer["committed"] == 1 && (int?)nearer["refused"] == 0
                    && (bool?)nearer["arrival"]["atPoint"] == true && (bool?)nearer["arrival"]["atHeight"] == true
                    && (float?)nearer["spentAfterArrivalMetres"] <= (float)nearer["displayedTotalMetres"] + 0.001f
                    && Math.Abs((float)nearer["settledRouteMetres"] - ((float)nearer["routeMetres"] - 0.09f)) <= 0.01f, nearer);
        }

        /// <summary>One aimed order whose flyer is moved while the click waits for its route; the outcome of that click.</summary>
        private IEnumerator DriftOrder(UnitEntityData a, TurnController turn, Vector3 point, float pixels, bool exactBudget, float nudgeMetres, bool awayFromPoint, JObject into)
        {
            SetRemainingMetres(a, turn, 9f);
            yield return ReleaseAim();
            yield return Seconds(0.5f);
            into["point"] = new JArray(point.x, point.y, point.z);
            into["heightBefore"] = product.OwnedAltitude(a);
            yield return AimTo(a, point, pixels, into, "probe");
            float route = (float?)into["probe"]["routeMetres"] ?? 0f, total = (float?)into["probe"]["costMetres"] ?? 0f;
            if (exactBudget)
            {
                SetRemainingMetres(a, turn, total + 0.0002f);
                yield return Frames(6);
            }

            into["routeMetres"] = route;
            into["displayedTotalMetres"] = total;
            into["previewAllowed"] = product.AimAllowed && product.AimCostMetres.HasValue && Math.Abs(product.AimCostMetres.Value - total) < 0.0001f;
            into["label"] = product.AimLabel;
            int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, moves = MoveOrderCounter.Count, segments = product.AimSegmentsIssued;
            float speed = a.CurrentSpeedMps, before = LiveRemaining(a, turn);
            into["remainingSecondsBefore"] = before;
            into["remainingAtClickMetres"] = before * speed;
            // Ctrl stays down, as a player's would who is still looking at the preview.
            yield return ClickAndWait(into, keepCtrl: true, frames: 4);
            into["pendingAtNudge"] = product.AimCommitPending;
            Vector3 direction = Level(a.Position - point) * (awayFromPoint ? 1f : -1f);
            into["nudgedMetres"] = Nudge(a, direction, nudgeMetres);
            Vector3 nudged = a.Position;
            yield return Frames(3);
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 2.5f && product.AimCommitPending; w += Time.unscaledDeltaTime) yield return null;
            yield return Frames(6);
            into["committed"] = product.AimOrdersCommitted - committed;
            into["refused"] = product.AimOrdersRefused - refused;
            into["lastOrder"] = product.AimLastOrder;
            yield return Seconds(0.4f);
            into["moveOrders"] = MoveOrderCounter.Count - moves;
            into["flightMovesIssued"] = product.AimSegmentsIssued - segments;
            into["movedAfterNudgeMetres"] = (a.Position - nudged).To2D().magnitude;
            into["heightAfter"] = product.OwnedAltitude(a);
            into["spentMetres"] = (before - LiveRemaining(a, turn)) * speed;
        }

        /// <summary>
        /// The game's pathfinder answers one search at a time for each character's movement agent: when another search
        /// is started on the same agent (the game's own click prediction does that for the acting character whenever
        /// the pointer has moved), the earlier one is cancelled if it is still being calculated, and otherwise returned
        /// without its smoothing and without its callback (Seeker.StartPathInternal, Seeker.OnPathComplete). Here that
        /// other search is started by the test on the flyer's own agent (UnitMovementAgent.FindPath, the method the
        /// product and the game both use) in the very call in which Flight asks for its route (a postfix on the
        /// product's request, test instrumentation), once or twice in a row, for a preview and for a click. Each
        /// preview must show the route an undisturbed aim shows, and each click must be carried out.
        /// </summary>
        private IEnumerator CompetingSearch(UnitEntityData a, TurnController turn, Vector3 home, Vector3 away, JObject into)
        {
            const string name = "aim route: another search started on the flyer's own movement agent in the call in which Flight asks for its route (as the game's click prediction starts one; the pathfinder then cancels Flight's search or returns it unsmoothed and unanswered) changes nothing: the previews show the route an undisturbed aim shows and none is refused, and the clicks are carried out and arrive at their point and height";
            Func<Vector3> farEnd = () => (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
            OtherSearch.Unit = a;
            OtherSearch.Point = Node(GroundOf(a) + Vector3.Cross(Vector3.up, Level(home - away)) * 2f);
            OtherSearch.Armed = 0;
            yield return ReleaseAim();
            SetRemainingMetres(a, turn, 9f);
            yield return Seconds(0.5f);
            Vector3 point = farEnd();
            yield return AimTo(a, point, 13f, into, "undisturbed");
            float control = (float?)into["undisturbed"]["routeMetres"] ?? 0f;
            into["undisturbedRouteMetres"] = control;
            yield return ReleaseAim();
            yield return Seconds(0.3f);

            var previews = new JArray();
            into["previews"] = previews;
            foreach (int times in new[] { 1, 1, 2, 1 })
            {
                var one = new JObject { ["otherSearches"] = times };
                previews.Add(one);
                int fired = OtherSearch.Fired;
                OtherSearch.Armed = times;
                yield return AimTo(a, point, 13f, one, "preview");
                for (int f = 0; f < 90 && product.AimActive && product.AimRouteMetres == null && (product.AimLabel ?? "").Contains("finding"); f++) yield return null;
                yield return Frames(10);
                OtherSearch.Armed = 0;
                one["otherSearchesStarted"] = OtherSearch.Fired - fired;
                one["otherSearchError"] = OtherSearch.LastError;
                one["active"] = product.AimActive;
                one["routeMetres"] = product.AimRouteMetres;
                one["allowed"] = product.AimAllowed;
                one["label"] = product.AimLabel;
                one["routeState"] = product.AimRouteState;
                one["delivery"] = product.AimRouteDelivery;
                one["sameAsUndisturbed"] = product.AimRouteMetres.HasValue && Math.Abs(product.AimRouteMetres.Value - control) <= 0.02f;
                yield return ReleaseAim();
                yield return Seconds(0.3f);
            }

            var clicks = new JArray();
            into["clicks"] = clicks;
            foreach (int times in new[] { 1, 2 })
            {
                var one = new JObject { ["otherSearches"] = times };
                clicks.Add(one);
                SetRemainingMetres(a, turn, 9f);
                Vector3 target = farEnd();
                float from = product.OwnedAltitude(a) ?? 3f;
                float height = from >= 4f ? 3f : 4f;
                yield return AimTo(a, target, height > from ? 13f : -13f, one, "preview");
                int committed = product.AimOrdersCommitted, refused = product.AimOrdersRefused, fired = OtherSearch.Fired;
                OtherSearch.Armed = times;
                yield return CommitAim(a, target, 13f, one);
                for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
                yield return Seconds(0.7f);
                OtherSearch.Armed = 0;
                one["otherSearchesStarted"] = OtherSearch.Fired - fired;
                one["committed"] = product.AimOrdersCommitted - committed;
                one["refused"] = product.AimOrdersRefused - refused;
                one["lastOrder"] = product.AimLastOrder;
                one["delivery"] = product.AimRouteDelivery;
                one["arrival"] = Arrival(a, target, height);
            }

            // Not run here: an agent that takes no search at all because it waits for a path of its own (FindPath
            // returns nothing). A stand-in put in the agent's pending-path slot did not hold in the game (run
            // 20261211T075438Z: the agent answered as usual), so that handling is covered by its unit test only.
            into["deliveries"] = product.AimRouteDeliveries;
            List<JObject> shown = previews.OfType<JObject>().ToList(), made = clicks.OfType<JObject>().ToList();
            Check(name,
                control > 1f && shown.Count == 4 && shown.All(o => (int?)o["otherSearchesStarted"] == (int?)o["otherSearches"] && (bool?)o["active"] == true && (bool?)o["allowed"] == true && (bool?)o["sameAsUndisturbed"] == true)
                    && made.Count == 2 && made.All(o => (int?)o["otherSearchesStarted"] == (int?)o["otherSearches"] && (int?)o["committed"] == 1 && (int?)o["refused"] == 0
                        && (bool?)o["arrival"]["atPoint"] == true && (bool?)o["arrival"]["atHeight"] == true), into);
        }

        /// <summary>Test only: counts the product's route requests, and when armed starts another search on the unit's own movement agent right after one.</summary>
        private static class OtherSearch
        {
            public static UnitEntityData Unit;
            public static Vector3 Point;
            public static int Armed, Fired;

            /// <summary>Every call of the product's route request since the postfix was installed.</summary>
            public static int Requests;
            public static string LastError;

            private static void After()
            {
                Requests++;
                if (Armed <= 0 || Unit == null) return;
                Armed--;
                try
                {
                    Unit.View.AgentASP.FindPath(Point, null, null, false, 0);
                    Fired++;
                }
                catch (Exception exception)
                {
                    LastError = exception.GetType().Name + ": " + exception.Message;
                }
            }
        }

        /// <summary>
        /// The gesture raises its target by pushing the pointer against the screen's top edge, where the game's
        /// screen-edge scrolling (on by default; switched on here) moves the camera. The camera's own reading of the
        /// pointer at the edge (CameraRig.GetCameraScrollShiftByMouse) is replaced for this stage by the test: "pushed
        /// against the top edge" while it says so, nothing otherwise (no physical pointer is at the edge). Before and
        /// after the aim that reading must scroll the camera; while the aim is shaped it must not.
        /// </summary>
        private IEnumerator EdgeScrollWhileAiming(UnitEntityData a, TurnController turn, Vector3 home, Vector3 away, JObject into)
        {
            MethodInfo reading = typeof(Kingmaker.View.CameraRig).GetMethod("GetCameraScrollShiftByMouse", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            into["cameraReadingFound"] = reading != null;
            Kingmaker.View.CameraRig rig = Game.Instance.UI.GetCameraRig();
            if (reading == null || rig == null)
            {
                Check("aim edge: with the game's screen-edge scrolling on, the camera scrolls from the screen's edge before and after an aim and not while the aim is shaped", false, into);
                yield break;
            }

            bool was = Kingmaker.UI.SettingsUI.SettingsRoot.Instance.ScreenEdgeScrolling.CurrentValue;
            into["screenEdgeScrollingBefore"] = was;
            Kingmaker.UI.SettingsUI.SettingsRoot.Instance.ScreenEdgeScrolling.CurrentValue = true;
            EdgePush.Active = true;
            EdgePush.On = false;
            harmony.Patch(reading, new Harmony12.HarmonyMethod(typeof(EdgePush).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)), null);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeEdgePush", () =>
            {
                EdgePush.Active = false;
                EdgePush.On = false;
                harmony.Unpatch(reading, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                Kingmaker.UI.SettingsUI.SettingsRoot.Instance.ScreenEdgeScrolling.CurrentValue = was;
            }));
            yield return ReleaseAim();
            SetRemainingMetres(a, turn, 9f);
            Select(a);

            // Before the aim: the edge scrolls the camera (the control).
            Focus(a);
            yield return Seconds(0.4f);
            Vector3 c0 = rig.transform.position;
            EdgePush.On = true;
            yield return Seconds(0.5f);
            EdgePush.On = false;
            into["scrolledBeforeTheAimMetres"] = (rig.transform.position - c0).magnitude;

            // While the aim is shaped, the pointer pushed against the top edge.
            Focus(a);
            yield return Seconds(0.3f);
            Vector3 point = (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
            yield return AimTo(a, point, 13f, into, "aim");
            Focus(a);
            yield return Frames(3);
            int heldBefore = product.AimEdgeScrollsHeld;
            float? targetBefore = product.AimTarget;
            float[] groundBefore = product.AimGround;
            Vector3 c1 = rig.transform.position;
            AimInjector.PointerY = Screen.height - 1f;
            EdgePush.On = true;
            yield return Seconds(0.7f);
            EdgePush.On = false;
            float[] groundAfter = product.AimGround;
            into["aimActive"] = product.AimActive;
            into["targetBefore"] = targetBefore;
            into["targetAfter"] = product.AimTarget;
            into["pinnedPointMovedMetres"] = groundBefore == null || groundAfter == null ? (float?)null
                : new Vector3(groundAfter[0] - groundBefore[0], groundAfter[1] - groundBefore[1], groundAfter[2] - groundBefore[2]).magnitude;
            into["cameraMovedWhileAimingMetres"] = (rig.transform.position - c1).magnitude;
            into["edgeReadingsSetAside"] = product.AimEdgeScrollsHeld - heldBefore;
            into["label"] = product.AimLabel;
            yield return Shot("edge-aiming-at-the-top-edge");
            AimInjector.PointerY = AimPointerY;
            yield return ReleaseAim();

            // After the aim: the edge scrolls the camera again.
            yield return Frames(3);
            Vector3 c2 = rig.transform.position;
            EdgePush.On = true;
            yield return Seconds(0.5f);
            EdgePush.On = false;
            into["scrolledAfterTheAimMetres"] = (rig.transform.position - c2).magnitude;
            into["edgeReadingsForced"] = EdgePush.Calls;
            EdgePush.Active = false;
            Kingmaker.UI.SettingsUI.SettingsRoot.Instance.ScreenEdgeScrolling.CurrentValue = was;
            Focus(a);
            yield return Seconds(0.3f);
            Check("aim edge: with the game's screen-edge scrolling on, the camera scrolls from the screen's edge before and after an aim and not while the aim is shaped: pushed against the top edge the target height rises, the pinned point stays where it is, and the view stays on it",
                (float?)into["scrolledBeforeTheAimMetres"] > 0.2f && (float?)into["scrolledAfterTheAimMetres"] > 0.2f && (bool?)into["aimActive"] == true
                    && (float?)into["targetAfter"] >= (float?)into["targetBefore"] + 1f && (float?)into["pinnedPointMovedMetres"] == 0f
                    && (float?)into["cameraMovedWhileAimingMetres"] < 0.01f && (int?)into["edgeReadingsSetAside"] > 5, into);
        }

        /// <summary>Test only: the camera's reading of the pointer at the screen's edge, while a stage owns it.</summary>
        private static class EdgePush
        {
            public static bool Active, On;

            public static int Calls;

            private static bool Before(ref Vector2 __result)
            {
                if (!Active) return true;
                __result = On ? new Vector2(0f, 1f) : Vector2.zero;
                if (On)
                {
                    Calls++;
                    // As the game's own reading does when the pointer is at the edge: the camera stops following a unit.
                    Game.Instance?.CameraController?.Follower?.Release();
                }

                return false;
            }
        }

        /// <summary>
        /// The readout with its hints, idle and while aiming, at several screen sizes in turn-based combat: where it is
        /// drawn, whether it is wholly on screen, and whether any element of the game's interface lies under it (the
        /// game's own interface raycast at a grid of points of the readout's box). A still of each.
        /// </summary>
        private IEnumerator HintsAtResolutions(UnitEntityData a, TurnController turn, Vector3 home, Vector3 away, JObject into)
        {
            int width = Screen.width, height = Screen.height;
            bool fullScreen = Screen.fullScreen;
            into["original"] = width + "x" + height + (fullScreen ? " full screen" : " windowed");
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreScreenSize", () => Screen.SetResolution(width, height, fullScreen)));
            yield return ReleaseAim();
            SetRemainingMetres(a, turn, 9f);
            var sizes = new List<int[]> { new[] { width, height }, new[] { 1280, 720 }, new[] { 1920, 1080 }, new[] { 1366, 768 }, new[] { 1024, 768 } };
            var seen = new JArray();
            into["sizes"] = seen;
            foreach (int[] size in sizes.Where(s => s[0] <= Screen.currentResolution.width && s[1] <= Screen.currentResolution.height).GroupBy(s => s[0] + "x" + s[1]).Select(g => g.First()))
            {
                if (Screen.width != size[0] || Screen.height != size[1])
                {
                    Screen.SetResolution(size[0], size[1], fullScreen);
                    yield return Seconds(1.5f);
                }

                var one = new JObject { ["asked"] = size[0] + "x" + size[1], ["screen"] = Screen.width + "x" + Screen.height };
                seen.Add(one);
                Select(a);
                Focus(a);
                yield return Seconds(0.5f);
                one["idle"] = Readout(a);
                Focus(a);
                yield return null;
                yield return Shot("hint-" + Screen.width + "x" + Screen.height + "-idle");
                Vector3 point = (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
                yield return AimTo(a, point, 13f, one, "aim");
                one["aiming"] = Readout(a);
                Focus(a);
                yield return null;
                yield return Shot("hint-" + Screen.width + "x" + Screen.height + "-aiming");
                yield return ReleaseAim();
            }

            if (Screen.width != width || Screen.height != height)
            {
                Screen.SetResolution(width, height, fullScreen);
                yield return Seconds(1.5f);
            }

            into["restored"] = Screen.width + "x" + Screen.height;
            List<JObject> all = seen.OfType<JObject>().ToList();
            Func<JObject, bool> clear = r => (bool?)r["drawnThisMoment"] == true && (bool?)r["whollyOnScreen"] == true && (bool?)r["inTheUpperLeft"] == true && ((JArray)r["interfaceUnderIt"]).Count == 0;
            Check("aim hints: in turn-based combat with the flyer selected and no aim, the gesture is named in the flyer's own line of the altitude readout in the upper left (\"Ctrl + mouse to aim\"), at each of at least three screen sizes; the readout is wholly on screen, and no element of the game's interface lies under it",
                all.Select(o => (string)o["screen"]).Distinct().Count() >= 3 && all.All(o => clear((JObject)o["idle"]) && (bool?)o["idle"]["namesTheGesture"] == true && (bool?)o["idle"]["aimingLines"] == false), seen);
            Check("aim hints: while aiming there, the readout adds how to set the height and how to confirm or cancel; still wholly on screen in the upper left with nothing of the game's interface under it; the aim's own label is at the aerial endpoint",
                all.Select(o => (string)o["screen"]).Distinct().Count() >= 3 && all.All(o => clear((JObject)o["aiming"]) && (bool?)o["aiming"]["namesTheGesture"] == true && (bool?)o["aiming"]["aimingLines"] == true
                    && (bool?)o["aim"]["active"] == true), seen);
            Check("aim hints: the screen size the run started with was restored", Screen.width == width && Screen.height == height, into);
        }

        private JObject Readout(UnitEntityData a)
        {
            float[] rect = product.ReadoutRect;
            string[] lines = product.ReadoutLines() ?? new string[0];
            var under = new JArray();
            var unseen = new JArray();
            if (rect != null && rect.Length == 4 && EventSystem.current != null)
            {
                var hits = new List<RaycastResult>();
                var seenNames = new HashSet<string>();
                for (int ix = 0; ix <= 6; ix++)
                {
                    for (int iy = 0; iy <= 2; iy++)
                    {
                        // The readout's box is in pixels from the top left; the interface's raycast, from the bottom left.
                        var pointer = new PointerEventData(EventSystem.current) { position = new Vector2(rect[0] + rect[2] * ix / 6f, Screen.height - (rect[1] + rect[3] * iy / 2f)) };
                        hits.Clear();
                        EventSystem.current.RaycastAll(pointer, hits);
                        foreach (RaycastResult hit in hits.Where(h => h.module is GraphicRaycaster && h.gameObject != null))
                        {
                            // Something drawn: an interface element that can be seen (a transparent catch-all layer is listed apart).
                            Graphic graphic = hit.gameObject.GetComponent<Graphic>();
                            bool visible = graphic != null && graphic.enabled && graphic.color.a > 0.02f;
                            if (seenNames.Add(hit.gameObject.name)) (visible ? under : unseen).Add(hit.gameObject.name);
                        }
                    }
                }
            }

            string flyerLine = lines.FirstOrDefault(l => l.StartsWith(a.CharacterName + " flying at", StringComparison.Ordinal));
            return new JObject
            {
                ["rect"] = rect == null ? null : new JArray(rect), ["screen"] = new JArray(Screen.width, Screen.height), ["lines"] = new JArray(lines),
                ["drawnThisMoment"] = rect != null && Time.frameCount - product.ReadoutFrame <= 2,
                ["whollyOnScreen"] = rect != null && rect[0] >= 0f && rect[1] >= 0f && rect[0] + rect[2] <= Screen.width && rect[1] + rect[3] <= Screen.height,
                // The upper left: its bottom edge above the screen's middle (the game's bars are along the bottom).
                ["inTheUpperLeft"] = rect != null && rect[0] < Screen.width * 0.1f && rect[1] + rect[3] < Screen.height * 0.5f,
                ["namesTheGesture"] = flyerLine != null && flyerLine.Contains("Ctrl + mouse to aim"),
                ["aimingLines"] = lines.Any(l => l.StartsWith("Aiming:", StringComparison.Ordinal)) && lines.Any(l => l.Contains("Click to fly") && l.Contains("Esc")),
                ["interfaceUnderIt"] = under,
                ["transparentLayersUnderIt"] = unseen,
            };
        }

        /// <summary>Test only: withholds the product's acceptance of a finished route search while the scenario says so.</summary>
        private bool InstallRouteAnswerDelay()
        {
            MethodInfo accept = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethod("Accept", BindingFlags.Static | BindingFlags.NonPublic);
            if (accept != null)
            {
                harmony.Patch(accept, new Harmony12.HarmonyMethod(typeof(RouteAnswer).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)), null);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeRouteAnswerDelay", () =>
                {
                    RouteAnswer.Withheld = false;
                    harmony.Unpatch(accept, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                }));
            }

            return accept != null;
        }

        private static class RouteAnswer
        {
            public static bool Withheld;
            public static Action AtAnswer;

            public static int Calls;

            public static Action<Pathfinding.Path> Capture;

            private static bool Before(Pathfinding.Path path)
            {
                Capture?.Invoke(path);
                AtAnswer?.Invoke();
                if (!Withheld) return true;
                Calls++;
                return false;
            }
        }
    }

}
