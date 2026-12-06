using System;
using System.Collections.Generic;
using KingmakerFlight.RuntimeHarness;

namespace KingmakerFlight.Tests
{
    /// <summary>The clip writer's GIFs decode back to exactly the frames written (an independent LZW decoder).</summary>
    public static class GifWriterTests
    {
        private static List<byte[]> Decode(byte[] gif, out int width, out int height, out List<int> delays)
        {
            Assert.True(gif[0] == 'G' && gif[1] == 'I' && gif[2] == 'F' && gif[3] == '8' && gif[4] == '9' && gif[5] == 'a', "GIF89a header");
            width = gif[6] | (gif[7] << 8);
            height = gif[8] | (gif[9] << 8);
            Assert.Equal(0xF7, gif[10] & 0xFF, "a global 256-colour table");
            int p = 13 + 256 * 3;
            var frames = new List<byte[]>();
            delays = new List<int>();
            while (gif[p] != 0x3B)
            {
                if (gif[p] == 0x21)
                {
                    if (gif[p + 1] == 0xF9) delays.Add(gif[p + 4] | (gif[p + 5] << 8));
                    p += 2;
                    while (gif[p] != 0) p += gif[p] + 1;
                    p++;
                    continue;
                }

                Assert.Equal(0x2C, gif[p] & 0xFF, "an image descriptor");
                int w = gif[p + 5] | (gif[p + 6] << 8), h = gif[p + 7] | (gif[p + 8] << 8);
                p += 10;
                int minCode = gif[p++];
                var data = new List<byte>();
                while (gif[p] != 0)
                {
                    int n = gif[p++];
                    for (int i = 0; i < n; i++) data.Add(gif[p++]);
                }

                p++;
                frames.Add(Lzw(data, minCode, w * h));
            }

            return frames;
        }

        // A straightforward GIF LZW decoder (deferred clear allowed; widening when the next code reaches 2^size).
        private static byte[] Lzw(List<byte> data, int minCode, int expected)
        {
            int clear = 1 << minCode, end = clear + 1;
            var dict = new List<byte[]>();
            void Reset()
            {
                dict.Clear();
                for (int i = 0; i < clear; i++) dict.Add(new[] { (byte)i });
                dict.Add(null);
                dict.Add(null);
            }

            Reset();
            int size = minCode + 1, bit = 0;
            var output = new List<byte>();
            byte[] previous = null;
            while (true)
            {
                int code = 0;
                for (int i = 0; i < size; i++, bit++) code |= ((data[bit >> 3] >> (bit & 7)) & 1) << i;
                if (code == clear) { Reset(); size = minCode + 1; previous = null; continue; }
                if (code == end) break;
                byte[] entry;
                if (code < dict.Count && dict[code] != null) entry = dict[code];
                else if (code == dict.Count && previous != null) { entry = new byte[previous.Length + 1]; previous.CopyTo(entry, 0); entry[previous.Length] = previous[0]; }
                else throw new Exception("invalid LZW code " + code + " at table size " + dict.Count);
                output.AddRange(entry);
                if (previous != null && dict.Count < 4096)
                {
                    var added = new byte[previous.Length + 1];
                    previous.CopyTo(added, 0);
                    added[previous.Length] = entry[0];
                    dict.Add(added);
                }

                if (dict.Count == (1 << size) && size < 12) size++;
                previous = entry;
            }

            Assert.Equal(expected, output.Count, "pixel count");
            return output.ToArray();
        }

        private static byte[] Noise(int count, int seed, int colours)
        {
            var random = new Random(seed);
            var frame = new byte[count];
            for (int i = 0; i < count; i++) frame[i] = (byte)random.Next(colours);
            return frame;
        }

        public static void FramesRoundTripIncludingTableResets()
        {
            const int w = 320, h = 180;
            var flat = new byte[w * h];
            for (int i = 0; i < flat.Length; i++) flat[i] = 17;
            var gradient = new byte[w * h];
            for (int i = 0; i < gradient.Length; i++) gradient[i] = (byte)((i / 7) % 252);
            var frames = new List<byte[]> { Noise(w * h, 1, 252), flat, gradient, Noise(w * h, 2, 4) };
            byte[] gif = GifWriter.Encode(w, h, frames, new List<int> { 10, 12, 7, 1 });
            List<byte[]> decoded = Decode(gif, out int dw, out int dh, out List<int> delays);
            Assert.True(dw == w && dh == h, "dimensions");
            Assert.Equal(frames.Count, decoded.Count, "frame count");
            for (int f = 0; f < frames.Count; f++)
                for (int i = 0; i < frames[f].Length; i++)
                    if (frames[f][i] != decoded[f][i]) throw new Exception("frame " + f + " differs at pixel " + i);
            Assert.True(delays[0] == 10 && delays[3] == 2, "delays kept (minimum 2 cs)");
        }

        public static void ASinglePixelFrameRoundTrips()
        {
            byte[] gif = GifWriter.Encode(1, 1, new List<byte[]> { new byte[] { 200 } }, new List<int> { 5 });
            List<byte[]> decoded = Decode(gif, out int w, out int h, out List<int> _);
            Assert.True(w == 1 && h == 1 && decoded[0][0] == 200, "one pixel");
        }

        public static void OutOfRangeDimensionsAndDelaysAreNotWrapped()
        {
            bool threw = false;
            try { GifWriter.Encode(65536, 1, new List<byte[]> { new byte[65536] }, new List<int> { 10 }); }
            catch (ArgumentOutOfRangeException) { threw = true; }
            Assert.True(threw, "a 65536-wide frame is refused, not written as width 0");
            byte[] gif = GifWriter.Encode(1, 1, new List<byte[]> { new byte[] { 1 } }, new List<int> { 70000 });
            Decode(gif, out int _, out int _, out List<int> delays);
            Assert.Equal(65535, delays[0], "an oversized delay is clamped, not wrapped");
        }

        public static void ThePaletteHasTheDocumentedLevels()
        {
            Assert.Equal(768, GifWriter.Palette.Length, "256 entries");
            int white = 5 * 42 + 6 * 6 + 5;
            Assert.True(GifWriter.Palette[white * 3] == 255 && GifWriter.Palette[white * 3 + 1] == 255 && GifWriter.Palette[white * 3 + 2] == 255, "index 251 is white");
        }

        /// <summary>A de Bruijn sequence over 256 symbols of order 2: every adjacent pair occurs once.</summary>
        private static List<byte> DeBruijn256()
        {
            var sequence = new List<byte>();
            var a = new int[3 * 256];
            void Db(int t, int p)
            {
                if (t > 2)
                {
                    if (2 % p == 0) for (int j = 1; j <= p; j++) sequence.Add((byte)a[j]);
                    return;
                }

                a[t] = a[t - p];
                Db(t + 1, p);
                for (int j = a[t - p] + 1; j < 256; j++)
                {
                    a[t] = j;
                    Db(t + 1, t);
                }
            }

            Db(1, 1);
            return sequence;
        }

        public static void TheEndCodeIsWideEnoughAfterAFinalCodeThatWidensTheDecoder()
        {
            // Codex round 6: unique adjacent pairs, a table reset, and a final code that takes the decoder to 10 bits.
            List<byte> pairs = DeBruijn256();
            for (int length = 3800; length <= 4400; length++)
            {
                byte[] input = pairs.GetRange(0, length).ToArray();
                byte[] decoded = Lzw(GifWriter.Lzw(input), 8, input.Length);
                Assert.True(decoded != null && System.Linq.Enumerable.SequenceEqual(decoded, input), "round trip at " + length + " pixels");
            }
        }
    }
}
