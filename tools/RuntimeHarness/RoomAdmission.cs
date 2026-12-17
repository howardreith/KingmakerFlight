using System;

namespace KingmakerFlight.RuntimeHarness
{
    // A collection count certifies only that the instrument ran. Admission
    // checks a complete ordered grid against an independently specified site.
    internal sealed class RoomAdmission
    {
        internal struct Sample
        {
            public string Area, Part, Map, Surface;
            public float X, Z, Floor, Up, Snap;
            public float? Lift, Overhead;
            public bool Placement;
        }

        private readonly string area, part, map, surface;
        private readonly float west, east, south, north, low, high, roof;
        private readonly int nx, nz;
        private readonly bool centres;
        private int count;
        private string error;
        internal int Expected => (nx + 1) * (nz + 1) + (centres ? nx * nz : 0);
        internal string Refusal => error ?? (count != Expected ? "incomplete grid" : null);

        internal RoomAdmission(string area, string part, string map, string surface, float west, float east,
            float south, float north, float low, float high, float roof, int nx, int nz, bool centres)
        {
            this.area = area;
            this.part = part;
            this.map = map;
            this.surface = surface;
            this.west = west;
            this.east = east;
            this.south = south;
            this.north = north;
            this.low = low;
            this.high = high;
            this.roof = roof;
            this.nx = nx;
            this.nz = nz;
            this.centres = centres;
            if (string.IsNullOrWhiteSpace(area) || string.IsNullOrWhiteSpace(part) || string.IsNullOrWhiteSpace(map)
                || string.IsNullOrWhiteSpace(surface) || !(west < east && south < north && low < high && high < roof)
                || !Finite(west) || !Finite(east) || !Finite(south) || !Finite(north)
                || !Finite(low) || !Finite(high) || !Finite(roof) || nx < 1 || nx > 1000 || nz < 1 || nz > 1000)
                error = "invalid bounds";
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        internal void Add(Sample s)
        {
            if (error != null) return;
            int corners = (nx + 1) * (nz + 1);
            bool offset = count >= corners;
            int index = offset ? count - corners : count;
            int stride = offset ? nz : nz + 1;
            float half = offset ? 0.5f : 0f;
            float x = west + (east - west) * ((index / stride + half) / nx);
            float z = south + (north - south) * ((index % stride + half) / nz);
            if (count >= Expected || !(Math.Abs(x - s.X) < 0.0001f && Math.Abs(z - s.Z) < 0.0001f)) error = "grid position";
            else if (s.Area != area || s.Part != part || s.Map != map || s.Surface != surface) error = "scene";
            else if (!(s.Floor >= low && s.Floor <= high && s.Up >= 0.6f && s.Up <= 1.00001f)) error = "support";
            else if (!(s.Snap >= 0f && s.Snap <= 0.05f)) error = "snap";
            else if (!s.Placement || !s.Lift.HasValue || !(s.Lift.Value >= -0.001f && s.Lift.Value <= 0.25f)) error = "contact";
            else if (!s.Overhead.HasValue || !Finite(s.Overhead.Value) || !(s.Overhead.Value >= roof)) error = "overhead";
            count++;
        }
    }
}
