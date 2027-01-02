using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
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
    /// The magical flight spell (Sprint 13). When the blueprint library loads (after every mod's own content, so Call of the
    /// Wild's is already there):
    /// <list type="bullet">
    /// <item>An existing Fly is absent, verified or incompatible (<see cref="ExistingFly"/>). Call of the Wild 1.14.4c's Fly
    /// is verified only by identity and its behaviour-critical graph (<see cref="FlyGraph.Problem"/>): a harmless touch level
    /// 3 Sorcerer/Wizard transmutation whose one action applies its FlyBuff to the target for minutes per caster level from a
    /// dispellable spell, the buff carrying Call of the Wild's own AddFlying. Any other listed Fly, or that one with another
    /// graph, is incompatible: not recognized, and Flight adds no second Fly beside it.</item>
    /// <item>Sprint 14 (<see cref="FlySpellRules.Resolve"/>): Flight's own minimal Fly is registered whenever Flight is
    /// installed, so a save that learned or carries it resolves whatever the options (unless a project ID is occupied,
    /// or left out in the lab's inventory run, <see cref="SuppressFromLab"/>). It is offered
    /// (put on the lists) only when no other Fly is present and the player's experimental spell-flight option is on, or a
    /// lab run asked for it (<see cref="RequestFromLab"/>); the option can be changed in a session (<see cref="Reoffer"/>).
    /// A save that learned it still needs Flight to load (the Stage A missing-mod finding; documented, never stripped). It
    /// is shaped like the installed game's harmless-touch transmutations (Bull's Strength): one standard action through the
    /// game's spell system, a timed spell buff of 1 minute per effective caster level, dispellable. It joins the shared
    /// Sorcerer/Wizard list and any list that is a transmutation subset of it at level 3.</item>
    /// </list>
    /// The library hook removes itself after its one pass; the localization hook is installed only when Flight's own Fly is
    /// registered. Unloading Flight removes both; blueprints already registered stay in the library, so references to them
    /// keep resolving there.
    /// </summary>
    internal static partial class FlySpell
    {
        private static readonly MethodInfo libraryPostfix = typeof(FlySpell).GetMethod(nameof(LibraryLoaded), BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly MethodInfo packPostfix = typeof(FlySpell).GetMethod(nameof(PackLoaded), BindingFlags.NonPublic | BindingFlags.Static);
        private static HarmonyInstance harmony;
        private static MethodInfo loadDictionary, loadPack;
        private static bool attempted;

        /// <summary>Set only by an accepted lab request (<see cref="RequestFromLab"/>) before the library loads.</summary>
        internal static bool LabRequested { get; private set; }

        /// <summary>Set only by an accepted lab request to read the library without Flight's spell (the inventory run).</summary>
        internal static bool LabSuppressed { get; private set; }

        /// <summary>
        /// Whether a Fly effect may be a flight source in this process (Codex R1-F6 of Sprint 13; Sprint 14): a native lab run
        /// whose request was accepted, or the player's experimental spell-flight option (off by default). Otherwise a
        /// recognized effect (a provider's included) is only recognized, never flown on, and no command is drawn for it.
        /// </summary>
        internal static bool FlightAdmitted => FlySpellRules.CanFly(Registration, LabRequested, Main.Settings?.SpellFlight ?? false, FlightApi.Active);

        /// <summary>The isolated test copy's own company identity (the native lab's profile isolation), and its request argument.</summary>
        private const string LabCompany = "KMFlightTest";
        private const string LabRequestArgument = "-kmfRequest=";

        /// <summary>
        /// The native lab's request to register Flight's own Fly for one run. Accepted only in a process the lab launched in
        /// its isolated copy: the launcher's request argument on the command line and the copy's own company identity. Returns
        /// why it was refused, or null when accepted.
        /// </summary>
        internal static string RequestFromLab()
        {
            bool argument = Environment.GetCommandLineArgs().Any(a => a.StartsWith(LabRequestArgument, StringComparison.Ordinal));
            if (!argument || Application.companyName != LabCompany) return "not a native lab run of the isolated copy";
            if (attempted || ResourcesLibrary.LibraryObject != null) return "too late: the blueprint library has already loaded";
            LabRequested = true;
            return null;
        }

        /// <summary>
        /// The native lab inventory's request to read the library without anything of Flight's spell (Sprint 14: Flight's
        /// own Fly is otherwise registered whenever Flight is installed). Accepted only as <see cref="RequestFromLab"/> is.
        /// </summary>
        internal static string SuppressFromLab()
        {
            bool argument = Environment.GetCommandLineArgs().Any(a => a.StartsWith(LabRequestArgument, StringComparison.Ordinal));
            if (!argument || Application.companyName != LabCompany) return "not a native lab run of the isolated copy";
            if (attempted || ResourcesLibrary.LibraryObject != null) return "too late: the blueprint library has already loaded";
            if (LabRequested) return "a lab request for Flight's Fly was already accepted";
            LabSuppressed = true;
            return null;
        }

        public static string Status { get; private set; } = "not resolved yet: the blueprint library is not loaded";

        /// <summary>What happened to Flight's own Fly at library load.</summary>
        public static FlySpellRegistration Registration { get; private set; } = FlySpellRegistration.Off;

        /// <summary>What else the library held: no other Fly, Call of the Wild's verified, or an incompatible one.</summary>
        public static ExistingFly Existing { get; private set; } = ExistingFly.Absent;

        /// <summary>Flight's own Fly ability and buff when registered (the exact objects it put in the library).</summary>
        internal static BlueprintAbility Ability { get; private set; }

        internal static BlueprintAbility VerifiedProvider { get; private set; }

        internal static BlueprintBuff Buff { get; private set; }

        /// <summary>Whether Call of the Wild's Fly passed identity and graph verification at library load.</summary>
        public static bool CallOfTheWildVerified => Existing == ExistingFly.Verified;

        /// <summary>Why an existing Fly is not recognized (null when verified or absent).</summary>
        public static string ExistingProblem { get; private set; }

        /// <summary>The existing Fly's timing and duration-rank facts as read (diagnostics; null when there is none).</summary>
        public static string ExistingFacts { get; private set; }

        /// <summary>The decision at library load (Sprint 14), with the lists Flight's Fly joins when offered.</summary>
        public static FlyResolution Resolution { get; private set; } = new FlyResolution();

        // The lists the resolution chose, as the library objects (for offering and withdrawing in a session).
        private static readonly List<BlueprintSpellList> offerLists = new List<BlueprintSpellList>();

        /// <summary>The lists Flight's Fly is on now at level 3 (names), and the candidate lists it does not join with the reason.</summary>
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
                loadDictionary = typeof(LibraryScriptableObject).GetMethod("LoadDictionary", BindingFlags.Instance | BindingFlags.Public, null, Type.EmptyTypes, null);
                loadPack = typeof(LocalizationManager).GetMethod("LoadPack", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(Locale) }, null);
                if (loadDictionary == null || loadPack == null)
                {
                    Status = "not installed: the library's LoadDictionary or the localization pack loader was not found";
                    return;
                }

                if (ResourcesLibrary.LibraryObject != null) Resolve(ResourcesLibrary.LibraryObject);
                // After every other mod's own library content (Call of the Wild builds its Fly in the same postfix slot).
                if (!attempted) harmony.Patch(loadDictionary, null, new HarmonyMethod(libraryPostfix) { prioritiy = Priority.Last }, null);
            }
            catch (Exception exception)
            {
                Status = "installation failed: " + exception.GetType().Name + ": " + exception.Message;
            }
        }

        /// <summary>Removes the spell's hooks (unload). True when none of them remains; registered blueprints stay.</summary>
        internal static bool Remove()
        {
            if (harmony == null) return true;
            foreach (KeyValuePair<MethodInfo, MethodInfo> hook in new[] { new KeyValuePair<MethodInfo, MethodInfo>(loadDictionary, libraryPostfix), new KeyValuePair<MethodInfo, MethodInfo>(loadPack, packPostfix) })
            {
                try { if (Owned(hook.Key)) harmony.Unpatch(hook.Key, hook.Value); }
                catch (Exception exception) { Main.Log("Fly spell: a hook could not be removed: " + exception.Message); }
            }

            return FlySelection.Remove(harmony) && !Owned(loadDictionary) && !Owned(loadPack);
        }

        // Asked only for a method that has patches: the loader's Harmony asked about a method never patched throws
        // (native run 20261218T033052Z).
        private static bool Owned(MethodInfo method)
        {
            if (method == null || harmony == null || !harmony.GetPatchedMethods().Contains(method)) return false;
            Patches info = harmony.GetPatchInfo(method);
            return info != null && info.Postfixes.Any(p => p.owner == harmony.Id);
        }

        /// <summary>Whether a spell hook of Flight's is installed now (tests): "library", "localization", both or none.</summary>
        internal static string HooksInstalled => (harmony == null ? "" : (Owned(loadDictionary) ? "library " : "") + (Owned(loadPack) ? "localization" : "")).Trim();

        private static void LibraryLoaded(LibraryScriptableObject __instance)
        {
            try { Resolve(__instance); }
            catch (Exception exception) { Status = "failed: " + exception.GetType().Name + ": " + exception.Message; }
            // One pass: the hook goes as soon as it has run.
            try { if (Owned(loadDictionary)) harmony.Unpatch(loadDictionary, libraryPostfix); }
            catch (Exception exception) { Main.Log("Fly spell: the library hook could not be removed: " + exception.Message); }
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
            Existing = ExistingFlyOf(library, out string problem);
            ExistingProblem = problem;
            bool taken = library.BlueprintsByAssetId.ContainsKey(SpellSources.FlightFly.AbilityGuid)
                || library.BlueprintsByAssetId.ContainsKey(SpellSources.FlightFly.BuffGuid);
            List<KeyValuePair<FlyListFacts, BlueprintSpellList>> candidates = CandidateLists(library);
            Resolution = FlySpellRules.Resolve(new FlyResolveFacts
            {
                LabRequested = LabRequested,
                LabSuppressed = LabSuppressed,
                Option = Main.Settings?.SpellFlight ?? false,
                GuidTaken = taken,
                Existing = Existing,
                Lists = candidates.Select(c => c.Key).ToList(),
            }, FlightApi.Active);
            Registration = Resolution.Registration;
            offerLists.Clear();
            // Display names need not be unique. Use the exact input object
            // evaluated by the rule, including the spellbook ownership check.
            if (Resolution.Lists.Length != 0)
                offerLists.AddRange(candidates.Where(c => FlySpellRules.ListRefusal(c.Key) == null).Select(c => c.Value));
            Unlisted = Resolution.Skipped;
            if (Resolution.Registered)
            {
                Register(library, SpellSources.FlightFly);
                if (MassEnabled) ResolveMass(library);
                // Sprint 25 (G1): Overland Flight follows the same ordinary resolution.
                if (MassEnabled) ResolveOverland(library);
                // The spell's text, only now that Flight's own Fly exists: in the current pack and in any pack loaded later.
                AddStrings(LocalizationManager.CurrentPack);
                harmony.Patch(loadPack, null, new HarmonyMethod(packPostfix), null);
                if (Resolution.Offered) Offer(true);
                if (CallOfTheWildVerified || MassProvider != null || OverlandProvider != null) FlySelection.Install(harmony);
            }

            Describe();
        }

        private static void Describe()
        {
            int level = SpellSources.FlightFly.Level;
            string existing = Existing == ExistingFly.Absent ? "no other Fly" : Existing == ExistingFly.Verified ? "Call of the Wild's Fly verified" : "an incompatible Fly is present (" + ExistingProblem + ")";
            string own;
            switch (Registration)
            {
                case FlySpellRegistration.Off: own = "Flight's own Fly not registered (" + Resolution.Reason + ")"; break;
                case FlySpellRegistration.Refused: own = "Flight's own Fly refused: a project GUID is already taken by another blueprint"; break;
                case FlySpellRegistration.Withheld: own = "Flight keeps its Fly for existing saves. New offers and spell flight are disabled"; break;
                case FlySpellRegistration.ListUnavailable: own = "Flight's own Fly registered, not offered: the Sorcerer/Wizard list has no level " + level + " to join"; break;
                case FlySpellRegistration.RegisteredUnlisted: own = "Flight's own Fly registered, not listed (a verified Fly is listed)"; break;
                case FlySpellRegistration.RegisteredNotOffered: own = "Flight's own Fly registered, not offered (" + Resolution.Reason + ")"; break;
                default: own = "Flight's own Fly registered on " + string.Join(", ", Listed) + " at level " + level; break;
            }

            Status = existing + "; " + own;
        }

        // Every native spell list whose level 3 row shares a spell with the Sorcerer/Wizard list's (and that list itself),
        // with the facts the resolution decides on.
        private static List<KeyValuePair<FlyListFacts, BlueprintSpellList>> CandidateLists(LibraryScriptableObject library, int level = 3)
        {
            var found = new List<KeyValuePair<FlyListFacts, BlueprintSpellList>>();
            var wizard = library.BlueprintsByAssetId.TryGetValue(SpellSources.WizardSpellList, out BlueprintScriptableObject w) ? w as BlueprintSpellList : null;
            List<BlueprintAbility> wizardRow = Row(wizard, level);
            var wizardSet = new HashSet<BlueprintAbility>(wizardRow ?? new List<BlueprintAbility>());
            var wizardTransmutations = new HashSet<BlueprintAbility>(wizardSet.Where(IsTransmutation));
            Dictionary<BlueprintSpellList, List<string>> users = ListUsers(library);
            IEnumerable<BlueprintSpellList> all = library.GetAllBlueprints().OfType<BlueprintSpellList>();
            foreach (BlueprintSpellList list in all)
            {
                bool shared = ReferenceEquals(list, wizard) && list.name == "WizardSpellList";
                List<BlueprintAbility> row = Row(list, level);
                if (!shared && (row == null || !row.Any(wizardSet.Contains))) continue;
                List<BlueprintAbility> spells = (row ?? new List<BlueprintAbility>()).Where(x => x != null).ToList();
                found.Add(new KeyValuePair<FlyListFacts, BlueprintSpellList>(new FlyListFacts
                {
                    Name = list.name,
                    Guid = list.AssetGuid,
                    SharedWizardList = shared,
                    HasLevel = row != null,
                    LevelSpells = spells.Count,
                    LevelOnWizardList = spells.Count(wizardSet.Contains),
                    LevelWizardTransmutations = spells.Count(wizardTransmutations.Contains),
                    WizardTransmutations = wizardTransmutations.Count,
                    HoldsFly = level == 7 ? spells.Any(IsNamedMass) : spells.Any(IsNamedFly),
                    UsedBy = users.TryGetValue(list, out List<string> by) ? by.Distinct().ToArray() : new string[0],
                }, list));
            }

            if (wizard == null) found.Add(new KeyValuePair<FlyListFacts, BlueprintSpellList>(new FlyListFacts { Name = "WizardSpellList", Guid = SpellSources.WizardSpellList, SharedWizardList = true }, null));
            return found;
        }

        // What casts from each list: a spellbook's own list (class and archetype spellbooks alike, an archetype's replacement
        // being a spellbook of its own), and a special list a class feature adds to a spellbook (the game's AddSpecialSpellList
        // and AddSpecialSpellListForArchetype components, read by type name and field type, so nothing is assumed of their
        // field names).
        private static Dictionary<BlueprintSpellList, List<string>> ListUsers(LibraryScriptableObject library)
        {
            var users = new Dictionary<BlueprintSpellList, List<string>>();
            void Add(BlueprintSpellList list, string user)
            {
                if (list == null) return;
                if (!users.TryGetValue(list, out List<string> found)) users[list] = found = new List<string>();
                found.Add(user);
            }

            foreach (BlueprintScriptableObject blueprint in library.GetAllBlueprints())
            {
                // Follow the class -> book relationship. Item books (observed on
                // Armag's Blade) have real spell lists too, but no class owns them.
                if (blueprint is BlueprintCharacterClass cls)
                {
                    if (cls.Spellbook != null) Add(cls.Spellbook.SpellList, cls.Spellbook.name);
                    foreach (BlueprintArchetype archetype in cls.Archetypes ?? new BlueprintArchetype[0])
                    {
                        BlueprintSpellbook replacement = archetype?.ReplaceSpellbook;
                        if (replacement != null) Add(replacement.SpellList, replacement.name);
                    }
                }

                // A class feature can replace the book too (Thassilonian schools).
                if (blueprint is BlueprintFeatureReplaceSpellbook feature && feature.Spellbook != null)
                    Add(feature.Spellbook.SpellList, feature.Spellbook.name);

                foreach (BlueprintComponent component in blueprint?.ComponentsArray ?? new BlueprintComponent[0])
                {
                    string type = component?.GetType().Name;
                    if (type != "AddSpecialSpellList" && type != "AddSpecialSpellListForArchetype") continue;
                    foreach (FieldInfo field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        if (typeof(BlueprintSpellList).IsAssignableFrom(field.FieldType)) Add(field.GetValue(component) as BlueprintSpellList, blueprint.name + " (special list)");
                }
            }

            return users;
        }

        private static bool IsTransmutation(BlueprintAbility spell) =>
            spell != null && (spell.ComponentsArray ?? new BlueprintComponent[0]).OfType<SpellComponent>().Any(c => c.School == SpellSchool.Transmutation);

        // A list's spells at one level, or null when it has no such row.
        private static List<BlueprintAbility> Row(BlueprintSpellList list, int level)
        {
            if (list?.SpellsByLevel == null || list.SpellsByLevel.Length <= level) return null;
            SpellLevelList row = list.SpellsByLevel[level];
            return row == null || row.SpellLevel != level || row.Spells == null ? null : row.Spells;
        }

        /// <summary>
        /// Flight activation or the spell-flight option changed in a session (Sprint 14): Flight's own Fly, when it is registered and no
        /// other Fly is present, is put on its lists or taken off them. Characters who already learned it keep it (nothing is
        /// stripped); the change applies to new choices. Returns what was done.
        /// </summary>
        internal static string Reoffer()
        {
            if (MassEnabled) ReofferMass();
            if (MassEnabled) ReofferOverland();
            if (Ability == null || !(Registration == FlySpellRegistration.Listed || Registration == FlySpellRegistration.RegisteredNotOffered))
                return "not changed: " + Status;
            bool offer = FlySpellRules.Admitted(LabRequested, Main.Settings.SpellFlight, FlightApi.Active);
            Resolution.Reason = !FlightApi.Active ? "Flight is disabled" : offer ? "spell flight enabled" : "the spell-flight option is off";
            Offer(offer);
            Registration = offer ? FlySpellRegistration.Listed : FlySpellRegistration.RegisteredNotOffered;
            Resolution.Registration = Registration;
            Resolution.Offered = offer;
            Describe();
            return Status;
        }

        // The other Fly the library holds, if any: Call of the Wild's (verified or not), or any other ability on the
        // Sorcerer/Wizard list named Fly (never Flight's own, which is not registered yet).
        private static ExistingFly ExistingFlyOf(LibraryScriptableObject library, out string problem)
        {
            problem = null;
            SpellSource s = SpellSources.CallOfTheWildFly;
            library.BlueprintsByAssetId.TryGetValue(s.AbilityGuid, out BlueprintScriptableObject a);
            library.BlueprintsByAssetId.TryGetValue(s.BuffGuid, out BlueprintScriptableObject b);
            var list = library.BlueprintsByAssetId.TryGetValue(SpellSources.WizardSpellList, out BlueprintScriptableObject l) ? l as BlueprintSpellList : null;
            var others = (list?.SpellsByLevel ?? new SpellLevelList[0]).Where(r => r?.Spells != null).SelectMany(r => r.Spells)
                .Where(x => x != null && !ReferenceEquals(x, a) && IsNamedFly(x)).Select(x => x.name).Distinct().ToList();
            if (a == null && b == null)
            {
                if (others.Count == 0) return ExistingFly.Absent;
                problem = "another Fly is listed: " + string.Join(", ", others.ToArray());
                return ExistingFly.Incompatible;
            }

            FlyGraphFacts facts = Facts(a as BlueprintAbility, b as BlueprintBuff, list, s);
            var ability = a as BlueprintAbility;
            ExistingFacts = "action " + ability?.ActionType + (ability != null && ability.IsFullRoundAction ? " full-round" : "") + "; standard " + facts.StandardAction
                + "; duration rank is the caster level " + facts.DurationRankIsCasterLevel + "; rank configs [" + string.Join(", ", facts.RankConfigs ?? new string[0]) + "]";
            problem = FlyGraph.Problem(facts, s.Level);
            if (problem == null && others.Count > 0) problem = "another Fly is listed beside it: " + string.Join(", ", others.ToArray());
            if (problem == null) VerifiedProvider = ability;
            return problem == null ? ExistingFly.Verified : ExistingFly.Incompatible;
        }

        private static bool IsNamedFly(BlueprintAbility ability)
        {
            string name = ability.name ?? "";
            string shown;
            try { shown = ability.Name; }
            catch (Exception) { shown = null; }
            return name == "Fly" || name == "FlyAbility" || string.Equals(shown, "Fly", StringComparison.OrdinalIgnoreCase);
        }

        // The ability's rank configs for one rank type: the cast's ranks start at its caster level (AbilityExecutionContext),
        // and a config for that rank replaces it; only none, or one that is the caster level as is, keeps it the caster level.
        private static bool RankIsCasterLevel(BlueprintComponent[] parts, AbilityRankType rank)
        {
            var configs = parts.OfType<Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig>().Where(c => Equals(Field(c, "m_Type"), rank)).ToList();
            if (configs.Count == 0) return true;
            if (configs.Count != 1) return false;
            object c0 = configs[0];
            return Field(c0, "m_BaseValueType")?.ToString() == "CasterLevel" && Field(c0, "m_Progression")?.ToString() == "AsIs"
                && Equals(Field(c0, "m_UseMin"), false) && Equals(Field(c0, "m_UseMax"), false);
        }

        private static object Field(object target, string name) =>
            target?.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(target);

        // Each rank config on the ability, as "type:base:progression:min:max" (the survey's record of the duration rank).
        private static string[] RankConfigs(BlueprintComponent[] parts) =>
            parts.OfType<Kingmaker.UnitLogic.Mechanics.Components.ContextRankConfig>().Select(c => Field(c, "m_Type") + ":" + Field(c, "m_BaseValueType") + ":" + Field(c, "m_Progression")
                + ":" + (Equals(Field(c, "m_UseMin"), true) ? Field(c, "m_Min") : "-") + ":" + (Equals(Field(c, "m_UseMax"), true) ? Field(c, "m_Max") : "-")).ToArray();

        /// <summary>The facts <see cref="FlyGraph.Problem"/> decides on, read from the library's objects.</summary>
        internal static FlyGraphFacts Facts(BlueprintAbility ability, BlueprintBuff buff, BlueprintSpellList list, SpellSource expected)
        {
            var f = new FlyGraphFacts
            {
                AbilityIdentity = ability != null && ability.GetType() == typeof(BlueprintAbility) && ability.name == expected.AbilityName && ability.AssetGuid == expected.AbilityGuid,
                BuffIdentity = buff != null && buff.GetType() == typeof(BlueprintBuff) && buff.name == expected.BuffName && buff.AssetGuid == expected.BuffGuid,
            };
            if (ability == null || buff == null) return f;
            f.IsSpell = ability.Type == AbilityType.Spell;
            f.StandardAction = ability.ActionType == UnitCommand.CommandType.Standard && !ability.IsFullRoundAction;
            f.TouchRange = ability.Range == AbilityRange.Touch;
            f.PersonalRange = ability.Range == AbilityRange.Personal;
            f.TargetsSelf = ability.CanTargetSelf;
            f.TargetsFriends = ability.CanTargetFriends;
            f.TargetsEnemies = ability.CanTargetEnemies;
            f.TargetsPoint = ability.CanTargetPoint;
            BlueprintComponent[] parts = ability.ComponentsArray ?? new BlueprintComponent[0];
            f.Transmutation = parts.OfType<SpellComponent>().Any(c => c.School == SpellSchool.Transmutation);
            f.ListComponentLevel = parts.OfType<SpellListComponent>().Where(c => c.SpellList?.AssetGuid == SpellSources.WizardSpellList).Select(c => (int?)c.SpellLevel).FirstOrDefault();
            f.Listed = list?.SpellsByLevel != null && list.SpellsByLevel.Length > expected.Level && list.SpellsByLevel[expected.Level]?.Spells != null
                && list.SpellsByLevel[expected.Level].Spells.Contains(ability);
            AbilityEffectRunAction[] runs = parts.OfType<AbilityEffectRunAction>().ToArray();
            GameAction[] actions = runs.SelectMany(r => r.Actions?.Actions ?? new GameAction[0]).ToArray();
            f.RunActions = runs.Length;
            f.Actions = actions.Length;
            var apply = actions.Length == 1 ? actions[0] as ContextActionApplyBuff : null;
            f.AppliesTheBuff = apply != null && ReferenceEquals(apply.Buff, buff);
            if (apply != null)
            {
                f.ToCaster = apply.ToCaster;
                f.Permanent = apply.Permanent;
                f.FixedSeconds = apply.UseDurationSeconds;
                f.FromSpell = apply.IsFromSpell;
                f.NotDispelable = apply.IsNotDispelable;
                f.DurationRate = apply.DurationValue?.Rate.ToString();
                ContextDurationValue d = apply.DurationValue;
                f.DurationScalesWithCasterLevel = d != null && d.BonusValue != null && d.BonusValue.ValueType == ContextValueType.Rank
                    && (d.DiceType == DiceType.Zero || d.DiceCountValue == null || (d.DiceCountValue.IsValueSimple && d.DiceCountValue.Value == 0));
                f.DurationRankIsCasterLevel = d?.BonusValue != null && RankIsCasterLevel(parts, d.BonusValue.ValueRank);
            }

            f.RankConfigs = RankConfigs(parts);
            f.BuffFlies = (buff.ComponentsArray ?? new BlueprintComponent[0]).Any(c => c != null && c.GetType().FullName == "CallOfTheWild.AddFlying" && c.GetType().Assembly.GetName().Name == "CallOfTheWild");
            return f;
        }

        private static void Register(LibraryScriptableObject library, SpellSource s)
        {
            bool mass = s == SpellSources.FlightMass;
            bool overland = s == SpellSources.FlightOverland;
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
            Describe(buff, icon, mass, overland);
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
                Rate = mass ? DurationRate.TenMinutes : overland ? DurationRate.Hours : DurationRate.Minutes,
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
            ability.Range = mass ? AbilityRange.Close : overland ? AbilityRange.Personal : AbilityRange.Touch;
            ability.CanTargetSelf = !mass;
            ability.CanTargetFriends = !mass && !overland;
            ability.CanTargetEnemies = false;
            ability.CanTargetPoint = mass;
            ability.SpellResistance = false;
            ability.Animation = mass ? UnitAnimationActionCastSpell.CastAnimationStyle.Point
                : overland ? UnitAnimationActionCastSpell.CastAnimationStyle.Self : UnitAnimationActionCastSpell.CastAnimationStyle.Touch;
            ability.ActionType = UnitCommand.CommandType.Standard;
            ability.AvailableMetamagic = template != null ? template.AvailableMetamagic : 0;
            ability.LocalizedDuration = mass ? Localized(MassDurationKey) : overland ? Localized(OverlandDurationKey) : template?.LocalizedDuration ?? new LocalizedString();
            ability.LocalizedSavingThrow = Localized(SavingThrowKey);
            Describe(ability, icon, mass, overland);
            var components = new List<BlueprintComponent> { school };
            if (listed.SpellList != null) components.Add(listed);
            components.Add(run);
            if (mass)
            {
                var area = ScriptableObject.CreateInstance<MassFlyArea>();
                area.name = "$MassFlyArea$" + s.AbilityGuid;
                SetField(typeof(AbilityTargetsAround), area, "m_Radius", new Kingmaker.Utility.Feet(30));
                SetField(typeof(AbilityTargetsAround), area, "m_TargetType", TargetType.Ally);
                components.Add(area);
            }
            ability.ComponentsArray = components.ToArray();

            library.BlueprintsByAssetId[s.BuffGuid] = buff;
            library.GetAllBlueprints().Add(buff);
            library.BlueprintsByAssetId[s.AbilityGuid] = ability;
            library.GetAllBlueprints().Add(ability);
            if (mass) { MassBuff = buff; MassAbility = ability; }
            else if (overland) { OverlandBuff = buff; OverlandAbility = ability; }
            else { Buff = buff; Ability = ability; }
        }

        // Puts Flight's own Fly on the chosen lists at level 3, or takes it off them.
        private static void Offer(bool offer)
        {
            var listed = new List<string>();
            foreach (BlueprintSpellList list in offerLists)
            {
                SpellLevelList row = list?.SpellsByLevel?[SpellSources.FlightFly.Level];
                if (row?.Spells == null) continue;
                // Do not disturb the ordering or ownership of any unrelated entry.
                if (offer && !row.Spells.Contains(Ability)) row.Spells.Add(Ability);
                if (!offer) row.Spells.RemoveAll(spell => spell == Ability);
                // Rebuilt from Spells on next read.
                typeof(SpellLevelList).GetField("m_SpellsFiltered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(row, null);
                if (row.Spells.Contains(Ability)) listed.Add(list.name);
            }

            Listed = listed.ToArray();
        }

        private static void Describe(Kingmaker.Blueprints.Facts.BlueprintUnitFact fact, Sprite icon, bool mass, bool overland = false)
        {
            SetField(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), fact, "m_DisplayName", Localized(mass ? MassNameKey : overland ? OverlandNameKey : NameKey));
            SetField(typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact), fact, "m_Description", Localized(mass ? MassDescriptionKey : overland ? OverlandDescriptionKey : DescriptionKey));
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
            try
            {
                var blueprint = buff?.Blueprint;
                if (blueprint == null || !SpellSources.IsSpellBuff(blueprint.AssetGuid) || !buff.IsFromSpell) return null;
                BlueprintAbility spell = buff.Context?.SourceAbility;
                SpellSource source = SpellSources.ByPair(spell?.AssetGuid, blueprint.AssetGuid);
                if (source == null || !ReferenceEquals(ResourcesLibrary.TryGetBlueprint(source.AbilityGuid), spell)
                    || !ReferenceEquals(ResourcesLibrary.TryGetBlueprint(source.BuffGuid), blueprint)) return null;
                if (source == SpellSources.FlightFly && ReferenceEquals(blueprint, Buff) && ReferenceEquals(spell, Ability)) return source;
                if (source == SpellSources.CallOfTheWildFly && CallOfTheWildVerified && ReferenceEquals(spell, VerifiedProvider)) return source;
                if (MassEnabled && SpellSources.IsOverland(source)) return OverlandSourceOf(source, blueprint, spell);
                if (MassEnabled && MassGraphReady)
                {
                    if (source == SpellSources.FlightMass && ReferenceEquals(blueprint, MassBuff) && ReferenceEquals(spell, MassAbility)) return source;
                    if (source == SpellSources.CallOfTheWildMass && ReferenceEquals(spell, MassProvider)
                        && ReferenceEquals(blueprint, MassProviderBuff)) return source;
                }
                return null;
            }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// The facts of the valid-cast decision (FlySpellRules.CastRefusal) for this exact buff instance, all from the instance
        /// itself and its own context: the same reading for a new takeoff's source selection and for a cold resume.
        /// </summary>
        internal static FlyCastFacts CastFacts(Buff buff)
        {
            UnitEntityData caster = null;
            int level = 0;
            string ability = null, recipient = null;
            try
            {
                caster = buff?.Context?.MaybeCaster;
                level = buff?.Context?.Params?.CasterLevel ?? 0;
                ability = buff?.Context?.SourceAbility?.AssetGuid;
                recipient = buff?.Owner?.Unit?.UniqueId;
            }
            catch (Exception)
            {
                // An unreadable context is no cast: the facts stay unresolved and the effect is refused.
            }

            return new FlyCastFacts
            {
                Recognized = SourceOf(buff) != null,
                CasterLevel = level,
                CasterResolved = caster != null && caster.IsInGame,
                Active = buff != null && buff.Active,
                Suppressed = buff == null || buff.IsSuppressed,
                Remaining = buff?.TimeLeft ?? TimeSpan.Zero,
                Admitted = FlightAdmitted,
                Ability = ability,
                Caster = caster?.UniqueId,
                Recipient = recipient,
            };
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
