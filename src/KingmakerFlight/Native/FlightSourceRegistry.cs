using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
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
    /// expected buff name and exact vanilla buff type, and one verified Wings graph with the exact component types), so a
    /// lookup that failed once is retried and a blueprint changed later stops counting. A unit's active source is a buff on
    /// it whose blueprint is, at that moment, the library's object for a recognized GUID (reference identity), with a
    /// verified graph, active and not suppressed. Each source is decided alone: one that does not match is never recognized
    /// and never affects another (readiness means the pass completed; <see cref="RecognizedCount"/> says how many matched).
    /// </summary>
    internal static class FlightSourceRegistry
    {
        /// <summary>Whether the last resolution pass completed against a loaded library (each source has its own verdict).</summary>
        public static bool Ready { get; private set; }

        /// <summary>How many of the recognized sources matched in the last resolution.</summary>
        public static int RecognizedCount { get; private set; }

        public static string Status { get; private set; } = "not resolved yet";

        private static string[] report = new string[0];

        /// <summary>One line per recognized source from the last resolution: "guid|name|signatures(;)|verdict" (a copy).</summary>
        public static string[] Report => (string[])report.Clone();

        /// <summary>
        /// Re-resolves every recognized source; true when the pass completed against the loaded library. Sources that do not
        /// match are listed in <see cref="Status"/> and are not recognized; the others still are.
        /// </summary>
        public static bool Resolve()
        {
            if (ResourcesLibrary.LibraryObject == null)
            {
                Ready = false;
                RecognizedCount = 0;
                Status = "not resolved yet: the blueprint library is not loaded";
                return false;
            }

            var variantCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);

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
                    if (problem == null)
                    {
                        string variant = FlightSources.VariantOf(signatures);
                        variantCounts[variant] = variantCounts.TryGetValue(variant, out int n) ? n + 1 : 1;
                    }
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
            Ready = true;
            RecognizedCount = report.Count - problems.Count;
            string graphs = string.Join(", ", variantCounts.Select(v => v.Value + " " + v.Key).ToArray());
            Status = "recognized " + RecognizedCount + " of " + report.Count + " Wings sources by identity and verified graph"
                + (graphs.Length == 0 ? "" : " (" + graphs + ")")
                + (problems.Count == 0 ? "" : "; not recognized: " + string.Join("; ", problems.ToArray()));
            return Ready;
        }

        /// <summary>
        /// The one identity rule readiness, active-source detection and the source check use: the blueprint the library
        /// holds for the source's GUID must itself carry that GUID, be a buff of the expected name, and have exactly one
        /// verified Wings graph; Call of the Wild's graph counts only when its appended components are the installed Airborne
        /// feature's own objects, in order, with AddFlying from the CallOfTheWild assembly.
        /// </summary>
        private static string Identify(FlightSource source, BlueprintScriptableObject blueprint, List<string> signatures)
        {
            if (blueprint != null && !string.Equals(blueprint.AssetGuid, source.BuffGuid, StringComparison.OrdinalIgnoreCase))
                return source.BuffName + ": the library holds " + blueprint.name + " (" + blueprint.AssetGuid + ") under " + source.BuffGuid;
            // Exactly the vanilla buff type: a subclass sharing the short name could behave differently.
            if (blueprint != null && blueprint.GetType() != typeof(BlueprintBuff) && blueprint.GetType().Name == nameof(BlueprintBuff))
                return source.BuffName + ": the library holds a " + blueprint.GetType().FullName + ", not the game's BlueprintBuff";
            string mismatch = FlightSources.Mismatch(source, blueprint?.name, blueprint?.GetType().Name, signatures);
            if (mismatch != null) return mismatch;
            if (FlightSources.VariantOf(signatures) == FlightSources.CallOfTheWild) return CallOfTheWildProvenance(source, (BlueprintBuff)blueprint, signatures);
            return null;
        }

        /// <summary>Null when the buff has Call of the Wild's structure (FlightSources.CallOfTheWildStructure); otherwise why not.</summary>
        private static string CallOfTheWildProvenance(FlightSource source, BlueprintBuff buff, List<string> buffSignatures)
        {
            BlueprintScriptableObject airborne = ResourcesLibrary.TryGetBlueprint(FlightSources.AirborneFeatureGuid);
            var feature = airborne as BlueprintFeature;
            BlueprintComponent[] own = buff.ComponentsArray ?? new BlueprintComponent[0];
            BlueprintComponent[] appended = feature?.ComponentsArray ?? new BlueprintComponent[0];
            int count = FlightSources.CallOfTheWildAirborneComponents;
            var same = new List<bool>();
            for (int i = 0; i < count; i++)
            {
                int index = own.Length - count + i;
                same.Add(index >= 0 && i < appended.Length && own[index] != null && ReferenceEquals(own[index], appended[i]));
            }

            // AddFlying must come from the assembly the loader loaded for Call of the Wild itself (by reference), not merely
            // from an assembly of that name.
            BlueprintComponent flying = own.FirstOrDefault(c => c != null && c.GetType().FullName == "CallOfTheWild.AddFlying");
            System.Reflection.Assembly loaded = UnityModManagerNet.UnityModManager.FindMod("CallOfTheWild")?.Assembly;
            string flyingAssembly = flying == null ? null : loaded != null && ReferenceEquals(flying.GetType().Assembly, loaded) ? "CallOfTheWild" : "another assembly";
            string problem = FlightSources.CallOfTheWildStructure(buffSignatures, airborne?.AssetGuid, airborne != null && airborne.GetType() == typeof(BlueprintFeature),
                feature == null ? null : Signatures(feature), same, flyingAssembly);
            return problem == null ? null : source.BuffName + ": " + problem;
        }

        /// <summary>
        /// One line for the player's log when a takeoff is refused for want of a source: each Wings buff on the unit and why
        /// it does not count (or that it does), or that the unit has none and what its Wings toggle is doing. Read-only.
        /// </summary>
        public static string Diagnose(UnitEntityData unit)
        {
            if (unit == null) return "no unit";
            if (ResourcesLibrary.LibraryObject == null) return "the blueprint library is not loaded";
            var parts = new List<string>();
            List<Buff> buffs;
            try { buffs = unit.Descriptor.Buffs.Enumerable.ToList(); }
            catch (Exception exception)
            {
                Fail(exception);
                return "the unit's buffs could not be read (" + exception.GetType().Name + ")";
            }

            foreach (Buff buff in buffs)
            {
                try
                {
                    BlueprintBuff blueprint = buff?.Blueprint;
                    if (blueprint == null) continue;
                    FlightSource source = FlightSources.ByBuffGuid(blueprint.AssetGuid);
                    if (source == null)
                    {
                        SpellSource spell = FlySpell.SourceOf(buff);
                        if (spell != null) parts.Add("Fly (" + spell.Owner + "): " + (!buff.Active ? "inactive" : buff.IsSuppressed ? "suppressed" : "recognized, " + (int)buff.TimeLeft.TotalSeconds + " s left"));
                        else if (SpellSources.IsSpellBuff(blueprint.AssetGuid)) parts.Add(blueprint.name + ": not applied by the Fly spell itself (not a flight source)");
                        else if (blueprint.name.IndexOf("Wings", StringComparison.OrdinalIgnoreCase) >= 0) parts.Add(blueprint.name + " (" + blueprint.AssetGuid + "): not a recognized flight source");
                        continue;
                    }

                    if (!buff.Active) { parts.Add(source.BuffName + ": inactive"); continue; }
                    if (buff.IsSuppressed) { parts.Add(source.BuffName + ": suppressed"); continue; }
                    BlueprintScriptableObject current = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                    if (!ReferenceEquals(current, blueprint)) { parts.Add(source.BuffName + ": not the library's object for its GUID"); continue; }
                    List<string> signatures = Signatures(blueprint);
                    string problem = Identify(source, current, signatures);
                    parts.Add(problem ?? source.BuffName + ": recognized (" + FlightSources.VariantOf(signatures) + " graph)");
                }
                catch (Exception exception)
                {
                    Fail(exception);
                    parts.Add("a buff could not be read: " + exception.GetType().Name);
                }
            }

            if (parts.Count > 0) return string.Join("; ", parts.ToArray());
            var toggles = new List<string>();
            try
            {
                foreach (var ability in unit.Descriptor.ActivatableAbilities.Enumerable)
                {
                    if (FlightSources.Supported.Any(s => s.AbilityGuid != null && string.Equals(s.AbilityGuid, ability.Blueprint.AssetGuid, StringComparison.OrdinalIgnoreCase)))
                        toggles.Add(ability.Blueprint.name + (ability.IsOn ? " is on" : " is off"));
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }

            return "no Wings buff or Fly spell on the unit" + (toggles.Count == 0 ? " and no Wings ability" : " (" + string.Join(", ", toggles.ToArray()) + ")");
        }

        /// <summary>Lookup or component-read failures while checking a unit's buffs (each candidate fails alone).</summary>
        public static int CandidateFailures { get; private set; }

        public static string LastCandidateFailure { get; private set; }

        /// <summary>
        /// The unit's active, unsuppressed recognized source buff, checked against the library now, or null. With several:
        /// while the maneuverability pilot is on, the first in the canonical source order (SourceChoice, Sprint 07), so the
        /// profile that applies never depends on the order the buffs happen to be stored in; with the pilot off, the first in
        /// storage order, exactly as in 0.1.2. Read-only and never throws: a candidate whose lookup or components cannot be
        /// read is skipped (recorded), and the unit's other buffs are still checked.
        /// </summary>
        public static Buff ActiveSource(UnitEntityData unit)
        {
            List<Buff> valid = ActiveSources(unit);
            // An explicit source action (the recipient's Fly command) takes off on exactly the effect it names, if it is valid.
            Buff preferred = Preferred;
            if (preferred != null) return valid.Any(b => ReferenceEquals(b, preferred)) ? preferred : null;
            // Generic commands (keys, aim, panel, controller): the Wings first, exactly as before Sprint 13; the Fly spell only
            // when no Wings source is active, and then the effect with the most time left (storage order on a tie). The Wings
            // action itself chooses among the Wings only (Codex R1-F4).
            List<Buff> wings = valid.Where(b => FlySpell.SourceOf(b) == null).ToList();
            if (wingsOnly) valid = wings;
            if (wings.Count > 0)
            {
                if (!FlightApi.PilotEnabled) return wings.FirstOrDefault();
                int chosen = SourceChoice.Choose(wings.Select(b => b.Blueprint.AssetGuid).ToList());
                return chosen < 0 ? null : wings[chosen];
            }

            return FlySpellRules.ChooseEffect(unit?.UniqueId, valid, FlySpell.CastFacts);
        }

        internal static Buff SpellEffect(UnitEntityData unit, Buff bound = null)
        {
            if (unit == null || !FlySpell.FlightAdmitted) return null;
            return FlySpellRules.ChooseEffect(unit.UniqueId, SafeBuffs(unit).Where(b => FlySpell.SourceOf(b) != null),
                FlySpell.CastFacts, bound);
        }

        [ThreadStatic] private static Buff preferred;

        [ThreadStatic] private static bool wingsOnly;

        /// <summary>
        /// Runs one Wings-action step (its hint, press, click or delayed activation) with the Wings as the only sources a
        /// takeoff may choose (Codex R1-F4): the Wings action never takes off on a Fly spell.
        /// </summary>
        internal static T WithWingsOnly<T>(Func<T> step)
        {
            bool earlier = wingsOnly;
            wingsOnly = true;
            try { return step(); }
            finally { wingsOnly = earlier; }
        }

        internal static void WithWingsOnly(Action step) => WithWingsOnly<bool>(() => { step(); return true; });

        /// <summary>The source an explicit source action asked for, for the command being prepared now (null: none).</summary>
        internal static Buff Preferred => preferred;

        /// <summary>
        /// Runs one command with an explicit source (Sprint 13: the recipient's Fly command). Inside it, a takeoff chooses
        /// that exact effect or none; outside it nothing is preferred.
        /// </summary>
        internal static T WithPreferred<T>(Buff source, Func<T> command)
        {
            Buff earlier = preferred;
            preferred = source;
            try { return command(); }
            finally { preferred = earlier; }
        }

        /// <summary>
        /// Every active, unsuppressed, verified recognized source buff on the unit, in storage order: the Wings, then the
        /// Fly spell's live effects (Sprint 13: the recognized spell's buff, applied by that spell's own ability).
        /// </summary>
        public static List<Buff> ActiveSources(UnitEntityData unit)
        {
            List<Buff> found = WingsSources(unit);
            try
            {
                // Recheck each recipient and caster independently. A later load change
                // can refuse a new takeoff but must leave landing available.
                if (FlySpell.FlightAdmitted)
                    foreach (Buff buff in SafeBuffs(unit))
                    {
                        if (FlySpell.SourceOf(buff) == null) continue;
                        try
                        {
                            if (FlySpellRules.EligibleFor(unit.UniqueId, FlySpell.CastFacts(buff))) found.Add(buff);
                        }
                        catch (Exception exception) { Fail(exception); }
                    }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }

            return found;
        }

        private static List<Buff> WingsSources(UnitEntityData unit)
        {
            var found = new List<Buff>();
            if (unit == null || ResourcesLibrary.LibraryObject == null) return found;
            List<Buff> buffs;
            try { buffs = unit.Descriptor.Buffs.Enumerable.ToList(); }
            catch (Exception exception) { Fail(exception); return found; }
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
                    found.Add(buff);
                }
                catch (Exception exception)
                {
                    Fail(exception);
                }
            }

            return found;
        }

        /// <summary>The buff instance behind a flight's source token, if it is still held (diagnostics and profiles).</summary>
        public static Buff BuffFor(string token) => token != null && tokens.TryGetValue(token, out WeakReference reference) ? reference.Target as Buff : null;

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
                if (!HasBuff(unit, buff)) return false;
                // A Fly spell effect: the same exact instance, still the recognized spell's, active and unsuppressed.
                if (FlySpell.SourceOf(buff) != null) return FlySpell.FlightAdmitted && buff.Active && !buff.IsSuppressed;
                BlueprintBuff blueprint = buff.Blueprint;
                FlightSource source = FlightSources.ByBuffGuid(blueprint?.AssetGuid);
                if (source == null || !buff.Active || buff.IsSuppressed) return false;
                BlueprintScriptableObject current = ResourcesLibrary.TryGetBlueprint(source.BuffGuid);
                return ReferenceEquals(current, blueprint) && Verified(source, blueprint);
            }
            catch (Exception exception)
            {
                Fail(exception);
                return false;
            }
        }

        // Whether the exact buff instance is on the unit, without copying the list (a per-frame check while airborne).
        private static bool HasBuff(UnitEntityData unit, Buff buff)
        {
            try
            {
                foreach (Buff b in unit.Descriptor.Buffs.Enumerable)
                    if (ReferenceEquals(b, buff)) return true;
                return false;
            }
            catch (Exception exception) { Fail(exception); return false; }
        }

        // Sprint 17 (S17-5): the identity verdict of an active source, kept while the blueprint, its component array, every
        // component and the Airborne feature's components are the same objects, and recomputed in full at least every
        // IdentityRecheckFrames frames (a component's fields changed in place). Rebuilding the signatures every frame cost an
        // airborne flyer about a kilobyte a frame.
        private const int IdentityRecheckFrames = 30;

        private sealed class IdentityVerdict
        {
            public BlueprintBuff Blueprint;
            public BlueprintComponent[] Array;
            public BlueprintComponent[] Components;
            public BlueprintComponent[] AirborneArray;
            public bool Verified;
            public int Frame;
        }

        private static readonly Dictionary<string, IdentityVerdict> verdicts = new Dictionary<string, IdentityVerdict>(StringComparer.OrdinalIgnoreCase);

        private static bool Verified(FlightSource source, BlueprintBuff blueprint)
        {
            BlueprintComponent[] array = blueprint.ComponentsArray;
            BlueprintComponent[] airborne = (ResourcesLibrary.TryGetBlueprint(FlightSources.AirborneFeatureGuid) as BlueprintFeature)?.ComponentsArray;
            int frame = UnityEngine.Time.frameCount;
            if (verdicts.TryGetValue(source.BuffGuid, out IdentityVerdict kept) && ReferenceEquals(kept.Blueprint, blueprint)
                && ReferenceEquals(kept.Array, array) && ReferenceEquals(kept.AirborneArray, airborne) && SameComponents(kept.Components, array)
                && frame - kept.Frame < IdentityRecheckFrames && frame >= kept.Frame)
                return kept.Verified;
            bool verified = Identify(source, blueprint, Signatures(blueprint)) == null;
            verdicts[source.BuffGuid] = new IdentityVerdict
            {
                Blueprint = blueprint, Array = array, Components = array == null ? null : (BlueprintComponent[])array.Clone(),
                AirborneArray = airborne, Verified = verified, Frame = frame,
            };
            return verified;
        }

        private static bool SameComponents(BlueprintComponent[] kept, BlueprintComponent[] now)
        {
            if (kept == null || now == null) return kept == now;
            if (kept.Length != now.Length) return false;
            for (int i = 0; i < kept.Length; i++)
                if (!ReferenceEquals(kept[i], now[i])) return false;
            return true;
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
        /// One signature per component, in the form <see cref="FlightSources.Variants"/> list. The vanilla components
        /// count only with their exact runtime type: a subclass (which could override their behaviour) or any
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
                else if (type == typeof(SpellImmunityToSpellDescriptor))
                {
                    var immunity = (SpellImmunityToSpellDescriptor)component;
                    list.Add("SpellImmunityToSpellDescriptor:" + immunity.Descriptor.Value + ":" + (immunity.CasterIgnoreImmunityFact == null ? "no-caster-ignore-fact" : "caster-ignore-fact"));
                }
                else if (type == typeof(ManeuverImmunity))
                {
                    list.Add("ManeuverImmunity:" + ((ManeuverImmunity)component).Type);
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
