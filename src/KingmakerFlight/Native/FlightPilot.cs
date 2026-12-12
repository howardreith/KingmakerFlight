using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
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
    /// chance and how to confirm, and changes nothing (it is not a height instruction).</item>
    /// <item>The game's own move order for an airborne flyer on its turn is stopped at once: under the pilot horizontal
    /// flight is ordered with Ctrl and the mouse, where each order is priced and checked.</item>
    /// <item>When the flyer's turn ends (TurnController.End), what staying aloft needs is settled on the next frame, while
    /// turn-based combat goes on (no travel: hover DC 15; up to half a normal move: slow flight DC 10; more: nothing),
    /// once per turn, for the flight it ended with. On a failure, or if the check cannot be made, the flyer makes a
    /// controlled landing through the ordinary release, free of movement.</item>
    /// </list>
    /// The die is the game's own (RuleRollD20 through the Rulebook). Nothing in the product fixes a die.
    /// </summary>
    internal static class FlightPilot
    {
        /// <summary>How long a key's confirmation waits for the second press (seconds of real time).</summary>
        public const float ConfirmSeconds = 5f;

        /// <summary>The message shown when the game's own move order is stopped under the pilot.</summary>
        public const string NativeMoveStopped = "with the maneuverability pilot on, fly with Ctrl and the mouse (each flight order is priced and checked); the move was stopped";

        private sealed class PendingConfirmation
        {
            public string UnitId;
            public long Flight;
            public object Turn;
            public float From;
            public float Rise;
            public float Until;
        }

        private static PendingConfirmation confirmation;

        // A turn that has ended, with what it needs settled on the next frame (never inside the game's turn ending).
        private sealed class EndedTurn
        {
            public UnitEntityData Unit;
            public long Flight;
            public float Airborne;
            public float NormalMove;
            public bool AutomaticHover;
        }

        private static readonly List<EndedTurn> ended = new List<EndedTurn>();

        // Turns whose end has been taken (each is settled once, also if the game ends it twice).
        private static readonly ConditionalWeakTable<TurnController, object> settledTurns = new ConditionalWeakTable<TurnController, object>();

        // A failed check's landing, made on the next frame.
        private static readonly List<KeyValuePair<string, long>> landings = new List<KeyValuePair<string, long>>();

        private static bool subscribed;

        /// <summary>Above zero while an order already rolled for (or needing no roll) is carried out: its climb is not gated again.</summary>
        internal static int SettledDepth;

        /// <summary>Above zero while a key command is carried out (a climb by key needs a confirming press).</summary>
        internal static int KeyDepth;

        /// <summary>Set when the gate's last answer was a key preview (not an instruction: an approved order's height change stands).</summary>
        internal static bool LastWasPreview;

        public static int ChecksRolled { get; private set; }

        public static int ChecksFailed { get; private set; }

        public static int Confirmations { get; private set; }

        public static int SustainChecks { get; private set; }

        public static int ControlledLandings { get; private set; }

        public static int NativeMovesStopped { get; private set; }

        /// <summary>The latest check, as the player was told it ("Valerie: hover: Fly d20 12 +2 = 14 vs DC 15: failure").</summary>
        public static string LastCheck { get; private set; }

        // The latest check not yet shown with its command's own result (see WithCheck), and the frame it was rolled in:
        // a command shows its result in the frame it was made, so an older roll is never put in front of a later command.
        private static string freshUnit, freshText;
        private static int freshFrame = -1;

        internal static void Start()
        {
            if (subscribed) return;
            TurnLifecycle.TurnEnding += OnTurnEnding;
            subscribed = true;
        }

        internal static void Stop()
        {
            if (subscribed) TurnLifecycle.TurnEnding -= OnTurnEnding;
            subscribed = false;
            Reset();
        }

        internal static void Reset()
        {
            confirmation = null;
            landings.Clear();
            ended.Clear();
            freshUnit = freshText = null;
        }

        /// <summary>The check context for the unit's orders now: its Fly modifier and the maneuvers it failed this turn.</summary>
        internal static PilotCheckContext CheckContext(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            return new PilotCheckContext { Modifier = FlightApi.FlyModifierOf(unit), FailedThisTurn = travel?.FailedManeuvers };
        }

        /// <summary>
        /// Rolls the order's one check (its highest DC) for <paramref name="unit"/>, with one reading of its modifier.
        /// Returns the result, or null with <paramref name="refusal"/> when it cannot be rolled (an input missing, a
        /// maneuver failed this turn). A failure marks every maneuver of the order failed for the turn.
        /// </summary>
        internal static FlyCheckResult? RollOrder(UnitEntityData unit, ManeuverCost cost, string what, out string refusal)
        {
            PilotCheckContext context = CheckContext(unit);
            refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null || cost?.CheckDc == null) return null;
            FlyCheckResult result = Roll(unit, context.Modifier.Total, cost.CheckDc.Value);
            if (!result.Success)
            {
                TurnTravel travel = FlightTravel.Current(unit);
                foreach (ManeuverReason reason in cost.Reasons) travel?.MarkFailed(reason.Key);
            }

            Tell(unit, what + " (" + string.Join(", ", cost.Reasons.Select(r => r.What).ToArray()) + "): " + result.Describe()
                + (result.Success ? "." : "; the order was not carried out, and that maneuver cannot be tried again this turn."));
            return result;
        }

        /// <summary>
        /// The gate for a climb from the air that is not part of an order already rolled for (a key, the flight panel or
        /// the gamepad through it, or the API): a vertical climb, check DC 20. Null lets the climb go on.
        /// </summary>
        internal static string ClimbGate(UnitEntityData unit, float from, float rise)
        {
            LastWasPreview = false;
            ManeuverCost cost = ManeuverCost.Of(0f, from, from + rise, new List<RouteBend>());
            if (cost.CheckDc == null) return null;
            PilotCheckContext context = CheckContext(unit);
            string refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null) return refusal;
            if (KeyDepth > 0)
            {
                object turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                long flight = FlightApi.FlightSerialOf(unit);
                PendingConfirmation pending = confirmation;
                bool confirms = pending != null && pending.UnitId == unit.UniqueId && pending.Flight == flight && ReferenceEquals(pending.Turn, turn)
                    && Mathf.Abs(pending.From - from) < 0.001f && Mathf.Abs(pending.Rise - rise) < 0.001f && Time.realtimeSinceStartup <= pending.Until;
                if (!confirms)
                {
                    confirmation = new PendingConfirmation { UnitId = unit.UniqueId, Flight = flight, Turn = turn, From = from, Rise = rise, Until = Time.realtimeSinceStartup + ConfirmSeconds };
                    LastWasPreview = true;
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

        /// <summary>
        /// The unit's command result with the check it was rolled for in front of it (the result's own message would
        /// otherwise replace the roll before the player saw it).
        /// </summary>
        internal static string WithCheck(UnitEntityData unit, string text)
        {
            if (unit == null || freshText == null || freshUnit != unit.UniqueId || freshFrame != Time.frameCount)
            {
                if (freshFrame != Time.frameCount) freshUnit = freshText = null;
                return text;
            }

            string check = freshText;
            freshUnit = freshText = null;
            return check + " " + text;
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
            freshUnit = unit.UniqueId;
            freshText = "Fly check: " + text;
            freshFrame = Time.frameCount;
            Main.Log("Pilot: " + LastCheck);
            FlightInput.ShowMessage(LastCheck);
        }

        // The game is ending a turn: if it was a flyer's own turn under the pilot, what it flew is taken now and what that
        // needs is settled on the next frame (no roll inside the game's turn ending).
        private static void OnTurnEnding(UnitEntityData unit, TurnController turn)
        {
            try
            {
                if (unit == null || turn == null || !FlightApi.PilotEnabled || !FlightApi.IsHeldAirborne(unit)) return;
                if (settledTurns.TryGetValue(turn, out object _)) return;
                settledTurns.Add(turn, null);
                ManeuverProfile profile = FlightApi.ProfileOf(unit);
                if (profile == null || !profile.PilotApplies) return;
                TurnTravel travel = FlightTravel.Finish(unit, turn);
                if (travel == null) return;
                ended.Add(new EndedTurn
                {
                    Unit = unit, Flight = FlightApi.FlightSerialOf(unit), Airborne = travel.AirborneMetres, NormalMove = travel.NormalMoveMetres, AutomaticHover = profile.AutomaticHover,
                });
            }
            catch (Exception exception)
            {
                Main.Log("Pilot end-of-turn record failed: " + exception.Message);
            }
        }

        // What an ended turn needs: rolled while turn-based combat goes on, for the flight it ended with.
        private static void Settle(EndedTurn turn)
        {
            UnitEntityData unit = turn.Unit;
            if (unit == null || FlightApi.FlightSerialOf(unit) != turn.Flight || FlightInput.CurrentCombatMode() != CombatMode.TurnBased) return;
            SustainKind kind = SustainRules.Classify(true, turn.Airborne, turn.NormalMove, turn.AutomaticHover);
            int? dc = SustainRules.Dc(kind);
            if (!dc.HasValue) return;
            SustainChecks++;
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            string name = SustainRules.Name(kind).ToLowerInvariant();
            string flown = "flew " + FlightPanelText.Feet(turn.Airborne) + " of " + FlightPanelText.Feet(turn.NormalMove);
            if (!modifier.Available)
            {
                // No modifier is made up: without one the check cannot be made, and staying aloft is not risked.
                Tell(unit, name + " (" + flown + "): the Fly check cannot be made (" + modifier.Missing + " unavailable); the character lands.");
                landings.Add(new KeyValuePair<string, long>(unit.UniqueId, turn.Flight));
                return;
            }

            FlyCheckResult result = Roll(unit, modifier.Total, dc.Value);
            if (result.Success)
            {
                Tell(unit, name + " at the end of the turn (" + flown + "): " + result.Describe() + "; still aloft.");
                return;
            }

            Tell(unit, name + " at the end of the turn (" + flown + "): " + result.Describe() + "; the character lands.");
            landings.Add(new KeyValuePair<string, long>(unit.UniqueId, turn.Flight));
        }

        /// <summary>Per frame: ended turns settled, the landings failed checks asked for, and the game's own moves stopped.</summary>
        internal static void Tick()
        {
            if (ended.Count > 0)
            {
                List<EndedTurn> due = ended.ToList();
                ended.Clear();
                foreach (EndedTurn turn in due)
                {
                    try { Settle(turn); }
                    catch (Exception exception) { Main.Log("Pilot end-of-turn check failed: " + exception.Message); }
                }
            }

            if (landings.Count > 0)
            {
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

            StopNativeMoves();
        }

        // The game's own move order for the acting airborne flyer under the pilot is stopped (its route is neither priced
        // nor checked); Flight's own orders are not touched.
        private static void StopNativeMoves()
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            if (unit == null || !FlightApi.PilotEnabled || !FlightApi.IsHeldAirborne(unit) || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return;
            foreach (UnitCommand command in unit.Commands.Raw.ToList())
            {
                if (command == null || command.IsFinished || !(command is UnitMoveTo) || FlightAim.IsOwnMove(command)) continue;
                command.Interrupt();
                NativeMovesStopped++;
                Main.Log("Pilot: " + unit.CharacterName + ": " + NativeMoveStopped + ".");
                FlightInput.ShowMessage(unit.CharacterName + ": " + NativeMoveStopped + ".");
            }
        }

        /// <summary>The flight panel's note for a planned climb from the air under the pilot (the check it needs), or null.</summary>
        internal static string ClimbNote(UnitEntityData unit, float? from, float target)
        {
            if (!from.HasValue || target <= from.Value || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return null;
            ManeuverCost cost = ManeuverCost.Of(0f, from.Value, target, new List<RouteBend>());
            if (cost.CheckDc == null) return null;
            PilotCheckContext context = CheckContext(unit);
            string refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null) return "Climb: Fly DC " + cost.CheckDc.Value + ": " + refusal + ".";
            return "Climb: Fly DC " + cost.CheckDc.Value + " (vertical), " + FlyCheckText.Signed(context.Modifier.Total) + ", "
                + FlyCheckText.Percent(FlyRules.Chance(context.Modifier.Total, cost.CheckDc.Value)) + "; confirming rolls it; a failure: no climb.";
        }

        /// <summary>
        /// The panel's note for the flyer's turn under the pilot: how far it has flown, and what the end of the turn needs
        /// to stay aloft with its chance. Null when the pilot does not apply.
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
            string need = !dc.HasValue ? "no check needed at turn end"
                : SustainRules.Name(kind).ToLowerInvariant() + " check DC " + dc.Value + " at turn end"
                    + (modifier.Available ? " (" + FlyCheckText.Signed(modifier.Total) + ", " + FlyCheckText.Percent(FlyRules.Chance(modifier.Total, dc.Value)) + ")" : " (cannot be made: it would land)");
            return "Pilot: flown " + FlightPanelText.Feet(travel.AirborneMetres) + " of " + FlightPanelText.Feet(travel.HalfSpeedMetres) + " (half a move); " + need + ".";
        }
    }
}
