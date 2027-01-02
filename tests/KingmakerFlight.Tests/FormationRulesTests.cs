using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 22 (D3): the formation outbound verdict, with the counterexamples the mission names.</summary>
    public static class FormationRulesTests
    {
        public static void AFlyerOnARoundaboutRouteToItsOwnSlotPasses()
        {
            // s22-1: the first segment 5.19 m from the slot, the order holding the slot itself.
            Assert.True(FormationRules.OutboundMiss(true, 1, 0, true, .0005f, 5.19f, 1.9f, 70f) == null, "a flyer judged by its order's slot");
            Assert.True(FormationRules.OutboundMiss(false, 1, 0, false, float.NaN, .0003f, 1.3f, 10f) == null, "a walker straight to its slot");
        }

        public static void TheCounterexamplesFail()
        {
            Assert.True(FormationRules.OutboundMiss(true, 0, 0, true, .0f, 0f, 0f, 0f) != null, "a stationary required member");
            Assert.True(FormationRules.OutboundMiss(true, 1, 0, true, 2.4f, 0f, 1.9f, 10f) != null, "a flyer whose order holds the wrong slot");
            Assert.True(FormationRules.OutboundMiss(true, 1, 0, true, float.NaN, 0f, 1.9f, 10f) != null, "a flyer with no order at the pause");
            Assert.True(FormationRules.OutboundMiss(false, 1, 0, false, float.NaN, 3.4f, 1.9f, 10f) != null, "a walker sent to the wrong slot");
            Assert.True(FormationRules.OutboundMiss(true, 2, 1, true, .0f, 0f, 1.9f, 10f) != null, "a stale command from the previous order");
            Assert.True(FormationRules.OutboundMiss(true, 1, 0, true, .0f, 0f, .05f, 10f) != null, "an early Stop: no movement by the pause");
            Assert.True(FormationRules.OutboundMiss(false, 1, 0, false, float.NaN, .1f, 1.3f, 150f) != null, "a wrong outgoing heading");
            Assert.True(FormationRules.OutboundMiss(true, 1, 0, false, .0f, 0f, 1.9f, 10f) != null, "a flyer moved by someone else's command");
            Assert.True(FormationRules.OutboundMiss(false, 2, 0, false, float.NaN, .1f, 1.3f, 10f) != null, "a walker given two moves");
        }
    }
}
