using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 20 (B2, Codex R1-F1): the low-passage log line, written at settlement, names the descent or landing, any stop short,
    /// and the movement Flight charged.
    /// </summary>
    public static class PassageNoticeTests
    {
        public static void TheSettledDescentAndItsChargeAreNamed()
        {
            // The s20-8 arch return record: a paid descent of 1.4198 m.
            string m = PassageNotice.Line("A", 1.08f, 1.4198f, "arrived", 1.08f);
            Assert.True(m == "A descends to 1.08 m to pass the low passage (4.7 ft of movement for the descent).", m);
        }

        public static void ALandingAndAStopShortAreNamed()
        {
            string charged = PassageNotice.Line("A", null, 1.1f, "arrived", 0f);
            Assert.True(charged == "A lands to walk through the low passage (3.6 ft of movement for the landing).", charged);
            string stopped = PassageNotice.Line("A", 1.08f, .6f, "stopped", 1.9f);
            Assert.True(stopped == "A descends to 1.08 m to pass the low passage (stopped at 1.90 m: stopped; 2 ft of movement for the descent).", stopped);
            string freeStop = PassageNotice.Line("A", 1.08f, 0f, "the character cannot move now", 2.2f);
            Assert.True(freeStop == "A descends to 1.08 m to pass the low passage (stopped at 2.20 m: the character cannot move now).", freeStop);
        }

        public static void FreeOutOfCombatSaysNoCost()
        {
            Assert.True(PassageNotice.Line("A", .5f, 0f, "arrived", .5f) == "A descends to 0.50 m to pass the low passage.", "no charge, no cost clause");
            Assert.True(PassageNotice.Line("A", null, 0f, "arrived", 0f) == "A lands to walk through the low passage.", "the 0.1.6 wording when free");
            Assert.True(PassageNotice.Line("A", null, 0f, null, 0f) == "A lands to walk through the low passage.", "no outcome read: no stop clause");
        }
    }
}
