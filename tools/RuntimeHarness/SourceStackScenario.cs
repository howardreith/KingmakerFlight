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
    /// two independently selectable Wings users on the repaired build, out of combat until the AC measurement. Every takeoff
    /// is the controls' ordinary one, to the minimum airborne height (0.5 m), and no stage needs more height: membership in
    /// Grease follows Flight's airborne state whatever the altitude, and the AC is read from the attack rule itself. A (Red
    /// Draconic Wings) takes off through the player controls and holds 0.5 m through an ordinary move order; B (Demon
    /// Wings) takes off and lands while A stays up; an unrelated Wings-named buff, and B's own Wings suppressed by the
    /// game's buff suppression, do not start flight; A's Wings turned off land A alone while B stays up. Grease spawned
    /// between A airborne and B grounded: its spatial membership holds B and not A, and holds A after its landing;
    /// occupancy, saves and immunities are recorded apart (Call of the Wild's Ground spell immunity keeps a winged unit out
    /// of the occupants wherever it stands). A kobold's whole melee weapon attack in native turn-based combat shows the
    /// Wings bonus once (+3 with Wings on against Wings off), the same grounded and airborne: Flight adds none, and the
    /// stack's own bonus (vanilla dodge, or Call of the Wild's flying bonus) applies once.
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

            // 1. A takes off (to the minimum airborne height) and holds it through an ordinary move order.
            var steps = new JObject();
            stages.Add(new JObject { ["label"] = "stack-steps", ["steps"] = steps });
            Select(a);
            CommandOutcome takeoffA = Outcome(a, "ascend", steps, "takeoffA");
            yield return Seconds(2.5f);
            steps["aAfterTakeoff"] = NativeProbe.Unit(a, product);
            // The controls' command path (FlightApi.Execute, what the keys and panel call), called directly by the harness:
            // key dispatch and selection routing are covered by the S01-S04 control scenarios, not here.
            steps["aSource"] = product.SourcedFlightOf(a);
            Check("stack: A took off to 0.5 m on its Wings through the controls' command (called directly), bound to its Red Wings", takeoffA != null && takeoffA.Accepted && ReachedStep(a, PlayerTakeoffAltitude)
                && ((string)steps["aSource"] ?? "").StartsWith("BuffWingsDraconicRed#", StringComparison.Ordinal), steps);
            long aSerial = product.FlightSerialOf(a);
            steps["aSerial"] = aSerial;
            yield return AirborneMove(a, PlayerTakeoffAltitude, 3f);

            // 2. B takes off and lands while A stays at 0.5 m.
            Select(b);
            CommandOutcome takeoffB = Outcome(b, "ascend", steps, "takeoffB");
            yield return Seconds(2.5f);
            steps["bAirborne"] = product.OwnedAltitude(b);
            steps["bMeasuredAtTakeoffHeight"] = ReachedStep(b, PlayerTakeoffAltitude);
            steps["aMeasuredWhileBUp"] = ReachedStep(a, PlayerTakeoffAltitude);
            steps["bProbe"] = NativeProbe.Unit(b, product);
            CommandOutcome landB = Outcome(b, "land", steps, "landB");
            yield return Seconds(3f);
            steps["bLanded"] = LandedUnit(b);
            steps["aDuringB"] = product.OwnedAltitude(a);
            steps["aSerialAfterB"] = product.FlightSerialOf(a);
            Check("stack: B took off and landed on its own while A stayed at 0.5 m", takeoffB != null && takeoffB.Accepted && (bool)steps["bMeasuredAtTakeoffHeight"] && (bool)steps["aMeasuredWhileBUp"]
                && landB != null && landB.Accepted && (bool)steps["bLanded"] && ReachedStep(a, PlayerTakeoffAltitude) && aSerial >= 0 && product.FlightSerialOf(a) == aSerial, steps);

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
            lookalike["activeAtDispatch"] = applied != null && b.Descriptor.Buffs.Enumerable.Contains(applied) && applied.Active && !applied.IsSuppressed;
            lookalike["diagnosis"] = Diagnose(b, wingsB);
            CommandOutcome lookalikeTakeoff = Outcome(b, "ascend", lookalike, "takeoff");
            yield return Seconds(0.5f);
            lookalike["grounded"] = LandedUnit(b);
            if (applied != null && b.Descriptor.Buffs.Enumerable.Contains(applied)) applied.Remove();
            Check("stack: an unrelated Wings buff does not start flight", applied != null && (bool)lookalike["activeAtDispatch"] && lookalikeTakeoff != null && !lookalikeTakeoff.Accepted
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
            loss["aMeasuredBefore"] = ReachedStep(a, PlayerTakeoffAltitude);
            loss["bMeasuredBefore"] = ReachedStep(b, PlayerTakeoffAltitude);
            long eventsBeforeLoss = product.EventsRecorded;
            wingsA.IsOn = false;
            yield return Seconds(3f);
            loss["aLanded"] = LandedUnit(a);
            loss["bMeasuredAfter"] = ReachedStep(b, PlayerTakeoffAltitude);
            string[] lossEvents = product.RecentEvents().Reverse().Take((int)Math.Min(20, product.EventsRecorded - eventsBeforeLoss)).Reverse().ToArray();
            loss["events"] = new JArray(lossEvents);
            loss["aSourceLostEvent"] = lossEvents.Any(e => e.Contains("released " + a.UniqueId) && e.Contains("(SourceLost)"));
            loss["bReleased"] = lossEvents.Any(e => e.Contains(b.UniqueId) && e.Contains("released"));
            Check("stack: losing A's Wings landed A alone, and B stayed at 0.5 m", takeoffB2 != null && takeoffB2.Accepted && (bool)loss["aMeasuredBefore"] && (bool)loss["bMeasuredBefore"]
                && (bool)loss["aLanded"] && (bool)loss["aSourceLostEvent"] && !(bool)loss["bReleased"] && (bool)loss["bMeasuredAfter"], loss);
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
            hazard["aMeasuredAtSpawn"] = ReachedStep(a, PlayerTakeoffAltitude);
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
            Check("stack: Grease membership holds grounded B and not A at 0.5 m, and holds A once it lands; occupancy differs only by spell immunity (recorded with saves apart)",
                membership && occupancyExplained && (int)hazard["exclusions"] > 0 && (bool)hazard["aMeasuredAtSpawn"] && (bool)hazard["bGroundedAtSpawn"]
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
                // Run 20261208T230301Z: one wait for A's turn timed out; the turns are followed for up to three waits.
                TurnController first = null;
                var turnsSeen = new JArray();
                for (int round = 0; round < 3 && first?.Unit != a; round++)
                {
                    TurnController seen = null;
                    yield return FlyerTurn(a, first, t => seen = t);
                    turnsSeen.Add(seen?.Unit?.CharacterName ?? Game.Instance.TurnBasedCombatController?.CurrentTurn?.Unit?.CharacterName ?? "none");
                    if (seen != null) first = seen;
                }

                ac["turnsSeen"] = turnsSeen;
                ac["aHadTurn"] = first?.Unit == a;
                yield return EndTurn(first);
                yield return Seconds(1f);
                ac["airborneAltitude"] = product.OwnedAltitude(a);
                ac["airborneMeasured"] = ReachedStep(a, PlayerTakeoffAltitude);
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
            Check("stack: the Wings AC bonus against a melee attacker without Wings applies once (+3 over Wings off), the same grounded and at 0.5 m",
                kobold != null && (bool?)ac["turnBased"] == true && (bool?)ac["aHadTurn"] == true && aware && on.HasValue && air.HasValue && off.HasValue && on - off == 3 && air == on
                && (bool?)ac["airborneMeasured"] == true && (bool?)ac["groundedBeforeOn"] == true && (bool?)ac["groundedBeforeOff"] == true, ac);
            JObject finalA = NativeProbe.Unit(a, product), finalB = NativeProbe.Unit(b, product);
            Check("stack: after the scenario both characters are grounded, their views on the ground, and nothing is held",
                LandedUnit(a) && LandedUnit(b) && product.OwnedCount == 0 && F(finalA["entityViewDelta"]) <= 0.05f && F(finalB["entityViewDelta"]) <= 0.05f,
                new JObject { ["a"] = finalA, ["b"] = finalB });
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
            string[] requested = request.WithMods ?? new string[0];
            HarnessRequest.StagedMod[] staged = request.StagedMods ?? new HarnessRequest.StagedMod[0];
            into["requestedMods"] = new JArray(requested);
            // Exactly Flight, its harness and the staged mods are loaded, each staged mod active with the staged version and
            // the staged assembly bytes (the launcher's receipt), and nothing else.
            var expectedIds = new HashSet<string>(new[] { "KingmakerFlight", "KingmakerFlightHarness" }.Concat(staged.Select(m => m.Id)), StringComparer.Ordinal);
            if (request.Scenario == "s12-absent-write" || request.Scenario == "s13-air-absent-write" || SpellRemoval) expectedIds.Remove("KingmakerFlight");
            var loadedIds = new HashSet<string>(UnityModManager.modEntries.Select(m => m.Info.Id), StringComparer.Ordinal);
            var matches = new JArray();
            bool all = loadedIds.SetEquals(expectedIds) && staged.Length == requested.Length && requested.All(r => staged.Any(m => m.Id == r));
            foreach (HarnessRequest.StagedMod mod in staged)
            {
                UnityModManager.ModEntry entry = UnityModManager.FindMod(mod.Id);
                string file = entry == null ? null : System.IO.Path.Combine(entry.Path, mod.Assembly ?? "");
                string hash = file != null && System.IO.File.Exists(file) ? FileSha256(file) : null;
                // The loaded assembly itself: the file the loader loaded it from must hold the staged bytes, or, when the loader
                // keeps no file location, its module must be the staged file's module (MVID read from the staged bytes).
                string location = entry?.Assembly?.Location;
                string loadedHash = !string.IsNullOrEmpty(location) && System.IO.File.Exists(location) ? FileSha256(location) : null;
                Guid? loadedMvid = entry?.Assembly?.ManifestModule.ModuleVersionId;
                Guid? stagedMvid = null;
                try { if (file != null && System.IO.File.Exists(file)) stagedMvid = System.Reflection.Assembly.ReflectionOnlyLoad(System.IO.File.ReadAllBytes(file)).ManifestModule.ModuleVersionId; }
                catch (Exception) { stagedMvid = null; }
                bool loadedIsStaged = loadedHash != null ? string.Equals(loadedHash, mod.AssemblySha256, StringComparison.OrdinalIgnoreCase) : loadedMvid.HasValue && loadedMvid == stagedMvid;
                bool match = entry != null && entry.Active && entry.Assembly != null && entry.Info.Version == mod.Version && string.Equals(hash, mod.AssemblySha256, StringComparison.OrdinalIgnoreCase)
                    && loadedIsStaged;
                matches.Add(new JObject
                {
                    ["id"] = mod.Id, ["version"] = entry?.Info.Version, ["active"] = entry?.Active, ["assemblySha256"] = hash, ["loadedLocation"] = location,
                    ["loadedLocationSha256"] = loadedHash, ["loadedMvid"] = loadedMvid?.ToString(), ["stagedMvid"] = stagedMvid?.ToString(), ["matchesReceipt"] = match,
                });
                all &= match;
            }

            into["loadedMods"] = new JArray(loadedIds.OrderBy(x => x, StringComparer.Ordinal));
            into["stagedModsMatch"] = matches;
            into["stackMatchesReceipt"] = all;
            if (!all) return null;
            bool cotw = staged.Any(m => m.Id == "CallOfTheWild");
            return cotw ? "Call of the Wild 1.14.4c" : "vanilla";
        }

        private static string FileSha256(string path)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var stream = System.IO.File.OpenRead(path))
                return string.Concat(sha.ComputeHash(stream).Select(b => b.ToString("x2")).ToArray());
        }

        /// <summary>Whether a unit's diagnosis says its Wings buff is recognized with the given graph.</summary>
        private static bool RecognizedAs(JToken diagnosis, string graph) =>
            ((string)diagnosis?["productDiagnosis"] ?? "").Contains(": recognized (" + graph + " graph)");

        /// <summary>Cleanup: lands any participant still held airborne (a run that stopped early).</summary>
        private void LandIfHeld(params UnitEntityData[] units)
        {
            // Each participant gets its own attempt: a failed read for one never skips the others.
            foreach (UnitEntityData unit in units)
            {
                try
                {
                    if (unit != null && product.OwnedAltitude(unit).HasValue) product.Land(unit);
                }
                catch (Exception exception)
                {
                    evidence.Event("cleanup-land-failed", new JObject { ["unit"] = unit?.CharacterName, ["error"] = exception.Message });
                }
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
                wingsGrants.Add(new JObject { ["tag"] = tag, ["unit"] = unit.CharacterName, ["ability"] = abilityGuid, ["alreadyThere"] = true, ["failed"] = false });
                bool wasOn = existing.IsOn;
                scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreWings" + tag, () => { if (unit.Descriptor.ActivatableAbilities.Enumerable.Contains(existing)) existing.IsOn = wasOn; }));
                return existing;
            }
            BlueprintFeature feature = GrantingFeature(abilityGuid);
            Feature granted = feature == null ? null : unit.Descriptor.Progression.Features.AddFeature(feature, null);
            ActivatableAbility ability = granted == null ? null : unit.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(x => x.Blueprint.AssetGuid == abilityGuid);
            wingsGrants.Add(new JObject { ["tag"] = tag, ["unit"] = unit.CharacterName, ["ability"] = abilityGuid, ["alreadyThere"] = false, ["failed"] = ability == null });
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
