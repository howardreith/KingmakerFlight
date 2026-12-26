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
            Assert.Equal(0, HeadroomSampling.Between(0.2f, 0.004f, 0.003f, 1f, 1f), "a lift within tolerance (a real floor's millimetres) is flat");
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
            // R44: a planned course's own sweep is a quote, judged QuoteStrictness stricter; the margin covers both.
            Assert.True(worst + HeadroomSampling.QuoteStrictness <= Headroom.Margin,
                "worst excess " + worst.ToString("0.0000") + " m over the sampled support (sill " + sill + "), with the quote's strictness");
        }

        // --- R44: the quote and the running leg's recheck of the same route --------------------------------------------------

        // The indoor band's top over a lift-free floor, with the body's height folded in: a station is legal while altitude +
        // support top stays under it. The indoor limit is the band less the margin.
        private const float Band = 1.20f;

        // A real floor: 0 to 4 mm of lift everywhere, linear between nodes 5 cm apart.
        private sealed class Floorplan
        {
            public float Left, Width, Sill;
            public float[] Noise;

            public float Floor(float x) => Sill > 0f ? HeadroomSamplingTests.Floor(x, Left, Width, Sill) : 0f;

            public float Lift(float x)
            {
                float sill = Sill > 0f ? HeadroomSamplingTests.Lift(x, Left, Width, Sill) : 0f;
                float at = Math.Max(0f, x) / 0.05f;
                int i = Math.Min((int)at, Noise.Length - 2);
                float t = Math.Min(1f, at - i);
                return sill + Noise[i] + (Noise[i + 1] - Noise[i]) * t;
            }

            public float Top(float x) => Floor(x) + Lift(x);
        }

        // One sweep as FloorProbe.Route takes it: from the station at origin, every ordinary step to the route's end (the last
        // station on the end), with the extra stations beside a step by HeadroomSampling.Between. True when every station's
        // body (raised by strictness) is under the band. Counts the stations swept.
        private static bool Sweep(Floorplan f, float origin, float end, Func<float, float> altitude, float strictness, bool refine, ref long stations)
        {
            if (altitude(origin) + f.Top(origin) + strictness > Band) return false;
            float distance = end - origin;
            int steps = (int)Math.Ceiling(distance / FloorSafety.Step - 1e-6);
            float previous = origin;
            for (int j = 1; j <= steps; j++)
            {
                float x = origin + distance * j / steps;
                int extra = refine ? HeadroomSampling.Between(x - previous, f.Lift(previous), f.Lift(x), f.Floor(previous), f.Floor(x)) : 0;
                for (int k = 1; k <= extra; k++)
                {
                    float fine = previous + (x - previous) * k / (extra + 1);
                    stations++;
                    if (altitude(fine) + f.Top(fine) + strictness > Band) return false;
                }
                stations++;
                if (altitude(x) + f.Top(x) + strictness > Band) return false;
                previous = x;
            }
            return true;
        }

        private sealed class QuoteResult
        {
            public int Orders, Accepted, Stopped;
            public long QuoteStations;
        }

        // Level orders at the indoor limit to a destination whose cap clamps the order's height, quoted by one sweep and, once
        // accepted, rechecked in flight from wherever the flyer is: every 2 cm of travel, stations started there.
        private static QuoteResult LevelOrders(int orders, bool sill, bool asBuilt, int seed)
        {
            var random = new Random(seed);
            var result = new QuoteResult();
            for (int n = 0; n < orders; n++)
            {
                float length = 3f + (float)random.NextDouble() * 3f;
                var f = new Floorplan { Noise = new float[(int)(length / 0.05f) + 3] };
                for (int i = 0; i < f.Noise.Length; i++) f.Noise[i] = (float)random.NextDouble() * 0.004f;
                if (sill)
                {
                    f.Sill = 0.02f + (float)random.NextDouble() * 0.23f;
                    f.Width = 0.1f + (float)random.NextDouble() * 0.9f;
                    // The sill's far edge 0 to 0.6 m before the destination.
                    f.Left = length - (float)random.NextDouble() * 0.6f - f.Width;
                }
                float origin = (float)random.NextDouble() * 0.1f;
                float from = Band - Headroom.Margin;
                // The level order at the limit is clamped to the endpoint's cap.
                float to = Math.Min(from, Band - f.Top(length) - Headroom.Margin);
                Func<float, float> altitude = x => from + (to - from) * (x - origin) / (length - origin);
                result.Orders++;
                long stations = 0;
                bool accepted = asBuilt
                    ? Sweep(f, origin, length, altitude, 0f, false, ref stations)
                    : Sweep(f, origin, length, altitude, HeadroomSampling.QuoteStrictness, true, ref stations);
                result.QuoteStations += stations;
                if (!accepted) continue;
                result.Accepted++;
                for (float p = origin + 0.02f; p < length - 0.01f; p += 0.02f)
                {
                    long ignored = 0;
                    if (!Sweep(f, p, length, altitude, 0f, !asBuilt, ref ignored)) { result.Stopped++; break; }
                }
            }
            return result;
        }

        public static void NoOrderTheQuoteAcceptsIsRefusedByARecheckOfTheSameRoute()
        {
            QuoteResult sill = LevelOrders(6000, true, false, 20261225);
            Assert.True(sill.Accepted > 0, "the quote accepted no straight order across a sill: the property tests nothing");
            Assert.Equal(0, sill.Stopped, sill.Accepted + " straight orders accepted across a sill; " + sill.Stopped + " stopped by a recheck in flight");
            QuoteResult floor = LevelOrders(3000, false, false, 20261226);
            Assert.Equal(floor.Orders, floor.Accepted, "over an uneven floor with no sill every level order at the limit stays one straight order");
            Assert.Equal(0, floor.Stopped, "over an uneven floor no accepted order is stopped");
        }

        // The second freeze's review (Codex R2-F3): the property above skips the orders its straight sweep refuses, and the
        // product plans those as courses (the frozen turn-based sill passes through that branch). Here each refused straight
        // order is planned as the product plans a course under the band: the lowest cap at the caps' own stations (every
        // ordinary step, and every fine step beside a step), less the margin; the descent made in place before the route, the
        // route flown level at that height to the endpoint beside the sill. The course is quoted by the same sweep, judged
        // QuoteStrictness higher, and once accepted it is rechecked in flight from wherever the flyer is.
        private static QuoteResult PlannedCourses(int orders, int seed)
        {
            var random = new Random(seed);
            var result = new QuoteResult();
            for (int n = 0; n < orders; n++)
            {
                float length = 3f + (float)random.NextDouble() * 3f;
                var f = new Floorplan { Noise = new float[(int)(length / 0.05f) + 3] };
                for (int i = 0; i < f.Noise.Length; i++) f.Noise[i] = (float)random.NextDouble() * 0.004f;
                f.Sill = 0.02f + (float)random.NextDouble() * 0.23f;
                f.Width = 0.1f + (float)random.NextDouble() * 0.9f;
                f.Left = length - (float)random.NextDouble() * 0.6f - f.Width;
                float origin = (float)random.NextDouble() * 0.1f;
                float from = Band - Headroom.Margin;
                float to = Math.Min(from, Band - f.Top(length) - Headroom.Margin);
                Func<float, float> straight = x => from + (to - from) * (x - origin) / (length - origin);
                long ignored = 0;
                if (Sweep(f, origin, length, straight, HeadroomSampling.QuoteStrictness, true, ref ignored)) continue;
                // The caps at their stations, as the planner reads them.
                float lowest = Band - f.Top(origin);
                int steps = (int)Math.Ceiling((length - origin) / FloorSafety.Step - 1e-6);
                float previous = origin;
                for (int j = 1; j <= steps; j++)
                {
                    float x = origin + (length - origin) * j / steps;
                    int extra = HeadroomSampling.Between(x - previous, f.Lift(previous), f.Lift(x), f.Floor(previous), f.Floor(x));
                    for (int k = 1; k <= extra; k++) lowest = Math.Min(lowest, Band - f.Top(previous + (x - previous) * k / (extra + 1)));
                    lowest = Math.Min(lowest, Band - f.Top(x));
                    previous = x;
                }
                float low = lowest - Headroom.Margin;
                if (low < 0.5f) continue;
                Func<float, float> course = x => low;
                result.Orders++;
                long stations = 0;
                if (!Sweep(f, origin, length, course, HeadroomSampling.QuoteStrictness, true, ref stations)) continue;
                result.QuoteStations += stations;
                result.Accepted++;
                for (float p = origin + 0.02f; p < length - 0.01f; p += 0.02f)
                {
                    long none = 0;
                    if (!Sweep(f, p, length, course, 0f, true, ref none)) { result.Stopped++; break; }
                }
            }
            return result;
        }

        public static void NoPlannedCourseTheQuoteAcceptsIsRefusedByARecheckOfTheSameRoute()
        {
            QuoteResult courses = PlannedCourses(6000, 20261227);
            Assert.True(courses.Accepted > 0, "no refused straight order was accepted as a course: the property tests nothing");
            Assert.Equal(0, courses.Stopped, courses.Accepted + " courses accepted across a sill (of " + courses.Orders + " planned); "
                + courses.Stopped + " stopped by a recheck in flight");
        }

        public static void AsBuiltBeforeR44TheQuoteAcceptedOrdersItsRecheckThenStopped()
        {
            QuoteResult sill = LevelOrders(3000, true, true, 20261225);
            Assert.True(sill.Stopped > 0, "the 0.2 m comb and a sliding recheck agree in this model (" + sill.Accepted
                + " accepted, none stopped): the property above would not test anything");
        }

        public static void AnUnevenFloorIsSweptAtTheOrdinaryStep()
        {
            // The station count of one level order over an uneven floor (no sill): every 0.2 m, as before the caps' refinement.
            var f = new Floorplan { Noise = new float[100] };
            var random = new Random(7);
            for (int i = 0; i < f.Noise.Length; i++) f.Noise[i] = (float)random.NextDouble() * 0.004f;
            long stations = 0;
            Sweep(f, 0f, 4f, x => Band - Headroom.Margin, HeadroomSampling.QuoteStrictness, true, ref stations);
            Assert.Equal(20L, stations, "a 4 m route over a floor reading up to 4 mm of lift: 20 stations");
        }

        public static void WithoutRefinementTheSameModelExceedsTheMarginSoThePropertyCanFail()
        {
            float worst = WorstExcess(2000, false, out int _);
            Assert.True(worst > Headroom.Margin, "the ordinary step alone stays within the margin (" + worst.ToString("0.0000") + " m): the property would not test anything");
        }
    }
}
