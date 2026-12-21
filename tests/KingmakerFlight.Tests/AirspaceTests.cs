using KingmakerFlight.Core;

namespace KingmakerFlight.Tests
{
    public static class AirspaceTests
    {
        private static readonly AirspaceKey Hall = new AirspaceKey("variant", "part", "map", "stone");
        private static Room Patch(string name = "hall", float west = -4f, float east = 4f, float low = 0f, float high = 0.8f,
            float roof = 5.25f, bool restriction = false, RoofReference reference = RoofReference.FixedWorldY) =>
            new Room(Hall, name, "independent survey", west, east, -2f, 2f, low, high, reference, roof, 0.15f, restriction);

        private static AirColumn Sample(float x, float y = 0f, float top = 4.3f, float z = 0f) =>
            new AirColumn(Hall, false, x, z, y, y + top);

        public static void MansionHasTwoSeparateBaysAndAnUnflyableHighSpan()
        {
            const string id = "0a89ba823d7eab045949d98cf22dcd2c";
            var key = new AirspaceKey(id, id, "JamandisMansionThroneroom_Mechanics", "JamandisMansionThroneroom_Static");
            AirColumn At(float z, float height) => new AirColumn(key, false, 20.25f, z, 1.4106f, 1.4106f + height + 1.8f);
            var map = RoomBook.Reviewed;
            var east = new AirColumn(key, false, 27.5f, 1.5f, 1.38f, 9.68f);
            Assert.True(!map.Check(east, east, 0.5f).Allowed, "no high grant in the east aisle");
            foreach (float z in new[] { 10.75f, 17.25f })
            {
                var start = At(z, 5.5f);
                Assert.True(map.Check(start, start, 0.5f).Allowed, "measured bay");
                Assert.True(!map.Check(start, At(z, 9f), 0.5f).Allowed, "bounded overhead");
                var denied = map.Check(start, At(28f - z, 5.5f), 0.5f);
                Assert.True(denied.Limit == AirspaceLimit.Passage && denied.Region == "Runner chandelier", "suspended obstacle");
                Assert.True(map.Check(At(z, 0.5f), At(28f - z, 0.5f), 0.5f).Allowed, "clear below");
            }
        }

        public static void ReviewedRoomsGrantOnlyTheSurveyedFloorAndFootprint()
        {
            Airspace map = RoomBook.Reviewed;
            Assert.True(map.Valid, "validate the shipped catalog including overlap and numeric bounds");
            const string area = "bf9dbc2998849ee40bbdba9cb40a7d4c";
            var key = new AirspaceKey(area, area, "IrovettiPalace_Mechanics", "IrovettiPalace_Static");
            AirColumn At(float x, float y, float z, float h) => new AirColumn(key, false, x, z, y, y + h);
            var a = At(-36f, 1.44f, -2.85f, 4.3f);
            var b = At(-44f, 1.44f, -2.85f, 4.3f);
            Assert.True(map.Check(a, b, 0.5f).Region == "Palace gallery" && map.Check(a, b, 0.5f).Allowed, "carpet");
            var left = At(-45.5f, 1.44f, -2.85f, 4.3f);
            Assert.True(map.Check(a, left, 0.5f).Allowed && !map.Check(a, left, 0.51f).Allowed, "footprint");
            var under = At(-36f, 1.3f, -2.85f, 4.3f);
            var above = At(-36f, 4.4f, -2.85f, 4.3f);
            Assert.True(!map.Check(under, under, 0.5f).Allowed && !map.Check(above, above, 0.5f).Allowed, "Y matters");
            var atrium = At(-61f, 1.44f, -6.75f, 4.3f);
            var high = At(-61.5f, 1.44f, -6.75f, 4.3f);
            var oldTarget = At(-60f, 1.44f, -6.75f, 4.3f);
            Assert.True(map.Check(high, high, 0.5f).Allowed, "western hover keeps its measured support");
            Assert.True(map.Check(high, oldTarget, 0.5f).Limit == AirspaceLimit.Unverified
                && !map.Check(oldTarget, oldTarget, 0.5f).Allowed, "exclude the unreliable eastern endpoint");
            Assert.True(map.Check(At(-61.5f, 1.44f, -6.75f, 2.3f), At(-60f, 1.44f, -6.75f, 2.3f), 0.5f).Allowed,
                "no blanket movement restriction");
            Assert.True(map.Check(atrium, atrium, 0.5f).Allowed && !map.Check(atrium, b, 0.5f).Allowed, "no link");
        }

        public static void TheStoneOpeningIsLowerThanEitherApproach()
        {
            const string area = "0ec59b25ded041d43a9399768db58ca6";
            var key = new AirspaceKey(area, area, "VordakaiTombLevel1_Static", "VordakaiTombLevel1_Static");
            var map = RoomBook.Reviewed;
            AirColumn At(float z, float rise, float feet, float lift = 0f) =>
                new AirColumn(key, false, -1.25f, z, -7.964f + rise, -7.964f + rise + feet + lift + 1.8f);
            var north = At(-48.5f, 0f, 2.5f);
            var south = At(-53.75f, 0f, 2.5f);
            var crest = At(-51.75f, 0.103f, 2.5f);
            Assert.True(map.Check(north, north, 0.5f).Allowed && map.Check(south, south, 0.5f).Allowed, "both ends");
            Assert.True(map.Check(north, south, 0.5f).Limit == AirspaceLimit.Passage
                && map.Check(south, north, 0.5f).Limit == AirspaceLimit.Passage && !map.Check(crest, crest, 0.5f).Allowed, "arch");
            Assert.True(map.Check(At(-53.75f, 0f, 0.5f), At(-51.1f, 0.103f, 0.5f, 0.10f), 0.5f).Allowed, "low");
            Assert.True(!map.Check(north, At(-48.5f, 0f, 2.5f, 0.2f), 0.5f).Allowed, "live lift matters");
        }

        public static void ReviewedStepsAndOutdoorPlatformsStillRestrictAnOtherwiseLegalHeight()
        {
            var rooms = RoomBook.Reviewed;
            const string tavern = "5c3935c8ab777f04f83f272425b750f9";
            var key = new AirspaceKey(tavern, tavern, "CapitalTavern_Indoor_Static", "CapitalTavern_Indoor_Static");
            var baseStep = new AirColumn(key, false, -0.8f, 4.45f, 0.01f, 2.31f);
            var raised = new AirColumn(key, false, -0.2f, 2.65f, 0.91f, 3.21f);
            var high = rooms.Check(baseStep, raised, 0.5f);
            Assert.True(rooms.Check(baseStep, baseStep, 0.5f).Allowed && !high.Allowed
                && FloorSafety.Explain(high).Contains("stairs"), "absolute roof");
            const string fort = "083fa331576e43047b3159d32c3474e5";
            var outer = new AirspaceKey(fort, fort, "StagLordFort_Static", "StagLordFort_Static");
            AirColumn Spot(float x, float z, float h) => new AirColumn(outer, true, x, z, 0f, h + 1.8f);
            AirColumn north = Spot(15f, 0.5f, 2.5f), south = Spot(16.5f, -5.25f, 2.5f);
            Assert.True(rooms.Check(north, north, 0.5f).Allowed && rooms.Check(south, south, 0.5f).Allowed
                && FloorSafety.Explain(rooms.Check(north, south, 0.5f)).Contains("watchtower")
                && rooms.Check(Spot(15f, 0.5f, 0.5f), Spot(16.5f, -5.25f, 0.5f), 0.5f).Allowed, "under the platform");
            Assert.True(!rooms.Check(north, Spot(14.2f, -2f, 2.5f), 0.5f).Allowed, "shoulder crosses edge");
        }

        public static void ARegionNeedsAReviewedCoherentRecordAndSupportedScene()
        {
            var at = Sample(0);
            foreach (var map in new[] { new Airspace(), new Airspace((Room)null), new Airspace(Patch(west: 8f)),
                new Airspace(Patch(low: 1f)), new Airspace(Patch(roof: float.NaN)), new Airspace(Patch(east: float.PositiveInfinity)),
                new Airspace(Patch(name: "")), new Airspace(Patch(reference: (RoofReference)17)),
                new Airspace(Patch(), Patch("conflict", roof: 4.1f)) })
            {
                Assert.True(!map.Valid && !map.Check(at, at, 0.4f).Allowed, "invalid grant must not open an interior");
            }

            var valid = new Airspace(Patch());
            Assert.True(valid.Valid && valid.Check(at, at, 0.4f).Allowed, "survey");
            foreach (var key in new[] { new AirspaceKey(), new AirspaceKey("altered", "part", "map", "stone"),
                new AirspaceKey("variant", "other", "map", "stone"), new AirspaceKey("variant", "part", "other", "stone"),
                new AirspaceKey("variant", "part", "map", "other") })
            {
                var other = new AirColumn(key, false, 0, 0, 0, 4.3f);
                Assert.True(!valid.Check(other, other, 0.4f).Allowed, "unverified scene");
            }
            Assert.True(!valid.Check(at, at, float.NaN).Allowed && !valid.Check(at, Sample(float.NaN), 0.4f).Allowed, "invalid sample");
        }

        public static void FixedRoofOverStairsAndRelativeLimitAreDifferent()
        {
            var flat = new Airspace(Patch());
            var relative = new Airspace(Patch(reference: RoofReference.AboveSupport));
            var start = Sample(0, top: 4.6f);
            var end = Sample(1, 0.7f, 4.6f);
            Assert.True(flat.Check(start, start, 0.4f).Allowed && !flat.Check(start, end, 0.4f).Allowed
                && relative.Check(start, end, 0.4f).Allowed, "the world ceiling does not rise with the floor");
            var highRim = Sample(0, top: 5.11f);
            Assert.True(!flat.Check(start, highRim, 0.4f).Allowed, "contact lift and margin apply");
        }

        public static void AHighRoomDoesNotOpenTheRoomUnderIt()
        {
            var map = new Airspace(Patch(roof: 3.2f), Patch("upper", low: 3.5f, high: 4f, roof: 9f));
            var lower = Sample(0);
            var upper = Sample(0, 3.7f);
            var lowStep = Sample(0, top: 2.3f);
            Assert.True(map.Valid && map.Check(upper, upper, 0.4f).Allowed && !map.Check(lower, lower, 0.4f).Allowed
                && map.Check(lowStep, lowStep, 0.4f).Allowed, "stacked floors");
            var unknown = Sample(0, 2f);
            Assert.True(map.Check(unknown, unknown, 0.4f).Limit == AirspaceLimit.Unverified, "in between");
        }

        public static void AThinOpeningBetweenGoodSamplesStillBlocksBothDirections()
        {
            var map = new Airspace(Patch(), Patch("lintel", 0.09f, 0.091f, roof: 3.4f, restriction: true));
            var left = Sample(0);
            var right = Sample(0.2f);
            Assert.True(map.Valid && map.Check(left, left, 0.04f).Allowed && map.Check(right, right, 0.04f).Allowed,
                "endpoints");
            Assert.True(map.Check(left, right, 0.04f).Limit == AirspaceLimit.Passage
                && map.Check(right, left, 0.04f).Limit == AirspaceLimit.Passage, "sweep");
            Assert.True(map.Check(Sample(-2, top: 2.3f), Sample(2, top: 2.3f), 0.4f).Allowed, "lower passage");
        }

        public static void WholeBodyFitsIncludingEdgesAndTheOutdoorTransition()
        {
            var map = new Airspace(Patch());
            var at = Sample(3.5f);
            Assert.True(map.Check(at, at, 0.5f).Allowed && !map.Check(at, at, 0.51f).Allowed, "larger body past edge");
            var outside = new AirColumn(new AirspaceKey("other", "outer", "map", "rock"), true, 7, 0, 0, 10.8f);
            var absent = new AirColumn(default(AirspaceKey), true, 0, 0, 0, 4.3f);
            Assert.True(map.Check(outside, outside, 0.4f).Allowed && !map.Check(outside, at, 0.4f).Allowed
                && !map.Check(absent, absent, 0.4f).Allowed, "an empty ray does not open an unknown area");
            var low = Sample(6, top: 1.2f + 1.8f);
            Assert.True(map.Check(low, low, 0.4f).Allowed && !map.Check(low, Sample(6, top: 1.5f + 1.8f), 0.4f).Allowed,
                "3 m protects the top of the body");
        }

        private static void EverySplit(Airspace map, AirColumn a, AirColumn b, float radius, bool allow)
        {
            // The unsplit trajectory and every equivalent pair of legs must agree in both directions.
            for (int i = 0; i <= 100; i++)
            {
                float f = i / 100f;
                var p = new AirColumn(a.Key, a.Outdoor, a.X + f * (b.X - a.X), a.Z + f * (b.Z - a.Z),
                    a.Floor + f * (b.Floor - a.Floor), a.Top + f * (b.Top - a.Top));
                bool forward = map.Check(a, p, radius).Allowed && map.Check(p, b, radius).Allowed;
                bool reverse = map.Check(b, p, radius).Allowed && map.Check(p, a, radius).Allowed;
                Assert.True(forward == allow && reverse == allow,
                    "split " + i + "% forward=" + forward + " reverse=" + reverse);
            }
        }

        public static void TheWholeBodyEntersTheTowerAfterDescendingBelowItsRoof()
        {
            const string id = "083fa331576e43047b3159d32c3474e5";
            var k = new AirspaceKey(id, id, "StagLordFort_Static", "StagLordFort_Static");
            AirColumn At(float z, float top) => new AirColumn(k, true, 15.75f, z, 0f, top);
            var a = At(-4.54f, 3.8f);
            var b = At(-4.34f, 3.7f);
            var cut = At(-4.36f, 3.71f);
            var map = RoomBook.Reviewed;
            bool split = map.Check(a, cut, 0.5f).Allowed && map.Check(cut, b, 0.5f).Allowed;
            Assert.True(split && map.Check(a, b, 0.5f).Allowed, "watchtower split=" + split + " whole=" + map.Check(a, b, 0.5f).Allowed);
            EverySplit(map, a, b, 0.5f, true);
            EverySplit(map, a, b, 0.65f, false);
        }

        public static void AThreeMillimetreRoofStrikeBetweenLegalEndpointsIsAlwaysRefused()
        {
            const string id = "083fa331576e43047b3159d32c3474e5";
            var k = new AirspaceKey(id, id, "StagLordFort_Static", "StagLordFort_Static");
            var a = new AirColumn(k, true, 15.75f, -4.54f, 0f, 4f);
            var b = new AirColumn(k, true, 15.75f, -4.34f, 0f, 3.74f);
            var map = RoomBook.Reviewed;
            Assert.True(map.Check(a, a, 0.5f).Allowed && map.Check(b, b, 0.5f).Allowed, "both endpoints clear");
            EverySplit(map, a, b, 0.5f, false);
            EverySplit(map, a, b, 0.45f, true);
        }

        public static void ADecliningTopCanLeaveThePalaceGrantBelowTheDefaultLimit()
        {
            const string id = "bf9dbc2998849ee40bbdba9cb40a7d4c";
            var k = new AirspaceKey(id, id, "IrovettiPalace_Mechanics", "IrovettiPalace_Static");
            AirColumn At(float x, float top) => new AirColumn(k, false, x, -2.85f, 1.44f, 1.44f + top);
            var a = At(-45.31f, 3.08f);
            var b = At(-45.51f, 2.98f);
            var cut = At(-45.5f, 2.985f);
            var map = RoomBook.Reviewed;
            bool split = map.Check(a, cut, 0.5f).Allowed && map.Check(cut, b, 0.5f).Allowed;
            Assert.True(split && map.Check(a, b, 0.5f).Allowed, "gallery split=" + split + " whole=" + map.Check(a, b, 0.5f).Allowed);
            EverySplit(map, a, b, 0.5f, true);
            EverySplit(map, a, b, 0.6f, false);
        }

        public static void RoofAndFloorLimitsApplyOnlyDuringContact()
        {
            // Enter the raised floor band at halfway. The world top is then
            // 3.50 while the relative top is only 3.30. Earlier tops do not bind.
            var fixedRoof = new Airspace(Patch(), Patch("beam", low: 0.2f, high: 0.3f, roof: 3.6f, restriction: true));
            var relative = new Airspace(Patch(), Patch("beam", low: 0.2f, high: 0.3f, roof: 3.6f, restriction: true,
                reference: RoofReference.AboveSupport));
            var a = Sample(0, 0.1f, 3.7f);
            var b = Sample(0.2f, 0.3f, 2.9f);
            EverySplit(fixedRoof, a, b, 0.4f, false);
            EverySplit(relative, a, b, 0.4f, true);
            var onlyLow = new Airspace(Patch(high: 0.2f));
            EverySplit(onlyLow, a, b, 0.4f, false);
            EverySplit(onlyLow, Sample(0, 0.1f, 3.06f), b, 0.4f, true);
        }

        public static void ADiscontinuityCannotCarryPermissionAcrossAGap()
        {
            var a = Sample(-1);
            var b = Sample(1);
            var separated = new Airspace(Patch(east: -0.001f), Patch("other", west: 0.001f));
            Assert.True(separated.Valid, "independent grants");
            EverySplit(separated, a, b, 0.3f, false);
            var patch = new Airspace(Patch());
            var other = new AirColumn(new AirspaceKey("variant", "part", "map", "wood"), false, 0, 0, 0, 2.4f);
            Assert.True(!patch.Check(a, other, 0.3f).Allowed && !patch.Check(other, a, 0.3f).Allowed,
                "different support scene");
            var changed = new AirColumn(Hall, true, 0, 0, 0, 2.4f);
            Assert.True(!patch.Check(changed, a, 0.3f).Allowed, "changed interior classification");
        }
    }
}
