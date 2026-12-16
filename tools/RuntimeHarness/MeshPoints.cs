using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // §5 of KF-RESEARCH-01. Nothing in the scene is switched on. Only
        // pose data and a reference to the source mesh cross into a copy.
        private const string ProbeRoot = "KF-r01-two-rays";

        private static bool LightingCandidate(Dormant d) =>
            !d.UnitAttached && (d.Path.IndexOf("Ceiling", StringComparison.OrdinalIgnoreCase) >= 0
                || d.Path.IndexOf("LIGHT_SETUP", StringComparison.OrdinalIgnoreCase) >= 0);

        private static int FreePhysicsLayer()
        {
            var used = new HashSet<int>(Resources.FindObjectsOfTypeAll<Collider>()
                .Where(c => c != null && InLoadedScene(c.gameObject)).Select(c => c.gameObject.layer));
            return Enumerable.Range(8, 24).Reverse().First(i => !used.Contains(i)
                && string.IsNullOrEmpty(LayerMask.LayerToName(i)) && (NativeProbe.GroundMask & (1 << i)) == 0);
        }

        // Keep the scene hierarchy's exact scale/rotation order including
        // non-uniform parent scales. A lossyScale copy could change a hit.
        private static JObject TwoRays(Transform source, Mesh mesh, Bounds world, Vector3 floor, int layer)
        {
            var data = new JObject
            {
                ["minY"] = world.min.y, ["maxY"] = world.max.y, ["mesh"] = mesh?.name, ["status"] = "missing",
            };
            if (source == null || mesh == null) return data;
            var root = new GameObject(ProbeRoot);
            try
            {
                var path = new Stack<Transform>();
                for (var p = source; p != null; p = p.parent) path.Push(p);
                Transform pose = root.transform;
                foreach (Transform p in path)
                {
                    var node = new GameObject("pose");
                    node.transform.SetParent(pose, false);
                    node.transform.localPosition = p.localPosition;
                    node.transform.localRotation = p.localRotation;
                    node.transform.localScale = p.localScale;
                    pose = node.transform;
                }

                pose.gameObject.layer = layer;
                var copy = pose.gameObject.AddComponent<MeshCollider>();
                copy.sharedMesh = mesh;
                Physics.SyncTransforms();
                data["bounds"] = NativeProbe.V(copy.bounds.size);
                if (copy.sharedMesh != mesh || copy.bounds.size.sqrMagnitude < 0.0001f) return data;
                int mask = 1 << layer;
                float low = floor.y + FloorLift;
                float high = Mathf.Max(low, world.max.y) + 1f;
                bool up = Physics.Raycast(new Vector3(floor.x, low, floor.z), Vector3.up, out RaycastHit a,
                    high - low, mask, QueryTriggerInteraction.Ignore);
                bool down = Physics.Raycast(new Vector3(floor.x, high, floor.z), Vector3.down, out RaycastHit b,
                    high - low, mask, QueryTriggerInteraction.Ignore);
                bool Valid(RaycastHit h) => h.collider == copy && h.point.y >= world.min.y - 0.001f && h.point.y <= world.max.y + 0.001f;
                data["up"] = up ? (float?)a.point.y : null;
                data["down"] = down ? (float?)b.point.y : null;
                data["status"] = (up && !Valid(a)) || (down && !Valid(b)) ? "inconclusive"
                    : up || down ? "hit" : "box only";
                return data;
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        private static bool VerifyWinding(Vector3 floor, int layer, bool facesUp, JObject data)
        {
            var source = new GameObject(ProbeRoot);
            source.SetActive(false);
            var mesh = new Mesh { name = facesUp ? "up" : "down" };
            try
            {
                source.transform.position = floor + Vector3.up * 5f;
                mesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
                mesh.triangles = facesUp ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateBounds();
                source.AddComponent<MeshFilter>().sharedMesh = mesh;
                // Avoid the common edge of the two triangles.
                JObject rays = TwoRays(source.transform, mesh, ToWorld(source.transform, mesh.bounds), floor + Vector3.right * 0.2f, layer);
                data[facesUp ? "facesUp" : "facesDown"] = rays;
                float? hit = (float?)rays[facesUp ? "down" : "up"];
                return (string)rays["status"] == "hit" && hit.HasValue && Mathf.Abs(hit.Value - floor.y - 5f) < 0.001f
                    && (float?)rays[facesUp ? "up" : "down"] == null;
            }
            finally
            {
                UnityEngine.Object.Destroy(source);
                UnityEngine.Object.Destroy(mesh);
            }
        }

        private static JObject CastColumn(string id, Vector3 sample, List<Dormant> lighting, int layer)
        {
            var hits = new JArray();
            var row = new JObject { ["id"] = id, ["sample"] = NativeProbe.V(sample), ["candidates"] = hits };
            if (!Physics.Raycast(sample + Vector3.up * 2f, Vector3.down, out RaycastHit floor, 100f, NativeProbe.GroundMask))
                return row;
            row["floor"] = floor.point.y;
            row["ground"] = floor.collider.name;
            // Use the original body-column selection for candidates. Count
            // only a triangle crossing the exact centre as a surface.
            foreach (var group in DormantInColumn(lighting, sample.x, sample.z, floor.point.y).GroupBy(d => d.Source))
            {
                Dormant d = group.OrderByDescending(t => t.Shape != null).ThenByDescending(t => t.IsCollider).First();
                JObject rays = TwoRays(d.Source, d.Shape, d.World, floor.point, layer);
                rays["object"] = d.Path;
                rays["source"] = d.Kind;
                hits.Add(rays);
            }

            return row;
        }

        private IEnumerator MeshPoints()
        {
            foreach (string area in new[] { "palace", "tavern", "vordakai", "staglord", "caves" })
            {
                var points = CeilingPoints.All.Where(p => p.Target == area && (area != "vordakai" || p.Id == "VT6")).ToList();
                var rows = new JArray();
                var data = new JObject { ["areaKey"] = area, ["points"] = rows };
                yield return VisitPoint(points[0], data);
                if (!(bool)data["loaded"])
                {
                    Check("r01 mesh samples: " + area, false, data);
                    continue;
                }

                int layer = FreePhysicsLayer();
                data["layer"] = layer;
                var control = new Vector3(points[0].X, points[0].Y, points[0].Z);
                bool up = VerifyWinding(control, layer, true, data);
                bool down = VerifyWinding(control, layer, false, data);
                yield return Frames(2);
                Check("r01 winding: " + area, up && down, new JObject
                {
                    ["facesUp"] = data["facesUp"], ["facesDown"] = data["facesDown"],
                });

                var lighting = DormantGeometry(new JObject()).Where(LightingCandidate).ToList();
                data["components"] = lighting.Count;
                if (area == "staglord")
                {
                    // The courtyard is an open-sky control, not the interior.
                    // Use the original binned survey floor and area-part tag.
                    int i = 0;
                    foreach (Vector3 nav in SurveyBins(new JObject()).Values.Take(MaxSurveyCells))
                    {
                        if (LocalMapArea.GetClosest(nav)?.AreaPart?.name != "StagLordFort_Indoor") continue;
                        rows.Add(CastColumn("SI" + (++i).ToString("000"), nav, lighting, layer));
                        if (i % 10 == 0) yield return null;
                    }
                }
                else
                {
                    foreach (var p in points)
                        rows.Add(CastColumn(p.Id, new Vector3(p.X, p.Y, p.Z), lighting, layer));
                }

                yield return Frames(3);
                bool cleared = !Resources.FindObjectsOfTypeAll<GameObject>().Any(o => o != null && o.name == ProbeRoot)
                    && !Resources.FindObjectsOfTypeAll<Collider>().Any(c => c != null && InLoadedScene(c.gameObject) && c.gameObject.layer == layer);
                data["cleared"] = cleared;
                data["ids"] = rows.Count;
                data["validFloors"] = rows.Count(r => (float?)r["floor"] != null);
                var casts = rows.SelectMany(r => r["candidates"].Children()).ToList();
                data["inconclusive"] = casts.Count(r => (string)r["status"] != "hit" && (string)r["status"] != "box only");
                data["hits"] = casts.Count(r => (string)r["status"] == "hit");
                data["boxes"] = casts.Count(r => (string)r["status"] == "box only");
                evidence.WriteJson("mesh-" + area + ".json", data);
                int expected = area == "staglord" ? 90 : area == "palace" ? 5 : area == "tavern" ? 6 : area == "caves" ? 4 : 1;
                Check("r01 mesh samples: " + area, rows.Count == expected && (int)data["validFloors"] == expected
                    && rows.Select(r => (string)r["id"]).Distinct().Count() == expected && (int)data["inconclusive"] == 0
                    && (area == "caves" ? casts.Count == 0 : casts.Count > 0), data);
                Check("r01 temporary geometry removed: " + area, cleared, new JObject { ["layer"] = layer });
                if (area == "palace") yield return PointStills(points.Single(p => p.Id == "PA3"));
            }
        }
    }
}
