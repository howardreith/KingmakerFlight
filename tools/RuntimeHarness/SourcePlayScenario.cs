using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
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
    /// <item>takeoff (to the minimum airborne height, 0.5 m), climb (to 1.5 m), descend (back to 0.5 m) and land, each
    /// from its measured starting state to its measured result: by key
    /// (window messages to the game's window while it holds the foreground) when the press passes the per-press rule,
    /// otherwise by the same control path called directly ("api"), which must then be accepted;</item>
    /// <item>toggling the Wings off during a measured sourced flight lands the flyer (a new completed SourceLost release
    /// of this flyer: free, grounded, released), and it then walks at least 1 m with the carrier 0 on every frame;</item>
    /// <item>the buff's duration (none expected) and Dispel Magic cast on the airborne flyer: a Mage Armor buff applied by
    /// the scenario is the dispellable control and must be removed by the dispel, while the same Wings buff and the flight
    /// stay.</item>
    /// </list>
    /// The exact feature and buff instances the scenario creates are removed by the common teardown.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const string PlayFeature = "FeatureWingsDraconicRed";
        private const string PlayAbility = "AbilityWingsDraconicRed";
        private const string PlayBuff = "BuffWingsDraconicRed";
        private const int MaxDispelAttempts = 10; // each cast rolls its dispel check: run 20261207T001543Z lost four in a row

        private IEnumerator SourcePlay(UnitEntityData flyer, UnitEntityData ally)
        {
            // Out of combat from scenario entry: the combat state is snapshotted at every phase and sampled every frame.
            var combatStates = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-combat-state", ["inCombat"] = combatStates });
            combatStates["start"] = Game.Instance.Player.IsInCombat;
            var watcherObject = new GameObject("FlightHarnessCombatWatch");
            var watcher = watcherObject.AddComponent<CombatWatch>();
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("removeCombatWatch", () => { if (watcherObject != null) UnityEngine.Object.Destroy(watcherObject); }));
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
                ["flyerHadMageArmor"] = HasBuff(flyer, "MageArmorBuff"),
                ["flyerHadWingsAbility"] = flyer.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.Blueprint.name == PlayAbility),
            };
            stages.Add(new JObject { ["label"] = "source-play-setup", ["setup"] = setup });
            Check("source play setup: the Wings source registry scan completed, the developer override is off and the flyer has no source",
                product.FlightSourcesReady && !product.AllowUnsourcedFlight && product.ActiveFlightSource(flyer) == null && !HasBuff(flyer, "MageArmorBuff")
                && !(bool)setup["flyerHadWingsAbility"], setup);

            combatStates["afterSetup"] = Game.Instance.Player.IsInCombat;

            // 1. No source: the player's takeoff is refused and nothing is written.
            // Grounded before, and no carrier setter call at all during the command (not merely restored afterwards).
            var noSource = new JObject { ["groundedBefore"] = LandedState(flyer) };
            int setterCallsBefore = product.CarrierHookCalls;
            CommandOutcome refused = Outcome(flyer, "ascend", noSource, "ascend");
            noSource["carrierSetterCalls"] = product.CarrierHookCalls - setterCallsBefore;
            noSource["after"] = NativeProbe.Unit(flyer, product);
            Check("source play: without Wings the player's takeoff is refused and nothing changes (no carrier write at all)",
                (bool)noSource["groundedBefore"] && refused != null && !refused.Accepted && (refused.Refusal ?? "").Contains("no flight source")
                && (int)noSource["carrierSetterCalls"] == 0 && LandedState(flyer), noSource);

            // 2. Test setup: the vanilla Wings feature, granted inside the isolated copy; teardown removes this exact fact.
            var grant = new JObject();
            BlueprintFeature feature = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintFeature>().FirstOrDefault(b => b.name == PlayFeature);
            Feature granted = feature == null || (bool)setup["flyerHadWingsAbility"] ? null : flyer.Descriptor.Progression.Features.AddFeature(feature, null);
            // The ability this grant added (the setup check refused a pre-existing one): the only toggle the scenario touches.
            ActivatableAbility wings = granted == null ? null : flyer.Descriptor.ActivatableAbilities.Enumerable.FirstOrDefault(a => a.Blueprint.name == PlayAbility);
            if (granted != null)
            {
                scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("removeGrantedWingsFeature", () =>
                {
                    if (wings != null && flyer.Descriptor.ActivatableAbilities.Enumerable.Contains(wings)) wings.IsOn = false;
                    flyer.Descriptor.Progression.Features.RemoveFact(granted);
                }));
            }

            yield return Seconds(1f);
            grant["feature"] = feature?.name;
            grant["granted"] = granted != null;
            grant["ability"] = wings?.Blueprint.name;
            grant["isOnAfterGrant"] = wings?.IsOn;
            grant["buffAfterGrant"] = HasBuff(flyer, PlayBuff);
            stages.Add(new JObject { ["label"] = "source-play-grant", ["grant"] = grant });
            Check("source play: the granted Wings feature added its activatable ability", granted != null && wings != null, grant);
            if (wings == null) yield break;

            combatStates["afterControls"] = Game.Instance.Player.IsInCombat;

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

            // 5. The player controls, each step from its measured starting state to its measured result.
            var controls = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-controls", ["controls"] = controls });
            // The takeoff reaches the minimum airborne height (0.5 m); the climb is one step above it (1.5 m).
            const float low = PlayerTakeoffAltitude, high = PlayerTakeoffAltitude + PlayerAltitudeStep;
            yield return PlayStep(flyer, NativeKeyboard.PageUp, "ascend", "PageUp", () => LandedState(flyer), () => ReachedStep(flyer, low), controls, "takeoff");
            controls["sourcedFlight"] = product.SourcedFlightOf(flyer);
            Check("source play: takeoff through the player controls with the Wings (grounded to 0.5 m, recorded against its source)",
                StepPassed(controls["takeoff"]) && SourcedOn(flyer, PlayBuff), controls["takeoff"]);
            yield return PlayStep(flyer, NativeKeyboard.PageUp, "ascend", "PageUp", () => ReachedStep(flyer, low), () => ReachedStep(flyer, high), controls, "climb");
            Check("source play: climb through the player controls (0.5 m to 1.5 m)", StepPassed(controls["climb"]), controls["climb"]);
            yield return PlayStep(flyer, NativeKeyboard.PageDown, "descend", "PageDown", () => ReachedStep(flyer, high), () => ReachedStep(flyer, low), controls, "descend");
            Check("source play: descend through the player controls (1.5 m to 0.5 m)", StepPassed(controls["descend"]), controls["descend"]);
            long landCursor = product.EventsRecorded;
            yield return PlayStep(flyer, NativeKeyboard.End, "land", "End", () => ReachedStep(flyer, low), () => LandedState(flyer), controls, "land");
            string[] landEvents = NewEvents(landCursor);
            controls["land"]["newEvents"] = new JArray(landEvents);
            // The player's own landing completed: a release event of this flyer whose detail is exactly "Landed".
            bool landedRelease = landEvents.Any(e => e.Contains(" released " + flyer.UniqueId + " ") && e.EndsWith("(Landed)", StringComparison.Ordinal));
            Check("source play: land through the player controls (0.5 m to grounded and released, by Flight's own completed Landed release)",
                StepPassed(controls["land"]) && landedRelease, controls["land"]);
            controls["keysForAllSteps"] = new[] { "takeoff", "climb", "descend", "land" }.All(s => (string)controls[s]?["route"] == "key");

            // 6. The source lost during a measured sourced flight: a new, completed SourceLost release of this flyer.
            var lost = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-lost", ["lost"] = lost });
            CommandOutcome again = Outcome(flyer, "ascend", lost, "takeoff");
            yield return Seconds(1f);
            bool sourcedBefore = ReachedStep(flyer, low) && SourcedOn(flyer, PlayBuff);
            lost["sourcedFlightBeforeToggle"] = sourcedBefore;
            lost["sourceToken"] = product.SourcedFlightOf(flyer);
            lost["airborne"] = NativeProbe.Unit(flyer, product);
            long cursor = product.EventsRecorded;
            wings.IsOn = false;
            for (float w = 0f; w < 5f && !LandedState(flyer); w += 0.1f) yield return Seconds(0.1f);
            yield return Seconds(0.5f);
            lost["after"] = NativeProbe.Unit(flyer, product);
            lost["buff"] = HasBuff(flyer, PlayBuff);
            string[] newEvents = NewEvents(cursor);
            lost["eventsSinceToggle"] = newEvents.Length;
            lost["newEvents"] = new JArray(newEvents);
            // Flight's own completed restore: the release event whose detail is exactly "SourceLost" (a yielded or pending
            // release carries more detail).
            bool completedSourceLost = newEvents.Any(e => e.Contains(" released " + flyer.UniqueId + " ") && e.EndsWith("(SourceLost)", StringComparison.Ordinal));
            Check("source play: toggling the Wings off during a sourced flight lands the flyer (a new completed SourceLost release, grounded, nothing owned)",
                again != null && again.Accepted && sourcedBefore && !HasBuff(flyer, PlayBuff) && completedSourceLost && LandedState(flyer), lost);
            combatStates["afterSourceLostLanding"] = Game.Instance.Player.IsInCombat;
            yield return SourcePlayGroundMove(flyer, lost);
            combatStates["afterWalk"] = Game.Instance.Player.IsInCombat;

            // 7. Dispel Magic on the airborne flyer, with a Mage Armor buff the scenario applies as the dispellable control.
            var dispel = new JObject();
            stages.Add(new JObject { ["label"] = "source-play-dispel", ["dispel"] = dispel });
            wings.IsOn = true;
            yield return Seconds(1f);
            CommandOutcome third = Outcome(flyer, "ascend", dispel, "takeoff");
            long flightSerial = product.FlightSerialOf(flyer); // this exact flight, taken at the accepted takeoff
            dispel["flightSerialAtTakeoff"] = flightSerial;
            yield return Seconds(1f);
            var armorBefore = new System.Collections.Generic.HashSet<Buff>(flyer.Descriptor.Buffs.Enumerable.Where(b => b.Blueprint.name == "MageArmorBuff"));
            // The exact instance the cast creates, captured on the first frame it appears; teardown removes only that one
            // (the cleanup is registered before the cast and reads the holder, so an early exit is covered too).
            var created = new Buff[1];
            // Cleanup removes every Mage Armor instance the scenario's caster applied after the snapshot, whether or not the
            // capture below saw it (a cast that applies and then throws, or a teardown before the capture).
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("removeControlMageArmor", () =>
            {
                foreach (Buff b in flyer.Descriptor.Buffs.Enumerable.Where(b => b.Blueprint.name == "MageArmorBuff" && !armorBefore.Contains(b) && b.Context?.MaybeCaster == ally).ToList())
                    b.Remove();
            }));
            JObject armorCast = Cast(ally, flyer, "MageArmor");
            dispel["mageArmorCast"] = armorCast;
            bool armorCastSucceeded = (string)armorCast["result"] == "cast";
            for (float w = 0f; armorCastSucceeded && w < 2f && created[0] == null; w += Time.unscaledDeltaTime)
            {
                // The instance this successful cast applied: new since the snapshot, cast by the scenario's caster from the
                // Mage Armor ability.
                created[0] = flyer.Descriptor.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.name == "MageArmorBuff" && !armorBefore.Contains(b)
                    && b.Context?.MaybeCaster == ally && b.Context?.SourceAbility?.name == "MageArmor");
                if (created[0] == null) yield return null;
            }

            Buff control = created[0];
            Buff wingsBefore = FindBuff(flyer, PlayBuff);
            // The inspected instance is the flight's own source: the only Wings instance of that blueprint on the flyer,
            // active, and the flight's source token names that blueprint (Codex round 16).
            int wingsInstancesBefore = flyer.Descriptor.Buffs.Enumerable.Count(b => b.Blueprint.name == PlayBuff);
            dispel["before"] = new JObject
            {
                ["wingsInstances"] = wingsInstancesBefore, ["wingsActive"] = wingsBefore?.Active,
                ["wings"] = wingsBefore != null, ["wingsFromSpell"] = wingsBefore?.IsFromSpell, ["wingsNotDispelable"] = wingsBefore?.IsNotDispelable,
                ["controlApplied"] = control != null, ["controlFromSpell"] = control?.IsFromSpell, ["ownedAltitude"] = product.OwnedAltitude(flyer),
            };
            var attempts = new JArray();
            dispel["dispelAttempts"] = attempts;
            // The same flight throughout: its source token, and no event for the flyer while the casts resolve.
            string flightBefore = product.SourcedFlightOf(flyer);
            long dispelCursor = product.EventsRecorded;
            // The flyer measured at its takeoff height (0.5 m) before the first cast, after every attempt, and at the end.
            var heights = new JArray();
            dispel["measuredAboveSurface"] = heights;
            heights.Add(F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]));
            // The game's own dispel rule, observed: which buffs each cast's RuleDispelMagic tried, and whether it succeeded.
            // The flyer's measured height at the moment each dispel rule resolves (not only at the sampled checkpoints).
            var dispelLog = new DispelLog { HeightNow = () => F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]) };
            EventBus.Subscribe(dispelLog);
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("unsubscribeDispelLog", () => EventBus.Unsubscribe(dispelLog)));
            // Every spell cast by anyone while the dispels resolve (a rule's own context is the dispelled buff's, so the
            // dispel is tied to the cast by the window: the window's only cast must be the caster's Dispel Magic).
            var castLog = new CastLog();
            EventBus.Subscribe(castLog);
            scenarioCleanups.Add(new System.Collections.Generic.KeyValuePair<string, Action>("unsubscribeCastLog", () => EventBus.Unsubscribe(castLog)));
            for (int attempt = 0; attempt < MaxDispelAttempts && control != null && flyer.Descriptor.Buffs.Enumerable.Contains(control); attempt++)
            {
                int rulesBefore = dispelLog.Entries.Count, castsBefore = castLog.Entries.Count;
                bool presentBefore = flyer.Descriptor.Buffs.Enumerable.Contains(control);
                JObject cast = Cast(ally, flyer, "DispelMagicTarget");
                yield return Seconds(2f);
                bool presentAfter = flyer.Descriptor.Buffs.Enumerable.Contains(control);
                var rules = dispelLog.Entries.Skip(rulesBefore).ToList();
                var casts = castLog.Entries.Skip(castsBefore).ToList();
                cast["castsInWindow"] = new JArray(casts.Select(c => new JObject { ["spell"] = c.Spell, ["byCaster"] = c.Caster == ally }));
                bool onlyOurDispel = casts.Count == 1 && casts[0].Caster == ally && casts[0].Spell == "DispelMagicTarget";
                CastLog.Entry ourCast = onlyOurDispel ? casts[0] : null;
                cast["controlStillPresent"] = presentAfter;
                cast["dispelRules"] = new JArray(rules.Select(r => new JObject
                {
                    ["buff"] = r.Buff?.Blueprint.name, ["isControl"] = r.Buff == control, ["isWings"] = r.Buff == wingsBefore, ["success"] = r.Success,
                    ["byCaster"] = r.Initiator == ally, ["buffContextAbility"] = r.Ability, ["reasonAbility"] = r.ReasonAbility,
                    ["reasonAbilityIsThisCast"] = ourCast != null && r.ReasonAbilityData != null && ReferenceEquals(r.ReasonAbilityData, ourCast.SpellData),
                    ["reasonContextIsThisCast"] = ourCast != null && r.ReasonContext != null && ReferenceEquals(r.ReasonContext, ourCast.Context),
                    ["flyerAboveSurfaceAtRule"] = r.FlyerAboveSurface,
                }));
                // Credited only when the window's only cast was the caster's Dispel Magic, a dispel rule by that caster
                // succeeded on the exact control buff, and it is gone (run 20261206T212135Z: the rule's context ability is
                // the dispelled buff's, MageArmor).
                cast["removedByThisCast"] = (string)cast["result"] == "cast" && presentBefore && !presentAfter
                    && onlyOurDispel && rules.Any(r => r.Buff == control && r.Success && r.Initiator == ally && TracedTo(r, ourCast) && Near(r.FlyerAboveSurface, low, 0.05f));
                cast["sameWingsPresent"] = wingsBefore != null && flyer.Descriptor.Buffs.Enumerable.Contains(wingsBefore);
                heights.Add(F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]));
                attempts.Add(cast);
            }

            EventBus.Unsubscribe(dispelLog);
            EventBus.Unsubscribe(castLog);
            dispel["dispelRuleOnWings"] = dispelLog.Entries.Any(r => r.Buff == wingsBefore);
            string[] flyerEvents = NewEvents(dispelCursor).Where(e => e.Contains(flyer.UniqueId)).ToArray();
            bool eventWindowComplete = product.EventsRecorded - dispelCursor <= product.RecentEvents().Length; // not clipped by the 200-event buffer
            dispel["eventWindowComplete"] = eventWindowComplete;
            dispel["flightBefore"] = flightBefore;
            dispel["flightAfter"] = product.SourcedFlightOf(flyer);
            dispel["flyerEventsDuringDispel"] = new JArray(flyerEvents);
            dispel["flightSerialAfter"] = product.FlightSerialOf(flyer);
            heights.Add(F(NativeProbe.Unit(flyer, product)["entityAboveSurface"]));
            bool heldAirborne = heights.Count >= 3 && heights.All(h => Near((float?)h, low, 0.05f));
            bool sameFlight = third != null && third.Accepted && flightSerial > 0 && product.FlightSerialOf(flyer) == flightSerial
                && flightBefore != null && flightBefore == product.SourcedFlightOf(flyer) && flyerEvents.Length == 0 && eventWindowComplete;
            bool controlRemoved = control != null && attempts.Any(a => (bool?)a["removedByThisCast"] == true);
            int wingsInstancesAfter = flyer.Descriptor.Buffs.Enumerable.Count(b => b.Blueprint.name == PlayBuff);
            dispel["wingsInstancesAfter"] = wingsInstancesAfter;
            bool sameWings = wingsBefore != null && flyer.Descriptor.Buffs.Enumerable.Contains(wingsBefore) && attempts.All(a => (bool?)a["sameWingsPresent"] == true)
                && wingsInstancesBefore == 1 && wingsInstancesAfter == 1 && wingsBefore.Active
                && flightBefore != null && flightBefore.StartsWith(PlayBuff + "#", StringComparison.Ordinal);
            dispel["after"] = new JObject
            {
                ["controlRemoved"] = controlRemoved, ["sameWings"] = sameWings, ["source"] = product.ActiveFlightSource(flyer),
                ["ownedAltitude"] = product.OwnedAltitude(flyer), ["flyer"] = NativeProbe.Unit(flyer, product),
            };
            Check("source play: Dispel Magic on the airborne flyer removed the Mage Armor control but left the same Wings buff (not from a spell; no dispel rule on it) and the same flight",
                third != null && third.Accepted && control != null && controlRemoved && wingsBefore != null && wingsBefore.IsFromSpell == false
                && sameWings && sameFlight && heldAirborne && !(bool)dispel["dispelRuleOnWings"] && product.ActiveFlightSource(flyer) == PlayBuff && product.OwnedAltitude(flyer) == low, dispel);

            // Land; the common teardown removes the granted feature and any control buff left.
            Outcome(flyer, "land", dispel, "landAtEnd");
            yield return Seconds(1f);
            dispel["groundedAtEnd"] = LandedState(flyer);
            combatStates["afterDispel"] = Game.Instance.Player.IsInCombat;
            var combat = new JObject { ["snapshots"] = combatStates, ["framesWatched"] = watcher.Frames, ["framesInCombat"] = watcher.FramesInCombat };
            Check("source play: the whole scenario ran out of combat (five phase snapshots and every frame sampled out of combat)",
                combatStates.Count == 6 && combatStates.Properties().All(p => (bool?)p.Value == false) && watcher.Frames > 100 && watcher.FramesInCombat == 0, combat);
        }

        /// <summary>After the lost-source landing: a walk of at least 1 m, with carrier and ground clearance on every frame.</summary>
        private IEnumerator SourcePlayGroundMove(UnitEntityData flyer, JObject into)
        {
            Vector3 start = flyer.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + flyer.View.transform.forward * 2.5f).clampedPosition;
            var move = new UnitMoveTo(target, 0.3f);
            flyer.Commands.Run(move);
            float maxCarrier = 0f, maxAboveGround = 0f;
            int frames = 0, withoutGround = 0;
            bool finishedInLoop = false;
            void Sample()
            {
                maxCarrier = Math.Max(maxCarrier, Math.Abs(flyer.FlyHeight));
                float? ground = NativeProbe.GroundBelow(flyer.Position);
                if (ground.HasValue) maxAboveGround = Math.Max(maxAboveGround, Math.Abs(flyer.Position.y - ground.Value)); // either side of the ground
                else withoutGround++;
                frames++;
            }

            // Every frame of the move, the completion frame included (it must be observed inside the loop), and once more
            // after the settling wait.
            for (float w = 0f; w < 8f; w += Time.unscaledDeltaTime)
            {
                Sample();
                if (move.IsFinished)
                {
                    finishedInLoop = true;
                    break;
                }

                yield return null;
            }

            yield return Seconds(0.5f);
            Sample();
            float travelled = HorizontalDistance(start, flyer.Position);
            var moved = new JObject
            {
                ["finished"] = move.IsFinished, ["result"] = move.Result.ToString(), ["commanded"] = HorizontalDistance(start, target), ["travelled"] = travelled,
                ["toDestination"] = HorizontalDistance(flyer.Position, target), ["frames"] = frames, ["framesWithoutGround"] = withoutGround,
                ["maxCarrier"] = maxCarrier, ["maxAbsAboveGround"] = maxAboveGround, ["finishedInLoop"] = finishedInLoop, ["after"] = NativeProbe.Unit(flyer, product),
            };
            into["groundMove"] = moved;
            Check("source play: after the lost-source landing the flyer walks at least 1 m on the ground (carrier 0 and on the ground every frame, arrived)",
                finishedInLoop && move.Result == UnitCommand.ResultType.Success && travelled >= 1f && HorizontalDistance(flyer.Position, target) <= 0.45f
                && frames > 0 && withoutGround == 0 && maxCarrier == 0f && maxAboveGround < 0.2f && LandedState(flyer), moved);
        }

        /// <summary>
        /// One control step from its starting state: the key when it passes the per-press rule, otherwise the same command
        /// directly ("api"), which must be accepted. Records the start, the key result and the route separately.
        /// </summary>
        private IEnumerator PlayStep(UnitEntityData flyer, byte key, string command, string keyName, Func<bool> startState, Func<bool> expected, JObject into, string label)
        {
            var step = new JObject { ["key"] = keyName, ["command"] = command, ["started"] = startState() };
            into[label] = step;
            if (!(bool)step["started"]) yield break;
            var keyStep = new KeyStepResult();
            yield return KeyStep(key, keyName, KeyWait, expected, step, keyStep);
            step["keyStatus"] = keyStep.Status;
            if (keyStep.Status == "pass")
            {
                step["route"] = "key";
                step["reached"] = expected();
                yield break;
            }

            step["route"] = "api";
            if (!expected() && startState())
            {
                CommandOutcome api = Outcome(flyer, command, step, "api");
                step["apiAccepted"] = api != null && api.Accepted;
                yield return Seconds(KeyWait);
            }

            step["reached"] = expected();
        }

        /// <summary>
        /// A step passed: it started from its state, reached its result, and by an accepted route: the key, or the direct
        /// command only when the key was withheld (never dispatched).
        /// </summary>
        private static bool StepPassed(JToken step) =>
            step != null && (bool?)step["started"] == true && (bool?)step["reached"] == true
            && ((string)step["route"] == "key"
                || ((string)step["route"] == "api" && (string)step["keyStatus"] == "not_run" && (bool?)step["apiAccepted"] == true)); // a dispatched key that failed fails the step

        /// <summary>The held flight took off on an instance of the named source buff (its token is "BuffName#n").</summary>
        private bool SourcedOn(UnitEntityData flyer, string buffName) => (product.SourcedFlightOf(flyer) ?? "").StartsWith(buffName + "#", StringComparison.Ordinal);

        /// <summary>The product events recorded since a cursor (the buffer keeps only the last 200).</summary>
        private string[] NewEvents(long cursor)
        {
            string[] events = product.RecentEvents();
            long recorded = product.EventsRecorded - cursor;
            return events.Skip(Math.Max(0, events.Length - (int)Math.Min(recorded, events.Length))).ToArray();
        }

        /// <summary>Every RuleDispelMagic the game triggers: the buff it tried, whether it succeeded, who cast it and with what.</summary>
        private sealed class DispelLog : IGlobalRulebookHandler<RuleDispelMagic>
        {
            public sealed class Entry
            {
                public Buff Buff;
                public bool Success;
                public UnitEntityData Initiator;
                public string Ability; // the rule's own context: the dispelled buff's
                public string ReasonAbility; // the rule's reason: the ability that caused it
                public object ReasonAbilityData;
                public object ReasonContext;
                public float? FlyerAboveSurface; // measured when the rule resolved
            }

            public Func<float?> HeightNow;

            public readonly System.Collections.Generic.List<Entry> Entries = new System.Collections.Generic.List<Entry>();

            public void OnEventAboutToTrigger(RuleDispelMagic evt)
            {
            }

            public void OnEventDidTrigger(RuleDispelMagic evt)
            {
                var entry = new Entry();
                try
                {
                    entry.Buff = evt.Buff;
                    entry.Success = evt.Success;
                    entry.Initiator = evt.Initiator;
                    entry.Ability = evt.Context?.SourceAbility?.name;
                    entry.ReasonAbilityData = evt.Reason?.Ability;
                    entry.ReasonAbility = evt.Reason?.Ability?.Blueprint?.name;
                    entry.ReasonContext = evt.Reason?.Context;
                    entry.FlyerAboveSurface = HeightNow?.Invoke();
                }
                catch (Exception)
                {
                    entry.Success = false;
                }

                Entries.Add(entry);
            }
        }

        /// <summary>Counts frames, and frames during which the party is in combat.</summary>
        private sealed class CombatWatch : MonoBehaviour
        {
            public int Frames;
            public int FramesInCombat;

            private void LateUpdate()
            {
                Frames++;
                try { if (Game.Instance.Player.IsInCombat) FramesInCombat++; }
                catch (Exception) { FramesInCombat++; } // unreadable counts against the claim
            }
        }

        /// <summary>Every spell cast the game triggers: who cast it, which ability, and its objects (for tracing a rule to it).</summary>
        private sealed class CastLog : IGlobalRulebookHandler<RuleCastSpell>
        {
            public sealed class Entry
            {
                public UnitEntityData Caster;
                public string Spell;
                public object SpellData;
                public object Context;
            }

            public readonly System.Collections.Generic.List<Entry> Entries = new System.Collections.Generic.List<Entry>();

            public void OnEventAboutToTrigger(RuleCastSpell evt)
            {
            }

            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                var entry = new Entry();
                try
                {
                    entry.Caster = evt.Initiator;
                    entry.SpellData = evt.Spell;
                    entry.Spell = evt.Spell?.Blueprint?.name;
                    object process = evt.ExecutionProcess;
                    entry.Context = process?.GetType().GetProperty("Context")?.GetValue(process, null);
                }
                catch (Exception)
                {
                }

                Entries.Add(entry);
            }
        }

        /// <summary>
        /// The dispel rule was caused by this exact cast: its reason carries this cast's own ability data and its own execution
        /// context, by reference (run 20261206T222742Z observed both); the name alone is not enough.
        /// </summary>
        private static bool TracedTo(DispelLog.Entry rule, CastLog.Entry cast) =>
            cast != null && rule.ReasonAbilityData != null && ReferenceEquals(rule.ReasonAbilityData, cast.SpellData)
            && rule.ReasonContext != null && ReferenceEquals(rule.ReasonContext, cast.Context);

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
