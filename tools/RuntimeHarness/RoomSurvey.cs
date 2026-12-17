using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Lab only. One temporary collider per inactive surface. The original
        // lighting hierarchy is never enabled. Discard the temporary layer
        // before performing any gameplay, path search or clearance check.
        private static MeshCollider SurveyCopy(Dormant d, int layer, GameObject root)
        {
            var path = new Stack<Transform>();
            for (var p = d.Source; p != null; p = p.parent) path.Push(p);
            Transform pose = root.transform;
            foreach (var p in path)
            {
                var node = new GameObject("sample");
                node.transform.SetParent(pose, false);
                node.transform.localPosition = p.localPosition;
                node.transform.localRotation = p.localRotation;
                node.transform.localScale = p.localScale;
                pose = node.transform;
            }

            pose.gameObject.layer = layer;
            var copy = pose.gameObject.AddComponent<MeshCollider>();
            copy.sharedMesh = d.Shape;
            return copy;
        }

        private static float? SurfaceAbove(Vector3 at, List<MeshCollider> copies)
        {
            float? nearest = null;
            foreach (var copy in copies)
            {
                Bounds b = copy.bounds;
                if (at.x < b.min.x || at.x > b.max.x || at.z < b.min.z || at.z > b.max.z || b.max.y <= at.y + 0.3f) continue;
                float span = b.max.y - at.y + 1f;
                Ray up = new Ray(at + Vector3.up * 0.3f, Vector3.up);
                Ray down = new Ray(at + Vector3.up * span, Vector3.down);
                if (copy.Raycast(up, out RaycastHit a, span) && (!nearest.HasValue || a.point.y < nearest)) nearest = a.point.y;
                if (copy.Raycast(down, out RaycastHit d, span - 0.3f) && (!nearest.HasValue || d.point.y < nearest)) nearest = d.point.y;
            }

            return nearest;
        }

        private static IEnumerable<Vector3> SurveyColumns(string area)
        {
            if (area == "palace")
            {
                for (int i = -92; i <= 92; i++)
                for (int j = -62; j <= 64; j++)
                    yield return new Vector3(i * 0.5f, 1.3f, j * 0.5f);
            }
            else
            {
                foreach (Vector3 p in SurveyBins(new JObject()).Values.Take(2500)) yield return p;
            }

            if (area == "staglord")
            {
                yield return new Vector3(-100.6f, 2.333f, 36.995f);
                yield return new Vector3(-6.8056f, 0.0839f, -1.1667f);
            }
            foreach (var p in CeilingPoints.All.Where(p => p.Target == area)) yield return new Vector3(p.X, p.Y, p.Z);
        }

        private IEnumerator RoomSurvey()
        {
            foreach (string area in new[] { "palace", "tavern", "caves", "staglord" })
            {
                var p = CeilingPoints.All.First(a => a.Target == area);
                var data = new JObject();
                yield return VisitPoint(p, data);
                if (!(bool)data["loaded"])
                {
                    Check("rooms: " + area, false, data);
                    continue;
                }

                var columns = new JArray();
                var parts = new JArray();
                var doors = new JArray();
                data["areaIndoor"] = Game.Instance.CurrentlyLoadedArea.IsIndoor;
                data["areaGuid"] = Game.Instance.CurrentlyLoadedArea.AssetGuid;
                data["player"] = NativeProbe.V(Game.Instance.Player.MainCharacter.Value.Position);
                foreach (var d in UnityEngine.Object.FindObjectsOfType<StandardDoor>())
                    doors.Add(new JObject { ["name"] = d.name, ["open"] = d.IsOpen, ["position"] = NativeProbe.V(d.transform.position),
                        ["rotation"] = d.transform.eulerAngles.y });
                data["doors"] = doors;
                foreach (var a in LocalMapArea.All)
                    parts.Add(new JObject { ["part"] = a.AreaPart?.AssetGuid, ["name"] = a.AreaPart?.name,
                        ["scene"] = a.gameObject.scene.name, ["indoor"] = a.AreaPart?.IsIndoor,
                        ["min"] = NativeProbe.V(a.Bounds.min), ["max"] = NativeProbe.V(a.Bounds.max) });
                data["parts"] = parts;
                int layer = FreePhysicsLayer();
                bool up = VerifyWinding(new Vector3(p.X, p.Y, p.Z), layer, true, data);
                bool down = VerifyWinding(new Vector3(p.X, p.Y, p.Z), layer, false, data);
                yield return Frames(2);
                var root = new GameObject(ProbeRoot);
                int tested = 0;
                try
                {
                    var lighting = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                        .GroupBy(d => d.Source).Select(g => g.OrderByDescending(d => d.IsCollider).First()).ToList();
                    var copies = lighting.Select(d => SurveyCopy(d, layer, root)).ToList();
                    Physics.SyncTransforms();
                    data["planes"] = new JArray(copies.Select(c => new JObject { ["min"] = NativeProbe.V(c.bounds.min),
                        ["max"] = NativeProbe.V(c.bounds.max) }));
                    foreach (Vector3 sample in SurveyColumns(area))
                    {
                        if (++tested % 600 == 0) yield return null;
                        if (!LowHit(sample, out RaycastHit f) || Mathf.Abs(f.point.y - sample.y) > 1.6f) continue;
                        Vector3 q = f.point;
                        NNInfo nav = ObstacleAnalyzer.GetNearestNode(q);
                        if (nav.node == null || !nav.node.Walkable || (nav.clampedPosition - q).magnitude > 0.12f) continue;
                        float? plane = SurfaceAbove(q, copies);
                        var local = LocalMapArea.GetClosest(q);
                        int solid = ~((1 << layer) | (1 << 4) | (1 << 9) | (1 << 10) | (1 << 15) | (1 << 16)
                            | (1 << 17) | (1 << 18) | (1 << 22));
                        bool open = !Physics.CheckCapsule(q + Vector3.up * 0.9f, q + Vector3.up * 4f, 0.4f, solid, QueryTriggerInteraction.Ignore);
                        bool same = Physics.Raycast(q + Vector3.up * 4.5f, Vector3.down, out RaycastHit fromHigh, 6f,
                            NativeProbe.GroundMask) && Mathf.Abs(fromHigh.point.y - q.y) < 0.01f;
                        columns.Add(new JArray(q.x, q.y, q.z, plane, open, same, local?.AreaPart?.AssetGuid,
                            local?.gameObject.scene.name, f.collider.gameObject.scene.name, f.collider.name,
                            (nav.clampedPosition - q).magnitude, f.normal.y));
                    }
                }
                finally
                {
                    root.SetActive(false);
                    UnityEngine.Object.Destroy(root);
                }

                yield return Frames(2);
                data["columns"] = columns;
                data["tested"] = tested;
                evidence.WriteJson("room-" + area + ".json", data);
                Check("rooms: " + area, up && down && root == null && columns.Count > 12 && parts.Count > 0,
                    new JObject { ["area"] = data["areaGuid"], ["count"] = columns.Count, ["probed"] = tested, ["doors"] = doors.Count });
                if (area == "palace")
                {
                    yield return PlanStills("palace");
                    yield return PointStills(p);
                }
                else if (area == "tavern")
                {
                    yield return PointStills(p);
                    yield return PlanStills("tavern");
                }
            }
        }
    }
}
