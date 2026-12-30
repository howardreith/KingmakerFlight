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

        // Codex S25 R2 (R1-F5): a command outcome "name|decision|text" taken only when its decision is exactly the one asked for.
        private static bool Outcome(JToken outcome, string decision, string text)
        {
            string[] parts = ((string)outcome ?? "").Split('|');
            return parts.Length >= 3 && parts[1] == decision && parts[2].StartsWith(text, StringComparison.Ordinal);
        }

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
            record["effectInstance"] = InstanceOfEffect(effect);
            record["groundedAfterCast"] = RecipientLanded(wizard);
            wizard.UISettings.TryToInitialize(wizard);
            record["recognized"] = product.FlyEffectIsFlightSource(wizard);
            record["bar"] = product.FlyCommandShown(wizard);
            bool cast = command.Result == UnitCommand.ResultType.Success && (int)record["before"] == 1 && Uses() == 0 && effect != null
                && (bool)record["caster"] && (int?)record["casterLevel"] == 9 && Math.Abs(((double?)record["seconds"] ?? 0) - 9 * 3600) < 30
                && !(bool)record["onAlly"] && (bool)record["recognized"] && record["bar"]?.Type == JTokenType.String && (bool)record["groundedAfterCast"];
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
            // Codex S25 R1-F5: the engine's own speed reading and the exact effect carrying the flight.
            record["nativeSpeed"] = wizard.CurrentSpeedMps;
            record["elevation"] = Elevation(wizard);
            record["carrier"] = wizard.FlyHeight;
            record["boundInstance"] = InstanceOfEffect(product.BoundSourceBuff(wizard) as Buff);
            record["barFlying"] = product.FlyCommandShown(wizard);
            Check("overland fly: the caster takes off on its own command at Overland Flight's 40 feet per move (4.064 m/s)",
                Outcome(record["takeoff"], "TakeOff", "taking off") && Math.Abs(((float?)record["height"] ?? 0f) - .5f) < .01f
                && Math.Abs(((float?)record["elevation"] ?? 0f) - .5f) < .05f && Math.Abs(((float?)record["carrier"] ?? 0f) - .5f) < .01f
                && Math.Abs(((float?)record["speed"] ?? 0f) - 4.064f) < .001f && Math.Abs(((float?)record["nativeSpeed"] ?? 0f) - 4.064f) < .01f
                && (long?)record["boundInstance"] == (long?)record["effectInstance"], record);
            record["land"] = product.ClickFlyCommand(wizard);
            yield return WaitFor("overland landing", 10, () => RecipientLanded(wizard));
            record["effectAfterLanding"] = Effect(wizard) != null;
            record["instanceAfterLanding"] = InstanceOfEffect(Effect(wizard));
            record["elevationAfterLanding"] = Elevation(wizard);
            Check("overland land: the caster lands on its own command and the spell goes on", Outcome(record["land"], "Land", "landing")
                && Math.Abs(((float?)record["elevationAfterLanding"] ?? 1f)) < .05f
                && RecipientLanded(wizard) && (bool)record["effectAfterLanding"] && (long?)record["instanceAfterLanding"] == (long?)record["effectInstance"], record);

            // The Sorcerer's access: a Sorcerer 10 learns it at the fifth level through the level-up selection.
            var sorc = classes.Single(c => c.name == "SorcererClass");
            UnitEntityData sorcerer = null;
            yield return RecruitBody(pregen, a, Node(a.Position + Vector3.left * 3f), u => sorcerer = u, record, "overland-sorcerer");
            var sorcLevels = new JArray();
            // Codex S25 R1-F6: with the option off to level 10 (Flight's own spell not offered; the provider's is its own), then on for level 11.
            record["sorcererOptionOff"] = product.SetSpellFlightOption(false);
            Spellbook sorcBook = null;
            if (sorcerer != null)
            {
                sorcerer.Stats.Charisma.BaseValue = 20;
                for (int i = sorcerer.Descriptor.Progression.GetClassLevel(sorc) + 1; i <= 10; i++) sorcLevels.Add(LevelUp(sorcerer, sorc, i == 10 ? ability : null));
                sorcBook = sorcerer.Descriptor.GetSpellbook(sorc.Spellbook);
                record["knownWithOptionOff"] = sorcBook != null && sorcBook.IsKnown(ability);
                record["sorcererOptionOn"] = product.SetSpellFlightOption(true);
                sorcLevels.Add(LevelUp(sorcerer, sorc, WithCallOfTheWild ? null : ability));
            }
            record["sorcerer"] = sorcLevels;
            record["sorcererLevel"] = sorcBook?.CasterLevel;
            record["knownAfterReenable"] = sorcBook != null && sorcBook.IsKnown(ability) && sorcBook.GetSpellLevel(ability) == 5;
            Check("overland sorcerer: with the option off a Sorcerer 10 is offered Flight's spell only where it is the provider's; after re-enabling, a Sorcerer 11 knows it at level 5",
                sorcBook != null && sorcBook.CasterLevel == 11 && string.IsNullOrEmpty((string)record["sorcererOptionOff"]) && string.IsNullOrEmpty((string)record["sorcererOptionOn"])
                && (bool)record["knownWithOptionOff"] == WithCallOfTheWild && (bool)record["knownAfterReenable"], record);

            // Medium armour: Overland Flight's 30 feet per move (3.048 m/s).
            var armoured = new JObject();
            record["armoured"] = armoured;
            yield return WearMediumArmour(wizard, armoured);
            armoured["takeoff"] = product.ClickFlyCommand(wizard);
            yield return WaitFor("armoured takeoff", 8, () => product.OwnedAltitude(wizard).HasValue && !wizard.View.MovementAgent.IsReallyMoving);
            yield return Seconds(1f);
            armoured["speed"] = product.FlySpellSpeedOf(wizard);
            armoured["nativeSpeed"] = wizard.CurrentSpeedMps;
            Check("overland armour: in medium armour the caster flies at Overland Flight's 30 feet per move (3.048 m/s)",
                armoured["mediumArmour"]?["armour"]?.Type == JTokenType.String && product.OwnedAltitude(wizard).HasValue && Outcome(armoured["takeoff"], "TakeOff", "taking off")
                && Math.Abs(((float?)armoured["speed"] ?? 0f) - 3.048f) < .001f && Math.Abs(((float?)armoured["nativeSpeed"] ?? 0f) - 3.048f) < .01f, armoured);

            // A dispel at 3 m: the protected descent lands the caster without injury and the effect is gone.
            var dispel = new JObject();
            record["dispel"] = dispel;
            dispel["climb"] = product.TrySetAltitude(wizard, 3f);
            yield return WaitFor("overland at 3 m", 10, () => Math.Abs((product.OwnedAltitude(wizard) ?? 0f) - 3f) < .02f && !wizard.View.MovementAgent.IsReallyMoving);
            dispel["heightBefore"] = product.OwnedAltitude(wizard);
            int hpBefore = wizard.Descriptor.HPLeft;
            var attempts = new JArray();
            dispel["attempts"] = attempts;
            yield return SharedDispel(wizard, a, attempts, dispel);
            yield return WaitFor("dispelled descent", 12, () => RecipientLanded(wizard) && !product.FlyDescending(wizard));
            dispel["landed"] = RecipientLanded(wizard);
            dispel["effectAfter"] = Effect(wizard) != null;
            dispel["hpChange"] = wizard.Descriptor.HPLeft - hpBefore;
            dispel["report"] = product.FlyDescentLast;
            Check("overland dispel: a dispel at 3 m lands the caster by the protected descent, uninjured, the effect gone",
                (bool?)attempts.Last?["success"] == true && (bool?)attempts.Last?["descendingAfter"] == true && (bool)dispel["landed"]
                && !(bool)dispel["effectAfter"] && (int)dispel["hpChange"] == 0 && ((string)dispel["report"] ?? "").Contains("|Dispelled|from 3.00|landed|"), dispel);
            // Codex S25 R1-F7: the natural end. The Sorcerer, rested, casts it on itself, takes off, and its effect is let run out:
            // the protected descent lands it, uninjured, the effect gone.
            var expiry = new JObject();
            record["expiry"] = expiry;
            if (sorcerer != null && sorcBook != null && sorcBook.IsKnown(ability))
            {
                RestController.ApplyRest(sorcerer.Descriptor);
                var spontaneous = sorcBook.GetKnownSpells(5).SingleOrDefault(sp => sp.Blueprint == ability);
                expiry["usesBefore"] = spontaneous == null ? -1 : sorcBook.GetAvailableForCastSpellCount(spontaneous);
                if (spontaneous != null)
                {
                    var cast2 = UnitUseAbility.CreateCastCommand(spontaneous, new TargetWrapper(sorcerer));
                    sorcerer.Commands.Run(cast2);
                    for (float w = 0; w < 20f && !cast2.IsFinished; w += .1f) yield return Seconds(.1f);
                    yield return Seconds(.6f);
                    expiry["result"] = cast2.Result.ToString();
                    expiry["usesAfter"] = sorcBook.GetAvailableForCastSpellCount(spontaneous);
                }
                Buff own = Effect(sorcerer);
                expiry["seconds"] = own?.TimeLeft.TotalSeconds;
                expiry["casterLevel"] = own?.Context?.Params?.CasterLevel;
                sorcerer.UISettings.TryToInitialize(sorcerer);
                Select(sorcerer);
                yield return Seconds(.4f);
                expiry["takeoff"] = product.ClickFlyCommand(sorcerer);
                scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("overland expiry", () => LandIfHeld(sorcerer, a)));
                yield return WaitFor("sorcerer takeoff", 8, () => product.OwnedAltitude(sorcerer).HasValue && !sorcerer.View.MovementAgent.IsReallyMoving);
                expiry["climb"] = product.TrySetAltitude(sorcerer, 3f);
                yield return WaitFor("sorcerer at 3 m", 10, () => Math.Abs((product.OwnedAltitude(sorcerer) ?? 0f) - 3f) < .02f && !sorcerer.View.MovementAgent.IsReallyMoving);
                expiry["heightBefore"] = product.OwnedAltitude(sorcerer);
                int hpBeforeExpiry = sorcerer.Descriptor.HPLeft;
                expiry["shortened"] = ShortenEffect(own, .5f);
                yield return WaitFor("expired descent", 12, () => RecipientLanded(sorcerer) && !product.FlyDescending(sorcerer));
                expiry["landed"] = RecipientLanded(sorcerer);
                expiry["effectAfter"] = Effect(sorcerer) != null;
                expiry["hpChange"] = sorcerer.Descriptor.HPLeft - hpBeforeExpiry;
                expiry["report"] = product.FlyDescentLast;
            }
            Check("overland expiry: the Sorcerer's own cast (ten hours at level 11), run out at 3 m, lands it by the protected descent, uninjured, the effect gone",
                (string)expiry["result"] == "Success" && (int?)expiry["usesAfter"] == (int?)expiry["usesBefore"] - 1
                && Math.Abs(((double?)expiry["seconds"] ?? 0) - 11 * 3600) < 30 && (int?)expiry["casterLevel"] == 11
                && Outcome(expiry["takeoff"], "TakeOff", "taking off") && Math.Abs(((float?)expiry["heightBefore"] ?? 0f) - 3f) < .02f
                && (bool?)expiry["shortened"] == true && (bool?)expiry["landed"] == true && (bool?)expiry["effectAfter"] == false
                && (int?)expiry["hpChange"] == 0 && ((string)expiry["report"] ?? "").Contains("|Expired|from 3.00|landed|"), expiry);
            evidence.WriteJson("overland25", record);
        }
    }
}
