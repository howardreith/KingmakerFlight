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
