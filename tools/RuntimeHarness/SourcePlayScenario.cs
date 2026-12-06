using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S03-2 native scenario ("s03-source-play"): the Wings source made playable for one humanoid, out of combat. The test
    /// flyer (a Human Fighter 1 without wings) is given the vanilla FeatureWingsDraconicRed inside the isolated copy as test
    /// setup; everything after that is the game's own mechanism and the product's player controls:
    /// <list type="bullet">
    /// <item>without the source, and with the Wings ability toggled off, the player's takeoff is refused;</item>
    /// <item>toggling AbilityWingsDraconicRed on (what the action bar's toggle does) applies BuffWingsDraconicRed, which the
    /// product recognizes;</item>
    /// <item>takeoff, climb, descend and land by the keys (window messages to the game's window while it holds the
    /// foreground), each falling back to the same control path called directly, labelled "api", if a press does not
    /// pass;</item>
    /// <item>toggling the Wings off in flight lands the flyer (free, grounded, released), and it then moves on the ground;</item>
    /// <item>the buff's duration (none expected) and Dispel Magic cast on the airborne flyer: the Wings and the flight stay,
    /// with a Mage Armor buff on the same flyer as the dispellable control.</item>
    /// </list>
    /// The granted feature and the control buff are removed at the end.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string PlayFeature = "FeatureWingsDraconicRed";
        private const string PlayAbility = "AbilityWingsDraconicRed";
        private const string PlayBuff = "BuffWingsDraconicRed";

        private IEnumerator SourcePlay(UnitEntityData flyer, UnitEntityData ally)
        {
            for (float w = 0f; w < 15f && flyer.View != null && flyer.View.MovementAgent.IsReallyMoving; w += 0.1f) yield return Seconds(0.1f);
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            Game.Instance.UI.SelectionManager.SelectUnit(flyer.View, true, true, false);
            yield return Seconds(1f);
            var setup = new JObject
            {
                ["foreground"] = foreground,
                ["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName)),
                ["sourcesReady"] = product.FlightSourcesReady,
                ["sourcesStatus"] = product.FlightSourcesStatus,
                ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
                ["flyerSourceBefore"] = product.ActiveFlightSource(flyer),
            };
            stages.Add(new JObject { ["label"] = "source-play-setup", ["setup"] = setup });
            Check("source play setup: the Wings sources resolved, the developer override is off and the flyer has no source",
                product.FlightSourcesReady && !product.AllowUnsourcedFlight && product.ActiveFlightSource(flyer) == null, setup);

            // 1. No source: the player's takeoff is refused and nothing is written.
            var noSource = new JObject();
            CommandOutcome refused = Outcome(flyer, "ascend", noSource, "ascend");
            noSource["after"] = NativeProbe.Unit(flyer, product);
            Check("source play: without Wings the player's takeoff is refused and nothing changes",
                refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("no flight source") && LandedState(flyer), noSource);

            // 2. Test setup: the vanilla Wings feature, granted inside the isolated copy.
            var grant = new JObject();
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            var granted = feature == null ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            yield return Seconds(1f);
            ActivatableAbility wings = flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            grant["feature"] = feature?.name;
            grant["granted"] = granted != null;
            grant["ability"] = wings?.Blueprint.name;
            grant["isOnAfterGrant"] = wings?.IsOn;
            grant["buffAfterGrant"] = HasBuff(flyer, PlayBuff);
            stages.Add(new JObject { ["label"] = "source-play-grant", ["grant"] = grant });
            if (wings == null)
            {
                Check("source play: the Wings feature granted its activatable ability", false, grant);
                yield break;
            }

            // 3. Toggled off: no buff, and the takeoff is refused.
            wings.IsOn = false;
            yield return Seconds(1f);
            var off = new JObject { ["isOn"] = wings.IsOn, ["buff"] = HasBuff(flyer, PlayBuff), ["source"] = product.ActiveFlightSource(flyer) };
            CommandOutcome offRefused = Outcome(flyer, "ascend", off, "ascend");
            Check("source play: with the Wings toggled off the takeoff is refused",
                !wings.IsOn && !HasBuff(flyer, PlayBuff) && offRefused != null && !offRefused.Accepted && (offRefused.Refusal ?? "").Contains("no flight source") && LandedState(flyer), off);

            // 4. Toggled on: the buff, recognized by the product.
            wings.IsOn = true;
            yield return Seconds(1f);
            Buff buff = FindBuff(flyer, PlayBuff);
            var on = new JObject
            {
                ["isOn"] = wings.IsOn, ["buff"] = buff != null, ["source"] = product.ActiveFlightSource(flyer),
                ["isFromSpell"] = buff?.IsFromSpell, ["isNotDispelable"] = buff?.IsNotDispelable, ["isPermanent"] = buff?.IsPermanent,
                ["timeLeftSeconds"] = buff == null ? (double?)null : buff.TimeLeft.TotalSeconds,
            };
            Check("source play: toggling the Wings ability on applies BuffWingsDraconicRed, recognized by the product",
                wings.IsOn && buff != null && product.ActiveFlightSource(flyer) == PlayBuff, on);
            Check("source play: the Wings buff has no duration (permanent while toggled on)", buff != null && buff.IsPermanent, on);

            // 5. The player controls: keys when they pass, otherwise the same control path directly.
            var controls = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-controls", ["controls"] = controls });
            yield return PlayStep(flyer, NativeKeyboard.PageUp, "ascend", "PageUp", () => ReachedStep(flyer, 3f), controls, "takeoff");
            controls["sourcedFlight"] = product.SourcedFlightOf(flyer);
            Check("source play: takeoff through the player controls with the Wings (airborne at 3 m, recorded against its source)",
                ReachedStep(flyer, 3f) && product.SourcedFlightOf(flyer) == PlayBuff, controls["takeoff"]);
            yield return PlayStep(flyer, NativeKeyboard.PageUp, "ascend", "PageUp", () => ReachedStep(flyer, 4f), controls, "climb");
            Check("source play: climb through the player controls (4 m)", ReachedStep(flyer, 4f), controls["climb"]);
            yield return PlayStep(flyer, NativeKeyboard.PageDown, "descend", "PageDown", () => ReachedStep(flyer, 3f), controls, "descend");
            Check("source play: descend through the player controls (3 m)", ReachedStep(flyer, 3f), controls["descend"]);
            yield return PlayStep(flyer, NativeKeyboard.End, "land", "End", () => LandedState(flyer), controls, "land");
            Check("source play: land through the player controls (grounded and released)", LandedState(flyer), controls["land"]);

            // 6. The source lost in flight: the flyer lands, free, and is not stranded.
            var lost = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-lost", ["lost"] = lost });
            CommandOutcome again = Outcome(flyer, "ascend", lost, "takeoff");
            yield return Seconds(1f);
            lost["airborne"] = NativeProbe.Unit(flyer, product);
            int eventsBefore = product.RecentEvents().Length;
            wings.IsOn = false;
            for (float w = 0f; w < 5f && !LandedState(flyer); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            lost["after"] = NativeProbe.Unit(flyer, product);
            lost["buff"] = HasBuff(flyer, PlayBuff);
            string[] events = product.RecentEvents();
            lost["events"] = new JArray(events.Skip(Math.Max(0, Math.Min(eventsBefore, events.Length) - 2)));
            bool sourceLostEvent = events.Any(e => e.Contains("SourceLost"));
            Check("source play: toggling the Wings off in flight lands the flyer (released as SourceLost, grounded, nothing owned)",
                again != null && again.Accepted && !HasBuff(flyer, PlayBuff) && LandedState(flyer) && sourceLostEvent, lost);
            Vector3 start = flyer.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + flyer.View.transform.forward * 2f).clampedPosition;
            var move = new UnitMoveTo(target, 0.3f);
            flyer.Commands.Run(move);
            for (float w = 0f; w < 8f && !move.IsFinished; w += Time.unscaledDeltaTime) yield return null;
            yield return Seconds(0.5f);
            var moved = new JObject
            {
                ["finished"] = move.IsFinished, ["result"] = move.Result.ToString(), ["commanded"] = HorizontalDistance(start, target),
                ["travelled"] = HorizontalDistance(start, flyer.Position), ["toDestination"] = HorizontalDistance(flyer.Position, target), ["after"] = NativeProbe.Unit(flyer, product),
            };
            lost["groundMove"] = moved;
            Check("source play: after the lost-source landing the flyer moves on the ground (at least 1 m, arrived, grounded)",
                move.IsFinished && move.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success && HorizontalDistance(start, target) >= 1f
                && HorizontalDistance(flyer.Position, target) <= 0.45f && LandedState(flyer), moved);

            // 7. Dispel Magic on the airborne flyer, with a Mage Armor buff as the dispellable control.
            var dispel = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-dispel", ["dispel"] = dispel });
            wings.IsOn = true;
            yield return Seconds(1f);
            CommandOutcome third = Outcome(flyer, "ascend", dispel, "takeoff");
            yield return Seconds(1f);
            dispel["mageArmorCast"] = Cast(ally, flyer, "MageArmor");
            yield return Seconds(2f);
            Buff wingsBefore = FindBuff(flyer, PlayBuff);
            Buff armorBefore = FindBuff(flyer, "MageArmorBuff");
            dispel["before"] = new JObject
            {
                ["wings"] = wingsBefore != null, ["wingsFromSpell"] = wingsBefore?.IsFromSpell, ["wingsNotDispelable"] = wingsBefore?.IsNotDispelable,
                ["mageArmor"] = armorBefore != null, ["mageArmorFromSpell"] = armorBefore?.IsFromSpell, ["airborne"] = product.OwnedAltitude(flyer),
            };
            dispel["dispelCast"] = Cast(ally, flyer, "DispelMagicTarget");
            yield return Seconds(3f);
            dispel["after"] = new JObject
            {
                ["wings"] = HasBuff(flyer, PlayBuff), ["mageArmor"] = HasBuff(flyer, "MageArmorBuff"), ["source"] = product.ActiveFlightSource(flyer),
                ["ownedAltitude"] = product.OwnedAltitude(flyer), ["flyer"] = NativeProbe.Unit(flyer, product),
            };
            Check("source play: Dispel Magic on the airborne flyer leaves the Wings (not from a spell) and the flight intact",
                third != null && third.Accepted && (string)dispel["dispelCast"]?["result"] == "cast" && wingsBefore != null && wingsBefore.IsFromSpell == false
                && HasBuff(flyer, PlayBuff) && product.ActiveFlightSource(flyer) == PlayBuff && product.OwnedAltitude(flyer) == 3f, dispel);

            // Restore: land, remove the control buff and the granted feature (which removes the ability and its buff).
            Outcome(flyer, "land", dispel, "landAtEnd");
            yield return Seconds(1f);
            FindBuff(flyer, "MageArmorBuff")?.Remove();
            wings.IsOn = false;
            if (granted != null) flyer.Descriptor.Progression.Features.RemoveFact(granted);
            yield return Seconds(1f);
            var restore = new JObject
            {
                ["wingsAbility"] = flyer.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility),
                ["wingsBuff"] = HasBuff(flyer, PlayBuff), ["mageArmor"] = HasBuff(flyer, "MageArmorBuff"), ["flyer"] = NativeProbe.Unit(flyer, product),
            };
            stages.Add(new JObject { ["label"] = "source-play-restore", ["restore"] = restore });
            Check("source play: the granted Wings and the control buff were removed and the flyer is grounded",
                !(bool)restore["wingsAbility"] && !(bool)restore["wingsBuff"] && !(bool)restore["mageArmor"] && LandedState(flyer), restore);
        }

        /// <summary>One control step: the key when it passes the per-press rule, otherwise the same command directly ("api").</summary>
        private IEnumerator PlayStep(UnitEntityData flyer, byte key, string command, string keyName, Func<bool> expected, JObject into, string label)
        {
            var step = new JObject { ["key"] = keyName, ["command"] = command };
            into[label] = step;
            var keyStep = new KeyStepResult();
            yield return KeyStep(key, keyName, KeyWait, expected, step, keyStep);
            if (keyStep.Status == "pass")
            {
                step["route"] = "key";
                yield break;
            }

            step["keyStatus"] = keyStep.Status;
            step["route"] = "api";
            if (!expected())
            {
                Outcome(flyer, command, step, "api");
                yield return Seconds(KeyWait);
            }

            step["reached"] = expected();
        }

        private static Buff FindBuff(UnitEntityData unit, string name) => unit.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.name == name);

        private static bool HasBuff(UnitEntityData unit, string name) => FindBuff(unit, name) != null;

        /// <summary>Casts an installed ability from the caster at the target through the game's own spell rule.</summary>
        private static JObject Cast(UnitEntityData caster, UnitEntityData target, string abilityName)
        {
            var json = new JObject { ["ability"] = abilityName, ["caster"] = caster?.CharacterName };
            try
            {
                BlueprintAbility blueprint = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>().FirstOrDefault(b => b.name == abilityName);
                if (blueprint == null || caster == null)
                {
                    json["result"] = "not found";
                    return json;
                }

                var data = new AbilityData(blueprint, caster.Descriptor);
                RuleCastSpell rule = Rulebook.Trigger(new RuleCastSpell(data, target));
                json["guid"] = blueprint.AssetGuid;
                json["result"] = rule.Success ? "cast" : "failed";
                json["spellLevel"] = data.SpellLevel;
            }
            catch (Exception exception)
            {
                json["result"] = "error: " + exception.GetType().Name + ": " + exception.Message;
            }

            return json;
        }
    }
}
