using System;
using System.Linq;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The mod's operations on game units, shared by its controls and the test harness (which calls them by reflection).
    /// The controller lives for the whole game session; disabling the mod refuses new flight and releases every owned
    /// unit, and any release that cannot finish at once (no view, a failed placement) keeps being retried by the
    /// product's own per-frame host until it completes. Any exception releases every owned unit before it propagates.
    /// </summary>
    public static class FlightApi
    {
        private const int EventCapacity = 200;

        private static long eventsRecorded;

        /// <summary>Events recorded since load (a monotonic cursor: RecentEvents keeps only the last 200).</summary>
        public static long EventsRecorded
        {
            get { lock (events) return eventsRecorded; }
        }
        private static readonly LinkedList<string> events = new LinkedList<string>();
        private static FlightHost host;

        internal static FlightController Controller { get; private set; }

        /// <summary>The player's controls over the same controller (take off, altitude steps, land).</summary>
        internal static FlightControls Controls { get; private set; }

        /// <summary>Whether new flight is accepted (the mod is enabled).</summary>
        public static bool Active { get; private set; }

        /// <summary>Owned units, including releases that have not completed yet.</summary>
        public static int OwnedCount => Controller?.OwnedCount ?? 0;

        /// <summary>Releases begun but not yet complete.</summary>
        public static int PendingReleaseCount => Controller?.PendingReleaseCount ?? 0;

        /// <summary>Whether the per-frame host still runs: from the first enable until a shutdown that completed.</summary>
        public static bool HostRunning => host != null;

        internal static void Enable(AltitudeLimits limits, float takeoffAltitude, float step)
        {
            if (Controller == null)
            {
                Controller = new FlightController(limits);
                Controller.Changed += Record;
                Controller.Changed += FlyDescent.OnControllerEvent;
                // Sprint 23 (E1): the damage-free fall observer records every release and one-step lowering.
                Controller.Changed += FallObserver.OnControllerEvent;
                Controller.Changed += EndOrdersOnRelease;
                Controller.ReleaseStarting += EndOrdersOnRelease;
                Controller.ReleaseStarting += Falls.OnReleaseStarting;
                Controller.Changed += Falls.OnControllerEvent;
                // A Fly flight in its descent keeps its source until the descent ends (FlyDescent, Sprint 13 stage C).
                Controller.SourceStillActive = (body, source) => body is UnitFlightBody unit
                    && (FlightSourceRegistry.IsActive(unit.Unit, source) || FlyDescent.Holds(unit.Unit.UniqueId, source))
                    && !FlyDescent.LostAllActions(unit.Unit, source);
                Controls = new FlightControls(Controller, takeoffAltitude, step);
            }

            if (host == null)
            {
                var gameObject = new GameObject("KingmakerFlight");
                UnityEngine.Object.DontDestroyOnLoad(gameObject);
                host = gameObject.AddComponent<FlightHost>();
                gameObject.AddComponent<FlightPoseReset>();
                gameObject.AddComponent<HoverPoseHost>();
            }

            FlightTravel.Start();
            FlightPilot.Start();
            WingHits.Start();
            FallObserver.Start();
            Active = true;
        }

        /// <summary>Stops accepting flight and releases every owned unit; returns how many releases are still pending.</summary>
        internal static int Disable(ReleaseReason reason)
        {
            FlightPersistence.Cancel();
            Active = false;
            // Closed at the disable itself (Codex gamepad round 4), not on the next frame: a re-enable before that frame
            // cannot inherit the mode, its layer or a pending hold.
            try { GamepadFlightInput.Close("Flight was disabled", finishRelease: true); }
            catch (Exception exception) { Main.Log("Gamepad flight mode could not close: " + exception.Message); }
            try { WingsActionBar.CancelAll(); }
            catch (Exception exception) { Main.Log("Wings action could not cancel: " + exception.Message); }
            try { FlyActionBar.CancelAll(); }
            catch (Exception exception) { Main.Log("Fly command could not cancel: " + exception.Message); }
            try { FlyDescent.CancelAll(); Falls.CancelAll(); }
            catch (Exception exception) { Main.Log("Fly descent could not cancel: " + exception.Message); }
            try { FlightAim.Reset(); }
            catch (Exception exception) { Main.Log("Flight aim could not reset: " + exception.Message); }
            TurnLifecycle.ResetRecord();
            // The turn's travel and failed maneuvers stay (a re-enable in the same turn does not give a failed maneuver a
            // new roll); only the per-frame tracking starts again.
            FlightTravel.ResetTracking();
            FlightPilot.Reset();
            return ReleaseAll(reason);
        }

        /// <summary>Tears down after a final release attempt; refused (false) while any release is still pending.</summary>
        internal static bool Shutdown()
        {
            // Never from inside one of Flight's own operations (another writer's hook): refused until it unwinds.
            if ((Controller != null && Controller.Busy) || commandsPreparing > 0) return false;
            if (ReleaseAll(ReleaseReason.Unloaded) > 0) return false;
            // Codex R1-F4 (S23): the fall observer leaves the global rulebook on unload; nothing pending is dealt.
            try { FallObserver.Stop(); Falls.Shutdown(); }
            catch (Exception) { }
            // A hold of the open button still down keeps its protection (Pro S04-10-F1: a plain close here undid the one a
            // disable set): the unload is refused until the release hands the input back.
            try { GamepadFlightInput.Close("Flight was unloaded", finishRelease: true); }
            catch (Exception exception) { Main.Log("Gamepad flight mode could not close: " + exception.Message); }
            // Refused while Flight's layer is still on the game's stack (Codex gamepad round 3): the host keeps running and
            // retries its removal every frame (the disabled path closes the mode), and the unload is asked again.
            if (GamepadFlightInput.LayerHeld) return false;
            // A Wings toggle the icon turned on for a takeoff that never happened is turned back off before unloading.
            if (WingsActionBar.RollbackPending) return false;
            // The stance's own cleanup runs in LateUpdate, which a destroyed host never reaches (and a paused or culled
            // animator need not tick again): restore the still-owned leg rotations and forget every rig now.
            HoverPoseOverlay.RestoreAll();
            FlightPanel.Destroy();
            if (host != null) UnityEngine.Object.Destroy(host.gameObject);
            host = null;
            if (Controller != null) Controller.Changed -= EndOrdersOnRelease;
            if (Controller != null) Controller.ReleaseStarting -= EndOrdersOnRelease;
            if (Controller != null) Controller.ReleaseStarting -= Falls.OnReleaseStarting;
            if (Controller != null) Controller.Changed -= Falls.OnControllerEvent;
            if (Controller != null) Controller.Changed -= Record;
            Controller = null;
            Controls = null;
            Active = false;
            return true;
        }

        /// <summary>Whether every carrier write is attributed (the setter hook installed with inlining disabled).</summary>
        public static bool CarrierHookReady => CarrierWriteHook.Ready;

        /// <summary>The setter hook's installation outcome.</summary>
        public static string CarrierHookStatus => CarrierWriteHook.Status;

        /// <summary>Setter calls the hook saw (any unit, any writer, Flight's own included).</summary>
        public static int CarrierHookCalls => CarrierWriteHook.CallsObserved;

        /// <summary>Carrier writes by other writers observed on owned units.</summary>
        public static int ForeignWritesObserved => Controller?.ForeignWritesObserved ?? 0;

        /// <summary>Whether the attack reach guard is installed (see ReachGuard).</summary>
        public static bool ReachGuardReady => ReachGuard.Ready;

        /// <summary>The reach guard's installation or removal outcome.</summary>
        public static string ReachGuardStatus => ReachGuard.Status;

        /// <summary>Attacks refused for vertical reach since load.</summary>
        public static int AttackRefusals => ReachGuard.Refusals;

        /// <summary>The most recent refused attack: attacker, target and reason.</summary>
        public static string LastAttackRefusal { get; private set; }

        /// <summary>
        /// Why new flight is unavailable, or null: the carrier's setter hook must be ready (without it a foreign write of
        /// exactly the carrier's value could not be attributed), and so must the reach guard (without it an attack that
        /// height keeps out of reach would walk underneath instead of being refused).
        /// </summary>
        internal static string Unavailability() =>
            !FlightPersistence.Ready ? "flight is unavailable because the save safety hooks could not start"
            : !CarrierWriteHook.Ready ? "flight is unavailable: carrier writes cannot be attributed (" + CarrierWriteHook.Status + ")"
            : !FloorGuard.Ready ? "flight is unavailable: the supporting floor cannot be checked (" + FloorGuard.Status + ")"
            : !ReachGuard.Ready ? "flight is unavailable: attack reach cannot be enforced (" + ReachGuard.Status + ")"
            : !GroundHazardGuard.Ready ? "flight is unavailable: ground hazards cannot be told apart (" + GroundHazardGuard.Status + ")"
            : null;

        /// <summary>
        /// Whether the recognized flight sources (the installed Wings buffs, see FlightSources) were resolved against the
        /// loaded blueprint library; each source is recognized or not on its own (see FlightSourcesStatus). Resolved on
        /// every read, once the library is loaded.
        /// </summary>
        public static bool FlightSourcesReady
        {
            get
            {
                try { return FlightSourceRegistry.Resolve(); }
                catch (Exception exception) { Main.Log("Flight source resolution failed: " + exception.Message); return false; } // read-only: no fault release
            }
        }

        public static string FlightSourcesStatus => FlightSourceRegistry.Status;

        /// <summary>
        /// Why the unit has or lacks a flight source, in one line: each Wings buff on it with its identity verdict, or that
        /// it has none (and its Wings toggle's state). Read-only; also logged once per distinct answer when a takeoff is
        /// refused for want of a source.
        /// </summary>
        public static string SourceDiagnosis(UnitEntityData unit)
        {
            try { FlightSourceRegistry.Resolve(); }
            catch (Exception exception) { return "flight sources could not be resolved: " + exception.Message; }
            return FlightSourceRegistry.Diagnose(unit);
        }

        // The diagnoses already logged, per unit (each distinct answer once per session; at most 8 kept per unit).
        private static readonly Dictionary<string, HashSet<string>> loggedDiagnoses = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>After a refusal for want of a source, logs the unit's diagnosis unless that answer was already logged for it.</summary>
        private static void LogNoSource(UnitEntityData unit, string refusal)
        {
            if (unit == null || refusal != FlightControls.NoSource) return;
            try
            {
                // The registry was resolved by the refused command's own source lookup: the per-unit diagnosis only.
                string diagnosis = FlightSourceRegistry.Diagnose(unit);
                if (!loggedDiagnoses.TryGetValue(unit.UniqueId, out HashSet<string> logged)) loggedDiagnoses[unit.UniqueId] = logged = new HashSet<string>(StringComparer.Ordinal);
                if (logged.Contains(diagnosis) || logged.Count >= 8) return;
                logged.Add(diagnosis);
                Main.Log(unit.CharacterName + ": no flight source: " + diagnosis);
            }
            catch (Exception exception)
            {
                Main.Log("Flight source diagnosis failed: " + exception.Message);
            }
        }

        /// <summary>The last resolution, one line per recognized source: "guid|name|signatures(;)|verdict".</summary>
        public static string[] FlightSourcesReport() => FlightSourceRegistry.Report;

        /// <summary>Each recognized source's declared toggle, as "buffGuid|abilityGuid" (empty ability: no associated toggle).</summary>
        public static string[] FlightSourceToggles() =>
            System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(FlightSources.Supported, s => s.BuffGuid + "|" + (s.AbilityGuid ?? "")));

        /// <summary>The unit's active, unsuppressed recognized flight source buff (its blueprint name), or null.</summary>
        /// <remarks>A read-only query: it never throws and never takes the fault-release path (failures are skipped per candidate).</remarks>
        public static string ActiveFlightSource(UnitEntityData unit) => FlightSourceRegistry.ActiveSource(unit)?.Blueprint.name;

        /// <summary>
        /// The active-source lookup with its outcome: the source buff's name, "none" when the lookup completed and found
        /// none, or "lookup failed" when reading any candidate threw (absence and failure are told apart).
        /// </summary>
        public static string ActiveFlightSourceObservation(UnitEntityData unit)
        {
            if (unit == null) return "lookup failed";
            if (!FlightSourcesReady) return "lookup failed"; // without a completed resolution nothing was searched
            int failuresBefore = FlightSourceRegistry.CandidateFailures;
            string name = FlightSourceRegistry.ActiveSource(unit)?.Blueprint.name;
            // A source found is the answer even if another candidate could not be read (takeoff uses it); a failure is only
            // reported when nothing was found.
            if (name != null) return name;
            return FlightSourceRegistry.CandidateFailures != failuresBefore ? "lookup failed" : "none";
        }

        /// <summary>The Fly spell's state at library load (Sprint 13): Call of the Wild's Fly verdict and Flight's own registration.</summary>
        public static string FlySpellStatus => FlySpell.Status;

        /// <summary>Flight's own Fly registration: Off, Listed, RegisteredUnlisted or Refused.</summary>
        public static string FlySpellRegistration => FlySpell.Registration.ToString();

        public static bool CallOfTheWildFlyVerified => FlySpell.CallOfTheWildVerified;

        /// <summary>The lists Flight's own Fly joined, and those it could not join with the reason.</summary>
        public static string[] FlySpellListed => (string[])FlySpell.Listed.Clone();

        public static string[] FlySpellUnlisted => (string[])FlySpell.Unlisted.Clone();

        /// <summary>The recognized Fly ability's GUID on this stack (Call of the Wild's when verified, else Flight's own when registered), or null.</summary>
        public static string FlySpellAbilityGuid =>
            FlySpell.CallOfTheWildVerified ? SpellSources.CallOfTheWildFly.AbilityGuid
            : FlySpell.Ability != null ? SpellSources.FlightFly.AbilityGuid : null;

        /// <summary>
        /// For the native lab only, before the blueprint library loads: registers Flight's own Fly for this run. Accepted only
        /// in a process the lab launched in its isolated copy (FlySpell.RequestFromLab); returns null when accepted, else why not.
        /// </summary>
        public static string RequestFlySpellForLab() => FlySpell.RequestFromLab();

        /// <summary>Only the isolated shared-cast experiment can request the unqualified definitions.</summary>
        public static string RequestMassFlyForLab() => FlySpell.RequestMassFromLab();
        public static string MassFlyStatus => FlySpell.MassStatus;
        public static string MassFlyGuid => (FlySpell.MassProvider ?? FlySpell.MassAbility)?.AssetGuid;
        /// <summary>Sprint 25 (G1): Overland Flight's resolution and the stack's one Overland Flight (the lab); a flyer's spell speed.</summary>
        public static string OverlandFlightStatus => FlySpell.OverlandStatus;
        public static string OverlandFlightGuid => (FlySpell.OverlandProvider ?? FlySpell.OverlandAbility)?.AssetGuid;
        public static float? FlySpellSpeedOf(UnitEntityData unit) => FlySpellSpeed(unit);

        /// <summary>The native lab inventory's request to read the library without Flight's spell (Sprint 14); null when accepted.</summary>
        public static string SuppressFlySpellForLab() => FlySpell.SuppressFromLab();

        /// <summary>The player's spell-flight option (Sprint 14, experimental, off by default).</summary>
        public static bool SpellFlightOption => Main.Settings.SpellFlight;
        public static bool? SpellOptionInFile => Main.SpellOptionInFile();

        /// <summary>Changes the spell-flight option as the mod manager's toggle does; returns the refusal, or null.</summary>
        public static string SetSpellFlightOption(bool on) => Main.SetSpellFlightOption(on);

        /// <summary>Whether Flight's own Fly is on its lists now (Sprint 14).</summary>
        public static bool FlySpellOffered => FlySpell.Resolution.Offered;

        /// <summary>The lists Flight's own Fly joins when offered, and the candidates it does not join ("name: reason").</summary>
        public static string[] FlySpellOfferLists => (string[])FlySpell.Resolution.Lists.Clone();

        /// <summary>Who uses each list Flight's own Fly joins ("list: spellbook, feature (special list)").</summary>
        public static string[] FlySpellListOwners => (string[])FlySpell.Resolution.Owners.Clone();

        /// <summary>
        /// Why a flight option cannot be changed now: anyone airborne or still being released, or a flight order or takeoff
        /// under way. Null when it can.
        /// </summary>
        internal static string FlightChangeRefusal(string option)
        {
            if ((Controller?.OwnedCount ?? 0) > 0 || (Controller?.PendingReleaseCount ?? 0) > 0) return "land everyone first: " + option + " can be changed only with everyone on the ground";
            if (FlightAim.LegCount > 0 || FlightAim.CommitPending || WingsActionBar.AnyTakeoffPending) return "wait for the flight order to finish: " + option + " cannot be changed during one";
            return null;
        }

        /// <summary>Flight's Fly spell hooks installed now: "library", "localization", both or "" (tests).</summary>
        public static string FlySpellHooks => FlySpell.HooksInstalled;

        /// <summary>Whether the current text pack holds Flight's Fly text (tests: untouched unless Flight's own Fly is registered).</summary>
        public static bool FlySpellTextPresent => Kingmaker.Localization.LocalizationManager.CurrentPack?.Strings?.ContainsKey("KingmakerFlight.Fly.Name") ?? false;

        /// <summary>The existing Fly verdict: Absent, Verified or Incompatible, and why not verified.</summary>
        public static string ExistingFly => FlySpell.Existing + (FlySpell.ExistingProblem == null ? "" : ": " + FlySpell.ExistingProblem);

        /// <summary>The existing Fly's timing and duration-rank facts as the product read them (null when there is none).</summary>
        public static string ExistingFlyFacts => FlySpell.ExistingFacts;

        /// <summary>
        /// The recognized Fly effects on the unit, one line each:
        /// "owner|buffName|caster uniqueId|caster level|seconds left|active|suppressed|fromSpell|dispellable|instance".
        /// The instance is the buff's identity in this session (a reference hash), to tell two casts apart.
        /// </summary>
        public static string[] FlyEffects(UnitEntityData unit) =>
            FlySpell.EffectsOn(unit).Select(e =>
                e.Source.Owner + "|" + e.Buff.Blueprint.name + "|" + (e.Caster?.UniqueId ?? "") + "|" + e.CasterLevel + "|"
                + e.TimeLeft.TotalSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "|" + e.Active + "|" + e.Suppressed + "|"
                + e.FromSpell + "|" + e.Dispellable + "|" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(e.Buff)).ToArray();

        /// <summary>
        /// The recipient's Fly command as the game's own bar asks for it (UnitUISettings.GetSlot at the command's slot):
        /// "index|title|hint|lit", or null when the bar shows no Fly command for the unit (Sprint 13, tests).
        /// </summary>
        public static string FlyCommandShown(UnitEntityData unit)
        {
            int index = FlyActionBar.IndexFor(unit);
            if (index < 0) return null;
            var slot = unit.UISettings.GetSlot(index, unit) as FlyCommandSlot;
            return slot == null ? null : index + "|" + slot.GetTitle() + "|" + slot.GetDescription() + "|" + slot.IsActive();
        }

        /// <summary>Clicks the unit's Fly command through the slot's own click (no pointer gesture); returns the outcome line, or null when none is shown.</summary>
        public static string ClickFlyCommand(UnitEntityData unit)
        {
            int index = FlyActionBar.IndexFor(unit);
            var slot = index < 0 ? null : unit.UISettings.GetSlot(index, unit) as FlyCommandSlot;
            if (slot == null) return null;
            slot.OnClick();
            return FlyActionBar.LastClick;
        }

        /// <summary>Tries to store the unit's Fly command in a bar slot, as a drag would; returns what the slot holds afterwards (the type name).</summary>
        public static string StoreFlyCommandForTest(UnitEntityData unit, int index)
        {
            FlyCommandSlot slot = FlyActionBar.CommandFor(unit);
            if (slot == null) return null;
            unit.UISettings.SetSlot(slot, index);
            return unit.UISettings.Slots[index]?.GetType().Name;
        }

        public static int FlyCommandStoresRefused => FlyActionBar.StoresRefused;

        /// <summary>The aimed order legs still pending (tests).</summary>
        public static int AimLegCount => FlightAim.LegCount;

        /// <summary>Sprint 16: Flight's combat log entries since load (written, delivered to the game's log view) and the latest ones.</summary>
        public static int CombatLogWritten => FlightCombatLog.Written;

        public static int CombatLogDelivered => FlightCombatLog.Delivered;

        public static string[] CombatLogRecent => FlightCombatLog.Recent;

        public static string[] CombatLogRecentTooltips => FlightCombatLog.RecentTooltips;

        /// <summary>Sprint 16: the last passage decision, its sampled headroom and where the last route sweep refused (diagnostics).</summary>
        public static string PassageDecision => FlightAim.LastPassage + (FlightAim.LastPassageNote == null ? "" : "; " + FlightAim.LastPassageNote);

        public static string[] PassageCaps => FloorProbe.LastCaps.ToArray();

        public static string RouteRefusalAt => FloorProbe.LastRefusal;
        public static int RecheckRefusals => FlightAim.RecheckRefusals;
        public static int ClicksHeldForSearch => FlightAim.ClicksHeldForSearch;
        public static string LastRecovery => FlightAim.LastRecovery;
        public static int AiCommandsKeptPreview => FlightAim.AiCommandsKeptPreview;
        public static string LastCommitted => FlightAim.LastCommitted;
        public static string LabRouteCost(UnitEntityData unit) => FlightAim.LabRouteCost(unit);
        public static int AimLastAllowedFrame => FlightAim.LastAllowedFrame;
        public static float AimLastAllowedTarget => FlightAim.LastAllowedTarget;
        public static int AimAllowedSinceFrame => FlightAim.AllowedSinceFrame;
        public static float AimAllowedSinceTarget => FlightAim.AllowedSinceTarget;
        public static float AimAllowedSinceTime => FlightAim.AllowedSinceTime;
        public static string MovingOwnerWhy => FlightAim.MovingOwnerWhy();

        /// <summary>The latest exploration-walk ticks with their continuity readings (Sprint 18, B; diagnostics and the lab).</summary>
        public static string[] WalkTickLog => FlightAim.WalkTicks.ToArray();

        /// <summary>Switches the walk-tick trace on or off (diagnostics; off by default, never set by the product itself).</summary>
        public static bool WalkTickTrace
        {
            get => FlightAim.TraceWalkTicks;
            set => FlightAim.TraceWalkTicks = value;
        }

        /// <summary>A unit's real-time round and lockout now, "elapsed|start|now|locked" (Codex R3, R1-F5; the lab).</summary>
        public static string PilotRoundOf(UnitEntityData unit) => FlightPilot.RoundOf(unit);

        /// <summary>The latest Confirm Flight's own pad poll consumed, and how many (Codex R3, R1-F6; the lab).</summary>
        public static string LastPadConfirm => FlightAim.LastPadConfirm;

        public static int PadConfirms => FlightAim.PadConfirms;

        /// <summary>The handoff's ordered events (Codex R2, R1-F11; diagnostics and the lab).</summary>
        public static string[] HandoffEventLog => FlightAim.HandoffEvents.ToArray();

        /// <summary>Switches the handoff event trace on or off and clears it (diagnostics; off by default, never set by the product).</summary>
        public static bool HandoffTrace
        {
            get => FlightAim.TraceHandoff;
            set
            {
                FlightAim.TraceHandoff = value;
                FlightAim.HandoffEvents.Clear();
            }
        }

        /// <summary>Whether a redirect's review holds the aimed flyer's moving order now (the lab).</summary>
        public static bool AimHoldingForReview => FlightAim.HoldingForReview;

        /// <summary>Stopping steps of interrupted walks that height changes followed (Sprint 18, A; the lab).</summary>
        public static int StoppingStepsFollowed => FlightAim.StoppingStepsFollowed;

        /// <summary>Native walks whose agent was stopped as a Flight order replaced them in turn-based combat (Sprint 18; the lab).</summary>
        public static int NativeWalksStoppedAtHandoff => FlightAim.NativeWalksStoppedAtHandoff;

        /// <summary>The latest lockouts a completed round cleared, with the round's cause (Sprint 18, A; the lab).</summary>
        public static string[] PilotLockoutClears => FlightPilot.LockoutClears.ToArray();
        public static string MouseGates => FlightAim.MouseGates();
        public static int QuoteCount => FlightAim.QuoteCount;
        public static double QuoteMilliseconds => FlightAim.QuoteTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        public static string LastRecheckRefusal => FlightAim.LastRecheckRefusal;
        public static int LastSweepStations => FloorProbe.LastSweepStations;
        public static int LastSweepFine => FloorProbe.LastSweepFine;

        /// <summary>Sprint 16: descents an exit started, and exits held for them.</summary>
        public static int ExitDescents => FlightAim.ExitDescents;

        public static int ExitsHeld => FlightAim.ExitsHeld;

        public static int ExitLandings => FlightAim.ExitLandings;

        public static int ExitChecks => FlightAim.ExitChecks;

        /// <summary>Sprint 16: orders that landed before a passage and walked through (completed, dropped) and the latest stage.</summary>
        public static int LandWalksCompleted => FlightAim.LandWalksCompleted;

        public static int LandWalksDropped => FlightAim.LandWalksDropped;

        public static string LandWalkStage => FlightAim.LandWalkStage;

        public static int CoursesCompleted => FlightAim.CoursesCompleted;

        public static int CoursesDropped => FlightAim.CoursesDropped;

        public static string CourseStepNow => FlightAim.CourseStepNow;

        public static string LastNotReplaceable => FlightAim.LastNotReplaceable;

        public static string LastGroundClick => FlightAim.LastGroundClick;

        /// <summary>Errors inside Flight's ground-click patches since load, after which the game's click ran unchanged (the lab).</summary>
        public static int GroundClickErrors => FlightAim.GroundClickErrors;

        /// <summary>The latest such error (the lab).</summary>
        public static string LastGroundClickError => FlightAim.LastGroundClickError;

        public static string LastWalkResult => FlightAim.LastWalkResult;

        /// <summary>Real-time orders paced to their price since load, and the latest pace (Pro review R24, the lab).</summary>
        public static int RealTimePaced => FlightAim.RealTimePaced;

        public static string LastPace => FlightAim.LastPace;

        public static int NativePassageDescents => FlightAim.NativePassageDescents;

        public static int NativePassageLandings => FlightAim.NativePassageLandings;

        public static string LastNativePassage => FlightAim.LastNativePassage;
        /// <summary>Sprint 21 (C3): predicated interruptions that matched nothing and would not stop a player's move (the lab).</summary>
        public static int EmptyInterruptsIgnored => FlightAim.EmptyInterruptsIgnored;
        public static string LastEmptyInterrupt => FlightAim.LastEmptyInterrupt;
        /// <summary>Sprint 23 (E1): the damage-free fall observer's rows, its count of damage events dealt to flyers, and falls.</summary>
        public static string[] FallObservations => FallObserver.Rows;
        public static int FallDamageToFlyers => FallObserver.DamageToFlyers;
        public static int FallsObserved => FallObserver.Falls;
        /// <summary>Sprint 23 (E2): falls begun, applied once, cancelled; the last outcome; and the Falling option for the lab.</summary>
        public static int[] FallCounts => new[] { Falls.Begun, Falls.Applied, Falls.Cancelled };
        public static string LastFall => Falls.Last;
        public static string SetFallingOption(bool on) => Falls.SetLabSwitch(on);
        public static bool FallingOption => Falls.Enabled;
        /// <summary>Sprint 22 (the lab): the formation slot a unit's order holds, or null.</summary>
        public static Vector3? LegSlotOf(UnitEntityData unit) => FlightAim.LegSlotOf(unit);
        /// <summary>Codex R1-F3 (S21): interruptions handled, and empty predicated ones ignored, for one character with Flight work.</summary>
        public static int InterruptsSeen(UnitEntityData unit) => FlightAim.InterruptsSeen(unit?.UniqueId);
        public static int EmptyInterruptsFor(UnitEntityData unit) => FlightAim.EmptyInterruptsFor(unit?.UniqueId);
        public static string HeldPassagesNow => FlightAim.HeldPassagesNow;

        /// <summary>How the latest height change that did not arrive ended, and what stopped it (the lab).</summary>
        public static string LastVerticalEnd => FlightAim.LastVerticalEnd;

        /// <summary>How the latest flight legs ended, with their callers (the lab).</summary>
        public static string[] LegEnds => FlightAim.LegEnds.ToArray();

        /// <summary>The latest command runs and interruptions on airborne flyers, with their callers (the lab).</summary>
        public static string[] CommandEvents => FlightAim.CommandEvents.ToArray();

        /// <summary>Turn movement seconds Flight itself has debited since load (the game's own moves and actions excluded).</summary>
        public static float FlightSpentSeconds => TurnBudget.SpentSecondsTotal;

        /// <summary>Stale turn-based paths cleared before an airborne flyer's approach (Pro review R2, owner item 4).</summary>
        public static int StaleApproachPathsCleared => ReachGuard.StalePathsCleared;

        /// <summary>Point teleports observed since load and the latest (Pro review R15).</summary>
        public static int TeleportsSeen => PointTeleports.Seen;

        public static string LastTeleport => PointTeleports.Last;

        /// <summary>Sprint 16: real-time pilot rounds judged since load.</summary>
        public static int PilotRealTimeRounds => FlightPilot.RealTimeRounds;

        /// <summary>Sprint 16: the committed order's game indicator (pieces, shown, x, y, z, alpha), or null.</summary>
        public static float[] OrderCloverLive => FlightAim.OrderCloverLive;

        public static string[] OrderCloverDescribe => FlightAim.OrderCloverDescribe;

        /// <summary>The Fly command's last click, as "name|decision|text" (tests; however it was dispatched).</summary>
        public static string FlyCommandLastClick => FlyActionBar.LastClick;

        /// <summary>Drops refused onto the command drawn over a full bar's last slot (Codex R1-F5).</summary>
        public static int FlyCommandDropsRefused => FlyActionBar.DropsRefused;

        /// <summary>The place the command shows in and whether it is drawn over a full bar's last slot (-1: none).</summary>
        public static int FlyCommandPlace(UnitEntityData unit, out bool overlay) => FlyActionBar.IndexFor(unit, out overlay);

        /// <summary>Panel confirmations refused because the plan's terms changed since it was shown (Codex R1-F3).</summary>
        public static int PanelStaleTermConfirmations => FlightPanel.StaleTermConfirmations;

        /// <summary>Whether spell flight is admitted in this process (Codex R1-F6: an accepted lab request).</summary>
        public static bool FlySpellFlightAdmitted => FlySpell.FlightAdmitted;

        /// <summary>The terms an order would be shown on now (speed, source, flight, turn: Codex R1-F3).</summary>
        public static string OrderTermsOf(UnitEntityData unit) => OrderTerms(unit);

        /// <summary>The speed a flight's movement is charged at now (Codex R1-F1).</summary>
        public static float FlightSpeedOf(UnitEntityData unit) => FlightSpeedMps(unit);

        /// <summary>The last Fly descent: "name|cause|from h|outcome|game seconds s|frames n|expected s" (Sprint 13 stage C, tests).</summary>
        public static string FlyDescentLast => FlyDescent.Last;

        public static bool FlyDescending(UnitEntityData unit) => FlyDescent.Descending(unit);

        /// <summary>Descents begun beside a compulsory move that was left running (Sprint 13 stage C, Codex R9-F1; tests).</summary>
        public static int FlyDescentCompulsoryMovesKept => FlyDescent.CompulsoryMovesKept;

        /// <summary>Removals of a flight's own Fly effect seen: [expired, dispelled, other].</summary>
        public static int[] FlyEndsSeen => new[] { FlyDescent.Expiries, FlyDescent.Dispels, FlyDescent.OtherEnds };

        /// <summary>Whether the flight's bound source is a Fly spell effect (Sprint 13).</summary>
        public static bool FlyingOnSpell(UnitEntityData unit)
        {
            string token = SourcedFlightOf(unit);
            return token != null && FlySpell.SourceOf(FlightSourceRegistry.BuffFor(token)) != null;
        }

        /// <summary>The Fly profile's check modifier as composed now (itemized), or null when the unit has no Fly profile.</summary>
        public static string FlyCheckModifier(UnitEntityData unit)
        {
            ManeuverProfile profile = ProfileOf(unit);
            return profile?.Spell == null ? null : FlyModifier.Compose(FlyReadings.Read(unit), profile).Describe();
        }

        /// <summary>Whether the unit's active flight source is a Fly effect (Sprint 13 stage B: the effect is a flight source).</summary>
        public static bool FlyEffectIsFlightSource(UnitEntityData unit)
        {
            var source = FlightSourceRegistry.ActiveSource(unit);
            return source != null && FlySpell.SourceOf(source) != null;
        }

        /// <summary>Whether the ground-hazard guard is installed (see GroundHazardGuard).</summary>
        public static bool GroundHazardGuardReady => GroundHazardGuard.Ready;

        public static string GroundHazardGuardStatus => GroundHazardGuard.Status;

        /// <summary>Area-membership answers the guard turned from inside to outside for an airborne unit.</summary>
        public static int GroundHazardExclusions => GroundHazardGuard.Exclusions;
        /// <summary>Sprint 26 (H3): the Glitterdust spread guard's state and its exclusions (cast and aiming highlight).</summary>
        public static bool SpreadGuardReady => SpreadGuard.Ready;
        public static string SpreadGuardStatus => SpreadGuard.Status;
        public static int[] SpreadExclusions => new[] { SpreadGuard.Exclusions, SpreadGuard.PreviewExclusions };

        /// <summary>The ground-hazard area blueprints the guard names.</summary>
        public static string[] GroundHazardGuids => System.Linq.Enumerable.ToArray(GroundHazards.Guids);

        /// <summary>Whether the unit's flight still has a placement to complete (its height not yet settled).</summary>
        internal static bool PlacementPending(UnitEntityData unit) => unit != null && (Controller?.Find(unit.UniqueId)?.PlacementPending ?? false);

        /// <summary>Whether the unit's landing has begun and not yet completed.</summary>
        internal static bool LandingPending(UnitEntityData unit) => unit != null &&
            (FlightAim.Landing(unit) || (Controller?.Find(unit.UniqueId)?.Releasing.HasValue ?? false));

        /// <summary>Whether the action bar's Wings icon is Flight's (its slot patches installed).</summary>
        public static bool WingsActionReady => WingsActionBar.Ready;

        public static string WingsActionStatus => WingsActionBar.Status;

        /// <summary>Wings icon clicks Flight handled since load, and the last one ("unit|decision|outcome").</summary>
        public static int WingsClicksHandled => WingsActionBar.ClicksHandled;

        public static string WingsLastClick => WingsActionBar.LastClick;

        /// <summary>Wings clicks refused because the selection changed while the press was held.</summary>
        public static int WingsHeldSelectionRefusals => WingsActionBar.HeldSelectionRefusals;

        /// <summary>Wings clicks refused because the order, height or cost changed while the press was held.</summary>
        public static int WingsHeldChangeRefusals => WingsActionBar.HeldChangeRefusals;

        /// <summary>The hint the unit's Wings icon shows for its next click (null without a recognized Wings toggle).</summary>
        public static string WingsHint(UnitEntityData unit) => WingsActionBar.Hint(unit, WingsToggle(unit));

        /// <summary>The hint shown for the Wings icon under the pointer now, or null.</summary>
        public static string WingsHoverHint => WingsActionBar.HoverHint;

        /// <summary>The hint the last drawn frame showed for the hovered Wings icon (what the player saw).</summary>
        public static string WingsLastDrawnHint => WingsActionBar.LastDrawnHint;

        public static int WingsLastDrawnFrame => WingsActionBar.LastDrawnFrame;

        /// <summary>Whether a takeoff for the unit is waiting for Wings the icon turned on.</summary>
        public static bool WingsTakeoffPending(UnitEntityData unit) => WingsActionBar.TakeoffPending(unit);

        private static Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility WingsToggle(UnitEntityData unit) =>
            unit == null ? null : System.Linq.Enumerable.FirstOrDefault(unit.Descriptor.ActivatableAbilities.Enumerable, a => WingsActionBar.SourceOf(a) != null);

        /// <summary>Whether the mouse aim is installed (the pointer hold while aiming).</summary>
        public static bool AimReady => FlightAim.Ready;

        public static string AimStatus => FlightAim.Status;

        /// <summary>
        /// Native tests: the mouse gesture's input for the next frame, injected instead of the game's input (labelled; the
        /// frames read each way are counted).
        /// </summary>
        public static void AimInject(bool modifierHeld, float pointerX, float pointerY, bool confirmPressed, bool confirmHeld, bool cancelPressed, bool overUi, float[] ground) =>
            FlightAim.Inject(new FlightAim.AimInput
            {
                ModifierHeld = modifierHeld, Pointer = new Vector2(pointerX, pointerY), ConfirmPressed = confirmPressed, ConfirmHeld = confirmHeld,
                CancelPressed = cancelPressed, OverUi = overUi, Ground = ground == null ? (Vector3?)null : new Vector3(ground[0], ground[1], ground[2]),
            });

        public static bool DestinationControlsEnabled => FlightAim.DestinationMode;

        public static void SetDestinationControls(bool enabled) => Main.SetDestinationControls(enabled);

        /// <summary>Inject one labeled mouse/keyboard input sample. A null point is a non-movement target. An empty array resolves the screen sample through the native hit test.</summary>
        public static void DestinationInject(float x, float y, float[] ground, int wheel, int pages, bool ctrl, bool shift,
            bool ui, bool focused, bool click, bool mouseHeld, bool enter, bool enterHeld, bool escape, bool escapeHeld, bool otherClick)
        {
            FlightAim.Inject(new FlightAim.AimInput
            {
                Pointer = new Vector2(x, y),
                Ground = ground == null ? (Vector3?)null : ground.Length == 0 ? FlightAim.MovementGroundAt(new Vector2(x, y)) : new Vector3(ground[0], ground[1], ground[2]),
                WheelSteps = wheel, PageSteps = pages, PageHeld = pages != 0, ModifierHeld = ctrl, Shift = shift, OverUi = ui, Focused = focused,
                ConfirmPressed = click, ConfirmHeld = mouseHeld, EnterDown = enter, EnterHeld = enterHeld,
                CancelPressed = escape, EscapeHeld = escapeHeld, OtherClick = otherClick,
            });
        }

        public static bool DestinationExplicit => FlightAim.DestinationExplicit;

        public static long DestinationGeneration => FlightAim.Current?.DestinationGeneration ?? 0;

        public static int AimInjectedFrames => FlightAim.InjectedFrames;

        public static int AimGameFrames => FlightAim.GameFrames;

        /// <summary>The preview now: active, target height, route metres (null until the route is known), ground point, sequence, cost, allowed, label.</summary>
        public static bool AimActive => FlightAim.Current != null;

        public static float? AimTarget => FlightAim.PreviewTarget;

        public static float? AimRouteMetres => FlightAim.PreviewRouteMetres;

        public static float[] AimGround => FlightAim.PreviewGround.HasValue ? new[] { FlightAim.PreviewGround.Value.x, FlightAim.PreviewGround.Value.y, FlightAim.PreviewGround.Value.z } : null;

        public static string AimSequenceName => FlightAim.PreviewSequence;

        public static float? AimCostMetres => FlightAim.PreviewCostMetres;

        /// <summary>
        /// The pilot's cost of the previewed order for tests: [route, ascent, descent, turn charges, total, check DC or -1,
        /// bends, first bend's degrees or -1], or null when the pilot does not apply to it.
        /// </summary>
        public static float[] AimPilotParts
        {
            get
            {
                ManeuverCost cost = FlightAim.PreviewPilot;
                if (cost == null) return null;
                return new[]
                {
                    cost.RouteMetres, cost.AscentMetres, cost.DescentMetres, cost.TurnFeeMetres, cost.TotalMetres, cost.CheckDc ?? -1, cost.Bends.Count,
                    cost.Bends.Count > 0 ? cost.Bends[0].Degrees : -1f,
                };
            }
        }

        /// <summary>The pilot's checks since load (tests): rolled, failed, key confirmations, end-of-turn checks, controlled landings.</summary>
        public static int[] PilotCheckCounts => new[] { FlightPilot.ChecksRolled, FlightPilot.ChecksFailed, FlightPilot.Confirmations, FlightPilot.SustainChecks, FlightPilot.ControlledLandings, FlightAim.PilotOrdersFailed };

        /// <summary>Panel plans dropped because the acting turn changed, and the unit of the last one (tests).</summary>
        public static int PanelPlansDroppedAtTurn => FlightPanel.PlansDroppedAtTurn;

        public static string PanelLastPlanDroppedFor => FlightPanel.LastPlanDroppedFor;

        /// <summary>The game's own move orders stopped under the pilot, since load (tests).</summary>
        public static int PilotNativeMovesStopped => FlightPilot.NativeMovesStopped;

        /// <summary>The pilot's other counts (tests): [native moves refused before starting, five-foot steps let through, stale confirmations refused, turn records rebound].</summary>
        public static int[] PilotGuardCounts => new[] { FlightPilot.NativeMovesRefused, FlightPilot.FiveFootStepsAllowed, FlightPilot.StaleConfirmations, FlightTravel.TurnsRebound };

        /// <summary>The bend history of the acting flyer's turn (tests): [signed degrees, paid metres, check covered or -1, metres since], or null.</summary>
        public static float[] TravelPriorOf(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel?.Prior == null) return null;
            return new[] { travel.Prior.SignedDegrees, travel.Prior.FeePaidMetres, travel.Prior.DcCovered ?? -1, travel.MetresSincePrior };
        }

        /// <summary>The previewed order's charging points (tests): route point index of each bend entry, or null.</summary>
        public static int[] AimPilotBendVertices => FlightAim.PreviewPilot?.Bends.Select(b => b.Vertex).ToArray();

        /// <summary>The latest check as the player was told it, or null.</summary>
        public static string PilotLastCheck => FlightPilot.LastCheck;

        /// <summary>The flight panel's pilot note for the flyer's turn, or null.</summary>
        public static string PilotTurnNote(UnitEntityData unit) => FlightPilot.TurnNote(unit);

        /// <summary>The flight panel's note for a planned climb to <paramref name="target"/>, or null.</summary>
        public static string PilotClimbNote(UnitEntityData unit, float target) => FlightPilot.ClimbNote(unit, OwnedAltitude(unit), target);

        /// <summary>Turn charges for bends since load, and their metres (tests).</summary>
        public static int BendCharges => FlightAim.BendCharges;

        public static float BendChargedMetres => FlightAim.BendChargedMetres;

        /// <summary>
        /// The acting flyer's flight this turn for tests and the readout: [airborne horizontal metres, one normal move, has
        /// heading (1/0)], or null outside its own turn-based turn.
        /// </summary>
        public static float[] TravelOf(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            return travel == null ? null : new[] { travel.AirborneMetres, travel.NormalMoveMetres ?? -1f, travel.HasHeading ? 1f : 0f };
        }

        /// <summary>The acting flyer's incoming heading this turn (tests): [x, z], or null.</summary>
        public static float[] TravelHeadingOf(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            return travel == null || !travel.HasHeading ? null : new[] { travel.HeadingX, travel.HeadingZ };
        }

        /// <summary>What the flyer's turn would need to stay aloft if it ended now (hover, slow flight, routine), or null.</summary>
        public static string SustainOf(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel == null) return null;
            ManeuverProfile profile = ProfileOf(unit);
            return SustainRules.Name(travel.Sustain(IsHeldAirborne(unit), profile != null && profile.AutomaticHover));
        }

        public static bool AimAllowed => FlightAim.PreviewAllowed;

        public static string AimLabel => FlightAim.PreviewLabel;

        public static bool AimCapturing => FlightAim.Capturing;

        public static bool AimDescentPending => FlightAim.DescentPending;

        /// <summary>Whether a click is waiting for its route to be found again.</summary>
        public static bool AimCommitPending => FlightAim.CommitPending;

        /// <summary>Orders ended because something else was asked of the character, and the last one ("what|by").</summary>
        public static int AimOrdersSuperseded => FlightAim.OrdersSuperseded;

        public static string AimLastSuperseded => FlightAim.LastSuperseded;

        /// <summary>
        /// Calls seen on a command list that stood in a character's place but was not its own (the game's turn-based click
        /// prediction), since load: they end no order (diagnostics for native tests).
        /// </summary>
        public static int AimForeignListCalls => FlightAim.ForeignListCalls;

        /// <summary>Whether a confirmed click's Ctrl press is still held as Flight's (the pointer stays Flight's until Ctrl is released).</summary>
        public static bool AimHeldAfterConfirm => FlightAim.HeldAfterConfirm;

        /// <summary>Route searches the aim has asked the game for since load (every request, first or repeated).</summary>
        public static int AimRouteRequests => FlightAim.RouteRequests;
        public static int AimPreviewRequests => FlightAim.PreviewRequests;

        /// <summary>How the aim's last route search was answered (diagnostics), and the counts by kind since load.</summary>
        public static string AimRouteDelivery => FlightAim.LastRouteDelivery;

        public static string AimRouteDeliveries =>
            "answered=" + FlightAim.RoutesAnswered + " takenAsTheyStood=" + FlightAim.RoutesTakenAsTheyStood + " askedAgain=" + FlightAim.RoutesAskedAgain;

        /// <summary>Frames on which the camera's screen-edge scrolling was set aside for an aim being shaped.</summary>
        public static int AimEdgeScrollsHeld => FlightAim.EdgeScrollsHeld;

        /// <summary>Aimed orders whose click, or whose height change on arrival, was ended by a newer height command.</summary>
        public static int AimHeightSupersessions => FlightAim.HeightSupersessions;

        /// <summary>Where the altitude readout was last drawn (x, y, width, height from the top left) and on which frame.</summary>
        public static float[] ReadoutRect => FlightInput.LastDrawnRect;

        public static int ReadoutFrame => FlightInput.LastDrawnFrame;
        public static int ReadoutJoins => FlightInput.ReadoutJoins;
        public static int ReadoutUnchangedBuilds => FlightInput.ReadoutUnchangedBuilds;

        /// <summary>Two-point segments ordered since load.</summary>
        public static int AimSegmentsIssued => FlightAim.SegmentsIssued;

        /// <summary>Native moves of Flight's stopped because their order ended while they were unfinished.</summary>
        public static int AimMovesStoppedWithTheirOrder => FlightAim.MovesStoppedWithTheirOrder;

        /// <summary>The gesture's accumulated vertical motion (pixels), and where the label was last drawn and when.</summary>
        public static float? AimOffset => FlightAim.PreviewOffset;

        public static float[] AimLabelRect => FlightAim.LastLabelRect;

        public static int AimLabelFrame => FlightAim.LastLabelFrame;

        public static string AimLegState => FlightAim.LegState;

        public static string AimRouteState => FlightAim.RouteState;

        public static string AimLastMoveState => FlightAim.LastMoveState;

        public static string AimLastOrder => FlightAim.LastOrder;

        public static int AimOrdersCommitted => FlightAim.OrdersCommitted;
        public static int FormationSubmissions => FlightAim.FormationSubmissions;

        public static int AimOrdersRefused => FlightAim.OrdersRefused;

        /// <summary>Pointer ticks the gesture held back (the game's world clicks did not run on those frames).</summary>
        public static int AimPointerTicksHeld => FlightAim.PointerTicksHeld;

        /// <summary>Whether the game's pointer tick was held back on that frame (one of the last 32 held frames).</summary>
        public static bool AimPointerHeldOnFrame(int frame) => FlightAim.PointerHeldOnFrame(frame);

        /// <summary>Whether the preview's lines are drawn now.</summary>
        public static bool AimPreviewDrawn => FlightAim.PreviewDrawn;

        /// <summary>
        /// The preview as it is drawn (Sprint 06): the points of the route line on screen (0 out of combat, where the route
        /// is found and flown but not drawn), the footprint's centre, the aerial endpoint, and whether it is drawn refused.
        /// </summary>
        public static int AimRouteLinePoints => FlightAim.PreviewRouteLinePoints;

        public static float[] AimFootprint => Triple(FlightAim.PreviewFootprint);

        public static float[] AimEndpoint => Triple(FlightAim.PreviewEndpoint);

        public static bool AimDrawnRefused => FlightAim.PreviewDrawnRefused;

        /// <summary>The last combined order's trajectory (Sprint 08): progress, fraction, altitudes, worst error, correction.</summary>
        public static string AimGlideState => FlightAim.GlideState;

        /// <summary>The last combined order's final height correction on arrival and its worst trajectory error (metres).</summary>
        public static float? AimLastGlideFinalCorrection => FlightAim.LastGlideFinalCorrection;

        public static float? AimLastGlideWorstError => FlightAim.LastGlideWorstError;

        /// <summary>Combined orders whose height following a newer height command ended, since load.</summary>
        public static int AimGlidesSuperseded => FlightAim.GlidesSuperseded;

        /// <summary>A continuous order's account in turn-based combat (Sprint 08): base, route, extra, walked, charged, residual.</summary>
        public static string AimGlideChargeState => FlightAim.GlideChargeState;

        /// <summary>Extra charged by continuous orders as it was earned since load (metres), and the last order's residual.</summary>
        public static float AimGlideChargedMetres => FlightAim.GlideChargedMetres;

        public static float? AimLastGlideResidual => FlightAim.LastGlideResidual;

        /// <summary>What the aim's preview is drawn as now: "allowed", "neutral" or "refused" (null when not drawn; Sprint 08).</summary>
        public static string AimDrawnState => FlightAim.PreviewDrawnState;

        /// <summary>The aim's recent trace lines (frame, actor, target, route request, event), oldest first.</summary>
        public static string[] AimTrace => FlightAim.Trace;

        /// <summary>The committed order's confirmation marker: its aerial endpoint and footprint while shown (else null), how many were shown, and why the last was removed.</summary>
        public static float[] AimOrderMarker => Triple(FlightAim.OrderMarkerEndpoint);

        public static float[] AimOrderMarkerFootprint => Triple(FlightAim.OrderMarkerFootprint);

        public static int AimOrderMarkersShown => FlightAim.OrderMarkersShown;

        /// <summary>Formation slot markers, the formation preview's markers and slot clovers shown now (Sprint 18, Codex R2; the lab).</summary>
        public static int FormationMarkersShown => FlightAim.FormationMarkersShown;

        public static string AimLastOrderMarkerEnd => FlightAim.LastOrderMarkerEnd;

        /// <summary>Whether any preview or confirmation object exists (none after a disable, an unload or an area unload).</summary>
        public static bool AimPreviewObjectsExist => FlightAim.PreviewObjectsExist;

        /// <summary>
        /// The preview's and the confirmation's markers as their line renderers draw them now: five point counts
        /// (footprint, vertical, ring and two reserved zeros), then the footprint's centre, the endpoint ring's
        /// centre and the vertical cue's two ends; null when the marker does not exist. And the route line's drawn points.
        /// </summary>
        public static float[] AimPreviewLive => FlightAim.PreviewLive;

        public static float[] AimPreviewGuide => FlightAim.PreviewGuide;

        public static float[] AimOrderMarkerLive => FlightAim.OrderMarkerLive;

        public static float[] AimRouteLineLive => Flatten(FlightAim.RouteLineLive);

        private static float[] Triple(Vector3? point) => point.HasValue ? new[] { point.Value.x, point.Value.y, point.Value.z } : null;

        /// <summary>The preview's route and the last committed move's route, as x,y,z triples.</summary>
        public static float[] AimPreviewRoute => Flatten(FlightAim.PreviewRoute);

        public static float[] AimLastCommittedRoute => Flatten(FlightAim.LastCommittedRoute);

        public static float[] AimLastSubmittedPath => Flatten(FlightAim.LastSubmittedPath);

        private static float[] Flatten(Vector3[] points) => points == null ? null : System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(points, p => new[] { p.x, p.y, p.z }));

        /// <summary>Whether Flight holds the unit airborne now.</summary>
        internal static bool IsHeldAirborne(UnitEntityData unit) => unit != null && (Controller?.IsAirborne(unit.UniqueId) ?? false);

        /// <summary>
        /// Null on success, otherwise why nothing was changed. Refused while flight is unavailable, and, as for the player
        /// controls, without an active flight source unless the developer override is on; the flight is tied to the exact
        /// source instance it took off on.
        /// </summary>
        public static string TryTakeOff(UnitEntityData unit, float altitude) =>
            // Under the pilot a takeoff follows its rules (no takeoff after a five-foot step): the command path. So does a
            // takeoff on the Fly spell (its overload refusal, its takeoff and climb prices; Codex R1-F1).
            unit != null && (PilotAppliesTo(unit, FlightInput.CurrentCombatMode()) || Active && FlySpell.SourceOf(FlightSourceRegistry.ActiveSource(unit)) != null)
                ? ExecuteTo(unit, altitude, null).Refusal
                : Guarded(() =>
            {
                if (!Active) return "flight is disabled";
                FlightController controller = Controller;
                // As for the player commands: an unload during the preparation is refused, and a disable during it (from a
                // hook in a lookup below; Codex round 16) refuses the takeoff before anything is written.
                commandsPreparing++;
                try
                {
                    string unavailable = Unavailability();
                    if (unavailable != null) return unavailable;
                    if (unit == null) return "no unit";
                    string source = FlightSourceRegistry.TokenFor(FlightSourceRegistry.ActiveSource(unit));
                    if (source == null && !AllowUnsourcedFlight)
                    {
                        LogNoSource(unit, FlightControls.NoSource);
                        return FlightControls.NoSource;
                    }
                    return CombatMovement.Apply(FlightInput.CurrentCombatMode(), new TurnBudget(), unit.UniqueId, altitude,
                        () => !Active || !ReferenceEquals(controller, Controller) ? "flight was disabled while the takeoff was prepared"
                            : controller.TryTakeOff(new UnitFlightBody(unit), altitude, source), out float _);
                }
                finally
                {
                    commandsPreparing--;
                }
            });

        /// <summary>
        /// The reach guard's question for one attack (see AttackReach): null to let the engine approach, otherwise why it
        /// is refused. Only attacks where Flight holds the attacker or the target airborne can be refused.
        /// </summary>
        internal static string AttackReachRefusal(UnitEntityData executor, UnitEntityData target, float heightDifference, float approachRadius)
        {
            FlightController controller = Controller;
            bool involved = controller != null && (controller.IsAirborne(executor.UniqueId) || controller.IsAirborne(target.UniqueId));
            return AttackReach.Refusal(heightDifference, approachRadius, involved);
        }

        /// <summary>Whether Flight holds either unit airborne (the reach guard's AI scoring correction).</summary>
        internal static bool HoldsAirborne(UnitEntityData first, UnitEntityData second)
        {
            FlightController controller = Controller;
            return controller != null && ((first != null && controller.IsAirborne(first.UniqueId)) || (second != null && controller.IsAirborne(second.UniqueId)));
        }

        /// <summary>AI path scores the reach guard measured with the mechanics distance (a unit Flight holds airborne).</summary>
        public static int AiScoresCorrected => ReachGuard.AiScoresCorrected;

        /// <summary>AI attack options the reach guard scored 0: the height alone keeps the target out of the action's range.</summary>
        public static int AiOptionsExcluded => ReachGuard.AiOptionsExcluded;

        /// <summary>AI options with an airborne participant left unchanged because they are not weapon attacks.</summary>
        public static int AiOtherActionsUnchanged => ReachGuard.AiOtherActionsUnchanged;

        private static readonly LinkedList<string> refusalLog = new LinkedList<string>();

        /// <summary>
        /// Every refused attack since load (most recent 100): "attackerId|targetId|commandId|player|reason", where commandId
        /// identifies the refused command object and player is "1" for a player's own order.
        /// </summary>
        public static string[] AttackRefusalLog
        {
            get
            {
                lock (refusalLog) return new List<string>(refusalLog).ToArray();
            }
        }

        /// <summary>The message the player's display shows now (null when none).</summary>
        public static string PlayerMessage => FlightInput.CurrentMessage;

        /// <summary>Whether the flight panel is shown (diagnostics for native tests).</summary>
        public static bool PanelVisible => FlightPanel.Visible;

        /// <summary>Whether the panel's objects exist in the scene at all, shown or hidden.</summary>
        public static bool PanelBuilt => FlightPanel.Built;

        /// <summary>
        /// The diagnostic flight panel for mouse and keyboard (the mod manager's option; default off). Changing it shows or
        /// hides the panel on the next frame and changes no flight; it is saved only from the mod manager's window.
        /// </summary>
        public static bool DiagnosticPanel
        {
            get => Main.Settings.DiagnosticPanel;
            set => Main.SetDiagnosticPanel(value);
        }

        /// <summary>The flight panel's text and buttons, top to bottom (diagnostics).</summary>
        public static string[] PanelLines => FlightPanel.Lines;

        /// <summary>The unique id of the character the panel shows, or null.</summary>
        public static string PanelUnitId => FlightPanel.Unit?.UniqueId;

        /// <summary>The panel's planned altitude, or null when nothing is planned.</summary>
        public static float? PanelPlannedAltitude => FlightPanel.PlannedAltitude;

        /// <summary>Confirmations under the pilot of a plan not yet on screen as allowed (only shown; nothing carried out).</summary>
        public static int PanelUnseenConfirmations => FlightPanel.UnseenConfirmations;

        /// <summary>
        /// The quote the panel shows for its plan, or null when nothing is planned: planned altitude, metres, cost seconds,
        /// remaining seconds, speed (m/s), charged (1 or 0), allowed (1 or 0).
        /// </summary>
        public static float[] PanelQuote()
        {
            UnitEntityData shown = FlightPanel.Unit;
            float? target = FlightPanel.PlannedAltitude;
            if (shown == null || !target.HasValue) return null;
            FlightQuote quote = Quote(shown, target);
            return new[] { target.Value, quote.Metres, quote.CostSeconds, quote.RemainingSeconds, quote.SpeedMetresPerSecond, quote.Charged ? 1f : 0f, quote.Allowed ? 1f : 0f };
        }

        /// <summary>The panel actions taken so far, oldest first: button, then the message shown.</summary>
        public static string[] PanelActions => FlightPanel.Actions.ToArray();

        /// <summary>
        /// A panel button's screen rectangle in pixels, origin at the bottom left: xMin, yMin, xMax, yMax; null when it is
        /// not shown. Names: higher, lower, confirm, cancel, land.
        /// </summary>
        /// <summary>Whether gamepad flight mode is open.</summary>
        public static bool GamepadModeOpen => GamepadFlightInput.Mode.IsOpen;

        /// <summary>Whether Flight's gamepad layer is on the game's input stack (an unload is refused while it is).</summary>
        public static bool GamepadLayerHeld => GamepadFlightInput.LayerHeld;

        /// <summary>Whether the game is in its gamepad mode with its gamepad input present.</summary>
        public static bool GamepadAvailable => GamepadFlightInput.Available;

        /// <summary>The character the flight panel and the controller's flight mode would be for now, by id (Codex R4; the lab).</summary>
        public static string PanelCandidate => FlightPanel.Candidate?.UniqueId;

        /// <summary>Whether the individual order's clover is shown now (Codex R4; the lab).</summary>
        public static bool OrderCloverShown => FlightAim.OrderCloverShown;

        /// <summary>Gamepad presses handled, oldest first ("source: button -> action").</summary>
        public static string[] GamepadHandled => GamepadFlightInput.Handled.ToArray();

        /// <summary>
        /// Direct API exercise of one gamepad press (test only, reported apart from real or virtual gamepad input): the same
        /// handler the gamepad's presses reach. Buttons: Open, DPadUp, DPadDown, Confirm, Decline, Land. Returns the panel
        /// action taken.
        /// </summary>
        public static string GamepadPress(string button) => GamepadFlightInput.Handle((PadButton)Enum.Parse(typeof(PadButton), button), "api").ToString();

        /// <summary>
        /// Invokes a panel button's own click handler, as a click on it does (test fallback for a window without the
        /// foreground, where no mouse event is posted). False when the button is not shown or not interactable.
        /// </summary>
        public static bool PanelPress(string name) => FlightPanel.Press(name);

        public static float[] PanelButtonRect(string name)
        {
            Rect? rect = FlightPanel.ScreenRect(name);
            return rect.HasValue ? new[] { rect.Value.xMin, rect.Value.yMin, rect.Value.xMax, rect.Value.yMax } : null;
        }

        internal static void ReportAttackRefused(UnitEntityData executor, UnitEntityData target, int commandId, bool playerIssued, string refusal)
        {
            LastAttackRefusal = executor.CharacterName + " -> " + target.CharacterName + ": " + refusal;
            lock (refusalLog)
            {
                refusalLog.AddLast(executor.UniqueId + "|" + target.UniqueId + "|" + commandId + "|" + (playerIssued ? "1" : "0") + "|" + refusal);
                while (refusalLog.Count > 100) refusalLog.RemoveFirst();
            }

            RecordLine("attack refused " + executor.UniqueId + " -> " + target.UniqueId + " (" + refusal + ")");
            if (playerIssued) FlightInput.ShowMessage(executor.CharacterName + ": attack refused, " + refusal + ".");
        }

        /// <summary>
        /// Sprint 19 (A2): a player's attack or ability refused before its approach because the move action could not afford
        /// it (ReachGuard); logged with the attack refusals and told to the player once.
        /// </summary>
        internal static void ReportApproachRefused(UnitEntityData executor, UnitEntityData target, int commandId, string what, string refusal)
        {
            // Codex R2 (R1-F1): kept apart from the attack refusals (vertical reach), whose log, last entry and counter the reach
            // consumers read.
            lock (approachRefusalLog)
            {
                approachRefusalLog.AddLast(executor.UniqueId + "|" + target.UniqueId + "|" + commandId + "|1|" + refusal);
                while (approachRefusalLog.Count > 100) approachRefusalLog.RemoveFirst();
            }

            RecordLine("approach refused " + executor.UniqueId + " -> " + target.UniqueId + " (" + refusal + ")");
            FlightInput.ShowMessage(executor.CharacterName + ": " + what + " was not used: " + refusal + ".");
        }

        private static readonly LinkedList<string> approachRefusalLog = new LinkedList<string>();

        /// <summary>Every approach refused for the move action since load (most recent 100): "attackerId|targetId|commandId|1|reason".</summary>
        public static string[] ApproachRefusalLog
        {
            get
            {
                lock (approachRefusalLog) return approachRefusalLog.ToArray();
            }
        }

        /// <summary>Player approaches refused because the move action could not afford them, since load (the lab).</summary>
        public static int SpentApproachesRefused => ReachGuard.SpentApproachesRefused;

        /// <summary>Of those, approaches stopped on the way as the move action ran out (the lab).</summary>
        public static int SpentApproachesStopped => ReachGuard.SpentApproachesStopped;

        /// <summary>Floor stop notices not repeated because the same one was showing for the same character (the lab).</summary>
        public static int FloorStopNoticesRepeated => FlightAim.FloorStopNoticesRepeated;

        /// <summary>The setter hook's report of a carrier write (any unit, any writer); see FlightController.ObserveCarrierWrite.</summary>
        internal static void ObserveCarrierWrite(UnitEntityData unit, float value)
        {
            FlightController controller = Controller;
            if (controller == null || unit == null || !controller.ObservesWrites) return;
            controller.ObserveCarrierWrite(unit.UniqueId, value);
        }

        /// <summary>The setter's store gate (any unit, any writer); see FlightController.AllowCarrierStore.</summary>
        internal static bool AllowCarrierStore(UnitEntityData unit, float value)
        {
            FlightController controller = Controller;
            if (controller == null || unit == null || !controller.ObservesWrites) return true;
            return controller.AllowCarrierStore(unit.UniqueId, value);
        }

        /// <summary>Stores the setter's body reached (the transpiled gate's calls; any unit, any writer).</summary>
        public static int CarrierStoresGated => CarrierWriteHook.StoresGated;

        /// <summary>Flight's own stores withheld to keep another writer's value.</summary>
        public static int CarrierStoresWithheld => Controller?.CarrierStoresWithheld ?? 0;

        public static string TrySetAltitude(UnitEntityData unit, float altitude) =>
            // Under the pilot an altitude change follows its rules (a climb costs twice the rise and needs its check).
            unit != null && OwnedAltitude(unit).HasValue && PilotAppliesTo(unit, FlightInput.CurrentCombatMode())
                ? ExecuteTo(unit, altitude, OwnedAltitude(unit)).Refusal
                : Guarded(() =>
            {
                // Availability and the unit first (Codex R1-F8), then the height change at the flight source's own rates (the
                // Wings: one metre per metre; the Fly spell: a climb twice its rise, a descent half its drop).
                string refusal = CheckSourcesThen() ?? (!Active || Controller == null ? "flight is disabled" : unit == null ? "no unit" : null)
                    ?? (FlyDescent.Descending(unit) ? MagicalDescent.Refusal : null);
                if (refusal == null)
                {
                    float rise = altitude - (Controller.OwnedAltitude(unit.UniqueId) ?? altitude);
                    FlightRates rates = RatesOf(unit);
                    refusal = CombatMovement.Apply(FlightInput.CurrentCombatMode(), new TurnBudget(), unit.UniqueId, rise > 0f ? rise * rates.AscentFactor : rise * rates.DescentShare,
                        () => Controller.TrySetAltitude(Find(unit), altitude), out float _);
                }
                // Carried out or refused, as for the player's commands (Prepared).
                if (refusal == null && unit != null) FlightAim.HeightInstructed(unit);
                return refusal;
            });

        /// <summary>
        /// The height a combined order's trajectory has reached (Sprint 08): the flight controller's own altitude write, the
        /// carrier and the engine's placement, with its attribution and foreign-write detection. It is not a height command:
        /// it is no newer instruction about height (FlightAim.HeightInstructed is not told), it charges nothing itself (in
        /// turn-based combat the order's movement is settled by its own accounting) and it shows no message. A lost source
        /// is handled first, as for every command; a refusal ends the order's height following.
        /// </summary>
        internal static string FollowTrajectory(UnitEntityData unit, float altitude) => Guarded(() =>
        {
            CheckSources();
            if (!Active || Controller == null) return "flight is disabled";
            if (unit == null || !OwnedAltitude(unit).HasValue) return "the character is not airborne";
            // While the Fly spell's descent runs, it alone writes the height (Codex R1-F2 of stage C).
            if (FlyDescent.Descending(unit)) return MagicalDescent.Refusal;
            TrajectoryWrites++;
            return Controller.TrySetAltitude(Find(unit), altitude);
        });

        /// <summary>The Fly spell's descent's own height write (FlyDescent): below the player's minimum, down to the ground.</summary>
        internal static string DescentWrite(UnitEntityData unit, float altitude) => Guarded(() =>
        {
            CheckSources();
            if (!Active || Controller == null) return "flight is disabled";
            if (unit == null || !OwnedAltitude(unit).HasValue) return "the character is not airborne";
            return Controller.TryDescendTo(Find(unit), altitude);
        });

        /// <summary>The player's moves refused during Fly descents, and spell flights released for a loss of all actions.</summary>
        public static int FlyDescentMovesRefused => FlyDescent.MovesRefused;

        public static int FlyDescentReleasedHelpless => FlyDescent.ReleasedHelpless;

        /// <summary>Altitude writes made by combined orders' trajectories since load (diagnostics).</summary>
        public static int TrajectoryWrites { get; private set; }

        /// <summary>True when the landing completed now; false if the unit was not airborne or the landing is pending.</summary>
        public static bool Land(UnitEntityData unit) => Guarded(() =>
        {
            CheckSources(); // a lost source releases the unit as SourceLost before this landing could be recorded as Landed
            return Controller != null && unit != null && Controller.Land(Find(unit));
        });

        /// <summary>
        /// One player control command for a unit, as the keys issue it (the harness calls <see cref="Command"/> to exercise
        /// the same path without key delivery). Refused while the mod is disabled, and (except landing, which only
        /// restores) while flight is unavailable, as <see cref="TryTakeOff"/> is.
        /// </summary>
        internal static ControlResult Execute(UnitEntityData unit, FlightCommand command)
        {
            // A key command: under the pilot a climb from the air asks for a confirming press before its check.
            FlightPilot.KeyDepth++;
            try
            {
                return Prepared(unit, command.ToString().ToLowerInvariant(), command == FlightCommand.Land, (controls, body, context) => controls.Execute(body, command, context));
            }
            finally
            {
                FlightPilot.KeyDepth--;
            }
        }

        /// <summary>
        /// A failed end-of-turn check's controlled landing (FlightPilot): the flight with this serial is released as
        /// FlyCheckFailed through the ordinary release. 1: started or done; 0: nothing to release; -1: not now (inside one
        /// of Flight's own operations), try again.
        /// </summary>
        internal static int LandAfterFailedCheck(string unitId, long serial)
        {
            if (Controller == null || !Active) return 0;
            if (Controller.FlightSerial(unitId) != serial) return 0;
            bool pending = Controller.OnFlyCheckFailed(unitId, serial);
            if (Controller.FlightSerial(unitId) == serial && !pending) return -1;
            return 1;
        }

        /// <summary>
        /// A planned order from the flight panel: take off to, or move to, <paramref name="target"/> metres; null lands. The
        /// same preparation and guards as the key commands (<see cref="Execute"/>), and the same rules as
        /// <see cref="Quote"/>.
        /// </summary>
        /// <param name="plannedFrom">The owned altitude the order was planned at (null: on the ground). If the unit's
        /// altitude is different once the command is prepared (another command, a release, a lost source), the order is
        /// refused: it was decided for a situation that no longer holds.</param>
        internal static ControlResult ExecuteTo(UnitEntityData unit, float? target, float? plannedFrom) => ExecuteTo(unit, target, plannedFrom, null);

        /// <summary>
        /// <see cref="ExecuteTo(UnitEntityData, float?, float?)"/> for the height change that completes an approved combined
        /// order (<paramref name="reservation"/>, null for any other order): in turn-based combat it is settled against
        /// the order's approval (<see cref="OrderReservation"/>), so the order as a whole costs what was shown and is not
        /// refused for a few millimetres of the native walk's charge.
        /// </summary>
        internal static ControlResult ExecuteTo(UnitEntityData unit, float? target, float? plannedFrom, OrderReservation reservation, bool toolbarLanding = false)
        {
            string action = !target.HasValue ? "land" : plannedFrom.HasValue ? "altitude" : "takeoff";
            // The walk's own movement time, as the engine counted it, for the arrival's settlement (owner review of candidate 2).
            if (reservation?.TimeMovedAtApproval != null)
            {
                var turn = Kingmaker.Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                if (turn != null && turn.Unit == unit) reservation.RecordWalkTime(turn.TimeMoved - reservation.TimeMovedAtApproval.Value);
            }

            float? before = OwnedAltitude(unit);
            if (!SameAltitude(before, plannedFrom)) return new ControlResult(action, PlanOutdated, before, before);
            // Whether the flight's source had already ended as the click arrived (the cause of a release by the preparation).
            bool sourceLost = Controller != null && unit != null && Controller.SourceLost(Find(unit));
            return Prepared(unit, action, !target.HasValue, (controls, body, context) =>
            {
                // The altitude held when the click arrived was the planned one, so a change now was made during the
                // preparation: its source check released a flight whose Wings had ended (Codex rounds 2 and 3), which is the
                // refusal the quote showed, or something else did (the plan is then outdated). Either way the order (a climb
                // or landing, never a takeoff on another source) is not carried out.
                float? now = body == null ? null : controls.Controller.OwnedAltitude(body.Id);
                if (!SameAltitude(now, plannedFrom)) return new ControlResult(action, sourceLost ? FlightController.SourceEndedDuring : PlanOutdated, now, plannedFrom, 0f, context.Mode);
                ControlResult result = ApprovedOrder.Arrive(controls, body, target, context, reservation, out OrderSettlement settlement);
                if (settlement.Outcome != null)
                {
                    System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
                    LastSettlement = "walked=" + settlement.WalkedMetres.ToString("0.0000", plain) + " route=" + reservation.RouteMetres.ToString("0.0000", plain)
                        + " flightCharged=" + reservation.FlightChargedMetres.ToString("0.0000", plain) + " tick=" + reservation.LongestWalkTickSeconds.ToString("0.00000", plain)
                        + " walkTime=" + (reservation.WalkSeconds.HasValue ? reservation.WalkSeconds.Value.ToString("0.00000", plain) : "none")
                        + " total=" + reservation.TotalMetres.ToString("0.0000", plain) + " pieces=" + reservation.RoutePieces + " bound=" + reservation.SettledUpToMetres.ToString("0.0000", plain)
                        + " forgivenSeconds=" + settlement.ForgivenSeconds.ToString("0.00000", plain) + " outcome=" + settlement.Outcome;
                    Settlements++;
                }

                return result;
            });
        }

        /// <summary>
        /// Orders settled since load, and the last one (diagnostics for native tests). Sprint 08: a continuous order's account
        /// as it ended (RecordContinuousSettlement); the arrival settlement above is no longer used by Flight's own orders.
        /// </summary>
        public static int Settlements { get; private set; }

        public static string LastSettlement { get; private set; }

        /// <summary>A continuous order's account as it ended (walked, route, extra charged, bends, residual, outcome).</summary>
        internal static void RecordContinuousSettlement(string line)
        {
            LastSettlement = line;
            Settlements++;
        }

        private static bool SameAltitude(float? a, float? b) => a.HasValue == b.HasValue && (!a.HasValue || a.Value == b.Value);

        /// <summary>The refusal of a planned order whose starting altitude no longer holds.</summary>
        internal const string PlanOutdated = "the character's height changed since the order was planned; check it again";

        /// <summary>
        /// What <see cref="ExecuteTo"/> would do now and what it would cost, changing nothing: the panel shows it before the
        /// player confirms. The same availability refusals come first.
        /// </summary>
        internal static FlightQuote Quote(UnitEntityData unit, float? target)
        {
            FlightControls controls = Controls;
            float? from = OwnedAltitude(unit);
            string action = !target.HasValue ? "land" : from.HasValue ? "altitude" : "takeoff";
            if (!Active || controls == null) return new FlightQuote { Action = action, From = from, To = target, Refusal = "flight is disabled" };
            if (FlyDescent.Descending(unit)) return new FlightQuote { Action = action, From = from, To = target, Refusal = MagicalDescent.Refusal };
            if (target.HasValue && Unavailability() != null) return new FlightQuote { Action = action, From = from, To = target, Refusal = Unavailability() };
            IFlightBody body = unit == null ? null : (Find(unit) ?? new UnitFlightBody(unit));
            // The command's preparation releases a flight whose source has ended before anything else is decided (its source
            // check), so that is the order's refusal whatever else would apply (Codex round 3).
            if (controls.Controller.SourceLost(body)) return new FlightQuote { Action = action, From = from, To = target, Refusal = FlightController.SourceEndedDuring };
            return controls.Quote(body, target, Context(unit, true));
        }

        /// <summary>
        /// <see cref="Quote"/> as if the unit had an active flight source: what a takeoff would cost or why it would be refused
        /// once the Wings the action is about to turn on are there (the Wings icon's hint and preflight). Changes nothing.
        /// </summary>
        internal static FlightQuote QuoteAssumingSource(UnitEntityData unit, float? target)
        {
            FlightControls controls = Controls;
            float? from = OwnedAltitude(unit);
            string action = !target.HasValue ? "land" : from.HasValue ? "altitude" : "takeoff";
            if (!Active || controls == null) return new FlightQuote { Action = action, From = from, To = target, Refusal = "flight is disabled" };
            if (FlyDescent.Descending(unit)) return new FlightQuote { Action = action, From = from, To = target, Refusal = MagicalDescent.Refusal };
            if (target.HasValue && Unavailability() != null) return new FlightQuote { Action = action, From = from, To = target, Refusal = Unavailability() };
            IFlightBody body = unit == null ? null : (Find(unit) ?? new UnitFlightBody(unit));
            ControlContext context = Context(unit, true);
            context.Source = FlightController.PreviewSource;
            return controls.Quote(body, target, context);
        }

        private static ControlResult Prepared(UnitEntityData unit, string action, bool landing, Func<FlightControls, IFlightBody, ControlContext, ControlResult> run) =>
            Guarded(() =>
            {
                // The command's whole preparation is inside a lifecycle guard: an unload requested from a hook during it is
                // refused, and a disable during it refuses the command.
                commandsPreparing++;
                try
                {
                    // A lost source is handled before any command acts on the flight (a landing ordered after the Wings went
                    // off is then the free SourceLost release, not a paid descent).
                    CheckSources();
                    if (!Active || Controls == null) return new ControlResult(action, "flight is disabled", null);
                    // While the Fly spell's descent runs, it alone moves the character (nothing need be pressed).
                    if (FlyDescent.Descending(unit)) return new ControlResult(action, MagicalDescent.Refusal, OwnedAltitude(unit));
                    if (!landing && Unavailability() != null) return new ControlResult(action, Unavailability(), null);
                    FlightControls controls = Controls;
                    ControlContext context = Context(unit);
                    if (!Active || !ReferenceEquals(controls, Controls)) return new ControlResult(action, "flight was disabled while the command was prepared", null);
                    FlightPilot.LastWasPreview = false;
                    ControlResult result = run(controls, unit == null ? null : (Find(unit) ?? new UnitFlightBody(unit)), context);
                    if (!result.Accepted) LogNoSource(unit, result.Refusal);
                    // A key's preview of the pilot's check asked for nothing yet: an approved order's height change stands.
                    bool preview = FlightPilot.LastWasPreview;
                    FlightPilot.LastWasPreview = false;
                    if (preview) return result;
                    // A refusal leaves the last accepted course intact.
                    if (result.Accepted) FlightAim.HeightInstructed(unit);
                    return result;
                }
                finally
                {
                    commandsPreparing--;
                }
            });

        /// <summary>Player commands being prepared or executed (an unload is refused meanwhile).</summary>
        private static int commandsPreparing;

        /// <summary>
        /// The command context from one reading of the game: out of combat, real-time combat, or the game's native
        /// turn-based combat (CombatController.IsInTurnBasedCombat), with the live turn's movement budget in the last case.
        /// </summary>
        /// <param name="preview">For a quote: an active source is reported without binding its exact instance (binding
        /// allocates a token; the command binds and checks it).</param>
        private static ControlContext Context(UnitEntityData unit, bool preview = false)
        {
            CombatMode mode = FlightInput.CurrentCombatMode();
            return new ControlContext
            {
                PartyControllable = FlightInput.PartyControllable(unit),
                InCombat = mode != CombatMode.OutOfCombat,
                TurnBased = mode == CombatMode.TurnBased,
                Budget = mode == CombatMode.TurnBased ? new TurnBudget() : null,
                Source = preview ? (FlightSourceRegistry.ActiveSource(unit) != null ? FlightController.PreviewSource : null) : FlightSourceRegistry.TokenFor(FlightSourceRegistry.ActiveSource(unit)),
                SourceRequired = !AllowUnsourcedFlight,
                BeginMotion = preview ? null : (Func<IFlightBody, FlightQuote, ControlContext, ControlResult>)FlightAim.BeginVertical,
                OutstandingMetres = unit == null ? 0f : FlightAim.InterruptionDue(unit),
                // a descent at the source's share (the Fly spell: half).
                AscentFactor = PilotAppliesTo(unit, mode) ? 2f : RatesOf(unit).AscentFactor,
                DescentFactor = RatesOf(unit).DescentShare,
                // The Fly spell cannot lift an overloaded character (only a grounded unit's takeoff is refused with it).
                TakeoffRefusal = FlySpell.SourceOf(FlightSourceRegistry.ActiveSource(unit)) != null ? FlySpellRules.LoadRefusal(FlyLoad.Overloaded(unit)) : null,
                // Only the initial rise to minimum hover has the separate takeoff price.
                TakeoffClimbFactor = RatesOf(unit).AscentFactor,
                // After a five-foot step (or in its mode) no movement but a landing (owner review of candidate 2).
                PilotMovementRefusal = PilotAppliesTo(unit, mode) ? FlightPilot.StepRefusal(unit) : null,
                // A climb not already covered by an order's roll needs the pilot's check (the order's own legs are settled).
                // Real time too (Sprint 18, A): the checks are the aimed orders' (ManeuverChecksApply), not the turn's budget rules.
                PilotClimbGate = !preview && FlightPilot.SettledDepth == 0 && ManeuverChecksApply(unit, mode) ? GateFor(unit) : null,
                // The one headroom decision over the flyer's own support (owner item 10).
                Headroom = unit == null || !IsHeldAirborne(unit) ? Headroom.Unknown : FloorProbe.HeadroomAt(unit, unit.Position - Vector3.up * (OwnedAltitude(unit) ?? 0f)),
            };
        }

        /// <summary>
        /// Whether the maneuverability pilot's rules apply to the unit now: the pilot is on, it is the unit's own
        /// turn-based turn, and its flight source has a qualified or profiled profile. Outside that, 0.1.2's rules.
        /// </summary>
        private static Func<float, string> GateFor(UnitEntityData unit) => rise => FlightPilot.ClimbGate(unit, OwnedAltitude(unit) ?? 0f, rise);

        internal static bool PilotAppliesTo(UnitEntityData unit, CombatMode mode)
        {
            if (!PilotEnabled || mode != CombatMode.TurnBased || unit == null) return false;
            if (!new TurnBudget().IsActing(unit.UniqueId)) return false;
            ManeuverProfile profile = ProfileOf(unit);
            return profile != null && profile.PilotApplies;
        }

        /// <summary>
        /// Whether the pilot's Fly checks (and a failure's lockout) apply to the unit's orders now (Sprint 18, A): on its own
        /// turn-based turn, as <see cref="PilotAppliesTo"/>, and in real-time combat, as for aimed orders, whichever control
        /// gives the order. Only the checks: turn budgets, five-foot steps and the game's own moves keep PilotAppliesTo.
        /// </summary>
        internal static bool ManeuverChecksApply(UnitEntityData unit, CombatMode mode)
        {
            if (!PilotEnabled || unit == null || mode == CombatMode.OutOfCombat) return false;
            ManeuverProfile profile = ProfileOf(unit);
            return ManeuverEligibility.ChecksApply(PilotEnabled, profile != null && profile.PilotApplies, mode, mode == CombatMode.TurnBased && new TurnBudget().IsActing(unit.UniqueId));
        }

        /// <summary>
        /// Developer override, off by default and never set by the product itself: lets the player controls take off
        /// without a flight source. The native test scenarios of Sprints 01-02 set it for their wingless test flyer; the
        /// Sprint 03 scenarios and ordinary play leave it off, so a takeoff needs active Wings.
        /// </summary>
        public static bool AllowUnsourcedFlight { get; set; }

        /// <summary>The controller, for the hover stance (it reads which units are airborne; it never changes them).</summary>
        internal static FlightController ControllerForPose => Controller;

        /// <summary>
        /// Whether the hover stance is shown on airborne humanoids (default true). Presentation only: switching it changes
        /// no position, carrier, reach or cost (the native scenario compares both settings).
        /// </summary>
        public static bool HoverPoseEnabled
        {
            get => HoverPoseOverlay.Enabled;
            set => HoverPoseOverlay.Enabled = value;
        }

        /// <summary>The hover stance's state for a unit: frames posed, or why its body is unsupported.</summary>
        public static string HoverPoseStatus(UnitEntityData unit) => HoverPoseOverlay.Status(unit);

        /// <summary>Hover stance frames applied since load, and the last failure (diagnostics).</summary>
        public static long HoverPoseFrames => HoverPoseOverlay.FramesApplied;

        /// <summary>Per-bone ownership of a unit's hover stance writes ("name:owned|changed|base", comma-separated).</summary>
        public static string HoverPoseBoneOwnership(UnitEntityData unit) => HoverPoseOverlay.BoneOwnership(unit);

        /// <summary>Rigs the hover stance tracks (zero once the product has unloaded).</summary>
        public static int HoverPoseRigs => HoverPoseOverlay.TrackedRigs;

        public static string HoverPoseFailure => HoverPoseOverlay.LastFailure;

        /// <summary>The token of the exact source buff instance a held flight took off on ("BuffName#n"), or null.</summary>
        public static string SourcedFlightOf(UnitEntityData unit) => unit == null ? null : Controls?.SourceOf(unit.UniqueId);

        // --- maneuverability (Sprint 07) -----------------------------------------------------------------------------------

        /// <summary>
        /// Whether the maneuverability pilot is on (Sprint 07; off by default). While it is off, flight behaves as in 0.1.2.
        /// It can be changed only out of combat, with nobody held airborne and no flight order pending (<see cref="SetPilot"/>).
        /// </summary>
        public static bool PilotEnabled { get; private set; }

        /// <summary>The mod manager's pilot option, as its toggle sets it (tests): null when done, or the refusal.</summary>
        public static string PilotOption(bool on) => Main.SetPilotOption(on);

        /// <summary>The saved pilot option (tests).</summary>
        public static bool PilotOptionSaved => Main.Settings.ManeuverabilityPilot;

        /// <summary>The pilot option as written in the settings file (tests).</summary>
        public static bool? PilotOptionInFile => Main.PilotOptionInFile();

        /// <summary>The reason the pilot cannot be switched now, or null.</summary>
        public static string PilotSwitchRefusal()
        {
            // The pilot depends on the turn hooks (its end-of-turn checks and travel record) and on the flight aim (its
            // priced orders): without either it is not offered, and ordinary flight stays as it is (owner review of S07).
            if (!PilotEnabled && !TurnLifecycle.Ready) return "the maneuverability pilot needs the turn hooks, which are unavailable (" + TurnLifecycle.Status + ")";
            if (!PilotEnabled && !FlightAim.Ready) return "the maneuverability pilot needs flight aiming, which is unavailable (" + FlightAim.Status + ")";
            if (FlightInput.InCombat()) return "the maneuverability pilot can be changed only out of combat";
            if ((Controller?.OwnedCount ?? 0) > 0 || (Controller?.PendingReleaseCount ?? 0) > 0) return "land everyone first: the maneuverability pilot can be changed only with everyone on the ground";
            if (FlightAim.LegCount > 0 || FlightAim.CommitPending || WingsActionBar.AnyTakeoffPending) return "wait for the flight order to finish: the maneuverability pilot cannot be changed during one";
            return null;
        }

        /// <summary>Turns the pilot on or off; returns null when done, or the refusal (nothing changed).</summary>
        public static string SetPilot(bool on)
        {
            if (on == PilotEnabled) return null;
            string refusal = PilotSwitchRefusal();
            if (refusal != null) return refusal;
            PilotEnabled = on;
            Main.Log("Maneuverability pilot " + (on ? "on" : "off") + ".");
            return null;
        }

        /// <summary>
        /// The maneuverability profile that applies to the unit: its flight's own source while Flight holds it airborne
        /// (the exact buff instance it took off on), otherwise the source a takeoff would choose now (the canonical order).
        /// Null when it has no recognized source.
        /// </summary>
        internal static ManeuverProfile ProfileOf(UnitEntityData unit)
        {
            if (unit == null) return null;
            string token = Controls?.SourceOf(unit.UniqueId);
            Kingmaker.UnitLogic.Buffs.Buff buff = token != null ? FlightSourceRegistry.BuffFor(token) : FlightSourceRegistry.ActiveSource(unit);
            // A Fly spell effect has its own profile, built from the live effect: the caster's level and the flyer's load.
            SpellSource spell = FlySpell.SourceOf(buff);
            if (spell != null) return ManeuverProfile.ForSpell(spell, buff.Context?.Params?.CasterLevel ?? 0, SpellSpeedFeet(unit, spell));
            return ManeuverProfiles.ForBuffGuid(buff?.Blueprint?.AssetGuid);
        }

        /// <summary>The flight source's height rates (the Wings': 0.1.2's; the Fly spell's: half-speed up, double-speed down).</summary>
        internal static FlightRates RatesOf(UnitEntityData unit) => ProfileOf(unit)?.Rates ?? FlightRates.Wings;

        /// <summary>
        /// The Fly spell's speed while Flight holds the unit airborne on a Fly effect (Sprint 13), in metres per second, or
        /// null: 60 ft per move, or 40 ft in medium or heavy armor or with a medium or heavy load. On the ground, and on
        /// any other source, the unit's own speed stands.
        /// </summary>
        internal static float? FlySpellSpeed(UnitEntityData unit)
        {
            if (unit == null || !Active || Controls == null) return null;
            string token = Controls.SourceOf(unit.UniqueId);
            SpellSource spell = token == null ? null : FlySpell.SourceOf(FlightSourceRegistry.BuffFor(token));
            if (spell == null || !(Controller?.OwnedAltitude(unit.UniqueId)).HasValue) return null;
            return FlySpellRules.MetresPerSecond(SpellSpeedFeet(unit, spell));
        }

        /// <summary>
        /// Sprint 25 (G1, Codex R1-F3): the spell's own speed in feet per move for this unit: Overland Flight's 40 or 30, the Fly
        /// spell's (and Mass Fly's) 60 or 40. One rule for the takeoff quote, the grounded and airborne speed, the profile and the readout.
        /// </summary>
        internal static int SpellSpeedFeet(UnitEntityData unit, SpellSource spell) => SpellSources.IsOverland(spell)
            ? OverlandFlight.SpeedFeet(FlyLoad.MediumOrHeavyArmor(unit), FlyLoad.MediumOrHeavyLoad(unit)) : FlyLoad.SpeedFeet(unit);

        /// <summary>
        /// The speed a flight's movement is measured at in turn-based combat (Codex R1-F1, R2-F1): the engine's own effective
        /// speed. Airborne on the Fly spell that is the unit's modified speed: the spell's 60 or 40 ft as its base (the base
        /// speed postfix) times the unit's own restrictions (staggered, slowed, entangled, difficult terrain...). On the
        /// ground with the spell as the source a takeoff would use now (the explicit command's effect, or the generic choice),
        /// the spell's base times the same restrictions, so the takeoff is charged at the speed it flies. Otherwise the unit's
        /// own current speed (the Wings, exactly as before).
        /// </summary>
        internal static float FlightSpeedMps(UnitEntityData unit)
        {
            if (unit == null) return 0f;
            if (FlySpellSpeed(unit).HasValue) return unit.ModifiedSpeedMps;
            return Active && Controller != null && !Controller.OwnedAltitude(unit.UniqueId).HasValue
                ? GroundedSpeed(unit, FlightSourceRegistry.ActiveSource(unit)) : unit.CurrentSpeedMps;
        }

        internal static float TakeoffSpeed(UnitEntityData unit, string token)
        {
            if (unit == null || !Active) return 0f;
            if (token == null) return AllowUnsourcedFlight ? unit.CurrentSpeedMps : 0f;
            if (!FlightSourceRegistry.IsActive(unit, token)) return 0f;
            var source = FlightSourceRegistry.BuffFor(token);
            if (source == null) return 0f;
            if (FlySpell.SourceOf(source) != null && (FlyLoad.Overloaded(unit)
                || !ReferenceEquals(FlightSourceRegistry.SpellEffect(unit, source), source))) return 0f;
            return GroundedSpeed(unit, source);
        }

        private static float GroundedSpeed(UnitEntityData unit, Kingmaker.UnitLogic.Buffs.Buff source)
        {
            SpellSource spell = FlySpell.SourceOf(source);
            if (spell == null) return unit.CurrentSpeedMps;
            float baseGround = unit.BaseSpeedMps;
            float restrictions = baseGround > 0f ? unit.ModifiedSpeedMps / baseGround : 1f;
            return FlySpellRules.MetresPerSecond(SpellSpeedFeet(unit, spell)) * restrictions;
        }

        /// <summary>
        /// The terms an order is shown and approved on (Codex R1-F3): the flight speed it is priced at, the exact source a
        /// takeoff would use or the flight is bound to, the flight itself (its serial; "ground" before a takeoff) and the turn
        /// (its serial in turn-based combat; "-" otherwise). An approval given on other terms is not carried out.
        /// </summary>
        internal static string OrderTerms(UnitEntityData unit)
        {
            if (unit == null) return null;
            try
            {
                // Airborne: the source the flight is bound to; on the ground: the one a takeoff would use now.
                long? flight = Controller?.FlightSerial(unit.UniqueId);
                Kingmaker.UnitLogic.Buffs.Buff source = flight.HasValue ? FlightSourceRegistry.BuffFor(SourcedFlightOf(unit)) : FlightSourceRegistry.ActiveSource(unit);
                TurnBased.Controllers.TurnController turn = Kingmaker.Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                return FlightSpeedMps(unit).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "|" + (source == null ? "none" : FlightSourceRegistry.TokenFor(source)) + "|"
                    + (flight.HasValue ? flight.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "ground") + "|"
                    + (turn != null && turn.Unit == unit ? TurnLifecycle.SerialOf(turn).ToString(System.Globalization.CultureInfo.InvariantCulture) : "-");
            }
            catch (Exception)
            {
                return "unreadable";
            }
        }

        /// <summary>The source the unit's flight is bound to, for the player: "the Fly spell", "the Wings", or null on the ground.</summary>
        internal static string BoundSourceLabel(UnitEntityData unit)
        {
            if (unit == null || !IsHeldAirborne(unit)) return null;
            return FlyingOnSpell(unit) ? "the Fly spell" : "the Wings";
        }

        /// <summary>The airborne Fly speed in feet now, or null (tests: see <see cref="FlySpellSpeed"/>).</summary>
        public static int? FlySpellSpeedFeet(UnitEntityData unit)
        {
            if (!FlySpellSpeed(unit).HasValue) return null;
            return SpellSpeedFeet(unit, FlySpell.SourceOf(FlightSourceRegistry.BuffFor(Controls?.SourceOf(unit.UniqueId))));
        }

        /// <summary>The profile's buff name and status ("BuffWingsDraconicRed Qualified"), or null (diagnostics and tests).</summary>
        public static string ManeuverProfileName(UnitEntityData unit)
        {
            ManeuverProfile profile = ProfileOf(unit);
            return profile == null ? null : profile.BuffName + " " + profile.Status;
        }

        /// <summary>Every active recognized source on the unit, in storage order, and the one a takeoff chooses (tests).</summary>
        public static string[] ActiveSourceNames(UnitEntityData unit) => FlightSourceRegistry.ActiveSources(unit).Select(b => b.Blueprint.name).ToArray();

        public static string ChosenSourceName(UnitEntityData unit) => FlightSourceRegistry.ActiveSource(unit)?.Blueprint?.name;

        /// <summary>The unit's untrained Fly modifier as the game's readings give it (FlyReadings, FlyModifier).</summary>
        internal static FlyModifier FlyModifierOf(UnitEntityData unit) => FlyModifier.Compose(FlyReadings.Read(unit), ProfileOf(unit));

        /// <summary>
        /// The Fly modifier's parts for tests: [available (1/0), total, Dex, armor check, size, maneuverability], with the
        /// readings' provenance in <see cref="FlyReadingsNote"/>. Parts the game could not supply are reported missing.
        /// </summary>
        public static string FlyModifierText(UnitEntityData unit) => FlyModifierOf(unit).Describe();

        public static int? FlyModifierTotal(UnitEntityData unit)
        {
            FlyModifier modifier = FlyModifierOf(unit);
            return modifier.Available ? modifier.Total : (int?)null;
        }

        public static string FlyReadingsNote(UnitEntityData unit) => FlyReadings.Read(unit).Provenance;

        /// <summary>The product's own readings for tests: [Dexterity modifier, armor check penalty, size modifier], null where unreadable.</summary>
        public static int?[] FlyReadingParts(UnitEntityData unit)
        {
            FlyCheckInputs inputs = FlyReadings.Read(unit);
            return new[] { inputs.DexterityModifier, inputs.ArmorCheckPenalty, inputs.Size.HasValue ? FlyRules.SizeModifier(inputs.Size.Value) : (int?)null };
        }

        public static int? FlyArmorCheckPenalty(UnitEntityData unit) => FlyReadings.ArmorCheckPenalty(unit, null);

        /// <summary>One normal move (the Speed stat) in metres, or null.</summary>
        public static float? NormalMoveMetres(UnitEntityData unit) => FlyReadings.NormalMoveMetres(unit);

        /// <summary>The observed turn lifecycle (TurnLifecycle): readiness, the recent events and the counts.</summary>
        public static bool TurnLifecycleReady => TurnLifecycle.Ready;

        public static string TurnLifecycleStatus => TurnLifecycle.Status;

        public static string[] TurnLifecycleEntries() => TurnLifecycle.Entries.Select(e => e.ToString()).ToArray();

        public static int[] TurnLifecycleCounts() => new[] { TurnLifecycle.TurnsStarted, TurnLifecycle.AssignmentsOutsideStartTurn, TurnLifecycle.TurnsEnded, TurnLifecycle.AssignmentsInStartTurn, TurnLifecycle.TurnsCleared };

        public static long TurnSerialOf(object turn) => TurnLifecycle.SerialOf(turn as TurnBased.Controllers.TurnController);

        /// <summary>The unit's current flight's unique serial (each takeoff gets a new one), or -1 when not held.</summary>
        public static long FlightSerialOf(UnitEntityData unit) => unit == null ? -1 : Controller?.Find(unit.UniqueId)?.Serial ?? -1;

        // Whether a held unit's recorded source (that exact Wings buff instance) is still active (the source-loss check).
        private static bool SourceActive(string unitId, string source) =>
            Controller?.Find(unitId)?.Body is UnitFlightBody body && (FlightSourceRegistry.IsActive(body.Unit, source) || FlyDescent.Holds(unitId, source))
            && !FlyDescent.LostAllActions(body.Unit, source);

        /// <summary>
        /// The structured outcome of one control command for reflection callers ("ascend", "descend" or "land"): the
        /// boxed ControlResult (Action, Accepted, Refusal, AltitudeBefore, Altitude, SpentSeconds, Mode; ToString is the
        /// text the player sees).
        /// </summary>
        public static object CommandOutcome(UnitEntityData unit, string command)
        {
            FlightCommand? parsed = Parse(command);
            return parsed.HasValue ? Execute(unit, parsed.Value) : new ControlResult(command ?? "", "unknown command " + command, null);
        }

        private static FlightCommand? Parse(string command)
        {
            switch (command)
            {
                case "ascend": return FlightCommand.Ascend;
                case "descend": return FlightCommand.Descend;
                case "land": return FlightCommand.Land;
                default: return null;
            }
        }

        /// <summary>Text form of <see cref="Execute"/> for reflection callers: "ascend", "descend" or "land".</summary>
        public static string Command(UnitEntityData unit, string command)
        {
            FlightCommand parsed;
            switch (command)
            {
                case "ascend": parsed = FlightCommand.Ascend; break;
                case "descend": parsed = FlightCommand.Descend; break;
                case "land": parsed = FlightCommand.Land; break;
                default: return "unknown command " + command;
            }

            return Execute(unit, parsed).ToString();
        }

        /// <summary>
        /// The flight keys' own handler for the current selection ("ascend", "descend" or "land"), without key delivery:
        /// the command for every selected character and the message the key would show. Test use, reported as its own tier
        /// (the keys themselves are window messages in the key scenarios). False for an unknown command or outside ordinary play.
        /// </summary>
        public static bool KeyCommand(string command)
        {
            FlightCommand? parsed = Parse(command);
            if (!parsed.HasValue || !Active || !FlightInput.InOrdinaryPlay()) return false;
            FlightInput.Issue(parsed.Value);
            return true;
        }

        /// <summary>Key commands handled since load, and the readout's latest lines (diagnostics for native tests).</summary>
        public static int HandledKeys => FlightInput.HandledKeys;

        public static string[] ReadoutLines() => FlightInput.LastDrawnLines;

        /// <summary>The left edge the readout was last drawn at, in screen pixels (diagnostics for native tests).</summary>
        public static float ReadoutLeft => FlightInput.LastDrawnLeft;

        /// <summary>
        /// Combat starting (Sprint 16, owner item 7): in turn-based and real-time combat alike, flyers stay airborne; only the
        /// flight sources are checked again.
        /// </summary>
        internal static void OnCombatStarted() => Guarded(() =>
        {
            CheckSources();
            int pending = Controls?.OnCombatStarted(FlightInput.CurrentCombatMode() == CombatMode.TurnBased) ?? 0;
            if (pending > 0) Main.Log(pending + " landing(s) pending at combat start; retrying every frame.");
            return true;
        });

        /// <summary>A combat-mode switch (Sprint 16, owner item 7): either way, nobody lands; the flight sources are checked again.</summary>
        internal static void OnCombatModeChanged(bool turnBased) => Guarded(() =>
        {
            CheckSources();
            int pending = Controls?.OnCombatModeChanged(turnBased, FlightInput.InCombat()) ?? 0;
            if (pending > 0) Main.Log(pending + " landing(s) pending after the combat mode switch; retrying every frame.");
            return true;
        });

        public static float? OwnedAltitude(UnitEntityData unit) => unit == null ? null : Controller?.OwnedAltitude(unit.UniqueId);

        /// <summary>Sprint 16: hits to physical wings under the pilot: [checks, failures, drops, touchdowns].</summary>
        public static int[] WingHitCounts => new[] { WingHits.Checks, WingHits.Failures, WingHits.Drops, WingHits.Touchdowns };

        /// <summary>
        /// Sprint 16: an involuntary drop to <paramref name="altitude"/> through Flight's own writer, free and immediate (a
        /// failed check after a hit to the wings). Null when made; otherwise why not.
        /// </summary>
        internal static string DropTo(UnitEntityData unit, float altitude)
        {
            if (unit == null || Controller == null) return "no flight";
            var record = Controller.Find(unit.UniqueId);
            return record == null ? "no flight" : Controller.TryDescendTo(record.Body, altitude);
        }

        /// <summary>Sprint 16: native relocations followed to a new floor since load, and arrivals lowered to the destination's headroom.</summary>
        public static int Relocations { get; private set; }

        public static int RelocationsLowered { get; private set; }

        /// <summary>Teleports that arrived at a pinned height (Pro review R16), the pin as drawn now, and clicks sent to the pinned point.</summary>
        public static int TeleportArrivals { get; private set; }

        public static string TeleportAimState => FlightAim.TeleportAimState;

        /// <summary>What the teleport aim's last floor reading under the pointer saw (diagnostics for native tests).</summary>
        public static string TeleportFloorReading => FlightAim.TeleportFloorReading;

        public static int TeleportClicksPinned => FlightAim.TeleportClicksPinned;

        /// <summary>
        /// Native tests (Pro review R23): a labelled raw keyboard and mouse sample in place of the devices from this frame on
        /// (held keys and the pointer persist; presses count on the first frame Flight reads them), read by Flight's own input path exactly as
        /// a player's would be. Keys are UnityEngine.KeyCode values. ClearRawInput gives the devices back.
        /// </summary>
        public static void SetRawInput(float x, float y, int[] held, int[] pressed, bool leftHeld, bool leftPressed, bool focused)
        {
            var sample = new RawInput.Sample { Pointer = new Vector2(x, y), Focused = focused };
            foreach (int key in held ?? new int[0]) sample.Held.Add((KeyCode)key);
            foreach (int key in pressed ?? new int[0]) sample.Down.Add((KeyCode)key);
            sample.Button[0] = leftHeld;
            sample.ButtonDown[0] = leftPressed;
            RawInput.Set(sample);
        }

        public static void ClearRawInput() => RawInput.Clear();

        public static int RawInputFrames => RawInput.LabFrames;

        /// <summary>Sprint 17 (S17-5), the lab: opens and closes a per-system cost sample (FrameCost); closed, nothing is timed.</summary>
        public static void StartFrameCost() => FrameCost.Start();

        public static void StopFrameCost() => FrameCost.Stop();

        public static string[] FrameCostReport => FrameCost.Report();

        public static int FrameCostFrames => FrameCost.Frames;

        // A relocated flyer keeps its height above the destination floor, within that floor's headroom (owner item 5).
        private static void SettleRelocations()
        {
            if (Controller == null) return;
            foreach (FlightRecord record in new List<FlightRecord>(Controller.Owned))
            {
                if (!(record.Body is UnitFlightBody body) || !body.RelocationPending) continue;
                body.RelocationPending = false;
                Relocations++;
                float? height = Controller.OwnedAltitude(body.Id);
                UnitEntityData unit = body.Unit;
                if (!height.HasValue || unit == null) continue;
                Headroom room = FloorProbe.HeadroomAt(unit, unit.Position - Vector3.up * height.Value);
                if (room.GroundOnly)
                {
                    PointTeleports.TakeArrival(unit); // S17-1: the pin is spent by this arrival, landed or not.
                    RelocationsLowered++;
                    Controller.Land(record.Body);
                    FlightInput.ShowMessage(unit.CharacterName + ": no room to hover here after the teleport; landing.");
                    continue;
                }
                // The pinned arrival height when the caster set one while aiming (Pro review R16), else the height it had.
                float? pinned = PointTeleports.TakeArrival(unit);
                float wanted = pinned ?? height.Value;
                float allowed = Math.Max(Main.Limits.Minimum, room.Clamp(wanted));
                string why = allowed < height.Value - 0.005f ? Controller.TryDescendTo(body, allowed)
                    : allowed > height.Value + 0.005f ? Controller.TrySetAltitude(body, allowed) : null;
                if (allowed < wanted - 0.005f && why == null)
                {
                    RelocationsLowered++;
                    FlightInput.ShowMessage(unit.CharacterName + ": arrived at " + allowed.ToString("0.00") + " m, the " + room.Reason + " here.");
                }
                if (pinned.HasValue) TeleportArrivals++;
                Main.Log("Relocation: " + unit.CharacterName + " followed to a new floor at " + (Controller.OwnedAltitude(body.Id) ?? 0f).ToString("0.00") + " m" + (why == null ? "" : " (" + why + ")"));
            }
        }

        public static string[] RecentEvents()
        {
            lock (events)
            {
                string[] copy = new string[events.Count];
                events.CopyTo(copy, 0);
                return copy;
            }
        }

        internal static void Tick() => Guarded(() =>
        {
            // A Fly spell's descent goes down first (its hold ends at the bottom), then the source check releases what has
            // lost its source, before the controller's upkeep, so a lost source is seen before a pending landing is retried
            // (and charged) or a lost view chooses another release reason.
            try { Falls.Tick(); }
            catch (Exception exception) { Main.Log("Falls: " + exception.Message); }
            try { WingHits.Tick(); }
            catch (Exception exception) { Main.Log("Wing hits failed: " + exception.Message); }
            try { SettleRelocations(); }
            catch (Exception exception) { Main.Log("Relocation settlement failed: " + exception.Message); }
            try { FlyDescent.Tick(); }
            catch (Exception exception) { Main.Log("Fly descent failed: " + exception.Message); }
            CheckSources();
            Controller?.Tick();
            if (Active) FlightAim.TickVertical();
            return true;
        });

        /// <summary>
        /// The source-loss check (FlightControls.OnSourceCheck), run before anything that can retry a pending landing: the
        /// frame tick, every release-all (disable, unload, fault) and the combat-mode outcomes. Never throws.
        /// </summary>
        /// <summary>Runs the source check (a lost source is handled before an altitude change can spend movement); returns null.</summary>
        private static string CheckSourcesThen()
        {
            CheckSources();
            return null;
        }

        private static void CheckSources()
        {
            try
            {
                int pending = Controls?.OnSourceCheck(SourceActive) ?? 0;
                if (pending > 0) Main.Log(pending + " landing(s) after a lost flight source could not complete yet; retrying every frame.");
            }
            catch (Exception exception)
            {
                Main.Log("Flight source check failed: " + exception.Message);
            }
        }

        // Every release of a flight, whatever its reason, ends that unit's flight order in the same call (FlightAim.EndFor):
        // nothing of the order waits for a later frame's poll, or for the restoration to succeed. The controller announces
        // the start of each release once (ReleaseStarting), also for a release queued from inside another operation whose
        // restoration then stays pending; the outcome events are heard as well (a flight forgotten without ever entering
        // the releasing state: its entity gone, or a native writer acting on it).
        private static void EndOrdersOnRelease(FlightEvent change)
        {
            if (change == null || (change.Kind != "release-starting" && change.Kind != "released" && change.Kind != "release-pending")) return;
            try
            {
                string why = change.Detail ?? "released";
                int cut = why.IndexOf(';');
                FlightAim.EndFor(change.UnitId, cut > 0 ? why.Substring(0, cut) : why);
            }
            catch (Exception exception)
            {
                Main.Log("Flight aim could not end an order at its flight's release: " + exception.Message);
            }
        }

        /// <summary>
        /// The area is unloading. Every flight order and every hold on input ends here, inside the unload itself, and only
        /// then are the flyers released: no later frame is relied on (the units, their commands and the navmesh may be gone
        /// before one comes, and Flight's host and preview outlive the scene).
        /// </summary>
        internal static int OnAreaBeginUnloading()
        {
            FlightPersistence.Cancel();
            TurnLifecycle.ResetRecord();
            FlightTravel.Reset();
            FlightPilot.Reset();
            string before;
            try { before = "aimBefore=" + (FlightAim.Current != null) + " legsBefore=" + FlightAim.LegCount + " unfinishedMovesBefore=" + FlightAim.UnfinishedMoves + " "; }
            catch (Exception) { before = ""; }
            try { FlightAim.Reset(); }
            catch (Exception exception) { Main.Log("Flight aim could not reset at the area unload: " + exception.Message); }
            try { WingsActionBar.CancelAll(); }
            catch (Exception exception) { Main.Log("Wings action could not cancel at the area unload: " + exception.Message); }
            try { FlyActionBar.CancelAll(); }
            catch (Exception exception) { Main.Log("Fly command could not cancel at the area unload: " + exception.Message); }
            try { FlyDescent.CancelAll(); Falls.CancelAll(); }
            catch (Exception exception) { Main.Log("Fly descent could not cancel at the area unload: " + exception.Message); }
            try { GamepadFlightInput.Close("The area is unloading", finishRelease: true); }
            catch (Exception exception) { Main.Log("Gamepad flight mode could not close at the area unload: " + exception.Message); }
            try { FlightPanel.Hide(); }
            catch (Exception exception) { Main.Log("The flight panel could not hide at the area unload: " + exception.Message); }
            int pending = ReleaseAll(ReleaseReason.AreaUnloading);
            AreaUnloadsHandled++;
            try
            {
                LastAreaUnload = "frame=" + Time.frameCount + " " + before + "aim=" + (FlightAim.Current != null) + " legs=" + FlightAim.LegCount + " unfinishedMoves=" + FlightAim.UnfinishedMoves
                    + " capturing=" + FlightAim.Capturing + " segments=" + FlightAim.SegmentsIssued + " releasesPending=" + pending
                    + " previewObjects=" + FlightAim.PreviewObjectsExist + " orderMarker=" + FlightAim.OrderMarkerEndpoint.HasValue;
            }
            catch (Exception exception)
            {
                LastAreaUnload = "state unreadable: " + exception.Message;
            }

            return pending;
        }

        /// <summary>Area unloads handled since load, and Flight's own state as it left the last one (read inside the unload).</summary>
        public static int AreaUnloadsHandled { get; private set; }

        public static string LastAreaUnload { get; private set; }

        /// <summary>Flight orders ended because their unit's flight was released.</summary>
        public static int AimOrdersEndedByRelease => FlightAim.OrdersEndedByRelease;

        internal static int ReleaseAll(ReleaseReason reason)
        {
            if (Controller == null) return 0;
            CheckSources();
            int pending = Controller.ReleaseAll(reason);
            if (pending > 0) Main.Log(pending + " release(s) could not complete yet (" + reason + "); retrying every frame.");
            return pending;
        }

        private static IFlightBody Find(UnitEntityData unit) => Controller.Find(unit.UniqueId)?.Body;

        private static T Guarded<T>(Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (Exception exception)
            {
                Main.Log("Flight operation failed; releasing every owned unit: " + exception);
                try { ReleaseAll(ReleaseReason.Fault); }
                catch (Exception release) { Main.Log("Release after fault also failed: " + release); }
                throw;
            }
        }

        private static void Record(FlightEvent change) => RecordLine(change.ToString());

        private static void RecordLine(string text)
        {
            string line = DateTime.UtcNow.ToString("HH:mm:ss.fff") + " " + text;
            Main.Log(line);
            lock (events)
            {
                events.AddLast(line);
                eventsRecorded++;
                while (events.Count > EventCapacity) events.RemoveFirst();
            }
        }

        /// <summary>Ticks the controller every frame, independently of the loader's enabled state, so releases finish.</summary>
        private sealed class FlightHost : MonoBehaviour
        {
            private void Update()
            {
                FlightPersistence.CheckTimeout();
                FrameCost.Mark cost = FrameCost.Begin();
                try { Tick(); }
                catch (Exception) { /* Guarded logged it and released every owned unit. */ }
                FrameCost.End("controller", cost);

                if (!Active)
                {
                    // Disabled, or an unload waiting on a release (Codex gamepad round 1): the flight mode's input layer
                    // goes back to the game at once, not on a poll this path never reaches.
                    try { GamepadFlightInput.Close("Flight was disabled", finishRelease: true); }
                    catch (Exception exception) { Main.Log("Gamepad flight mode could not close: " + exception.Message); }
                    try { WingsActionBar.RetryRollbacks(); }
                    catch (Exception exception) { Main.Log("Wings action rollback failed: " + exception.Message); }
                    FlightPanel.Hide();
                    return;
                }

                // Before any order or key reads it: the acting flyer's airborne travel up to this frame.
                cost = FrameCost.Begin();
                try { FlightTravel.Tick(); }
                catch (Exception exception) { Main.Log("Flight travel accounting failed: " + exception.Message); }
                FrameCost.End("travel", cost);
                cost = FrameCost.Begin();
                try { FlightPilot.Tick(); }
                catch (Exception exception) { Main.Log("Pilot landing failed: " + exception.Message); }
                FrameCost.End("pilot", cost);
                bool pageHandled = true;
                cost = FrameCost.Begin();
                try { pageHandled = FlightInput.Poll(); }
                catch (Exception exception) { Main.Log("Flight controls failed: " + exception); }
                FrameCost.End("keyboard", cost);
                cost = FrameCost.Begin();
                try { FlightPanel.Refresh(); }
                catch (Exception exception) { FlightPanel.Fail(exception); }
                FrameCost.End("panel", cost);
                cost = FrameCost.Begin();
                try { GamepadFlightInput.Poll(); }
                catch (Exception exception) { Main.Log("Gamepad flight controls failed: " + exception.Message); }
                FrameCost.End("gamepad", cost);
                cost = FrameCost.Begin();
                try { WingsActionBar.Tick(); }
                catch (Exception exception) { Main.Log("Wings action failed: " + exception.Message); }
                try { FlyActionBar.Tick(); }
                catch (Exception exception) { Main.Log("Fly command failed: " + exception.Message); }
                FrameCost.End("action bars", cost);
                cost = FrameCost.Begin();
                try { FlightAim.Poll(pageHandled); }
                catch (Exception exception) { Main.Log("Flight aim failed: " + exception.Message); FlightAim.Clear(null); }
                FrameCost.End("orders", cost);
            }

            private void LateUpdate()
            {
                if (!Active) return;
                FrameCost.Mark cost = FrameCost.Begin();
                try { FlightAim.FollowSteepMovement(); FlightPanel.SyncPadLanding(); }
                catch (Exception exception) { Main.Log("Flight could not follow the native movement step: " + exception.Message); }
                FrameCost.End("late update", cost);
            }

            private void OnDestroy()
            {
                try { GamepadFlightInput.Close("Flight's host was destroyed"); }
                catch (Exception exception) { Main.Log("Gamepad flight mode could not close: " + exception.Message); }
                FlightPanel.Destroy();
            }

            private void OnGUI()
            {
                if (!Active) return;
                DrawGui();
            }

            // Each part is its own system in the lab's frame cost (S17-5).
            private void DrawGui()
            {
                // The keyboard readout names keys; in the game's gamepad mode it shows instead the one line that says how
                // to open flight mode (while the mode is closed; open, the panel carries the gamepad hints), and Flight's
                // messages (an attack refused for height, whoever is selected) are still drawn (Pro S04-10-F2).
                FrameCost.Mark cost = FrameCost.Begin();
                try { FlightInput.Draw(keyHints: !GamepadFlightInput.Available); }
                catch (Exception exception) { Main.Log("Flight readout failed: " + exception.Message); }
                FrameCost.End("gui readout", cost);
                cost = FrameCost.Begin();
                try { WingsActionBar.Draw(); }
                catch (Exception exception) { Main.Log("Wings hint failed: " + exception.Message); }
                FrameCost.End("gui wings", cost);
                cost = FrameCost.Begin();
                try { FlightAim.DrawGui(); }
                catch (Exception exception) { Main.Log("Flight aim display failed: " + exception.Message); }
                FrameCost.End("gui aim", cost);
            }
        }
    }
}
