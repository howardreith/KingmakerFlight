using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 17 continuation (Pro review R32): the caps' sampling beside a step, against the review's sill model. A straight
    /// route crosses a sill of height 2 to 25 cm (the most the support rule lifts) and width 0.1 to 1.0 m at any offset; the
    /// support under the body is the floor plus the contact sphere's lift beside each edge. A course planned at the caps
    /// changes height linearly between two samples; whatever stations a sweep chooses, the support it meets is never more
    /// than the margin above that line, so the planner's course at the caps is not refused at a point between its samples.
    /// </summary>
    public static class HeadroomSamplingTests
    {
        // The support top at x along a route crossing a sill [left, left + width] of height s: the sill's top on it, and the
        // 0.4 m sphere's lift beside each edge (zero beyond reach).
        private static float Floor(float x, float left, float width, float s) => x >= left && x <= left + width ? s : 0f;

        private static float Lift(float x, float left, float width, float s)
        {
            if (x >= left && x <= left + width) return 0f;
            float d = x < left ? left - x : x - (left + width);
            if (d >= 0.4f) return 0f;
            return Math.Max(0f, s + (float)Math.Sqrt(0.16f - d * d) - 0.4f);
        }

        private static float Top(float x, float left, float width, float s) => Floor(x, left, width, s) + Lift(x, left, width, s);

        // The sampled positions: every ordinary step from the route's start, refined between two stations by the rule.
        private static List<float> Samples(float length, float left, float width, float s, float origin, bool refine = true)
        {
            var samples = new List<float>();
            float previous = origin;
            samples.Add(previous);
            for (float x = origin + FloorSafety.Step; x <= length + 1e-4f; x += FloorSafety.Step)
            {
                int extra = HeadroomSampling.Between(x - previous, Lift(previous, left, width, s), Lift(x, left, width, s),
                    Floor(previous, left, width, s), Floor(x, left, width, s));
                if (!refine) extra = 0;
                for (int k = 1; k <= extra; k++) samples.Add(previous + (x - previous) * k / (extra + 1));
                samples.Add(x);
                previous = x;
            }
            return samples;
        }

        public static void FlatFloorKeepsTheOrdinaryStepAndAStepIsSampledEveryTwoAndAHalfCentimetres()
        {
            Assert.Equal(0, HeadroomSampling.Between(0.2f, 0f, 0f, 1f, 1f), "flat, unlifted floor: no extra samples");
            Assert.Equal(7, HeadroomSampling.Between(0.2f, 0.01f, 0f, 1f, 1f), "a lift at either station: every 2.5 cm");
            Assert.Equal(7, HeadroomSampling.Between(0.2f, 0f, 0f, 1f, 1.05f), "a floor level change: every 2.5 cm");
            Assert.Equal(0, HeadroomSampling.Between(0.2f, 0f, 0f, 1f, 1.004f), "a level change within tolerance is flat");
        }

        // The worst excess of the support over the chord between two consecutive samples, over random sills.
        private static float WorstExcess(int sills, bool refine, out int worstSill)
        {
            var random = new Random(20261224);
            worstSill = -1;
            float worst = 0f;
            for (int n = 0; n < sills; n++)
            {
                float length = 3f + (float)random.NextDouble() * 3f;
                float s = 0.02f + (float)random.NextDouble() * 0.23f;
                float width = 0.1f + (float)random.NextDouble() * 0.9f;
                float left = 0.6f + (float)random.NextDouble() * (length - width - 1.2f);
                // A route may begin up to 0.1 m from the flyer (the order's accepted offset): the stations start there.
                float origin = (float)random.NextDouble() * 0.1f;
                List<float> samples = Samples(length, left, width, s, origin, refine);
                // The planned course at the caps changes height linearly between two consecutive samples, so between them the
                // body rests on the chord of the sampled support; a sweep at any station meets the support itself. Every 5 mm
                // between two samples, the support's excess over that chord.
                for (int k = 0; k + 1 < samples.Count; k++)
                {
                    float a = samples[k], b = samples[k + 1], ta = Top(a, left, width, s), tb = Top(b, left, width, s);
                    for (float x = a; x <= b; x += 0.005f)
                    {
                        float chord = ta + (tb - ta) * (x - a) / (b - a);
                        float excess = Top(x, left, width, s) - chord;
                        if (excess > worst) { worst = excess; worstSill = n; }
                    }
                }
            }
            return worst;
        }

        public static void ForAnySillTheSupportBetweenSamplesIsNeverMoreThanTheMarginAboveTheSampledSupport()
        {
            float worst = WorstExcess(20000, true, out int sill);
            Assert.True(worst <= Headroom.Margin, "worst excess " + worst.ToString("0.0000") + " m over the sampled support (sill " + sill + ")");
        }

        public static void WithoutRefinementTheSameModelExceedsTheMarginSoThePropertyCanFail()
        {
            float worst = WorstExcess(2000, false, out int _);
            Assert.True(worst > Headroom.Margin, "the ordinary step alone stays within the margin (" + worst.ToString("0.0000") + " m): the property would not test anything");
        }
    }
}
