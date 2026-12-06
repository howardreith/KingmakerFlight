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

        private static string[] report = new string[0];

        /// <summary>One line per recognized source from the last resolution: "guid|name|signatures(;)|verdict" (a copy).</summary>
        public static string[] Report => (string[])report.Clone();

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
                    problem = Identify(source, blueprint, signatures);
                }
                catch (Exception exception)
                {
                    problem = source.BuffName + ": " + exception.GetType().Name + ": " + exception.Message;
                }

                report.Add(source.BuffGuid + "|" + (name ?? "") + "|" + (signatures == null ? "" : string.Join(";", signatures.ToArray())) + "|" + (problem ?? "ok"));
                if (problem != null) problems.Add(problem);
            }

            // Published only after the whole pass.
            FlightSourceRegistry.report = report.ToArray();
            Ready = problems.Count == 0;
            Status = Ready ? "resolved " + report.Count + " Wings sources by identity and exact graph" : "not ready: " + string.Join("; ", problems.ToArray());
            return Ready;
        }

        /// <summary>
        /// The one identity rule both readiness and active-source detection use: the blueprint the library holds for the
        /// source's GUID must itself carry that GUID, be a buff of the expected name, and have exactly the Wings graph.
        /// </summary>
        private static string Identify(FlightSource source, BlueprintScriptableObject blueprint, List<string> signatures)
        {
            if (blueprint != null && !string.Equals(blueprint.AssetGuid, source.BuffGuid, StringComparison.OrdinalIgnoreCase))
                return source.BuffName + ": the library holds " + blueprint.name + " (" + blueprint.AssetGuid + ") under " + source.BuffGuid;
            // Exactly the vanilla buff type: a subclass sharing the short name could behave differently.
            if (blueprint != null && blueprint.GetType() != typeof(BlueprintBuff) && blueprint.GetType().Name == nameof(BlueprintBuff))
                return source.BuffName + ": the library holds a " + blueprint.GetType().FullName + ", not the game's BlueprintBuff";
            return FlightSources.Mismatch(source, blueprint?.name, blueprint?.GetType().Name, signatures);
        }

        /// <summary>Lookup or component-read failures while checking a unit's buffs (each candidate fails alone).</summary>
        public static int CandidateFailures { get; private set; }

        public static string LastCandidateFailure { get; private set; }

        /// <summary>
        /// The unit's active, unsuppressed recognized source buff, checked against the library now, or null. Read-only and
        /// never throws: a candidate whose lookup or components cannot be read is skipped (recorded), and the unit's other
        /// buffs are still checked.
        /// </summary>
        public static Buff ActiveSource(UnitEntityData unit)
        {
            if (unit == null || ResourcesLibrary.LibraryObject == null) return null;
            List<Buff> buffs;
            try { buffs = unit.Descriptor.Buffs.Enumerable.ToList(); }
            catch (Exception exception) { Fail(exception); return null; }
            foreach (Buff buff in buffs)
            {
                try
                {
                    BlueprintBuff blueprint = buff?.Blueprint;
                    FlightSource source = FlightSources.ByBuffGuid(blueprint?.AssetGuid);
                    if (source == null || !buff.Active || buff.IsSuppressed) continue;
                    BlueprintScriptableObject current = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                    if (!ReferenceEquals(current, blueprint)) continue; // a copy under the GUID
                    if (Identify(source, current, Signatures(blueprint)) != null) continue;
                    return buff;
                }
                catch (Exception exception)
                {
                    Fail(exception);
                }
            }

            return null;
        }

        // Opaque tokens for the exact buff instances flights took off on ("BuffName#n" -> that instance, weakly held).
        private static readonly Dictionary<string, WeakReference> tokens = new Dictionary<string, WeakReference>(StringComparer.Ordinal);
        private static long nextToken;

        /// <summary>
        /// The opaque token of this exact buff instance (the same token every time for the same instance). A flight records
        /// it at takeoff, so a later instance of the same blueprint never counts as the source it took off on.
        /// </summary>
        public static string TokenFor(Buff buff)
        {
            if (buff == null) return null;
            var dead = new List<string>();
            string existing = null;
            foreach (KeyValuePair<string, WeakReference> entry in tokens)
            {
                object target = entry.Value.Target;
                if (target == null) dead.Add(entry.Key);
                else if (ReferenceEquals(target, buff)) existing = entry.Key;
            }

            foreach (string key in dead) tokens.Remove(key);
            if (existing != null) return existing;
            string token = buff.Blueprint.name + "#" + (++nextToken);
            tokens[token] = new WeakReference(buff);
            return token;
        }

        /// <summary>Whether the exact buff instance behind the token is still on the unit, active, unsuppressed and valid.</summary>
        public static bool IsActive(UnitEntityData unit, string token)
        {
            if (unit == null || token == null || ResourcesLibrary.LibraryObject == null) return false;
            if (!tokens.TryGetValue(token, out WeakReference reference) || !(reference.Target is Buff buff)) return false;
            try
            {
                if (!SafeBuffs(unit).Contains(buff)) return false;
                BlueprintBuff blueprint = buff.Blueprint;
                FlightSource source = FlightSources.ByBuffGuid(blueprint?.AssetGuid);
                if (source == null || !buff.Active || buff.IsSuppressed) return false;
                BlueprintScriptableObject current = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                return ReferenceEquals(current, blueprint) && Identify(source, current, Signatures(blueprint)) == null;
            }
            catch (Exception exception)
            {
                Fail(exception);
                return false;
            }
        }

        private static List<Buff> SafeBuffs(UnitEntityData unit)
        {
            try { return unit.Descriptor.Buffs.Enumerable.ToList(); }
            catch (Exception exception) { Fail(exception); return new List<Buff>(); }
        }

        private static void Fail(Exception exception)
        {
            CandidateFailures++;
            LastCandidateFailure = exception.GetType().Name + ": " + exception.Message;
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
