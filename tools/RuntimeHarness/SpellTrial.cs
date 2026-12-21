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
using Kingmaker.UI._ConsoleUI.CharGen.Phases.Spells;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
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
        private bool PairWrite => request.Scenario == "s13-learn-pair-off-write" || request.Scenario == "s13-learn-pair-on-write";
        private bool PairRead => request.Scenario == "s13-learn-pair-off-read" || request.Scenario == "s13-learn-pair-on-read";
        private bool AddingProvider => request.Scenario == "s13-learn-added" || PairWrite;
        private bool SpellRemoval => request.Scenario == "s13-learn-absent-reload" || request.Scenario == "s13-learn-absent" || request.Scenario == "s13-learn-absent-write";
        private readonly List<string> loadErrors = new List<string>();
        private readonly int[] loadLogCounts = new int[3];

        // Every warning, error, assert and exception logged from before the archive is opened until the load ends, as
        // "Type|message | stack" (the first 200, each at most 600 characters); SpellStateCheck.LoadProblem decides which bear on it.
        private void LoadLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log) return;
            lock (loadErrors)
            {
                loadLogCounts[type == LogType.Warning ? 0 : type == LogType.Exception ? 2 : 1]++;
                string text = type + "|" + (message ?? "") + " | " + (stack ?? "");
                if (loadErrors.Count < 200) loadErrors.Add(text.Length > 600 ? text.Substring(0, 600) : text);
            }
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
            // Every 32-digit GUID in the party and player data that resolves to no blueprint in this process (the observed
            // cause a refused load is bound to).
            var unresolved = new List<string>();
            foreach (string member in new[] { "party.json", "player.json" })
            {
                if (!original.TryGetValue(member, out byte[] bytes)) continue;
                foreach (string guid in System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.UTF8.GetString(bytes), "\"([0-9a-f]{32})\"")
                    .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct())
                    if (ResourcesLibrary.TryGetBlueprint(guid) == null && !unresolved.Contains(guid)) unresolved.Add(guid);
            }

            trial["unresolvedGuids"] = new JArray(unresolved.OrderBy(g => g, StringComparer.Ordinal));
            Application.logMessageReceivedThreaded += LoadLog;
            SaveInfo save = Game.Instance.SaveManager.LoadZipSave(path);
            if (save == null) { Application.logMessageReceivedThreaded -= LoadLog; throw new InvalidDataException(); }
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
            lock (loadErrors) trial["loadLogCounts"] = new JObject { ["warnings"] = loadLogCounts[0], ["errors"] = loadLogCounts[1], ["exceptions"] = loadLogCounts[2] };
            string loadProblem = SpellStateCheck.LoadProblem(errorsSeen);
            trial["loadProblem"] = loadProblem;
            trial["loadGameException"] = errorsSeen.Any(e => e.Contains("LoadGameException"));
            // Flight's own references the archive holds that this process cannot resolve.
            bool flightReferences = references.Properties().Any(m => (int)m.Value[0] + (int)m.Value[1] > 0);
            trial["unresolvedFlightReferences"] = flightReferences && !(bool)trial["flightGuidsResolve"];
            evidence.WriteJson("trial-first.json", trial);
            if (!loaded)
            {
                evidence.Shot("load-refused");
                // Only the absent runs may end without a loaded game, and only by a recorded refusal.
                RequireSave("load outcome", request.Scenario == "s13-learn-absent" && loadProblem != null, new JObject { ["outcome"] = trial["outcome"], ["errors"] = trial["loadErrors"] });
                // The input after the attempt: byte-identical, or changed by the load counter alone.
                byte[] afterBytes = File.ReadAllBytes(path);
                string afterHash = Evidence.Sha256(path);
                bool unchanged = afterHash == (string)trial["inputSha256"] || ScenarioChecks.CountedOnce(original, ScenarioChecks.ReadTrial(afterBytes));
                trial["inputAfterSha256"] = afterHash;
                trial["countedHash"] = afterHash;
                trial["archiveUnchanged"] = unchanged;
                trial["archiveComparison"] = afterHash == (string)trial["inputSha256"] ? "byte-identical" : unchanged ? "load counter only" : "changed";
                trial["requests"] = SaveBoundary.Requests;
                trial["prepared"] = SaveBoundary.Prepared;
                trial["denied"] = SaveBoundary.Denied;
                var facts = new SpellStateCheck.RefusalFacts
                {
                    ArchiveUnchanged = unchanged,
                    FlightReferences = references.Properties().Sum(m => (int)m.Value[0] + (int)m.Value[1]),
                    Unresolved = unresolved.ToArray(),
                    Expected = new[] { FlightFlyAbilityGuid, FlightFlyBuffGuid },
                    LoadGameException = (bool)trial["loadGameException"],
                    Loaded = false,
                    Writes = SaveBoundary.Requests + SaveBoundary.Prepared + SaveBoundary.Denied,
                };
                string problem = SpellStateCheck.RefusalProblem(facts);
                trial["refusalProblem"] = problem;
                RequireSave("absent load outcome as expected for this stack", !WithCallOfTheWild && problem == null,
                    new JObject { ["outcome"] = trial["outcome"], ["problem"] = problem, ["archiveUnchanged"] = unchanged, ["references"] = references,
                        ["unresolved"] = trial["unresolvedGuids"], ["loadGameException"] = trial["loadGameException"], ["errors"] = trial["loadErrors"] });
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
                RequireSave("learned state recorded", ((JArray)trial["state"]["party"]).Count >= 4, trial["state"]);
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
                if (PairRead)
                {
                    saved = (JObject)producer["trial"]["postChoice"];
                    trial["writerChoices"] = producer["trial"]["cycle"]["laterProvider"].DeepClone();
                }
                if (AddingProvider)
                {
                    saved = (JObject)saved.DeepClone();
                    foreach (JObject member in saved["party"])
                    {
                        var state = (JObject)member["state"];
                        foreach (string group in new[] { "features", "abilities", "toggles" })
                            state[group] = new JArray(SpellStateCheck.WithProviderGrants(group, state[group].Values<string>()));
                    }

                    trial["addedProviderMembers"] = ((JArray)saved["party"]).Count;
                }

                string difference = SpellStateCheck.Difference(Members(saved), Members((JObject)trial["state"]));
                trial["difference"] = difference;
                if (SpellRemoval)
                    RequireSave("absent load outcome as expected for this stack", WithCallOfTheWild && difference == null && unresolved.Count == 0 && loadProblem == null,
                        new JObject { ["outcome"] = "loaded", ["difference"] = difference, ["unresolved"] = trial["unresolvedGuids"], ["warnings"] = trial["loadErrors"] });
                else RequireSave("spells, slots, bars and effects as saved", difference == null && unresolved.Count == 0 && loadProblem == null,
                    new JObject { ["difference"] = difference, ["unresolved"] = trial["unresolvedGuids"], ["warnings"] = trial["loadErrors"] });
                yield return WalkAway();
                RequireSave("walk away", (bool)trial["walk"]["ok"], trial["walk"]);
                trial["afterWalk"] = SpellState();
                if (request.Scenario == "s13-learn-absent-write") yield return SaveSpellOnce();
                if (!SpellRemoval) yield return CheckPlayerRecovery();
            }

            trial["countedHash"] = SaveBoundary.LoadedHash;
            RequireSave("only the load counter changed", File.Exists(path) && Evidence.Sha256(path) == SaveBoundary.LoadedHash);
            trial["requests"] = SaveBoundary.Requests;
            trial["prepared"] = SaveBoundary.Prepared;
            trial["denied"] = SaveBoundary.Denied;
            RequireSave("bounded operations", SaveBoundary.Requests == SaveBoundary.Maximum && SaveBoundary.Prepared == SaveBoundary.Maximum
                && SaveBoundary.Denied == 0 && (!SpellRemoval || NoFlight()));
        }

        // Compare the untouched cold load before exercising activation, recasts or any new choices.
        private IEnumerator CheckPlayerRecovery()
        {
            var cycle = new JObject();
            trial["cycle"] = cycle;
            Select(flyer);
            yield return Seconds(.75f);
            var before = Members(SpellState());
            cycle["off"] = !product.SpellFlightOption && !product.FlySpellFlightAdmitted;
            cycle["hidden"] = product.FlyCommandShown(flyer) == null;
            cycle["grounded"] = product.OwnedCount == 0 && flyer.FlyHeight == 0f;
            cycle["offChoices"] = new JArray(WizardLevel3Flies());
            ChooseSpellFlight();
            yield return Seconds(.75f);
            cycle["shown"] = product.FlyCommandShown(flyer);
            cycle["choices"] = new JArray(WizardLevel3Flies());
            cycle["click"] = product.ClickFlyCommand(flyer);
            yield return Seconds(1f);
            cycle["height"] = product.OwnedAltitude(flyer);
            string source = product.ActiveFlightSource(flyer);
            cycle["source"] = source;
            string refusal = product.SetSpellFlightOption(false);
            cycle["airborneRefusal"] = refusal;
            cycle["retained"] = product.SpellFlightOption && product.SpellOptionInFile == true && product.FlyingOnSpell(flyer)
                && source == product.ActiveFlightSource(flyer);
            cycle["land"] = product.ClickFlyCommand(flyer);
            yield return Seconds(1.5f);
            cycle["landed"] = product.OwnedCount == 0 && flyer.FlyHeight == 0f;
            if (request.Scenario == "s13-learn-read" || request.Scenario == "s13-learn-added")
            {
                // Compare every book and stored shortcut both while disabled and after reactivation.
                var toggles = new JArray();
                cycle["activation"] = toggles;
                activationChange.Record(product.Active, false);
                foreach (bool active in new[] { false, true, false, true })
                {
                    product.SetEnabled(active);
                    yield return Seconds(.5f);
                    var state = OfferSnapshot();
                    var current = Members(SpellState());
                    state["unchanged"] = before.Count == current.Count && before.All(pair =>
                        current.TryGetValue(pair.Key, out SpellStateCheck.Member m) && m.Books == pair.Value.Books && m.Bar == pair.Value.Bar);
                    toggles.Add(state);
                    RequireSave("learned activation", OffersMatch(state, active) && (bool)state["unchanged"], state);
                }
                if (product.Active == activationChange.Before) activationChange.Settled();
            }

            string disabled = product.SetSpellFlightOption(false);
            yield return Seconds(.75f);
            cycle["disabled"] = disabled == null && !product.SpellFlightOption && !product.FlySpellFlightAdmitted
                && product.SpellOptionInFile == false && product.FlyCommandShown(flyer) == null;
            var after = Members(SpellState());
            cycle["unchanged"] = before.Count == after.Count && before.All(pair =>
                after.TryGetValue(pair.Key, out SpellStateCheck.Member m) && m.Books == pair.Value.Books && m.Bar == pair.Value.Bar);
            bool legacy = !WithCallOfTheWild || AddingProvider || PairRead;
            bool original = source == (legacy ? "KingmakerFlightFlyBuff" : "FlyBuff");
            RequireSave("option cycle", new[] { "off", "hidden", "grounded", "retained", "landed", "disabled", "unchanged" }
                .All(key => (bool)cycle[key]) && original && ((string)cycle["shown"] ?? "").Contains(" left")
                && Math.Abs(((float?)cycle["height"] ?? 0f) - .5f) < .05f && !string.IsNullOrEmpty(refusal)
                && WizardLevel3Flies().SequenceEqual(WithCallOfTheWild ? new[] { CotwFlyAbilityGuid } : new string[0]), cycle);
            if (!AddingProvider) yield break;

            bool on = request.Scenario == "s13-learn-pair-on-write";
            if (on && product.SetSpellFlightOption(true) != null) throw new InvalidOperationException("Option refused");
            yield return Seconds(.5f);
            RequireSave("choice option", product.Active && product.SpellFlightOption == on && product.SpellOptionInFile == on
                && product.FlySpellFlightAdmitted == on);
            yield return LaterProvider(cycle);
            yield return Seconds(1f);
            trial["postChoice"] = SpellState();
            if (PairWrite) yield return SaveSpellOnce();
            else CheckIndependentBook(cycle);
        }

        // Inspect a local copy of the actual row through the desktop filter, separately from the
        // native action check and the instant commit. No rendered menu or physical input is implied.
        private void ChallengeProvider(LevelUpController controller, SpellSelectionData data, int index, JObject next)
        {
            var book = controller.Preview.GetSpellbook(data.Spellbook);
            var entries = data.SpellList.GetSpells(3).Where(s => s != null).Distinct().ToDictionary(s => s, s => 3);
            var provider = entries.Keys.Single(s => s.AssetGuid == CotwFlyAbilityGuid);
            var other = entries.Keys.First(s => s != provider && s.AssetGuid != FlightFlyAbilityGuid && !book.IsKnown(s)
                && !(s.ComponentsArray ?? new BlueprintComponent[0]).OfType<Kingmaker.Blueprints.Classes.Spells.UniqueSpellComponent>().Any());
            var filter = product.Assembly.GetType("KingmakerFlight.Native.FlySelection")?.GetMethod("FilterDesktop",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (request.Scenario == "s13-learn-added")
            {
                activationChange.Record(product.Active, false);
                product.SetEnabled(false);
                var disabled = new Dictionary<BlueprintAbility, int>(entries);
                filter.Invoke(null, new object[] { book, disabled });
                next["disabledAllows"] = !product.Active && disabled.ContainsKey(provider)
                    && new SelectSpell(data.Spellbook, data.SpellList, 3, provider, index).Check(controller.State, controller.Preview);
                product.SetEnabled(true);
                if (product.Active == activationChange.Before) activationChange.Settled();
            }
            // Invoke the real gamepad list builder with the selection's actual preview book.
            using (var phase = new CharGenSpellsPhaseVM(controller, data, 3))
            {
                var method = typeof(CharGenSpellsPhaseVM).GetMethod("GetSpellsCollection",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var choices = (List<CharGenSpellSelectorItemVM>)method.Invoke(phase, new object[] { controller, data.SpellList });
                next["padEligible"] = choices.Any(x => x.Spell == provider);
                next["padAlternative"] = choices.Any(x => x.Spell == other);
                foreach (var item in choices) item.Dispose();
            }
            int before = entries.Count;
            filter.Invoke(null, new object[] { book, entries });
            next["filter"] = filter != null;
            next["menuEligible"] = entries.ContainsKey(provider);
            next["menuRemoved"] = before - entries.Count;
            next["alternativeVisible"] = entries.ContainsKey(other);
            next["book"] = data.Spellbook.AssetGuid;
            next["slot"] = index;
            next["freeBefore"] = data.CanSpendSlot(3, index);
            next["eligible"] = new SelectSpell(data.Spellbook, data.SpellList, 3, provider, index).Check(controller.State, controller.Preview);
            int actions = controller.LevelUpActions.Count;
            string[] Known() => book.GetKnownSpells(3).Select(spell => spell.Blueprint.AssetGuid).ToArray();
            string[] original = Known();
            next["selected"] = controller.SelectSpell(data.Spellbook, data.SpellList, 3, provider, index);
            next["actionsAdded"] = controller.LevelUpActions.Count - actions;
            next["freeAfter"] = data.CanSpendSlot(3, index);
            next["providerAfter"] = book.IsKnown(provider);
            next["bookUnchanged"] = original.SequenceEqual(Known());
            next["alternative"] = other.AssetGuid;
            next["alternativeKnownBefore"] = book.IsKnown(other);
            next["alternativeSlot"] = index;
            next["alternativeSelected"] = controller.SelectSpell(data.Spellbook, data.SpellList, 3, other, index);
            next["spent"] = !data.CanSpendSlot(3, index);
            next["alternativeKnown"] = book.IsKnown(other);
            next["rowAfter"] = new JArray(data.SpellList.GetSpells(3).Where(s => s == provider).Select(s => s.AssetGuid));
        }

        private IEnumerator LaterProvider(JObject cycle)
        {
            var own = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid);
            var provider = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(CotwFlyAbilityGuid);
            var report = new JObject();
            cycle["laterProvider"] = report;
            bool passed = true;
            foreach (string name in new[] { "WizardClass", "SorcererClass" })
            {
                bool wizard = name == "WizardClass";
                var member = Game.Instance.Player.Party.Single(u => u.Descriptor.Spellbooks.Any(b =>
                    b.Blueprint.CharacterClass.name == name && b.IsKnown(own)));
                Spellbook book = member.Descriptor.Spellbooks.Single(b => b.Blueprint.CharacterClass.name == name && b.IsKnown(own));
                var r = new JObject { ["caster"] = member.UniqueId, ["legacyKnown"] = book.IsKnown(own), ["providerKnown"] = book.IsKnown(provider) };
                report[name] = r;
                RestController.ApplyRest(member.Descriptor);
                yield return Seconds(.5f);
                Func<int> remaining = () => wizard ? book.GetMemorizedSpells(3).Count(s => s.Spell?.Blueprint == own && s.Available)
                    : book.GetSpontaneousSlots(3);
                int uses = remaining();
                r["rested"] = uses;
                AbilityData spell = wizard ? book.GetMemorizedSpells(3).First(s => s.Spell?.Blueprint == own && s.Available).Spell
                    : book.GetKnownSpells(3).First(s => s.Blueprint == own);
                // Fresh recipient for each cast, without an existing Fly effect.
                UnitEntityData target = wizard ? member : Game.Instance.Player.Party.First(u => u != member && FlyBuffOn(u) == null);
                r["target"] = target.UniqueId;
                r["clean"] = FlyBuffOn(target) == null;
                UnitCommand command = UnitUseAbility.CreateCastCommand(spell, new TargetWrapper(target));
                member.Commands.Run(command);
                for (float w = 0f; w < 20f && !command.IsFinished; w += .1f) yield return Seconds(.1f);
                yield return Seconds(.5f);
                r["result"] = command.Result.ToString();
                r["after"] = remaining();
                var effect = FlyBuffOn(target);
                r["effect"] = effect?.Blueprint.AssetGuid;
                r["source"] = effect?.Context?.MaybeCaster?.UniqueId;
                RequireSave("legacy recast", (bool)r["clean"] && !(bool)r["providerKnown"] && command.Result == UnitCommand.ResultType.Success
                    && uses > 0 && remaining() == uses - 1 && (string)r["effect"] == FlightFlyBuffGuid && (string)r["source"] == member.UniqueId, r);
                r["option"] = product.SpellFlightOption;
                r["active"] = product.Active;
                JObject next = LevelUp(member, book.Blueprint.CharacterClass, provider, ChallengeProvider);
                r["next"] = next;
                r["knownAfter"] = new JArray(book.IsKnown(own), book.IsKnown(provider));
                passed &= (bool?)next["bookUnchanged"] == true && (bool?)next["classSelected"] == true && (int?)next["classLevel"] == (wizard ? 6 : 7)
                    && (bool?)next["thirdLevelRow"] == true && next["flyChoices"].Values<string>().SequenceEqual(new[] { CotwFlyAbilityGuid })
                    && (request.Scenario != "s13-learn-added" || (bool?)next["disabledAllows"] == true)
                    && (bool?)next["padEligible"] == false && (bool?)next["padAlternative"] == true
                    && product.Active && book.IsKnown(own) && !book.IsKnown(provider)
                    && (int?)next["menuRemoved"] == 1 && (int?)next["actionsAdded"] == 0
                    && new[] { "filter", "alternativeVisible", "freeBefore", "freeAfter", "alternativeSelected", "spent", "alternativeKnown" }
                        .All(k => (bool?)next[k] == true)
                    && new[] { "menuEligible", "eligible", "selected", "providerAfter", "alternativeKnownBefore" }.All(k => (bool?)next[k] == false)
                    && next["rowAfter"].Values<string>().SequenceEqual(new[] { CotwFlyAbilityGuid });
            }
            RequireSave("no duplicate Fly choice", passed, report);
        }

        // Disposable read-only trial. No choice in this second book reaches any writer.
        private void CheckIndependentBook(JObject cycle)
        {
            var own = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(FlightFlyAbilityGuid);
            var provider = (BlueprintAbility)ResourcesLibrary.TryGetBlueprint(CotwFlyAbilityGuid);
            var member = Game.Instance.Player.Party.Single(u => u.UniqueId == (string)cycle["laterProvider"]["WizardClass"]["caster"]);
            var original = member.Descriptor.Spellbooks.Single(b => b.IsKnown(own));
            var cls = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().Single(c => c.name == "SorcererClass");
            for (int n = member.Descriptor.Progression.GetClassLevel(cls); n < 5; n++) LevelUp(member, cls, null);
            var receipt = LevelUp(member, cls, provider);
            cycle["independent"] = receipt;
            var other = member.Descriptor.GetSpellbook(cls);
            receipt["caster"] = member.UniqueId;
            receipt["book"] = other.Blueprint.AssetGuid;
            receipt["original"] = new JArray(original.IsKnown(own), original.IsKnown(provider));
            receipt["second"] = new JArray(other.IsKnown(own), other.IsKnown(provider));
            RequireSave("independent book", original != other && original.IsKnown(own) && !original.IsKnown(provider)
                && !other.IsKnown(own) && other.GetKnownSpells(3).Count(s => s.Blueprint == provider) == 1
                && (bool?)receipt["selected"] == true && (int?)receipt["classLevel"] == 6, receipt);
        }

        /// <summary>Ordinary movement after the load: the main character's move order finishes at least 1 m away, on the ground.</summary>
        private IEnumerator WalkAway(JObject into = null)
        {
            JObject target = into ?? trial;
            Vector3 origin = flyer.Position;
            var order = new UnitMoveTo(origin + Vector3.forward * -1.6f, .3f);
            flyer.Commands.Run(order);
            for (float w = 0f; w < 15f && !order.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Frames(6);
            float moved = HorizontalDistance(origin, flyer.Position);
            target["walk"] = new JObject { ["finished"] = order.IsFinished, ["result"] = order.Result.ToString(), ["moved"] = moved, ["flyHeight"] = flyer.FlyHeight,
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
            int uses = sorcererBook.GetSpontaneousSlots(3);
            UnitCommand onMain = UnitUseAbility.CreateCastCommand(slots[1].Spell, new TargetWrapper(flyer));
            wizard.Commands.Run(onMain);
            for (float w = 0f; w < 20f && !onMain.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            UnitCommand onSelf = UnitUseAbility.CreateCastCommand(spontaneous, new TargetWrapper(sorcerer));
            sorcerer.Commands.Run(onSelf);
            for (float w = 0f; w < 20f && !onSelf.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(1f);
            setup["sorcererBefore"] = uses;
            setup["sorcererAfter"] = sorcererBook.GetSpontaneousSlots(3);
            setup["wizardAfter"] = wizardBook.GetMemorizedSpells(3).Count(s => s.Spell?.Blueprint == fly && s.Available);
            RequireSave("resources spent", uses > 0 && (int)setup["sorcererAfter"] == uses - 1 && (int)setup["wizardAfter"] == 1, setup);
            RequireSave("cast and active", onMain.Result == UnitCommand.ResultType.Success && onSelf.Result == UnitCommand.ResultType.Success
                && product.FlyEffects(flyer).Length == 1 && product.FlyEffects(sorcerer).Length == 1 && flyer.FlyHeight == 0f && product.OwnedCount == 0,
                new JObject { ["main"] = new JArray(product.FlyEffects(flyer)), ["sorcerer"] = new JArray(product.FlyEffects(sorcerer)) });
            evidence.Shot("learned-grounded");
        }

        /// <summary>
        /// Everything about the party a lost spell reference would touch, by identity (Flight present or not): each spellbook's
        /// known spells by GUID per level, its prepared slots and spontaneous uses; the action bar's entries with whether
        /// each is usable from its spellbook; the Fly effects; and the unrelated state a damaged load would show.
        /// </summary>
        private JObject SpellState()
        {
            var units = new JArray();
            foreach (UnitEntityData u in Game.Instance.Player.Party)
            {
                var books = new JArray(u.Descriptor.Spellbooks.OrderBy(sb => sb.Blueprint.AssetGuid, StringComparer.Ordinal).Select(sb => new JObject
                {
                    ["book"] = sb.Blueprint.AssetGuid, ["casterLevel"] = sb.CasterLevel,
                    ["known"] = new JArray(Enumerable.Range(0, 10).Select(l => new JArray(sb.GetKnownSpells(l).Select(k => k?.Blueprint?.AssetGuid ?? "null").OrderBy(g => g, StringComparer.Ordinal)))),
                    ["prepared"] = new JArray(Enumerable.Range(1, 9).Select(l => new JArray(sb.GetMemorizedSpellSlots(l).Select(slot => (slot.Spell?.Blueprint?.AssetGuid ?? "empty") + (slot.Available ? "" : "|used"))))),
                    ["spontaneous"] = sb.Blueprint.Spontaneous ? new JArray(Enumerable.Range(1, 9).Select(l => sb.GetSpontaneousSlots(l))) : null,
                }));
                var bar = new JArray();
                MechanicActionBarSlot[] slots = u.UISettings?.Slots ?? new MechanicActionBarSlot[0];
                for (int i = 0; i < slots.Length; i++)
                {
                    MechanicActionBarSlot slot = slots[i];
                    if (slot == null || slot is MechanicActionBarSlotEmpty) continue;
                    // Each entry: index, slot type, what it is bound to (the spell, ability, toggle or item blueprint), whether
                    // that binding belongs to this character (the slot's unit, and the spellbook, caster or owner behind it),
                    // whether it is usable (a prepared slot still one of its spellbook's own; a spontaneous spell known), the
                    // prepared slot it holds (level:index:available or spent), and the engine's own reading of the shortcut: the
                    // uses it offers (GetResource: for a prepared spell the available prepared copies of it) and whether the
                    // engine counts it available now (its IsNotAvailable, with the reason when not).
                    string identity, held = "-";
                    bool usable, bound = ReferenceEquals(slot.Unit, u);
                    if (slot is MechanicActionBarSlotMemorizedSpell memorized)
                    {
                        identity = memorized.Spell?.Blueprint?.AssetGuid ?? "null";
                        bound &= memorized.Spell?.Spellbook != null && ReferenceEquals(memorized.Spell.Spellbook.Owner, u.Descriptor);
                        int index = memorized.SpellSlot == null || memorized.Spell?.Spellbook == null ? -1
                            : Array.FindIndex(memorized.Spell.Spellbook.GetMemorizedSpellSlots(memorized.SpellSlot.SpellLevel).ToArray(), x => ReferenceEquals(x, memorized.SpellSlot));
                        usable = index >= 0;
                        held = memorized.SpellSlot == null ? "none" : memorized.SpellSlot.SpellLevel + ":" + index + ":" + (memorized.SpellSlot.Available ? "available" : "spent");
                    }
                    else if (slot is MechanicActionBarSlotSpontaneusSpell spontaneous)
                    {
                        identity = spontaneous.Spell?.Blueprint?.AssetGuid ?? "null";
                        bound &= spontaneous.Spell?.Spellbook != null && ReferenceEquals(spontaneous.Spell.Spellbook.Owner, u.Descriptor);
                        usable = spontaneous.Spell?.Spellbook != null && spontaneous.Spell.Spellbook.IsKnown(spontaneous.Spell.Blueprint);
                    }
                    else
                    {
                        if (slot is MechanicActionBarSlotAbility ability) { identity = ability.Ability?.Blueprint?.AssetGuid ?? "null"; bound &= ReferenceEquals(ability.Ability?.Caster, u.Descriptor); }
                        else if (slot is MechanicActionBarSlotActivableAbility toggle) { identity = toggle.ActivatableAbility?.Blueprint?.AssetGuid ?? "null"; bound &= ReferenceEquals(toggle.ActivatableAbility?.Owner, u.Descriptor); }
                        else if (slot is MechanicActionBarSlotSpontaneusConvertedSpell converted) { identity = converted.Spell?.Blueprint?.AssetGuid ?? "null"; bound &= ReferenceEquals(converted.Spell?.Caster, u.Descriptor); }
                        else if (slot is MechanicActionBarSlotItem item) identity = item.Item?.Blueprint?.AssetGuid ?? "null";
                        else identity = "-";
                        usable = !slot.IsBad();
                    }

                    bool engineAvailable = !(bool)NotAvailable.GetValue(slot, null);
                    string reason = engineAvailable ? "" : ":" + Sanitized(slot is MechanicActionBarSlotMemorizedSpell m2 ? m2.Spell?.GetUnavailableReason() : null);
                    bar.Add(i + "|" + slot.GetType().Name + "|" + identity + "|" + (bound ? "bound" : "misbound") + "|" + (usable ? "usable" : "unusable")
                        + "|slot " + held + "|uses " + slot.GetResource() + "|engine " + (engineAvailable ? "available" : "unavailable" + reason));
                }

                var fly = u.Descriptor.Buffs.Enumerable.Where(bf => bf.Blueprint.AssetGuid == FlightFlyBuffGuid || bf.Blueprint.AssetGuid == CotwFlyBuffGuid)
                    .Select(bf => bf.Blueprint.AssetGuid + "|" + bf.Context?.MaybeCaster?.UniqueId + "|" + bf.Context?.Params?.CasterLevel + "|"
                        + Math.Round(bf.TimeLeft.TotalSeconds, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)
                        + "|" + (bf.Active ? "active" : "inactive") + "|" + (bf.IsSuppressed ? "suppressed" : "unsuppressed")).ToArray();
                var stats = new JObject();
                foreach (Kingmaker.EntitySystem.Stats.StatType stat in new[] { Kingmaker.EntitySystem.Stats.StatType.Strength, Kingmaker.EntitySystem.Stats.StatType.Dexterity,
                    Kingmaker.EntitySystem.Stats.StatType.Constitution, Kingmaker.EntitySystem.Stats.StatType.Intelligence, Kingmaker.EntitySystem.Stats.StatType.Wisdom,
                    Kingmaker.EntitySystem.Stats.StatType.Charisma })
                    stats[stat.ToString()] = u.Stats.GetStat(stat).ModifiedValue;
                var body = u.Body;
                units.Add(new JObject
                {
                    ["unit"] = u.UniqueId, ["name"] = u.CharacterName,
                    ["books"] = books, ["bar"] = bar, ["flyEffects"] = new JArray(fly),
                    ["state"] = new JObject
                    {
                        ["level"] = u.Descriptor.Progression.CharacterLevel, ["hp"] = u.HPLeft, ["maxHp"] = u.MaxHP, ["stats"] = stats,
                        ["features"] = new JArray(u.Descriptor.Progression.Features.Enumerable.Select(f => f.Blueprint.AssetGuid).OrderBy(g => g, StringComparer.Ordinal)),
                        ["abilities"] = new JArray(u.Descriptor.Abilities.Enumerable.Select(f => f.Blueprint.AssetGuid).OrderBy(g => g, StringComparer.Ordinal)),
                        ["toggles"] = new JArray(u.Descriptor.ActivatableAbilities.Enumerable.Select(f => f.Blueprint.AssetGuid + (f.IsOn ? "|on" : "")).OrderBy(g => g, StringComparer.Ordinal)),
                        ["equipment"] = new JArray(new[] { body.Armor.MaybeItem, body.PrimaryHand.MaybeItem, body.SecondaryHand.MaybeItem }.Select(it => it?.Blueprint?.AssetGuid ?? "-")),
                        ["grounded"] = u.FlyHeight == 0f,
                    },
                });
            }

            return new JObject { ["party"] = units, ["gameTime"] = Game.Instance.TimeController.GameTime.TotalSeconds, ["area"] = Game.Instance.CurrentlyLoadedArea?.name };
        }

        // The engine's own availability of a shortcut (MechanicActionBarSlot.IsNotAvailable, a protected property).
        private static readonly System.Reflection.PropertyInfo NotAvailable = typeof(MechanicActionBarSlot).GetProperty("IsNotAvailable",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        private static string Sanitized(string reason) => string.IsNullOrEmpty(reason) ? "unknown" : new string(reason.Where(c => c != '|' && c != '"').Take(60).ToArray());

        /// <summary>The party record as the comparison reads it: each member's parts in canonical (unindented) JSON.</summary>
        private static Dictionary<string, SpellStateCheck.Member> Members(JObject record)
        {
            var members = new Dictionary<string, SpellStateCheck.Member>(StringComparer.Ordinal);
            foreach (JObject u in (record?["party"] as JArray ?? new JArray()).OfType<JObject>())
                members[(string)u["unit"]] = new SpellStateCheck.Member
                {
                    Name = (string)u["name"], Books = u["books"]?.ToString(Newtonsoft.Json.Formatting.None), Bar = u["bar"]?.ToString(Newtonsoft.Json.Formatting.None),
                    State = u["state"]?.ToString(Newtonsoft.Json.Formatting.None), FlyEffects = (u["flyEffects"] as JArray ?? new JArray()).Select(e => (string)e).ToArray(),
                };
            return members;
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
            if (!SpellRemoval && flyer != null && product != null)
            {
                Attempt(record, "recoverTakeoff", () => LandIfHeld(flyer));
                for (float t = 0; t < 5 && product.OwnedCount > 0; t += .1f) yield return Seconds(.1f);
            }
            yield return Frames(3);
            bool owned = product != null && Game.Instance.Player != null && Game.Instance.Player.Party.Any(u => product.OwnedAltitude(u).HasValue);
            // A refused load leaves no party: nothing was flown, nothing to land.
            record["refusedLoad"] = (string)trial?["outcome"] == "refused";
            record["grounded"] = (string)trial?["outcome"] == "refused"
                || flyer?.View != null && flyer.FlyHeight == 0f && !owned && (SpellRemoval ? NoFlight() : product != null && product.OwnedCount == 0 && product.PendingReleaseCount == 0);
        }
    }
}
