using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Rest;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 25 (G1), `s25-overland-open`: Overland Flight in ordinary play (no lab request). With the player's spell-flight option
    /// off Flight offers no Overland Flight of its own and admits no spell flight; on, the stack's one Overland Flight (Flight's on
    /// Flight alone, the provider's with Call of the Wild) is on the Wizard's fifth-level row and admitted. A Wizard 9 learns and
    /// prepares it; an ally cannot be chosen; one cast on the caster spends one slot and gives the caster nine hours; the caster's
    /// own Fly command takes off at 40 feet per move (unarmoured, light load), and it lands.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string OwnOverland = "b1bb9cc01fdd442fb70d7c6c7b7d9cbf";
        private const string OwnOverlandBuff = "a92f759556bc4999a4443d72d3b5c31f";
        private const string ProviderOverland = "3433e2f772c647df9bf0ac09d0a483d9";

        private IEnumerator OverlandCast(UnitEntityData a, UnitEntityData b)
        {
            var record = new JObject
            {
                ["input"] = "native level-up, injected UnitUseAbility on the caster, the caster's Fly bar clicks",
                ["provider"] = WithCallOfTheWild, ["request"] = result["massRequest"], ["status"] = (string)product.Optional("OverlandFlightStatus"),
            };
            stages.Add(new JObject { ["label"] = "overland25", ["record"] = record });
            string expected = WithCallOfTheWild ? ProviderOverland : OwnOverland;
            string buffId = WithCallOfTheWild ? CotwFlyBuffGuid : OwnOverlandBuff;
            var ability = ResourcesLibrary.TryGetBlueprint(expected) as BlueprintAbility;
            var wizardList = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintSpellList>().SingleOrDefault(l => l.name == "WizardSpellList");
            JObject Counts() => new JObject
            {
                ["own"] = wizardList?.SpellsByLevel?.Length > 5 ? wizardList.SpellsByLevel[5].Spells.Count(s => s != null && s.AssetGuid == OwnOverland) : -1,
                ["provider"] = wizardList?.SpellsByLevel?.Length > 5 ? wizardList.SpellsByLevel[5].Spells.Count(s => s != null && s.AssetGuid == ProviderOverland) : -1,
            };
            bool Admitted() => (bool?)product.Optional("FlySpellFlightAdmitted") == true;

            record["ability"] = ability?.AssetGuid;
            record["range"] = ability?.Range.ToString();
            record["self"] = ability?.CanTargetSelf;
            record["friends"] = ability?.CanTargetFriends;
            record["point"] = ability?.CanTargetPoint;
            record["guid"] = (string)product.Optional("OverlandFlightGuid");
            bool graph = ability != null && ability.Range == AbilityRange.Personal && ability.CanTargetSelf && !ability.CanTargetFriends && !ability.CanTargetPoint
                && (string)record["guid"] == expected && result["massRequest"] == null && !product.AllowUnsourcedFlight;
            Check("overland graph: the stack's one Overland Flight is a personal spell on the caster alone, no lab request", graph, record);
            if (!graph) yield break;

            var off = new JObject();
            record["optionOff"] = off;
            off["refusal"] = product.SetSpellFlightOption(false);
            off["option"] = product.SpellFlightOption;
            off["admitted"] = Admitted();
            off["counts"] = Counts();
            off["status"] = (string)product.Optional("OverlandFlightStatus");
            int wantProvider = WithCallOfTheWild ? 1 : 0;
            Check("overland off: with the option off Flight offers no Overland Flight of its own and admits no spell flight",
                string.IsNullOrEmpty((string)off["refusal"]) && !product.SpellFlightOption && !(bool)off["admitted"]
                && (int)off["counts"]["own"] == 0 && (int)off["counts"]["provider"] == wantProvider, off);
            var on = new JObject();
            record["optionOn"] = on;
            on["refusal"] = product.SetSpellFlightOption(true);
            on["option"] = product.SpellFlightOption;
            on["admitted"] = Admitted();
            on["counts"] = Counts();
            on["status"] = (string)product.Optional("OverlandFlightStatus");
            Check("overland on: the player's option offers the stack's one Overland Flight on the fifth-level row and admits its flight",
                string.IsNullOrEmpty((string)on["refusal"]) && product.SpellFlightOption && (bool)on["admitted"]
                && (int)on["counts"]["own"] == (WithCallOfTheWild ? 0 : 1) && (int)on["counts"]["provider"] == wantProvider, on);

            var classes = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().ToList();
            var wiz = classes.Single(c => c.name == "WizardClass");
            var pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).First(p => p.name.Contains("Sorcerer"));
            UnitEntityData wizard = null;
            yield return RecruitBody(pregen, a, Node(a.Position + Vector3.right * 3f), u => wizard = u, record, "overland");
            if (wizard == null) { Check("overland learn: caster setup", false, record); yield break; }
            wizard.Stats.Intelligence.BaseValue = 20;
            Unarmour(wizard, record);
            var levels = new JArray();
            for (int i = wizard.Descriptor.Progression.GetClassLevel(wiz) + 1; i <= 9; i++) levels.Add(LevelUp(wizard, wiz, i == 9 ? ability : null));
            record["wizard"] = levels;
            Spellbook book = wizard.Descriptor.GetSpellbook(wiz.Spellbook);
            record["level"] = book?.CasterLevel;
            bool learned = book?.CasterLevel == 9 && book.IsKnown(ability) && book.GetSpellLevel(ability) == 5;
            Check("overland learn: a Wizard 9 learned the fifth-level spell through the level-up selection", learned, record);
            if (!learned) yield break;

            var known = book.GetKnownSpells(5).Single(s => s.Blueprint == ability);
            book.UpdateAllSlotsSize();
            record["prepared"] = book.Memorize(known);
            RestController.ApplyRest(wizard.Descriptor);
            var slot = book.GetMemorizedSpells(5).Single(s => s.Spell?.Blueprint == ability && s.Available);
            int Uses() => book.GetAvailableForCastSpellCount(known);
            Buff Effect(UnitEntityData u) => u.Descriptor.Buffs.Enumerable.SingleOrDefault(x => x.Blueprint.AssetGuid == buffId
                && ReferenceEquals(x.Context?.SourceAbility, ability));
            record["before"] = Uses();
            record["allyTargetable"] = slot.Spell.CanTarget(new TargetWrapper(a));
            record["selfTargetable"] = slot.Spell.CanTarget(new TargetWrapper(wizard));
            Check("overland ally: an ally cannot be chosen and the caster can", !(bool)record["allyTargetable"] && (bool)record["selfTargetable"], record);

            var command = UnitUseAbility.CreateCastCommand(slot.Spell, new TargetWrapper(wizard));
            wizard.Commands.Run(command);
            for (float w = 0; w < 20f && !command.IsFinished; w += .1f) yield return Seconds(.1f);
            yield return Seconds(.6f);
            var effect = Effect(wizard);
            record["result"] = command.Result.ToString();
            record["after"] = Uses();
            record["seconds"] = effect?.TimeLeft.TotalSeconds;
            record["caster"] = effect?.Context?.MaybeCaster?.UniqueId == wizard.UniqueId;
            record["casterLevel"] = effect?.Context?.Params?.CasterLevel;
            record["onAlly"] = Effect(a) != null || Effect(b) != null;
            wizard.UISettings.TryToInitialize(wizard);
            record["recognized"] = product.FlyEffectIsFlightSource(wizard);
            record["bar"] = product.FlyCommandShown(wizard);
            bool cast = command.Result == UnitCommand.ResultType.Success && (int)record["before"] == 1 && Uses() == 0 && effect != null
                && (bool)record["caster"] && (int?)record["casterLevel"] == 9 && Math.Abs(((double?)record["seconds"] ?? 0) - 9 * 3600) < 30
                && !(bool)record["onAlly"] && (bool)record["recognized"] && record["bar"]?.Type == JTokenType.String;
            Check("overland cast: one slot, nine hours on the caster alone, recognized with its own Fly command", cast, record);
            if (!cast) yield break;

            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("overland", () => LandIfHeld(wizard, a)));
            Select(wizard);
            yield return Seconds(.4f);
            record["takeoff"] = product.ClickFlyCommand(wizard);
            yield return WaitFor("overland takeoff", 8, () => product.OwnedAltitude(wizard).HasValue && !wizard.View.MovementAgent.IsReallyMoving);
            yield return Seconds(1f);
            record["height"] = product.OwnedAltitude(wizard);
            record["speed"] = product.FlySpellSpeedOf(wizard);
            record["barFlying"] = product.FlyCommandShown(wizard);
            Check("overland fly: the caster takes off on its own command at Overland Flight's 40 feet per move (4.064 m/s)",
                record["takeoff"]?.Type == JTokenType.String && product.OwnedAltitude(wizard).HasValue
                && Math.Abs(((float?)record["speed"] ?? 0f) - 4.064f) < .001f, record);
            record["land"] = product.ClickFlyCommand(wizard);
            yield return WaitFor("overland landing", 10, () => RecipientLanded(wizard));
            record["effectAfterLanding"] = Effect(wizard) != null;
            Check("overland land: the caster lands on its own command and the spell goes on", RecipientLanded(wizard) && (bool)record["effectAfterLanding"], record);
            evidence.WriteJson("overland25", record);
        }
    }
}
