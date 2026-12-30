using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage A ("s13-spell-cast"): the Fly spell through normal character progression and the game's own spell
    /// system, out of combat, grounded throughout. Two recruits of the vanilla sorcerer pregen are used:
    /// <list type="number">
    /// <item>A Wizard: given Wizard levels one at a time through the game's level-up controller (the same actions the
    /// level-up screen commits). At Wizard 5 the level-up offers 3rd-level spells; Fly is chosen there through the
    /// controller's spell selection. It is prepared into a 3rd-level slot (Memorize, then the rest that readies slots).</item>
    /// <item>A cast ordered and then cancelled before it completes spends nothing and applies nothing.</item>
    /// <item>The Wizard casts Fly on the main character (no Wings) as a game command (UnitUseAbility, injected, not physical
    /// input): one prepared slot is spent; the effect is the recognized spell effect with the caster, caster level 5 and at
    /// most 5 minutes left; it is not a flight source in this stage and the target stays on the ground.</item>
    /// <item>A Sorcerer: Sorcerer levels to 6, where the level-up offers its first 3rd-level spell known; Fly is chosen,
    /// and cast on self: one spontaneous 3rd-level use is spent, caster level 6.</item>
    /// <item>Negative control: the spell's buff added directly, with no cast, is not recognized as a Fly effect.</item>
    /// <item>A real Dispel Magic (the game's own spell rule, cast by the Sorcerer at the main character) removes the exact Fly
    /// instance the Wizard's cast applied; failed dispel rolls are recorded and leave it in place.</item>
    /// </list>
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FlySpellCast(UnitEntityData flyer)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-cast", ["record"] = record });
            string flyGuid = product.FlySpellAbilityGuid;
            var fly = flyGuid == null ? null : ResourcesLibrary.TryGetBlueprint(flyGuid) as BlueprintAbility;
            var classes = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().ToList();
            BlueprintCharacterClass wizardClass = classes.FirstOrDefault(c => c.name == "WizardClass");
            BlueprintCharacterClass sorcererClass = classes.FirstOrDefault(c => c.name == "SorcererClass");
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Sorcerer", StringComparison.Ordinal) >= 0);
            string expectedGuid = WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid;
            Check("fly cast setup: the stack's Fly, Wizard and Sorcerer classes and a caster body resolved", fly != null && flyGuid == expectedGuid && wizardClass != null && sorcererClass != null && pregen != null,
                new JObject { ["fly"] = fly?.name, ["flyGuid"] = flyGuid, ["expected"] = expectedGuid, ["pregen"] = pregen?.name, ["flySpell"] = product.FlySpellStatus });
            if (fly == null || wizardClass == null || sorcererClass == null || pregen == null) yield break;

            // 1. The Wizard.
            UnitEntityData wizard = null;
            Vector3 near = flyer.Position + flyer.View.transform.right * 4f;
            yield return RecruitBody(pregen, flyer, near, u => wizard = u, record, "wizard");
            if (wizard == null) { Check("fly cast: a Wizard learns Fly through level-up", false, record); yield break; }
            // Test setup: the body is the sorcerer pregen; a Wizard needs Intelligence 13 for 3rd-level slots, so its base
            // Intelligence is set to 16 before its first Wizard level (recorded).
            int intelligenceBefore = wizard.Stats.Intelligence.BaseValue;
            wizard.Stats.Intelligence.BaseValue = 16;
            record["wizardIntelligence"] = new JObject { ["before"] = intelligenceBefore, ["setTo"] = 16, ["label"] = "test setup" };
            var wizardLevels = new JArray();
            for (int level = 1; level <= 5; level++) wizardLevels.Add(LevelUp(wizard, wizardClass, level == 5 ? fly : null));
            Spellbook wizardBook = wizard.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass == wizardClass);
            JObject final = (JObject)wizardLevels.Last;
            bool learned = wizardBook != null && wizardBook.IsKnown(fly) && wizardBook.GetSpellLevel(fly) == 3 && wizardBook.CasterLevel == 5
                && final.Value<bool>("offeredAtLevel3") && final.Value<bool>("selected");
            Check("fly cast: a Wizard learns Fly through level-up", learned, new JObject
            {
                ["levels"] = wizardLevels, ["spellbook"] = wizardBook?.Blueprint.name, ["casterLevel"] = wizardBook?.CasterLevel,
                ["known"] = wizardBook != null && wizardBook.IsKnown(fly), ["level"] = wizardBook?.GetSpellLevel(fly),
            });
            if (!learned) yield break;

            AbilityData known = wizardBook.GetKnownSpells(3).First(a => a.Blueprint == fly);
            // Opening the spellbook window sizes the slots for the new level (SpellBookToggle); the level-up screen's
            // commit does the same. Then Fly is memorized into a free 3rd-level slot, as the spellbook window does.
            wizardBook.UpdateAllSlotsSize();
            int level3Slots = wizardBook.GetMemorizedSpellSlots(3).Count();
            bool memorized = wizardBook.Memorize(known);
            int beforeRest = wizardBook.GetAvailableForCastSpellCount(known);
            RestController.ApplyRest(wizard.Descriptor);
            SpellSlot slot = wizardBook.GetMemorizedSpells(3).FirstOrDefault(s => s.Spell?.Blueprint == fly && s.Available);
            int prepared = wizardBook.GetAvailableForCastSpellCount(known);
            int failureChance = Rulebook.Trigger(new RuleCalculateArcaneSpellFailureChance(wizard)).Result;
            Check("fly cast: the Wizard prepares Fly in a 3rd-level slot", memorized && beforeRest == 0 && prepared == 1 && slot != null,
                new JObject { ["level3Slots"] = level3Slots, ["memorized"] = memorized, ["availableBeforeRest"] = beforeRest, ["availableAfterRest"] = prepared, ["slotLevel"] = slot?.SpellLevel, ["arcaneSpellFailure"] = failureChance });
            if (slot == null) yield break;

            // 2. A cast ordered and cancelled before its acted point.
            var target = new TargetWrapper(flyer);
            string[] effectsBefore = product.FlyEffects(flyer);
            UnitCommand cancelled = UnitUseAbility.CreateCastCommand(slot.Spell, target);
            wizard.Commands.Run(cancelled);
            yield return null;
            bool startedBeforeCancel = cancelled.IsStarted;
            bool actedBeforeCancel = cancelled.IsActed;
            wizard.Commands.InterruptAll();
            yield return Seconds(1.5f);
            Check("fly cast: a cancelled cast spends nothing and applies nothing",
                !actedBeforeCancel && wizardBook.GetAvailableForCastSpellCount(known) == 1 && product.FlyEffects(flyer).Length == effectsBefore.Length,
                new JObject { ["startedBeforeCancel"] = startedBeforeCancel, ["actedBeforeCancel"] = actedBeforeCancel, ["result"] = cancelled.Result.ToString(),
                    ["available"] = wizardBook.GetAvailableForCastSpellCount(known), ["effects"] = new JArray(product.FlyEffects(flyer)) });

            // 3. The real cast on the main character.
            float heightBefore = flyer.FlyHeight;
            var castsSeen = new List<string>();
            UnitCommand cast = UnitUseAbility.CreateCastCommand(slot.Spell, target);
            wizard.Commands.Run(cast);
            for (float w = 0f; w < 20f && !cast.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            string[] effects = product.FlyEffects(flyer);
            string[] fields = effects.Length == 1 ? effects[0].Split('|') : null;
            double secondsLeft = fields == null ? -1 : double.Parse(fields[4], System.Globalization.CultureInfo.InvariantCulture);
            Buff applied = flyer.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.AssetGuid == (WithCallOfTheWild ? CotwFlyBuffGuid : FlightFlyBuffGuid));
            bool cast1 = cast.IsFinished && cast.Result == UnitCommand.ResultType.Success && wizardBook.GetAvailableForCastSpellCount(known) == 0
                && fields != null && fields[2] == wizard.UniqueId && fields[3] == "5" && secondsLeft > 280 && secondsLeft <= 300
                && fields[5] == "True" && fields[7] == "True" && fields[8] == "True" && applied != null;
            Check("fly cast: the Wizard's cast spends one prepared slot and applies Fly for 5 minutes at caster level 5", cast1, new JObject
            {
                ["result"] = cast.Result.ToString(), ["finished"] = cast.IsFinished, ["availableAfter"] = wizardBook.GetAvailableForCastSpellCount(known),
                ["effects"] = new JArray(effects), ["actionType"] = fly.ActionType.ToString(), ["range"] = fly.Range.ToString(), ["injected"] = "UnitUseAbility command",
                ["caster"] = wizard.UniqueId, ["recipient"] = flyer.UniqueId, ["mainCharacter"] = Game.Instance.Player.MainCharacter.Value?.UniqueId, ["availableBefore"] = 1,
            });
            // Stage B: the effect is the character's flight source, and casting alone does not lift it.
            Check("fly cast: the effect is a flight source and the target stays on the ground until it takes off",
                product.FlyEffectIsFlightSource(flyer) && product.ActiveFlightSource(flyer) != null && flyer.FlyHeight == heightBefore && flyer.FlyHeight == 0f && product.OwnedAltitude(flyer) == null,
                new JObject { ["activeSource"] = product.ActiveFlightSource(flyer), ["flyHeight"] = flyer.FlyHeight });
            yield return Shot("s13-cast-wizard-on-ally");

            // 4. The Sorcerer.
            UnitEntityData sorcerer = null;
            yield return RecruitBody(pregen, flyer, flyer.Position - flyer.View.transform.right * 4f, u => sorcerer = u, record, "sorcerer");
            if (sorcerer == null) { Check("fly cast: a Sorcerer learns Fly through level-up", false, record); yield break; }
            var sorcererLevels = new JArray();
            int start = sorcerer.Descriptor.Progression.GetClassLevel(sorcererClass);
            for (int level = start + 1; level <= 6; level++) sorcererLevels.Add(LevelUp(sorcerer, sorcererClass, level == 6 ? fly : null));
            Spellbook sorcererBook = sorcerer.Descriptor.Spellbooks.FirstOrDefault(b => b.Blueprint.CharacterClass == sorcererClass);
            RestController.ApplyRest(sorcerer.Descriptor);
            JObject sorcererFinal = sorcererLevels.Count == 0 ? new JObject() : (JObject)sorcererLevels.Last;
            bool sorcererLearned = sorcererBook != null && sorcererBook.IsKnown(fly) && sorcererBook.GetSpellLevel(fly) == 3 && sorcererBook.CasterLevel == 6
                && sorcererFinal.Value<bool>("offeredAtLevel3") && sorcererFinal.Value<bool>("selected");
            int usesBefore = sorcererBook?.GetSpontaneousSlots(3) ?? -1;
            Check("fly cast: a Sorcerer learns Fly through level-up", sorcererLearned && usesBefore >= 1, new JObject
            {
                ["startLevel"] = start, ["levels"] = sorcererLevels, ["casterLevel"] = sorcererBook?.CasterLevel, ["level3Uses"] = usesBefore,
            });
            if (!sorcererLearned || usesBefore < 1) yield break;

            AbilityData spontaneous = sorcererBook.GetKnownSpells(3).First(a => a.Blueprint == fly);
            UnitCommand selfCast = UnitUseAbility.CreateCastCommand(spontaneous, new TargetWrapper(sorcerer));
            sorcerer.Commands.Run(selfCast);
            for (float w = 0f; w < 20f && !selfCast.IsFinished; w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            string[] selfEffects = product.FlyEffects(sorcerer);
            string[] selfFields = selfEffects.Length == 1 ? selfEffects[0].Split('|') : null;
            double selfLeft = selfFields == null ? -1 : double.Parse(selfFields[4], System.Globalization.CultureInfo.InvariantCulture);
            Check("fly cast: the Sorcerer's self cast spends one 3rd-level use and applies Fly for 6 minutes at caster level 6",
                selfCast.Result == UnitCommand.ResultType.Success && sorcererBook.GetSpontaneousSlots(3) == usesBefore - 1
                && selfFields != null && selfFields[2] == sorcerer.UniqueId && selfFields[3] == "6" && selfLeft > 340 && selfLeft <= 360,
                new JObject { ["result"] = selfCast.Result.ToString(), ["usesBefore"] = usesBefore, ["usesAfter"] = sorcererBook.GetSpontaneousSlots(3), ["effects"] = new JArray(selfEffects),
                    ["caster"] = sorcerer.UniqueId, ["recipient"] = sorcerer.UniqueId });

            // 5. A real Dispel Magic removes the exact instance.
            var dispels = new DispelLog { HeightNow = () => flyer.FlyHeight };
            var attempts = new JArray();
            EventBus.Subscribe(dispels);
            try
            {
                // The spell's effect resolves on later frames: each attempt is waited for before the next.
                for (int i = 0; i < 12 && flyer.Descriptor.Buffs.Enumerable.Contains(applied); i++)
                {
                    JObject attempt = Cast(sorcerer, flyer, "DispelMagicTarget");
                    int rulesBefore = dispels.Entries.Count;
                    for (float w = 0f; w < 3f && dispels.Entries.Count == rulesBefore; w += 0.1f) yield return Seconds(0.1f);
                    attempt["rules"] = dispels.Entries.Count - rulesBefore;
                    attempt["after"] = flyer.Descriptor.Buffs.Enumerable.Contains(applied) ? "present" : "removed";
                    attempts.Add(attempt);
                }
            }
            finally
            {
                EventBus.Unsubscribe(dispels);
            }

            yield return null;
            var rules = dispels.Entries.Select(e => new JObject { ["success"] = e.Success, ["exact"] = ReferenceEquals(e.Buff, applied), ["ability"] = e.ReasonAbility }).ToList();
            bool removedByDispel = !flyer.Descriptor.Buffs.Enumerable.Contains(applied)
                && dispels.Entries.Count(e => e.Success && ReferenceEquals(e.Buff, applied)) == 1
                && dispels.Entries.Where(e => !e.Success).All(e => ReferenceEquals(e.Buff, applied));
            Check("fly cast: a real Dispel Magic removes the exact Fly instance", removedByDispel && product.FlyEffects(flyer).Length == 0 && flyer.FlyHeight == 0f,
                new JObject { ["attempts"] = attempts, ["rules"] = new JArray(rules), ["failedRolls"] = dispels.Entries.Count(e => !e.Success), ["grounded"] = flyer.FlyHeight == 0f });

            // 6. Negative control: the buff alone, with no spell, is not a Fly effect (added to the main character after the
            // dispel, found as the new instance of that blueprint, then removed).
            BlueprintBuff buffBlueprint = applied.Blueprint;
            var present = new HashSet<Buff>(flyer.Descriptor.Buffs.Enumerable);
            flyer.Descriptor.Buffs.AddBuff(buffBlueprint, wizard, TimeSpan.FromMinutes(1), null);
            yield return null;
            Buff injected = flyer.Descriptor.Buffs.Enumerable.FirstOrDefault(x => x.Blueprint == buffBlueprint && !present.Contains(x));
            bool injectedRecognized = product.FlyEffects(flyer).Length != 0;
            injected?.Remove();
            Check("fly cast: negative control: the buff added without a cast is not recognized", injected != null && !injectedRecognized,
                new JObject { ["injected"] = injected != null, ["recognized"] = injectedRecognized, ["label"] = "direct buff injection (negative control only)" });
        }

        /// <summary>
        /// One level of the class through the game's level-up controller (instant commit, the actions the level-up screen
        /// applies): class, class mechanics, spellbook, attribute and skill points. When a spell is given, the level's spell
        /// selection must offer 3rd-level spells from a list holding it at level 3, and it is chosen there.
        /// </summary>
        private static JObject LevelUp(UnitEntityData unit, BlueprintCharacterClass cls, BlueprintAbility spell,
            Action<LevelUpController, SpellSelectionData, int, JObject> challenge = null)
        {
            var json = new JObject { ["class"] = cls.name };
            try
            {
                LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, instantCommit: true);
                json["classSelected"] = controller.SelectClass(cls, applyMechanics: false);
                controller.ApplyClassMechanics();
                controller.ApplySpellbook();
                while (controller.State.AttributePoints > 0 && controller.SpendAttributePoint(cls.name == "WizardClass" ? StatType.Intelligence : StatType.Charisma)) { }
                controller.ApplySkillPoints();
                json["characterLevel"] = unit.Descriptor.Progression.CharacterLevel;
                json["classLevel"] = unit.Descriptor.Progression.GetClassLevel(cls);
                if (spell == null) return json;
                SpellSelectionData selection = controller.State.SpellSelections.FirstOrDefault(s => s.Spellbook.CharacterClass == cls);
                // Ask the level-up selection's actual menu list. An ability component can retain
                // the old list metadata for learned characters even when that row has no offer.
                if (selection != null)
                {
                    json["flyChoices"] = new JArray(selection.SpellList.GetSpells(3)
                        .Where(x => x != null && (x.AssetGuid == FlightFlyAbilityGuid || x.AssetGuid == CotwFlyAbilityGuid))
                        .Select(x => x.AssetGuid));
                    json["thirdLevelRow"] = selection.LevelCount[3]?.SpellSelections?.Any(x => x == null) == true
                        || (selection.ExtraMaxLevel >= 3 && selection.ExtraSelected?.Any(x => x == null) == true);
                }
                int level = selection?.SpellList.GetLevel(spell) ?? -1;
                BlueprintAbility[] row = selection == null || level < 0 ? null
                    : selection.LevelCount[level]?.SpellSelections ?? (selection.ExtraMaxLevel >= level ? selection.ExtraSelected : null);
                int index = row == null ? -1 : Array.IndexOf(row, null);
                json["listLevel"] = level;
                json["list"] = selection?.SpellList.name;
                json["offeredAtLevel3"] = level == 3 && row != null && index >= 0;
                if (level == 7)
                    json["massChoices"] = new JArray(selection.SpellList.GetSpells(7)
                        .Where(x => x != null && (x.AssetGuid == OwnMass || x.AssetGuid == ProviderMass)).Select(x => x.AssetGuid));
                if (level == 5)
                    json["overlandChoices"] = new JArray(selection.SpellList.GetSpells(5)
                        .Where(x => x != null && (x.AssetGuid == OwnOverland || x.AssetGuid == ProviderOverland)).Select(x => x.AssetGuid));
                json["level3Choices"] = selection == null || level < 0 ? 0 : selection.SpellList.GetSpells(3).Count();
                // Sprint 25 (Codex R1-F6): the fifth-level choices still open (a legal choice remains when Flight's spell is withdrawn).
                if (selection != null && selection.LevelCount.Length > 5)
                {
                    json["level5Choices"] = selection.SpellList.GetSpells(5).Count();
                    json["fifthLevelRow"] = selection.LevelCount[5]?.SpellSelections?.Any(x => x == null) == true;
                }
                if (challenge != null)
                {
                    if (level == 3 && index >= 0) challenge(controller, selection, index, json);
                    return json;
                }
                json["selected"] = index >= 0 && controller.SelectSpell(selection.Spellbook, selection.SpellList, level, spell, index);
            }
            catch (Exception exception)
            {
                json["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return json;
        }
    }
}
