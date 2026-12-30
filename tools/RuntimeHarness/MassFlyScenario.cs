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

using Kingmaker.UnitLogic.Abilities.Components;

namespace KingmakerFlight.RuntimeHarness
{
    internal sealed partial class ElevationScenario
    {
        private const string OwnMass = "e0b0e5601bd3402fb2025ba9935c2fb6";
        private const string OwnMassBuff = "4b06cfe9f2484ec0973658834ffd4a2c";
        private const string ProviderMass = "fc8b00640b5d409abce2f12678e9a9ac";

        private static long InstanceOfEffect(Buff effect) =>
            effect == null ? 0 : (long)effectSerialOf.GetValue(effect, _ => (object)(++lastEffectSerial));

        private IEnumerator SharedCast(UnitEntityData a, UnitEntityData b, bool baseline, bool dispel)
        {
            var record = new JObject
            {
                ["input"] = "native level-up, injected UnitUseAbility, recipient bar clicks, diagnostic height setup",
                ["baseline"] = baseline, ["provider"] = WithCallOfTheWild,
                ["request"] = result["massRequest"], ["override"] = product.AllowUnsourcedFlight,
                ["graph"] = baseline ? "no Mass Fly request" : product.MassFlyStatus,
            };
            stages.Add(new JObject { ["label"] = "mass-cast", ["record"] = record });
            string expected = WithCallOfTheWild ? ProviderMass : OwnMass;
            string buffId = WithCallOfTheWild ? CotwFlyBuffGuid : OwnMassBuff;
            var ability = ResourcesLibrary.TryGetBlueprint(expected) as BlueprintAbility;
            var area = ability?.ComponentsArray?.OfType<AbilityTargetsAround>().SingleOrDefault();
            record["ability"] = ability?.AssetGuid;
            record["action"] = ability?.ActionType.ToString();
            record["range"] = ability?.Range.ToString();
            record["radius"] = area?.AoERadius.Value;
            record["targets"] = area?.Targets.ToString();
            record["point"] = ability?.CanTargetPoint;
            record["friends"] = ability?.CanTargetFriends;
            record["enemy"] = ability?.CanTargetEnemies;
            // Sprint 24 (F1): the ordinary rehearsal makes no lab request; with the option off Flight offers no Mass Fly and admits
            // no spell flight, and the player's own option turns both on.
            bool ordinary = request.Scenario == "s24-mass-ordinary-open";
            record["ordinary"] = ordinary;
            if (ordinary)
            {
                var wizardList = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<Kingmaker.Blueprints.Classes.Spells.BlueprintSpellList>().SingleOrDefault(l => l.name == "WizardSpellList");
                bool OnWizard7() => wizardList?.SpellsByLevel?.Length > 7 && wizardList.SpellsByLevel[7].Spells.Any(s => s != null && s.AssetGuid == expected);
                // Codex S24 R1-F4: both Mass Fly identities counted in the Wizard's actual seventh-level row.
                JObject Counts() => new JObject
                {
                    ["own"] = wizardList?.SpellsByLevel?.Length > 7 ? wizardList.SpellsByLevel[7].Spells.Count(s => s != null && s.AssetGuid == OwnMass) : -1,
                    ["provider"] = wizardList?.SpellsByLevel?.Length > 7 ? wizardList.SpellsByLevel[7].Spells.Count(s => s != null && s.AssetGuid == ProviderMass) : -1,
                };
                bool Admitted() => (bool?)product.Optional("FlySpellFlightAdmitted") == true;
                var off = new JObject { ["optionBefore"] = product.SpellFlightOption };
                record["optionOff"] = off;
                off["refusal"] = product.SetSpellFlightOption(false);
                off["option"] = product.SpellFlightOption;
                off["onWizard7"] = OnWizard7();
                off["counts"] = Counts();
                off["admitted"] = Admitted();
                off["status"] = product.MassFlyStatus;
                Check("mass ordinary off: with no lab request and the spell-flight option off, no Mass Fly is offered by Flight and no spell flight is admitted",
                    // A null refusal is read as a string (S23's null-token lesson): s24-6 misread it on both stacks.
                    string.IsNullOrEmpty((string)off["refusal"]) && !product.SpellFlightOption && !(bool)off["admitted"]
                    && (WithCallOfTheWild || !(bool)off["onWizard7"]), off);
                var on = new JObject();
                record["optionOn"] = on;
                on["refusal"] = product.SetSpellFlightOption(true);
                on["option"] = product.SpellFlightOption;
                on["onWizard7"] = OnWizard7();
                on["counts"] = Counts();
                on["admitted"] = Admitted();
                on["status"] = product.MassFlyStatus;
                on["guid"] = product.MassFlyGuid;
                Check("mass ordinary on: the player's option offers the stack's one Mass Fly on the seventh-level list and admits its flight",
                    string.IsNullOrEmpty((string)on["refusal"]) && product.SpellFlightOption && (bool)on["admitted"] && (bool)on["onWizard7"]
                    && product.MassFlyGuid == expected, on);
            }
            // Codex S24 R1-F4: since the graduation the provider baseline is the current option-off control (the player's
            // spell-flight option turned off on the ground, so Flight admits no spell flight and recognizes no provider Mass Fly);
            // the historic pre-graduation comparison is the s24-0 record on Sprint 23's head.
            if (baseline)
            {
                record["baselineOptionRefusal"] = product.SetSpellFlightOption(false);
                record["baselineOption"] = product.SpellFlightOption;
                record["baselineAdmitted"] = (bool?)product.Optional("FlySpellFlightAdmitted") == true;
            }
            bool valid = ability != null && area?.Targets == TargetType.Ally && area.AoERadius == new Feet(30)
                && ability.Range == AbilityRange.Close && ability.ActionType == UnitCommand.CommandType.Standard && !ability.IsFullRoundAction
                && product.SpellFlightOption != baseline && !product.AllowUnsourcedFlight
                && (!baseline || string.IsNullOrEmpty((string)record["baselineOptionRefusal"]) && !(bool)record["baselineAdmitted"])
                && (baseline ? WithCallOfTheWild && result["massRequest"] == null
                    : ordinary ? result["massRequest"] == null && product.MassFlyGuid == expected
                    : (string)result["massRequest"] == "requested" && product.MassFlyGuid == expected);
            Check("mass graph: close standard ally area on the requested stack", valid, record);
            if (!valid) yield break;
            var classes = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().ToList();
            var wiz = classes.Single(c => c.name == "WizardClass");
            var sorc = classes.Single(c => c.name == "SorcererClass");
            var pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).First(p => p.name.Contains("Sorcerer"));
            UnitEntityData wizard = null, control = null;
            yield return RecruitBody(pregen, a, Node(a.Position + Vector3.right * 3f), u => wizard = u, record, "prepared");
            yield return RecruitBody(pregen, a, Node(a.Position + AwayFromCamera(a) * 14f), u => control = u, record, "spontaneous");
            if (wizard == null || control == null) { Check("mass learn: caster setup", false, record); yield break; }
            wizard.Stats.Intelligence.BaseValue = 20;
            control.Stats.Charisma.BaseValue = 20;
            Unarmour(wizard, record);
            foreach (var student in new[] { wizard, control })
            {
                bool prepared = student == wizard;
                var cls = prepared ? wiz : sorc;
                int desired = prepared ? 13 : 14;
                var levels = new JArray();
                for (int i = student.Descriptor.Progression.GetClassLevel(cls) + 1; i <= desired; i++)
                    levels.Add(LevelUp(student, cls, i == desired ? ability : null));
                record[prepared ? "wizard" : "sorcerer"] = levels;
            }
            Spellbook book = wizard.Descriptor.GetSpellbook(wiz.Spellbook);
            Spellbook spontaneous = control.Descriptor.GetSpellbook(sorc.Spellbook);
            record["caster"] = wizard.UniqueId;
            record["excluded"] = control.UniqueId;
            record["level"] = book?.CasterLevel;
            record["spontaneousLevel"] = spontaneous?.CasterLevel;
            bool learned = book?.CasterLevel == 13 && spontaneous?.CasterLevel == 14 && book.IsKnown(ability)
                && spontaneous.IsKnown(ability) && book.GetSpellLevel(ability) == 7 && spontaneous.GetSpellLevel(ability) == 7;
            Check("mass learn: Wizard and Sorcerer both learned the seventh level spell", learned, record);
            if (!learned) yield break;

            var known = book.GetKnownSpells(7).Single(s => s.Blueprint == ability);
            book.UpdateAllSlotsSize();
            record["prepared"] = book.Memorize(known);
            RestController.ApplyRest(wizard.Descriptor);
            RestController.ApplyRest(control.Descriptor);
            var slot = book.GetMemorizedSpells(7).Single(s => s.Spell?.Blueprint == ability && s.Available);
            record["spontaneousUses"] = spontaneous.GetSpontaneousSlots(7);
            int Uses() => book.GetAvailableForCastSpellCount(known);
            Buff Effect(UnitEntityData u) => u.Descriptor.Buffs.Enumerable.SingleOrDefault(x => x.Blueprint.AssetGuid == buffId
                && ReferenceEquals(x.Context?.SourceAbility, ability));
            var target = new TargetWrapper(GroundOf(a));
            var subjects = new[] { a, b };
            var party = Game.Instance.Player.Party.ToList();
            record["before"] = Uses();
            record["excludedMetres"] = Vector3.Distance(control.Position, target.Point);
            record["initialEffects"] = party.Count(u => Effect(u) != null);
            var cancel = UnitUseAbility.CreateCastCommand(slot.Spell, target);
            wizard.Commands.Run(cancel);
            yield return null;
            record["cancelActed"] = cancel.IsActed;
            wizard.Commands.InterruptAll();
            yield return Seconds(1.5f);
            record["afterCancel"] = Uses();
            record["cancelEffects"] = party.Count(u => Effect(u) != null);
            Check("mass cancel: no action, resource or effect", !(bool)record["cancelActed"] && (int)record["before"] == 1
                && Uses() == 1 && (int)record["cancelEffects"] == 0, record);
            var command = UnitUseAbility.CreateCastCommand(slot.Spell, target);
            wizard.Commands.Run(command);
            for (float w = 0; w < 20f && !command.IsFinished; w += .1f) yield return Seconds(.1f);
            yield return Seconds(.6f);
            record["result"] = command.Result.ToString();
            record["after"] = Uses();
            // Sprint 24 (s24-0): each recipient's bar as the game builds it when the UI first shows the character (TryToInitialize,
            // as on selection). Without it a recruit's empty bar hid its Fly command on both stacks while the cast, the slot and every
            // effect were correct (the fixture's defect, not the spell's).
            // Every party member (any of them can be a recipient: s24-2's caster was, with an unbuilt bar).
            foreach (var unit in party) unit.UISettings.TryToInitialize(unit);
            record["barsBuilt"] = new JArray(party.Select(u => (u.UISettings.Slots?.Length ?? 0)));
            var recipients = new JArray();
            record["recipients"] = recipients;
            var effects = subjects.Select(Effect).ToArray();
            record["actors"] = new JArray(subjects.Select(u => u.UniqueId));
            foreach (var unit in party)
            {
                var effect = Effect(unit);
                if (effect == null) continue;
                var p = unit.Position - target.Point;
                recipients.Add(new JObject
                {
                    ["id"] = unit.UniqueId, ["owner"] = effect.Owner?.Unit?.UniqueId, ["instance"] = InstanceOfEffect(effect),
                    ["x"] = p.x, ["y"] = p.y, ["z"] = p.z, ["ability"] = effect.Context?.SourceAbility?.AssetGuid,
                    ["caster"] = effect.Context?.MaybeCaster?.UniqueId, ["level"] = effect.Context?.Params?.CasterLevel,
                    ["buff"] = effect.Blueprint.AssetGuid, ["stacking"] = effect.Blueprint.Stacking.ToString(),
                    ["seconds"] = effect.TimeLeft.TotalSeconds, ["end"] = effect.EndTime.Ticks,
                    ["active"] = effect.Active && !effect.IsSuppressed, ["spell"] = effect.IsFromSpell,
                    ["dispel"] = !effect.IsNotDispelable, ["grounded"] = !product.OwnedAltitude(unit).HasValue && unit.FlyHeight == 0f,
                    ["recognized"] = product.FlyEffectIsFlightSource(unit), ["bar"] = product.FlyCommandShown(unit),
                });
            }
            bool cast = command.Result == UnitCommand.ResultType.Success && Uses() == 0 && effects.All(e => e != null)
                && !ReferenceEquals(effects[0], effects[1]) && Effect(control) == null
                && subjects.All(u => product.FlyEffectIsFlightSource(u) != baseline && (product.FlyCommandShown(u) != null) != baseline);
            Check("mass cast: one slot and distinct native recipients with expected eligibility", cast, record);
            yield return Shot("s15-mass-cast");
            if (!cast || baseline) yield break;
            if (!MassSave) scenarioCleanups.Add(new KeyValuePair<string, Action>("mass", () => LandIfHeld(a, b)));
            yield return WithSourceWatch(MassTakeoff(subjects, effects, record), a, b, () => effects[0].Blueprint.name);
            if (!ReachedStep(a, 1.5f) || !ReachedStep(b, 3.5f)) yield break;
            if (MassSave) yield break;
            if (request.Scenario == "s15-mass-formation-open")
            {
                yield return SharedFormation(a, b, wizard, record);
                yield break;
            }
            if (request.Scenario == "s15-mass-turn-open")
            {
                yield return SharedTurn(a, b, wizard, effects, record);
                yield break;
            }
            if (dispel)
            {
                var attempts = new JArray();
                record["attempts"] = attempts;
                yield return SharedDispel(a, wizard, attempts, record);
            }
            else
            {
                record["clock"] = "equal end times shortened to .5 game seconds after timing the unmodified spell";
                record["shortened"] = ShortenEffect(effects[0], .5f) && ShortenEffect(effects[1], .5f);
            }
            var samples = new JArray();
            record["loss"] = samples;
            for (float w = 0; w < 5f; w += .05f)
            {
                samples.Add(new JArray(Time.frameCount, a.FlyHeight, b.FlyHeight, product.FlyDescending(a), product.FlyDescending(b)));
                yield return Seconds(.05f);
            }
            record["afterA"] = InstanceOfEffect(Effect(a));
            record["afterB"] = InstanceOfEffect(Effect(b));
            record["barA"] = product.FlyCommandShown(a);
            record["barB"] = product.FlyCommandShown(b);
            // A dispelled recipient lands while the other flies on: the per-recipient landed state (s24-1).
            Check("mass loss: observe individual descents and each remaining binding", RecipientLanded(a) && Effect(a) == null &&
                (dispel ? ReachedStep(b, 3.5f) && ReferenceEquals(effects[1], product.BoundSourceBuff(b))
                : LandedState(b) && Effect(b) == null), record);
        }

        private IEnumerator SharedDispel(UnitEntityData a, UnitEntityData wizard, JArray attempts, JObject record)
        {
            scenarioCleanups.Add(new KeyValuePair<string, Action>("shared dice", () => ForcedDice.Uninstall(harmony)));
            record["diceInstalled"] = ForcedDice.Install(harmony);
            if (!(bool)record["diceInstalled"]) yield break;
            int before = ForcedDice.Forced;
            yield return DispelAttempts(a, wizard, attempts);
            record["forced"] = ForcedDice.Forced - before;
            ForcedDice.Always = null;
        }

        // Sprint 24 (s24-1): this recipient grounded (measured) and no longer held by Flight. LandedState also requires that
        // nobody at all is airborne, which a shared cast's other recipient legitimately is (B at 3.5 m while A lands).
        private bool RecipientLanded(UnitEntityData unit)
        {
            JObject o = NativeProbe.Unit(unit, product);
            return ScenarioChecks.Grounded(F(o["flyHeight"]), F(o["entityAboveSurface"])) && !product.OwnedAltitude(unit).HasValue;
        }

        private IEnumerator MassTakeoff(UnitEntityData[] units, Buff[] effects, JObject record)
        {
            var steps = new JArray();
            record["steps"] = steps;
            foreach (int index in new[] { 0, 1, 0, 0 })
            {
                var unit = units[index];
                Select(unit);
                yield return Seconds(.4f);
                bool landing = product.OwnedAltitude(unit).HasValue;
                string click = product.ClickFlyCommand(unit);
                yield return Seconds(1.7f);
                if (!landing && ReachedStep(unit, .5f)) product.TrySetAltitude(unit, index == 0 ? 1.5f : 3.5f);
                yield return Seconds(.4f);
                var row = new JObject { ["id"] = unit.UniqueId, ["click"] = click, ["a"] = units[0].FlyHeight, ["b"] = units[1].FlyHeight };
                for (int i = 0; i < units.Length; i++)
                {
                    row["bound" + i] = InstanceOfEffect(product.BoundSourceBuff(units[i]) as Buff);
                    row["bar" + i] = product.FlyCommandShown(units[i]);
                }
                steps.Add(row);
                Check("mass step: command bound to the right recipient", click != null && (landing ? RecipientLanded(unit)
                    : ReferenceEquals(product.BoundSourceBuff(unit), effects[index])), row);
            }
            yield return Shot("s15-mass-independent");
        }
    }
}
