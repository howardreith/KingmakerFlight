using Kingmaker.PubSubSystem;
using KingmakerFlight.Core;
using KingmakerFlight.Native;
using UnityModManagerNet;

namespace KingmakerFlight
{
    /// <summary>Unity Mod Manager entry point. Owns the flight controller's lifetime and every release path.</summary>
    public static class Main
    {
        // The shipped configuration (FlightDefaults, in Core, where the offline tests pin it).
        internal static AltitudeLimits Limits => FlightDefaults.Limits;

        internal static float TakeoffAltitude => FlightDefaults.TakeoffAltitude;

        internal const float Step = FlightDefaults.Step;

        private static UnityModManager.ModEntry entry;
        private static AreaWatcher areaWatcher;

        /// <summary>The saved options (defaults when none were saved or they could not be read).</summary>
        internal static FlightSettings Settings { get; private set; } = new FlightSettings();

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            entry = modEntry;
            try { Settings = UnityModManager.ModSettings.Load<FlightSettings>(modEntry) ?? new FlightSettings(); }
            catch (System.Exception exception)
            {
                Settings = new FlightSettings();
                Log("The saved options could not be read; defaults are used: " + exception.Message);
            }

            // First, before gameplay compiles any caller of the carrier's setter (see CarrierWriteHook).
            CarrierWriteHook.Install(modEntry.Info.Id);
            FlightPersistence.Install(modEntry.Info.Id);
            Log("Carrier write hook: " + CarrierWriteHook.Status + ".");
            FloorGuard.Install(modEntry.Info.Id);
            Log("Flight support: " + FloorGuard.Status + ".");
            ReachGuard.Install(modEntry.Info.Id);
            Log("Attack reach guard: " + ReachGuard.Status + ".");
            GroundHazardGuard.Install(modEntry.Info.Id);
            Log("Ground hazard guard: " + GroundHazardGuard.Status + ".");
            WingsActionBar.Install(modEntry.Info.Id);
            Log("Wings action: " + WingsActionBar.Status + ".");
            FlyActionBar.Install(modEntry.Info.Id);
            Log("Fly command: " + FlyActionBar.Status + ".");
            FlyDescent.Subscribe();
            FlightAim.Install(modEntry.Info.Id);
            DestinationBindings.Install(modEntry.Info.Id);
            Log("Flight aim: " + FlightAim.Status + ".");
            TurnLifecycle.Install(modEntry.Info.Id);
            Log("Turn lifecycle: " + TurnLifecycle.Status + ".");
            FlySpell.Install(modEntry.Info.Id);
            modEntry.OnToggle = OnToggle;
            modEntry.OnUnload = OnUnload;
            modEntry.OnGUI = OnGUI;
            modEntry.OnSaveGUI = OnSaveGUI;
            Enable(); // UMM also calls OnToggle(true) for an enabled mod; Enable is idempotent.
            // The saved pilot option, applied at load (out of combat, nobody airborne): refused, it is saved off again.
            if (Settings.ManeuverabilityPilot)
            {
                string refusal = FlightApi.SetPilot(true);
                if (refusal != null)
                {
                    Settings.ManeuverabilityPilot = false;
                    SaveSettings();
                    Log("The maneuverability pilot option could not be applied at load (" + refusal + "); it is off.");
                }
            }

            return true;
        }

        /// <summary>The last refusal of the pilot option, shown under it until the next change.</summary>
        private static string pilotOptionRefusal;

        /// <summary>
        /// The mod manager's pilot option: turns the pilot on or off and saves the choice, or returns why it cannot be
        /// changed now (in combat, someone airborne, an order under way), changing nothing.
        /// </summary>
        internal static string SetPilotOption(bool on)
        {
            string refusal = FlightApi.SetPilot(on);
            if (refusal == null)
            {
                Settings.ManeuverabilityPilot = on;
                SaveSettings(); // saved at once, not only when the mod manager's window closes
            }

            pilotOptionRefusal = refusal;
            return refusal;
        }

        private static void SaveSettings()
        {
            if (entry == null) return;
            try { Settings.Save(entry); }
            catch (System.Exception exception) { Log("The options could not be saved: " + exception.Message); }
        }

        /// <summary>The pilot option as written in the settings file (tests): true, false, or null when absent or unreadable.</summary>
        internal static bool? PilotOptionInFile() => SavedOption(nameof(FlightSettings.ManeuverabilityPilot));

        internal static bool? SpellOptionInFile() => SavedOption(nameof(FlightSettings.SpellFlight));

        private static bool? SavedOption(string name)
        {
            try
            {
                string path = System.IO.Path.Combine(entry.Path, "Settings.xml");
                if (!System.IO.File.Exists(path)) return null;
                var match = System.Text.RegularExpressions.Regex.Match(System.IO.File.ReadAllText(path), "<" + name + ">(true|false)</" + name + ">");
                return match.Success ? match.Groups[1].Value == "true" : (bool?)null;
            }
            catch (System.Exception)
            {
                return null;
            }
        }

        internal static void Log(string message) => entry?.Logger.Log(message);

        // The mod manager's options for Flight: routine flight never needs this window.
        private static void OnGUI(UnityModManager.ModEntry modEntry)
        {
            bool shown = UnityEngine.GUILayout.Toggle(Settings.DiagnosticPanel, " " + PanelDisplay.DiagnosticLabel);
            if (shown != Settings.DiagnosticPanel)
            {
                SetDiagnosticPanel(shown);
                Log("Diagnostic flight panel " + (shown ? "shown" : "hidden") + " (mod manager option).");
            }

            bool destinations = UnityEngine.GUILayout.Toggle(Settings.DestinationControls, " Experimental destination controls (mouse, keyboard and gamepad)");
            if (destinations != Settings.DestinationControls) SetDestinationControls(destinations);
            if (!FlightAim.DestinationReady)
                UnityEngine.GUILayout.Label("Destination controls unavailable. PageUp and PageDown use the original altitude controls.");

            bool pilot = UnityEngine.GUILayout.Toggle(FlightApi.PilotEnabled, " " + PilotOptionLabel);
            if (pilot != FlightApi.PilotEnabled) SetPilotOption(pilot);
            if (pilotOptionRefusal != null) UnityEngine.GUILayout.Label("    Not changed: " + pilotOptionRefusal + ".");

            bool spell = UnityEngine.GUILayout.Toggle(Settings.SpellFlight, " " + SpellFlightOptionLabel);
            if (spell != Settings.SpellFlight) SetSpellFlightOption(spell);
            if (FlySpell.Registration == FlySpellRegistration.Withheld || FlySpell.Registration == FlySpellRegistration.Refused
                || FlySpell.Registration == FlySpellRegistration.ListUnavailable)
                UnityEngine.GUILayout.Label("    " + FlySpell.Status);
            if (spellOptionRefusal != null) UnityEngine.GUILayout.Label("    Not changed: " + spellOptionRefusal + ".");

            bool falling = UnityEngine.GUILayout.Toggle(Settings.Falling, " " + FallingOptionLabel);
            if (falling != Settings.Falling) SetFallingOption(falling);
            if (fallingOptionRefusal != null) UnityEngine.GUILayout.Label("    Not changed: " + fallingOptionRefusal + ".");
        }

        internal const string FallingOptionLabel = "Falling (experimental, can injure): with the maneuverability pilot on, a Wings flyer that "
            + "fails the Fly check after a hit by 5 or more falls to the floor below and takes 1d6 falling damage per full 10 ft (at most "
            + "20d6); Feather Fall prevents it. Off: a failed check drops 10 ft or lands safely. Land everyone before changing this option.";

        private static string fallingOptionRefusal;

        /// <summary>The Falling option (Sprint 23): refused, changing nothing, while anyone is airborne or an order is under way.</summary>
        internal static string SetFallingOption(bool on)
        {
            string refusal = on == Settings.Falling ? null : FlightApi.FlightChangeRefusal("falling");
            if (refusal == null && on != Settings.Falling)
            {
                Settings.Falling = on;
                SaveSettings();
                Log("Falling " + (on ? "on" : "off") + " (mod manager option).");
            }
            fallingOptionRefusal = refusal;
            return refusal;
        }

        internal const string SpellFlightOptionLabel = "Spell flight (experimental): Flight offers its own Fly to Wizards and Sorcerers when no other mod "
            + "supplies one, and a Fly spell lets its target take off from its own action bar. A character who learns Flight's Fly needs Flight "
            + "installed to load that save. Keep a separate save before learning. Land everyone before changing this option.";

        /// <summary>The last refusal of the spell-flight option, shown under it until the next change.</summary>
        private static string spellOptionRefusal;

        /// <summary>
        /// The mod manager's spell-flight option (Sprint 14): saved at once; Flight's own Fly is offered or withdrawn in this
        /// session (characters who learned it keep it). Refused, changing nothing, while anyone is airborne or an order or
        /// takeoff is under way. Returns the refusal, or null.
        /// </summary>
        internal static string SetSpellFlightOption(bool on)
        {
            string refusal = on == Settings.SpellFlight ? null : FlightApi.FlightChangeRefusal("spell flight");
            if (refusal == null && on != Settings.SpellFlight)
            {
                Settings.SpellFlight = on;
                SaveSettings();
                Log("Spell flight " + (on ? "on" : "off") + " (mod manager option): " + FlySpell.Reoffer());
            }

            spellOptionRefusal = refusal;
            return refusal;
        }

        internal static void SetDestinationControls(bool enabled)
        {
            FlightAim.ChangeDestinationMode();
            Settings.DestinationControls = enabled;
            SaveSettings();
        }

        internal const string PilotOptionLabel = "Maneuverability pilot (experimental) adds Fly checks and turn costs in turn-based combat. "
            + "Straight climbs cost twice the rise with either setting. Change this option out of combat with everyone grounded.";

        /// <summary>
        /// Switches the diagnostic panel option. Switched off, the panel is hidden in this same call (its plan dropped, a
        /// held press disowned), not at the next frame's refresh: nothing of it can act in between.
        /// </summary>
        internal static void SetDiagnosticPanel(bool shown)
        {
            Settings.DiagnosticPanel = shown;
            if (!shown && !PanelDisplay.Shown(GamepadFlightInput.Mode.IsOpen, false)) FlightPanel.Hide();
        }

        private static void OnSaveGUI(UnityModManager.ModEntry modEntry)
        {
            // The saved option is the pilot's state (also when it was switched through the API).
            Settings.ManeuverabilityPilot = FlightApi.PilotEnabled;
            try { Settings.Save(modEntry); }
            catch (System.Exception exception) { Log("The options could not be saved: " + exception.Message); }
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
        {
            if (enabled) Enable();
            else Disable(ReleaseReason.Disabled);
            return true;
        }

        // The loader keeps the mod loaded (and its per-frame host retrying) while any release is still pending, and
        // while the carrier hook's removal is not confirmed (UnloadSequence); either refusal can be retried.
        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            bool done = UnloadSequence.Run(
                () =>
                {
                    // Before any release or teardown: a save being written still needs its copy and seal checks
                    // (Pro S12 F5), and Flight stays usable until the unload is retried.
                    if (FlightPersistence.Writing)
                    {
                        Log("Unload refused: a save is being written. Try again when it has finished.");
                        return false;
                    }
                    // A refusal its worker posted after the last host tick is reported before the host goes.
                    FlightPersistence.ReportRejection();
                    Disable(ReleaseReason.Unloaded);
                    bool released = FlightApi.Shutdown();
                    if (!released)
                        Log("Unload refused: " + (Native.GamepadFlightInput.LayerHeld ? "the gamepad flight layer is still on the game's input stack" : FlightApi.PendingReleaseCount + " release(s) still pending") + ".");
                    return released;
                },
                () =>
                {
                    FlyDescent.Unsubscribe();
                    WingHits.Stop();
                    if (areaWatcher == null) return;
                    EventBus.Unsubscribe(areaWatcher);
                    areaWatcher = null;
                },
                () =>
                {
                    if (!FlightPersistence.Remove()) return false;
                    bool removed = CarrierWriteHook.Remove();
                    Log((removed ? "Carrier write hook " : "Unload refused: carrier write hook ") + CarrierWriteHook.Status + ".");
                    bool floorsRemoved = FloorGuard.Remove();
                    bool guardRemoved = ReachGuard.Remove();
                    Log((guardRemoved ? "Attack reach guard " : "Unload refused: attack reach guard ") + ReachGuard.Status + ".");
                    bool hazardRemoved = GroundHazardGuard.Remove();
                    Log((hazardRemoved ? "Ground hazard guard " : "Unload refused: ground hazard guard ") + GroundHazardGuard.Status + ".");
                    bool wingsRemoved = WingsActionBar.Remove();
                    Log((wingsRemoved ? "Wings action " : "Unload refused: Wings action ") + WingsActionBar.Status + ".");
                    bool flyRemoved = FlyActionBar.Remove();
                    Log((flyRemoved ? "Fly command " : "Unload refused: Fly command ") + FlyActionBar.Status + ".");
                    bool aimRemoved = FlightAim.Remove() & DestinationBindings.Remove();
                    Log((aimRemoved ? "Flight aim " : "Unload refused: Flight aim ") + FlightAim.Status + ".");
                    bool spellRemoved = FlySpell.Remove();
                    Log((spellRemoved ? "Fly spell hooks removed." : "Unload refused: a Fly spell hook remains."));
                    bool turnsRemoved = TurnLifecycle.Remove();
                    Log((turnsRemoved ? "Turn lifecycle " : "Unload refused: turn lifecycle ") + TurnLifecycle.Status + ".");
                    return removed && floorsRemoved && guardRemoved && hazardRemoved && wingsRemoved && flyRemoved && aimRemoved && turnsRemoved && spellRemoved;
                });
            return done;
        }

        private static void Enable()
        {
            if (FlightApi.Active) return;
            FlightApi.Enable(Limits, TakeoffAltitude, Step);
            // An already loaded library resolved in Install while Flight was still inactive.
            FlySpell.Reoffer();
            if (areaWatcher == null)
            {
                areaWatcher = new AreaWatcher();
                EventBus.Subscribe(areaWatcher);
            }

            Log("Flight enabled; altitude " + Limits.Minimum + "-" + Limits.Maximum + " m; takeoff to " + TakeoffAltitude + " m; the Wings icon takes off and lands; hold Ctrl to aim a move and height; PageUp take off/climb, PageDown descend, End land (out of combat).");
        }

        private static void Disable(ReleaseReason reason)
        {
            int pending = FlightApi.Disable(reason);
            // Shared with unload. Only the learnable rows change, never the saved preference or spellbooks.
            FlySpell.Reoffer();
            Log("Flight disabled (" + reason + ")" + (pending > 0 ? "; " + pending + " release(s) pending" : "") + ".");
        }

        /// <summary>Lands every owned unit before its area unloads, so no airborne height crosses a transition.</summary>
        private sealed class AreaWatcher : ISceneHandler, IPartyCombatHandler, ITurnBasedModeEnabledHandler
        {
            /// <summary>Flyers stay airborne into turn-based combat (the supported mode) and land when real-time combat starts.</summary>
            public void HandlePartyCombatStateChanged(bool inCombat)
            {
                if (inCombat) FlightApi.OnCombatStarted();
            }

            /// <summary>Switching to real time during combat lands every flyer.</summary>
            public void HandleTurnBasedModeStateChanged(bool enabled) => FlightApi.OnCombatModeChanged(enabled);

            public void OnAreaBeginUnloading() => FlightApi.OnAreaBeginUnloading();

            public void OnAreaDidLoad()
            {
                FlightPersistence.AreaReady();
            }
        }
    }
}
