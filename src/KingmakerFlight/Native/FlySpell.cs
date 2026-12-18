using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.Localization.Shared;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The magical flight spell (Sprint 13 stage A). When the blueprint library loads (after every mod's own content, so
    /// Call of the Wild's is already there):
    /// <list type="bullet">
    /// <item>Call of the Wild 1.14.4c's Fly is recognized only by identity and a verified graph: its FlyAbility is an ordinary
    /// level 3 Sorcerer/Wizard transmutation spell, harmless touch, whose one action applies its FlyBuff for minutes per
    /// level from the spell, and the buff carries Call of the Wild's own AddFlying.</item>
    /// <item>Flight's own minimal Fly is registered only when its option asks for it (off by default; see
    /// <see cref="FlySpellRules.Plan"/>), under project-owned GUIDs, mirroring the installed game's harmless-touch
    /// transmutations (Bull's Strength): the game's own spell system casts it (one standard action, native range, targeting,
    /// spell failure and slot spending) and its single action applies a timed spell buff, 1 minute per effective caster
    /// level from the real cast, dispellable. It joins only the Sorcerer/Wizard family of lists, and only when no genuine Fly
    /// is listed already. A taken GUID refuses this integration alone, with the reason logged.</item>
    /// </list>
    /// In this stage the spell gives no flight: its effects are recognized (<see cref="EffectsOn"/>) but are not flight
    /// sources. Registration cannot be undone at unload: the blueprints stay in the library, so a reference to them keeps
    /// resolving while the game runs, and the two postfixes stay too (the library one has run once and does nothing more;
    /// the localization one keeps the spell's text through a change of language). Neither touches a unit or a save.
    /// </summary>
    internal static class FlySpell
    {
        private static readonly MethodInfo libraryPostfix = typeof(FlySpell).GetMethod(nameof(LibraryLoaded), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo packPostfix = typeof(FlySpell).GetMethod(nameof(PackLoaded), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static bool attempted;

        /// <summary>Set by the native lab before the library loads (the option itself stays as the player left it).</summary>
        internal static bool LabRequested { get; set; }

        public static string Status { get; private set; } = "not resolved yet: the blueprint library is not loaded";

        /// <summary>What happened to Flight's own Fly at library load.</summary>
        public static FlySpellRegistration Registration { get; private set; } = FlySpellRegistration.Off;

        /// <summary>Flight's own Fly ability and buff when registered (the exact objects it put in the library).</summary>
        internal static BlueprintAbility Ability { get; private set; }

        internal static BlueprintBuff Buff { get; private set; }

        /// <summary>Whether Call of the Wild's Fly passed identity and graph verification at library load.</summary>
        public static bool CallOfTheWildVerified { get; private set; }

        /// <summary>Why Call of the Wild's Fly is not recognized (null when verified or absent).</summary>
        public static string CallOfTheWildProblem { get; private set; }

        /// <summary>The lists Flight's Fly joined at level 3 (names), and the lists it could not join with the reason.</summary>
        public static string[] Listed { get; private set; } = new string[0];

        public static string[] Unlisted { get; private set; } = new string[0];

        private static readonly Dictionary<string, string> strings = new Dictionary<string, string>
        {
            { NameKey, "Fly" },
            { DescriptionKey, "The touched creature gains the ability to fly. It stays on the ground until it chooses to take off, "
                + "then hovers, climbs, travels and lands at will while the magic lasts: 60 feet per move, or 40 feet in medium or heavy "
                + "armor or with a medium or heavy load, with good maneuverability. Climbing is slow and descending is quick. Landing "
                + "does not end the spell. When the spell ends or is dispelled, the creature drifts safely down to the ground." },
            { SavingThrowKey, "Will negates (harmless)" },
        };

        private const string NameKey = "KingmakerFlight.Fly.Name";
        private const string DescriptionKey = "KingmakerFlight.Fly.Description";
        private const string SavingThrowKey = "KingmakerFlight.Fly.SavingThrow";

        /// <summary>Bull's Strength: the installed game's harmless-touch transmutation whose duration text Flight's Fly shares.</summary>
        private const string TemplateGuid = "4c3d08935262b6544ae97599b3a9556d";

        /// <summary>The angel wings toggle, whose icon Flight's Fly uses (a normal game icon).</summary>
        private const string IconGuid = "13143852b74718144ac4267b949615f0";

        internal static void Install(string harmonyId)
        {
            try
            {
                harmony = harmony ?? HarmonyInstance.Create(harmonyId);
                MethodInfo load = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                MethodInfo pack = typeof(LocalizationManager).GetMethod("LoadPack", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(Locale) }, null);
                if (load == null || pack == null)
                {
                    Status = "not installed: the library's LoadDictionary or the localization pack loader was not found";
                    return;
                }

                // After every other mod's own library content (Call of the Wild builds its Fly in the same postfix slot).
                harmony.Patch(load, null, new HarmonyMethod(libraryPostfix) { prioritiy = Priority.Last }, null);
                harmony.Patch(pack, null, new HarmonyMethod(packPostfix), null);
                AddStrings(LocalizationManager.CurrentPack);
                if (ResourcesLibrary.LibraryObject != null) Resolve(ResourcesLibrary.LibraryObject);
            }
            catch (Exception exception)
            {
                Status = "installation failed: " + exception.GetType().Name + ": " + exception.Message;
            }
        }

        private static void LibraryLoaded(LibraryScriptableObject __instance)
        {
            try { Resolve(__instance); }
            catch (Exception exception) { Status = "failed: " + exception.GetType().Name + ": " + exception.Message; }
            Main.Log("Fly spell: " + Status);
        }

        private static void PackLoaded(LocalizationPack __result) => AddStrings(__result);

        private static void AddStrings(LocalizationPack pack)
        {
            if (pack?.Strings == null) return;
            foreach (KeyValuePair<string, string> s in strings)
                if (!pack.Strings.ContainsKey(s.Key)) pack.Strings[s.Key] = s.Value;
        }

        private static void Resolve(LibraryScriptableObject library)
        {
            if (attempted || library.BlueprintsByAssetId == null) return;
            attempted = true;
            CallOfTheWildProblem = VerifyCallOfTheWild(library, out bool present);
            CallOfTheWildVerified = present && CallOfTheWildProblem == null;
            bool requested = (Main.Settings?.FlySpell ?? false) || LabRequested;
            bool taken = library.BlueprintsByAssetId.ContainsKey(SpellSources.FlightFly.AbilityGuid)
                || library.BlueprintsByAssetId.ContainsKey(SpellSources.FlightFly.BuffGuid);
            Registration = FlySpellRules.Plan(requested, taken, CallOfTheWildVerified);
            if (Registration == FlySpellRegistration.Listed || Registration == FlySpellRegistration.RegisteredUnlisted)
            {
                Register(library);
                if (Registration == FlySpellRegistration.Listed) List(library);
            }

            string cotw = present ? (CallOfTheWildVerified ? "Call of the Wild's Fly verified" : "Call of the Wild's Fly not recognized: " + CallOfTheWildProblem) : "no Call of the Wild Fly";
            string own;
            switch (Registration)
            {
                case FlySpellRegistration.Off: own = "Flight's own Fly off (option)"; break;
                case FlySpellRegistration.Refused: own = "Flight's own Fly refused: a project GUID is already taken by another blueprint"; break;
                case FlySpellRegistration.RegisteredUnlisted: own = "Flight's own Fly registered, not listed (a genuine Fly is listed)"; break;
                default:
                    own = "Flight's own Fly registered on " + Listed.Length + " list" + (Listed.Length == 1 ? "" : "s")
                        + (Unlisted.Length == 0 ? "" : "; not on " + string.Join("; ", Unlisted));
                    break;
            }

            Status = cotw + "; " + own;
        }

        // Call of the Wild's Fly counts only as exactly what its mod builds: the identities, a level 3 Sorcerer/Wizard
        // transmutation listed there, a harmless touch spell whose one action applies the FlyBuff for minutes per level from a
        // spell, and the buff's AddFlying from the CallOfTheWild assembly.
        private static string VerifyCallOfTheWild(LibraryScriptableObject library, out bool present)
        {
            SpellSource s = SpellSources.CallOfTheWildFly;
            library.BlueprintsByAssetId.TryGetValue(s.AbilityGuid, out BlueprintScriptableObject a);
            library.BlueprintsByAssetId.TryGetValue(s.BuffGuid, out BlueprintScriptableObject b);
            present = a != null || b != null;
            if (!present) return null;
            var ability = a as BlueprintAbility;
            var buff = b as BlueprintBuff;
            if (ability == null || ability.GetType() != typeof(BlueprintAbility) || ability.name != s.AbilityName || ability.AssetGuid != s.AbilityGuid)
                return "the ability is not " + s.AbilityName;
            if (buff == null || buff.GetType() != typeof(BlueprintBuff) || buff.name != s.BuffName || buff.AssetGuid != s.BuffGuid)
                return "the buff is not " + s.BuffName;
            if (ability.Type != AbilityType.Spell || ability.Range != AbilityRange.Touch || !ability.CanTargetFriends || ability.CanTargetEnemies)
                return "the ability is not a harmless touch spell";
            BlueprintComponent[] parts = ability.ComponentsArray ?? new BlueprintComponent[0];
            if (!parts.OfType<SpellComponent>().Any(c => c.School == SpellSchool.Transmutation)) return "not a transmutation";
            if (!parts.OfType<SpellListComponent>().Any(c => c.SpellList?.AssetGuid == SpellSources.WizardSpellList && c.SpellLevel == s.Level))
                return "not a level " + s.Level + " Sorcerer/Wizard spell";
            var actions = parts.OfType<AbilityEffectRunAction>().SelectMany(r => r.Actions?.Actions ?? new GameAction[0]).ToArray();
            if (actions.Length != 1 || !(actions[0] is ContextActionApplyBuff apply)) return "its effect is not one buff application";
            if (!ReferenceEquals(apply.Buff, buff) || apply.Permanent || apply.UseDurationSeconds || !apply.IsFromSpell || apply.IsNotDispelable
                || apply.DurationValue == null || apply.DurationValue.Rate != DurationRate.Minutes)
                return "its buff application is not the FlyBuff for minutes from a dispellable spell";
            if (!(buff.ComponentsArray ?? new BlueprintComponent[0]).Any(c => c != null && c.GetType().FullName == "CallOfTheWild.AddFlying" && c.GetType().Assembly.GetName().Name == "CallOfTheWild"))
                return "the buff carries no AddFlying of Call of the Wild's";
            var list = library.BlueprintsByAssetId.TryGetValue(SpellSources.WizardSpellList, out BlueprintScriptableObject l) ? l as BlueprintSpellList : null;
            if (list == null || list.SpellsByLevel == null || list.SpellsByLevel.Length <= s.Level || !list.SpellsByLevel[s.Level].Spells.Contains(ability))
                return "it is not on the Sorcerer/Wizard list at level " + s.Level;
            return null;
        }

        private static void Register(LibraryScriptableObject library)
        {
            SpellSource s = SpellSources.FlightFly;
            library.BlueprintsByAssetId.TryGetValue(TemplateGuid, out BlueprintScriptableObject t);
            library.BlueprintsByAssetId.TryGetValue(IconGuid, out BlueprintScriptableObject i);
            var template = t as BlueprintAbility;
            Sprite icon = (i as Kingmaker.Blueprints.Facts.BlueprintUnitFact)?.Icon;

            var buff = ScriptableObject.CreateInstance<BlueprintBuff>();
            buff.name = s.BuffName;
            buff.AssetGuid = s.BuffGuid;
            buff.IsClassFeature = false;
            buff.Stacking = StackingType.Replace;
            buff.Frequency = DurationRate.Rounds;
            // Empty links, as the installed game's buffs without effects carry: the buff's view code loads them unguarded
            // (a null link threw when a save holding the buff was loaded, run 20261218T021334Z).
            buff.FxOnStart = new Kingmaker.ResourceLinks.PrefabLink();
            buff.FxOnRemove = new Kingmaker.ResourceLinks.PrefabLink();
            SetField(typeof(BlueprintBuff), buff, "m_Flags", Enum.ToObject(typeof(BlueprintBuff).GetNestedType("Flags", BindingFlags.NonPublic), 1)); // IsFromSpell
            Describe(buff, icon);
            buff.ComponentsArray = new BlueprintComponent[0];

            var apply = ScriptableObject.CreateInstance<ContextActionApplyBuff>();
            apply.name = "$ContextActionApplyBuff$" + s.AbilityGuid;
            apply.Buff = buff;
            apply.Permanent = false;
            apply.UseDurationSeconds = false;
            apply.IsFromSpell = true;
            apply.IsNotDispelable = false;
            apply.ToCaster = false;
            apply.AsChild = false;
            apply.DurationValue = new ContextDurationValue
            {
                Rate = DurationRate.Minutes,
                DiceType = DiceType.Zero,
                DiceCountValue = new ContextValue { ValueType = ContextValueType.Simple, Value = 0 },
                BonusValue = new ContextValue { ValueType = ContextValueType.Rank, ValueRank = AbilityRankType.Default },
            };

            var run = ScriptableObject.CreateInstance<AbilityEffectRunAction>();
            run.name = "$AbilityEffectRunAction$" + s.AbilityGuid;
            run.SavingThrowType = SavingThrowType.Unknown;
            run.Actions = new ActionList { Actions = new GameAction[] { apply } };
            var school = ScriptableObject.CreateInstance<SpellComponent>();
            school.name = "$SpellComponent$" + s.AbilityGuid;
            school.School = SpellSchool.Transmutation;
            var listed = ScriptableObject.CreateInstance<SpellListComponent>();
            listed.name = "$SpellListComponent$" + s.AbilityGuid;
            listed.SpellList = library.BlueprintsByAssetId.TryGetValue(SpellSources.WizardSpellList, out BlueprintScriptableObject w) ? w as BlueprintSpellList : null;
            listed.SpellLevel = s.Level;

            var ability = ScriptableObject.CreateInstance<BlueprintAbility>();
            ability.name = s.AbilityName;
            ability.AssetGuid = s.AbilityGuid;
            ability.Type = AbilityType.Spell;
            ability.Range = AbilityRange.Touch;
            ability.CanTargetSelf = true;
            ability.CanTargetFriends = true;
            ability.CanTargetEnemies = false;
            ability.CanTargetPoint = false;
            ability.SpellResistance = false;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Touch;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.AvailableMetamagic = template != null ? template.AvailableMetamagic : 0;
            ability.LocalizedDuration = template?.LocalizedDuration ?? new LocalizedString();
            ability.LocalizedSavingThrow = Localized(SavingThrowKey);
            Describe(ability, icon);
            ability.ComponentsArray = listed.SpellList == null
                ? new BlueprintComponent[] { school, run }
                : new BlueprintComponent[] { school, listed, run };

            library.BlueprintsByAssetId[s.BuffGuid] = buff;
            library.GetAllBlueprints().Add(buff);
            library.BlueprintsByAssetId[s.AbilityGuid] = ability;
            library.GetAllBlueprints().Add(ability);
            Buff = buff;
            Ability = ability;
        }

        private static void List(LibraryScriptableObject library)
        {
            var listed = new List<string>();
            var unlisted = new List<string>();
            FieldInfo filtered = typeof(SpellLevelList).GetField("m_SpellsFiltered", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (KeyValuePair<string, string> entry in SpellSources.FlightFlyLists)
            {
                var list = library.BlueprintsByAssetId.TryGetValue(entry.Value, out BlueprintScriptableObject b) ? b as BlueprintSpellList : null;
                int level = SpellSources.FlightFly.Level;
                if (list == null || list.name != entry.Key) { unlisted.Add(entry.Key + " (not found)"); continue; }
                SpellLevelList row = list.SpellsByLevel != null && list.SpellsByLevel.Length > level ? list.SpellsByLevel[level] : null;
                if (row == null || row.SpellLevel != level || row.Spells == null) { unlisted.Add(entry.Key + " (no level " + level + ")"); continue; }
                if (!row.Spells.Contains(Ability)) row.Spells.Add(Ability);
                filtered?.SetValue(row, null); // rebuilt from Spells on next read
                listed.Add(entry.Key);
            }

            Listed = listed.ToArray();
            Unlisted = unlisted.ToArray();
        }

        private static void Describe(Kingmaker.Blueprints.Facts.BlueprintUnitFact fact, Sprite icon)
        {
            SetField(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), fact, "m_DisplayName", Localized(NameKey));
            SetField(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), fact, "m_Description", Localized(DescriptionKey));
            if (icon != null) SetField(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), fact, "m_Icon", icon);
        }

        private static LocalizedString Localized(string key)
        {
            var text = new LocalizedString();
            SetField(typeof(LocalizedString), text, "m_Key", key);
            return text;
        }

        private static void SetField(Type type, object target, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?? throw new MissingFieldException(type.Name, name);
            field.SetValue(target, value);
        }

        /// <summary>
        /// The recognized spell this buff instance comes from, or null. The buff must be the recognized blueprint (Flight's
        /// own only as the exact registered object) and must have been applied by that spell's own ability: Call of the Wild
        /// applies the same FlyBuff from Mass Fly, Overland Flight and copies of Fly in other features, which are not this
        /// spell and are not recognized; a buff added without a spell (no source ability) is not recognized either.
        /// </summary>
        internal static SpellSource SourceOf(Buff buff)
        {
            BlueprintBuff blueprint = buff?.Blueprint;
            SpellSource source = null;
            if (blueprint == null) return null;
            if (Buff != null && ReferenceEquals(blueprint, Buff)) source = SpellSources.FlightFly;
            else if (CallOfTheWildVerified && blueprint.AssetGuid == SpellSources.CallOfTheWildFly.BuffGuid
                && ReferenceEquals(ResourcesLibrary.TryGetBlueprint(SpellSources.CallOfTheWildFly.BuffGuid), blueprint))
                source = SpellSources.CallOfTheWildFly;
            if (source == null) return null;
            BlueprintAbility spell;
            try { spell = buff.Context?.SourceAbility; }
            catch (Exception) { return null; }
            return spell != null && spell.AssetGuid == source.AbilityGuid
                && ReferenceEquals(ResourcesLibrary.TryGetBlueprint(source.AbilityGuid), spell) ? source : null;
        }

        /// <summary>One live Fly effect on a unit: the exact buff instance and what the real cast gave it.</summary>
        internal sealed class Effect
        {
            public Buff Buff;
            public SpellSource Source;
            public UnitEntityData Caster;
            public int CasterLevel;
            public TimeSpan TimeLeft;
            public bool Active;
            public bool Suppressed;
            public bool FromSpell;
            public bool Dispellable;
        }

        /// <summary>Every recognized Fly effect on the unit (active or not), in the buff collection's order.</summary>
        internal static List<Effect> EffectsOn(UnitEntityData unit)
        {
            var found = new List<Effect>();
            if (unit?.Descriptor?.Buffs == null) return found;
            foreach (Buff buff in unit.Descriptor.Buffs.Enumerable)
            {
                SpellSource source = SourceOf(buff);
                if (source == null) continue;
                found.Add(new Effect
                {
                    Buff = buff,
                    Source = source,
                    Caster = buff.Context?.MaybeCaster,
                    CasterLevel = buff.Context?.Params?.CasterLevel ?? 0,
                    TimeLeft = buff.TimeLeft,
                    Active = buff.Active,
                    Suppressed = buff.IsSuppressed,
                    FromSpell = buff.IsFromSpell,
                    Dispellable = !buff.IsNotDispelable,
                });
            }

            return found;
        }
    }
}
