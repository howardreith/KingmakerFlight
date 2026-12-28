using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Inspect the product's drawn values. No synthetic continuing-order flag.
        private void ReadOrderOrigin(UnitEntityData a, JObject row)
        {
            var aim = product.Assembly.GetType("KingmakerFlight.Native.FlightAim")
                .GetField("aim", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            if (aim == null) return;
            // Fields on the comparison builds, properties since the extraction (R11-F2: chosen by which exists, so a null
            // moving owner reads as null on either).
            object Read(string name) => MemberRead.Value(aim, name);
            var origin = (Vector3)Read("DrawnFrom");
            row["origin"] = new JArray(origin.x, origin.y, origin.z);
            row["originRadius"] = origin.To2D().magnitude;
            row["offset"] = (origin - a.Position).To2D().magnitude;
            row["owner"] = Read("DrawnOwner")?.GetType().Name;
            // R46: why the running order is not the aim's moving owner, and the clicks held for a route search so far.
            row["ownerWhy"] = (string)product.Optional("MovingOwnerWhy");
            row["heldClicks"] = (int?)product.Optional("ClicksHeldForSearch");
            row["movement"] = (float)Read("DrawnMovement");
            row["column"] = PadDistance(a, product.AimGround);
            // Sprint 18 (B): the flyer's step in this frame's movement tick. Flight places the mark in its poll, before the game's
            // movement tick moves the flyer in the same frame (the event order the walk trace established), so a mark that
            // follows the flyer reads up to one such step behind it here.
            row["columnStep"] = a.CurrentSpeedMps * (Game.Instance?.TimeController?.DeltaTime ?? 0f);
        }

        private IEnumerator MovingStick(UnitEntityData a, JObject cell, ClipRecorder clip)
        {
            var trials = new JArray();
            cell["redirects"] = trials;
            cell["delayInstalled"] = InstallRouteAnswerDelay();
            // The walk-tick trace is off in ordinary play; the cell switches it on for its own records.
            var trace = product.Assembly.GetType("KingmakerFlight.Native.FlightApi").GetProperty("WalkTickTrace");
            trace?.SetValue(null, true, null);
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("walkTickTrace", () => trace?.SetValue(null, false, null)));
            foreach (string action in new[] { "reverse", "column", "stop" })
            {
                int orders = product.AimOrdersCommitted;
                var row = new JObject { ["action"] = action };
                trials.Add(row);
                // Codex R4 (R1-F6): the product's ordered movement ticks for this trial (off unless the lab turns it on).
                var padTrace = product.Assembly.GetType("KingmakerFlight.Native.FlightApi").GetProperty("HandoffTrace");
                padTrace?.SetValue(null, true, null);
                // Codex R6 (R1-F6): every frame of the trial, from before the old order is launched, for the charge.
                ChargeSampler.Begin(a, () => product.Settlements, () => (string)product.Optional("LastSettlement"), () => (float?)product.Optional("FlightSpentSeconds") ?? 0f);
                Focus(a);
                yield return Seconds(.4f);
                var start = GroundOf(a);
                Vector2 direction = action == "stop" ? Vector2.right : Vector2.left;
                PadAxes.Left = direction * .9f;
                for (int i = 0; i < 120 && PadDistance(a, product.AimGround) < 7; i++) yield return null;
                PadAxes.Left = Vector2.zero;
                yield return Seconds(.4f);
                var oldMark = product.AimGround;
                row["distance"] = PadDistance(a, oldMark);
                yield return VirtualPad.Press(PadOk);
                float limit = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < limit && (GroundOf(a) - start).To2D().magnitude < .5f) yield return null;
                var old = a.Commands.Move;
                int previews = product.AimPreviewRequests;
                if (action == "column") yield return VirtualPad.Press(PadUp);
                else
                {
                    PadAxes.Left = -direction * .9f;
                    for (int i = 0; i < 60 && PadDistance(a, product.AimGround) < 3; i++) yield return null;
                    PadAxes.Left = Vector2.zero;
                }
                row["sweep"] = product.AimPreviewRequests - previews;
                var at = GroundOf(a);
                var floor = product.AimGround;
                // Up to 1.5 s for the preview while the old order runs (0.24 s was a handful of frames at the lab's frame rate).
                // Sprint 18 (B): first green is recorded as it happens (its time, how far the flyer had gone, whether the old order
                // still ran and how far it still had to go); the cell then looks again at a controlled 0.45 s after release, where
                // continued movement is shown independently, before the press.
                float still = Time.unscaledTime;
                int oldId = old == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(old);
                // Codex R1-F6: three observations, each with the running command's identity and the order's owner: first green as
                // it happens, the controlled timing observation at 0.25 s after release (or at first green if later), and the
                // press itself.
                // Codex R2 (R1-F6): the order the offer was drawn over (its identity, not a description), the selected character
                // by identity, and the press observed inside the very poll that reads it (VirtualPad.OnFirstRead).
                var aimField = product.Assembly.GetType("KingmakerFlight.Native.FlightAim").GetField("aim", BindingFlags.Static | BindingFlags.NonPublic);
                int DrawnOwnerId()
                {
                    object state = aimField?.GetValue(null);
                    if (state == null) return 0;
                    object owner = state.GetType().GetField("DrawnOwner")?.GetValue(state) ?? state.GetType().GetProperty("DrawnOwner")?.GetValue(state, null);
                    return owner == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner);
                }
                JObject Observe(string label)
                {
                    var m = a.Commands.Move;
                    var selected = Game.Instance.UI.SelectionManager.SelectedUnits;
                    return new JObject
                    {
                        ["label"] = label, ["seconds"] = Time.unscaledTime - still, ["frame"] = Time.frameCount, ["shown"] = product.AimPreviewDrawn && product.AimAllowed,
                        ["advance"] = (GroundOf(a) - at).To2D().magnitude, ["oldMiss"] = PadDistance(a, oldMark), ["moving"] = a.View?.AgentASP?.IsReallyMoving == true,
                        ["command"] = m == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(m), ["owner"] = (string)product.Optional("MovingOwnerWhy"),
                        ["ownerId"] = DrawnOwnerId(), ["selected"] = selected.Count, ["selectedId"] = selected.Count == 1 ? selected[0].UniqueId : null,
                        ["inCombat"] = Game.Instance.Player.IsInCombat,
                        ["requests"] = product.AimPreviewRequests - previews,
                    };
                }
                row["flyerId"] = a.UniqueId;
                row["oldCommand"] = oldId;
                // First green as it happens and, independently, the controlled observation: the end of the latest frame that falls
                // inside 0.20-0.30 s since release (s18-r6a: from 0.25 s a 40 ms frame put it at 0.303 s; s18-r7a: from 0.22 s it
                // came 0.42 m along). No frame end inside the window leaves it not taken, and the trial fails.
                JObject green = null, timing = null;
                bool windowPassed = false;
                while (Time.unscaledTime - still < 1.5f && (green == null || !windowPassed))
                {
                    if (green == null && product.AimPreviewDrawn && product.AimAllowed)
                    {
                        green = Observe("first green");
                        green["oldActive"] = old != null && !old.IsFinished && ReferenceEquals(old, a.Commands.Move);
                    }
                    if (!windowPassed && Time.unscaledTime - still >= .15f)
                    {
                        yield return new WaitForEndOfFrame();
                        float end = Time.unscaledTime - still;
                        if (end >= .20f && end <= .30f) timing = Observe("timing");
                        if (end > .30f) windowPassed = true;
                        if (green == null && product.AimPreviewDrawn && product.AimAllowed)
                        {
                            green = Observe("first green");
                            green["oldActive"] = old != null && !old.IsFinished && ReferenceEquals(old, a.Commands.Move);
                        }
                        continue;
                    }
                    yield return null;
                }
                green = green ?? Observe("first green (not shown)");
                timing = timing ?? Observe("timing (not reached)");
                green["oldActive"] = green["oldActive"] ?? false;
                row["firstGreen"] = green;
                row["timing"] = timing;
                row["observedAt"] = (float)timing["seconds"];
                row["seconds"] = (float)green["seconds"];
                row["advance"] = (GroundOf(a) - at).To2D().magnitude;
                row["requests"] = product.AimPreviewRequests - previews;
                row["oldActive"] = (bool)green["oldActive"] && old != null && !old.IsFinished && ReferenceEquals(old, a.Commands.Move);
                row["displayed"] = (bool)green["shown"] && product.AimPreviewDrawn && product.AimAllowed;
                row["target"] = product.AimTarget;
                // Pro review R22 probe: what holds the pad's preview back while the earlier order runs.
                row["legsAtStill"] = product.AimLegCount;
                row["ownerWhyAtStill"] = (string)product.Optional("MovingOwnerWhy");
                row["routeStateAtStill"] = product.AimRouteState;
                row["commandsAtStill"] = new JArray(a.Commands.Raw.Where(c => c != null).Select(c => c.GetType().Name + (c.IsFinished ? "(done)" : "")
                    + (c is UnitMoveTo m ? (m.CreatedByPlayer ? " player" : " game") : "")).Cast<object>().ToArray());
                row["traceAtStill"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray());
                // Sprint 18 (B): the walk's ticks in order up to now (what the continuity check saw, frame by frame).
                row["walkTicksAtStill"] = new JArray(((string[])product.Optional("WalkTickLog") ?? new string[0]).Cast<object>().ToArray());
                row["oldMiss"] = PadDistance(a, oldMark);
                // Codex R2 (R1-F6): the column's mark against the flyer's own measured step in this frame's movement tick, as
                // vectors: the flyer's ground position at the end of the previous frame and of this one, and the mark.
                Vector3 before = GroundOf(a);
                yield return null;
                yield return new WaitForEndOfFrame();
                Vector3 after = GroundOf(a);
                float[] mark = product.AimGround;
                row["columnStepVector"] = new JArray(after.x - before.x, after.z - before.z);
                row["columnOffsetVector"] = mark == null ? null : new JArray(after.x - mark[0], after.z - mark[2]);
                ReadOrderOrigin(a, row);
                VirtualPad.OnFirstRead = () => row["press"] = Observe("press");
                VirtualPad.FirstReadFrame = -1;
                int padConfirms = (int?)product.Optional("PadConfirms") ?? 0;
                Vector3? stopAt = null;
                if (action == "column") yield return VirtualPad.Press(PadOk);
                else
                {
                    var fresh = product.AimGround;
                    row["markDrift"] = fresh == null || floor == null ? -1 :
                        new Vector2(fresh[0] - floor[0], fresh[2] - floor[2]).magnitude;
                    var reply = new JObject();
                    row["reply"] = reply;
                    try
                    {
                        yield return DelayedAnswer(a, () => VirtualPad.BeginHold(PadOk), reply,
                            action == "stop" ? (Action)(() => { a.Commands.InterruptAll(); stopAt = GroundOf(a); }) : null);
                        // Codex R2 (R1-F6): the press stays held until the confirmation has been decided, not only answered.
                        float decided = Time.realtimeSinceStartup + 2f;
                        while (product.AimCommitPending && Time.realtimeSinceStartup < decided) yield return null;
                        reply["decidedHeld"] = !product.AimCommitPending;
                    }
                    finally { VirtualPad.EndHold(); }
                }
                VirtualPad.OnFirstRead = null;
                row["pressReadFrame"] = VirtualPad.FirstReadFrame;
                // Codex R3 (R1-F6): the Confirm as Flight's own pad poll consumed it (frame, flyer, selection, running command,
                // order owner, whether its leg still ran, the aim's target and price, approved).
                row["padConfirm"] = (string)product.Optional("LastPadConfirm");
                row["padConfirms"] = ((int?)product.Optional("PadConfirms") ?? 0) - padConfirms;
                limit = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < limit && (product.AimLegCount != 0 || product.AimCommitPending))
                    yield return clip.Record(.12f);
                yield return Frames(6);
                row["height"] = a.FlyHeight;
                row["miss"] = PadDistance(a, floor);
                // Codex R3 (R1-F6): where a Stop left the flyer, how far it went on after it, and how far it ended from the old order's
                // own point (a delayed reply that the old order outlived would end there).
                row["stopAt"] = stopAt.HasValue ? new JArray(stopAt.Value.x, stopAt.Value.z) : null;
                row["restFromStop"] = stopAt.HasValue ? (GroundOf(a) - stopAt.Value).To2D().magnitude : -1f;
                row["oldEndMiss"] = PadDistance(a, oldMark);
                // Codex R4 (R1-F6): exploration throughout (no turn, nothing charged), where the flyer ended, and its last movement
                // ticks as the product traced them.
                row["inCombatAtPress"] = row["press"]?["inCombat"] ?? JValue.CreateNull();
                row["inCombatAtEnd"] = Game.Instance.Player.IsInCombat;
                Vector3 finalAt = a.View?.AgentASP != null ? a.View.AgentASP.transform.position : a.Position;
                row["finalAt"] = new JArray(finalAt.x, finalAt.z);
                row["tickTrace"] = new JArray(((string[])product.Optional("HandoffEventLog") ?? new string[0])
                    .Where(e => e.Contains("|" + a.UniqueId + "|") && e.Contains("|tick-end ")).Reverse().Take(40).Reverse().Cast<object>().ToArray());
                padTrace?.SetValue(null, false, null);
                row["charge"] = ChargeSampler.Stop();
                row["orders"] = product.AimOrdersCommitted - orders;
                row["finished"] = product.AimLegCount == 0 && !product.AimCommitPending;
                row["trace"] = new JArray(product.AimTrace);
                bool ok = (bool)row["oldActive"] && (bool)row["displayed"] && (bool)row["finished"]
                    && (int)row["orders"] == (action == "stop" ? 1 : 2);
                Check("moving pad: " + action, ok, row);
                if (!ok) yield break;
                if (action == "column")
                {
                    product.KeyCommand("descend");
                    yield return Seconds(1.5f);
                }
            }

            // Sprint 18 (B): cancel while the old order moves. A new point aimed and shown, then B / Circle: the offer is
            // dismissed, the old order keeps flying to its own point, and nothing else is committed.
            var cancel = new JObject();
            cell["cancel"] = cancel;
            int ordersBefore = product.AimOrdersCommitted;
            int cancelConfirms = (int?)product.Optional("PadConfirms") ?? 0;
            var cancelTrace = product.Assembly.GetType("KingmakerFlight.Native.FlightApi").GetProperty("HandoffTrace");
            cancelTrace?.SetValue(null, true, null);
            ChargeSampler.Begin(a, () => product.Settlements, () => (string)product.Optional("LastSettlement"), () => (float?)product.Optional("FlightSpentSeconds") ?? 0f);
            Focus(a);
            yield return Seconds(.4f);
            Vector3 from = GroundOf(a);
            PadAxes.Left = Vector2.left * .9f;
            for (int i = 0; i < 120 && PadDistance(a, product.AimGround) < 7; i++) yield return null;
            PadAxes.Left = Vector2.zero;
            yield return Seconds(.4f);
            var cancelMark = product.AimGround;
            yield return VirtualPad.Press(PadOk);
            float until = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < until && (GroundOf(a) - from).To2D().magnitude < .5f) yield return null;
            var running = a.Commands.Move;
            int requests = product.AimPreviewRequests;
            PadAxes.Left = Vector2.right * .9f;
            for (int i = 0; i < 60 && PadDistance(a, product.AimGround) < 3; i++) yield return null;
            PadAxes.Left = Vector2.zero;
            float since = Time.unscaledTime;
            while (Time.unscaledTime - since < 1.5f && !(product.AimPreviewDrawn && product.AimAllowed)) yield return null;
            cancel["shown"] = product.AimPreviewDrawn && product.AimAllowed;
            cancel["requests"] = product.AimPreviewRequests - requests;
            yield return VirtualPad.Press(PadBack);
            yield return Frames(3);
            cancel["previewAfter"] = product.AimPreviewDrawn;
            cancel["oldActive"] = running != null && !running.IsFinished && ReferenceEquals(running, a.Commands.Move);
            until = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < until && product.AimLegCount != 0) yield return clip.Record(.12f);
            yield return Frames(6);
            cancel["orders"] = product.AimOrdersCommitted - ordersBefore;
            cancel["oldMiss"] = PadDistance(a, cancelMark);
            cancel["finished"] = product.AimLegCount == 0 && !product.AimCommitPending;
            // Codex R5 (R1-F6): no Confirm consumed, exploration throughout, and the traced ticks with no turn reading.
            cancel["padConfirms"] = ((int?)product.Optional("PadConfirms") ?? 0) - cancelConfirms;
            cancel["inCombatAtEnd"] = Game.Instance.Player.IsInCombat;
            cancel["tickTrace"] = new JArray(((string[])product.Optional("HandoffEventLog") ?? new string[0])
                .Where(e => e.Contains("|" + a.UniqueId + "|") && e.Contains("|tick-end ")).Reverse().Take(40).Reverse().Cast<object>().ToArray());
            cancelTrace?.SetValue(null, false, null);
            cancel["charge"] = ChargeSampler.Stop();
            cancel["trace"] = new JArray((product.AimTrace ?? new string[0]).Reverse().Take(10).Reverse().Cast<object>().ToArray());
            Check("moving pad: cancel: B dismisses a new offer shown while the old order moves; the old order arrives at its own point and nothing else is committed",
                (bool)cancel["shown"] && !(bool)cancel["previewAfter"] && (bool)cancel["oldActive"] && (int)cancel["orders"] == 1
                && (float)cancel["oldMiss"] < .5f && (bool)cancel["finished"], cancel);
        }

        // The console layer is created during area load. Keep the acting-turn
        // pad trials in the pad process instead of faking a desktop mode switch.
        private IEnumerator PaidPadEdits(UnitEntityData a, JObject data, ClipRecorder clip)
        {
            var trials = new JArray();
            data["combat"] = trials;
            EnableTurnBased();
            var enemy = SpawnEnemy(MeleeEnemyName,
                GroundOf(a) + Vector3.Cross(Vector3.up, AwayFromCamera(a)).normalized * 8f);
            if (enemy == null) { Check("paid pad: enemy missing", false, trials); yield break; }
            enemy.IsBrainActive = false;
            RaiseHitPoints(enemy);
            RaiseHitPoints(a);
            StartCombat(enemy, a);
            // Pro review R22: on the console interface the game's combat start window holds the first turn (WaitingForUI)
            // until its button is pressed; pressed as a player presses it.
            var started = new JArray();
            data["combatStart"] = started;
            for (int i = 0; i < 40 && !TurnBasedReady(); i++)
            {
                yield return SecondsRealtime(.5f);
                var waiting = Game.Instance.TurnBasedCombatController?.WaitingForUI;
                if (waiting != null && waiting.Value)
                {
                    started.Add(i);
                    yield return VirtualPad.Press(8);
                }
            }
            var turnWait = new JArray();
            data["turnWait"] = turnWait;
            yield return WaitForTurnBased(45f, turnWait);
            TurnController previous = null;
            foreach (bool pause in new[] { false, true })
            {
                if (previous != null) yield return EndTurn(previous);
                TurnController turn = null;
                yield return FlyerTurn(a, previous, t => turn = t);
                if (turn == null) { Check("paid pad: no acting turn", false, trials); yield break; }
                previous = turn;
                Select(a);
                Focus(a);
                var row = new JObject { ["paused"] = pause, ["turn"] = product.TurnSerialOf(turn) };
                trials.Add(row);
                row["launch"] = product.KeyCommand("ascend");
                yield return Seconds(.8f);
                if (!product.GamepadModeOpen) yield return VirtualPad.Hold(PadOpen, .8f);
                yield return Frames(5);
                row["start"] = a.FlyHeight;
                float speed = product.FlightSpeedOf(a);
                float before = turn.GetRemainingTime();
                int charges = product.Settlements, rolls = product.PilotCheckCounts[0], orders = product.AimOrdersCommitted;
                var anchor = GroundOf(a);
                row["key"] = product.KeyCommand("ascend");
                float limit = Time.realtimeSinceStartup + 2f;
                while (a.FlyHeight < .72f && Time.realtimeSinceStartup < limit) yield return null;
                bool prior = Game.Instance.IsPaused;
                try
                {
                    if (pause) Game.Instance.IsPaused = true;
                    float held = a.FlyHeight, balance = turn.GetRemainingTime();
                    yield return VirtualPad.Press(PadUp);
                    yield return new WaitForEndOfFrame();
                    ReadOrderOrigin(a, row);
                    row["shown"] = a.FlyHeight;
                    // Sprint 18: whether the game actually stayed paused in the turn-based turn (s18-c4: the paused trial drifted 0.23 m).
                    row["pausedAtShown"] = Game.Instance.IsPaused;
                    row["target"] = product.AimTarget;
                    row["allowed"] = product.AimAllowed && product.AimPreviewDrawn;
                    VirtualPad.BeginHold(PadOk);
                    yield return new WaitForEndOfFrame();
                    row["press"] = a.FlyHeight;
                    row["pending"] = product.AimCommitPending;
                    row["pausedAtPress"] = Game.Instance.IsPaused;
                    row["verticalEnd"] = (string)product.Optional("LastVerticalEnd");
                    row["drift"] = Mathf.Abs(a.FlyHeight - held);
                    row["debit"] = (balance - turn.GetRemainingTime()) * speed;
                }
                finally
                {
                    VirtualPad.EndHold();
                    if (pause) Game.Instance.IsPaused = prior;
                }
                yield return PadVerticalSamples(a, anchor, row, "path", clip);
                row["top"] = a.FlyHeight;
                row["spent"] = (before - turn.GetRemainingTime()) * speed;
                row["orders"] = product.AimOrdersCommitted - orders;
                row["settlements"] = product.Settlements - charges;
                row["rolls"] = product.PilotCheckCounts[0] - rolls;
                bool reached = (int)row["orders"] == 1 && (int)row["settlements"] == 2
                    && Mathf.Abs(a.FlyHeight - ((float?)row["target"] ?? -1f)) < .001f;
                Check("paid pad: D-pad during climb, paused=" + pause, reached, row);
                if (!reached) yield break;
                before = turn.GetRemainingTime();
                charges = product.Settlements;
                row["direction"] = pause ? "down" : "up";
                row["next"] = product.KeyCommand(pause ? "descend" : "ascend");
                limit = Time.realtimeSinceStartup + 2f;
                do { yield return new WaitForEndOfFrame(); }
                while (Mathf.Abs(a.FlyHeight - (float)row["top"]) < .32f && Time.realtimeSinceStartup < limit);
                row["shownLand"] = SampleHeight(a, anchor);
                row["preLandPaid"] = (before - turn.GetRemainingTime()) * speed;
                VirtualPad.BeginHold((int)RewiredActionType.Func02);
                yield return new WaitForEndOfFrame();
                VirtualPad.EndHold();
                row["pressLand"] = SampleHeight(a, anchor);
                yield return PadVerticalSamples(a, anchor, row, "landing", clip);
                row["end"] = SampleHeight(a, anchor);
                row["totalPaid"] = (before - turn.GetRemainingTime()) * speed;
                row["landSettlements"] = product.Settlements - charges;
                row["sameTurn"] = ReferenceEquals(turn, CurrentTurn) && turn.Unit == a;
                if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                yield return Frames(6);
                row["released"] = LandedState(a) && !product.GamepadLayerHeld && product.AimLegCount == 0;
                Check("paid pad: unpaused moving Y, " + row["direction"], (bool)row["released"] &&
                    (bool)row["sameTurn"] && (int)row["landSettlements"] == 2, row);
                if (!(bool)row["released"]) yield break;
            }
            yield return VerticalReversals(a, previous, null, data, clip);
        }
    }
}
