using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator HoverOrder(DestinationSample cursor, float target, string name)
        {
            var ground = GroundOf(flyer);
            float from = flyer.FlyHeight;
            cursor.X += 55f;
            cursor.Y = Screen.height * (target > from ? .2f : .8f);
            cursor.Ground = ground;
            yield return Frames(4);
            int orders = product.AimOrdersCommitted, paths = product.AimRouteRequests;
            cursor.Ctrl = true;
            yield return Frames(3);
            float delta = target - from;
            cursor.Y += (60f * delta + Math.Sign(delta) * 5f) * Screen.height / 1080f;
            yield return Frames(4);
            var samples = new JArray();
            var row = new JObject { ["from"] = from, ["target"] = product.AimTarget, ["samples"] = samples };
            trial[name] = row;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, ground, 0, false, false);
            cursor.Ctrl = false;
            for (float end = Time.realtimeSinceStartup + 12f; Time.realtimeSinceStartup < end;)
            {
                yield return new WaitForEndOfFrame();
                samples.Add(SampleHeight(flyer, ground));
                if (product.AimOrdersCommitted > orders && product.AimLegCount == 0) break;
            }
            row["orders"] = product.AimOrdersCommitted - orders;
            row["searches"] = product.AimRouteRequests - paths;
            row["end"] = product.OwnedAltitude(flyer);
            RequireSave("in-place " + name, (int)row["orders"] == 1 && (int)row["searches"] == 0
                && Math.Abs(((float?)row["target"] ?? -1f) - target) < .001f
                && Math.Abs(((float?)row["end"] ?? -1f) - target) < .001f
                && samples.Any(r => (float)r["height"] > Math.Min(from, target) + .01f
                    && (float)r["height"] < Math.Max(from, target) - .01f)
                && samples.All(r => (float)r["drift"] <= .05f), row);
        }

        private IEnumerator HoverAfterLoad()
        {
            TrialUnpause();
            Select(flyer);
            Focus(flyer);
            yield return WitnessIcon(true);
            evidence.Shot("fraction-resumed");
            StartInjector();
            var input = new DestinationSample();
            AimInjector.Destination = input;
            bool previous = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDestinations", () => product.SetDestinationControls(previous)));
            product.SetDestinationControls(true);
            yield return Frames(6);
            yield return HoverOrder(input, AisleHigh, "high");
            flyer.Orientation = Quaternion.LookRotation(AisleGoal - AisleHome).eulerAngles.y;
            yield return Frames(6);
            float body = Mathf.Max(2f * flyer.Corpulence, 1.8f * flyer.View.GetSizeScale());
            var before = flyer.Position;
            var refused = new JObject {
                ["start"] = DecisionAt(AisleHome, AisleHigh, flyer.Corpulence, body),
                ["middle"] = DecisionAt(AisleUnder, AisleHigh, flyer.Corpulence, body),
                ["end"] = DecisionAt(AisleGoal, AisleHigh, flyer.Corpulence, body)
            };
            trial["blocked"] = refused;
            int orders = product.AimOrdersCommitted, rolls = product.PilotCheckCounts[0], fees = product.Settlements;
            int previews = product.AimPreviewRequests, paths = product.AimRouteRequests;
            input.Ground = AisleGoal;
            input.X += 130f;
            yield return Frames(2);
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, AisleGoal, 0, false, false);
            yield return Seconds(.3f);
            yield return WaitFor("route decision", 6, () => !product.AimCommitPending);
            yield return Frames(4);
            refused["reason"] = product.AimLastOrder;
            refused["red"] = product.AimDrawnRefused;
            refused["drift"] = (flyer.Position - before).magnitude;
            refused["height"] = flyer.FlyHeight;
            refused["orders"] = product.AimOrdersCommitted - orders;
            refused["rolls"] = product.PilotCheckCounts[0] - rolls;
            refused["settlements"] = product.Settlements - fees;
            refused["previews"] = product.AimPreviewRequests - previews;
            refused["paths"] = product.AimRouteRequests - paths;
            evidence.Shot("fraction-high-refused");
            RequireSave("high route blocked", (bool)refused["red"] && (product.AimLastOrder ?? "").Contains("chandelier")
                && (float)refused["drift"] < .002f && ReachedStep(flyer, AisleHigh) && product.AimLegCount == 0
                && (int)refused["orders"] == 0 && (int)refused["rolls"] == 0 && (int)refused["settlements"] == 0
                && (int)refused["previews"] == 0 && (int)refused["paths"] > 0, refused);
            yield return HoverOrder(input, .5f, "low");
            yield return TravelAfterLoad(AisleGoal, .5f, "airMove", input);
            RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
            input.Ui = true;
            var land = Outcome(flyer, "land", trial, "land");
            yield return WaitFor("paid motion ended", 10, () => product.AimLegCount == 0 && LandedState(flyer));
            trial["landed"] = Snapshot(flyer, 0);
            RequireSave("controlled landing", land?.Accepted == true && (bool)trial["landed"]["ok"]);
            yield return WitnessIcon(false);
            yield return TravelAfterLoad(flyer.Position - Vector3.forward * 1.6f, 0, "walk");
            RequireSave("walk away", (bool)trial["walk"]["ok"]);
        }
    }
}
