using System;
using System.Collections;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private JObject trial;
        private UnitEntityData second;
        private bool Removal => request.Scenario == "s12-absent-write" || request.Scenario == "s13-air-absent-write";
        // The Fly trial's writer and reader are a pair trial: the companion on Wings, the Wizard the grounded third.
        private bool PairTrial => request.Scenario.StartsWith("s12-party-", StringComparison.Ordinal) || request.Scenario == "s13-air-write" || request.Scenario == "s13-air-read" || request.Scenario == "s13-air-practice";
        private bool OpenTrial => request.Scenario.StartsWith("s12-open-", StringComparison.Ordinal);
        private bool HoverTrial => request.Scenario == "s15-hover-write" || request.Scenario == "s15-hover-read";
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
            // FINAL r2c (20261231T103324Z, 103524Z): the walking save holds a party of the flyer alone (the companion stayed outside
            // the party after the tavern visit), so its reader may find no companion.
            second = (PairTrial || MassSave) && Cold
                ? party.Single(a => a != flyer && product.OwnedAltitude(a).HasValue)
                : request.Scenario == "s20-save-walk-read" ? party.FirstOrDefault(a => a != flyer && a.View != null)
                : party.First(a => a != flyer && a.View != null);
            float first = Cold && !Removal && request.Scenario != "s12-return-read" && request.Scenario != "s12-ground-read" && request.Scenario != "s13-air-return-read"
                ? (OpenTrial ? .5f : HoverTrial ? 1.37f : 2.5f) : 0;
            if (MassSave && Cold) first = SingleMassReader ? 0f : 1.5f;
            // S17-2: a reader expects the height as loaded; the transfer rules compare its bits with the writer's saved height.
            if (S17Save && Cold) first = product.OwnedAltitude(flyer) ?? 0f;
            var initial = Snapshot(flyer, first);
            trial["first"] = initial;
            if (second != null) trial["companion"] = Snapshot(second, Cold && MassSave ? 3.5f : PairTrial && Cold ? 1.5f : 0);
            if ((PairTrial || FlyTrial) && Cold)
            {
                var grounded = party.Single(u => u != flyer && u != second && u.View != null);
                trial["third"] = Snapshot(grounded, 0);
                RequireSave("cold grounded companion", (bool)trial["third"]["ok"] && product?.ActiveFlightSource(grounded) == null, trial["third"]);
            }
            evidence.WriteJson("trial-first.json", trial);
            SaveBoundary.CheckLoad(path, original);
            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("first control", (bool)initial["ok"] && (second == null || (bool)trial["companion"]["ok"]) &&
                (product == null || product.AimOrdersCommitted == 0 && !product.AimCapturing &&
                    product.OwnedCount == (Cold && MassSave ? (SingleMassReader ? 1 : 2) : first == 0 ? 0 : PairTrial ? 2 : 1)), initial);
            yield return Frames(10);
            trial["idle"] = Snapshot(flyer, first);
            RequireSave("stable before input", (bool)trial["idle"]["ok"] && Unchanged(initial, (JObject)trial["idle"]));
            // A cold Fly reader: what its input archive holds (the writer's save, byte-identical to the writer's archive by the
            // transfer rules) and the same facts live right after the load (Codex R1-F3 of stage D).
            if (Cold && FlyTrial) RecordFlyState("inputState", "loadedAt", File.ReadAllBytes(path));
            if (MassSave) yield return SharedSavePlay(path);
            else if (request.Scenario == "s12-practice") yield return ColdPractice();
            else if (request.Scenario == "s13-air-practice") yield return FlyPractice();
            else if (SaveBoundary.Slots) yield return CycleSlots(path);
            else
            {
                if (Cold && S17Save) yield return S17Kind == "walk" ? S20WalkAfterLoad() : S17AfterLoad(first);
                else if (S17Save) yield return S17PrepareWriter();
                else if (Cold && HoverTrial) yield return HoverAfterLoad();
                else if (Cold) yield return FlyTrial ? FlyLoadedPlay(first) : LoadedPlay(first);
                else yield return FlyTrial ? FlyPrepareWriter() : PrepareWriter();
                if (RetryTrial) yield return DescentProbe();
                if (LateTrial) yield return LateRequests();
                if (SaveBoundary.Writer) yield return SaveOnce(HoverTrial ? (float?)1.37f : S17Save ? s17Height : null);
                if (LateTrial) yield return LateUnload();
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
            // The flight's own source: the Wings, or for the Fly trial's main character its spell's effect.
            string expected = MassSave ? (WithCallOfTheWild ? "FlyBuff" : "KingmakerFlightMassFlyBuff")
                : FlyTrial && ReferenceEquals(a, flyer) ? FlyBuffName : "BuffWingsDraconicRed";
            bool ownership = height == 0 ? !owned.HasValue && source == null :
                owned.HasValue && Mathf.Abs(owned.Value - height) <= .001f && !string.IsNullOrEmpty(source) &&
                active == expected && source.StartsWith(active, StringComparison.Ordinal);
            bool ok = ownership && floor && Mathf.Abs(p.y - hit.point.y - height) <= .05f && (p - v).magnitude <= .05f &&
                Mathf.Abs(a.FlyHeight - height) < .001f && !a.View.MovementAgent.IsReallyMoving;
            // Sprint 20 (B4): a walking save's subject is grounded and moving; everything else of `ok` holds.
            bool walking = height == 0 && ownership && floor && Mathf.Abs(p.y - hit.point.y) <= .05f && (p - v).magnitude <= .05f &&
                Mathf.Abs(a.FlyHeight) < .001f && a.View.MovementAgent.IsReallyMoving;
            return new JObject
            {
                ["unit"] = a.UniqueId, ["frame"] = Time.frameCount, ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid,
                ["x"] = p.x, ["y"] = p.y, ["z"] = p.z, ["view"] = NativeProbe.V(v), ["carrier"] = a.FlyHeight,
                ["support"] = floor ? (float?)hit.point.y : null, ["scene"] = hit.collider?.gameObject.scene.name,
                ["surface"] = hit.collider?.gameObject.name, ["active"] = active, ["source"] = source,
                ["mass"] = MassSave ? SharedBinding(a) : null,
                ["heightBits"] = owned.HasValue ? (int?)BitConverter.ToInt32(BitConverter.GetBytes(owned.Value), 0) : null,
                ["owned"] = owned, ["serial"] = product?.FlightSerialOf(a), ["orders"] = product?.AimOrdersCommitted,
                ["checks"] = product == null ? null : new JArray(product.PilotCheckCounts),
                ["pose"] = product?.HoverPoseStatus(a), ["hint"] = product?.WingsHint(a), ["ok"] = ok,
                ["moving"] = a.View.MovementAgent.IsReallyMoving, ["groundedWalking"] = walking
            };
        }

        private static bool Unchanged(JObject a, JObject b) =>
            new[] { "unit", "carrier", "owned", "serial", "source", "active", "orders", "checks", "scene", "surface", "area" }
                .All(k => JToken.DeepEquals(a[k], b[k])) &&
            new[] { "x", "y", "z" }.All(k => Math.Abs((double)a[k] - (double)b[k]) <= .001);

        private IEnumerator PrepareWriter()
        {
            if (request.Scenario == "s12-ground-write")
            {
                // Match the route walked by the removal reader, without
                // granting Wings or ever flying this character.
                TrialUnpause();
                flyer.Position = AisleHome;
                yield return Seconds(.8f);
                RequireSave("never flown", product.ActiveFlightSource(flyer) == null && product.OwnedCount == 0);
                yield break;
            }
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
                // The fast-start seed contains two party members. Recruit a
                // third native character only in this disposable writer.
                var pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None)
                    .First(x => IsMeleePregen(x) && Game.Instance.Player.Party.All(member => member.Blueprint != x));
                Vector3 beside = ObstacleAnalyzer.GetNearestNode(flyer.Position + Vector3.right * 2.5f).clampedPosition;
                var npc = Game.Instance.EntityCreator.SpawnUnit(pregen, beside, flyer.View.transform.rotation,
                    Game.Instance.State.LoadedAreaState.MainState);
                var control = Game.Instance.EntityCreator.RecruitNPC(npc, pregen);
                control.GroupId = "<directly-controllable-unit>";
                control.UpdateGroup();
                TrialUnpause();
                yield return Seconds(2f);
                RequireSave("recruited control", Game.Instance.Player.Party.Contains(control) && control.View != null);
                yield return WorldStart(second, AisleGoal + new Vector3(-.625f, 0, .375f), "companion");
                trial["secondTakeoff"] = product.TryTakeOff(second, 1.5f);
            }
            else if (LateTrial) yield return WorldStart(second, AisleGoal + new Vector3(-.625f, 0, .375f), "companion");
            yield return WorldStart(flyer, OpenTrial ? openSpot.Value : AisleHome, "save");
            var wings = flyer.Descriptor.ActivatableAbilities.Enumerable.Single(x => x.Blueprint.AssetGuid == DiagnoseWings[0][2]);
            trial["barSetup"] = EnsureWingsSlot(flyer, wings);
            yield return Frames(6);
            var launch = Outcome(flyer, "ascend", trial, "takeoff");
            yield return WaitFor("stable takeoff", 12, () => product.AimLegCount == 0 && ReachedStep(flyer, .5f));
            RequireSave("sourced takeoff", launch != null && launch.Accepted && launch.SpentSeconds == 0 && product.SourcedFlightOf(flyer) != null, trial["takeoff"]);
            yield return Frames(8);
            if (SaveBoundary.Quick) yield return TravelRefusal();
            if (HoverTrial)
            {
                StartInjector();
                var cursor = new DestinationSample();
                AimInjector.Destination = cursor;
                yield return HoverOrder(cursor, 1.37f, "fraction");
                cursor.Ui = true;
            }
            else if (!OpenTrial) trial["climb"] = product.TrySetAltitude(flyer, 2.5f);
            yield return Seconds(.6f);
        }

        private IEnumerator SaveOnce(float? slotHeight = null)
        {
            float height = slotHeight ?? (Removal || RetryTrial || request.Scenario == "s12-ground-write" ? 0 : OpenTrial ? .5f : 2.5f);
            int ordinal = SaveBoundary.Requests;
            string suffix = ordinal == 0 ? "" : "-" + ordinal;
            trial.Remove("callbackFrame");
            yield return WaitFor("native save permission", 15, SaveAllowedNow);
            string dir = Game.Instance.SaveManager.SavePath;
            string[] existing = Directory.GetFiles(dir);
            JObject before = Snapshot(flyer, height);
            trial["before"] = before;
            trial["other"] = Snapshot(second, MassSave ? 3.5f : PairTrial || LateTrial ? 1.5f : 0);
            if (PairTrial || FlyTrial)
            {
                var control = Game.Instance.Player.Party.Single(u => u != flyer && u != second);
                trial["third"] = Snapshot(control, 0);
                RequireSave("grounded companion", (bool)trial["third"]["ok"] && product?.ActiveFlightSource(control) == null, trial["third"]);
            }
            evidence.WriteJson("trial-ready" + suffix + ".json", trial);
            // Sprint 20 (B4): the walking save is requested while its subject walks on the ground with nobody airborne (Flight then
            // leaves the save to the game); every other save keeps the at-rest rule.
            bool legal = WalkingSave ? (bool)before["groundedWalking"] && product.OwnedCount == 0 : (bool)before["ok"];
            // FINAL r2 (20261231T082932Z, 083026Z, the walking save's first runs): the companion takes no part in the walk and stays
            // where the visit left it, its view elsewhere than its unit, so the at-rest snapshot failed. The walking save needs
            // nobody airborne: the companion grounded and not held by Flight.
            bool otherReady = WalkingSave
                ? !Game.Instance.Player.Party.Contains(second) || trial["other"]["owned"].Type == JTokenType.Null && (float)trial["other"]["carrier"] == 0f
                : (bool)trial["other"]["ok"];
            RequireSave("legal before request", legal && otherReady, before);
            evidence.Shot("save-before" + suffix);
            SaveInfo slot = SaveBoundary.Automatic || SaveBoundary.Quick ? null :
                ordinal > 0 && !LateTrial ? SaveBoundary.Actual : Game.Instance.SaveManager.CreateNewSave(SaveBoundary.ManualName);
            // A Fly writer: the live facts the archive must hold (Codex R1-F3 of stage D), read just before the request.
            if (FlyTrial)
            {
                trial["liveAtSave"] = SavedFlightState.Live(flyer, FlyBuffGuid, FlyAbilityGuid);
                // What the save must leave untouched, just before the request (Codex R1-F3 of stage D, round 4).
                trial["unrelatedAtSave"] = UnrelatedState();
            }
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
                else if (WalkingSave)
                {
                    // The walk goes on: no one may take off before the archive is settled (custody), recorded.
                    if (product.OwnedCount != 0 || Math.Abs(flyer.FlyHeight) > .001) trial["airborneDuringSave"] = Time.frameCount;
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
            var other = Snapshot(second, MassSave ? 3.5f : PairTrial || LateTrial ? 1.5f : 0);
            if (LateTrial || MassSave)
            {
                trial["afterOther"] = other;
                RequireSave("independent party", (bool)other["ok"] && Unchanged((JObject)trial["other"], other), other);
            }
            if (PairTrial)
            {
                var control = Snapshot(Game.Instance.Player.Party.Single(u => u != flyer && u != second), 0);
                trial["afterOther"] = other;
                trial["afterThird"] = control;
                RequireSave("independent party", (bool)other["ok"] && Unchanged((JObject)trial["other"], other)
                    && (bool)control["ok"] && Unchanged((JObject)trial["third"], control), other);
            }
            if (SaveBoundary.Automatic)
            {
                RequireSave("transition released", product.AreaUnloadsHandled == unloads + 1 && product.OwnedCount == 0 &&
                    (string)after["area"] != (string)before["area"] && trial["liveMismatch"] == null && (bool)after["ok"], after);
                RequireSave("native automatic", SaveBoundary.Actual?.Type == SaveInfo.SaveType.Auto);
            }
            else if (WalkingSave)
                RequireSave("live snapshot", trial["airborneDuringSave"] == null && after["owned"].Type == JTokenType.Null && product.OwnedCount == 0
                    && (string)after["unit"] == (string)before["unit"] && (string)after["area"] == (string)before["area"], after);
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
            // Sprint 20 (B4): with nobody airborne Flight writes no record of its own into the save.
            if (WalkingSave) RequireSave("no Flight record with nobody airborne", !ScenarioChecks.ReadTrial(bytes).ContainsKey("kmflight.resume"), trial["archive"]);
            if (MassSave) RecordSharedReferences(bytes, "before", "other");
            if (FlyTrial) RecordFlyState("savedState", null, bytes);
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
            TrialUnpause();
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
                float moveHeight = OpenTrial ? 1.5f : .5f;
                string refusal = product.TrySetAltitude(flyer, moveHeight);
                trial["heightChange"] = refusal;
                yield return Frames(8);
                var ready = Snapshot(flyer, moveHeight);
                trial["beforeTravel"] = ready;
                RequireSave("height accepted and settled", refusal == null && (bool)ready["ok"] &&
                    (long)ready["serial"] == (long)trial["first"]["serial"] && ReachedStep(flyer, moveHeight) &&
                    Math.Abs((float)ready["x"] - (float)trial["first"]["x"]) < .001f &&
                    Math.Abs((float)ready["z"] - (float)trial["first"]["z"]) < .001f, ready);
                Vector3 goal = OpenTrial ? flyer.Position + Vector3.forward * 2 : AisleGoal;
                if (PairTrial) goal += new Vector3(.4f, 0, -.4f);
                yield return TravelAfterLoad(goal, moveHeight, "airMove");
                RequireSave("resumed control", (bool)trial["airMove"]["ok"]);
                var landing = Outcome(flyer, "land", trial, "land");
                yield return Frames(6);
                // FINAL r2 (20261231T090812Z, 091010Z): the landing takes about 0.75 s now (immediate when this passed in S12); it
                // is awaited for at most 3 s more (the conditions are unchanged).
                yield return Until(3f, () => LandedState(flyer));
                trial["landed"] = Snapshot(flyer, 0);
                RequireSave("controlled landing", landing != null && landing.Accepted && landing.SpentSeconds == 0 && (bool)trial["landed"]["ok"], trial["land"]);
                yield return WitnessIcon(false);
                if (PairTrial)
                {
                    var state = Snapshot(second, 1.5f);
                    Select(second);
                    var otherLanding = Outcome(second, "land", trial, "otherLanding");
                    yield return Frames(8);
                    trial["alone"] = state;
                    trial["otherLanded"] = Snapshot(second, 0);
                    RequireSave("independent party", (bool)state["ok"] && Unchanged((JObject)trial["companion"], state)
                        && otherLanding != null && otherLanding.Accepted && otherLanding.SpentSeconds == 0 &&
                        (bool)trial["otherLanded"]["ok"] && product.OwnedCount == 0, state);
                }
            }
            Vector3 to = Removal || request.Scenario == "s12-ground-read" ? AisleWalk : request.Scenario == "s12-return-read" ? AisleHome :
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

        private IEnumerator TravelAfterLoad(Vector3 target, float height, string label, DestinationSample cursor = null)
        {
            var a = flyer;
            Vector3 origin = a.Position;
            target.y = origin.y - height;
            var order = new UnitMoveTo(target, .3f);
            bool crossing = label == "airMove" && !OpenTrial;
            var samples = new JArray();
            float peak = 0, corrected = 0, offset = 0, floor = origin.y - height;
            int near = 0, frame = Time.frameCount;
            bool continuous = true;
            var view = a.View;
            long flight = crossing ? product.FlightSerialOf(a) : -1;
            // FINAL r2 (20261231T085458Z, 085714Z, 091238Z): the absent trials run with Flight removed (no product); this read,
            // added on 21 December after their last passing runs, threw there.
            int committed = product?.AimOrdersCommitted ?? 0;
            if (cursor == null) a.Commands.Run(order);
            else
            {
                cursor.X += 90;
                cursor.Ground = target;
                yield return Frames(3);
                Game.Instance.ClickEventsController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler>()
                    .OnClick(null, target, 0, false, false);
                frame = Time.frameCount;
            }
            bool Finished() => cursor == null ? order.IsFinished
                : product.AimOrdersCommitted == committed + 1 && !product.AimCommitPending && product.AimLegCount == 0;
            float start = Time.realtimeSinceStartup;
            int settled = 0;
            while (Time.realtimeSinceStartup - start < 20f && settled < 8)
            {
                yield return null;
                if (Finished()) settled++;
                if (!crossing) continue;
                Vector3 p = a.Position;
                continuous &= Time.frameCount == frame + 1 && ReferenceEquals(a.View, view) &&
                    product.FlightSerialOf(a) == flight && Near(product.OwnedAltitude(a) ?? -1f, height) &&
                    Near(a.FlyHeight, height) && (a.View.transform.position - p).magnitude < .005f;
                frame = Time.frameCount;
                if (!Beneath(p, floor, out RaycastHit contact) || !Physics.SphereCast(contact.point + Vector3.up * .65f,
                    .4f, Vector3.down, out RaycastHit rim, 1f, NativeProbe.GroundMask))
                {
                    continuous = false;
                    continue;
                }

                floor = contact.point.y;
                float extra = Mathf.Max(0f, .25f - rim.distance);
                float error = p.y - floor - height;
                peak = Mathf.Max(peak, Mathf.Abs(error), Mathf.Abs(a.View.transform.position.y - floor - height));
                corrected = Mathf.Max(corrected, Mathf.Abs(error - extra));
                float x = p.x - AisleUnder.x, z = p.z - AisleUnder.z;
                offset = Mathf.Max(offset, Mathf.Abs(p.x - AisleHome.x), AisleHome.z - p.z, p.z - AisleGoal.z);
                if (x * x + z * z <= a.Corpulence * a.Corpulence)
                {
                    near++;
                    if (near == 1) evidence.Shot("cold-under");
                }
                samples.Add(new JObject { ["frame"] = frame, ["entity"] = NativeProbe.V(p),
                    ["view"] = NativeProbe.V(a.View.transform.position), ["floor"] = floor, ["sphere"] = floor + extra,
                    ["carrier"] = a.FlyHeight, ["bodyTop"] = p.y + Mathf.Max(2f * a.Corpulence, 1.8f * a.View.GetSizeScale()),
                    ["error"] = error, ["support"] = contact.collider.name, ["scene"] = contact.collider.gameObject.scene.name });
            }
            if (crossing)
            {
                var passage = new JObject { ["peak"] = peak, ["corrected"] = corrected, ["offset"] = offset,
                    ["nearLight"] = near, ["continuous"] = continuous, ["radius"] = a.Corpulence,
                    ["under"] = NativeProbe.V(AisleUnder), ["samples"] = samples };
                trial["passage"] = passage;
                RequireSave("under chandelier", settled == 8 && ScenarioChecks.ColdPassage(samples.Count, near,
                    peak, corrected, offset, continuous), passage);
            }
            var state = Snapshot(a, height);
            state["target"] = NativeProbe.V(target);
            state["distance"] = HorizontalDistance(origin, a.Position);
            state["endError"] = HorizontalDistance(a.Position, target);
            state["finished"] = Finished();
            if (cursor != null) state["ordersSinceClick"] = product.AimOrdersCommitted - committed;
            state["ok"] = (bool)state["ok"] && Finished() && (float)state["distance"] > 1 && (float)state["endError"] <= .05f;
            trial[label] = state;
        }

        // Optional hands-on reader. It has no save permission. The camera
        // and labels are the only setup after observing the actual load.
        private IEnumerator ColdPractice()
        {
            var area = Game.Instance.CurrentlyLoadedArea;
            Select(flyer);
            Focus(flyer);
            yield return WitnessIcon(true);
            var clock = UnityEngine.Object.FindObjectOfType<HarnessHost>().gameObject.AddComponent<PracticeClock>();
            try
            {
                clock.Place = "Aisle / resumed";
                clock.Until = Time.realtimeSinceStartup + 300f;
                while (Time.realtimeSinceStartup < clock.Until && Game.Instance.CurrentlyLoadedArea == area) yield return null;
                trial["practice"] = new JObject { ["bothLabels"] = clock.Pairs, ["frames"] = clock.Draws,
                    ["hardwareAssessed"] = false, ["beforeCleanup"] = Snapshot(flyer, product.OwnedAltitude(flyer) ?? 0f) };
                RequireSave("practice", Game.Instance.CurrentlyLoadedArea == area && clock.Pairs > 0 &&
                    Game.Instance.CurrentMode == GameModeType.Default && !Game.Instance.Player.IsInCombat &&
                    !flyer.View.MovementAgent.IsReallyMoving && !product.AimCapturing && !product.GamepadModeOpen, trial["practice"]);
            }
            finally { UnityEngine.Object.Destroy(clock); }
        }

        /// <summary>
        /// The owner's practice on a fresh air writer (Sprint 13): the main character resumed on the Fly spell at 2.5 m, the
        /// Wings companion at 1.5 m; the command lit is witnessed, then five minutes of the owner's own play with the clock
        /// drawn, and nothing is driven by the harness.
        /// </summary>
        private IEnumerator FlyPractice()
        {
            var area = Game.Instance.CurrentlyLoadedArea;
            Select(flyer);
            Focus(flyer);
            yield return Seconds(1.5f);
            trial["lit"] = product.FlyCommandShown(flyer);
            trial["effect"] = new JArray(product.FlyEffects(flyer));
            RequireSave("command lit", ((string)trial["lit"] ?? "").EndsWith("|True") && product.FlyingOnSpell(flyer), trial["lit"]);
            var clock = UnityEngine.Object.FindObjectOfType<HarnessHost>().gameObject.AddComponent<PracticeClock>();
            try
            {
                clock.Place = "Aisle / resumed on the Fly spell";
                clock.Until = Time.realtimeSinceStartup + 300f;
                while (Time.realtimeSinceStartup < clock.Until && Game.Instance.CurrentlyLoadedArea == area) yield return null;
                trial["practice"] = new JObject { ["bothLabels"] = clock.Pairs, ["frames"] = clock.Draws,
                    ["hardwareAssessed"] = false, ["beforeCleanup"] = Snapshot(flyer, product.OwnedAltitude(flyer) ?? 0f),
                    ["effectAtEnd"] = new JArray(product.FlyEffects(flyer)) };
                RequireSave("practice", Game.Instance.CurrentlyLoadedArea == area && clock.Pairs > 0 &&
                    Game.Instance.CurrentMode == GameModeType.Default && !Game.Instance.Player.IsInCombat &&
                    !flyer.View.MovementAgent.IsReallyMoving && !product.AimCapturing && !product.GamepadModeOpen, trial["practice"]);
            }
            finally { UnityEngine.Object.Destroy(clock); }
        }

        /// <summary>The save trials' unpause, recorded as the harness's own change so the teardown can put the pause back.</summary>
        private void TrialUnpause()
        {
            if (Game.Instance.IsPaused) pauseChange.Record(true, false);
            Game.Instance.IsPaused = false;
        }

        /// <summary>
        /// The save trials' teardown (Codex R1-F5 of stage D). Each party member is its own best-effort step: it is read, and
        /// released when the product owns its flight; a failed read or release is recorded on that member and never skips
        /// the others. A release runs on game frames, so a paused game is unpaused for it as a recorded harness change. Each
        /// member's grounding is then verified within a bounded wait and recorded. Only a pause the harness changed and that
        /// still stands is undone, and the undo is read back. What the product does not own (another writer's flight, a pause
        /// changed after the harness's) is left as it is, and the teardown is then not grounded.
        /// </summary>
        private IEnumerator TrialCleanup(JObject record)
        {
            if (HoverTrial || MassSave || S17Save)
            {
                AimInjector.Destination = null;
                foreach (var cleanup in scenarioCleanups) Attempt(record, cleanup.Key, cleanup.Value);
            }
            var members = new System.Collections.Generic.List<UnitEntityData>();
            var participants = new JArray();
            record["participants"] = participants;
            Attempt(record, "readParty", () => members.AddRange(Game.Instance.Player.Party.Where(u => u != null)));
            record["pausedAtStart"] = PausedNow();
            if (PausedNow() == true) Attempt(record, "unpauseForRelease", TrialUnpause);
            var entries = new JObject[members.Count];
            for (int i = 0; i < members.Count; i++)
            {
                UnitEntityData u = members[i];
                var entry = new JObject();
                entries[i] = entry;
                participants.Add(entry);
                // The member's identity, then an optional diagnostic read, then the guarded release decided on its own (Codex R1-F5
                // of stage D, round 4): a failed diagnostic read never suppresses the release; ownership is read again for it.
                entry["unit"] = u?.UniqueId;
                ScenarioChecks.ReleaseMember(!Removal && product != null,
                    () =>
                    {
                        entry["carrierBefore"] = u.FlyHeight;
                        entry["ownedBefore"] = Removal ? null : product?.OwnedAltitude(u);
                    },
                    () =>
                    {
                        float? owned = product.OwnedAltitude(u);
                        entry["ownedAtRelease"] = owned;
                        return owned;
                    },
                    () => entry["released"] = product.Land(u),
                    () =>
                    {
                        if ((float?)entry["carrierBefore"] != 0f && entry["carrierBefore"] != null)
                            entry["foreign"] = "airborne without a product flight: left as it is";
                    }, (step, run) => Attempt(entry, step, run));
            }

            float waited = 0f;
            while (true)
            {
                bool all = true;
                for (int i = 0; i < members.Count; i++) all &= VerifyGrounded(members[i], entries[i]);
                if (all || waited >= 5f) break;
                waited += .25f;
                yield return new WaitForSecondsRealtime(.25f);
            }

            record["waitedSeconds"] = waited;
            bool pauseUndone = false;
            Attempt(record, "restorePause", () =>
            {
                pauseUndone = HarnessUndo.Begin(pauseChange, () => Game.Instance.IsPaused, SetPaused);
                record["pauseUndone"] = pauseUndone;
            });
            if (pauseUndone)
            {
                for (float w = 0f; w < 2f && PausedNow() != pauseChange.Before; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            }

            Attempt(record, "verifyPause", () =>
            {
                record["paused"] = Game.Instance.IsPaused;
                string error = HarnessUndo.Verify(pauseChange, pauseUndone, () => Game.Instance.IsPaused, "pause");
                if (pauseUndone) record["pauseRestoredToCaptured"] = error == null;
                if (error != null) throw new InvalidOperationException(error);
            });
            bool flyerOk = false, recordsEmpty = false;
            Attempt(record, "verifyFlyer", () => flyerOk = flyer?.View != null && (bool)Snapshot(flyer, 0)["ok"]);
            Attempt(record, "verifyProduct", () => recordsEmpty = Removal ? NoFlight() : product != null && product.OwnedCount == 0 && product.PendingReleaseCount == 0);
            record["grounded"] = members.Count > 0 && entries.All(e => (bool?)e["grounded"] == true) && flyerOk && recordsEmpty;
        }

        /// <summary>
        /// One member's grounding: no carrier height, no product flight, the view on the entity, and both on a verified support
        /// beneath it (Codex R1-F5 of stage D, round 4: a view and entity that agree above their support are not grounded).
        /// Recorded on its entry.
        /// </summary>
        private bool VerifyGrounded(UnitEntityData u, JObject entry)
        {
            try
            {
                float? owned = Removal ? null : product?.OwnedAltitude(u);
                float delta = u.View != null ? (u.Position - u.View.transform.position).magnitude : float.PositiveInfinity;
                Vector3 p = u.Position;
                bool floor = Beneath(p, p.y, out var hit);
                float? above = floor ? (float?)(p.y - hit.point.y) : null;
                float? viewAbove = floor && u.View != null ? (float?)(u.View.transform.position.y - hit.point.y) : null;
                bool supported = ScenarioChecks.SupportedMember(above, viewAbove);
                bool grounded = u.View != null && u.FlyHeight == 0f && !owned.HasValue && delta <= .05f && supported;
                entry["carrier"] = u.FlyHeight;
                entry["owned"] = owned;
                entry["viewDelta"] = float.IsInfinity(delta) ? null : (float?)delta;
                entry["support"] = floor ? (float?)hit.point.y : null;
                entry["aboveSupport"] = above;
                entry["viewAboveSupport"] = viewAbove;
                entry["supported"] = supported;
                entry["grounded"] = grounded;
                entry["verifiedFrame"] = Time.frameCount;
                return grounded;
            }
            catch (Exception exception)
            {
                entry["verify"] = "failed: " + exception.Message;
                entry["grounded"] = false;
                return false;
            }
        }
    }
}
