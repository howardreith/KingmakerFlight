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
            // Pro review R22: since Sprint 16 the high order under the chandelier is planned (a descent in place to the
            // passage's height, the passage flown low), not refused. Waited for to its end, the lowest height sampled.
            float lowest = flyer.FlyHeight;
            yield return Seconds(.3f);
            yield return WaitFor("planned course", 30, () =>
            {
                lowest = Math.Min(lowest, flyer.FlyHeight);
                return !product.AimCommitPending && product.AimLegCount == 0 && product.Optional("CourseStepNow") == null && !product.AimDescentPending;
            });
            yield return Frames(4);
            string reason = product.AimLastOrder ?? "";
            refused["reason"] = reason;
            refused["notice"] = product.PlayerMessage;
            refused["red"] = product.AimDrawnRefused;
            refused["height"] = flyer.FlyHeight;
            refused["lowest"] = lowest;
            refused["rest"] = (flyer.Position - AisleGoal).To2D().magnitude;
            refused["orders"] = product.AimOrdersCommitted - orders;
            refused["rolls"] = product.PilotCheckCounts[0] - rolls;
            refused["previews"] = product.AimPreviewRequests - previews;
            refused["paths"] = product.AimRouteRequests - paths;
            refused["stage"] = (string)product.Optional("LandWalkStage");
            evidence.Shot("fraction-high-planned");
            float? passage = PlannedHeight(reason + " " + (product.PlayerMessage ?? ""));
            refused["passageHeight"] = passage;
            RequireSave("high route planned", !(bool)refused["red"] && passage.HasValue && passage.Value < AisleHigh
                && (int)refused["orders"] == 1 && (int)refused["rolls"] == 0 && (int)refused["previews"] == 0
                && lowest <= passage.Value + .01f && (float)refused["rest"] < .6f && (string)refused["stage"] == "done", refused);
            yield return HoverOrder(input, .5f, "low");
            // The crossing back under the chandelier at 0.5 m, then the landing and a walk along the aisle.
            yield return TravelAfterLoad(AisleHome, .5f, "airMove", input);
            RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
            input.Ui = true;
            var land = Outcome(flyer, "land", trial, "land");
            yield return WaitFor("paid motion ended", 10, () => product.AimLegCount == 0 && LandedState(flyer));
            trial["landed"] = Snapshot(flyer, 0);
            RequireSave("controlled landing", land?.Accepted == true && (bool)trial["landed"]["ok"]);
            yield return WitnessIcon(false);
            Vector3 along = AisleGoal - flyer.Position;
            along.y = 0f;
            yield return TravelAfterLoad(flyer.Position + along.normalized * 1.6f, 0, "walk");
            RequireSave("walk away", (bool)trial["walk"]["ok"]);
        }

        // The height a planned course's notice names: "... descends here to 1.16 m to pass the low passage."
        private static float? PlannedHeight(string text)
        {
            foreach (string mark in new[] { "descends here to ", "descends to " })
            {
                int i = text.IndexOf(mark, StringComparison.Ordinal);
                if (i < 0) continue;
                string rest = text.Substring(i + mark.Length);
                int j = rest.IndexOf(" m", StringComparison.Ordinal);
                if (j > 0 && float.TryParse(rest.Substring(0, j), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h)) return h;
            }
            return null;
        }
    }
}
