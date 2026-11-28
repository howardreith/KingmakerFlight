using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The mod's operations on game units, shared by its controls and the test harness (which calls them by reflection).
    /// Any exception releases every owned unit before it propagates.
    /// </summary>
    public static class FlightApi
    {
        private const int EventCapacity = 200;
        private static readonly LinkedList<string> events = new LinkedList<string>();

        internal static FlightController Controller { get; private set; }

        public static bool Active => Controller != null;

        internal static void Start(FlightController controller)
        {
            Controller = controller;
            controller.Changed += Record;
        }

        internal static void Stop(ReleaseReason reason)
        {
            FlightController controller = Controller;
            if (controller == null) return;
            try { controller.ReleaseAll(reason); }
            finally
            {
                controller.Changed -= Record;
                Controller = null;
            }
        }

        /// <summary>Null on success, otherwise why nothing was changed.</summary>
        public static string TryTakeOff(UnitEntityData unit, float altitude) =>
            Guarded(() => Controller == null ? "flight is disabled" : unit == null ? "no unit" : Controller.TryTakeOff(new UnitFlightBody(unit), altitude));

        public static string TrySetAltitude(UnitEntityData unit, float altitude) =>
            Guarded(() => Controller == null ? "flight is disabled" : unit == null ? "no unit" : Controller.TrySetAltitude(Find(unit), altitude));

        public static bool Land(UnitEntityData unit) => Guarded(() => Controller != null && unit != null && Controller.Land(Find(unit)));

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

        internal static void ReleaseAll(ReleaseReason reason) => Guarded(() =>
        {
            Controller?.ReleaseAll(reason);
            return true;
        });

        private static IFlightBody Find(UnitEntityData unit)
        {
            foreach (FlightRecord record in Controller.Owned)
            {
                if (record.Body.Id == unit.UniqueId) return record.Body;
            }

            return null;
        }

        private static T Guarded<T>(Func<T> operation)
        {
            try
            {
                return operation();
            }
            catch (Exception exception)
            {
                Main.Log("Flight operation failed; releasing every owned unit: " + exception);
                try { Controller?.ReleaseAll(ReleaseReason.Fault); }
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
    }
}
