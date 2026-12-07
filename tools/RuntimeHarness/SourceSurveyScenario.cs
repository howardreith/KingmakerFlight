using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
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
            int scanned = 0, airborneUnitCount = 0, addFactsReadFailures = 0;
            var airborneFacts = new List<BlueprintFeature>();
            var ruledOutFound = new List<string>();
            int toggleReadFailures = 0;
            var togglesByBuff = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var abilitiesNamedFly = new List<string>();
            var unreadableUnits = new List<string>();
            // The product's resolution is read in the same frame as this survey's own scan, so both observe the same objects;
            // every object carrying a reported GUID is kept, to reject a GUID held by more than one object.
            bool sourcesReady = product.FlightSourcesReady;
            string[] report = product.FlightSourcesReport() ?? new string[0];
            var reportedGuids = new HashSet<string>(report.Select(l => l.Split('|')[0]), StringComparer.OrdinalIgnoreCase);
            var byGuid = new Dictionary<string, List<BlueprintScriptableObject>>(StringComparer.OrdinalIgnoreCase);
            List<BlueprintScriptableObject> all = ResourcesLibrary.LibraryObject.GetAllBlueprints().Where(b => b != null).ToList();
            foreach (BlueprintScriptableObject blueprint in all)
            {
                scanned++;
                string assetGuid = blueprint.AssetGuid;
                if (assetGuid != null && reportedGuids.Contains(assetGuid))
                {
                    if (!byGuid.TryGetValue(assetGuid, out List<BlueprintScriptableObject> holders)) byGuid[assetGuid] = holders = new List<BlueprintScriptableObject>();
                    holders.Add(blueprint);
                }

                string name = blueprint.name ?? "";
                // Every ability with Fly in its name, before the candidate filters (the published inventory).
                if (blueprint is BlueprintAbility && name.IndexOf("Fly", StringComparison.OrdinalIgnoreCase) >= 0) abilitiesNamedFly.Add(name);
                // Every blueprint whose name is exactly one the ledger rules out (any type).
                if (RuledOutNames.Contains(name)) ruledOutFound.Add(name + " (" + blueprint.GetType().Name + ")");
                // Every activatable ability, by the buff it applies (to verify the toggles, and that none toggles the mutagen).
                if (blueprint is Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility toggleAbility)
                {
                    string applied;
                    try { applied = toggleAbility.Buff?.AssetGuid; }
                    catch (Exception) { toggleReadFailures++; applied = null; } // unknown target: the scan is incomplete, not "no link"
                    if (applied != null && reportedGuids.Contains(applied)) { if (!togglesByBuff.TryGetValue(applied, out List<string> list)) togglesByBuff[applied] = list = new List<string>(); list.Add(toggleAbility.AssetGuid); }
                }
                if (assetGuid != null && string.Equals(assetGuid, AirborneGuid, StringComparison.OrdinalIgnoreCase)) airborneFacts.Add(blueprint as BlueprintFeature);
                if (!(blueprint is BlueprintUnitFact fact)) continue;
                if (!SourceNameParts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                if (SourceNameExclusions.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                facts.Add(DescribeFact(fact));
            }

            // Identity and fields of each reported source, from this survey's own enumeration, taken in the same frame.
            var canonical = new Dictionary<string, BlueprintScriptableObject>(StringComparer.OrdinalIgnoreCase);
            foreach (string guid in reportedGuids)
            {
                List<BlueprintScriptableObject> holders = byGuid.TryGetValue(guid, out List<BlueprintScriptableObject> h) ? h : new List<BlueprintScriptableObject>();
                if (holders.Count == 1 && ReferenceEquals(holders[0], ResourcesLibrary.TryGetBlueprint(guid))) canonical[guid] = holders[0];
            }

            var ownFacts = canonical.ToDictionary(p => p.Key, p => p.Value is BlueprintUnitFact f ? DescribeFact(f) : null, StringComparer.OrdinalIgnoreCase);
            yield return null;
            // Only the pinned Airborne feature (by GUID, a BlueprintFeature named Airborne, exactly one object) is counted;
            // units whose AddFacts cannot be read are listed and mark the count incomplete.
            BlueprintUnitFact airborne = airborneFacts.Count == 1 && airborneFacts[0] != null && airborneFacts[0].name == "Airborne" ? airborneFacts[0] : null;
            if (airborne != null)
            {
                foreach (BlueprintUnit unit in all.OfType<BlueprintUnit>())
                {
                    BlueprintUnitFact[] added = SafeAddFacts(unit);
                    if (added == null) { addFactsReadFailures++; if (unreadableUnits.Count < 60) unreadableUnits.Add(unit.AssetGuid); continue; }
                    if (!added.Contains(airborne)) continue;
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
                ["airborneObjectsWithGuid"] = airborneFacts.Count,
                ["unitsWithAirborne"] = airborneUnitCount, // units whose own AddFacts grant it directly
                ["unitsWithAirborneComplete"] = airborne != null && addFactsReadFailures == 0,
                ["unitAddFactsReadFailures"] = addFactsReadFailures,
                ["unitsWithUnreadableAddFacts"] = new JArray(unreadableUnits),
                ["unitsWithAirborneSample"] = airborneUnits,
                ["abilitiesNamedFly"] = new JArray(abilitiesNamedFly), // from every ability, before the candidate filters
                ["flyer"] = flyerFacts,
            };
            evidence.WriteJson("source-survey.json", survey);
            stages.Add(new JObject { ["label"] = "source-survey", ["counts"] = new JObject { ["scanned"] = scanned, ["facts"] = facts.Count, ["unitsWithAirborne"] = airborneUnitCount } });

            // The product's resolution, cross-checked against this survey's own enumeration: every source the product reports
            // must be a buff the survey found under that GUID whose own dumped fields give the same signatures.
            var reported = new JArray();
            int crossChecked = 0;
            // The product's declared toggle for each source: "buffGuid|abilityGuid".
            var toggles = (product.FlightSourceToggles() ?? new string[0]).Select(t => t.Split('|')).Where(t => t.Length == 2)
                .GroupBy(t => t[0], StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First()[1], StringComparer.OrdinalIgnoreCase);
            foreach (string line in report)
            {
                string[] parts = line.Split('|');
                string guid = parts.Length > 0 ? parts[0] : null;
                // The one object carrying this GUID, and the library's canonical object for it by reference; else no confirmation.
                JToken found = guid != null && ownFacts.TryGetValue(guid, out JObject own) ? own : null;
                int holdersOfGuid = guid != null && byGuid.TryGetValue(guid, out List<BlueprintScriptableObject> held) ? held.Count : 0;
                string[] types = found == null ? new string[0] : found["components"].Select(c => (string)c["type"]).OrderBy(t => t, StringComparer.Ordinal).ToArray();
                string[] productSignatures = parts.Length > 2 && parts[2].Length > 0 ? parts[2].Split(';') : new string[0];
                string[] ownSignatures = found == null ? new string[0] : found["components"].Select(IndependentSignature).ToArray();
                bool independent = found != null && (string)found["type"] == "BlueprintBuff" && (bool?)found["exactBuffType"] == true
                    && ownSignatures.OrderBy(t => t, StringComparer.Ordinal).SequenceEqual(productSignatures.OrderBy(t => t, StringComparer.Ordinal));
                if (independent && parts.Length == 4 && parts[3] == "ok") crossChecked++;
                reported.Add(new JObject
                {
                    ["guid"] = guid, ["name"] = parts.Length > 1 ? parts[1] : null,
                    ["signatures"] = new JArray(parts.Length > 2 && parts[2].Length > 0 ? parts[2].Split(';') : new string[0]),
                    ["verdict"] = parts.Length > 3 ? parts[3] : null, ["surveyType"] = (string)found?["type"], ["surveyComponents"] = new JArray(types),
                    ["surveyExactType"] = (bool?)found?["exactBuffType"] == true, ["surveyTypeFullName"] = (string)found?["typeFullName"],
                    ["toggle"] = ToggleObservation(guid, toggles),
                    ["toggleAbility"] = ToggleIdentity(guid, toggles),
                    ["abilitiesApplyingBuff"] = guid != null && togglesByBuff.TryGetValue(guid, out List<string> applying) ? applying.Count : 0,
                    ["independentSignatures"] = new JArray(ownSignatures),
                    ["objectsWithGuid"] = holdersOfGuid, ["canonicalObject"] = found != null, ["surveyName"] = (string)found?["name"],
                    ["independentMatch"] = independent,
                });
            }

            var registry = new JObject { ["ready"] = sourcesReady, ["status"] = product.FlightSourcesStatus, ["flyerActiveSource"] = product.ActiveFlightSourceObservation(flyer), ["sources"] = reported, ["crossChecked"] = crossChecked };
            result["sourceSurvey"] = new JObject
            {
                ["blueprintsScanned"] = scanned, ["candidateFacts"] = facts.Count, ["candidateNames"] = new JArray(facts.Select(f => f["name"])),
                ["candidateRows"] = new JArray(facts.Select(f => new JObject { ["name"] = f["name"], ["guid"] = f["guid"], ["type"] = f["type"] })),
                ["candidateDetails"] = facts, // the full fields and components the ledger cites, in the receipt the verdict checks
                ["ruledOutNamesFound"] = new JArray(ruledOutFound),
                ["toggleScanReadFailures"] = toggleReadFailures,
                ["flyer"] = flyerFacts, ["registry"] = registry,
                ["airborne"] = new JObject { ["guid"] = airborne?.AssetGuid, ["units"] = airborneUnitCount, ["complete"] = airborne != null && addFactsReadFailures == 0 },
                ["abilitiesNamedFly"] = new JArray(abilitiesNamedFly),
            };
            Check("source survey: the installed blueprint library was enumerated", scanned >= 50000, new JObject { ["scanned"] = scanned });
            Check("source survey: candidate flight and wings facts recorded with their components", facts.Count > 0,
                new JObject { ["facts"] = facts.Count, ["names"] = new JArray(facts.Select(f => f["name"])) });
            Check("source survey: the flyer's race, classes, features, buffs and activatable abilities recorded", !string.IsNullOrEmpty((string)flyerFacts["race"]), flyerFacts);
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
                ["typeFullName"] = fact.GetType().FullName + ", " + fact.GetType().Assembly.GetName().Name,
                ["exactBuffType"] = fact.GetType() == typeof(BlueprintBuff), // not a subclass that shares the short name
                ["displayName"] = SafeText(() => fact.Name),
                ["description"] = SafeText(() => fact.Description),
                ["fields"] = DumpFields(fact, 2),
                // Every component slot, a null one included (as "null", which no graph accepts).
                ["components"] = new JArray(fact.ComponentsArray.Select(c => c == null ? new JObject { ["type"] = "null", ["fields"] = new JObject() } : new JObject
                {
                    ["type"] = c.GetType().Name,
                    ["exactVanillaType"] = VanillaComponentTypes.Contains(c.GetType()), // not a same-named component from elsewhere
                    ["fields"] = DumpFields(c, 2),
                })),
            };
            return json;
        }

        /// <summary>
        /// The survey's own signature of one dumped component, in the product's format (Native.FlightSourceRegistry), built
        /// only from the fields this survey read: the runner compares it with the expected Wings graph independently.
        /// </summary>
        private static string IndependentSignature(JToken component)
        {
            string type = (string)component["type"];
            JToken f = component["fields"];
            // Every field the signature reads must have been dumped with its expected JSON type (IgnoreFeature an explicit
            // null or a blueprint); otherwise the signature names the gap and matches no graph.
            if ((type == "ACBonusAgainstAttacks" || type == "AddConditionImmunity" || type == "BuffDescriptorImmunity") && (bool?)component["exactVanillaType"] != true)
                return type + ":not-the-game's-type";
            string missing = MissingField(type, f);
            if (missing != null) return type + ":unobserved-" + missing;
            switch (type)
            {
                case "ACBonusAgainstAttacks":
                    int bonus = (int?)f["ArmorClassBonus"] ?? int.MinValue;
                    bool melee = (bool?)f["AgainstMeleeOnly"] == true, ranged = (bool?)f["AgainstRangedOnly"] == true;
                    JToken value = f["Value"];
                    return "ACBonusAgainstAttacks:" + (string)f["Descriptor"] + ":" + (bonus >= 0 ? "+" : "") + bonus
                        + ":" + (melee && !ranged ? "melee-only" : ranged ? "ranged" : "any")
                        + ":" + (value == null || value.Type == JTokenType.Null ? "value-null" : "value-" + ((string)value["ValueType"] ?? "").ToLowerInvariant() + "-" + (string)value["Value"])
                        + ":" + ((bool?)f["NotTouch"] == true ? "not-touch" : "touch-allowed") + ":" + ((bool?)f["OnlyAttacksOfOpportunity"] == true ? "aoo-only" : "all-attacks")
                        + ":" + ((bool?)f["CheckArmorCategory"] == true ? "armor-check" : "no-armor-check") + ":" + ((bool?)f["NoShield"] == true ? "no-shield" : "shield-allowed");
                case "AddConditionImmunity":
                    return "AddConditionImmunity:" + (string)f["Condition"];
                case "BuffDescriptorImmunity":
                    return "BuffDescriptorImmunity:" + (string)f["Descriptor"] + ":" + ((bool?)f["CheckFact"] == true ? "fact-check" : "no-fact-check")
                        + ":" + (f["IgnoreFeature"] == null || f["IgnoreFeature"].Type == JTokenType.Null ? "no-ignore-feature" : "ignore-feature");
                default:
                    return type;
            }
        }

        /// <summary>The game's own component types the Wings graph names (exact runtime types, not short names).</summary>
        private static readonly HashSet<Type> VanillaComponentTypes = new HashSet<Type>
        {
            typeof(Kingmaker.Designers.Mechanics.Facts.ACBonusAgainstAttacks), typeof(Kingmaker.UnitLogic.FactLogic.AddConditionImmunity),
            typeof(Kingmaker.UnitLogic.FactLogic.BuffDescriptorImmunity),
        };

        /// <summary>
        /// The declared toggle of one source, verified independently: "none" when the product declares no toggle; "ok" when
        /// the declared ability is the library's activatable ability under that GUID and applies exactly the canonical buff
        /// of this row; otherwise what differs.
        /// </summary>
        private static string ToggleObservation(string buffGuid, Dictionary<string, string> toggles)
        {
            if (buffGuid == null || !toggles.TryGetValue(buffGuid, out string abilityGuid)) return "not declared";
            if (abilityGuid.Length == 0) return "none";
            try
            {
                var ability = ResourcesLibrary.TryGetBlueprint(abilityGuid) as Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility;
                if (ability == null) return "no activatable ability under " + abilityGuid;
                if (!string.Equals(ability.AssetGuid, abilityGuid, StringComparison.OrdinalIgnoreCase)) return "the library holds " + ability.AssetGuid;
                BlueprintScriptableObject buff = ResourcesLibrary.TryGetBlueprint(buffGuid);
                return buff != null && ReferenceEquals(ability.Buff, buff) ? "ok" : "applies " + (ability.Buff?.name ?? "nothing");
            }
            catch (Exception exception)
            {
                return "read failed: " + exception.GetType().Name;
            }
        }

        /// <summary>The exact blueprint names the source ledger says do not exist.</summary>
        private static readonly HashSet<string> RuledOutNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Fly", "Flight", "Flying", "Levitate", "Overland", "Hover" };

        /// <summary>The declared toggle as observed in the library: its own GUID, internal name and the buff it applies.</summary>
        private static JObject ToggleIdentity(string buffGuid, Dictionary<string, string> toggles)
        {
            if (buffGuid == null || !toggles.TryGetValue(buffGuid, out string abilityGuid) || abilityGuid.Length == 0) return null;
            try
            {
                var ability = ResourcesLibrary.TryGetBlueprint(abilityGuid) as Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility;
                return ability == null ? null : new JObject { ["guid"] = ability.AssetGuid, ["name"] = ability.name, ["applies"] = ability.Buff?.AssetGuid };
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The Airborne feature the source ledger names (pinned by GUID).</summary>
        private const string AirborneGuid = "70cffb448c132fa409e49156d013b175";

        private static string MissingField(string type, JToken f)
        {
            if (!(f is JObject fields)) return "fields";
            string[][] required;
            switch (type)
            {
                case "ACBonusAgainstAttacks":
                    required = new[]
                    {
                        new[] { "ArmorClassBonus", "Integer" }, new[] { "AgainstMeleeOnly", "Boolean" }, new[] { "AgainstRangedOnly", "Boolean" },
                        new[] { "Descriptor", "String" }, new[] { "Value", "ObjectOrNull" }, new[] { "NotTouch", "Boolean" },
                        new[] { "OnlyAttacksOfOpportunity", "Boolean" }, new[] { "CheckArmorCategory", "Boolean" }, new[] { "NoShield", "Boolean" },
                    };
                    break;
                case "AddConditionImmunity":
                    required = new[] { new[] { "Condition", "String" } };
                    break;
                case "BuffDescriptorImmunity":
                    required = new[] { new[] { "Descriptor", "String" }, new[] { "CheckFact", "Boolean" }, new[] { "IgnoreFeature", "ObjectOrNull" } };
                    break;
                default:
                    return null;
            }

            foreach (string[] field in required)
            {
                if (!fields.TryGetValue(field[0], out JToken token)) return field[0];
                bool ok = field[1] == "ObjectOrNull" ? token.Type == JTokenType.Object || token.Type == JTokenType.Null : token.Type.ToString() == field[1];
                if (!ok) return field[0];
            }

            if (type == "ACBonusAgainstAttacks" && fields["Value"].Type == JTokenType.Object
                && !(fields["Value"]["ValueType"]?.Type == JTokenType.String && fields["Value"]["Value"]?.Type == JTokenType.Integer)) return "Value";
            return null;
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
            if (type.Name == "SpellDescriptorWrapper") return SafeText(() => type.GetProperty("Value")?.GetValue(value, null)?.ToString()); // the flags, not the wrapper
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
