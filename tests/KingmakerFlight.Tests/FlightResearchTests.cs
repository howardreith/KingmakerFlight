using System;
using System.Collections.Generic;
using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>Test-only models. No damage, saves, area hooks or target changes in the product.</summary>
    public static class FlightResearchTests
    {
        private enum Cause { PhysicalLoss, WingedFailure, Stop, Land, Expiry, Dispel, Unreadable, Shock, Disabled, Death, AntimagicUnknown }

        // A hypothetical, single-use impact receipt issued only after verified intentional
        // classification and support. No serialization. Re-entering play clears all authority.
        private sealed class Drops
        {
            private readonly Dictionary<object, decimal> pending = new Dictionary<object, decimal>();

            public object Start(Cause cause, decimal worldHeight, int failureBy = 0)
            {
                if (cause != Cause.PhysicalLoss && !(cause == Cause.WingedFailure && failureBy >= 5)) return null;
                var id = new object();
                pending.Add(id, worldHeight);
                return id;
            }

            public void Interrupted(object id) { if (id != null) pending.Remove(id); }
            public void Reload() => pending.Clear();

            public int Impact(object id, decimal? firstSupport, bool feather = false, bool alreadyHit = false, decimal protectedMetres = 0)
            {
                if (id == null || !pending.TryGetValue(id, out decimal start)) return 0;
                pending.Remove(id);
                if (feather || alreadyHit || !firstSupport.HasValue || protectedMetres < 0) return 0;
                decimal unprotected = Math.Max(0, start - firstSupport.Value - protectedMetres);
                return (int)Math.Min(20, decimal.Floor(unprotected / 3.048m));
            }
        }

        public static void SyntheticFallThresholdsMeasureOnlyUnprotectedTravelToFirstSupport()
        {
            var drops = new Drops();
            foreach (decimal distance in new[] { 3.000m, 3.047999m, 3.048m, 6.095999m, 6.096m, 9m, 9.143999m, 9.144m, 60.959999m, 60.960m, 100m })
            {
                int expected = distance < 3.048m ? 0 : distance < 6.096m ? 1 : distance < 9.144m ? 2
                    : distance == 9.144m ? 3 : distance < 60.96m ? 19 : 20;
                object id = drops.Start(Cause.PhysicalLoss, 12m + distance);
                Assert.Equal(expected, drops.Impact(id, 12m), "complete ten-foot increments at " + distance);
                Assert.Equal(0, drops.Impact(id, 0m), "late second collider");
            }
            Assert.Equal(1, drops.Impact(drops.Start(Cause.WingedFailure, 9, 5), 5), "raised first floor");
            Assert.Equal(1, drops.Impact(drops.Start(Cause.PhysicalLoss, 22), 0, protectedMetres: 18.288m), "hypothetical remaining drop");
            Assert.True(MagicalDescent.WithinGrace(9) && MagicalDescent.Seconds(9) < 3f, "current cap fits first round");
            Assert.True(MagicalDescent.Descends(MagicalDescent.Classify(true, false, false)), "named dispel");
            Assert.True(MagicalDescent.Descends(MagicalDescent.Classify(false, false, true)), "clean expiry");
        }

        public static void SyntheticImpactRequiresPositiveAuthorityAndCannotReplayAfterInterruption()
        {
            var drops = new Drops();
            foreach (Cause c in Enum.GetValues(typeof(Cause)))
                if (c != Cause.PhysicalLoss)
                    Assert.Null(drops.Start(c, 9, 4), "no fall for " + c);
            object Start() => drops.Start(Cause.PhysicalLoss, 9);
            Assert.Equal(0, drops.Impact(Start(), null), "unknown support");
            Assert.Equal(0, drops.Impact(Start(), 10), "raised above origin");
            var id = Start();
            Assert.Equal(0, drops.Impact(id, 0, feather: true), "protected");
            Assert.Equal(0, drops.Impact(id, 0), "later loss of protection");
            Assert.Equal(0, drops.Impact(Start(), 0, alreadyHit: true), "engine handled it");
            id = Start();
            drops.Interrupted(id);
            Assert.Equal(0, drops.Impact(id, 0), "another writer");
            id = Start();
            drops.Reload();
            Assert.Equal(0, drops.Impact(id, 0), "pre-load callback");
        }

        private const double Radius = 3.048;
        private static double Section(double dy) => Math.Abs(dy) > Radius ? -1 : Math.Sqrt(Radius * Radius - dy * dy);

        // Factual comparison model for an AbilityTargetsAround point after native target checks.
        private static bool PredictedNative(double across, double dy, double bodyRadius, bool lineOfSight = true) =>
            lineOfSight && Math.Max(across, Math.Abs(dy) <= 1.5 ? 0 : Math.Abs(dy) * .5) <= Radius + bodyRadius;

        public static void SyntheticDustVolumeSeparatesPointRadiusBodyExtentAndNativeDistance()
        {
            Assert.True(2 < Section(2) && 2 > Section(2.5), "open-space sphere");
            Assert.True(PredictedNative(2, 2, 0) && PredictedNative(2, 2.5, 0), "predicted discrepancy at 2.5 m");
            Assert.True(Section(3.5) < 0 && PredictedNative(0, 3.5, 0), "stacked targets");
            Assert.True(Section(3.5 - 3.5) == Radius && Section(0 - 3.5) < 0, "raised origin");
            Assert.True(!PredictedNative(3.25, 0, .1) && PredictedNative(3.25, 0, .3), "corpulence is a separate variable");
        }

        public static void SyntheticSpreadCountsTurnsAndCannotCrossASealedSurface()
        {
            bool Reaches(double? clearPath) => clearPath.HasValue && clearPath.Value >= 0 && clearPath.Value <= Radius;
            Assert.True(!Reaches(null) && !PredictedNative(1, 0, .5, false), "sealed wall");
            Assert.True(!Reaches(null) && Section(2) > 0, "sealed floor despite short vertical distance");
            Assert.True(Reaches(1.4 + 1.5) && !PredictedNative(2, 0, .5, false), "short open corner");
            Assert.True(!Reaches(1.6 + 1.5), "detour exceeds radius");
        }
    }
}
