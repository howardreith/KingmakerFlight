using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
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
        private JObject trial;
        private UnitEntityData second;
        private bool Removal => request.Scenario == "s12-absent-write";
        private bool PairTrial => request.Scenario.StartsWith("s12-party-", StringComparison.Ordinal);
        private bool OpenTrial => request.Scenario.StartsWith("s12-open-", StringComparison.Ordinal);
        private bool Cold => !string.IsNullOrEmpty(request.Writer);

        private static bool NoFlight() => !AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "KingmakerFlight")
            && !Directory.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Mods", "KingmakerFlight"));

        private void RequireSave(string name, bool ok, JToken state = null)
        {
            Check("save: " + name, ok, state);
            if (!ok) throw new InvalidOperationException("Failed save check " + name);
        }

        private IEnumerator PersistenceTrial()
        {
            var process = System.Diagnostics.Process.GetCurrentProcess();
            trial = new JObject
            {
                ["writer"] = request.Writer, ["pid"] = process.Id, ["startUtc"] = process.StartTime.ToUniversalTime().ToString("o"),
                ["harness"] = Evidence.Sha256(typeof(HarnessMain).Assembly.Location), ["firstFrame"] = Time.frameCount
            };
            result["trial"] = trial;
            var stack = new JObject();
            result["modStack"] = stack;
            bool roster = ExpectedGraph(stack) != null;
            if (Removal)
            {
                result["product"] = new JObject { ["absent"] = NoFlight() };
                RequireSave("product absent", NoFlight());
            }
            else
            {
                product = ProductAccess.Find();
                result["product"] = new JObject { ["assemblySha256"] = Evidence.Sha256(product.Assembly.Location),
                    ["active"] = product.Active, ["pilot"] = product.PilotEnabled, ["destinations"] = product.DestinationControls,
                    ["override"] = product.AllowUnsourcedFlight };
                roster &= product.Active && product.CarrierHookReady && !product.AllowUnsourcedFlight &&
                    !product.PilotEnabled && !product.DestinationControls;
            }

            RequireSave("roster and process", roster, stack);
            SaveBoundary.Verify();
            string path = Path.Combine(Game.Instance.SaveManager.SavePath, request.Save);
            trial["inputSha256"] = Evidence.Sha256(path);
            RequireSave("immutable input", request.Save == (Cold ? "Manual_1_FLIGHT_TRANSFER.zks" : "Manual_1_FLIGHT_FIXTURE.zks"));
            var original = ScenarioChecks.ReadTrial(File.ReadAllBytes(path));
            SaveInfo save = Game.Instance.SaveManager.LoadZipSave(path);
            if (save == null) throw new InvalidDataException();
            trial["loadFrame"] = Time.frameCount;
            UnityEngine.Object.FindObjectOfType<MainMenu>().LoadGame(save);
            yield return WaitFor("first control", 300, () => Game.Instance.Player?.MainCharacter.Value?.View != null &&
                LoadingProcess.Instance != null && !LoadingProcess.Instance.IsLoadingInProcess &&
                !LoadingProcess.Instance.IsLoadingScreenActive && Game.Instance.CurrentMode == GameModeType.Default);

            var party = Game.Instance.Player.Party;
            flyer = Game.Instance.Player.MainCharacter.Value;
            second = party.First(a => a != flyer && a.View != null);
            float first = Cold && !Removal && request.Scenario != "s12-return-read" && request.Scenario != "s12-ground-read"
                ? (OpenTrial ? .5f : 2.5f) : 0;
            var initial = Snapshot(flyer, first);
            trial["first"] = initial;
            trial["companion"] = Snapshot(second, PairTrial && Cold ? 1.5f : 0);
            evidence.WriteJson("trial-first.json", trial);
            SaveBoundary.Loaded(original);
            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("first control", (bool)initial["ok"] && (bool)trial["companion"]["ok"] &&
                (product == null || product.AimOrdersCommitted == 0 && !product.AimCapturing && product.OwnedCount == (first == 0 ? 0 : PairTrial ? 2 : 1)), initial);
            yield return Frames(10);
            trial["idle"] = Snapshot(flyer, first);
            RequireSave("stable before input", (bool)trial["idle"]["ok"] && Unchanged(initial, (JObject)trial["idle"]));
            if (Cold) yield return LoadedPlay(first);
            else yield return PrepareWriter();
            if (SaveBoundary.Writer) yield return SaveOnce();
            RequireSave("only the load counter changed", File.Exists(path) && Evidence.Sha256(path) == SaveBoundary.LoadedHash);
            int permitted = SaveBoundary.Writer ? 1 : 0;
            trial["requests"] = SaveBoundary.Requests;
            trial["prepared"] = SaveBoundary.Prepared;
            trial["denied"] = SaveBoundary.Denied;
            RequireSave("bounded operations", SaveBoundary.Requests == permitted && SaveBoundary.Prepared == permitted &&
                SaveBoundary.Denied == 0 && (!Removal || NoFlight()));
        }

        private JObject Snapshot(UnitEntityData a, float height)
        {
            Vector3 p = a.Position, v = a.View.transform.position;
            bool floor = Beneath(p, p.y - height, out var hit);
            float? owned = product?.OwnedAltitude(a);
            string source = product?.SourcedFlightOf(a);
            string active = product?.ActiveFlightSource(a);
            bool ownership = height == 0 ? !owned.HasValue && source == null :
                owned.HasValue && Mathf.Abs(owned.Value - height) <= .001f && !string.IsNullOrEmpty(source) &&
                active == "BuffWingsDraconicRed" && source.StartsWith(active, StringComparison.Ordinal);
            bool ok = ownership && floor && Mathf.Abs(p.y - hit.point.y - height) <= .05f && (p - v).magnitude <= .05f &&
                Mathf.Abs(a.FlyHeight - height) < .001f && !a.View.MovementAgent.IsReallyMoving;
            return new JObject
            {
                ["unit"] = a.UniqueId, ["frame"] = Time.frameCount, ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid,
                ["x"] = p.x, ["y"] = p.y, ["z"] = p.z, ["view"] = NativeProbe.V(v), ["carrier"] = a.FlyHeight,
                ["support"] = floor ? (float?)hit.point.y : null, ["scene"] = hit.collider?.gameObject.scene.name,
                ["surface"] = hit.collider?.gameObject.name, ["active"] = active, ["source"] = source,
                ["owned"] = owned, ["serial"] = product?.FlightSerialOf(a), ["orders"] = product?.AimOrdersCommitted,
                ["checks"] = product == null ? null : new JArray(product.PilotCheckCounts),
                ["pose"] = product?.HoverPoseStatus(a), ["hint"] = product?.WingsHint(a), ["ok"] = ok
            };
        }

        private static bool Unchanged(JObject a, JObject b) =>
            new[] { "unit", "carrier", "owned", "serial", "source", "active", "orders", "checks", "scene", "surface", "area" }
                .All(k => JToken.DeepEquals(a[k], b[k])) &&
            new[] { "x", "y", "z" }.All(k => Math.Abs((double)a[k] - (double)b[k]) <= .001);

        private IEnumerator PrepareWriter()
        {
            if (request.Scenario == "s12-ground-write") yield break;
            if (OpenTrial)
            {
                yield return EnterOpenArea(flyer, second, false);
                if (!openSpot.HasValue) throw new InvalidOperationException("No outdoor footprint.");
            }
            else
            {
                var site = new JObject();
                yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "TR2"), site);
                if (!(bool)site["loaded"]) throw new InvalidOperationException("Missing throne room.");
            }
            if (PairTrial)
            {
                yield return WorldStart(second, AisleGoal, "companion");
                trial["secondTakeoff"] = product.TryTakeOff(second, 1.5f);
            }
            yield return WorldStart(flyer, OpenTrial ? openSpot.Value : AisleHome, "save");
            trial["takeoff"] = product.Command(flyer, "ascend");
            yield return Frames(8);
            if (!OpenTrial) trial["climb"] = product.TrySetAltitude(flyer, 2.5f);
            yield return Seconds(.6f);
        }

        private IEnumerator SaveOnce()
        {
            float height = Removal || request.Scenario == "s12-ground-write" ? 0 : OpenTrial ? .5f : 2.5f;
            yield return WaitFor("native save permission", 15, SaveAllowedNow);
            string dir = Game.Instance.SaveManager.SavePath;
            string[] existing = Directory.GetFiles(dir);
            JObject before = Snapshot(flyer, height);
            trial["before"] = before;
            trial["other"] = Snapshot(second, PairTrial ? 1.5f : 0);
            evidence.WriteJson("trial-ready.json", trial);
            RequireSave("legal before request", (bool)before["ok"] && (bool)trial["other"]["ok"], before);
            evidence.Shot("save-before");
            SaveInfo slot = Game.Instance.SaveManager.CreateNewSave(SaveBoundary.Name);
            SaveBoundary.Arm(slot);
            trial["requestFrame"] = Time.frameCount;
            evidence.WriteJson("trial-request.json", trial);
            Game.Instance.SaveGame(slot, () => trial["callbackFrame"] = Time.frameCount);
            int frames = 0;
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 70)
            {
                yield return null;
                frames++;
                if (Math.Abs(flyer.FlyHeight - height) > .001 || (flyer.Position - flyer.View.transform.position).magnitude > .05f ||
                    Math.Abs(flyer.Position.y - (float)before["y"]) > .05f)
                    trial["liveMismatch"] = Time.frameCount;
                var actual = SaveBoundary.Actual;
                if (actual != null && actual.OperationState == SaveInfo.StateType.None && File.Exists(actual.FolderName) &&
                    trial["callbackFrame"] != null && !LoadingProcess.Instance.IsLoadingInProcess) break;
            }
            bool settled = false;
            yield return SaveFolderSettled(dir, existing, 12, b => settled = b);
            var after = Snapshot(flyer, height);
            trial["after"] = after;
            trial["frames"] = frames;
            trial["settled"] = settled;
            var other = Snapshot(second, PairTrial ? 1.5f : 0);
            if (PairTrial) RequireSave("independent party", (bool)other["ok"] && Unchanged((JObject)trial["other"], other)
                && Game.Instance.Player.Party.Any(a => a != flyer && a != second && a.FlyHeight == 0 && !product.OwnedAltitude(a).HasValue));
            RequireSave("live snapshot", trial["liveMismatch"] == null && (bool)after["ok"] && Unchanged(before, after), after);
            string[] files = Directory.GetFiles(dir).Except(existing).ToArray();
            if (!settled || files.Length != 1 || files[0] != SaveBoundary.Actual?.FolderName || trial["callbackFrame"] == null ||
                SaveBoundary.Actual.OperationState != SaveInfo.StateType.None) throw new IOException("Indeterminate save. No retry.");
            string path = files[0];
            byte[] bytes = File.ReadAllBytes(path);
            string error = ScenarioChecks.TrialArchiveProblem(bytes, json => (string)JObject.Parse(json)["Name"], SaveBoundary.Name);
            trial["archive"] = new JObject { ["file"] = Path.GetFileName(path), ["sha256"] = Evidence.Sha256(path),
                ["bytes"] = bytes.Length, ["problem"] = error, ["frame"] = Time.frameCount };
            RequireSave("settled archive", error == null, trial["archive"]);
            evidence.Shot("save-after");
            yield return Frames(5);
        }

        private IEnumerator LoadedPlay(float first)
        {
            Game.Instance.IsPaused = false;
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            if (first > 0)
            {
                if (PairTrial)
                {
                    Select(second);
                    yield return Frames(4);
                    Select(flyer);
                }
                trial["heightChange"] = product.TrySetAltitude(flyer, OpenTrial ? 1.5f : .5f);
                yield return Frames(8);
                float moveHeight = OpenTrial ? 1.5f : .5f;
                Vector3 goal = OpenTrial ? flyer.Position + Vector3.forward * 2 : AisleGoal;
                yield return TravelAfterLoad(goal, moveHeight, "airMove");
                RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
                trial["land"] = product.Command(flyer, "land");
                yield return Frames(6);
                trial["landed"] = Snapshot(flyer, 0);
                RequireSave("controlled landing", (bool)trial["landed"]["ok"]);
                if (PairTrial)
                {
                    var state = Snapshot(second, 1.5f);
                    Select(second);
                    string refusal = product.Command(second, "land");
                    yield return Frames(8);
                    RequireSave("independent party", (bool)state["ok"] && refusal == null && (bool)Snapshot(second, 0)["ok"]);
                }
            }
            Vector3 to = Removal ? AisleWalk : request.Scenario == "s12-return-read" ? AisleHome :
                flyer.Position + Vector3.forward * (OpenTrial ? 2 : -1.6f);
            yield return TravelAfterLoad(to, 0, "walk");
            RequireSave("walk away", (bool)trial["walk"]["ok"]);
            evidence.Shot("cold-walk");
            yield return Frames(6);
        }

        private IEnumerator TravelAfterLoad(Vector3 target, float height, string label)
        {
            var a = flyer;
            Vector3 origin = a.Position;
            target.y = origin.y - height;
            var order = new UnitMoveTo(target, .3f);
            a.Commands.Run(order);
            float start = Time.realtimeSinceStartup;
            while (!order.IsFinished && Time.realtimeSinceStartup - start < 20f) yield return null;
            yield return Frames(8);
            var state = Snapshot(a, height);
            state["target"] = NativeProbe.V(target);
            state["distance"] = HorizontalDistance(origin, a.Position);
            state["endError"] = HorizontalDistance(a.Position, target);
            state["finished"] = order.IsFinished;
            state["ok"] = (bool)state["ok"] && order.IsFinished && (float)state["distance"] > 1 && (float)state["endError"] <= .05f;
            trial[label] = state;
        }

        private IEnumerator TrialCleanup(JObject record)
        {
            if (product != null && Game.Instance.Player != null)
                foreach (var u in Game.Instance.Player.Party.ToArray())
                    if (product.OwnedAltitude(u).HasValue) product.Land(u);
            yield return Frames(6);
            record["grounded"] = flyer?.View != null && (bool)Snapshot(flyer, 0)["ok"] &&
                (Removal ? NoFlight() : product != null && product.OwnedCount == 0 && product.PendingReleaseCount == 0);
        }
    }
}
