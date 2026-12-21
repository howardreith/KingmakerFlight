using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Assets.Console.GamepadInput;
using Kingmaker.Blueprints.Console;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator DirectPad(UnitEntityData a, UnitEntityData b)
        {
            var data = new JObject { ["tier"] = VirtualPad.Tier, ["heightSetup"] = "diagnostic 1.37 m after panel takeoff" };
            stages.Add(new JObject { ["label"] = "direct-pad", ["record"] = data });
            PadMoves.Watch(a, harmony);
            var selection = Kingmaker.UI._ConsoleUI.Models.UnitSelectionManager.Instance;
            bool linked = selection.IsLinked(a);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("direct pad", () =>
            {
                VirtualPad.EndHold();
                LandIfHeld(a, b);
                if (linked && !selection.IsLinked(a)) selection.LinkUnit(a);
            }));
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            if (linked) selection.UnlinkUnit(a);
            Select(a);
            Focus(a);
            yield return Seconds(.8f);
            data["hook"] = VirtualPad.Install(harmony);
            bool ready = Game.Instance.IsControllerGamepad && product.GamepadAvailable && product.AimReady
                && (string)data["hook"] == null && RewiredCursorController.Instance != null && !selection.IsLinked(a)
                && !product.DestinationControls && !product.PilotEnabled && !product.SpellFlightOption;
            Check("direct pad setup: unlinked Wings with defaults", ready, data);
            if (!ready) yield break;
            var clip = new ClipRecorder(720, .9f);
            foreach (bool enabled in new[] { false, true })
            {
                if (enabled) InjectPadAxes();
                var cell = new JObject { ["destination"] = product.DestinationControls };
                data[enabled ? "on" : "off"] = cell;
                int moves = PadMoves.Count, orders = product.AimOrdersCommitted, requests = product.AimRouteRequests;
                yield return VirtualPad.Hold(PadOpen, .8f);
                yield return VirtualPad.Press(PadUp);
                yield return Frames(5);
                cell["planned"] = product.PanelPlannedAltitude;
                var anchor = GroundOf(a);
                yield return VirtualPad.Press(PadOk);
                yield return PadVerticalSamples(a, anchor, cell, "rise", clip);
                cell["risen"] = a.FlyHeight;
                if (!ReachedStep(a, .5f)) { Check("direct pad takeoff: panel takeoff failed", false, cell); yield break; }
                cell["setup"] = product.TrySetAltitude(a, 1.37f);
                yield return Seconds(.5f);
                cell["initial"] = a.FlyHeight;
                if (enabled)
                {
                    VirtualPad.BeginHold(PadUp);
                    float limit = Time.realtimeSinceStartup + 2f;
                    while (Time.realtimeSinceStartup < limit && !(product.AimTarget >= 2.46f)) yield return null;
                    VirtualPad.EndHold();
                }
                else yield return VirtualPad.Press(PadUp);
                yield return Frames(5);
                float target = (enabled ? product.AimTarget : product.PanelPlannedAltitude) ?? 0f;
                cell["target"] = target;
                cell["before"] = a.FlyHeight;
                cell["open"] = product.GamepadModeOpen;
                yield return clip.Record(.25f);
                yield return VirtualPad.Press(PadOk);
                yield return PadVerticalSamples(a, anchor, cell, "climb", clip);
                cell["arrived"] = a.FlyHeight;
                cell["orders"] = product.AimOrdersCommitted - orders;
                cell["verticalMoves"] = PadMoves.Count - moves;
                cell["requests"] = product.AimRouteRequests - requests;
                bool climbed = ReachedStep(a, target) && Mathf.Abs(target - (enabled ? 2.47f : 2.37f)) < .001f
                    && (int)cell["requests"] == 0 && (int)cell["verticalMoves"] == 0;
                Check("direct pad height: timed panel takeoff and fractional climb", climbed, cell);
                if (!climbed) yield break;
                if (enabled)
                {
                    int previews = product.AimPreviewRequests;
                    PadAxes.Left = Vector2.right * .72f;
                    for (int frame = 0; frame < 100 && PadDistance(a, product.AimGround) < 3f; frame++) yield return null;
                    cell["sweep"] = product.AimPreviewRequests - previews;
                    PadAxes.Left = Vector2.zero;
                    yield return Seconds(.75f);
                    float[] point = product.AimGround;
                    cell["stationary"] = product.AimPreviewRequests - previews;
                    cell["distance"] = PadDistance(a, point);
                    cell["preview"] = product.AimAllowed && product.AimPreviewDrawn;
                    cell["reads"] = PadAxes.LeftReads;
                    yield return VirtualPad.Press(PadOk);
                    float until = Time.realtimeSinceStartup + 9f;
                    while (Time.realtimeSinceStartup < until && (product.AimLegCount > 0 || product.AimOrdersCommitted == orders + 1))
                        yield return clip.Record(.15f);
                    yield return Frames(6);
                    cell["allOrders"] = product.AimOrdersCommitted - orders;
                    cell["allRequests"] = product.AimRouteRequests - requests;
                    cell["miss"] = PadDistance(a, point);
                    cell["travel"] = (GroundOf(a) - anchor).To2D().magnitude;
                    cell["height"] = a.FlyHeight;
                    cell["continuous"] = PadMoves.Continuous;
                    bool moved = (int)cell["allOrders"] == 2 && (float)cell["travel"] > 2f && ReachedStep(a, target)
                        && point != null && (float)cell["miss"] < .5f && PadMoves.Continuous == 0;
                    Check("direct pad level: stick steers the endpoint and confirmation moves", moved, cell);
                    if (!moved) yield break;
                    yield return MovingStick(a, cell, clip);
                    if (!ReachedStep(a, target) || product.AimLegCount != 0) yield break;
                }
                var touchdown = GroundOf(a);
                yield return VirtualPad.Press((int)RewiredActionType.Func02);
                yield return PadVerticalSamples(a, touchdown, cell, "landing", clip);
                cell["final"] = a.FlyHeight;
                if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                yield return Frames(6);
                cell["closed"] = !product.GamepadModeOpen && !product.GamepadLayerHeld;
                cell["legs"] = product.AimLegCount;
                Check("direct pad land: touchdown and layer released", LandedState(a) && (bool)cell["closed"], cell);
                if (enabled && LandedState(a))
                {
                    foreach (bool up in new[] { true, false })
                    {
                        var row = new JObject { ["input"] = "injected Func02 during a timed key order" };
                        cell[up ? "upLand" : "downLand"] = row;
                        row["launch"] = product.KeyCommand("ascend");
                        yield return Seconds(1f);
                        row["setup"] = product.TrySetAltitude(a, 2.5f);
                        yield return VirtualPad.Hold(PadOpen, .8f);
                        yield return Frames(6);
                        var start = GroundOf(a);
                        row["from"] = a.FlyHeight;
                        row["open"] = product.GamepadModeOpen;
                        row["command"] = product.KeyCommand(up ? "ascend" : "descend");
                        float limit = Time.realtimeSinceStartup + 3f;
                        do { yield return new WaitForEndOfFrame(); }
                        while (Time.realtimeSinceStartup < limit && Mathf.Abs(a.FlyHeight - 2.5f) < .32f);
                        float atPress = a.FlyHeight;
                        row["shown"] = SampleHeight(a, start);
                        VirtualPad.BeginHold((int)RewiredActionType.Func02);
                        yield return new WaitForEndOfFrame();
                        VirtualPad.EndHold();
                        row["press"] = SampleHeight(a, start);
                        row["feedback"] = product.PlayerMessage;
                        yield return PadVerticalSamples(a, start, row, "path", clip);
                        row["end"] = SampleHeight(a, start);
                        if (product.GamepadModeOpen) yield return VirtualPad.Press(PadBack);
                        yield return Frames(6);
                        bool ok = Mathf.Abs(atPress - 2.5f) > .3f && Mathf.Abs(atPress - 2.5f) < .95f
                            && (bool)row["open"] && LandedState(a) && !product.GamepadLayerHeld && product.AimLegCount == 0;
                        row["released"] = ok;
                        Check("direct pad moving Land: " + (up ? "climb" : "descent"), ok, row);
                        if (!ok) yield break;
                    }
                }
            }
            if (LandedState(a)) yield return PaidPadEdits(a, data, clip);
            data["bytes"] = clip.Save(Path.Combine(evidence.Directory, "clips", "direct-pad.gif"));
            Check("direct pad recording: injected buttons and stick", clip.Failure == null && (long)data["bytes"] > 0, data);
            evidence.WriteJson("direct-pad", data);
        }

        private IEnumerator PadVerticalSamples(UnitEntityData a, Vector3 anchor, JObject cell, string key, ClipRecorder clip)
        {
            var samples = new JArray();
            cell[key] = samples;
            float end = Time.realtimeSinceStartup + 6f;
            do
            {
                yield return new WaitForEndOfFrame();
                samples.Add(SampleHeight(a, anchor));
                if (samples.Count % 3 == 0) yield return clip.Capture();
            } while (Time.realtimeSinceStartup < end && product.AimLegCount != 0);
            yield return Frames(5);
        }
    }
}
