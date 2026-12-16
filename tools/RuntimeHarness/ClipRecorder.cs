using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Kingmaker.UI.Tooltip;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Short clips for visual review, recorded inside the game and written as animated GIFs (no external encoder). Each
    /// captured frame is the rendered screen (ScreenCapture.CaptureScreenshotAsTexture at the end of the frame), cropped to a
    /// centred region, scaled to a fixed width and reduced to a fixed 252-colour palette with ordered dithering. Frames are
    /// taken every few rendered frames; the GIF's frame delay matches the real time between captures.
    /// </summary>
    internal sealed class ClipRecorder
    {
        private readonly List<byte[]> frames = new List<byte[]>();
        private readonly List<int> delaysCs = new List<int>();
        private readonly int width;
        private readonly float cropFraction;
        private int height;
        private float lastCapture = -1f;

        public ClipRecorder(int width = 480, float cropFraction = 0.6f)
        {
            this.width = width;
            this.cropFraction = Mathf.Clamp(cropFraction, 0.2f, 1f);
        }

        public int FrameCount => frames.Count;

        /// <summary>
        /// Closes the tooltips the desktop's own pointer has opened by resting over the game's interface, so that none covers
        /// a filmed stage: each open trigger's own hide is called (what the game does when the pointer leaves the element);
        /// the pointer itself is not touched. Returns how many were open. A closed tooltip opens again only once the
        /// pointer has left its element and come back.
        /// </summary>
        public static int CloseHoverTooltips()
        {
            int closed = 0;
            FieldInfo active = typeof(TooltipTrigger).GetField("IsActive", BindingFlags.Instance | BindingFlags.NonPublic);
            if (active == null) return 0;
            foreach (TooltipTrigger trigger in UnityEngine.Object.FindObjectsOfType<TooltipTrigger>())
            {
                try
                {
                    if (!(bool)active.GetValue(trigger)) continue;
                    trigger.ShowTooltipManual(false);
                    closed++;
                }
                catch (Exception)
                {
                    // A tooltip left open only covers part of the picture; the stage itself goes on.
                }
            }

            return closed;
        }

        public string Failure { get; private set; }

        /// <summary>
        /// Captures one frame now (call from a coroutine: it waits for the end of the frame). <paramref name="cropped"/>
        /// receives the recorded crop as a fraction of the screen (0-1, origin bottom-left, as screen points are).
        /// </summary>
        public IEnumerator Capture(Func<Vector2?> centre = null, Action<Rect> cropped = null)
        {
            yield return new WaitForEndOfFrame();
            Texture2D texture = null;
            try
            {
                texture = ScreenCapture.CaptureScreenshotAsTexture();
                float now = Time.realtimeSinceStartup;
                if (lastCapture >= 0f && delaysCs.Count > 0) delaysCs[delaysCs.Count - 1] = Math.Max(2, (int)Math.Round((now - lastCapture) * 100f));
                lastCapture = now;
                Vector2? c = null;
                try { c = centre?.Invoke(); } catch (Exception) { c = null; }
                frames.Add(Reduce(texture, c, out Rect crop));
                delaysCs.Add(10);
                cropped?.Invoke(crop);
            }
            catch (Exception exception)
            {
                Failure = exception.GetType().Name + ": " + exception.Message;
            }
            finally
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
            }
        }

        /// <summary>Records for the given seconds, one frame every <paramref name="everyFrames"/> rendered frames.</summary>
        public IEnumerator Record(float seconds, int everyFrames = 3, Func<bool> stop = null)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && (stop == null || !stop()))
            {
                yield return Capture(null);
                for (int i = 1; i < everyFrames; i++) yield return null;
            }
        }

        /// <summary>Writes the clip as an animated GIF; returns its size in bytes (0 when nothing was captured).</summary>
        public long Save(string path)
        {
            if (frames.Count == 0) return 0;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            byte[] gif = GifWriter.Encode(width, height, frames, delaysCs);
            File.WriteAllBytes(path, gif);
            return gif.Length;
        }

        private static readonly int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

        private static int Level(int value, int levels, int threshold)
        {
            // Ordered dithering: the 4x4 Bayer threshold spreads the quantisation step across neighbouring pixels.
            float scaled = value / 255f * (levels - 1) + (threshold + 0.5f) / 16f - 0.5f;
            return Mathf.Clamp(Mathf.RoundToInt(scaled), 0, levels - 1);
        }

        private byte[] Reduce(Texture2D texture, Vector2? centre, out Rect crop)
        {
            int sw = texture.width, sh = texture.height;
            int cw = (int)(sw * cropFraction), ch = (int)(sh * cropFraction);
            // Centred on the subject when its screen position is known, kept inside the screen.
            float cx = centre.HasValue ? centre.Value.x : 0.5f, cy = centre.HasValue ? centre.Value.y : 0.5f;
            int x0 = Mathf.Clamp((int)(cx * sw) - cw / 2, 0, sw - cw), y0 = Mathf.Clamp((int)(cy * sh) - ch / 2, 0, sh - ch);
            crop = new Rect(x0 / (float)sw, y0 / (float)sh, cw / (float)sw, ch / (float)sh);
            if (height == 0) height = Math.Max(1, (int)Math.Round(width * (double)ch / cw));
            Color32[] pixels = texture.GetPixels32();
            var indices = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                int sy = y0 + ch - 1 - (int)((long)y * ch / height); // GIF rows run top-down; texture rows bottom-up
                for (int x = 0; x < width; x++)
                {
                    int sx = x0 + (int)((long)x * cw / width);
                    Color32 c = pixels[sy * sw + sx];
                    int t = Bayer[y & 3, x & 3];
                    indices[y * width + x] = (byte)(Level(c.r, 6, t) * 42 + Level(c.g, 7, t) * 6 + Level(c.b, 6, t));
                }
            }

            return indices;
        }
    }
}
