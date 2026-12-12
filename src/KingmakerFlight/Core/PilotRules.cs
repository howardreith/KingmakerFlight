using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerFlight.Core
{
    /// <summary>How a measured bend on an accepted route is charged in the pilot (docs/MANEUVERABILITY.md).</summary>
    public enum BendKind
    {
        /// <summary>A meaningful bend up to 45 degrees: 5 ft, no check.</summary>
        Bend,

        /// <summary>More than 45 degrees and less than a reversal: 5 ft and DC 15.</summary>
        Sharp,

        /// <summary>A reversal (180 degrees, within the measurement tolerance): 10 ft and DC 20, replacing the ordinary charge.</summary>
        Reversal,
    }

    /// <summary>One measured bend of an accepted route: where it is, its angle, and what it costs.</summary>
    public struct RouteBend
    {
        public RouteBend(int vertex, float alongMetres, float degrees, BendKind kind, bool atStart)
        {
            Vertex = vertex;
            AlongMetres = alongMetres;
            Degrees = degrees;
            Kind = kind;
            AtStart = atStart;
        }

        /// <summary>The route point the bend is at (0: the start, against the incoming heading of an earlier order this turn).</summary>
        public int Vertex { get; }

        /// <summary>The horizontal distance along the route at which the bend is reached.</summary>
        public float AlongMetres { get; }

        /// <summary>The change of horizontal heading, 0 to 180 degrees.</summary>
        public float Degrees { get; }

        public BendKind Kind { get; }

        /// <summary>The bend is between the incoming heading (an earlier order this turn) and the route's first piece.</summary>
        public bool AtStart { get; }

        public float FeeMetres => Kind == BendKind.Reversal ? PilotRules.ReversalFeeMetres : PilotRules.BendFeeMetres;

        public int? Dc => Kind == BendKind.Reversal ? FlyRules.ReversalDc : Kind == BendKind.Sharp ? FlyRules.SharpTurnDc : (int?)null;

        public override string ToString() => ((int)Math.Round(Degrees)) + "° " + Kind.ToString().ToLowerInvariant();
    }

    /// <summary>How an order's height change is classified (rise against the accepted horizontal route).</summary>
    public enum ClimbKind
    {
        Level,
        Descent,

        /// <summary>A rise up to 45 degrees: half-speed ascent, no check.</summary>
        Ascent,

        /// <summary>A rise over 45 degrees, or a climb with no horizontal route: half-speed ascent and DC 20.</summary>
        SteepAscent,
    }

    /// <summary>One reason an order needs a Fly check, with its DC.</summary>
    public struct ManeuverReason
    {
        public ManeuverReason(string what, int dc)
        {
            What = what;
            Dc = dc;
        }

        public string What { get; }

        public int Dc { get; }

        public override string ToString() => What + " DC " + Dc;
    }

    /// <summary>
    /// The pilot's geometry and cost rules (Sprint 07; docs/MANEUVERABILITY.md). Pure functions: no game types.
    /// <list type="bullet">
    /// <item>Bends are measured on the accepted route's horizontal course. Zero-length pieces and points within
    /// <see cref="NoiseToleranceMetres"/> of a straight line through their neighbours are not corners (collinear
    /// subdivisions and the navigation's smoothing). Turns reached within <see cref="MergeDistanceMetres"/> of the one before
    /// are one bend with their signed angles added (a corner rounded by several close points, or a continuous arc). A bend under
    /// <see cref="MinimumBendDegrees"/> is straight travel.</item>
    /// <item>The initial heading is free. A later voluntary order in the same turn starts with the incoming heading of the
    /// one before, so its first piece can be a bend.</item>
    /// <item>The climb angle is the requested rise against the accepted horizontal route length, whatever order the
    /// engine executes the legs in.</item>
    /// <item>The pilot's cost is additive (an explicit game adaptation): the horizontal route once, twice the positive
    /// height change, the descent once, plus the turn charges. No diagonal distance is added.</item>
    /// </list>
    /// </summary>
    public static class PilotRules
    {
        /// <summary>5 ft in metres: an ordinary or sharp bend's charge.</summary>
        public const float BendFeeMetres = 5f * FlightPanelText.MetresPerFoot;

        /// <summary>10 ft in metres: a reversal's charge.</summary>
        public const float ReversalFeeMetres = 10f * FlightPanelText.MetresPerFoot;

        /// <summary>A route point this close to the straight line through its neighbours is not a corner (navigation noise).</summary>
        public const float NoiseToleranceMetres = 0.15f;

        /// <summary>Bends reached within 5 ft of each other are one bend (their signed angles added).</summary>
        public const float MergeDistanceMetres = 5f * FlightPanelText.MetresPerFoot;

        /// <summary>A change of heading under this is straight travel (pilot choice; recorded in docs/MANEUVERABILITY.md).</summary>
        public const float MinimumBendDegrees = 20f;

        /// <summary>Over this a bend is sharp (DC 15).</summary>
        public const float SharpOverDegrees = 45f;

        /// <summary>From this a bend is a reversal (180 degrees within the measurement tolerance; DC 20).</summary>
        public const float ReversalFromDegrees = 170f;

        /// <summary>Pieces shorter than this are ignored when measuring headings (zero-length or duplicate points).</summary>
        public const float ZeroLengthMetres = 0.01f;

        /// <summary>
        /// The bends of an accepted route (its horizontal course; Y ignored), in the order they are reached.
        /// <paramref name="incomingHeadingX"/>/<paramref name="incomingHeadingZ"/>: the heading the flyer arrived with from an
        /// earlier voluntary order in the same turn, or null for a first order (its initial heading is free).
        /// </summary>
        public static IList<RouteBend> Bends(IList<RoutePoint> route, float? incomingHeadingX = null, float? incomingHeadingZ = null)
        {
            var bends = new List<RouteBend>();
            if (route == null || route.Count < 2) return bends;
            List<int> kept = Simplify(route);
            if (kept.Count < 2) return bends;
            // Signed turn at each kept interior point, with the distance along the route at which it is reached.
            var turns = new List<KeyValuePair<float, float>>(); // (along, signed degrees)
            var vertices = new List<int>();
            var atStart = new List<bool>();
            float along = 0f;
            if (incomingHeadingX.HasValue && incomingHeadingZ.HasValue)
            {
                float hx = incomingHeadingX.Value, hz = incomingHeadingZ.Value;
                double hl = Math.Sqrt(hx * hx + hz * hz);
                if (hl > 1e-6)
                {
                    float signed = SignedDegrees(hx, hz, route[kept[1]].X - route[kept[0]].X, route[kept[1]].Z - route[kept[0]].Z);
                    turns.Add(new KeyValuePair<float, float>(0f, signed));
                    vertices.Add(kept[0]);
                    atStart.Add(true);
                }
            }

            for (int i = 1; i + 1 < kept.Count; i++)
            {
                RoutePoint a = route[kept[i - 1]], b = route[kept[i]], c = route[kept[i + 1]];
                along += Horizontal(a, b);
                turns.Add(new KeyValuePair<float, float>(along, SignedDegrees(b.X - a.X, b.Z - a.Z, c.X - b.X, c.Z - b.Z)));
                vertices.Add(kept[i]);
                atStart.Add(false);
            }

            // Turns reached within the merge distance of the one before are one bend (a corner rounded by several close
            // points, or a continuous arc): their signed angles are added until a straight stretch of 5 ft or more.
            int g = 0;
            while (g < turns.Count)
            {
                float start = turns[g].Key, sum = turns[g].Value;
                int last = g;
                while (last + 1 < turns.Count && turns[last + 1].Key - turns[last].Key <= MergeDistanceMetres)
                {
                    last++;
                    sum += turns[last].Value;
                }

                float degrees = Math.Min(180f, Math.Abs(sum));
                if (degrees >= MinimumBendDegrees)
                {
                    BendKind kind = degrees >= ReversalFromDegrees ? BendKind.Reversal : degrees > SharpOverDegrees ? BendKind.Sharp : BendKind.Bend;
                    bends.Add(new RouteBend(vertices[g], start, degrees, kind, atStart[g]));
                }

                g = last + 1;
            }

            return bends;
        }

        /// <summary>The heading of the route's last piece of real length (for the next order this turn), or null.</summary>
        public static bool FinalHeading(IList<RoutePoint> route, out float headingX, out float headingZ)
        {
            headingX = headingZ = 0f;
            if (route == null) return false;
            for (int i = route.Count - 1; i > 0; i--)
            {
                float dx = route[i].X - route[i - 1].X, dz = route[i].Z - route[i - 1].Z;
                if (Math.Sqrt(dx * dx + dz * dz) >= ZeroLengthMetres)
                {
                    headingX = dx;
                    headingZ = dz;
                    return true;
                }
            }

            return false;
        }

        /// <summary>The climb classification: rise against the accepted horizontal route length.</summary>
        public static ClimbKind Climb(float fromHeight, float toHeight, float horizontalMetres)
        {
            float rise = toHeight - fromHeight;
            if (Math.Abs(rise) < 0.0005f) return ClimbKind.Level;
            if (rise < 0f) return ClimbKind.Descent;
            if (!(horizontalMetres > ZeroLengthMetres)) return ClimbKind.SteepAscent;
            return rise > horizontalMetres + 0.0005f ? ClimbKind.SteepAscent : ClimbKind.Ascent; // exactly 45 degrees is not steep
        }

        // The indices of the route points that are real corners: the ends, and every point further than the noise tolerance
        // from the straight line through the kept point before it and the next point (Douglas-Peucker on the horizontal
        // course), after zero-length pieces are dropped.
        private static List<int> Simplify(IList<RoutePoint> route)
        {
            var distinct = new List<int> { 0 };
            for (int i = 1; i < route.Count; i++)
            {
                if (Horizontal(route[distinct[distinct.Count - 1]], route[i]) >= ZeroLengthMetres) distinct.Add(i);
            }

            if (distinct.Count < 3) return distinct;
            var keep = new bool[distinct.Count];
            keep[0] = keep[distinct.Count - 1] = true;
            Mark(route, distinct, 0, distinct.Count - 1, keep);
            var kept = new List<int>();
            for (int i = 0; i < distinct.Count; i++) if (keep[i]) kept.Add(distinct[i]);
            return kept;
        }

        private static void Mark(IList<RoutePoint> route, List<int> idx, int first, int last, bool[] keep)
        {
            if (last - first < 2) return;
            float worst = -1f;
            int at = -1;
            for (int i = first + 1; i < last; i++)
            {
                float d = DistanceToSegment(route[idx[i]], route[idx[first]], route[idx[last]]);
                if (d > worst)
                {
                    worst = d;
                    at = i;
                }
            }

            if (worst <= NoiseToleranceMetres) return;
            keep[at] = true;
            Mark(route, idx, first, at, keep);
            Mark(route, idx, at, last, keep);
        }

        private static float DistanceToSegment(RoutePoint p, RoutePoint a, RoutePoint b)
        {
            double abx = b.X - a.X, abz = b.Z - a.Z, apx = p.X - a.X, apz = p.Z - a.Z;
            double len2 = abx * abx + abz * abz;
            double t = len2 < 1e-12 ? 0d : Math.Max(0d, Math.Min(1d, (apx * abx + apz * abz) / len2));
            double dx = a.X + abx * t - p.X, dz = a.Z + abz * t - p.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static float Horizontal(RoutePoint a, RoutePoint b)
        {
            double dx = b.X - a.X, dz = b.Z - a.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // The signed change of heading from (ax, az) to (bx, bz), in degrees, -180 to 180.
        private static float SignedDegrees(double ax, double az, double bx, double bz)
        {
            double cross = ax * bz - az * bx, dot = ax * bx + az * bz;
            return (float)(Math.Atan2(cross, dot) * 180d / Math.PI);
        }
    }

    /// <summary>
    /// What one order costs and risks under the pilot: the movement breakdown and the Fly checks it needs. Immutable; the
    /// preview, the revalidation at commitment and the execution use the same instance (<see cref="ManeuverPlan"/>).
    /// </summary>
    public sealed class ManeuverCost
    {
        private ManeuverCost(float route, float ascent, float descent, IList<RouteBend> bends, ClimbKind climb, IList<ManeuverReason> reasons)
        {
            RouteMetres = route;
            AscentMetres = ascent;
            DescentMetres = descent;
            Bends = new ReadOnlyCollection<RouteBend>(bends ?? new List<RouteBend>());
            TurnFeeMetres = Bends.Sum(b => b.FeeMetres);
            Climb = climb;
            Reasons = new ReadOnlyCollection<ManeuverReason>(reasons ?? new List<ManeuverReason>());
        }

        public float RouteMetres { get; }

        /// <summary>Twice the positive height change (half-speed ascent).</summary>
        public float AscentMetres { get; }

        /// <summary>The height lost, once (normal speed).</summary>
        public float DescentMetres { get; }

        public ReadOnlyCollection<RouteBend> Bends { get; }

        public float TurnFeeMetres { get; }

        public ClimbKind Climb { get; }

        /// <summary>Every reason the order needs a Fly check (the order makes one roll against the highest).</summary>
        public ReadOnlyCollection<ManeuverReason> Reasons { get; }

        public float TotalMetres => RouteMetres + AscentMetres + DescentMetres + TurnFeeMetres;

        /// <summary>The DC of the order's one check (the highest reason), or null when none is needed.</summary>
        public int? CheckDc => Reasons.Count == 0 ? (int?)null : Reasons.Max(r => r.Dc);

        /// <summary>The pilot's cost of an order: horizontal route once, ascent twice, descent once, plus turn charges.</summary>
        public static ManeuverCost Of(float routeMetres, float fromHeight, float toHeight, IList<RouteBend> bends)
        {
            float rise = toHeight - fromHeight;
            ClimbKind climb = PilotRules.Climb(fromHeight, toHeight, routeMetres);
            var reasons = new List<ManeuverReason>();
            foreach (RouteBend bend in bends ?? new List<RouteBend>())
            {
                if (bend.Dc.HasValue) reasons.Add(new ManeuverReason(bend.Kind == BendKind.Reversal ? "reversal" : "sharp turn " + ((int)Math.Round(bend.Degrees)) + "°", bend.Dc.Value));
            }

            if (climb == ClimbKind.SteepAscent) reasons.Add(new ManeuverReason(routeMetres > PilotRules.ZeroLengthMetres ? "steep climb" : "vertical climb", FlyRules.SteepAscentDc));
            return new ManeuverCost(Math.Max(0f, routeMetres), rise > 0f ? 2f * rise : 0f, rise < 0f ? -rise : 0f, bends, climb, reasons);
        }

        /// <summary>The cost with the pilot off (0.1.2): route plus one metre per metre of height, no checks.</summary>
        public static float Ordinary(float routeMetres, float fromHeight, float toHeight) => Math.Max(0f, routeMetres) + Math.Abs(toHeight - fromHeight);

        /// <summary>"route 4.0 m + climb 4.0 m (2 × 2.0) + turn 1.5 m = 9.5 m" style breakdown, in feet.</summary>
        public string Breakdown()
        {
            var parts = new List<string>();
            if (RouteMetres > 0f) parts.Add("move " + FlightPanelText.Feet(RouteMetres));
            if (AscentMetres > 0f) parts.Add("climb " + FlightPanelText.Feet(AscentMetres) + " (half speed)");
            if (DescentMetres > 0f) parts.Add("descend " + FlightPanelText.Feet(DescentMetres));
            foreach (RouteBend bend in Bends) parts.Add(bend + " " + FlightPanelText.Feet(bend.FeeMetres));
            return string.Join(" + ", parts.ToArray()) + " = " + FlightPanelText.Feet(TotalMetres);
        }
    }
}
