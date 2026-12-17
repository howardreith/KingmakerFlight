using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    // Pro S12 F4. The game runs PreSave handlers and then yields frames on
    // the main thread while its workers serialize. This hook stands in for
    // such a callback: once, directly after Flight's header capture, it asks
    // the public API for a takeoff. Nothing else in the save is altered.
    internal static class LateHeader
    {
        private static readonly MethodInfo Target = typeof(SaveInfo).Assembly
            .GetType("Kingmaker.EntitySystem.Persistence.ZipSaver", true).GetMethod("SaveJson");
        private static Action pending;
        internal static int Fired { get; private set; }

        internal static void Install(HarmonyInstance harmony)
        {
            harmony.Patch(Target, null, new HarmonyMethod(typeof(LateHeader).GetMethod(nameof(Postfix), BindingFlags.Static | BindingFlags.NonPublic)), null);
            var info = harmony.GetPatchInfo(Target);
            if (info == null || !info.Postfixes.Any(p => p.owner == harmony.Id)) throw new MissingMethodException("late header hook");
        }

        internal static void Remove(HarmonyInstance harmony)
        {
            pending = null;
            harmony.Unpatch(Target, HarmonyPatchType.Postfix, harmony.Id);
        }

        internal static void Arm(Action takeoff)
        {
            if (pending != null) throw new InvalidOperationException("Late takeoff already armed.");
            pending = takeoff;
        }

        private static void Postfix(string name)
        {
            if (name != "header" || pending == null) return;
            var once = pending;
            pending = null;
            Fired++;
            once();
        }
    }

    internal sealed partial class ElevationScenario
    {
        private bool LateTrial => request.Scenario == "s12-late-write";

        private IEnumerator LateRequests()
        {
            LateHeader.Install(harmony);
            try
            {
                // The flyer is captured airborne. A companion takes off after the header.
                yield return LateRequest("twoLate", second, 1.5f, 1);
                RequireSave("late companion lands", product.Land(second) && product.Land(flyer));
                yield return Frames(8);
                // Nobody flies at the header. The first flight begins after it.
                yield return LateRequest("lateFirst", flyer, 2.5f, 0);
            }
            finally { LateHeader.Remove(harmony); }

            // Nothing is held after a refusal: another flight starts at once.
            trial["independentTakeoff"] = product.TryTakeOff(second, 1.5f);
            yield return Frames(8);
            var airborne = Snapshot(second, 1.5f);
            trial["independent"] = airborne;
            RequireSave("immediate takeoff", trial["independentTakeoff"].Type == JTokenType.Null && (bool)airborne["ok"] &&
                product.OwnedCount == 2, airborne);
        }

        private IEnumerator LateRequest(string label, UnitEntityData target, float height, int owned)
        {
            yield return WaitFor("native save permission", 15, SaveAllowedNow);
            string dir = Game.Instance.SaveManager.SavePath;
            string[] existing = Directory.GetFiles(dir);
            int ordinal = SaveBoundary.Requests;
            var sample = new JObject { ["target"] = target.UniqueId, ["height"] = height, ["ownedBefore"] = product.OwnedCount,
                ["before"] = Snapshot(target, 0), ["fixture"] = SaveBoundary.LoadedHash };
            trial[label] = sample;
            RequireSave(label + " ready", product.OwnedCount == owned && (bool)sample["before"]["ok"], sample);
            int fired = LateHeader.Fired;
            SaveInfo slot = Game.Instance.SaveManager.CreateNewSave(SaveBoundary.ManualName);
            SaveBoundary.Arm(slot);
            LateHeader.Arm(() =>
            {
                sample["headerFrame"] = Time.frameCount;
                sample["ownedAtHeader"] = product.OwnedCount;
                sample["refusal"] = product.TryTakeOff(target, height);
                sample["ownedAfterTakeoff"] = product.OwnedCount;
            });
            bool finished = false;
            Game.Instance.SaveGame(slot, () => finished = true);
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 70 && !(finished && !LoadingProcess.Instance.IsLoadingInProcess))
                yield return null;
            bool settled = false;
            yield return SaveFolderSettled(dir, existing, 12, b => settled = b);
            var actual = SaveBoundary.Actual;
            var after = Snapshot(target, height);
            sample["after"] = after;
            sample["finished"] = finished;
            sample["settled"] = settled;
            sample["prepared"] = SaveBoundary.Prepared;
            sample["state"] = actual?.OperationState.ToString();
            sample["folder"] = actual?.FolderName;
            sample["files"] = new JArray(Array.ConvertAll(Directory.GetFiles(dir), Path.GetFileName));
            sample["message"] = product.PlayerMessage;
            evidence.WriteJson("trial-" + label + ".json", trial);
            // The game prepares its own SaveInfo for the request. Failure clears its folder.
            bool refused = LateHeader.Fired == fired + 1 && finished && settled && SaveBoundary.Prepared == ordinal + 1 &&
                actual != null && actual.Name == slot.Name && actual.OperationState == SaveInfo.StateType.None && actual.FolderName == null &&
                ((string)sample["message"] ?? "").StartsWith("Flight stopped that save", StringComparison.Ordinal) &&
                Directory.GetFiles(dir).Length == 1 && Evidence.Sha256(Path.Combine(dir, request.Save)) == SaveBoundary.LoadedHash;
            RequireSave(label + " refused", refused && sample["refusal"].Type == JTokenType.Null &&
                (int)sample["ownedAtHeader"] == owned && (int)sample["ownedAfterTakeoff"] == owned + 1 && (bool)after["ok"], sample);
            SaveBoundary.Verify();
            evidence.Shot("late-" + label);
        }
    }
}
