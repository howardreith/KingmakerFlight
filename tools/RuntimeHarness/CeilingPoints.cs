namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>One named sample position for KF-RESEARCH-01 (world coordinates; Y is the expected floor).</summary>
    internal sealed class CeilingPoint
    {
        public string Id, Target, EnterPoint, Label, Expectation;
        public float X, Y, Z, Facing;
        public bool Repeat;

        public CeilingPoint(string id, string target, string enter, float x, float y, float z, string label, string expectation, float facing = 0f, bool repeat = false)
        {
            Id = id; Target = target; EnterPoint = enter; X = x; Y = y; Z = z; Label = label; Expectation = expectation; Facing = facing; Repeat = repeat;
        }

        public CeilingPoint Copy(string suffix) => new CeilingPoint(Id + suffix, Target, EnterPoint, X, Y, Z, Label, Expectation, Facing, false);
    }

    /// <summary>A short straight route between two named points (the middle may be obstructed while both ends are clear).</summary>
    internal sealed class CeilingRoute
    {
        public string Id, From, To, Label;

        public CeilingRoute(string id, string from, string to, string label)
        {
            Id = id; From = from; To = to; Label = label;
        }
    }

    /// <summary>
    /// The detailed sample set, chosen from survey run 20261211T064032Z-r01-ceiling-survey (grid cells, plan stills and the
    /// hit identities there). Labels name what the plan still and grid show; the point stills of this run label them
    /// independently. Expectations are what the survey and plan suggest, to be confirmed or refuted.
    /// </summary>
    internal static class CeilingPoints
    {
        private const string Throne = "7c5c6a354220164468167323821fd9cb";   // JamandisMansionThroneroom_Enter (fixture area)
        private const string Palace = "88e2dd8bc9d34454d8448c90d008459d";   // IrovettiPalace_Enter
        private const string Caves = "c5662cbf833ffbf43bcf5c13bce3e449";    // OldSycamoreDungeon_FirstLevel_Enter
        private const string Tomb1 = "0ce4cbd6727c66d419d46c3eb7844979";    // VordakaiTombLevel1_AfterRiverTrap
        private const string Tomb2 = "0d7bce1f56a9b5444abdc233c8b3db90";    // VordakaiTombLevel2_DemonAltarEntrance
        private const string Stag = "018e633d7243b6a4081f5e2a5894d3df";     // StagLordFort_AlarmStartedClose_PartyPlace
        private const string Tavern = "5f9b77e5a58e3b04a98dbe0332613803";   // CapitalTavern_Indoor_Enter
        private const string Spider = "80c140c44a9dfd54ebecd0829d2dd1e8";   // SpiderCaveIndoor_Enter

        public static readonly CeilingPoint[] All =
        {
            new CeilingPoint("TR1", "throne", Throne, 19.7f, 1.41f, 1.2f, "Jamandi throne room, central aisle under the restov_throne_room mesh", "solid overhead ~16.4 m (survey B)", 90f, true),
            new CeilingPoint("TR2", "throne", Throne, 27.5f, 1.38f, 4.5f, "Jamandi throne room, under chandelier luster_04", "local obstacle ~7.6 m; room height above it", 90f),
            new CeilingPoint("TR3", "throne", Throne, 24.7f, 1.38f, 11.2f, "Jamandi throne room, nave beside the aisle", "no overhead hit in survey", 0f, true),

            new CeilingPoint("PA1", "palace", Palace, -30.4f, 1.30f, 1.9f, "Irovetti palace, central carpeted hall", "no overhead hit in survey", 90f),
            new CeilingPoint("PA2", "palace", Palace, -33.4f, 1.31f, 21.1f, "Irovetti palace, side chamber north of the hall", "no overhead hit in survey", 0f),
            new CeilingPoint("PA3", "palace", Palace, 12.4f, 1.34f, -11.3f, "Irovetti palace, doorway under arch palace_wall_02_arc_01", "arch underside ~4.8 m", 0f),
            new CeilingPoint("PA4", "palace", Palace, 15.8f, 1.30f, -15.0f, "Irovetti palace, south of the arch doorway", "no overhead hit", 0f),
            new CeilingPoint("PA5", "palace", Palace, 15.8f, 1.30f, -8.0f, "Irovetti palace, north of the arch doorway", "no overhead hit", 180f),

            new CeilingPoint("OS1", "caves", Caves, -20.0f, 8.92f, 20.3f, "Old Sycamore level 1, broad cavern", "no overhead hit in survey", 0f),
            new CeilingPoint("OS2", "caves", Caves, -37.4f, 22.26f, 64.3f, "Old Sycamore level 1, narrow passage (north tunnel)", "no overhead hit in survey", 90f),
            new CeilingPoint("OS3", "caves", Caves, 33.0f, 17.39f, -41.4f, "Old Sycamore level 1, ramp (floor 15.3 to 18.2) under CameraBlock (5)", "camera helper above, layer 4", 0f),
            new CeilingPoint("OS4", "caves", Caves, -46.0f, 8.43f, 30.0f, "Old Sycamore level 1, under CameraBlock (6)", "probe B 1.2 m on a camera helper", 0f),

            new CeilingPoint("VT1", "vordakai", Tomb1, 28.9f, -6.95f, -3.8f, "Vordakai tomb level 1, main round chamber", "no overhead hit in survey", 0f),
            new CeilingPoint("VT2", "vordakai", Tomb1, 0.2f, -7.90f, -51.0f, "Vordakai tomb level 1, corridor under arch arc_08 6", "arch underside ~5.0 m", 0f),
            new CeilingPoint("VT3", "vordakai", Tomb1, 0.9f, -7.96f, -48.0f, "Vordakai tomb level 1, corridor beside the arch (north)", "no overhead hit", 180f),
            new CeilingPoint("VT4", "vordakai", Tomb1, 1.9f, -7.96f, -53.7f, "Vordakai tomb level 1, corridor beside the arch (south)", "no overhead hit", 0f),
            new CeilingPoint("VT5", "vordakai", Tomb1, -16.3f, -6.54f, -66.5f, "Vordakai tomb level 1, stairs (step from -7.96 to -6.54)", "no overhead hit", 0f),
            new CeilingPoint("VT6", "vordakai", Tomb2, -5.5f, -1.98f, -61.9f, "Vordakai tomb level 2, under Black_Plane (layer 0)", "visual helper ~6 m, inside the placement mask", 0f),

            new CeilingPoint("SL1", "staglord", Stag, -9.3f, 0.18f, 0.5f, "Stag Lord fort, open courtyard (open-sky control)", "open sky", 0f),
            new CeilingPoint("SL2", "staglord", Stag, -52.5f, 0.01f, -2.9f, "Stag Lord fort, under the hall roof main_terem4", "roof seen only from above (~16 m)", 90f),
            new CeilingPoint("SL3", "staglord", Stag, -48.8f, 1.72f, 11.4f, "Stag Lord fort, hall roof edge (eaves)", "roof underside ~6.2 m", 0f),
            new CeilingPoint("SL4", "staglord", Stag, -47.7f, 2.29f, 12.4f, "Stag Lord fort, just outside the hall eaves", "open", 180f),
            new CeilingPoint("SL5", "staglord", Stag, 15.8f, 0.08f, -1.9f, "Stag Lord fort, under watch_tower_01 platform", "platform underside ~4.0 m", 0f),

            new CeilingPoint("TV1", "tavern", Tavern, -11.8f, 0.0f, 7.4f, "Capital tavern, common room", "no overhead hit in survey", 0f),
            new CeilingPoint("TV2", "tavern", Tavern, -17.8f, 0.0f, -12.0f, "Capital tavern, smaller back room", "no overhead hit in survey", 0f),
            new CeilingPoint("TV3", "tavern", Tavern, -19.5f, 0.0f, -5.5f, "Capital tavern, doorway in the dividing wall (estimated)", "wall either side", 0f),
            new CeilingPoint("TV4", "tavern", Tavern, -15.7f, 0.0f, 10.3f, "Capital tavern, under pillars7 (beam or pillar top)", "~3.2 m hit", 0f),
            new CeilingPoint("TV5", "tavern", Tavern, -19.5f, 0.0f, -2.5f, "Capital tavern, common-room side of the doorway", "open", 180f),
            new CeilingPoint("TV6", "tavern", Tavern, -19.5f, 0.0f, -8.5f, "Capital tavern, back-room side of the doorway", "open", 0f),

            new CeilingPoint("SC1", "spidercave", Spider, -12.7f, 1.84f, -116.0f, "SpiderCave area, cave part (SpiderCaveIndoor)", "no overhead hit in survey", 0f),
            new CeilingPoint("SC2", "spidercave", Spider, -8.2f, 0.275f, -6.3f, "SpiderCave area, outdoor clearing cell with the Sprint 1 surface Y 0.275", "open sky (reproduction of S1 '- / -')", 0f),
        };

        public static readonly CeilingRoute[] Routes =
        {
            new CeilingRoute("R-PA", "PA4", "PA5", "palace: through the arch doorway"),
            new CeilingRoute("R-VT", "VT3", "VT4", "Vordakai: along the corridor under the arch"),
            new CeilingRoute("R-SL", "SL4", "SL2", "Stag Lord: from outside the eaves into the roofed hall floor"),
            new CeilingRoute("R-TV", "TV5", "TV6", "tavern: through the doorway between rooms"),
            new CeilingRoute("R-TR", "TR3", "TR1", "throne room: from the nave to the aisle"),
        };

        public static readonly string ControlEnterPoint = Stag;
        public static readonly string ControlPointId = "SL1";
        public static readonly string RepeatEnterPoint = Throne;
        public static readonly string RepeatAwayEnterPoint = Tavern;
    }
}
