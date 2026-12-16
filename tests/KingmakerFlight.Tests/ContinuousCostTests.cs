using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The continuous-flight price (Sprint 08): pilot off H + V; pilot on a climb max(H, V) + V with DC 20 when the rise
    /// exceeds H, a descent max(H, V), level travel H; bend fees on top. The mission's table, row for row.
    /// </summary>
    public static class ContinuousCostTests
    {
        private static ManeuverCost Pilot(float forward, float rise) => ManeuverCost.Of(forward, 1f, 1f + rise, (System.Collections.Generic.IList<RouteBend>)null);

        private static void Row(float forward, float rise, float off, float on, bool dc20)
        {
            string row = forward + " m forward, " + rise + " m: ";
            Assert.Near(off, ManeuverCost.Ordinary(forward, 1f, 1f + rise), row + "pilot off");
            ManeuverCost cost = Pilot(forward, rise);
            Assert.Near(on, cost.TotalMetres, row + "pilot on");
            Assert.Equal(dc20, cost.CheckDc == 20, row + "DC 20 (" + (cost.CheckDc?.ToString() ?? "none") + ")");
        }

        public static void TheMissionTableRowForRow()
        {
            Row(4f, 2f, 6f, 6f, false);
            Row(4f, 4f, 8f, 8f, false);
            Row(2f, 4f, 6f, 8f, true);
            Row(0f, 4f, 4f, 8f, true);
            Row(4f, -2f, 6f, 4f, false);
            Row(2f, -4f, 6f, 4f, false);
        }

        public static void LevelTravelCostsItsRoute()
        {
            Row(5f, 0f, 5f, 5f, false);
        }

        public static void AThreeMetreWalkWithAOneMetreClimbCostsFourMetresUnderBothSettings()
        {
            Row(3f, 1f, 4f, 4f, false);
        }

        public static void ExactlyFortyFiveDegreesIsNotSteep()
        {
            // Unrounded rise against H: equality (within numerical noise) is not steep; just over it is.
            Assert.True(Pilot(3f, 3f).CheckDc == null, "45 degrees: no check");
            Assert.True(Pilot(3f, 3.0004f).CheckDc == null, "noise at equality: no check");
            Assert.Equal(20, Pilot(3f, 3.01f).CheckDc ?? 0, "just above 45 degrees: DC 20");
            Assert.True(Pilot(3f, 2.99f).CheckDc == null, "just below: none");
        }

        public static void ADescentNeverPaysTwiceForItsRoute()
        {
            Assert.Near(0f, Pilot(4f, -2f).DescentMetres, "a shallow descent adds nothing beyond its route");
            Assert.Near(2f, Pilot(2f, -4f).DescentMetres, "a steep descent adds its extra drop");
            Assert.Near(4f, Pilot(0f, -4f).TotalMetres, "a vertical descent costs its drop");
        }
    }
}
