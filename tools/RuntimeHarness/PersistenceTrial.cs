using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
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
            SaveBoundary.CheckLoad(path, original);
            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("first control", (bool)initial["ok"] && (bool)trial["companion"]["ok"] &&
                (product == null || product.AimOrdersCommitted == 0 && !product.AimCapturing && product.OwnedCount == (first == 0 ? 0 : PairTrial ? 2 : 1)), initial);
            yield return Frames(10);
            trial["idle"] = Snapshot(flyer, first);
            RequireSave("stable before input", (bool)trial["idle"]["ok"] && Unchanged(initial, (JObject)trial["idle"]));
            if (SaveBoundary.Slots) yield return CycleSlots(path);
            else
            {
                if (Cold) yield return LoadedPlay(first);
                else yield return PrepareWriter();
                if (SaveBoundary.Writer) yield return SaveOnce();
            }
            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("only the load counter changed", File.Exists(path) && Evidence.Sha256(path) == SaveBoundary.LoadedHash);
            int permitted = SaveBoundary.Maximum;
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
            var wings = flyer.Descriptor.ActivatableAbilities.Enumerable.Single(x => x.Blueprint.AssetGuid == DiagnoseWings[0][2]);
            trial["barSetup"] = EnsureWingsSlot(flyer, wings);
            yield return Frames(6);
            trial["takeoff"] = product.Command(flyer, "ascend");
            yield return Frames(8);
            if (SaveBoundary.Quick) yield return TravelRefusal();
            if (!OpenTrial) trial["climb"] = product.TrySetAltitude(flyer, 2.5f);
            yield return Seconds(.6f);
        }

        private IEnumerator SaveOnce(float? slotHeight = null)
        {
            float height = slotHeight ?? (Removal || request.Scenario == "s12-ground-write" ? 0 : OpenTrial ? .5f : 2.5f);
            int ordinal = SaveBoundary.Requests;
            string suffix = ordinal == 0 ? "" : "-" + ordinal;
            trial.Remove("callbackFrame");
            yield return WaitFor("native save permission", 15, SaveAllowedNow);
            string dir = Game.Instance.SaveManager.SavePath;
            string[] existing = Directory.GetFiles(dir);
            JObject before = Snapshot(flyer, height);
            trial["before"] = before;
            trial["other"] = Snapshot(second, PairTrial ? 1.5f : 0);
            evidence.WriteJson("trial-ready" + suffix + ".json", trial);
            RequireSave("legal before request", (bool)before["ok"] && (bool)trial["other"]["ok"], before);
            evidence.Shot("save-before" + suffix);
            SaveInfo slot = SaveBoundary.Automatic || SaveBoundary.Quick ? null :
                ordinal > 0 ? SaveBoundary.Actual : Game.Instance.SaveManager.CreateNewSave(SaveBoundary.ManualName);
            SaveBoundary.Arm(slot);
            trial["requestFrame"] = Time.frameCount;
            evidence.WriteJson("trial-request" + suffix + ".json", trial);
            int unloads = product?.AreaUnloadsHandled ?? 0;
            if (SaveBoundary.Automatic)
            {
                // Only the game's transition may choose and request the auto slot.
                var destination = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(OpenAreaCandidates[0][1]);
                if (destination?.Area == null || Game.Instance.CurrentlyLoadedArea == destination.Area) throw new InvalidOperationException();
                Game.Instance.LoadArea(destination, AutoSaveMode.BeforeExit);
            }
            else if (SaveBoundary.Quick) Game.Instance.MakeQuickSave();
            else Game.Instance.SaveGame(slot, () => trial["callbackFrame"] = Time.frameCount);
            int frames = 0;
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 70)
            {
                yield return null;
                frames++;
                if (SaveBoundary.Automatic && product.AreaUnloadsHandled > unloads)
                {
                    if (trial["unload"] == null) trial["unload"] = product.LastAreaUnload;
                }
                else if (Math.Abs(flyer.FlyHeight - height) > .001 || (flyer.Position - flyer.View.transform.position).magnitude > .05f ||
                    Math.Abs(flyer.Position.y - (float)before["y"]) > .05f)
                    trial["liveMismatch"] = Time.frameCount;
                var actual = SaveBoundary.Actual;
                if (actual != null && SaveBoundary.Prepared == ordinal + 1 && actual.OperationState == SaveInfo.StateType.None && File.Exists(actual.FolderName) &&
                    (slot == null || trial["callbackFrame"] != null) && !LoadingProcess.Instance.IsLoadingInProcess) break;
            }
            bool settled = false;
            yield return SaveFolderSettled(dir, existing, 12, b => settled = b);
            var after = Snapshot(flyer, SaveBoundary.Automatic ? 0 : height);
            trial["after"] = after;
            trial["frames"] = frames;
            trial["settled"] = settled;
            var other = Snapshot(second, PairTrial ? 1.5f : 0);
            if (PairTrial) RequireSave("independent party", (bool)other["ok"] && Unchanged((JObject)trial["other"], other)
                && Game.Instance.Player.Party.Any(a => a != flyer && a != second && a.FlyHeight == 0 && !product.OwnedAltitude(a).HasValue));
            if (SaveBoundary.Automatic)
            {
                RequireSave("transition released", product.AreaUnloadsHandled == unloads + 1 && product.OwnedCount == 0 &&
                    (string)after["area"] != (string)before["area"] && trial["liveMismatch"] == null && (bool)after["ok"], after);
                RequireSave("native automatic", SaveBoundary.Actual?.Type == SaveInfo.SaveType.Auto);
            }
            else RequireSave("live snapshot", trial["liveMismatch"] == null && (bool)after["ok"] && Unchanged(before, after), after);
            if (SaveBoundary.Quick) RequireSave("native quicksave", SaveBoundary.Actual?.Type == SaveInfo.SaveType.Quick);
            string[] files = Directory.GetFiles(dir).Except(ordinal == 0 ? existing : new[] { Path.Combine(dir, request.Save) }).ToArray();
            if (!settled || files.Length != 1 || files[0] != SaveBoundary.Actual?.FolderName || (slot != null && trial["callbackFrame"] == null) ||
                SaveBoundary.Actual.OperationState != SaveInfo.StateType.None) throw new IOException("Indeterminate save. No retry.");
            string path = files[0];
            byte[] bytes = File.ReadAllBytes(path);
            string error = ScenarioChecks.TrialArchiveProblem(bytes, json => (string)JObject.Parse(json)["Name"], SaveBoundary.Actual.Name);
            trial["archive"] = new JObject { ["file"] = Path.GetFileName(path), ["sha256"] = Evidence.Sha256(path),
                ["bytes"] = bytes.Length, ["problem"] = error, ["frame"] = Time.frameCount };
            RequireSave("settled archive", error == null, trial["archive"]);
            if (SaveBoundary.Slots)
            {
                SaveBoundary.RecordSlot();
                var payload = ScenarioChecks.ReadTrial(bytes);
                RequireSave(ordinal == 0 ? "create B" : "overwrite " + ordinal, payload.ContainsKey("kmflight.resume") == (height > 0));
                ((JArray)trial["cycles"]).Add(new JObject { ["write"] = ordinal, ["height"] = height, ["file"] = trial["archive"].DeepClone() });
            }
            evidence.Shot("save-after" + suffix);
            yield return Frames(5);
        }

        private IEnumerator LoadedPlay(float first)
        {
            Game.Instance.IsPaused = false;
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            if (first > 0) yield return WitnessIcon(true);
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
                yield return WitnessIcon(false);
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

        private IEnumerator WitnessIcon(bool lit)
        {
            // Observe the already saved native slot. No slot creation or
            // ability activation at any time in a reader.
            var toggle = flyer.Descriptor.ActivatableAbilities.Enumerable.Single(x => x.Blueprint.AssetGuid == DiagnoseWings[0][2]);
            yield return Frames(12);
            var icon = SlotState(WingsSlot(flyer, toggle));
            icon["pose"] = product.HoverPoseStatus(flyer);
            icon["selected"] = Game.Instance.UI.SelectionManager.SelectedUnits.Contains(flyer);
            trial[lit ? "lit" : "unlit"] = icon;
            RequireSave(lit ? "light on" : "light off", (bool)icon["found"] && (bool)icon["selected"] && (bool)icon["lit"] == lit
                && (bool)icon["activeMarkShown"] == lit && (!lit || ((string)icon["pose"]).StartsWith("posed ", StringComparison.Ordinal)), icon);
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
