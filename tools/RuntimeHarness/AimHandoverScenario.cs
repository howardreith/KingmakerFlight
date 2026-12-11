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

            MethodInfo accept = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethod("Accept", BindingFlags.Static | BindingFlags.NonPublic);
            setup["routeAnswerEntryFound"] = accept != null;
            if (accept != null)
            {
                harmony.Patch(accept, new Harmony12.HarmonyMethod(typeof(RouteAnswer).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)), null);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeRouteAnswerDelay", () =>
                {
                    RouteAnswer.Withheld = false;
                    harmony.Unpatch(accept, Harmony12.HarmonyPatchType.Prefix, harmony.Id);
                }));
            }

            Check(setupName, TurnBasedReady() && turn?.Unit == a && ReachedStep(a, 3f) && product.AimReady && accept != null, setup);
            if (turn?.Unit != a || accept == null) yield break;
            Select(a);
            yield return Seconds(1f);

            Vector3 home = Node(GroundOf(a)), away = Node(GroundOf(a) + forward * 3f);
            Vector3 side = Node(GroundOf(a) + Vector3.Cross(Vector3.up, forward).normalized * 2.5f);

            // --- 1. the pointer while the click waits, and the game's own click then ------------------------------------
            var handover = new JObject();
            record["pointerReleased"] = handover;
            SetRemainingMetres(a, turn, 9f);
            yield return AimTo(a, away, 0f, handover, "preview");
            yield return ClickAndWait(handover, keepCtrl: false, frames: 24);
            int committedBefore = product.AimOrdersCommitted, supersededBefore = product.AimOrdersSuperseded, movesBefore = MoveOrderCounter.Moves.Count;
            Vector3 beforeGameClick = a.Position;
            handover["pendingAtGameClick"] = product.AimCommitPending;
            // In turn-based combat the game's click walks the acting character along its own predicted path, as far as
            // the turn's movement goes: the turn is left 2.5 m for it (test setup), so the walk stays near the spot.
            SetRemainingMetres(a, turn, 2.5f);
            try
            {
                // The game's handler for an ordinary click on the ground, as its pointer controller calls it. In
                // turn-based combat it walks the acting character along the path the game has predicted for the
                // pointer; with no such path (the desktop's pointer is not over the world) it does nothing, and the
                // handler's own next step is called instead (ClickGroundHandler.MoveSelectedUnitsToPoint, which runs
                // the same player move for each selected character).
                bool handled = new ClickGroundHandler().OnClick(null, side, 0, false, false);
                handover["gameClickBy"] = "ClickGroundHandler.OnClick";
                if (!handled && MoveOrderCounter.Moves.Count == movesBefore)
                {
                    MethodInfo move = typeof(ClickGroundHandler).GetMethod("MoveSelectedUnitsToPoint", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Vector3), typeof(bool) }, null);
                    handover["gameClickBy"] = "ClickGroundHandler.MoveSelectedUnitsToPoint (the handler had no predicted path)";
                    move.Invoke(null, new object[] { side, false });
                    handled = MoveOrderCounter.Moves.Count > movesBefore;
                }

                handover["gameClickHandled"] = handled;
            }
            catch (Exception exception)
            {
                handover["gameClickError"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Frames(4);
            handover["pendingAfterGameClick"] = product.AimCommitPending;
            handover["aimActiveAfterGameClick"] = product.AimActive;
            handover["lastOrder"] = product.AimLastOrder;
            RouteAnswer.Withheld = false;
            for (float w = 0f; w < 8f && (w < 1f || a.View.MovementAgent.IsReallyMoving); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1.6f); // past the route check's own 1.5 s: nothing of the waiting order is left to come
            KeyValuePair<string, Vector3> gameMove = MoveOrderCounter.Moves.Skip(movesBefore).LastOrDefault(m => m.Key == a.UniqueId);
            handover["gameMoveOrdered"] = gameMove.Key != null;
            handover["movedByTheGamesOrderMetres"] = (a.Position - beforeGameClick).To2D().magnitude;
            handover["fromItsDestinationMetres"] = gameMove.Key == null ? (float?)null : (a.Position - gameMove.Value).To2D().magnitude;
            handover["flightOrdersCommitted"] = product.AimOrdersCommitted - committedBefore;
            handover["superseded"] = product.AimOrdersSuperseded - supersededBefore;
            handover["supersededBy"] = product.AimLastSuperseded;
            handover["heightAfter"] = product.OwnedAltitude(a);
            handover["descentPending"] = product.AimDescentPending;
            Check("aim handover: while a click waits for its route (the answer withheld), with the button and Ctrl up, Flight does not hold the game's pointer: on every frame of the wait the pointer's tick ran and the click was still waiting",
                (bool?)handover["waitedWithTheClickPending"] == true && (int?)handover["framesPointerHeld"] == 0 && (int?)handover["pointerTicksHeldDuringTheWait"] == 0
                    && (int?)handover["framesObserved"] >= 8 && (int?)handover["framesWaiting"] == (int?)handover["framesObserved"] && (bool?)handover["heldOnTheClickFrame"] == true
                    && (bool?)handover["readoutSaysWaiting"] == true, handover);
            Check("aim handover: the game's own ground click made during that wait is carried out and replaces the waiting flight order: the character walks to the game's point, the flight order is cancelled as given another order, and nothing of it is dispatched when the route's answer comes",
                (bool?)handover["pendingAtGameClick"] == true && (bool?)handover["gameClickHandled"] == true && (bool?)handover["pendingAfterGameClick"] == false && (bool?)handover["aimActiveAfterGameClick"] == false
                    && ((string)handover["lastOrder"] ?? "").Contains("given another order") && (bool?)handover["gameMoveOrdered"] == true && (float?)handover["movedByTheGamesOrderMetres"] > 0.5f
                    && (int?)handover["flightOrdersCommitted"] == 0 && (int?)handover["superseded"] == 1
                    && (float?)handover["heightAfter"] == 3f && (bool?)handover["descentPending"] == false, handover);

            // The game's move can end A's turn (its movement is spent): everything after this is on A's next turn.
            yield return EndTurn(turn);
            TurnController next = null;
            for (int round = 0; round < 3 && next?.Unit != a; round++)
            {
                TurnController seen = null;
                yield return FlyerTurn(a, next ?? turn, t => seen = t);
                if (seen != null) next = seen;
            }

            record["secondTurnIsTheFlyers"] = next?.Unit == a;
            if (next?.Unit != a) yield break;
            turn = next;
            Select(a);
            yield return Seconds(1f);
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
            committedBefore = product.AimOrdersCommitted;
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
            Check("aim handover: Page Up while a level move's click waits for its route (the review's sequence): the click is cancelled, the climb stands, nothing moves, and the turn is charged the climb's metre alone (not the move and a descent back)",
                (string)pageUp["previewSequence"] == "MoveOnly" && (bool?)pageUp["pendingBeforeKeys"] == true && (bool?)pageUp["keysAccepted"] == true && (bool?)pageUp["pendingAfterKeys"] == false
                    && ((string)pageUp["lastOrder"] ?? "").Contains("height was changed since the click") && (int?)pageUp["committed"] == 0 && (int?)pageUp["flightMovesIssued"] == 0
                    && (float?)pageUp["movedMetres"] < 0.05f && (float?)pageUp["heightAfter"] == 4f && Math.Abs((float)pageUp["spentMetres"] - 1f) <= 0.01f && (int?)pageUp["heightSupersessions"] == 1, pageUp);

            var upAndDown = new JObject();
            record["heightKeysAwayAndBackWhileWaiting"] = upAndDown;
            yield return HeightKeysWhileWaiting(a, turn, home, new[] { "descend", "ascend" }, upAndDown);
            Check("aim handover: Page Down and Page Up while the click waits (the height changed away and back): the click is cancelled all the same; nothing moves and the turn is charged the two key presses alone",
                (bool?)upAndDown["pendingBeforeKeys"] == true && (bool?)upAndDown["keysAccepted"] == true && (bool?)upAndDown["pendingAfterKeys"] == false
                    && ((string)upAndDown["lastOrder"] ?? "").Contains("height was changed since the click") && (int?)upAndDown["committed"] == 0 && (int?)upAndDown["flightMovesIssued"] == 0
                    && (float?)upAndDown["movedMetres"] < 0.05f && (float?)upAndDown["heightAfter"] == (float?)upAndDown["heightBefore"] && Math.Abs((float)upAndDown["spentMetres"] - 2f) <= 0.01f
                    && (int?)upAndDown["heightSupersessions"] == 1, upAndDown);

            var refusedKey = new JObject();
            record["refusedHeightKeyWhileWaiting"] = refusedKey;
            yield return HeightKeysWhileWaiting(a, turn, home, new[] { "ascend" }, refusedKey, leaveBeforeKeysMetres: 0.5f);
            Check("aim handover: a Page Up that is refused while the click waits (too little movement left for the climb) cancels the click as well: nothing moves, the height stays, and nothing is charged",
                (bool?)refusedKey["pendingBeforeKeys"] == true && (bool?)refusedKey["keysAccepted"] == false && (bool?)refusedKey["pendingAfterKeys"] == false
                    && ((string)refusedKey["lastOrder"] ?? "").Contains("height was changed since the click") && (int?)refusedKey["committed"] == 0 && (int?)refusedKey["flightMovesIssued"] == 0
                    && (float?)refusedKey["movedMetres"] < 0.05f && (float?)refusedKey["heightAfter"] == (float?)refusedKey["heightBefore"] && Math.Abs((float)refusedKey["spentAfterKeysMetres"]) <= 0.001f, refusedKey);

            // --- 4. the height changed away and back during the walk ---------------------------------------------------
            var travel = new JObject();
            record["heightKeysDuringTheWalk"] = travel;
            yield return HeightKeysDuringTheWalk(a, turn, home, travel);
            Check("aim handover: an order to move and then climb a metre, with Page Up and Page Down pressed during the walk: the walk is completed, the order's own climb on arrival is not made (the newer height instruction stands), its marker goes at the first key, and the turn is charged the walk and the two key presses",
                (string)travel["previewSequence"] == "MoveThenClimb" && (int?)travel["committed"] == 1 && (bool?)travel["orderRunningAtKeys"] == true && (bool?)travel["keysAccepted"] == true
                    && ((string)travel["lastOrder"] ?? "").Contains("height was changed since the order") && ((string)travel["lastOrder"] ?? "").Contains("the climb was not made")
                    && (bool?)travel["arrival"]["atPoint"] == true && (float?)travel["heightAfter"] == (float?)travel["heightBefore"] && (int?)travel["settlements"] == 0
                    && (string)travel["markerEnd"] == "a newer height command" && (bool?)travel["markerGoneAfterFirstKey"] == true && (int?)travel["heightSupersessions"] == 1
                    && Math.Abs((float)travel["spentMetres"] - ((float)travel["routeMetres"] + 2f)) <= 0.07f, travel);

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

            record["injectedFrames"] = product.AimInjectedFrames - injectedBefore;
            Check("aim handover: every gesture frame was an injected read of the product's own input (no physical mouse in this run, no fallback read)",
                product.AimInjectedFrames - injectedBefore > 50 && product.AimGameFrames - gameFramesBefore == 0, record);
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
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime();
            yield return ClickAndWait(into, keepCtrl: false, frames: 6);
            into["pendingBeforeKeys"] = product.AimCommitPending;
            // For a key that is to be refused: the turn is left too little movement for it (test setup, after the click).
            if (leaveBeforeKeysMetres.HasValue) SetRemainingMetres(a, turn, leaveBeforeKeysMetres.Value);
            float beforeKeys = turn.GetRemainingTime();
            var outcomes = new JArray();
            into["keys"] = outcomes;
            bool accepted = true;
            foreach (string key in keys)
            {
                CommandOutcome outcome = Outcome(a, key);
                outcomes.Add(new JObject { ["key"] = key, ["accepted"] = outcome?.Accepted, ["text"] = outcome?.Text });
                accepted &= outcome != null && outcome.Accepted;
                yield return Frames(3);
            }

            into["keysAccepted"] = accepted;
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
            into["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            into["spentAfterKeysMetres"] = (beforeKeys - turn.GetRemainingTime()) * speed;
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
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime();
            Vector3 from = a.Position;
            yield return CommitAim(a, point, 13f, into);
            into["committed"] = product.AimOrdersCommitted - committed;
            for (float w = 0f; w < 1.5f && (a.Position - from).To2D().magnitude < 0.8f; w += Time.unscaledDeltaTime) yield return null;
            into["keysAtMetres"] = (a.Position - from).To2D().magnitude;
            into["orderRunningAtKeys"] = product.AimDescentPending;
            into["markerBeforeKeys"] = product.AimOrderMarker != null;
            var outcomes = new JArray();
            into["keys"] = outcomes;
            bool accepted = true;
            foreach (string key in new[] { "ascend", "descend" })
            {
                CommandOutcome outcome = Outcome(a, key);
                outcomes.Add(new JObject { ["key"] = key, ["accepted"] = outcome?.Accepted, ["text"] = outcome?.Text, ["orderRunning"] = product.AimDescentPending });
                accepted &= outcome != null && outcome.Accepted;
                yield return Frames(2);
                if (key == "ascend") into["markerGoneAfterFirstKey"] = product.AimOrderMarker == null;
            }

            into["keysAccepted"] = accepted;
            for (float w = 0f; w < 20f && (product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.7f);
            into["lastOrder"] = product.AimLastOrder;
            into["markerEnd"] = product.AimLastOrderMarkerEnd;
            into["arrival"] = Arrival(a, point, 3f);
            into["heightAfter"] = product.OwnedAltitude(a);
            into["settlements"] = product.Settlements - settlements;
            into["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
            into["heightSupersessions"] = product.AimHeightSupersessions - heights;
        }

        private static Vector3 Level(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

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
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime();
            Vector3 target = farEnd();
            float heightTarget = (product.OwnedAltitude(a) ?? 3f) + 1f;
            yield return CommitAim(a, target, 13f, again, "secondClick");
            for (float w = 0f; w < 20f && (product.AimCommitPending || product.AimDescentPending || w < 0.5f); w += 0.05f) yield return Seconds(0.05f);
            yield return Seconds(0.7f);
            again["secondCommitted"] = product.AimOrdersCommitted - committedBefore;
            again["secondLastOrder"] = product.AimLastOrder;
            again["secondSpentMetres"] = (before - turn.GetRemainingTime()) * speed;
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
            nearer["spentAfterArrivalMetres"] = ((float)nearer["remainingSecondsBefore"] - turn.GetRemainingTime()) * a.CurrentSpeedMps;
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
            float speed = a.CurrentSpeedMps, before = turn.GetRemainingTime();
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
            into["spentMetres"] = (before - turn.GetRemainingTime()) * speed;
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
            MethodInfo request = product.ApiType.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "RequestRoute");
            into["routeRequestEntryFound"] = request != null;
            const string name = "aim route: another search started on the flyer's own movement agent in the call in which Flight asks for its route (as the game's click prediction starts one; the pathfinder then cancels Flight's search or returns it unsmoothed and unanswered) changes nothing: the previews show the route an undisturbed aim shows and none is refused, and the clicks are carried out and arrive at their point and height";
            if (request == null)
            {
                Check(name, false, into);
                yield break;
            }

            Func<Vector3> farEnd = () => (a.Position - home).To2D().magnitude > (a.Position - away).To2D().magnitude ? home : away;
            OtherSearch.Unit = a;
            OtherSearch.Point = Node(GroundOf(a) + Vector3.Cross(Vector3.up, Level(home - away)) * 2f);
            OtherSearch.Armed = 0;
            harmony.Patch(request, null, new Harmony12.HarmonyMethod(typeof(OtherSearch).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeOtherSearch", () =>
            {
                OtherSearch.Armed = 0;
                harmony.Unpatch(request, Harmony12.HarmonyPatchType.Postfix, harmony.Id);
            }));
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

            // The agent takes no search at all while it waits for a path of its own (a move just ordered): its
            // FindPath returns nothing. Here its pending-path slot holds a path that was never started (test setup) for
            // eight frames around the start of an aim.
            var busy = new JObject();
            into["agentBusy"] = busy;
            PropertyInfo slot = typeof(Kingmaker.View.UnitMovementAgent).GetProperty("RequestedPath", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Kingmaker.View.UnitMovementAgent agent = a.View.AgentASP;
            busy["slotFound"] = slot != null && slot.GetSetMethod(true) != null;
            if (slot != null && slot.GetSetMethod(true) != null)
            {
                SetRemainingMetres(a, turn, 9f);
                point = farEnd();
                yield return AimTo(a, point, 13f, busy, "undisturbed");
                float free = (float?)busy["undisturbed"]["routeMetres"] ?? 0f;
                yield return ReleaseAim();
                yield return Seconds(0.3f);
                object before = slot.GetValue(agent, null);
                slot.GetSetMethod(true).Invoke(agent, new object[] { Pathfinding.ABPath.Construct(a.Position, a.Position + Vector3.forward, null) });
                bool restored = false;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreAgentPathSlot", () => { if (!restored) slot.GetSetMethod(true).Invoke(agent, new[] { before }); }));
                Vector3 ground = point;
                ground.y = a.Position.y - (product.OwnedAltitude(a) ?? 0f);
                AimInjector.Modifier = false;
                AimInjector.PointerY = AimPointerY;
                AimInjector.Ground = ground;
                yield return Frames(3);
                AimInjector.Modifier = true;
                yield return Frames(8);
                busy["whileBusy"] = new JObject { ["active"] = product.AimActive, ["routeMetres"] = product.AimRouteMetres, ["label"] = product.AimLabel, ["delivery"] = product.AimRouteDelivery };
                slot.GetSetMethod(true).Invoke(agent, new[] { before });
                restored = true;
                for (int f = 0; f < 90 && product.AimActive && product.AimRouteMetres == null; f++) yield return null;
                AimInjector.PointerY = AimPointerY + 13f;
                yield return Frames(10);
                busy["afterwards"] = new JObject { ["active"] = product.AimActive, ["routeMetres"] = product.AimRouteMetres, ["allowed"] = product.AimAllowed, ["label"] = product.AimLabel, ["delivery"] = product.AimRouteDelivery };
                busy["sameAsUndisturbed"] = product.AimRouteMetres.HasValue && Math.Abs(product.AimRouteMetres.Value - free) <= 0.02f;
                yield return ReleaseAim();
                yield return Seconds(0.3f);
            }

            Check("aim route: while the flyer's movement agent takes no search (it holds a path of its own that is not finished, for eight frames), the preview waits and asks again each frame, and shows the undisturbed route once the agent is free",
                (bool?)busy["slotFound"] == true && (bool?)busy["whileBusy"]?["active"] == true && busy["whileBusy"]["routeMetres"].Type == JTokenType.Null
                    && ((string)busy["whileBusy"]["label"] ?? "").Contains("finding the route") && ((string)busy["whileBusy"]["delivery"] ?? "").Contains("not taken")
                    && (bool?)busy["afterwards"]?["allowed"] == true && (bool?)busy["sameAsUndisturbed"] == true, busy);

            into["deliveries"] = product.AimRouteDeliveries;
            List<JObject> shown = previews.OfType<JObject>().ToList(), made = clicks.OfType<JObject>().ToList();
            Check(name,
                control > 1f && shown.Count == 4 && shown.All(o => (int?)o["otherSearchesStarted"] == (int?)o["otherSearches"] && (bool?)o["active"] == true && (bool?)o["allowed"] == true && (bool?)o["sameAsUndisturbed"] == true)
                    && made.Count == 2 && made.All(o => (int?)o["otherSearchesStarted"] == (int?)o["otherSearches"] && (int?)o["committed"] == 1 && (int?)o["refused"] == 0
                        && (bool?)o["arrival"]["atPoint"] == true && (bool?)o["arrival"]["atHeight"] == true), into);
        }

        /// <summary>Test only: starts another search on the armed unit's own movement agent right after the product asks for a route.</summary>
        private static class OtherSearch
        {
            public static UnitEntityData Unit;
            public static Vector3 Point;
            public static int Armed, Fired;
            public static string LastError;

            private static void After()
            {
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
        private static class RouteAnswer
        {
            public static bool Withheld;

            public static int Calls;

            private static bool Before()
            {
                if (!Withheld) return true;
                Calls++;
                return false;
            }
        }
    }

}
