using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.LevelUp;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Fixture tool ("s00-make-fixture"): creates the mod-free development fixture inside the disposable, profile-isolated
    /// copy. It starts a new vanilla campaign the way the game's own MainMenu.FastStartNewGame does, with a melee-armed
    /// pregenerated character, waits for ordinary play (letting cutscenes run and ending any dialogue), recruits a second
    /// melee-armed pregenerated character through the game's own recruitment (EntityCreator.RecruitNPC), and saves one
    /// manual save into the run-owned profile, certified only as a complete archive. Only vanilla blueprints are used; no product or harness state is saved
    /// (the product never takes off here). The launcher copies the save out only under supervision.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator MakeFixture()
        {
            BlueprintRoot root = BlueprintRoot.Instance;
            BlueprintUnit[] pregens = root.CharGen.GetPregens(DlcType.None);
            var melee = pregens.Where(IsMeleePregen).ToList();
            result["pregens"] = new JArray(pregens.Select(p => new JObject { ["name"] = p.name, ["melee"] = IsMeleePregen(p) }));
            Check("fixture: two melee-armed pregenerated characters are available", melee.Count >= 2, result["pregens"]);
            if (melee.Count < 2) yield break;

            // MainMenu.FastStartNewGame with a chosen pregen: the default new-game preset, chargen committed at once.
            Game.NewGamePreset = root.NewGamePreset;
            var unit = new ChargenUnit(melee[0]);
            EventBus.RaiseEvent(delegate(IUIStartChargen h) { h.HandleStartChargen(unit); });
            Game.Instance.UI.LevelUpController.SelectAlignment(Kingmaker.Enums.Alignment.NeutralGood);
            Game.Instance.UI.LevelUpController.SelectName("Flight Tester");
            Game.Instance.UI.LevelUpController.SelectVoice(root.CharGen.MaleVoices.First());
            Game.Instance.UI.LevelUpController.Commit();
            evidence.Event("new-game", new JObject { ["preset"] = root.NewGamePreset?.name, ["pregen"] = melee[0].name, ["newGameUnit"] = Game.NewGameUnit?.Blueprint?.name });

            // MainMenu enters the game from the chargen UI's completion callback; without the chargen window that callback
            // does not arrive, so the game is entered the way MainMenu itself does (EnterGame(Game.LoadNewGame)) once the
            // new-game unit is set and nothing has started loading.
            yield return Seconds(3f);
            if (!LoadingProcess.Instance.IsLoadingInProcess && Game.Instance.CurrentlyLoadedArea == null)
            {
                MainMenu menu = UnityEngine.Object.FindObjectOfType<MainMenu>();
                bool ready = menu != null && Game.NewGameUnit != null && Game.NewGameUnit.Blueprint == melee[0];
                evidence.Event("enter-game", new JObject { ["menu"] = menu != null, ["newGameUnit"] = Game.NewGameUnit?.Blueprint?.name, ["entered"] = ready });
                if (ready) menu.EnterGame(Game.Instance.LoadNewGame);
            }

            // Ordinary play: area loaded, default mode. Cutscenes are waited for; a dialogue is ended (no choice is made).
            var modes = new JArray();
            float began = Time.realtimeSinceStartup;
            GameModeType? last = null;
            float dialogSince = -1f;
            while (Time.realtimeSinceStartup - began < 600f)
            {
                GameModeType? mode = Game.Instance?.CurrentMode;
                if (mode != last)
                {
                    modes.Add(new JObject { ["t"] = Math.Round(Time.realtimeSinceStartup - began, 1), ["mode"] = mode?.ToString() });
                    last = mode;
                    dialogSince = mode == GameModeType.Dialog ? Time.realtimeSinceStartup : -1f;
                }

                bool loaded = !LoadingProcess.Instance.IsLoadingInProcess && Game.Instance.CurrentlyLoadedArea != null && Game.Instance.Player?.MainCharacter.Value?.View != null;
                if (loaded && mode == GameModeType.Dialog && dialogSince > 0f && Time.realtimeSinceStartup - dialogSince > 5f)
                {
                    Game.Instance.DialogController.StopDialog();
                    modes.Add(new JObject { ["t"] = Math.Round(Time.realtimeSinceStartup - began, 1), ["action"] = "dialogue ended without a choice" });
                    dialogSince = Time.realtimeSinceStartup;
                }

                if (loaded && mode == GameModeType.Default && Time.realtimeSinceStartup - began > 20f && Game.Instance.SaveManager.IsSaveAllowed()) break;
                yield return null;
            }

            result["newGameModes"] = modes;
            flyer = Game.Instance.Player.MainCharacter.Value;
            bool playing = Game.Instance.CurrentMode == GameModeType.Default && flyer?.View != null;
            Check("fixture: new game entered ordinary play", playing, new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea?.name, ["modes"] = modes });
            if (!playing) yield break;
            yield return Seconds(2f);

            // Recruit melee-armed pregens beside the main character through the game's own recruitment until a second party
            // member has a melee threat hand (each recruit's hand state is recorded).
            var recruits = new JArray();
            result["recruits"] = recruits;
            for (int i = 1; i < melee.Count && Game.Instance.Player.Party.Count(u => u.View != null && u.GetThreatHand() != null) < 2; i++)
            {
                Vector3 beside = ObstacleAnalyzer.GetNearestNode(flyer.Position + flyer.View.transform.right * (2f * i)).clampedPosition;
                UnitEntityData npc = Game.Instance.EntityCreator.SpawnUnit(melee[i], beside, flyer.View.transform.rotation, Game.Instance.State.LoadedAreaState.MainState);
                UnitEntityData ally = Game.Instance.EntityCreator.RecruitNPC(npc, melee[i]);
                ally.GroupId = "<directly-controllable-unit>";
                ally.UpdateGroup();
                yield return Seconds(2f);
                // A pregen's starting gear comes from the chargen pipeline, not from spawning: a recruited pregen arrives
                // empty-handed. Give it a new item of the main character's own melee weapon blueprint (a vanilla item).
                string equipped = null;
                var weapon = flyer.Body?.PrimaryHand?.MaybeItem?.Blueprint;
                if (ally.GetThreatHand() == null && weapon != null)
                {
                    ally.Body.PrimaryHand.InsertItem(weapon.CreateEntity());
                    equipped = weapon.name;
                }

                float waited = 0f;
                while (waited < 10f && (ally.View == null || ally.GetThreatHand() == null))
                {
                    waited += 0.5f;
                    yield return Seconds(0.5f);
                }

                JObject hands = Hands(ally, melee[i].name, waited);
                hands["equippedCopyOf"] = equipped;
                recruits.Add(hands);
            }

            yield return Seconds(1f);
            var party = Game.Instance.Player.Party.Select(u => new JObject { ["name"] = u.CharacterName, ["blueprint"] = u.Blueprint.name, ["melee"] = u.GetThreatHand() != null, ["view"] = u.View != null }).ToList();
            int armed = Game.Instance.Player.Party.Count(u => u.View != null && u.GetThreatHand() != null);
            Check("fixture: two melee-armed humanoids in the party, out of combat", armed >= 2 && !Game.Instance.Player.IsInCombat, new JArray(party));
            yield return Shot("f01-party");
            if (armed < 2) yield break;

            // One manual save into the run-owned profile (profile isolation redirected SavePath before the menu). The game
            // saves only in ordinary play (SaveManager.IsSaveAllowed); the prologue can start another dialogue or cutscene
            // at any moment, so wait for permission (ending a dialogue without a choice) before the attempt; a permission
            // wait that expires fails and ends the tool. The game writes the save on its own copy of the SaveInfo, so a
            // candidate is observed on disk (a new manual save file whose size has stopped changing) and then validated
            // affirmatively as a complete archive (ScenarioChecks.FixtureArchiveProblem). Exactly one save request is ever
            // made: a request whose outcome is not observed within the wait is indeterminate (it may still complete), so
            // the tool stops and fails rather than retrying into a possible second save.
            string saves = Path.Combine(request.ProfileDir, SaveManager.SaveFolderName);
            string[] existing = Directory.GetFiles(saves);
            string path = null;
            var attempt = new JObject();
            result["saveAttempt"] = attempt;
            float waitedForPermission = 0f;
            while (waitedForPermission < 120f && !SaveAllowedNow())
            {
                if (Game.Instance.CurrentMode == GameModeType.Dialog && waitedForPermission > 0f && waitedForPermission % 5f < 0.5f) Game.Instance.DialogController.StopDialog();
                waitedForPermission += 0.5f;
                yield return Seconds(0.5f);
            }

            attempt["mode"] = Game.Instance.CurrentMode.ToString();
            attempt["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed();
            attempt["waitedForPermission"] = waitedForPermission;
            if (!SaveAllowedNow())
            {
                attempt["outcome"] = "failed: no save permission within 120 s; no save requested";
            }
            else
            {
                SaveInfo save = Game.Instance.SaveManager.CreateNewSave(ScenarioChecks.FixtureSaveName);
                Game.Instance.SaveGame(save);
                attempt["saveRequested"] = true;
                long lastSize = -1;
                int stable = 0;
                for (float saving = 0f; saving < 60f && stable < 4; saving += 0.5f)
                {
                    yield return Seconds(0.5f);
                    string written = ScenarioChecks.NewFiles(existing, Directory.GetFiles(saves)).FirstOrDefault(ScenarioChecks.IsFixtureManualSave);
                    long size = written == null ? -1 : new FileInfo(written).Length;
                    stable = written != null && size > 0 && size == lastSize && !LoadingProcess.Instance.IsLoadingInProcess ? stable + 1 : 0;
                    lastSize = size;
                    if (stable >= 4) path = written;
                }

                attempt["candidate"] = path;
                attempt["outcome"] = path != null ? "candidate observed; validated below" : "failed: the request's outcome is indeterminate (no settled save within 60 s); stopped without retrying";
            }

            // After completion: the folder no longer changing, then the complete set of new files is recorded.
            bool folderSettled = false;
            yield return SaveFolderSettled(saves, existing, 60f, ok => folderSettled = ok);
            List<string> newFiles = ScenarioChecks.NewFiles(existing, Directory.GetFiles(saves));
            List<string> newSaves = newFiles.Where(f => f.EndsWith(".zks", StringComparison.OrdinalIgnoreCase)).ToList();
            string archiveProblem = path == null ? "no candidate save" : ArchiveProblem(path);
            bool saved = folderSettled && ScenarioChecks.FixtureSaveCertified(newSaves, path, request.ProfileDir) && archiveProblem == null;
            result["fixtureSave"] = new JObject
            {
                ["archive"] = archiveProblem ?? "complete: header.json, player.json and party.json present and intact; header names " + ScenarioChecks.FixtureSaveName,
                ["path"] = path, ["bytes"] = saved ? new FileInfo(path).Length : 0, ["sha256"] = saved ? Evidence.Sha256(path) : null, ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["folderSettled"] = folderSettled, ["newFiles"] = new JArray(newFiles), ["newSaveFiles"] = new JArray(newSaves),
            };
            Check("fixture: one manual save written inside the run profile", saved, result["fixtureSave"]);
            result["productEvents"] = new JArray(product.RecentEvents());
        }

        /// <summary>The produced file validated as a complete fixture save archive; null when it is one.</summary>
        private static string ArchiveProblem(string path)
        {
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (Exception exception) { return "unreadable: " + exception.Message; }
            return ScenarioChecks.FixtureArchiveProblem(bytes, json => (string)JObject.Parse(json)["Name"]);
        }

        private static bool SaveAllowedNow() =>
            Game.Instance.CurrentMode == GameModeType.Default && Game.Instance.SaveManager.IsSaveAllowed() && !LoadingProcess.Instance.IsLoadingInProcess;

        /// <summary>
        /// Waits (bounded) until no save can still be in progress: no loading process and the save folder's new files
        /// (names and sizes, temporary files included) unchanged over four consecutive half-second observations.
        /// </summary>
        private static IEnumerator SaveFolderSettled(string saves, string[] existing, float limitSeconds, Action<bool> done)
        {
            string last = null;
            int stable = 0;
            for (float waited = 0f; waited < limitSeconds; waited += 0.5f)
            {
                string state = string.Join("|", ScenarioChecks.NewFiles(existing, Directory.GetFiles(saves)).Select(f => f + ":" + SizeOrMissing(f)));
                stable = !LoadingProcess.Instance.IsLoadingInProcess && state == last ? stable + 1 : 0;
                last = state;
                if (stable >= 4)
                {
                    done(true);
                    yield break;
                }

                yield return Seconds(0.5f);
            }

            done(false);
        }

        private static long SizeOrMissing(string file)
        {
            try { return new FileInfo(file).Exists ? new FileInfo(file).Length : -1; }
            catch (IOException) { return -1; }
        }

        private static JObject Hands(UnitEntityData unit, string blueprint, float waited)
        {
            var hand = unit.Body?.PrimaryHand;
            return new JObject
            {
                ["blueprint"] = blueprint, ["name"] = unit.CharacterName, ["waited"] = waited, ["view"] = unit.View != null,
                ["threatHand"] = unit.GetThreatHand() != null, ["handsEnabled"] = unit.Body?.HandsAreEnabled,
                ["primaryItem"] = hand?.MaybeItem?.Blueprint?.name, ["primaryWeaponMelee"] = hand?.MaybeWeapon?.Blueprint?.IsMelee,
                ["activeSet"] = unit.Body?.CurrentHandEquipmentSetIndex,
            };
        }

        private static bool IsMeleePregen(BlueprintUnit pregen)
        {
            var weapon = pregen?.Body?.PrimaryHand as BlueprintItemWeapon;
            return weapon != null && weapon.IsMelee;
        }
    }
}
