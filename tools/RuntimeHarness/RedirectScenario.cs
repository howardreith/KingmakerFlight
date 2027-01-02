using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // The turn controller's click prediction as its own click reads it (the lab; read only, by reflection where private).
        private static JObject PredictionState(UnitEntityData a)
        {
            var o = new JObject();
            try
            {
                TurnController turn = CurrentTurn;
                if (turn == null) { o["turn"] = "none"; return o; }
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                UnitEntityData u = turn.Unit;
                o["actingIsFlyer"] = u == a;
                o["status"] = turn.Status.ToString();
                o["needNew"] = (bool?)typeof(TurnController).GetField("m_NeedNewPredictions", any)?.GetValue(turn);
                o["highlightedUnit"] = (typeof(TurnController).GetField("m_HighlightedUnit", any)?.GetValue(turn) as UnitEntityData)?.CharacterName;
                o["highlightedObject"] = typeof(TurnController).GetField("m_HighlightedObject", any)?.GetValue(turn)?.ToString();
                o["overTerrain"] = turn.IsOverTerrain;
                o["running"] = u.Commands.IsRunning();
                o["empty"] = u.Commands.Empty;
                o["raw"] = string.Join(", ", u.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name
                    + (c.IsStarted ? " started" : "") + (c.IsFinished ? " finished" : "") + (c.CanStart ? " canStart" : "")).ToArray());
                o["inGui"] = Kingmaker.Controllers.Clicks.PointerController.InGui;
                // InGui is the EventSystem's reading of the real mouse (not the lab's scripted pointer): what it finds there.
                if (EventSystem.current != null)
                {
                    Vector3 mouse = Input.mousePosition;
                    o["mouse"] = new JArray(mouse.x, mouse.y);
                    var hits = new List<RaycastResult>();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse }, hits);
                    o["guiHits"] = string.Join(" | ", hits.Take(4).Select(h => UiPath(h.gameObject)).ToArray());
                }
                o["moving"] = u.View.IsMoving();
                o["getUp"] = u.View.IsGetUp;
                var path = Kingmaker.TurnBasedMode.PathVisualizer.Instance?.CurrentPathForUnit(u.View);
                o["path"] = path?.vectorPath == null ? -1 : path.vectorPath.Count;
            }
            catch (Exception exception) { o["error"] = exception.GetType().Name + ": " + exception.Message; }
            return o;
        }

        private static string UiPath(GameObject g)
        {
            string path = g == null ? "null" : g.name;
            for (Transform t = g?.transform.parent; t != null && path.Length < 160; t = t.parent) path = t.name + "/" + path;
            return path;
        }

        // Retain the actual answer, including its own request generation. Never
        // inject a price, an owner or a replacement path into the product.
        private static IEnumerator DelayedAnswer(UnitEntityData actor, Action press, JObject row,
            Action supersede = null, bool afterPoll = false)
        {
            Pathfinding.Path path = null;
            Delegate deliver = null;
            RouteReplay.Callback = null;
            RouteAnswer.Withheld = true;
            RouteAnswer.Capture = answer =>
            {
                if (path != null || answer == null || answer.error || RouteReplay.Callback == null) return;
                answer.Claim(row);
                path = answer;
                deliver = RouteReplay.Callback;
            };
            try
            {
                press();
                float limit = Time.realtimeSinceStartup + .65f;
                while (path == null && Time.realtimeSinceStartup < limit) yield return null;
                if (path == null) { row["delay"] = 0; yield break; }
                int frame = Time.frameCount;
                Vector3 from = actor.Position;
                yield return new WaitForEndOfFrame();
                yield return null;
                row["delay"] = Time.frameCount - frame;
                row["advance"] = (actor.Position - from).To2D().magnitude;
                RouteAnswer.Withheld = false;
                RouteAnswer.Capture = null;
                supersede?.Invoke();
                if (afterPoll) yield return null;
                deliver.DynamicInvoke(path);
            }
            finally
            {
                RouteAnswer.Capture = null;
                RouteAnswer.Withheld = false;
                path?.Release(row);
            }
        }

        private IEnumerator ReverseTurn(UnitEntityData a, TurnController turn, DestinationSample input,
            bool spell, bool pilot, JObject record, string sample = null, string prelude = null)
        {
            // Pro F1 (2026-12-28), `s18-walk-owner-open`: "second" gives a second plain ground click B while the game's walk A is
            // under way, before the return; "descent" starts already airborne at 2.5 m south of Vordakai's arch, its walk north
            // held for Flight's descent before the arch, and asks the return once that same walk goes on after it.
            bool second = prelude == "second", descent = prelude == "descent";
            // The four cells cross the destination switch with the pilot.
            product.SetDestinationControls(spell);
            var row = new JObject { ["destination"] = product.DestinationControls, ["pilot"] = product.PilotEnabled,
                ["input"] = "resolved ground clicks and delayed native callbacks" };
            bool native = sample != null;
            // R2-F7: "pending" is decided as inTime is (no deadline moved); only its click's timing differs.
            bool timeout = native && sample != "inTime" && sample != "pending";
            record[sample ?? "reverse"] = row;
            var clip = new ClipRecorder(720, .94f);
            Select(a);
            Focus(a);
            yield return Seconds(.4f);
            if (descent) row["launch"] = "airborne before the fight";
            else if (spell) row["launch"] = product.ClickFlyCommand(a);
            else Outcome(a, "ascend", row, "takeoff");
            yield return Seconds(1f);
            bool ready = descent ? (product.OwnedAltitude(a) ?? 0f) >= descentMinHeight && !product.FlyingOnSpell(a) : ReachedStep(a, .5f) && product.FlyingOnSpell(a) == spell;
            row["prelude"] = prelude;
            row["heightAtStart"] = product.OwnedAltitude(a);
            Check("reverse setup: airborne on the requested source", ready, row);
            if (!ready) yield break;
            var home = GroundOf(a);
            // S20: the tavern's walk through the doorway sets its own far point and height (PassageWalkScenario).
            var far = descent ? descentFar ?? Node(North + (North - South).normalized * 2.5f) : Node(home + AwayFromCamera(a) * 8f);
            int orders = product.AimOrdersCommitted;
            // S20 (s20-2 20261229T163046Z): the arch's plan descends from the walk's first tick, so the hold counters are read
            // before the outbound click (read after it, the hold had already happened and the return came after the walk ended).
            int descentsBefore = (int?)product.Optional("NativePassageDescents") ?? 0, landingsBefore = (int?)product.Optional("NativePassageLandings") ?? 0;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            input.X += 60;
            input.Y = Screen.height * .45f;
            input.Ground = far;
            input.Ctrl = !native;
            row["outboundCtrl"] = input.Ctrl;
            yield return clip.Record(.45f);
            // Flight's outbound is clicked once its preview allows it, as a player clicks a shown price (the frozen passes
            // clicked after 0.45 s while the preview took about 16 frames, and the product rightly asked for the cost).
            float shownBy = Time.realtimeSinceStartup + 2f;
            int waitFrame = Time.frameCount;
            while (input.Ctrl && !product.AimAllowed && Time.realtimeSinceStartup < shownBy) yield return clip.Record(.04f);
            row["outboundWait"] = Math.Max(0f, 2f - (shownBy - Time.realtimeSinceStartup));
            row["outboundWaitFrames"] = Time.frameCount - waitFrame;
            row["forwardDc"] = product.AimPilotParts?[5] ?? -1;
            row["outboundAllowed"] = product.AimAllowed;
            if (native)
            {
                // R47: the game's own outbound walk clicked as a player clicks it, through the game's pointer (s17-h6
                // 20261225T090728Z: after the lab's handler click the move did not read as the player's running move, and the
                // return had no moving owner).
                Vector3 farScreen = Game.GetCamera().WorldToScreenPoint(far);
                var outboundClick = new JObject();
                row["outboundClick"] = outboundClick;
                // Round 10 (s17-r11b: the inTime outbound click made no move): what Flight and the flyer were doing when it came.
                outboundClick["before"] = (string)product.Optional("MouseGates");
                outboundClick["commands"] = a.Commands.Empty ? "empty" : (a.Commands.Move?.GetType().Name ?? "other") + " queue=" + a.Commands.Queue.Count;
                outboundClick["altitude"] = product.OwnedAltitude(a) ?? -1f;
                // Round 11 (s17-r11b/c): the game's turn-based click walks only on a fresh prediction with a path for the acting
                // unit; its state before the hover, at the press and at the release.
                outboundClick["prediction"] = PredictionState(a);
                if (farScreen.z > 0f && Game.GetCamera().pixelRect.Contains(farScreen))
                    yield return PlayerClickAt(farScreen, .1f, outboundClick, when => outboundClick["prediction_" + when] = PredictionState(a));
                else
                {
                    outboundClick["offScreen"] = true;
                    handler.OnClick(null, far, 0, false, false);
                }
                outboundClick["groundClick"] = (string)product.Optional("LastGroundClick");
                outboundClick["after"] = (string)product.Optional("MouseGates");
            }
            else handler.OnClick(null, far, 0, false, false);
            input.Ctrl = false;
            float limit = Time.realtimeSinceStartup + 4f;
            // R46 (s17-h7 20261225T102511Z: the game's outbound move was current but not started when the return was asked):
            // each change of the move the flyer has, and why it is not the aim's moving owner, frame by frame.
            var moveTrace = new JArray();
            row["outboundMoves"] = moveTrace;
            string lastMove = null;
            void TraceMove()
            {
                var move = a.Commands.Move;
                string now = move == null ? "none" : move.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(move)
                    + (move.CreatedByPlayer ? " player" : "") + (move.IsStarted ? " started" : "") + (move.IsFinished ? " finished " + move.Result : "")
                    + " | " + (string)product.Optional("MovingOwnerWhy");
                if (now == lastMove || moveTrace.Count >= 40) return;
                lastMove = now;
                moveTrace.Add(new JObject { ["frame"] = Time.frameCount, ["moved"] = Math.Round((GroundOf(a) - home).To2D().magnitude, 3), ["move"] = now });
            }
            if (second)
            {
                // Pro F1: the second plain click, through the game's pointer as the first, once A is under way. The engine's own
                // decision is recorded (A and the move after the click, by identity, and whom Flight tracks as the player's walk).
                while (Time.realtimeSinceStartup < limit && (GroundOf(a) - home).To2D().magnitude < .7f)
                    yield return clip.Record(.08f, 3, () => { TraceMove(); return false; });
                var b = new JObject();
                row["secondClick"] = b;
                var firstMove = a.Commands.Move;
                b["first"] = CommandId(firstMove);
                b["firstPlayer"] = firstMove != null && firstMove.CreatedByPlayer && !firstMove.IsFinished;
                b["trackedBefore"] = TrackedWalk();
                b["moved"] = (GroundOf(a) - home).To2D().magnitude;
                b["prediction"] = PredictionState(a);
                Vector3 side = Vector3.Cross(Vector3.up, far - home).normalized;
                Vector3 far2 = Node(far + side * 2.5f);
                b["target"] = new JArray(Math.Round(far2.x, 3), Math.Round(far2.y, 3), Math.Round(far2.z, 3));
                Vector3 secondScreen = Game.GetCamera().WorldToScreenPoint(far2);
                if (secondScreen.z > 0f && Game.GetCamera().pixelRect.Contains(secondScreen)) yield return PlayerClickAt(secondScreen, .1f, b);
                else
                {
                    b["offScreen"] = true;
                    handler.OnClick(null, far2, 0, false, false);
                }
                yield return null;
                var secondMove = a.Commands.Move;
                b["groundClick"] = (string)product.Optional("LastGroundClick");
                b["second"] = CommandId(secondMove);
                b["distinct"] = secondMove != null && firstMove != null && !ReferenceEquals(secondMove, firstMove);
                b["secondPlayer"] = secondMove != null && secondMove.CreatedByPlayer && !secondMove.IsFinished;
                b["secondForced"] = (secondMove as UnitMoveTo)?.ForcedPath != null;
                b["secondToTarget"] = secondMove is UnitMoveTo moveTo ? (JToken)Math.Round((moveTo.Target - far2).To2D().magnitude, 3) : null;
                b["firstFinished"] = firstMove != null && firstMove.IsFinished;
                b["firstResult"] = firstMove == null ? null : (JToken)firstMove.Result.ToString();
                b["queue"] = a.Commands.Queue.Count;
                b["aiCommand"] = a.Commands.HasAiCommand();
                b["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
                b["trackedAfter"] = TrackedWalk();
                if ((bool)b["distinct"]) far = far2;
                limit = Time.realtimeSinceStartup + 4f;
                yield return Frames(2);
                b["trackedLater"] = TrackedWalk();
            }
            if (descent)
            {
                // Pro F1: the walk held while Flight descends for the arch, then going on low; the return is asked once that same
                // walk has moved on from where the descent held it.
                var hold = new JObject();
                row["descentHold"] = hold;
                int descents = descentsBefore, landings = landingsBefore;
                var walkMove = a.Commands.Move;
                hold["walk"] = CommandId(walkMove);
                hold["trackedAtClick"] = TrackedWalk();
                limit = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < limit && ((int?)product.Optional("NativePassageDescents") ?? 0) == descents
                    && ((int?)product.Optional("NativePassageLandings") ?? 0) == landings)
                    yield return clip.Record(.04f, 3, () => { TraceMove(); return false; });
                hold["descents"] = ((int?)product.Optional("NativePassageDescents") ?? 0) - descents;
                hold["landings"] = ((int?)product.Optional("NativePassageLandings") ?? 0) - landings;
                hold["decision"] = (string)product.Optional("LastNativePassage");
                hold["heldNow"] = (string)product.Optional("HeldPassagesNow");
                hold["heightAtHold"] = product.OwnedAltitude(a);
                hold["trackedAtHold"] = TrackedWalk();
                Vector3 anchor = GroundOf(a);
                hold["movedAtHold"] = (anchor - home).To2D().magnitude;
                limit = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < limit && (int)hold["descents"] == 1 && (GroundOf(a) - anchor).To2D().magnitude < .15f)
                    yield return clip.Record(.04f, 3, () => { TraceMove(); return false; });
                hold["heightAfter"] = product.OwnedAltitude(a);
                hold["sameWalk"] = walkMove != null && ReferenceEquals(walkMove, a.Commands.Move) && !walkMove.IsFinished;
                hold["resumedBy"] = (GroundOf(a) - anchor).To2D().magnitude;
                hold["trackedAfter"] = TrackedWalk();
                hold["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            }
            else
            {
                while (Time.realtimeSinceStartup < limit && (GroundOf(a) - home).To2D().magnitude < 1.45f)
                    yield return clip.Record(.08f, 3, () => { TraceMove(); return false; });
            }
            var old = a.Commands.Move;
            row["outboundLegs"] = product.AimLegCount;
            // s17-h10 (20261225T150741Z, 151114Z): the game starts a UnitMoveTo only on arrival, so IsRunning never held while the
            // outbound walked (the product's own fault, fixed in 4e61576). A player's move under way: current and unfinished.
            row["outboundPlayer"] = old != null && old.CreatedByPlayer && !old.IsFinished;
            row["outbound"] = (GroundOf(a) - home).To2D().magnitude;
            float targetBeforeEdit = product.AimTarget ?? -1f;
            input.Ground = home;
            input.X -= 60;
            // Pin the same level to obtain a visible price even with both options off.
            input.Ctrl = true;
            float stillAt = Time.realtimeSinceStartup;
            int stillFrame = Time.frameCount;
            limit = Time.realtimeSinceStartup + .75f;
            yield return Frames(3);
            if (native)
            {
                // The final edit is this height change: the target it must replace is the one Flight holds just before it.
                targetBeforeEdit = product.AimTarget ?? -1f;
                // Pro F1: after the arch's descent the return goes back half a metre lower (under the arch a higher one is not open).
                input.Y += (descent ? ((product.OwnedAltitude(a) ?? 0f) >= 1.05f ? -33f : 33f) : 65f) * Screen.height / 1080f;
                stillAt = Time.realtimeSinceStartup;
                stillFrame = Time.frameCount;
            }
            // R46: how long the return's preview takes to allow an order once the pointer stops (frames and seconds). Codex
            // round 3 (R2-F7): from the final input (the native height edit, else the Ctrl press) to the first allowed offer
            // drawn after it; an allowed state left from before the input does not count.
            // Round 4 (R2-F7): the witness is the product's own record of the last allowed rendering (every frame, with its
            // target), not the trace (which logs transitions only): the first frame after the input that rendered an allowed
            // offer for the requested target.
            // Codex round 6 (R2-F7): the witness is bound to the edit as Flight received it. For a native height edit, the frame on
            // which Flight's target became different from the one before the edit (polled up to 10 frames); the Ctrl samples pin
            // the same level, so their edit is the Ctrl press, delivered by the next sample. Then the first allowed rendering
            // after that frame, for that target. An edit that never reached Flight is recorded and times nothing.
            // Round 7: the same rule for the Ctrl samples (their aim starts with the Ctrl press, so before it Flight had no target
            // or another one); never marked delivered without Flight's own target changing.
            int deliveredFrame = -1;
            float requested = product.AimTarget ?? -1f;
            if (Math.Abs(requested - targetBeforeEdit) > .001f) deliveredFrame = Time.frameCount;
            for (int k = 0; k < 10 && deliveredFrame < 0; k++)
            {
                yield return null;
                requested = product.AimTarget ?? -1f;
                if (Math.Abs(requested - targetBeforeEdit) > .001f) deliveredFrame = Time.frameCount;
            }
            row["targetBeforeEdit"] = targetBeforeEdit;
            row["targetDelivered"] = deliveredFrame > 0;
            row["deliveredFrame"] = deliveredFrame;
            int renderedAt = -1;
            float renderedSeconds = -1f;
            while (deliveredFrame > 0 && Time.realtimeSinceStartup < limit && renderedAt < 0)
            {
                // Round 8: the product's latched start of the current allowed run for this target (frame and time), which a later
                // rendering cannot replace; a run that began in the delivery frame counts.
                int since = (int?)product.Optional("AimAllowedSinceFrame") ?? -1;
                if (since >= deliveredFrame && Math.Abs(((float?)product.Optional("AimAllowedSinceTarget") ?? -9f) - requested) < .001f)
                {
                    renderedAt = since;
                    renderedSeconds = ((float?)product.Optional("AimAllowedSinceTime") ?? Time.realtimeSinceStartup) - stillAt;
                    break;
                }
                TraceMove();
                yield return null;
            }
            TraceMove();
            row["returnAllowedAfter"] = new JObject { ["allowed"] = renderedAt > 0, ["inputFrame"] = stillFrame, ["deliveredFrame"] = deliveredFrame,
                ["requested"] = requested, ["drawnFrame"] = renderedAt, ["frames"] = renderedAt > 0 ? renderedAt - stillFrame : -1, ["seconds"] = renderedSeconds };
            if (sample == "pending")
            {
                // R2-F7: the return clicked on a frame that draws the searching cue within 0.4 s of an allowed offer (the lost-click
                // condition), watched for up to 1.5 s; the cues seen are recorded either way.
                float lastAllowed = product.AimAllowed ? Time.realtimeSinceStartup : -1f, watchUntil = Time.realtimeSinceStartup + 1.5f;
                // Codex round 3 (R2-F7): the price of the last allowed offer on screen, the terms a held click approves.
                float lastAllowedCost = product.AimAllowed ? product.AimCostMetres ?? -1f : -1f;
                // Round 5: the shown risk too (the pilot's check DC; none is -1).
                float lastAllowedDc = product.AimAllowed ? product.AimPilotParts?[5] ?? -1f : -1f;
                var cues = new JArray();
                row["cuesBeforePress"] = cues;
                bool searching = false;
                while (Time.realtimeSinceStartup < watchUntil && !searching)
                {
                    yield return null;
                    string[] trace = product.AimTrace ?? new string[0];
                    string last = trace.Length == 0 ? "" : trace[trace.Length - 1];
                    if (cues.Count < 20 && (cues.Count == 0 || (string)cues[cues.Count - 1] != last)) cues.Add(last);
                    if (product.AimAllowed) { lastAllowed = Time.realtimeSinceStartup; lastAllowedCost = product.AimCostMetres ?? -1f; lastAllowedDc = product.AimPilotParts?[5] ?? -1f; continue; }
                    searching = lastAllowed > 0f && Time.realtimeSinceStartup - lastAllowed <= .4f && last.Contains("drawn neutral: finding the route");
                }
                row["pendingAtPress"] = searching;
                row["sinceAllowedAtPress"] = lastAllowed > 0f ? Time.realtimeSinceStartup - lastAllowed : -1f;
                row["heldBefore"] = (int?)product.Optional("ClicksHeldForSearch") ?? -1;
                row["lastAllowedCost"] = lastAllowedCost;
                row["lastAllowedDc"] = lastAllowedDc;
                // Round 4: the accounting baselines before the press (orders, rolls, the turn's balance, the walk).
                row["beforePress"] = new JObject { ["orders"] = product.AimOrdersCommitted, ["rolls"] = product.PilotCheckCounts[0],
                    ["balance"] = turn.GetRemainingTime() * product.FlightSpeedOf(a), ["moved"] = turn.TimeMoved * product.FlightSpeedOf(a),
                    ["committed"] = (string)product.Optional("LastCommitted") };
                // The owner the offer was drawn for, as the button goes down: the outbound still the flyer's running move.
                row["oldActiveAtPress"] = old != null && ReferenceEquals(old, a.Commands.Move) && !old.IsFinished;
                row["ownerAtPress"] = (string)product.Optional("MovingOwnerWhy");
            }
            yield return new WaitForEndOfFrame();
            ReadOrderOrigin(a, row);
            row["target"] = product.AimTarget;
            row["shown"] = product.AimAllowed && product.AimPreviewDrawn;
            row["first"] = product.AimCostMetres;
            row["firstDc"] = product.AimPilotParts?[5] ?? -1;
            // Codex R2 (R1-F11): the frames and the product's ordered handoff events from before the first click (the review
            // that holds the outbound starts there), with the review's hold as well as the pending confirmation in the
            // sampler's last column; the identities the events are judged against.
            var handoffApi = product.Assembly.GetType("KingmakerFlight.Native.FlightApi");
            handoffApi.GetProperty("HandoffTrace").SetValue(null, true, null);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("handoffTrace", () => handoffApi.GetProperty("HandoffTrace").SetValue(null, false, null)));
            row["unitId"] = a.UniqueId;
            row["outboundCommand"] = old == null ? null : old.GetType().Name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(old);
            HandoffSampler.Pending = () => product.AimCommitPending;
            HandoffSampler.Holding = () => (bool?)product.Optional("AimHoldingForReview") ?? false;
            HandoffSampler.Begin(a, turn, old, home, far, turn.GetRemainingTime(), turn.TimeMoved, product.FlightSpeedOf(a));
            HandoffSampler.Phase = "review";
            scenarioCleanups.Add(new KeyValuePair<string, Action>("handoffSampler", () => HandoffSampler.Stop()));
            int rolls = product.PilotCheckCounts[0];
            var first = new JObject();
            row["request"] = first;
            yield return DelayedAnswer(a, () => handler.OnClick(null, home, 0, false, false), first);
            input.Ctrl = false;
            limit = Time.realtimeSinceStartup + .75f;
            while (product.AimCommitPending && Time.realtimeSinceStartup < limit) yield return null;
            yield return Frames(2);
            row["oldActive"] = old != null && ReferenceEquals(old, a.Commands.Move) && !old.IsFinished;
            row["approved"] = product.AimCostMetres;
            // Sprint 18 (R1-F9): the order's terms as approved (speed|source|flight|turn), read with the approved price.
            row["approvedTerms"] = product.OrderTermsOf(a);
            row["dc"] = product.AimPilotParts?[5] ?? -1;
            row["revised"] = product.AimAllowed && product.AimPreviewDrawn;
            row["earlyRolls"] = product.PilotCheckCounts[0] - rolls;
            row["beforeConfirm"] = product.AimOrdersCommitted - orders;
            var at = GroundOf(a);
            float moved = turn.TimeMoved;
            float balance = turn.GetRemainingTime();
            float bends = product.BendChargedMetres;
            float speed = product.FlightSpeedOf(a);
            yield return clip.Record(.2f);
            var confirm = new JObject();
            row["confirm"] = confirm;
            int requests = product.AimRouteRequests, refused = product.AimOrdersRefused;
            int settled = product.Settlements;
            object pending = null;
            // Codex round 8 (R8-F1): AimState's confirmation members are properties since 71099e6 (backed by ConfirmationWindow);
            // each is read and written as whichever it is, never assumed a field.
            object Read(string key)
            {
                var field = pending.GetType().GetField(key);
                return field != null ? field.GetValue(pending) : pending.GetType().GetProperty(key).GetValue(pending, null);
            }
            void LongFrame()
            {
                // Simulate a long frame by moving only this click's deadline.
                // Do not sleep the Unity thread, modify the game clock or
                // fabricate the answer, generation or approved command.
                pending = product.Assembly.GetType("KingmakerFlight.Native.FlightAim")
                    .GetField("aim", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                void Set(string key, object value)
                {
                    var field = pending.GetType().GetField(key);
                    if (field != null) field.SetValue(pending, value);
                    else pending.GetType().GetProperty(key).SetValue(pending, value, null);
                }
                row["waiting"] = (bool)Read("Waiting");
                row["deadline"] = Time.realtimeSinceStartup - .02f;
                Set("CommitDeadline", (float)row["deadline"]);
                // The injected deadline read back through the candidate's own member (the window's deadline it controls).
                row["deadlineReadback"] = (float)Read("CommitDeadline");
                row["deadlineBound"] = Math.Abs((float)row["deadlineReadback"] - (float)row["deadline"]) < 1e-4f;
                if (sample == "untaken")
                {
                    Set("Pending", null);
                    row["retryEligible"] = (int)Read("RouteNotTaken") == 0 && Time.frameCount > (int)Read("RequestedFrame");
                }
            }
            // Codex round 3 (R2-F7): a pending click that already committed (the same or a better price) is not clicked again.
            // R1-F11: the sampler runs from before the first click (above); the confirming click's hold starts here.
            HandoffSampler.Phase = "held";
            if (sample == "pending" && (int)row["beforeConfirm"] >= 1) confirm["skipped"] = "the first click committed the order";
            else yield return DelayedAnswer(a, () => handler.OnClick(null, home, 0, false, false), confirm,
                timeout ? (Action)LongFrame : null, sample == "untaken");
            HandoffSampler.Phase = "decided";
            // Codex R2 (R1-F9): the accepted order as the product committed it (unit, serial, approved speed, launched move).
            row["committed"] = (string)product.Optional("LastCommitted");
            row["drift"] = (GroundOf(a) - at).To2D().magnitude;
            row["heldTime"] = turn.TimeMoved - moved;
            row["heldDebit"] = balance - turn.GetRemainingTime();
            row["shortOfOld"] = (GroundOf(a) - far).To2D().magnitude;
            if (timeout)
            {
                row["answer"] = (float)Read("RouteAnsweredAt");
                row["complete"] = Read("Route") != null;
                if (sample == "late") yield return null;
                row["pending"] = product.AimCommitPending || (bool)Read("Waiting") || Read("Pending") != null;
                row["requests"] = product.AimRouteRequests - requests;
                row["refusals"] = product.AimOrdersRefused - refused;
                row["resumeCommand"] = old != null && ReferenceEquals(old, a.Commands.Move) && !old.IsFinished;
                yield return clip.Record(.25f);
                row["resumed"] = (GroundOf(a) - at).To2D().magnitude;
                row["notice"] = product.PlayerMessage;
            }
            limit = Time.realtimeSinceStartup + 6f;
            // R34: the return leg as charged (every combat reversal on b71c642 and on 0.1.5 was charged more than its
            // approved quote): [distance from home, movement charged since approval in metres, height], per sample.
            var returnTrace = new JArray();
            row["returnTrace"] = returnTrace;
            // The second freeze's review, finding 4: the native inTime sample's return quote was 0.34-0.41 m above the walk plus
            // the climb as the record measured them (native movement time). The return's own settlement, the balance before and
            // after, and the first movement after the handoff (which command moved the character first, and whose).
            row["balanceBeforeReturn"] = balance * speed;
            row["settlementBeforeReturn"] = (string)product.Optional("LastSettlement");
            var firstMoves = new JArray();
            row["firstMovesAfterHandoff"] = firstMoves;
            Vector3 handoffAt = GroundOf(a);

            while (Time.realtimeSinceStartup < limit && (product.AimCommitPending || product.AimLegCount > 0
                || (timeout && old != null && !old.IsFinished)))
            {
                returnTrace.Add(new JArray(Math.Round((GroundOf(a) - home).To2D().magnitude, 3), Math.Round((balance - turn.GetRemainingTime()) * speed, 3), Math.Round(a.FlyHeight, 3)));
                if (firstMoves.Count < 6 && (GroundOf(a) - handoffAt).To2D().magnitude > .01f)
                {
                    var move = a.Commands.Move;
                    firstMoves.Add(new JObject { ["frame"] = Time.frameCount, ["moved"] = Math.Round((GroundOf(a) - handoffAt).To2D().magnitude, 3),
                        ["command"] = move == null ? null : (JToken)(move.GetType().Name + (move.CreatedByPlayer ? " player" : "") + (move.IsStarted ? " started" : "")
                            + (ReferenceEquals(move, old) ? " (the outbound)" : "")),
                        ["legs"] = product.AimLegCount, ["charged"] = Math.Round((balance - turn.GetRemainingTime()) * speed, 3) });
                }
                yield return clip.Record(.12f);
            }
            // R1-F11: the sampled frames from before the hold to the end of the return (HandoffSampler's columns).
            row["handoffFrames"] = HandoffSampler.Stop();
            row["handoffEvents"] = new JArray(((string[])product.Optional("HandoffEventLog") ?? new string[0]).Cast<object>().ToArray());
            handoffApi.GetProperty("HandoffTrace").SetValue(null, false, null);
            row["nativeWalksStopped"] = (int?)product.Optional("NativeWalksStoppedAtHandoff");
            row["settlementAfterReturn"] = (string)product.Optional("LastSettlement");
            row["balanceAfterReturn"] = turn.GetRemainingTime() * speed;
            row["commandEventsAfterReturn"] = new JArray(((string[])product.Optional("CommandEvents") ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray());
            returnTrace.Add(new JArray(Math.Round((GroundOf(a) - home).To2D().magnitude, 3), Math.Round((balance - turn.GetRemainingTime()) * speed, 3), Math.Round(a.FlyHeight, 3)));
            row["approvedParts"] = new JArray((product.AimPilotParts ?? new float[0]).Select(v => (object)Math.Round(v, 3)).ToArray());
            yield return Frames(5);
            row["orders"] = product.AimOrdersCommitted - orders;
            row["settlements"] = product.Settlements - settled;
            row["height"] = a.FlyHeight;
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["miss"] = (GroundOf(a) - (timeout ? far : home)).To2D().magnitude;
            row["returnWalk"] = (turn.TimeMoved - moved) * speed;
            row["returnFees"] = product.BendChargedMetres - bends;
            row["charged"] = (balance - turn.GetRemainingTime()) * speed;
            // Q4 (b), the owner's decision of 2026-12-26: the stopping overrun the verdict allows on arrival, from the product's own
            // rule (ProgressCharge.StoppingAllowance at this order's speed), recorded with the charge.
            row["speed"] = speed;
            // Sprint 18 (D1): the speed the flight's movement is charged at, beside the game's speed the charge was read with.
            row["orderSpeed"] = product.FlightSpeedOf(a);
            // R1-F9: the speed the flyer actually moved at, from the handoff frames after the turn (frame 5 on): the distance
            // home it closed over the turn movement seconds it was charged for, independent of any speed reading.
            row["observedSpeed"] = -1f;
            if (row["handoffFrames"] is JArray hf && hf.Count >= 10)
            {
                double d0 = (double)hf[4][3], d1 = (double)hf[hf.Count - 1][3], t0 = (double)hf[4][5], t1 = (double)hf[hf.Count - 1][5];
                if (t1 - t0 > .05) row["observedSpeed"] = (float)((d0 - d1) / (t1 - t0));
            }
            row["stopAllowance"] = (float)product.Assembly.GetType("KingmakerFlight.Core.ProgressCharge", true).GetMethod("StoppingAllowance").Invoke(null, new object[] { speed });
            row["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            row["trace"] = new JArray(product.AimTrace);
            row["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", (sample ?? "reversal") + ".gif"));
            int forward = native ? 0 : 1;
            bool ok = (bool)row["oldActive"] && (int)row["orders"] == forward + (timeout ? 0 : 1)
                && (int)row["beforeConfirm"] == forward && (float)row["miss"] < .5f
                && product.AimLegCount == 0 && clip.Failure == null;
            if (sample == "pending")
            {
                row["heldDelta"] = ((int?)product.Optional("ClicksHeldForSearch") ?? -1) - (int)row["heldBefore"];
                // Codex round 3 (R2-F7): the click made on the searching cue while the outbound is still the running move is held
                // for its search (held counter +1) and decided by the approval rule, branched on what the first click did: the
                // same or a better price than the last shown is carried out at once (one order, no second click); a dearer one is
                // asked once (no order until the confirmation, then one); anything else is a lost click.
                int committedFirst = (int)row["beforeConfirm"];
                // Round 4: the committed order's own terms (recorded by the product at the commit), not the preview's cost.
                JObject beforePress = (JObject)row["beforePress"];
                string committedTerms = (string)product.Optional("LastCommitted");
                row["committedTerms"] = committedTerms;
                float committedCost = -1f;
                if (committedTerms != null && committedTerms != (string)beforePress["committed"])
                    float.TryParse(committedTerms.Split('|')[0].Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out committedCost);
                row["committedCost"] = committedCost;
                // The committed risk: the DC in the product's committed terms ("dc=none" is no check).
                string dcPart = committedTerms == null ? null : committedTerms.Split('|').FirstOrDefault(t => t.StartsWith("dc="));
                float committedDc = dcPart == null || dcPart == "dc=none" ? -1f : float.Parse(dcPart.Substring(3), System.Globalization.CultureInfo.InvariantCulture);
                row["committedDc"] = committedDc;
                row["rollsFromPress"] = product.PilotCheckCounts[0] - (int)beforePress["rolls"];
                row["debitFromPress"] = (float)beforePress["balance"] - turn.GetRemainingTime() * product.FlightSpeedOf(a);
                row["ordersFromPress"] = product.AimOrdersCommitted - (int)beforePress["orders"];
                float shownCost = (float)row["lastAllowedCost"], approvedCost = committedCost;
                string outcome = committedFirst >= 1 ? "committed on the first click" : (bool)row["revised"] ? "asked again" : "no order after the first click";
                row["firstOutcome"] = outcome;
                // The approval rule on price and risk: the same or better on both is carried out at once; a dearer price or a
                // harder check is asked again.
                float shownDc = (float)row["lastAllowedDc"];
                bool worse = approvedCost > shownCost + .001f || committedDc > shownDc;
                bool decided = outcome == "committed on the first click" ? committedFirst == 1 && !worse
                    : outcome == "asked again" && worse;
                // One order from the press, no roll (pilot off), the debit from before the press within a millimetre of the
                // committed cost (a climbing return: no stopping allowance), the held counter +1, at the destination.
                bool pendingOk = decided && committedCost > 0f && (int)row["ordersFromPress"] == 1 && (int)row["rollsFromPress"] == (pilot ? 1 : 0)
                    && Math.Abs((float)row["debitFromPress"] - committedCost) <= .001f
                    && (int)row["heldDelta"] == 1 && (float)row["miss"] < .5f && product.AimLegCount == 0 && clip.Failure == null;
                CheckWhen((bool)row["pendingAtPress"] && (bool)row["oldActiveAtPress"] && shownCost > 0f,
                    "a frame drawing the searching cue within 0.4 s of an allowed offer, the outbound still the flyer's running move at the press",
                    "direct reversal: pending: a return clicked while the preview is finding its route again is held for the search and carried out, not lost",
                    () => pendingOk, row);
            }
            else Check("direct reversal: " + (prelude != null ? prelude + " " : "") + (sample ?? "Flight outbound"), ok, row);
            product.SetDestinationControls(false);
            if (ok) Outcome(a, "land", row, "landing");
            // r2b (20261226T073044Z): a landing accepted at 1.5 m was not yet grounded 1 s later, and the samples after it
            // were skipped. Waited up to 4 s; the time it took is recorded.
            float landWait = 0f;
            yield return Seconds(1f);
            for (; landWait < 3f && !LandedState(a); landWait += .1f) yield return Seconds(.1f);
            row["landWait"] = 1f + landWait;
            row["landed"] = LandedState(a);
        }
    }
}
