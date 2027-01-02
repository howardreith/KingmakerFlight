using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>Who owns a magical flight spell's blueprints.</summary>
    public enum SpellOwner
    {
        /// <summary>Flight's own minimal Fly, registered under project-owned GUIDs (<see cref="SpellSources.FlightFly"/>).</summary>
        Flight,

        /// <summary>Call of the Wild 1.14.4c's Fly (its FlyAbility and FlyBuff), recognized by identity and verified graph.</summary>
        CallOfTheWild,
    }

    /// <summary>
    /// One magical flight spell (Sprint 13): the spell ability, the timed buff its cast applies, and its level on the
    /// Sorcerer/Wizard list. Unlike a Wings source it has no toggle: the spell's buff, applied by a real cast, is what
    /// authorizes flight, and the flight is bound to that exact buff instance.
    /// </summary>
    public sealed class SpellSource
    {
        public SpellSource(SpellOwner owner, string abilityName, string abilityGuid, string buffName, string buffGuid, int level)
        {
            Owner = owner;
            AbilityName = abilityName;
            AbilityGuid = abilityGuid;
            BuffName = buffName;
            BuffGuid = buffGuid;
            Level = level;
        }

        public SpellOwner Owner { get; }
        public string AbilityName { get; }
        public string AbilityGuid { get; }
        public string BuffName { get; }
        public string BuffGuid { get; }

        /// <summary>The spell's level on the Sorcerer/Wizard list.</summary>
        public int Level { get; }
    }

    /// <summary>Identity catalog for the flight spells, separate from Wings. Native eligibility
    /// also requires registration, an admitted graph and a valid cast on the right unit.</summary>
    public static class SpellSources
    {
        /// <summary>Flight's own Fly: project-owned GUIDs, never reused for anything else.</summary>
        public static readonly SpellSource FlightFly = new SpellSource(SpellOwner.Flight,
            "KingmakerFlightFlyAbility", "5c121d81ab314118ae6ef78c45a4fd1a",
            "KingmakerFlightFlyBuff", "eae06c421c3247f0ac74878c44dd27ef", 3);

        /// <summary>Call of the Wild 1.14.4c's Fly (names and GUIDs from the mod's own blueprint registry).</summary>
        public static readonly SpellSource CallOfTheWildFly = new SpellSource(SpellOwner.CallOfTheWild,
            "FlyAbility", "e70ed627e4ea48ceb44bb9c314d99994",
            "FlyBuff", "bc91b41bb7ff4e7b886dc96c171dd5fb", 3);

        public static readonly SpellSource FlightMass = new SpellSource(SpellOwner.Flight,
            "KingmakerFlightMassFlyAbility", "e0b0e5601bd3402fb2025ba9935c2fb6",
            "KingmakerFlightMassFlyBuff", "4b06cfe9f2484ec0973658834ffd4a2c", 7);

        // The catalog identifies possible parents. A native graph and its actual object
        // references must also be verified before any effect can be used for flight.
        public static readonly SpellSource CallOfTheWildMass = new SpellSource(SpellOwner.CallOfTheWild,
            "FlyMassAbility", "fc8b00640b5d409abce2f12678e9a9ac", "FlyBuff", CallOfTheWildFly.BuffGuid, 7);

        /// <summary>
        /// Sprint 25 (G1): Flight's own Overland Flight (project-owned GUIDs, new in this draft), the fifth-level personal spell
        /// offered only when no provider supplies one.
        /// </summary>
        public static readonly SpellSource FlightOverland = new SpellSource(SpellOwner.Flight,
            "KingmakerFlightOverlandFlightAbility", "b1bb9cc01fdd442fb70d7c6c7b7d9cbf",
            "KingmakerFlightOverlandFlightBuff", "a92f759556bc4999a4443d72d3b5c31f", 5);

        /// <summary>Call of the Wild 1.14.4c's Overland Flight: its own ability on the shared FlyBuff (s25-0's inventory).</summary>
        public static readonly SpellSource CallOfTheWildOverland = new SpellSource(SpellOwner.CallOfTheWild,
            "OverlandFlightAbility", "3433e2f772c647df9bf0ac09d0a483d9", "FlyBuff", CallOfTheWildFly.BuffGuid, 5);

        private static readonly SpellSource[] all = { FlightFly, CallOfTheWildFly, FlightMass, CallOfTheWildMass, FlightOverland, CallOfTheWildOverland };

        /// <summary>Whether the source is an Overland Flight (Flight's or the provider's): its own speed and duration.</summary>
        public static bool IsOverland(SpellSource source) => source == FlightOverland || source == CallOfTheWildOverland;

        public static readonly IReadOnlyList<SpellSource> All = new ReadOnlyCollection<SpellSource>(all);

        // Plain loops over the array (Sprint 17, S17-5): these run every frame for an airborne flyer's source check.
        public static bool IsSpellBuff(string guid)
        {
            for (int i = 0; i < all.Length; i++)
                if (all[i].BuffGuid == guid) return true;
            return false;
        }

        public static SpellSource ByBuffGuid(string guid)
        {
            SpellSource match = null;
            foreach (var spell in All)
            {
                if (spell.BuffGuid != guid) continue;
                if (match != null) return null;
                match = spell;
            }
            return match;
        }

        public static SpellSource ByPair(string ability, string buff)
        {
            var spell = ByAbilityGuid(ability);
            return spell != null && spell.BuffGuid == buff ? spell : null;
        }

        public static SpellSource ByAbilityGuid(string guid)
        {
            for (int i = 0; i < all.Length; i++)
                if (string.Equals(all[i].AbilityGuid, guid, StringComparison.Ordinal)) return all[i];
            return null;
        }

        /// <summary>The Sorcerer/Wizard spell list (the game has no separate Sorcerer list).</summary>
        public const string WizardSpellList = "ba0401fdeb4062f40a7aa95b6f07fe89";

        /// <summary>
        /// The one list Flight's Fly joins, at level 3: the shared Sorcerer/Wizard list (the enrolled boundary). No other list
        /// is touched, so the transmutation specialist's and the Thassilonian lists, which the game builds as data of their
        /// own, do not offer it (a documented limitation).
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> FlightFlyLists = new ReadOnlyCollection<KeyValuePair<string, string>>(new[]
        {
            new KeyValuePair<string, string>("WizardSpellList", WizardSpellList),
        });

        /// <summary>The spellbooks whose spell list is the Sorcerer/Wizard list in the installed game (Sprint 13 inventory).</summary>
        public static readonly IReadOnlyList<string> WizardListSpellbooks = new ReadOnlyCollection<string>(new[]
        {
            "WizardSpellbook", "SorcererSpellbook", "SageSpellbook", "EmpyrealSpellbook", "EldritchScoundrelSpellbook",
        });
    }

    /// <summary>What Flight does with its own Fly when the blueprint library loads.</summary>
    public enum FlySpellRegistration
    {
        /// <summary>The option is off: nothing is registered or listed.</summary>
        Off,

        /// <summary>The blueprints are registered and the spell joins the Sorcerer/Wizard lists.</summary>
        Listed,

        /// <summary>
        /// A genuine Fly (Call of the Wild's) is already on the lists: Flight's blueprints are registered (so a reference an
        /// earlier save holds still resolves) but not listed, so a caster never sees two Flies.
        /// </summary>
        RegisteredUnlisted,

        /// <summary>A GUID is already taken by another object: nothing of Flight's Fly is registered or listed.</summary>
        Refused,

        /// <summary>
        /// A Fly that could not be verified is already present (Call of the Wild's with another graph, or another listed
        /// Fly). Keep the definitions for existing saves. Withhold new choices and spatial admission.
        /// </summary>
        Withheld,

        /// <summary>
        /// The Sorcerer/Wizard list is missing or has no level 3: Flight's blueprints are registered (a save that holds them
        /// still resolves) but there is no list to offer the spell on.
        /// </summary>
        ListUnavailable,

        /// <summary>
        /// Sprint 14: no other Fly is present and Flight's own is registered (a save that holds it resolves whatever the
        /// option), but it is not offered: the spell-flight option is off and no lab run asked for it.
        /// </summary>
        RegisteredNotOffered,
    }

    /// <summary>One native spell list as the library holds it at load, for the decision which lists Flight's Fly joins.</summary>
    public sealed class FlyListFacts
    {
        public string Name;
        public string Guid;

        /// <summary>The shared Sorcerer/Wizard list (<see cref="SpellSources.WizardSpellList"/>).</summary>
        public bool SharedWizardList;

        /// <summary>The list has a row for spell level 3.</summary>
        public bool HasLevel;

        /// <summary>The spells on its level 3 row.</summary>
        public int LevelSpells;

        /// <summary>How many spells on its level 3 row are also on the Sorcerer/Wizard list at level 3.</summary>
        public int LevelOnWizardList;

        /// <summary>How many of the Sorcerer/Wizard list's level 3 transmutations are on its level 3 row.</summary>
        public int LevelWizardTransmutations;

        /// <summary>How many transmutations the Sorcerer/Wizard list has at level 3.</summary>
        public int WizardTransmutations;

        /// <summary>A Fly (by name) is already on its level 3 row.</summary>
        public bool HoldsFly;

        /// <summary>
        /// What in the game data uses this list for casting: a class or archetype spellbook's own list ("WizardSpellbook"), or
        /// a special list a class feature adds to a spellbook ("TransmutationSchoolBaseFeature (special list)"). Empty for a
        /// list used only by an item or scripted ability, even when it has a spellbook of its own.
        /// </summary>
        public string[] UsedBy = new string[0];
    }

    /// <summary>What the library and the options held when it loaded, for Flight's own Fly.</summary>
    public sealed class FlyResolveFacts
    {
        /// <summary>A native lab run asked for Flight's Fly (offered whatever the option).</summary>
        public bool LabRequested;

        /// <summary>A native lab run asked to read the library without anything of Flight's spell (the inventory).</summary>
        public bool LabSuppressed;

        /// <summary>The player's spell-flight option (Sprint 14, experimental, off by default).</summary>
        public bool Option;

        /// <summary>Either project-owned GUID already resolves to another object.</summary>
        public bool GuidTaken;

        public ExistingFly Existing;

        /// <summary>The candidate lists: the Sorcerer/Wizard list and every list whose level 3 row shares a spell with it.</summary>
        public IList<FlyListFacts> Lists = new List<FlyListFacts>();
    }

    /// <summary>The decision for Flight's own Fly: registered or not, offered or not, on which lists, and why.</summary>
    public sealed class FlyResolution
    {
        public FlySpellRegistration Registration;

        /// <summary>Flight's blueprints are put in the library (saves that hold them resolve).</summary>
        public bool Registered;

        /// <summary>Flight's Fly is on <see cref="Lists"/> now (a caster can learn it).</summary>
        public bool Offered;

        /// <summary>The lists Flight's Fly joins when offered (names), whether or not it is offered now.</summary>
        public string[] Lists = new string[0];

        /// <summary>The candidate lists it does not join, as "name: reason".</summary>
        public string[] Skipped = new string[0];

        /// <summary>Who uses each list it joins, as "name: spellbook, spellbook (special list)" (the same order as <see cref="Lists"/>).</summary>
        public string[] Owners = new string[0];

        public string Reason;
    }

    /// <summary>What the library holds besides Flight's own Fly when it loads.</summary>
    public enum ExistingFly
    {
        /// <summary>No other Fly is present.</summary>
        Absent,

        /// <summary>Call of the Wild's Fly, verified by identity and graph (<see cref="FlyGraph.Problem"/>).</summary>
        Verified,

        /// <summary>A Fly is present that is not verified: it is neither recognized nor joined by a second one.</summary>
        Incompatible,
    }

    /// <summary>One Fly effect instance as the game holds it now (read by the native layer for the valid-cast decision).</summary>
    public struct FlyCastFacts
    {
        /// <summary>The recognized spell's buff, applied by that spell's own ability.</summary>
        public bool Recognized;

        /// <summary>The caster level of the effect's own context (the cast's effective level).</summary>
        public int CasterLevel;

        /// <summary>The effect's caster resolves to a unit in this game.</summary>
        public bool CasterResolved;

        public bool Active;
        public bool Suppressed;
        public TimeSpan Remaining;

        /// <summary>Spell flight is admitted in this game.</summary>
        public bool Admitted;

        /// <summary>The ability that cast the effect, its caster's and its recipient's unique ids (null when unreadable).</summary>
        public string Ability, Caster, Recipient;
    }

    /// <summary>The behaviour-critical facts of an existing Fly spell as the library holds it (read by the native layer).</summary>
    public struct FlyGraphFacts
    {
        /// <summary>The ability is exactly the game's ability type, with the expected name and GUID.</summary>
        public bool AbilityIdentity;

        /// <summary>The buff is exactly the game's buff type, with the expected name and GUID.</summary>
        public bool BuffIdentity;

        public bool IsSpell;

        /// <summary>Cast as one standard action (not swift, move, free or full-round).</summary>
        public bool StandardAction;

        public bool TouchRange;
        /// <summary>Sprint 25: the ability's range is Personal (Overland Flight).</summary>
        public bool PersonalRange;
        public bool TargetsSelf;
        public bool TargetsFriends;
        public bool TargetsEnemies;
        public bool TargetsPoint;
        public bool Transmutation;

        /// <summary>The level of the ability's own list component for the Sorcerer/Wizard list (null: none).</summary>
        public int? ListComponentLevel;

        /// <summary>The ability is on the Sorcerer/Wizard list at its level.</summary>
        public bool Listed;

        /// <summary>How many effect components run actions, and how many actions they run together.</summary>
        public int RunActions;
        public int Actions;

        /// <summary>The single action applies exactly the expected buff.</summary>
        public bool AppliesTheBuff;

        public bool ToCaster;
        public bool Permanent;
        public bool FixedSeconds;
        public bool FromSpell;
        public bool NotDispelable;

        /// <summary>The duration's rate ("Minutes" for Fly).</summary>
        public string DurationRate;

        /// <summary>The duration's value is the cast's rank, with no fixed dice.</summary>
        public bool DurationScalesWithCasterLevel;

        /// <summary>
        /// That rank is the caster level as is: no rank config for it on the ability (the cast's ranks start at its caster
        /// level), or one whose base value is the caster level with no progression, minimum or maximum.
        /// </summary>
        public bool DurationRankIsCasterLevel;

        /// <summary>The buff carries Call of the Wild's own AddFlying (from that mod's assembly).</summary>
        public bool BuffFlies;

        /// <summary>The ability's rank configs as read (diagnostics: "type:base:progression:min:max").</summary>
        public string[] RankConfigs;
    }

    /// <summary>Whether an existing Fly behaves as PF1 Fly where Flight depends on it (Sprint 13 R1-F4: fail closed).</summary>
    public static class FlyGraph
    {
        /// <summary>Null when the facts are those of a harmless-touch level <paramref name="level"/> Fly; otherwise the first problem.</summary>
        public static string Problem(FlyGraphFacts f, int level)
        {
            string why = EffectProblem(f, level, "Minutes", true);
            if (why != null) return why;
            if (!f.TouchRange || !f.TargetsFriends || !f.TargetsSelf || f.TargetsEnemies || f.TargetsPoint)
                return "the ability is not a harmless touch on self or an ally";
            return null;
        }

        internal static string EffectProblem(FlyGraphFacts f, int level, string rate, bool provider)
        {
            if (!f.AbilityIdentity) return "the ability is not the expected one";
            if (!f.BuffIdentity) return "the buff is not the expected one";
            if (!f.IsSpell) return "the ability is not a spell";
            if (!f.StandardAction) return "the spell is not cast as one standard action";
            if (!f.Transmutation) return "not a transmutation";
            if (f.ListComponentLevel != level) return "not a level " + level + " Sorcerer/Wizard spell";
            if (!f.Listed) return "not on the Sorcerer/Wizard list at level " + level;
            if (f.RunActions != 1 || f.Actions != 1 || !f.AppliesTheBuff) return "its effect is not one application of its buff";
            if (f.ToCaster) return "its buff goes to the caster, not the target";
            if (f.Permanent || f.FixedSeconds || f.DurationRate != rate || !f.DurationScalesWithCasterLevel || !f.DurationRankIsCasterLevel)
                return "its duration is not " + (rate == "Minutes" ? "minutes" : rate == "Hours" ? "hours" : "ten minutes") + " per caster level";
            if (!f.FromSpell || f.NotDispelable) return "its buff is not a dispellable spell effect";
            if (provider && !f.BuffFlies) return "its buff carries no AddFlying of Call of the Wild's";
            return null;
        }
    }

    /// <summary>
    /// Sprint 25 (G1): Overland Flight's rules that do not need the game. A fifth-level personal transmutation lasting one hour per
    /// caster level; the caster alone flies, at 40 feet per move, or 30 in medium or heavy armor or with a medium or heavy load
    /// (PF1 Overland Flight). Its maneuverability and caster-level Fly modifier follow the Fly spell's.
    /// </summary>
    public static class OverlandFlight
    {
        public const int Level = 5;

        public static int SpeedFeet(bool mediumOrHeavyArmor, bool mediumOrHeavyLoad) => mediumOrHeavyArmor || mediumOrHeavyLoad ? 30 : 40;

        public static TimeSpan Duration(int casterLevel) => TimeSpan.FromHours(Math.Max(0, casterLevel));

        /// <summary>Why the ability is not this spell, or null: a personal, self-only spell whose effect is the Fly spell's own shape.</summary>
        public static string GraphProblem(FlyGraphFacts f, bool provider)
        {
            if (!f.PersonalRange) return "not a personal spell";
            if (!f.TargetsSelf || f.TargetsFriends || f.TargetsEnemies || f.TargetsPoint) return "not cast on the caster alone";
            return FlyGraph.EffectProblem(f, Level, "Hours", provider);
        }
    }

    /// <summary>The Fly spell's rules that do not need the game (Sprint 13).</summary>
    public static class FlySpellRules
    {
        // The option controls flight, never whether a learned spell already paid for this choice.
        // Both identities come from one library resolution. The predicate belongs to the receiving book.
        public static bool DuplicateChoice<T>(bool active, FlySpellRegistration registration, T standalone,
            T verifiedProvider, T choice, Func<T, bool> knownHere) where T : class
            => active && registration == FlySpellRegistration.RegisteredUnlisted
                && standalone != null && verifiedProvider != null && ReferenceEquals(choice, verifiedProvider)
                && knownHere(standalone);

        /// <summary>
        /// Sprint 14: the one decision for Flight's own Fly, kept as three separate concerns.
        /// <list type="number">
        /// <item>Registration, so a save that holds Flight's Fly resolves: whenever Flight is installed, whatever the option,
        /// except when a project GUID is already taken (refused) or in the lab's inventory run that reads the library without
        /// anything of Flight's spell.</item>
        /// <item>Offering, so a caster can learn it: only when no other Fly is present (a verified provider's Fly is the spell
        /// and Flight's is never listed beside it) and the player's option is on or a lab run asked for it; on the shared
        /// Sorcerer/Wizard list and on any list a class or archetype spellbook uses that is drawn from it and accepts its
        /// transmutations (a transmutation specialist's list, a Thassilonian list whose school does not oppose transmutation),
        /// never on a list that already holds a Fly or that no spellbook uses.</item>
        /// <item>Flight on the spell is <see cref="Admitted"/>, decided separately.</item>
        /// </list>
        /// </summary>
        public static FlyResolution Resolve(FlyResolveFacts f, bool active = true)
        {
            var r = new FlyResolution();
            if (f.LabSuppressed)
            {
                r.Registration = FlySpellRegistration.Off;
                r.Reason = "the lab's inventory reads the library without Flight's spell";
                return r;
            }

            if (f.GuidTaken)
            {
                r.Registration = FlySpellRegistration.Refused;
                r.Reason = "a project GUID is already taken by another blueprint";
                return r;
            }

            // An ambiguous provider must never invalidate existing references
            // to our independent, unoccupied project IDs.
            r.Registered = true;
            if (f.Existing == ExistingFly.Incompatible)
            {
                r.Registration = FlySpellRegistration.Withheld;
                r.Reason = "a Fly that could not be verified is present";
                return r;
            }

            if (f.Existing == ExistingFly.Verified)
            {
                r.Registration = FlySpellRegistration.RegisteredUnlisted;
                r.Reason = "the provider's verified Fly is the spell; Flight's is registered for saves only";
                return r;
            }

            var lists = new List<string>();
            var owners = new List<string>();
            var skipped = new List<string>();
            foreach (FlyListFacts l in f.Lists ?? new List<FlyListFacts>())
            {
                string why = ListRefusal(l);
                if (why == null)
                {
                    lists.Add(l.Name);
                    owners.Add(l.Name + ": " + string.Join(", ", l.UsedBy ?? new string[0]));
                }
                else skipped.Add(l.Name + ": " + why);
            }

            r.Lists = lists.ToArray();
            r.Owners = owners.ToArray();
            r.Skipped = skipped.ToArray();
            if (!(f.Lists ?? new List<FlyListFacts>()).Any(l => l.SharedWizardList && ListRefusal(l) == null))
            {
                r.Registration = FlySpellRegistration.ListUnavailable;
                r.Lists = new string[0];
                r.Owners = new string[0];
                r.Reason = "the Sorcerer/Wizard list has no level 3 to offer it on";
                return r;
            }

            if (!Admitted(f.LabRequested, f.Option, active))
            {
                r.Registration = FlySpellRegistration.RegisteredNotOffered;
                r.Reason = active ? "the spell-flight option is off" : "Flight is disabled";
                return r;
            }

            r.Registration = FlySpellRegistration.Listed;
            r.Offered = true;
            r.Reason = f.LabRequested ? "a lab run asked for it" : "the spell-flight option is on and no other Fly is present";
            return r;
        }

        /// <summary>Why Flight's Fly does not join this list, or null when it does.</summary>
        public static string ListRefusal(FlyListFacts l)
        {
            if (l == null) return "unreadable";
            if (!l.HasLevel) return "no level 3";
            if (l.HoldsFly) return "already holds a Fly";
            if (l.SharedWizardList) return null;
            // Only a list some class or archetype spellbook casts from, directly or as a feature's special list (native run
            // 20261219T065800Z joined an item's list, ArmagsBladeSpellList, by its spells alone).
            if (l.UsedBy == null || l.UsedBy.Length == 0) return "no class or archetype spellbook uses this list";
            // A list drawn from the Sorcerer/Wizard list: every level 3 spell on it is that list's own.
            if (l.LevelSpells <= 0 || l.LevelOnWizardList != l.LevelSpells)
                return "not drawn from the Sorcerer/Wizard list at level 3 (" + l.LevelOnWizardList + " of its " + l.LevelSpells + " spells are on it)";
            // That accepts its transmutations: at least half of them (a single shared spell, as on a domain list, is not enough).
            if (l.WizardTransmutations <= 0 || 2 * l.LevelWizardTransmutations < l.WizardTransmutations)
                return "does not accept the Sorcerer/Wizard transmutations (" + l.LevelWizardTransmutations + " of " + l.WizardTransmutations + ")";
            return null;
        }

        /// <summary>
        /// Whether a recognized Fly effect may be a flight source: a lab run that asked for it, or the player's spell-flight
        /// option (Sprint 14, experimental, off by default). Separate from registration and offering: a provider's Fly is
        /// flown on under the same rule.
        /// </summary>
        public static bool Admitted(bool labRequested, bool option, bool active = true) => active && (labRequested || option);

        public static bool CanFly(FlySpellRegistration registration, bool labRequested, bool option, bool active = true)
        {
            if (!Admitted(labRequested, option, active)) return false;
            return registration == FlySpellRegistration.Listed || registration == FlySpellRegistration.RegisteredUnlisted
                || registration == FlySpellRegistration.ListUnavailable;
        }

        /// <summary>PF1 Fly lasts 1 minute per caster level (an effective caster level below 1 counts as 1).</summary>
        public static TimeSpan Duration(int casterLevel) => TimeSpan.FromMinutes(Math.Max(1, casterLevel));

        /// <summary>The spell's fly speed in feet: 60, or 40 with medium or heavy armor or a medium or heavy load (applied once).</summary>
        public static int FlySpeedFeet(bool mediumOrHeavyArmor, bool mediumOrHeavyLoad) => mediumOrHeavyArmor || mediumOrHeavyLoad ? 40 : 60;

        /// <summary>
        /// Metres per second for a speed in feet, at the game's own scale: one normal move (3 s of movement) covers the speed
        /// (60 ft: 18.288 m in 3 s, 6.096 m/s; 40 ft: 12.192 m, 4.064 m/s).
        /// </summary>
        public static float MetresPerSecond(int feet) => feet * 0.3048f / 3f;

        /// <summary>Why the spell cannot carry the character, or null: an overloaded character cannot fly.</summary>
        public static string LoadRefusal(bool overloaded) => overloaded ? "too heavily loaded to fly: Fly carries at most a heavy load" : null;

        public const string NotTheSpell = "The Fly effect is not the verified spell's own.";
        public const string NoCasterLevel = "The Fly effect has no caster level from its cast.";
        public const string CasterUnresolved = "The Fly effect's caster is not a unit in this game.";
        public const string NotActive = "The Fly effect is not active.";
        public const string Expired = "The Fly effect has expired.";
        public const string NotAdmitted = "Spell flight is not admitted in this game.";

        /// <summary>
        /// The one valid-cast decision (Stage D round 3, Codex R1-F1 and Pro's review): whether a Fly effect instance may carry
        /// its recipient, the same for a new takeoff's source selection and for a cold resume. Every fact is read from the exact
        /// effect instance: its blueprint and the ability that applied it, the caster level and caster of its own context,
        /// its state and its remaining time; nothing is derived from the duration, the character's current statistics or the
        /// caster's party membership. A saved effect is restored with its own context, so "the loaded effect's level against
        /// the saved cast's" is the same value, read once; a different level is a different effect, which the saved
        /// reference (blueprint, end time) does not bind. Null when the effect may carry the recipient.
        /// </summary>
        public static string CastRefusal(FlyCastFacts cast)
        {
            if (!cast.Recognized) return NotTheSpell;
            if (cast.CasterLevel <= 0) return NoCasterLevel;
            if (!cast.CasterResolved) return CasterUnresolved;
            if (!cast.Active || cast.Suppressed) return NotActive;
            if (cast.Remaining <= TimeSpan.Zero) return Expired;
            if (!cast.Admitted) return NotAdmitted;
            return null;
        }

        public static bool EligibleFor(string recipient, FlyCastFacts cast) =>
            !string.IsNullOrEmpty(recipient) && recipient == cast.Recipient && !string.IsNullOrEmpty(cast.Caster)
            && !string.IsNullOrEmpty(cast.Ability) && PersonalHolds(cast.Ability, cast.Caster, cast.Recipient) && CastRefusal(cast) == null;

        /// <summary>Codex S25 R1-F4: a personal spell (Overland Flight) carries only its own caster.</summary>
        public static bool PersonalHolds(string ability, string caster, string recipient) =>
            !SpellSources.IsOverland(SpellSources.ByAbilityGuid(ability)) || (!string.IsNullOrEmpty(caster) && caster == recipient);

        // A held effect remains bound to its recipient even if another cast lasts
        // longer. Caller supplies actual object identity, never a time or a hash.
        public static T ChooseEffect<T>(string recipient, IEnumerable<T> effects, Func<T, FlyCastFacts> inspect, T bound = null)
            where T : class
        {
            T selected = null;
            TimeSpan best = TimeSpan.Zero;
            foreach (T effect in effects)
            {
                if (effect == null || (bound != null && !ReferenceEquals(effect, bound))) continue;
                FlyCastFacts cast;
                try { cast = inspect(effect); }
                catch (Exception) { continue; } // a broken sibling must not displace a usable effect
                if (!EligibleFor(recipient, cast) || cast.Remaining <= best) continue;
                best = cast.Remaining;
                selected = effect;
            }
            return selected;
        }

        /// <summary>
        /// A cold resume on the spell: the valid-cast decision, then the load (an overloaded recipient is not resumed in the
        /// air; the save's grounded projection leaves it on the ground). Null when the resume may proceed.
        /// </summary>
        public static string ResumeRefusal(FlyCastFacts cast, bool overloaded) => CastRefusal(cast) ?? LoadRefusal(overloaded);

        public const string SavedCastMissing = "the save holds no cast for this spell flight";
        public const string SavedCastChanged = "the loaded effect is not the cast the flight was saved with";

        /// <summary>
        /// The saved cast against the loaded one (Stage D round 4, Codex R1-F1): a flight on a spell is saved with the ability that
        /// cast it, its caster, its recipient and the cast's effective caster level, and resumes only on an effect whose own
        /// context has exactly those (a different caster, ability or recipient, or a changed positive level, is not the saved
        /// cast). A spell row without its cast is refused. Null when they agree.
        /// </summary>
        public static string SavedCastRefusal(FlightSnapshot saved, FlyCastFacts loaded)
        {
            if (saved == null || !saved.HasCast) return SavedCastMissing;
            if (SpellSources.ByPair(saved.SpellAbility, saved.Source) == null || string.IsNullOrEmpty(saved.SpellCaster)
                || string.IsNullOrEmpty(saved.Unit) || saved.Unit != saved.SpellRecipient
                || saved.SpellAbility != loaded.Ability || saved.SpellCaster != loaded.Caster || saved.SpellRecipient != loaded.Recipient
                || saved.SpellCasterLevel != loaded.CasterLevel || !PersonalHolds(saved.SpellAbility, saved.SpellCaster, saved.SpellRecipient))
                return SavedCastChanged;
            return null;
        }

        /// <summary>A cold resume on the spell, against the cast it was saved with: valid cast, the same cast, then the load.</summary>
        public static string ResumeRefusal(FlightSnapshot saved, FlyCastFacts cast, bool overloaded) =>
            CastRefusal(cast) ?? SavedCastRefusal(saved, cast) ?? LoadRefusal(overloaded);

        /// <summary>
        /// Whether a live effect's remaining lifetime is consistent with a fresh cast at this caster level: no longer than the
        /// full duration (with the Extend metamagic, twice it), and positive. Used to check a real cast, not to grant one.
        /// </summary>
        public static bool LifetimeFits(TimeSpan remaining, int casterLevel, bool extended)
        {
            TimeSpan full = TimeSpan.FromTicks(Duration(casterLevel).Ticks * (extended ? 2 : 1));
            return remaining > TimeSpan.Zero && remaining <= full;
        }
    }
}
