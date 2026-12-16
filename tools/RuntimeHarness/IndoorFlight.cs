using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator VisitPoint(CeilingPoint point, JObject record)
        {
            var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(point.EnterPoint);
            record["id"] = point.Id;
            record["loaded"] = false;
            if (enter?.Area == null) yield break;
            if (Game.Instance.CurrentlyLoadedArea == enter.Area)
            {
                Game.Instance.IsPaused = true;
                record["loaded"] = true;
                record["area"] = enter.Area.name;
            }
            else yield return LoadForResearch(enter, record, loaded => record["loaded"] = loaded);
        }

        private IEnumerator IndoorFlight(UnitEntityData a, UnitEntityData b)
        {
            PlacementProbe.Install(harmony);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("stopPlacementProbe", () =>
            {
                PlacementProbe.Watch = null;
                PlacementProbe.Trace = null;
                LandIfHeld(a, b);
            }));

            foreach (string id in new[] { "TR2", "VT6", "SL1" })
            {
                var point = CeilingPoints.All.Single(p => p.Id == id);
                var data = new JObject();
                yield return VisitPoint(point, data);
                if ((bool)data["loaded"] && a.View != null && !product.OwnedAltitude(a).HasValue)
                    yield return WithSourceWatch(FlightAtPoint(a, point, data), a, b);

                evidence.WriteJson("air-" + id + ".json", data);
                bool complete = (bool?)data["observed"] == true;
                Check("r01 placement observed: " + id, complete, data);
                Check("r01 within 0.05 m: " + id, complete && (bool?)data["within"] == true, new JObject
                {
                    ["id"] = id, ["observed"] = complete, ["maxError"] = data["maxError"],
                });
                if (product.OwnedAltitude(a).HasValue) yield break;
                if (id == "SL1" && (int?)data["levelBearings"] == 0)
                {
                    var local = new JObject { ["id"] = "SL1-local", ["loaded"] = data["loaded"] };
                    yield return WithSourceWatch(FlightAtPoint(a, point.Copy("-local"), local), a, b);
                    evidence.WriteJson("air-SL1-local.json", local);
                    Check("r01 adjacent control: SL1-local", (bool?)local["observed"] == true && (bool?)local["within"] == true, local);
                }
            }
        }

        // Reject endpoints away from the walkable floor or from the VT6
        // plane. The witness below is a planning probe, never counted as
        // evidence of what the movement writer selected.
        private static Vector3? TwoMetreTarget(Vector3 start, bool underPlane)
        {
            // Open sky is a height control. Prefer the most level
            // straight strip, avoiding floor seams before taking off.
            float best = float.MaxValue;
            Vector3? chosen = null;
            for (int i = 0; i < 32; ++i)
            {
                Vector3 direction = Quaternion.Euler(0, i * 11.25f, 0) * Vector3.forward;
                bool clear = true;
                float relief = 0f;
                int samples = underPlane ? 8 : 40;
                for (int j = 0; j <= samples; ++j)
                {
                    Vector3 p = start + direction * (2f * j / samples);
                    if ((Node(p) - p).To2D().magnitude > 0.05f
                        || !Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f, NativeProbe.GroundMask)
                        || Mathf.Abs(hit.point.y - p.y) > 0.3f
                        || (underPlane && (!Physics.Raycast(p + Vector3.up * 7f, Vector3.down, out RaycastHit plane, 2f, NativeProbe.GroundMask)
                            || plane.collider.name.IndexOf("Black_Plane", StringComparison.OrdinalIgnoreCase) < 0)))
                    {
                        clear = false;
                        break;
                    }

                    relief = Mathf.Max(relief, Mathf.Abs(hit.point.y - start.y));
                }

                if (!clear) continue;
                if (underPlane) return start + direction * 2f;
                if (relief < best)
                {
                    chosen = start + direction * 2f;
                    best = relief;
                }
            }

            return chosen;
        }

// Plan once, before moving any character. The stone/plank seam at
        // SL1 is narrower than the native ground contact. Require a single
        // open-air strip with level support across a 40 cm lane. If the
        // named start cannot meet it, keep that result and identify the
        // nearest surveyed local control separately, never as SL1.
        private static Vector3? SurveyStrip(Vector3 start, JObject report)
        {
            int tested = 0;
            float best = float.MaxValue;
            Vector3? target = null;
            float[] sides = { 0f, -0.2f, 0.2f };
            for (int i = 0; i < 180; ++i)
            {
                var dir = Quaternion.Euler(0, i * 2f, 0) * Vector3.forward;
                var lateral = Vector3.Cross(Vector3.up, dir);
                float relief = 0f;
                bool clear = true;
                for (int j = 0; j <= 40 && clear; ++j)
                {
                    Vector3 p = start + dir * (0.05f * j);
                    if ((Node(p) - p).To2D().magnitude > 0.05f
                        || Physics.Raycast(p + Vector3.up * 0.3f, Vector3.up, 12f, NativeProbe.GroundMask))
                    {
                        clear = false;
                        break;
                    }

                    foreach (float offset in sides)
                    {
                        if (!Physics.Raycast(p + lateral * offset + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 5f, NativeProbe.GroundMask)
                            || Mathf.Abs(hit.point.y - start.y) > 0.025f)
                        {
                            clear = false;
                            break;
                        }

                        relief = Mathf.Max(relief, Mathf.Abs(hit.point.y - start.y));
                    }
                }

                if (!clear) continue;
                tested++;
                if (relief >= best) continue;
                best = relief;
                target = start + dir * 2f;
            }

            report["levelBearings"] = tested;
            if (target.HasValue) report["relief"] = best;
            return target;
        }

        private IEnumerator FlightAtPoint(UnitEntityData a, CeilingPoint point, JObject data)
        {
            float height = point.Id == "VT6" ? 5f : 9f;
            bool walk = point.Id != "TR2";
            var guess = new Vector3(point.X, point.Y, point.Z);
            if (!Physics.Raycast(guess + Vector3.up * 2f, Vector3.down, out RaycastHit bottom, 5f, NativeProbe.GroundMask)) yield break;
            Vector3 start = bottom.point;
            data["floor"] = NativeProbe.V(start);
            data["ground"] = bottom.collider.name;
            data["requested"] = height;
            Vector3? target = null;
            if (point.Id == "SL1")
            {
                target = SurveyStrip(start, data);
                // Keep the original automatic 2 m trial where no flat
                // reference exists. It still counts against the limit.
                if (!target.HasValue) target = TwoMetreTarget(start, false);
            }
            else if (point.Id == "SL1-local")
            {
                Vector3 reference = start;
                for (int i = 1; i <= 12 && !target.HasValue; ++i)
                {
                    for (int j = 0; j < 16 && !target.HasValue; ++j)
                    {
                        Vector3 p = reference + Quaternion.Euler(0, 22.5f * j, 0) * Vector3.forward * (i * 0.5f);
                        if (!Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out RaycastHit g, 4f, NativeProbe.GroundMask)
                            || Mathf.Abs(g.point.y - reference.y) > 0.5f) continue;
                        target = SurveyStrip(g.point, data);
                        if (!target.HasValue) continue;
                        start = g.point;
                        data["floor"] = NativeProbe.V(start);
                        data["ground"] = g.collider.name;
                        data["offset"] = i * 0.5f;
                    }
                }
            }
            else if (walk) target = TwoMetreTarget(start, true);
            if (target.HasValue) data["target"] = NativeProbe.V(target.Value);
            if (point.Id == "SL1")
            {
                // The alarm entrance can start combat even while walking
                // the courtyard. Use the lab's reversible bystander list.
                // No AI, placement or combat hooks are changed.
                foreach (UnitEntityData unit in LivingUnits().Where(u => u.IsPlayersEnemy
                    && !Game.Instance.Player.Party.Contains(u)).ToList())
                {
                    clearedBystanders.Add(unit);
                    unit.IsInGame = false;
                }

                data["hostilesSetAside"] = clearedBystanders.Count;
            }

            a.Commands.InterruptAll();
            // Let the game's view follow the entity in ordinary play.
            // Forcing placement immediately while paused would copy the
            // old transform back to the entity (054508Z).
            a.Position = start;
            WriterTrace.Trace(a.View);
            Select(a);
            Focus(a);
            var wings = GrantWingsAbility(a, DiagnoseWings[0][2], point.Id);
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            Game.Instance.IsPaused = false;
            yield return Seconds(0.6f);
            data["combat"] = Game.Instance.Player.IsInCombat;
            data["modeAtTakeoff"] = Game.Instance.CurrentMode.ToString();
            data["before"] = NativeProbe.V(a.Position);
            data["viewBefore"] = NativeProbe.V(a.View.transform.position);
            if (Game.Instance.Player.IsInCombat || Game.Instance.IsPaused || product.OwnedAltitude(a).HasValue
                || (a.Position - start).magnitude > 0.05f || (a.View.transform.position - start).magnitude > 0.05f) yield break;

            var samples = new JArray();
            var trace = new JArray();
            data["samples"] = samples;
            data["casts"] = trace;
            PlacementProbe.Trace = trace;
            PlacementProbe.Watch = a.View;
            PlacementProbe.Phase = "takeoff";
            bool valid = true;
            float peak = 0f;
            void Observe()
            {
                Vector3 pos = a.Position;
                // Anchor each floor query to the surveyed low surface, never
                // to the flyer's current Y or an inferred Y minus its carrier.
                Vector3 origin = new Vector3(pos.x, start.y + 2f, pos.z);
                bool found = Physics.Raycast(origin, Vector3.down, out RaycastHit floor, 5f, NativeProbe.GroundMask);
                float? error = found ? (float?)(pos.y - floor.point.y - height) : null;
                float? owned = product.OwnedAltitude(a);
                valid &= found && Near(floor.point.y, start.y, 0.3f) && Near(a.FlyHeight, height)
                    && owned.HasValue && Near(owned.Value, height) && !Game.Instance.IsPaused && !Game.Instance.Player.IsInCombat;
                if (error.HasValue) peak = MaxAbs(peak, error.Value);
                samples.Add(new JObject
                {
                    ["frame"] = Time.frameCount, ["phase"] = PlacementProbe.Phase, ["entityY"] = pos.y,
                    ["viewY"] = a.View.transform.position.y, ["x"] = pos.x, ["z"] = pos.z,
                    ["combat"] = Game.Instance.Player.IsInCombat, ["paused"] = Game.Instance.IsPaused,
                    ["owned"] = owned, ["carrier"] = a.FlyHeight, ["error"] = error,
                    ["floor"] = found ? (float?)floor.point.y : null, ["name"] = found ? floor.collider.name : null,
                    ["casts"] = trace.Count,
                });
            }

            data["takeoff"] = product.TryTakeOff(a, height);
            Observe();
            PlacementProbe.Phase = "hold";
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Observe();
                valid &= (a.Position - start).To2D().magnitude < 0.05f;
            }

            evidence.Shot("air-" + point.Id + "-hold");
            data["holdError"] = peak;
            if (walk && valid && target.HasValue)
            {
                PlacementProbe.Phase = "travel";
                var move = new UnitMoveTo(target.Value, 0f);
                // Use a two-point native path only for a pre-qualified
                // reference strip. Retain the automatic route at the seam.
                bool singleLeg = (int?)data["levelBearings"] > 0;
                if (singleLeg) move.ForcedPath = new ForcedPath(new List<Vector3> { start, target.Value });
                data["specifiedLeg"] = singleLeg;
                a.Commands.Run(move);
                float deadline = Time.realtimeSinceStartup + 6f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    Observe();
                    if ((target.Value - a.Position).To2D().magnitude < 0.05f) break;
                }

                PlacementProbe.Phase = "arrival";
                for (int i = 0; i < 20; i++) { yield return null; Observe(); }
                data["travel"] = (a.Position - start).To2D().magnitude;
                data["short"] = (target.Value - a.Position).To2D().magnitude;
                evidence.Shot("air-" + point.Id + "-after");
                valid &= (float)data["short"] < 0.05f;
            }

            bool Saw(string kind) => trace.Any(t => (string)t["writer"] == kind && (string)t["cast"] == "ray"
                && (bool)t["hit"] && (int)t["mask"] == NativeProbe.GroundMask);
            data["within"] = peak <= 0.05f;
            data["maxError"] = peak;
            data["observed"] = valid && Saw("place") && (!walk || (target.HasValue && Saw("move")));
            // Separate induced standing placement from spontaneous samples.
            // Run it only after both requested phases, before releasing.
            PlacementProbe.Phase = "induced";
            if (valid)
            {
                a.View.ForcePlaceAboveGround();
                Observe();
            }

            PlacementProbe.Phase = "landing";
            a.Commands.InterruptAll();
            LandIfHeld(a);
            yield return Frames(4);
            data["released"] = !product.OwnedAltitude(a).HasValue && Near(a.FlyHeight, 0f);
            data["releasePosition"] = NativeProbe.V(a.Position);
            data["observed"] = (bool)data["observed"] && (bool)data["released"];
            PlacementProbe.Watch = null;
            PlacementProbe.Trace = null;
        }
    }
}
