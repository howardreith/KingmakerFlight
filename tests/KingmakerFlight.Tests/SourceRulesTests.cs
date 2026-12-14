using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The scenarios' flight-source rules (<see cref="SourceRules"/>; owner amendment of 2026-12-14, F3, and reviews R6 and
    /// R7 on PR #23): which scenarios use the developer override, and a binding judged by identity against the buff the
    /// flight took off on, so that another flyer's buff, a substituted buff or a suppressed one never counts as the source.
    /// </summary>
    public static class SourceRulesTests
    {
        public static void OnlyTheLegacyWinglessTakeoffsUseTheOverride()
        {
            foreach (string legacy in new[] { "s01a-elevation", "s01a-teardown", "s01a-deadline", "s01a-unload-interrupt", "s01b-controls", "s02-reach", "s02-reach-open",
                         "s02-movement", "s02-movement-open", "s02-encounter", "s02-encounter-open" })
                Assert.True(SourceRules.UsesUnsourcedFlight(legacy), legacy + ": its wingless flyer takes off");
            foreach (string current in new[] { "s00-make-fixture", "s02-survey", "s02-open-survey", "s03-hover", "s06-exact-budget", "s07-rules-open", "s07-review-open",
                         "s07-budget-open", "s08-aim-steady-open", "s08-diagonal-open", "s08-combat-glide-open", null })
                Assert.True(!SourceRules.UsesUnsourcedFlight(current), (current ?? "null") + ": no override");
        }

        public static void TwoFlyersRedWingsAreTwoBuffs()
        {
            // Two flyers, each with its own Red Wings: the same kind of buff, two instances.
            object a = new object(), b = new object(), wingsA = new object(), wingsB = new object();
            Assert.Equal("bound", SourceRules.Binding(a, true, wingsA, null, a, true), "A's takeoff on its own Wings");
            Assert.Equal("bound", SourceRules.Binding(a, true, wingsA, wingsA, a, true), "A still on the Wings it took off on");
            Assert.Equal("bound", SourceRules.Binding(b, true, wingsB, wingsB, b, true), "B on its own Wings");
            Assert.Equal("foreign", SourceRules.Binding(a, true, wingsB, wingsA, b, true), "A bound to B's Wings");
            Assert.True(SourceRules.TakeoffBound(a, wingsA, a, "bound", wingsA), "A's takeoff on its active Wings");
            Assert.True(!SourceRules.TakeoffBound(a, wingsA, a, "bound", wingsB), "A's active Wings are not B's, although both are Red Wings");
            Assert.True(!SourceRules.TakeoffBound(a, wingsB, b, "foreign", wingsB), "the active buff found is B's");
            Assert.True(!SourceRules.TakeoffBound(a, null, null, "bound", wingsA), "no active source");
        }

        public static void ASuppressedOrSubstitutedSourceIsNoLongerTheFlightsSource()
        {
            object a = new object(), wings = new object(), second = new object();
            Assert.Equal("lost", SourceRules.Binding(a, true, wings, wings, a, false), "the original Wings suppressed while still on A");
            Assert.Equal("substituted", SourceRules.Binding(a, true, second, wings, a, true), "a second active Wings buff on A in place of the takeoff's");
            Assert.Equal("lost", SourceRules.Binding(a, true, null, wings, null, false), "the token no longer resolves");
            Assert.Equal("unbound", SourceRules.Binding(a, false, null, wings, null, false), "no token");
        }

        public static void ALostSourceCountsOnlyWhenItsLandingCompleted()
        {
            Assert.True(SourceRules.LossCompleted(0.4f, true, true), "a completed SourceLost release and grounded within 5 s");
            Assert.True(!SourceRules.LossCompleted(0.4f, false, true), "grounded, but no completed SourceLost release");
            Assert.True(!SourceRules.LossCompleted(0.4f, true, false), "released, but the flyer not measured grounded (placement pending, a foreign writer)");
            Assert.True(!SourceRules.LossCompleted(6f, true, true), "landed, but only after 6 s");
        }
    }
}
