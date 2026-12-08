using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-1 acceptance scenario ("s05-source-stack"), run with Flight alone and with the owner's installed Call of the Wild:
    /// two independently selectable Wings users on the repaired build, out of combat. A (Red Draconic Wings) takes off
    /// through the player controls and holds 3 m through an ordinary move order; B (Demon Wings) takes off and lands while A
    /// stays up; an unrelated Wings-named buff, and B's own Wings suppressed by the game's buff suppression, do not start
    /// flight; A's Wings turned off land A alone while B stays up. Grease spawned between A airborne and B grounded holds B
    /// and not A, and holds A after its landing (membership recorded apart from saves and immunities). The game's own AC rule
    /// for a melee attack by a wingless attacker shows the Wings bonus once (+3 with Wings on against Wings off), the same
    /// grounded and airborne: Flight adds none, and the stack's own bonus (vanilla dodge, or Call of the Wild's flying
    /// bonus) applies once.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string LookalikeBuffGuid = "25699a90ed3299e438b6fd5548930809"; // a Wings buff outside the 14 (Call of the Wild names it "angel wings")

        private IEnumerator SourceStack(UnitEntityData a, UnitEntityData b)
        {
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            UnityModManager.ModEntry cotw = UnityModManager.FindMod("CallOfTheWild");
            ActivatableAbility wingsA = GrantWingsAbility(a, DiagnoseWings[0][2], "A");
            ActivatableAbility wingsB = GrantWingsAbility(b, DiagnoseWings[1][2], "B");
            if (wingsA != null) wingsA.IsOn = true;
            if (wingsB != null) wingsB.IsOn = true;
            yield return Seconds(1f);
            var setup = new JObject
            {
                ["foreground"] = foreground,
                ["callOfTheWild"] = cotw == null ? null : new JObject { ["version"] = cotw.Info.Version, ["active"] = cotw.Active },
                ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
                ["sourcesStatus"] = product.FlightSourcesStatus,
                ["a"] = Diagnose(a, wingsA),
                ["b"] = Diagnose(b, wingsB),
            };
            stages.Add(new JObject { ["label"] = "stack-setup", ["setup"] = setup });
            bool ready = wingsA != null && wingsB != null && !product.AllowUnsourcedFlight && product.ActiveFlightSource(a) != null && product.ActiveFlightSource(b) != null;
            Check("stack setup: A and B each have active Wings the product recognizes, the developer override off", ready, setup);
            if (!ready) yield break;

            // 1. A takes off and holds 3 m through an ordinary move order.
            var steps = new JObject();
            stages.Add(new JObject { ["label"] = "stack-steps", ["steps"] = steps });
            Select(a);
            CommandOutcome takeoffA = Outcome(a, "ascend", steps, "takeoffA");
            yield return Seconds(2.5f);
            steps["aAfterTakeoff"] = NativeProbe.Unit(a, product);
            Check("stack: A took off to 3 m on its Wings through the player controls", takeoffA != null && takeoffA.Accepted && Near(product.OwnedAltitude(a), 3f), steps);
            yield return AirborneMove(a, 3f, 3f);

            // 2. B takes off and lands while A stays at 3 m.
            Select(b);
            CommandOutcome takeoffB = Outcome(b, "ascend", steps, "takeoffB");
            yield return Seconds(2.5f);
            steps["bAirborne"] = product.OwnedAltitude(b);
            CommandOutcome landB = Outcome(b, "land", steps, "landB");
            yield return Seconds(3f);
            steps["bLanded"] = LandedUnit(b);
            steps["aDuringB"] = product.OwnedAltitude(a);
            Check("stack: B took off and landed on its own while A stayed at 3 m", takeoffB != null && takeoffB.Accepted && Near((float?)steps["bAirborne"], 3f)
                && landB != null && landB.Accepted && (bool)steps["bLanded"] && Near(product.OwnedAltitude(a), 3f), steps);

            // 3. Not a source: an unrelated Wings-named buff (B's own Wings off), then B's own Wings suppressed by the game.
            var lookalike = new JObject();
            steps["lookalike"] = lookalike;
            wingsB.IsOn = false;
            yield return Seconds(1f);
            var lookalikeBlueprint = ResourcesLibrary.TryGetBlueprint(LookalikeBuffGuid) as BlueprintBuff;
            Buff applied = lookalikeBlueprint == null ? null : b.Descriptor.Buffs.AddBuff(lookalikeBlueprint, b, TimeSpan.FromMinutes(10), null);
            if (applied != null) scenarioCleanups.Add(new KeyValuePair<string, Action>("removeLookalikeBuff", () => { if (b.Descriptor.Buffs.Enumerable.Contains(applied)) applied.Remove(); }));
            yield return Seconds(1f);
            lookalike["buff"] = lookalikeBlueprint?.name;
            lookalike["diagnosis"] = Diagnose(b, wingsB);
            CommandOutcome lookalikeTakeoff = Outcome(b, "ascend", lookalike, "takeoff");
            yield return Seconds(0.5f);
            lookalike["grounded"] = LandedUnit(b);
            if (applied != null && b.Descriptor.Buffs.Enumerable.Contains(applied)) applied.Remove();
            Check("stack: an unrelated Wings buff does not start flight", applied != null && lookalikeTakeoff != null && !lookalikeTakeoff.Accepted
                && (lookalikeTakeoff.Refusal ?? "").Contains("no flight source") && (bool)lookalike["grounded"], lookalike);

            var suppressed = new JObject();
            steps["suppressed"] = suppressed;
            wingsB.IsOn = true;
            yield return Seconds(1f);
            Buff ownB = b.Descriptor.Buffs.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == "3c958be25ab34dc448569331488bee27");
            UnitPartBuffSuppress suppress = ownB == null ? null : b.Ensure<UnitPartBuffSuppress>();
            if (suppress != null)
            {
                BlueprintBuff suppressedBlueprint = ownB.Blueprint;
                suppress.Suppress(suppressedBlueprint);
                scenarioCleanups.Add(new KeyValuePair<string, Action>("releaseSuppressedWings", () => b.Get<UnitPartBuffSuppress>()?.Release(suppressedBlueprint)));
            }

            yield return Seconds(1f);
            suppressed["isSuppressed"] = ownB?.IsSuppressed;
            suppressed["diagnosis"] = Diagnose(b, wingsB);
            CommandOutcome suppressedTakeoff = Outcome(b, "ascend", suppressed, "takeoff");
            yield return Seconds(0.5f);
            suppressed["grounded"] = LandedUnit(b);
            if (suppress != null) suppress.Release(ownB.Blueprint);
            yield return Seconds(1f);
            suppressed["recognizedAfterRelease"] = product.ActiveFlightSource(b);
            Check("stack: B's own Wings, suppressed by the game, do not start flight, and count again once released", ownB != null && ownB.IsSuppressed == false
                && (bool?)suppressed["isSuppressed"] == true && suppressedTakeoff != null && !suppressedTakeoff.Accepted && (suppressedTakeoff.Refusal ?? "").Contains("no flight source")
                && (bool)suppressed["grounded"] && (string)suppressed["recognizedAfterRelease"] != null, suppressed);

            // 4. A's Wings turned off land A alone; B stays up.
            var loss = new JObject();
            steps["loss"] = loss;
            Select(b);
            CommandOutcome takeoffB2 = Outcome(b, "ascend", loss, "takeoffB");
            yield return Seconds(2.5f);
            loss["aBefore"] = product.OwnedAltitude(a);
            loss["bBefore"] = product.OwnedAltitude(b);
            wingsA.IsOn = false;
            yield return Seconds(3f);
            loss["aLanded"] = LandedUnit(a);
            loss["bAfter"] = product.OwnedAltitude(b);
            loss["events"] = new JArray(product.RecentEvents().Reverse().Take(8));
            Check("stack: losing A's Wings landed A alone, and B stayed at 3 m", takeoffB2 != null && takeoffB2.Accepted && Near((float?)loss["aBefore"], 3f)
                && (bool)loss["aLanded"] && Near(product.OwnedAltitude(b), 3f), loss);
            Outcome(b, "land", loss, "landB");
            yield return Seconds(3f);
            wingsA.IsOn = true;
            yield return Seconds(1f);

            // 5. Grease between A airborne and B grounded: membership follows Flight's state; saves and immunities recorded apart.
            var hazard = new JObject();
            steps["hazard"] = hazard;
            Select(a);
            Outcome(a, "ascend", hazard, "takeoffA");
            yield return Seconds(2.5f);
            if (saveLog == null)
            {
                saveLog = new SaveLog();
                EventBus.Subscribe(saveLog);
            }

            yield return Hazard(a, b, b, hazard);
            hazard["aImmunities"] = Immunities(a);
            hazard["bImmunities"] = Immunities(b);
            hazard["aMembership"] = MembershipProbe(hazardArea, a);
            hazard["bMembership"] = MembershipProbe(hazardArea, b);
            Outcome(a, "land", hazard, "landA");
            yield return Seconds(3f);
            hazard["aInsideAfterLanding"] = hazardArea != null && hazardArea.UnitsInside.Contains(a);
            hazard["aMembershipAfterLanding"] = MembershipProbe(hazardArea, a);
            hazard["aHazardSavesAfterLanding"] = HazardSaves(a.UniqueId, hazard["blueprintGuid"]);
            hazard["aBuffsAfterLanding"] = new JArray(a.Buffs.Enumerable.Select(x => x.Blueprint.name));
            Check("stack: Grease holds grounded B and not A at 3 m, and holds A once it lands (membership, apart from saves and immunities)",
                (bool?)hazard["membershipVerdict"] == true && (bool)hazard["aInsideAfterLanding"], hazard);
            if (hazardArea != null && !hazardArea.Destroyed) hazardArea.ForceEnd();
            yield return Seconds(1f);

            // 6. The Wings AC bonus against a wingless melee attacker, once: grounded and airborne the same, +3 over Wings off.
            var ac = new JObject();
            steps["armorClass"] = ac;
            wingsB.IsOn = false;
            yield return Seconds(1f);
            ac["attackerWings"] = product.ActiveFlightSource(b);
            ac["groundedWingsOn"] = MeleeAC(b, a);
            Select(a);
            Outcome(a, "ascend", ac, "takeoffA");
            yield return Seconds(2.5f);
            ac["airborneAltitude"] = product.OwnedAltitude(a);
            ac["airborneWingsOn"] = MeleeAC(b, a);
            Outcome(a, "land", ac, "landA");
            yield return Seconds(3f);
            wingsA.IsOn = false;
            yield return Seconds(1f);
            ac["groundedWingsOff"] = MeleeAC(b, a);
            wingsA.IsOn = true;
            yield return Seconds(1f);
            int? on = (int?)ac["groundedWingsOn"], air = (int?)ac["airborneWingsOn"], off = (int?)ac["groundedWingsOff"];
            Check("stack: the Wings AC bonus against a wingless attacker's melee applies once (+3 over Wings off), the same grounded and at 3 m",
                on.HasValue && air.HasValue && off.HasValue && on - off == 3 && air == on && Near((float?)ac["airborneAltitude"], 3f) && (string)ac["attackerWings"] == null, ac);
            Check("stack: after the scenario both characters are grounded and nothing is held", LandedUnit(a) && LandedUnit(b) && product.OwnedCount == 0,
                new JObject { ["a"] = NativeProbe.Unit(a, product), ["b"] = NativeProbe.Unit(b, product) });
        }

        private void Select(UnitEntityData unit) => Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, true, false);

        private bool LandedUnit(UnitEntityData unit)
        {
            JObject o = NativeProbe.Unit(unit, product);
            return ScenarioChecks.Grounded(F(o["flyHeight"]), F(o["entityAboveSurface"])) && !product.OwnedAltitude(unit).HasValue;
        }

        /// <summary>
        /// The target's AC against the attacker's melee weapon attack, from the game's own attack roll (its AC rule and the
        /// attack-roll bonuses, such as the vanilla Wings dodge bonus, both apply); null if it cannot be made.
        /// </summary>
        private static int? MeleeAC(UnitEntityData attacker, UnitEntityData target)
        {
            try
            {
                Kingmaker.Items.ItemEntityWeapon weapon = attacker.GetThreatHand()?.Weapon;
                if (weapon == null) return null;
                var roll = new RuleAttackRoll(attacker, target, weapon, 0) { SuspendCombatLog = true };
                return Rulebook.Trigger(roll).TargetAC;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The engine's membership question for one unit (with Flight's guard), and the unit's spell immunity to the area's context.</summary>
        private static JObject MembershipProbe(AreaEffectEntityData area, UnitEntityData unit)
        {
            var json = new JObject();
            if (area == null || unit == null) return json;
            try
            {
                json["inside"] = area.UnitsInside.Contains(unit);
                System.Reflection.MethodInfo should = typeof(AreaEffectEntityData).GetMethod("ShouldUnitBeInside", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                json["shouldBeInside"] = should == null ? null : (bool?)should.Invoke(area, new object[] { unit });
                json["spellImmune"] = unit.Get<UnitPartSpellResistance>()?.IsImmune(area.Context);
                json["areaDescriptor"] = area.Blueprint?.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent>().FirstOrDefault()?.Descriptor.Value.ToString();
                json["contextDescriptor"] = area.Context?.SpellDescriptor.ToString();
            }
            catch (Exception exception)
            {
                json["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return json;
        }

        /// <summary>The unit's facts that grant immunities relevant to Grease (names only).</summary>
        private static JArray Immunities(UnitEntityData unit) => new JArray(unit.Buffs.Enumerable
            .Where(x => x.Blueprint.ComponentsArray.Any(c => c != null && c.GetType().Name.IndexOf("Immunity", StringComparison.Ordinal) >= 0))
            .Select(x => x.Blueprint.name + ": " + string.Join(", ", x.Blueprint.ComponentsArray.Where(c => c != null && c.GetType().Name.IndexOf("Immunity", StringComparison.Ordinal) >= 0).Select(c => c.GetType().Name).ToArray())));

        /// <summary>Grants the feature that adds the Wings ability (removed at cleanup) and returns the ability.</summary>
        private ActivatableAbility GrantWingsAbility(UnitEntityData unit, string abilityGuid, string tag)
        {
            ActivatableAbility existing = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == abilityGuid);
            if (existing != null) return existing;
            BlueprintFeature feature = GrantingFeature(abilityGuid);
            Feature granted = feature == null ? null : unit.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility ability = granted == null ? null : unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == abilityGuid);
            if (granted != null)
            {
                scenarioCleanups.Add(new KeyValuePair<string, Action>("removeWings" + tag, () =>
                {
                    if (ability != null && unit.Descriptor.ActivatableAbilities.Enumerable.Contains(ability)) ability.IsOn = false;
                    unit.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            return ability;
        }
    }
}
