using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using KingmakerFlight.Core;

namespace KingmakerFlight.Native
{
    /// <summary>
    /// The Fly spell's end in flight (Sprint 13 stage C, <see cref="MagicalDescent"/>). When the exact Fly effect a flight is
    /// bound to is removed, the removal is classified there and then: a successful Dispel Magic naming that effect, or its
    /// own expiry (no rule running, its end time reached), starts a descent; anything else leaves the existing release to
    /// the flight's source check (a free SourceLost landing). During a descent:
    /// <list type="bullet">
    /// <item>the flight keeps its one owner (the controller's record): its source check holds while the descent lasts, so
    /// nothing else releases or takes it over by the loss alone;</item>
    /// <item>the flight's order ends at once (FlightAim.EndFor: the leg dropped, its move stopped, what it earned settled);</item>
    /// <item>the height goes down at 60 ft per round of game time (paused with the game) through the owner's own uncharged
    /// height write; no movement is spent and no turn is taken;</item>
    /// <item>the player's flight orders for the character are refused with the reason; nothing need be pressed;</item>
    /// <item>at the bottom the hold ends and the source check releases the flight (free, as any lost source);</item>
    /// <item>a refused height write (another writer, an unsafe floor) ends the hold early: the existing guarded release
    /// then decides, as for any other loss.</item>
    /// </list>
    /// A save while the descent runs is refused by the save's own source check (the bound effect is gone). Death, area
    /// change, unload and the real-time combat fallback keep their own releases.
    /// </summary>
    internal static class FlyDescent
    {
        private sealed class Descent
        {
            public string UnitId;
            public UnitEntityData Unit;
            public string Token;
            public FlyCommandSlot Display;
            public long Serial;
            public SpellEnd Cause;
            public float From;
            public float Elapsed;
            public double StartGameSeconds;
            public int StartFrame;
            public int Frames;
            public bool Bottom;

            // The owner's write was refused: why (the guarded release then decides; this is not a landing).
            public string Refused;

            // Frames waited for a pending placement after the release.
            public int PendingFrames;
        }

        private sealed class Listener : IUnitBuffHandler
        {
            public void HandleBuffDidAdded(Buff buff)
            {
            }

            public void HandleBuffDidRemoved(Buff buff)
            {
                try { Removed(buff); }
                catch (Exception exception) { Main.Log("Fly descent: the removal could not be classified: " + exception.Message); }
            }
        }

        private static readonly Dictionary<string, Descent> descents = new Dictionary<string, Descent>(StringComparer.Ordinal);

        // The controller's own release announcement for each descending character (Codex R1-F6): its kind and detail.
        private static readonly Dictionary<string, FlightEvent> releases = new Dictionary<string, FlightEvent>(StringComparer.Ordinal);

        /// <summary>The controller's events: a release (or a pending one) of a descending character is kept for its outcome.</summary>
        internal static void OnControllerEvent(FlightEvent e)
        {
            if (e == null || e.UnitId == null || !descents.ContainsKey(e.UnitId)) return;
            if (e.Kind == "released" || e.Kind == "release-pending") releases[e.UnitId] = e;
        }
        private static Listener listener;

        /// <summary>The last descent's record (tests and diagnostics): cause, start height, game seconds, frames, and how it ended.</summary>
        public static string Last { get; private set; }

        /// <summary>Removals of a flight's own Fly effect seen, by cause (tests).</summary>
        public static int Expiries { get; private set; }

        public static int Dispels { get; private set; }

        public static int OtherEnds { get; private set; }

        /// <summary>The player's move orders refused for a descending character (stage C, Codex R1-F2).</summary>
        public static int MovesRefused { get; private set; }

        /// <summary>Spell flights released because their character lost all its actions (Codex R1-F5).</summary>
        public static int ReleasedHelpless { get; private set; }

        /// <summary>Descents begun while a compulsory move (not Flight's, not the player's) went on, left running (Codex R9-F1).</summary>
        public static int CompulsoryMovesKept { get; private set; }

        internal static void Subscribe()
        {
            if (listener != null) return;
            listener = new Listener();
            EventBus.Subscribe(listener);
        }

        internal static void Unsubscribe()
        {
            if (listener == null) return;
            EventBus.Unsubscribe(listener);
            listener = null;
            descents.Clear();
        }

        /// <summary>Whether the flight on this source token is in its descent (its source check holds meanwhile).</summary>
        internal static bool Holds(string unitId, string token) =>
            unitId != null && token != null && descents.TryGetValue(unitId, out Descent d) && !d.Bottom && string.Equals(d.Token, token, StringComparison.Ordinal);

        /// <summary>Whether the unit is drifting down now (its orders are refused).</summary>
        internal static bool Descending(UnitEntityData unit) => unit != null && descents.ContainsKey(unit.UniqueId);

        internal static FlyCommandSlot DisplayFor(UnitEntityData unit) =>
            unit != null && descents.TryGetValue(unit.UniqueId, out Descent d) && ReferenceEquals(unit, d.Unit)
            && MagicalDescent.OwnsDisplay(d.Token, d.Serial, FlightApi.SourcedFlightOf(unit), FlightApi.FlightSerialOf(unit))
                ? d.Display : null;

        /// <summary>The flight <paramref name="serial"/> of the character <paramref name="unitId"/> is in a descent.</summary>
        internal static bool DescendingId(string unitId, long serial) => unitId != null && descents.TryGetValue(unitId, out Descent d) && d.Serial == serial;

        /// <summary>
        /// A flight on the Fly spell whose character has lost all its actions (helpless, stunned, dazed or a can't-act condition,
        /// read from the game's own state): it has no flight source left, so the existing free release puts it on the ground,
        /// during a descent as well (Codex R1-F5; an adaptation pending general falling rules). Movement-only restrictions
        /// (entangled, slowed, can't move) are not a loss of all actions; the Wings keep their own behavior.
        /// </summary>
        internal static bool LostAllActions(UnitEntityData unit, string token)
        {
            if (unit == null || token == null || FlySpell.SourceOf(FlightSourceRegistry.BuffFor(token)) == null) return false;
            var state = unit.Descriptor.State;
            bool lost = state.IsHelpless || state.HasCondition(Kingmaker.UnitLogic.UnitCondition.Stunned) || state.HasCondition(Kingmaker.UnitLogic.UnitCondition.Dazed)
                || state.HasCondition(Kingmaker.UnitLogic.UnitCondition.CantAct);
            if (lost)
            {
                ReleasedHelpless++;
                Last = unit.CharacterName + "|LostAllActions|released (no descent)";
            }

            return lost;
        }

        /// <summary>
        /// The game's move order for a descending character, given by the player (not one of Flight's own legs, not a
        /// compulsory move): refused, with the descent's reason (stage C, Codex R1-F2). Never throws.
        /// </summary>
        internal static bool RefuseNativeMove(Kingmaker.UnitLogic.Commands.UnitCommands commands, Kingmaker.UnitLogic.Commands.Base.UnitCommand command, bool flightIssuing)
        {
            try
            {
                if (flightIssuing || descents.Count == 0 || !(command is Kingmaker.UnitLogic.Commands.UnitMoveTo)) return false;
                foreach (Descent d in descents.Values)
                {
                    if (d.Bottom || d.Unit == null || !ReferenceEquals(d.Unit.Commands, commands) || !FlightPilot.PlayerDirected(d.Unit)) continue;
                    MovesRefused++;
                    FlightInput.ShowMessage(d.Unit.CharacterName + ": " + MagicalDescent.Refusal + ".");
                    return true;
                }
            }
            catch (Exception)
            {
            }

            return false;
        }

        private static void Removed(Buff buff)
        {
            if (!FlightApi.Active) return;
            SpellSource spell = FlySpell.SourceOf(buff);
            if (spell == null) return;
            UnitEntityData unit = buff.Owner?.Unit;
            string token = FlightApi.SourcedFlightOf(unit);
            if (token == null || !ReferenceEquals(FlightSourceRegistry.BuffFor(token), buff)) return; // not the effect a flight is bound to
            RulebookEvent running = Rulebook.CurrentContext?.CurrentEvent;
            bool dispel = running is RuleDispelMagic rule && ReferenceEquals(rule.Buff, buff);
            TimeSpan now = Game.Instance.TimeController.GameTime;
            if (TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) now = Game.Instance.TurnBasedCombatController.TurnStartTime;
            SpellEnd cause = MagicalDescent.Classify(dispel, running != null && !dispel, buff.EndTime <= now);
            if (cause == SpellEnd.Dispelled) Dispels++;
            else if (cause == SpellEnd.Expired) Expiries++;
            else OtherEnds++;
            float? height = FlightApi.OwnedAltitude(unit);
            long? serial = FlightApi.Controller?.FlightSerial(unit.UniqueId);
            if (!MagicalDescent.Descends(cause) || !height.HasValue || !serial.HasValue || (FlightApi.LandingPending(unit) && !FlightAim.Landing(unit)))
            {
                Last = unit.CharacterName + "|" + cause + "|released (no descent)";
                return;
            }

            descents[unit.UniqueId] = new Descent
            {
                UnitId = unit.UniqueId, Unit = unit, Token = token, Serial = serial.Value, Cause = cause, From = height.Value,
                Display = new FlyCommandSlot(unit, buff, spell),
                StartGameSeconds = Game.Instance.TimeController.GameTime.TotalSeconds, StartFrame = UnityEngine.Time.frameCount,
            };
            // The order ends now; whatever it earned is settled once by its own accounting. A move Flight may cancel (its own
            // order, or the player's own move) stops at the removal (its command and the agent's pending step), so the descent
            // starts straight down from here (Codex R1-F1); a compulsory move goes on (Codex R9-F1).
            // By the move running now (Codex R10): Flight's own leg, or the player's own move; never a move that superseded a
            // leg, nor any other command the player did not give. The old leg is ended and settled once below either way.
            Kingmaker.UnitLogic.Commands.UnitMoveTo current = unit.Commands.Move;
            bool flightsLeg = FlightAim.IsOwnLegMove(unit, current);
            bool playersOwn = current != null && !flightsLeg && FlightPilot.PlayerDirected(unit) && !unit.Commands.HasAiCommand();
            try
            {
                bool stopped = MagicalDescent.EndOrderAtRemoval(current, flightsLeg, playersOwn,
                    () => FlightAim.EndFor(unit.UniqueId, "the Fly spell " + (cause == SpellEnd.Dispelled ? "was dispelled" : "ended")),
                    () => unit.Commands.Move,
                    move => { if (!move.IsFinished) move.Interrupt(false); },
                    () => unit.View?.MovementAgent?.Stop());
                if (!stopped && unit.Commands.Move != null) CompulsoryMovesKept++;
            }
            catch (Exception exception)
            {
                Main.Log("Fly descent: the move could not be stopped: " + exception.Message);
            }
            FlightInput.ShowMessage(unit.CharacterName + ": the Fly spell " + (cause == SpellEnd.Dispelled ? "was dispelled" : "has ended") + "; drifting down to the ground.");
            Last = unit.CharacterName + "|" + cause + "|from " + height.Value.ToString("0.00") + "|descending";
        }

        /// <summary>Per frame, before the source check: each descent goes down by the game time that passed.</summary>
        internal static void Tick()
        {
            if (descents.Count == 0) return;
            float dt = Game.Instance?.TimeController?.GameDeltaTime ?? 0f;
            foreach (Descent d in descents.Values.ToList())
            {
                // Released by something else meanwhile (death, area change, unload, another writer): the descent is over.
                if (FlightApi.Controller?.FlightSerial(d.UnitId) != d.Serial || d.Unit == null)
                {
                    // The flight has been let go: its outcome is what the controller's release did, as it announced it. A
                    // placement still pending is waited for; "landed" only for the free release of a lost source that
                    // restored the carrier itself (no other writer, nothing left unchanged), with the character on the
                    // ground and no longer held (Codex R1-F6).
                    releases.TryGetValue(d.UnitId, out FlightEvent release);
                    if (d.Unit != null && (FlightApi.LandingPending(d.Unit) || release?.Kind == "release-pending") && d.PendingFrames++ < 600) continue;
                    bool restored = release != null && release.Kind == "released" && release.Detail == ReleaseReason.SourceLost.ToString();
                    bool placed = restored && d.Unit != null && !FlightApi.OwnedAltitude(d.Unit).HasValue && d.Unit.FlyHeight <= 0.001f && !FlightApi.LandingPending(d.Unit);
                    string detail = release == null ? "no release announced" : release.Kind + ": " + release.Detail;
                    Finish(d, d.Refused != null ? "stopped: " + d.Refused + "; " + detail
                        : d.Bottom ? (placed ? "landed" : "released at the bottom, not placed (" + detail + ")") : "released by another cause (" + detail + ")");
                    continue;
                }

                if (d.Bottom) continue; // released by the source check on this frame or the next
                // A paused game advances no descent (its frames may still report a game delta time).
                if (Game.Instance?.IsPaused == true) continue;
                d.Elapsed += Math.Max(0f, dt);
                d.Frames++;
                float target = MagicalDescent.HeightAfter(d.From, d.Elapsed);
                // Down to contact (below the player's minimum height too), so the last half metre is part of the descent.
                const float floor = 0f;
                float? now = FlightApi.OwnedAltitude(d.Unit);
                if (now.HasValue && now.Value > Math.Max(floor, target) + 0.0005f)
                {
                    string refused = FlightApi.DescentWrite(d.Unit, Math.Max(floor, target));
                    if (refused == FlightController.DescentContact)
                    {
                        // The floor's clearance is reached in the last half metre: contact; the free release puts it down.
                        d.Bottom = true;
                        continue;
                    }

                    if (refused != null)
                    {
                        // The owner's write was refused (another writer, an unsafe floor): the hold ends and the existing
                        // guarded release decides; recorded as stopped, never as a landing (Codex R1-F6).
                        d.Bottom = true;
                        d.Refused = refused;
                        Last = d.Unit.CharacterName + "|" + d.Cause + "|from " + d.From.ToString("0.00") + "|stopped: " + refused;
                        continue;
                    }
                }

                // The whole drop is covered: the hold ends and the source check releases the flight (free) from here.
                if (target <= 0f) d.Bottom = true;
            }
        }

        private static void Finish(Descent d, string how)
        {
            descents.Remove(d.UnitId);
            releases.Remove(d.UnitId);
            // The game time the descent applied: the frames' game delta time. In turn-based combat the game's clock stands
            // still during a turn while its frames still pass game time (as a move does), so the clock alone would read 0.
            double clock = (Game.Instance?.TimeController?.GameTime.TotalSeconds ?? d.StartGameSeconds) - d.StartGameSeconds;
            Last = (d.Unit?.CharacterName ?? d.UnitId) + "|" + d.Cause + "|from " + d.From.ToString("0.00") + "|" + how + "|game seconds "
                + d.Elapsed.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "|clock " + clock.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
                + "|frames " + d.Frames + "|expected "
                + MagicalDescent.Seconds(d.From).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Every descent stops (Flight disabled or the area unloading): the flights' own releases then decide.</summary>
        internal static void CancelAll()
        {
            foreach (Descent d in descents.Values.ToList()) Finish(d, "cancelled");
            descents.Clear();
        }
    }
}
