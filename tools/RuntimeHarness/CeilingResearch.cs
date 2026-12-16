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
using Kingmaker.Visual;
using Kingmaker.Visual.FogOfWar;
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

        // Run-wide bookkeeping so missing or failed measurements cannot pass silently.
        private int renderProbeErrors;
        private readonly JArray renderProbeErrorList = new JArray();
        private readonly List<string> expectedStills = new List<string>();
        private readonly JArray gameStillVisibility = new JArray();
        private bool stillsWritten, stillsUsable;
        private JArray darkStills = new JArray();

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

                // The expected survey: the fixture's own area (no load), then every inventory target. The manifest is
                // rewritten after each area so an interrupted run leaves an accurate partial record.
                var surveyed = new JArray();
                record["surveyed"] = surveyed;
                var manifest = new JObject { ["scenario"] = request.Scenario, ["expected"] = new JArray("fixture:" + Game.Instance.CurrentlyLoadedArea?.name), ["complete"] = false };
                foreach (JObject target in (JArray)inventory["surveyTargets"]) ((JArray)manifest["expected"]).Add((string)target["group"] + ":" + (string)target["area"]);
                WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed));

                // Positive control for the dormant-geometry measurement, in the fixture area beside the party.
                var dormantControl = new JObject();
                record["dormantControls"] = dormantControl;
                Vector3 party = flyer.View != null ? flyer.View.transform.position : flyer.Position;
                bool controlsFound = false;
                yield return DormantControls(party, dormantControl, r => controlsFound = r);
                Check("r01: dormant-geometry positive controls found", controlsFound, dormantControl);

                yield return SurveyLoadedArea("fixture", surveyed);
                WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed));
                foreach (JObject target in (JArray)inventory["surveyTargets"])
                {
                    var failed = new JObject { ["group"] = target["group"], ["area"] = target["area"], ["enterPointGuid"] = target["enterPointGuid"] };
                    var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>((string)target["enterPointGuid"]);
                    if (enter == null) { failed["status"] = "enter point not found"; surveyed.Add(failed); WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed)); continue; }
                    bool ok = false;
                    yield return LoadForResearch(enter, failed, r => ok = r);
                    if (!ok) { failed["status"] = "load failed"; surveyed.Add(failed); WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed)); continue; }
                    yield return SurveyLoadedArea((string)target["group"], surveyed);
                    WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed));
                }

                yield return null;
                int expected = ((JArray)manifest["expected"]).Count;
                var incomplete = new JArray(surveyed.Cast<JObject>().Where(a => (string)a["status"] != "sampled").Select(a => (string)a["area"] + ": " + (string)a["status"]));
                bool allSampled = surveyed.Count == expected && incomplete.Count == 0;
                Check("r01: every survey target loaded and sampled", allSampled, new JObject { ["expected"] = expected, ["surveyed"] = surveyed.Count, ["incomplete"] = incomplete });
                JArray missingFiles = MissingFiles(surveyed.Cast<JObject>().Where(a => a["file"] != null).SelectMany(a => new[] { (string)a["file"], (string)a["dormantFile"] }));
                Check("r01: every survey file written", missingFiles.Count == 0 && surveyed.Count > 0, new JObject { ["missing"] = missingFiles });
                yield return StillsCheck();
                // Numerical evidence and illustrations are judged separately: the stills never carry a measurement.
                manifest["numericalComplete"] = allSampled && missingFiles.Count == 0 && controlsFound;
                manifest["stillsWritten"] = stillsWritten;
                manifest["complete"] = (bool)manifest["numericalComplete"] && stillsWritten;
                WriteManifest("r01-survey-manifest.json", manifest, ("areas", surveyed));
                Check("r01: survey finished", surveyed.Count > 0, new JObject { ["areas"] = surveyed.Count });
                yield break;
            }

            // r01-ceiling-points: instrument controls, then named positions grouped by area, then one reload repeat. The
            // manifest lists what was planned and what was measured and is rewritten after each area.
            var groups = CeilingPoints.All.GroupBy(p => p.EnterPoint).ToList();
            var results = new JArray();
            record["points"] = results;
            var areas = new JArray();
            record["areas"] = areas;
            var pointsManifest = new JObject
            {
                ["scenario"] = request.Scenario, ["plannedPoints"] = new JArray(CeilingPoints.All.Select(p => p.Id)), ["plannedRoutes"] = new JArray(CeilingPoints.Routes.Select(r => r.Id)),
                ["plannedAreas"] = new JArray(groups.Select(g => g.Key)), ["plannedRepeat"] = new JArray(CeilingPoints.All.Where(p => p.Repeat).Select(p => p.Id + "-reload")),
                ["complete"] = false,
            };
            var repeat = new JObject();
            WriteManifest("r01-points-manifest.json", pointsManifest, ("areas", areas), ("reload", repeat));
            JObject controls = null;
            foreach (var group in groups)
            {
                var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(group.Key);
                var areaRecord = new JObject { ["enterPointGuid"] = group.Key, ["enterPoint"] = enter?.name, ["area"] = enter?.Area?.name, ["status"] = "pending" };
                areas.Add(areaRecord);
                if (enter == null) { areaRecord["status"] = "enter point not found"; WriteManifest("r01-points-manifest.json", pointsManifest, ("areas", areas), ("reload", repeat)); continue; }
                if (Game.Instance.CurrentlyLoadedArea != enter.Area)
                {
                    bool ok = false;
                    yield return LoadForResearch(enter, areaRecord, r => ok = r);
                    if (!ok) { areaRecord["status"] = "load failed"; WriteManifest("r01-points-manifest.json", pointsManifest, ("areas", areas), ("reload", repeat)); continue; }
                }
                else areaRecord["loadedBy"] = "fixture";

                areaRecord["scene"] = LoadedScenes();
                areaRecord["localMapAreas"] = LocalMapAreas();
                var census = new JObject();
                List<Dormant> dormant = DormantGeometry(census);
                areaRecord["dormantGeometry"] = census;
                areaRecord["ceilingMarkers"] = CeilingMarkers();
                areaRecord["measured"] = new JArray();
                foreach (CeilingPoint point in group)
                {
                    JObject measured = MeasurePoint(point, dormant);
                    results.Add(measured);
                    ((JArray)areaRecord["measured"]).Add(point.Id);
                    evidence.WriteJson("r01-points.json", results);   // checkpoint after every point
                    yield return PointStills(point);
                    yield return null;
                }

                foreach (CeilingRoute route in CeilingPoints.Routes.Where(r => group.Any(p => p.Id == r.From)))
                {
                    CeilingPoint a = CeilingPoints.All.First(p => p.Id == route.From), b = CeilingPoints.All.First(p => p.Id == route.To);
                    results.Add(MeasureRoute(route, a, b));
                    ((JArray)areaRecord["measured"]).Add(route.Id);
                }

                if (CeilingPoints.ControlEnterPoint == group.Key)
                {
                    controls = new JObject();
                    yield return InstrumentControls(results, controls);
                }

                areaRecord["status"] = "measured";
                evidence.WriteJson("r01-points.json", results);
                WriteManifest("r01-points-manifest.json", pointsManifest, ("areas", areas), ("reload", repeat));
            }

            // Reload repeat: leave for another area and come back, then measure the repeat points again.
            record["reload"] = repeat;
            var again = new JArray();
            repeat["points"] = again;
            if (CeilingPoints.RepeatEnterPoint != null && CeilingPoints.RepeatAwayEnterPoint != null)
            {
                var away = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(CeilingPoints.RepeatAwayEnterPoint);
                var back = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(CeilingPoints.RepeatEnterPoint);
                bool ok1 = false, ok2 = false;
                var awayRecord = new JObject();
                var backRecord = new JObject();
                repeat["away"] = awayRecord;
                repeat["back"] = backRecord;
                if (away != null) yield return LoadForResearch(away, awayRecord, r => ok1 = r);
                if (back != null && ok1) yield return LoadForResearch(back, backRecord, r => ok2 = r);
                if (ok2)
                {
                    List<Dormant> dormant = DormantGeometry(new JObject());
                    foreach (CeilingPoint point in CeilingPoints.All.Where(p => p.Repeat))
                    {
                        CeilingPoint copy = point.Copy("-reload");
                        again.Add(MeasurePoint(copy, dormant));
                        yield return PointStills(copy);
                    }
                }
            }

            evidence.WriteJson("r01-points.json", results);

            // Completeness: every planned area, point, route, control and repeat, with no render error and every still.
            var measuredIds = new HashSet<string>(results.Cast<JObject>().Select(o => (string)o["id"]));
            var missingPoints = new JArray(CeilingPoints.All.Select(p => p.Id).Where(id => !measuredIds.Contains(id)));
            var missingRoutes = new JArray(CeilingPoints.Routes.Select(r => r.Id).Where(id => !measuredIds.Contains(id)));
            var areasNotMeasured = new JArray(areas.Cast<JObject>().Where(a => (string)a["status"] != "measured").Select(a => (string)a["area"] + ": " + (string)a["status"]));
            Check("r01: every planned area loaded", areasNotMeasured.Count == 0 && areas.Count == groups.Count, new JObject { ["planned"] = groups.Count, ["notMeasured"] = areasNotMeasured });
            Check("r01: every planned point measured", missingPoints.Count == 0, new JObject { ["planned"] = CeilingPoints.All.Length, ["missing"] = missingPoints });
            Check("r01: every planned route measured", missingRoutes.Count == 0, new JObject { ["planned"] = CeilingPoints.Routes.Length, ["missing"] = missingRoutes });
            Check("r01: instrument controls as expected", controls != null && (bool?)controls["passed"] == true, (JToken)controls ?? new JObject { ["status"] = "not run" });
            Check("r01: dormant-geometry positive controls found", controls != null && (bool?)controls["dormantPassed"] == true, controls?["dormant"] ?? new JObject { ["status"] = "not run" });
            JObject repeatVerdict = CompareRepeat(results, again);
            Check("r01: reload repeat reproduced", (bool)repeatVerdict["passed"], repeatVerdict);
            Check("r01: no render-probe errors", renderProbeErrors == 0, new JObject { ["errors"] = renderProbeErrors, ["first"] = new JArray(renderProbeErrorList.Take(10)) });
            yield return StillsCheck();
            // Numerical evidence and illustrations are judged separately: the stills never carry a measurement. A dark game
            // still (a black occluder, an unlit cave) is listed, not hidden; only a missing, corrupt or systematically dark
            // set of stills fails the stills.
            pointsManifest["numericalComplete"] = missingPoints.Count == 0 && missingRoutes.Count == 0 && areasNotMeasured.Count == 0 && (bool)repeatVerdict["passed"]
                && controls != null && (bool?)controls["passed"] == true && (bool?)controls["dormantPassed"] == true && renderProbeErrors == 0;
            pointsManifest["stillsWritten"] = stillsWritten;
            pointsManifest["stillsUsable"] = stillsUsable;
            pointsManifest["darkGameStills"] = darkStills.DeepClone();
            pointsManifest["complete"] = (bool)pointsManifest["numericalComplete"] && stillsWritten && stillsUsable;
            WriteManifest("r01-points-manifest.json", pointsManifest, ("areas", areas), ("reload", repeat));
            Check("r01: points measured", results.Count > 0, new JObject { ["points"] = results.Count });
        }

        /// <summary>
        /// Writes a manifest with fresh copies of the live records: Json.NET copies a token that already has a parent
        /// (the runtime record), so assigning the live array once would freeze an empty copy.
        /// </summary>
        private void WriteManifest(string file, JObject manifest, params (string Key, JToken Live)[] parts)
        {
            foreach (var part in parts) manifest[part.Key] = part.Live.DeepClone();
            evidence.WriteJson(file, manifest);
        }

        private JArray MissingFiles(IEnumerable<string> names) =>
            new JArray(names.Where(n => { var f = new System.IO.FileInfo(System.IO.Path.Combine(evidence.Directory, n)); return !f.Exists || f.Length == 0; }));

        /// <summary>
        /// A still that is missing, empty or not a structurally complete PNG, by name: the signature, then chunks whose
        /// lengths fit and whose CRCs match, a plausible IHDR first, IEND last with nothing after it, and non-empty image data.
        /// The offline validator (validate_points.py) also inflates the data and recomputes each game still's darkness.
        /// </summary>
        private JArray BadStills()
        {
            var bad = new JArray();
            foreach (string n in expectedStills)
            {
                var f = new System.IO.FileInfo(System.IO.Path.Combine(evidence.Directory, n + ".png"));
                if (!f.Exists || f.Length == 0) { bad.Add(n + " missing"); continue; }
                try
                {
                    string why = PngProblem(System.IO.File.ReadAllBytes(f.FullName));
                    if (why != null) bad.Add(n + " corrupt: " + why);
                }
                catch (System.IO.IOException) { bad.Add(n + " unreadable"); }
            }

            return bad;
        }

        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private static string PngProblem(byte[] b)
        {
            if (b.Length < 8 || !b.Take(8).SequenceEqual(PngSignature)) return "no signature";
            int i = 8, idat = 0;
            bool first = true;
            while (i + 12 <= b.Length)
            {
                long n = ((long)b[i] << 24) | ((long)b[i + 1] << 16) | ((long)b[i + 2] << 8) | b[i + 3];
                if (i + 12 + n > b.Length) return "truncated chunk";
                string kind = System.Text.Encoding.ASCII.GetString(b, i + 4, 4);
                uint stored = ((uint)b[i + 8 + n] << 24) | ((uint)b[i + 9 + n] << 16) | ((uint)b[i + 10 + n] << 8) | b[i + 11 + n];
                if (Crc32(b, i + 4, (int)n + 4) != stored) return "CRC mismatch in " + kind;
                if (first && kind != "IHDR") return "first chunk " + kind;
                // IHDR: 13 bytes; width and height > 0; 8-bit RGB or RGBA; compression, filter and interlace methods 0.
                if (first && (n != 13 || b[i + 16] != 8 || (b[i + 17] != 2 && b[i + 17] != 6) || b[i + 18] != 0 || b[i + 19] != 0 || b[i + 20] != 0
                              || (b[i + 8] | b[i + 9] | b[i + 10] | b[i + 11]) == 0 || (b[i + 12] | b[i + 13] | b[i + 14] | b[i + 15]) == 0))
                    return "unexpected IHDR";
                first = false;
                if (kind == "IDAT") idat += (int)n;   // bytes of image data: an empty IDAT is not image data
                i += 12 + (int)n;
                if (kind == "IEND") return i == b.Length && idat > 0 ? null : "no image data, or bytes after IEND";
            }

            return "no IEND";
        }

        private static uint[] crcTable;

        private static uint Crc32(byte[] b, int offset, int count)
        {
            if (crcTable == null)
            {
                crcTable = new uint[256];
                for (uint k = 0; k < 256; k++)
                {
                    uint c = k;
                    for (int j = 0; j < 8; j++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    crcTable[k] = c;
                }
            }

            uint crc = 0xFFFFFFFFu;
            for (int i = offset; i < offset + count; i++) crc = crcTable[(crc ^ b[i]) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }

        /// <summary>
        /// The stills, judged apart from the numerical evidence. Every requested still must exist as a complete PNG. For
        /// the points run, every game-camera still must also have its visibility measured, and the set must not be
        /// systematically dark (more than a quarter of the stills below the visibility threshold, as when fog of war blacked out
        /// 26 of 33 in the first run). Individually dark stills are listed in the check data, not failed.
        /// </summary>
        private IEnumerator StillsCheck()
        {
            // ScreenCapture writes the file asynchronously after the frame (the first survey rerun checked 90 ms too early),
            // so wait up to 20 s for every requested still before judging.
            float start = Time.realtimeSinceStartup;
            JArray bad = BadStills();
            while (bad.Count > 0 && Time.realtimeSinceStartup - start < 20f)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                bad = BadStills();
            }

            stillsWritten = bad.Count == 0 && expectedStills.Count > 0;
            Check("r01: every still written", stillsWritten, new JObject { ["expected"] = expectedStills.Count, ["missingOrCorrupt"] = bad });
            if (request.Scenario == "r01-ceiling-points")
            {
                int expectedGame = expectedStills.Count(n => n.EndsWith("-game", StringComparison.Ordinal));
                darkStills = new JArray(gameStillVisibility.Cast<JObject>().Where(v => (double)v["visibleFraction"] < GameStillMinVisible).Select(v => v["name"] + " " + v["visibleFraction"]));
                bool measured = expectedGame > 0 && gameStillVisibility.Count == expectedGame;
                bool systematic = expectedGame > 0 && darkStills.Count > expectedGame * GameStillMaxDarkShare;
                stillsUsable = measured && !systematic;
                Check("r01: game-camera stills usable", stillsUsable, new JObject
                {
                    ["stills"] = expectedGame, ["measured"] = gameStillVisibility.Count, ["threshold"] = GameStillMinVisible, ["maxDarkShare"] = GameStillMaxDarkShare,
                    ["systematicallyDark"] = systematic, ["dark"] = darkStills, ["all"] = gameStillVisibility.DeepClone(),
                });
            }
        }

        /// <summary>
        /// A point measurement is complete only when every reading exists (null is a reading: no hit), both render probes ran
        /// (a distance, a height with any distance, no error), the dormant column was recorded with its scene signature, and
        /// all 8 offsets and 5 placement altitudes were taken. Applied to the first and the reload measurement alike.
        /// </summary>
        private static List<string> MeasurementProblems(JObject m)
        {
            var problems = new List<string>();
            string id = (string)m["id"];
            foreach (string key in new[] { "floorY", "floorSource", "probeA", "probeB", "downFirstAboveY", "columnClearTo", "columnFirstBlocked", "renderUp", "renderDown", "dormantColumn", "offsets", "placementFromAltitude" })
                if (m.Property(key) == null) problems.Add(id + ": " + key + " absent");
            if (m["floorY"]?.Type != JTokenType.Float && m["floorY"]?.Type != JTokenType.Integer) problems.Add(id + ": no floor");
            foreach (string key in new[] { "renderUp", "renderDown" })
            {
                var r = m[key] as JObject;
                if (r == null || r.Property("distance") == null || r.Property("error") != null) problems.Add(id + ": " + key + " did not run");
                else if (r["distance"].Type != JTokenType.Null && r["y"]?.Type != JTokenType.Float && r["y"]?.Type != JTokenType.Integer) problems.Add(id + ": " + key + " has a distance but no height");
            }

            if (!(m["dormantColumn"]?["sceneSignature"] is JArray)) problems.Add(id + ": dormant scene signature absent");
            // The raw ray lists must hold what the summary readings came from (true of all 66 measurements of the first two
            // points runs): the downward list meets the floor and the first surface above it, the upward list both probes' hits.
            var down = (m["downAll"] as JArray)?.Select(h => (double?)h["y"]).Where(y => y.HasValue).Select(y => y.Value).ToList();
            var up = (m["upAll"] as JArray)?.Select(h => (double?)h["y"]).Where(y => y.HasValue).Select(y => y.Value).ToList();
            double? floorY = (double?)m["floorY"], firstAbove = (double?)m["downFirstAboveY"], aY = (double?)m["probeAOverheadY"], bY = (double?)m["probeBOverheadY"];
            if (down == null || up == null) problems.Add(id + ": raw ray lists absent");
            else
            {
                if (!floorY.HasValue || !down.Any(y => Math.Abs(y - floorY.Value) < 0.06)) problems.Add(id + ": the downward ray list does not meet the floor");
                if (firstAbove.HasValue && !down.Any(y => Math.Abs(y - firstAbove.Value) < 0.002)) problems.Add(id + ": the downward ray list lacks the first surface above the floor");
                if (aY.HasValue && !up.Any(y => Math.Abs(y - aY.Value) < 0.002)) problems.Add(id + ": the upward ray list lacks probe A's hit");
                if (bY.HasValue && !up.Any(y => Math.Abs(y - bY.Value) < 0.002)) problems.Add(id + ": the upward ray list lacks probe B's hit");
            }

            // Every offset and placement reading must be a full record, not merely an entry.
            var offsets = m["offsets"] as JArray;
            if (offsets == null || offsets.Count != 8 || offsets.Any(o => !(o is JObject oo) || new[] { "dx", "dz", "floorY", "probeA", "probeB", "downFirstAboveY" }.Any(k => oo.Property(k) == null))
                || offsets.Select(o => (string)o["dx"] + "," + (string)o["dz"]).Distinct().Count() != 8)
                problems.Add(id + ": offsets incomplete");
            var placement = m["placementFromAltitude"] as JArray;
            if (placement == null || placement.Count != 5 || placement.Any(o => !(o is JObject oo) || new[] { "altitude", "surfaceY", "jump", "surface" }.Any(k => oo.Property(k) == null))
                || !placement.Select(o => (double)o["altitude"]).OrderBy(v => v).SequenceEqual(new[] { 0.5, 3.0, 5.0, 7.0, 9.0 }))
                problems.Add(id + ": placement altitudes incomplete");
            return problems;
        }

        /// <summary>The reload repeat must exist for every planned repeat point, be complete, and match its first measurement.</summary>
        private static JObject CompareRepeat(JArray results, JArray again)
        {
            var problems = new JArray();
            var pairs = new JArray();
            foreach (CeilingPoint p in CeilingPoints.All.Where(q => q.Repeat))
            {
                JObject first = results.Cast<JObject>().FirstOrDefault(o => (string)o["id"] == p.Id);
                JObject second = again.Cast<JObject>().FirstOrDefault(o => (string)o["id"] == p.Id + "-reload");
                if (first == null || second == null) { problems.Add(p.Id + ": " + (first == null ? "first" : "repeat") + " measurement missing"); continue; }
                List<string> incomplete = MeasurementProblems(first).Concat(MeasurementProblems(second)).ToList();
                foreach (string problem in incomplete) problems.Add(problem);
                var diff = new JObject();
                // Every reading repeats exactly, except what units can change: the raw ray lists without unit hits, the render
                // probes by distance and height (their coverage counts include unit renderers), the dormant column by its
                // scene signature (below). Run 20261211T153359Z differed in exactly these, and only through units.
                foreach (string key in first.Properties().Select(pr => pr.Name).Union(second.Properties().Select(pr => pr.Name)).ToList())
                {
                    if (key == "id" || key == "dormantColumn" || key == "renderUp" || key == "renderDown") continue;
                    JToken v1 = first[key], v2 = second[key];
                    if (key == "upAll" || key == "downAll")
                    {
                        v1 = new JArray((v1 as JArray ?? new JArray()).Where(h => (bool?)h["unit"] != true));
                        v2 = new JArray((v2 as JArray ?? new JArray()).Where(h => (bool?)h["unit"] != true));
                    }

                    if (!JToken.DeepEquals(v1, v2)) diff[key] = "differ";
                }

                foreach (string key in new[] { "renderUp", "renderDown" })
                    foreach (string f in new[] { "distance", "y" })
                    {
                        double? r1 = (double?)first[key]?[f], r2 = (double?)second[key]?[f];
                        if (r1.HasValue != r2.HasValue || (r1.HasValue && Math.Abs(r1.Value - r2.Value) > 0.05)) diff[key + "." + f] = new JArray(r1, r2);
                    }
                // Scene geometry only: dormant objects attached to units (selection marks, cloth colliders) follow the units,
                // which stand elsewhere after a reload (run 20261211T153359Z: TR1 37 vs 25, all unit-attached). The signature is
                // the full sorted list, duplicates included, so a doubled or missing copy of the same object is a difference.
                JToken sig1 = first["dormantColumn"]?["sceneSignature"], sig2 = second["dormantColumn"]?["sceneSignature"];
                if (sig1 == null || sig2 == null || !JToken.DeepEquals(sig1, sig2)) diff["dormantSceneGeometry"] = new JArray(first["dormantColumn"]?["sceneInBandCount"], second["dormantColumn"]?["sceneInBandCount"]);
                pairs.Add(new JObject { ["id"] = p.Id, ["differences"] = diff, ["incomplete"] = new JArray(incomplete) });
                if (diff.Count > 0) problems.Add(p.Id + ": " + diff.ToString(Newtonsoft.Json.Formatting.None));
            }

            return new JObject { ["passed"] = problems.Count == 0 && pairs.Count > 0, ["comparison"] = "complete measurements; scalar readings; scene signature with multiplicity", ["pairs"] = pairs, ["problems"] = problems };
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

        private static Dictionary<(int, int, int), Vector3> SurveyBins(JObject areaRecord)
        {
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

            return bins;
        }

        private IEnumerator SurveyLoadedArea(string group, JArray surveyed)
        {
            string areaName = Game.Instance.CurrentlyLoadedArea?.name ?? "unknown";
            Game.Instance.IsPaused = true;
            var areaRecord = new JObject { ["group"] = group, ["area"] = areaName, ["status"] = "sampling", ["scenes"] = LoadedScenes(), ["localMapAreas"] = LocalMapAreas(), ["navGraphs"] = PhysicsEnvironment()["navGraphsAtFixture"] };
            surveyed.Add(areaRecord);
            var census = new JObject();
            List<Dormant> dormant = DormantGeometry(census);
            areaRecord["dormantGeometry"] = census;

            var bins = SurveyBins(areaRecord);
            var names = new List<string>();
            var grid = new JArray();
            int i = 0;
            areaRecord["bins"] = bins.Count;
            areaRecord["truncated"] = bins.Count > MaxSurveyCells;
            foreach (Vector3 n in bins.Values.Take(MaxSurveyCells))
            {
                grid.Add(GridSample(n, names, dormant));
                if (++i % 25 == 0) yield return null;
            }

            // navY is the navmesh node height (either graph); floorY is the placement-mask surface found from navY + 2 m.
            // Every height in the analysis is relative to floorY. columnClearTo is the last clear tested column height.
            areaRecord["gridColumns"] = "x,z,navY,floorY,part,probeA,probeB,probeBName,downFirstAboveY,downFirstName,insideCount,columnClearTo,columnBlockName,stackedUpFacing,dormantInBand,dormantLowestName,floorSource";
            areaRecord["names"] = new JArray(names);
            areaRecord["grid"] = grid;
            // Every dormant object that overlaps at least one sampled column, with its coverage and underside height above
            // the floors it covers (a conservative box: an object listed here may still not cover the floor it is over).
            areaRecord["dormantFile"] = "r01-dormant-" + areaName + ".json";
            evidence.WriteJson("r01-dormant-" + areaName + ".json", new JObject
            {
                ["area"] = areaName, ["census"] = census, ["cells"] = grid.Count, ["ceilingMarkers"] = CeilingMarkers(),
                // Sum of every listed object's cell count; equals the sum of the grid's dormantInBand column, so a missing object is detectable.
                ["cellIntersections"] = dormant.Sum(d => d.Cells), ["objectsListed"] = dormant.Count(d => d.Cells > 0),
                ["objects"] = new JArray(dormant.Where(d => d.Cells > 0).OrderByDescending(d => d.Cells).Select(d =>
                {
                    JObject o = DormantInfo(d);
                    o["cells"] = d.Cells;
                    o["undersideAboveFloor"] = new JArray(R(d.MinAbove), R(d.MaxAbove));
                    o["worldMin"] = NativeProbe.V(d.World.min);
                    o["worldMax"] = NativeProbe.V(d.World.max);
                    return o;
                })),
            });
            string file = "r01-survey-" + areaName + ".json";
            areaRecord["file"] = file;
            areaRecord["gridSamples"] = grid.Count;
            areaRecord["floorFromNavmesh"] = grid.Count(r => (string)r[16] == "nav");
            areaRecord["gridDormantIntersections"] = grid.Sum(r => (int)r[14]);
            areaRecord["status"] = grid.Count > 0 && !(bool)areaRecord["truncated"] ? "sampled" : grid.Count == 0 ? "no walkable samples" : "truncated";
            evidence.WriteJson(file, areaRecord);
            areaRecord.Remove("grid");
            areaRecord.Remove("names");
            yield return PlanStills(areaName);
        }

        private const int MaxSurveyCells = 4000;

        private static JArray GridSample(Vector3 nav, List<string> names, List<Dormant> dormant)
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
            List<Dormant> inBand = DormantInColumn(dormant, nav.x, nav.z, floor);
            foreach (Dormant d in inBand)
            {
                d.Cells++;
                d.MinAbove = Mathf.Min(d.MinAbove, d.World.min.y - floor);
                d.MaxAbove = Mathf.Max(d.MaxAbove, d.World.min.y - floor);
            }

            JToken lowest = null;
            if (inBand.Count > 0)
            {
                string key = inBand[0].Name + "|L" + inBand[0].Layer + "|" + inBand[0].Kind + "(dormant)";
                int k = names.IndexOf(key);
                if (k < 0) { names.Add(key); k = names.Count - 1; }
                lowest = k;
            }

            // floorSource: "mask" when the placement-mask ray from navY + 2 m found the floor, "nav" when it found nothing and
            // the navmesh node height stands in (every height in that row is then relative to the navmesh, not a collider).
            return new JArray(R(nav.x), R(nav.z), R(nav.y), R(floor), part?.AreaPart?.name, Rn(a), Rn(b), NameIndex(names, bHit?.collider),
                down.HasValue ? R(down.Value.point.y) : null, NameIndex(names, down?.collider), inside, Rn(clear), NameIndex(names, block), stacked, inBand.Count, lowest,
                ground.HasValue ? "mask" : "nav");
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

        private JObject MeasurePoint(CeilingPoint p, List<Dormant> dormant)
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
                ["floorSource"] = groundFromGuess.HasValue ? "mask" : nav.HasValue ? "nav" : "planned",
                ["floorAmbiguous"] = !groundFromGuess.HasValue || !nav.HasValue || Math.Abs((groundFromGuess ?? 0f) - nav.Value.y) > 0.3f || Math.Abs(floor - p.Y) > 0.5f,
                // The navmesh comparison is made at the nearest navmesh position, which can lie beside the point.
                ["floorMinusNavY"] = nav.HasValue ? R(floor - nav.Value.y) : null,
                ["offNavmesh"] = !nav.HasValue || new Vector2(nav.Value.x - guess.x, nav.Value.z - guess.z).magnitude > 0.1f,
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
            // Last clear tested height and the first blocked one (whole-metre steps; null first-blocked = clear to 12 m).
            o["columnClearTo"] = Rn(clear);
            o["columnFirstBlocked"] = FirstBlocked(clear);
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
            o["dormantColumn"] = DormantColumnRecord(dormant, p.X, p.Z, floor);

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

        private static JToken FirstBlocked(float? clear)
        {
            if (!clear.HasValue) return R(ColumnHeights[0]);
            int i = Array.IndexOf(ColumnHeights, clear.Value);
            return i >= 0 && i + 1 < ColumnHeights.Length ? R(ColumnHeights[i + 1]) : null;
        }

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

        private IEnumerator InstrumentControls(JArray results, JObject verdict)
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

            // The controls must behave as designed or the run fails: the box is seen by both upward rays at its underside;
            // the up-facing quad is missed by both upward rays and render-up and found by the downward sweep; the render
            // probe reads the floor from 2 m; nothing remains after removal.
            var problems = new JArray();
            JObject box = (JObject)control["box"], quadRecord = (JObject)control["quadFacingUp"];
            if (box == null || quadRecord == null) problems.Add("control objects not measured");
            else
            {
                Expect(problems, "box probeA", (double?)box["probeA"], 5.0, 0.05);
                Expect(problems, "box probeB", (double?)box["probeB"], 5.0, 0.05);
                Expect(problems, "box renderUp", (double?)box["renderUp"]?["y"] - floor, 5.0, 0.1);
                if (box["renderUp"]?["error"] != null) problems.Add("box renderUp error");
                if (quadRecord["probeA"].Type != JTokenType.Null) problems.Add("quad seen by probeA");
                if (quadRecord["probeB"].Type != JTokenType.Null) problems.Add("quad seen by probeB");
                if (quadRecord["renderUp"]?["distance"] != null && quadRecord["renderUp"]["distance"].Type != JTokenType.Null) problems.Add("quad seen by renderUp");
                if (quadRecord["renderUp"]?["error"] != null) problems.Add("quad renderUp error");
                Expect(problems, "quad down", (double?)quadRecord["down"] - floor, 7.0, 0.05);
                // The capsule column: clear to 4 m and first blocked at 5 m under the box (underside 5.0); clear to 7 m and
                // first blocked at 8 m under the quad at 7.0 (overlaps meet mesh triangles from either side).
                Expect(problems, "box column last clear", (double?)box["column"], 4.0, 0.001);
                Expect(problems, "quad column last clear", (double?)quadRecord["column"], 7.0, 0.001);
                Expect(problems, "render floor from 2 m", (double?)control["renderFloorFrom2m"]?["distance"], 2.0, 0.1);
            }

            JObject after = (JObject)control["afterRemoval"];
            foreach (string k in new[] { "probeA", "probeB", "down" }) if (after[k] != null && after[k].Type != JTokenType.Null) problems.Add("after removal " + k + " not null");
            control["problems"] = problems;
            verdict["passed"] = problems.Count == 0;
            verdict["problems"] = problems;

            var dormantControl = new JObject();
            bool found = false;
            yield return DormantControls(new Vector3(open.X, floor, open.Z), dormantControl, r => found = r);
            control["dormant"] = dormantControl;
            verdict["dormant"] = dormantControl;
            verdict["dormantPassed"] = found;
            results.Add(control);
        }

        private static void Expect(JArray problems, string what, double? value, double expected, double tolerance)
        {
            if (!value.HasValue || Math.Abs(value.Value - expected) > tolerance) problems.Add(what + " = " + (value.HasValue ? Math.Round(value.Value, 3).ToString() : "null") + ", expected " + expected + " ± " + tolerance);
        }

        // ---------- dormant (inactive or disabled) geometry ----------

        /// <summary>
        /// A disabled collider or renderer, or one on an inactive object. Unity returns empty Collider.bounds for these (the
        /// first run's inactive-collider check relied on them and was therefore ineffective), so the world box is computed
        /// from the shape itself (collider centre/size/radius, or the mesh's local bounds) through the object's transform:
        /// a conservative axis-aligned box. The engine's own bounds size is kept for comparison.
        /// </summary>
        private sealed class Dormant
        {
            public string Name, Path, Scene, Kind;
            public int Layer;
            public bool IsCollider, InactiveObject, ActiveSelf, ComponentEnabled, HasConvexOrTrigger, UnitAttached;
            public Bounds World;
            public Transform Source;
            public Mesh Shape;
            public Vector3 EngineBoundsSize;
            // Survey statistics: grid columns this object overlaps and its underside height above those floors.
            public int Cells;
            public float MinAbove = float.MaxValue, MaxAbove = float.MinValue;
        }

        private static List<Dormant> DormantGeometry(JObject census)
        {
            var list = new List<Dormant>();
            int colliders = 0, renderers = 0, emptyEngineBounds = 0;
            var unmeasured = new Dictionary<string, int>();
            foreach (Collider c in Resources.FindObjectsOfTypeAll<Collider>())
            {
                if (c == null || !InLoadedScene(c.gameObject) || (c.enabled && c.gameObject.activeInHierarchy)) continue;
                colliders++;
                Vector3 engine = c.bounds.size;
                if (engine == Vector3.zero) emptyEngineBounds++;
                Bounds? local = LocalShapeBounds(c);
                if (!local.HasValue) { Tally(unmeasured, c.GetType().Name); continue; }
                list.Add(new Dormant
                {
                    Source = c.transform, Shape = (c as MeshCollider)?.sharedMesh,
                    Name = c.name, Path = PathOf(c.transform), Scene = c.gameObject.scene.name, Kind = c.GetType().Name, Layer = c.gameObject.layer, IsCollider = true,
                    InactiveObject = !c.gameObject.activeInHierarchy, World = ToWorld(c.transform, local.Value), EngineBoundsSize = engine,
                    ActiveSelf = c.gameObject.activeSelf, ComponentEnabled = c.enabled, HasConvexOrTrigger = c.isTrigger, UnitAttached = UnderUnitView(c.transform),
                });
            }

            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (r == null || !InLoadedScene(r.gameObject) || (r.enabled && r.gameObject.activeInHierarchy)) continue;
                renderers++;
                Mesh mesh = null;
                if (r is MeshRenderer) { MeshFilter mf = r.GetComponent<MeshFilter>(); mesh = mf != null ? mf.sharedMesh : null; }
                else if (r is SkinnedMeshRenderer) mesh = ((SkinnedMeshRenderer)r).sharedMesh;
                if (mesh == null) { Tally(unmeasured, r.GetType().Name); continue; }
                list.Add(new Dormant
                {
                    Source = r.transform, Shape = mesh,
                    Name = r.name, Path = PathOf(r.transform), Scene = r.gameObject.scene.name, Kind = r.GetType().Name, Layer = r.gameObject.layer, IsCollider = false,
                    InactiveObject = !r.gameObject.activeInHierarchy, World = ToWorld(r.transform, mesh.bounds), EngineBoundsSize = r.bounds.size,
                    ActiveSelf = r.gameObject.activeSelf, ComponentEnabled = r.enabled, UnitAttached = UnderUnitView(r.transform),
                });
            }

            census["dormantColliders"] = colliders;
            census["dormantRenderers"] = renderers;
            census["measured"] = list.Count;
            census["measuredColliders"] = list.Count(d => d.IsCollider);
            census["collidersWithEmptyEngineBounds"] = emptyEngineBounds;
            var byKind = new JObject();
            foreach (KeyValuePair<string, int> kv in unmeasured.OrderBy(e => e.Key)) byKind[kv.Key] = kv.Value;
            census["unmeasuredByKind"] = byKind;
            return list;
        }

        /// <summary>
        /// Every object carrying the game's empty <c>Ceiling</c> marker component (Assembly-CSharp-firstpass), active or not,
        /// with the world box of the colliders and renderers beneath it (shape-based, so dormant parts are measured too).
        /// </summary>
        private static JArray CeilingMarkers()
        {
            var list = new JArray();
            foreach (global::Ceiling m in Resources.FindObjectsOfTypeAll<global::Ceiling>())
            {
                if (m == null || !InLoadedScene(m.gameObject)) continue;
                Bounds? box = null;
                int colliders = 0, live = 0, renderers = 0, shown = 0;
                foreach (Collider c in m.GetComponentsInChildren<Collider>(true))
                {
                    Bounds? local = LocalShapeBounds(c);
                    if (!local.HasValue) continue;
                    colliders++;
                    if (c.enabled && c.gameObject.activeInHierarchy) live++;
                    box = Grow(box, ToWorld(c.transform, local.Value));
                }

                foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    Mesh mesh = mf != null ? mf.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
                    if (mesh == null) continue;
                    renderers++;
                    if (r.enabled && r.gameObject.activeInHierarchy) shown++;
                    box = Grow(box, ToWorld(r.transform, mesh.bounds));
                }

                list.Add(new JObject
                {
                    ["name"] = m.name, ["path"] = PathOf(m.transform), ["scene"] = m.gameObject.scene.name, ["layer"] = m.gameObject.layer + ":" + LayerMask.LayerToName(m.gameObject.layer),
                    ["activeInHierarchy"] = m.gameObject.activeInHierarchy, ["activeSelf"] = m.gameObject.activeSelf, ["markerEnabled"] = m.enabled,
                    ["colliders"] = colliders, ["collidersLive"] = live, ["renderers"] = renderers, ["renderersShown"] = shown,
                    ["worldMin"] = box.HasValue ? NativeProbe.V(box.Value.min) : null, ["worldMax"] = box.HasValue ? NativeProbe.V(box.Value.max) : null,
                });
            }

            return list;
        }

        private static Bounds Grow(Bounds? box, Bounds add)
        {
            if (!box.HasValue) return add;
            Bounds b = box.Value;
            b.Encapsulate(add);
            return b;
        }

        private static void Tally(Dictionary<string, int> counts, string key) => counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;

        private static bool InLoadedScene(GameObject go) => go.scene.IsValid() && go.scene.isLoaded;

        /// <summary>Whether the object belongs to a unit (its selection marks, cloth and ragdoll colliders), searching inactive parents too.</summary>
        private static bool UnderUnitView(Transform t)
        {
            for (; t != null; t = t.parent) if (t.GetComponent<UnitEntityView>() != null) return true;
            return false;
        }

        private static Bounds? LocalShapeBounds(Collider c)
        {
            if (c is BoxCollider box) return new Bounds(box.center, box.size);
            if (c is SphereCollider sphere) return new Bounds(sphere.center, Vector3.one * 2f * sphere.radius);
            if (c is CapsuleCollider capsule)
            {
                Vector3 size = Vector3.one * 2f * capsule.radius;
                size[capsule.direction] = Mathf.Max(capsule.height, 2f * capsule.radius);
                return new Bounds(capsule.center, size);
            }

            if (c is MeshCollider mesh) return mesh.sharedMesh != null ? mesh.sharedMesh.bounds : (Bounds?)null;
            return null;
        }

        private static Bounds ToWorld(Transform t, Bounds local)
        {
            Matrix4x4 m = t.localToWorldMatrix;
            Vector3 c = local.center, e = local.extents;
            var world = new Bounds(m.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, -e.z)), Vector3.zero);
            for (int i = 1; i < 8; i++)
                world.Encapsulate(m.MultiplyPoint3x4(c + new Vector3((i & 1) != 0 ? e.x : -e.x, (i & 2) != 0 ? e.y : -e.y, (i & 4) != 0 ? e.z : -e.z)));
            return world;
        }

        /// <summary>Dormant geometry whose world box overlaps the body column (radius 0.4 m) from floor+0.3 to floor+12 m.</summary>
        private static List<Dormant> DormantInColumn(List<Dormant> dormant, float x, float z, float floor) =>
            dormant.Where(d => OverlapsXZ(d.World, x, z, CapsuleRadius) && d.World.max.y >= floor + 0.3f && d.World.min.y <= floor + 12f).OrderBy(d => d.World.min.y).ToList();

        private static bool OverlapsXZ(Bounds b, float x, float z, float r) => x + r >= b.min.x && x - r <= b.max.x && z + r >= b.min.z && z - r <= b.max.z;

        private static JObject DormantColumnRecord(List<Dormant> dormant, float x, float z, float floor)
        {
            List<Dormant> inBand = DormantInColumn(dormant, x, z, floor);
            int above = dormant.Count(d => OverlapsXZ(d.World, x, z, CapsuleRadius) && d.World.min.y > floor + 12f && d.World.min.y <= floor + 60f);
            return new JObject
            {
                ["inBandCount"] = inBand.Count, ["inBandColliders"] = inBand.Count(d => d.IsCollider), ["above12to60Count"] = above,
                ["sceneInBandCount"] = inBand.Count(d => !d.UnitAttached),
                // Every scene (not unit-attached) dormant object over the column, as path|kind|world min|world max, sorted: the repeat
                // compares this list, so a moved or substituted surface cannot pass on an equal count.
                ["sceneSignature"] = new JArray(inBand.Where(d => !d.UnitAttached).Select(d => d.Path + "|" + d.Kind + "|" + NativeProbe.V(d.World.min).ToString(Newtonsoft.Json.Formatting.None) + "|" + NativeProbe.V(d.World.max).ToString(Newtonsoft.Json.Formatting.None)).OrderBy(sig => sig, StringComparer.Ordinal)),
                ["inBand"] = new JArray(inBand.Take(40).Select(DormantInfo)),
            };
        }

        private static JObject DormantInfo(Dormant d) => new JObject
        {
            ["name"] = d.Name, ["path"] = d.Path, ["scene"] = d.Scene, ["kind"] = d.Kind, ["layer"] = d.Layer + ":" + LayerMask.LayerToName(d.Layer), ["collider"] = d.IsCollider,
            ["inactiveObject"] = d.InactiveObject, ["unitAttached"] = d.UnitAttached, ["activeSelf"] = d.ActiveSelf, ["componentEnabled"] = d.ComponentEnabled, ["trigger"] = d.HasConvexOrTrigger,
            ["worldY"] = new JArray(R(d.World.min.y), R(d.World.max.y)), ["worldMin"] = NativeProbe.V(d.World.min), ["worldMax"] = NativeProbe.V(d.World.max),
            ["engineBoundsSize"] = NativeProbe.V(d.EngineBoundsSize),
        };

        /// <summary>
        /// Positive control for the dormant-geometry measurement at a floor point: an inactive box (collider + renderer) whose
        /// underside is 5.0 m up, an active box with collider and renderer disabled at 6.0 m, and an inactive up-facing quad
        /// (mesh collider) at 7.0 m. Each must be found in the column at its height; the active physics queries must not
        /// change; the engine's own Collider.bounds for them is recorded (expected empty).
        /// </summary>
        private IEnumerator DormantControls(Vector3 at, JObject record, Action<bool> done)
        {
            float floor = Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit g, 100f, NativeProbe.GroundMask) ? g.point.y : at.y;
            Vector3 origin = new Vector3(at.x, floor + FloorLift, at.z);
            record["floorY"] = R(floor);
            record["xz"] = new JArray(R(at.x), R(at.z));
            float? baseA = ProbeA(origin, out _), baseB = ProbeB(origin, out _);
            var created = new List<GameObject>();
            bool passed = false;
            try
            {
                GameObject inactiveBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
                inactiveBox.name = "KF-R01-dormant-inactive-box";
                inactiveBox.transform.position = new Vector3(at.x, floor + 5.1f, at.z);
                inactiveBox.transform.localScale = new Vector3(3f, 0.2f, 3f);
                inactiveBox.SetActive(false);
                created.Add(inactiveBox);
                GameObject disabledBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
                disabledBox.name = "KF-R01-dormant-disabled-box";
                disabledBox.transform.position = new Vector3(at.x, floor + 6.1f, at.z);
                disabledBox.transform.localScale = new Vector3(3f, 0.2f, 3f);
                disabledBox.GetComponent<Collider>().enabled = false;
                disabledBox.GetComponent<Renderer>().enabled = false;
                created.Add(disabledBox);
                GameObject inactiveQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                inactiveQuad.name = "KF-R01-dormant-inactive-quad";
                inactiveQuad.transform.position = new Vector3(at.x, floor + 7f, at.z);
                inactiveQuad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                inactiveQuad.transform.localScale = new Vector3(3f, 3f, 1f);
                inactiveQuad.SetActive(false);
                created.Add(inactiveQuad);
                Physics.SyncTransforms();
                var census = new JObject();
                List<Dormant> dormant = DormantGeometry(census);
                record["census"] = census;
                List<Dormant> column = DormantInColumn(dormant, at.x, at.z, floor);
                var found = new JArray();
                var problems = new JArray();
                foreach (var expect in new[] { ("KF-R01-dormant-inactive-box", 5.0f, 5.2f), ("KF-R01-dormant-disabled-box", 6.0f, 6.2f), ("KF-R01-dormant-inactive-quad", 7.0f, 7.0f) })
                {
                    Dormant hit = column.FirstOrDefault(d => d.IsCollider && d.Name == expect.Item1);
                    if (hit == null) { problems.Add(expect.Item1 + " not found in the column"); continue; }
                    found.Add(DormantInfo(hit));
                    if (Math.Abs(hit.World.min.y - floor - expect.Item2) > 0.05f || Math.Abs(hit.World.max.y - floor - expect.Item3) > 0.05f)
                        problems.Add(expect.Item1 + " at " + R(hit.World.min.y - floor) + ".." + R(hit.World.max.y - floor) + ", expected " + expect.Item2 + ".." + expect.Item3);
                    Dormant shown = column.FirstOrDefault(d => !d.IsCollider && d.Name == expect.Item1);
                    if (shown == null) problems.Add(expect.Item1 + " renderer not found");
                    else if (Math.Abs(shown.World.min.y - floor - expect.Item2) > 0.05f || Math.Abs(shown.World.max.y - floor - expect.Item3) > 0.05f)
                        problems.Add(expect.Item1 + " renderer at " + R(shown.World.min.y - floor) + ".." + R(shown.World.max.y - floor));
                }

                float? nowA = ProbeA(origin, out _), nowB = ProbeB(origin, out _);
                if (!Nullable.Equals(baseA, nowA) || !Nullable.Equals(baseB, nowB)) problems.Add("active probes changed: A " + baseA + " -> " + nowA + ", B " + baseB + " -> " + nowB);
                record["found"] = found;
                record["activeProbes"] = new JObject { ["before"] = new JArray(Rn(baseA), Rn(baseB)), ["withControls"] = new JArray(Rn(nowA), Rn(nowB)) };
                record["engineBoundsEmptyForAllControls"] = found.Count == 3 && found.All(f => JToken.DeepEquals(f["engineBoundsSize"], NativeProbe.V(Vector3.zero)));
                record["problems"] = problems;
                passed = problems.Count == 0 && found.Count == 3;
            }
            finally
            {
                foreach (GameObject go in created) if (go != null) UnityEngine.Object.Destroy(go);
            }

            yield return null;
            Physics.SyncTransforms();
            List<Dormant> afterwards = DormantGeometry(new JObject());
            bool gone = !afterwards.Any(d => d.Name.StartsWith("KF-R01-dormant-", StringComparison.Ordinal));
            record["removed"] = gone;
            record["passed"] = passed && gone;
            done(passed && gone);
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
        private JObject RenderProbe(Vector3 origin, Vector3 direction, float referenceY)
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
                return new JObject { ["distance"] = R(hi), ["y"] = R(y), ["coveredAt60"] = full, ["coveredAtHitPlus05"] = Covered(Mathf.Min(ProbeRange, hi + 0.5f)) };
            }
            catch (Exception e)
            {
                renderProbeErrors++;
                renderProbeErrorList.Add(e.GetType().Name + ": " + e.Message);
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
                expectedStills.Add(name);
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
            // The game's own camera: fog of war hides every place the party has not explored (the first run's game stills
            // were black for that reason), so it is switched off for this still and restored, as the game's own doll room does.
            FogOfWarSettings fog = LocationMaskRenderer.Instance != null ? LocationMaskRenderer.Instance.FogOfWar : null;
            bool fogWas = fog != null && fog.Enabled;
            try
            {
                if (fog != null) fog.Enabled = false;
                Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(new Vector3(p.X, floor, p.Z));
                for (int i = 0; i < 3; i++) yield return null;
                string name = "r01-" + p.Id + "-game";
                expectedStills.Add(name);
                evidence.Shot(name);
                yield return new WaitForEndOfFrame();
                Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
                try { gameStillVisibility.Add(new JObject { ["name"] = name, ["visibleFraction"] = Math.Round(VisibleFraction(frame), 3), ["fogOfWarWas"] = fogWas }); }
                finally { UnityEngine.Object.Destroy(frame); }
                yield return null;
            }
            finally
            {
                if (fog != null) fog.Enabled = fogWas;
            }
        }

        private const double GameStillMinVisible = 0.25;
        private const double GameStillMaxDarkShare = 0.25;

        /// <summary>Fraction of sampled pixels in the central 60% of the frame (clear of the HUD) that are not near black.</summary>
        private static double VisibleFraction(Texture2D frame)
        {
            int seen = 0, total = 0;
            for (int gy = 0; gy < 18; gy++)
                for (int gx = 0; gx < 32; gx++)
                {
                    int x = (int)(frame.width * (0.2f + 0.6f * (gx + 0.5f) / 32f)), y = (int)(frame.height * (0.2f + 0.6f * (gy + 0.5f) / 18f));
                    Color c = frame.GetPixel(x, y);
                    total++;
                    if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) > 0.03f) seen++;
                }

            return total == 0 ? 0 : seen / (double)total;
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
