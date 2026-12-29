using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 20 (B2): the low-passage log line names the descent or landing and the movement Flight charges for it.</summary>
    public static class PassageNoticeTests
    {
        public static void TheDescentAndItsChargeAreNamed()
        {
            string m = PassageNotice.Line("A", 1.25f, 0.381f, 0f);
            Assert.True(m == "A descends to 1.25 m to pass the low passage (1.3 ft of movement for the descent).", m);
        }

        public static void ALandingDueLaterIsNamed()
        {
            string m = PassageNotice.Line("A", null, 0f, 0.3353f);
            Assert.True(m == "A lands to walk through the low passage (1.1 ft of movement charged as it lands).", m);
            string charged = PassageNotice.Line("A", null, 1.1f, 0f);
            Assert.True(charged == "A lands to walk through the low passage (3.6 ft of movement for the landing).", charged);
        }

        public static void FreeOutOfCombatSaysNoCost()
        {
            Assert.True(PassageNotice.Line("A", .5f, 0f, 0f) == "A descends to 0.50 m to pass the low passage.", "no charge, no cost clause");
            Assert.True(PassageNotice.Line("A", null, 0f, 0f) == "A lands to walk through the low passage.", "the 0.1.6 wording when free");
        }
    }
}
