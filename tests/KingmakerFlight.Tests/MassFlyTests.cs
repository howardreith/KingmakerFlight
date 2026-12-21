using System;
using System.Linq;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class MassFlyTests
    {
        private static MassCandidate At(string id, float x, float y = 0, float z = 0) => new MassCandidate(id, x, y, z);

        public static void TheCasterChoosesAPointAndEveryPairMustFit()
        {
            var row = new[] { At("B", -6), At("A", 6), At("C", 0, 0, 5), At("D", 9.15f), At("E", 0, -8) };
            foreach (var input in new[] { row, row.Reverse() })
            {
                Assert.Equal("C,A", string.Join(",", MassFly.Select(13, input)), "nearest first, stable tie and separate height check");
                Assert.Equal("C", string.Join(",", MassFly.Select(1, input)), "cap is the effective caster level");
                Assert.Equal(0, MassFly.Select(0, input).Length, "no caster level");
            }
            Assert.Equal(2, MassFly.Select(13, new[] { At("A", 0), At("B", 9.144f) }).Length, "inclusive 30 feet");
            Assert.Equal(1, MassFly.Select(13, new[] { At("A", -4.572f), At("B", 4.572f, .1f) }).Length, "3D distance");
            Assert.Equal(1, MassFly.Select(13, new[] { At("A", 0), At("B", 0), At("B", 1), At("C", float.NaN) }).Length, "duplicates and unreadable coordinates");
            Assert.Equal(TimeSpan.FromMinutes(130), MassFly.Duration(13), "unmodified CL13");
        }

        public static void AProviderAreaIsVerifiedByItsSelectorAndExactSpellGraph()
        {
            var f = SpellSourcesTests.GenuineFly();
            f.TouchRange = f.TargetsFriends = f.TargetsSelf = false;
            f.TargetsPoint = true;
            f.DurationRate = "TenMinutes";
            f.ListComponentLevel = 7;
            Assert.Null(MassFly.GraphProblem(f, true, true, true, true), "area selection is independent of direct friend targeting");
            Assert.True(MassFly.GraphProblem(f, false, true, true, true) != null, "wrong range");
            Assert.True(MassFly.GraphProblem(f, true, false, true, true) != null, "missing, foreign or ambiguous selector");
            Assert.True(MassFly.GraphProblem(f, true, true, false, true) != null, "wrong radius");
            f.BuffFlies = false;
            Assert.True(MassFly.GraphProblem(f, true, true, true, true) != null, "missing provider flight component");
            Assert.Null(MassFly.GraphProblem(f, true, true, true, false), "owned spell does not require provider code");
            f.DurationRate = "Minutes";
            Assert.True(MassFly.GraphProblem(f, true, true, true, false) != null, "ordinary duration");
            f.DurationRate = "TenMinutes";
            f.AppliesTheBuff = false;
            Assert.True(MassFly.GraphProblem(f, true, true, true, false) != null, "wrong buff instance");
        }

        public static void DuplicateRefusalIsPerFamilyAndReceivingBook()
        {
            var own = SpellSources.FlightMass;
            var provider = SpellSources.CallOfTheWildMass;
            var known = new[] { own };
            bool Blocked(SpellSource a, SpellSource b, SpellSource choice) =>
                FlySpellRules.DuplicateChoice(true, FlySpellRegistration.RegisteredUnlisted, a, b, choice, known.Contains);
            Assert.True(Blocked(own, provider, provider), "no wasted second choice");
            Assert.True(!Blocked(own, provider, SpellSources.CallOfTheWildFly), "a different spell");
            Assert.True(!Blocked(SpellSources.FlightFly, SpellSources.CallOfTheWildFly, SpellSources.CallOfTheWildFly), "ordinary remains available");
            Assert.True(!FlySpellRules.DuplicateChoice(true, FlySpellRegistration.RegisteredUnlisted, own, provider, provider, s => false), "other book remains eligible");
        }
    }
}
