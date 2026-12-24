using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// Sprint 16 owner item 10: one headroom decision offers only heights the route sweep would accept at that point, with
    /// the support lift and a precision margin, an explicit ground-only answer, and a quiet label at the cap.
    /// </summary>
    public static class HeadroomTests
    {
        private static readonly AltitudeLimits Normal = FlightDefaults.Limits;

        // The unverified indoor band: 3 m to the top of the body. At the 9 m maximum a 1.8 m body is 7.8 m too high.
        private static float Remaining(float body, float lift = 0f) => Airspace.Provisional - (Normal.Maximum + body + lift);

        public static void AnUnverifiedRoomCapsATallBodyBelowTheBandLessTheMargin()
        {
            Headroom room = Headroom.From(Normal, Remaining(1.8f), 0f, null);
            Assert.True(room.Known && !room.GroundOnly, "a 1.8 m body fits a low hover");
            Assert.Near(1.18f, room.Cap.Value, "3 m less the body (1.2 m) less the 2 cm margin, never the hard-coded 1.2 m");
            Assert.Near(1.18f, room.Limits(Normal).Maximum, "the controls stop at the cap");
            Assert.Near(Normal.Minimum, room.Limits(Normal).Minimum, "the minimum hover stays");
        }

        public static void TheSupportLiftTheSweepAddsLowersTheCap()
        {
            // The route sweep puts the feet at floor + altitude + lift; an endpoint offered without it was refused later.
            Headroom lifted = Headroom.From(Normal, Remaining(1.8f, 0.12f), 0f, null);
            Assert.Near(1.06f, lifted.Cap.Value, "1.2 m less a 12 cm contact lift less the margin");
            Headroom passed = Headroom.From(Normal, Remaining(1.8f), 0.12f, null);
            Assert.Near(1.06f, passed.Cap.Value, "the lift given separately decides the same");
        }

        public static void BoundariesJustBelowAtAndAboveTheMinimumHover()
        {
            // A body whose band leaves exactly the minimum plus the margin still hovers; a centimetre more does not.
            float atBoundary = Airspace.Provisional - Normal.Minimum - Headroom.Margin;
            Headroom at = Headroom.From(Normal, Remaining(atBoundary), 0f, null);
            Assert.True(!at.GroundOnly && at.Cap.HasValue, "exactly at the minimum hover");
            Assert.Near(Normal.Minimum, at.Cap.Value, "the cap is the minimum itself");
            Headroom above = Headroom.From(Normal, Remaining(atBoundary + 0.01f), 0f, null);
            Assert.True(above.GroundOnly && !above.Cap.HasValue, "one centimetre more: ground only, never the full range");
            Assert.Near(Normal.Minimum, above.Limits(Normal).Maximum, "a ground-only point offers no height above the minimum");
            Assert.Contains("ground only", above.Label(0.5f), "the label says only walking is legal");
            Headroom below = Headroom.From(Normal, Remaining(atBoundary - 0.01f), 0f, null);
            Assert.Near(0.51f, below.Cap.Value, "a centimetre less leaves a centimetre of room");
        }

        public static void OpenSkyAndAGrantedRoomKeepTheNormalMaximum()
        {
            Headroom sky = Headroom.From(Normal, float.PositiveInfinity, 0f, null);
            Assert.True(sky.Known && !sky.Cap.HasValue && !sky.GroundOnly, "open sky");
            Assert.Near(9f, sky.Limits(Normal).Maximum, "the 9 m outdoor range is preserved");
            Headroom roomy = Headroom.From(Normal, 0.5f, 0f, "room ceiling");
            Assert.True(!roomy.Cap.HasValue, "a reviewed room higher than the maximum keeps it");
            Assert.Near(4f, Headroom.From(Normal, -5f + Headroom.Margin, 0f, "room ceiling").Cap.Value, "a reviewed roof 5 m below the top");
        }

        public static void AnUnreadableDecisionLeavesTheRouteSweepInCharge()
        {
            foreach (float remaining in new[] { float.NaN, float.NegativeInfinity })
            {
                Headroom unknown = Headroom.From(Normal, remaining, 0f, null);
                Assert.True(!unknown.Known && !unknown.Cap.HasValue && !unknown.GroundOnly, "unknown: " + remaining);
                Assert.Near(9f, unknown.Limits(Normal).Maximum, "no invented cap");
            }
            Assert.Near(9f, Headroom.Unknown.Limits(Normal).Maximum, "the default is unknown");
        }

        public static void ClampAndLabelHoldTheTargetQuietlyAtTheCap()
        {
            Headroom room = Headroom.From(Normal, Remaining(1.8f), 0f, null);
            Assert.Near(1.18f, room.Clamp(3f), "a level click at 3 m becomes a descent to the cap");
            Assert.Near(0.8f, room.Clamp(0.8f), "a lower height is untouched");
            Assert.Equal("1.18 m · indoor limit", room.Label(1.18f), "the quiet cap label");
            Assert.True(room.Label(0.9f) == null, "no label below the cap");
            Assert.Equal("1.18 m · room ceiling", Headroom.From(Normal, Remaining(1.8f), 0f, "room ceiling").Label(1.18f), "a reviewed room names itself");
        }

        public static void AClimbKeyStopsAtTheCapInsteadOfBeingRefused()
        {
            Headroom room = Headroom.From(Normal, Remaining(1.8f), 0f, null);
            var controls = new FlightControls(new FlightController(Normal), 0.5f, 1f);
            var body = new FakeBody("valerie");
            var context = new ControlContext { PartyControllable = true, Headroom = room };
            Assert.True(controls.Execute(body, FlightCommand.Ascend, context).Accepted, "takeoff to the minimum hover");
            ControlResult climb = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(climb.Accepted, "the climb is made: " + climb);
            Assert.Near(1.18f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "Page Up from 0.5 m stops at the 1.18 m cap, not 1.5 m");
            ControlResult again = controls.Execute(body, FlightCommand.Ascend, context);
            Assert.True(!again.Accepted && again.Refusal.Contains("indoor limit") && again.Refusal.Contains("1.18"), "at the cap it says so: " + again);
            Assert.Near(1.18f, controls.Controller.OwnedAltitude("valerie") ?? -1f, "and changes nothing");
        }

        public static void AGroundOnlyPointKeepsTheMinimumAndSaysSo()
        {
            Headroom room = Headroom.From(Normal, Remaining(2.6f), 0f, null);
            Assert.True(room.GroundOnly, "ground only");
            Assert.Near(3f, room.Clamp(3f), "Clamp leaves the height to the caller, who must land (a teleport) or walk (an order)");
            Assert.Near(Normal.Minimum, room.Limits(Normal).Maximum, "the controls offer nothing above the minimum");
        }
    }
}
