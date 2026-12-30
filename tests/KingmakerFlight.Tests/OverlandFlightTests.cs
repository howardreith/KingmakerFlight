using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 25 (G1): Overland Flight's identity, speed, duration and graph, apart from Fly and Mass Fly.</summary>
    public static class OverlandFlightTests
    {
        private static FlyGraphFacts Graph(bool provider) => new FlyGraphFacts
        {
            AbilityIdentity = true, BuffIdentity = true, IsSpell = true, StandardAction = true, PersonalRange = true, TargetsSelf = true,
            Transmutation = true, ListComponentLevel = 5, Listed = true, RunActions = 1, Actions = 1, AppliesTheBuff = true,
            DurationRate = "Hours", DurationScalesWithCasterLevel = true, DurationRankIsCasterLevel = true, FromSpell = true, BuffFlies = provider,
        };

        public static void ItsIdentitiesAreDistinctFromFlyAndMassFly()
        {
            Assert.True(SpellSources.ByPair(SpellSources.CallOfTheWildOverland.AbilityGuid, SpellSources.CallOfTheWildFly.BuffGuid) == SpellSources.CallOfTheWildOverland,
                "the provider's Overland Flight on the shared FlyBuff is told apart by its ability");
            Assert.True(SpellSources.ByPair(SpellSources.FlightOverland.AbilityGuid, SpellSources.FlightOverland.BuffGuid) == SpellSources.FlightOverland, "Flight's own");
            Assert.True(SpellSources.IsOverland(SpellSources.FlightOverland) && SpellSources.IsOverland(SpellSources.CallOfTheWildOverland), "both are Overland");
            Assert.True(!SpellSources.IsOverland(SpellSources.FlightFly) && !SpellSources.IsOverland(SpellSources.CallOfTheWildMass), "Fly and Mass Fly are not");
            Assert.True(SpellSources.FlightOverland.Level == 5 && SpellSources.CallOfTheWildOverland.Level == 5, "level 5");
            Assert.True(SpellSources.ByPair(SpellSources.FlightOverland.AbilityGuid, SpellSources.CallOfTheWildFly.BuffGuid) == null, "Flight's ability on the provider's buff is nothing");
        }

        public static void ItsSpeedIsFortyOrThirtyFeet()
        {
            Assert.Equal(40, OverlandFlight.SpeedFeet(false, false), "normal");
            Assert.Equal(30, OverlandFlight.SpeedFeet(true, false), "medium or heavy armor");
            Assert.Equal(30, OverlandFlight.SpeedFeet(false, true), "medium or heavy load");
            Assert.True(Math.Abs(FlySpellRules.MetresPerSecond(40) - 4.064f) < 1e-4, "40 ft per 3 s move is 4.064 m/s");
            Assert.True(FlySpellRules.FlySpeedFeet(false, false) == 60, "Fly stays 60");
        }

        public static void ItsDurationIsAnHourPerCasterLevel()
        {
            Assert.True(OverlandFlight.Duration(9) == TimeSpan.FromHours(9) && OverlandFlight.Duration(0) == TimeSpan.Zero, "hours per level");
        }

        private static FlyCastFacts Cast(string caster, string recipient, string ability) => new FlyCastFacts
        {
            Recognized = true, CasterResolved = true, CasterLevel = 9, Active = true, Admitted = true,
            Caster = caster, Recipient = recipient, Ability = ability, Remaining = TimeSpan.FromHours(9)
        };

        private static FlightSnapshot Saved(string caster, string recipient, string ability) => new FlightSnapshot
        {
            Unit = recipient, Area = "outdoors", Part = "part", Scene = "map", Surface = "path", Source = SpellSources.CallOfTheWildFly.BuffGuid,
            Reference = "1", SpellAbility = ability, SpellRecipient = recipient, SpellCaster = caster, SpellCasterLevel = 9,
            Height = 1.5f, EndTicks = 635000000000000000, Radius = .5f
        };

        // Codex S25 R1-F4: the personal spell carries only its own caster, live and on resume (the former W-to-A example).
        public static void ItCarriesOnlyItsOwnCaster()
        {
            string provider = SpellSources.CallOfTheWildOverland.AbilityGuid, own = SpellSources.FlightOverland.AbilityGuid;
            Assert.True(FlySpellRules.EligibleFor("A", Cast("A", "A", provider)) && FlySpellRules.EligibleFor("A", Cast("A", "A", own)), "self cast: eligible");
            Assert.True(!FlySpellRules.EligibleFor("A", Cast("W", "A", provider)) && !FlySpellRules.EligibleFor("A", Cast("W", "A", own)), "another caster's Overland Flight: not eligible");
            Assert.True(FlySpellRules.EligibleFor("A", Cast("W", "A", SpellSources.CallOfTheWildFly.AbilityGuid)), "Fly from another caster stays eligible");
            Assert.Null(FlySpellRules.SavedCastRefusal(Saved("A", "A", provider), Cast("A", "A", provider)), "a saved self cast resumes");
            Assert.Equal(FlySpellRules.SavedCastChanged, FlySpellRules.SavedCastRefusal(Saved("W", "A", provider), Cast("W", "A", provider)), "a saved W-to-A Overland Flight is refused");
        }

        public static void ItsProfileIsAverageAtItsOwnSpeed()
        {
            ManeuverProfile p = ManeuverProfile.ForSpell(SpellSources.CallOfTheWildOverland, 9, 40);
            Assert.True(p.Maneuverability == ManeuverabilityCategory.Average && p.FlySpeedFeet == 40 && p.Propulsion == Propulsion.Magical, "average, 40 ft, magical");
            Assert.True(ManeuverProfile.ForSpell(SpellSources.FlightFly, 9, 60).Maneuverability == ManeuverabilityCategory.Good, "Fly stays good");
        }

        public static void TheHintNamesTheSpell()
        {
            var state = new FlyClickState { FlightActive = true, PartyControllable = true, EffectActive = true, SecondsLeft = 32399, SpellName = "Overland Flight" };
            string hint = FlyAction.Hint(state, default(FlightQuote));
            Assert.True(hint != null && hint.Contains("on the Overland Flight spell.") && hint.EndsWith("Overland Flight: 539:59 left."), hint ?? "null");
        }

        public static void OnlyAPersonalHoursSpellQualifies()
        {
            Assert.Null(OverlandFlight.GraphProblem(Graph(false), false), "Flight's own graph");
            Assert.Null(OverlandFlight.GraphProblem(Graph(true), true), "the provider's graph");
            FlyGraphFacts touch = Graph(false);
            touch.PersonalRange = false;
            touch.TouchRange = true;
            Assert.True(OverlandFlight.GraphProblem(touch, false) != null, "a touch spell is not Overland Flight");
            FlyGraphFacts ally = Graph(false);
            ally.TargetsFriends = true;
            Assert.True(OverlandFlight.GraphProblem(ally, false) != null, "an ally cannot be chosen");
            FlyGraphFacts minutes = Graph(false);
            minutes.DurationRate = "Minutes";
            Assert.True(OverlandFlight.GraphProblem(minutes, false) != null, "minutes per level is not Overland Flight");
            FlyGraphFacts level3 = Graph(false);
            level3.ListComponentLevel = 3;
            Assert.True(OverlandFlight.GraphProblem(level3, false) != null, "level 3 is not Overland Flight");
            Assert.True(OverlandFlight.GraphProblem(Graph(false), true) != null, "the provider's buff must carry its AddFlying");
        }
    }
}
