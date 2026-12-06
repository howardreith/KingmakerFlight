using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S03-1 native scenario ("s03-source-survey"), read-only: which installed facts could authorize flight. It records
    /// every unit fact (buff, ability, activatable ability, feature) whose name names flight or wings, with its type, GUID,
    /// localized name and description, and a shallow dump of its public fields and components. It also records the
    /// units that carry the native Airborne feature, any ability with Fly in its name, and the flyer's own facts. Nothing
    /// is spawned, granted or changed; names are matched at runtime against the installed game.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private static readonly string[] SourceNameParts = { "Wings", "Fly", "Flight", "Flying", "Airborne", "Levitat", "Overland", "Hover" };
        private static readonly string[] SourceNameExclusions = { "Flytrap", "FlySwatter", "Feather", "Butterfly" };

        private IEnumerator SourceSurvey(UnitEntityData flyer)
        {
            // The party may still be walking just after the fixture loads (run 20261206T181703Z: teardown found the flyer
            // moving, 0.17 m above its surface); the survey changes nothing, so it lets the unit come to rest first.
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var facts = new JArray();
            var airborneUnits = new JArray();
            int scanned = 0, airborneUnitCount = 0;
            BlueprintUnitFact airborne = null;
            List<BlueprintScriptableObject> all = ResourcesLibrary.LibraryObject.GetAllBlueprints().Where(b => b != null).ToList();
            foreach (BlueprintScriptableObject blueprint in all)
            {
                scanned++;
                string name = blueprint.name ?? "";
                if (!(blueprint is BlueprintUnitFact fact)) continue;
                if (!SourceNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                if (SourceNameExclusions.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                if (name == "Airborne") airborne = fact;
                facts.Add(DescribeFact(fact));
            }

            yield return null;
            if (airborne != null)
            {
                foreach (BlueprintUnit unit in all.OfType<BlueprintUnit>())
                {
                    BlueprintUnitFact[] added = SafeAddFacts(unit);
                    if (added == null || !added.Contains(airborne)) continue;
                    airborneUnitCount++;
                    if (airborneUnits.Count < 60) airborneUnits.Add(new JObject { ["name"] = unit.name, ["guid"] = unit.AssetGuid, ["type"] = SafeType(unit) });
                }
            }

            var flyerFacts = new JObject
            {
                ["name"] = flyer.CharacterName,
                ["race"] = flyer.Descriptor.Progression.Race?.name,
                ["classes"] = new JArray(flyer.Descriptor.Progression.Classes.Select(c => c.CharacterClass.name + " " + c.Level)),
                ["features"] = new JArray(flyer.Descriptor.Progression.Features.Enumerable.Select(f => f.Blueprint.name)),
                ["buffs"] = new JArray(flyer.Descriptor.Buffs.Enumerable.Select(b => b.Blueprint.name)),
                ["activatable"] = new JArray(flyer.Descriptor.ActivatableAbilities.Enumerable.Select(a => a.Blueprint.name)),
            };

            var survey = new JObject
            {
                ["blueprintsScanned"] = scanned,
                ["candidateFacts"] = facts,
                ["airborneFeature"] = airborne == null ? null : new JObject { ["name"] = airborne.name, ["guid"] = airborne.AssetGuid },
                ["unitsWithAirborne"] = airborneUnitCount,
                ["unitsWithAirborneSample"] = airborneUnits,
                ["abilitiesNamedFly"] = new JArray(facts.Where(f => (string)f["type"] == nameof(BlueprintAbility) && ((string)f["name"]).IndexOf("Fly", StringComparison.OrdinalIgnoreCase) >= 0).Select(f => f["name"])),
                ["flyer"] = flyerFacts,
            };
            evidence.WriteJson("source-survey.json", survey);
            stages.Add(new JObject { ["label"] = "source-survey", ["counts"] = new JObject { ["scanned"] = scanned, ["facts"] = facts.Count, ["unitsWithAirborne"] = airborneUnitCount } });

            // The product's resolution, cross-checked against this survey's own enumeration: every source the product reports
            // must be a buff the survey found under that GUID with exactly the three vanilla Wings component types.
            bool sourcesReady = product.FlightSourcesReady;
            string[] report = product.FlightSourcesReport() ?? new string[0];
            var reported = new JArray();
            int crossChecked = 0;
            foreach (string line in report)
            {
                string[] parts = line.Split('|');
                string guid = parts.Length > 0 ? parts[0] : null;
                JToken found = facts.FirstOrDefault(f => string.Equals((string)f["guid"], guid, StringComparison.OrdinalIgnoreCase));
                string[] types = found == null ? new string[0] : found["components"].Select(c => (string)c["type"]).OrderBy(t => t, StringComparer.Ordinal).ToArray();
                bool independent = found != null && (string)found["type"] == "BlueprintBuff"
                    && types.SequenceEqual(new[] { "ACBonusAgainstAttacks", "AddConditionImmunity", "BuffDescriptorImmunity" });
                if (independent && parts.Length == 4 && parts[3] == "ok") crossChecked++;
                reported.Add(new JObject
                {
                    ["guid"] = guid, ["name"] = parts.Length > 1 ? parts[1] : null,
                    ["signatures"] = new JArray(parts.Length > 2 && parts[2].Length > 0 ? parts[2].Split(';') : new string[0]),
                    ["verdict"] = parts.Length > 3 ? parts[3] : null, ["surveyType"] = (string)found?["type"], ["surveyComponents"] = new JArray(types),
                    ["independentMatch"] = independent,
                });
            }

            var registry = new JObject { ["ready"] = sourcesReady, ["status"] = product.FlightSourcesStatus, ["flyerActiveSource"] = product.ActiveFlightSource(flyer), ["sources"] = reported, ["crossChecked"] = crossChecked };
            result["sourceSurvey"] = new JObject { ["blueprintsScanned"] = scanned, ["candidateFacts"] = facts.Count, ["registry"] = registry };
            Check("source survey: the installed blueprint library was enumerated", scanned >= 50000, new JObject { ["scanned"] = scanned });
            Check("source survey: candidate flight and wings facts recorded with their components", facts.Count > 0,
                new JObject { ["facts"] = facts.Count, ["names"] = new JArray(facts.Select(f => f["name"])) });
            Check("source survey: the flyer's race, classes, features, buffs and activatable abilities recorded", flyerFacts["race"] != null, flyerFacts);
            Check("source survey: the product resolved every recognized Wings source by identity and exact component graph, each confirmed by the survey's own enumeration",
                sourcesReady && report.Length == 14 && crossChecked == 14, registry);
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
        }

        private static JObject DescribeFact(BlueprintUnitFact fact)
        {
            var json = new JObject
            {
                ["name"] = fact.name,
                ["guid"] = fact.AssetGuid,
                ["type"] = fact.GetType().Name,
                ["displayName"] = SafeText(() => fact.Name),
                ["description"] = SafeText(() => fact.Description),
                ["fields"] = DumpFields(fact, 2),
                ["components"] = new JArray(fact.ComponentsArray.Where(c => c != null).Select(c => new JObject
                {
                    ["type"] = c.GetType().Name,
                    ["fields"] = DumpFields(c, 2),
                })),
            };
            return json;
        }

        private static string SafeText(Func<string> read)
        {
            try { return read(); } catch (Exception exception) { return "read failed: " + exception.GetType().Name; }
        }

        private static BlueprintUnitFact[] SafeAddFacts(BlueprintUnit unit)
        {
            try { return unit.AddFacts; } catch (Exception) { return null; }
        }

        private static string SafeType(BlueprintUnit unit)
        {
            try { return unit.Type?.name; } catch (Exception) { return null; }
        }

        /// <summary>Public instance fields of an object, shallow: values, enums, blueprint references by name and GUID.</summary>
        private static JObject DumpFields(object target, int depth)
        {
            var json = new JObject();
            if (target == null) return json;
            foreach (FieldInfo field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.DeclaringType == typeof(BlueprintScriptableObject) || field.Name == "name") continue;
                object value;
                try { value = field.GetValue(target); } catch (Exception exception) { json[field.Name] = "read failed: " + exception.GetType().Name; continue; }
                json[field.Name] = DumpValue(value, depth);
            }

            return json;
        }

        private static JToken DumpValue(object value, int depth)
        {
            if (value == null) return JValue.CreateNull();
            Type type = value.GetType();
            if (value is string s) return s;
            if (type.IsPrimitive || value is decimal) return JToken.FromObject(value);
            if (type.IsEnum) return value.ToString();
            if (value is BlueprintScriptableObject blueprint) return new JObject { ["blueprint"] = blueprint.name, ["guid"] = blueprint.AssetGuid, ["type"] = type.Name };
            if (value is UnityEngine.Object unityObject) return type.Name + ":" + unityObject.name;
            if (type.Name == "LocalizedString") return SafeText(value.ToString);
            if (value is IEnumerable sequence)
            {
                var array = new JArray();
                foreach (object item in sequence)
                {
                    if (array.Count >= 16) { array.Add("..."); break; }
                    array.Add(DumpValue(item, depth - 1));
                }

                return array;
            }

            if (depth <= 0) return type.Name;
            JObject nested = DumpFields(value, depth - 1);
            nested["$type"] = type.Name;
            return nested;
        }
    }
}
