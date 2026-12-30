using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// Sprint 16 (owner item 8, PF1 Fly skill "attacked while flying"): with the maneuverability pilot on, a flyer held up by
    /// physical wings that takes damage makes one DC 10 Fly check per resolved damaging event (one damage rule, all its
    /// components together), in or out of its own turn. A failure drops it 10 ft (3.048 m) with no movement spent and no
    /// attack of opportunity; a drop below the minimum hover is a safe touchdown. Any travel under way is ended with what it
    /// earned settled. Magical Fly alone is exempt (the bound source decides when Wings and Fly coexist). Falling damage,
    /// collisions and failing by five stay with the separate falling project: this sprint's adaptation is a safe contact.
    /// </summary>
    internal sealed class WingHits : IGlobalRulebookHandler<RuleDealDamage>
    {
        /// <summary>How far a failed check drops the flyer (10 ft).</summary>
        public const float DropMetres = WingHitRules.DropMetres;

        public const int Dc = WingHitRules.Dc;

        private static WingHits instance;
        private static readonly List<KeyValuePair<UnitEntityData, long>> due = new List<KeyValuePair<UnitEntityData, long>>();
        private static readonly ConditionalWeakTable<RuleDealDamage, object> seen = new ConditionalWeakTable<RuleDealDamage, object>();

        /// <summary>Checks rolled, failed and drops made since load (tests).</summary>
        public static int Checks { get; private set; }

        public static int Failures { get; private set; }

        public static int Drops { get; private set; }

        public static int Touchdowns { get; private set; }

        internal static void Start()
        {
            if (instance != null) return;
            instance = new WingHits();
            EventBus.Subscribe(instance);
        }

        internal static void Stop()
        {
            if (instance != null) EventBus.Unsubscribe(instance);
            instance = null;
            due.Clear();
        }

        public void OnEventAboutToTrigger(RuleDealDamage evt) { }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            try
            {
                UnitEntityData unit = evt?.Target;
                // Only a flyer the pilot covers (a qualified or profiled wing source); others keep their 0.1.2 rules.
                if (unit == null || !WingHitRules.Applies(FlightApi.PilotEnabled, FlightApi.IsHeldAirborne(unit), FlightApi.FlyingOnSpell(unit),
                    FlightApi.ProfileOf(unit)?.PilotApplies == true, evt.Damage)) return;
                if (seen.TryGetValue(evt, out object _)) return;
                seen.Add(evt, null);
                // Settled on the next frame, never inside the game's damage resolution.
                due.Add(new KeyValuePair<UnitEntityData, long>(unit, FlightApi.FlightSerialOf(unit)));
            }
            catch (Exception exception) { Main.Log("Wing hit not recorded: " + exception.Message); }
        }

        /// <summary>Per frame: each recorded hit's check, and on a failure its drop.</summary>
        internal static void Tick()
        {
            // S17-1: a hit recorded the frame before a pause is settled after it (no roll or drop while paused).
            if (due.Count == 0 || Kingmaker.Game.Instance.IsPaused) return;
            var hits = new List<KeyValuePair<UnitEntityData, long>>(due);
            due.Clear();
            foreach (KeyValuePair<UnitEntityData, long> hit in hits)
            {
                try { Resolve(hit.Key, hit.Value); }
                catch (Exception exception) { Main.Log("Wing hit check failed: " + exception.Message); }
            }
        }

        private static void Resolve(UnitEntityData unit, long flight)
        {
            if (unit == null || FlightApi.FlightSerialOf(unit) != flight || !FlightApi.IsHeldAirborne(unit)) return;
            // The lifecycle matrix's gap 3: a hit that left the character dead or unconscious rolls no Fly check (what happens
            // to an unconscious flyer is not this check's to decide).
            if (!WingHitRules.RollsAtResolve(unit.Descriptor.State.IsDead, unit.Descriptor.State.IsConscious)) return;
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            float? height = FlightApi.OwnedAltitude(unit);
            if (!height.HasValue) return;
            if (!modifier.Available)
            {
                FlightCombatLog.Write(PilotLog.Note(unit.CharacterName, "hit while flying", "The Fly check cannot be made (" + modifier.Missing + " unavailable); lands safely."));
                Touchdowns++;
                FlightPilot.QueueLanding(unit.UniqueId, flight);
                return;
            }
            FlyCheckResult roll = FlightPilot.RollFor(unit, modifier.Total, Dc);
            Checks++;
            WingHitOutcome outcome = WingHitRules.Outcome(true, roll.Success, height.Value, Main.Limits.Minimum, out float after);
            if (outcome == WingHitOutcome.StaysAloft)
            {
                FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, "hit while flying", roll, WingHitRules.Consequence(outcome, after)), PilotLog.Breakdown(modifier));
                return;
            }
            Failures++;
            // Sprint 23 (E2): with the Falling option on, a miss by five or more is a fall, not the 10 ft drop (one event, one
            // outcome): the safe landing now, the fall's damage once grounded (Falls).
            if (FallRules.Falls(Main.Settings?.Falling == true, roll.Total, roll.Dc) && !Falls.PendingFor(unit))
            {
                FlightAim.StopVerticalFor(unit);
                FlightAim.FloorStop(unit, "a hit to the wings: the flyer falls");
                FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, "hit while flying", roll, "Falls " + height.Value.ToString("0.00") + " m."), PilotLog.Breakdown(modifier));
                Falls.Begin(unit, flight, height.Value, roll.Dc - roll.Total);
                return;
            }
            // Travel under way cannot continue from a lower height: it ends, settling what it earned; a paid ascent too
            // (S16-08: only the height actually climbed is charged).
            FlightAim.StopVerticalFor(unit);
            FlightAim.FloorStop(unit, "a hit to the wings dropped the flyer");
            if (outcome == WingHitOutcome.TouchesDown)
            {
                Touchdowns++;
                FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, "hit while flying", roll, WingHitRules.Consequence(outcome, after)), PilotLog.Breakdown(modifier));
                FlightPilot.QueueLanding(unit.UniqueId, flight);
                return;
            }
            string refused = FlightApi.DropTo(unit, after);
            if (refused == null) Drops++;
            FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, "hit while flying", roll,
                refused == null ? "Drops 10 ft to " + after.ToString("0.00") + " m; no movement spent." : "Could not drop (" + refused + "); lands safely."), PilotLog.Breakdown(modifier));
            if (refused != null)
            {
                Touchdowns++;
                FlightPilot.QueueLanding(unit.UniqueId, flight);
            }
        }
    }
}
