# Sprint 18 · changing course in flight · evidence (in progress)

Draft PR #46 on `claude/flight-s18-movement`, from `main` at `33091ee` (the owner merged #44 and #45 on 2026-12-27; the
mission's "if the stack has merged" branch applies). Version 0.1.5, the three defaults, R29 (b), Q4 (b) and the save
protections unchanged. Native runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`,
Flight alone (FA) and Call of the Wild 1.14.4c-2.1 (CotW), through the guarded launcher after the gate and the no-launch
preflight on both stacks. Run folders, logs and saves stay private; this page cites run IDs and readings only.

Nothing here is a qualification. No frozen candidate has run yet; every result below is a targeted block on the named
commit, scoped to what ran.

## A · the same Fly checks for direct and aimed climbs

**Reproduced on the base** (`claude/flight-s18-base-repro` at `c2334b1`: base product `33091ee` plus the lab cell; run
`20261227T144240Z`, FA):

- A1: in real-time combat, with the pilot on and destination controls off, the first Page Up was accepted at once
  ("altitude pending"): no offer, no roll.
- A2: after a direct climb failed on the flyer's turn-based turn (one roll, one failure), the climb key in real time was
  accepted with no refusal and no roll: the failure did not lock across the switch.
- Attempt 1 on the base (`20261227T142250Z`) was a lab setup failure (the fight ended before the first press; the Ctrl aim
  never started) and is not a reading. The rest of attempt 2 is not a reading either (see "Lab corrections").

**Cause** (code): the direct control context supplied the climb gate only on the flyer's own turn-based turn; a failed
direct climb marked only the turn record, not the cross-mode lockout; one pending key confirmation was kept for all flyers,
so a press over two selected flyers overwrote the first flyer's offer; a confirmation was not bound to the combat mode.

**Change** (`13469e7`, `1ca4771`, `d6afb62`):

- One eligibility rule for the pilot's checks (Core `ManeuverEligibility`): the flyer's own turn-based turn or real-time
  combat. Keys, the flight panel and the controller through it, and aimed orders all ask it. Turn budgets, five-foot steps
  and native-move suppression keep their turn-based scope (`PilotAppliesTo`).
- A failed direct climb records the cross-mode lockout as an aimed failure does; a real-time refusal names the round.
- Key offers per flyer (Core `ClimbConfirmations`), bound to flight, terms, combat mode, turn, height, rise, risk and the
  order they were offered over; tests in `ClimbConfirmationTests`.
- A climb confirmed over a moving walk follows the walk's stopping step (Core `StoppingStep`) instead of ending as a 5 cm
  sideways move (found by the cell: one roll, success, then "moved 0.122 m sideways").

**Cell** `s18-climb-checks-open` (two Wings flyers, pilot on, destination controls off, Flight's own checks on fixed dice,
real-time combat against an acting enemy, the flyers' party AI held by skipping its brain tick):

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145419Z` FA, `145628Z` CotW | Pass: exploration unchanged, real-time offer (old walk kept moving), two selected (two own offers, two rolls), panel, failure (one log line), second flyer, lock to turn-based. Fail: real-time success (climb ended by the walk's stopping step); lock to real time (key part matched, real-time Ctrl aim never appeared). |
| `s18-c3` · `1f26d1f` | `152015Z` FA, `152227Z` CotW | Real-time success passes on both. Lock to real time failed on FA and lock to turn-based on CotW (each passed on the other stack): cause not recorded, so lockout-clear causes were added. |
| `s18-c4` · `9c0b72e` | `154050Z` FA, `154340Z` CotW | All behaviour cells pass on both, including the lock: a real-time failure survives into turn-based combat until A's turn-based turn ends; a turn-based failure refuses the real-time key, survives 8 s of pause with no round counted, is cleared by A's own real-time round, and the first retry rolls once and climbs on the same flight. The check reported a fail from a lab measurement (it counted A's clears after the control climb, during which A's round cleared); corrected in `ad86966`, not yet rerun. The real-time aimed attempt is not shown on every run. |

## B · redirect with the controller while the old order moves

**Cause** (retained `s15-pad-open` runs `20261225T193720Z`, `211928Z`, `230329Z`, `20261226T004816Z`): the moving order had
no owner ("exploration walk not at the flyer (broken: moved 0.105-0.151 m between ticks (over 0.101-0.131 m))"), so no
route was requested (`requests` 0). The game's movement controller copies the agent's position into the unit's only after
`TickMovement` returns; Flight's tick hooks read the unit's position, so the whole step appeared between ticks and was
judged against the next frame's delta. The per-tick trace (`a2fd644`) shows it: at each tick's end the agent is one step
ahead of the unit's data position (0.099-0.152 m), and with the fix the next tick begins with no gap.

**Change**: the walk's tick is judged on the agent's own position (`922071f`). The cell's measurement records first green
apart from a controlled observation at 0.45 s (`ecf4162`); the dwell applies to the trials that search a route, and the
column's mark may trail the flyer by the recorded step of the frame's movement tick (`ad86966`).

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145859Z` FA | Reverse, column, stop pass the cell's checks (first since Sprint 15): one request each, first green 0.21 and 0.23 s while moving with 4.7-6.1 m to go. Column arrived at 2.47 m, not 3.47 m. |
| `s18-c3` · `1f26d1f` | `152503Z` FA, `152647Z` CotW | Same; column "moved 0.152 m sideways" (a second path bypassed the stopping step). |
| `s18-c4` · `9c0b72e` | `154651Z` FA, `155013Z` CotW | Every check of the cell passes on both, including the column (3.47 m), landing, recording and the controller turns. Lab verifier: the moving-stick clauses pass on replay; the paid pad's paused trial fails (the climb went on 0.23 m and was charged during the requested pause, not held) and is open; whether the game stayed paused in the turn-based turn is now recorded (`ad86966`). |

Not yet shown: cancel while moving, the delayed reply after Stop on both devices across the second pending frame, physical
controller delivery.

## C · a mixed formation after the player changes selection

**Cause** (`s18-formation-open`, `20261227T152852Z` FA; `155422Z` FA and `155720Z` CotW): in all four cells (destination
controls off and on, selection swapped to the walker and held) the area's dialogue cutscene `KressleDialogue` runs its
"Lock controls" command at one point of the travel back past the start: the game sets its cutscene lock and on the next
frame interrupts the commands of every controllable character, the walker included, and releases the lock two frames
later. The walker misses its slot by 1.8-4.1 m, the flyers by 0.37-2.7 m. The selection change is irrelevant (held and
swapped cells are identical). Flight stops the flyers as the game stops the walker; no product change. This accounts for
the Sprint 15-17 formation misses (up to 3.29 m) recorded in `docs/evidence/s17/FREEZE-2.md`.

**Away from the trigger** (`9c0b72e`, cells redirecting sideways): `formation off-side` and `formation on-side` pass on
both stacks: the walker keeps its native slot and both flyers reach their own slots at the legal heights after the
selection swap, every member within 0.05 m (misses 0.0007-0.048 m over the four cells), no member interrupted (the probe
recorded no interruption), and no movement, search or replacement during pause.

Not yet shown: Stop on one member with no stale order returning; the mixed-party passage and selection regressions.

## D · what the player spent

- D1 (`ecf4162`): the reversal's verifier derives Q4 (b) itself: a finite positive speed equal to the speed the order's
  flight is charged at, the allowance max(0.10 m, 0.05 s x speed) equal to the recorded one, and the charge no more than
  the quote plus that allowance. The pilot-off sample (3.048 m/s, quote 4.05 m, walk and debit 4.45 m, reported 0.41 m) is
  rejected, as are an inflated allowance whose spend fits and a missing, invalid or foreign speed; a 4.20 m charge with the
  correct 0.1524 m is accepted. Replay of the 40 retained s15-turn records with a speed: every recorded allowance equals
  the derived one and every charge is within it (largest +0.181 m on the spell's 0.305 m); their historical verdicts stand.
- D2 (`61db941`, run `20261227T150141Z`, FA): every frame of the return's first 0.6 s. In the `inTime` sample the new
  command's first tick steps 0.112 m outward on the old heading, the next charges 0.107 m with no motion while the agent
  turns, the next two make partial progress: about 0.42 m charged for 0.04 m net progress home in four frames, which
  accounts for that run's gap G = walk + 2 - quote = 0.47 m to within about 0.05 m. This is the game agent's own reversal;
  the 0.2 m geometry bound is unchanged and the verifier's "unverified in-time default redirect" stands.

## Lab corrections in this sprint (not product changes)

- Base attempt 2: an inactive party brain makes the game's brain tick call `InterruptAll` on the unit, which ended every
  real-time climb; Flight's interrupt hook ends a vertical order on any `InterruptAll`, whatever its predicate. Recorded as
  a product sensitivity (not changed: ordinary play keeps party brains active); the cell now skips the flyers' brain tick.
- The pilot's roll counter includes round-end hover and wing-hit checks; the climb cell counts maneuver rolls only.
- s18 scenarios use the later sprints' own-checks verdict branch; s18-formation-open chooses the Fly spell option.
- In turn-based combat the game clock stands still during the acting turn (equal at press and end in every retained
  controller turn since Sprint 17): the paid landing's end is ordered by frame.
