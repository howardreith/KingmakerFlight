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

    /// <summary>The detailed sample set (filled from the survey run's evidence).</summary>
    internal static class CeilingPoints
    {
        public static readonly CeilingPoint[] All = new CeilingPoint[0];
        public static readonly CeilingRoute[] Routes = new CeilingRoute[0];
        public static readonly string ControlEnterPoint = null;
        public static readonly string ControlPointId = null;
        public static readonly string RepeatEnterPoint = null;
        public static readonly string RepeatAwayEnterPoint = null;
    }
}
