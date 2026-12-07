using System;
using System.Collections.Generic;
using System.IO;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// A minimal animated-GIF writer (GIF89a, one global 256-entry palette, looping): frames are palette indices. Pure,
    /// so the offline tests decode its output and check it round-trips. The palette is 6 x 7 x 6 RGB levels (252 colours;
    /// index = r * 42 + g * 6 + b), the last four entries black.
    /// </summary>
    public static class GifWriter
    {
        public static readonly byte[] Palette = BuildPalette();

        public static byte[] Encode(int width, int height, IList<byte[]> frames, IList<int> delaysCs)
        {
            if (width < 1 || width > 65535 || height < 1 || height > 65535) throw new ArgumentOutOfRangeException(nameof(width), "GIF dimensions must be 1-65535");
            if (frames == null || delaysCs == null || frames.Count == 0 || delaysCs.Count != frames.Count) throw new ArgumentException("one delay per frame, at least one frame");
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' });
                writer.Write((ushort)width);
                writer.Write((ushort)height);
                writer.Write((byte)0xF7); // global colour table, 8 bits per channel, 256 entries
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write(Palette);
                writer.Write(new byte[] { 0x21, 0xFF, 11 });
                writer.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                writer.Write(new byte[] { 3, 1, 0, 0, 0 }); // loop forever
                for (int f = 0; f < frames.Count; f++)
                {
                    if (frames[f].Length != width * height) throw new ArgumentException("frame " + f + " has the wrong size");
                    writer.Write(new byte[] { 0x21, 0xF9, 4, 0 });
                    writer.Write((ushort)Math.Min(65535, Math.Max(2, delaysCs[f])));
                    writer.Write(new byte[] { 0, 0 });
                    writer.Write((byte)0x2C);
                    writer.Write((ushort)0);
                    writer.Write((ushort)0);
                    writer.Write((ushort)width);
                    writer.Write((ushort)height);
                    writer.Write((byte)0);
                    writer.Write((byte)8);
                    List<byte> data = Lzw(frames[f]);
                    for (int i = 0; i < data.Count; i += 255)
                    {
                        int n = Math.Min(255, data.Count - i);
                        writer.Write((byte)n);
                        for (int j = 0; j < n; j++) writer.Write(data[i + j]);
                    }

                    writer.Write((byte)0);
                }

                writer.Write((byte)0x3B);
                writer.Flush();
                return stream.ToArray();
            }
        }

        private static byte[] BuildPalette()
        {
            var palette = new byte[256 * 3];
            int i = 0;
            for (int r = 0; r < 6; r++)
                for (int g = 0; g < 7; g++)
                    for (int b = 0; b < 6; b++)
                    {
                        palette[i * 3] = (byte)(r * 255 / 5);
                        palette[i * 3 + 1] = (byte)(g * 255 / 6);
                        palette[i * 3 + 2] = (byte)(b * 255 / 5);
                        i++;
                    }

            return palette;
        }

        /// <summary>GIF LZW with an 8-bit minimum code size (codes up to 12 bits; cleared as soon as the table fills).</summary>
        internal static List<byte> Lzw(byte[] indices)
        {
            const int clear = 256, end = 257;
            var output = new List<byte>();
            int bitBuffer = 0, bitCount = 0;
            void Emit(int code, int size)
            {
                bitBuffer |= code << bitCount;
                bitCount += size;
                while (bitCount >= 8)
                {
                    output.Add((byte)(bitBuffer & 0xFF));
                    bitBuffer >>= 8;
                    bitCount -= 8;
                }
            }

            var table = new Dictionary<int, int>();
            int codeSize = 9, next = 258;
            Emit(clear, codeSize);
            int prefix = indices[0];
            for (int i = 1; i < indices.Length; i++)
            {
                int k = indices[i];
                int key = (prefix << 8) | k;
                if (table.TryGetValue(key, out int existing))
                {
                    prefix = existing;
                    continue;
                }

                Emit(prefix, codeSize);
                table[key] = next++;
                if (next > (1 << codeSize) && codeSize < 12) codeSize++; // the new code no longer fits: widen
                if (next == 4096)
                {
                    Emit(clear, codeSize); // table full: clear right after the code that filled it
                    table.Clear();
                    codeSize = 9;
                    next = 258;
                }

                prefix = k;
            }

            Emit(prefix, codeSize);
            // The decoder adds one more table entry on reading this final code (unless it is the first after a clear) and
            // widens when its table reaches a power of two, so the end code must already be that wide (Codex round 6).
            if (next != 258 && next == (1 << codeSize) && codeSize < 12) codeSize++;
            Emit(end, codeSize);
            if (bitCount > 0) output.Add((byte)(bitBuffer & 0xFF));
            return output;
        }
    }
}
