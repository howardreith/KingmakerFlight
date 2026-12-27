# S17-1 · Flight's new states against the events that end them

A code reading of `claude/flight-s17-qualify` after the Stage 4 freeze (`4ec97f8`). Each cell says what the code does,
where, and which test or lab cell exercises it. A gap or an unclear cell is a hypothesis until a run shows it. The fixes
made after this reading are listed at the end.

States:
1. a planned course (descend, fly, land, walk);
2. a native move held for a low passage;
3. an exit gather;
4. a teleport arrival pin;
5. a real-time paced leg;
6. a maneuver lockout;
7. a queued wing-hit check;
8. a height change under way.

Events: (a) the player's Stop or a newer order, (b) a selection change, (c) pause, (d) Wings off or the source lost, (e)
combat start or a mode switch, (f) Flight disabled, (g) death or unconsciousness, (h) area unload, (i) save or load, (j) a
command the party AI decides.

| State | a | b | c | d | e | f | g | h | i | j |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 Course | ends (passage stop, stop landing, redirect cells) | keeps (`s17-lifecycle`) | frozen (`s17-lifecycle`) | flight stages end; landing and walk keep (`s17-lifecycle`) | ends, its walk stopped (`s17-lifecycle`) | ends (`s17-lifecycle`) | walk ends (`s17-lifecycle`); airborne stages unclear | ends | refused while airborne; not saved | **ended** (gap 1) |
| 2 Held passage | descent stopped; a newer move judged afresh (no cell) | keeps | game time (doorway pause cell) | descent ends | descent stopped (no cell) | ends | descent stopped | ends | refused while descending | only player moves held |
| 3 Exit gather | descents stopped (gather cancelled cell) | n/a | game time (offline test) | flyer not counted | unclear (gap 6) | ends | descent stopped | ends (gather carried cell) | unclear (gap 7) | descents kept |
| 4 Teleport pin | replaced at the next cast | targeting ends (teleport escape cell) | game time | kept until next cast | kept | ends | kept | ends | not saved | an AI cast removes it |
| 5 Paced leg | released (real-time stop and pause cells) | keeps | frozen, pace kept (real-time pause cell) | ends | a switch to turn-based ends it | ends | unclear (gap 2) | ends | refused in combat | leg cancelled |
| 6 Lockout | keeps (rule) | keeps | round clock stops (offline test) | kept; a grounded 6 s round | kept across a switch (offline tests) | cleared, as CONTROLS says | kept | cleared | refused in combat; load clears | n/a |
| 7 Wing-hit check | dropped if the flight changed | n/a | held while paused (`winghit pause`) | dropped | settles next frame | dropped at resolve | **rolled** (gap 3) | dropped (serials are global) | as h | n/a |
| 8 Height change | ends (offline tests; reversal cells) | keeps | frozen | handed over | stops (no cell) | ends | stops | ends | refused | **keeps** (Sprint 17, R36) |

## Gaps and unclear cells

1. **Course against a party AI command.** Any command on the character's list marks the course stopped, with no check
   for an AI decision.
   - A course landing in real-time combat leaves the character with no command, and the party AI may give it an attack.
   - The course then ends after the landing, and the character never walks through.
   - This is the R36 class. Fixed after the freeze (see below).
2. **Airborne course stages and paced legs against knock-out (unclear).** A leg is kept while the character cannot move.
   If the game does not interrupt the commands of a Wings flyer knocked out in the air, the leg and its reduced agent
   speed stay until the turn or the flight changes.
3. **Wing-hit check against knock-out.** A hit that knocks out a Wings flyer still rolls a Fly check, and on a failure
   reports a drop for an unconscious character. Fixed after the freeze (see below).
4. **Lockout against disable.** Disable clears the cross-mode lockout, as CONTROLS states, but keeps the turn's travel
   record, so a re-enable gives no new roll. This is consistent with the published rule; recorded only.
5. **Course against a save.** With nobody airborne (a course in its walk), the save is not checked and the course is not
   saved. After a load the character stands short of the destination, with no message.
6. **Exit gather against combat start (unclear).** Nothing handles combat starting during a gather. Its descents end
   only through the mode check.
7. **Exit gather against the before-exit autosave (unclear).** If the 6 s wait runs out while a descent is still under
   way, the game's autosave would be refused. Whether the autosave comes before or after the hold was not determined.
8. **Teleport pin against Wings off, combat or death.** A pin from a cast that never arrived stays until the next cast or
   a reset. Low risk: it is used only at a teleport's delivery.
9. **Handled but untested in game:** a held passage against Stop and a mode switch; a height change against a mode
   switch.

## Fixes made after this reading (on top of the freeze, not in the frozen candidate)

Each is a hypothesis fix until a run on its commit shows it.

- **Gap 1:** a planned course is no longer ended by a command the party AI decided. The course's next order replaces such
  a command, as any player order would.
- **Gap 3:** a wing hit that left the flyer dead or unconscious rolls no Fly check.
