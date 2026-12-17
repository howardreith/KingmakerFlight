using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Persistence.SavesStorage;
using Kingmaker.Utility;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    // The supervised fixture tool keeps its own gate. No other ordinary
    // scenario can issue even an automatic SaveRoutine. Each named persistence
    // producer can consume exactly one identity-bound manual request.
    internal static class SaveBoundary
    {
        private static HarnessRequest run;
        private static SaveInfo permit;
        private static string folder;
        internal static int Requests, Prepared, Denied;
        internal static SaveInfo Actual;
        internal static string Name => run.Scenario == "s12-absent-write" ? "FLIGHT_S12_RETURN" : "FLIGHT_S12";
        internal static bool Writer => new[] { "s12-indoor-write", "s12-absent-write", "s12-open-write",
            "s12-party-write", "s12-ground-write" }.Contains(run.Scenario);

        internal static void Install(HarmonyInstance harmony, HarnessRequest request)
        {
            if (request.Scenario == "s00-make-fixture") return;
            run = request;
            folder = Path.Combine(run.ProfileDir, SaveManager.SaveFolderName);
            void Guard(string target, string method, bool post)
            {
                MethodInfo original = typeof(SaveManager).GetMethod(target);
                var patch = new HarmonyMethod(typeof(SaveBoundary).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static));
                harmony.Patch(original, post ? null : patch, post ? patch : null, null);
                var info = harmony.GetPatchInfo(original);
                if (!(post ? info.Postfixes : info.Prefixes).Any(p => p.owner == harmony.Id)) throw new MissingMethodException(method);
            }

            Guard("SaveRoutine", nameof(Request), false);
            Guard("PrepareSave", nameof(PreparedSlot), true);
        }

        internal static void Verify()
        {
            string root = Path.GetFullPath(run.ProfileDir);
            if (run.RunId != Path.GetFileName(root) || Application.companyName != ProfileIsolation.TestCompany ||
                Path.GetFullPath(ApplicationPaths.persistentDataPath) != root ||
                Path.GetFullPath(Game.Instance.SaveManager.SavePath) != folder || SavesStorageAccess.UploadEnabled)
                throw new InvalidOperationException("Unexpected persistent profile.");
            foreach (string p in new[] { root, folder, Path.Combine(root, "Areas"), run.EvidenceDir })
                for (string d = p; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d))
                    if (Directory.Exists(d) && (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Linked profile or evidence.");
            string first = Path.Combine(folder, run.Save);
            if (!Directory.GetFileSystemEntries(folder).SequenceEqual(new[] { first })
                || (File.GetAttributes(first) & FileAttributes.ReparsePoint) != 0
                || !string.Equals(Evidence.Sha256(first), LoadedHash ?? run.InputSha256, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Unverified save input.");
        }

        internal static string LoadedHash { get; private set; }

        internal static void Loaded(Dictionary<string, byte[]> before)
        {
            string file = Path.Combine(folder, run.Save);
            if (LoadedHash != null || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0 ||
                !ScenarioChecks.CountedOnce(before, ScenarioChecks.ReadTrial(File.ReadAllBytes(file))))
                throw new IOException("Kingmaker load altered more than its counter.");
            LoadedHash = Evidence.Sha256(file);
            Verify();
        }

        internal static void Arm(SaveInfo save)
        {
            Verify();
            if (!Writer || permit != null || Requests != 0 || Denied != 0 || save == null || save.IsActuallySaved ||
                save.Name != Name || save.Type != SaveInfo.SaveType.Manual || !Game.Instance.SaveManager.IsSaveAllowed())
                throw new InvalidOperationException("No save allowed.");
            permit = save;
        }

        private static bool Request(SaveInfo saveInfo, ref IEnumerator<object> __result)
        {
            if (Writer && permit != null && ReferenceEquals(permit, saveInfo) && saveInfo.Type == SaveInfo.SaveType.Manual &&
                saveInfo.Name == Name && Requests == 0)
            {
                Verify();
                permit = null;
                Requests++;
                return true;
            }
            Denied++;
            __result = Enumerable.Empty<object>().GetEnumerator();
            return false;
        }

        private static void PreparedSlot(SaveInfo save)
        {
            Verify();
            if (!Writer || Requests != 1 || Prepared != 0 || save.Name != Name || save.Type != SaveInfo.SaveType.Manual ||
                !Regex.IsMatch(Path.GetFileName(save.FolderName), @"\AManual_[0-9]+_" + Name + @"\.zks\z") ||
                Path.GetDirectoryName(Path.GetFullPath(save.FolderName)) != folder || File.Exists(save.FolderName))
                throw new InvalidOperationException("Unexpected save destination.");
            Actual = save;
            Prepared++;
        }
    }
}
