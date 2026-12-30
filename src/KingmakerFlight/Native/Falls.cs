using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 23 (E2): one genuine fall, once, available only to the isolated test lab until it is qualified (Codex R2-F1): no
    /// setting, saved value or menu reaches it; the lab switch is never saved, accepted only while the lab's harness assembly is
    /// loaded, and cleared on unload. A wing check missed by five or more (FallRules) lands the flyer through Flight's existing
    /// safe landing; the damage (1d6 per complete 10 ft of its height above the floor, at most 20) is dealt once through the
    /// game's own RuleDealDamage as direct damage only after positive, event-bound contact (Codex R2-F2, FallSettlement): the
    /// same flight's release started for the landing and completed with Flight's restore and placement. Any other release, a
    /// later flight, the character gone, airborne again, or no confirmed landing within five game seconds ends it with no damage.
    /// One fall per character at a time; a paused game holds it.
    /// </summary>
    internal static class Falls
    {
        private const double WithinSeconds = 5.0;
        private const string LabAssembly = "KingmakerFlightHarness";

        private sealed class Pending
        {
            internal UnitEntityData Unit;
            internal FallSettlement Settlement;
            internal float Metres;
            internal int Dice;
            internal int MissedBy;
            internal bool Protected;
        }

        private static readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>(StringComparer.Ordinal);

        /// <summary>Falls begun, damage applied once, ended with no damage; the last outcome (the lab).</summary>
        public static int Begun { get; private set; }
        public static int Applied { get; private set; }
        public static int Cancelled { get; private set; }
        public static string Last { get; private set; }

        /// <summary>The lab's switch (never saved); effective only while the lab's harness is loaded.</summary>
        private static bool labSwitch;

        internal static bool Enabled => labSwitch && LabPresent();

        private static bool LabPresent() => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == LabAssembly);

        /// <summary>The lab switch: refused outside the isolated lab, and while anyone is airborne or an order is under way.</summary>
        internal static string SetLabSwitch(bool on)
        {
            if (on == labSwitch) return null;
            if (on && !LabPresent()) return "falling damage is available only in the isolated test lab until it is qualified";
            string refusal = FlightApi.FlightChangeRefusal("falling");
            if (refusal != null) return refusal;
            labSwitch = on;
            Main.Log("Falling " + (on ? "on" : "off") + " (test lab only).");
            return null;
        }

        private static double Now() => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0.0;

        /// <summary>Whether a fall is already pending for the character (one at a time).</summary>
        internal static bool PendingFor(UnitEntityData unit) => unit != null && pending.ContainsKey(unit.UniqueId);

        /// <summary>Begins the fall: the safe landing is queued; the damage follows only on its confirmed completion.</summary>
        internal static void Begin(UnitEntityData unit, long serial, float metres, int missedBy)
        {
            if (unit == null || pending.ContainsKey(unit.UniqueId)) return;
            bool feather = unit.Descriptor.Buffs.Enumerable.Any(b => b?.Blueprint != null && b.Blueprint.name.IndexOf("FeatherFall", StringComparison.OrdinalIgnoreCase) >= 0);
            pending[unit.UniqueId] = new Pending { Unit = unit, Settlement = new FallSettlement(serial, Now()), Metres = metres, Dice = FallRules.Dice(metres), MissedBy = missedBy, Protected = feather };
            Begun++;
            FlightPilot.QueueLanding(unit.UniqueId, serial);
        }

        /// <summary>FlightController.ReleaseStarting: the release's flight and reason.</summary>
        internal static void OnReleaseStarting(FlightEvent change)
        {
            try
            {
                if (change?.UnitId == null || !pending.TryGetValue(change.UnitId, out Pending fall)) return;
                fall.Settlement.ReleaseStarting(FlightApi.Controller?.Find(change.UnitId)?.Serial ?? -1, change.Detail);
                End(change.UnitId, fall);
            }
            catch (Exception exception) { Main.Log("Falls: release start not read: " + exception.Message); }
        }

        /// <summary>FlightController.Changed: the release's outcome, or a later flight.</summary>
        internal static void OnControllerEvent(FlightEvent change)
        {
            try
            {
                if (change?.UnitId == null || !pending.TryGetValue(change.UnitId, out Pending fall)) return;
                fall.Settlement.Event(change.Kind, change.Detail, FlightApi.Controller?.Find(change.UnitId)?.Serial ?? -1);
                End(change.UnitId, fall);
            }
            catch (Exception exception) { Main.Log("Falls: controller event not read: " + exception.Message); }
        }

        // A fall the settlement ended with no damage is removed and reported.
        private static void End(string id, Pending fall)
        {
            if (fall.Settlement.Cancelled == null) return;
            pending.Remove(id);
            Cancelled++;
            Last = (fall.Unit?.CharacterName ?? "?") + ": the fall ended with no damage (" + fall.Settlement.Cancelled + ").";
            FlightCombatLog.Write(Last);
        }

        /// <summary>Each unpaused host frame: deals a confirmed fall's damage once; ends one that cannot settle.</summary>
        internal static void Tick()
        {
            if (pending.Count == 0 || Game.Instance == null || Game.Instance.IsPaused) return;
            double now = Now();
            foreach (var pair in pending.ToList())
            {
                Pending fall = pair.Value;
                UnitEntityData unit = fall.Unit;
                bool exists = unit != null && !unit.Destroyed;
                if (!fall.Settlement.Settle(now, exists, exists && FlightApi.IsHeldAirborne(unit), WithinSeconds))
                {
                    End(pair.Key, fall);
                    continue;
                }
                pending.Remove(pair.Key);
                string line = FallRules.Line(unit.CharacterName, fall.MissedBy, fall.Metres, fall.Dice, fall.Protected);
                int hpBefore = unit.Descriptor.HPLeft;
                if (!fall.Protected && fall.Dice > 0)
                {
                    try { Rulebook.Trigger(new RuleDealDamage(unit, unit, new DamageBundle(new DirectDamage(new DiceFormula(fall.Dice, DiceType.D6), 0)))); }
                    catch (Exception exception) { Main.Log("Falling damage not dealt: " + exception.Message); }
                }
                Applied++;
                Last = line + " (hp " + hpBefore + " -> " + unit.Descriptor.HPLeft + ")";
                FlightCombatLog.Write(line);
                FallObserver.RecordFall(unit, fall.Metres, fall.Dice, fall.MissedBy, fall.Protected, hpBefore);
            }
        }

        /// <summary>Disable: nothing pending is dealt (the safe side).</summary>
        internal static void CancelAll() => pending.Clear();

        /// <summary>Unload: nothing pending is dealt and the lab switch is cleared.</summary>
        internal static void Shutdown()
        {
            pending.Clear();
            labSwitch = false;
        }
    }
}
