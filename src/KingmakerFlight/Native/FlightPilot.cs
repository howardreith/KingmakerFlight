using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using KingmakerFlight.Core;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The maneuverability pilot's Fly checks (Sprint 07; only while the pilot is on, in turn-based combat, for a flyer
    /// whose source has a qualified or profiled profile).
    /// <list type="bullet">
    /// <item>An order that needs checks is rolled once, when it is committed, against its highest DC (an aimed order: at
    /// the click; a climb by key: at the confirming press; a climb from the flight panel or the gamepad: at the panel's
    /// confirmation). On a failure the order is not carried out (the flyer stays as it was, nothing is charged) and that
    /// maneuver cannot be tried again in the same turn.</item>
    /// <item>A climb by key needs a second press within <see cref="ConfirmSeconds"/>: the first shows the check, its
    /// chance and how to confirm, and changes nothing.</item>
    /// <item>As the flyer's turn ends, it rolls what staying aloft needs (no travel: hover DC 15; up to half a normal
    /// move: slow flight DC 10; more: nothing). On a failure it makes a controlled landing through the ordinary release,
    /// on the next frame, free of movement.</item>
    /// </list>
    /// The die is the game's own (RuleRollD20 through the Rulebook). Nothing in the product fixes a die.
    /// </summary>
    internal static class FlightPilot
    {
        /// <summary>How long a key's confirmation waits for the second press (seconds of real time).</summary>
        public const float ConfirmSeconds = 5f;

        private sealed class PendingConfirmation
        {
            public string UnitId;
            public object Turn;
            public float From;
            public float Rise;
            public float Until;
        }

        private static PendingConfirmation confirmation;

        // A failed end-of-turn check's landing, made on the next frame (never from inside the game's turn ending).
        private static readonly List<KeyValuePair<string, long>> landings = new List<KeyValuePair<string, long>>();

        private static bool subscribed;

        /// <summary>Above zero while an order already rolled for (or needing no roll) is carried out: its climb is not gated again.</summary>
        internal static int SettledDepth;

        /// <summary>Above zero while a key command is carried out (a climb by key needs a confirming press).</summary>
        internal static int KeyDepth;

        public static int ChecksRolled { get; private set; }

        public static int ChecksFailed { get; private set; }

        public static int Confirmations { get; private set; }

        public static int SustainChecks { get; private set; }

        public static int ControlledLandings { get; private set; }

        /// <summary>The latest check, as the player was told it ("Valerie: hover: Fly d20 12 +2 = 14 vs DC 15: failure").</summary>
        public static string LastCheck { get; private set; }

        internal static void Start()
        {
            if (subscribed) return;
            TurnLifecycle.TurnEnding += OnTurnEnding;
            TurnLifecycle.TurnCleared += OnTurnEnding;
            subscribed = true;
        }

        internal static void Stop()
        {
            if (subscribed)
            {
                TurnLifecycle.TurnEnding -= OnTurnEnding;
                TurnLifecycle.TurnCleared -= OnTurnEnding;
            }

            subscribed = false;
            Reset();
        }

        internal static void Reset()
        {
            confirmation = null;
            landings.Clear();
        }

        /// <summary>The check context for the unit's orders now: its Fly modifier and the maneuvers it failed this turn.</summary>
        internal static PilotCheckContext CheckContext(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            return new PilotCheckContext { Modifier = FlightApi.FlyModifierOf(unit), FailedThisTurn = travel?.FailedManeuvers };
        }

        /// <summary>
        /// Rolls the order's one check (its highest DC) for <paramref name="unit"/>. Returns the result, or null with
        /// <paramref name="refusal"/> when it cannot be rolled (an input missing, a maneuver failed this turn). A failure
        /// marks every maneuver of the order failed for the turn.
        /// </summary>
        internal static FlyCheckResult? RollOrder(UnitEntityData unit, ManeuverCost cost, string what, out string refusal)
        {
            refusal = AimPlan.PilotCheckRefusal(cost, CheckContext(unit));
            if (refusal != null || cost?.CheckDc == null) return null;
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            FlyCheckResult result = Roll(unit, modifier.Total, cost.CheckDc.Value);
            if (!result.Success)
            {
                TurnTravel travel = FlightTravel.Current(unit);
                foreach (ManeuverReason reason in cost.Reasons) travel?.MarkFailed(reason.Key);
            }

            Tell(unit, what + " (" + string.Join(", ", ReasonNames(cost)) + "): " + result.Describe() + (result.Success ? "." : "; the order was not carried out, and that maneuver cannot be tried again this turn."));
            return result;
        }

        /// <summary>
        /// The gate for a climb from the air that is not part of an order already rolled for (a key, the flight panel or
        /// the gamepad through it): a vertical climb, check DC 20. Null lets the climb go on.
        /// </summary>
        internal static string ClimbGate(UnitEntityData unit, float from, float rise)
        {
            ManeuverCost cost = ManeuverCost.Of(0f, from, from + rise, new List<RouteBend>());
            if (cost.CheckDc == null) return null;
            PilotCheckContext context = CheckContext(unit);
            string refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null) return refusal;
            if (KeyDepth > 0)
            {
                object turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                PendingConfirmation pending = confirmation;
                bool confirms = pending != null && pending.UnitId == unit.UniqueId && ReferenceEquals(pending.Turn, turn) && Mathf.Abs(pending.From - from) < 0.001f
                    && Mathf.Abs(pending.Rise - rise) < 0.001f && Time.realtimeSinceStartup <= pending.Until;
                if (!confirms)
                {
                    confirmation = new PendingConfirmation { UnitId = unit.UniqueId, Turn = turn, From = from, Rise = rise, Until = Time.realtimeSinceStartup + ConfirmSeconds };
                    float chance = FlyRules.Chance(context.Modifier.Total, cost.CheckDc.Value);
                    return "climbing " + rise.ToString("0.0") + " m straight up needs a Fly check, DC " + cost.CheckDc.Value + " (vertical climb): Fly "
                        + FlyCheckText.Signed(context.Modifier.Total) + ", " + FlyCheckText.Percent(chance) + " to succeed; on a failure the climb is not made and cannot be tried again this turn. Press again within "
                        + ((int)ConfirmSeconds) + " s to try";
                }

                confirmation = null;
                Confirmations++;
            }

            FlyCheckResult result = Roll(unit, context.Modifier.Total, cost.CheckDc.Value);
            if (result.Success)
            {
                Tell(unit, "vertical climb: " + result.Describe() + ".");
                return null;
            }

            FlightTravel.Current(unit)?.MarkFailed("steep climb");
            Tell(unit, "vertical climb: " + result.Describe() + "; the climb was not made, and cannot be tried again this turn.");
            return "the Fly check for the climb failed (" + result.Describe() + "); it cannot be tried again this turn";
        }

        /// <summary>The flight panel's note for a planned climb from the air under the pilot (the check it needs), or null.</summary>
        internal static string ClimbNote(UnitEntityData unit, float? from, float target)
        {
            if (!from.HasValue || target <= from.Value || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return null;
            ManeuverCost cost = ManeuverCost.Of(0f, from.Value, target, new List<RouteBend>());
            if (cost.CheckDc == null) return null;
            PilotCheckContext context = CheckContext(unit);
            string refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null) return "Fly check DC " + cost.CheckDc.Value + " (vertical climb): " + refusal + ".";
            return "Fly check DC " + cost.CheckDc.Value + " (vertical climb): Fly " + FlyCheckText.Signed(context.Modifier.Total) + ", "
                + FlyCheckText.Percent(FlyRules.Chance(context.Modifier.Total, cost.CheckDc.Value)) + " to succeed. Confirming rolls it; on a failure the climb is not made.";
        }

        /// <summary>
        /// The panel's note for the flyer's turn under the pilot: how far it has flown, what the end of the turn needs to
        /// stay aloft and its chance; and the last check. Null when the pilot does not apply.
        /// </summary>
        internal static string TurnNote(UnitEntityData unit)
        {
            if (!FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return null;
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel == null) return null;
            ManeuverProfile profile = FlightApi.ProfileOf(unit);
            SustainKind kind = travel.Sustain(true, profile != null && profile.AutomaticHover);
            int? dc = SustainRules.Dc(kind);
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            string need = !dc.HasValue ? "no check needed to stay aloft"
                : SustainRules.Name(kind).ToLowerInvariant() + " check DC " + dc.Value + " at the end of the turn"
                    + (modifier.Available ? " (Fly " + FlyCheckText.Signed(modifier.Total) + ", " + FlyCheckText.Percent(FlyRules.Chance(modifier.Total, dc.Value)) + ")" : " (cannot be made: the character would land)");
            return "Flown " + FlightPanelText.Feet(travel.AirborneMetres) + " this turn (half a move: " + FlightPanelText.Feet(travel.HalfSpeedMetres) + "): " + need + "."
                + (LastCheck != null ? "\nLast check: " + LastCheck : "");
        }

        private static IEnumerable<string> ReasonNames(ManeuverCost cost)
        {
            foreach (ManeuverReason reason in cost.Reasons) yield return reason.What;
        }

        private static FlyCheckResult Roll(UnitEntityData unit, int modifier, int dc)
        {
            RuleRollD20 rule = Rulebook.Trigger(new RuleRollD20(unit));
            ChecksRolled++;
            var result = new FlyCheckResult(rule.Result, modifier, dc, false);
            if (!result.Success) ChecksFailed++;
            return result;
        }

        private static void Tell(UnitEntityData unit, string text)
        {
            LastCheck = unit.CharacterName + ": " + text;
            Main.Log("Pilot: " + LastCheck);
            FlightInput.ShowMessage(LastCheck);
        }

        // The game is ending (or clearing) a turn: if it was a flyer's own turn under the pilot, what staying aloft needs.
        private static void OnTurnEnding(UnitEntityData unit, TurnController turn)
        {
            try
            {
                if (unit == null || !FlightApi.PilotEnabled || !FlightApi.IsHeldAirborne(unit) || !FlightInput.PartyControllable(unit)) return;
                ManeuverProfile profile = FlightApi.ProfileOf(unit);
                if (profile == null || !profile.PilotApplies) return;
                TurnTravel travel = FlightTravel.Finish(unit, turn);
                if (travel == null) return;
                SustainKind kind = travel.Sustain(true, profile.AutomaticHover);
                int? dc = SustainRules.Dc(kind);
                if (!dc.HasValue) return;
                SustainChecks++;
                FlyModifier modifier = FlightApi.FlyModifierOf(unit);
                string name = SustainRules.Name(kind).ToLowerInvariant();
                string flown = "flew " + FlightPanelText.Feet(travel.AirborneMetres) + " of " + FlightPanelText.Feet(travel.NormalMoveMetres);
                if (!modifier.Available)
                {
                    // No modifier is made up: without one the check cannot be made, and staying aloft is not risked.
                    Tell(unit, name + " (" + flown + "): the Fly check cannot be made (" + modifier.Missing + " unavailable); the character lands.");
                    QueueLanding(unit);
                    return;
                }

                FlyCheckResult result = Roll(unit, modifier.Total, dc.Value);
                if (result.Success)
                {
                    Tell(unit, name + " at the end of the turn (" + flown + "): " + result.Describe() + "; still aloft.");
                    return;
                }

                Tell(unit, name + " at the end of the turn (" + flown + "): " + result.Describe() + "; the character lands.");
                QueueLanding(unit);
            }
            catch (Exception exception)
            {
                Main.Log("Pilot end-of-turn check failed: " + exception.Message);
            }
        }

        private static void QueueLanding(UnitEntityData unit)
        {
            long serial = FlightApi.FlightSerialOf(unit);
            if (serial >= 0) landings.Add(new KeyValuePair<string, long>(unit.UniqueId, serial));
        }

        /// <summary>Per frame: the controlled landings failed checks asked for.</summary>
        internal static void Tick()
        {
            if (landings.Count == 0) return;
            var waiting = new List<KeyValuePair<string, long>>();
            foreach (KeyValuePair<string, long> landing in landings)
            {
                int outcome = FlightApi.LandAfterFailedCheck(landing.Key, landing.Value);
                if (outcome < 0) waiting.Add(landing); // inside one of Flight's own operations: next frame
                else if (outcome > 0) ControlledLandings++;
            }

            landings.Clear();
            landings.AddRange(waiting);
        }
    }
}
