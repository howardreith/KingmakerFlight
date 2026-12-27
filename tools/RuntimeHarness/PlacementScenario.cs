using System;
using System.Collections;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The second freeze's review (Codex R2-F1), `s17-placement-open`: support sampling and placement prediction. Under open
    /// sky, a thin collider on the game's placement mask is put 2.9 m above the floor on a level order's line. A Wings flyer
    /// 1.8 m tall hovering at 1 m clears it with its body (top 2.8 m), while the game's own placement ray, from 2 m above the
    /// body (3.0 m), would meet it first and carry the character onto it. The order at 1 m must be refused before it moves,
    /// or carried below the surface; the flyer must never leave its floor. The control is the same order at 0.5 m, where the
    /// placement ray starts at 2.5 m, under the surface: it flies straight through, uninterrupted.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator QualifyPlacement(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject { ["input"] = "resolved game ground clicks with an injected pointer and floor point; a lab collider on the default layer" };
            stages.Add(new JObject { ["label"] = "placement", ["record"] = record });
            bool initialDestinations = product.DestinationControls;
            GameObject beam = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("placement", () =>
            {
                if (beam != null) UnityEngine.Object.Destroy(beam);
                AimInjector.Destination = null;
                LandIfHeld(a, b);
                product.SetDestinationControls(initialDestinations);
            }));
            bool sourced = false;
            yield return PlaytestSource(a, record, r => sourced = r);
            if (!sourced) { Check("placement setup: the flight source", false, record); yield break; }
            Select(a);
            Game.Instance.UI.SelectionManager.UnselectUnit(b);
            StartDestinationInput();
            var input = new DestinationSample();
            AimInjector.Destination = input;
            Focus(a);
            Vector3 home = GroundOf(a);
            Vector3 forward = AwayFromCamera(a);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 target = home + right * 6f, middle = home + right * 3f;
            float floorY = FloorAt(middle, home.y);
            target.y = FloorAt(target, home.y);
            record["floorRise"] = Math.Abs(target.y - home.y) + Math.Abs(floorY - home.y);

            // The surface: 2.5 m wide across the line, 3 m along it, 5 cm thick, its underside 2.9 m above the floor.
            beam = new GameObject("Flight lab placement surface");
            beam.layer = 0;
            beam.transform.position = new Vector3(middle.x, floorY + 2.9f + .025f, middle.z);
            beam.transform.rotation = Quaternion.LookRotation(right, Vector3.up);
            beam.AddComponent<BoxCollider>().size = new Vector3(2.5f, .05f, 3f);
            yield return Frames(3);
            record["layerInPlacementMask"] = (2097409 & 1) != 0;
            record["surfaceUnderside"] = 2.9f;
            record["surfaceHit"] = Physics.Raycast(new Vector3(middle.x, floorY + 3.2f, middle.z), Vector3.down, out RaycastHit seen, 1f, 2097409)
                && seen.collider != null && seen.collider.gameObject == beam;

            // One level order at a height, watched: the highest the character's feet came above the floor under it, the end.
            IEnumerator Order(string name, float height, JObject row)
            {
                record[name] = row;
                a.Commands.InterruptAll();
                yield return Seconds(.3f);
                a.Position = new Vector3(home.x, a.Position.y, home.z);
                yield return Seconds(.5f);
                if (!product.OwnedAltitude(a).HasValue) { Outcome(a, "ascend", row, "takeoff"); yield return Seconds(1.5f); }
                row["heightOrder"] = product.TrySetAltitude(a, height) ?? "ok";
                for (float w = 0f; w < 6f && Math.Abs((product.OwnedAltitude(a) ?? -1f) - height) > .02f; w += .1f) yield return Seconds(.1f);
                row["heightBefore"] = product.OwnedAltitude(a);
                row["ready"] = Math.Abs((product.OwnedAltitude(a) ?? -1f) - height) <= .02f;
                if (!(bool)row["ready"]) yield break;
                Vector3 start = a.Position;
                yield return PlaytestRealTimeClick(a, target, row, input);
                row["drawnLabel"] = product.AimLabel;
                float highest = 0f;
                var samples = new JArray();
                for (float w = 0f; w < 12f; w += .1f)
                {
                    yield return Seconds(.1f);
                    float above = a.Position.y - FloorAt(a.Position, home.y);
                    highest = Math.Max(highest, a.Position.y - home.y);
                    if (samples.Count < 120) samples.Add(new JArray(Math.Round((a.Position - start).To2D().magnitude, 2), Math.Round(above, 3), Math.Round(a.Position.y - home.y, 3)));
                    if (product.AimLegCount == 0 && !product.AimCommitPending && product.Optional("CourseStepNow") == null && w > 1f) break;
                }
                row["samples"] = samples;
                row["highestAboveFloor"] = highest;
                row["moved"] = (a.Position - start).To2D().magnitude;
                row["toTarget"] = (a.Position - target).To2D().magnitude;
                row["message"] = product.PlayerMessage;
                row["refusal"] = (string)product.Optional("RouteRefusalAt");
                row["heightAfter"] = product.OwnedAltitude(a);
                row["floorAfter"] = a.Position.y - (product.OwnedAltitude(a) ?? 0f) - home.y;
            }

            var high = new JObject();
            yield return Order("high", 1f, high);
            var low = new JObject();
            yield return Order("control", .5f, low);
            bool setup = (bool)record["surfaceHit"] && (bool)record["layerInPlacementMask"] && (float)record["floorRise"] < .1f;
            Check("placement setup: a Wings flyer under open sky and a thin surface on the placement mask 2.9 m above a level order's line", setup, record);
            // Never carried onto the surface: the feet stay well under it (a carried character would stand on it, 2.95 m up).
            CheckWhen(setup && (bool?)high["ready"] == true, "the surface in place and the flyer hovering at 1 m",
                "placement high: an order at 1 m under the surface (clear of the body, inside the game's placement ray) is refused before it moves or carried below the surface; the flyer never leaves its floor",
                () => (float)high["highestAboveFloor"] < 1.3f && Math.Abs((float)high["floorAfter"]) < .1f
                    && ((float)high["moved"] < .1f || (float)high["toTarget"] < .6f), high);
            CheckWhen(setup && (bool?)low["ready"] == true, "the surface in place and the flyer hovering at 0.5 m",
                "placement control: the same order at 0.5 m (the placement ray under the surface) flies straight through to its point at its height",
                () => (int)low["committed"] == 1 && (float)low["toTarget"] < .6f && Math.Abs(((float?)low["heightAfter"] ?? -1f) - .5f) < .03f
                    && (float)low["highestAboveFloor"] < .8f, low);
        }
    }
}
