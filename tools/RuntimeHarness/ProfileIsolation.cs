using System;
using System.IO;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Persistence.SavesStorage;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Second isolation layer inside the game process (the first is the copy's own Unity company identity): redirects the
    /// game's persistent-data root, saves and area cache to the run profile and blocks Steam remote-storage replication,
    /// whose local mirror is shared with the owner's install. Adapted from the owner's KingmakerSkipCinematic harness (MIT).
    /// </summary>
    internal static class ProfileIsolation
    {
        public static JObject Apply(HarmonyInstance harmony, string profileDir, string runId)
        {
            string root = Path.GetFullPath(profileDir);
            ValidateRunProfile(root, runId);
            Directory.CreateDirectory(Path.Combine(root, SaveManager.SaveFolderName));
            foreach (string child in new[] { SaveManager.SaveFolderName, "Areas" })
            {
                string path = Path.Combine(root, child);
                if (Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("Run profile child is a link or junction: " + path);
            }

            string unityPersistent = Application.persistentDataPath;

            PropertyInfo persistent = typeof(ApplicationPaths).GetProperty("persistentDataPath", BindingFlags.Static | BindingFlags.Public);
            persistent.GetSetMethod(true).Invoke(null, new object[] { root });

            Type stash = typeof(SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash", true);
            stash.GetField("s_Folder", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);

            HarmonyMethod block = new HarmonyMethod(typeof(ProfileIsolation).GetMethod(nameof(BlockPrefix), BindingFlags.Static | BindingFlags.NonPublic));
            foreach (string name in new[] { "Initialize", "PullUpdates", "RegisterSave", "DeleteSave" })
            {
                MethodInfo method = typeof(SteamSavesReplicator).GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method == null || method.ReturnType != typeof(void)) throw new MissingMethodException(nameof(SteamSavesReplicator), name);
                harmony.Patch(method, block, null);
            }

            SavesStorageAccess.UploadEnabled = false;
            Game.Instance.SaveManager.UpdateSaveListAsync(); // recomputes SavePath from the redirected root

            string savePath = Path.GetFullPath(Game.Instance.SaveManager.SavePath);
            string areaFolder = Path.GetFullPath((string)stash.GetProperty("Folder", BindingFlags.Static | BindingFlags.Public).GetValue(null, null));
            string ownerRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\Owlcat Games");
            string consoleLog = Application.consoleLogPath ?? "";
            bool unityIsolated = !unityPersistent.Replace('/', Path.DirectorySeparatorChar).StartsWith(ownerRoot, StringComparison.OrdinalIgnoreCase)
                && !consoleLog.Replace('/', Path.DirectorySeparatorChar).StartsWith(ownerRoot, StringComparison.OrdinalIgnoreCase);
            if (!savePath.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !areaFolder.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !unityIsolated)
            {
                throw new InvalidOperationException("Profile isolation failed: unity=" + unityPersistent + " log=" + consoleLog + " saves=" + savePath + " areas=" + areaFolder);
            }

            return new JObject
            {
                ["unityPersistentDataPath"] = unityPersistent,
                ["unityConsoleLogPath"] = Application.consoleLogPath,
                ["gamePersistentDataPath"] = ApplicationPaths.persistentDataPath,
                ["savePath"] = savePath,
                ["areaCache"] = areaFolder,
                ["steamReplicatorBlocked"] = new JArray("Initialize", "PullUpdates", "RegisterSave", "DeleteSave"),
                ["savesStorageUploadEnabled"] = SavesStorageAccess.UploadEnabled,
            };
        }

        /// <summary>
        /// The run profile the launcher created: an existing lab run-profile directory (…\runtime-profiles\&lt;run&gt;) with
        /// no link or junction on its path, never inside the owner's Owlcat profile. Refused before anything is redirected.
        /// </summary>
        private static void ValidateRunProfile(string root, string runId)
        {
            string owner = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\Owlcat Games");
            if (!Path.IsPathRooted(root) || !Directory.Exists(root)) throw new InvalidOperationException("Run profile does not exist: " + root);
            if (root.StartsWith(owner, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Run profile is inside the owner's profile: " + root);
            if (!string.Equals(Path.GetFileName(Path.GetDirectoryName(root)), "runtime-profiles", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Run profile is not a lab run profile: " + root);
            if (!string.Equals(Path.GetFileName(root), runId, StringComparison.Ordinal)) throw new InvalidOperationException("Run profile " + root + " does not belong to run " + runId);
            for (string current = root; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            {
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new InvalidOperationException("Run profile path contains a link or junction: " + current);
                if (Path.GetDirectoryName(current) == null) break;
            }
        }

        private static bool BlockPrefix() => false;
    }
}
