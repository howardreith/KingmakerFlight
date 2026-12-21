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
        // Distinguish a real overhang on a connected route from a door
        // which the fixture cannot open. No flight or gameplay intervention.
        private IEnumerator OpeningSurvey()
        {
            foreach (string key in new[] { "TR2", "SL5", "VT2", "VT6" })
            {
                var site = CeilingPoints.All.Single(p => p.Id == key);
                var report = new JObject();
                yield return VisitPoint(site, report);
                if (!(bool)report["loaded"]) { Check("opening: " + key, false, report); yield break; }
                var columns = new JArray();
                var center = new Vector3(site.X, site.Y, site.Z);
                var layer = FreePhysicsLayer();
                var root = new GameObject(ProbeRoot);
                var span = new Bounds(center + Vector3.up * 4f, new Vector3(21f, 6f, 21f));
                try
                {
                    var lights = DormantGeometry(new JObject()).Where(d => LightingCandidate(d) && d.Shape != null)
                        .GroupBy(d => d.Source).Select(g => SurveyCopy(g.First(), layer, root)).ToList();
                    var solids = new List<MeshCollider>();
                    foreach (var m in UnityEngine.Object.FindObjectsOfType<MeshFilter>())
                    {
                        if (m.sharedMesh == null || m.GetComponentInParent<UnitEntityView>() != null) continue;
                        var visual = m.GetComponent<MeshRenderer>();
                        if (visual == null || !visual.enabled || !visual.bounds.Intersects(span)) continue;
                        solids.Add(SurveyCopy(new Dormant { Source = m.transform, Shape = m.sharedMesh }, layer, root));
                    }
                    Physics.SyncTransforms();
                    int mask = ~((1 << layer) | (1 << 4) | (1 << 9) | (1 << 10) | (1 << 15) | (1 << 16)
                        | (1 << 17) | (1 << 18) | (1 << 22));
                    for (int i = -40; i <= 40; i++)
                    {
                        if (i % 4 == 0) yield return null;
                        for (int j = -40; j <= 40; j++)
                        {
                            var point = new Vector3(Mathf.Round(center.x) + i * 0.25f, center.y, Mathf.Round(center.z) + j * 0.25f);
                            if (!Beneath(point, center.y, out RaycastHit low)) continue;
                            var q = low.point;
                            if ((Node(q) - q).To2D().magnitude > 0.05f) continue;
                            var map = LocalMapArea.GetClosest(q);
                            bool Fit(float bottom) => !Physics.CheckCapsule(q + Vector3.up * (bottom + 0.5f),
                                q + Vector3.up * (bottom + 1.3f), 0.5f, mask, QueryTriggerInteraction.Ignore);
                            bool Same(float altitude) => Physics.Raycast(q + Vector3.up * (altitude + 2f), Vector3.down,
                                out RaycastHit contact, 10f, NativeProbe.GroundMask) && Mathf.Abs(contact.point.y - q.y) < 0.01f;
                            float lift = Physics.SphereCast(q + Vector3.up * 0.65f, 0.4f, Vector3.down, out RaycastHit rim, 1f,
                                NativeProbe.GroundMask) ? 0.25f - rim.distance : 100f;
                            var line = new JArray(q.x, q.y, q.z, SurfaceAbove(q, lights), SurfaceAbove(q + Vector3.up * 1.65f, solids),
                                Fit(0.5f) && Same(0.5f), Fit(2.5f) && Same(2.5f), Fit(3.5f) && Same(3.5f), lift,
                                map?.AreaPart?.AssetGuid, map?.gameObject.scene.name, low.collider.gameObject.scene.name, low.collider.name);
                            columns.Add(line);
                        }
                    }
                    report["lights"] = lights.Count;
                    report["visuals"] = solids.Count;
                }
                finally
                {
                    root.SetActive(false);
                    UnityEngine.Object.Destroy(root);
                }

                yield return Frames(3);
                report["areaId"] = Game.Instance.CurrentlyLoadedArea.AssetGuid;
                report["columns"] = columns;
                evidence.WriteJson("opening-" + key + ".json", report);
                Check("opening: " + key, root == null && columns.Count > 25,
                    new JObject { ["samples"] = columns.Count, ["visuals"] = report["visuals"], ["lights"] = report["lights"] });
                yield return ScreenCamera("opening-" + key + "-plan", center + Vector3.up * 20f, Quaternion.Euler(90f, 0f, 0f), true, 11f, 43f);
                yield return PointStills(site);
                if (key == "VT2" || key == "SL5")
                    yield return ScreenCamera("opening-" + key + "-approach", center + new Vector3(0f, 1.6f, -4.5f),
                        Quaternion.Euler(-16f, 0f, 0f), false, 85f, 65f);
            }
        }
    }
}
