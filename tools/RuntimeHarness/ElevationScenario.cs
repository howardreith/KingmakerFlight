using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// S01-A native scenario: load the fixture in the isolated profile, record window-message input, then raise one humanoid with
    /// the product, hold, sweep altitude while querying the native melee path, land, and verify ordinary grounded movement
    /// plus every interruption release (disable, fault, foreign writer, area unload, repeated cycles, a same-value handoff to a
    /// native writer, the loader's unload refused while a release is pending and completed afterwards).
    /// Each check passes only on measured preconditions and outcomes (ScenarioChecks). Stage observations and the writer trace are recorded
    /// for review. The "s01a-teardown" variant aborts right after a confirmed takeoff to prove the harness teardown; the
    /// "s01a-deadline" variant stays airborne until the host's deadline stops it, proving release at expiry.
    /// </summary>
    internal sealed partial class ElevationScenario
    {
        private const float HoldAltitude = 3f;
        private static readonly float[] Sweep = { 0.5f, 1f, 1.5f, 2f, 3f, 4f, 5f, 6f, 8f };

        private readonly HarnessRequest request;
        private readonly Evidence evidence;
        private readonly JObject result;
        private readonly JArray checks = new JArray();
        private readonly JArray stages = new JArray();
        private readonly HarmonyInstance harmony;
        private ProductAccess product;
        private UnitEntityData flyer;
        // State the harness changes, captured before it changes it, so cleanup restores exactly that and nothing else.
        private float? harnessCarrierWrite;
        // The native writer the harness attached for the same-value handoff (removed by the step or by teardown).
        private UnitPartInPit harnessPitPart;

        /// <summary>
        /// The harness restored its own carrier value to the ground but the placement that followed failed: a later cleanup
        /// retries it, only while the carrier still holds that ground value and no native writer acts on the unit.
        /// </summary>
        private bool harnessPlacementPending;
        private bool? originalPaused;
        private bool? originalProductActive;
        private readonly HarnessChange<bool> pauseChange = new HarnessChange<bool>();
        private readonly HarnessChange<bool> activationChange = new HarnessChange<bool>();
        // Set only once the product's registered unload callback confirmed the unload (returned true): the product is inert
        // afterwards and teardown must not re-enable it.
        private bool unloaded;

        /// <summary>The loader's unload callback was invoked (its outcome may be a refusal or unknown); see <see cref="unloaded"/>.</summary>
        private bool unloadAttempted;

        /// <summary>The first unload callback's own outcome, preserved for teardown: true, false (refused), or null (it threw).</summary>
        private bool? unloadFirstReturned;
        /// <summary>Set by the host: brings its deadline forward (the deadline proof).</summary>
        public Action<DateTime> ShortenDeadline;
        private bool recording;
        private string recordingSegment;

        public ElevationScenario(HarnessRequest request, Evidence evidence, JObject result)
        {
            this.request = request;
            this.evidence = evidence;
            this.result = result;
            // Scenario-only patches (writer trace, fault injection) live in their own instance, so teardown can remove
            // them without touching the profile-isolation patches that stay for the whole process.
            harmony = HarmonyInstance.Create("howardreith.kingmaker.flight.runtimeharness.scenario");
            result["checks"] = checks;
            result["stages"] = stages;
        }

        /// <summary>Called every rendered frame by the host while recording.</summary>
        public void OnFrame()
        {
            if (recording && request.RecordEveryFrames > 0 && Time.frameCount % request.RecordEveryFrames == 0) evidence.Frame(recordingSegment);
        }

        // Only the lab inventory and library survey need a pre-load blueprint
        // request. Replay the actual casts, controls and saves on the player path.
        private ProductAccess playerFlight;
        private JObject playerOption;

        private void ChooseSpellFlight()
        {
            var api = ProductAccess.Find();
            playerOption = new JObject { ["before"] = api.SpellFlightOption, ["beforeAdmitted"] = api.FlySpellFlightAdmitted };
            result["playerOption"] = playerOption;
            if (api.SpellFlightOption || api.FlySpellFlightAdmitted || result["flySpellRequest"] != null || result["flySpellSuppress"] != null)
                throw new InvalidOperationException("An unrequested default-off start was required");
            playerFlight = api;
            string refusal = api.SetSpellFlightOption(true);
            playerOption["refusal"] = refusal;
            playerOption["saved"] = api.SpellOptionInFile;
            playerOption["admitted"] = api.FlySpellFlightAdmitted;
            playerOption["wizard3"] = new JArray(WizardLevel3Flies());
            string expected = WithCallOfTheWild ? CotwFlyAbilityGuid : FlightFlyAbilityGuid;
            RequireSave("ordinary option", refusal == null && api.SpellFlightOption && api.SpellOptionInFile == true &&
                api.FlySpellFlightAdmitted && WizardLevel3Flies().SequenceEqual(new[] { expected }), playerOption);
        }

        private void RestoreSpellFlight(JObject record)
        {
            if (playerFlight == null) return;
            Attempt(record, "restoreSpellFlight", () =>
            {
                string refusal = playerFlight.SetSpellFlightOption(false);
                playerOption["restored"] = refusal == null && !playerFlight.SpellFlightOption && !playerFlight.FlySpellFlightAdmitted
                    && playerFlight.SpellOptionInFile == false && !WizardLevel3Flies().Contains(FlightFlyAbilityGuid);
                if (!(bool)playerOption["restored"]) throw new InvalidOperationException(refusal ?? "Spell flight settings did not restore");
            });
        }

        public IEnumerator Run()
        {
            yield return WaitFor("main menu", 240, () => UnityEngine.Object.FindObjectOfType<MainMenu>() != null && Game.Instance?.SaveManager != null);
            if ((request.Scenario.StartsWith("s13-fly-", StringComparison.Ordinal) && request.Scenario != "s13-fly-unrequested-open")
                || (request.Scenario.StartsWith("s13-air-", StringComparison.Ordinal) && request.Scenario != "s13-air-absent-write")
                || request.Scenario.StartsWith("s15-mass-", StringComparison.Ordinal) || request.Scenario == "s24-mass-ordinary-open" || request.Scenario == "s25-overland-open"
                || request.Scenario == "s15-pose-open" || request.Scenario == "s15-formation-open" || request.Scenario == "s18-formation-open" || request.Scenario == "s22-formation-open" || request.Scenario.StartsWith("s15-turn-spell", StringComparison.Ordinal)
                || request.Scenario == "s13-spell-cast" || request.Scenario == "s13-learn-write" || PlaytestSpellScenario(request.Scenario)
                || request.Scenario == "s16-configs-open")
                ChooseSpellFlight();
            if (MassSave || HoverTrial || S17Save || request.Scenario.StartsWith("s12-", StringComparison.Ordinal) || request.Scenario.StartsWith("s13-air-", StringComparison.Ordinal))
            {
                yield return PersistenceTrial();
                yield break;
            }

            if (request.Scenario.StartsWith("s13-learn-", StringComparison.Ordinal))
            {
                yield return SpellTrial();
                yield break;
            }

            if (request.Scenario == "s14-fly-delayed-open")
            {
                product = ProductAccess.Find();
                result["inactiveAtMenu"] = OfferSnapshot();
                product.SetEnabled(true);
            }

            product = ProductAccess.Find();
            WriterTrace.Install(harmony);
            result["product"] = new JObject { ["version"] = product.Version, ["assemblySha256"] = Evidence.Sha256(product.Assembly.Location), ["active"] = product.Active };
            if (request.Scenario.StartsWith("s09-pad-", StringComparison.Ordinal) || request.Scenario.StartsWith("s09-destinations", StringComparison.Ordinal) || request.Scenario == "s06-aim-handover-open" || request.Scenario == "s08-combat-off-open"
                || request.Scenario.StartsWith("s13-fly-controls", StringComparison.Ordinal) || request.Scenario == "s13-fly-pad-open")
            {
                result["product"]["destinationControlsAtLoad"] = product.DestinationControls;
                result["product"]["pilotAtLoad"] = product.PilotEnabled;
            }
            Check("product loaded and enabled", product.Active, null);
            result["product"]["carrierHook"] = new JObject { ["ready"] = product.CarrierHookReady, ["status"] = product.CarrierHookStatus };
            Check("product carrier write hook ready: setter prefix and store gate installed with inlining disabled", product.CarrierHookReady, result["product"]["carrierHook"]);
            // The mods the loader actually loaded, against the launcher's staging receipt, in every scenario: the
            // launcher's verdict requires exactly Flight, its harness and the staged mods, each staged mod active at the
            // staged version with the staged assembly, so a mod that was only copied earns no compatibility credit.
            var modStack = new JObject();
            ExpectedGraph(modStack);
            result["modStack"] = modStack;
            // Only the legacy scenarios whose wingless test flyer takes off use the product's developer override
            // (SourceRules.UsesUnsourcedFlight: the Sprint 01 cases and the Sprint 02 reach, movement and encounter cases).
            // Every other scenario leaves it off, so a takeoff needs an active flight source, as for a player (owner amendment
            // of 2026-12-14, F3; review R6-F2 on PR #23: the fixture tool and the surveys need no flight). Teardown restores
            // the previous setting.
            originalAllowUnsourced = product.AllowUnsourcedFlight;
            product.AllowUnsourcedFlight = SourceRules.UsesUnsourcedFlight(request.Scenario);
            result["product"]["allowUnsourcedFlight"] = product.AllowUnsourcedFlight;
            if (request.Scenario == "s00-make-fixture")
            {
                // Fixture tool: no fixture is loaded; a new vanilla game is started and saved inside the run profile.
                originalPaused = Game.Instance.IsPaused;
                originalProductActive = product.Active;
                yield return MakeFixture();
                yield break;
            }

            string savePath = Path.Combine(Game.Instance.SaveManager.SavePath, request.Save);
            Check("fixture is inside the isolated profile", File.Exists(savePath) && savePath.StartsWith(request.ProfileDir, StringComparison.OrdinalIgnoreCase), new JObject { ["path"] = savePath });
            SaveInfo save = Game.Instance.SaveManager.LoadZipSave(savePath);
            evidence.Event("load", new JObject { ["save"] = save?.Name });
            UnityEngine.Object.FindObjectOfType<MainMenu>().LoadGame(save); // EnterGame loads BaseMechanics first
            yield return WaitForLoaded();

            // The native melee query needs a melee threat hand on each side: fly the first melee-armed humanoid (the main
            // character when armed for melee) and use another melee-armed party member as the reference unit.
            List<UnitEntityData> armed = Game.Instance.Player.Party.Where(u => u.View != null && u.GetThreatHand() != null).ToList();
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            flyer = armed.Contains(main) ? main : armed.FirstOrDefault() ?? main;
            UnitEntityData ally = armed.Where(u => u != flyer).OrderBy(u => u.DistanceTo(flyer)).FirstOrDefault()
                ?? Game.Instance.Player.Party.Where(u => u != flyer && u.View != null).OrderBy(u => u.DistanceTo(flyer)).First();
            evidence.Event("pair", new JObject { ["melee-armed"] = new JArray(armed.Select(u => u.CharacterName)), ["flyer"] = flyer.CharacterName, ["ally"] = ally.CharacterName });
            result["environment"] = Environment(flyer, ally);
            WriterTrace.Trace(flyer.View);
            originalPaused = Game.Instance.IsPaused;
            originalProductActive = product.Active;
            Focus(flyer);
            yield return Seconds(2);

            if (request.Scenario == "s17-lifecycle")
            {
                yield return QualifyLifecycle(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s17-pad-passage")
            {
                // The console UI and its gamepad layers load with an area: gamepad mode before the tavern's transition.
                EnterGamepadMode();
                yield return PadPassage(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s16-passage-turn" || request.Scenario == "s16-passage-turn-off")
            {
                passagePilot = request.Scenario == "s16-passage-turn";
                yield return PlaytestPassageTurn(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s20-passage")
            {
                yield return PassageWalk(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s16-gather")
            {
                yield return PlaytestGather(flyer, ally);
                yield break;
            }

            if (request.Scenario.StartsWith("s16-attack-indoor", StringComparison.Ordinal))
            {
                playtestSpell = PlaytestSpellScenario(request.Scenario);
                // Pro review R25: the cap cell runs from a fresh load of its own (a third tavern fight in a row never started a turn).
                attackIndoorCap = request.Scenario.Contains("-cap");
                yield return PlaytestAttackIndoor(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s16-indoor" || request.Scenario == "s16-indoor-spell")
            {
                playtestSpell = PlaytestSpellScenario(request.Scenario);
                yield return PlaytestIndoor(flyer, ally);
                yield break;
            }

            if (request.Scenario.StartsWith("r01-", StringComparison.Ordinal))
            {
                if (request.Scenario == "r01-floor-pairs") yield return FloorPairs(flyer, ally, false);
                else if (request.Scenario == "r01-floor-guard") yield return FloorPairs(flyer, ally, true);
                else if (request.Scenario == "r01-airborne-floor") yield return IndoorFlight(flyer, ally);
                else if (request.Scenario == "r01-room-survey") yield return RoomSurvey();
                else if (request.Scenario == "r01-room-baseline") yield return WorldRun(flyer, ally, false);
                else if (request.Scenario == "r01-opening-survey") yield return OpeningSurvey();
                else if (request.Scenario == "r01-arch-audit") yield return StoneAudit(flyer, ally);
                else if (request.Scenario == "r01-galleries") yield return Galleries(flyer, ally);
                else if (request.Scenario == "r01-other-rooms") yield return OtherRooms(flyer, ally);
                else if (request.Scenario == "r01-gallery-input") yield return PlayHall(flyer, ally);
                else if (request.Scenario == "r01-crossing") yield return Crossing(flyer, ally, Passage.Stone);
                else if (request.Scenario == "r01-watchtower") yield return Crossing(flyer, ally, Passage.Tower);
                else if (request.Scenario == "r01-world-practice") yield return Practice(flyer, ally);
                else if (request.Scenario == "r01-throne-survey") yield return ChandelierSurvey(flyer);
                else if (request.Scenario == "r01-throne-crossing") yield return Crossing(flyer, ally, Passage.Throne);
                else if (request.Scenario == "r01-walk-replay") yield return Unflown(flyer);
                else if (request.Scenario == "r01-aisle-track") yield return AisleSweep(flyer, ally);
                else if (request.Scenario == "r01-carpet-track") yield return AisleSweep(flyer, ally, true);
                else if (request.Scenario == "r01-mesh-points") yield return MeshPoints();
                else yield return CeilingResearch(flyer);
                yield break;
            }

            if (request.Scenario == "s01a-teardown")
            {
                yield return AbortAfterTakeoff(flyer);
                yield break;
            }

            if (request.Scenario == "s01a-deadline")
            {
                yield return AirborneUntilDeadline(flyer);
                yield break;
            }

            if (request.Scenario == "s01a-unload-interrupt")
            {
                yield return AbortAfterRefusedUnload(flyer);
                yield break;
            }

            if (request.Scenario == "s05-source-stack")
            {
                yield return SourceStack(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s05-source-diagnose")
            {
                yield return SourceDiagnose(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s03-source-play")
            {
                yield return SourcePlay(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s03-hover-unload")
            {
                yield return HoverUnload(flyer);
                yield break;
            }

            if (request.Scenario == "s04-gamepad-probe")
            {
                yield return GamepadProbe(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s13-spell-cast")
            {
                yield return FlySpellCast(flyer);
                yield break;
            }

            if (request.Scenario == "s13-spell-inventory")
            {
                yield return FlySpellInventory(flyer);
                yield break;
            }

            if (request.Scenario == "s13-spell-survey")
            {
                yield return FlySpellSurvey(flyer);
                yield break;
            }

            if (request.Scenario == "s03-source-survey")
            {
                yield return SourceSurvey(flyer);
                yield break;
            }

            if (request.Scenario == "s02-open-survey")
            {
                yield return OpenSurvey(flyer, ally);
                yield break;
            }

            // The "-open" variants run the same scenario in a qualified open area (OpenAreaScenario).
            string scenario = BaseScenario(request.Scenario);
            // The camera must not follow the desktop's real pointer. With the game in front, a pointer at a screen edge
            // scrolls the camera for the whole run (2026-12-10, from 21:30Z: a Remote Desktop session reported the pointer
            // at 0,0 and would not let it be moved; every scenario that places the camera then failed, on any build). The
            // game's own setting for it is switched off for the run and put back to the game's default at cleanup.
            NoScreenEdgeScrolling();
            // The game's console UI and its gamepad layers load with an area, not on a runtime switch (run
            // 20261208T034015Z): the gamepad scenario switches to gamepad mode before the area transition.
            if (scenario == "s04-gamepad" || scenario == "s07-pad" || scenario.StartsWith("s09-pad-", StringComparison.Ordinal) || scenario == "s13-fly-pad" || scenario == "s15-pad" || scenario == "s17-pad-realtime") EnterGamepadMode();
            if (IsOpenVariant(request.Scenario))
            {
                yield return EnterOpenArea(flyer, ally, false);
                if (!openSpot.HasValue) yield break;
                result["openEnvironment"] = Environment(flyer, ally);
            }

            if (scenario == "s13-fly-unrequested")
            {
                yield return FlyUnrequested(flyer);
                yield break;
            }

            if (scenario == "s14-fly-saved" || scenario == "s14-fly-delayed")
            {
                yield return FlyLifecycle(flyer);
                yield break;
            }

            if (scenario == "s14-fly-ordinary")
            {
                yield return FlyOrdinary(flyer);
                yield break;
            }

            if (scenario == "s13-fly-descent")
            {
                yield return FlyDescentPlay(flyer);
                yield break;
            }

            if (scenario == "s13-fly-descent-turn")
            {
                yield return FlyDescentTurn(flyer);
                yield break;
            }

            if (scenario == "s13-fly-play")
            {
                yield return FlyPlay(flyer);
                yield break;
            }

            if (scenario == "s13-fly-landing")
            {
                yield return FlyLanding(flyer);
                yield break;
            }

            if (scenario == "s13-fly-wrong-icon")
            {
                yield return FlyWrongIcon(flyer);
                yield break;
            }

            if (scenario == "s13-fly-controls" || scenario == "s13-fly-controls-pilot")
            {
                yield return FlyControls(flyer, ally, scenario == "s13-fly-controls-pilot");
                yield break;
            }

            if (scenario == "s13-fly-pad")
            {
                yield return FlyPad(flyer, ally);
                yield break;
            }

            if (scenario == "s13-fly-crossing")
            {
                yield return FlyCrossing(flyer, ally);
                yield break;
            }

            if (scenario == "s13-fly-realtime")
            {
                yield return WithSourceWatch(FlyRealTime(flyer), flyer, ally, () => flySpellBuff);
                yield break;
            }

            if (scenario == "s13-fly-budget" || scenario == "s13-fly-budget-pilot")
            {
                yield return FlyBudget(flyer, scenario == "s13-fly-budget-pilot");
                yield break;
            }

            if (scenario == "s02-survey")
            {
                yield return Survey(flyer, ally);
                yield break;
            }

            if (scenario == "s09-destinations-reach")
            {
                yield return WithSourceWatch(Reach(flyer, ally, true), flyer, ally);
                yield break;
            }

            if (scenario == "s02-reach")
            {
                yield return Reach(flyer, ally);
                yield break;
            }

            if (scenario == "s02-movement")
            {
                yield return Movement(flyer, ally);
                yield break;
            }

            if (scenario == "s05-aim")
            {
                yield return Aim(flyer, ally);
                yield break;
            }

            if (scenario == "s07-rules")
            {
                yield return WithSourceWatch(Rules(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-travel")
            {
                yield return WithSourceWatch(Travel(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-checks")
            {
                yield return WithSourceWatch(Checks(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-pilot")
            {
                yield return WithSourceWatch(Pilot(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-review")
            {
                yield return WithSourceWatch(Review(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-pad")
            {
                yield return WithSourceWatch(PadPilot(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s07-budget" || scenario == "s07-budget-off")
            {
                yield return WithSourceWatch(Budget(flyer, ally, scenario == "s07-budget"), flyer, ally);
                yield break;
            }

            if (scenario == "s06-key-cost")
            {
                yield return KeyCost(flyer, ally);
                yield break;
            }

            if (scenario == "s06-exact-budget")
            {
                yield return ExactBudget(flyer, ally);
                yield break;
            }

            if (scenario == "s06-aim-handover")
            {
                yield return AimHandover(flyer, ally);
                yield break;
            }

            if (scenario == "s15-pad")
            {
                yield return WithSourceWatch(DirectPad(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s09-pad-probe" || scenario == "s09-pad-flight" || scenario == "s09-pad-floor" || scenario == "s09-pad-pilot" || scenario == "s09-pad-edges" || scenario == "s09-pad-step" || scenario == "s09-pad-supersede" || scenario == "s09-pad-fee" || scenario == "s09-pad-preview" || scenario == "s17-pad-realtime")
            {
                yield return WithSourceWatch(PadDestinationRun(flyer, ally, scenario == "s09-pad-probe", scenario == "s09-pad-pilot" || scenario == "s09-pad-fee", scenario), flyer, ally);
                yield break;
            }

            if (scenario == "s09-destinations-loss" || scenario == "s10-floor-turn")
            {
                yield return WithSourceWatch(CombatGlide(flyer, ally, false, loss: true), flyer, ally);
                yield break;
            }

            if (scenario == "s09-destinations-corner" || scenario == "s09-destinations-corner-pilot")
            {
                yield return WithSourceWatch(CombatGlide(flyer, ally, scenario == "s09-destinations-corner-pilot", corner: true), flyer, ally);
                yield break;
            }

            if (scenario == "s09-destinations-preview")
            {
                yield return WithSourceWatch(CombatGlide(flyer, ally, false, preview: true), flyer, ally);
                yield break;
            }

            if (scenario == "s09-destinations" || scenario == "s09-destinations-pilot")
            {
                yield return WithSourceWatch(CombatGlide(flyer, ally, scenario == "s09-destinations-pilot", true), flyer, ally);
                yield break;
            }

            if (scenario == "s08-combat" || scenario == "s08-combat-off")
            {
                yield return WithSourceWatch(CombatGlide(flyer, ally, scenario == "s08-combat"), flyer, ally);
                yield break;
            }

            if (scenario == "s15-dust" || scenario == "s26-dust")
            {
                yield return WithSourceWatch(DustProbe(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s28-pilot")
            {
                // The party never flies here; the creature's own source binding is recorded by the scenario (the watch follows the party).
                yield return EnemyPilot(flyer, ally);
                yield break;
            }

            if (scenario == "s27-observe")
            {
                yield return WithSourceWatch(CreatureObserve(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s25-overland")
            {
                yield return OverlandCast(flyer, ally);
                yield break;
            }

            if (scenario.StartsWith("s15-mass", StringComparison.Ordinal) || scenario == "s24-mass-ordinary")
            {
                yield return SharedCast(flyer, ally, scenario == "s15-mass-baseline", scenario == "s15-mass-dispel");
                yield break;
            }

            if (scenario == "s16-configs")
            {
                yield return PlaytestConfigs(flyer, ally);
                yield break;
            }

            if (scenario == "s17-attack-repeat")
            {
                yield return WithSourceWatch(QualifyAttackRepeat(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s17-walker-stop")
            {
                // No source watch: nothing flies here (r2b: its takeoff check failed for want of a takeoff).
                yield return QualifyWalkerStop(flyer, ally);
                yield break;
            }

            if (scenario == "s23-fall")
            {
                yield return WithSourceWatch(FallCells(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s23-observe")
            {
                yield return WithSourceWatch(FallObserve(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "final-lock")
            {
                // FINAL R1-F4: the game's control lock against an empty AI-only interruption, during a climb.
                yield return WithSourceWatch(LockCells(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "final-confirm")
            {
                // FINAL R1-F3: an empty AI-only interruption between a climb's offer and its confirmation.
                yield return WithSourceWatch(ConfirmInterrupts(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s21-interrupt")
            {
                // Codex R1-F2 (S21): under the source watch, which produces the required flight source check.
                yield return WithSourceWatch(InterruptCells(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s18-walk-owner")
            {
                yield return WalkOwner(flyer, ally);
                yield break;
            }

            if (scenario == "s19-practice")
            {
                // FINAL K3: the owner's guarded combat practice on Sprint 19's fight (setup and timer only).
                yield return WithSourceWatch(CombatPractice(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s19-next")
            {
                yield return WithSourceWatch(CombatNextOrders(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s19-height")
            {
                yield return WithSourceWatch(CombatHeight(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s19-combat" || scenario == "s19-combat-spell" || scenario == "s19-combat-rt" || scenario == "s19-combat-rt-spell")
            {
                playtestSpell = PlaytestSpellScenario(scenario);
                combatRealTime = scenario.StartsWith("s19-combat-rt", StringComparison.Ordinal);
                yield return WithSourceWatch(CombatReliability(flyer, ally), flyer, ally, PlaytestSpellBuff);
                yield break;
            }

            if (scenario == "s18-climb-checks")
            {
                yield return WithSourceWatch(ClimbChecks(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s17-placement")
            {
                yield return WithSourceWatch(QualifyPlacement(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s17-disable")
            {
                yield return WithSourceWatch(QualifyDisable(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s17-cost")
            {
                yield return WithSourceWatch(QualifyCost(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s16-bounce")
            {
                yield return WithSourceWatch(PlaytestBounce(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s16-winghit")
            {
                yield return WithSourceWatch(PlaytestWingHits(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s16-teleport" || scenario == "s16-teleport-spell")
            {
                playtestSpell = PlaytestSpellScenario(scenario);
                yield return WithSourceWatch(PlaytestTeleport(flyer, ally), flyer, ally, PlaytestSpellBuff);
                yield break;
            }

            if (scenario == "s16-realtime" || scenario == "s16-realtime-spell")
            {
                playtestSpell = PlaytestSpellScenario(scenario);
                yield return WithSourceWatch(PlaytestRealTime(flyer, ally), flyer, ally, PlaytestSpellBuff);
                yield break;
            }

            if (scenario == "s16-gather")
            {
                yield return PlaytestGatherOpen(flyer, ally);
                yield break;
            }

            if (scenario == "s16-attack-cells")
            {
                yield return WithSourceWatch(PlaytestAttackCells(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s16-attack-step")
            {
                yield return WithSourceWatch(PlaytestAttackCells(flyer, ally, true), flyer, ally);
                yield break;
            }

            if (scenario == "s16-attack" || scenario == "s16-attack-spell")
            {
                playtestSpell = PlaytestSpellScenario(scenario);
                yield return WithSourceWatch(PlaytestAttack(flyer, ally), flyer, ally, PlaytestSpellBuff);
                yield break;
            }

            if (scenario == "s16-orders" || scenario == "s16-orders-spell")
            {
                playtestSpell = PlaytestSpellScenario(scenario);
                yield return WithSourceWatch(PlaytestOrders(flyer, ally), flyer, ally, PlaytestSpellBuff);
                yield break;
            }

            if (scenario == "s15-pose")
            {
                yield return DirectPose(flyer, ally);
                yield break;
            }

            if (scenario.StartsWith("s15-turn-", StringComparison.Ordinal))
            {
                turnWithoutPending = scenario.EndsWith("-timeout", StringComparison.Ordinal);
                yield return DirectTurn(flyer, ally, scenario.Contains("-spell"), scenario.EndsWith("-pilot", StringComparison.Ordinal));
                yield break;
            }

            if (scenario == "s15-formation" || scenario == "s18-formation" || scenario == "s22-formation")
            {
                yield return DirectFormation(flyer, ally, scenario != "s15-formation");
                yield break;
            }

            if (scenario == "s15-direct")
            {
                yield return WithSourceWatch(DirectFlight(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s08-diagonal")
            {
                yield return WithSourceWatch(Diagonal(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s08-aim-steady")
            {
                yield return WithSourceWatch(AimSteady(flyer, ally), flyer, ally);
                yield break;
            }

            if (scenario == "s06-aim-marker")
            {
                yield return AimMarker(flyer, ally);
                yield break;
            }

            if (scenario == "s05-transition")
            {
                yield return Transition(flyer, ally);
                yield break;
            }

            if (scenario == "s05-toolbar")
            {
                yield return Toolbar(flyer, ally);
                yield break;
            }

            if (scenario == "s06-takeoff")
            {
                yield return MinimumTakeoff(flyer, ally);
                yield break;
            }

            if (scenario == "s06-panel-hidden")
            {
                yield return PanelHidden(flyer, ally);
                yield break;
            }

            if (scenario == "s04-ui-panel")
            {
                yield return UiPanel(flyer, ally);
                yield break;
            }

            if (scenario == "s04-gamepad")
            {
                yield return GamepadFlight(flyer, ally);
                yield break;
            }

            if (scenario == "s03-hover")
            {
                yield return Hover(flyer, ally);
                yield break;
            }

            if (scenario == "s06-pose-bodies")
            {
                yield return PoseBodies(flyer, ally);
                yield break;
            }

            if (scenario == "s02-encounter")
            {
                yield return EncounterCompletion(flyer, ally);
                yield break;
            }

            if (request.Scenario == "s01b-controls")
            {
                yield return Controls(flyer, ally);
                yield break;
            }

            yield return WindowInput();
            WriterTrace.Stage("grounded-move-before");
            yield return GroundedMove(flyer, "before-flight", 2.5f);

            // Reference unit beside the flyer for the reach queries (a test-only teleport inside the disposable scene).
            Vector3 beside = ObstacleAnalyzer.GetNearestNode(flyer.Position + flyer.View.transform.right * 1.3f).clampedPosition;
            ally.Translocate(beside, null);
            ally.Commands.InterruptAll();
            Focus(flyer);
            yield return Seconds(2);

            WriterTrace.Stage("before");
            JObject before = Observe("before", flyer, ally);
            yield return Shot("01-before");
            Check("baseline: flyer is grounded (carrier 0, entity on its surface)", ScenarioChecks.Grounded(F(before["flyer"]["flyHeight"]), F(before["flyer"]["entityAboveSurface"])), before["flyer"]);
            Check("baseline: ally is within native melee reach of the flyer", B(before["reach"]["attackerToTarget"]["isReach"]) == true, before["reach"]);

            // Takeoff and hold.
            WriterTrace.Stage("takeoff");
            StartRecording("takeoff");
            string refusal = product.TryTakeOff(flyer, HoldAltitude);
            yield return Seconds(3f);
            StopRecording();
            WriterTrace.Stage("raised");
            JObject raised = Observe("raised", flyer, ally);
            yield return Shot("02-elevated");
            Check("raised: takeoff accepted and carrier, entity and view measured at the requested altitude", ScenarioChecks.ReachedAltitude(refusal, F(raised["flyer"]["entityAboveSurface"]), HoldAltitude)
                && Near(F(raised["flyer"]["flyHeight"]), HoldAltitude) && F(raised["flyer"]["entityViewDelta"]) < 0.01f, new JObject { ["refusal"] = refusal, ["flyer"] = raised["flyer"] });
            Check("raised: rendered model lifted with the entity (not a view-only offset)", F(raised["flyer"]["modelLowestAboveSurface"]) > HoldAltitude - 0.5f, raised["flyer"]);
            Check("raised: grounded ally unaffected", ScenarioChecks.Grounded(F(raised["ally"]["flyHeight"]), F(raised["ally"]["entityAboveSurface"])), raised["ally"]);

            WriterTrace.Stage("hold");
            yield return Hold(flyer, HoldAltitude, 6f);

            // Altitude sweep: the native melee query consumes the entity's vertical position.
            WriterTrace.Stage("sweep");
            var sweep = new JArray();
            var points = new List<ScenarioChecks.SweepPoint>();
            foreach (float altitude in Sweep)
            {
                string r = product.TrySetAltitude(flyer, altitude);
                yield return Seconds(0.75f);
                JObject o = Observe("sweep-" + altitude.ToString("0.0"), flyer, ally);
                o["refusal"] = r;
                sweep.Add(o);
                points.Add(new ScenarioChecks.SweepPoint
                {
                    Label = altitude,
                    Refusal = r,
                    MeasuredAboveSurface = F(o["flyer"]["entityAboveSurface"]),
                    FlyerReaches = B(o["reach"]["attackerToTarget"]["isReach"]),
                    ReferenceReaches = B(o["reach"]["targetToAttacker"]["isReach"]),
                });
                if (Math.Abs(altitude - 6f) < 0.01f) yield return Shot("03-elevated-6m");
            }

            Dictionary<string, int> sweepWriters = WriterTrace.Counts("sweep");
            int accepted = points.Count(p => p.Refusal == null);
            evidence.WriteJson("reach-sweep.json", sweep);
            Check("sweep: every labelled altitude was accepted and measured at that height", ScenarioChecks.SweepMeasured(points, Sweep), null);
            Check("attack query: native IsReach changes with mechanical altitude; reciprocal at every point; in reach at 0.5 m, not at 8 m", ScenarioChecks.ReachChangesWithAltitude(points),
                new JArray(points.Select(p => new JObject { ["altitude"] = p.Label, ["measured"] = p.MeasuredAboveSurface, ["flyerToRef"] = p.FlyerReaches, ["refToFlyer"] = p.ReferenceReaches })));

            Check("sweep: the writer trace shows only the product's placement, at least once per accepted altitude change",
                ScenarioChecks.SweepWritersOnlyProduct(sweepWriters, accepted), new JObject { ["acceptedChanges"] = accepted, ["writers"] = Writers(sweepWriters) });

            // Return to 3 m (measured), then land.
            WriterTrace.Stage("pre-landing");
            string back = product.TrySetAltitude(flyer, HoldAltitude);
            yield return Seconds(0.75f);
            JObject preLanding = NativeProbe.Unit(flyer, product);
            stages.Add(new JObject { ["label"] = "pre-landing", ["flyer"] = preLanding });
            Check("pre-landing: return to 3 m accepted and measured", ScenarioChecks.ReachedAltitude(back, F(preLanding["entityAboveSurface"]), HoldAltitude), new JObject { ["refusal"] = back, ["flyer"] = preLanding });
            WriterTrace.Stage("landing");
            StartRecording("landing");
            bool landed = product.Land(flyer);
            yield return Seconds(3f);
            StopRecording();
            WriterTrace.Stage("restored");
            JObject restored = Observe("restored", flyer, ally);
            yield return Shot("04-restored");
            Check("landed: landing completed; carrier 0, entity on its surface, nothing owned", landed
                && ScenarioChecks.Grounded(F(restored["flyer"]["flyHeight"]), F(restored["flyer"]["entityAboveSurface"])) && product.OwnedCount == 0, restored["flyer"]);
            Check("landed: native melee reach restored", B(restored["reach"]["attackerToTarget"]["isReach"]) == true, restored["reach"]);
            WriterTrace.Stage("grounded-move-after");
            yield return GroundedMove(flyer, "after-landing", 2.5f);

            yield return Interruptions(flyer, save);

            result["productEvents"] = new JArray(product.RecentEvents());
            result["writerTrace"] = WriterTrace.Snapshot();
        }

        /// <summary>
        /// Teardown proof: abort the scenario (outside any product call) right after a confirmed takeoff, with the next
        /// diagnostic read armed to fail, so the teardown must land the unit without relying on that observation.
        /// </summary>
        private IEnumerator AbortAfterTakeoff(UnitEntityData unit)
        {
            WriterTrace.Stage("takeoff");
            string refusal = product.TryTakeOff(unit, HoldAltitude);
            yield return Seconds(2f);
            JObject raised = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = "raised-before-abort", ["flyer"] = raised });
            bool airborne = ScenarioChecks.ReachedAltitude(refusal, F(raised["entityAboveSurface"]), HoldAltitude);
            Check("teardown setup: takeoff confirmed airborne before the abort", airborne, raised);
            yield return Shot("01-airborne-before-abort");
            yield return Seconds(1f);
            NativeProbe.FailNextRead = true;
            ProductAccess.FailNextCount = true;
            throw new InvalidOperationException("harness controlled abort after a confirmed takeoff");
        }

        /// <summary>
        /// Interrupted-unload proof (R1-F1): take off, obstruct the product's placement, invoke the loader's registered
        /// unload callback exactly as the loader does (it must refuse: the release is pending, the product inactive, its
        /// host still running), then abort at once, before any second callback. Teardown must preserve that refusal,
        /// recognise the inactive product with a live host as a pending unload (not a completed shutdown), clear the
        /// obstruction, let the product's host finish the pending landing, settle the unload with the second callback, and
        /// verify the final state: product inactive, host stopped, unit grounded, nothing owned.
        /// </summary>
        private IEnumerator AbortAfterRefusedUnload(UnitEntityData unit)
        {
            WriterTrace.Stage("takeoff");
            string refusal = product.TryTakeOff(unit, HoldAltitude);
            yield return Seconds(2f);
            JObject raised = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = "raised-before-unload", ["flyer"] = raised });
            bool airborne = ScenarioChecks.ReachedAltitude(refusal, F(raised["entityAboveSurface"]), HoldAltitude);
            Check("unload-interrupt setup: takeoff confirmed airborne before the unload", airborne, raised);
            if (!airborne) yield break;
            WriterTrace.Stage("interrupt-unload");
            MethodInfo obstructed = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
            harmony.Patch(obstructed, new HarmonyMethod(typeof(Obstruction).GetMethod(nameof(Obstruction.Prefix), BindingFlags.Static | BindingFlags.NonPublic)), null);
            Obstruction.Arm(unit.View);
            var unload = new JObject { ["callback"] = product.UnloadCallbackName, ["ownedBefore"] = product.OwnedCount };
            unloadAttempted = true;
            result["unloadAttempted"] = true;
            try
            {
                unloadFirstReturned = product.InvokeRegisteredUnload();
                if (unloadFirstReturned == true) ConfirmUnloaded();
            }
            catch (Exception exception)
            {
                unload["firstError"] = exception.Message;
            }

            int pending = product.PendingReleaseCount, records = product.OwnedCount;
            bool active = product.Active, host = product.HostRunning;
            unload["firstReturned"] = unloadFirstReturned;
            unload["pendingReleases"] = pending;
            unload["productRecordsWhilePending"] = records;
            unload["productActiveWhilePending"] = active;
            unload["hostRunningWhilePending"] = host;
            unload["obstructedPlacements"] = Obstruction.Thrown;
            stages.Add(new JObject { ["label"] = "refused-unload-before-abort", ["unload"] = unload });
            Check("unload-interrupt setup: the registered unload callback refused while the release is pending",
                ScenarioChecks.UnloadRefusedWhilePending(unloadFirstReturned, pending, records, active, host), unload);
            throw new InvalidOperationException("harness controlled abort immediately after a refused unload");
        }

        /// <summary>
        /// Deadline proof: take off, confirm, then keep the unit airborne until the launcher-given scenario deadline stops
        /// the run; the host records the participant at expiry and runs the teardown before the launcher's outer cutoff.
        /// </summary>
        private IEnumerator AirborneUntilDeadline(UnitEntityData unit)
        {
            string refusal = product.TryTakeOff(unit, HoldAltitude);
            yield return Seconds(2f);
            JObject raised = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = "raised-before-deadline", ["flyer"] = raised });
            Check("deadline setup: takeoff confirmed airborne before the deadline", ScenarioChecks.ReachedAltitude(refusal, F(raised["entityAboveSurface"]), HoldAltitude), raised);
            ShortenDeadline?.Invoke(DateTime.UtcNow.AddSeconds(5));
            while (true) yield return Seconds(1f);
        }

        /// <summary>Called by the host when the deadline stops the scenario, before the teardown: who is still airborne.</summary>
        public void RecordInterruption(string why)
        {
            var state = new JObject { ["why"] = why, ["utc"] = DateTime.UtcNow.ToString("o") };
            try { state["productRecords"] = product?.OwnedCount; } catch (Exception exception) { state["productRecords"] = "failed: " + exception.Message; }
            try { state["carrier"] = flyer?.FlyHeight; } catch (Exception exception) { state["carrier"] = "failed: " + exception.Message; }
            result["atInterruption"] = state;
        }

        /// <summary>
        /// Undoes the harness's own temporary carrier value, only while no native writer acts on the unit and the carrier
        /// still holds exactly that value. While a native writer acts nothing is written and the claim is kept, so a later
        /// cleanup can still undo exactly its own value once the writer is gone; any other value ends the claim.
        /// </summary>
        private bool RestoreHarnessCarrier()
        {
            if (flyer == null) return false;
            if (harnessPlacementPending)
            {
                // A foreign takeover since the failed placement (another value, or a native writer acting) ends the claim.
                if (!ScenarioChecks.HarnessCarrierIsOurs(0f, flyer.FlyHeight, NativeProbe.NativeWriterActive(flyer)))
                {
                    harnessPlacementPending = false;
                    return false;
                }

                flyer.View.ForcePlaceAboveGround();
                harnessPlacementPending = false;
                return true;
            }

            if (!harnessCarrierWrite.HasValue) return false;
            bool nativeWriter = NativeProbe.NativeWriterActive(flyer);
            bool ours = ScenarioChecks.HarnessCarrierIsOurs(harnessCarrierWrite, flyer.FlyHeight, nativeWriter);
            if (!nativeWriter) harnessCarrierWrite = null;
            if (!ours) return false;
            flyer.FlyHeight = 0f;
            harnessPlacementPending = true; // cleared only once the placement completes
            flyer.View.ForcePlaceAboveGround();
            harnessPlacementPending = false;
            return true;
        }

        /// <summary>Removes the native writer the harness attached, only while it is still that same part on the flyer.</summary>
        private bool RemoveHarnessPitPart()
        {
            UnitPartInPit part = harnessPitPart;
            harnessPitPart = null;
            if (part == null || flyer == null || !ReferenceEquals(flyer.Get<UnitPartInPit>(), part)) return false;
            flyer.Remove<UnitPartInPit>();
            return true;
        }

        /// <summary>
        /// Common teardown for success, error and timeout. Cleanup comes first and does not depend on diagnostics: it
        /// undoes only what the product owns (through the product's release) or what the harness itself changed (its own
        /// carrier write, pause, loader toggle, patches), waits a bounded time for pending releases, and then measures the
        /// outcome (carrier, height above the surface, entity/view separation, product records).
        /// </summary>
        private bool? originalAllowUnsourced;

        /// <summary>Cleanups a scenario registers for what it created (exact instances); teardown runs each one, in order.</summary>
        private readonly List<KeyValuePair<string, Action>> scenarioCleanups = new List<KeyValuePair<string, Action>>();

        public IEnumerator Teardown()
        {
            var record = new JObject();
            result["teardown"] = record;
            if (MassSave || HoverTrial || S17Save || request.Scenario.StartsWith("s12-", StringComparison.Ordinal) || request.Scenario.StartsWith("s13-air-", StringComparison.Ordinal))
            {
                yield return TrialCleanup(record);
                RestoreSpellFlight(record);
                yield break;
            }

            if (request.Scenario.StartsWith("s13-learn-", StringComparison.Ordinal))
            {
                yield return SpellTrialCleanup(record);
                RestoreSpellFlight(record);
                yield break;
            }
            try { record["before"] = flyer != null ? (JToken)NativeProbe.Unit(flyer, product) : "no flyer selected"; }
            catch (Exception exception) { record["preObservation"] = "failed: " + exception.Message; }

            foreach (KeyValuePair<string, Action> cleanup in scenarioCleanups) Attempt(record, cleanup.Key, cleanup.Value);
            if (product != null && originalAllowUnsourced.HasValue)
                Attempt(record, "restoreAllowUnsourcedFlight", () => { product.AllowUnsourcedFlight = originalAllowUnsourced.Value; record["allowUnsourcedFlightRestored"] = originalAllowUnsourced.Value; });

            Attempt(record, "removeHarnessPatches", () =>
            {
                Obstruction.Clear();
                harmony.UnpatchAll(harmony.Id);
            });
            // The harness's own native writer goes first, so neither the product's release nor the harness's carrier cleanup
            // has to yield to it.
            Attempt(record, "removeHarnessPitPart", () => record["harnessPitPartRemoved"] = RemoveHarnessPitPart());
            // The product's release of the participant is always attempted (a no-op when the product holds nothing; after
            // the product was unloaded it has no controller and returns false).
            // The S02 encounter (spawned enemies, raised hit points, the turn-based setting) is removed before the
            // product's landing, so combat ends and the landing is an ordinary one.
            Attempt(record, "removeEncounter", () => record["encounter"] = RemoveEncounter());
            Attempt(record, "restoreBystanders", () => record["bystandersRestored"] = RestoreBystanders());
            if (product != null && flyer != null) Attempt(record, "productLanding", () => record["productLanded"] = product.Land(flyer));
            record["unloaded"] = unloaded;
            record["unloadAttempted"] = unloadAttempted;
            // A refused or failed unload callback: what it left is read from the product's measured activation and host
            // state, never assumed. Its own outcome is preserved. Inactive with the host still running is a refused,
            // pending unload (a release still to finish), not a completed shutdown; inactive with the host stopped is a
            // completed shutdown whose outcome was not observed; still active means the callback had no effect.
            string unloadState = null;
            if (product != null && unloadAttempted && !unloaded)
            {
                record["unloadFirstCallback"] = unloadFirstReturned == true ? "confirmed" : unloadFirstReturned == false ? "refused" : "unknown (threw or not observed)";
                Attempt(record, "measureProductAfterUnloadAttempt", () =>
                {
                    bool active = product.Active, host = product.HostRunning;
                    record["productActiveAfterUnloadAttempt"] = active;
                    record["hostRunningAfterUnloadAttempt"] = host;
                    unloadState = ScenarioChecks.UnloadAttemptState(active, host);
                    record["unloadStateAfterAttempt"] = unloadState;
                });
            }

            bool settleUnload = unloadState == ScenarioChecks.UnloadPending;
            if (unloadState == ScenarioChecks.UnloadShutDown) ConfirmUnloaded();
            if (product != null && (unloaded || settleUnload))
            {
                // The product was unloaded through its registered callback, or its unload is pending and is settled below:
                // re-enabling it would revive a mod the loader is unloading.
                record["restoreProductActivation"] = unloaded ? "skipped: the product was unloaded" : "skipped: a refused unload is pending; it is settled after the pending release";
            }
            else if (product != null)
            {
                Attempt(record, "restoreProductActivation", () =>
                {
                    // Only a change the harness made and that still stands is undone (to the value seen before it), and
                    // the undo is read back: a state that did not return to the captured value is a teardown error.
                    bool undo = HarnessUndo.Begin(activationChange, () => product.Active, product.SetEnabled);
                    string error = HarnessUndo.Verify(activationChange, undo, () => product.Active, "product activation");
                    record["productActivationUndone"] = undo;
                    record["productActive"] = product.Active;
                    if (undo) record["productActivationRestoredToCaptured"] = error == null;
                    if (error != null) throw new InvalidOperationException(error);
                });
            }

            Attempt(record, "restoreHarnessCarrier", () => record["harnessCarrierRestored"] = RestoreHarnessCarrier());
            bool pauseUndone = false;
            Attempt(record, "restorePause", () =>
            {
                pauseUndone = HarnessUndo.Begin(pauseChange, () => Game.Instance.IsPaused, SetPaused);
                record["pauseUndone"] = pauseUndone;
            });

            float waited = 0f;
            var countFailures = new JArray();
            while (product != null && waited < 5f)
            {
                int? count = null;
                try { count = product.OwnedCount; }
                catch (Exception exception) { countFailures.Add(exception.Message); }
                if (count == 0) break;
                waited += 0.25f;
                yield return new WaitForSecondsRealtime(0.25f);
            }

            record["waitedForPendingSeconds"] = waited;
            if (settleUnload)
            {
                // The pending landing had the bounded wait above to finish on the product's own host (the obstruction was
                // removed first). Only then is the unload settled with the loader's callback, and the final loader and host
                // state verified: the intended end state of an unload is an inactive product with its host stopped.
                Attempt(record, "settlePendingUnload", () =>
                {
                    int remaining = product.OwnedCount;
                    record["productRecordsBeforeSettling"] = remaining;
                    string[] events = product.RecentEvents();
                    record["pendingReleaseCompletedByHost"] = remaining == 0 && events.Any(e => e.EndsWith("(Unloaded)", StringComparison.Ordinal) && e.Contains(" released "));
                    bool second = product.InvokeRegisteredUnload();
                    record["secondUnloadReturned"] = second;
                    if (second) ConfirmUnloaded();
                    bool active = product.Active, host = product.HostRunning;
                    record["finalProductActive"] = active;
                    record["finalHostRunning"] = host;
                    bool hookReady = product.CarrierHookReady;
                    string hookStatus = product.CarrierHookStatus;
                    record["finalCarrierHookReady"] = hookReady;
                    record["finalCarrierHookStatus"] = hookStatus;
                    string problem = ScenarioChecks.SettledUnloadProblem(remaining, second, active, host)
                        ?? (second && !ScenarioChecks.HookRemovedAfterUnload(hookReady, hookStatus) ? "the unload succeeded without the carrier hook confirmed absent (" + hookStatus + ")" : null);
                    record["unloadSettled"] = problem == null;
                    if (problem != null) throw new InvalidOperationException(problem);
                });
            }
            else if (product != null && unloaded)
            {
                Attempt(record, "verifyUnloadedState", () =>
                {
                    record["finalProductActive"] = product.Active;
                    record["finalHostRunning"] = product.HostRunning;
                    record["finalCarrierHookReady"] = product.CarrierHookReady;
                    record["finalCarrierHookStatus"] = product.CarrierHookStatus;
                });
            }

            if (harnessPlacementPending) Attempt(record, "retryHarnessPlacement", () => record["harnessPlacementRetried"] = RestoreHarnessCarrier());
            if (countFailures.Count > 0) record["countReadFailures"] = countFailures;

            // The game applies a pause change through its mode stack, so the undo is read back after a bounded wait; a
            // pause that did not return to the captured value is a teardown error.
            if (pauseUndone)
            {
                for (float w = 0f; w < 2f && PausedNow() != pauseChange.Before; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            }

            Attempt(record, "verifyPause", () =>
            {
                record["paused"] = Game.Instance.IsPaused;
                string error = HarnessUndo.Verify(pauseChange, pauseUndone, () => Game.Instance.IsPaused, "pause");
                if (pauseUndone) record["pauseRestoredToCaptured"] = error == null;
                if (error != null) throw new InvalidOperationException(error);
            });
            try
            {
                JObject after = NativeProbe.Unit(flyer, product);
                int records = product.OwnedCount;
                record["after"] = after;
                record["productRecords"] = records;
                record["grounded"] = ScenarioChecks.TeardownSucceeded(F(after["flyHeight"]), F(after["entityAboveSurface"]), F(after["entityViewDelta"]), records);
            }
            catch (Exception exception)
            {
                record["postObservation"] = "failed: " + exception.Message;
                record["grounded"] = false;
            }

            RestoreSpellFlight(record);
            try { record["productEvents"] = new JArray(product?.RecentEvents() ?? new string[0]); }
            catch (Exception) { }
            result["stills"] = evidence.VerifyStills();
            if (result["writerTrace"] == null) result["writerTrace"] = WriterTrace.Snapshot();
        }

        private static void SetPaused(bool paused) => Game.Instance.IsPaused = paused;

        private static bool? PausedNow()
        {
            try { return Game.Instance.IsPaused; }
            catch (Exception) { return null; }
        }

        private static void Attempt(JObject record, string step, Action action)
        {
            try
            {
                action();
                record[step] = "done";
            }
            catch (Exception exception)
            {
                record[step] = "failed: " + exception.Message;
                record["error"] = (string)record["error"] + step + ": " + exception.Message + "; ";
            }
        }

        private IEnumerator Hold(UnitEntityData unit, float altitude, float seconds)
        {
            var samples = new JArray();
            float start = Time.realtimeSinceStartup;
            Vector3 entityStart = unit.Position, viewStart = unit.View.transform.position;
            float maxEntity = 0f, maxView = 0f, maxDelta = 0f, maxCarrierError = 0f;
            float? minAbove = null, maxAbove = null;
            int count = 0, withoutGround = 0;
            bool moved = false;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                Vector3 entity = unit.Position, view = unit.View.transform.position;
                maxEntity = Mathf.Max(maxEntity, (entity - entityStart).magnitude);
                maxView = Mathf.Max(maxView, (view - viewStart).magnitude);
                maxDelta = Mathf.Max(maxDelta, (entity - view).magnitude);
                maxCarrierError = Mathf.Max(maxCarrierError, Mathf.Abs(unit.FlyHeight - altitude));
                float? ground = NativeProbe.GroundBelow(entity);
                if (ground.HasValue)
                {
                    float above = entity.y - ground.Value;
                    minAbove = minAbove.HasValue ? Mathf.Min(minAbove.Value, above) : above;
                    maxAbove = maxAbove.HasValue ? Mathf.Max(maxAbove.Value, above) : above;
                }
                else
                {
                    withoutGround++;
                }

                moved |= unit.View.MovementAgent != null && unit.View.MovementAgent.IsReallyMoving;
                count++;
                if (Time.frameCount % 10 == 0) samples.Add(new JObject { ["f"] = Time.frameCount, ["entity"] = NativeProbe.V(entity), ["view"] = NativeProbe.V(view), ["flyHeight"] = unit.FlyHeight });
                yield return null;
            }

            float? owned = product.OwnedAltitude(unit);
            // Every engine position writer (ForcePlaceAboveGround, UnitMovementAgentBase.Move) traced for the unit while
            // the hold stage was current: an idle hold expects none at all.
            Dictionary<string, int> writers = WriterTrace.Counts("hold");
            if (withoutGround > 0)
            {
                minAbove = null;
                maxAbove = null;
            }

            var summary = new JObject { ["seconds"] = seconds, ["frames"] = count, ["moved"] = moved, ["maxEntityDisplacement"] = maxEntity, ["maxViewDisplacement"] = maxView,
                ["maxEntityViewDelta"] = maxDelta, ["minAboveSurface"] = minAbove, ["maxAboveSurface"] = maxAbove, ["framesWithoutGround"] = withoutGround, ["maxCarrierError"] = maxCarrierError, ["ownedAltitude"] = owned,
                ["writers"] = Writers(writers) };
            evidence.WriteJson("hold.json", new JObject(summary) { ["samples"] = samples });
            stages.Add(new JObject { ["label"] = "hold", ["summary"] = summary });
            Check("hold: idle unit stayed put at the measured owned altitude for " + seconds + " s (no drift, snap or competing writer)",
                ScenarioChecks.Hold(count, moved, maxEntity, maxView, maxDelta, minAbove, maxAbove, maxCarrierError, owned, altitude, writers), summary);
        }

        private IEnumerator GroundedMove(UnitEntityData unit, string label, float distance)
        {
            Vector3 start = unit.Position;
            Vector3 target = ObstacleAnalyzer.GetNearestNode(start + unit.View.transform.forward * distance).clampedPosition;
            unit.Commands.Run(new UnitMoveTo(target, 0.3f));
            float began = Time.realtimeSinceStartup;
            float maxAbove = 0f;
            float maxAbsCarrier = 0f;
            int samples = 0, withoutGround = 0, carrierSamples = 0;
            bool moved = false, stopped = false;
            while (Time.realtimeSinceStartup - began < 12f)
            {
                // The carrier on every frame of the move: it must stay exactly 0 throughout (a NaN is kept and fails).
                maxAbsCarrier = MaxAbs(maxAbsCarrier, unit.FlyHeight);
                carrierSamples++;
                float? g = NativeProbe.GroundBelow(unit.Position);
                if (g.HasValue)
                {
                    maxAbove = Mathf.Max(maxAbove, Mathf.Abs(unit.Position.y - g.Value));
                    samples++;
                }
                else
                {
                    withoutGround++;
                }

                bool moving = unit.View.MovementAgent.IsReallyMoving;
                moved |= moving;
                if (moved && !moving)
                {
                    stopped = true;
                    break;
                }

                yield return null;
            }

            float endCarrier = unit.FlyHeight;
            maxAbsCarrier = MaxAbs(maxAbsCarrier, endCarrier);
            carrierSamples++;
            float travelled = (unit.Position - start).To2D().magnitude;
            float remaining = (unit.Position - target).To2D().magnitude;
            var data = new JObject { ["label"] = label, ["start"] = NativeProbe.V(start), ["target"] = NativeProbe.V(target), ["end"] = NativeProbe.V(unit.Position), ["moved"] = moved, ["stopped"] = stopped,
                ["travelled"] = travelled, ["remaining"] = remaining, ["maxDistanceFromSurfaceWhileMoving"] = maxAbove, ["samples"] = samples, ["framesWithoutGround"] = withoutGround, ["flyHeight"] = endCarrier,
                ["maxAbsCarrierWhileMoving"] = maxAbsCarrier, ["carrierSamples"] = carrierSamples };
            evidence.Event("grounded-move", data);
            stages.Add(new JObject { ["label"] = "grounded-move-" + label, ["move"] = data });
            Check("grounded move (" + label + "): native move order moved, stopped near its target and stayed on sampled ground",
                ScenarioChecks.GroundedMove(moved, stopped, samples, withoutGround, maxAbove, travelled, remaining, maxAbsCarrier), data);
            yield return Seconds(0.5f);
        }

        private IEnumerator Interruptions(UnitEntityData unit, SaveInfo save)
        {
            // 1. Disabled through the loader while airborne.
            WriterTrace.Stage("interrupt-disable");
            bool disableReady = false;
            yield return Airborne(unit, 4f, "disable", ok => disableReady = ok);
            if (!disableReady) yield break;
            activationChange.Record(product.Active, false);
            product.SetEnabled(false);
            yield return Seconds(1f);
            JObject disabled = NativeProbe.Unit(unit, product);
            Check("interruption: disabling the mod while airborne lands the unit", !product.Active && ScenarioChecks.Grounded(F(disabled["flyHeight"]), F(disabled["entityAboveSurface"])) && product.OwnedCount == 0, disabled);
            product.SetEnabled(activationChange.Before);
            if (product.Active == activationChange.Before) activationChange.Settled();
            yield return Seconds(0.5f);
            Check("interruption: re-enabled cleanly", product.Active && product.OwnedCount == 0, null);

            // 2. A fault inside a product write: the engine placement throws once after the carrier is written.
            WriterTrace.Stage("interrupt-fault");
            bool faultReady = false;
            yield return Airborne(unit, 4f, "fault", ok => faultReady = ok);
            if (!faultReady) yield break;
            MethodInfo place = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
            HarmonyMethod fault = new HarmonyMethod(typeof(FaultInjection).GetMethod(nameof(FaultInjection.Prefix), BindingFlags.Static | BindingFlags.NonPublic));
            harmony.Patch(place, fault, null);
            FaultInjection.ArmFor(unit.View);
            string faultMessage = null;
            try { product.TrySetAltitude(unit, 5f); }
            catch (Exception exception) { faultMessage = exception.Message; }
            finally { harmony.Unpatch(place, HarmonyPatchType.Prefix, harmony.Id); }
            yield return Seconds(1f);
            JObject faulted = NativeProbe.Unit(unit, product);
            Check("interruption: a fault during a product write releases the unit to the ground", faultMessage != null && ScenarioChecks.Grounded(F(faulted["flyHeight"]), F(faulted["entityAboveSurface"])) && product.OwnedCount == 0,
                new JObject { ["fault"] = faultMessage, ["after"] = faulted });

            // 3. Another native writer takes the carrier (as a jump ability or pit would).
            WriterTrace.Stage("interrupt-foreign");
            bool foreignReady = false;
            yield return Airborne(unit, 3f, "foreign", ok => foreignReady = ok);
            if (!foreignReady) yield break;
            harnessCarrierWrite = 1.25f;
            unit.FlyHeight = 1.25f;
            yield return Seconds(0.5f);
            JObject foreign = NativeProbe.Unit(unit, product);
            Check("interruption: a foreign height writer is never overridden; ownership is relinquished", product.OwnedCount == 0 && unit.FlyHeight == 1.25f, foreign);
            bool restored = RestoreHarnessCarrier(); // the foreign writer (the harness) finishing, only over its own value
            Check("interruption: the harness's own foreign write was undone from its own value", restored && unit.FlyHeight == 0f, NativeProbe.Unit(unit, product));
            yield return Seconds(0.5f);

            // 4. Area unload while airborne (reloading the fixture unloads the area).
            WriterTrace.Stage("interrupt-area-unload");
            bool airborne = false;
            yield return Airborne(unit, 3f, "area-unload", ok => airborne = ok);
            if (!airborne) yield break;
            int eventsBefore = product.RecentEvents().Length;
            string flyerId = unit.UniqueId;
            Game.Instance.LoadGame(save);
            yield return WaitForLoaded();
            UnitEntityData reloaded = Game.Instance.Player.Party.First(u => u.UniqueId == flyerId);
            flyer = reloaded;
            WriterTrace.Trace(reloaded.View);
            string[] events = product.RecentEvents();
            var since = events.Skip(Math.Min(eventsBefore, events.Length)).ToList();
            JObject after = NativeProbe.Unit(reloaded, product);
            Check("interruption: area unload while airborne released this unit; reloaded unit grounded and unowned",
                ScenarioChecks.AreaUnloadReleased(since, flyerId, airborne, F(after["flyHeight"]), product.OwnedAltitude(reloaded).HasValue) && ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])),
                new JObject { ["eventsSinceReload"] = new JArray(since), ["after"] = after });

            // 5. Repeated cycles: each takeoff measured airborne, each landing measured grounded.
            WriterTrace.Stage("cycles");
            var cycles = new JArray();
            bool allCycles = true;
            for (int i = 0; i < 5; i++)
            {
                float altitude = 1f + i;
                string r = product.TryTakeOff(reloaded, altitude);
                yield return Seconds(0.4f);
                JObject up = NativeProbe.Unit(reloaded, product);
                bool landedCycle = product.Land(reloaded);
                yield return Seconds(0.4f);
                JObject down = NativeProbe.Unit(reloaded, product);
                bool ok = ScenarioChecks.ReachedAltitude(r, F(up["entityAboveSurface"]), altitude) && landedCycle && ScenarioChecks.Grounded(F(down["flyHeight"]), F(down["entityAboveSurface"])) && product.OwnedCount == 0;
                allCycles &= ok;
                cycles.Add(new JObject { ["altitude"] = altitude, ["refusal"] = r, ["measuredUp"] = up["entityAboveSurface"], ["landed"] = landedCycle, ["measuredDown"] = down["entityAboveSurface"], ["ok"] = ok });
            }

            Check("repeat: five measured takeoff/land cycles end grounded with nothing owned", allCycles, cycles);

            // 6. Same-value handoff: while the product owns the unit at 3 m, a supported native writer (the pit part the
            // engine's UnitInPitController acts on) takes over at exactly that value. The game is paused first: that
            // controller does not tick in Pause mode, so the part holds the carrier without writing, while the product's
            // per-frame host keeps running. The product must relinquish ownership without a write or a placement.
            WriterTrace.Stage("interrupt-handoff-takeoff");
            bool handoffReady = false;
            yield return Airborne(reloaded, HoldAltitude, "handoff", ok => handoffReady = ok);
            if (!handoffReady) yield break;
            var handoff = new JObject();
            if (!Game.Instance.IsPaused)
            {
                pauseChange.Record(false, true);
                SetPaused(true);
            }

            for (float w = 0f; w < 2f && !Game.Instance.IsPaused; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            handoff["paused"] = Game.Instance.IsPaused;
            int ownedBefore = product.OwnedCount;
            float handoffValue = reloaded.FlyHeight;
            handoff["ownedBefore"] = ownedBefore;
            handoff["carrierAtHandoff"] = handoffValue;
            // Acquisition preconditions, read in the same frame as the acquisition and before it claims or changes anything:
            // the pause took effect (the pit controller must not tick), and the shared admission guard: the product owns the
            // unit at exactly 3 m, the live carrier holds exactly the product's marked bits for 3 m (a plain 3 m or any
            // nearby value is another writer's and is never claimed), no supported native writer is active and no pit part
            // exists yet (the harness claims for cleanup only a part this step creates).
            float? ownedAtHandoff = product.OwnedAltitude(reloaded);
            bool partAbsent = reloaded.Get<UnitPartInPit>() == null;
            bool writerBefore = NativeProbe.NativeWriterActive(reloaded);
            string admissionRefusal = !Game.Instance.IsPaused
                ? "the pause did not take effect (the pit controller would tick)"
                : ScenarioChecks.HandoffAdmissionRefusal(HoldAltitude, ownedAtHandoff, handoffValue, writerBefore, !partAbsent);
            bool acquisitionReady = admissionRefusal == null;
            handoff["ownedAltitudeAtHandoff"] = ownedAtHandoff;
            handoff["carrierAtHandoffBits"] = Bits(handoffValue);
            handoff["expectedMarkedBits"] = Bits(ScenarioChecks.ProductMarkedCarrier(HoldAltitude));
            handoff["nativeWriterActiveBeforeAcquisition"] = writerBefore;
            handoff["pitPartAbsentBeforeAcquisition"] = partAbsent;
            handoff["admission"] = acquisitionReady ? "admitted" : "refused: " + admissionRefusal + "; carrier, parts and placement left untouched";
            Check("interruption precondition (handoff acquisition): paused, owned by the product at 3 m with exactly its marked carrier bits, no native writer or pit part present", acquisitionReady, handoff);
            if (!acquisitionReady) yield break;
            WriterTrace.Stage("interrupt-handoff");
            // From here the 3 m value belongs to the harness's writer: its cleanup may undo exactly that value, nothing else.
            harnessCarrierWrite = handoffValue;
            harnessPitPart = reloaded.Ensure<UnitPartInPit>();
            bool writerActive = NativeProbe.NativeWriterActive(reloaded);
            for (int frame = 0; frame < 5; frame++) yield return null;
            yield return Seconds(0.5f);
            writerActive &= NativeProbe.NativeWriterActive(reloaded) && Game.Instance.IsPaused;
            int ownedAfter = product.OwnedCount;
            bool ownedAltitudeAfter = product.OwnedAltitude(reloaded).HasValue;
            float carrierAfter = reloaded.FlyHeight;
            Dictionary<string, int> handoffWriters = WriterTrace.Counts("interrupt-handoff");
            handoff["nativeWriterActiveThroughout"] = writerActive;
            handoff["ownedAfter"] = ownedAfter;
            handoff["ownedAltitudeAfter"] = ownedAltitudeAfter;
            handoff["carrierAfter"] = carrierAfter;
            handoff["productPlacements"] = ScenarioChecks.WriterCount(handoffWriters, ScenarioChecks.ProductPlacement);
            handoff["writers"] = Writers(handoffWriters);
            handoff["after"] = NativeProbe.Unit(reloaded, product);
            Check("interruption: a native writer taking over at the same height is never overridden; ownership is relinquished without a write",
                ScenarioChecks.HandoffYielded(handoffReady, ownedBefore, writerActive, ownedAfter, ownedAltitudeAfter, carrierAfter, handoffValue, handoffWriters), handoff);

            // The harness's own cleanup of that value yields while the native writer is active, then (writer removed)
            // undoes exactly its own value.
            WriterTrace.Stage("interrupt-handoff-cleanup");
            var cleanup = new JObject();
            bool restoredWhileActive = RestoreHarnessCarrier();
            float carrierWhileActive = reloaded.FlyHeight;
            bool partRemoved = RemoveHarnessPitPart();
            bool restoredAfter = RestoreHarnessCarrier();
            cleanup["restoredWhileWriterActive"] = restoredWhileActive;
            cleanup["carrierWhileWriterActive"] = carrierWhileActive;
            cleanup["harnessPartRemoved"] = partRemoved;
            cleanup["restoredAfterWriterGone"] = restoredAfter;
            bool pauseUndone = HarnessUndo.Begin(pauseChange, () => Game.Instance.IsPaused, SetPaused);
            for (float w = 0f; pauseUndone && w < 2f && Game.Instance.IsPaused != pauseChange.Before; w += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            cleanup["pauseUndo"] = HarnessUndo.Verify(pauseChange, pauseUndone, () => Game.Instance.IsPaused, "pause") ?? (pauseUndone ? "restored to the captured value" : "nothing to undo");
            yield return Seconds(0.5f);
            JObject cleaned = NativeProbe.Unit(reloaded, product);
            cleanup["after"] = cleaned;
            Check("interruption: the harness's own cleanup yields to an active native writer and undoes only its own exact value afterwards",
                ScenarioChecks.HarnessCleanupYielded(restoredWhileActive, carrierWhileActive, handoffValue, restoredAfter, F(cleaned["flyHeight"]), F(cleaned["entityAboveSurface"])), cleanup);

            yield return SameValueHandoff(reloaded);

            // 7. The loader unloads the mod while the unit is airborne and its release cannot finish at once: the product's
            // placement is obstructed (the engine placement it calls throws while armed) for the first unload attempt. The
            // callback the product registered with the loader (modEntry.OnUnload) is invoked exactly as the loader invokes
            // it: it must refuse while the release is pending, the product's own host must finish the release once the
            // obstruction clears, and a second call must succeed. The product is inert afterwards.
            WriterTrace.Stage("interrupt-unload");
            bool unloadReady = false;
            yield return Airborne(reloaded, HoldAltitude, "unload", ok => unloadReady = ok);
            if (unloadReady)
            {
                var unload = new JObject { ["callback"] = product.UnloadCallbackName, ["ownedBefore"] = product.OwnedCount, ["carrierBefore"] = reloaded.FlyHeight };
                MethodInfo obstructed = typeof(UnitEntityView).GetMethod(nameof(UnitEntityView.ForcePlaceAboveGround));
                harmony.Patch(obstructed, new HarmonyMethod(typeof(Obstruction).GetMethod(nameof(Obstruction.Prefix), BindingFlags.Static | BindingFlags.NonPublic)), null);
                Obstruction.Arm(reloaded.View);
                bool? firstReturned = null;
                try
                {
                    unloadAttempted = true; // from here the product may be unloaded: teardown reconciles from its measured state
                    result["unloadAttempted"] = true;
                    firstReturned = product.InvokeRegisteredUnload();
                    unloadFirstReturned = firstReturned;
                    if (firstReturned == true) ConfirmUnloaded();
                }
                catch (Exception exception)
                {
                    unload["firstError"] = exception.Message;
                }

                int pending = product.PendingReleaseCount;
                int recordsWhilePending = product.OwnedCount;
                bool activeWhilePending = product.Active;
                bool hostWhilePending = product.HostRunning;
                unload["firstReturned"] = firstReturned;
                unload["obstructedPlacements"] = Obstruction.Thrown;
                unload["pendingReleases"] = pending;
                unload["productRecordsWhilePending"] = recordsWhilePending;
                unload["productActiveWhilePending"] = activeWhilePending;
                unload["hostRunningWhilePending"] = hostWhilePending;
                unload["whilePending"] = NativeProbe.Unit(reloaded, product);
                bool refused = ScenarioChecks.UnloadRefusedWhilePending(firstReturned, pending, recordsWhilePending, activeWhilePending, hostWhilePending);
                Check("interruption: the loader's registered unload callback refuses while a release is pending", refused, unload);

                // The obstruction clears; from now on the harness calls nothing that places: any placement comes from the
                // product's own per-frame host finishing the pending release.
                int unloadEventsBefore = product.RecentEvents().Length;
                WriterTrace.Stage("interrupt-unload-host");
                Obstruction.Clear();
                harmony.Unpatch(obstructed, HarmonyPatchType.Prefix, harmony.Id);
                float waited = 0f;
                while (waited < 5f && product.OwnedCount > 0)
                {
                    waited += 0.1f;
                    yield return new WaitForSecondsRealtime(0.1f);
                }

                yield return Seconds(0.5f);
                Dictionary<string, int> hostWriters = WriterTrace.Counts("interrupt-unload-host");
                string[] allEvents = product.RecentEvents();
                var unloadSince = allEvents.Skip(Math.Min(unloadEventsBefore, allEvents.Length)).ToList();
                bool releaseEvent = unloadSince.Any(e => e.Contains("released " + reloaded.UniqueId + " ") && e.EndsWith("(Unloaded)", StringComparison.Ordinal));
                JObject afterHost = NativeProbe.Unit(reloaded, product);
                int records = product.OwnedCount;
                unload["waitedForHostSeconds"] = waited;
                unload["hostWriters"] = Writers(hostWriters);
                unload["eventsWhilePending"] = new JArray(unloadSince);
                unload["afterHost"] = afterHost;
                unload["productRecordsAfterHost"] = records;

                WriterTrace.Stage("interrupt-unload-final");
                bool? secondReturned = null;
                try
                {
                    secondReturned = product.InvokeRegisteredUnload();
                    if (secondReturned == true) ConfirmUnloaded();
                }
                catch (Exception exception) { unload["secondError"] = exception.Message; }
                yield return null;
                bool activeAfter = product.Active;
                bool hostAfter = product.HostRunning;
                unload["secondReturned"] = secondReturned;
                unload["productActive"] = activeAfter;
                unload["hostRunningAfter"] = hostAfter;
                bool hookReadyAfter = product.CarrierHookReady;
                string hookStatusAfter = product.CarrierHookStatus;
                unload["carrierHookReadyAfter"] = hookReadyAfter;
                unload["carrierHookStatusAfter"] = hookStatusAfter;
                stages.Add(new JObject { ["label"] = "unloaded", ["unload"] = unload });
                Check("interruption: the pending release completes on the product's host and a second unload callback succeeds",
                    ScenarioChecks.PendingUnloadCompleted(refused, ScenarioChecks.WriterCount(hostWriters, ScenarioChecks.ProductPlacement), releaseEvent, F(afterHost["flyHeight"]),
                        F(afterHost["entityAboveSurface"]), F(afterHost["entityViewDelta"]), records, secondReturned, activeAfter, hostAfter), unload);
                Check("interruption: after the successful unload the product's carrier hook is confirmed absent and flight is unavailable",
                    secondReturned == true && ScenarioChecks.HookRemovedAfterUnload(hookReadyAfter, hookStatusAfter), unload);
            }

            Focus(reloaded);
            yield return Seconds(1f);
            yield return Shot("05-final");
            yield return Seconds(1.5f); // stills are written asynchronously; let the last one land before teardown
        }

        /// <summary>
        /// 6b. Unmarked same-value handoff (R3-F3). Control first: an ordinary landing from 3 m with no foreign write.
        /// Then, while the product owns the unit at 3 m with no native-writer marker (no pit part, no running flight
        /// ability), a distinct writer (the harness, assigning the carrier directly, not through the product) assigns
        /// exactly 3 m, and the product is asked to land. Recorded: the foreign assignment (value and bits), the carrier
        /// before and after (bits), the product's ownership count after the assignment and after the landing request, the
        /// landing request's result, the product's events and every placement traced from the assignment on. The product
        /// must leave the foreign 3 m in place, own nothing and place nothing.
        /// </summary>
        private IEnumerator SameValueHandoff(UnitEntityData unit)
        {
            WriterTrace.Stage("same-value-control-takeoff");
            bool controlReady = false;
            yield return Airborne(unit, HoldAltitude, "same-value control", ok => controlReady = ok);
            if (!controlReady) yield break;
            var control = new JObject { ["carrierBeforeBits"] = Bits(unit.FlyHeight), ["ownedBefore"] = product.OwnedCount };
            WriterTrace.Stage("same-value-control");
            bool controlLanded = product.Land(unit);
            yield return Seconds(0.5f);
            JObject controlAfter = NativeProbe.Unit(unit, product);
            Dictionary<string, int> controlWriters = WriterTrace.Counts("same-value-control");
            int controlOwned = product.OwnedCount;
            control["landReturned"] = controlLanded;
            control["carrierFinalBits"] = Bits(unit.FlyHeight);
            control["ownedFinal"] = controlOwned;
            control["productPlacements"] = ScenarioChecks.WriterCount(controlWriters, ScenarioChecks.ProductPlacement);
            control["writers"] = Writers(controlWriters);
            control["after"] = controlAfter;
            stages.Add(new JObject { ["label"] = "same-value-control", ["control"] = control });
            Check("same-value control: an ordinary landing from 3 m restores the ground with the product's placement",
                ScenarioChecks.OrdinaryLandingControl(controlLanded, F(controlAfter["flyHeight"]), F(controlAfter["entityAboveSurface"]), controlOwned,
                    ScenarioChecks.WriterCount(controlWriters, ScenarioChecks.ProductPlacement)), control);

            // Three foreign writers, each a direct UnitEntityData.FlyHeight assignment by the harness (no product call, no
            // pit part, no ability): exactly the requested 3 m (unmarked); a copy-back of the carrier's own current bits
            // (read, then written back unchanged); and an independent write of exactly the product's marked bits.
            yield return ForeignAssignment(unit, "same-value", "interruption: an unmarked writer assigning exactly the product's 3 m is never overridden; ownership is relinquished without a write or placement",
                "unmarked: exactly the requested 3 m", u => HoldAltitude);
            yield return ForeignAssignment(unit, "copy-back", "interruption: a writer copying back the product's exact carrier bits is never overridden; ownership is relinquished without a write or placement",
                "copy-back: the carrier's own current value read and written back unchanged", u => u.FlyHeight);
            yield return ForeignAssignment(unit, "marked-bits", "interruption: an independent write of exactly the product's marked carrier bits is never overridden; ownership is relinquished without a write or placement",
                "independent: the product's marked bits for 3 m, computed by the harness", u => ScenarioChecks.ProductMarkedCarrier(HoldAltitude));

            // A second setter callback inside the product's own write, ahead of its store (R3-F3, before-store ordering).
            yield return NestedBeforeStore(unit, "nested-climb", false);
            yield return NestedBeforeStore(unit, "nested-landing", true);
        }

        /// <summary>
        /// The harness's own prefix on UnitEntityData.set_FlyHeight, ordered after the product's prefix (Priority.Last): when
        /// armed for one unit and the exact bits of the product's outer write, it reads the still-current carrier and assigns
        /// exactly that value back through the setter once, from inside the outer call and before the outer call stores.
        /// </summary>
        private static class NestedCopyBack
        {
            internal static UnitEntityData Target;
            internal static string OuterBits;
            internal static bool Armed;
            internal static int Fired;
            internal static float Copied;

            internal static void Prefix(UnitEntityData __instance, float value)
            {
                if (!Armed || __instance != Target || ScenarioChecks.BitsHex(value) != OuterBits) return;
                Armed = false;
                Fired++;
                Copied = __instance.FlyHeight;
                __instance.FlyHeight = Copied;
            }
        }

        /// <summary>
        /// Pro's before-store reproducer, native (stages "{label}-takeoff", "{label}-handoff", "{label}-cleanup"): at the
        /// product's marked 3 m, the product is asked to climb to 5 m (or to land, the outer value then being zero); the
        /// harness's callback ahead of the outer store copies the marked 3 m back. Recorded: the setter's patch order, the
        /// callback's firing and copied bits, the product's result, its withheld stores, the carrier bits right after and
        /// after a later landing request, a tick and frames, ownership and every placement from the request on.
        /// </summary>
        private IEnumerator NestedBeforeStore(UnitEntityData unit, string label, bool landing)
        {
            WriterTrace.Stage(label + "-takeoff");
            bool ready = false;
            yield return Airborne(unit, HoldAltitude, label, ok => ready = ok);
            if (!ready) yield break;
            string marked = Bits(ScenarioChecks.ProductMarkedCarrier(HoldAltitude));
            var handoff = new JObject { ["variant"] = landing ? "landing (outer value 0)" : "climb to 5 m (outer value the marked 5 m)" };
            bool precondition = product.OwnedCount == 1 && product.OwnedAltitude(unit) == HoldAltitude && Bits(unit.FlyHeight) == marked;
            handoff["carrierBeforeBits"] = Bits(unit.FlyHeight);
            Check("interruption precondition (" + label + " request): owned by the product at 3 m with exactly its marked carrier bits", precondition, handoff);
            if (!precondition) yield break;

            MethodInfo setter = typeof(UnitEntityData).GetProperty(nameof(UnitEntityData.FlyHeight)).GetSetMethod(true);
            var callback = new HarmonyMethod(typeof(NestedCopyBack).GetMethod(nameof(NestedCopyBack.Prefix), BindingFlags.Static | BindingFlags.NonPublic)) { prioritiy = Priority.Last };
            WriterTrace.Stage(label + "-handoff");
            int withheldBefore = product.CarrierStoresWithheld, gatedBefore = product.CarrierStoresGated;
            string refusal = null;
            bool landReturned = false;
            NestedCopyBack.Target = unit;
            NestedCopyBack.OuterBits = Bits(landing ? 0f : ScenarioChecks.ProductMarkedCarrier(5f));
            NestedCopyBack.Fired = 0;
            harnessCarrierWrite = ScenarioChecks.ProductMarkedCarrier(HoldAltitude); // the copied-back value is the harness's writer's
            harmony.Patch(setter, callback, null);
            try
            {
                Patches info = harmony.GetPatchInfo(setter);
                handoff["setterPrefixOrder"] = info == null ? null : new JArray(info.Prefixes.OrderByDescending(p => p.priority).ThenBy(p => p.index).Select(p => p.owner + " (priority " + p.priority + ")"));
                handoff["setterTranspilers"] = info == null ? null : new JArray(info.Transpilers.Select(p => p.owner));
                NestedCopyBack.Armed = true;
                if (landing) landReturned = product.Land(unit);
                else refusal = product.TrySetAltitude(unit, 5f);
            }
            finally
            {
                NestedCopyBack.Armed = false;
                harmony.Unpatch(setter, HarmonyPatchType.Prefix, harmony.Id);
            }

            string carrierAfter = Bits(unit.FlyHeight);
            int withheld = product.CarrierStoresWithheld - withheldBefore, gated = product.CarrierStoresGated - gatedBefore;
            int ownedAfter = product.OwnedCount;
            bool reportedSuccess = landing ? landReturned : refusal == null;
            handoff["callbackFired"] = NestedCopyBack.Fired;
            handoff["copiedBits"] = Bits(NestedCopyBack.Copied);
            handoff["productResult"] = landing ? (JToken)landReturned : refusal;
            handoff["productStoresWithheld"] = withheld;
            handoff["setterStoresGated"] = gated;
            handoff["carrierAfterBits"] = carrierAfter;
            handoff["ownedAfter"] = ownedAfter;
            handoff["ownedAltitudeAfter"] = product.OwnedAltitude(unit);
            for (int frame = 0; frame < 5; frame++) yield return null;
            yield return Seconds(0.5f);
            bool laterLand = product.Land(unit);
            yield return Seconds(0.5f);
            string carrierLater = Bits(unit.FlyHeight);
            Dictionary<string, int> writers = WriterTrace.Counts(label + "-handoff");
            int placements = ScenarioChecks.WriterCount(writers, ScenarioChecks.ProductPlacement);
            handoff["laterLandReturned"] = laterLand;
            handoff["carrierLaterBits"] = carrierLater;
            handoff["productPlacements"] = placements;
            handoff["writers"] = Writers(writers);
            handoff["after"] = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = label + "-handoff", ["handoff"] = handoff });
            Check("interruption: a nested copy-back before the store of the product's " + (landing ? "landing" : "climb") + " keeps the foreign bits; no success, placement or later restoration",
                ScenarioChecks.NestedBeforeStoreKept(NestedCopyBack.Fired, Bits(NestedCopyBack.Copied), marked, carrierAfter, reportedSuccess, withheld, ownedAfter, laterLand, carrierLater, placements), handoff);

            WriterTrace.Stage(label + "-cleanup");
            bool cleaned = product.OwnedCount == 0 && RestoreHarnessCarrier();
            if (!cleaned)
            {
                harnessCarrierWrite = null;
                if (product.OwnedCount > 0) product.Land(unit);
            }

            yield return Seconds(0.5f);
            JObject after = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = label + "-cleanup", ["harnessRestored"] = cleaned, ["after"] = after });
            Check(label + " cleanup: the unit is grounded and unowned afterwards", ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])) && product.OwnedCount == 0, after);
        }

        /// <summary>
        /// One foreign assignment while the product owns the unit at 3 m (stages "{label}-takeoff", "{label}-handoff",
        /// "{label}-cleanup"). Admission (the shared guard) is read in the same frame as the assignment, before anything is
        /// written. Recorded: the foreign value (bits) and its read-back, the product's setter-hook calls and observed
        /// foreign writes across the assignment, ownership after the assignment and after the landing request, the landing
        /// request's result, the final carrier (bits), the product's events and every placement traced from the
        /// assignment on. The product must observe the write, leave the foreign value in place, own nothing and place
        /// nothing.
        /// </summary>
        private IEnumerator ForeignAssignment(UnitEntityData unit, string label, string checkName, string writerKind, Func<UnitEntityData, float> foreignValue)
        {
            WriterTrace.Stage(label + "-takeoff");
            bool ready = false;
            yield return Airborne(unit, HoldAltitude, label, ok => ready = ok);
            if (!ready) yield break;
            var handoff = new JObject { ["variant"] = writerKind };
            int eventsBefore = product.RecentEvents().Length;
            int ownedBefore = product.OwnedCount;
            // Admission, read in the same frame as the assignment and before it changes anything (the shared guard): owned
            // by the product at exactly 3 m, the live carrier exactly the product's marked bits for 3 m, no supported native
            // writer active and no pit part present. On refusal nothing is written.
            float? ownedAltitudeBefore = product.OwnedAltitude(unit);
            float carrierBefore = unit.FlyHeight;
            bool writerBefore = NativeProbe.NativeWriterActive(unit);
            bool partPresent = unit.Get<UnitPartInPit>() != null;
            bool markerAbsent = !writerBefore && !partPresent;
            string admissionRefusal = ownedBefore != 1
                ? "the product owns " + ownedBefore + " participant(s), not exactly this one"
                : ScenarioChecks.HandoffAdmissionRefusal(HoldAltitude, ownedAltitudeBefore, carrierBefore, writerBefore, partPresent);
            handoff["ownedBefore"] = ownedBefore;
            handoff["ownedAltitudeBefore"] = ownedAltitudeBefore;
            handoff["carrierBefore"] = carrierBefore;
            handoff["carrierBeforeBits"] = Bits(carrierBefore);
            handoff["expectedMarkedBits"] = Bits(ScenarioChecks.ProductMarkedCarrier(HoldAltitude));
            handoff["nativeWriterMarkerAbsentBefore"] = markerAbsent;
            handoff["paused"] = Game.Instance.IsPaused;
            handoff["admission"] = admissionRefusal == null ? "admitted" : "refused: " + admissionRefusal + "; carrier, parts and placement left untouched";
            bool precondition = admissionRefusal == null;
            Check("interruption precondition (" + label + " assignment): owned by the product at 3 m with exactly its marked carrier bits, no native-writer marker", precondition, handoff);
            if (!precondition) yield break;

            WriterTrace.Stage(label + "-handoff");
            int hookCallsBefore = product.CarrierHookCalls;
            int foreignBefore = product.ForeignWritesObserved;
            float value = foreignValue(unit);
            // From here this exact value belongs to the harness's writer: its cleanup may undo exactly that value, nothing else.
            harnessCarrierWrite = value;
            unit.FlyHeight = value;
            float assigned = unit.FlyHeight;
            int hookCalls = product.CarrierHookCalls - hookCallsBefore;
            int foreignObserved = product.ForeignWritesObserved - foreignBefore;
            // Admission again in the same frame, before the product's next tick: the record still exists, but a unit the
            // hook observed as taken over is no longer owned, so the guard must refuse even when the bits are exactly the
            // marked value (copy-back, marked bits). Nothing is claimed, attached or written on that refusal.
            string readmission = ScenarioChecks.HandoffAdmissionRefusal(HoldAltitude, product.OwnedAltitude(unit), unit.FlyHeight,
                NativeProbe.NativeWriterActive(unit), unit.Get<UnitPartInPit>() != null);
            int recordsAtReadmission = product.OwnedCount;
            bool exactBits = ScenarioChecks.FloatBits(value) == ScenarioChecks.FloatBits(ScenarioChecks.ProductMarkedCarrier(HoldAltitude));
            // Measured after the refusal, still in the same frame: no pit part, the carrier still exactly the foreign
            // writer's bits (nothing written over it), and no product placement in this stage so far.
            bool readmissionPartAbsent = unit.Get<UnitPartInPit>() == null;
            bool readmissionCarrierUnchanged = ScenarioChecks.FloatBits(unit.FlyHeight) == ScenarioChecks.FloatBits(assigned);
            int readmissionPlacements = ScenarioChecks.WriterCount(WriterTrace.Counts(label + "-handoff"), ScenarioChecks.ProductPlacement);
            bool readmissionUntouched = readmission != null && readmission.StartsWith("not owned", StringComparison.Ordinal)
                && readmissionPartAbsent && readmissionCarrierUnchanged && readmissionPlacements == 0;
            handoff["readmissionBeforeNextTick"] = new JObject { ["refusal"] = readmission, ["productRecords"] = recordsAtReadmission, ["exactMarkedBits"] = exactBits,
                ["pitPartAbsent"] = readmissionPartAbsent, ["carrierBits"] = Bits(unit.FlyHeight), ["carrierUnchanged"] = readmissionCarrierUnchanged,
                ["productPlacements"] = readmissionPlacements, ["frame"] = Time.frameCount,
                ["action"] = readmission == null ? "admitted (would claim)" : "refused: nothing claimed, attached or written" };
            handoff["foreignAssignment"] = new JObject { ["writer"] = "runtime harness, direct UnitEntityData.FlyHeight assignment (no product call, no pit part, no ability)",
                ["kind"] = writerKind, ["value"] = value, ["bits"] = Bits(value), ["readBack"] = assigned, ["readBackBits"] = Bits(assigned), ["frame"] = Time.frameCount,
                ["productHookCalls"] = hookCalls, ["productForeignWritesObserved"] = foreignObserved };
            for (int frame = 0; frame < 5; frame++) yield return null;
            yield return Seconds(0.5f);
            markerAbsent &= !NativeProbe.NativeWriterActive(unit);
            int ownedAfterAssignment = product.OwnedCount;
            handoff["ownedAfterAssignment"] = ownedAfterAssignment;
            handoff["ownedAltitudeAfterAssignment"] = product.OwnedAltitude(unit);
            handoff["carrierAfterAssignmentBits"] = Bits(unit.FlyHeight);
            bool landReturned = product.Land(unit);
            yield return Seconds(0.5f);
            markerAbsent &= !NativeProbe.NativeWriterActive(unit);
            float carrierFinal = unit.FlyHeight;
            int ownedFinal = product.OwnedCount;
            Dictionary<string, int> writers = WriterTrace.Counts(label + "-handoff");
            int placements = ScenarioChecks.WriterCount(writers, ScenarioChecks.ProductPlacement);
            string[] events = product.RecentEvents();
            handoff["landReturned"] = landReturned;
            handoff["carrierFinal"] = carrierFinal;
            handoff["carrierFinalBits"] = Bits(carrierFinal);
            handoff["ownedFinal"] = ownedFinal;
            handoff["productPlacementsAfterAssignment"] = placements;
            handoff["writers"] = Writers(writers);
            handoff["nativeWriterMarkerAbsentThroughout"] = markerAbsent;
            handoff["productEvents"] = new JArray(events.Skip(Math.Min(eventsBefore, events.Length)));
            handoff["after"] = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = label + "-handoff", ["handoff"] = handoff });
            if (exactBits)
            {
                Check("interruption: admission refuses a unit the product observed as taken over, before its next tick, with nothing attached, written or placed (" + label + ")",
                    readmissionUntouched, handoff["readmissionBeforeNextTick"]);
            }

            Check(checkName, ScenarioChecks.SameValueHandoffYielded(ownedBefore, markerAbsent, value, assigned, foreignObserved, ownedAfterAssignment, landReturned, carrierFinal, ownedFinal, placements), handoff);

            // The harness undoes exactly its own value (any other value is left alone), and the product is grounded again.
            WriterTrace.Stage(label + "-cleanup");
            bool cleaned = product.OwnedCount == 0 && RestoreHarnessCarrier(); // never over a unit the product still owns
            if (!cleaned)
            {
                harnessCarrierWrite = null;
                if (product.OwnedCount > 0) product.Land(unit); // the product kept the unit (the defect): its own landing grounds it
            }

            yield return Seconds(0.5f);
            JObject after = NativeProbe.Unit(unit, product);
            stages.Add(new JObject { ["label"] = label + "-cleanup", ["harnessRestored"] = cleaned, ["after"] = after });
            Check(label + " cleanup: the unit is grounded and unowned afterwards", ScenarioChecks.Grounded(F(after["flyHeight"]), F(after["entityAboveSurface"])) && product.OwnedCount == 0, after);
        }

        private static string Bits(float value) => ScenarioChecks.BitsHex(value);

        /// <summary>Records a confirmed unload (the registered callback returned true).</summary>
        private void ConfirmUnloaded()
        {
            unloaded = true;
            result["unloaded"] = true;
        }

        /// <summary>Takes off and records the measured airborne state as the interruption's precondition check.</summary>
        private IEnumerator Airborne(UnitEntityData unit, float altitude, string label, Action<bool> observed = null)
        {
            string refusal = product.TryTakeOff(unit, altitude);
            yield return Seconds(1f);
            JObject state = NativeProbe.Unit(unit, product);
            bool ok = ScenarioChecks.ReachedAltitude(refusal, F(state["entityAboveSurface"]), altitude);
            Check("interruption precondition (" + label + "): takeoff accepted and measured at " + altitude + " m", ok, new JObject { ["refusal"] = refusal, ["state"] = state });
            observed?.Invoke(ok);
        }

        // What the input check delivers: window messages, not operating-system input and not a product API call.
        private const string WindowInputKind = "window-message: WM_KEYDOWN/WM_KEYUP posted to the game's own UnityWndClass window (not SendInput)";

        private IEnumerator WindowInput()
        {
            bool foreground = false;
            for (int attempt = 0; attempt < 20 && !foreground; attempt++)
            {
                foreground = NativeKeyboard.EnsureForeground();
                yield return Seconds(0.5f);
            }

            if (!foreground)
            {
                // Windows gives the foreground only to the process that last received input; input is never sent to
                // another application to force it. Recorded as not run (an environment condition), never as a pass.
                result["windowInput"] = new JObject { ["status"] = "not_run", ["reason"] = "Windows did not give the game window the foreground; no key was sent" };
                evidence.Event("window-input", (JObject)result["windowInput"]);
                yield break;
            }

            // The shared sequence (PauseToggleSequence, also driven by the offline tests): progress is recorded before
            // every wait that follows a dispatch, so an interruption cannot lose a dispatched event (until the sequence is
            // observed complete the recorded status is "fail"); any dispatched event makes this a pass or a fail, never
            // not_run; the harness's own standing pause change is undone and read back (teardown retries a failed undo).
            var run = new PauseToggleRun<KeyPress>();
            IEnumerable<float> waits = PauseToggleSequence.Run(pauseChange,
                () =>
                {
                    KeyPress press = NativeKeyboard.Press(NativeKeyboard.Space);
                    press.Press();
                    return press;
                },
                p => p.EventsPosted, p => p.Sent, () => Game.Instance.IsPaused, SetPaused,
                (r, note) =>
                {
                    JObject data = RecordWindowInput(foreground, r.Before, r.First, r.Second, r.AfterFirst, r.AfterSecond, note);
                    if (note == null)
                    {
                        Check("window-message input: key messages posted to the game's own window, while it held the foreground, toggle its native pause binding and back",
                            (string)result["windowInput"]["status"] == "pass", data);
                    }
                },
                run);
            foreach (float wait in waits) yield return Seconds(wait);
            if (run.NotRun)
            {
                // Nothing was dispatched: an environment condition (not run), and nothing for teardown to undo.
                result["windowInput"] = new JObject { ["status"] = "not_run", ["reason"] = "the game window could not be addressed; no event was sent", ["foreground"] = foreground };
                evidence.Event("window-input", (JObject)result["windowInput"]);
                yield break;
            }

            if (run.UndoAttempted) result["windowInput"]["undo"] = run.UndoError ?? "restored to the captured value";

            yield return Seconds(0.5f);
        }

        /// <summary>Records the window-input sequence as far as it went (status from <see cref="WindowInputVerdict"/>).</summary>
        private JObject RecordWindowInput(bool foregroundAtStart, bool before, KeyPress first, KeyPress second, bool? afterFirst, bool? afterSecond, string progress)
        {
            var presses = new JArray();
            foreach (KeyPress p in new[] { first, second })
            {
                if (p == null) continue;
                presses.Add(new JObject { ["status"] = p.Status, ["eventsPosted"] = p.EventsPosted, ["recipientProcess"] = p.RecipientProcess, ["recipientWindow"] = p.RecipientWindow?.ToInt64(), ["gameForegroundAtPress"] = p.ForegroundAtPress });
            }

            var data = new JObject
            {
                ["foregroundAtStart"] = foregroundAtStart, ["gameProcess"] = NativeKeyboard.GameProcess, ["pausedBefore"] = before, ["afterFirstSpace"] = afterFirst, ["afterSecondSpace"] = afterSecond,
                ["presses"] = presses,
            };
            var record = new JObject { ["status"] = WindowInputVerdict.Classify(first, second, NativeKeyboard.GameProcess, before, afterFirst, afterSecond), ["kind"] = WindowInputKind, ["data"] = data };
            if (progress != null) record["progress"] = progress;
            result["windowInput"] = record;
            return data;
        }

        private JObject Observe(string label, UnitEntityData unit, UnitEntityData ally)
        {
            var o = new JObject { ["label"] = label, ["flyer"] = NativeProbe.Unit(unit, product), ["ally"] = NativeProbe.Unit(ally, product), ["reach"] = NativeProbe.Reach(unit, ally), ["writers"] = WriterTrace.Snapshot() };
            evidence.Event("observe", o);
            stages.Add(o);
            return o;
        }

        private JObject Environment(UnitEntityData unit, UnitEntityData ally)
        {
            return new JObject
            {
                ["area"] = Game.Instance.CurrentlyLoadedArea?.name,
                ["areaGuid"] = Game.Instance.CurrentlyLoadedArea?.AssetGuid,
                ["mode"] = Game.Instance.CurrentMode.ToString(),
                ["inCombat"] = Game.Instance.Player.IsInCombat,
                ["inTurnBasedCombat"] = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(),
                ["flyer"] = unit.CharacterName,
                ["flyerBlueprint"] = unit.Blueprint.name,
                ["flyerRace"] = unit.Descriptor.Progression.Race?.name,
                ["flyerCorpulence"] = unit.View.Corpulence,
                ["ally"] = ally.CharacterName,
                ["party"] = new JArray(Game.Instance.Player.Party.Select(u => u.CharacterName)),
                ["screen"] = Screen.width + "x" + Screen.height,
            };
        }

        private IEnumerator Shot(string name)
        {
            evidence.Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
        }

        private IEnumerator WaitForLoaded()
        {
            yield return Seconds(1f);
            yield return WaitFor("area loaded", 300, () => Game.Instance.Player?.MainCharacter.Value?.View != null && LoadingProcess.Instance != null
                && !LoadingProcess.Instance.IsLoadingInProcess && !LoadingProcess.Instance.IsLoadingScreenActive && Game.Instance.CurrentMode == GameModeType.Default);
            yield return Seconds(3f);
            evidence.Event("loaded", new JObject { ["area"] = Game.Instance.CurrentlyLoadedArea?.name });
        }

        private static IEnumerator WaitFor(string what, double seconds, Func<bool> condition)
        {
            float start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > seconds) throw new TimeoutException("Timed out waiting for " + what);
                yield return null;
            }
        }

        private static IEnumerator Seconds(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        private void StartRecording(string segment)
        {
            recordingSegment = segment;
            recording = true;
        }

        private void StopRecording() => recording = false;

        private static void Focus(UnitEntityData unit) => Game.Instance.UI.GetCameraRig()?.ScrollToImmediately(unit.Position);

        private void Check(string name, bool passed, JToken data)
        {
            StampControlCell(name, data);
            var check = new JObject { ["name"] = name, ["passed"] = passed, ["data"] = data };
            checks.Add(check);
            evidence.Event("check", check);
        }

        /// <summary>
        /// Pro review R40: a check whose precondition the run did not reach. It records the precondition by name and is neither
        /// a pass nor a fail; the verdict lists it apart and the run does not pass.
        /// </summary>
        private void NotShown(string name, string precondition, JToken data)
        {
            StampControlCell(name, data);
            var check = new JObject { ["name"] = name, ["passed"] = false, ["notShown"] = precondition, ["data"] = data };
            checks.Add(check);
            evidence.Event("check", check);
        }

        /// <summary>A check judged only once its precondition holds: otherwise "not shown: <paramref name="precondition"/>".</summary>
        private void CheckWhen(bool reached, string precondition, string name, Func<bool> passed, JToken data)
        {
            if (!reached) NotShown(name, precondition, data);
            else Check(name, passed(), data);
        }

        private static bool Near(float a, float b, float tolerance = 0.002f) => Math.Abs(a - b) <= tolerance;

        /// <summary>The larger of a running maximum and |value|; a NaN value makes (and keeps) the result NaN.</summary>
        private static float MaxAbs(float runningMax, float value)
        {
            if (float.IsNaN(runningMax) || float.IsNaN(value)) return float.NaN;
            return Math.Max(runningMax, Math.Abs(value));
        }

        private static JObject Writers(Dictionary<string, int> writers)
        {
            var o = new JObject();
            foreach (KeyValuePair<string, int> w in writers) o[w.Key] = w.Value;
            return o;
        }

        private static float? F(JToken token) => token == null || token.Type == JTokenType.Null ? (float?)null : (float)token;

        private static bool Near(float? a, float b) => a.HasValue && Near(a.Value, b);

        private static bool? B(JToken token) => token == null || token.Type == JTokenType.Null ? (bool?)null : (bool)token;

        /// <summary>One-shot exception from the engine placement call the product makes, for its fault-release path.</summary>
        internal static class FaultInjection
        {
            private static UnitEntityView target;

            public static void ArmFor(UnitEntityView view) => target = view;

            internal static void Prefix(UnitEntityView __instance)
            {
                if (target == null || !ReferenceEquals(__instance, target)) return;
                target = null;
                throw new InvalidOperationException("harness controlled placement fault");
            }
        }

        /// <summary>
        /// A placement obstruction: while armed, every engine placement of the armed view that the product makes
        /// throws (engine-initiated placements are left alone), so a release cannot complete until it is cleared.
        /// </summary>
        internal static class Obstruction
        {
            private static UnitEntityView target;

            public static int Thrown { get; private set; }

            public static void Arm(UnitEntityView view)
            {
                target = view;
                Thrown = 0;
            }

            public static void Clear() => target = null;

            internal static void Prefix(UnitEntityView __instance)
            {
                if (target == null || !ReferenceEquals(__instance, target) || !CalledByProduct()) return;
                Thrown++;
                throw new InvalidOperationException("harness controlled placement obstruction");
            }

            private static bool CalledByProduct()
            {
                foreach (System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace(1, false).GetFrames() ?? new System.Diagnostics.StackFrame[0])
                {
                    // The product's assembly (its body, or its controller if the body's one-line call was inlined).
                    string type = frame.GetMethod()?.DeclaringType?.FullName ?? "";
                    if (type.StartsWith("KingmakerFlight.", StringComparison.Ordinal) && !type.StartsWith("KingmakerFlight.RuntimeHarness", StringComparison.Ordinal)) return true;
                }

                return false;
            }
        }
    }
}
