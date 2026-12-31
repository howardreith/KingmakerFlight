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
    /// flight uses a priced ground click. Ctrl also edits height.</item>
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
        public const string NativeMoveStopped = "click a flight destination to check the movement cost before flying";

        // The risk the flight panel (and the controller through it) showed for a planned climb, from the frame it was
        // first shown: its confirmation is only for that risk, flight and turn (owner review of S07).
        private sealed class ShownPanelRisk
        {
            public string UnitId;
            public UnitEntityData Unit;
            public long Flight;
            public CombatMode Mode;
            public object Turn;
            public long CommandEpoch;
            public long ModeEpoch;
            public float From;
            public float Target;
            public int? Modifier;
            public int? Dc;

            // The risk the panel displayed on its latest frame: a confirmation is refused if the risk is now worse than
            // what was first shown or what was last on screen (correction-round review).
            public int? DisplayedModifier;
            public int? DisplayedDc;

            // What the frame before the latest displayed (the latest can be this frame's, refreshed before the controller's
            // poll reads its button: follow-up review), and the frame of the latest.
            public int? EarlierModifier;
            public int? EarlierDc;
            public int DisplayedFrame;

            // The frame from which the offer has been on screen as an allowed one (a confirmation in that frame or before
            // it was made on something not yet seen: owner review of candidate 2).
            public int AllowedSinceFrame = int.MaxValue;
        }

        private static ShownPanelRisk panelShown;

        /// <summary>Above zero while the flight panel's Confirm (or the controller's, through it) is carried out.</summary>
        internal static int PanelDepth;

        // Each flyer's climb offered by key, waiting for its confirming press: the order's terms (speed, source, flight, turn:
        // Codex R1-F3 of Sprint 13 stage B), the risk shown (owner review of S07), and since Sprint 18 the combat mode and the
        // order it was offered over, one offer per flyer (A4: a press over several selected flyers kept only the last).
        private static readonly ClimbConfirmations keyOffers = new ClimbConfirmations();

        // The flyers behind the key offers, by id (FINAL R1-F3: the interruption rule asks whether a list has one waiting).
        private static readonly Dictionary<string, UnitEntityData> offerUnits = new Dictionary<string, UnitEntityData>(StringComparer.Ordinal);

        /// <summary>
        /// FINAL R1-F3: whether a climb confirmation is pending for a flyer <paramref name="on"/> accepts: a key offer still within its
        /// window, or the risk the panel shows. An empty AI-only interruption must leave it confirmable (S21's rule).
        /// </summary>
        internal static bool ConfirmationWaiting(Func<UnitEntityData, bool> on)
        {
            float now = Time.realtimeSinceStartup;
            foreach (var pair in offerUnits) if (keyOffers.Waiting(pair.Key, now) && on(pair.Value)) return true;
            ShownPanelRisk shown = panelShown;
            return shown?.Unit != null && on(shown.Unit);
        }

        // A turn that has ended, with what it needs settled on the next frame (never inside the game's turn ending).
        private sealed class EndedTurn
        {
            public UnitEntityData Unit;
            public long Flight;
            public float Airborne;
            public float? NormalMove;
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

        /// <summary>The game's own move orders refused before they started (the backstop counts in NativeMovesStopped).</summary>
        public static int NativeMovesRefused { get; private set; }

        /// <summary>Five-foot steps let through under the pilot (the game's own step, counted as flight).</summary>
        public static int FiveFootStepsAllowed { get; private set; }

        /// <summary>Confirmations refused because the risk shown had changed (keys and panel), since load.</summary>
        public static int StaleConfirmations { get; private set; }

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
            TurnLifecycle.TurnStarted += OnTurnStartedForList;
            subscribed = true;
        }

        internal static void Stop()
        {
            if (subscribed)
            {
                TurnLifecycle.TurnEnding -= OnTurnEnding;
                TurnLifecycle.TurnStarted -= OnTurnStartedForList;
            }

            subscribed = false;
            Reset();
        }

        internal static void Reset()
        {
            // S17-1: no lock or round left behind when Flight is disabled or reloaded (charter §7).
            Lockout.Clear();
            turnRounds.Clear();
            rounds.Clear();
            groundRounds.Clear();
            keyOffers.Clear();
            offerUnits.Clear();
            panelShown = null;
            landings.Clear();
            ended.Clear();
            freshUnit = freshText = null;
        }

        /// <summary>
        /// Maneuvers failed and still locked out, carried across combat-mode switches until a round of combat time completes
        /// (Pro review R12): a turn-based turn ending in turn-based combat, or a real-time round.
        /// </summary>
        internal static readonly ManeuverLockout Lockout = new ManeuverLockout();

        // Turn-based turns that ended, counted as completed rounds once combat is seen still turn-based (a switch to real
        // time ends the turn too, and must not count).
        private static readonly List<KeyValuePair<string, int>> turnRounds = new List<KeyValuePair<string, int>>();

        /// <summary>The check context for the unit's orders now: its Fly modifier and the maneuvers it failed and may not retry.</summary>
        internal static PilotCheckContext CheckContext(UnitEntityData unit)
        {
            TurnTravel travel = FlightTravel.Current(unit);
            return new PilotCheckContext
            {
                Modifier = FlightApi.FlyModifierOf(unit), FailedThisTurn = ManeuverLockout.Union(travel?.FailedManeuvers, Lockout.Active(unit.UniqueId)), Mode = FlightInput.CurrentCombatMode(),
            };
        }

        // The turn a confirmation is bound to: the turn-based turn, none in real time (the game can keep its last turn as
        // current after a switch, so a turn-based offer must not pass as a real-time one: Sprint 18, A3).
        private static object CheckTurn(CombatMode mode) => mode == CombatMode.TurnBased ? Game.Instance?.TurnBasedCombatController?.CurrentTurn : null;

        // Sprint 18 (R1-F1): counts combat-mode changes as Flight's frame sees them, so an offer does not survive a round trip.
        private static long modeEpoch;
        private static CombatMode lastMode;

        /// <summary>
        /// The unit's command and combat-mode epochs as one token: a held panel press records it at pointer-down, and its click
        /// acts only if no command, replacement or mode change came between (Codex R2, R1-F1).
        /// </summary>
        internal static string SituationOf(UnitEntityData unit) => unit == null ? null : FlightAim.CommandEpochOf(unit) + "|" + modeEpoch;

        private static void NoteMode()
        {
            CombatMode mode = FlightInput.CurrentCombatMode();
            if (mode == lastMode) return;
            lastMode = mode;
            modeEpoch++;
        }

        /// <summary>
        /// Rolls the order's one check (its highest DC) for <paramref name="unit"/>, with one reading of its modifier.
        /// Returns the result, or null with <paramref name="refusal"/> when it cannot be rolled (an input missing, a
        /// maneuver failed this turn). A failure marks every maneuver of the order failed for the turn.
        /// </summary>
        internal static FlyCheckResult? RollOrder(UnitEntityData unit, ManeuverCost cost, FlyModifier modifier, string what, out string refusal)
        {
            // The decision the click approved: the revalidated quote's own modifier, with this turn's failures as they are now.
            CombatMode mode = FlightInput.CurrentCombatMode();
            PilotCheckContext context = new PilotCheckContext { Modifier = modifier, FailedThisTurn = ManeuverLockout.Union(FlightTravel.Current(unit)?.FailedManeuvers, Lockout.Active(unit.UniqueId)), Mode = mode };
            refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null || cost?.CheckDc == null) return null;
            FlyCheckResult result = Roll(unit, context.Modifier.Total, cost.CheckDc.Value);
            if (!result.Success)
            {
                TurnTravel travel = FlightTravel.Current(unit);
                foreach (ManeuverReason reason in cost.Reasons)
                {
                    travel?.MarkFailed(reason.Key);
                    Lockout.Fail(unit.UniqueId, reason.Key);
                }
            }

            string maneuvers = string.Join(", ", cost.Reasons.Select(r => r.What).ToArray());
            Tell(unit, what + " (" + maneuvers + "): " + result.Describe()
                + (result.Success ? "." : "; the order was not carried out, and that maneuver cannot be tried again " + ManeuverEligibility.RetryAfter(mode) + "."));
            FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, maneuvers, result,
                result.Success ? "The order goes ahead." : PilotLog.Blocked(mode, cost.Reasons.Select(r => r.Key).ToArray())), PilotLog.Breakdown(context.Modifier));
            return result;
        }

        /// <summary>
        /// The gate for a climb from the air that is not part of an order already rolled for (a key, the flight panel or
        /// the gamepad through it, or the API): a vertical climb, check DC 20. Null lets the climb go on.
        /// </summary>
        internal static string ClimbGate(UnitEntityData unit, float from, float rise)
        {
            LastWasPreview = false;
            ManeuverCost cost = ManeuverCost.Of(0f, from, from + rise, new List<RouteBend>(), FlightApi.RatesOf(unit).DescentShare);
            if (cost.CheckDc == null) return null;
            PilotCheckContext context = CheckContext(unit);
            string refusal = AimPlan.PilotCheckRefusal(cost, context);
            if (refusal != null) return refusal;
            CombatMode mode = FlightInput.CurrentCombatMode();
            object turn = CheckTurn(mode);
            long flight = FlightApi.FlightSerialOf(unit);
            if (KeyDepth > 0)
            {
                // A confirmation is for this flyer's own offer, on its terms and for the risk its preview showed: a lower
                // modifier or a higher DC needs a new preview.
                var offer = new ClimbConfirmations.Offer
                {
                    UnitId = unit.UniqueId, Flight = flight, Mode = mode, Turn = turn, Order = FlightAim.CurrentOrderOf(unit), Terms = FlightApi.OrderTerms(unit),
                    From = from, Rise = rise, Modifier = context.Modifier.Total, Dc = cost.CheckDc.Value,
                    CommandEpoch = FlightAim.CommandEpochOf(unit), ModeEpoch = modeEpoch,
                };
                ClimbConfirmations.Answer answer = keyOffers.Press(offer, Time.realtimeSinceStartup, ConfirmSeconds, out ClimbConfirmations.Offer pending);
                if (answer == ClimbConfirmations.Answer.Confirmed) offerUnits.Remove(unit.UniqueId);
                else offerUnits[unit.UniqueId] = unit;
                if (answer != ClimbConfirmations.Answer.Confirmed)
                {
                    bool worse = answer == ClimbConfirmations.Answer.Changed;
                    if (worse) StaleConfirmations++;
                    LastWasPreview = true;
                    float chance = FlyRules.Chance(context.Modifier.Total, cost.CheckDc.Value);
                    // Real time has no turn movement: the climb takes the time its price would (Sprint 16, owner item 7).
                    string price = mode == CombatMode.RealTime
                        ? " takes as long as " + FlightPanelText.Feet(rise * 2f) + " of flight (twice the rise)"
                        : " costs " + FlightPanelText.Feet(rise * 2f) + " of movement (twice the rise)";
                    return (worse ? "the Fly check changed since the last press (Fly " + FlyCheckText.Signed(pending.Modifier) + " is now " + FlyCheckText.Signed(context.Modifier.Total) + "): " : "")
                        + "climbing " + rise.ToString("0.0") + " m straight up" + price + " and needs a Fly check, DC "
                        + cost.CheckDc.Value + " (vertical climb): Fly " + FlyCheckText.Signed(context.Modifier.Total) + ", " + FlyCheckText.Percent(chance)
                        + " to succeed; on a failure the climb is not made and steep climbs are blocked " + ManeuverEligibility.BlockedFor(mode) + ". Press again within " + ((int)ConfirmSeconds) + " s to try";
                }

                Confirmations++;
            }
            else if (PanelDepth > 0)
            {
                // The panel's (and the controller's) confirmation is for the risk the panel showed, for this flight and
                // turn: otherwise it is refused once, with the new risk now shown, and the next confirmation rolls it.
                ShownPanelRisk shown = panelShown;
                bool same = shown != null && shown.UnitId == unit.UniqueId && shown.Flight == flight && shown.Mode == mode && ReferenceEquals(shown.Turn, turn)
                    && shown.CommandEpoch == FlightAim.CommandEpochOf(unit) && shown.ModeEpoch == modeEpoch
                    && Mathf.Abs(shown.From - from) < 0.001f && Mathf.Abs(shown.Target - (from + rise)) < 0.001f;
                // Seen first: the offer must have been on screen, allowed, on an earlier frame (an edit and a confirmation in one
                // frame, or a refusal that became affordable on the confirming frame, only show the offer).
                bool unseen = shown == null || shown.AllowedSinceFrame >= Time.frameCount;
                bool worse = unseen || !same || !shown.Modifier.HasValue || !shown.Dc.HasValue
                    || context.Modifier.Total < Math.Max(shown.Modifier.Value, Math.Max(shown.DisplayedModifier ?? shown.Modifier.Value, shown.EarlierModifier ?? shown.Modifier.Value))
                    || cost.CheckDc.Value > Math.Min(shown.Dc.Value, Math.Min(shown.DisplayedDc ?? shown.Dc.Value, shown.EarlierDc ?? shown.Dc.Value));
                if (worse)
                {
                    StaleConfirmations++;
                    panelShown = new ShownPanelRisk
                    {
                        UnitId = unit.UniqueId, Unit = unit, Flight = flight, Mode = mode, Turn = turn, CommandEpoch = FlightAim.CommandEpochOf(unit), ModeEpoch = modeEpoch,
                        From = from, Target = from + rise, Modifier = context.Modifier.Total, Dc = cost.CheckDc.Value,
                        DisplayedModifier = context.Modifier.Total, DisplayedDc = cost.CheckDc.Value,
                    };
                    LastWasPreview = true;
                    if (unseen && same) panelShown.AllowedSinceFrame = int.MaxValue;
                    return "the Fly check for this climb is not the one shown (now DC " + cost.CheckDc.Value + ", Fly " + FlyCheckText.Signed(context.Modifier.Total) + ", "
                        + FlyCheckText.Percent(FlyRules.Chance(context.Modifier.Total, cost.CheckDc.Value)) + "); check it and confirm again";
                }
            }

            FlyCheckResult result = Roll(unit, context.Modifier.Total, cost.CheckDc.Value);
            string climb = "vertical climb " + rise.ToString("0.0") + " m";
            if (result.Success)
            {
                Tell(unit, "vertical climb: " + result.Describe() + ".");
                FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, climb, result, "The climb goes ahead."), PilotLog.Breakdown(context.Modifier));
                return null;
            }

            FlightTravel.Current(unit)?.MarkFailed("steep climb");
            // Sprint 18, A: as an aimed order's failure, a failed direct climb holds across combat-mode switches until the
            // flyer completes a round of combat time (it used to mark the turn only).
            Lockout.Fail(unit.UniqueId, "steep climb");
            string again = ManeuverEligibility.RetryAfter(mode);
            Tell(unit, "vertical climb: " + result.Describe() + "; the climb was not made, and cannot be tried again " + again + ".");
            FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, climb, result, PilotLog.Blocked(mode, "steep climb")), PilotLog.Breakdown(context.Modifier));
            return "the Fly check for the climb failed (" + result.Describe() + "); it cannot be tried again " + again;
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
            return FlyCheckText.WithCheck(check, text);
        }

        /// <summary>A controlled landing after a failed check, made on the next frame and retried while Flight is busy (Sprint 16: a hit to the wings).</summary>
        internal static void QueueLanding(string unitId, long flight) => landings.Add(new KeyValuePair<string, long>(unitId, flight));

        /// <summary>One check with the game's own d20, counted as the pilot's other checks (Sprint 16: a hit to the wings).</summary>
        internal static FlyCheckResult RollFor(UnitEntityData unit, int modifier, int dc) => Roll(unit, modifier, dc);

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
            // Pinned: a message that follows within its time (an aim cancelled as the actor changes) goes under the roll.
            FlightInput.Pin(LastCheck);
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
                // S17-1: a lock waiting on a flyer that landed still ends with its turn (a round of combat time, airborne or not).
                if (unit != null && turn != null && !FlightApi.IsHeldAirborne(unit) && Lockout.Active(unit.UniqueId).Count != 0
                    && !settledTurns.TryGetValue(turn, out object _))
                {
                    settledTurns.Add(turn, null);
                    turnRounds.Add(new KeyValuePair<string, int>(unit.UniqueId, Time.frameCount));
                    return;
                }
                if (unit == null || turn == null || !FlightApi.PilotEnabled || !FlightApi.IsHeldAirborne(unit)) return;
                // The Fly spell's descent is not flight the pilot judges (stage C, Codex R1-F4).
                if (FlyDescent.Descending(unit)) return;
                if (settledTurns.TryGetValue(turn, out object _)) return;
                settledTurns.Add(turn, null);
                turnRounds.Add(new KeyValuePair<string, int>(unit.UniqueId, Time.frameCount));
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

        // What an ended turn needs: rolled while turn-based combat goes on, for the flight it ended with. In real-time combat
        // the same judgement closes each creature round (owner item 7).
        private static void Settle(EndedTurn turn, bool realTime = false)
        {
            UnitEntityData unit = turn.Unit;
            // Still this flight, still held (not releasing: a lost source's restoration may be pending), still in
            // the same combat mode: otherwise nothing is rolled and nothing is said (owner review of S07).
            if (unit == null || FlightApi.FlightSerialOf(unit) != turn.Flight || !FlightApi.IsHeldAirborne(unit)
                || FlightInput.CurrentCombatMode() != (realTime ? CombatMode.RealTime : CombatMode.TurnBased)) return;
            if (FlyDescent.Descending(unit)) return;
            SustainKind kind = SustainRules.Classify(true, turn.Airborne, turn.NormalMove, turn.AutomaticHover);
            int? dc = SustainRules.Dc(kind);
            if (!dc.HasValue) return;
            SustainChecks++;
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            string name = SustainRules.Name(kind).ToLowerInvariant();
            // A real-time round's check says so (Pro review R13); a turn-based one names the turn.
            string when = realTime ? " at the end of the round" : " at the end of the turn";
            string flown = "flew " + FlightPanelText.Feet(turn.Airborne) + " of " + (turn.NormalMove.HasValue ? FlightPanelText.Feet(turn.NormalMove.Value) : "an unknown move");
            if (!modifier.Available)
            {
                // No modifier is made up: without one the check cannot be made, and staying aloft is not risked.
                Tell(unit, name + " (" + flown + "): the Fly check cannot be made (" + modifier.Missing + " unavailable); the character lands.");
                FlightCombatLog.Write(PilotLog.Note(unit.CharacterName, name + when, "The Fly check cannot be made (" + modifier.Missing + " unavailable); lands safely."));
                landings.Add(new KeyValuePair<string, long>(unit.UniqueId, turn.Flight));
                return;
            }

            FlyCheckResult result = Roll(unit, modifier.Total, dc.Value);
            string sustain = name + (realTime ? " at round end (" : " at turn end (") + flown + ")";
            if (result.Success)
            {
                Tell(unit, name + when + " (" + flown + "): " + result.Describe() + "; still aloft.");
                FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, sustain, result, "Stays aloft."), PilotLog.Breakdown(modifier));
                return;
            }

            Tell(unit, name + when + " (" + flown + "): " + result.Describe() + "; the character lands.");
            FlightCombatLog.Write(PilotLog.Line(unit.CharacterName, sustain, result, "Lands safely; no damage."), PilotLog.Breakdown(modifier));
            landings.Add(new KeyValuePair<string, long>(unit.UniqueId, turn.Flight));
        }

        // Sprint 16 (owner item 7): real-time combat has no turns to judge. Each airborne flyer's own flight is judged per
        // creature round, 6 s of game time from when it was first seen airborne in real-time combat (pause stops the
        // clock): the horizontal distance its own movement covered in that round decides hover (none), slow flight (up to
        // half of one normal move, 3 s at its speed) or routine flight, once per completed round. Maneuver checks for
        // turns and steep climbs stay with turn-based orders. Switching mode or landing starts afresh.
        // The round's clock is Core's (RoundClock); the flight it belongs to and the last position seen are the game's.
        private sealed class RealTimeRound
        {
            public long Flight;
            public RoundClock Clock;
            public Vector3 Last;
        }

        private static readonly Dictionary<string, RealTimeRound> rounds = new Dictionary<string, RealTimeRound>(StringComparer.Ordinal);
        private static readonly Dictionary<string, RoundClock> groundRounds = new Dictionary<string, RoundClock>(StringComparer.Ordinal);

        /// <summary>Real-time rounds judged since load (tests).</summary>
        public static int RealTimeRounds { get; private set; }

        /// <summary>
        /// Sprint 18 (A), diagnostics: the latest lockouts a completed round cleared, "frame name: keys (cause, mode)", so the lab
        /// can tell a round that genuinely completed during a mode switch from one counted by the switch itself.
        /// </summary>
        internal static readonly List<string> LockoutClears = new List<string>();

        /// <summary>
        /// The unit's real-time round now (Codex R3, R1-F5; the lab): game seconds into it, the game time it started, and the
        /// failed maneuvers its lockout holds, "elapsed|start|now|locked"; null when it has no real-time round running.
        /// </summary>
        internal static string RoundOf(UnitEntityData unit)
        {
            if (unit == null) return null;
            var plain = System.Globalization.CultureInfo.InvariantCulture;
            double now = Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0;
            string locked = string.Join(",", Lockout.Active(unit.UniqueId).ToArray());
            if (!rounds.TryGetValue(unit.UniqueId, out RealTimeRound round)) return "-|-|" + now.ToString("0.000", plain) + "|" + locked;
            return (now - round.Clock.Start).ToString("0.000", plain) + "|" + round.Clock.Start.ToString("0.000", plain) + "|" + now.ToString("0.000", plain) + "|" + locked;
        }

        private static void CompleteRound(string unitId, string cause)
        {
            ICollection<string> held = Lockout.Active(unitId);
            if (held.Count != 0)
            {
                LockoutClears.Add(Time.frameCount + " " + unitId + ": " + string.Join(",", held.ToArray()) + " (" + cause + ", " + FlightInput.CurrentCombatMode()
                    + ", game " + (Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + ")");
                if (LockoutClears.Count > 12) LockoutClears.RemoveAt(0);
            }
            Lockout.RoundCompleted(unitId);
        }



        private static void TickRealTime()
        {
            if (!FlightApi.PilotEnabled)
            {
                rounds.Clear();
                turnRounds.Clear();
                Lockout.Clear();
                return;
            }
            CombatMode mode = FlightInput.CurrentCombatMode();
            // A turn-based turn that ended counts as a completed round once combat is still turn-based two frames on.
            for (int i = turnRounds.Count - 1; i >= 0; i--)
            {
                if (Time.frameCount - turnRounds[i].Value < 2) continue;
                if (mode == CombatMode.TurnBased) CompleteRound(turnRounds[i].Key, "turn ended " + (Time.frameCount - turnRounds[i].Value) + " frames ago, still turn-based");
                turnRounds.RemoveAt(i);
            }
            if (mode == CombatMode.OutOfCombat)
            {
                rounds.Clear();
                Lockout.Clear();
                return;
            }
            // Switching to turn-based and back never restarts a round: its clock stands still meanwhile (owner item 7).
            if (mode != CombatMode.RealTime) return;
            if (Game.Instance.IsPaused) return;
            double now = Game.Instance.TimeController.GameTime.TotalSeconds;
            float delta = Game.Instance.TimeController.GameDeltaTime;
            foreach (UnitEntityData unit in Game.Instance.Player.Party)
            {
                if (unit == null || !FlightApi.IsHeldAirborne(unit) || FlyDescent.Descending(unit))
                {
                    if (unit == null) continue;
                    rounds.Remove(unit.UniqueId);
                    // S17-1: a lock waiting on a grounded unit ends with its own six-second round.
                    if (Lockout.Active(unit.UniqueId).Count == 0) { groundRounds.Remove(unit.UniqueId); continue; }
                    if (!groundRounds.TryGetValue(unit.UniqueId, out RoundClock ground)) groundRounds[unit.UniqueId] = new RoundClock(now);
                    else if (ground.Tick(now, delta, 0f, false, 0f).HasValue) { groundRounds.Remove(unit.UniqueId); CompleteRound(unit.UniqueId, "grounded real-time round"); }
                    continue;
                }
                ManeuverProfile profile = FlightApi.ProfileOf(unit);
                if (profile == null || !profile.PilotApplies) continue;
                long flight = FlightApi.FlightSerialOf(unit);
                Vector3 at = unit.Position;
                if (!rounds.TryGetValue(unit.UniqueId, out RealTimeRound round) || round.Flight != flight)
                {
                    rounds[unit.UniqueId] = new RealTimeRound { Flight = flight, Clock = new RoundClock(now), Last = at };
                    continue;
                }
                // Only the flyer's own movement counts (RoundClock bounds it by its speed); time outside real time is not counted.
                float step = new Vector2(at.x - round.Last.x, at.z - round.Last.z).magnitude;
                round.Last = at;
                float? completed = round.Clock.Tick(now, delta, step, unit.View?.AgentASP?.IsReallyMoving == true, unit.CurrentSpeedMps);
                if (!completed.HasValue) continue;
                RealTimeRounds++;
                CompleteRound(unit.UniqueId, "real-time round");
                float airborne = completed.Value;
                Settle(new EndedTurn { Unit = unit, Flight = flight, Airborne = airborne, NormalMove = FlyReadings.NormalMoveMetres(unit), AutomaticHover = profile.AutomaticHover }, true);
            }
        }

        /// <summary>Per frame: ended turns settled, the landings failed checks asked for, and the game's own moves stopped.</summary>
        internal static void Tick()
        {
            NoteMode();
            try { TickRealTime(); }
            catch (Exception exception) { Main.Log("Pilot real-time round failed: " + exception.Message); }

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
                    // A queued landing of a flight now in the Fly spell's descent is obsolete: the descent lands it.
                    if (FlyDescent.DescendingId(landing.Key, landing.Value)) continue;
                    string before = FlightInput.CurrentMessage;
                    int outcome = FlightApi.LandAfterFailedCheck(landing.Key, landing.Value);
                    if (outcome < 0) waiting.Add(landing); // inside one of Flight's own operations: next frame
                    else if (outcome > 0)
                    {
                        ControlledLandings++;
                        // The release may end a previewed order with its own message: the roll stays on screen above it.
                        string after = FlightInput.CurrentMessage;
                        if (LastCheck != null && after != before && after != null && !after.Contains(LastCheck)) FlightInput.ShowMessage(LastCheck + "\n" + after);
                    }
                }

                landings.Clear();
                landings.AddRange(waiting);
            }

            StopNativeMoves();
        }

        // The acting flyer's own command list as Flight's frame last saw it (the game's click prediction swaps in a
        // temporary list; its calls are never the player's orders).
        private static UnitEntityData realListUnit;
        private static Kingmaker.UnitLogic.Commands.UnitCommands realList;

        /// <summary>
        /// Whether the game's own move order about to run for the acting airborne flyer under the pilot is refused before
        /// it starts (its route would be neither priced nor checked). A five-foot step (the turn's own step mode) goes
        /// through: it is the game's legal step and counts as flight. The game's click prediction (a temporary list) and
        /// Flight's own moves are never refused. Never throws.
        /// </summary>
        internal static bool RefuseNativeMove(Kingmaker.UnitLogic.Commands.UnitCommands commands, UnitCommand command, bool flightIssuing)
        {
            try
            {
                if (flightIssuing || !(command is UnitMoveTo) || !FlightApi.PilotEnabled || FlightAim.IsOwnMove(command)) return false;
                TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                UnitEntityData unit = turn?.Unit;
                if (unit == null || !ReferenceEquals(unit, realListUnit) || !ReferenceEquals(commands, realList)) return false;
                if (!FlightApi.IsHeldAirborne(unit) || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return false;
                // Only the player's own orders: a flyer that is not under direct control (frightened, panicked, confused)
                // moves as the game makes it, its compulsory flight included (correction-round review).
                if (!PlayerDirected(unit)) return false;
                if (turn.EnabledFiveFootStep)
                {
                    FiveFootStepsAllowed++;
                    return false;
                }

                NativeMovesRefused++;
                string why = NativeMoveRefusal();
                Main.Log("Pilot: " + unit.CharacterName + ": " + why + ".");
                FlightInput.ShowMessage(unit.CharacterName + ": " + why + ".");
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Why a horizontal flight order cannot be made after this turn's five-foot step, or null.</summary>
        internal static string StepRefusal(UnitEntityData unit)
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (unit == null || turn?.Unit != unit) return null;
            // The step already taken is the reason even while the game holds the step mode on for the rest of its allowance.
            return PilotRules.StepRefusal(turn.MetersMovedByFiveFootStep > 0.001f || turn.TimeMovedByFiveFootStep > 0.001f, turn.EnabledFiveFootStep);
        }

        /// <summary>Whether the unit's orders are the player's: under direct control and not panicked.</summary>
        internal static bool PlayerDirected(UnitEntityData unit)
        {
            try
            {
                return unit != null && unit.IsDirectlyControllable && !unit.Descriptor.State.IsPanicked;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The acting flyer's own command list, taken as its turn starts (before any click prediction can swap in a
        // temporary list), so the first order of a new actor is judged at once (correction-round review).
        private static void OnTurnStartedForList(UnitEntityData unit, TurnController turn)
        {
            realListUnit = unit;
            realList = unit?.Commands;
        }

        /// <summary>Explain the priced order path for the current device and control setting.</summary>
        internal static string NativeMoveRefusal() => Game.Instance != null && Game.Instance.IsControllerGamepad
            ? (FlightAim.DestinationMode
                ? "select one unlinked flyer and hold D-pad right to aim and confirm a priced flight"
                : "use a ground click to check the flight price or enable destination controls to aim with a controller. Nothing was moved or spent")
            : FlightAim.DestinationMode ? "click a displayed flight destination to use its approved route"
            : NativeMoveStopped + ". Nothing was moved or spent";

        // The game's own move order for the acting airborne flyer under the pilot is stopped (its route is neither priced
        // nor checked); Flight's own orders are not touched. A backstop: such orders are refused before they start.
        private static void StopNativeMoves()
        {
            TurnController turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            UnitEntityData unit = turn?.Unit;
            realListUnit = unit;
            realList = unit?.Commands;
            if (unit == null || !FlightApi.PilotEnabled || !FlightApi.IsHeldAirborne(unit) || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode()) || !PlayerDirected(unit)) return;
            if (turn.EnabledFiveFootStep) return; // the game's own five-foot step
            foreach (UnitCommand command in unit.Commands.Raw.ToList())
            {
                if (command == null || command.IsFinished || !(command is UnitMoveTo) || FlightAim.IsOwnMove(command)) continue;
                command.Interrupt();
                NativeMovesStopped++;
                Main.Log("Pilot: " + unit.CharacterName + ": " + NativeMoveRefusal() + " (stopped).");
                FlightInput.ShowMessage(unit.CharacterName + ": " + NativeMoveRefusal() + ".");
            }
        }

        /// <summary>
        /// The flight panel shows the check of a planned climb: the risk it shows is recorded from the first frame it is
        /// shown for this plan, flight and turn (a later change of risk is shown as it happens but needs a new confirmation).
        /// </summary>
        /// <summary>A panel plan was made, changed or dropped: the risk it shows is recorded afresh from its next frame.</summary>
        internal static void ForgetPanelShown() => panelShown = null;

        internal static void NotePanelShown(UnitEntityData unit, float from, float target) => NotePanelShown(unit, from, target, true);

        /// <summary>The panel shows a planned climb from the air under the pilot, allowed or refused, this frame.</summary>
        internal static void NotePanelShown(UnitEntityData unit, float from, float target, bool allowed)
        {
            if (unit == null) return;
            CombatMode mode = FlightInput.CurrentCombatMode();
            object turn = CheckTurn(mode);
            long flight = FlightApi.FlightSerialOf(unit);
            ShownPanelRisk shown = panelShown;
            ManeuverCost cost = ManeuverCost.Of(0f, from, target, new List<RouteBend>(), FlightApi.RatesOf(unit).DescentShare);
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            int? shownModifier = modifier.Available ? modifier.Total : (int?)null;
            if (shown != null && shown.UnitId == unit.UniqueId && shown.Flight == flight && shown.Mode == mode && ReferenceEquals(shown.Turn, turn)
                && shown.CommandEpoch == FlightAim.CommandEpochOf(unit) && shown.ModeEpoch == modeEpoch && Mathf.Abs(shown.From - from) < 0.001f
                && Mathf.Abs(shown.Target - target) < 0.001f)
            {
                if (shown.DisplayedFrame != Time.frameCount)
                {
                    shown.EarlierModifier = shown.DisplayedModifier;
                    shown.EarlierDc = shown.DisplayedDc;
                }

                shown.DisplayedModifier = shownModifier;
                shown.DisplayedDc = cost.CheckDc;
                shown.DisplayedFrame = Time.frameCount;
                if (!allowed) shown.AllowedSinceFrame = int.MaxValue;
                else if (shown.AllowedSinceFrame == int.MaxValue) shown.AllowedSinceFrame = Time.frameCount;
                return;
            }

            panelShown = new ShownPanelRisk
            {
                UnitId = unit.UniqueId, Unit = unit, Flight = flight, Mode = mode, Turn = turn, CommandEpoch = FlightAim.CommandEpochOf(unit), ModeEpoch = modeEpoch,
                From = from, Target = target, Modifier = shownModifier, Dc = cost.CheckDc,
                DisplayedModifier = shownModifier, DisplayedDc = cost.CheckDc, AllowedSinceFrame = allowed ? Time.frameCount : int.MaxValue,
            };
        }

        /// <summary>
        /// The normal readout's line for the acting flyer under the pilot (shown with the panel hidden and with the
        /// controller's overlay closed or open): what the end of its turn needs now, the chance, and what a failure does.
        /// Null when the pilot does not apply.
        /// </summary>
        internal static string ReadoutLine(UnitEntityData unit)
        {
            if (!FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode()) || !FlightApi.IsHeldAirborne(unit)) return null;
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel == null) return null;
            ManeuverProfile profile = FlightApi.ProfileOf(unit);
            bool hover = profile != null && profile.AutomaticHover;
            FlyModifier modifier = FlightApi.FlyModifierOf(unit);
            bool available = modifier != null && modifier.Available;
            int total = modifier?.Total ?? 0;
            string name = unit.CharacterName;
            if (pilotLine != null && ReferenceEquals(pilotLineName, name) && pilotLineAirborne == travel.AirborneMetres && pilotLineNormal == travel.NormalMoveMetres
                && pilotLineHover == hover && pilotLineAvailable == available && pilotLineTotal == total)
                return pilotLine;
            string line = name + " · " + Projection(travel.AirborneMetres, travel.NormalMoveMetres, hover, modifier);
            if (string.Equals(line, pilotLine, StringComparison.Ordinal)) FlightInput.ReadoutUnchangedBuilds++;
            pilotLine = line;
            pilotLineName = name;
            pilotLineAirborne = travel.AirborneMetres;
            pilotLineNormal = travel.NormalMoveMetres;
            pilotLineHover = hover;
            pilotLineAvailable = available;
            pilotLineTotal = total;
            return line;
        }

        // The last pilot readout line and what it was made from (Sprint 17, R42: no new string while nothing it says changed).
        private static string pilotLine, pilotLineName;
        private static float pilotLineAirborne;
        private static float? pilotLineNormal;
        private static bool pilotLineHover, pilotLineAvailable;
        private static int pilotLineTotal;

        /// <summary>
        /// What the end of the turn would need after <paramref name="airborne"/> metres of flight: "Hover · DC 15 · 40% to
        /// stay up · failure lands here", "Slow flight · DC 10 · …" or "Routine flight · no check".
        /// </summary>
        internal static string Projection(float airborne, float? normalMove, bool automaticHover, FlyModifier modifier)
        {
            SustainKind kind = SustainRules.Classify(true, airborne, normalMove, automaticHover);
            int? dc = SustainRules.Dc(kind);
            if (!dc.HasValue) return SustainRules.Name(kind) + " · no check at turn end";
            return SustainRules.Name(kind) + " · DC " + dc.Value + " · "
                + (modifier != null && modifier.Available ? FlyCheckText.Percent(FlyRules.Chance(modifier.Total, dc.Value)) + " to stay up · failure lands here" : "the check cannot be made: lands at turn end");
        }

        /// <summary>Adds the projected turn end to an aimed order's quote (the turn's flight so far plus its route).</summary>
        internal static void ProjectInto(UnitEntityData unit, ref AimQuote quote)
        {
            if (quote.Pilot == null || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return;
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel == null) return;
            ManeuverProfile profile = FlightApi.ProfileOf(unit);
            AimPlan.Project(ref quote, travel.AirborneMetres, travel.NormalMoveMetres, profile != null && profile.AutomaticHover, FlightApi.FlyModifierOf(unit));
        }

        /// <summary>The aim label's projection: what the end of this turn would need if the previewed order is flown, or null.</summary>
        internal static string AimProjection(UnitEntityData unit, AimQuote quote)
        {
            if (quote.Pilot == null || !FlightApi.PilotAppliesTo(unit, FlightInput.CurrentCombatMode())) return null;
            TurnTravel travel = FlightTravel.Current(unit);
            if (travel == null) return null;
            ManeuverProfile profile = FlightApi.ProfileOf(unit);
            return "after this order, turn end: " + Projection(travel.AirborneMetres + quote.Pilot.RouteMetres, travel.NormalMoveMetres, profile != null && profile.AutomaticHover, FlightApi.FlyModifierOf(unit));
        }

        /// <summary>
        /// Whether a planned climb's Fly check may be offered now (Sprint 18, R1-F2): no check needed, or one that can be rolled
        /// (not a failed maneuver still locked out, a modifier available). The panel's note is text; this is the decision, so a
        /// refusal shown in the note is never recorded as an allowed offer.
        /// </summary>
        internal static bool ClimbOfferAllowed(UnitEntityData unit, float from, float target)
        {
            if (target <= from || !FlightApi.ManeuverChecksApply(unit, FlightInput.CurrentCombatMode())) return true;
            ManeuverCost cost = ManeuverCost.Of(0f, from, target, new List<RouteBend>(), FlightApi.RatesOf(unit).DescentShare);
            return cost.CheckDc == null || AimPlan.PilotCheckRefusal(cost, CheckContext(unit)) == null;
        }

        /// <summary>The flight panel's note for a planned climb from the air under the pilot (the check it needs), or null.</summary>
        internal static string ClimbNote(UnitEntityData unit, float? from, float target)
        {
            if (!from.HasValue || target <= from.Value || !FlightApi.ManeuverChecksApply(unit, FlightInput.CurrentCombatMode())) return null;
            ManeuverCost cost = ManeuverCost.Of(0f, from.Value, target, new List<RouteBend>(), FlightApi.RatesOf(unit).DescentShare);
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
            return "Pilot: flown " + FlightPanelText.Feet(travel.AirborneMetres) + " of " + (travel.HalfSpeedMetres.HasValue ? FlightPanelText.Feet(travel.HalfSpeedMetres.Value) : "an unknown") + " (half a move); " + need + ".";
        }
    }
}
