using System;
using System.Collections;
using System.IO;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Retain the actual answer, including its own request generation. Never
        // inject a price, an owner or a replacement path into the product.
        private static IEnumerator DelayedAnswer(UnitEntityData actor, Action press, JObject row, Action supersede = null)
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
            bool spell, bool pilot, JObject record)
        {
            // The four cells cross the destination switch with the pilot.
            product.SetDestinationControls(spell);
            var row = new JObject { ["destination"] = product.DestinationControls, ["pilot"] = product.PilotEnabled,
                ["input"] = "resolved ground clicks and delayed native callbacks" };
            record["reverse"] = row;
            var clip = new ClipRecorder(720, .94f);
            Select(a);
            Focus(a);
            yield return Seconds(.4f);
            if (spell) row["launch"] = product.ClickFlyCommand(a);
            else Outcome(a, "ascend", row, "takeoff");
            yield return Seconds(1f);
            bool ready = ReachedStep(a, .5f) && product.FlyingOnSpell(a) == spell;
            Check("reverse setup: airborne on the requested source", ready, row);
            if (!ready) yield break;
            var home = GroundOf(a);
            var far = Node(home + AwayFromCamera(a) * 8f);
            int orders = product.AimOrdersCommitted;
            var handler = Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
            input.X += 60;
            input.Y = Screen.height * .45f;
            input.Ground = far;
            input.Ctrl = true;
            yield return clip.Record(.45f);
            row["forwardDc"] = product.AimPilotParts?[5] ?? -1;
            row["outboundAllowed"] = product.AimAllowed;
            handler.OnClick(null, far, 0, false, false);
            input.Ctrl = false;
            float limit = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < limit && (GroundOf(a) - home).To2D().magnitude < 1.45f)
                yield return clip.Record(.08f);
            var old = a.Commands.Move;
            row["outbound"] = (GroundOf(a) - home).To2D().magnitude;
            input.Ground = home;
            input.X -= 60;
            // Pin the same level to obtain a visible price even with both options off.
            input.Ctrl = true;
            limit = Time.realtimeSinceStartup + .75f;
            yield return Frames(3);
            while (Time.realtimeSinceStartup < limit && !product.AimAllowed) yield return null;
            yield return new WaitForEndOfFrame();
            row["shown"] = product.AimAllowed && product.AimPreviewDrawn;
            row["first"] = product.AimCostMetres;
            row["firstDc"] = product.AimPilotParts?[5] ?? -1;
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
            yield return DelayedAnswer(a, () => handler.OnClick(null, home, 0, false, false), confirm);
            row["drift"] = (GroundOf(a) - at).To2D().magnitude;
            row["heldTime"] = turn.TimeMoved - moved;
            row["heldDebit"] = balance - turn.GetRemainingTime();
            row["shortOfOld"] = (GroundOf(a) - far).To2D().magnitude;
            limit = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < limit && (product.AimCommitPending || product.AimLegCount > 0))
                yield return clip.Record(.12f);
            yield return Frames(5);
            row["orders"] = product.AimOrdersCommitted - orders;
            row["rolls"] = product.PilotCheckCounts[0] - rolls;
            row["miss"] = (GroundOf(a) - home).To2D().magnitude;
            row["returnWalk"] = (turn.TimeMoved - moved) * speed;
            row["returnFees"] = product.BendChargedMetres - bends;
            row["charged"] = (balance - turn.GetRemainingTime()) * speed;
            row["sameTurn"] = ReferenceEquals(CurrentTurn, turn) && turn.Unit == a;
            row["trace"] = new JArray(product.AimTrace);
            row["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "reversal.gif"));
            bool ok = (bool)row["oldActive"] && (int)row["orders"] == 2 && (int)row["beforeConfirm"] == 1
                && (float)row["miss"] < .5f && product.AimLegCount == 0 && clip.Failure == null;
            Check("direct reversal: two resolved attempts, one course change", ok, row);
            product.SetDestinationControls(false);
            if (ok) Outcome(a, "land");
            yield return Seconds(1f);
            row["landed"] = LandedState(a);
        }
    }
}
