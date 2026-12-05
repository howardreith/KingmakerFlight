using System;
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
                Controls = new FlightControls(Controller, takeoffAltitude, step);
            }

            if (host == null)
            {
                var gameObject = new GameObject("KingmakerFlight");
                UnityEngine.Object.DontDestroyOnLoad(gameObject);
                host = gameObject.AddComponent<FlightHost>();
            }

            Active = true;
        }

        /// <summary>Stops accepting flight and releases every owned unit; returns how many releases are still pending.</summary>
        internal static int Disable(ReleaseReason reason)
        {
            Active = false;
            return ReleaseAll(reason);
        }

        /// <summary>Tears down after a final release attempt; refused (false) while any release is still pending.</summary>
        internal static bool Shutdown()
        {
            if (ReleaseAll(ReleaseReason.Unloaded) > 0) return false;
            if (host != null) UnityEngine.Object.Destroy(host.gameObject);
            host = null;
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

        /// <summary>
        /// Null on success, otherwise why nothing was changed. Refused while the carrier's setter hook is not ready: without
        /// it a foreign write of exactly the carrier's value could not be attributed.
        /// </summary>
        public static string TryTakeOff(UnitEntityData unit, float altitude) =>
            Guarded(() => !Active ? "flight is disabled"
                : !CarrierWriteHook.Ready ? "flight is unavailable: carrier writes cannot be attributed (" + CarrierWriteHook.Status + ")"
                : unit == null ? "no unit" : Controller.TryTakeOff(new UnitFlightBody(unit), altitude));

        /// <summary>The setter hook's report of a carrier write (any unit, any writer); see FlightController.ObserveCarrierWrite.</summary>
        internal static void ObserveCarrierWrite(UnitEntityData unit, float value)
        {
            FlightController controller = Controller;
            if (controller == null || unit == null || controller.OwnedCount == 0) return;
            controller.ObserveCarrierWrite(unit.UniqueId, value);
        }

        /// <summary>The setter's store gate (any unit, any writer); see FlightController.AllowCarrierStore.</summary>
        internal static bool AllowCarrierStore(UnitEntityData unit, float value)
        {
            FlightController controller = Controller;
            if (controller == null || unit == null || controller.OwnedCount == 0) return true;
            return controller.AllowCarrierStore(unit.UniqueId, value);
        }

        /// <summary>Stores the setter's body reached (the transpiled gate's calls; any unit, any writer).</summary>
        public static int CarrierStoresGated => CarrierWriteHook.StoresGated;

        /// <summary>Flight's own stores withheld to keep another writer's value.</summary>
        public static int CarrierStoresWithheld => Controller?.CarrierStoresWithheld ?? 0;

        public static string TrySetAltitude(UnitEntityData unit, float altitude) =>
            Guarded(() => !Active ? "flight is disabled" : unit == null ? "no unit" : Controller.TrySetAltitude(Find(unit), altitude));

        /// <summary>True when the landing completed now; false if the unit was not airborne or the landing is pending.</summary>
        public static bool Land(UnitEntityData unit) => Guarded(() => Controller != null && unit != null && Controller.Land(Find(unit)));

        /// <summary>
        /// One player control command for a unit, as the keys issue it (the harness calls <see cref="Command"/> to exercise
        /// the same path without key delivery). Refused while the mod is disabled, and (except landing, which only
        /// restores) while the carrier's setter hook is not ready, as <see cref="TryTakeOff"/> is.
        /// </summary>
        internal static ControlResult Execute(UnitEntityData unit, FlightCommand command) =>
            Guarded(() => !Active || Controls == null
                ? new ControlResult(command.ToString().ToLowerInvariant(), "flight is disabled", null)
                : !CarrierWriteHook.Ready && command != FlightCommand.Land
                ? new ControlResult(command.ToString().ToLowerInvariant(), "flight is unavailable: carrier writes cannot be attributed (" + CarrierWriteHook.Status + ")", null)
                : Controls.Execute(unit == null ? null : (Find(unit) ?? new UnitFlightBody(unit)), command,
                    new ControlContext { PartyControllable = FlightInput.PartyControllable(unit), InCombat = FlightInput.InCombat() }));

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

        /// <summary>Key commands handled since load, and the readout's latest lines (diagnostics for native tests).</summary>
        public static int HandledKeys => FlightInput.HandledKeys;

        public static string[] ReadoutLines() => FlightInput.LastDrawnLines;

        /// <summary>The build's combat outcome: every airborne unit lands when the party enters combat.</summary>
        internal static void OnCombatStarted() => Guarded(() =>
        {
            int pending = Controls?.OnCombatStarted() ?? 0;
            if (pending > 0) Main.Log(pending + " landing(s) at combat start could not complete yet; retrying every frame.");
            return true;
        });

        public static float? OwnedAltitude(UnitEntityData unit) => unit == null ? null : Controller?.OwnedAltitude(unit.UniqueId);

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
            Controller?.Tick();
            return true;
        });

        internal static int ReleaseAll(ReleaseReason reason)
        {
            if (Controller == null) return 0;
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

        private static void Record(FlightEvent change)
        {
            string line = DateTime.UtcNow.ToString("HH:mm:ss.fff") + " " + change;
            Main.Log(line);
            lock (events)
            {
                events.AddLast(line);
                while (events.Count > EventCapacity) events.RemoveFirst();
            }
        }

        /// <summary>Ticks the controller every frame, independently of the loader's enabled state, so releases finish.</summary>
        private sealed class FlightHost : MonoBehaviour
        {
            private void Update()
            {
                try { Tick(); }
                catch (Exception) { /* Guarded logged it and released every owned unit. */ }

                if (!Active) return;
                try { FlightInput.Poll(); }
                catch (Exception exception) { Main.Log("Flight controls failed: " + exception); }
            }

            private void OnGUI()
            {
                if (!Active) return;
                try { FlightInput.Draw(); }
                catch (Exception exception) { Main.Log("Flight readout failed: " + exception.Message); }
            }
        }
    }
}
