using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using UnityModManagerNet;

namespace KingmakerFlight.RuntimeHarness
{
    /// <summary>
    /// The product as the loader loaded it, reached by reflection (mods load in separate assembly contexts). Calls go
    /// through the product's public FlightApi exactly as its own controls do.
    /// </summary>
    internal sealed class ProductAccess
    {
        private readonly Type api;

        private ProductAccess(UnityModManager.ModEntry entry, Type api)
        {
            Entry = entry;
            this.api = api;
        }

        public UnityModManager.ModEntry Entry { get; }

        public string Version => Entry.Info.Version;

        public Assembly Assembly => Entry.Assembly;

        public static ProductAccess Find()
        {
            UnityModManager.ModEntry entry = UnityModManager.FindMod("KingmakerFlight");
            if (entry == null || entry.Assembly == null) throw new InvalidOperationException("KingmakerFlight is not loaded.");
            Type api = entry.Assembly.GetType("KingmakerFlight.Native.FlightApi", true);
            return new ProductAccess(entry, api);
        }

        public bool Active => (bool)api.GetProperty("Active").GetValue(null, null);

        /// <summary>Test hook: the next OwnedCount read throws once (the teardown proof shows release does not depend on it).</summary>
        public static bool FailNextCount;

        /// <summary>Owned units, including releases that have not completed.</summary>
        public int OwnedCount
        {
            get
            {
                if (FailNextCount)
                {
                    FailNextCount = false;
                    throw new InvalidOperationException("harness injected ownership-count read failure");
                }

                return (int)api.GetProperty("OwnedCount").GetValue(null, null);
            }
        }

        /// <summary>Releases begun but not yet complete.</summary>
        public int PendingReleaseCount => (int)api.GetProperty("PendingReleaseCount").GetValue(null, null);

        /// <summary>Whether the product's per-frame host (which finishes pending releases) is still running.</summary>
        public bool HostRunning => (bool)api.GetProperty("HostRunning").GetValue(null, null);

        /// <summary>Whether the product attributes every carrier write (its setter hook installed with inlining disabled).</summary>
        public bool CarrierHookReady => (bool)api.GetProperty("CarrierHookReady").GetValue(null, null);

        public string CarrierHookStatus => (string)api.GetProperty("CarrierHookStatus").GetValue(null, null);

        /// <summary>Setter calls the product's hook saw (any unit, any writer, the product's own included).</summary>
        public int CarrierHookCalls => (int)api.GetProperty("CarrierHookCalls").GetValue(null, null);

        /// <summary>Carrier writes by other writers the product observed on units it owns.</summary>
        public int ForeignWritesObserved => (int)api.GetProperty("ForeignWritesObserved").GetValue(null, null);

        public bool ReachGuardReady => (bool)api.GetProperty("ReachGuardReady").GetValue(null, null);

        public string ReachGuardStatus => (string)api.GetProperty("ReachGuardStatus").GetValue(null, null);

        /// <summary>Attacks the product refused for vertical reach since load.</summary>
        public int AttackRefusals => (int)api.GetProperty("AttackRefusals").GetValue(null, null);

        /// <summary>AI path scores the reach guard measured with the mechanics distance (null on a product without it).</summary>
        public int? AiScoresCorrected => (int?)api.GetProperty("AiScoresCorrected")?.GetValue(null, null);
        public int? AiOptionsExcluded => (int?)api.GetProperty("AiOptionsExcluded")?.GetValue(null, null);

        public string LastAttackRefusal => (string)api.GetProperty("LastAttackRefusal").GetValue(null, null);

        public bool GroundHazardGuardReady => (bool)api.GetProperty("GroundHazardGuardReady").GetValue(null, null);

        public bool FlightSourcesReady => (bool)api.GetProperty("FlightSourcesReady").GetValue(null, null);

        public string FlightSourcesStatus => (string)api.GetProperty("FlightSourcesStatus").GetValue(null, null);

        public string[] FlightSourcesReport() => (string[])api.GetMethod("FlightSourcesReport").Invoke(null, null);

        private object Static(string name) => api.GetProperty(name, BindingFlags.Public | BindingFlags.Static).GetValue(null, null);

        /// <summary>Sprint 13: the Fly spell's state at library load (see FlightApi.FlySpellStatus and its neighbours).</summary>
        public string FlySpellStatus => (string)Static("FlySpellStatus");

        public string FlySpellRegistration => (string)Static("FlySpellRegistration");

        public bool SpellFlightOption => (bool)Static("SpellFlightOption");
        public bool? SpellOptionInFile => (bool?)api.GetProperty("SpellOptionInFile").GetValue(null, null);

        public bool FlySpellOffered => (bool)Static("FlySpellOffered");

        public string[] FlySpellOfferLists => (string[])Static("FlySpellOfferLists");

        public string[] FlySpellListOwners => (string[])Static("FlySpellListOwners");

        public string SetSpellFlightOption(bool on) => (string)Call("SetSpellFlightOption", on);

        public bool CallOfTheWildFlyVerified => (bool)Static("CallOfTheWildFlyVerified");

        public string[] FlySpellListed => (string[])Static("FlySpellListed");

        public string[] FlySpellUnlisted => (string[])Static("FlySpellUnlisted");

        public string FlySpellAbilityGuid => (string)Static("FlySpellAbilityGuid");
        public string MassFlyStatus => (string)Static("MassFlyStatus");
        public string MassFlyGuid => (string)Static("MassFlyGuid");

        public string FlySpellHooks => (string)Static("FlySpellHooks");

        public bool FlySpellTextPresent => (bool)Static("FlySpellTextPresent");

        public string ExistingFly => (string)Static("ExistingFly");

        public string ExistingFlyFacts => (string)Static("ExistingFlyFacts");

        public string[] FlyEffects(UnitEntityData unit) => (string[])Call("FlyEffects", unit);

        public bool FlyEffectIsFlightSource(UnitEntityData unit) => (bool)Call("FlyEffectIsFlightSource", unit);

        public string FlyCommandShown(UnitEntityData unit) => (string)Call("FlyCommandShown", unit);

        public string FlyDescentLast => (string)Static("FlyDescentLast");

        public int FlyDescentMovesRefused => (int)Static("FlyDescentMovesRefused");

        public int FlyDescentReleasedHelpless => (int)Static("FlyDescentReleasedHelpless");

        public int FlyDescentCompulsoryMovesKept => (int)Static("FlyDescentCompulsoryMovesKept");

        public bool FlyDescending(UnitEntityData unit) => (bool)Call("FlyDescending", unit);

        public int[] FlyEndsSeen => (int[])Static("FlyEndsSeen");

        public int AimLegCount => (int)Static("AimLegCount");

        public string ClickFlyCommand(UnitEntityData unit) => (string)Call("ClickFlyCommand", unit);

        public string StoreFlyCommandForTest(UnitEntityData unit, int index) => (string)Call("StoreFlyCommandForTest", unit, index);

        public int FlyCommandStoresRefused => (int)Static("FlyCommandStoresRefused");

        public string FlyCommandLastClick => (string)Static("FlyCommandLastClick");

        public int FlyCommandDropsRefused => (int)Static("FlyCommandDropsRefused");

        public int FlyCommandPlace(UnitEntityData unit, out bool overlay)
        {
            var args = new object[] { unit, false };
            int place = (int)api.GetMethod("FlyCommandPlace").Invoke(null, args);
            overlay = (bool)args[1];
            return place;
        }

        public int PanelStaleTermConfirmations => (int)Static("PanelStaleTermConfirmations");

        public bool FlySpellFlightAdmitted => (bool)Static("FlySpellFlightAdmitted");

        public string OrderTermsOf(UnitEntityData unit) => (string)Call("OrderTermsOf", unit);

        public float FlightSpeedOf(UnitEntityData unit) => (float)Call("FlightSpeedOf", unit);

        public bool FlyingOnSpell(UnitEntityData unit) => (bool)Call("FlyingOnSpell", unit);

        public int? FlySpellSpeedFeet(UnitEntityData unit) => (int?)Call("FlySpellSpeedFeet", unit);

        public string FlyCheckModifier(UnitEntityData unit) => (string)Call("FlyCheckModifier", unit);

        public string[] FlightSourceToggles() => (string[])api.GetMethod("FlightSourceToggles").Invoke(null, null);

        public string ActiveFlightSource(UnitEntityData unit) => (string)Call("ActiveFlightSource", unit);

        /// <summary>The routed sweep's cost on the current preview's route, with and without the fine stations (R2-F3; lab only).</summary>
        public string LabRouteCost(UnitEntityData unit) => (string)Call("LabRouteCost", unit);

        public string ActiveFlightSourceObservation(UnitEntityData unit) => (string)Call("ActiveFlightSourceObservation", unit);

        public string SourcedFlightOf(UnitEntityData unit) => (string)Call("SourcedFlightOf", unit);

        /// <summary>
        /// The source buff the unit's flight is bound to: its bound token resolved through the product's source registry
        /// (read through reflection; test instrumentation), or null when the flight holds no token or it no longer resolves.
        /// </summary>
        public object BoundSourceBuff(UnitEntityData unit)
        {
            string token = SourcedFlightOf(unit);
            return token == null ? null : SourceRegistry("BuffFor", token);
        }

        /// <summary>The source buff the product's registry finds active on the unit (the buff itself, for identity), or null.</summary>
        public object ActiveSourceBuff(UnitEntityData unit) => unit == null ? null : SourceRegistry("ActiveSource", unit);

        /// <summary>Every active, unsuppressed, verified recognized source buff on the unit, as the product's registry finds them (identity).</summary>
        public IEnumerable<object> ActiveSourceBuffs(UnitEntityData unit) =>
            unit == null ? Enumerable.Empty<object>() : ((System.Collections.IEnumerable)SourceRegistry("ActiveSources", unit)).Cast<object>();

        private object SourceRegistry(string method, object argument)
        {
            Type registry = api.Assembly.GetType("KingmakerFlight.Native.FlightSourceRegistry");
            MethodInfo found = registry?.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (found == null) throw new InvalidOperationException("FlightSourceRegistry." + method + " not found");
            return found.Invoke(null, new[] { argument });
        }

        // --- Sprint 07: maneuverability readings, profiles and the turn lifecycle ---
        public string[] ActiveSourceNames(UnitEntityData unit) => (string[])Call("ActiveSourceNames", unit);

        public bool PilotEnabled => (bool)api.GetProperty("PilotEnabled").GetValue(null, null);

        public string PilotOption(bool on) => (string)Call("PilotOption", on);

        public bool PilotOptionSaved => (bool)api.GetProperty("PilotOptionSaved").GetValue(null, null);

        public bool? PilotOptionInFile => (bool?)api.GetProperty("PilotOptionInFile").GetValue(null, null);

        public float[] AimPilotParts => (float[])api.GetProperty("AimPilotParts").GetValue(null, null);

        public int[] PilotCheckCounts => (int[])api.GetProperty("PilotCheckCounts").GetValue(null, null);

        public string PilotLastCheck => (string)api.GetProperty("PilotLastCheck").GetValue(null, null);

        public int PilotNativeMovesStopped => (int)api.GetProperty("PilotNativeMovesStopped").GetValue(null, null);

        public int PanelPlansDroppedAtTurn => (int)api.GetProperty("PanelPlansDroppedAtTurn").GetValue(null, null);

        public string PanelLastPlanDroppedFor => (string)api.GetProperty("PanelLastPlanDroppedFor").GetValue(null, null);

        public int[] PilotGuardCounts => (int[])api.GetProperty("PilotGuardCounts").GetValue(null, null);

        public float[] TravelPriorOf(UnitEntityData unit) => (float[])Call("TravelPriorOf", unit);

        public float[] TravelHeadingOf(UnitEntityData unit) => (float[])Call("TravelHeadingOf", unit);

        public int[] AimPilotBendVertices => (int[])api.GetProperty("AimPilotBendVertices").GetValue(null, null);

        public string PilotTurnNote(UnitEntityData unit) => (string)Call("PilotTurnNote", unit);

        public string PilotClimbNote(UnitEntityData unit, float target) => (string)Call("PilotClimbNote", unit, target);

        public int BendCharges => (int)api.GetProperty("BendCharges").GetValue(null, null);

        public float BendChargedMetres => (float)api.GetProperty("BendChargedMetres").GetValue(null, null);

        public float[] TravelOf(UnitEntityData unit) => (float[])Call("TravelOf", unit);

        public string SustainOf(UnitEntityData unit) => (string)Call("SustainOf", unit);

        public string SetPilot(bool on) => (string)Call("SetPilot", on);

        public int?[] FlyReadingParts(UnitEntityData unit) => (int?[])Call("FlyReadingParts", unit);

        public string ChosenSourceName(UnitEntityData unit) => (string)Call("ChosenSourceName", unit);

        public string ManeuverProfileName(UnitEntityData unit) => (string)Call("ManeuverProfileName", unit);

        public int? FlyArmorCheckPenalty(UnitEntityData unit) => (int?)Call("FlyArmorCheckPenalty", unit);

        public int? FlyModifierTotal(UnitEntityData unit) => (int?)Call("FlyModifierTotal", unit);

        public string FlyModifierText(UnitEntityData unit) => (string)Call("FlyModifierText", unit);

        /// <summary>The unit's real-time round and lockout, "elapsed|start|now|locked" (Sprint 18, Codex R3), or null before that build.</summary>
        public string PilotRoundOf(UnitEntityData unit) => api.GetMethod("PilotRoundOf") == null ? null : (string)Call("PilotRoundOf", unit);

        public string FlyReadingsNote(UnitEntityData unit) => (string)Call("FlyReadingsNote", unit);

        public float? NormalMoveMetres(UnitEntityData unit) => (float?)Call("NormalMoveMetres", unit);

        public bool TurnLifecycleReady => (bool)api.GetProperty("TurnLifecycleReady").GetValue(null, null);

        public string TurnLifecycleStatus => (string)api.GetProperty("TurnLifecycleStatus").GetValue(null, null);

        public string[] TurnLifecycleEntries() => (string[])Call("TurnLifecycleEntries");

        public int[] TurnLifecycleCounts() => (int[])Call("TurnLifecycleCounts");

        public long TurnSerialOf(object turn) => (long)Call("TurnSerialOf", turn);

        public long FlightSerialOf(UnitEntityData unit) => (long)Call("FlightSerialOf", unit);

        public long EventsRecorded => (long)api.GetProperty("EventsRecorded").GetValue(null, null);

        /// <summary>The product's hover stance switch (FlightApi.HoverPoseEnabled).</summary>
        public bool HoverPoseEnabled
        {
            get => (bool)api.GetProperty("HoverPoseEnabled").GetValue(null, null);
            set => api.GetProperty("HoverPoseEnabled").SetValue(null, value, null);
        }

        public string HoverPoseStatus(UnitEntityData unit) => (string)Call("HoverPoseStatus", unit);

        public long HoverPoseFrames => (long)api.GetProperty("HoverPoseFrames").GetValue(null, null);

        public int HoverPoseRigs => (int)api.GetProperty("HoverPoseRigs").GetValue(null, null);

        public string HoverPoseBoneOwnership(UnitEntityData unit) => (string)Call("HoverPoseBoneOwnership", unit);

        /// <summary>The product's developer override (see FlightApi.AllowUnsourcedFlight).</summary>
        public bool AllowUnsourcedFlight
        {
            get => (bool)api.GetProperty("AllowUnsourcedFlight").GetValue(null, null);
            set => api.GetProperty("AllowUnsourcedFlight").SetValue(null, value, null);
        }

        public string GroundHazardGuardStatus => (string)api.GetProperty("GroundHazardGuardStatus").GetValue(null, null);

        public int GroundHazardExclusions => (int)api.GetProperty("GroundHazardExclusions").GetValue(null, null);

        public string[] GroundHazardGuids => (string[])api.GetProperty("GroundHazardGuids").GetValue(null, null);

        /// <summary>The product's structured outcome of one control command (a boxed ControlResult).</summary>
        public object CommandOutcome(UnitEntityData unit, string command) => Call("CommandOutcome", unit, command);

        /// <summary>The product's refused attacks: "attackerId|targetId|commandId|player|reason".</summary>
        public string[] AttackRefusalLog => (string[])api.GetProperty("AttackRefusalLog").GetValue(null, null);

        /// <summary>The message the product's player display shows now (null when none).</summary>
        public string PlayerMessage => (string)api.GetProperty("PlayerMessage").GetValue(null, null);

        /// <summary>Sprint 16: a property an earlier product may not have (the comparison build reports null, never throws).</summary>
        public object Optional(string name) => api.GetProperty(name)?.GetValue(null, null);

        // S23: the Falling option and the falls' counts (null where this build has none).
        public string SetFallingOption(bool on) => api.GetMethod("SetFallingOption") == null ? "no Falling option in this build" : (string)Call("SetFallingOption", on);
        public bool FallingOption => (bool?)Optional("FallingOption") ?? false;
        public int[] FallCounts => Optional("FallCounts") as int[];
        public string LastFall => (string)Optional("LastFall");
        public Type ProductType(string name) => api.Assembly.GetType(name);

        // S25: a flyer's spell speed (Overland Flight or Fly), null where this build has none.
        public float? FlySpellSpeedOf(UnitEntityData unit) => api.GetMethod("FlySpellSpeedOf") == null ? null : (float?)Call("FlySpellSpeedOf", unit);

        // S22: the formation slot a unit's order holds (null without one, or where this build has no such reading).
        public UnityEngine.Vector3? LegSlotOf(UnitEntityData unit)
        {
            var method = api.GetMethod("LegSlotOf", new[] { typeof(UnitEntityData) });
            return method == null ? null : (UnityEngine.Vector3?)method.Invoke(null, new object[] { unit });
        }

        // S21: a per-character counter of the product's (null where this build has none).
        public int? CountFor(string name, UnitEntityData unit)
        {
            var method = api.GetMethod(name, new[] { typeof(UnitEntityData) });
            return method == null ? (int?)null : (int)method.Invoke(null, new object[] { unit });
        }

        /// <summary>Sprint 16 continuation (R16, R23): the teleport height pin as drawn.</summary>
        public string TeleportAimState => (string)Optional("TeleportAimState");

        /// <summary>R23: a raw keyboard and mouse sample in place of the devices (KeyCode values), and giving them back.</summary>
        public void SetRawInput(float x, float y, int[] held, int[] pressed, bool leftHeld, bool leftPressed, bool focused) =>
            Call("SetRawInput", x, y, held, pressed, leftHeld, leftPressed, focused);

        public void ClearRawInput() => Call("ClearRawInput");

        /// <summary>Sprint 17 (S17-5): the product's per-system cost sample, opened and closed around a window.</summary>
        public void StartFrameCost() => Call("StartFrameCost");

        public void StopFrameCost() => Call("StopFrameCost");

        /// <summary>Stores the product's transpiled setter gate saw (any unit, any writer).</summary>
        public int CarrierStoresGated => (int)api.GetProperty("CarrierStoresGated").GetValue(null, null);

        /// <summary>The product's own stores its gate withheld to keep another writer's value.</summary>
        public int CarrierStoresWithheld => (int)api.GetProperty("CarrierStoresWithheld").GetValue(null, null);

        public string TryTakeOff(UnitEntityData unit, float altitude) => (string)Call("TryTakeOff", unit, altitude);

        public string TrySetAltitude(UnitEntityData unit, float altitude) => (string)Call("TrySetAltitude", unit, altitude);

        public bool Land(UnitEntityData unit) => (bool)Call("Land", unit);

        public float? OwnedAltitude(UnitEntityData unit) => (float?)Call("OwnedAltitude", unit);

        public string[] RecentEvents() => (string[])Call("RecentEvents");

        /// <summary>A player control command ("ascend", "descend", "land") through the same path as the product's keys.</summary>
        public string Command(UnitEntityData unit, string command) => (string)Call("Command", unit, command);

        /// <summary>Key commands the product handled since load.</summary>
        public int HandledKeys => (int)api.GetProperty("HandledKeys").GetValue(null, null);

        /// <summary>The flight keys' own handler for the current selection, without key delivery (FlightApi.KeyCommand).</summary>
        public bool KeyCommand(string command) => (bool)Call("KeyCommand", command);

        /// <summary>The lines the product's altitude readout drew most recently.</summary>
        public string[] ReadoutLines() => (string[])Call("ReadoutLines");

        /// <summary>The left edge the readout was last drawn at, in screen pixels (FlightApi.ReadoutLeft).</summary>
        public float ReadoutLeft => (float)api.GetProperty("ReadoutLeft").GetValue(null, null);

        /// <summary>Whether the product's flight panel is shown.</summary>
        public bool PanelVisible => (bool)api.GetProperty("PanelVisible").GetValue(null, null);

        /// <summary>Whether the panel's objects exist in the scene at all, shown or hidden (FlightApi.PanelBuilt).</summary>
        public bool PanelBuilt => (bool)api.GetProperty("PanelBuilt").GetValue(null, null);

        /// <summary>The diagnostic flight panel for mouse and keyboard (FlightApi.DiagnosticPanel; default off).</summary>
        public bool DiagnosticPanel
        {
            get => (bool)api.GetProperty("DiagnosticPanel").GetValue(null, null);
            set => api.GetProperty("DiagnosticPanel").SetValue(null, value, null);
        }

        /// <summary>The flight panel's text and buttons, top to bottom.</summary>
        public string[] PanelLines => (string[])api.GetProperty("PanelLines").GetValue(null, null);

        /// <summary>The unique id of the character the panel shows, or null.</summary>
        public string PanelUnitId => (string)api.GetProperty("PanelUnitId").GetValue(null, null);

        /// <summary>The panel's planned altitude, or null.</summary>
        public float? PanelPlannedAltitude => (float?)api.GetProperty("PanelPlannedAltitude").GetValue(null, null);
        public int PanelUnseenConfirmations => (int)api.GetProperty("PanelUnseenConfirmations").GetValue(null, null);

        /// <summary>The panel actions taken so far (button: message).</summary>
        public string[] PanelActions => (string[])api.GetProperty("PanelActions").GetValue(null, null);

        /// <summary>A panel button's screen rectangle (xMin, yMin, xMax, yMax; origin bottom left), or null.</summary>
        public float[] PanelButtonRect(string name) => (float[])Call("PanelButtonRect", name);

        /// <summary>Invokes a panel button's own click handler (no mouse event); false when it is not shown or not interactable.</summary>
        public bool PanelPress(string name) => (bool)Call("PanelPress", name);

        /// <summary>The panel's quote for its plan (see FlightApi.PanelQuote), or null.</summary>
        public float[] PanelQuote() => (float[])Call("PanelQuote");

        /// <summary>The game is in its gamepad mode and its gamepad input exists (FlightApi.GamepadAvailable).</summary>
        public bool GamepadAvailable => (bool)api.GetProperty("GamepadAvailable").GetValue(null, null);

        /// <summary>Flight's gamepad mode is open.</summary>
        public bool GamepadModeOpen => (bool)api.GetProperty("GamepadModeOpen").GetValue(null, null);

        /// <summary>Gamepad presses Flight handled, oldest first ("source: button -> action").</summary>
        public string[] GamepadHandled => (string[])api.GetProperty("GamepadHandled").GetValue(null, null);

        /// <summary>The product's direct API exercise of one gamepad button (no gamepad input); returns the panel action.</summary>
        public string GamepadPress(string button) => (string)Call("GamepadPress", button);

        /// <summary>Whether Flight's gamepad layer is on the game's input stack (FlightApi.GamepadLayerHeld).</summary>
        public bool GamepadLayerHeld => (bool)api.GetProperty("GamepadLayerHeld").GetValue(null, null);

        /// <summary>Toggles the product through the loader, as the UMM window does (OnToggle).</summary>
        public void SetEnabled(bool enabled) => Entry.Active = enabled;

        /// <summary>The unload callback the product registered with the loader (declaring type and method), or null.</summary>
        public string UnloadCallbackName => Entry.OnUnload == null ? null : Entry.OnUnload.Method.DeclaringType?.FullName + "." + Entry.OnUnload.Method.Name;

        /// <summary>
        /// Invokes the unload callback the product registered with the loader exactly as the loader does when it unloads
        /// the mod (<c>OnUnload(modEntry)</c>) and returns the callback's result (false: the product refused to unload).
        /// Afterwards the product is inert.
        /// </summary>
        public bool InvokeRegisteredUnload()
        {
            Func<UnityModManager.ModEntry, bool> callback = Entry.OnUnload;
            if (callback == null) throw new InvalidOperationException("KingmakerFlight registered no unload callback with the loader.");
            return callback(Entry);
        }

        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private Type Registry => Assembly.GetType("KingmakerFlight.Native.FlightSourceRegistry", true);

        private Type Sources => Assembly.GetType("KingmakerFlight.Core.FlightSources", true);

        /// <summary>The product's component signatures for a fact (the form its source identity rule compares).</summary>
        public List<string> SourceSignatures(BlueprintUnitFact fact) => (List<string>)Invoke(Registry.GetMethod("Signatures", AnyStatic), fact);

        /// <summary>Whether the GUID is one of the product's recognized flight source buffs.</summary>
        public bool IsRecognizedSourceGuid(string guid) => Invoke(Sources.GetMethod("ByBuffGuid", AnyStatic), guid) != null;

        /// <summary>
        /// The product's own identity verdict for the blueprint the library holds under a recognized source GUID (null: it
        /// is that source; otherwise why not), through the registry's identity rule.
        /// </summary>
        public string SourceMismatch(string guid, BlueprintScriptableObject current, List<string> signatures)
        {
            object source = Invoke(Sources.GetMethod("ByBuffGuid", AnyStatic), guid);
            if (source == null) return "not a recognized flight source";
            return (string)Invoke(Registry.GetMethod("Identify", AnyStatic), source, current, signatures);
        }

        public bool WingsActionReady => (bool)api.GetProperty("WingsActionReady").GetValue(null, null);

        public string WingsActionStatus => (string)api.GetProperty("WingsActionStatus").GetValue(null, null);

        public int WingsClicksHandled => (int)api.GetProperty("WingsClicksHandled").GetValue(null, null);

        /// <summary>Clicks the Fly command handled (its own counter, read from the product's type: a fresh click is counted even when its text repeats).</summary>
        public int FlyCommandClicksHandled =>
            (int)api.Assembly.GetType("KingmakerFlight.Native.FlyActionBar", true).GetProperty("ClicksHandled", BindingFlags.Public | BindingFlags.Static).GetValue(null, null);

        public string WingsLastClick => (string)api.GetProperty("WingsLastClick").GetValue(null, null);

        public int WingsHeldSelectionRefusals => (int)api.GetProperty("WingsHeldSelectionRefusals").GetValue(null, null);

        public int WingsHeldChangeRefusals => (int)api.GetProperty("WingsHeldChangeRefusals").GetValue(null, null);

        public string WingsHint(UnitEntityData unit) => (string)Call("WingsHint", unit);

        public string WingsHoverHint => (string)api.GetProperty("WingsHoverHint").GetValue(null, null);

        public string WingsLastDrawnHint => (string)api.GetProperty("WingsLastDrawnHint").GetValue(null, null);

        public int WingsLastDrawnFrame => (int)api.GetProperty("WingsLastDrawnFrame").GetValue(null, null);

        public bool WingsTakeoffPending(UnitEntityData unit) => (bool)Call("WingsTakeoffPending", unit);

        public bool AimReady => (bool)api.GetProperty("AimReady").GetValue(null, null);

        public string AimStatus => (string)api.GetProperty("AimStatus").GetValue(null, null);

        public void AimInject(bool modifier, float x, float y, bool confirmPressed, bool confirmHeld, bool cancel, bool overUi, float[] ground) =>
            Call("AimInject", modifier, x, y, confirmPressed, confirmHeld, cancel, overUi, ground);

        public bool DestinationControls => (bool)api.GetProperty("DestinationControlsEnabled").GetValue(null, null);
        public long DestinationGeneration => (long)api.GetProperty("DestinationGeneration").GetValue(null, null);
        public bool DestinationExplicit => (bool)api.GetProperty("DestinationExplicit").GetValue(null, null);
        public void SetDestinationControls(bool enabled) => Call("SetDestinationControls", enabled);
        public void DestinationInject(float x, float y, float[] ground, int wheel, int pages, bool ctrl, bool shift, bool ui, bool focused,
            bool click, bool mouseHeld, bool enter, bool enterHeld, bool escape, bool escapeHeld) =>
            Call("DestinationInject", x, y, ground, wheel, pages, ctrl, shift, ui, focused, click, mouseHeld, enter, enterHeld, escape, escapeHeld, false);

        public int AimInjectedFrames => (int)api.GetProperty("AimInjectedFrames").GetValue(null, null);

        public int AimGameFrames => (int)api.GetProperty("AimGameFrames").GetValue(null, null);

        public bool AimActive => (bool)api.GetProperty("AimActive").GetValue(null, null);

        // FINAL R1-F3: empty AI-only interruptions Flight left alone, since load (0 where this build has no such count).
        public int EmptyInterruptsIgnored => (int?)Optional("EmptyInterruptsIgnored") ?? 0;

        public float? AimTarget => (float?)api.GetProperty("AimTarget").GetValue(null, null);

        public float? AimRouteMetres => (float?)api.GetProperty("AimRouteMetres").GetValue(null, null);

        public float[] AimGround => (float[])api.GetProperty("AimGround").GetValue(null, null);

        public string AimSequenceName => (string)api.GetProperty("AimSequenceName").GetValue(null, null);

        public float? AimCostMetres => (float?)api.GetProperty("AimCostMetres").GetValue(null, null);

        public bool AimAllowed => (bool)api.GetProperty("AimAllowed").GetValue(null, null);

        public string AimLabel => (string)api.GetProperty("AimLabel").GetValue(null, null);

        public bool AimCapturing => (bool)api.GetProperty("AimCapturing").GetValue(null, null);

        public bool AimDescentPending => (bool)api.GetProperty("AimDescentPending").GetValue(null, null);

        public bool AimCommitPending => (bool)api.GetProperty("AimCommitPending").GetValue(null, null);

        public int AimOrdersSuperseded => (int)api.GetProperty("AimOrdersSuperseded").GetValue(null, null);

        public string AimLastSuperseded => (string)api.GetProperty("AimLastSuperseded").GetValue(null, null);

        /// <summary>Calls on a command list that was not the character's own, which end no order (FlightApi.AimForeignListCalls).</summary>
        public int AimForeignListCalls => (int)api.GetProperty("AimForeignListCalls").GetValue(null, null);

        /// <summary>Whether a confirmed click's Ctrl press is still held as Flight's (FlightApi.AimHeldAfterConfirm).</summary>
        public bool AimHeldAfterConfirm => (bool?)api.GetProperty("AimHeldAfterConfirm")?.GetValue(null, null) ?? false; // false on a build without it

        /// <summary>
        /// The flight keys' own handler for the selection (FlightApi.KeyCommand: the command and the message the key
        /// shows, without key delivery), or null on a build that has no such entry.
        /// </summary>
        public bool? TryKeyCommand(string command)
        {
            System.Reflection.MethodInfo entry = api.GetMethod("KeyCommand", new[] { typeof(string) });
            return entry == null ? (bool?)null : (bool)entry.Invoke(null, new object[] { command });
        }

        /// <summary>How the aim's last route search was answered, and the counts by kind (FlightApi.AimRouteDelivery, AimRouteDeliveries); null on a build without them.</summary>
        public string AimRouteDelivery => (string)api.GetProperty("AimRouteDelivery")?.GetValue(null, null);

        public string AimRouteDeliveries => (string)api.GetProperty("AimRouteDeliveries")?.GetValue(null, null);

        /// <summary>Frames on which the camera's screen-edge reading was set aside for an aim being shaped (FlightApi.AimEdgeScrollsHeld).</summary>
        public int AimEdgeScrollsHeld => (int)api.GetProperty("AimEdgeScrollsHeld").GetValue(null, null);

        /// <summary>Aimed orders whose click or arrival height change a newer height command ended (FlightApi.AimHeightSupersessions).</summary>
        public int AimHeightSupersessions => (int)api.GetProperty("AimHeightSupersessions").GetValue(null, null);

        /// <summary>Where the altitude readout was last drawn (x, y, width, height from the top left), and on which frame.</summary>
        public float[] ReadoutRect => (float[])api.GetProperty("ReadoutRect").GetValue(null, null);

        public int ReadoutFrame => (int)api.GetProperty("ReadoutFrame").GetValue(null, null);

        public int AimSegmentsIssued => (int)api.GetProperty("AimSegmentsIssued").GetValue(null, null);

        public int AimMovesStoppedWithTheirOrder => (int)api.GetProperty("AimMovesStoppedWithTheirOrder").GetValue(null, null);

        public int AimOrdersEndedByRelease => (int)api.GetProperty("AimOrdersEndedByRelease").GetValue(null, null);

        public int AreaUnloadsHandled => (int)api.GetProperty("AreaUnloadsHandled").GetValue(null, null);

        public string LastAreaUnload => (string)api.GetProperty("LastAreaUnload").GetValue(null, null);

        public float? AimOffset => (float?)api.GetProperty("AimOffset").GetValue(null, null);

        public float[] AimLabelRect => (float[])api.GetProperty("AimLabelRect").GetValue(null, null);

        public int AimLabelFrame => (int)api.GetProperty("AimLabelFrame").GetValue(null, null);

        public string AimLastOrder => (string)api.GetProperty("AimLastOrder").GetValue(null, null);

        public int AimOrdersCommitted => (int)api.GetProperty("AimOrdersCommitted").GetValue(null, null);
        public int FormationSubmissions => (int)api.GetProperty("FormationSubmissions").GetValue(null, null);

        public int AimOrdersRefused => (int)api.GetProperty("AimOrdersRefused").GetValue(null, null);

        public int AimPointerTicksHeld => (int)api.GetProperty("AimPointerTicksHeld").GetValue(null, null);

        public bool AimPointerHeldOnFrame(int frame) => (bool)Call("AimPointerHeldOnFrame", frame);

        public string AimLegState => (string)api.GetProperty("AimLegState").GetValue(null, null);

        public string AimRouteState => (string)api.GetProperty("AimRouteState").GetValue(null, null);

        /// <summary>Route searches the aim has asked of the game since load (FlightAim.RouteRequests).</summary>
        public int AimRouteRequests => (int)api.GetProperty("AimRouteRequests").GetValue(null, null);
        public int AimPreviewRequests => (int)api.GetProperty("AimPreviewRequests").GetValue(null, null);

        public string AimLastMoveState => (string)api.GetProperty("AimLastMoveState").GetValue(null, null);

        public bool AimPreviewDrawn => (bool)api.GetProperty("AimPreviewDrawn").GetValue(null, null);

        /// <summary>The preview as drawn (Sprint 06): route line points on screen, footprint, aerial endpoint, refusal colour.</summary>
        public int AimRouteLinePoints => (int)api.GetProperty("AimRouteLinePoints").GetValue(null, null);

        public float[] AimFootprint => (float[])api.GetProperty("AimFootprint").GetValue(null, null);

        public float[] AimEndpoint => (float[])api.GetProperty("AimEndpoint").GetValue(null, null);

        public bool AimDrawnRefused => (bool)api.GetProperty("AimDrawnRefused").GetValue(null, null);

        /// <summary>The last combined order's trajectory state, final correction, worst error, and the glides a height command ended (Sprint 08).</summary>
        public string AimGlideState => (string)api.GetProperty("AimGlideState")?.GetValue(null, null);

        public float? AimLastGlideFinalCorrection => (float?)api.GetProperty("AimLastGlideFinalCorrection")?.GetValue(null, null);

        public float? AimLastGlideWorstError => (float?)api.GetProperty("AimLastGlideWorstError")?.GetValue(null, null);

        public int AimGlidesSuperseded => (int)(api.GetProperty("AimGlidesSuperseded")?.GetValue(null, null) ?? 0);

        /// <summary>A continuous order's account in turn-based combat, the extra charged since load, and the last order's residual (Sprint 08).</summary>
        public string AimGlideChargeState => (string)api.GetProperty("AimGlideChargeState")?.GetValue(null, null);

        public float AimGlideChargedMetres => (float)(api.GetProperty("AimGlideChargedMetres")?.GetValue(null, null) ?? 0f);

        public float? AimLastGlideResidual => (float?)api.GetProperty("AimLastGlideResidual")?.GetValue(null, null);

        /// <summary>Altitude writes made by combined orders' trajectories since load.</summary>
        public int TrajectoryWrites => (int)(api.GetProperty("TrajectoryWrites")?.GetValue(null, null) ?? 0);

        /// <summary>What the preview is drawn as now ("allowed", "neutral" or "refused"), or null when the product does not say (before S08).</summary>
        public string AimDrawnState => (string)api.GetProperty("AimDrawnState")?.GetValue(null, null);

        /// <summary>
        /// The preview's endpoint ring as its own LineRenderer shows it now, read through reflection (test instrumentation;
        /// the product is not changed): present, active (enabled and in the hierarchy), its point count and its painted
        /// start colour. Null when the preview marker or its ring cannot be found.
        /// </summary>
        public RingReading AimPreviewRing
        {
            get
            {
                try
                {
                    object marker = api.Assembly.GetType("KingmakerFlight.Native.FlightAim")?.GetField("previewMarker", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
                    if (marker == null) return new RingReading();
                    var ring = marker.GetType().GetField("ring", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(marker) as UnityEngine.LineRenderer;
                    if (ring == null) return null;
                    UnityEngine.Color c = ring.startColor;
                    return new RingReading { Present = true, Active = ring.enabled && ring.gameObject.activeInHierarchy, Points = ring.positionCount, R = c.r, G = c.g, B = c.b };
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Whether the native move of the unit's pending Flight order has finished (its UnitMoveTo command), read through
        /// reflection as the harness sees it, outside the product's own frame; null when there is no pending order or move.
        /// </summary>
        public bool? AimMoveFinished(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            try
            {
                Type aim = api.Assembly.GetType("KingmakerFlight.Native.FlightAim");
                var legs = aim?.GetField("legs", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as System.Collections.IDictionary;
                if (legs == null || unit == null || !legs.Contains(unit.UniqueId)) return null;
                object leg = legs[unit.UniqueId];
                object move = leg.GetType().GetField("Move", BindingFlags.Public | BindingFlags.Instance)?.GetValue(leg);
                return move == null ? (bool?)null : (bool)move.GetType().GetProperty("IsFinished").GetValue(move, null);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The endpoint ring's renderer as read at one moment.</summary>
        public sealed class RingReading
        {
            public bool Present, Active;
            public int Points;
            public float R, G, B;
        }

        /// <summary>Whether the product reports its drawn state at all (from S08): without it, the refusal colour is all there is.</summary>
        public bool ReportsAimDrawnState => api.GetProperty("AimDrawnState") != null;

        /// <summary>How often the product asks again for a route search another search displaced (AimRoute.MaxAskAgain; 4 when not found).</summary>
        public int AimRouteRetryLimit
        {
            get
            {
                object value = api.Assembly.GetType("KingmakerFlight.Core.AimRoute")?.GetField("MaxAskAgain", BindingFlags.Public | BindingFlags.Static)?.GetRawConstantValue();
                return value is int limit ? limit : 4;
            }
        }

        /// <summary>The aim's recent trace lines (frame, actor, target, route request, response, reason, drawn state), or null before S08.</summary>
        public string[] AimTrace => (string[])api.GetProperty("AimTrace")?.GetValue(null, null);

        /// <summary>The committed order's confirmation marker (its aerial endpoint while shown), how many were shown, why the last ended.</summary>
        public float[] AimOrderMarker => (float[])api.GetProperty("AimOrderMarker").GetValue(null, null);

        public int AimOrderMarkersShown => (int)api.GetProperty("AimOrderMarkersShown").GetValue(null, null);

        public string AimLastOrderMarkerEnd => (string)api.GetProperty("AimLastOrderMarkerEnd").GetValue(null, null);

        public bool AimPreviewObjectsExist => (bool)api.GetProperty("AimPreviewObjectsExist").GetValue(null, null);

        /// <summary>Arrivals settled against their order's approval, and the last one (FlightApi.Settlements, LastSettlement).</summary>
        public int Settlements => (int)api.GetProperty("Settlements").GetValue(null, null);

        public string LastSettlement => (string)api.GetProperty("LastSettlement").GetValue(null, null);

        /// <summary>The product's API type (for a test's own instrumentation of it).</summary>
        public Type ApiType => api;

        /// <summary>The markers and the route line as their line renderers draw them now (FlightApi.AimPreviewLive and its siblings).</summary>
        public float[] AimPreviewLive => (float[])api.GetProperty("AimPreviewLive").GetValue(null, null);
        public float[] AimPreviewGuide => (float[])Static("AimPreviewGuide");

        public float[] AimOrderMarkerLive => (float[])api.GetProperty("AimOrderMarkerLive").GetValue(null, null);

        public float[] AimRouteLineLive => (float[])api.GetProperty("AimRouteLineLive").GetValue(null, null);

        public float[] AimPreviewRoute => (float[])api.GetProperty("AimPreviewRoute").GetValue(null, null);

        public float[] AimLastCommittedRoute => (float[])api.GetProperty("AimLastCommittedRoute").GetValue(null, null);

        public float[] AimLastSubmittedPath => (float[])api.GetProperty("AimLastSubmittedPath").GetValue(null, null);

        /// <summary>Whether the product offers its own source diagnosis (absent before S05-1).</summary>
        public bool HasSourceDiagnosis => api.GetMethod("SourceDiagnosis", BindingFlags.Public | BindingFlags.Static) != null;

        public string SourceDiagnosis(UnitEntityData unit) => (string)Call("SourceDiagnosis", unit);

        private static object Invoke(MethodInfo method, params object[] args)
        {
            try
            {
                return method.Invoke(null, args);
            }
            catch (TargetInvocationException exception)
            {
                throw exception.InnerException ?? exception;
            }
        }

        private object Call(string name, params object[] args)
        {
            try
            {
                return api.GetMethod(name, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);
            }
            catch (TargetInvocationException exception)
            {
                throw exception.InnerException ?? exception;
            }
        }
    }
}
