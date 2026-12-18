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
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 13 stage B ("s13-fly-play-open"), outdoors and out of combat: the recipient's Fly command in ordinary play. A
    /// Wizard recruit casts Fly on the main character (no Wings); then:
    /// <list type="bullet">
    /// <item>the command shows on the recipient's bar (not the caster's), with its next order and the spell's time left,
    /// and can never be stored in a slot (a drag is turned into an empty slot);</item>
    /// <item>the player's ascend command (the keys' path) takes off on the spell and climbs; the command is lit airborne
    /// and lands, the spell going on;</item>
    /// <item>with Red Wings granted and on as well: the generic ascend takes off on the Wings (the documented fallback), the
    /// Fly command refuses to land that Wings flight, and after landing the Fly command takes off on the spell;</item>
    /// <item>a Sorcerer recruit with its own Fly flies at the same time on its own command, independently, and casts Fly on
    /// the Wizard while airborne (an airborne spell); both land; ground speeds are their own again.</item>
    /// </list>
    /// Clicks are the slots' own clicks (injected), not physical pointer input.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private IEnumerator FlyPlay(UnitEntityData a)
        {
            var record = new JObject();
            stages.Add(new JObject { ["label"] = "fly-play", ["record"] = record });
            UnitEntityData sorcerer = null;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landFlyPlay", () => { LandIfHeld(a); if (sorcerer != null) LandIfHeld(sorcerer); }));
            Unarmour(a, record);
            // The main character's ground speed before the cast and with the spell on, still on the ground (an observation:
            // a stack's own Fly may change the ground speed; Flight changes it only while airborne on the spell).
            record["groundBeforeCast"] = a.CurrentSpeedMps;
            UnitEntityData wizard = null;
            yield return CastFlyWithWizard(a, record, w => wizard = w);
            Select(a);
            Focus(a);
            yield return Seconds(1f);
            record["groundWithSpell"] = a.CurrentSpeedMps;

            // 1. The command on the recipient's bar only, and never stored.
            string shown = product.FlyCommandShown(a), onCaster = wizard == null ? "no caster" : product.FlyCommandShown(wizard);
            var bar = new JObject { ["recipient"] = shown, ["caster"] = onCaster };
            record["bar"] = bar;
            Check("fly play: the recipient's bar shows the Fly command with its next order and the spell's time left; the caster's bar does not",
                wizard != null && shown != null && shown.Contains("|Fly|Click to take off to 0.5 m on the Fly spell.") && shown.Contains(" left.|False") && onCaster == null, bar);
            if (shown == null) yield break;
            int index = int.Parse(shown.Split('|')[0]);
            int refusedBefore = product.FlyCommandStoresRefused;
            bar["storedAs"] = product.StoreFlyCommandForTest(a, index);
            bar["storesRefused"] = product.FlyCommandStoresRefused - refusedBefore;
            bar["afterStore"] = product.FlyCommandShown(a);
            Check("fly play: the command is never stored in the character's slots (the game's store of it keeps an empty slot) and still shows",
                (string)bar["storedAs"] == "MechanicActionBarSlotEmpty" && (int)bar["storesRefused"] == 1 && product.FlyCommandShown(a) != null, bar);

            // 1b. The same command through the game's UI (Codex R1-F5, R1-F10).
            UnitEntityData other = Game.Instance.Player.Party.FirstOrDefault(u => u != a && u != wizard);
            yield return FlyCommandUi(a, wizard, other, record);

            // 2. The player's ascend command (no Wings): takeoff on the spell, a climb, the lit command, and its landing.
            var generic = new JObject();
            record["generic"] = generic;
            CommandOutcome up = Outcome(a, "ascend", generic, "takeoff");
            yield return Seconds(1.2f);
            generic["onSpell"] = product.FlyingOnSpell(a);
            CommandOutcome climb = Outcome(a, "ascend", generic, "climb");
            yield return Seconds(1.2f);
            generic["lit"] = product.FlyCommandShown(a);
            string[] effectBefore = product.FlyEffects(a);
            generic["landClick"] = product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            string[] effectAfter = product.FlyEffects(a);
            Check("fly play: with no Wings the player's ascend takes off on the spell and climbs; the command is lit airborne and lands, the spell going on",
                up != null && up.Accepted && climb != null && climb.Accepted && (bool)generic["onSpell"] && ((string)generic["lit"] ?? "").EndsWith("|True")
                && ((string)generic["landClick"] ?? "").Contains("|Land|") && product.OwnedAltitude(a) == null && effectBefore.Length == 1 && effectAfter.Length == 1
                && effectBefore[0].Split('|')[9] == effectAfter[0].Split('|')[9], generic);

            // 3. Wings and Fly together.
            var both = new JObject();
            record["both"] = both;
            ActivatableAbility wings = GrantWingsAbility(a, DiagnoseWings[0][2], "fly-play");
            if (wings != null && !wings.IsOn) wings.IsOn = true;
            yield return Seconds(1.5f);
            both["sources"] = new JArray(product.ActiveSourceNames(a));
            CommandOutcome onWings = Outcome(a, "ascend", both, "genericTakeoff");
            yield return Seconds(1.2f);
            both["genericSource"] = product.SourcedFlightOf(a);
            both["commandWhileOnWings"] = product.ClickFlyCommand(a);
            yield return Seconds(0.5f);
            both["stillOnWings"] = product.OwnedAltitude(a).HasValue && !product.FlyingOnSpell(a);
            Outcome(a, "land", both, "landWings");
            yield return Seconds(1.5f);
            both["commandTakeoff"] = product.ClickFlyCommand(a);
            yield return Seconds(1.2f);
            both["commandSource"] = product.SourcedFlightOf(a);
            both["onSpell"] = product.FlyingOnSpell(a);
            Check("fly play: with Wings and Fly both on, the generic ascend takes off on the Wings, the Fly command refuses that flight, and after landing the Fly command takes off on the spell",
                wings != null && onWings != null && onWings.Accepted && ((string)both["genericSource"] ?? "").StartsWith("BuffWings", StringComparison.Ordinal)
                && ((string)both["commandWhileOnWings"] ?? "").Contains("|Refuse|") && (bool)both["stillOnWings"]
                && ((string)both["commandTakeoff"] ?? "").Contains("|TakeOff|") && (bool)both["onSpell"], both);
            product.ClickFlyCommand(a);
            yield return Seconds(1.5f);
            // 3b. The Wings toolbar beside the spell, through the game's UI (Codex R1-F4).
            yield return WingsToolbarBesideFly(a, wings, record);
            if (wings != null) wings.IsOn = false;
            yield return Seconds(1f);

            // 4. A second, independent spell flyer that casts while airborne.
            var second = new JObject();
            record["second"] = second;
            string flyGuid = product.FlySpellAbilityGuid;
            var fly = flyGuid == null ? null : ResourcesLibrary.TryGetBlueprint(flyGuid) as BlueprintAbility;
            BlueprintCharacterClass sorcererClass = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintCharacterClass>().FirstOrDefault(c => c.name == "SorcererClass");
            BlueprintUnit pregen = BlueprintRoot.Instance.CharGen.GetPregens(DlcType.None).FirstOrDefault(p => p.name.IndexOf("Sorcerer", StringComparison.Ordinal) >= 0);
            yield return RecruitBody(pregen, a, a.Position - a.View.transform.right * 4f, u => sorcerer = u, second, "sorcerer");
            Spellbook book = null;
            AbilityData known = null;
            if (sorcerer != null && fly != null && sorcererClass != null)
            {
                for (int level = 1; level <= 6; level++) LevelUp(sorcerer, sorcererClass, level == 6 ? fly : null);
                book = sorcerer.Descriptor.Spellbooks.FirstOrDefault(sb => sb.Blueprint.CharacterClass == sorcererClass);
                RestController.ApplyRest(sorcerer.Descriptor);
                known = book?.GetKnownSpells(3).FirstOrDefault(k => k.Blueprint == fly);
            }

            if (known != null)
            {
                UnitCommand self = UnitUseAbility.CreateCastCommand(known, new TargetWrapper(sorcerer));
                sorcerer.Commands.Run(self);
                for (float w = 0f; w < 20f && !self.IsFinished; w += 0.1f) yield return Seconds(0.1f);
                yield return Seconds(0.5f);
                second["selfCast"] = self.Result.ToString();
            }

            // The recruit's bar is built when the UI first shows the character (TryToInitialize, as on selection).
            sorcerer?.UISettings.TryToInitialize(sorcerer);
            // Each one's ground speed just before its takeoff: after landing it is that again.
            float groundS = sorcerer?.CurrentSpeedMps ?? 0f;
            float groundA = a.CurrentSpeedMps;
            second["clickA"] = product.ClickFlyCommand(a);
            second["clickS"] = sorcerer == null ? null : product.ClickFlyCommand(sorcerer);
            yield return Seconds(1.5f);
            string tokenA = product.SourcedFlightOf(a), tokenS = sorcerer == null ? null : product.SourcedFlightOf(sorcerer);
            second["tokens"] = new JArray(tokenA, tokenS);
            second["airSpeeds"] = new JArray(a.CurrentSpeedMps, sorcerer?.CurrentSpeedMps ?? 0f);
            Check("fly play: a second character's own Fly takes off on its own command at the same time, on its own effect, both at 60 ft",
                sorcerer != null && product.FlyingOnSpell(a) && product.FlyingOnSpell(sorcerer) && tokenA != null && tokenS != null && tokenA != tokenS
                && Math.Abs(a.CurrentSpeedMps - 6.096f) < 0.01f && Math.Abs(sorcerer.CurrentSpeedMps - 6.096f) < 0.01f, second);

            var airborneCast = new JObject();
            record["airborneCast"] = airborneCast;
            float heightBefore = product.OwnedAltitude(sorcerer) ?? -1f;
            int usesBefore = book?.GetSpontaneousSlots(3) ?? -1;
            if (known != null && wizard != null && usesBefore > 0)
            {
                UnitCommand onWizard = UnitUseAbility.CreateCastCommand(known, new TargetWrapper(wizard));
                sorcerer.Commands.Run(onWizard);
                for (float w = 0f; w < 25f && !onWizard.IsFinished; w += 0.1f) yield return Seconds(0.1f);
                yield return Seconds(0.5f);
                airborneCast["result"] = onWizard.Result.ToString();
            }

            airborneCast["usesBefore"] = usesBefore;
            airborneCast["usesAfter"] = book?.GetSpontaneousSlots(3) ?? -1;
            airborneCast["heightBefore"] = heightBefore;
            airborneCast["heightAfter"] = product.OwnedAltitude(sorcerer) ?? -1f;
            airborneCast["wizardEffects"] = wizard == null ? null : new JArray(product.FlyEffects(wizard));
            Check("fly play: the airborne Sorcerer casts Fly on the Wizard (one use spent), staying airborne on its own spell",
                (string)airborneCast["result"] == "Success" && (int)airborneCast["usesAfter"] == usesBefore - 1 && product.FlyingOnSpell(sorcerer)
                && Math.Abs((float)airborneCast["heightAfter"] - heightBefore) < 0.01f && wizard != null && product.FlyEffects(wizard).Length == 1, airborneCast);

            var landed = new JObject { ["a"] = product.ClickFlyCommand(a), ["s"] = sorcerer == null ? null : product.ClickFlyCommand(sorcerer) };
            yield return Seconds(1.5f);
            landed["groundA"] = new JArray(groundA, a.CurrentSpeedMps);
            landed["groundS"] = new JArray(groundS, sorcerer?.CurrentSpeedMps ?? 0f);
            record["landed"] = landed;
            Check("fly play: both land on their commands; on the ground each moves at its own ground speed again",
                product.OwnedAltitude(a) == null && sorcerer != null && product.OwnedAltitude(sorcerer) == null
                && Math.Abs(a.CurrentSpeedMps - groundA) < 0.01f && Math.Abs(sorcerer.CurrentSpeedMps - groundS) < 0.01f, landed);
        }
    }
}
