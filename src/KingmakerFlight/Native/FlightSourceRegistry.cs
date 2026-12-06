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
    /// Resolves the recognized flight sources (<see cref="FlightSources"/>) against the installed blueprint library, once,
    /// on first use (the library is not loaded when the mod loads). Each source must resolve by GUID to a buff of the
    /// expected name whose component graph is exactly the Wings graph; a source that does not is not recognized, and the
    /// registry is ready only if every source resolved exactly. A unit's active source is a buff on it whose blueprint is
    /// one of the resolved canonical objects (reference identity), active and not suppressed.
    /// </summary>
    internal static class FlightSourceRegistry
    {
        private static readonly Dictionary<BlueprintBuff, FlightSource> resolved = new Dictionary<BlueprintBuff, FlightSource>();
        private static bool attempted;

        public static bool Ready { get; private set; }

        public static string Status { get; private set; } = "not resolved yet";

        /// <summary>Resolves the sources if not done yet; true when every recognized source resolved exactly.</summary>
        public static bool Resolve()
        {
            if (attempted) return Ready;
            if (ResourcesLibrary.LibraryObject == null) return false; // the library is not loaded yet: try again later
            attempted = true;
            var problems = new List<string>();
            foreach (FlightSource source in FlightSources.Supported)
            {
                string problem;
                try
                {
                    BlueprintScriptableObject blueprint = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                    var buff = blueprint as BlueprintBuff;
                    problem = FlightSources.Mismatch(source, blueprint?.name, blueprint?.GetType().Name, buff == null ? null : Signatures(buff));
                    if (problem == null) resolved[buff] = source;
                }
                catch (Exception exception)
                {
                    problem = source.BuffName + ": " + exception.GetType().Name + ": " + exception.Message;
                }

                if (problem != null) problems.Add(problem);
            }

            Ready = problems.Count == 0;
            Status = Ready ? "resolved " + resolved.Count + " Wings sources by identity and exact graph" : "not ready: " + string.Join("; ", problems);
            return Ready;
        }

        /// <summary>The unit's active, unsuppressed recognized source buff, or null.</summary>
        public static Buff ActiveSource(UnitEntityData unit)
        {
            if (unit == null || !Resolve() && resolved.Count == 0) return null;
            foreach (Buff buff in unit.Descriptor.Buffs.Enumerable)
            {
                if (buff?.Blueprint != null && resolved.ContainsKey(buff.Blueprint) && buff.Active && !buff.IsSuppressed) return buff;
            }

            return null;
        }

        public static FlightSource Describe(BlueprintBuff blueprint) => blueprint != null && resolved.TryGetValue(blueprint, out FlightSource source) ? source : null;

        /// <summary>One signature per component, in the form <see cref="FlightSources.WingsGraph"/> lists.</summary>
        internal static List<string> Signatures(BlueprintUnitFact fact)
        {
            var list = new List<string>();
            foreach (BlueprintComponent component in fact.ComponentsArray)
            {
                switch (component)
                {
                    case null:
                        list.Add("null");
                        break;
                    case ACBonusAgainstAttacks ac:
                        list.Add("ACBonusAgainstAttacks:" + ac.Descriptor + ":" + (ac.ArmorClassBonus >= 0 ? "+" : "") + ac.ArmorClassBonus
                            + ":" + (ac.AgainstMeleeOnly && !ac.AgainstRangedOnly ? "melee-only" : ac.AgainstRangedOnly ? "ranged" : "any")
                            + ":" + (ac.Value == null ? "value-null" : "value-" + ac.Value.ValueType.ToString().ToLowerInvariant() + "-" + ac.Value.Value)
                            + ":" + (ac.NotTouch ? "not-touch" : "touch-allowed") + ":" + (ac.OnlyAttacksOfOpportunity ? "aoo-only" : "all-attacks")
                            + ":" + (ac.CheckArmorCategory ? "armor-check" : "no-armor-check") + ":" + (ac.NoShield ? "no-shield" : "shield-allowed"));
                        break;
                    case AddConditionImmunity immunity:
                        list.Add("AddConditionImmunity:" + immunity.Condition);
                        break;
                    case BuffDescriptorImmunity descriptor:
                        list.Add("BuffDescriptorImmunity:" + descriptor.Descriptor.Value + ":" + (descriptor.CheckFact ? "fact-check" : "no-fact-check")
                            + ":" + (descriptor.IgnoreFeature == null ? "no-ignore-feature" : "ignore-feature"));
                        break;
                    default:
                        list.Add(component.GetType().Name);
                        break;
                }
            }

            return list;
        }
    }
}
