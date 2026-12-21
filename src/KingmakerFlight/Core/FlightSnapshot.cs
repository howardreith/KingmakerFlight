using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace KingmakerFlight.Core
{
    // One optional archive member. No CLR names, object construction from save
    // data, slot key or external index. The checksum detects damage and binds
    // these rows to the serialized native payload. It is not authentication.
    public sealed class FlightSnapshot
    {
        public const string Member = "kmflight.resume";
        public const int MaxBytes = 32768;
        // Version 1: the Sprint 12 rows. Version 2 adds, per row, the cast a flight on a spell was saved with (Sprint 13 stage D
        // round 4, Codex R1-F1); it is written only when a row carries a cast, so a save with Wings flights alone keeps the
        // version-1 bytes exactly and still loads in earlier builds.
        private const int Version = 1, CastVersion = 2;
        public string Unit, Area, Part, Scene, Surface, Source, Reference;
        public long EndTicks;
        public float X, Y, Z, Height, Radius;

        /// <summary>
        /// The cast a flight on a spell was saved with: the ability that cast it, its caster's and its recipient's unique ids, and
        /// the effective caster level of the cast's own context. Empty for a flight on Wings.
        /// </summary>
        public string SpellAbility, SpellCaster, SpellRecipient;
        public int SpellCasterLevel;

        public bool HasCast => !string.IsNullOrEmpty(SpellAbility);

        private bool consumed;

        // Exactly one authoritative attempt. Even a failed restore cannot be
        // converted into a later launch by a source or view that appears later.
        public string Resume(FlightController controller, IFlightBody body, string liveToken, FlightSnapshot current,
            int nativeStores, bool sourceActive)
        {
            if (consumed) return "Already handled.";
            consumed = true;
            if (body == null || current == null || body.Id != Unit || current.Unit != Unit ||
                !Matches(current.Area, current.Part, current.Scene, current.Surface, current.X, current.Y, current.Z, current.Radius))
                return "Saved support changed.";
            if (nativeStores != 1) return "Another writer changed this character.";
            if (!sourceActive || string.IsNullOrEmpty(liveToken) || liveToken == FlightController.PreviewSource ||
                current.Source != Source || current.EndTicks != EndTicks || current.Reference != Reference)
                return "The original source is unavailable.";
            return controller.TryTakeOff(body, Height, liveToken);
        }

        public bool Matches(string area, string part, string scene, string surface, float x, float y, float z, float radius)
        {
            float dx = X - x, dz = Z - z;
            return Area == area && Part == part && Scene == scene && Surface == surface &&
                Math.Abs(Radius - radius) <= .001f && Math.Abs(y - Y) <= .05f && dx * dx + dz * dz <= .05f * .05f;
        }

        // LoadRoutine commits a one-field header update before loading the
        // party. All other bytes of the original compact header stay bound.
        public static string HeaderDigest(string text)
        {
            const string key = "\"LoadedTimes\":";
            int i = text.IndexOf(key, StringComparison.Ordinal);
            if (i < 0 || i != text.LastIndexOf(key, StringComparison.Ordinal)) throw new InvalidDataException();
            i += key.Length;
            int end = i;
            while (end < text.Length && text[end] >= '0' && text[end] <= '9') end++;
            if (i == end || end >= text.Length || (text[end] != ',' && text[end] != '}')) throw new InvalidDataException();
            return Digest(text.Remove(i, end - i));
        }

        public static string Digest(string text)
        {
            using (var h = SHA256.Create()) return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        public static byte[] Encode(IList<FlightSnapshot> rows, string header, string player, string party)
        {
            using (var s = new MemoryStream())
            using (var w = new BinaryWriter(s, Encoding.UTF8, true))
            {
                bool casts = rows.Any(r => r.HasCast);
                w.Write(casts ? CastVersion : Version);
                w.Write(header);
                w.Write(player);
                w.Write(party);
                w.Write(rows.Count);
                foreach (var r in rows)
                {
                    foreach (string v in new[] { r.Unit, r.Area, r.Part, r.Scene, r.Surface, r.Source, r.Reference }) w.Write(v);
                    w.Write(r.EndTicks);
                    foreach (float v in new[] { r.X, r.Y, r.Z, r.Height, r.Radius }) w.Write(v);
                    if (!casts) continue;
                    w.Write(r.HasCast);
                    if (!r.HasCast) continue;
                    if (string.IsNullOrEmpty(r.SpellCaster) || string.IsNullOrEmpty(r.SpellRecipient) || r.SpellCasterLevel <= 0)
                        throw new InvalidDataException();
                    foreach (string v in new[] { r.SpellAbility, r.SpellCaster, r.SpellRecipient }) w.Write(v);
                    w.Write(r.SpellCasterLevel);
                }

                w.Flush();
                using (var sha = SHA256.Create()) w.Write(sha.ComputeHash(s.ToArray()));
                w.Flush();
                if (s.Length > MaxBytes) throw new InvalidDataException();
                return s.ToArray();
            }
        }

        public static List<FlightSnapshot> Decode(byte[] bytes, string header, string player, string party, AltitudeLimits limits)
        {
            if (bytes == null || bytes.Length > MaxBytes || bytes.Length <= 32) throw new InvalidDataException();
            int n = bytes.Length - 32;
            using (var sha = SHA256.Create())
                if (!sha.ComputeHash(bytes, 0, n).SequenceEqual(bytes.Skip(n))) throw new InvalidDataException();
            using (var s = new MemoryStream(bytes, 0, n, false))
            using (var b = new BinaryReader(s, new UTF8Encoding(false, true)))
            {
                int version = b.ReadInt32();
                if ((version != Version && version != CastVersion) || b.ReadString() != header || b.ReadString() != player || b.ReadString() != party)
                    throw new InvalidDataException();
                int count = b.ReadInt32();
                if (count < 1 || count > 12) throw new InvalidDataException();
                var rows = new List<FlightSnapshot>();
                for (int i = 0; i < count; i++)
                {
                    var r = new FlightSnapshot
                    {
                        Unit = b.ReadString(), Area = b.ReadString(), Part = b.ReadString(), Scene = b.ReadString(),
                        Surface = b.ReadString(), Source = b.ReadString(), Reference = b.ReadString(), EndTicks = b.ReadInt64(),
                        X = b.ReadSingle(), Y = b.ReadSingle(), Z = b.ReadSingle(), Height = b.ReadSingle(), Radius = b.ReadSingle()
                    };
                    if (version == CastVersion && b.ReadBoolean())
                    {
                        r.SpellAbility = b.ReadString();
                        r.SpellCaster = b.ReadString();
                        r.SpellRecipient = b.ReadString();
                        r.SpellCasterLevel = b.ReadInt32();
                        if (new[] { r.SpellAbility, r.SpellCaster, r.SpellRecipient }.Any(string.IsNullOrEmpty) || r.SpellCasterLevel <= 0)
                            throw new InvalidDataException();
                    }
                    if (new[] { r.Unit, r.Area, r.Part, r.Scene, r.Surface, r.Source, r.Reference }.Any(string.IsNullOrEmpty)
                        || !limits.Contains(r.Height) || !(r.Radius > 0 && r.Radius < 10)
                        || !(Math.Abs(r.X) < 100000 && Math.Abs(r.Y) < 100000 && Math.Abs(r.Z) < 100000)
                        || r.EndTicks <= 0 || rows.Any(q => q.Unit == r.Unit || q.Reference == r.Reference)) throw new InvalidDataException();
                    rows.Add(r);
                }

                if (s.Position != n) throw new InvalidDataException();
                return rows;
            }
        }
    }
}
