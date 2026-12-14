using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The scenarios' flight-source rules (<see cref="SourceRules"/>; owner amendment of 2026-12-14, F3, and review R6 on
    /// PR #23): which scenarios use the developer override, and a binding judged by identity, so that another flyer's buff
    /// of the same kind is never taken for a flyer's own.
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
            Assert.Equal("bound", SourceRules.Binding(a, true, wingsA, a, true), "A bound to its own Wings");
            Assert.Equal("bound", SourceRules.Binding(b, true, wingsB, b, true), "B bound to its own Wings");
            Assert.Equal("foreign", SourceRules.Binding(a, true, wingsB, b, true), "A bound to B's Wings");
            Assert.True(SourceRules.TakeoffBound(a, wingsA, a, "bound", wingsA), "A's takeoff on its active Wings");
            Assert.True(!SourceRules.TakeoffBound(a, wingsA, a, "bound", wingsB), "A's active Wings are not B's, although both are Red Wings");
            Assert.True(!SourceRules.TakeoffBound(a, wingsB, b, "foreign", wingsB), "the active buff found is B's");
            Assert.True(!SourceRules.TakeoffBound(a, null, null, "bound", wingsA), "no active source");
        }

        public static void AnEndedSourceIsAcceptedOnlyWhileItsFlightLands()
        {
            object a = new object(), wings = new object();
            Assert.Equal("unbound", SourceRules.Binding(a, false, null, null, false), "no token");
            Assert.Equal("stale", SourceRules.Binding(a, true, null, null, false), "the token no longer resolves");
            Assert.Equal("stale", SourceRules.Binding(a, true, wings, a, false), "its buff is gone from the flyer");
            Assert.True(SourceRules.StaleStretchLanded(0.4f, true), "the source-lost landing");
            Assert.True(!SourceRules.StaleStretchLanded(0.4f, false), "still airborne on an ended source");
            Assert.True(!SourceRules.StaleStretchLanded(6f, true), "landed, but only after 6 s");
        }
    }
}
