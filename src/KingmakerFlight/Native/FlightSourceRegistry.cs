using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Resolves the recognized flight sources (<see cref="FlightSources"/>) against the installed blueprint library. Nothing
    /// is cached as authority: every readiness query re-resolves all 14 sources (GUID → the library's current object, the
    /// expected buff name, the exact Wings graph with the exact vanilla component types), so a lookup that failed once is
    /// retried and a blueprint changed later stops counting. A unit's active source is a buff on it whose blueprint is, at
    /// that moment, the library's object for a recognized GUID (reference identity), with the exact graph, active and not
    /// suppressed. Partial resolution is explicit: a source that does not match is never recognized, and readiness needs
    /// all 14.
    /// </summary>
    internal static class FlightSourceRegistry
    {
        public static bool Ready { get; private set; }

        public static string Status { get; private set; } = "not resolved yet";

        /// <summary>One line per recognized source from the last resolution: "guid|name|signatures(;)|verdict".</summary>
        public static string[] Report { get; private set; } = new string[0];

        /// <summary>Re-resolves every recognized source; true when all of them matched exactly now.</summary>
        public static bool Resolve()
        {
            if (ResourcesLibrary.LibraryObject == null)
            {
                Ready = false;
                Status = "not resolved yet: the blueprint library is not loaded";
                return false;
            }

            var problems = new List<string>();
            var report = new List<string>();
            foreach (FlightSource source in FlightSources.Supported)
            {
                string problem;
                List<string> signatures = null;
                string name = null;
                try
                {
                    BlueprintScriptableObject blueprint = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                    name = blueprint?.name;
                    var buff = blueprint as BlueprintBuff;
                    signatures = buff == null ? null : Signatures(buff);
                    problem = FlightSources.Mismatch(source, name, blueprint?.GetType().Name, signatures);
                }
                catch (Exception exception)
                {
                    problem = source.BuffName + ": " + exception.GetType().Name + ": " + exception.Message;
                }

                report.Add(source.BuffGuid + "|" + (name ?? "") + "|" + (signatures == null ? "" : string.Join(";", signatures.ToArray())) + "|" + (problem ?? "ok"));
                if (problem != null) problems.Add(problem);
            }

            // Published only after the whole pass.
            Report = report.ToArray();
            Ready = problems.Count == 0;
            Status = Ready ? "resolved " + report.Count + " Wings sources by identity and exact graph" : "not ready: " + string.Join("; ", problems.ToArray());
            return Ready;
        }

        /// <summary>The unit's active, unsuppressed recognized source buff, checked against the library now, or null.</summary>
        public static Buff ActiveSource(UnitEntityData unit)
        {
            if (unit == null || ResourcesLibrary.LibraryObject == null) return null;
            foreach (Buff buff in unit.Descriptor.Buffs.Enumerable)
            {
                BlueprintBuff blueprint = buff?.Blueprint;
                FlightSource source = FlightSources.ByBuffGuid(blueprint?.AssetGuid);
                if (source == null || !buff.Active || buff.IsSuppressed) continue;
                if (!ReferenceEquals(ResourcesLibrary.TryGetBlueprint(source.BuffGuid), blueprint)) continue; // a copy under the GUID
                if (FlightSources.Mismatch(source, blueprint.name, blueprint.GetType().Name, Signatures(blueprint)) != null) continue;
                return buff;
            }

            return null;
        }

        /// <summary>
        /// One signature per component, in the form <see cref="FlightSources.WingsGraph"/> lists. The three vanilla
        /// components count only with their exact runtime type: a subclass (which could override their behaviour) or any
        /// other component yields its own full type name, which no graph accepts.
        /// </summary>
        internal static List<string> Signatures(BlueprintUnitFact fact)
        {
            var list = new List<string>();
            foreach (BlueprintComponent component in fact.ComponentsArray)
            {
                if (component == null)
                {
                    list.Add("null");
                    continue;
                }

                Type type = component.GetType();
                if (type == typeof(ACBonusAgainstAttacks))
                {
                    var ac = (ACBonusAgainstAttacks)component;
                    list.Add("ACBonusAgainstAttacks:" + ac.Descriptor + ":" + (ac.ArmorClassBonus >= 0 ? "+" : "") + ac.ArmorClassBonus
                        + ":" + (ac.AgainstMeleeOnly && !ac.AgainstRangedOnly ? "melee-only" : ac.AgainstRangedOnly ? "ranged" : "any")
                        + ":" + (ac.Value == null ? "value-null" : "value-" + ac.Value.ValueType.ToString().ToLowerInvariant() + "-" + ac.Value.Value)
                        + ":" + (ac.NotTouch ? "not-touch" : "touch-allowed") + ":" + (ac.OnlyAttacksOfOpportunity ? "aoo-only" : "all-attacks")
                        + ":" + (ac.CheckArmorCategory ? "armor-check" : "no-armor-check") + ":" + (ac.NoShield ? "no-shield" : "shield-allowed"));
                }
                else if (type == typeof(AddConditionImmunity))
                {
                    list.Add("AddConditionImmunity:" + ((AddConditionImmunity)component).Condition);
                }
                else if (type == typeof(BuffDescriptorImmunity))
                {
                    var descriptor = (BuffDescriptorImmunity)component;
                    list.Add("BuffDescriptorImmunity:" + descriptor.Descriptor.Value + ":" + (descriptor.CheckFact ? "fact-check" : "no-fact-check")
                        + ":" + (descriptor.IgnoreFeature == null ? "no-ignore-feature" : "ignore-feature"));
                }
                else
                {
                    list.Add(type.FullName);
                }
            }

            return list;
        }
    }
}
