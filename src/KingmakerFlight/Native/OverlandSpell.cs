using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 25 (G1): Overland Flight, resolved like Mass Fly. With a verified provider (Call of the Wild's OverlandFlightAbility on
    /// its shared FlyBuff) Flight offers nothing of its own and recognizes the provider's cast as a flight source under the same
    /// admission as Fly (the Spell flight option, off by default). Without a provider, Flight registers its own personal
    /// fifth-level Overland Flight (project-owned GUIDs) and puts it on the eligible fifth-level lists only while the option is on
    /// and Flight is active. Never another mod's implementation or assets; no existing identity changes.
    /// </summary>
    internal static partial class FlySpell
    {
        private const string OverlandNameKey = "KingmakerFlight.OverlandFlight.Name";
        private const string OverlandDescriptionKey = "KingmakerFlight.OverlandFlight.Description";
        private const string OverlandDurationKey = "KingmakerFlight.OverlandFlight.Duration";
        private static readonly List<BlueprintSpellList> overlandLists = new List<BlueprintSpellList>();
        internal static BlueprintAbility OverlandAbility { get; private set; }
        internal static BlueprintAbility OverlandProvider { get; private set; }
        private static BlueprintBuff OverlandBuff, OverlandProviderBuff;
        internal static FlySpellRegistration OverlandRegistration { get; private set; }
        internal static string OverlandStatus { get; private set; } = "off";
        private static bool OverlandGraphReady;
        private static bool overlandStandalone;

        private static bool IsNamedOverland(BlueprintAbility a)
        {
            string name = (a.name ?? "").Replace("Ability", "").Replace(" ", "");
            if (name == "OverlandFlight" || name == "KingmakerFlightOverlandFlight") return true;
            return string.Equals(a.Name, "Overland Flight", StringComparison.OrdinalIgnoreCase);
        }

        private static string OverlandProblem(BlueprintAbility ability, BlueprintBuff buff, BlueprintSpellList list, bool provider) =>
            OverlandFlight.GraphProblem(Facts(ability, buff, list, provider ? SpellSources.CallOfTheWildOverland : SpellSources.FlightOverland), provider);

        private static void ResolveOverland(LibraryScriptableObject library)
        {
            try
            {
                var own = SpellSources.FlightOverland;
                var id = SpellSources.CallOfTheWildOverland;
                var assets = library.BlueprintsByAssetId;
                if (assets.ContainsKey(own.AbilityGuid) || assets.ContainsKey(own.BuffGuid))
                {
                    OverlandRegistration = FlySpellRegistration.Refused;
                    OverlandStatus = "project identity already occupied";
                    return;
                }

                strings[OverlandNameKey] = "Overland Flight";
                strings[OverlandDurationKey] = "1 hour/level";
                strings[OverlandDescriptionKey] =
                    "You gain the ability to fly. You stay on the ground until you choose to take off, and can land and take off again " +
                    "while the spell lasts. Speed is 40 feet per move, or 30 with medium or heavy armor or load. Flight ends in a gentle descent.";
                // Codex S25 R1-F1: the definitions first, whatever the provider decision, so a save that learned Flight's own spell
                // still loads with a provider installed (or the option off); offering and admission are decided separately below.
                Register(library, own);
                OverlandRegistration = FlySpellRegistration.Withheld;
                var wizard = assets.TryGetValue(SpellSources.WizardSpellList, out var l) ? l as BlueprintSpellList : null;
                if (Row(wizard, OverlandFlight.Level) == null) { OverlandStatus = "missing Wizard 5 list"; return; }
                bool found = assets.TryGetValue(id.AbilityGuid, out var a);
                if (wizard.SpellsByLevel.Where(r => r?.Spells != null).SelectMany(r => r.Spells)
                    .Any(spell => spell != null && !ReferenceEquals(spell, a) && IsNamedOverland(spell)))
                {
                    OverlandStatus = "ambiguous Overland Flight";
                    return;
                }

                if (found)
                {
                    assets.TryGetValue(id.BuffGuid, out var b);
                    var problem = OverlandProblem(a as BlueprintAbility, b as BlueprintBuff, wizard, true);
                    if (problem != null) { OverlandStatus = problem; return; }
                    OverlandProvider = (BlueprintAbility)a;
                    OverlandProviderBuff = (BlueprintBuff)b;
                    OverlandRegistration = FlySpellRegistration.RegisteredUnlisted;
                    OverlandGraphReady = true;
                    OverlandStatus = "provider graph verified";
                    return;
                }

                // A partial provider is not a reason to add another spell.
                if (assets.ContainsKey(id.BuffGuid) || Existing != ExistingFly.Absent)
                {
                    OverlandStatus = "incomplete provider";
                    return;
                }

                overlandLists.AddRange(CandidateLists(library, OverlandFlight.Level)
                    .Where(c => FlySpellRules.ListRefusal(c.Key) == null).Select(c => c.Value));
                if (!overlandLists.Contains(wizard)) { OverlandStatus = "no eligible shared list"; return; }
                overlandStandalone = true;
                ReofferOverland();
            }
            catch (Exception ex)
            {
                OverlandGraphReady = false;
                OverlandStatus = "withheld " + ex.Message;
                OverlandRegistration = FlySpellRegistration.Withheld;
            }
        }

        private static void ReofferOverland()
        {
            if (!overlandStandalone) return;
            bool offer = FlightApi.Active && Main.Settings.SpellFlight;
            var wizard = overlandLists.Single(l => l.AssetGuid == SpellSources.WizardSpellList);
            try
            {
                SetOverlandLists(offer);
                if (offer)
                {
                    var problem = OverlandProblem(OverlandAbility, OverlandBuff, wizard, false);
                    if (problem != null) throw new InvalidOperationException(problem);
                    OverlandGraphReady = true;
                }
                OverlandRegistration = offer ? FlySpellRegistration.Listed : FlySpellRegistration.RegisteredNotOffered;
                OverlandStatus = offer ? "standalone graph verified" : "definitions only";
            }
            catch (Exception ex)
            {
                OverlandGraphReady = false;
                OverlandRegistration = FlySpellRegistration.Withheld;
                OverlandStatus = "withheld " + ex.Message;
                SetOverlandLists(false);
            }
        }

        private static void SetOverlandLists(bool offer)
        {
            foreach (var list in overlandLists)
            {
                var row = list.SpellsByLevel[OverlandFlight.Level];
                if (offer && !row.Spells.Contains(OverlandAbility)) row.Spells.Add(OverlandAbility);
                if (!offer) row.Spells.RemoveAll(a => ReferenceEquals(a, OverlandAbility));
                typeof(SpellLevelList).GetField("m_SpellsFiltered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(row, null);
            }
        }

        /// <summary>The recognized Overland Flight pair for this exact buff, or null (SourceOf).</summary>
        private static SpellSource OverlandSourceOf(SpellSource source, BlueprintBuff blueprint, BlueprintAbility spell)
        {
            if (!OverlandGraphReady) return null;
            if (source == SpellSources.FlightOverland && ReferenceEquals(blueprint, OverlandBuff) && ReferenceEquals(spell, OverlandAbility)) return source;
            if (source == SpellSources.CallOfTheWildOverland && ReferenceEquals(spell, OverlandProvider) && ReferenceEquals(blueprint, OverlandProviderBuff)) return source;
            return null;
        }
    }
}
