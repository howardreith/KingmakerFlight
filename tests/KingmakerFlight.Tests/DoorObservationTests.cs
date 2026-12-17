using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    public static class DoorObservationTests
    {
        public static void CleanupCannotRescueAStuckDoorCommand()
        {
            bool Verdict(bool closed = true, float far = -50.90f, bool ended = true, bool moving = false,
                bool queued = false) => DoorObservation.Denied(closed, -48.959f, far, -48.694f, ended, moving, queued);
            Assert.True(Verdict(), "completed on this side");
            bool measured = Verdict(ended: false);
            Assert.True(!measured && Verdict(), "timeout before a later interrupt must fail");
            Assert.True(!Verdict(moving: true) && !Verdict(queued: true), "unfinished movement");
            Assert.True(!Verdict(closed: false) && !Verdict(far: -48f), "opening or crossing at any frame");
        }
    }
}
