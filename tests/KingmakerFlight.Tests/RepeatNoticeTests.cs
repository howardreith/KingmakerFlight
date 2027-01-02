using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Sprint 19: the same refusal re-met by the party AI's re-issued ability is shown once per display time.</summary>
    public static class RepeatNoticeTests
    {
        public static void TheSameNoticeIsNotRepeatedWithinItsDisplayTime()
        {
            const string Floor = "Flight Tester: cannot verify the supporting floor here.";
            Assert.True(RepeatNotice.Show(null, 0f, Floor, 10f, 4f), "the first time");
            Assert.True(!RepeatNotice.Show(Floor, 10f, Floor, 10.2f, 4f), "re-met 0.2 s later (run 085221Z: 45 times in a cell)");
            Assert.True(RepeatNotice.Show(Floor, 10f, Floor, 14.1f, 4f), "after the display time it is shown again");
            Assert.True(RepeatNotice.Show(Floor, 10f, "Flight Tester: there is not enough clearance for the flyer.", 10.2f, 4f), "a different reason is shown at once");
            Assert.True(RepeatNotice.Show(Floor, 10f, null, 10.2f, 4f), "nothing to suppress");
        }
    }
}
