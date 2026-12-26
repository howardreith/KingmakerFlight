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

        // Codex round 5 (R2-F3): one tick of travel at the Wings speed (3.048 m/s at about 0.038 s a frame): the height written
        // trails the progress by this much (the arch's diagnosis in block s17-r2b).
        private const float WrittenLag = 0.12f;

        // The production recheck of a running leg from progress p: the starting station inspected at the written height (the
        // body's native height, a tick behind), every station beyond it at Trajectory.Forecast (FloorProbe.Route with the leg's
        // travel). The leg is observed up to p first.
        private static bool RecheckLeg(Floorplan f, Trajectory leg, float p, float end)
        {
            leg.Observe(1, p, 0f, true);
            float written = leg.AltitudeAt(Math.Max(0f, leg.ProgressMetres - WrittenLag));
            Func<float, float> heights = x => Math.Abs(x - p) < 1e-5f ? written : leg.Forecast(1, x, 0f, written, false);
            long none = 0;
            return Sweep(f, p, end, heights, 0f, true, ref none);
        }

        private sealed class QuoteResult
        {
            public int Orders, Accepted, Stopped, ClimbingBack, AcceptedClimbingBack, ByTrailOnly, AcceptedByTrailOnly;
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
                    : Sweep(f, origin, length, x => HeadroomSampling.QuotedHeight(y => altitude(origin + y), x - origin, HeadroomSampling.QuoteTrail(3.048f)),
                        HeadroomSampling.QuoteStrictness, true, ref stations);
                result.QuoteStations += stations;
                if (!accepted) continue;
                result.Accepted++;
                if (asBuilt)
                {
                    // Before R44 (the 0.2 m comb): kept as it was, to show the property tests something.
                    for (float p = origin + 0.02f; p < length - 0.01f; p += 0.02f)
                    {
                        long ignored = 0;
                        if (!Sweep(f, p, length, altitude, 0f, false, ref ignored)) { result.Stopped++; break; }
                    }
                    continue;
                }
                var straightLeg = new Trajectory(new List<RoutePoint> { new RoutePoint(origin, 0f, 0f), new RoutePoint(length, 0f, 0f) }, from, to);
                straightLeg.Observe(1, origin, 0f, true);
                for (float p = origin + 0.02f; p < length - 0.01f; p += 0.02f)
                    if (!RecheckLeg(f, straightLeg, p, length)) { result.Stopped++; break; }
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

        // The second freeze's review (Codex R2-F3), then round 3: the property above skips the orders its straight sweep refuses,
        // and the product plans those as courses. Each refused straight order is planned by the production planner
        // (CoursePlanner.Plan, with the caps at the caps' own stations: every ordinary step, and every fine step beside a step,
        // less the margin), and flown as its stages say: a descent in place, each flight reaching its height by its ReachBy and
        // level after it, a climb back where the plan has one. The course is quoted by the same sweep, judged QuoteStrictness
        // higher, and once accepted it is rechecked in flight from wherever the flyer is. A step near the end (the endpoint
        // beside it) and a step part way along (an ordinary uneven floor rising and falling again) are both drawn.
        private static QuoteResult PlannedCourses(int orders, int seed, bool nearEnd)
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
                f.Left = nearEnd ? length - (float)random.NextDouble() * 0.6f - f.Width : 0.8f + (float)random.NextDouble() * (length - 2.2f - f.Width);
                float origin = (float)random.NextDouble() * 0.1f;
                float from = Band - Headroom.Margin;
                float to = Math.Min(from, Band - f.Top(length) - Headroom.Margin);
                Func<float, float> straight = x => from + (to - from) * (x - origin) / (length - origin);
                float trail = HeadroomSampling.QuoteTrail(3.048f);
                long ignored = 0;
                // Round 6: the straight quote as production takes it (with its trail); one it refuses goes to the planner.
                if (Sweep(f, origin, length, x => HeadroomSampling.QuotedHeight(y => straight(origin + y), x - origin, trail),
                    HeadroomSampling.QuoteStrictness, true, ref ignored)) continue;
                long plainIgnored = 0;
                bool byTrailOnly = Sweep(f, origin, length, straight, HeadroomSampling.QuoteStrictness, true, ref plainIgnored);
                if (byTrailOnly) result.ByTrailOnly++;
                // The caps at their stations, as the planner reads them (along the route from its start).
                var caps = new List<HeadroomSample> { new HeadroomSample(0f, Band - f.Top(origin) - Headroom.Margin) };
                int steps = (int)Math.Ceiling((length - origin) / FloorSafety.Step - 1e-6);
                float previous = origin;
                for (int j = 1; j <= steps; j++)
                {
                    float x = origin + (length - origin) * j / steps;
                    int extra = HeadroomSampling.Between(x - previous, f.Lift(previous), f.Lift(x), f.Floor(previous), f.Floor(x));
                    for (int k = 1; k <= extra; k++)
                    {
                        float fine = previous + (x - previous) * k / (extra + 1);
                        caps.Add(new HeadroomSample(fine - origin, Band - f.Top(fine) - Headroom.Margin));
                    }
                    caps.Add(new HeadroomSample(x - origin, Band - f.Top(x) - Headroom.Margin));
                    previous = x;
                }
                CoursePlan plan = CoursePlanner.Plan(from, to, 0.5f, caps, length - origin, PassagePlanner.LeadFor(3.048f));
                if (plan.Refusal != null || plan.Lands || plan.Unchanged) continue;
                Func<float, float> course = x => FlownHeight(plan, from, x - origin);
                result.Orders++;
                if (plan.ClimbsBack) result.ClimbingBack++;
                // Round 6: each flown stage quoted as FlightAim quotes it, over its own piece, the trail inside the stage.
                long stations = 0;
                bool quoted = true;
                foreach (CourseStage stage in plan.Stages)
                {
                    if (stage.Step != CourseStep.Fly || stage.Metres < 0.01f) continue;
                    float a = origin + stage.FromAlong, z = origin + stage.ToAlong;
                    float by = Math.Max(1e-4f, Math.Min(stage.ReachBy, stage.Metres));
                    Func<float, float> stagePlan = y => stage.FromHeight + (stage.ToHeight - stage.FromHeight) * Math.Min(1f, Math.Max(0f, y) / by);
                    if (!Sweep(f, a, z, x => HeadroomSampling.QuotedHeight(stagePlan, x - a, trail), HeadroomSampling.QuoteStrictness, true, ref stations)) { quoted = false; break; }
                }
                if (!quoted) continue;
                if (byTrailOnly) result.AcceptedByTrailOnly++;
                result.QuoteStations += stations;
                result.Accepted++;
                if (plan.ClimbsBack) result.AcceptedClimbingBack++;
                // Round 4: in flight, each Fly stage is a leg with its own Trajectory (from, to, ReachBy), observed as the flyer
                // moves; the height written trails the progress by a step; the recheck of the leg's remaining route reads
                // Trajectory.Forecast from that progress and written height (FloorProbe.Route's forecast for a running leg).
                bool stopped = false;
                foreach (CourseStage stage in plan.Stages)
                {
                    if (stage.Step != CourseStep.Fly || stage.Metres < 0.05f || stopped) continue;
                    float a = origin + stage.FromAlong, z = origin + stage.ToAlong;
                    var leg = new Trajectory(new List<RoutePoint> { new RoutePoint(a, 0f, 0f), new RoutePoint(z, 0f, 0f) }, stage.FromHeight, stage.ToHeight,
                        Math.Max(0.01f, Math.Min(stage.ReachBy, stage.Metres)));
                    leg.Observe(1, a, 0f, true);
                    for (float p = a + 0.02f; p < z - 0.01f && !stopped; p += 0.02f)
                        if (!RecheckLeg(f, leg, p, z)) stopped = true;
                }
                if (stopped) result.Stopped++;
            }
            return result;
        }

        // The height a course's stages give at `along` (from the route's start): a descent in place sets the height before the
        // route; a flight goes from its starting height to its end height by ReachBy metres into the stage, then level.
        private static float FlownHeight(CoursePlan plan, float start, float along)
        {
            float height = start;
            foreach (CourseStage stage in plan.Stages)
            {
                if (stage.Step == CourseStep.DescendInPlace) { height = stage.ToHeight; continue; }
                if (stage.Step != CourseStep.Fly) continue;
                if (along < stage.FromAlong) return height;
                float into = along - stage.FromAlong, by = Math.Max(1e-4f, Math.Min(stage.ReachBy, stage.Metres));
                height = into >= by ? stage.ToHeight : stage.FromHeight + (stage.ToHeight - stage.FromHeight) * into / by;
                if (along <= stage.ToAlong) return height;
                height = stage.ToHeight;
            }
            return height;
        }

        public static void NoPlannedCourseTheQuoteAcceptsIsRefusedByARecheckOfTheSameRoute()
        {
            QuoteResult nearEnd = PlannedCourses(6000, 20261227, true);
            Assert.True(nearEnd.Accepted > 0, "no refused straight order was accepted as a course: the property tests nothing");
            Assert.Equal(0, nearEnd.Stopped, nearEnd.Accepted + " planner courses accepted beside a step at the end (of " + nearEnd.Orders + " planned); "
                + nearEnd.Stopped + " stopped by a recheck in flight");
            QuoteResult partWay = PlannedCourses(6000, 20261228, false);
            Assert.True(partWay.Accepted > 0 && partWay.AcceptedClimbingBack > 0, "no course over a step part way along, or none accepted climbing back after it ("
                + partWay.Accepted + " accepted, " + partWay.AcceptedClimbingBack + " of them climbing back)");
            Assert.Equal(0, partWay.Stopped, partWay.Accepted + " planner courses accepted over a step part way along; " + partWay.Stopped + " stopped by a recheck in flight");
            // Round 6: orders the straight quote refuses only because of its trail go to the planner too, and are covered.
            Assert.True(nearEnd.ByTrailOnly + partWay.ByTrailOnly > 0, "no order was sent to the planner by the trail alone: the case is not exercised");
            System.Console.WriteLine("planner courses: near end " + nearEnd.Accepted + "/" + nearEnd.Orders + " accepted (" + nearEnd.AcceptedByTrailOnly + " of "
                + nearEnd.ByTrailOnly + " sent by the trail alone), part way " + partWay.Accepted + "/" + partWay.Orders + " (" + partWay.AcceptedByTrailOnly
                + " of " + partWay.ByTrailOnly + "), climbing back accepted " + partWay.AcceptedClimbingBack);
        }

        public static void ADescendingQuoteJudgesTheHeightTheTrailCanStillBeAt()
        {
            float trail = HeadroomSampling.QuoteTrail(3.048f);
            Assert.Near(3.048f * PassagePlanner.LagSeconds, trail, "a trail of LagSeconds of travel at Wings speed");
            // A descent from 2.5 m at 4 m of height a metre (a course's steep glide): judged a trail earlier along it, never above
            // where it started; a climb judged at its plan; a level order unchanged.
            Func<float, float> glide = x => Math.Max(1.08f, 2.5f - 4f * x);
            Assert.Near(2.5f, HeadroomSampling.QuotedHeight(glide, 0f, trail), "at the start: the starting height, not 1.2 m above it (block s17-r6a)");
            Assert.Near(glide(0.2f - trail), HeadroomSampling.QuotedHeight(glide, 0.2f, trail), "0.2 m along: the height a trail earlier");
            Func<float, float> climb = x => 0.5f + x;
            Assert.Near(climb(1f), HeadroomSampling.QuotedHeight(climb, 1f, trail), "a climb: its plan");
            Assert.Near(1.2f, HeadroomSampling.QuotedHeight(x => 1.2f, 2f, trail), "level: unchanged");
        }

        public static void TheRechecksStartingStationReadsTheWrittenHeightNotTheProgress()
        {
            // A descent from 1.10 m to 0.60 m over 1 m, a ceiling band leaving 0.80 m of headroom from 0.50 m on: at 0.55 m along
            // the progress height is 0.825 m, the written one (a tick, 0.12 m, behind) 0.885 m.
            var leg = new Trajectory(new List<RoutePoint> { new RoutePoint(0f, 0f, 0f), new RoutePoint(1f, 0f, 0f) }, 1.1f, 0.6f);
            leg.Observe(1, 0f, 0f, true);
            leg.Observe(1, 0.55f, 0f, true);
            float progressHeight = leg.AltitudeAt(leg.ProgressMetres), written = leg.AltitudeAt(leg.ProgressMetres - WrittenLag);
            Assert.True(written > progressHeight + 0.05f, "the written height trails above the progress height on a descent");
            float headroom = Band - 0.86f; // a body at 0.86 m fits, at 0.885 m it does not
            Func<float, float> atProgress = x => leg.Forecast(1, x, 0f, written, false);
            Func<float, float> atWritten = x => Math.Abs(x - 0.55f) < 1e-5f ? written : leg.Forecast(1, x, 0f, written, false);
            Assert.True(atProgress(0.55f) + headroom <= Band, "read at the progress height the starting station passes");
            Assert.True(atWritten(0.55f) + headroom > Band, "read at the written height, as production does, it does not: the two differ");
        }

        public static void TheBeforeR44CapRuleRefinedAnyPositiveLift()
        {
            // Codex round 9, R2-F3: the lab's before-R44 control refines the caps as e9fa9dc's parent did.
            Assert.Equal(7, HeadroomSampling.BetweenBeforeR44(0.2f, 0.002f, 0f, 0f, 0f), "a 2 mm lift was a step before R44");
            Assert.Equal(0, HeadroomSampling.Between(0.2f, 0.002f, 0f, 0f, 0f), "a 2 mm lift is flat since R44");
            Assert.Equal(HeadroomSampling.Between(0.2f, 0.02f, 0f, 0f, 0f), HeadroomSampling.BetweenBeforeR44(0.2f, 0.02f, 0f, 0f, 0f), "a real step: both refine");
            Assert.Equal(0, HeadroomSampling.BetweenBeforeR44(0.2f, 0f, 0f, 0f, 0f), "flat floor: neither");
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
