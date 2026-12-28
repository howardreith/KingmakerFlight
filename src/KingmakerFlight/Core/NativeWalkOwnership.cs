using System;

namespace KingmakerFlight.Core
{
    /// <summary>
    /// One reading of the game's state for a tracked walk (FlightAim's adapter fills it from the unit): whether the unit is
    /// still present, the acting turn, the flight's serial, the unit's command list, its running move and that move's own
    /// state, and whether an AI command is queued.
    /// </summary>
    public readonly struct WalkReading
    {
        public WalkReading(bool present, object turn, long flight, object commands, object move, bool byPlayer, bool finished, bool forced, bool aiCommand)
        {
            Present = present;
            Turn = turn;
            Flight = flight;
            Commands = commands;
            Move = move;
            ByPlayer = byPlayer;
            Finished = finished;
            Forced = forced;
            AiCommand = aiCommand;
        }

        public bool Present { get; }
        public object Turn { get; }
        public long Flight { get; }
        public object Commands { get; }
        public object Move { get; }
        public bool ByPlayer { get; }
        public bool Finished { get; }
        public bool Forced { get; }
        public bool AiCommand { get; }
    }

    /// <summary>
    /// What a tracked walk was taken with at its click (the acting turn, the flight's serial, the command list) and the move
    /// the click started. There is at most one acting turn; a player-created command alone is insufficient provenance
    /// (prediction uses a temporary list too).
    /// </summary>
    public sealed class WalkIdentity
    {
        private readonly object turn;
        private readonly long flight;
        private readonly object commands;

        public WalkIdentity(object turn, long flight, object commands)
        {
            this.turn = turn;
            this.flight = flight;
            this.commands = commands;
        }

        public object Move { get; set; }

        /// <summary>
        /// Still the player's current walk: the unit present, the same turn, flight and command list, the same move running,
        /// the player's, unfinished (the game's Stop finishes it), not forced, and no AI command. Landing ends the flight.
        /// </summary>
        public bool Current(WalkReading now) => now.Present && ReferenceEquals(turn, now.Turn) && flight == now.Flight
            && ReferenceEquals(commands, now.Commands) && Move != null && ReferenceEquals(Move, now.Move)
            && now.ByPlayer && !now.Finished && !now.Forced && !now.AiCommand;
    }

    /// <summary>
    /// Pro F1 (2026-12-28): the one game walk Flight holds as the player's on the flyer's turn, with the pilot and destination
    /// controls off, so that a later Ctrl return can hold it while it is reviewed and replace it (a walk no longer tracked is
    /// judged as a stationary flyer, with a 10 cm path tolerance, and is neither held nor stopped at the handoff).
    /// <para>
    /// A click's walk is tracked when it is current after the click. Retiring a course drops it only when the course replaces
    /// it: Flight's own descent or landing for a low passage, and the walk to an area exit, adapt that same walk (it is held
    /// while the flyer descends in place and then goes on), so it stays tracked; before this the descent's retirement dropped
    /// it and the return that followed had no walk to hold. Another command on its list, losing currency (the game's Stop,
    /// landing, another turn or flight), the unit's flight ending and a reset drop it.
    /// </para>
    /// <para>
    /// A second plain ground click while the walk is under way is not observed: on the target build the game keeps the walk and
    /// runs no new move (s18-p1a, s18-p1b: four runs, both stacks), so nothing is transferred.
    /// </para>
    /// </summary>
    public sealed class WalkOwnership<TWalk> where TWalk : class
    {
        private readonly Func<TWalk, object> unitOf;
        private readonly Func<TWalk, object> commandsOf;
        private readonly Func<TWalk, object> moveOf;

        public WalkOwnership(Func<TWalk, object> unitOf, Func<TWalk, object> commandsOf, Func<TWalk, object> moveOf)
        {
            this.unitOf = unitOf;
            this.commandsOf = commandsOf;
            this.moveOf = moveOf;
        }

        public TWalk Tracked { get; private set; }

        /// <summary>After an observed click: its walk is tracked when current, otherwise nothing is.</summary>
        public void AfterClick(TWalk observed, bool current) => Tracked = current ? observed : null;

        /// <summary>A course for <paramref name="unit"/> retires: the walk is dropped unless the course adapts that same walk.</summary>
        public void Retire(object unit, bool adaptingSameWalk)
        {
            if (Tracked != null && ReferenceEquals(unitOf(Tracked), unit) && !adaptingSameWalk) Tracked = null;
        }

        /// <summary>A command run on <paramref name="commands"/> that is not the tracked walk's own move drops it.</summary>
        public void Command(object commands, object command)
        {
            if (Tracked != null && ReferenceEquals(commandsOf(Tracked), commands) && !ReferenceEquals(moveOf(Tracked), command)) Tracked = null;
        }

        /// <summary>Each frame: a walk that is no longer current is dropped.</summary>
        public void Refresh(Func<TWalk, bool> current)
        {
            if (Tracked != null && !current(Tracked)) Tracked = null;
        }

        /// <summary>The unit's flight order ended (<paramref name="isUnit"/> names it), or everything resets (null).</summary>
        public void Clear(Func<TWalk, bool> isUnit = null)
        {
            if (Tracked != null && (isUnit == null || isUnit(Tracked))) Tracked = null;
        }
    }
}
