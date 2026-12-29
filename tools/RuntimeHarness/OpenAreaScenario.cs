using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.Controllers;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using Pathfinding;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// A qualified open area for the S02 scenarios (charter M1). The fixture save starts indoors (the prologue throne
    /// room), so the "-open" variants load an outdoor area of the installed game through its own area transition
    /// (Game.LoadArea, no autosave), then search around the party for a spot that qualifies by
    /// <see cref="OpenAreaChecks"/>, and move the flyer and the grounded ally there (a test-only teleport inside the
    /// disposable scene). "s02-open-survey" measures every candidate and records the result; nothing is spawned.
    /// The candidates are outdoor enter points from the s02-survey record (run 20261205T211640Z), tried in order.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string OpenSuffix = "-open";

        private static readonly string[][] OpenAreaCandidates =
        {
            // Run 20261206T004247Z: TechnicLeagueSE01 opens a story dialog on arrival (dropped); the tutorial encounter
            // arrives paused; the others reach ordinary play. ThornRiverCamp first: it had the qualified spot in run
            // 20261206T005014Z (the camp NPC near that spot disqualifies it now, so the search reaches further).
            new[] { "ThornRiverCamp_Enter", "1ab738bc965352a479b68d1bd325c810" },
            new[] { "SE_TutorialEncounter_Enter", "62d101788f3e85145a2a2aa6114d1070" },
            new[] { "NettlesCrossing_Enter", "1bdd5112ad847fb4f9414a79ffb917b5" },
            new[] { "TradingPostRegionLair01_Enter", "48ad9104ccc7a524aa55b2ec7bf7ca43" },
            new[] { "RadishPatch_Enter", "da26327d04fe8754498dbf2ac0985447" },
            new[] { "StagLordOldCamp_Enter", "871d6748f3404dd47bb16667a4915f4a" },
        };

        /// <summary>
        /// The candidates in the order a scenario tries them. Sprint 19's fights try the other outdoor areas first and the
        /// camp last: runs 20261229T034134Z to 040417Z found the camp's dialogue zone within 5.7 m of its only qualified spot
        /// and no combat site 20 m clear of it within 160 m (ground missing under 2109 of 2153 candidates). The tutorial
        /// encounter, which arrives paused, stays out of their order.
        /// </summary>
        private static IEnumerable<string[]> OpenAreaOrder(string scenario)
        {
            // Sprint 22 (D3): the formation cells too keep clear of the camp's dialogue zone (s22-base: the camp's legs were
            // cancelled by its cutscene lock on both stacks); the camp run of s18-formation-open stays as the interruption's control.
            if (scenario == null || !(scenario.StartsWith("s19-", StringComparison.Ordinal) || scenario.StartsWith("s22-", StringComparison.Ordinal))) return OpenAreaCandidates;
            return OpenAreaCandidates.Where(c => c[0] != "ThornRiverCamp_Enter" && c[0] != "SE_TutorialEncounter_Enter")
                .Concat(OpenAreaCandidates.Where(c => c[0] == "ThornRiverCamp_Enter"));
        }

        /// <summary>
        /// Why an area's best spot does not qualify for this scenario. Sprint 19's fights need gentle ground for a fight
        /// (<see cref="CombatRules.CombatFootprint"/>) rather than the altitude scenarios' level ground: run 20261229T041221Z
        /// loaded every outdoor candidate and only the camp met the level limits (Nettles Crossing missed a 0.5 m neighbour
        /// step, Radish Patch had 5 samples not walkable).
        /// </summary>
        private string AreaDisqualification(OpenAreaRecord r)
        {
            if (request.Scenario == null || !(request.Scenario.StartsWith("s19-", StringComparison.Ordinal) || request.Scenario.StartsWith("s22-", StringComparison.Ordinal))) return OpenAreaChecks.Disqualification(r);
            if (r == null) return "not measured";
            if (r.Indoor != false) return "indoor";
            if (!r.OrdinaryPlay) return "not in ordinary play after loading";
            string miss = CombatRules.CombatFootprintMiss(r.Expected, r.Samples, r.MissingGround, r.Unwalkable, r.CoreSamples, r.CoreUnwalkable, r.CoreSpan,
                r.GroundSpan, r.MaxNeighbourStep, r.MinColumnClearance, r.HostilesNearby);
            if (miss != null) return "combat footprint: " + miss;
            if (!r.OthersNearby.HasValue || r.OthersNearby.Value > 0) return r.OthersNearby.HasValue ? r.OthersNearby + " other units nearby" : "other units nearby unknown";
            return null;
        }

        private const float FootprintRadius = 11f;
        private const float FootprintSpacing = 2f;
        private const float ColumnRadius = 3f;
        private const float HostileRadius = 40f;
        private const float SpotSearchRadius = 80f;
        private const float SpotSearchStep = 5f;

        /// <summary>The qualified spot the open variants use (set by <see cref="EnterOpenArea"/>).</summary>
        private Vector3? openSpot;

        /// <summary>
        /// Non-party bystanders (neutral NPCs) taken out of play near the chosen spot (IsInGame false, the game's own
        /// way to hide a unit) so none can join the encounter; put back at teardown. Run 20261206T005857Z: a camp NPC
        /// near the spot joined the combat.
        /// </summary>
        private readonly List<UnitEntityData> clearedBystanders = new List<UnitEntityData>();

        private static bool IsOpenVariant(string scenario) => scenario != null && scenario.EndsWith(OpenSuffix, StringComparison.Ordinal);

        private static string BaseScenario(string scenario) => IsOpenVariant(scenario) ? scenario.Substring(0, scenario.Length - OpenSuffix.Length) : scenario;

        /// <summary>
        /// Loads the candidates in order until one has a qualified spot, then places the flyer and the ally there.
        /// Records every candidate tried. Reports the outcome as the check every open variant requires.
        /// </summary>
        private IEnumerator EnterOpenArea(UnitEntityData flyer, UnitEntityData ally, bool surveyAll)
        {
            var tried = new JArray();
            JObject chosen = null;
            foreach (string[] candidate in OpenAreaOrder(request.Scenario))
            {
                var entry = new JObject { ["enterPoint"] = candidate[0], ["guid"] = candidate[1] };
                tried.Add(entry);
                BlueprintAreaEnterPoint enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(candidate[1]);
                if (enter == null || enter.Area == null)
                {
                    entry["outcome"] = "enter point not found";
                    continue;
                }

                entry["area"] = enter.Area.name;
                entry["modeBefore"] = Game.Instance.CurrentMode.ToString();

                evidence.Event("open-area-load", new JObject { ["enterPoint"] = candidate[0], ["area"] = enter.Area.name });
                Game.Instance.LoadArea(enter, AutoSaveMode.None);
                bool loaded = false;
                var states = new JArray();
                entry["states"] = states;
                yield return WaitForArea(enter.Area, 90f, states, ok => loaded = ok);
                entry["loaded"] = loaded;
                entry["loadedArea"] = Game.Instance.CurrentlyLoadedArea?.name;
                if (!loaded)
                {
                    // The game's own area actions call LoadArea from dialogs and cutscenes too, so the next candidate is
                    // still tried; a load still in progress is not interrupted.
                    entry["outcome"] = "did not reach ordinary play in the area (" + Game.Instance.CurrentMode + ")";
                    if (LoadingProcess.Instance == null || LoadingProcess.Instance.IsLoadingInProcess) break;
                    continue;
                }

                OpenAreaRecord best = null;
                JObject bestJson = null;
                Vector3 bestSpot = Vector3.zero;
                yield return FindOpenSpot(flyer.Position, enter.Area.IsIndoor, (spot, measured, json) => { bestSpot = spot; best = measured; bestJson = json; });
                entry["spot"] = bestJson;
                // Bystanders are cleared below, so the spot is first judged without them.
                int? bystanders = best?.OthersNearby;
                if (best != null) best.OthersNearby = 0;
                string reason = AreaDisqualification(best);
                if (best != null) best.OthersNearby = bystanders;
                if (reason == null && surveyAll) reason = bystanders > 0 ? bystanders + " other units nearby (cleared only in the scenario runs)" : null;
                if (reason == null && !surveyAll)
                {
                    // Bystanders near the spot are taken out of play, then the spot is measured again: it qualifies only
                    // with no other unit nearby.
                    var cleared = new JArray();
                    foreach (UnitEntityData unit in Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsInGame && !u.IsPlayersEnemy
                        && !Game.Instance.Player.Party.Contains(u) && HorizontalDistance(u.Position, bestSpot) <= HostileRadius).ToList())
                    {
                        unit.IsInGame = false;
                        clearedBystanders.Add(unit);
                        cleared.Add(unit.CharacterName);
                    }

                    entry["bystandersCleared"] = cleared;
                    yield return Seconds(1f);
                    OpenAreaRecord again = MeasureFootprint(bestSpot, enter.Area.IsIndoor, LivingUnits().Where(u => u.IsPlayersEnemy).ToList(),
                        LivingUnits().Where(u => !u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList());
                    entry["remeasured"] = new JObject { ["othersNearby"] = again.OthersNearby, ["hostilesNearby"] = again.HostilesNearby, ["disqualification"] = AreaDisqualification(again) };
                    reason = AreaDisqualification(again);
                }
                entry["qualified"] = reason == null;
                entry["outcome"] = reason ?? "qualified";
                if (reason == null && chosen == null)
                {
                    chosen = entry;
                    openSpot = bestSpot;
                    if (!surveyAll) break;
                }
            }

            var record = new JObject { ["candidates"] = tried, ["chosen"] = chosen?["enterPoint"], ["thresholds"] = new JObject
            {
                ["footprintRadius"] = FootprintRadius, ["spacing"] = FootprintSpacing, ["maxGroundSpan"] = OpenAreaChecks.MaxGroundSpan,
                ["maxNeighbourStep"] = OpenAreaChecks.MaxNeighbourStep, ["maxUnwalkableFraction"] = OpenAreaChecks.MaxUnwalkableFraction, ["coreRadius"] = ColumnRadius,
                ["maxCoreSpan"] = OpenAreaChecks.MaxCoreSpan, ["columnRadius"] = ColumnRadius, ["minColumnClearance"] = OpenAreaChecks.MinColumnClearance,
                ["hostileRadius"] = HostileRadius,
            } };
            evidence.WriteJson("open-area.json", record);
            stages.Add(new JObject { ["label"] = "open-area", ["openArea"] = record });

            if (!surveyAll && chosen != null && openSpot.HasValue)
            {
                // Return to the qualified area if a later candidate was loaded (survey only), then place the pair.
                Vector3 spot = openSpot.Value;
                flyer.Translocate(spot, null);
                Vector3 beside = ObstacleAnalyzer.GetNearestNode(spot - Vector3.right * 1.5f).clampedPosition;
                ally.Translocate(beside, null);
                flyer.Commands.InterruptAll();
                ally.Commands.InterruptAll();
                Focus(flyer);
                yield return Seconds(2f);
                record["placed"] = new JObject
                {
                    ["flyer"] = NativeProbe.Unit(flyer, product), ["ally"] = NativeProbe.Unit(ally, product),
                    ["flyerFromSpot"] = HorizontalDistance(flyer.Position, spot), ["partyInArea"] = new JArray(Game.Instance.Player.Party.Where(u => u.IsInGame).Select(u => u.CharacterName)),
                };
                yield return ClearWeather(record);
            }

            Check("open area: an outdoor area loaded by the game's own transition, with a qualified spot (level walkable footprint, open sky over the flyer, no other unit nearby)",
                chosen != null, record);
        }

        /// <summary>A buff the open area's weather puts on the party (rain, storm, snow, wind), by its blueprint's name.</summary>
        internal static bool IsWeatherBuff(string name) =>
            name == "RainStormBuff" || name == "InsideTheStormBuff";

        /// <summary>The weather buffs a unit carries now (named where a speed is unexpected).</summary>
        internal static JArray EnvironmentalBuffs(UnitEntityData unit) =>
            new JArray((unit?.Buffs?.Enumerable ?? Enumerable.Empty<Kingmaker.UnitLogic.Buffs.Buff>()).Select(bf => bf.Blueprint?.name).Where(IsWeatherBuff).Select(n => (object)n).ToArray());

        /// <summary>
        /// The open area's random weather halves speeds in a storm (runs 20261219T084540Z and the s07-budget run at 01:57Z).
        /// Test setup, labelled: clear weather is set through the game's own weather state (Player.Weather) with its next
        /// change pushed a day ahead and the game's weather-change event raised, so the party's weather buffs follow; any weather
        /// buff that remains is removed. Recorded: the weather before, whether it cleared, the buffs removed and those left.
        /// </summary>
        private IEnumerator ClearWeather(JObject record)
        {
            var w = new JObject { ["label"] = "test setup: clear weather forced through the game's weather state and its weather-change event; remaining weather buffs removed" };
            record["weather"] = w;
            List<UnitEntityData> party = Game.Instance.Player.Party.Where(u => u != null && u.IsInGame).ToList();
            w["weatherBefore"] = Game.Instance.Player.Weather.CurrentWeather.ToString();
            w["actualBefore"] = Game.Instance.Player.Weather.ActualWeather.ToString();
            w["buffsBefore"] = new JArray(party.SelectMany(u => EnvironmentalBuffs(u).Select(n => (object)(u.CharacterName + ":" + (string)n))).ToArray());
            try
            {
                Game.Instance.Player.Weather.CurrentWeather = InclemencyType.Clear;
                Game.Instance.Player.Weather.NextWeatherChange = Game.Instance.TimeController.GameTime + TimeSpan.FromDays(1);
                EventBus.RaiseEvent<IWeatherChangeHandler>(h => h.OnWeatherChange());
            }
            catch (Exception e)
            {
                w["error"] = e.GetType().Name + ": " + e.Message;
            }

            yield return Seconds(0.5f);
            w["weatherCleared"] = Game.Instance.Player.Weather.ActualWeather == InclemencyType.Clear;
            var removed = new JArray();
            foreach (UnitEntityData u in party)
            {
                foreach (Kingmaker.UnitLogic.Buffs.Buff bf in u.Buffs.Enumerable.Where(x => IsWeatherBuff(x.Blueprint?.name)).ToList())
                {
                    removed.Add(u.CharacterName + ":" + bf.Blueprint.name);
                    bf.Remove();
                }
            }

            w["buffsRemoved"] = removed;
            yield return Frames(3);
            w["buffsAfter"] = new JArray(party.SelectMany(u => EnvironmentalBuffs(u).Select(n => (object)(u.CharacterName + ":" + (string)n))).ToArray());
        }

        private IEnumerator OpenSurvey(UnitEntityData flyer, UnitEntityData ally)
        {
            yield return EnterOpenArea(flyer, ally, true);
        }

        private static IEnumerator WaitForArea(BlueprintArea area, float timeout, JArray states, Action<bool> done)
        {
            float start = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(1f);
            float ordinarySince = -1f;
            float nextState = 0f;
            while (Time.realtimeSinceStartup - start < timeout)
            {
                float elapsed = Time.realtimeSinceStartup - start;
                if (elapsed >= nextState)
                {
                    nextState = elapsed + 3f;
                    states.Add(new JObject
                    {
                        ["t"] = Math.Round(elapsed, 1), ["area"] = Game.Instance.CurrentlyLoadedArea?.name, ["mode"] = Game.Instance.CurrentMode.ToString(),
                        ["loading"] = LoadingProcess.Instance?.IsLoadingInProcess, ["loadingScreen"] = LoadingProcess.Instance?.IsLoadingScreenActive,
                        ["mainView"] = Game.Instance.Player?.MainCharacter.Value?.View != null, ["paused"] = Game.Instance.IsPaused,
                        ["dialog"] = Game.Instance.DialogController?.Dialog?.name,
                    });
                }

                bool ordinary = Game.Instance.CurrentlyLoadedArea == area && Game.Instance.Player?.MainCharacter.Value?.View != null && LoadingProcess.Instance != null
                    && !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive && Game.Instance.CurrentMode == GameModeType.Default;
                if (!ordinary) ordinarySince = -1f;
                else if (ordinarySince < 0f) ordinarySince = Time.realtimeSinceStartup;
                else if (Time.realtimeSinceStartup - ordinarySince >= 4f)
                {
                    done(true);
                    yield break;
                }

                // Arrival may pause the game (the tutorial encounter does); the harness resumes it.
                if (Game.Instance.IsPaused && (Game.Instance.CurrentMode == GameModeType.Default || Game.Instance.CurrentMode == GameModeType.Pause)) Game.Instance.IsPaused = false;
                yield return null;
            }

            done(false);
        }

        /// <summary>
        /// Searches a grid of spots around the party (one spot per frame) and reports the qualified spot nearest the
        /// party, or the best-measured unqualified one (the fewest problems) when none qualifies.
        /// </summary>
        private IEnumerator FindOpenSpot(Vector3 party, bool indoor, Action<Vector3, OpenAreaRecord, JObject> found)
        {
            List<UnitEntityData> living = LivingUnits();
            List<UnitEntityData> enemies = living.Where(u => u.IsPlayersEnemy).ToList();
            List<UnitEntityData> others = living.Where(u => !u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList();
            OpenAreaRecord bestRecord = null;
            Vector3 bestSpot = party;
            float bestScore = float.MaxValue;
            int steps = Mathf.RoundToInt(SpotSearchRadius / SpotSearchStep);
            int searched = 0;
            for (int i = -steps; i <= steps; i++)
            {
                for (int k = -steps; k <= steps; k++)
                {
                    Vector3 offset = new Vector3(i * SpotSearchStep, 0f, k * SpotSearchStep);
                    if (offset.magnitude > SpotSearchRadius) continue;
                    NNInfo near = ObstacleAnalyzer.GetNearestNode(party + offset);
                    if (near.node == null || !near.node.Walkable) continue;
                    Vector3 spot = near.clampedPosition;
                    OpenAreaRecord record = MeasureFootprint(spot, indoor, enemies, others);
                    // Bystanders are cleared once a spot is chosen (and the spot measured again), so the search ranks
                    // spots without them; enemies still disqualify.
                    int? othersNearby = record.OthersNearby;
                    record.OthersNearby = 0;
                    bool qualified = OpenAreaChecks.Qualified(record);
                    record.OthersNearby = othersNearby;
                    // Qualified spots rank by distance from the party; unqualified ones behind them by how far off they are.
                    float score = qualified ? HorizontalDistance(party, spot) : 1000f + Penalty(record);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestRecord = record;
                        bestSpot = spot;
                    }

                    if (++searched % 4 == 0) yield return null;
                }
            }

            JObject json = bestRecord == null ? null : new JObject
            {
                ["position"] = new JArray(bestSpot.x, bestSpot.y, bestSpot.z), ["fromParty"] = HorizontalDistance(party, bestSpot),
                ["indoor"] = bestRecord.Indoor, ["ordinaryPlay"] = bestRecord.OrdinaryPlay, ["samples"] = bestRecord.Samples, ["expected"] = bestRecord.Expected,
                ["missingGround"] = bestRecord.MissingGround, ["unwalkable"] = bestRecord.Unwalkable, ["groundSpan"] = bestRecord.GroundSpan,
                ["maxNeighbourStep"] = bestRecord.MaxNeighbourStep, ["coreSamples"] = bestRecord.CoreSamples, ["coreUnwalkable"] = bestRecord.CoreUnwalkable,
                ["coreSpan"] = bestRecord.CoreSpan, ["minColumnClearance"] = bestRecord.MinColumnClearance, ["hostilesNearby"] = bestRecord.HostilesNearby,
                ["enemiesInArea"] = enemies.Count, ["othersNearby"] = bestRecord.OthersNearby, ["othersInArea"] = others.Count,
                ["nearbyNames"] = new JArray(living.Where(u => !Game.Instance.Player.Party.Contains(u) && HorizontalDistance(u.Position, bestSpot) <= HostileRadius).Select(u => u.CharacterName).Take(20)), ["disqualification"] = OpenAreaChecks.Disqualification(bestRecord),
            };
            found(bestSpot, bestRecord, json);
        }

        private static List<UnitEntityData> LivingUnits() =>
            Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsInGame && !u.Descriptor.State.IsDead).ToList();

        /// <summary>Puts the cleared bystanders back in play (teardown).</summary>
        private JArray RestoreBystanders()
        {
            var restored = new JArray();
            foreach (UnitEntityData unit in clearedBystanders.Where(u => u != null && !u.Destroyed))
            {
                unit.IsInGame = true;
                restored.Add(unit.CharacterName);
            }

            clearedBystanders.Clear();
            return restored;
        }

        private static float Penalty(OpenAreaRecord r) =>
            (r.Indoor == true ? 100f : 0f) + r.MissingGround * 10f + r.Unwalkable * 2f + r.CoreUnwalkable * 20f + Math.Max(0f, (r.CoreSpan ?? 9f) - OpenAreaChecks.MaxCoreSpan) * 50f + Math.Max(0f, (r.GroundSpan ?? 99f) - OpenAreaChecks.MaxGroundSpan) * 10f
            + Math.Max(0f, (r.MaxNeighbourStep ?? 9f) - OpenAreaChecks.MaxNeighbourStep) * 20f + Math.Max(0f, OpenAreaChecks.MinColumnClearance - (r.MinColumnClearance ?? 0f)) * 2f
            + (r.HostilesNearby ?? 50) * 10f;

        /// <summary>
        /// The footprint at a spot: a circle of samples 2 m apart. Each sample needs ground (the engine's placement mask),
        /// and a walkable navigation point at the sample. Samples over the flyer's column also measure the first non-unit
        /// collider straight up.
        /// </summary>
        private static OpenAreaRecord MeasureFootprint(Vector3 spot, bool indoor, List<UnitEntityData> enemies, List<UnitEntityData> others)
        {
            int n = Mathf.FloorToInt(FootprintRadius / FootprintSpacing);
            var grounds = new Dictionary<(int, int), float>();
            var record = new OpenAreaRecord
            {
                Area = Game.Instance.CurrentlyLoadedArea?.name,
                Indoor = indoor,
                OrdinaryPlay = Game.Instance.CurrentMode == GameModeType.Default,
            };
            float? minClearance = null;
            var coreGrounds = new List<float>();
            for (int x = -n; x <= n; x++)
            {
                for (int z = -n; z <= n; z++)
                {
                    Vector3 offset = new Vector3(x * FootprintSpacing, 0f, z * FootprintSpacing);
                    if (offset.magnitude > FootprintRadius) continue;
                    record.Expected++;
                    Vector3 p = spot + offset;
                    float? ground = Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 12f, NativeProbe.GroundMask) ? hit.point.y : (float?)null;
                    record.Samples++;
                    if (!ground.HasValue)
                    {
                        record.MissingGround++;
                        continue;
                    }

                    grounds[(x, z)] = ground.Value;
                    NNInfo node = ObstacleAnalyzer.GetNearestNode(new Vector3(p.x, ground.Value, p.z));
                    Vector3 c = node.clampedPosition;
                    bool walkable = node.node != null && node.node.Walkable && new Vector2(c.x - p.x, c.z - p.z).magnitude <= 0.3f;
                    if (!walkable) record.Unwalkable++;
                    if (offset.magnitude <= ColumnRadius)
                    {
                        record.CoreSamples++;
                        if (!walkable) record.CoreUnwalkable++;
                        coreGrounds.Add(ground.Value);
                        Vector3 floor = new Vector3(p.x, ground.Value + 0.2f, p.z);
                        float clearance = Physics.RaycastAll(floor, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore)
                            .Where(h => h.collider.GetComponentInParent<UnitEntityView>() == null).Select(h => h.distance + 0.2f).DefaultIfEmpty(60f).Min();
                        minClearance = minClearance.HasValue ? Math.Min(minClearance.Value, clearance) : clearance;
                    }
                }
            }

            if (grounds.Count > 0)
            {
                record.GroundSpan = grounds.Values.Max() - grounds.Values.Min();
                float step = 0f;
                foreach (KeyValuePair<(int, int), float> g in grounds)
                {
                    if (grounds.TryGetValue((g.Key.Item1 + 1, g.Key.Item2), out float right)) step = Math.Max(step, Math.Abs(right - g.Value));
                    if (grounds.TryGetValue((g.Key.Item1, g.Key.Item2 + 1), out float up)) step = Math.Max(step, Math.Abs(up - g.Value));
                }

                record.MaxNeighbourStep = step;
            }

            record.MinColumnClearance = minClearance;
            if (coreGrounds.Count > 0) record.CoreSpan = coreGrounds.Max() - coreGrounds.Min();
            record.HostilesNearby = enemies.Count(u => HorizontalDistance(u.Position, spot) <= HostileRadius);
            record.OthersNearby = others.Count(u => HorizontalDistance(u.Position, spot) <= HostileRadius);
            return record;
        }
    }
}
