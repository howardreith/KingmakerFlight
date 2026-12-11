using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;
using UnityModManagerNet;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S05-1 diagnostic scenario ("s05-source-diagnose"): why a character with Wings is refused takeoff, on whichever mod
    /// stack the launcher staged (Flight alone, or Flight with the owner's installed Call of the Wild copied into the
    /// isolated copy). Neutral by design: the same scenario runs on the build before and after a fix, and records rather than
    /// expects the takeoff outcome. For each of two party members (A: Red Draconic Wings, B: Demon Wings), granted inside the
    /// isolated copy as test setup, it records the selected actor, the granting feature, the activatable ability and its
    /// toggle, every Wings buff on the unit (blueprint GUID and type, whether it is the library's object, active,
    /// suppressed, its component graph and the product's identity verdict for it), the product's active-source answer and
    /// the player's takeoff through the controls (then a landing when it was accepted), first with the toggle on, then off.
    /// A third party member without Wings is the unsourced control. The checks certify only that the observation is
    /// complete and self-consistent (a takeoff is accepted exactly when the product recognized an active source).
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string AirborneFeatureGuid = "70cffb448c132fa409e49156d013b175";

        private static readonly string[][] DiagnoseWings =
        {
            new[] { "A", "AbilityWingsDraconicRed", "b00344e4b4134bb42a374ad8971392fd", "BuffWingsDraconicRed" },
            new[] { "B", "AbilityWingsDemon", "3c5c902ec6397094184195419a231ee6", "BuffWingsDemon" },
        };

        private IEnumerator SourceDiagnose(UnitEntityData flyer, UnitEntityData ally)
        {
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            // The stack as loaded: every mod entry the loader holds, and whether Call of the Wild is active.
            var mods = new JArray(UnityModManager.modEntries.Select(m => new JObject
            {
                ["id"] = m.Info.Id, ["version"] = m.Info.Version, ["active"] = m.Active, ["assembly"] = m.Assembly?.GetName().Name,
            }));
            UnityModManager.ModEntry cotw = UnityModManager.FindMod("CallOfTheWild");
            BlueprintScriptableObject airborne = ResourcesLibrary.TryGetBlueprint(AirborneFeatureGuid);
            var stack = new JObject
            {
                ["foreground"] = foreground,
                ["mods"] = mods,
                ["callOfTheWild"] = cotw == null ? null : new JObject { ["version"] = cotw.Info.Version, ["active"] = cotw.Active },
                ["productVersion"] = product.Version,
                ["allowUnsourcedFlight"] = product.AllowUnsourcedFlight,
                ["sourcesReady"] = product.FlightSourcesReady,
                ["sourcesStatus"] = product.FlightSourcesStatus,
                ["sourcesReport"] = new JArray(product.FlightSourcesReport()),
                ["airborneFeature"] = airborne == null ? null : new JObject
                {
                    ["name"] = airborne.name, ["type"] = airborne.GetType().FullName,
                    ["signatures"] = airborne is BlueprintUnitFact fact ? new JArray(product.SourceSignatures(fact)) : null,
                },
                ["sourceDiagnosisApi"] = product.HasSourceDiagnosis,
            };
            stages.Add(new JObject { ["label"] = "diagnose-stack", ["stack"] = stack });
            string expectedGraph = ExpectedGraph(stack);
            stack["expectedGraph"] = expectedGraph;
            Check("diagnose: the loaded mod stack is the one the launcher staged, and the product's source resolution was recorded",
                mods.Count > 0 && expectedGraph != null && !product.AllowUnsourcedFlight && product.FlightSourcesReport().Length == 14, stack);

            List<UnitEntityData> party = Game.Instance.Player.Party.Where(u => u.View != null).ToList();
            UnitEntityData third = party.FirstOrDefault(u => u != flyer && u != ally);
            var units = new[] { flyer, ally };
            var outcomes = new JArray();
            var unsourcedControls = new JArray();
            for (int i = 0; i < DiagnoseWings.Length; i++)
            {
                UnitEntityData unit = units[i];
                string[] spec = DiagnoseWings[i];
                var record = new JObject { ["role"] = spec[0], ["unit"] = unit.CharacterName, ["unitId"] = unit.UniqueId, ["wings"] = spec[1] };
                outcomes.Add(record);
                Game.Instance.UI.SelectionManager.SelectUnit(unit.View, true, true, false);
                yield return Seconds(0.5f);
                record["selected"] = new JArray(Game.Instance.UI.SelectionManager.SelectedUnits.Select(u => u.CharacterName));
                record["beforeGrant"] = Diagnose(unit);
                // The unsourced control (the fixture party has two members): each unit before its grant has no Wings.
                CommandOutcome unsourced = Outcome(unit, "ascend", record, "takeoffBeforeGrant");
                yield return Seconds(0.5f);
                bool unsourcedRefused = unsourced != null && !unsourced.Accepted && (unsourced.Refusal ?? "").Contains("no flight source") && LandedState(unit);
                unsourcedControls.Add(new JObject { ["unit"] = unit.CharacterName, ["refused"] = unsourcedRefused, ["outcome"] = record["takeoffBeforeGrant"] });

                // Test setup: the feature that grants this Wings ability, added in the isolated copy; cleanup removes it.
                BlueprintFeature feature = GrantingFeature(spec[2]);
                bool hadAbility = unit.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.AssetGuid == spec[2]);
                Feature granted = feature == null || hadAbility ? null : unit.Descriptor.Progression.Features.AddFeature(feature, null);
                ActivatableAbility ability = unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.AssetGuid == spec[2]);
                if (hadAbility && ability != null)
                {
                    bool wasOn = ability.IsOn;
                    UnitEntityData holder = unit;
                    ActivatableAbility kept = ability;
                    scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDiagnoseWings" + spec[0], () => { if (holder.Descriptor.ActivatableAbilities.Enumerable.Contains(kept)) kept.IsOn = wasOn; }));
                }

                if (i == 0) scenarioCleanups.Add(new KeyValuePair<string, Action>("landDiagnoseParticipants", () => LandIfHeld(flyer, ally)));
                if (granted != null)
                {
                    UnitEntityData owner = unit;
                    scenarioCleanups.Add(new KeyValuePair<string, Action>("removeDiagnoseWings" + spec[0], () =>
                    {
                        if (ability != null && owner.Descriptor.ActivatableAbilities.Enumerable.Contains(ability)) ability.IsOn = false;
                        owner.Descriptor.Progression.Features.RemoveFact(granted);
                    }));
                }

                record["feature"] = feature?.name;
                record["featureGuid"] = feature?.AssetGuid;
                record["granted"] = granted != null;
                record["ability"] = ability?.Blueprint.name;
                if (ability == null)
                {
                    Check("diagnose: " + spec[0] + " was granted its Wings ability", false, record);
                    continue;
                }

                ability.IsOn = true;
                yield return Seconds(1f);
                record["toggleOn"] = Diagnose(unit, ability);
                CommandOutcome on = Outcome(unit, "ascend", record, "takeoffWithToggleOn");
                yield return Seconds(2f);
                record["afterTakeoff"] = NativeProbe.Unit(unit, product);
                record["measuredAtTakeoffHeight"] = ReachedStep(unit, PlayerTakeoffAltitude);
                if (on != null && on.Accepted)
                {
                    Outcome(unit, "land", record, "land");
                    yield return Seconds(3f);
                    record["landed"] = LandedState(unit);
                }

                ability.IsOn = false;
                yield return Seconds(1f);
                record["toggleOff"] = Diagnose(unit, ability);
                CommandOutcome off = Outcome(unit, "ascend", record, "takeoffWithToggleOff");
                yield return Seconds(0.5f);
                record["groundedAfterToggleOffAttempt"] = LandedState(unit);
                ability.IsOn = true;
                yield return Seconds(1f);
                record["toggleOnAgain"] = Diagnose(unit, ability);

                JObject toggleOn = (JObject)record["toggleOn"];
                bool expectedBuff = toggleOn["wingsBuffs"].Any(x => (string)x["name"] == spec[3] && (bool)x["active"] && !(bool)x["suppressed"] && (bool)x["libraryObject"]);
                record["expectedBuffActive"] = expectedBuff;
                bool recognized = (string)toggleOn["productActiveSource"] != null;
                // Recognized: the takeoff was measured at 0.5 m and then landed. Not recognized: refused for want of a source,
                // grounded. Toggled off: refused for want of a source, grounded.
                bool consistent = on != null && on.Accepted == recognized
                    && (recognized ? (bool)record["measuredAtTakeoffHeight"] && (bool?)record["landed"] == true
                                   : (on.Refusal ?? "").Contains("no flight source") && LandedState(unit))
                    && off != null && !off.Accepted && (off.Refusal ?? "").Contains("no flight source") && (bool)record["groundedAfterToggleOffAttempt"];
                record["recognizedWithToggleOn"] = recognized;
                record["takeoffAccepted"] = on?.Accepted;
                Check("diagnose: " + spec[0] + " (" + spec[1] + ") toggle, buff, identity verdict and takeoff were recorded, and takeoff was accepted exactly when the source was recognized",
                    ability != null && expectedBuff && consistent, record);
            }

            // The unsourced control: every party member without Wings is refused (each unit before its grant, and any
            // third member).
            if (third != null)
            {
                var control = new JObject { ["role"] = "control", ["unit"] = third.CharacterName, ["diagnosis"] = Diagnose(third) };
                UnitEntityData controlUnit = third;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("landDiagnoseControl", () => LandIfHeld(controlUnit)));
                CommandOutcome refused = Outcome(third, "ascend", control, "takeoff");
                yield return Seconds(0.5f);
                control["grounded"] = LandedState(third);
                outcomes.Add(control);
                unsourcedControls.Add(new JObject { ["unit"] = third.CharacterName, ["refused"] = refused != null && !refused.Accepted
                    && (refused.Refusal ?? "").Contains("no flight source") && (bool)control["grounded"], ["outcome"] = control["takeoff"] });
            }

            Check("diagnose: a party member without Wings is refused takeoff",
                unsourcedControls.Count >= 2 && unsourcedControls.All(c => (bool)c["refused"]), unsourcedControls);

            evidence.WriteJson("source-diagnosis.json", new JObject { ["stack"] = stack, ["units"] = outcomes });
            stages.Add(new JObject { ["label"] = "diagnose-units", ["units"] = outcomes });
        }

        /// <summary>The installed feature whose AddFacts grants the activatable ability (by GUID).</summary>
        private static BlueprintFeature GrantingFeature(string abilityGuid) =>
            ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>()
                .FirstOrDefault(f => f.ComponentsArray.OfType<AddFacts>().Any(c => c.Facts != null && c.Facts.Any(x => x != null && x.AssetGuid == abilityGuid)));

        /// <summary>One unit's source picture: every Wings-like buff with the product's identity verdict, and its answer.</summary>
        private JObject Diagnose(UnitEntityData unit, ActivatableAbility ability = null)
        {
            var buffs = new JArray();
            foreach (Buff buff in unit.Descriptor.Buffs.Enumerable.ToList())
            {
                BlueprintBuff blueprint = buff.Blueprint;
                if (blueprint == null || (blueprint.name.IndexOf("Wings", StringComparison.OrdinalIgnoreCase) < 0 && !product.IsRecognizedSourceGuid(blueprint.AssetGuid))) continue;
                BlueprintScriptableObject current = ResourcesLibrary.TryGetBlueprint(blueprint.AssetGuid);
                List<string> signatures = product.SourceSignatures(blueprint);
                buffs.Add(new JObject
                {
                    ["name"] = blueprint.name,
                    ["guid"] = blueprint.AssetGuid,
                    ["type"] = blueprint.GetType().FullName,
                    ["recognizedGuid"] = product.IsRecognizedSourceGuid(blueprint.AssetGuid),
                    ["libraryObject"] = ReferenceEquals(current, blueprint),
                    ["active"] = buff.Active,
                    ["suppressed"] = buff.IsSuppressed,
                    ["signatures"] = new JArray(signatures),
                    ["identityVerdict"] = !ReferenceEquals(current, blueprint) ? "not the library's object for its GUID" : product.SourceMismatch(blueprint.AssetGuid, current, signatures) ?? "ok",
                });
            }

            var json = new JObject
            {
                ["unit"] = unit.CharacterName,
                ["abilityIsOn"] = ability?.IsOn,
                ["wingsBuffs"] = buffs,
                ["productActiveSource"] = product.ActiveFlightSource(unit),
                ["productObservation"] = product.ActiveFlightSourceObservation(unit),
            };
            if (product.HasSourceDiagnosis) json["productDiagnosis"] = product.SourceDiagnosis(unit);
            return json;
        }
    }
}
