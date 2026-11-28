using System;
using Kingmaker.PubSubSystem;
using KingmakerFlight.Core;
using KingmakerFlight.Native;
using UnityModManagerNet;

namespace KingmakerFlight
{
    /// <summary>Unity Mod Manager entry point. Owns the flight controller's lifetime and every release path.</summary>
    public static class Main
    {
        // Prototype bounds for Sprint 1 (metres above the reference surface); not a rules decision.
        internal static readonly AltitudeLimits Limits = new AltitudeLimits(0.5f, 9f);

        private static UnityModManager.ModEntry entry;
        private static AreaWatcher areaWatcher;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            entry = modEntry;
            modEntry.OnToggle = OnToggle;
            modEntry.OnUnload = OnUnload;
            modEntry.OnUpdate = OnUpdate;
            Enable(); // UMM also calls OnToggle(true) for an enabled mod; Enable is idempotent.
            return true;
        }

        internal static void Log(string message) => entry?.Logger.Log(message);

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool enabled)
        {
            if (enabled) Enable();
            else Disable(ReleaseReason.Disabled);
            return true;
        }

        private static bool OnUnload(UnityModManager.ModEntry modEntry)
        {
            Disable(ReleaseReason.Unloaded);
            return true;
        }

        private static void OnUpdate(UnityModManager.ModEntry modEntry, float deltaTime)
        {
            try { FlightApi.Tick(); }
            catch (Exception) { /* FlightApi logged it and released every owned unit. */ }
        }

        private static void Enable()
        {
            if (FlightApi.Active) return;
            FlightApi.Start(new FlightController(Limits));
            areaWatcher = new AreaWatcher();
            EventBus.Subscribe(areaWatcher);
            Log("Flight enabled; altitude " + Limits.Minimum + "-" + Limits.Maximum + " m.");
        }

        private static void Disable(ReleaseReason reason)
        {
            if (areaWatcher != null)
            {
                EventBus.Unsubscribe(areaWatcher);
                areaWatcher = null;
            }

            FlightApi.Stop(reason);
            Log("Flight disabled (" + reason + ").");
        }

        /// <summary>Lands every owned unit before its area unloads, so no airborne height crosses a transition.</summary>
        private sealed class AreaWatcher : ISceneHandler
        {
            public void OnAreaBeginUnloading() => FlightApi.ReleaseAll(ReleaseReason.AreaUnloading);

            public void OnAreaDidLoad()
            {
            }
        }
    }
}
