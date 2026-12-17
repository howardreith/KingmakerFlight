using System;

namespace KingmakerFlight.Core
{
    // Coordinates are world metres. A map part alone cannot distinguish
    // overlapping storeys. The area variant, part, map and support scene
    // must all match before consulting the surveyed floor band.
    public readonly struct AirspaceKey
    {
        public readonly string Area, Part, Map, Surface;

        public AirspaceKey(string area, string part, string map, string surface)
        {
            Area = area;
            Part = part;
            Map = map;
            Surface = surface;
        }

        public bool Complete => !string.IsNullOrWhiteSpace(Area) && !string.IsNullOrWhiteSpace(Part)
            && !string.IsNullOrWhiteSpace(Map) && !string.IsNullOrWhiteSpace(Surface);

        public bool Matches(AirspaceKey other) =>
            Area == other.Area && Part == other.Part && Map == other.Map && Surface == other.Surface;
    }

    public readonly struct AirColumn
    {
        public readonly AirspaceKey Key;
        public readonly bool Outdoor;
        public readonly float X, Z, Floor, Top;

        // Top is absolute, including measured placement lift and body height.
        public AirColumn(AirspaceKey key, bool outdoor, float x, float z, float floor, float top)
        {
            Key = key;
            Outdoor = outdoor;
            X = x;
            Z = z;
            Floor = floor;
            Top = top;
        }

        internal bool Valid => Airspace.Finite(X) && Airspace.Finite(Z) && Airspace.Finite(Floor)
            && Airspace.Finite(Top) && Top >= Floor;
    }

    public enum RoofReference { FixedWorldY, AboveSupport }

    // Bounds are surveyed extents, never extrapolated from a nearby marker.
    // A limitation can reduce a grant, never grant access in its own right.
    public sealed class Room
    {
        public readonly AirspaceKey Key;
        public readonly string Name, Evidence;
        public readonly float West, East, South, North, Low, High, Roof, Margin;
        public readonly RoofReference Reference;
        public readonly bool Restriction;

        public Room(AirspaceKey key, string name, string evidence, float west, float east, float south, float north,
            float low, float high, RoofReference reference, float roof, float margin, bool restriction = false)
        {
            Key = key;
            Name = name;
            Evidence = evidence;
            West = west;
            East = east;
            South = south;
            North = north;
            Low = low;
            High = high;
            Reference = reference;
            Roof = roof;
            Margin = margin;
            Restriction = restriction;
        }

        internal bool Valid => Key.Complete && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Evidence)
            && Airspace.Finite(West) && Airspace.Finite(East) && West < East
            && Airspace.Finite(South) && Airspace.Finite(North) && South < North
            && Airspace.Finite(Low) && Airspace.Finite(High) && Low < High
            && Airspace.Finite(Roof) && Airspace.Finite(Margin) && Margin > 0f
            && (Reference == RoofReference.FixedWorldY ? Roof - Margin > High
                : Reference == RoofReference.AboveSupport && Roof > Margin);

        internal bool Conflicts(Room b) => Key.Matches(b.Key) && !Restriction && !b.Restriction
            && Low <= b.High && High >= b.Low && West <= b.East && East >= b.West && South <= b.North && North >= b.South;

        // Positive padding expands obstacles by the radius. Negative padding
        // erodes a grant so both shoulders stay inside it. A point contact
        // (first == last) counts, including along a floor-band boundary.
        internal bool ClipFootprint(AirColumn a, AirColumn b, float padding, out double first, out double last)
        {
            first = 0;
            last = 1;
            return Clip(a.X, b.X, West - padding, East + padding, ref first, ref last)
                && Clip(a.Z, b.Z, South - padding, North + padding, ref first, ref last)
                && Clip(a.Floor, b.Floor, Low, High, ref first, ref last);
        }

        private static bool Clip(double start, double end, double lo, double hi, ref double first, ref double last)
        {
            if (lo > hi) return false;
            if (end == start) return start >= lo && start <= hi;
            double x = (lo - start) / (end - start), y = (hi - start) / (end - start);
            first = Math.Max(first, Math.Min(x, y));
            last = Math.Min(last, Math.Max(x, y));
            return first <= last;
        }

        internal float Remaining(AirColumn p) =>
            Roof - Margin - (Reference == RoofReference.FixedWorldY ? p.Top : p.Top - p.Floor);
    }
    public enum AirspaceLimit { None, Unverified, Ceiling, Passage, Invalid }

    public readonly struct Clearance
    {
        public readonly AirspaceLimit Limit;
        public readonly string Region;
        public readonly float Remaining;
        public bool Allowed => Limit == AirspaceLimit.None;

        internal Clearance(AirspaceLimit limit, string region, float remaining)
        {
            Limit = limit;
            Region = region;
            Remaining = remaining;
        }
    }

    public sealed class Airspace
    {
        private readonly Room[] rooms;
        public bool Valid { get; }
        public const float Provisional = 3f;

        internal static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

        public Airspace(params Room[] candidates)
        {
            rooms = Array.Empty<Room>();
            if (candidates == null || candidates.Length == 0) return;
            for (int i = 0; i < candidates.Length; i++)
            {
                Room r = candidates[i];
                if (r == null || !r.Valid) return;
                for (int j = 0; j < i; j++)
                    if (r.Conflicts(candidates[j]) || r.Name == candidates[j].Name) return;
            }

            rooms = (Room[])candidates.Clone();
            Valid = true;
        }

        private static float At(float a, float b, double t) => (float)(a + t * ((double)b - a));

        // Along one verified segment both the world top and the top relative
        // to support are linear. Each roof can therefore bind only at one
        // of the ends of its clipped interval. A different map or support
        // scene cannot extend a high grant into unidentified space.
        public Clearance Check(AirColumn a, AirColumn b, float radius)
        {
            if (!a.Valid || !b.Valid || !Finite(radius) || radius <= 0f)
                return new Clearance(AirspaceLimit.Invalid, null, float.NegativeInfinity);

            bool same = a.Key.Complete && a.Key.Matches(b.Key) && a.Outdoor == b.Outdoor;
            bool sky = same && a.Outdoor;
            float left = Provisional - (a.Top - a.Floor);
            float right = Provisional - (b.Top - b.Floor);
            float fallback = sky ? float.PositiveInfinity : Math.Min(left, right);
            Room grant = null;
            Room lowest = null;
            float available = float.PositiveInfinity;
            foreach (Room r in rooms)
            {
                if ((!a.Key.Matches(r.Key) && !b.Key.Matches(r.Key))
                    || !r.ClipFootprint(a, b, radius, out double enter, out double exit)) continue;

                float start = r.Remaining(a), end = r.Remaining(b);
                float remaining = At(start, end, start < end ? enter : exit);
                if (remaining < available)
                {
                    available = remaining;
                    lowest = r;
                }

                if (!same || r.Restriction || !r.ClipFootprint(a, b, -radius, out double from, out double to)) continue;
                if (from == 0 && to == 1)
                {
                    grant = r;
                    fallback = float.PositiveInfinity;
                }
                // Grants cannot overlap or touch. The highest uncovered
                // relative top is at the higher endpoint, or just outside
                // the grant containing that endpoint. Interior grants can
                // never hide a more restrictive intervening gap.
                else if (!sky && left < right && from == 0) fallback = At(left, right, to);
                else if (!sky && left > right && to == 1) fallback = At(left, right, from);
            }

            if (available < 0f) return new Clearance(lowest.Restriction ? AirspaceLimit.Passage
                : AirspaceLimit.Ceiling, lowest.Name, available);
            if (fallback < 0f) return new Clearance(AirspaceLimit.Unverified, null, fallback);
            return new Clearance(AirspaceLimit.None, grant?.Name ?? (sky ? "open sky" : null), Math.Min(available, fallback));
        }
    }
}
