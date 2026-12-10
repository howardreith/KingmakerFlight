using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S06-A native scenario ("s06-pose-bodies", run as "s06-pose-bodies-open"): the hanging-leg hover stance on more than
    /// the fixture's own body, for the owner's visual judgment. Beside the fixture's flyer (a man in armour, the control)
    /// the scenario recruits one female and one male pregenerated character through the game's own recruitment (as the
    /// fixture tool does; nothing is saved), records what each wears, gives each the vanilla Red Draconic Wings and flies
    /// it by the player's commands at 0.5 m and at 3 m: first in the outfit it arrives in, then in a robe (a vanilla robe
    /// item put in its armour slot). Each body and height is sampled at the end of ten frames and photographed. A body
    /// passes only when Flight's own rig poses it (no "unsupported" status) and the legs hang as on the fixture's body; a
    /// body the stance cannot pose is reported with the stance's own reason, never counted as covered. The pregenerated
    /// characters use the game's standard humanoid skeleton; no other body is claimed.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator PoseBodies(UnitEntityData flyer, UnitEntityData ally)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "pose-bodies", ["bodies"] = record });
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);

            BlueprintUnit[] pregens = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None);
            record["pregens"] = new JArray(pregens.Select(p => new JObject
            {
                ["name"] = p.name, ["gender"] = p.Gender.ToString(), ["armour"] = p.Body?.Armor?.name, ["primaryHand"] = p.Body?.PrimaryHand?.name,
            }));
            BlueprintUnit female = pregens.FirstOrDefault(p => p.Gender == Gender.Female && p != flyer.Blueprint && p != ally.Blueprint);
            BlueprintUnit male = pregens.FirstOrDefault(p => p.Gender == Gender.Male && p != flyer.Blueprint && p != ally.Blueprint);
            // A vanilla robe: the first armour-slot item named as one, by name (recorded with its identity).
            List<BlueprintItemArmor> robes = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintItemArmor>()
                .Where(a => a.name.IndexOf("Robe", StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(a => a.name, StringComparer.Ordinal).ToList();
            BlueprintItemArmor robe = robes.FirstOrDefault();
            record["robeCandidates"] = new JArray(robes.Take(12).Select(a => a.name));
            record["robe"] = robe == null ? null : new JObject { ["name"] = robe.name, ["guid"] = robe.AssetGuid };
            record["flyerGender"] = flyer.Gender.ToString();
            Check("pose bodies setup: a female and a male pregenerated character and a vanilla robe item are available, and the stance is enabled",
                female != null && male != null && robe != null && product.HoverPoseEnabled && !product.AllowUnsourcedFlight, record);
            if (female == null || male == null || robe == null) yield break;

            Transform revealPoint = flyer.View.transform;
            Kingmaker.Designers.GameHelper.AddFogOfWarRevealPoint(revealPoint);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("removeBodiesFogRevealPoint", () => Kingmaker.Designers.GameHelper.RemoveFogOfWarRevealPoint(revealPoint)));

            // The control: the fixture's own flyer, as it stands (a man in armour).
            var bodies = new JArray();
            record["results"] = bodies;
            yield return PoseBody(flyer, "male-armour-fixture", bodies);

            // Every body is photographed on the same qualified open spot (run 20261210T003235Z: recruits placed 2.5 m to
            // either side stood under the trees, measured but hidden): whoever was there walks aside first.
            Vector3 spot = GroundOf(flyer);
            Vector3 right = flyer.View.transform.right;
            yield return StepAside(flyer, spot + right * 3f, record, "flyer");
            UnitEntityData woman = null, man = null;
            yield return RecruitBody(female, flyer, spot, u => woman = u, record, "female");
            if (woman != null)
            {
                yield return PoseBody(woman, "female-own-outfit", bodies);
                yield return WearRobe(woman, robe, record, "female");
                yield return PoseBody(woman, "female-robe", bodies);
                yield return StepAside(woman, spot - right * 3f, record, "female");
            }

            yield return RecruitBody(male, flyer, spot, u => man = u, record, "male");
            if (man != null)
            {
                yield return WearRobe(man, robe, record, "male");
                yield return PoseBody(man, "male-robe", bodies);
                // A spell cast while hovering at 0.5 m (owner review of Sprint 06: casting samples with the complete feet's
                // clearance): the sorcerer, in the robe, casts a spell of his own on himself.
                yield return CastWhileHovering(man, record);
            }

            Func<string, JObject> body = tag => bodies.OfType<JObject>().FirstOrDefault(x => (string)x["tag"] == tag);
            foreach (string tag in new[] { "male-armour-fixture", "female-own-outfit", "female-robe", "male-robe" })
            {
                JObject b = body(tag);
                // The outfit the check names is the outfit worn (review of S06-A: a failed equip would otherwise pass as a
                // robe): the robe item in the armour slot for the robe bodies, the fixture's own armour for the control,
                // and for the recruit as it arrives whatever it arrived in, which is not the robe (recorded: no armour item
                // on Flight alone, its blueprint's studded leather with Call of the Wild, run 20261210T030706Z).
                bool outfit = b != null && (tag.EndsWith("-robe", StringComparison.Ordinal) ? (string)b["armour"] == robe.name
                    : tag == "female-own-outfit" ? (string)b["armour"] != robe.name : !string.IsNullOrEmpty((string)b["armour"]));
                if (b != null) b["outfitAsNamed"] = outfit;
                Check("pose bodies: " + tag + " is posed by Flight's own rig and its legs hang beneath the hips at 0.5 m and at 3 m (thighs within 15 degrees of straight down, knees bent at most 30 degrees, feet below the knees, every foot bone clear, nothing drawn up), wearing the outfit named, and landing releases the stance",
                    outfit && (bool?)b["hangsLow"] == true && (bool?)b["hangsHigh"] == true && (bool?)b["releasedOnLanding"] == true, b ?? new JObject { ["missing"] = tag });
            }

            Select(flyer);
            Focus(flyer);
            yield return Seconds(0.5f);
        }

        /// <summary>Takes the caster off, has it cast its first available spell that can target itself, and samples the legs every frame of the cast.</summary>
        private IEnumerator CastWhileHovering(UnitEntityData caster, JObject record)
        {
            var cast = new JObject();
            record["casting"] = cast;
            const string name = "pose bodies: a spell cast while hovering at 0.5 m (the sorcerer in the robe, on himself) keeps the legs hanging, drawn up no further than clearance needs, with every complete foot 5 cm clear on every frame of the cast";
            ActivatableAbility wings = GrantWingsAbility(caster, DiagnoseWings[0][2], "Body-casting");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1f);
            Select(caster);
            FrameCamera(caster);
            CommandOutcome takeoff = Outcome(caster, "ascend", cast, "takeoff");
            yield return Seconds(1.2f);
            // A spell the caster casts on itself. The pregenerated sorcerer arrives knowing no spell (run
            // 20261210T050906Z), so a self-targeted first-level spell is taught to his own spellbook for the test (cast
            // from his own slots, as a spell he had picked would be); if that cannot be cast, the same spell as an ability
            // of its own (no spellbook slot). Each attempt is recorded, with who held the caster's commands while it ran;
            // the first attempt that plays the cast is the one measured.
            cast["ownedAltitude"] = product.OwnedAltitude(caster);
            if (takeoff == null || !takeoff.Accepted)
            {
                Check(name, false, cast);
                yield break;
            }

            var self = new TargetWrapper(caster);
            var attempts = new JArray();
            cast["attempts"] = attempts;
            var samples = new List<JObject>();
            Kingmaker.UnitLogic.Commands.UnitUseAbility command = null;
            foreach (string source in new[] { "taught to the caster's own spellbook for the test", "given as an ability of the caster's for the test", "given for the test (no spellbook slot)" })
            {
                var attempt = new JObject { ["source"] = source };
                attempts.Add(attempt);
                Kingmaker.UnitLogic.Abilities.AbilityData spell = null;
                try
                {
                    Kingmaker.UnitLogic.Spellbook book = caster.Descriptor.Spellbooks.FirstOrDefault();
                    if (book == null && source.StartsWith("taught", StringComparison.Ordinal))
                    {
                        // The recruited pregenerated character has no class level yet (run 20261210T055257Z: no spellbook):
                        // one sorcerer level is given for the test, with its spellbook, rested.
                        Kingmaker.Blueprints.Classes.BlueprintCharacterClass sorcerer = ResourcesLibrary.LibraryObject.GetAllBlueprints()
                            .OfType<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>().FirstOrDefault(x => x.name == "SorcererClass");
                        attempt["classGiven"] = sorcerer?.name;
                        if (sorcerer != null)
                        {
                            caster.Descriptor.Progression.AddClassLevel(sorcerer);
                            book = caster.Descriptor.DemandSpellbook(sorcerer);
                            book.AddCasterLevel();
                            book.Rest();
                        }
                    }

                    attempt["spellbook"] = book?.Blueprint?.name;
                    attempt["casterLevel"] = book?.CasterLevel;
                    foreach (string candidate in new[] { "MageShield", "MageArmor", "TrueStrike", "ExpeditiousRetreat" })
                    {
                        Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility blueprint = ResourcesLibrary.LibraryObject.GetAllBlueprints()
                            .OfType<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility>().FirstOrDefault(x => x.name == candidate);
                        if (blueprint == null) continue;
                        Kingmaker.UnitLogic.Abilities.AbilityData found;
                        if (source.StartsWith("taught", StringComparison.Ordinal))
                        {
                            if (book == null) break;
                            if (!book.IsKnown(blueprint)) book.AddKnown(1, blueprint);
                            found = book.GetAllKnownSpells().FirstOrDefault(x => x.Blueprint == blueprint);
                        }
                        else if (source.StartsWith("given as an ability", StringComparison.Ordinal))
                        {
                            var fact = caster.Descriptor.Abilities.AddFact(blueprint, null) as Kingmaker.UnitLogic.Abilities.Ability;
                            found = fact?.Data;
                        }
                        else
                        {
                            found = new Kingmaker.UnitLogic.Abilities.AbilityData(blueprint, caster.Descriptor);
                        }

                        if (found == null || !found.IsAvailableForCast || !found.CanTarget(self)) continue;
                        spell = found;
                        break;
                    }
                }
                catch (Exception exception)
                {
                    attempt["lookupError"] = exception.GetType().Name + ": " + exception.Message;
                }

                attempt["spell"] = spell?.Blueprint?.name;
                if (spell == null) continue;
                yield return Seconds(0.5f);
                attempt["commandsBefore"] = new JArray(caster.Commands.Raw.Where(x => x != null).Select(x => x.GetType().Name + (x.IsFinished ? " (finished)" : "")));
                var run = new Kingmaker.UnitLogic.Commands.UnitUseAbility(spell, self);
                caster.Commands.Run(run);
                attempt["rightAfterRun"] = new JObject { ["started"] = run.IsStarted, ["finished"] = run.IsFinished, ["result"] = run.Result.ToString(), ["canAct"] = caster.Descriptor.State.CanAct };
                var seen = new List<JObject>();
                var frames = new JArray();
                attempt["firstFrames"] = frames;
                bool shot = false;
                for (float end = Time.realtimeSinceStartup + 8f; Time.realtimeSinceStartup < end && !run.IsFinished;)
                {
                    Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(caster.Position);
                    yield return new WaitForEndOfFrame();
                    if (frames.Count < 6)
                        frames.Add(new JObject { ["started"] = run.IsStarted, ["finished"] = run.IsFinished, ["commands"] = new JArray(caster.Commands.Raw.Where(x => x != null).Select(x => x.GetType().Name)) });
                    if (run.IsStarted && !run.IsFinished)
                    {
                        seen.Add(LegSample(caster));
                        if (!shot && seen.Count >= 8)
                        {
                            shot = true;
                            yield return Shot("body-male-robe-3-casting-0.5m");
                        }
                    }

                    yield return null;
                }

                attempt["finished"] = run.IsFinished;
                attempt["result"] = run.Result.ToString();
                attempt["samples"] = seen.Count;
                command = run;
                samples = seen;
                cast["spell"] = spell.Blueprint.name;
                cast["spellSource"] = source;
                if (run.IsFinished && seen.Count >= 5) break;
                yield return Seconds(1f);
            }

            if (command == null)
            {
                Check(name, false, cast);
                yield break;
            }

            JObject summary = Summary(samples);
            cast["summary"] = summary;
            cast["commandFinished"] = command.IsFinished;
            cast["commandResult"] = command.Result.ToString();
            cast["samples"] = samples.Count;
            Check(name, command.IsFinished && samples.Count >= 5 && AppliedEveryFrame(samples)
                && samples.All(x => HangingOrDrawnUp(x) && F(x["completeFootClearance"]) >= FootClearMinimum && (bool?)x["withheld"] != true
                    && F(x["ownedAltitude"]) == HoverAltitude && Near(F(x["entityAboveGround"]), HoverAltitude, 0.05f)), cast);
            Outcome(caster, "land", cast, "land");
            yield return Seconds(1.5f);
            if (wings != null) wings.IsOn = false;
        }

        /// <summary>Walks a grounded unit off the photographed spot (an ordinary native move), and records where it ended.</summary>
        private IEnumerator StepAside(UnitEntityData unit, Vector3 target, JObject record, string tag)
        {
            var move = new Kingmaker.UnitLogic.Commands.UnitMoveTo(ObstacleAnalyzer.GetNearestNode(target).clampedPosition, 0.3f);
            unit.Commands.Run(move);
            for (float w = 0f; w < 8f && !move.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            record["aside-" + tag] = new JObject { ["result"] = move.Result.ToString(), ["fromTarget"] = HorizontalDistance(unit.Position, target) };
        }

        /// <summary>Spawns the pregenerated character at the given point and recruits it through the game's own recruitment (not saved).</summary>
        private IEnumerator RecruitBody(BlueprintUnit blueprint, UnitEntityData flyer, Vector3 at, Action<UnitEntityData> result, JObject record, string tag)
        {
            var info = new JObject { ["blueprint"] = blueprint.name };
            record["recruit-" + tag] = info;
            UnitEntityData recruit = null;
            try
            {
                Vector3 beside = ObstacleAnalyzer.GetNearestNode(at).clampedPosition;
                UnitEntityData npc = Game.Instance.EntityCreator.SpawnUnit(blueprint, beside, flyer.View.transform.rotation, Game.Instance.State.LoadedAreaState.MainState);
                recruit = Game.Instance.EntityCreator.RecruitNPC(npc, blueprint);
                recruit.GroupId = "<directly-controllable-unit>";
                recruit.UpdateGroup();
            }
            catch (Exception exception)
            {
                info["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            if (recruit == null) yield break;
            UnitEntityData landed = recruit;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landBody-" + tag, () => LandIfHeld(landed)));
            for (float w = 0f; w < 10f && recruit.View == null; w += 0.5f) yield return Seconds(0.5f);
            yield return Seconds(1.5f);
            info["name"] = recruit.CharacterName;
            info["gender"] = recruit.Gender.ToString();
            info["inParty"] = Game.Instance.Player.Party.Contains(recruit);
            info["view"] = recruit.View != null;
            info["armour"] = recruit.Body?.Armor?.MaybeItem?.Blueprint?.name;
            if (recruit.View != null) result(recruit);
        }

        /// <summary>Puts a new item of the robe blueprint in the unit's armour slot (whatever was there is taken out first).</summary>
        private IEnumerator WearRobe(UnitEntityData unit, BlueprintItemArmor robe, JObject record, string tag)
        {
            var info = new JObject { ["before"] = unit.Body?.Armor?.MaybeItem?.Blueprint?.name };
            record["robe-" + tag] = info;
            try
            {
                if (unit.Body.Armor.HasItem) unit.Body.Armor.RemoveItem();
                unit.Body.Armor.InsertItem(robe.CreateEntity());
            }
            catch (Exception exception)
            {
                info["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            yield return Seconds(2f); // the doll is rebuilt with the new outfit
            info["after"] = unit.Body?.Armor?.MaybeItem?.Blueprint?.name;
            info["view"] = unit.View != null;
        }

        /// <summary>One body: grounded still, then by the player's commands at 0.5 m and at 3 m (ten sampled frames and a still each), then landed.</summary>
        private IEnumerator PoseBody(UnitEntityData unit, string tag, JArray into)
        {
            var body = new JObject { ["tag"] = tag, ["name"] = unit.CharacterName, ["gender"] = unit.Gender.ToString(), ["blueprint"] = unit.Blueprint.name, ["armour"] = unit.Body?.Armor?.MaybeItem?.Blueprint?.name };
            into.Add(body);
            ActivatableAbility wings = GrantWingsAbility(unit, DiagnoseWings[0][2], "Body-" + tag);
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1f);
            Select(unit);
            Focus(unit);
            FrameCamera(unit);
            yield return Seconds(1.5f);
            body["source"] = product.ActiveFlightSource(unit);
            yield return Shot("body-" + tag + "-0-grounded");
            CommandOutcome takeoff = Outcome(unit, "ascend", body, "takeoff");
            yield return Seconds(0.8f);
            foreach (float height in new[] { HoverAltitude, ComfortableAltitude })
            {
                string key = height == HoverAltitude ? "low" : "high";
                if (product.OwnedAltitude(unit) != height) body[key + "Set"] = product.TrySetAltitude(unit, height);
                yield return Seconds(1f);
                FrameCamera(unit);
                yield return Seconds(1f);
                var samples = new List<JObject>();
                for (int i = 0; i < 10; i++)
                {
                    Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);
                    yield return new WaitForEndOfFrame();
                    samples.Add(LegSample(unit));
                    yield return null;
                }

                JObject summary = Summary(samples);
                summary["poseStatus"] = product.HoverPoseStatus(unit);
                summary["ownedAltitude"] = product.OwnedAltitude(unit);
                body[key] = summary;
                bool hangs = takeoff != null && takeoff.Accepted && samples.Count == 10 && AppliedEveryFrame(samples)
                    && samples.All(s => Hanging(s) && F(s["fold"]) == 0f && F(s["ownedAltitude"]) == height && Near(F(s["entityAboveGround"]), height, 0.05f));
                body[height == HoverAltitude ? "hangsLow" : "hangsHigh"] = hangs;
                yield return Shot("body-" + tag + (height == HoverAltitude ? "-1-hover-0.5m" : "-2-hover-3m"));
            }

            CommandOutcome land = Outcome(unit, "land", body, "land");
            yield return Seconds(1.5f);
            body["statusAfterLanding"] = product.HoverPoseStatus(unit);
            body["releasedOnLanding"] = land != null && land.Accepted && product.HoverPoseStatus(unit) == "not posed" && !product.OwnedAltitude(unit).HasValue;
            if (wings != null) wings.IsOn = false;
            yield return Seconds(0.5f);
        }
    }
}
