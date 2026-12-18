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

    /// <summary>
    /// The magical flight spells Flight recognizes, kept apart from the Wings sources (<see cref="FlightSources"/>, whose
    /// validators are unchanged). The installed game has no Fly spell (Sprint 03 survey). Call of the Wild 1.14.4c adds a
    /// genuine one; Flight carries its own minimal Fly for the stack without it. Both are PF1 Fly (Core Rulebook p. 284): an
    /// ordinary level 3 transmutation, harmless touch, 1 minute per caster level, dispellable, no concentration.
    /// </summary>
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

        public static readonly IReadOnlyList<SpellSource> All = new ReadOnlyCollection<SpellSource>(new[] { FlightFly, CallOfTheWildFly });

        public static SpellSource ByBuffGuid(string guid) => All.FirstOrDefault(s => string.Equals(s.BuffGuid, guid, StringComparison.Ordinal));

        public static SpellSource ByAbilityGuid(string guid) => All.FirstOrDefault(s => string.Equals(s.AbilityGuid, guid, StringComparison.Ordinal));

        /// <summary>The Sorcerer/Wizard spell list (the game has no separate Sorcerer list).</summary>
        public const string WizardSpellList = "ba0401fdeb4062f40a7aa95b6f07fe89";

        /// <summary>
        /// The lists Flight's Fly joins, all at level 3, mirroring how the installed game lists a Sorcerer/Wizard
        /// transmutation (Bull's Strength): the Wizard list, the Transmutation specialist list, and the five Thassilonian
        /// lists that do not oppose transmutation. These lists are prebuilt data; nothing evaluates their filters at runtime.
        /// No other class list is touched.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, string>> FlightFlyLists = new ReadOnlyCollection<KeyValuePair<string, string>>(new[]
        {
            new KeyValuePair<string, string>("WizardSpellList", WizardSpellList),
            new KeyValuePair<string, string>("WizardTransmutationSpellList", "becbcfeca9624b6469319209c2a6b7f1"),
            new KeyValuePair<string, string>("ThassilonianAbjurationSpellList", "280dd5167ccafe449a33fbe93c7a875e"),
            new KeyValuePair<string, string>("ThassilonianConjurationSpellList", "5b154578f228c174bac546b6c29886ce"),
            new KeyValuePair<string, string>("ThassilonianEvocationSpellList", "17c0bfe5b7c8ac3449da655cdcaed4e7"),
            new KeyValuePair<string, string>("ThassilonianNecromancySpellList", "5c08349132cb6b04181797f58ccf38ae"),
            new KeyValuePair<string, string>("ThassilonianTransmutationSpellList", "f3a8f76b1d030a64084355ba3eea369a"),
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
    }

    /// <summary>The Fly spell's rules that do not need the game (Sprint 13).</summary>
    public static class FlySpellRules
    {
        /// <summary>
        /// Flight's own Fly registration: off unless the option asks for it; refused when either project-owned GUID already
        /// resolves to some other object; otherwise registered, and listed only when no genuine Fly is present.
        /// </summary>
        public static FlySpellRegistration Plan(bool requested, bool guidTaken, bool genuineFlyPresent)
        {
            if (!requested) return FlySpellRegistration.Off;
            if (guidTaken) return FlySpellRegistration.Refused;
            return genuineFlyPresent ? FlySpellRegistration.RegisteredUnlisted : FlySpellRegistration.Listed;
        }

        /// <summary>PF1 Fly lasts 1 minute per caster level (an effective caster level below 1 counts as 1).</summary>
        public static TimeSpan Duration(int casterLevel) => TimeSpan.FromMinutes(Math.Max(1, casterLevel));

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
