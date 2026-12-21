namespace KingmakerFlight.Core
{
    /// <summary>Reviewed bounds in world metres. See docs/evidence/s11/AIRSPACE.md.
    /// The keys bind the area variant, map part, map scene and support scene.
    /// No names of test points, game assets or lab files are loaded at runtime.</summary>
    public static class RoomBook
    {
        private const string PalaceArea = "bf9dbc2998849ee40bbdba9cb40a7d4c";
        private const string TavernArea = "5c3935c8ab777f04f83f272425b750f9";
        private static readonly AirspaceKey Palace = new AirspaceKey(PalaceArea, PalaceArea,
            "IrovettiPalace_Mechanics", "IrovettiPalace_Static");
        private static readonly AirspaceKey Tavern = new AirspaceKey(TavernArea, TavernArea,
            "CapitalTavern_Indoor_Static", "CapitalTavern_Indoor_Static");

        private const string LowerHall = "0ec59b25ded041d43a9399768db58ca6";
        private static readonly AirspaceKey Passage = new AirspaceKey(LowerHall, LowerHall,
            "VordakaiTombLevel1_Static", "VordakaiTombLevel1_Static");
        private const string FortArea = "083fa331576e43047b3159d32c3474e5";
        private static readonly AirspaceKey Fort = new AirspaceKey(FortArea, FortArea,
            "StagLordFort_Static", "StagLordFort_Static");

        private const string Mansion = "0a89ba823d7eab045949d98cf22dcd2c";
        private static readonly AirspaceKey Aisle = new AirspaceKey(Mansion, Mansion,
            "JamandisMansionThroneroom_Mechanics", "JamandisMansionThroneroom_Static");

        public static readonly Airspace Reviewed = new Airspace(
            // The runner has a measured bay on each side of the suspended
            // ring. The east aisle remains restricted without a high grant.
            new Room(Aisle, "South bay", "INTERVALS#runner", 19f, 21.5f, 9.5f, 11.625f,
                1.39f, 1.46f, RoofReference.FixedWorldY, 9.6f, 0.3f),
            new Room(Aisle, "North bay", "INTERVALS#runner", 19f, 21.5f, 16.25f, 18.25f,
                1.39f, 1.46f, RoofReference.FixedWorldY, 9.6f, 0.3f),
            new Room(Aisle, "Runner chandelier", "INTERVALS#runner", 19f, 21.5f, 12.75f, 15.125f,
                1.35f, 1.48f, RoofReference.FixedWorldY, 8.4f, 0.3f, restriction: true),
            new Room(Aisle, "Chandelier", "INTERVALS#aisle", 27.25f, 29.75f, 3.25f, 5.875f,
                1.32f, 1.6f, RoofReference.FixedWorldY, 8.9f, 0.3f, restriction: true),
            new Room(Palace, "Palace gallery", "AIRSPACE#gallery", -46f, -20f, -4.25f, -1.5f,
                1.41f, 1.47f, RoofReference.FixedWorldY, 7.31f, 0.3f),
            new Room(Palace, "Atrium carpet", "INTERVALS#atrium", -62.5f, -60.25f, -7.5f, -6f,
                1.41f, 1.48f, RoofReference.FixedWorldY, 9.43f, 0.3f),
            // The portal remains subject to the game's door, script and path rules.
            new Room(Palace, "Atrium doorway", "AIRSPACE#door", -49.5f, -47.9f, -4.65f, -1.05f,
                1.25f, 1.35f, RoofReference.FixedWorldY, 6.6f, 0.3f, restriction: true),
            // Finite, inspected approaches only. No high grant on the raised sill.
            new Room(Passage, "South approach", "AIRSPACE#stone", -2.5f, 0f, -54.5f, -52.5f,
                -8f, -7.93f, RoofReference.FixedWorldY, -3.25f, 0.26f),
            new Room(Passage, "North approach", "AIRSPACE#stone", -2.5f, 0f, -50f, -47.75f,
                -8f, -7.93f, RoofReference.FixedWorldY, -3.25f, 0.26f),
            new Room(Passage, "Stone arch", "AIRSPACE#stone", -2.5f, 0f, -52.5f, -50f,
                -8f, -7.8f, RoofReference.FixedWorldY, -3.65f, 0.26f, restriction: true),
            // A real low platform also limits an otherwise outdoor route.
            new Room(Fort, "Watchtower", "AIRSPACE#platform", 14.5f, 17.25f, -3.85f, -0.5f,
                -0.2f, 0.35f, RoofReference.FixedWorldY, 4.05f, 0.3f, restriction: true),
            // A flat roof over a rising stair. This is a restriction only.
            new Room(Tavern, "Tavern stair", "AIRSPACE#stair", -1.25f, 1.25f, -0.75f, 4.75f,
                -0.05f, 2.65f, RoofReference.FixedWorldY, 3.23f, 0.24f, restriction: true));
    }
}
