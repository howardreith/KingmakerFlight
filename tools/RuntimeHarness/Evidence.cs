using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>Writes a run's evidence: an event timeline (JSON lines), named JSON documents and screenshots.</summary>
    internal sealed class Evidence
    {
        private readonly string timeline;
        private int frameIndex;

        public Evidence(string directory)
        {
            Directory = directory;
            System.IO.Directory.CreateDirectory(directory);
            System.IO.Directory.CreateDirectory(Path.Combine(directory, "frames"));
            timeline = Path.Combine(directory, "timeline.jsonl");
        }

        public string Directory { get; }

        /// <summary>
        /// Appends one timeline entry. The entry is a copy: the caller's object (often a record kept in the run result, such
        /// as the window-input record with its own "kind") is never changed.
        /// </summary>
        public void Event(string kind, JObject data)
        {
            data = data == null ? new JObject() : (JObject)data.DeepClone();
            data["t"] = DateTime.UtcNow.ToString("o");
            data["frame"] = Time.frameCount;
            data["kind"] = kind;
            File.AppendAllText(timeline, data.ToString(Formatting.None) + "\n", Encoding.UTF8);
        }

        public void WriteJson(string name, JToken value)
        {
            string path = Path.Combine(Directory, name);
            string temp = path + ".tmp";
            File.WriteAllText(temp, value.ToString(Formatting.Indented), Encoding.UTF8);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        /// <summary>A named still (written by Unity at the end of the frame).</summary>
        public string Shot(string name)
        {
            string path = Path.Combine(Directory, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Event("screenshot", new JObject { ["name"] = name + ".png" });
            return path;
        }

        /// <summary>Every named still in the run folder with its size and SHA-256 (stills are written at frame end).</summary>
        public JArray VerifyStills()
        {
            var stills = new JArray();
            foreach (string path in System.IO.Directory.GetFiles(Directory, "*.png"))
            {
                var info = new FileInfo(path);
                stills.Add(new JObject { ["name"] = info.Name, ["bytes"] = info.Length, ["sha256"] = info.Length > 0 ? Sha256(path) : null });
            }

            return stills;
        }

        public static string Sha256(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>A numbered recording frame; the launcher assembles frames into a video.</summary>
        public void Frame(string segment)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(Directory, "frames", segment + "_" + (frameIndex++).ToString("D5") + ".png"));
        }
    }
}
