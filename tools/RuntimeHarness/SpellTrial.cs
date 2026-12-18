using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage A, the early missing-mod experiment (A5): what a learned, prepared, placed and active Fly does to a
    /// save when Flight is removed. Everyone stays on the ground in every run. Producer and consumer runs, each a fresh
    /// process on its own disposable profile, with the archive handed over by the launcher:
    /// <list type="bullet">
    /// <item>"s13-learn-write" (Flight present): a Wizard and a Sorcerer join, learn Fly through level-up; the Wizard
    /// prepares it; both have it on their action bars; the Wizard casts it on the main character and the Sorcerer on
    /// itself; one new manual save. The input fixture is never written: it stays the pre-learning recovery save.</item>
    /// <item>"s13-learn-read" (Flight present): the save cold-loads; spellbooks, slots, action bars and effects are compared
    /// with the writer's record; the main character walks.</item>
    /// <item>"s13-learn-absent" (Flight absent, no save permission): the save's load is attempted and its outcome recorded:
    /// loaded (then inspected and walked) or refused (with the game's own load errors).</item>
    /// <item>"s13-learn-absent-write" (Flight absent): as above, then one new manual save (only possible when the load
    /// succeeds); "s13-learn-return" (Flight present) cold-loads that save.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private bool SpellRemoval => request.Scenario == "s13-learn-absent" || request.Scenario == "s13-learn-absent-write";
        private readonly List<string> loadErrors = new List<string>();

        private void LoadLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            string text = (message ?? "") + " | " + (stack ?? "");
            if (!new[] { "blueprint", "Serializ", "LoadGameException", "PostLoad" }.Any(k => text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)) return;
            lock (loadErrors) if (loadErrors.Count < 40) loadErrors.Add(text.Length > 600 ? text.Substring(0, 600) : text);
        }

        private IEnumerator SpellTrial()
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
            if (SpellRemoval)
            {
                result["product"] = new JObject { ["absent"] = NoFlight() };
                RequireSave("product absent", NoFlight());
            }
            else
            {
                product = ProductAccess.Find();
                result["product"] = new JObject { ["assemblySha256"] = Evidence.Sha256(product.Assembly.Location),
                    ["active"] = product.Active, ["pilot"] = product.PilotEnabled, ["destinations"] = product.DestinationControls,
                    ["override"] = product.AllowUnsourcedFlight, ["flySpell"] = product.FlySpellStatus };
                roster &= product.Active && product.CarrierHookReady && !product.AllowUnsourcedFlight && !product.PilotEnabled && !product.DestinationControls;
            }

            RequireSave("roster and process", roster, stack);
            SaveBoundary.Verify();
            string path = Path.Combine(Game.Instance.SaveManager.SavePath, request.Save);
            trial["inputSha256"] = Evidence.Sha256(path);
            RequireSave("immutable input", request.Save == (Cold ? "Manual_1_FLIGHT_TRANSFER.zks" : "Manual_1_FLIGHT_FIXTURE.zks"));
            var original = ScenarioChecks.ReadTrial(File.ReadAllBytes(path));
            // What the archive refers to: each member's count of Flight's own Fly GUIDs and Call of the Wild's, and whether
            // Flight's GUIDs resolve to a blueprint in this process.
            var references = new JObject();
            foreach (KeyValuePair<string, byte[]> member in original)
            {
                string text = System.Text.Encoding.UTF8.GetString(member.Value);
                int Count(string g) { int n = 0; for (int i = text.IndexOf(g, StringComparison.Ordinal); i >= 0; i = text.IndexOf(g, i + 1, StringComparison.Ordinal)) n++; return n; }
                int[] counts = { Count(FlightFlyAbilityGuid), Count(FlightFlyBuffGuid), Count(CotwFlyAbilityGuid), Count(CotwFlyBuffGuid) };
                if (counts.Any(c => c > 0)) references[member.Key] = new JArray(counts);
            }
            trial["archiveReferences"] = references;
            trial["flightGuidsResolve"] = ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid) != null && ResourcesLibrary.TryGetBlueprint(FlightFlyBuffGuid) != null;
            SaveInfo save = Game.Instance.SaveManager.LoadZipSave(path);
            if (save == null) throw new InvalidDataException();
            Application.logMessageReceivedThreaded += LoadLog;
            bool loaded = false;
            float started = Time.realtimeSinceStartup;
            try
            {
                trial["loadFrame"] = Time.frameCount;
                UnityEngine.Object.FindObjectOfType<MainMenu>().LoadGame(save);
                // Loaded: the main character has a view, loading is over and the game is in its default mode. Refused: the
                // game logged a load error and no control followed for 90 s. Neither within 300 s fails the run.
                float errorAt = -1f;
                while (Time.realtimeSinceStartup - started < 300f)
                {
                    yield return Seconds(0.25f);
                    loaded = Game.Instance.Player?.MainCharacter.Value?.View != null && LoadingProcess.Instance != null
                        && !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive
                        && Game.Instance.CurrentMode == GameModeType.Default;
                    if (loaded) break;
                    // Only the game's own load failure ends the wait early; other logged errors are recorded and waited past.
                    int errors;
                    lock (loadErrors) errors = loadErrors.Count(e => e.Contains("LoadGameException"));
                    if (errors > 0 && errorAt < 0) errorAt = Time.realtimeSinceStartup;
                    if (errorAt >= 0 && Time.realtimeSinceStartup - errorAt > 30f) break;
                }
            }
            finally
            {
                Application.logMessageReceivedThreaded -= LoadLog;
            }

            string[] errorsSeen;
            lock (loadErrors) errorsSeen = loadErrors.ToArray();
            trial["outcome"] = loaded ? "loaded" : errorsSeen.Length > 0 ? "refused" : "timeout";
            trial["loadSeconds"] = Time.realtimeSinceStartup - started;
            trial["loadErrors"] = new JArray(errorsSeen);
            trial["loadGameException"] = errorsSeen.Any(e => e.Contains("LoadGameException"));
            // Flight's own references the archive holds that this process cannot resolve.
            bool flightReferences = references.Properties().Any(m => (int)m.Value[0] + (int)m.Value[1] > 0);
            trial["unresolvedFlightReferences"] = flightReferences && !(bool)trial["flightGuidsResolve"];
            evidence.WriteJson("trial-first.json", trial);
            if (!loaded)
            {
                evidence.Shot("load-refused");
                // Only the absent runs may end without a loaded game, and only by a recorded refusal.
                RequireSave("load outcome", request.Scenario == "s13-learn-absent" && errorsSeen.Length > 0, new JObject { ["outcome"] = trial["outcome"], ["errors"] = trial["loadErrors"] });
                trial["countedHash"] = Evidence.Sha256(path);
                trial["requests"] = SaveBoundary.Requests;
                trial["prepared"] = SaveBoundary.Prepared;
                trial["denied"] = SaveBoundary.Denied;
                RequireSave("absent load outcome as expected for this stack", !WithCallOfTheWild && (bool)trial["unresolvedFlightReferences"]
                    && (bool)trial["loadGameException"] && SaveBoundary.Requests == 0 && SaveBoundary.Denied == 0,
                    new JObject { ["outcome"] = trial["outcome"], ["references"] = references, ["loadGameException"] = trial["loadGameException"], ["errors"] = trial["loadErrors"] });
                yield break;
            }

            SaveBoundary.CheckLoad(path, original);
            trial["countedHash"] = SaveBoundary.LoadedHash;
            flyer = Game.Instance.Player.MainCharacter.Value;
            Game.Instance.IsPaused = false;
            yield return Frames(10);
            if (request.Scenario == "s13-learn-write")
            {
                trial["fixture"] = SpellState();
                yield return LearnForSave();
                trial["state"] = SpellState();
                RequireSave("learned state recorded", true, trial["state"]);
                yield return SaveSpellOnce();
            }
            else
            {
                trial["state"] = SpellState();
                evidence.Shot("cold-loaded");
                // The producer's own record of what it saved: the writer's state before its save, or the Flight-absent
                // writer's state after its walk.
                JObject producer = JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(request.EvidenceDir), request.Writer, "runtime-result.json")));
                JObject saved = (JObject)(producer["trial"]?["afterWalk"] ?? producer["trial"]?["state"]);
                string difference = SpellDifference(saved, (JObject)trial["state"]);
                trial["difference"] = difference;
                if (SpellRemoval)
                    RequireSave("absent load outcome as expected for this stack", WithCallOfTheWild && difference == null, new JObject { ["outcome"] = "loaded", ["difference"] = difference });
                else RequireSave("spells, slots, bars and effects as saved", difference == null, new JObject { ["difference"] = difference });
                yield return WalkAway();
                RequireSave("walk away", (bool)trial["walk"]["ok"], trial["walk"]);
                trial["afterWalk"] = SpellState();
                if (request.Scenario == "s13-learn-absent-write") yield return SaveSpellOnce();
            }

            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("only the load counter changed", File.Exists(path) && Evidence.Sha256(path) == SaveBoundary.LoadedHash);
            trial["requests"] = SaveBoundary.Requests;
            trial["prepared"] = SaveBoundary.Prepared;
            trial["denied"] = SaveBoundary.Denied;
            RequireSave("bounded operations", SaveBoundary.Requests == SaveBoundary.Maximum && SaveBoundary.Prepared == SaveBoundary.Maximum
                && SaveBoundary.Denied == 0 && (!SpellRemoval || NoFlight()));
        }

        /// <summary>Ordinary movement after the load: the main character's move order finishes at least 1 m away, on the ground.</summary>
        private IEnumerator WalkAway()
        {
            Vector3 origin = flyer.Position;
            var order = new UnitMoveTo(origin + Vector3.forward * -1.6f, .3f);
            flyer.Commands.Run(order);
            for (float w = 0f; w < 15f && !order.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Frames(6);
            float moved = HorizontalDistance(origin, flyer.Position);
            trial["walk"] = new JObject { ["finished"] = order.IsFinished, ["result"] = order.Result.ToString(), ["moved"] = moved, ["flyHeight"] = flyer.FlyHeight,
                ["ok"] = order.IsFinished && moved > 1f && flyer.FlyHeight == 0f && (product == null || product.OwnedCount == 0) };
            evidence.Shot("cold-walk");
        }

        /// <summary>The writer's setup: two casters learn Fly through level-up, the Wizard prepares it, both bars hold it, both cast it.</summary>
        private IEnumerator LearnForSave()
        {
            var setup = new JObject();
            trial["setup"] = setup;
            string flyGuid = product.FlySpellAbilityGuid;
            var fly = flyGuid == null ? null : ResourcesLibrary.TryGetBlueprint(flyGuid) as BlueprintAbility;
            var classes = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().ToList();
            BlueprintCharacterClass wizardClass = classes.FirstOrDefault(c => c.name == "WizardClass");
            BlueprintCharacterClass sorcererClass = classes.FirstOrDefault(c => c.name == "SorcererClass");
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Sorcerer", StringComparison.Ordinal) >= 0);
            RequireSave("spell setup", fly != null && flyGuid == (WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid) && wizardClass != null && sorcererClass != null && pregen != null,
                new JObject { ["fly"] = fly?.name, ["guid"] = flyGuid });
            UnitEntityData wizard = null, sorcerer = null;
            yield return RecruitBody(pregen, flyer, flyer.Position + flyer.View.transform.right * 3f, u => wizard = u, setup, "wizard");
            yield return RecruitBody(pregen, flyer, flyer.Position - flyer.View.transform.right * 3f, u => sorcerer = u, setup, "sorcerer");
            RequireSave("casters joined", wizard != null && sorcerer != null, setup);
            wizard.Stats.Intelligence.BaseValue = 16; // test setup, as in s13-spell-cast
            var levels = new JArray();
            for (int level = 1; level <= 5; level++) levels.Add(LevelUp(wizard, wizardClass, level == 5 ? fly : null));
            for (int level = 1; level <= 6; level++) levels.Add(LevelUp(sorcerer, sorcererClass, level == 6 ? fly : null));
            setup["levels"] = levels;
            Spellbook wizardBook = wizard.Descriptor.Spellbooks.First(b => b.Blueprint.CharacterClass == wizardClass);
            Spellbook sorcererBook = sorcerer.Descriptor.Spellbooks.First(b => b.Blueprint.CharacterClass == sorcererClass);
            RequireSave("learned through level-up", wizardBook.IsKnown(fly) && sorcererBook.IsKnown(fly), levels);
            AbilityData known = wizardBook.GetKnownSpells(3).First(a => a.Blueprint == fly);
            wizardBook.UpdateAllSlotsSize();
            bool memorized = wizardBook.Memorize(known) && wizardBook.Memorize(known);
            RestController.ApplyRest(wizard.Descriptor);
            RestController.ApplyRest(sorcerer.Descriptor);
            SpellSlot[] slots = wizardBook.GetMemorizedSpells(3).Where(s => s.Spell?.Blueprint == fly && s.Available).ToArray();
            RequireSave("prepared twice", memorized && slots.Length == 2, new JObject { ["slots"] = slots.Length });
            // Both casters' bars, as the action bar builds them when the character is selected (TryToInitialize), then the
            // prepared spell and the known spontaneous spell placed in the first empty slot if the bar did not place them.
            AbilityData spontaneous = sorcererBook.GetKnownSpells(3).First(a => a.Blueprint == fly);
            wizard.UISettings.TryToInitialize(wizard);
            sorcerer.UISettings.TryToInitialize(sorcerer);
            setup["autoPlaced"] = new JArray(BarHasFly(wizard), BarHasFly(sorcerer));
            if (!BarHasFly(wizard)) wizard.UISettings.SetSlot(new MechanicActionBarSlotMemorizedSpell { SpellSlot = slots[0], Unit = wizard }, FirstEmpty(wizard));
            if (!BarHasFly(sorcerer)) sorcerer.UISettings.SetSlot(new MechanicActionBarSlotSpontaneusSpell { Spell = spontaneous, Unit = sorcerer }, FirstEmpty(sorcerer));
            RequireSave("on the action bars", BarHasFly(wizard) && BarHasFly(sorcerer), setup["autoPlaced"]);
            UnitCommand onMain = UnitUseAbility.CreateCastCommand(slots[1].Spell, new TargetWrapper(flyer));
            wizard.Commands.Run(onMain);
            for (float w = 0f; w < 20f && !onMain.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            UnitCommand onSelf = UnitUseAbility.CreateCastCommand(spontaneous, new TargetWrapper(sorcerer));
            sorcerer.Commands.Run(onSelf);
            for (float w = 0f; w < 20f && !onSelf.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
            RequireSave("cast and active", onMain.Result == UnitCommand.ResultType.Success && onSelf.Result == UnitCommand.ResultType.Success
                && product.FlyEffects(flyer).Length == 1 && product.FlyEffects(sorcerer).Length == 1 && flyer.FlyHeight == 0f && product.OwnedCount == 0,
                new JObject { ["main"] = new JArray(product.FlyEffects(flyer)), ["sorcerer"] = new JArray(product.FlyEffects(sorcerer)) });
            evidence.Shot("learned-grounded");
        }

        /// <summary>Everything about the party a lost spell reference would touch, as plain values (Flight present or not).</summary>
        private JObject SpellState()
        {
            var units = new JArray();
            foreach (UnitEntityData u in Game.Instance.Player.Party)
            {
                var books = new JArray(u.Descriptor.Spellbooks.Select(b => new JObject
                {
                    ["book"] = b.Blueprint.name, ["casterLevel"] = b.CasterLevel,
                    ["known"] = new JArray(Enumerable.Range(0, 10).Select(l => b.GetKnownSpells(l).Count())),
                    ["fly"] = b.GetKnownSpells(3).Count(a => IsFly(a?.Blueprint)),
                    ["memorized3"] = new JArray(b.GetMemorizedSpellSlots(3).Select(s => (s.Spell?.Blueprint?.name ?? "empty") + (s.Available ? "" : " (used)"))),
                    ["spontaneous3"] = b.Blueprint.Spontaneous ? b.GetSpontaneousSlots(3) : -1,
                }));
                var bar = new JArray();
                MechanicActionBarSlot[] slots = u.UISettings?.Slots ?? new MechanicActionBarSlot[0];
                for (int i = 0; i < slots.Length; i++)
                {
                    MechanicActionBarSlot s = slots[i];
                    if (s == null || s is MechanicActionBarSlotEmpty) continue;
                    string spell = (s as MechanicActionBarSlotMemorizedSpell)?.Spell?.Blueprint?.name ?? (s as MechanicActionBarSlotSpontaneusSpell)?.Spell?.Blueprint?.name;
                    bar.Add(i + "|" + s.GetType().Name + "|" + (spell ?? ""));
                }

                var fly = u.Descriptor.Buffs.Enumerable.Where(b => b.Blueprint.AssetGuid == FlightFlyBuffGuid || b.Blueprint.AssetGuid == CotwFlyBuffGuid)
                    .Select(b => b.Blueprint.name + "|" + b.Context?.MaybeCaster?.UniqueId + "|" + b.Context?.Params?.CasterLevel + "|" + Math.Round(b.TimeLeft.TotalSeconds, 1)).ToArray();
                units.Add(new JObject
                {
                    ["unit"] = u.UniqueId, ["name"] = u.CharacterName, ["level"] = u.Descriptor.Progression.CharacterLevel, ["hp"] = u.HPLeft,
                    ["flyHeight"] = u.FlyHeight, ["books"] = books, ["bar"] = bar, ["flyEffects"] = new JArray(fly), ["buffs"] = u.Descriptor.Buffs.Enumerable.Count(),
                    ["features"] = u.Descriptor.Progression.Features.Enumerable.Count(),
                });
            }

            return new JObject { ["party"] = units, ["gameTime"] = Game.Instance.TimeController.GameTime.TotalSeconds, ["area"] = Game.Instance.CurrentlyLoadedArea?.name };
        }

        /// <summary>
        /// Null when every party member has the same spellbooks (known counts, Fly, 3rd-level slots and uses), the same action
        /// bar entries and the same Fly effects (same spell, caster and caster level, with no more time left than when saved
        /// and at most 30 s less); otherwise the first difference.
        /// </summary>
        private static string SpellDifference(JObject saved, JObject now)
        {
            if (saved == null || now == null) return "no record";
            var before = ((JArray)saved["party"]).ToDictionary(u => (string)u["unit"]);
            var after = ((JArray)now["party"]).ToDictionary(u => (string)u["unit"]);
            if (!before.Keys.OrderBy(k => k).SequenceEqual(after.Keys.OrderBy(k => k))) return "party differs";
            foreach (var pair in before)
            {
                JToken a = after[pair.Key], b = pair.Value;
                string who = (string)b["name"];
                if (!JToken.DeepEquals(b["books"], a["books"])) return who + ": spellbooks differ: " + a["books"].ToString(Newtonsoft.Json.Formatting.None);
                if (!JToken.DeepEquals(b["bar"], a["bar"])) return who + ": action bar differs: " + a["bar"].ToString(Newtonsoft.Json.Formatting.None);
                string[] e0 = ((JArray)b["flyEffects"]).Select(t => (string)t).ToArray(), e1 = ((JArray)a["flyEffects"]).Select(t => (string)t).ToArray();
                if (e0.Length != e1.Length) return who + ": Fly effects differ";
                for (int i = 0; i < e0.Length; i++)
                {
                    string[] x = e0[i].Split('|'), y = e1[i].Split('|');
                    double left0 = double.Parse(x[3], System.Globalization.CultureInfo.InvariantCulture), left1 = double.Parse(y[3], System.Globalization.CultureInfo.InvariantCulture);
                    if (x[0] != y[0] || x[1] != y[1] || x[2] != y[2] || left1 > left0 + 0.5 || left1 < left0 - 30) return who + ": Fly effect differs: " + e1[i] + " vs " + e0[i];
                }
            }

            return null;
        }

        private static bool BarHasFly(UnitEntityData u) => (u.UISettings.Slots ?? new MechanicActionBarSlot[0]).Any(s =>
            IsFly((s as MechanicActionBarSlotMemorizedSpell)?.Spell?.Blueprint) || IsFly((s as MechanicActionBarSlotSpontaneusSpell)?.Spell?.Blueprint));

        private static int FirstEmpty(UnitEntityData u) => Array.FindIndex(u.UISettings.Slots, s => s == null || s is MechanicActionBarSlotEmpty);

        private static bool IsFly(BlueprintAbility b) => b != null && (b.AssetGuid == FlightFlyAbilityGuid || b.AssetGuid == CotwFlyAbilityGuid);

        /// <summary>One new manual save of the writer's own name, armed through the boundary, settled and recorded.</summary>
        private IEnumerator SaveSpellOnce()
        {
            yield return WaitFor("native save permission", 15, SaveAllowedNow);
            string dir = Game.Instance.SaveManager.SavePath;
            string[] existing = Directory.GetFiles(dir);
            SaveInfo slot = Game.Instance.SaveManager.CreateNewSave(SaveBoundary.ManualName);
            SaveBoundary.Arm(slot);
            trial["requestFrame"] = Time.frameCount;
            evidence.WriteJson("trial-request.json", trial);
            Game.Instance.SaveGame(slot, () => trial["callbackFrame"] = Time.frameCount);
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 70)
            {
                yield return null;
                var actual = SaveBoundary.Actual;
                if (actual != null && SaveBoundary.Prepared == 1 && actual.OperationState == SaveInfo.StateType.None && File.Exists(actual.FolderName)
                    && trial["callbackFrame"] != null && !LoadingProcess.Instance.IsLoadingInProcess) break;
            }

            bool settled = false;
            yield return SaveFolderSettled(dir, existing, 12, b => settled = b);
            string[] files = Directory.GetFiles(dir).Except(existing).ToArray();
            if (!settled || files.Length != 1 || files[0] != SaveBoundary.Actual?.FolderName || trial["callbackFrame"] == null
                || SaveBoundary.Actual.OperationState != SaveInfo.StateType.None) throw new IOException("Indeterminate save. No retry.");
            byte[] bytes = File.ReadAllBytes(files[0]);
            string error = ScenarioChecks.TrialArchiveProblem(bytes, json => (string)JObject.Parse(json)["Name"], SaveBoundary.Actual.Name);
            trial["archive"] = new JObject { ["file"] = Path.GetFileName(files[0]), ["sha256"] = Evidence.Sha256(files[0]), ["bytes"] = bytes.Length, ["problem"] = error,
                ["flightMember"] = ScenarioChecks.ReadTrial(bytes).ContainsKey("kmflight.resume") };
            RequireSave("settled archive", error == null && !(bool)trial["archive"]["flightMember"], trial["archive"]);
            evidence.Shot("save-after");
            yield return Frames(5);
        }

        private IEnumerator SpellTrialCleanup(JObject record)
        {
            yield return Frames(3);
            bool owned = product != null && Game.Instance.Player != null && Game.Instance.Player.Party.Any(u => product.OwnedAltitude(u).HasValue);
            // A refused load leaves no party: nothing was flown, nothing to land.
            record["refusedLoad"] = (string)trial?["outcome"] == "refused";
            record["grounded"] = (string)trial?["outcome"] == "refused"
                || flyer?.View != null && flyer.FlyHeight == 0f && !owned && (SpellRemoval ? NoFlight() : product != null && product.OwnedCount == 0 && product.PendingReleaseCount == 0);
        }
    }
}
