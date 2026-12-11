using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.View;
using Kingmaker.Visual.LocalMap;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// KF-RESEARCH-01 (research only, test-only diagnostic; no product change): how much indoor airspace the installed game
    /// lets Flight derive. "r01-ceiling-survey" records the area inventory and a coarse headroom grid per target area;
    /// "r01-ceiling-points" measures named positions (<see cref="CeilingPoints"/>) in detail, with instrument controls.
    /// Nothing flies: coordinates are sampled directly. The party is never moved; areas load through the game's own
    /// transition without autosave, and the game is paused while measuring.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float ProbeRange = 60f;
        private const float FloorLift = 0.2f;   // NativeProbe's origin above the floor
        private const float SweepTop = 60f;     // downward sweep starts this far above the floor
        private const float CapsuleRadius = 0.4f;
        private static readonly float[] ColumnHeights = { 2f, 3f, 4f, 5f, 6f, 7f, 8f, 9f, 10f, 11f, 12f };

        private static readonly string[][] SurveyPatterns =
        {
            new[] { "palace", "Irovetti", "PitaxPalace" },
            new[] { "sycamore", "OldSycamore" },
            new[] { "vordakai", "Vordakai" },
            new[] { "staglord", "StagLordFort" },
            new[] { "tavern", "OlegsTradingPost", "Tavern" },
            new[] { "spidercave", "SpiderCave" },
        };

        private IEnumerator CeilingResearch(UnitEntityData flyer)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "r01", ["r01"] = record });
            record["environment"] = PhysicsEnvironment();
            evidence.WriteJson("r01-environment.json", record["environment"]);
            Check("r01: physics environment recorded", true, record["environment"]);

            if (request.Scenario == "r01-ceiling-survey")
            {
                JObject inventory = AreaInventory();
                evidence.WriteJson("r01-inventory.json", inventory);
                record["inventorySummary"] = inventory["summary"];
                Check("r01: area inventory recorded", ((JArray)inventory["areas"]).Count > 0, inventory["summary"]);

                // The fixture's own area first (no load), then the target areas.
                var surveyed = new JArray();
                record["surveyed"] = surveyed;
                yield return SurveyLoadedArea("fixture", surveyed);
                foreach (JObject target in (JArray)inventory["surveyTargets"])
                {
                    var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>((string)target["enterPointGuid"]);
                    if (enter == null) continue;
                    bool ok = false;
                    yield return LoadForResearch(enter, target, r => ok = r);
                    if (!ok) { surveyed.Add(target); continue; }
                    yield return SurveyLoadedArea((string)target["group"], surveyed);
                }

                Check("r01: survey finished", surveyed.Count > 0, new JObject { ["areas"] = surveyed.Count });
                yield break;
            }

            // r01-ceiling-points: instrument controls, then named positions grouped by area, then one reload repeat.
            var groups = CeilingPoints.All.GroupBy(p => p.EnterPoint).ToList();
            var results = new JArray();
            record["points"] = results;
            var areas = new JArray();
            record["areas"] = areas;
            foreach (var group in groups)
            {
                var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(group.Key);
                var areaRecord = new JObject { ["enterPointGuid"] = group.Key, ["enterPoint"] = enter?.name, ["area"] = enter?.Area?.name };
                areas.Add(areaRecord);
                if (enter == null) continue;
                if (Game.Instance.CurrentlyLoadedArea != enter.Area)
                {
                    bool ok = false;
                    yield return LoadForResearch(enter, areaRecord, r => ok = r);
                    if (!ok) continue;
                }
                else areaRecord["loadedBy"] = "fixture";

                areaRecord["scene"] = LoadedScenes();
                areaRecord["localMapAreas"] = LocalMapAreas();
                List<Collider> inactive = InactiveColliders();
                areaRecord["inactiveColliders"] = inactive.Count;
                foreach (CeilingPoint point in group)
                {
                    JObject measured = MeasurePoint(point, inactive);
                    results.Add(measured);
                    yield return PointStills(point);
                    yield return null;
                }

                foreach (CeilingRoute route in CeilingPoints.Routes.Where(r => group.Any(p => p.Id == r.From)))
                {
                    CeilingPoint a = CeilingPoints.All.First(p => p.Id == route.From), b = CeilingPoints.All.First(p => p.Id == route.To);
                    results.Add(MeasureRoute(route, a, b));
                }

                if (CeilingPoints.ControlEnterPoint == group.Key) yield return InstrumentControls(results);
                evidence.WriteJson("r01-points.json", results);
            }

            // Reload repeat: leave for another area and come back, then measure the repeat points again.
            if (CeilingPoints.RepeatEnterPoint != null && CeilingPoints.RepeatAwayEnterPoint != null)
            {
                var away = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(CeilingPoints.RepeatAwayEnterPoint);
                var back = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(CeilingPoints.RepeatEnterPoint);
                var repeat = new JObject();
                record["reload"] = repeat;
                bool ok1 = false, ok2 = false;
                var awayRecord = new JObject();
                var backRecord = new JObject();
                repeat["away"] = awayRecord;
                repeat["back"] = backRecord;
                if (away != null) yield return LoadForResearch(away, awayRecord, r => ok1 = r);
                if (back != null && ok1) yield return LoadForResearch(back, backRecord, r => ok2 = r);
                if (ok2)
                {
                    List<Collider> inactive = InactiveColliders();
                    var again = new JArray();
                    repeat["points"] = again;
                    foreach (CeilingPoint point in CeilingPoints.All.Where(p => p.Repeat))
                    {
                        CeilingPoint copy = point.Copy("-reload");
                        again.Add(MeasurePoint(copy, inactive));
                        yield return PointStills(copy);
                    }
                }
            }

            evidence.WriteJson("r01-points.json", results);
            Check("r01: points measured", results.Count > 0, new JObject { ["points"] = results.Count });
        }

        // ---------- environment and inventory ----------

        private static JObject PhysicsEnvironment()
        {
            var layers = new JObject();
            for (int i = 0; i < 32; i++) layers[i.ToString()] = LayerMask.LayerToName(i);
            var graphs = new JArray();
            if (AstarPath.active != null)
            {
                foreach (NavGraph g in AstarPath.active.graphs.Where(g => g != null))
                {
                    var o = new JObject { ["type"] = g.GetType().FullName, ["name"] = g.name };
                    foreach (string field in new[] { "walkableHeight", "walkableClimb", "characterHeight", "cellSize", "cellHeight", "maxSlope", "characterRadius", "nodeSize", "mask" })
                    {
                        FieldInfo f = g.GetType().GetField(field, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if (f != null) o[field] = f.GetValue(g)?.ToString();
                    }
                    graphs.Add(o);
                }
            }

            return new JObject
            {
                ["queriesHitBackfaces"] = Physics.queriesHitBackfaces, ["queriesHitTriggers"] = Physics.queriesHitTriggers,
                ["autoSyncTransforms"] = Physics.autoSyncTransforms, ["defaultContactOffset"] = Physics.defaultContactOffset,
                ["groundMask"] = NativeProbe.GroundMask, ["groundMaskLayers"] = new JArray(Enumerable.Range(0, 32).Where(i => (NativeProbe.GroundMask & (1 << i)) != 0).Select(i => i + ":" + LayerMask.LayerToName(i))),
                ["layers"] = layers, ["navGraphsAtFixture"] = graphs, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
            };
        }

        private static JObject AreaInventory()
        {
            var areas = new JArray();
            List<BlueprintAreaEnterPoint> enters = ResourcesLibrary.GetBlueprints<BlueprintAreaEnterPoint>().ToList();
            FieldInfo indoorField = typeof(BlueprintAreaPart).GetField("m_IndoorType", BindingFlags.NonPublic | BindingFlags.Instance);
            var seenParts = new HashSet<string>();
            var targets = new JArray();
            int indoorParts = 0, explicitIndoor = 0, implicitIndoor = 0, parts = 0;
            foreach (BlueprintArea area in ResourcesLibrary.GetBlueprints<BlueprintArea>().OrderBy(a => a.name))
            {
                var partList = new JArray();
                IEnumerable<BlueprintAreaPart> all = new BlueprintAreaPart[] { area }.Concat(area.GetParts() ?? new List<BlueprintAreaPart>());
                foreach (BlueprintAreaPart part in all.Where(p => p != null))
                {
                    seenParts.Add(part.AssetGuid);
                    IndoorType raw = (IndoorType)indoorField.GetValue(part);
                    parts++;
                    if (part.IsIndoor) { indoorParts++; if (raw != IndoorType.None) explicitIndoor++; else implicitIndoor++; }
                    partList.Add(new JObject
                    {
                        ["name"] = part.name, ["guid"] = part.AssetGuid, ["isIndoor"] = part.IsIndoor, ["indoorTypeRaw"] = raw.ToString(), ["indoorType"] = part.IndoorType.ToString(),
                        ["timeOfDayScenes"] = part.TimeOfDayScenes?.Length ?? 0, ["static"] = part.StaticScene?.SceneName, ["dynamic"] = part.DynamicScene?.SceneName,
                        ["overrideWeather"] = part.OverrideWeather, ["components"] = new JArray((part.ComponentsArray ?? new BlueprintComponent[0]).Where(c => c != null).Select(c => c.GetType().Name)),
                    });
                }

                List<BlueprintAreaEnterPoint> mine = enters.Where(e => e.Area == area).ToList();
                var entry = new JObject
                {
                    ["name"] = area.name, ["guid"] = area.AssetGuid, ["displayName"] = SafeText(area.AreaName), ["artSetting"] = area.ArtSetting.ToString(), ["cr"] = area.CR,
                    ["peaceful"] = area.Peaceful, ["excludeFromSave"] = area.ExcludeFromSave, ["parts"] = partList,
                    ["enterPoints"] = new JArray(mine.Select(e => new JObject { ["name"] = e.name, ["guid"] = e.AssetGuid })),
                };
                areas.Add(entry);
                foreach (string[] pattern in SurveyPatterns)
                {
                    if (!pattern.Skip(1).Any(p => area.name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    if (mine.Count == 0) continue;
                    if (targets.Count(t => (string)t["group"] == pattern[0]) >= 3) continue;
                    targets.Add(new JObject { ["group"] = pattern[0], ["area"] = area.name, ["enterPoint"] = mine[0].name, ["enterPointGuid"] = mine[0].AssetGuid });
                }
            }

            var looseParts = new JArray(ResourcesLibrary.GetBlueprints<BlueprintAreaPart>().Where(p => !(p is BlueprintArea) && !seenParts.Contains(p.AssetGuid)).Select(p => p.name + " " + p.AssetGuid));
            var flyAbilities = new JArray();
            foreach (BlueprintAbility ability in ResourcesLibrary.GetBlueprints<BlueprintAbility>())
            {
                AbilityCustomFly fly = ability.GetComponent<AbilityCustomFly>();
                if (fly != null) flyAbilities.Add(new JObject { ["name"] = ability.name, ["guid"] = ability.AssetGuid, ["maxHeight"] = fly.MaxHeight });
            }

            return new JObject
            {
                ["areas"] = areas, ["looseParts"] = looseParts, ["surveyTargets"] = targets, ["abilityCustomFly"] = flyAbilities,
                ["summary"] = new JObject
                {
                    ["areas"] = areas.Count, ["partsIncludingAreas"] = parts, ["indoorParts"] = indoorParts, ["explicitIndoorType"] = explicitIndoor, ["implicitIndoorByLightScenes"] = implicitIndoor,
                    ["enterPoints"] = enters.Count, ["partsNotListedByAnyArea"] = looseParts.Count, ["abilityCustomFly"] = flyAbilities.Count, ["surveyTargets"] = targets,
                },
            };
        }

        private static string SafeText(Kingmaker.Localization.LocalizedString s)
        {
            try { return s?.ToString(); } catch { return null; }
        }

        private IEnumerator LoadForResearch(BlueprintAreaEnterPoint enter, JObject record, Action<bool> done)
        {
            record["enterPoint"] = enter.name;
            record["area"] = enter.Area?.name;
            Game.Instance.IsPaused = false;
            evidence.Event("r01-area-load", new JObject { ["enterPoint"] = enter.name, ["area"] = enter.Area?.name });
            Game.Instance.LoadArea(enter, AutoSaveMode.None);
            float start = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(2f);
            var states = new JArray();
            record["states"] = states;
            bool loaded = false;
            while (Time.realtimeSinceStartup - start < 120f)
            {
                loaded = Game.Instance.CurrentlyLoadedArea == enter.Area && LoadingProcess.Instance != null && !LoadingProcess.Instance.IsLoadingInProcess
                    && !LoadingProcess.Instance.IsLoadingScreenActive && Game.Instance.Player?.MainCharacter.Value?.View != null;
                if (loaded) break;
                yield return new WaitForSecondsRealtime(0.5f);
            }

            yield return new WaitForSecondsRealtime(4f);
            states.Add(new JObject
            {
                ["t"] = Math.Round(Time.realtimeSinceStartup - start, 1), ["area"] = Game.Instance.CurrentlyLoadedArea?.name, ["mode"] = Game.Instance.CurrentMode.ToString(),
                ["dialog"] = Game.Instance.DialogController?.Dialog?.name, ["paused"] = Game.Instance.IsPaused,
            });
            // Physics geometry does not depend on the game mode: a dialog or cutscene on arrival is recorded, then the game
            // is paused for the measurements (no AI acts, nothing moves the party).
            if (Game.Instance.DialogController?.Dialog != null)
            {
                try { Game.Instance.DialogController.StopDialog(); record["dialogStopped"] = true; } catch (Exception e) { record["dialogStopError"] = e.Message; }
                yield return new WaitForSecondsRealtime(1f);
            }

            Game.Instance.IsPaused = true;
            record["loaded"] = loaded;
            record["mode"] = Game.Instance.CurrentMode.ToString();
            done(loaded);
        }

        // ---------- survey ----------

        private IEnumerator SurveyLoadedArea(string group, JArray surveyed)
        {
            string areaName = Game.Instance.CurrentlyLoadedArea?.name ?? "unknown";
            Game.Instance.IsPaused = true;
            var areaRecord = new JObject { ["group"] = group, ["area"] = areaName, ["scenes"] = LoadedScenes(), ["localMapAreas"] = LocalMapAreas(), ["navGraphs"] = PhysicsEnvironment()["navGraphsAtFixture"] };
            surveyed.Add(areaRecord);

            // Navmesh nodes, binned by 2 m columns and 1.5 m levels so stacked floors stay separate.
            var nodes = new List<Vector3>();
            if (AstarPath.active != null)
                foreach (NavGraph g in AstarPath.active.graphs.Where(g => g != null))
                    g.GetNodes(n => { if (n.Walkable) nodes.Add((Vector3)n.position); return true; });
            areaRecord["walkableNodes"] = nodes.Count;
            float cell = 2f;
            if (nodes.Count > 0)
            {
                float spanX = nodes.Max(n => n.x) - nodes.Min(n => n.x), spanZ = nodes.Max(n => n.z) - nodes.Min(n => n.z);
                cell = Mathf.Max(2f, Mathf.Sqrt(spanX * spanZ / 2500f));
            }

            areaRecord["cell"] = cell;
            var bins = new Dictionary<(int, int, int), Vector3>();
            foreach (Vector3 n in nodes)
            {
                var key = (Mathf.FloorToInt(n.x / cell), Mathf.FloorToInt(n.z / cell), Mathf.FloorToInt(n.y / 1.5f));
                if (!bins.ContainsKey(key)) bins[key] = n;
            }

            var names = new List<string>();
            var grid = new JArray();
            int i = 0;
            foreach (Vector3 n in bins.Values.Take(4000))
            {
                grid.Add(GridSample(n, names));
                if (++i % 25 == 0) yield return null;
            }

            areaRecord["gridColumns"] = "x,z,navY,floorY,part,probeA,probeB,probeBName,downFirstAboveY,downFirstName,insideCount,columnClearTo,columnBlockName,stackedUpFacing";
            areaRecord["names"] = new JArray(names);
            areaRecord["grid"] = grid;
            evidence.WriteJson("r01-survey-" + areaName + ".json", areaRecord);
            yield return PlanStills(areaName);
            areaRecord.Remove("grid");
            areaRecord["gridSamples"] = grid.Count;
        }

        private static JArray GridSample(Vector3 nav, List<string> names)
        {
            float? ground = Physics.Raycast(nav + Vector3.up * 2f, Vector3.down, out RaycastHit g, 100f, NativeProbe.GroundMask) ? g.point.y : (float?)null;
            float floor = ground ?? nav.y;
            Vector3 origin = new Vector3(nav.x, floor + FloorLift, nav.z);
            float? a = ProbeA(origin, out _);
            float? b = ProbeB(origin, out RaycastHit? bHit);
            RaycastHit? down = DownFirstAbove(nav, floor, out int stacked);
            int inside = Physics.OverlapSphere(origin, 0.05f, ~0, QueryTriggerInteraction.Ignore).Count(c => c.GetComponentInParent<UnitEntityView>() == null);
            float? clear = ColumnClearTo(new Vector3(nav.x, floor, nav.z), out Collider block);
            LocalMapArea part = LocalMapArea.GetClosest(nav);
            return new JArray(R(nav.x), R(nav.z), R(nav.y), R(floor), part?.AreaPart?.name, Rn(a), Rn(b), NameIndex(names, bHit?.collider),
                down.HasValue ? R(down.Value.point.y) : null, NameIndex(names, down?.collider), inside, Rn(clear), NameIndex(names, block), stacked);
        }

        private static JToken NameIndex(List<string> names, Collider c)
        {
            if (c == null) return null;
            string n = c.name + "|L" + c.gameObject.layer + "|" + c.GetType().Name;
            int i = names.IndexOf(n);
            if (i < 0) { names.Add(n); i = names.Count - 1; }
            return i;
        }

        // ---------- the probes ----------

        /// <summary>NativeProbe's first query, unchanged: placement mask, global trigger setting, units not skipped.</summary>
        private static float? ProbeA(Vector3 origin, out RaycastHit hit) =>
            Physics.Raycast(origin, Vector3.up, out hit, ProbeRange, NativeProbe.GroundMask) ? hit.distance + FloorLift : (float?)null;

        /// <summary>NativeProbe's second query, unchanged: every layer, triggers ignored, colliders under a unit view skipped.</summary>
        private static float? ProbeB(Vector3 origin, out RaycastHit? first)
        {
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.up, ProbeRange, ~0, QueryTriggerInteraction.Ignore);
            first = hits.Where(h => h.collider.GetComponentInParent<UnitEntityView>() == null).OrderBy(h => h.distance).Cast<RaycastHit?>().FirstOrDefault();
            return first.HasValue ? first.Value.distance + FloorLift : (float?)null;
        }

        /// <summary>
        /// Downward sweep from far above: every non-unit, non-trigger surface above the floor whose top face (or outside)
        /// a ray from above meets. Catches single-sided surfaces that face up, which an upward ray passes through.
        /// </summary>
        private static RaycastHit? DownFirstAbove(Vector3 at, float floor, out int stackedUpFacing)
        {
            Vector3 top = new Vector3(at.x, floor + SweepTop, at.z);
            RaycastHit[] hits = Physics.RaycastAll(top, Vector3.down, SweepTop - 0.3f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => h.collider.GetComponentInParent<UnitEntityView>() == null && h.point.y > floor + 0.3f).OrderByDescending(h => h.point.y).ToArray();
            stackedUpFacing = hits.Count(h => h.normal.y > 0.7f && h.point.y < floor + 12f);
            return hits.Length == 0 ? (RaycastHit?)null : hits.OrderBy(h => h.point.y).First();
        }

        /// <summary>
        /// The tallest tested column (capsule of <see cref="CapsuleRadius"/> from floor+0.3 m up) that overlaps nothing
        /// but units; null when even the 2 m column is blocked. Overlaps meet mesh triangles from either side.
        /// </summary>
        private static float? ColumnClearTo(Vector3 floor, out Collider block)
        {
            block = null;
            float? clear = null;
            foreach (float h in ColumnHeights)
            {
                Vector3 p0 = floor + Vector3.up * (0.3f + CapsuleRadius), p1 = floor + Vector3.up * (h - CapsuleRadius);
                Collider hit = Physics.OverlapCapsule(p0, p1, CapsuleRadius, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(c => c.GetComponentInParent<UnitEntityView>() == null);
                if (hit != null) { block = hit; break; }
                clear = h;
            }

            return clear;
        }

        // ---------- detailed points ----------

        private JObject MeasurePoint(CeilingPoint p, List<Collider> inactive)
        {
            Vector3 guess = new Vector3(p.X, p.Y, p.Z);
            NNInfo nn = ObstacleAnalyzer.GetNearestNode(guess);
            Vector3? nav = nn.node != null ? nn.clampedPosition : (Vector3?)null;
            float? groundFromGuess = Physics.Raycast(guess + Vector3.up * 2f, Vector3.down, out RaycastHit g, 100f, NativeProbe.GroundMask) ? g.point.y : (float?)null;
            float? groundFromNav = nav.HasValue && Physics.Raycast(nav.Value + Vector3.up * 2f, Vector3.down, out RaycastHit g2, 100f, NativeProbe.GroundMask) ? g2.point.y : (float?)null;
            float floor = groundFromGuess ?? nav?.y ?? p.Y;
            var o = new JObject
            {
                ["id"] = p.Id, ["target"] = p.Target, ["area"] = Game.Instance.CurrentlyLoadedArea?.name, ["label"] = p.Label, ["expectation"] = p.Expectation,
                ["xyz"] = NativeProbe.V(guess), ["navNearest"] = nav.HasValue ? NativeProbe.V(nav.Value) : null, ["navHorizontalOffset"] = nav.HasValue ? R(new Vector2(nav.Value.x - guess.x, nav.Value.z - guess.z).magnitude) : null,
                ["groundBelowFromPoint"] = Rn(groundFromGuess), ["groundBelowFromNav"] = Rn(groundFromNav), ["floorY"] = R(floor),
                ["floorAmbiguous"] = !groundFromGuess.HasValue || !nav.HasValue || Math.Abs((groundFromGuess ?? 0f) - nav.Value.y) > 0.3f || Math.Abs(floor - p.Y) > 0.5f,
            };
            LocalMapArea lma = LocalMapArea.GetClosest(guess);
            o["localMapPart"] = lma?.AreaPart?.name;
            o["localMapIndoor"] = lma?.AreaPart?.IsIndoor;
            o["localMapBoundsY"] = lma != null ? new JArray(R(lma.Bounds.min.y), R(lma.Bounds.max.y)) : null;

            Vector3 origin = new Vector3(p.X, floor + FloorLift, p.Z);
            float? a = ProbeA(origin, out RaycastHit aHit);
            float? b = ProbeB(origin, out RaycastHit? bHit);
            o["probeA"] = Rn(a);
            o["probeAHit"] = a.HasValue ? Hit(aHit) : null;
            o["probeAOverheadY"] = a.HasValue ? R(floor + a.Value) : null;
            o["probeB"] = Rn(b);
            o["probeBHit"] = bHit.HasValue ? Hit(bHit.Value) : null;
            o["probeBOverheadY"] = b.HasValue ? R(floor + b.Value) : null;

            // Every intersection along the upward ray, triggers and units included, sorted.
            o["upAll"] = new JArray(Physics.RaycastAll(origin, Vector3.up, ProbeRange, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance).Take(20).Select(Hit));
            Vector3 top = new Vector3(p.X, floor + SweepTop, p.Z);
            o["downAll"] = new JArray(Physics.RaycastAll(top, Vector3.down, SweepTop + 1f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance).Take(20).Select(Hit));
            RaycastHit? d = DownFirstAbove(origin, floor, out int stacked);
            o["downFirstAboveY"] = d.HasValue ? R(d.Value.point.y) : null;
            o["downFirstAbove"] = d.HasValue ? Hit(d.Value) : null;
            o["stackedUpFacing"] = stacked;
            o["originInside"] = new JArray(Physics.OverlapSphere(origin, 0.05f, ~0, QueryTriggerInteraction.Collide).Select(c => c.name + "|L" + c.gameObject.layer + "|trigger=" + c.isTrigger));
            float? clear = ColumnClearTo(new Vector3(p.X, floor, p.Z), out Collider block);
            o["columnClearTo"] = Rn(clear);
            o["columnBlock"] = block != null ? ColliderInfo(block) : null;
            o["renderUp"] = RenderProbe(new Vector3(p.X, floor + 0.5f, p.Z), Vector3.up, 0.5f);
            o["renderDown"] = RenderProbe(top, Vector3.down, floor + SweepTop);
            // Authored line-of-sight wall blockers near the point (FogOfWarBlocker.HeightMinMax: the top the 2D LOS compares
            // with the viewer's eye height).
            o["losBlockersWithin12m"] = new JArray(Kingmaker.Visual.FogOfWar.FogOfWarBlocker.All.Where(fb => fb != null && fb.isActiveAndEnabled
                    && Vector2.Distance(fb.Center, new Vector2(p.X, p.Z)) - fb.Radius.x < 12f)
                .OrderBy(fb => Vector2.Distance(fb.Center, new Vector2(p.X, p.Z)) - fb.Radius.x).Take(12)
                .Select(fb => new JObject { ["name"] = fb.name, ["topY"] = R(fb.HeightMinMax.y), ["topAboveFloor"] = R(fb.HeightMinMax.y - floor), ["bottomY"] = R(fb.HeightMinMax.x), ["edgeDistance"] = R(Vector2.Distance(fb.Center, new Vector2(p.X, p.Z)) - fb.Radius.x) }));
            // The engine's own re-placement from altitude (UnitEntityView.ForcePlaceAboveGround casts down from 1 m above the
            // unit's current position with the placement mask): which surface becomes the reference at each Flight altitude.
            var placement = new JArray();
            foreach (float alt in new[] { 0.5f, 3f, 5f, 7f, 9f })
            {
                Vector3 from = new Vector3(p.X, floor + alt + 1f, p.Z);
                bool got = Physics.Raycast(from, Vector3.down, out RaycastHit ph, 100f, NativeProbe.GroundMask);
                placement.Add(new JObject { ["altitude"] = alt, ["surfaceY"] = got ? R(ph.point.y) : null, ["jump"] = got ? R(ph.point.y - floor) : null, ["surface"] = got ? ph.collider.name + "|L" + ph.collider.gameObject.layer : null });
            }

            o["placementFromAltitude"] = placement;
            o["inactiveAbove"] = new JArray(inactive.Where(c => c != null && ContainsXZ(c.bounds, p.X, p.Z) && c.bounds.max.y > floor + 0.3f).Take(15).Select(ColliderInfo));

            var offsets = new JArray();
            foreach (Vector2 off in new[] { new Vector2(0.5f, 0), new Vector2(-0.5f, 0), new Vector2(0, 0.5f), new Vector2(0, -0.5f), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
            {
                Vector3 at = new Vector3(p.X + off.x, floor + 2f, p.Z + off.y);
                float? gf = Physics.Raycast(at, Vector3.down, out RaycastHit gh, 100f, NativeProbe.GroundMask) ? gh.point.y : (float?)null;
                float f = gf ?? floor;
                Vector3 oo = new Vector3(at.x, f + FloorLift, at.z);
                float? oa = ProbeA(oo, out RaycastHit oah);
                float? ob = ProbeB(oo, out RaycastHit? obh);
                RaycastHit? od = DownFirstAbove(oo, f, out _);
                offsets.Add(new JObject
                {
                    ["dx"] = off.x, ["dz"] = off.y, ["floorY"] = Rn(gf), ["probeA"] = Rn(oa), ["probeAName"] = oa.HasValue ? oah.collider.name : null, ["probeB"] = Rn(ob),
                    ["probeBName"] = obh?.collider.name, ["downFirstAboveY"] = od.HasValue ? R(od.Value.point.y) : null, ["downFirstName"] = od?.collider.name,
                });
            }

            o["offsets"] = offsets;
            evidence.Event("r01-point", new JObject { ["id"] = p.Id, ["probeA"] = o["probeA"], ["probeB"] = o["probeB"], ["down"] = o["downFirstAboveY"], ["column"] = o["columnClearTo"] });
            return o;
        }

        private static bool ContainsXZ(Bounds b, float x, float z) => x >= b.min.x && x <= b.max.x && z >= b.min.z && z <= b.max.z;

        private JObject MeasureRoute(CeilingRoute route, CeilingPoint a, CeilingPoint b)
        {
            float fa = Physics.Raycast(new Vector3(a.X, a.Y + 2f, a.Z), Vector3.down, out RaycastHit ha, 100f, NativeProbe.GroundMask) ? ha.point.y : a.Y;
            float fb = Physics.Raycast(new Vector3(b.X, b.Y + 2f, b.Z), Vector3.down, out RaycastHit hb, 100f, NativeProbe.GroundMask) ? hb.point.y : b.Y;
            var o = new JObject { ["id"] = route.Id, ["route"] = true, ["from"] = a.Id, ["to"] = b.Id, ["label"] = route.Label, ["floorA"] = R(fa), ["floorB"] = R(fb) };
            var sweeps = new JArray();
            foreach (float alt in new[] { 3f, 5f, 7f, 9f })
            {
                // A medium creature's body from alt to alt+1.8 m, swept from A to B (capsule radius 0.4).
                Vector3 s0 = new Vector3(a.X, fa + alt + CapsuleRadius, a.Z), s1 = new Vector3(a.X, fa + alt + 1.8f - CapsuleRadius, a.Z);
                Vector3 dir = new Vector3(b.X - a.X, fb - fa, b.Z - a.Z);
                float len = dir.magnitude;
                RaycastHit[] hits = Physics.CapsuleCastAll(s0, s1, CapsuleRadius, dir.normalized, len, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.GetComponentInParent<UnitEntityView>() == null).OrderBy(h => h.distance).ToArray();
                bool startOverlap = Physics.OverlapCapsule(s0, s1, CapsuleRadius, ~0, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<UnitEntityView>() == null);
                bool endOverlap = Physics.OverlapCapsule(s0 + dir, s1 + dir, CapsuleRadius, ~0, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<UnitEntityView>() == null);
                var probes = new JArray();
                int steps = Mathf.Max(2, Mathf.CeilToInt(len / 0.5f));
                for (int k = 0; k <= steps; k++)
                {
                    Vector3 q = Vector3.Lerp(new Vector3(a.X, fa, a.Z), new Vector3(b.X, fb, b.Z), k / (float)steps);
                    float qf = Physics.Raycast(q + Vector3.up * 2f, Vector3.down, out RaycastHit qh, 100f, NativeProbe.GroundMask) ? qh.point.y : q.y;
                    float? qb = ProbeB(new Vector3(q.x, qf + FloorLift, q.z), out RaycastHit? qbh);
                    RaycastHit? qd = DownFirstAbove(q, qf, out _);
                    if (alt == 3f) probes.Add(new JArray(R(k / (float)steps), R(qf), Rn(qb), qbh?.collider.name, qd.HasValue ? R(qd.Value.point.y) : null, qd?.collider.name));
                }

                sweeps.Add(new JObject
                {
                    ["altitude"] = alt, ["startOverlap"] = startOverlap, ["endOverlap"] = endOverlap, ["hits"] = new JArray(hits.Take(6).Select(Hit)),
                    ["firstHitFraction"] = hits.Length > 0 && len > 0 ? R(hits[0].distance / len) : null,
                });
                if (probes.Count > 0) o["centreLineAt3m"] = probes;
            }

            o["sweeps"] = sweeps;
            return o;
        }

        // ---------- instrument controls ----------

        private IEnumerator InstrumentControls(JArray results)
        {
            CeilingPoint open = CeilingPoints.All.First(p => p.Id == CeilingPoints.ControlPointId);
            float floor = Physics.Raycast(new Vector3(open.X, open.Y + 2f, open.Z), Vector3.down, out RaycastHit g, 100f, NativeProbe.GroundMask) ? g.point.y : open.Y;
            var created = new List<GameObject>();
            var control = new JObject { ["id"] = "CTRL-synthetic", ["base"] = open.Id, ["floorY"] = R(floor) };
            try
            {
                // A closed box (cube primitive: renderer + box collider) 5 m up, and a single-sided quad facing up 7 m up.
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "KF-R01-control-box";
                cube.transform.position = new Vector3(open.X, floor + 5.1f, open.Z);
                cube.transform.localScale = new Vector3(3f, 0.2f, 3f);
                created.Add(cube);
                Physics.SyncTransforms();
                Vector3 origin = new Vector3(open.X, floor + FloorLift, open.Z);
                control["box"] = new JObject
                {
                    ["expectedUnderside"] = R(floor + 5f), ["expectedTop"] = R(floor + 5.2f),
                    ["probeA"] = Rn(ProbeA(origin, out _)), ["probeB"] = Rn(ProbeB(origin, out _)), ["down"] = DownFirstAbove(origin, floor, out _)?.point.y,
                    ["column"] = Rn(ColumnClearTo(new Vector3(open.X, floor, open.Z), out _)), ["renderUp"] = RenderProbe(new Vector3(open.X, floor + 0.5f, open.Z), Vector3.up, 0.5f),
                };
                UnityEngine.Object.Destroy(cube);
                created.Remove(cube);
                yield return null;
                Physics.SyncTransforms();

                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "KF-R01-control-quad-up";
                quad.transform.position = new Vector3(open.X, floor + 7f, open.Z);
                quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                quad.transform.localScale = new Vector3(3f, 3f, 1f);
                created.Add(quad);
                Physics.SyncTransforms();
                RaycastHit? qd = DownFirstAbove(origin, floor, out _);
                control["quadFacingUp"] = new JObject
                {
                    ["normalWorld"] = NativeProbe.V(quad.transform.TransformDirection(Vector3.back)), ["expectedY"] = R(floor + 7f),
                    ["probeA"] = Rn(ProbeA(origin, out _)), ["probeB"] = Rn(ProbeB(origin, out _)), ["down"] = qd.HasValue ? R(qd.Value.point.y) : null, ["downName"] = qd?.collider.name,
                    ["column"] = Rn(ColumnClearTo(new Vector3(open.X, floor, open.Z), out Collider qb)), ["columnBlock"] = qb?.name,
                    ["renderUp"] = RenderProbe(new Vector3(open.X, floor + 0.5f, open.Z), Vector3.up, 0.5f),
                    ["renderDown"] = RenderProbe(new Vector3(open.X, floor + SweepTop, open.Z), Vector3.down, floor + SweepTop),
                };
                // The render instrument against the floor itself (looking down from 2 m).
                control["renderFloorFrom2m"] = RenderProbe(new Vector3(open.X, floor + 2f, open.Z), Vector3.down, floor + 2f);
            }
            finally
            {
                foreach (GameObject go in created) if (go != null) UnityEngine.Object.Destroy(go);
            }

            yield return null;
            Physics.SyncTransforms();
            Vector3 o2 = new Vector3(open.X, floor + FloorLift, open.Z);
            control["afterRemoval"] = new JObject { ["probeA"] = Rn(ProbeA(o2, out _)), ["probeB"] = Rn(ProbeB(o2, out _)), ["down"] = DownFirstAbove(o2, floor, out _)?.point.y };
            results.Add(control);
        }

        // ---------- render probe ----------

        private static Camera probeCamera;
        private static RenderTexture probeTexture;
        private static Texture2D probeRead;
        private const int ProbePixels = 24;

        /// <summary>
        /// Rendered geometry (any layer but UI) inside a 4-degree cone along <paramref name="direction"/>: the far clip plane is
        /// bisected to the nearest distance at which any pixel differs from the magenta clear colour. Independent of colliders;
        /// subject to back-face culling and to visual-only geometry (decals, light shafts, particles). Null when nothing
        /// renders within 60 m. "Y" is the world height of that distance along the direction.
        /// </summary>
        private static JObject RenderProbe(Vector3 origin, Vector3 direction, float referenceY)
        {
            try
            {
                if (probeCamera == null)
                {
                    var go = new GameObject("KF-R01-render-probe");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    probeCamera = go.AddComponent<Camera>();
                    probeCamera.enabled = false;
                    probeTexture = new RenderTexture(ProbePixels, ProbePixels, 24);
                    probeRead = new Texture2D(ProbePixels, ProbePixels, TextureFormat.RGB24, false);
                    probeCamera.targetTexture = probeTexture;
                    probeCamera.clearFlags = CameraClearFlags.SolidColor;
                    probeCamera.backgroundColor = new Color(1f, 0f, 1f, 1f);
                    probeCamera.fieldOfView = 4f;
                    probeCamera.nearClipPlane = 0.05f;
                    probeCamera.cullingMask = ~(1 << 5);
                    probeCamera.renderingPath = RenderingPath.Forward;
                    probeCamera.allowHDR = false;
                    probeCamera.allowMSAA = false;
                }

                probeCamera.transform.position = origin;
                probeCamera.transform.rotation = Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.forward : Vector3.up);
                int full = Covered(ProbeRange);
                if (full == 0) return new JObject { ["distance"] = null, ["coveredAt60"] = 0 };
                float lo = probeCamera.nearClipPlane, hi = ProbeRange;
                for (int i = 0; i < 16; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (Covered(mid) > 0) hi = mid; else lo = mid;
                }

                float y = origin.y + direction.normalized.y * hi;
                return new JObject { ["distance"] = R(hi), ["y"] = R(y), ["aboveReference"] = R(y - referenceY), ["coveredAt60"] = full, ["coveredAtHitPlus05"] = Covered(Mathf.Min(ProbeRange, hi + 0.5f)) };
            }
            catch (Exception e)
            {
                return new JObject { ["error"] = e.GetType().Name + ": " + e.Message };
            }
        }

        private static int Covered(float far)
        {
            probeCamera.farClipPlane = far;
            probeCamera.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = probeTexture;
            probeRead.ReadPixels(new Rect(0, 0, ProbePixels, ProbePixels), 0, 0, false);
            probeRead.Apply(false);
            RenderTexture.active = previous;
            int n = 0;
            foreach (Color32 c in probeRead.GetPixels32()) if (Math.Abs(c.r - 255) + c.g + Math.Abs(c.b - 255) > 40) n++;
            return n;
        }

        // ---------- stills ----------

        private IEnumerator ScreenCamera(string name, Vector3 position, Quaternion rotation, bool ortho, float sizeOrFov, float far)
        {
            var go = new GameObject("KF-R01-still");
            Camera cam = go.AddComponent<Camera>();
            try
            {
                cam.depth = 100f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(1f, 0f, 1f, 1f);
                cam.cullingMask = ~(1 << 5);
                cam.orthographic = ortho;
                if (ortho) cam.orthographicSize = sizeOrFov; else cam.fieldOfView = sizeOrFov;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = far;
                cam.renderingPath = RenderingPath.Forward;
                go.transform.position = position;
                go.transform.rotation = rotation;
                yield return null;
                evidence.Shot(name);
                yield return new WaitForEndOfFrame();
                yield return null;
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }

        private IEnumerator PlanStills(string areaName)
        {
            int k = 0;
            foreach (LocalMapArea lma in LocalMapArea.All.ToList())
            {
                Bounds b = lma.Bounds;
                float size = Mathf.Max(b.extents.x, b.extents.z) * 1.05f;
                yield return ScreenCamera("r01-plan-" + areaName + "-" + (k++), new Vector3(b.center.x, b.max.y + 80f, b.center.z), Quaternion.Euler(90f, 0f, 0f), true, size, b.size.y + 200f);
            }
        }

        private IEnumerator PointStills(CeilingPoint p)
        {
            float floor = Physics.Raycast(new Vector3(p.X, p.Y + 2f, p.Z), Vector3.down, out RaycastHit g, 100f, NativeProbe.GroundMask) ? g.point.y : p.Y;
            Vector3 eye = new Vector3(p.X, floor + 1.6f, p.Z);
            // Looking straight up (magenta = nothing rendered within 200 m), then a level view and the game's own camera.
            yield return ScreenCamera("r01-" + p.Id + "-up", eye, Quaternion.LookRotation(Vector3.up, Vector3.forward), false, 100f, 200f);
            yield return ScreenCamera("r01-" + p.Id + "-level", eye, Quaternion.Euler(-20f, p.Facing, 0f), false, 90f, 200f);
            Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(new Vector3(p.X, floor, p.Z));
            evidence.Shot("r01-" + p.Id + "-game");
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        // ---------- scene records ----------

        private static JArray LoadedScenes()
        {
            var scenes = new JArray();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                scenes.Add(new JObject { ["name"] = s.name, ["loaded"] = s.isLoaded, ["roots"] = s.isLoaded ? s.rootCount : 0, ["activeRoots"] = s.isLoaded ? s.GetRootGameObjects().Count(r => r.activeInHierarchy) : 0 });
            }

            return scenes;
        }

        private static JArray LocalMapAreas() => new JArray(LocalMapArea.All.Select(l => new JObject
        {
            ["object"] = l.name, ["scene"] = l.gameObject.scene.name, ["part"] = l.AreaPart?.name, ["indoor"] = l.AreaPart?.IsIndoor,
            ["indoorType"] = l.AreaPart?.IndoorType.ToString(), ["boundsMin"] = NativeProbe.V(l.Bounds.min), ["boundsMax"] = NativeProbe.V(l.Bounds.max),
            ["cameraBoundsMin"] = NativeProbe.V(l.CameraBounds.min), ["cameraBoundsMax"] = NativeProbe.V(l.CameraBounds.max),
        }));

        private static List<Collider> InactiveColliders() =>
            Resources.FindObjectsOfTypeAll<Collider>().Where(c => c != null && c.gameObject.scene.IsValid() && c.gameObject.scene.isLoaded && (!c.enabled || !c.gameObject.activeInHierarchy)).ToList();

        private static JObject Hit(RaycastHit h)
        {
            JObject o = ColliderInfo(h.collider);
            o["d"] = R(h.distance);
            o["y"] = R(h.point.y);
            o["n"] = NativeProbe.V(h.normal);
            return o;
        }

        private static JObject ColliderInfo(Collider c)
        {
            Renderer r = c.GetComponent<Renderer>();
            return new JObject
            {
                ["name"] = c.name, ["path"] = PathOf(c.transform), ["scene"] = c.gameObject.scene.name, ["layer"] = c.gameObject.layer + ":" + LayerMask.LayerToName(c.gameObject.layer),
                ["type"] = c.GetType().Name + ((c as MeshCollider)?.convex == true ? "(convex)" : ""), ["trigger"] = c.isTrigger, ["enabled"] = c.enabled && c.gameObject.activeInHierarchy,
                ["unit"] = c.GetComponentInParent<UnitEntityView>() != null, ["renderer"] = r == null ? "none" : r.enabled ? "enabled" : "disabled",
                ["boundsY"] = new JArray(R(c.bounds.min.y), R(c.bounds.max.y)),
            };
        }

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 6; i++, t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static JToken R(float f) => Math.Round(f, 3);

        private static JToken Rn(float? f) => f.HasValue ? R(f.Value) : null;
    }
}
