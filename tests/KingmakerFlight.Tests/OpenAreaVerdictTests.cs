using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>
    /// The open-area qualification: an indoor area, an unmeasured or partly measured footprint, uneven or unwalkable
    /// ground, a ceiling over the flyer and enemies nearby each disqualify the spot.
    /// </summary>
    public static class OpenAreaVerdictTests
    {
        private static OpenAreaRecord Open() => new OpenAreaRecord
        {
            Area = "Outdoor", Indoor = false, OrdinaryPlay = true, Samples = 97, Expected = 97, MissingGround = 0, Unwalkable = 0,
            GroundSpan = 0.4f, MaxNeighbourStep = 0.1f, MinColumnClearance = 60f, HostilesNearby = 0,
        };

        public static void AQualifiedOpenSpotPasses()
        {
            Assert.True(OpenAreaChecks.Qualified(Open()), "outdoor, level, walkable, open sky, no enemy");
        }

        public static void AnIndoorOrUnknownAreaIsNotOpen()
        {
            OpenAreaRecord indoor = Open();
            indoor.Indoor = true;
            Assert.True(!OpenAreaChecks.Qualified(indoor), "the fixture's throne room is indoor");
            OpenAreaRecord unknown = Open();
            unknown.Indoor = null;
            Assert.True(!OpenAreaChecks.Qualified(unknown), "an unknown indoor flag is not evidence of outdoors");
        }

        public static void AnUnmeasuredOrPartlyMeasuredFootprintIsNotQualified()
        {
            Assert.True(!OpenAreaChecks.Qualified(null), "nothing measured");
            OpenAreaRecord partial = Open();
            partial.Samples = 60;
            Assert.True(!OpenAreaChecks.Qualified(partial), "a partly measured footprint");
            OpenAreaRecord empty = Open();
            empty.Samples = 0;
            empty.Expected = 0;
            Assert.True(!OpenAreaChecks.Qualified(empty), "an empty footprint");
            OpenAreaRecord missing = Open();
            missing.MissingGround = 1;
            Assert.True(!OpenAreaChecks.Qualified(missing), "ground missing under one sample");
            OpenAreaRecord noClearance = Open();
            noClearance.MinColumnClearance = null;
            Assert.True(!OpenAreaChecks.Qualified(noClearance), "an unmeasured overhead clearance");
            OpenAreaRecord noHostileCount = Open();
            noHostileCount.HostilesNearby = null;
            Assert.True(!OpenAreaChecks.Qualified(noHostileCount), "an unknown enemy count");
        }

        public static void UnevenOrUnwalkableGroundIsNotQualified()
        {
            OpenAreaRecord span = Open();
            span.GroundSpan = 1.2f;
            Assert.True(!OpenAreaChecks.Qualified(span), "a 1.2 m span is beyond the 1 m limit");
            OpenAreaRecord step = Open();
            step.MaxNeighbourStep = 0.4f;
            Assert.True(!OpenAreaChecks.Qualified(step), "a stair or ledge between neighbouring samples");
            OpenAreaRecord wall = Open();
            wall.Unwalkable = 2;
            Assert.True(!OpenAreaChecks.Qualified(wall), "a wall or water inside the footprint");
        }

        public static void ACeilingEnemiesOrADialogDisqualify()
        {
            OpenAreaRecord ceiling = Open();
            ceiling.MinColumnClearance = 7f;
            Assert.True(!OpenAreaChecks.Qualified(ceiling), "a ceiling or canopy within 10 m over the flyer's column");
            OpenAreaRecord enemies = Open();
            enemies.HostilesNearby = 1;
            Assert.True(!OpenAreaChecks.Qualified(enemies), "an enemy within the hostile radius before spawning");
            OpenAreaRecord dialog = Open();
            dialog.OrdinaryPlay = false;
            Assert.True(!OpenAreaChecks.Qualified(dialog), "a dialog or cutscene after loading");
        }
    }
}
