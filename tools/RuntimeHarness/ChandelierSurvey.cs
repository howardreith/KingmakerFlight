using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        // Independent admission survey. Keep the actual suspended geometry, lower carrier
        // contact and higher cast distinct. No flight, unlock or route edits.
        private IEnumerator ChandelierSurvey()
        {
            var site = CeilingPoints.All.Single(p => p.Id == "TR2");
            var data = new JObject();
            yield return VisitPoint(site, data);
            if (!(bool)data["loaded"]) { Check("survey: nave", false, data); yield break; }
            int layer = FreePhysicsLayer();
            var root = new GameObject(ProbeRoot);
            var columns = new JArray();
            var hanging = new JArray();
            var center = new Vector3(25.4f, 1.38f, 4.5f);
            try
            {
                var lights = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                    .GroupBy(d => d.Source).Select(g => SurveyCopy(g.First(), layer, root)).ToList();
                var solids = new List<MeshCollider>();
                var box = new Bounds(center + Vector3.up * 6f, new Vector3(13f, 15f, 18f));
                foreach (var m in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
                {
                    if (m.sharedMesh == null || m.GetComponentInParent<UnitEntityView>() != null) continue;
                    var visual = m.GetComponent<MeshRenderer>();
                    if (visual == null || !visual.enabled || !visual.bounds.Intersects(box)) continue;
                    solids.Add(SurveyCopy(new Dormant { Source = m.transform, Shape = m.sharedMesh }, layer, root));
                    if (visual.bounds.min.y >= 3.3f && visual.bounds.min.y <= 12f)
                        hanging.Add(new JArray(m.name, NativeProbe.V(visual.bounds.min), NativeProbe.V(visual.bounds.max)));
                }
                Physics.SyncTransforms();
                int mask = ~((1 << layer) | (1 << 4) | (1 << 9) | (1 << 10) | (1 << 15) | (1 << 16)
                    | (1 << 17) | (1 << 18) | (1 << 22));
                for (int ix = 0; ix <= 28; ix++)
                {
                    if (ix % 4 == 0) yield return null;
                    for (int iz = 0; iz <= 132; iz++)
                    {
                        var p = new Vector3(26.5f + ix * 0.0625f, center.y, 0.5f + iz * 0.0625f);
                        if (!Beneath(p, center.y, out RaycastHit low)) continue;
                        var q = low.point;
                        var map = LocalMapArea.GetClosest(q);
                        bool clear = !Physics.CheckCapsule(q + Vector3.up, q + Vector3.up * 7.8f, 0.5f, mask,
                            QueryTriggerInteraction.Ignore);
                        bool lowFree = !Physics.CheckCapsule(q + Vector3.up, q + Vector3.up * 1.8f, 0.5f, mask,
                            QueryTriggerInteraction.Ignore);
                        float? Height(float from) => Physics.Raycast(q + Vector3.up * from, Vector3.down,
                            out RaycastHit c, from + 0.5f, NativeProbe.GroundMask) ? (float?)c.point.y : null;
                        float? lift = Physics.SphereCast(q + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim,
                            1f, NativeProbe.GroundMask) ? (float?)(0.25f - rim.distance) : null;
                        columns.Add(new JArray(p.x, q.y, p.z, SurfaceAbove(q, lights), SurfaceAbove(q + Vector3.up * 1.5f, solids),
                            lowFree, clear, Height(8.5f), lift, map?.AreaPart?.AssetGuid, map?.gameObject.scene.name,
                            low.collider.gameObject.scene.name, low.collider.name, (Node(q) - q).To2D().magnitude,
                            low.normal.y, Height(2.5f), Height(7.5f)));
                    }
                }
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
            yield return Frames(3);
            data["areaId"] = Game.Instance.CurrentlyLoadedArea.AssetGuid;
            data["columns"] = columns;
            data["hanging"] = hanging;
            evidence.WriteJson("nave.json", data);
            Check("survey: nave", root == null && columns.Count > 1000 && hanging.Count > 0, new JObject
            {
                ["count"] = columns.Count, ["hangings"] = hanging.Count
            });
            const string area = "0a89ba823d7eab045949d98cf22dcd2c";
            foreach (bool south in new[] { true, false })
            {
                float begin = south ? 0.5f : 6.375f, end = south ? 2.75f : 8.75f;
                var grid = new RoomAdmission(area, area, "JamandisMansionThroneroom_Mechanics",
                    "JamandisMansionThroneroom_Static", 26.5f, 28.25f, begin, end, 1.35f, 1.42f,
                    10.1f, 28, south ? 36 : 38, false);
                int count = 0;
                foreach (JArray v in columns)
                {
                    float z = (float)v[2];
                    if (z < begin || z > end) continue;
                    float? plane = (float?)v[3], visible = (float?)v[4], cast = (float?)v[7];
                    grid.Add(new RoomAdmission.Sample
                    {
                        Area = (string)data["areaId"], Part = (string)v[9], Map = (string)v[10],
                        Surface = (string)v[11], X = (float)v[0], Z = z, Floor = (float)v[1],
                        Up = (float)v[14], Snap = (float)v[13], Lift = (float?)v[8],
                        Placement = (bool)v[5] && (bool)v[6] && cast.HasValue && Mathf.Abs(cast.Value - (float)v[1]) <= 0.01f,
                        Overhead = visible < plane ? visible : plane
                    });
                    count++;
                }
                Check("grant: nave " + (south ? "south" : "north"), grid.Refusal == null,
                    new JObject { ["count"] = count, ["expected"] = grid.Expected, ["refusal"] = grid.Refusal });
            }
            var centre = columns.Children<JArray>().SingleOrDefault(v => (float)v[0] == 27.5f && (float)v[2] == 4.5f);
            Check("survey: overhead", centre != null && (bool)centre[5] && !(bool)centre[6]
                && (float?)centre[4] >= 8.9f && (float?)centre[4] <= 9.2f
                && Mathf.Abs((float)centre[4] - (float)centre[7]) <= 0.01f,
                new JObject { ["centre"] = centre });
            yield return ScreenCamera("nave-plan", center + Vector3.up * 13f, Quaternion.Euler(90f, 0f, 0f), true, 8f, 40f);
            yield return ScreenCamera("nave-level", new Vector3(27.5f, 3.1f, -1f), Quaternion.Euler(-35f, 0, 0), false, 93f, 43f);
        }
    }
}
