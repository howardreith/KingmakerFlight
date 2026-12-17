using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Root;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private IEnumerator TravelRefusal()
        {
            var go = new UnitMoveTo(AisleWalk, .3f);
            flyer.Commands.Run(go);
            yield return WaitFor("genuine travel", 8, () => flyer.View.MovementAgent.IsReallyMoving && SaveAllowedNow());
            var info = Game.Instance.SaveManager.CreateNewSave("FLIGHT_S12_MOTION");
            SaveBoundary.Probe(info);
            var motion = new JObject { ["frame"] = Time.frameCount, ["position"] = NativeProbe.V(flyer.Position) };
            trial["motion"] = motion;
            evidence.WriteJson("trial-probe.json", trial);
            Game.Instance.SaveGame(info);
            motion["message"] = product.PlayerMessage;
            yield return WaitFor("finish flight", 10, () => go.IsFinished && !LoadingProcess.Instance.IsLoadingInProcess);
            yield return Frames(8);
            motion["end"] = Snapshot(flyer, .5f);
            SaveBoundary.Verify();
            RequireSave("travel refused", SaveBoundary.Probes == 1 && SaveBoundary.Prepared == 0 && SaveBoundary.Requests == 0 &&
                ((string)motion["message"] ?? "").Contains("land before saving") && (bool)motion["end"]["ok"] &&
                HorizontalDistance(flyer.Position, AisleWalk) <= .05f, motion);
            yield return TravelAfterLoad(AisleHome, .5f, "return");
            RequireSave("travel returned", (bool)trial["return"]["ok"]);
        }

        private IEnumerator CycleSlots(string a)
        {
            trial["cycles"] = new JArray();
            Game.Instance.IsPaused = false;
            RequireSave("land A", product.Land(flyer));
            yield return Frames(6);
            yield return SaveOnce(0);
            string b = SaveBoundary.Actual.FolderName;
            yield return Revisit(b, 0);
            yield return Revisit(a, 2.5f);
            yield return SaveOnce(2.5f);
            yield return Revisit(b, 2.5f);
            // Use the very same airborne B as the recovery point. Neither
            // transition may write. The next authorized save replaces B.
            yield return RefusedExit(b, false);
            yield return RefusedExit(b, true);
            RequireSave("land B", product.Land(flyer));
            yield return Frames(6);
            yield return SaveOnce(0);
            yield return Revisit(b, 0);
            yield return Revisit(a, 2.5f);
            // Reopening B incremented its counter after its last full write.
            trial["archive"]["sha256"] = Evidence.Sha256(b);
            trial["archive"]["bytes"] = new FileInfo(b).Length;
            RequireSave("alternating slots", ((JArray)trial["cycles"]).Count == 10 && SaveBoundary.ExitProbes == 2 &&
                SaveBoundary.Actual.FolderName == b && product.OwnedCount == 1 && product.AimOrdersCommitted == 0);
        }

        private IEnumerator RefusedExit(string path, bool pending)
        {
            string key = pending ? "pendingExit" : "movingExit";
            var destination = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(OpenAreaCandidates[0][1]);
            if (destination?.Area == null || Game.Instance.CurrentlyLoadedArea == destination.Area) throw new InvalidOperationException();
            string hash = Evidence.Sha256(path);
            var sample = new JObject { ["prior"] = hash, ["start"] = Snapshot(flyer, 2.5f) };
            trial[key] = sample;
            if (!pending)
            {
                // A real exploration command under the restored controller.
                flyer.Commands.Run(new UnitMoveTo(AisleWalk, .3f));
                yield return WaitFor("moving before autosave", 10, () => flyer.View.MovementAgent.IsReallyMoving && SaveAllowedNow());
            }
            else
            {
                MethodInfo placement = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
                harmony.Patch(placement, new HarmonyMethod(typeof(Obstruction).GetMethod(nameof(Obstruction.Prefix),
                    BindingFlags.Static | BindingFlags.NonPublic)), null);
                Obstruction.Arm(flyer.View);
            }

            try
            {
                if (pending) product.SetEnabled(false);
                sample["enabled"] = product.Active;
                sample["pending"] = product.PendingReleaseCount;
                sample["carrier"] = flyer.FlyHeight;
                sample["y"] = flyer.Position.y;
                sample["moving"] = flyer.View.MovementAgent.IsReallyMoving;
                sample["allowed"] = SaveAllowedNow();
                sample["frame"] = Time.frameCount;
                sample["obstructions"] = Obstruction.Thrown;
                bool expected = pending ? !product.Active && product.HostRunning && product.PendingReleaseCount == 1 &&
                    Obstruction.Thrown > 0 && flyer.FlyHeight == 0 && Mathf.Abs(flyer.Position.y - (float)sample["start"]["y"]) < .05f
                    : product.Active && flyer.View.MovementAgent.IsReallyMoving && product.PendingReleaseCount == 0;
                RequireSave(key + " armed", (bool)sample["start"]["ok"] && expected && SaveAllowedNow(), sample);
                SaveBoundary.ExpectExitRefusal();
                evidence.WriteJson("trial-" + key + ".json", sample);
                Game.Instance.LoadArea(destination, AutoSaveMode.BeforeExit);
                sample["message"] = product.PlayerMessage;
                sample["observed"] = SaveBoundary.ExitProbes;
                sample["prepared"] = SaveBoundary.Prepared;
            }
            finally
            {
                if (pending) Obstruction.Clear();
            }

            yield return WaitFor("transition finished", 180, () => Game.Instance.CurrentlyLoadedArea == destination.Area &&
                Game.Instance.Player?.MainCharacter.Value?.View != null && SaveAllowedNow() && !LoadingProcess.Instance.IsLoadingScreenActive);
            yield return Frames(8);
            SaveBoundary.Verify();
            sample["after"] = Evidence.Sha256(path);
            sample["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid;
            sample["endFrame"] = Time.frameCount;
            sample["remaining"] = product.OwnedCount;
            sample["ground"] = Snapshot(Game.Instance.Player.MainCharacter.Value, 0);
            RequireSave(key + " refused", (int)sample["observed"] == (pending ? 2 : 1) &&
                ((string)sample["message"] ?? "").Contains("could not autosave") &&
                (int)sample["prepared"] == 2 && SaveBoundary.Requests == 2 && SaveBoundary.Prepared == 2 &&
                hash == (string)sample["after"] && product.OwnedCount == 0 && (bool)sample["ground"]["ok"], sample);
            if (pending) product.SetEnabled(true);
            yield return Frames(8);
            RequireSave(key + " ready", product.Active && product.PendingReleaseCount == 0 && SaveAllowedNow());
            yield return Revisit(path, 2.5f);
            sample["reloaded"] = Snapshot(flyer, 2.5f);
            RequireSave(key + " recovery", (bool)sample["reloaded"]["ok"] && product.OwnedCount == 1);
        }

        private IEnumerator Revisit(string path, float height)
        {
            SaveBoundary.Verify();
            var before = ScenarioChecks.ReadTrial(File.ReadAllBytes(path));
            var previous = flyer;
            string id = previous.UniqueId;
            var slot = Game.Instance.SaveManager.LoadZipSave(path);
            Game.Instance.LoadGame(slot);
            yield return null;
            yield return WaitFor("next game state", 180, () => Game.Instance.Player?.MainCharacter.Value?.View != null &&
                !ReferenceEquals(Game.Instance.Player.MainCharacter.Value, previous) &&
                !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive &&
                Game.Instance.CurrentMode == GameModeType.Default);
            flyer = Game.Instance.Player.MainCharacter.Value;
            second = Game.Instance.Player.Party.First(x => x != flyer && x.View != null);
            JObject state = Snapshot(flyer, height);
            ((JArray)trial["cycles"]).Add(new JObject { ["read"] = Path.GetFileName(path), ["first"] = state });
            SaveBoundary.CheckLoad(path, before);
            yield return Frames(20);
            RequireSave("revisit", id == flyer.UniqueId && (bool)state["ok"] && Unchanged(state, Snapshot(flyer, height))
                && product.OwnedCount == (height > 0 ? 1 : 0) && !product.AimCapturing && product.AimOrdersCommitted == 0, state);
            Game.Instance.IsPaused = false;
        }
    }
}
