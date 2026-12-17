using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private static Vector3 South => new Vector3(-1.25f, -7.964f, -53.75f);
        private static Vector3 North => new Vector3(-1.25f, -7.964f, -48.5f);

        private static float? SideStone(Vector3 origin, Vector3 dir, List<MeshCollider> pieces)
        {
            float? distance = null;
            foreach (var part in pieces)
                if (part.Raycast(new Ray(origin, dir), out RaycastHit hit, 12f) &&
                    (!distance.HasValue || hit.distance < distance.Value)) distance = hit.distance;
            return distance;
        }

        private IEnumerator StoneAudit(UnitEntityData a, UnitEntityData b)
        {
            var site = CeilingPoints.All.Single(p => p.Id == "VT2");
            var data = new JObject();
            yield return VisitPoint(site, data);
            if (!(bool)data["loaded"]) { Check("arch: loaded", false, data); yield break; }
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            Check("arch: loaded", !product.PilotEnabled && !product.DestinationControls && !product.OwnedAltitude(a).HasValue,
                new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid, ["bystanders"] = clearedBystanders.Count });
            var volume = new Bounds((South + North) * 0.5f + Vector3.up * 4.5f, new Vector3(24f, 6f, 10f));
            var root = new GameObject(ProbeRoot);
            var samples = new JArray();
            var sections = new JArray();
            var plates = new RoomAdmission.Sample[21, 55];
            int layer = FreePhysicsLayer();
            try
            {
                var parts = new List<MeshCollider>();
                foreach (var m in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
                {
                    if (m.sharedMesh == null || m.GetComponentInParent<UnitEntityView>() != null) continue;
                    var visual = m.GetComponent<MeshRenderer>();
                    if (visual == null || !visual.enabled || !visual.bounds.Intersects(volume)) continue;
                    parts.Add(SurveyCopy(new Dormant { Source = m.transform, Shape = m.sharedMesh }, layer, root));
                }
                Physics.SyncTransforms();
                for (int j = 0; j <= 54; j++)
                {
                    float z = -54.5f + j * 0.125f;
                    for (int h = 0; h < 4; h++)
                    {
                        var origin = new Vector3(-1.25f, -3.55f + h * 0.2f, z);
                        sections.Add(new JArray(z, origin.y, SideStone(origin, Vector3.left, parts), SideStone(origin, Vector3.right, parts)));
                    }
                    for (int i = 0; i <= 20; i++)
                    {
                        var p = new Vector3(-2.5f + i * 0.125f, -7.96f, z);
                        if (!Beneath(p, -7.96f, out RaycastHit floor)) continue;
                        var q = floor.point;
                        var map = LocalMapArea.GetClosest(q);
                        float lift = Physics.SphereCast(q + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim, 1f,
                            NativeProbe.GroundMask) ? 0.25f - rim.distance : 100f;
                        // No dormant ceiling at this arch. The approved manual
                        // section is below the measured side wall at -3.15.
                        // Require independent wall evidence and a clear shaft
                        // at each column, including any lower overhead hit.
                        float? upper = SurfaceAbove(q + Vector3.up * 1.7f, parts);
                        var east = SideStone(new Vector3(p.x, -3.15f, p.z), Vector3.right, parts);
                        bool clear = Physics.Raycast(q + Vector3.up * 4.5f, Vector3.down, out RaycastHit test, 5f,
                            NativeProbe.GroundMask) && Mathf.Abs(test.point.y - q.y) <= 0.01f;
                        plates[i, j] = new RoomAdmission.Sample
                        {
                            X = p.x, Z = p.z, Floor = q.y, Up = floor.normal.y, Snap = (Node(q) - q).To2D().magnitude,
                            Area = Game.Instance.CurrentlyLoadedArea.AssetGuid, Part = map?.AreaPart?.AssetGuid,
                            Map = map?.gameObject.scene.name, Surface = floor.collider.gameObject.scene.name,
                            Overhead = east.HasValue ? (float?)Mathf.Min(-3.15f, upper ?? -3.15f) : null,
                            Placement = clear, Lift = lift
                        };
                        samples.Add(new JArray(p.x, q.y, p.z, upper,
                            (Node(q) - q).To2D().magnitude, lift, map?.AreaPart?.AssetGuid, map?.gameObject.scene.name,
                            floor.collider.gameObject.scene.name, floor.collider.name, floor.normal.y, clear, east));
                    }
                }
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            yield return Frames(3);
            data["samples"] = samples;
            data["sections"] = sections;
            evidence.WriteJson("arch-section.json", data);
            var underside = samples.Where(s => s[3].Type != JTokenType.Null).ToList();
            Check("arch: section", root == null && samples.Count == 21 * 55 && underside.Count > 20
                && samples.All(s => (float)s[4] <= 0.05f), new JObject
                {
                    ["columns"] = samples.Count, ["measured"] = underside.Count,
                    ["underside"] = underside.Count == 0 ? null : (float?)underside.Min(s => (float)s[3]),
                    ["minFloor"] = samples.Min(s => (float)s[1]), ["maxFloor"] = samples.Max(s => (float)s[1]),
                    ["lift"] = samples.Max(s => (float)s[5]), ["snap"] = samples.Max(s => (float)s[4])
                });
            const string level = "0ec59b25ded041d43a9399768db58ca6", scene = "VordakaiTombLevel1_Static";
            foreach (bool south in new[] { true, false })
            {
                int first = south ? 0 : 36, last = south ? 16 : 54;
                var grant = new RoomAdmission(level, level, scene, scene, -2.5f, 0,
                    south ? -54.5f : -50f, south ? -52.5f : -47.75f, -8f, -7.93f, -3.25f, 20, last - first, false);
                for (int i = 0; i <= 20; i++)
                for (int j = first; j <= last; j++) grant.Add(plates[i, j]);
                Check("grant: " + (south ? "south" : "north"), root == null && grant.Refusal == null,
                    new JObject { ["expected"] = grant.Expected, ["rejection"] = grant.Refusal });
            }
            yield return ScreenCamera("arch-south", South + Vector3.up * 2f, Quaternion.Euler(-22f, 0f, 0f), false, 95f, 60f);
            yield return ScreenCamera("arch-north", North + Vector3.up * 2f, Quaternion.Euler(-22f, 180f, 0f), false, 95f, 60f);
            yield return WithSourceWatch(LowPass(a), a, b);
        }

        private IEnumerator LowPass(UnitEntityData a)
        {
            // Matched diagnostic legs. Finish both never-flown controls
            // before any takeoff. The continuous round trip is a separate test.
            foreach (bool air in new[] { false, true })
            foreach (bool reverse in new[] { false, true })
            {
                Vector3 start = reverse ? North : South;
                Vector3 end = reverse ? South : North;
                string heading = reverse ? "southbound" : "northbound";
                yield return WorldStart(a, start, heading);
                a.Orientation = reverse ? 180f : 0f;
                yield return Frames(6);
                var trip = new Trip();
                var trace = new JArray();
                if (!air)
                {
                    yield return ObserveTrip(a, end, start.y, 0f, trip, samples: trace);
                    trip.Row["samples"] = trace;
                    Check("sill: ground " + heading, trip.Passed && trace.Count >= 8, trip.Row);
                    continue;
                }
                var up = Outcome(a, "ascend");
                yield return Frames(7);
                if (up.Accepted && ReachedStep(a, 0.5f)) yield return ObserveTrip(a, end, start.y, 0.5f, trip, samples: trace);
                trip.Row["samples"] = trace;
                trip.Row["began"] = up.Accepted;
                var land = Outcome(a, "land");
                yield return Frames(8);
                trip.Row["down"] = NativeProbe.V(a.Position);
                Check("arch: " + heading, trip.Passed && trace.Count >= 8 && land.Accepted && LandedState(a)
                    && (a.Position - end).magnitude <= 0.05f, trip.Row);
                if (product.OwnedAltitude(a).HasValue) yield break;
            }
        }
    }
}
