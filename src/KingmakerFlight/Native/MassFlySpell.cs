using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Utility;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Mass Fly (Sprint 15 experiment, graduated in Sprint 24 F1): it follows Flight's own Fly. In ordinary play it is resolved
    /// whenever Flight's Fly registers; Flight's standalone Mass Fly is put on the seventh-level lists only under the same
    /// spell-flight option (off by default) and activation, and a provider's Mass Fly (Call of the Wild) is recognized as a flight
    /// source only under the same admission (FlySpell.FlightAdmitted). The lab's isolated request still forces it; a lab run that
    /// suppresses Flight's Fly or requests Flight's Fly alone keeps it out, so the historic spell scenarios see their own library.
    /// </summary>
    internal static partial class FlySpell
    {
        private const string MassNameKey = "KingmakerFlight.MassFly.Name";
        private const string MassDescriptionKey = "KingmakerFlight.MassFly.Description";
        private const string MassDurationKey = "KingmakerFlight.MassFly.Duration";
        private static readonly List<BlueprintSpellList> massLists = new List<BlueprintSpellList>();
        internal static bool MassRequested { get; private set; }

        /// <summary>Sprint 24 (F1): Mass Fly resolves in ordinary play, or on the lab's isolated request.</summary>
        internal static bool MassEnabled => MassRequested || !(LabSuppressed || LabRequested);
        internal static BlueprintAbility MassAbility { get; private set; }
        internal static BlueprintAbility MassProvider { get; private set; }
        private static BlueprintBuff MassBuff, MassProviderBuff;
        internal static FlySpellRegistration MassRegistration { get; private set; }
        internal static string MassStatus { get; private set; } = "off";
        private static bool MassGraphReady;
        private static bool massStandalone;

        internal static string RequestMassFromLab()
        {
            if (Application.companyName != LabCompany ||
                !Environment.GetCommandLineArgs().Any(a => a.StartsWith(LabRequestArgument, StringComparison.Ordinal)))
                return "outside the isolated experiment";
            if (attempted || ResourcesLibrary.LibraryObject != null || LabSuppressed || LabRequested)
                return "cannot combine or request after registration";
            MassRequested = true;
            return null;
        }

        private static bool IsNamedMass(BlueprintAbility a)
        {
            string name = (a.name ?? "").Replace("Ability", "").Replace(" ", "");
            if (name == "MassFly" || name == "FlyMass" || name == "KingmakerFlightMassFly") return true;
            string shown = a.Name;
            return string.Equals(shown, "Fly, Mass", StringComparison.OrdinalIgnoreCase)
                || string.Equals(shown, "Mass Fly", StringComparison.OrdinalIgnoreCase);
        }

        private static string MassProblem(BlueprintAbility ability, BlueprintBuff buff, BlueprintSpellList list, bool provider)
        {
            var id = provider ? SpellSources.CallOfTheWildMass : SpellSources.FlightMass;
            var graph = Facts(ability, buff, list, id);
            var areas = (ability?.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<AbilitySelectTarget>().ToArray();
            var area = areas.Length == 1 ? areas[0] as AbilityTargetsAround : null;
            bool correct = area != null && area.GetType() == (provider ? typeof(AbilityTargetsAround) : typeof(MassFlyArea))
                && area.Targets == TargetType.Ally;
            return MassFly.GraphProblem(graph, ability?.Range == AbilityRange.Close, correct,
                area != null && area.AoERadius == new Feet(30), provider);
        }

        private static void ResolveMass(LibraryScriptableObject library)
        {
            try
            {
                var own = SpellSources.FlightMass;
                var id = SpellSources.CallOfTheWildMass;
                var assets = library.BlueprintsByAssetId;
                if (assets.ContainsKey(own.AbilityGuid) || assets.ContainsKey(own.BuffGuid))
                {
                    MassRegistration = FlySpellRegistration.Refused;
                    MassStatus = "project identity already occupied";
                    return;
                }

                strings[MassNameKey] = "Mass Fly";
                strings[MassDurationKey] = "10 minutes per level";
                strings[MassDescriptionKey] =
                    "Choose a point at close range. The nearest allies within 30 feet gain Fly, up to one per caster level. " +
                    "All recipients must be within 30 feet of each other at casting. Check the recipient names before casting. " +
                    "Each chooses when to take off or land. Moving apart and landing leave the spell in effect. " +
                    "Speed is 60 feet per move, or 40 with medium or heavy armor or load. Flight ends in a gentle descent.";
                Register(library, own);
                MassRegistration = FlySpellRegistration.Withheld;
                var wizard = assets.TryGetValue(SpellSources.WizardSpellList, out var l) ? l as BlueprintSpellList : null;
                var row = Row(wizard, 7);
                if (row == null) { MassStatus = "missing Wizard 7 list"; return; }
                bool found = assets.TryGetValue(id.AbilityGuid, out var a);
                if (wizard.SpellsByLevel.Where(r => r?.Spells != null).SelectMany(r => r.Spells)
                    .Any(spell => spell != null && !ReferenceEquals(spell, a) && IsNamedMass(spell)))
                {
                    MassStatus = "ambiguous Mass Fly";
                    return;
                }

                if (found)
                {
                    assets.TryGetValue(id.BuffGuid, out var b);
                    var problem = MassProblem(a as BlueprintAbility, b as BlueprintBuff, wizard, true);
                    if (problem != null) { MassStatus = problem; return; }
                    MassProvider = (BlueprintAbility)a;
                    MassProviderBuff = (BlueprintBuff)b;
                    MassRegistration = FlySpellRegistration.RegisteredUnlisted;
                    MassGraphReady = true;
                    MassStatus = "provider graph verified";
                    return;
                }

                // A partial provider is not a reason to add another spell.
                if (assets.ContainsKey(id.BuffGuid) || Existing != ExistingFly.Absent)
                {
                    MassStatus = "incomplete provider";
                    return;
                }

                massLists.AddRange(CandidateLists(library, 7)
                    .Where(c => FlySpellRules.ListRefusal(c.Key) == null).Select(c => c.Value));
                if (!massLists.Contains(wizard)) { MassStatus = "no eligible shared list"; return; }
                massStandalone = true;
                ReofferMass();
            }
            catch (Exception ex)
            {
                MassGraphReady = false;
                MassStatus = "withheld " + ex.Message;
                MassRegistration = FlySpellRegistration.Withheld;
            }
        }

        private static void ReofferMass()
        {
            if (!massStandalone) return;
            bool offer = FlightApi.Active && Main.Settings.SpellFlight;
            var wizard = massLists.Single(l => l.AssetGuid == SpellSources.WizardSpellList);
            try
            {
                SetMassLists(offer);
                if (offer)
                {
                    var problem = MassProblem(MassAbility, MassBuff, wizard, false);
                    if (problem != null) throw new InvalidOperationException(problem);
                    MassGraphReady = true;
                }
                MassRegistration = offer ? FlySpellRegistration.Listed : FlySpellRegistration.RegisteredNotOffered;
                MassStatus = offer ? "standalone graph verified" : "definitions only";
            }
            catch (Exception ex)
            {
                MassGraphReady = false;
                MassRegistration = FlySpellRegistration.Withheld;
                MassStatus = "withheld " + ex.Message;
                SetMassLists(false);
            }
        }

        private static void SetMassLists(bool offer)
        {
            foreach (var list in massLists)
            {
                var row = list.SpellsByLevel[7];
                if (offer && !row.Spells.Contains(MassAbility)) row.Spells.Add(MassAbility);
                if (!offer) row.Spells.RemoveAll(a => ReferenceEquals(a, MassAbility));
                typeof(SpellLevelList).GetField("m_SpellsFiltered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(row, null);
            }
        }
    }

    /// <summary>Spell-local target selection. The native caster still pays, applies and times one cast.</summary>
    internal sealed class MassFlyArea : AbilityTargetsAround
    {
        private static UnitEntityData[] Recipients(UnitEntityData caster, TargetWrapper anchor, int level)
        {
            if (caster == null || anchor == null || level <= 0) return Array.Empty<UnitEntityData>();
            Vector3 origin = anchor.IsUnit ? anchor.Unit.Position : anchor.Point;
            var pool = GameHelper.GetTargetsAround(origin, new Feet(30), true, false)
                .Where(caster.IsAlly).ToArray();
            var ids = MassFly.Select(level, pool.Select(u =>
            {
                Vector3 p = u.Position - origin;
                return new MassCandidate(u.UniqueId, p.x, p.y, p.z);
            }));
            return ids.Select(id => pool.Single(u => u.UniqueId == id)).ToArray();
        }

        public override IEnumerable<TargetWrapper> Select(AbilityExecutionContext context, TargetWrapper anchor)
        {
            if (!ReferenceEquals(context.AbilityBlueprint, FlySpell.MassAbility)) return Array.Empty<TargetWrapper>();
            return Recipients(context.MaybeCaster, anchor, context.Params.CasterLevel).Select(u => new TargetWrapper(u)).ToArray();
        }

        internal static string Preview()
        {
            var pointer = Game.Instance?.ClickEventsController;
            var handler = pointer?.GetHandler<ClickWithSelectedAbilityHandler>();
            var spell = handler?.Ability;
            if (spell == null || !ReferenceEquals(spell.Blueprint, FlySpell.MassAbility)) return null;
            var target = handler.GetTarget(pointer.PointerOn, pointer.WorldPosition, spell);
            if (target == null) return null;
            // Do not trigger a RuleCalculateAbilityParams every GUI frame. The cast
            // itself uses the final effective level including transient bonuses.
            var members = Recipients(spell.Caster.Unit, target, spell.Spellbook?.CasterLevel ?? 0);
            return members.Length == 0 ? "Mass Fly · no eligible allies"
                : "Mass Fly · expected allies · " + string.Join(", ", members.Select(u => u.CharacterName).ToArray());
        }
    }
}
