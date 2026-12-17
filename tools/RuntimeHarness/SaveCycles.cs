using System;
using System.Collections;
using System.IO;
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
            RequireSave("land B", product.Land(flyer));
            yield return Frames(6);
            yield return SaveOnce(0);
            yield return Revisit(b, 0);
            yield return Revisit(a, 2.5f);
            // Reopening B incremented its counter after its last full write.
            trial["archive"]["sha256"] = Evidence.Sha256(b);
            trial["archive"]["bytes"] = new FileInfo(b).Length;
            RequireSave("alternating slots", ((JArray)trial["cycles"]).Count == 8 &&
                SaveBoundary.Actual.FolderName == b && product.OwnedCount == 1 && product.AimOrdersCommitted == 0);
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
