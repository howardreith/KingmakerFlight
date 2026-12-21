using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    public static class RoomAdmissionTests
    {
        private static string Replay(string corruption)
        {
            var grid = new RoomAdmission("variant", "part", "interior", "floor", 1f, 2f, 0f, 1f,
                1.4f, 1.5f, 7.31f, 1, 1, true);
            for (int i = 0; i < 5; i++)
            {
                var s = new RoomAdmission.Sample
                {
                    X = i == 4 ? 1.5f : 1 + i / 2, Z = i == 4 ? 0.5f : i % 2,
                    Area = "variant", Part = "part", Map = "interior", Surface = "floor",
                    Floor = 1.44f, Up = 1f, Placement = true, Lift = 0.01f, Snap = 0.002f, Overhead = 7.312f
                };
                if (i == 2)
                {
                    switch (corruption)
                    {
                        case "variant": s.Area = "area2"; break;
                        case "part": s.Part = "other"; break;
                        case "map": s.Map = null; break;
                        case "floor": s.Surface = "stairs"; break;
                        case "unsupported": s.Floor = 0f; break;
                        case "wall": s.Up = 0.25f; break;
                        case "slide": s.Snap = 0.0501f; break;
                        case "infinite": s.Overhead = float.PositiveInfinity; break;
                        case "missing": s.Overhead = null; break;
                        case "low": s.Overhead = 7.29f; break;
                        case "nan": s.Lift = float.NaN; break;
                        case "rim": s.Lift = null; break;
                        case "high": s.Lift = 0.251f; break;
                        case "ray": s.Placement = false; break;
                        case "duplicate": s.X = 1f; break;
                    }
                }
                if (i == 4 && corruption == "short") break;
                grid.Add(s);
                if (i == 4 && corruption == "extra") grid.Add(s);
            }
            return grid.Refusal;
        }

        public static void OneBadObservationInvalidatesTheWholeRoom()
        {
            Assert.Null(Replay("clean"), "independent controls");
            foreach (var kind in new[] { "variant", "part", "map", "floor", "unsupported", "wall", "slide", "infinite",
                "missing", "low", "nan", "rim", "high", "ray", "duplicate", "short", "extra" })
                Assert.True(Replay(kind) != null, "invalid grid accepted " + kind);
        }
    }
}
