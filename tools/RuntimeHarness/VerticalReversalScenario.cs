using System;
using System.Collections;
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
        // The acting turn and initial height are fixture setup. Both orders use
        // the product's normal input layer. No injected order or continuity flag.
        private IEnumerator VerticalReversals(UnitEntityData a, TurnController previous, DestinationSample input,
            JObject record, ClipRecorder clip)
        {
            bool pad = input == null;
            var trials = new JArray();
            record["opposite"] = trials;
            foreach (bool up in new[] { true, false })
            {
                yield return EndTurn(previous);
                TurnController turn = null;
                yield return FlyerTurn(a, previous, found => turn = found);
                if (turn == null) { Check("vertical reversal: missing actor", false, trials); yield break; }
                previous = turn;
                Select(a);
                Focus(a);
                yield return Seconds(.4f);
                float from = up ? 2f : 4f;
                float sign = up ? 1f : -1f;
                var row = new JObject { ["input"] = pad ? "D-pad" : "Ctrl", ["turn"] = product.TurnSerialOf(turn),
                    ["from"] = from, ["destination"] = product.DestinationControls, ["pilot"] = product.PilotEnabled };
                trials.Add(row);
                row["setup"] = product.TryTakeOff(a, from);
                yield return Frames(6);
                if (!ReachedStep(a, from)) { Check("vertical reversal: launch", false, row); yield break; }
                var home = GroundOf(a);
                var mark = pad ? home : Node(home + sign * AwayFromCamera(a) * 3f);
                if (pad && !product.GamepadModeOpen) yield return VirtualPad.Hold(PadOpen, .8f);
                yield return Frames(5);
                var source = product.SourcedFlightOf(a);
                long flight = product.FlightSerialOf(a);
                float speed = product.FlightSpeedOf(a);
                float before = turn.GetRemainingTime(), moved = turn.TimeMoved;
                int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], settled = product.Settlements;
                var handler = pad ? null : Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>();
                if (pad)
                {
                    yield return VirtualPad.Press(up ? PadUp : PadDown);
                    yield return VirtualPad.Press(up ? PadUp : PadDown);
                    row["outTarget"] = product.AimTarget;
                    yield return VirtualPad.Press(PadOk);
                }
                else
                {
                    input.Ground = home;
                    input.X += 60;
                    input.Y = Screen.height * .45f;
                    input.Ctrl = true;
                    yield return Frames(4);
                    input.Y += sign * 125f * Screen.height / 1080f;
                    yield return Seconds(.25f);
                    row["outTarget"] = product.AimTarget;
                    handler.OnClick(null, home, 0, false, false);
                    input.Ctrl = false;
                    yield return Frames(3);
                }

                float limit = Time.realtimeSinceStartup + 2f;
                while (product.AimLegCount == 0 && Time.realtimeSinceStartup < limit) yield return null;
                if (!pad)
                {
                    while (Time.realtimeSinceStartup < limit && Mathf.Abs(a.FlyHeight - from) < .12f) yield return null;
                    input.Ground = mark;
                    input.X += 60;
                    input.Ctrl = true;
                    yield return Frames(2);
                    // Fix the absolute destination while the first order advances.
                    float delta = from - (product.AimTarget ?? from);
                    input.Y += Mathf.Sign(delta) * (5f + 60f * Mathf.Abs(delta)) * Screen.height / 1080f;
                }
                while (Time.realtimeSinceStartup < limit &&
                    (sign * (a.FlyHeight - from) < (pad ? .75f : .9f) || (!pad && !product.AimAllowed))) yield return null;
                if (pad) yield return VirtualPad.Press(up ? PadDown : PadUp);
                yield return new WaitForEndOfFrame();
                ReadOrderOrigin(a, row);
                row["shown"] = a.FlyHeight;
                row["target"] = product.AimTarget;
                row["first"] = product.AimCostMetres;
                row["route"] = product.AimRouteMetres;
                row["allowed"] = product.AimAllowed && product.AimPreviewDrawn;
                row["frame"] = Time.frameCount;
                if (pad) yield return VirtualPad.Press(PadOk);
                else
                {
                    var first = new JObject();
                    row["request"] = first;
                    yield return DelayedAnswer(a, () => handler.OnClick(null, mark, 0, false, false), first);
                    input.Ctrl = false;
                    yield return Frames(3);
                }
                row["revisedFrame"] = Time.frameCount;
                row["held"] = a.FlyHeight;
                row["approved"] = product.AimCostMetres;
                row["revised"] = product.AimAllowed && product.AimPreviewDrawn && product.AimLegCount == 1
                    && product.AimOrdersCommitted == orders + 1 && !product.AimCommitPending;
                float balance = turn.GetRemainingTime();
                row["partial"] = (before - balance) * speed;
                row["earlySettlements"] = product.Settlements - settled;
                float reading = Time.realtimeSinceStartup;
                yield return clip.Record(.2f);
                row["readTime"] = Time.realtimeSinceStartup - reading;
                if (pad)
                {
                    VirtualPad.BeginHold(PadOk);
                    try { yield return null; yield return new WaitForEndOfFrame(); }
                    finally { VirtualPad.EndHold(); }
                }
                else
                {
                    var second = new JObject();
                    row["confirm"] = second;
                    yield return DelayedAnswer(a, () => handler.OnClick(null, mark, 0, false, false), second);
                }
                row["confirmed"] = a.FlyHeight;
                row["heldDebit"] = (balance - turn.GetRemainingTime()) * speed;
                limit = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < limit && product.AimOrdersCommitted == orders + 1) yield return null;
                row["handoffCount"] = product.Settlements - settled;
                row["oldReceipt"] = product.LastSettlement;
                while (Time.realtimeSinceStartup < limit && product.AimLegCount > 0) yield return clip.Record(.1f);
                yield return Frames(5);
                row["height"] = a.FlyHeight;
                row["orders"] = product.AimOrdersCommitted - orders;
                row["rolls"] = product.PilotCheckCounts[0] - rolls;
                row["settlements"] = product.Settlements - settled;
                row["receipt"] = product.LastSettlement;
                row["paid"] = (balance - turn.GetRemainingTime()) * speed;
                row["walk"] = (turn.TimeMoved - moved) * speed;
                row["miss"] = (GroundOf(a) - mark).To2D().magnitude;
                row["sameTurn"] = ReferenceEquals(turn, CurrentTurn) && turn.Unit == a;
                row["sameFlight"] = source != null && source == product.SourcedFlightOf(a)
                    && flight == product.FlightSerialOf(a) && speed == product.FlightSpeedOf(a);
                bool ok = (bool)row["revised"] && (int)row["orders"] == 2 && (int)row["settlements"] == 2
                    && Mathf.Abs(a.FlyHeight - ((float?)row["target"] ?? -1)) < .001f && product.AimLegCount == 0;
                Check("paid opposite edit before arrival: " + row["input"] + " from " + from, ok, row);
                if (!ok) yield break;
                if (pad && product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                yield return Frames(5);
                Outcome(a, "land");
                // Landing from 4 m takes about 2.5 s: waited for, up to 6 s (Pro review R22).
                for (float w = 0f; w < 6f && !LandedState(a); w += .1f) yield return Seconds(.1f);
                row["landed"] = LandedState(a);
                if (!LandedState(a)) yield break;
            }
        }
    }
}
