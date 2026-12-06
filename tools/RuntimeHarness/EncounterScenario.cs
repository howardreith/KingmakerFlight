using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S02 native scenarios (the first tactical flight encounter). "s02-survey" is read-only: it records what the
    /// encounter needs from the installed game before anything is spawned or changed. That covers the loaded area and
    /// how open it is around the party, the turn-based setting, the party's melee/ranged weapons and speeds, and the
    /// blueprint identities of candidate enemies (kobold melee and ranged) and ground-hazard area effects (Grease, Web,
    /// Entangle and similar). Names are matched at runtime; nothing is assumed from outside the installed game.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static readonly string[] HazardNameParts = { "Grease", "Web", "Entangle", "SpikeGrowth", "SpikeStones", "Caltrops", "ObsidianFlow", "Pit", "Tar", "Slick" };
        private static readonly string[] EnemyNameParts = { "Kobold" };

        private IEnumerator Survey(UnitEntityData flyer, UnitEntityData ally)
        {
            var survey = new JObject();
            BlueprintArea area = Game.Instance.CurrentlyLoadedArea;
            survey["area"] = area == null ? null : new JObject
            {
                ["name"] = area.name,
                ["guid"] = area.AssetGuid,
                ["isIndoor"] = area.IsIndoor,
            };
            survey["openness"] = Openness(flyer.Position, 5, 2f);
            bool? turnBased = null;
            try { turnBased = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue; } catch (Exception exception) { survey["turnBasedReadError"] = exception.Message; }
            survey["turnBasedSetting"] = turnBased;
            survey["party"] = new JArray(Game.Instance.Player.Party.Where(u => u.View != null).Select(u => new JObject
            {
                ["name"] = u.CharacterName,
                ["id"] = u.UniqueId,
                ["speedMps"] = u.CurrentSpeedMps,
                ["corpulence"] = u.View.Corpulence,
                ["primaryWeapon"] = u.Body.PrimaryHand.MaybeWeapon?.Blueprint.name,
                ["primaryRanged"] = u.Body.PrimaryHand.MaybeWeapon?.Blueprint.IsRanged,
                ["threatHand"] = u.GetThreatHand() != null,
            }));
            yield return null;

            var enemies = new JArray();
            var hazards = new JArray();
            var outdoorEntries = new JArray();
            foreach (BlueprintScriptableObject blueprint in ResourcesLibrary.LibraryObject.GetAllBlueprints())
            {
                if (blueprint == null) continue;
                string name = blueprint.name ?? "";
                if (blueprint is BlueprintUnit unit && EnemyNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    enemies.Add(new JObject
                    {
                        ["name"] = name,
                        ["guid"] = unit.AssetGuid,
                        ["cr"] = SafeCr(unit),
                        ["faction"] = unit.Faction?.name,
                    });
                }
                else if (blueprint is BlueprintAbilityAreaEffect effect && HazardNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    hazards.Add(new JObject
                    {
                        ["name"] = name,
                        ["guid"] = effect.AssetGuid,
                        ["shape"] = effect.Shape.ToString(),
                        ["sizeMeters"] = effect.Size.Meters,
                        ["affectEnemies"] = effect.AffectEnemies,
                        ["components"] = new JArray(effect.ComponentsArray.Where(c => c != null).Select(c => c.GetType().Name)),
                    });
                }
                else if (blueprint is BlueprintAreaEnterPoint entry && entry.Area != null && !entry.Area.IsIndoor && outdoorEntries.Count < 80)
                {
                    outdoorEntries.Add(new JObject { ["name"] = name, ["guid"] = entry.AssetGuid, ["area"] = entry.Area.name });
                }
            }

            survey["enemyCandidates"] = enemies;
            survey["hazardCandidates"] = hazards;
            survey["outdoorEnterPoints"] = outdoorEntries;
            evidence.WriteJson("survey.json", survey);
            stages.Add(new JObject { ["label"] = "survey", ["survey"] = survey });

            Check("survey: area recorded", area != null, survey["area"]);
            Check("survey: turn-based setting readable", turnBased.HasValue, survey["turnBasedSetting"]);
            Check("survey: kobold melee and ranged candidates found",
                enemies.Any(e => ((string)e["name"]).IndexOf("Melee", StringComparison.OrdinalIgnoreCase) >= 0)
                && enemies.Any(e => ((string)e["name"]).IndexOf("Ranged", StringComparison.OrdinalIgnoreCase) >= 0), new JObject { ["count"] = enemies.Count });
            Check("survey: a cylinder ground-hazard area candidate found",
                hazards.Any(h => (string)h["shape"] == "Cylinder"), new JObject { ["count"] = hazards.Count });
            yield return Seconds(0.5f);
        }

        private static int? SafeCr(BlueprintUnit unit)
        {
            try { return unit.CR; } catch (Exception) { return null; }
        }

        /// <summary>
        /// How open the ground is around a point: a (2n+1)² grid at the given spacing, each sample the ground height
        /// (engine placement mask) and the first non-unit collider straight up.
        /// </summary>
        private static JObject Openness(Vector3 centre, int n, float spacing)
        {
            var samples = new List<JObject>();
            float? minClearance = null, minGround = null, maxGround = null;
            int missingGround = 0;
            for (int x = -n; x <= n; x++)
            {
                for (int z = -n; z <= n; z++)
                {
                    Vector3 p = centre + new Vector3(x * spacing, 0f, z * spacing);
                    float? ground = NativeProbe.GroundBelow(p);
                    if (!ground.HasValue)
                    {
                        missingGround++;
                        continue;
                    }

                    Vector3 floor = new Vector3(p.x, ground.Value + 0.2f, p.z);
                    RaycastHit[] hits = Physics.RaycastAll(floor, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore);
                    float? clearance = hits.Where(h => h.collider.GetComponentInParent<Kingmaker.View.UnitEntityView>() == null).Select(h => (float?)(h.distance + 0.2f)).OrderBy(d => d).FirstOrDefault();
                    float c = clearance ?? 60f;
                    minClearance = minClearance.HasValue ? Math.Min(minClearance.Value, c) : c;
                    minGround = minGround.HasValue ? Math.Min(minGround.Value, ground.Value) : ground.Value;
                    maxGround = maxGround.HasValue ? Math.Max(maxGround.Value, ground.Value) : ground.Value;
                }
            }

            return new JObject
            {
                ["gridHalfCells"] = n,
                ["spacingMeters"] = spacing,
                ["samplesWithoutGround"] = missingGround,
                ["minOverheadClearanceMeters"] = minClearance,
                ["groundMin"] = minGround,
                ["groundMax"] = maxGround,
            };
        }
    }
}
