using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// Sprint 17 · S17-2 (saves): the guarded writer/reader trials. A writer starts from the verified fast-start fixture, brings
    /// one flyer on Wings into a state, and writes one manual save once the flyer rests; a reader is a fresh game process that
    /// loads that save and must find the flyer at the saved height on the saved floor, then land it. The motion writer also asks
    /// for a save while the flyer climbs, travels, descends and lands (each refused by Flight before any slot is prepared); the
    /// fight writer records that the game itself refuses a save in real-time combat. The save boundary, its names and its
    /// counts are SaveBoundary's; the archive, transfer and cold-position rules are FlightSaveTrials.ps1's.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        // Sprint 20 (B4): s20-save-walk-* is a kind of this family (its writer saves on the grounded part of a passage walk).
        private bool S17Save => request.Scenario.StartsWith("s17-save-", StringComparison.Ordinal) || request.Scenario.StartsWith("s20-save-", StringComparison.Ordinal);
        private bool WalkingSave => request.Scenario == "s20-save-walk-write";
        private string S17Kind => S17Save ? request.Scenario.Split('-')[2] : null;
        private float? s17Height;

        // The writer's state, then the flyer at rest (SaveOnce saves at s17Height).
        private IEnumerator S17PrepareWriter()
        {
            switch (S17Kind)
            {
                case "motion": yield return S17Motion(); break;
                case "passage": yield return S17Passage(); break;
                case "teleport": yield return S17Teleport(); break;
                case "fight": yield return S17Fight(); break;
                case "walk": yield return S20WalkWriter(); yield break;
                default: throw new InvalidOperationException("Unknown S17 save trial.");
            }
            yield return Frames(12);
            s17Height = product.OwnedAltitude(flyer);
            trial["savedHeight"] = s17Height;
            RequireSave("at rest before the save", s17Height.HasValue && product.AimLegCount == 0 && !flyer.View.MovementAgent.IsReallyMoving
                && !Game.Instance.Player.IsInCombat, NativeProbe.Unit(flyer, product));
        }

        // Wings granted, slotted and taken off from a point (as PrepareWriter does).
        private IEnumerator S17Takeoff(Vector3 at)
        {
            yield return WorldStart(flyer, at, "save");
            var wings = flyer.Descriptor.ActivatableAbilities.Enumerable.Single(x => x.Blueprint.AssetGuid == DiagnoseWings[0][2]);
            trial["barSetup"] = EnsureWingsSlot(flyer, wings);
            yield return Frames(6);
            var launch = Outcome(flyer, "ascend", trial, "takeoff");
            yield return WaitFor("stable takeoff", 12, () => product.AimLegCount == 0 && ReachedStep(flyer, .5f));
            RequireSave("sourced takeoff", launch != null && launch.Accepted && launch.SpentSeconds == 0 && product.SourcedFlightOf(flyer) != null, trial["takeoff"]);
            yield return Frames(8);
        }

        private IEnumerator S17Climb(float height, string name)
        {
            trial[name] = product.TrySetAltitude(flyer, height);
            yield return WaitFor(name + " to " + height, 12, () => ReachedStep(flyer, height) && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(6);
        }

        // One save asked for while the flyer is in motion: Flight refuses it before any slot (the probe is SaveBoundary's). The
        // motion is read from the carrier, which moves; the owned altitude is the order's height at once (s17-s2a).
        private IEnumerator S17Probe(string state, Func<bool> underWay, JArray probes)
        {
            yield return WaitFor(state + " under way", 8, () => underWay() && SaveAllowedNow());
            var row = new JObject
            {
                ["state"] = state, ["frame"] = Time.frameCount, ["owned"] = product.OwnedAltitude(flyer), ["carrier"] = flyer.FlyHeight,
                ["moving"] = flyer.View.MovementAgent.IsReallyMoving, ["legs"] = product.AimLegCount, ["position"] = NativeProbe.V(flyer.Position)
            };
            probes.Add(row);
            int before = SaveBoundary.Probes;
            var info = Game.Instance.SaveManager.CreateNewSave(SaveBoundary.MotionProbeName);
            SaveBoundary.Probe(info);
            evidence.WriteJson("trial-probe.json", trial);
            Game.Instance.SaveGame(info);
            row["message"] = product.PlayerMessage;
            yield return Frames(2);
            SaveBoundary.Verify();
            row["probes"] = SaveBoundary.Probes - before;
            RequireSave("refused while " + state, SaveBoundary.Probes == before + 1 && SaveBoundary.Prepared == 0 && SaveBoundary.Requests == 0
                && ((string)row["message"] ?? "").Contains("before saving"), row);
        }

        // Refused while climbing, travelling, descending and landing; accepted once it hovers at rest (the save itself). The
        // vertical moves are the player's height commands, which climb and descend at the flight's speed (an API altitude is set
        // at once out of combat, so nothing is in motion to refuse: s17-s2b).
        private IEnumerator S17Motion()
        {
            var site = new JObject();
            yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "TR2"), site);
            if (!(bool)site["loaded"]) throw new InvalidOperationException("Missing throne room.");
            yield return S17Takeoff(AisleHome);
            var probes = new JArray();
            trial["probes"] = probes;
            var climb = Outcome(flyer, "ascend", trial, "climb");
            yield return S17Probe("climbing", () => flyer.FlyHeight > .55f && flyer.FlyHeight < 1.45f, probes);
            yield return WaitFor("climb to 1.5", 12, () => ReachedStep(flyer, 1.5f) && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(6);
            var go = new UnitMoveTo(AisleWalk, .3f);
            flyer.Commands.Run(go);
            yield return S17Probe("travelling", () => flyer.View.MovementAgent.IsReallyMoving, probes);
            yield return WaitFor("travel finished", 12, () => go.IsFinished && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(6);
            var descent = Outcome(flyer, "descend", trial, "descent");
            yield return S17Probe("descending", () => flyer.FlyHeight < 1.45f && flyer.FlyHeight > .55f, probes);
            yield return WaitFor("descent to 0.5", 12, () => ReachedStep(flyer, .5f) && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(6);
            var landing = Outcome(flyer, "land", trial, "land");
            yield return S17Probe("landing", () => flyer.FlyHeight < .45f && flyer.FlyHeight > .05f, probes);
            yield return WaitFor("landed", 15, () => !product.OwnedAltitude(flyer).HasValue && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(8);
            RequireSave("landed between", climb != null && climb.Accepted && descent != null && descent.Accepted && landing != null && landing.Accepted
                && (bool)Snapshot(flyer, 0)["ok"]);
            var again = Outcome(flyer, "ascend", trial, "takeoffAgain");
            yield return WaitFor("takeoff again", 12, () => product.AimLegCount == 0 && ReachedStep(flyer, .5f) && !flyer.View.MovementAgent.IsReallyMoving);
            RequireSave("four refusals, then airborne at rest", again != null && again.Accepted && probes.Count == 4 && SaveBoundary.Probes == 4);
        }

        // A planned passage across Vordakai's Tomb's arch at 2.5 m that ends at an unstepped height (the climb back under the caps).
        private IEnumerator S17Passage()
        {
            var site = new JObject();
            trial["site"] = site;
            yield return VisitPoint(CeilingPoints.All.Single(p => p.Id == "VT2"), site);
            if (!(bool)site["loaded"]) throw new InvalidOperationException("Missing Vordakai's Tomb.");
            foreach (var u in LivingUnits().Where(u => u.IsPlayersEnemy && !Game.Instance.Player.Party.Contains(u)).ToList())
            {
                clearedBystanders.Add(u);
                u.IsInGame = false;
            }
            StartInjector();
            var input = new DestinationSample { Ui = true };
            AimInjector.Destination = input;
            bool destinations = product.DestinationControls;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("restoreDestinations", () => product.SetDestinationControls(destinations)));
            yield return S17Takeoff(South);
            yield return S17Climb(2.5f, "high");
            product.SetDestinationControls(true);
            Focus(flyer);
            yield return Frames(6);
            Vector3 screen = Game.GetCamera().WorldToScreenPoint(North);
            input.Ui = false;
            input.Ground = North;
            input.X = screen.x;
            input.Y = screen.y;
            yield return Seconds(.6f);
            var passage = new JObject { ["label"] = product.AimLabel };
            trial["passage"] = passage;
            int orders = product.AimOrdersCommitted;
            Game.Instance.ClickEventsController.GetHandler<ClickGroundHandler>().OnClick(null, North, 0, false, false);
            passage["groundClick"] = (string)product.Optional("LastGroundClick");
            float end = Time.realtimeSinceStartup + 14f;
            float lowest = 9f;
            yield return Frames(2);
            while (Time.realtimeSinceStartup < end && (product.AimLegCount > 0 || flyer.View?.AgentASP?.IsReallyMoving == true || PlaytestStaged()))
            {
                lowest = Math.Min(lowest, product.OwnedAltitude(flyer) ?? 9f);
                yield return null;
            }
            input.Ui = true;
            AimInjector.Destination = null;
            product.SetDestinationControls(false);
            yield return Frames(12);
            float final = product.OwnedAltitude(flyer) ?? -1f;
            float step = Mathf.Abs(final - Mathf.Round(final * 2f) / 2f);
            passage["lowest"] = lowest;
            passage["final"] = final;
            passage["offStep"] = step;
            passage["rest"] = (flyer.Position - North).To2D().magnitude;
            passage["committed"] = product.AimOrdersCommitted - orders;
            passage["message"] = product.PlayerMessage;
            RequireSave("passage ended at an unstepped height", (int)passage["committed"] == 1 && (float)passage["rest"] < .6f && lowest < 2.4f
                && final > .5f && step > .02f, passage);
        }

        // Dimension Door from 2 m to a floor at least 0.6 m higher or lower (the open area's stacked floors), arriving at 2 m there.
        private IEnumerator S17Teleport()
        {
            yield return EnterOpenArea(flyer, second, false);
            if (!openSpot.HasValue) throw new InvalidOperationException("No outdoor footprint.");
            yield return S17Takeoff(openSpot.Value);
            yield return S17Climb(2f, "high");
            var door = ResourcesLibrary.LibraryObject.GetAllBlueprints().OfType<BlueprintAbility>()
                .Where(x => x.GetComponent<AbilityCustomDimensionDoor>() != null)
                .OrderBy(x => x.name == "DimensionDoorCasterOnly" ? 0 : x.name == "DimensionDoor" ? 1 : 2).FirstOrDefault();
            var fact = door == null ? null : flyer.Descriptor.AddFact(door) as Ability;
            var counter = new CastCounter { Caster = flyer };
            EventBus.Subscribe(counter);
            scenarioCleanups.Add(new KeyValuePair<string, Action>("teleport counter", () => EventBus.Unsubscribe(counter)));
            Vector3 here = GroundOf(flyer);
            Vector3? other = null;
            float best = 0f;
            for (int ring = 3; ring <= 16 && !other.HasValue; ring++)
                for (int k = 0; k < 24; k++)
                {
                    Vector3 probe = here + Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward * ring;
                    if (!Physics.Raycast(probe + Vector3.up * 12f, Vector3.down, out RaycastHit hit, 30f, NativeProbe.GroundMask)) continue;
                    float dy = Mathf.Abs(hit.point.y - here.y);
                    var node = ObstacleAnalyzer.GetNearestNode(hit.point);
                    if (dy < .6f || dy > 6f || node.node == null || !node.node.Walkable || (node.clampedPosition - hit.point).magnitude > .2f) continue;
                    if (dy > best) { best = dy; other = hit.point; }
                }
            var stacked = new JObject { ["found"] = other.HasValue && fact != null, ["floorDelta"] = best, ["fromFloor"] = here.y };
            trial["teleport"] = stacked;
            RequireSave("another floor found", other.HasValue && fact != null, stacked);
            Select(flyer);
            Focus(flyer);
            yield return Frames(4);
            yield return PlaytestBlink(flyer, fact.Data, other.Value, counter, stacked);
            stacked["toFloor"] = other.Value.y;
            // The floor reached, observed under the flyer (Codex round 14, R13-F4: the target alone is not the floor reached).
            float reached = GroundOf(flyer).y;
            stacked["arrivalSupport"] = reached;
            RequireSave("arrived at 2 m on the other floor", PlaytestArrived(stacked, 2f) && Mathf.Abs(reached - other.Value.y) < .05f
                && Mathf.Abs(reached - here.y) >= .6f, stacked);
        }

        // A real-time fight on Wings at 1.5 m against a native kobold: the game refuses a save while it lasts; the fight is won
        // (test damage) and the flyer stays at its height.
        private IEnumerator S17Fight()
        {
            SettingsEntityBool turnBased = SettingsRoot.Instance.EnableTurnBasedMode;
            bool turnBasedBefore = turnBased.CurrentValue;
            scenarioCleanups.Add(new KeyValuePair<string, Action>("turn-based setting", () =>
            {
                Game.Instance.IsPaused = false;
                turnBased.CurrentValue = turnBasedBefore;
            }));
            if (turnBasedBefore) turnBased.CurrentValue = false;
            yield return EnterOpenArea(flyer, second, false);
            if (!openSpot.HasValue) throw new InvalidOperationException("No outdoor footprint.");
            yield return S17Takeoff(openSpot.Value);
            yield return S17Climb(1.5f, "high");
            Vector3 home = GroundOf(flyer);
            Vector3 forward = AwayFromCamera(flyer);
            forward.y = 0f;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            var fight = new JObject();
            trial["fight"] = fight;
            var enemy = SpawnEnemy(MeleeEnemyName, home + right * 5f);
            RequireSave("native opponent", enemy != null, fight);
            RaiseHitPoints(enemy);
            RaiseHitPoints(flyer);
            RaiseHitPoints(second);
            StartCombat(enemy, flyer);
            yield return SecondsRealtime(2f);
            Game.Instance.IsPaused = false;
            yield return SecondsRealtime(2f);
            Game.Instance.IsPaused = false;
            fight["inCombat"] = Game.Instance.Player.IsInCombat;
            fight["turnBased"] = TurnBasedReady();
            fight["saveAllowed"] = Game.Instance.SaveManager.IsSaveAllowed();
            fight["height"] = product.OwnedAltitude(flyer);
            RequireSave("the game refuses a save in real-time combat", Game.Instance.Player.IsInCombat && !TurnBasedReady()
                && !Game.Instance.SaveManager.IsSaveAllowed(), fight);
            var foes = Game.Instance.State.Units.Where(u => u != null && !u.Destroyed && u.IsPlayersEnemy && (u.IsInCombat || u == enemy)).ToList();
            fight["foes"] = foes.Count;
            foreach (var foe in foes) foe.Descriptor.Damage = foe.Descriptor.Stats.HitPoints.ModifiedValue + 100;
            for (float w = 0f; w < 15f && Game.Instance.Player.IsInCombat; w += .25f)
            {
                Game.Instance.IsPaused = false;
                yield return SecondsRealtime(.25f);
            }
            Game.Instance.IsPaused = false;
            yield return Seconds(1f);
            fight["after"] = product.OwnedAltitude(flyer);
            RequireSave("the fight won, the flyer still at its height", !Game.Instance.Player.IsInCombat && ReachedStep(flyer, 1.5f), fight);
        }

        // The cold reader: the flyer found at the saved height on the saved floor (compared with the writer's record by the
        // transfer rules), out of combat, then landed there.
        private IEnumerator S17AfterLoad(float first)
        {
            TrialUnpause();
            Select(flyer);
            Focus(flyer);
            yield return Frames(10);
            evidence.Shot("cold-before");
            if (first > 0) yield return WitnessIcon(true);
            var restored = new JObject
            {
                ["owned"] = product.OwnedAltitude(flyer), ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["area"] = Game.Instance.CurrentlyLoadedArea.AssetGuid, ["legs"] = product.AimLegCount
            };
            trial["restored"] = restored;
            RequireSave("restored airborne, out of combat", first > 0 && !Game.Instance.Player.IsInCombat && product.AimLegCount == 0, restored);
            var landing = Outcome(flyer, "land", trial, "land");
            yield return WaitFor("cold landing", 15, () => !product.OwnedAltitude(flyer).HasValue && !flyer.View.MovementAgent.IsReallyMoving);
            yield return Frames(8);
            var landed = Snapshot(flyer, 0);
            trial["landed"] = landed;
            var start = (JObject)trial["first"];
            RequireSave("landed on the saved floor", landing != null && landing.Accepted && (bool)landed["ok"]
                && Math.Abs((float)landed["x"] - (float)start["x"]) <= .05f && Math.Abs((float)landed["z"] - (float)start["z"]) <= .05f
                && start["support"].Type != JTokenType.Null && landed["support"].Type != JTokenType.Null
                && Math.Abs((float)landed["support"] - (float)start["support"]) <= .05f, landed);
            yield return WitnessIcon(false);
        }
    }
}
