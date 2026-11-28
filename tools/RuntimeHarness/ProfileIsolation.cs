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
        public static JObject Apply(HarmonyInstance harmony, string profileDir)
        {
            string root = Path.GetFullPath(profileDir);
            Directory.CreateDirectory(Path.Combine(root, SaveManager.SaveFolderName));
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

        private static bool BlockPrefix() => false;
    }
}
