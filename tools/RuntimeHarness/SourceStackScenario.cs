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
using TurnBased.Controllers;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-1 acceptance scenario ("s05-source-stack"), run with Flight alone and with the owner's installed Call of the Wild:
    /// two independently selectable Wings users on the repaired build, out of combat until the AC measurement. A (Red Draconic Wings) takes off
    /// through the player controls and holds 3 m through an ordinary move order; B (Demon Wings) takes off and lands while A
    /// stays up; an unrelated Wings-named buff, and B's own Wings suppressed by the game's buff suppression, do not start
    /// flight; A's Wings turned off land A alone while B stays up. Grease spawned between A airborne and B grounded: its
    /// spatial membership holds B and not A, and holds A after its landing; occupancy, saves and immunities are recorded
    /// apart (Call of the Wild's Ground spell immunity keeps a winged unit out of the occupants wherever it stands). A
    /// kobold's whole melee weapon attack in native turn-based combat shows the Wings bonus once (+3 with Wings on against
    /// Wings off), the same grounded and airborne: Flight adds none, and the stack's own bonus (vanilla dodge, or Call of the
    /// Wild's flying bonus) applies once.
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
            scenarioCleanups.Add(new KeyValuePair<string, Action>("landStackParticipants", () => LandIfHeld(a, b)));
            string expectedGraph = ExpectedGraph(setup);
            bool ready = wingsA != null && wingsB != null && !product.AllowUnsourcedFlight && product.ActiveFlightSource(a) != null && product.ActiveFlightSource(b) != null
                && expectedGraph != null && RecognizedAs(setup["a"], expectedGraph) && RecognizedAs(setup["b"], expectedGraph);
            Check("stack setup: A and B each have active Wings the product recognizes, the developer override off, on the stack the launcher staged (" + (expectedGraph ?? "a stack mismatch") + " graph)", ready, setup);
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
            bool suppressionHeld = false;
            BlueprintBuff suppressedBlueprint = ownB?.Blueprint;
            Action releaseOnce = () =>
            {
                if (!suppressionHeld) return;
                suppressionHeld = false;
                b.Get<UnitPartBuffSuppress>()?.Release(suppressedBlueprint);
            };
            if (suppress != null)
            {
                suppress.Suppress(suppressedBlueprint);
                suppressionHeld = true;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("releaseSuppressedWings", releaseOnce));
            }

            yield return Seconds(1f);
            suppressed["isSuppressed"] = ownB?.IsSuppressed;
            suppressed["diagnosis"] = Diagnose(b, wingsB);
            CommandOutcome suppressedTakeoff = Outcome(b, "ascend", suppressed, "takeoff");
            yield return Seconds(0.5f);
            suppressed["grounded"] = LandedUnit(b);
            releaseOnce();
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

            hazard["aAltitudeAtSpawn"] = product.OwnedAltitude(a);
            hazard["bGroundedAtSpawn"] = LandedUnit(b);
            yield return Hazard(a, b, b, hazard);
            hazard["aImmunities"] = Immunities(a);
            hazard["bImmunities"] = Immunities(b);
            hazard["aMembership"] = MembershipProbe(hazardArea, a);
            hazard["bMembership"] = MembershipProbe(hazardArea, b);
            Outcome(a, "land", hazard, "landA");
            yield return Seconds(3f);
            hazard["aGroundedAfterLanding"] = LandedUnit(a);
            hazard["aInsideAfterLanding"] = hazardArea != null && hazardArea.UnitsInside.Contains(a);
            hazard["aMembershipAfterLanding"] = MembershipProbe(hazardArea, a);
            hazard["aHazardSavesAfterLanding"] = HazardSaves(a.UniqueId, hazard["blueprintGuid"]);
            hazard["aBuffsAfterLanding"] = new JArray(a.Buffs.Enumerable.Select(x => x.Blueprint.name));
            // Membership is the engine's spatial question (with Flight's guard). Occupancy may differ only for a unit immune to
            // the area's spell context (Call of the Wild's Wings: Ground spell immunity), which is the immunity's own effect.
            bool membership = (bool?)hazard["bMembership"]?["shouldBeInside"] == true && (bool?)hazard["aMembership"]?["shouldBeInside"] == false
                && (bool?)hazard["aMembershipAfterLanding"]?["shouldBeInside"] == true;
            bool occupancyExplained = new[] { hazard["aMembership"], hazard["bMembership"], hazard["aMembershipAfterLanding"] }.All(m =>
                m != null && ((bool?)m["inside"] == (bool?)m["shouldBeInside"] || ((bool?)m["inside"] == false && (bool?)m["spellImmune"] == true)));
            hazard["membershipFollowsFlight"] = membership;
            hazard["occupancyDifferencesAreImmunity"] = occupancyExplained;
            Check("stack: Grease membership holds grounded B and not A at 3 m, and holds A once it lands; occupancy differs only by spell immunity (recorded with saves apart)",
                membership && occupancyExplained && (int)hazard["exclusions"] > 0 && Near((float?)hazard["aAltitudeAtSpawn"], 3f) && (bool)hazard["bGroundedAtSpawn"]
                && (bool)hazard["aGroundedAfterLanding"], hazard);
            if (hazardArea != null && !hazardArea.Destroyed) hazardArea.ForceEnd();
            yield return Seconds(1f);

            // 6. The Wings AC bonus against a melee attacker without Wings, once: grounded and airborne the same, +3 over Wings
            // off. Measured from a kobold's weapon attack (the game's whole attack, where the vanilla bonus applies) in native
            // turn-based combat, so the target is not flat-footed; Flight's own AC is none.
            var ac = new JObject();
            steps["armorClass"] = ac;
            Select(a);
            Outcome(a, "ascend", ac, "takeoffA");
            yield return Seconds(2.5f);
            Vector3 behind = a.View.transform.forward;
            behind.y = 0f;
            behind.Normalize();
            UnitEntityData kobold = SpawnEnemy(MeleeEnemyName, a.Position - behind * 2f);
            ac["enemy"] = kobold?.CharacterName;
            if (kobold != null)
            {
                kobold.IsBrainActive = false;
                RaiseHitPoints(kobold);
                RaiseHitPoints(a);
                EnableTurnBased();
                StartCombat(kobold, a);
                var wait = new JArray();
                yield return WaitForTurnBased(45f, wait);
                ac["turnBased"] = TurnBasedReady();
                // A combatant is flat-footed until it has acted (run 20261208T224649Z: every measurement in the first round
                // was flat-footed, which denies the vanilla dodge bonus): A's first turn passes before anything is measured.
                TurnController first = null;
                yield return FlyerTurn(a, null, t => first = t);
                ac["aHadTurn"] = first?.Unit == a;
                yield return EndTurn(first);
                yield return Seconds(1f);
                ac["airborneAltitude"] = product.OwnedAltitude(a);
                ac["airborneWingsOn"] = AttackAC(kobold, a);
                product.Land(a); // setup between measurements (not a claim): the landing itself is covered above
                yield return Seconds(3f);
                ac["groundedBeforeOn"] = LandedUnit(a);
                ac["groundedWingsOn"] = AttackAC(kobold, a);
                wingsA.IsOn = false;
                yield return Seconds(1f);
                ac["groundedBeforeOff"] = LandedUnit(a);
                ac["groundedWingsOff"] = AttackAC(kobold, a);
                wingsA.IsOn = true;
                yield return Seconds(1f);
                Heal(new[] { a });
            }

            int? on = (int?)ac["groundedWingsOn"]?["targetAC"], air = (int?)ac["airborneWingsOn"]?["targetAC"], off = (int?)ac["groundedWingsOff"]?["targetAC"];
            bool aware = new[] { ac["groundedWingsOn"], ac["airborneWingsOn"], ac["groundedWingsOff"] }.All(m => m != null && (bool?)m["flatFooted"] == false);
            Check("stack: the Wings AC bonus against a melee attacker without Wings applies once (+3 over Wings off), the same grounded and at 3 m",
                kobold != null && (bool?)ac["turnBased"] == true && (bool?)ac["aHadTurn"] == true && aware && on.HasValue && air.HasValue && off.HasValue && on - off == 3 && air == on
                && Near((float?)ac["airborneAltitude"], 3f) && (bool?)ac["groundedBeforeOn"] == true && (bool?)ac["groundedBeforeOff"] == true, ac);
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
        /// The target's AC in the game's whole melee weapon attack by the attacker (RuleAttackWithWeapon, where the vanilla
        /// Wings bonus applies, and its attack roll's AC rule, where Call of the Wild's applies), with whether the target was
        /// flat-footed; the same attack's AC rule alone is recorded beside it.
        /// </summary>
        private static JObject AttackAC(UnitEntityData attacker, UnitEntityData target)
        {
            var json = new JObject();
            try
            {
                Kingmaker.Items.ItemEntityWeapon weapon = attacker.GetThreatHand()?.Weapon;
                if (weapon == null)
                {
                    json["error"] = "no melee weapon";
                    return json;
                }

                RuleAttackWithWeapon attack = Rulebook.Trigger(new RuleAttackWithWeapon(attacker, target, weapon, 0));
                json["targetAC"] = attack.AttackRoll?.TargetAC;
                json["flatFooted"] = attack.AttackRoll?.IsTargetFlatFooted;
                json["result"] = attack.AttackRoll?.Result.ToString();
                json["acRuleAlone"] = Rulebook.Trigger(new RuleCalculateAC(attacker, target, AttackType.Melee)).TargetAC;
            }
            catch (Exception exception)
            {
                json["error"] = exception.GetType().Name + ": " + exception.Message;
            }

            return json;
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

        /// <summary>The verified graph the launcher's stack should show ("vanilla" or Call of the Wild's), or null when the loaded mods differ from it.</summary>
        private string ExpectedGraph(JObject into)
        {
            bool requested = request.WithMods != null && request.WithMods.Contains("CallOfTheWild");
            UnityModManager.ModEntry cotw = UnityModManager.FindMod("CallOfTheWild");
            bool loaded = cotw != null && cotw.Active && cotw.Assembly != null;
            into["requestedMods"] = new JArray(request.WithMods ?? new string[0]);
            into["callOfTheWildLoadedAndActive"] = loaded;
            if (requested != loaded) return null;
            return requested ? "Call of the Wild 1.14.4c" : "vanilla";
        }

        /// <summary>Whether a unit's diagnosis says its Wings buff is recognized with the given graph.</summary>
        private static bool RecognizedAs(JToken diagnosis, string graph) =>
            ((string)diagnosis?["productDiagnosis"] ?? "").Contains(": recognized (" + graph + " graph)");

        /// <summary>Cleanup: lands any participant still held airborne (a run that stopped early).</summary>
        private void LandIfHeld(params UnitEntityData[] units)
        {
            foreach (UnitEntityData unit in units)
            {
                if (unit != null && product.OwnedAltitude(unit).HasValue) product.Land(unit);
            }
        }

        /// <summary>
        /// Grants the feature that adds the Wings ability (removed at cleanup) and returns the ability; an ability the unit
        /// already had is used as it is, and its toggle state restored at cleanup.
        /// </summary>
        private ActivatableAbility GrantWingsAbility(UnitEntityData unit, string abilityGuid, string tag)
        {
            ActivatableAbility existing = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == abilityGuid);
            if (existing != null)
            {
                bool wasOn = existing.IsOn;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreWings" + tag, () => { if (unit.Descriptor.ActivatableAbilities.Enumerable.Contains(existing)) existing.IsOn = wasOn; }));
                return existing;
            }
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
