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
    // producer has a fixed inventory, operation count and slot policy.
    internal static class SaveBoundary
    {
        private static HarnessRequest run;
        private static SaveInfo permit;
        private static string folder;
        internal static int Requests, Prepared, Denied;
        internal static SaveInfo Actual;
        internal static bool Writer => new[] { "s12-indoor-write", "s12-absent-write", "s12-open-write",
            "s12-party-write", "s12-ground-write", "s12-slots", "s12-quick-write", "s12-exit-write", "s12-late-write",
            "s13-learn-write", "s13-learn-absent-write", "s13-learn-pair-off-write", "s13-learn-pair-on-write",
            "s15-hover-write", "s15-mass-pair-write", "s15-mass-one-write",
            "s13-air-write", "s13-air-absent-write", "s13-air-retry-write",
            "s17-save-motion-write", "s17-save-passage-write", "s17-save-teleport-write", "s17-save-fight-write",
            "s20-save-walk-write" }.Contains(run.Scenario);

        internal static void Install(HarmonyInstance harmony, HarnessRequest request)
        {
            if (request.Scenario == "s00-make-fixture") return;
            run = request;
            folder = Path.Combine(run.ProfileDir, SaveManager.SaveFolderName);
            void Guard(string target, string method, bool post)
            {
                MethodInfo original = typeof(SaveManager).GetMethod(target);
                var patch = new HarmonyMethod(typeof(SaveBoundary).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static));
                if (!post) patch.prioritiy = Priority.First;
                harmony.Patch(original, post ? null : patch, post ? patch : null, null);
                var info = harmony.GetPatchInfo(original);
                if (!(post ? info.Postfixes : info.Prefixes).Any(p => p.owner == harmony.Id)) throw new MissingMethodException(method);
            }

            Guard("SaveRoutine", nameof(Request), false);
            Guard("PrepareSave", nameof(BeforeSlot), false);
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
            string[] files = Directory.GetFileSystemEntries(folder);
            if (files.Length != (slot == null ? 1 : 2)) throw new IOException("Unexpected profile contents.");
            RequireFile(first, LoadedHash ?? run.InputSha256);
            if (slot != null) RequireFile(slot, slotHash);
        }

        internal static string LoadedHash { get; private set; }
        internal static bool Slots => run.Scenario == "s12-slots";
        internal static bool Quick => run.Scenario == "s12-quick-write";
        // One save asked for during the Fly spell's descent, refused by Flight before any slot (a probe, as Quick's).
        internal static bool Retry => run.Scenario == "s13-air-retry-write";
        // S17-2: four saves asked for while the flyer climbs, travels, descends and lands, each refused by Flight before any
        // slot (probes, as Quick's), then one successful new slot at rest.
        internal static bool Motion => run.Scenario == "s17-save-motion-write";
        internal const string MotionProbeName = "FLIGHT_S17_MOTION";
        private static int ProbeLimit => Motion ? 4 : 1;
        internal static bool Automatic => run.Scenario == "s12-exit-write";
        // Two refused writes, then one successful new slot.
        internal static bool Late => run.Scenario == "s12-late-write";
        internal static int Maximum => Slots || Late ? 3 : Writer ? 1 : 0;
        internal static string ManualName => Slots ? "FLIGHT_S12_PAIR" : Late ? "FLIGHT_S12_LATE" : run.Scenario == "s12-absent-write" ? "FLIGHT_S12_RETURN"
            : run.Scenario == "s13-learn-write" ? "FLIGHT_S13" : run.Scenario == "s13-learn-absent-write" ? "FLIGHT_S13_RETURN"
            : run.Scenario == "s13-learn-pair-off-write" ? "FLIGHT_S13_PAIR_OFF"
            : run.Scenario == "s15-mass-pair-write" ? "FLIGHT_S15_PAIR"
            : run.Scenario == "s15-mass-one-write" ? "FLIGHT_S15_ONE"
            : run.Scenario == "s13-learn-pair-on-write" ? "FLIGHT_S13_PAIR_ON"
            : run.Scenario == "s15-hover-write" ? "FLIGHT_S15_HOVER"
            : run.Scenario == "s13-air-write" ? "FLIGHT_S13_AIR" : run.Scenario == "s13-air-absent-write" ? "FLIGHT_S13_AIR_RETURN"
            : run.Scenario == "s13-air-retry-write" ? "FLIGHT_S13_RETRY"
            : run.Scenario == "s17-save-motion-write" ? "FLIGHT_S17_REST" : run.Scenario == "s17-save-passage-write" ? "FLIGHT_S17_PASSAGE"
            : run.Scenario == "s17-save-teleport-write" ? "FLIGHT_S17_TELEPORT" : run.Scenario == "s17-save-fight-write" ? "FLIGHT_S17_FIGHT"
            : run.Scenario == "s20-save-walk-write" ? "FLIGHT_S20_WALK"
            : "FLIGHT_S12";
        private static SaveInfo.SaveType Operation => Automatic ? SaveInfo.SaveType.Auto : Quick ? SaveInfo.SaveType.Quick : SaveInfo.SaveType.Manual;
        private static string Pattern => Quick ? @"\AQuick_[0-9]+\.zks\z" : Automatic ? @"\AAuto_[0-9]+\.zks\z" :
            @"\AManual_[0-9]+_" + ManualName + @"\.zks\z";
        private static bool armed;
        private static string slot, slotHash;
        private static SaveInfo moving;
        internal static int Probes;

        private static void RequireFile(string actual, string expectedHash)
        {
            if (!File.Exists(actual) || (File.GetAttributes(actual) & FileAttributes.ReparsePoint) != 0
                || !string.Equals(Evidence.Sha256(actual), expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Unverified save input.");
        }

        internal static void CheckLoad(string file, Dictionary<string, byte[]> before)
        {
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0 ||
                !ScenarioChecks.CountedOnce(before, ScenarioChecks.ReadTrial(File.ReadAllBytes(file))))
                throw new IOException("Kingmaker load altered more than its counter.");
            if (file == Path.Combine(folder, run.Save) && (LoadedHash == null || Slots)) LoadedHash = Evidence.Sha256(file);
            else if (Slots && file == slot) slotHash = Evidence.Sha256(file);
            else throw new InvalidOperationException("Unexpected load.");
            Verify();
        }

        internal static void RecordSlot()
        {
            if (!Slots || Actual == null || Actual.OperationState != SaveInfo.StateType.None ||
                !Regex.IsMatch(Path.GetFileName(Actual.FolderName), Pattern) ||
                Path.GetDirectoryName(Actual.FolderName) != folder || (slot != null && slot != Actual.FolderName))
                throw new IOException("Unrecognized overwrite.");
            slot = Actual.FolderName;
            slotHash = Evidence.Sha256(slot);
            Verify();
        }

        internal static void Probe(SaveInfo save)
        {
            Verify();
            if (!(Quick || Retry || Motion) || armed || moving != null || Requests != 0 || Probes >= ProbeLimit || save == null || save.IsActuallySaved ||
                save.Type != SaveInfo.SaveType.Manual || save.Name != (Retry ? "FLIGHT_S13_DESCENT" : Motion ? MotionProbeName : "FLIGHT_S12_MOTION")
                || !Game.Instance.SaveManager.IsSaveAllowed())
                throw new InvalidOperationException("Unexpected travel probe.");
            moving = save;
        }

        internal static void Arm(SaveInfo save)
        {
            Verify();
            if (!Writer || armed || Requests >= Maximum || Prepared != Requests || Denied != 0 ||
                !Game.Instance.SaveManager.IsSaveAllowed()) throw new InvalidOperationException("No save allowed.");
            if (Quick || Automatic)
            {
                if (save != null || (Quick && Probes != 1)) throw new InvalidOperationException("Not a native slot request.");
            }
            else if (save == null || save.Name != ManualName || save.Type != Operation ||
                (Requests == 0 || Late ? save.IsActuallySaved : !Slots || !ReferenceEquals(save, Actual) || save.FolderName != slot))
                throw new InvalidOperationException("Unverified slot.");
            permit = save;
            armed = true;
        }

        private static bool refusingExit;
        internal static int ExitProbes { get; private set; }

        // These are observation windows for refusals only. No slot can be
        // prepared. The permission for the three writes to B is unchanged.
        internal static void ExpectExitRefusal()
        {
            Verify();
            if (!Slots || armed || permit != null || refusingExit || Requests != 2 || Prepared != 2 ||
                ExitProbes >= 2 || slot == null || !Game.Instance.SaveManager.IsSaveAllowed())
                throw new InvalidOperationException("Unsafe transition probe.");
            refusingExit = true;
        }

        private static void BeforeSlot(SaveInfo save)
        {
            Verify();
            if (!Writer || permit == null || save == null || Requests != Prepared + 1 ||
                Prepared >= Maximum || save.Type != Operation || save.Name != permit.Name)
                throw new InvalidOperationException("Refused unarmed slot preparation.");
        }

        private static bool Request(SaveInfo saveInfo, ref IEnumerator<object> __result)
        {
            if (Slots && refusingExit && saveInfo != null && saveInfo.Type == SaveInfo.SaveType.Auto &&
                !saveInfo.IsActuallySaved && !armed && permit == null && Requests == 2 && Prepared == 2)
            {
                Verify();
                refusingExit = false;
                ExitProbes++;
                return true;
            }
            if ((Quick || Retry || Motion) && moving != null && ReferenceEquals(moving, saveInfo) && !armed)
            {
                Verify();
                moving = null;
                Probes++;
                // Flight must refuse before PrepareSave. No write is armed.
                return true;
            }
            if (Writer && armed && Requests < Maximum && saveInfo != null && saveInfo.Type == Operation &&
                (Quick || Automatic ? !saveInfo.IsActuallySaved : ReferenceEquals(permit, saveInfo) && saveInfo.Name == ManualName))
            {
                Verify();
                permit = saveInfo;
                armed = false;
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
            if (!Writer || permit == null || Requests != Prepared + 1 || Prepared >= Maximum || save.Name != permit.Name ||
                save.Type != Operation || !Regex.IsMatch(Path.GetFileName(save.FolderName), Pattern) ||
                Path.GetDirectoryName(Path.GetFullPath(save.FolderName)) != folder || File.Exists(save.FolderName))
                throw new InvalidOperationException("Unexpected save destination.");
            permit = null;
            Actual = save;
            Prepared++;
        }
    }
}
