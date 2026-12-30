using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>The Pathfinder maneuverability categories (Fly skill), with their check modifiers.</summary>
    public enum ManeuverabilityCategory
    {
        Clumsy,
        Poor,
        Average,
        Good,
        Perfect,
    }

    /// <summary>How a source keeps a creature aloft (charter §4: winged, magical and other flight stay distinguishable).</summary>
    public enum Propulsion
    {
        Winged,
        Magical,
        Other,
    }

    /// <summary>How far a source's maneuverability profile is established.</summary>
    public enum ProfileStatus
    {
        /// <summary>Profiled and played natively in this build (the maneuverability pilot applies).</summary>
        Qualified,

        /// <summary>
        /// Profiled by identity (the same verified component graph as a qualified source) but not played natively itself;
        /// the pilot applies the profile and says so.
        /// </summary>
        Profiled,

        /// <summary>No profile: what grants and ends the source was not traced. The pilot does not apply; flight follows 0.1.2.</summary>
        Unqualified,
    }

    /// <summary>The Pathfinder size categories (the Fly skill's size modifier).</summary>
    public enum CreatureSize
    {
        Fine,
        Diminutive,
        Tiny,
        Small,
        Medium,
        Large,
        Huge,
        Gargantuan,
        Colossal,
    }

    /// <summary>
    /// The Pathfinder First Edition Fly skill as this build uses it (charter §4; docs/MANEUVERABILITY.md): the DCs, the
    /// maneuverability and size modifiers, and how a check resolves. Pure rules: no game types.
    /// </summary>
    public static class FlyRules
    {
        /// <summary>Move less than half speed and remain flying (PF1); in the pilot: more than zero, up to exactly half speed.</summary>
        public const int SlowFlightDc = 10;

        /// <summary>Hover (remain in the same place).</summary>
        public const int HoverDc = 15;

        /// <summary>Turn greater than 45 degrees by spending 5 ft of movement.</summary>
        public const int SharpTurnDc = 15;

        /// <summary>Turn 180 degrees by spending 10 ft of movement.</summary>
        public const int ReversalDc = 20;

        /// <summary>Fly up at greater than a 45-degree angle.</summary>
        public const int SteepAscentDc = 20;

        /// <summary>The Fly check modifier of a maneuverability category: Clumsy -8, Poor -4, Average +0, Good +4, Perfect +8.</summary>
        public static int Modifier(ManeuverabilityCategory category)
        {
            switch (category)
            {
                case ManeuverabilityCategory.Clumsy: return -8;
                case ManeuverabilityCategory.Poor: return -4;
                case ManeuverabilityCategory.Average: return 0;
                case ManeuverabilityCategory.Good: return 4;
                case ManeuverabilityCategory.Perfect: return 8;
                default: throw new ArgumentOutOfRangeException(nameof(category));
            }
        }

        /// <summary>
        /// The Fly skill's size modifier: Fine +8, Diminutive +6, Tiny +4, Small +2, Medium +0, Large -2, Huge -4,
        /// Gargantuan -6, Colossal -8.
        /// </summary>
        public static int SizeModifier(CreatureSize size)
        {
            switch (size)
            {
                case CreatureSize.Fine: return 8;
                case CreatureSize.Diminutive: return 6;
                case CreatureSize.Tiny: return 4;
                case CreatureSize.Small: return 2;
                case CreatureSize.Medium: return 0;
                case CreatureSize.Large: return -2;
                case CreatureSize.Huge: return -4;
                case CreatureSize.Gargantuan: return -6;
                case CreatureSize.Colossal: return -8;
                default: throw new ArgumentOutOfRangeException(nameof(size));
            }
        }

        /// <summary>A skill check succeeds when the total equals or exceeds the DC (ties succeed).</summary>
        public static bool Succeeds(int total, int dc) => total >= dc;

        /// <summary>The chance (0 to 1) that d20 + <paramref name="modifier"/> meets <paramref name="dc"/> (skill checks: no automatic 1 or 20).</summary>
        public static float Chance(int modifier, int dc)
        {
            int needed = dc - modifier; // the lowest die that succeeds
            if (needed <= 1) return 1f;
            if (needed > 20) return 0f;
            return (21 - needed) / 20f;
        }
    }

    /// <summary>
    /// One flight source's maneuverability profile (charter §4: every supported source publishes one before it can claim
    /// complete flight support). Values that the source itself does not state are adaptations, named as such in
    /// <see cref="Adaptations"/>; nothing here is inferred from the presence of a buff alone.
    /// </summary>
    public sealed class ManeuverProfile
    {
        public ManeuverProfile(string buffName, string buffGuid, ProfileStatus status, string statusNote, Propulsion propulsion, ManeuverabilityCategory maneuverability,
            bool automaticHover, int sourceBonus, string speedSource, string loadRestrictions, string duration, string lossBehaviour, string unsupported, IList<string> adaptations)
        {
            BuffName = buffName;
            BuffGuid = buffGuid;
            Status = status;
            StatusNote = statusNote;
            Propulsion = propulsion;
            Maneuverability = maneuverability;
            AutomaticHover = automaticHover;
            SourceBonus = sourceBonus;
            SpeedSource = speedSource;
            LoadRestrictions = loadRestrictions;
            Duration = duration;
            LossBehaviour = lossBehaviour;
            Unsupported = unsupported;
            Adaptations = new ReadOnlyCollection<string>(adaptations?.ToList() ?? new List<string>());
        }

        public string BuffName { get; }

        public string BuffGuid { get; }

        public ProfileStatus Status { get; }

        /// <summary>What the status rests on (the evidence or the reason it is unqualified).</summary>
        public string StatusNote { get; }

        public Propulsion Propulsion { get; }

        public ManeuverabilityCategory Maneuverability { get; }

        /// <summary>Whether the source explicitly grants hovering without a check (none of the Wings does).</summary>
        public bool AutomaticHover { get; }

        /// <summary>A Fly bonus the source itself states (verified; the Wings state none).</summary>
        public int SourceBonus { get; }

        /// <summary>Where the fly speed comes from.</summary>
        public string SpeedSource { get; }

        public string LoadRestrictions { get; }

        public string Duration { get; }

        public string LossBehaviour { get; }

        /// <summary>Consequences this build does not implement for the source (winged damage, collision, wind).</summary>
        public string Unsupported { get; }

        /// <summary>Choices this build makes that the source does not state.</summary>
        public ReadOnlyCollection<string> Adaptations { get; }

        /// <summary>
        /// Minimum forward movement to stay aloft without a check: more than half of one normal move (PF1: a creature that
        /// moves less than half its speed must make a DC 10 check; the pilot's boundary is in <see cref="SustainRules"/>).
        /// </summary>
        public float MinimumForwardFraction => 0.5f;

        /// <summary>Ascending costs this many times the height gained (half speed); descending costs once (normal speed).</summary>
        public float AscentCostFactor => 2f;

        public float DescentCostFactor => 1f;

        /// <summary>Whether the pilot applies to a flight on this source.</summary>
        public bool PilotApplies => Status != ProfileStatus.Unqualified;

        /// <summary>Both Wings and Fly pay twice the rise. Descent uses the source's own share.</summary>
        public FlightRates Rates { get; private set; } = FlightRates.Wings;

        /// <summary>
        /// The source's own fly speed in feet when it states one (the Fly spell: 60, or 40 in medium or heavy armor or with a
        /// medium or heavy load); null when the character's effective movement rate is used (the Wings).
        /// </summary>
        public int? FlySpeedFeet { get; private set; }

        /// <summary>How the source bonus is named in the itemized modifier ("source" unless the source says otherwise).</summary>
        public string SourceBonusLabel { get; private set; } = "source";

        /// <summary>The spell this profile belongs to (null for the Wings).</summary>
        public SpellSource Spell { get; private set; }

        /// <summary>
        /// The Fly spell's profile for one live effect (Sprint 13): magical, Good, no automatic hover, half-speed ascent and
        /// double-speed descent, the effect's own fly speed, and a Fly bonus of half the caster's effective level rounded
        /// down (PF1 Fly: "+1/2 caster level"), counted once. The caster level is the real cast's, read from the effect.
        /// </summary>
        public static ManeuverProfile ForSpell(SpellSource spell, int casterLevel, int flySpeedFeet)
        {
            int bonus = Math.Max(0, casterLevel) / 2;
            bool overland = SpellSources.IsOverland(spell);
            var profile = new ManeuverProfile(spell.BuffName, spell.BuffGuid, ProfileStatus.Qualified,
                overland ? "Overland Flight (Sprint 25): as the Fly spell, but 40 or 30 ft, average maneuverability and an hour per caster level."
                    : "The Fly spell (Sprint 13): played natively on Flight alone (Flight's own Fly) and with Call of the Wild 1.14.4c-2.1 (its Fly).",
                Propulsion.Magical, overland ? ManeuverabilityCategory.Average : ManeuverabilityCategory.Good, automaticHover: false, sourceBonus: bonus,
                speedSource: overland ? "The spell: 40 ft, or 30 ft in medium or heavy armor or with a medium or heavy load."
                    : "The spell: 60 ft, or 40 ft in medium or heavy armor or with a medium or heavy load (once).",
                loadRestrictions: overland ? "Medium or heavy armor or load: 30 ft; an overload refuses the takeoff." : "Medium or heavy armor or load: 40 ft; an overload refuses the takeoff.",
                duration: overland ? "1 hour per effective caster level of the real cast; landing does not end it." : "1 minute per effective caster level of the real cast; landing does not end it.",
                lossBehaviour: "Expiry or a successful dispel: the flight's end (a controlled descent is Stage C).",
                unsupported: "Collision (DC 25) and wind are not implemented; falling is not simulated.",
                adaptations: new[]
                {
                    "Pricing with the pilot off: H + 2V up, H + V/2 down; with it on: max(H, V) + V up, max(H, V/2) down (provisional CRPG pricing).",
                    "No automatic hover, no Wings dodge AC and no blanket ground-effect immunity.",
                })
            {
                Rates = FlightRates.FlySpell,
                FlySpeedFeet = flySpeedFeet,
                SourceBonusLabel = "Fly CL " + Math.Max(0, casterLevel) + " (half)",
                Spell = spell,
            };
            return profile;
        }
    }

    /// <summary>
    /// The maneuverability profiles of the 14 Wings identities Flight recognizes (<see cref="FlightSources"/>). The 13
    /// toggled Wings share one verified component graph (+3 dodge AC against melee, difficult-terrain immunity, Ground
    /// descriptor immunity; or Call of the Wild 1.14.4c's rewrite of it): none states a fly speed, maneuverability,
    /// hover ability or Fly bonus. Red Draconic Wings is the source this build plays natively; the other twelve toggles
    /// carry the same profile by identity, marked <see cref="ProfileStatus.Profiled"/>. The mutagen's Wings
    /// (BuffWingsMutagen) are a different case: no toggle applies them and what grants and ends them was not traced,
    /// so they stay <see cref="ProfileStatus.Unqualified"/> and the pilot does not apply to them.
    /// </summary>
    public static class ManeuverProfiles
    {
        public const string QualifiedBuffName = "BuffWingsDraconicRed";

        private static readonly string[] wingsAdaptations =
        {
            "Maneuverability Average (+0): the source states no category; the charter's default when none is given.",
            "Speed: the character's effective movement rate (the Wings state no fly speed).",
            "No automatic hover: the source grants no Hover ability.",
            "Turn, climb and sustain checks follow the Sprint 07 pilot table (docs/MANEUVERABILITY.md), a CRPG adaptation for the owner's evaluation.",
        };

        private static readonly ReadOnlyCollection<ManeuverProfile> all = Build();

        private static ReadOnlyCollection<ManeuverProfile> Build()
        {
            var list = new List<ManeuverProfile>();
            foreach (FlightSource source in FlightSources.Supported)
            {
                bool mutagen = source.AbilityName == null;
                bool red = source.BuffName == QualifiedBuffName;
                ProfileStatus status = mutagen ? ProfileStatus.Unqualified : red ? ProfileStatus.Qualified : ProfileStatus.Profiled;
                string note = mutagen
                    ? "Not toggled by an ability; what grants and ends it was not traced. The pilot does not apply: flight on it follows 0.1.2."
                    : red
                        ? "Played natively in Sprint 07 (s07-rules-open and the pilot scenarios) on Flight alone and with Call of the Wild 1.14.4c-2.1."
                        : "Same verified component graph and toggle settings as Red Draconic Wings; profiled by identity, not played natively itself.";
                list.Add(new ManeuverProfile(source.BuffName, source.BuffGuid, status, note, Propulsion.Winged, ManeuverabilityCategory.Average,
                    automaticHover: false, sourceBonus: 0,
                    speedSource: "The character's effective movement rate (adaptation: the Wings state no fly speed).",
                    loadRestrictions: "None stated by the source (vanilla graph); the Fly check's armor check penalty includes load.",
                    duration: mutagen ? "Not traced." : "While its Wings toggle is on (a class feature with no duration of its own).",
                    lossBehaviour: mutagen ? "Not traced; Flight releases a flight whose source ends (free landing)." : "Toggled off or lost: the flight's free SourceLost landing (Sprint 03).",
                    unsupported: "Winged damage (DC 10 or lose 10 ft), collision (DC 25) and wind are not implemented; falling is not simulated.",
                    adaptations: mutagen ? new string[0] : wingsAdaptations));
            }

            return new ReadOnlyCollection<ManeuverProfile>(list);
        }

        /// <summary>The 14 profiles, in the canonical source order.</summary>
        public static ReadOnlyCollection<ManeuverProfile> All => all;

        /// <summary>The profile of a recognized source buff, or null for any other identity.</summary>
        public static ManeuverProfile ForBuffGuid(string guid) => all.FirstOrDefault(p => string.Equals(p.BuffGuid, guid, StringComparison.OrdinalIgnoreCase));

        public static ManeuverProfile ForBuffName(string name) => all.FirstOrDefault(p => string.Equals(p.BuffName, name, StringComparison.Ordinal));
    }

    /// <summary>
    /// Which of several active recognized sources a flight takes off on: the first in the canonical source order
    /// (<see cref="FlightSources.Supported"/>), never the order buffs happen to be stored on the unit. The flight stays bound to
    /// that exact buff instance; if it ends, the flight is released (the free SourceLost landing) even while another
    /// recognized source is still active, and a new takeoff chooses again. Profiles never stack and never transfer.
    /// </summary>
    public static class SourceChoice
    {
        /// <summary>The index of the chosen candidate in <paramref name="candidateBuffGuids"/>, or -1 when none is recognized.</summary>
        public static int Choose(IList<string> candidateBuffGuids)
        {
            if (candidateBuffGuids == null) return -1;
            int best = -1, bestRank = int.MaxValue;
            for (int i = 0; i < candidateBuffGuids.Count; i++)
            {
                int rank = FlightSources.RankOf(candidateBuffGuids[i]);
                if (rank >= 0 && rank < bestRank)
                {
                    best = i;
                    bestRank = rank;
                }
            }

            return best;
        }
    }

    /// <summary>The native readings an untrained Fly check is built from; null where the game could not supply one.</summary>
    public struct FlyCheckInputs
    {
        /// <summary>The Dexterity modifier.</summary>
        public int? DexterityModifier;

        /// <summary>The armor check penalty, signed (zero or negative): armor, shield and load together.</summary>
        public int? ArmorCheckPenalty;

        public CreatureSize? Size;

        /// <summary>A short note on where each reading came from (diagnostics; shown in the receipt).</summary>
        public string Provenance;
    }

    /// <summary>One part of a Fly modifier, for the itemized display.</summary>
    public struct FlyModifierPart
    {
        public FlyModifierPart(string label, int value)
        {
            Label = label;
            Value = value;
        }

        public string Label { get; }

        public int Value { get; }

        public override string ToString() => Label + " " + FlyCheckText.Signed(Value);
    }

    /// <summary>
    /// An untrained Fly modifier (charter §4: until a real Fly skill exists): Dexterity modifier + signed armor check
    /// penalty + size modifier + the profile's maneuverability modifier + verified source bonuses, each counted once. No
    /// ranks, no Mobility or Athletics, no AC bonuses. When a native reading is missing the modifier is unavailable
    /// (<see cref="Missing"/>): nothing is fabricated, and an order that needs a check is refused with that reason.
    /// </summary>
    public sealed class FlyModifier
    {
        private FlyModifier(IList<FlyModifierPart> parts, string missing, string provenance)
        {
            Parts = new ReadOnlyCollection<FlyModifierPart>(parts);
            Missing = missing;
            Provenance = provenance;
            Total = parts.Sum(p => p.Value);
        }

        public ReadOnlyCollection<FlyModifierPart> Parts { get; }

        public int Total { get; }

        /// <summary>Which reading the game could not supply, or null when the modifier is complete.</summary>
        public string Missing { get; }

        public string Provenance { get; }

        public bool Available => Missing == null;

        public static FlyModifier Compose(FlyCheckInputs inputs, ManeuverProfile profile)
        {
            var missing = new List<string>();
            if (profile == null) missing.Add("maneuverability profile");
            else if (profile.Status == ProfileStatus.Unqualified) missing.Add("maneuverability profile (" + profile.BuffName + " is unqualified)");
            if (!inputs.DexterityModifier.HasValue) missing.Add("Dexterity modifier");
            if (!inputs.ArmorCheckPenalty.HasValue) missing.Add("armor check penalty");
            if (!inputs.Size.HasValue) missing.Add("size");
            var parts = new List<FlyModifierPart>();
            if (inputs.DexterityModifier.HasValue) parts.Add(new FlyModifierPart("Dex", inputs.DexterityModifier.Value));
            if (inputs.ArmorCheckPenalty.HasValue) parts.Add(new FlyModifierPart("armor check", Math.Min(0, inputs.ArmorCheckPenalty.Value)));
            if (inputs.Size.HasValue) parts.Add(new FlyModifierPart("size", FlyRules.SizeModifier(inputs.Size.Value)));
            if (profile != null && profile.Status != ProfileStatus.Unqualified)
            {
                parts.Add(new FlyModifierPart(profile.Maneuverability.ToString().ToLowerInvariant(), FlyRules.Modifier(profile.Maneuverability)));
                if (profile.SourceBonus != 0) parts.Add(new FlyModifierPart(profile.SourceBonusLabel, profile.SourceBonus));
            }

            if (inputs.ArmorCheckPenalty.HasValue && inputs.ArmorCheckPenalty.Value > 0) missing.Add("armor check penalty (read as positive)");
            return new FlyModifier(parts, missing.Count == 0 ? null : string.Join(", ", missing.ToArray()), inputs.Provenance);
        }

        /// <summary>"+4 (Dex +4, armor check +0, size +0, average +0)".</summary>
        public string Describe() => Available
            ? FlyCheckText.Signed(Total) + " (" + string.Join(", ", Parts.Select(p => p.ToString()).ToArray()) + ")"
            : "unavailable (" + Missing + ")";
    }

    /// <summary>A resolved Fly check: one die, its modifier, the total against the DC.</summary>
    public struct FlyCheckResult
    {
        public FlyCheckResult(int die, int modifier, int dc, bool forced)
        {
            Die = die;
            Modifier = modifier;
            Dc = dc;
            Forced = forced;
        }

        public int Die { get; }

        public int Modifier { get; }

        public int Total => Die + Modifier;

        public int Dc { get; }

        public bool Success => FlyRules.Succeeds(Total, Dc);

        /// <summary>The die was fixed by a test harness (never in a shipped build path; shown in the receipt).</summary>
        public bool Forced { get; }

        /// <summary>"Fly d20 12 +4 = 16 vs DC 15: success".</summary>
        public string Describe() => "Fly d20 " + Die + (Forced ? " (forced by test)" : "") + " " + FlyCheckText.Signed(Modifier) + " = " + Total + " vs DC " + Dc + ": " + (Success ? "success" : "failure");
    }

    public static class FlyCheckText
    {
        public static string Signed(int value) => value >= 0 ? "+" + value : value.ToString();

        public static string Percent(float chance) => ((int)Math.Round(chance * 100f)).ToString() + "%";

        /// <summary>The roll in a message ("Fly d20 … success" or "… failure"), or null if it reports none.</summary>
        public static string RollOf(string text)
        {
            int start = text == null ? -1 : text.IndexOf("Fly d20 ", StringComparison.Ordinal);
            if (start < 0) return null;
            int success = text.IndexOf("success", start, StringComparison.Ordinal), failure = text.IndexOf("failure", start, StringComparison.Ordinal);
            int end = success < 0 ? failure : failure < 0 ? success : Math.Min(success, failure);
            return end < 0 ? null : text.Substring(start, end + "success".Length - start);
        }

        /// <summary>
        /// A command's result with the check rolled for it put first, unless the result already reports that same roll (a
        /// failed climb's refusal quotes its die: owner review of candidate 4), so the die is printed once either way.
        /// </summary>
        public static string WithCheck(string check, string result)
        {
            if (check == null) return result;
            string roll = RollOf(check);
            return roll != null && result != null && result.Contains(roll) ? result : check + " " + result;
        }
    }
}
