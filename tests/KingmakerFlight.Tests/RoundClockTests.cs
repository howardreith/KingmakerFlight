using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Pro review R18: the real-time round clock, outside the game.</summary>
    public static class RoundClockTests
    {
        public static void ARealTimeRoundIsSixGameSecondsOfRealTimeCombat()
        {
            var clock = new RoundClock(100.0);
            float? done = null;
            double now = 100.0;
            int frames = 0;
            while (done == null && frames < 400) { now += .04; frames++; done = clock.Tick(now, .04f, .2f, true, 9f); }
            Assert.True(frames >= 149 && frames <= 151, "about six seconds of frames: " + frames);
            Assert.True(done.HasValue && System.Math.Abs(done.Value - frames * .2f) < .01f, "every frame's 0.2 m counted: " + done);
        }

        public static void TurnBasedTimeAndPausesDoNotCountAndStepsAreBounded()
        {
            var clock = new RoundClock(0.0);
            double now = 0.0;
            for (int i = 0; i < 75; i++) { now += .04; Assert.True(clock.Tick(now, .04f, 0f, false, 9f) == null, "three seconds in"); }
            // Ten seconds of turn-based combat (or a pause) between two real-time frames: not part of the round.
            now += 10.04;
            Assert.True(clock.Tick(now, .04f, 0f, false, 9f) == null, "the gap is not counted");
            float? done = null;
            while (done == null && now < 30.0) { now += .04; done = clock.Tick(now, .04f, 0f, false, 9f); }
            Assert.True(now > 15.9 && now < 16.2, "the round ends after six seconds of real-time frames, at " + now);
            var bounded = new RoundClock(0.0);
            bounded.Tick(.04, .04f, 5f, true, 9f);
            Assert.True(bounded.Airborne <= 9f * .04f + .1f + 1e-4f, "a displacement counts only as far as the speed allows: " + bounded.Airborne);
        }
    }
}
