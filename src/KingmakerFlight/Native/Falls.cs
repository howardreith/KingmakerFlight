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
    /// Sprint 23 (E2): one genuine fall, once, behind the Falling option (off by default). A wing check missed by five or more
    /// (FallRules) lands the flyer through Flight's existing safe landing; once it is on the ground and released, and only then,
    /// the fall's dice (1d6 per complete 10 ft of its height above the floor, at most 20) are dealt once through the game's own
    /// RuleDealDamage as direct damage from the fall itself. Applying it on the ground keeps it from starting another wing check;
    /// one fall per character is pending at a time; a paused game holds it; a flyer still airborne after five game seconds takes
    /// no damage (the safe side). A Feather Fall effect on the character prevents the damage.
    /// </summary>
    internal static class Falls
    {
        private const double WithinSeconds = 5.0;

        private sealed class Pending
        {
            internal UnitEntityData Unit;
            internal long Serial;
            internal float Metres;
            internal int Dice;
            internal int MissedBy;
            internal bool Protected;
            internal double Since;
        }

        private static readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>(StringComparer.Ordinal);

        /// <summary>Falls begun, damage applied once, cancelled (still airborne), and the last outcome (the lab).</summary>
        public static int Begun { get; private set; }
        public static int Applied { get; private set; }
        public static int Cancelled { get; private set; }
        public static string Last { get; private set; }

        private static double Now() => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0.0;

        /// <summary>Whether a fall is already pending for the character (one at a time).</summary>
        internal static bool PendingFor(UnitEntityData unit) => unit != null && pending.ContainsKey(unit.UniqueId);

        /// <summary>Begins the fall: the safe landing is queued; the damage follows once grounded (Tick).</summary>
        internal static void Begin(UnitEntityData unit, long serial, float metres, int missedBy)
        {
            if (unit == null || pending.ContainsKey(unit.UniqueId)) return;
            bool feather = unit.Descriptor.Buffs.Enumerable.Any(b => b?.Blueprint != null && b.Blueprint.name.IndexOf("FeatherFall", StringComparison.OrdinalIgnoreCase) >= 0);
            pending[unit.UniqueId] = new Pending { Unit = unit, Serial = serial, Metres = metres, Dice = FallRules.Dice(metres), MissedBy = missedBy, Protected = feather, Since = Now() };
            Begun++;
            FlightPilot.QueueLanding(unit.UniqueId, serial);
        }

        /// <summary>Each host frame: applies a grounded fall's damage once; cancels one still airborne after five game seconds.</summary>
        internal static void Tick()
        {
            if (pending.Count == 0 || Game.Instance == null || Game.Instance.IsPaused) return;
            double now = Now();
            foreach (var pair in pending.ToList())
            {
                Pending fall = pair.Value;
                UnitEntityData unit = fall.Unit;
                if (unit == null || unit.Destroyed)
                {
                    pending.Remove(pair.Key);
                    continue;
                }
                if (FlightApi.IsHeldAirborne(unit))
                {
                    if (now - fall.Since <= WithinSeconds) continue;
                    pending.Remove(pair.Key);
                    Cancelled++;
                    Last = unit.CharacterName + ": the fall did not reach the ground; no damage.";
                    FlightCombatLog.Write(unit.CharacterName + ": the fall did not complete; no damage.");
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

        /// <summary>Disable or unload: nothing pending is dealt (the safe side).</summary>
        internal static void CancelAll() => pending.Clear();
    }
}
