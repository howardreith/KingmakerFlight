using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 23 (E1): every lift change Flight has today is classified, and none as a fall.</summary>
    public static class LiftEventsTests
    {
        public static void EveryKnownReleaseIsNamedAndIsNoFall()
        {
            Assert.True(LiftEvents.Category("Landed", false, 0f) == "ordinary landing; no fall", "landed");
            Assert.True(LiftEvents.Category("FlyCheckFailed (turn end)", false, 0f) == "failed check, safe landing; no fall", "a failed check");
            Assert.True(LiftEvents.Category("SourceLost", true, 0f) == "protected descent ended; no fall", "Fly's descent ended");
            Assert.True(LiftEvents.Category("SourceLost", false, 0f) == "source lost, safe restore; no fall", "Wings off");
            Assert.True(LiftEvents.Category("Disabled", false, 0f) == "harmless recovery (Disabled); no fall", "disable");
            Assert.True(LiftEvents.Category("AreaUnloading: travel", false, 0f) == "harmless recovery (AreaUnloading); no fall", "travel");
            foreach (string r in new[] { "Landed", "FlyCheckFailed", "SourceLost", "Disabled", "Unloaded", "AreaUnloading", "ViewLost", "Fault", "BodyInvalid", "ForeignWriter" })
                Assert.True(!LiftEvents.IsFall(LiftEvents.Category(r, false, 0f)), r + " is no fall");
        }

        public static void StepsAndUnknownCausesAreNoFall()
        {
            Assert.True(LiftEvents.Category(null, false, 3.048f) == "wing drop of 10 ft; no fall", "the wing drop");
            Assert.True(LiftEvents.Category(null, false, 1.2f) == "lowered in one step; no fall", "a smaller step");
            Assert.True(LiftEvents.Category("Something new", false, 0f) == "unknown provenance, treated as harmless; no fall", "an unknown reason");
            Assert.True(LiftEvents.Category(null, false, 0f) == "unknown provenance, treated as harmless; no fall", "nothing to go on");
            Assert.True(!LiftEvents.IsFall(LiftEvents.Category(null, false, 9f)), "even a 9 m step is no fall without positive evidence");
            Assert.True(!LiftEvents.IsFall(null), "no category is no fall");
        }
    }
}
