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
        // Query real endpoints before choosing the practice marks. No
        // commanded movement, corrected destination or substituted route.
        private IEnumerator NavePaths(Kingmaker.EntitySystem.Entities.UnitEntityData a)
        {
            a.Commands.InterruptAll();
            a.Position = new Vector3(26.5f, 1.38154f, 4.5f);
            Select(a);
            Game.Instance.IsPaused = false;
            yield return Seconds(0.8f);
            var rows = new JArray();
            var start = a.Position;
            foreach (float z in new[] { 1.125f, 1.375f, 1.5f, 1.75f, 2f, 2.125f, 7f, 7.25f, 7.5f, 7.75f, 8f, 8.125f })
                foreach (float x in new[] { 27.0625f, 27.125f, 27.25f, 27.375f, 27.5f, 27.625f, 27.6875f })
                {
                    if (!Beneath(new Vector3(x, 1.38f, z), 1.38f, out RaycastHit hit)) continue;
                    bool done = false;
                    Vector3? point = null;
                    var path = a.View.AgentASP.FindPath(hit.point, route =>
                    {
                        var list = route?.vectorPath;
                        if (list != null && list.Count > 0 && !route.error) point = list[list.Count - 1];
                        done = true;
                    });
                    float deadline = Time.realtimeSinceStartup + 2f;
                    while (!done && path != null && Time.realtimeSinceStartup < deadline) yield return null;
                    if (!done) { Check("survey: paths", false, new JObject()); yield break; }
                    if (point.HasValue) rows.Add(new JArray(x, hit.point.y, z, NativeProbe.V(point.Value),
                        (hit.point - point.Value).To2D().magnitude));
                    yield return null;
                }
            evidence.WriteJson("nave-paths.json", new JObject { ["points"] = rows });
            Check("survey: paths", rows.Count == 84 && LandedState(a)
                && (start - a.Position).magnitude < 0.005f && !a.View.MovementAgent.IsReallyMoving,
                new JObject { ["count"] = rows.Count, ["distance"] = (start - a.Position).magnitude });
        }

        // Independent admission survey. Keep the actual suspended geometry, lower carrier
        // contact and higher cast distinct. No flight, unlock or route edits.
        private IEnumerator ChandelierSurvey(Kingmaker.EntitySystem.Entities.UnitEntityData flyer)
        {
            var site = CeilingPoints.All.Single(p => p.Id == "TR2");
            var data = new JObject();
            yield return VisitPoint(site, data);
            if (!(bool)data["loaded"]) { Check("survey: nave", false, data); yield break; }
            int layer = FreePhysicsLayer();
            var root = new GameObject(ProbeRoot);
            var columns = new JArray();
            var carpet = new JArray();
            var hanging = new JArray();
            var center = new Vector3(25.4f, 1.38f, 4.5f);
            try
            {
                var lights = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                    .GroupBy(d => d.Source).Select(g => SurveyCopy(g.First(), layer, root)).ToList();
                var solids = new List<MeshCollider>();
                var box = new Bounds(center + Vector3.up * 6f, new Vector3(21f, 15f, 34f));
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
                for (int ix = 0; ix <= 96; ix++)
                {
                    if (ix % 4 == 0) yield return null;
                    for (int iz = 0; iz <= (ix <= 28 ? 132 : 400); iz++)
                    {
                        var p = ix <= 28 ? new Vector3(26.5f + ix * 0.0625f, center.y, 0.5f + iz * 0.0625f)
                            : new Vector3(18.125f + (ix - 29) * 0.0625f, center.y, -6f + iz * 0.0625f);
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
                        (ix <= 28 ? columns : carpet).Add(new JArray(p.x, q.y, p.z, SurfaceAbove(q, lights), SurfaceAbove(q + Vector3.up * 1.5f, solids),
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
            // The first pair remains as survey evidence only.
            Audit(true, columns, "nave", 26.5f, 28.25f, 0.5f, 2.75f, 1.35f, 1.42f, 10.1f, 28, 36);
            Audit(false, columns, "nave", 26.5f, 28.25f, 6.375f, 8.75f, 1.35f, 1.42f, 10.1f, 28, 38);
            var centre = columns.Children<JArray>().SingleOrDefault(v => (float)v[0] == 27.5f && (float)v[2] == 4.5f);
            Check("survey: overhead", centre != null && (bool)centre[5] && !(bool)centre[6]
                && (float?)centre[4] >= 8.9f && (float?)centre[4] <= 9.2f
                && Mathf.Abs((float)centre[4] - (float)centre[7]) <= 0.01f,
                new JObject { ["centre"] = centre });
            evidence.WriteJson("carpet-grid.json", new JObject { ["columns"] = carpet });
            Check("survey: centre", carpet.Count > 5000, new JObject { ["rows"] = carpet.Count });
            yield return NavePaths(flyer);
            yield return ScreenCamera("carpet-plan", new Vector3(20.2f, 14f, 6.5f), Quaternion.Euler(90f, 0, 0), true, 14f, 40f);
            Audit(true, carpet, "runner", 19f, 21.5f, 9.5f, 11.625f, 1.39f, 1.46f, 9.6f, 40, 34);
            Audit(false, carpet, "runner", 19f, 21.5f, 16.25f, 18.25f, 1.39f, 1.46f, 9.6f, 40, 32);

            void Audit(bool south, JArray source, string name, float west, float east, float begin, float end,
                float bottom, float top, float ceiling, int nx, int nz)
            {
                var grid = new RoomAdmission(area, area, "JamandisMansionThroneroom_Mechanics",
                    "JamandisMansionThroneroom_Static", west, east, begin, end, bottom, top, ceiling, nx, nz, false);
                int count = 0;
                foreach (JArray v in source)
                {
                    float x = (float)v[0], z = (float)v[2];
                    if (x < west || x > east || z < begin || z > end) continue;
                    float? plane = (float?)v[3], visible = (float?)v[4], cast = (float?)v[7];
                    grid.Add(new RoomAdmission.Sample
                    {
                        Area = (string)data["areaId"], Part = (string)v[9], Map = (string)v[10],
                        Surface = (string)v[11], X = x, Z = z, Floor = (float)v[1],
                        Up = (float)v[14], Snap = (float)v[13], Lift = (float?)v[8],
                        Placement = (bool)v[5] && (bool)v[6] && cast.HasValue && Mathf.Abs(cast.Value - (float)v[1]) <= 0.01f,
                        Overhead = visible < plane ? visible : plane
                    });
                    count++;
                }
                Check("grant: " + name + " " + (south ? "south" : "north"), grid.Refusal == null,
                    new JObject { ["count"] = count, ["expected"] = grid.Expected, ["refusal"] = grid.Refusal });
            }
            var ring = carpet.Children<JArray>().SingleOrDefault(v => (float)v[0] == 20.5f && (float)v[2] == 13.125f);
            Check("survey: runner light", ring != null && (bool)ring[5] && (float?)ring[4] >= 8.4f && (float?)ring[4] < 8.9f,
                new JObject { ["underside"] = ring?[4], ["floor"] = ring?[1], ["solidCapsuleClear"] = ring?[6] });
            yield return ScreenCamera("nave-plan", center + Vector3.up * 13f, Quaternion.Euler(90f, 0f, 0f), true, 8f, 40f);
            yield return ScreenCamera("nave-level", new Vector3(27.5f, 3.1f, -1f), Quaternion.Euler(-35f, 0, 0), false, 93f, 43f);
        }
    }
}
