using System;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class CruisePoseTests
    {
        public static void AStationaryClimbAndAWarpCannotProduceTravelLean()
        {
            var pose = new CruisePose();
            for (int i = 0; i < 40; i++) pose.Observe(10f, -4f, .02f, false);
            Assert.Equal(0f, pose.Lean, "no horizontal movement");
            pose.Observe(23f, 7f, .02f, false);
            Assert.Equal(0f, pose.Lean, "warp");
            Assert.Equal(0f, pose.Bank, "no turn");
        }

        public static void CruiseReversesGraduallyAndStopsUprightAtDifferentFrameRates()
        {
            foreach (int hz in new[] { 30, 60, 120 })
            {
                float dt = 1f / hz;
                var pose = new CruisePose();
                for (int i = 0; i <= hz; i++) pose.Observe(0f, i * dt * 3f, dt, false);
                Assert.Equal(66f, pose.Lean, "steady cruising angle");
                Assert.True(pose.LegPitch > 50f && pose.LegPitch < pose.Lean, "legs trail with a relaxed bend");
                pose.Observe(0f, 3f, 0f, false);
                Assert.Equal(66f, pose.Lean, "pause");
                pose.Observe(0f, 3f, dt, false);
                Assert.True(pose.Lean > 65f, "one-frame stall");
                float peak = 0f;
                for (int i = 1; i <= hz; i++)
                {
                    float before = pose.Yaw;
                    pose.Observe(0f, 3f - i * dt * 3f, dt, false);
                    float delta = Math.Abs((pose.Yaw - before + 540f) % 360f - 180f);
                    Assert.True(delta <= 360f * dt + .001f, "bounded yaw");
                    peak = Math.Max(peak, Math.Abs(pose.Bank));
                }
                Assert.True(peak > 5f && peak <= 16f && Math.Abs(pose.Yaw) > 179f, "bank through the reversal");
                for (int i = 0; i < hz; i++) pose.Observe(0f, 0f, dt, false);
                Assert.Equal(0f, pose.Lean, "stop");
                Assert.Equal(0f, pose.Bank, "upright again");
            }
        }

        public static void AttackAndCastYieldImmediatelyThenEaseBackIn()
        {
            var pose = new CruisePose();
            for (int i = 0; i < 40; i++) pose.Observe(.05f * i, 0f, .02f, false);
            Assert.Equal(1f, pose.UpperWeight, "armed travel");
            pose.Observe(2f, 0f, .02f, true);
            Assert.Equal(0f, pose.UpperWeight, "attack");
            pose.Observe(2.05f, 0f, .02f, false);
            Assert.True(pose.UpperWeight > 0f && pose.UpperWeight < .05f, "no snap on recovery");
            pose.Reset();
            Assert.Equal(0f, pose.Lean, "new body");
        }
    }
}
