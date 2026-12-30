using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 23 (E1): the damage-free fall observer. It changes nothing: for every release of a flyer and every one-step lowering
    /// of 0.5 m or more it records one row with the unit, the flight's source and serial, the release's detail (its reason), the
    /// height before and after, the position and the floor beneath, the unit's hit points, whether the Fly spell's protected
    /// descent was under way, every native damage event dealt to that unit in the five game seconds before, and the category
    /// <see cref="LiftEvents"/> gives it (never a fall today). It also counts the damage events dealt to flyers, so a native or
    /// provider injury at a lift change is detected rather than assumed.
    /// </summary>
    internal sealed class FallObserver : IGlobalRulebookHandler<RuleDealDamage>
    {
        private const int Capacity = 64;
        private const double DamageWindowSeconds = 5.0;
        private static FallObserver instance;
        private static readonly LinkedList<string> rows = new LinkedList<string>();
        private static readonly Dictionary<string, List<KeyValuePair<double, string>>> damage = new Dictionary<string, List<KeyValuePair<double, string>>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> lastAltitude = new Dictionary<string, float>(StringComparer.Ordinal);

        // Codex R1-F1 (S23): each flyer's flight serial and source as its own events last saw them (a release reads them after
        // the flight has ended), and R1-F3: units released in the last five game seconds, whose damage still counts.
        private static readonly Dictionary<string, KeyValuePair<long, string>> flightOf = new Dictionary<string, KeyValuePair<long, string>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, KeyValuePair<double, long>> released = new Dictionary<string, KeyValuePair<double, long>>(StringComparer.Ordinal);

        /// <summary>The rows recorded since load, oldest first (at most 64).</summary>
        public static string[] Rows { get { lock (rows) return rows.ToArray(); } }

        /// <summary>Native damage events dealt to units Flight held airborne or had just released (since load).</summary>
        public static int DamageToFlyers { get; private set; }

        /// <summary>Rows classified as a fall (none expected today).</summary>
        public static int Falls { get; private set; }

        internal static void Start()
        {
            if (instance != null) return;
            instance = new FallObserver();
            EventBus.Subscribe(instance);
        }

        internal static void Stop()
        {
            if (instance != null) EventBus.Unsubscribe(instance);
            instance = null;
            damage.Clear();
            lastAltitude.Clear();
            flightOf.Clear();
            released.Clear();
        }

        private static double Now() => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0.0;

        public void OnEventAboutToTrigger(RuleDealDamage evt) { }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            try
            {
                UnitEntityData unit = evt?.Target;
                double now = Now();
                bool recent = unit != null && released.TryGetValue(unit.UniqueId, out var rel) && now - rel.Key <= DamageWindowSeconds;
                if (unit == null || !(FlightApi.IsHeldAirborne(unit) || lastAltitude.ContainsKey(unit.UniqueId) || recent)) return;
                DamageToFlyers++;
                // R1-F3: keyed by the flight the damage belongs to (the current one, or the one just released).
                long serial = FlightApi.IsHeldAirborne(unit) ? FlightApi.FlightSerialOf(unit) : recent ? released[unit.UniqueId].Value : FlightApi.FlightSerialOf(unit);
                string key = unit.UniqueId + "#" + serial;
                if (!damage.TryGetValue(key, out var list)) damage[key] = list = new List<KeyValuePair<double, string>>();
                list.RemoveAll(e => now - e.Key > DamageWindowSeconds);
                list.Add(new KeyValuePair<double, string>(now, evt.Damage + " from " + (evt.Initiator?.CharacterName ?? "?")));
            }
            catch (Exception exception) { Main.Log("Fall observer: damage not recorded: " + exception.Message); }
        }

        /// <summary>Sprint 23 (E2): a fall's damage was resolved (or prevented): its own row, classified as a fall.</summary>
        internal static void RecordFall(UnitEntityData unit, float metres, int dice, int missedBy, bool protectedFall, int hpBefore)
        {
            var ci = CultureInfo.InvariantCulture;
            Falls++;
            string row = Now().ToString("0.000", ci) + "|" + unit.UniqueId + "|" + unit.CharacterName + "|fall|missed by " + missedBy
                + "|before=" + metres.ToString("0.000", ci) + "|after=0.000|dice=" + dice + "|protected=" + protectedFall
                + "|hp=" + hpBefore + "->" + unit.Descriptor.HPLeft + "|fall: " + dice + "d6 from " + metres.ToString("0.00", ci) + " m";
            lock (rows)
            {
                rows.AddLast(row);
                while (rows.Count > Capacity) rows.RemoveFirst();
            }
        }

        /// <summary>One change of a flyer, from the flight controller.</summary>
        internal static void OnControllerEvent(FlightEvent change)
        {
            try
            {
                if (change == null || change.UnitId == null) return;
                bool release = change.Kind == "released";
                lastAltitude.TryGetValue(change.UnitId, out float before);
                bool known = lastAltitude.ContainsKey(change.UnitId);
                float step = known ? before - change.Altitude : 0f;
                if (!release) lastAltitude[change.UnitId] = change.Altitude;
                UnitEntityData seen = Game.Instance?.State?.Units?.FirstOrDefault(u => u != null && u.UniqueId == change.UnitId);
                if (!release && seen != null && FlightApi.IsHeldAirborne(seen))
                    flightOf[change.UnitId] = new KeyValuePair<long, string>(FlightApi.FlightSerialOf(seen), FlightApi.SourcedFlightOf(seen) ?? "none");
                if (!release && !(step >= 0.5f)) return;
                UnitEntityData unit = seen;
                string id = change.UnitId;
                double now = Now();
                bool cached = flightOf.TryGetValue(id, out var flight);
                long serialNow = cached ? flight.Key : unit == null ? -1 : FlightApi.FlightSerialOf(unit);
                List<KeyValuePair<double, string>> hits = damage.TryGetValue(id + "#" + serialNow, out var list) ? list.Where(e => now - e.Key <= DamageWindowSeconds).ToList() : new List<KeyValuePair<double, string>>();
                bool descent = FlyDescent.Descending(unit);
                string category = LiftEvents.Category(release ? change.Detail ?? "" : null, descent, step);
                if (LiftEvents.IsFall(category)) Falls++;
                var ci = CultureInfo.InvariantCulture;
                string row = now.ToString("0.000", ci) + "|" + id + "|" + (unit?.CharacterName ?? "?") + "|" + change.Kind + "|" + (change.Detail ?? "")
                    + "|before=" + (known ? before.ToString("0.000", ci) : "?") + "|after=" + change.Altitude.ToString("0.000", ci)
                    + "|serial=" + (serialNow < 0 ? "?" : serialNow.ToString(ci))
                    + "|source=" + (cached ? flight.Value : unit == null ? "?" : FlightApi.SourcedFlightOf(unit) ?? "none")
                    + "|pos=" + (unit == null ? "?" : unit.Position.x.ToString("0.00", ci) + "," + unit.Position.y.ToString("0.00", ci) + "," + unit.Position.z.ToString("0.00", ci))
                    + "|hp=" + (unit == null ? "?" : unit.Descriptor.HPLeft.ToString(ci) + "/" + unit.Descriptor.Stats.HitPoints.ModifiedValue.ToString(ci))
                    + "|descent=" + descent + "|damage=" + string.Join(";", hits.Select(h => (now - h.Key).ToString("0.0", ci) + "s ago " + h.Value).ToArray())
                    + "|" + category;
                lock (rows)
                {
                    rows.AddLast(row);
                    while (rows.Count > Capacity) rows.RemoveFirst();
                }
                if (release)
                {
                    lastAltitude.Remove(id);
                    flightOf.Remove(id);
                    released[id] = new KeyValuePair<double, long>(now, serialNow);
                }
            }
            catch (Exception exception) { Main.Log("Fall observer: change not recorded: " + exception.Message); }
        }
    }
}
