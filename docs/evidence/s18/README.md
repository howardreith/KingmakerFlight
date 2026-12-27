# Sprint 18 · changing course in flight · evidence

Draft PR #46 on `claude/flight-s18-movement`, from `main` at `33091ee` (the owner merged #44 and #45 on 2026-12-27; the
mission's "if the stack has merged" branch applies). Version 0.1.5, the three defaults, R29 (b), Q4 (b) and the save
protections unchanged. Native runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`
(sha256 `4735a069…f4d7`), Flight alone (FA) and Call of the Wild 1.14.4c-2.1 (CotW), through the guarded launcher after the
gate and the no-launch preflight on both stacks. Run folders, logs and saves stay private; this page cites run IDs and
readings only.

**Frozen candidate `9dd4f75`** (product DLL sha256 `ad31f098dde298a6bea3525a1a3004a82801d681c903752e660d14eb6e8c8796`, MVID
`475a0e58-8b3c-4b12-a96e-614084c7e4ae`; harness sha256 `f9ad76f2925be59186ba544c66e30cc923ec34579d14c8102aca486b8241e249`).
Its product source is identical to `09ccc4e` (`9dd4f75` changes one harness file). Block `s18-freeze1` is the frozen
two-stack block below; the A-D sections give the targeted blocks that led to it. Nothing here is a release qualification.

## Frozen block `s18-freeze1` · `9dd4f75`

17 scenarios, each once per stack, clean commit, the same DLL and harness on every run. Every run released its reservation,
reported no leak, and left the owner profile digest unchanged (`868cac4d…e566` before and after on all 34; restoration
clean, no owner file written).

| Scenario | FA | CotW | Reading |
|---|---|---|---|
| `s18-climb-checks-open` (A) | `20261227T182005Z` fail | `190427Z` fail | Every check passes except "lock to real time aimed" (the real-time Ctrl aim never became active: not shown, as on every earlier run). Passing: exploration, real-time offer, stale offer, real-time success, two selected, panel, real-time failure with delivery to the combat log, second flyer, lock to turn-based, lock to real time, panel after lock. |
| `s18-formation-open` (C) | `182232Z` fail | `190716Z` fail | Side cells (off-side, on-side), stop one and replace one pass on both. The four original cells fail on the game's `KressleDialogue` cutscene lock (see C). |
| `s15-pad-open` (B) | `182545Z` fail | `191043Z` fail | Every harness check passes on both, including reverse, column, stop and cancel while moving. Verifier: FA "bad moving stick timing 1": the column trial's 0.25 s observation landed at 0.748 s (frames 1601 to 1607 took 0.75 s; a long frame, the clause not evaluable on this record); CotW passes every moving-stick clause and fails "bad combat pad pending" (the paused paid trial, see B). |
| `s09-pad-edges-open` (moving landing, refused Land) | `182920Z` pass | `191447Z` pass | `pad moving land` (ascent, descent) and `pad short land` (the refused Land keeps its height and budget) pass on both. |
| `s09-pad-supersede-open` | `183118Z` pass | `191704Z` pass | |
| `s16-passage-turn` (low passage) | `183334Z` pass | `191918Z` pass | FA attempt `183312Z` never reached the harness (launch failure) and was retried. |
| `s16-passage-turn-off` | `183639Z` pass | `192228Z` pass | |
| `s15-turn-wings-open` (D) | `183928Z` fail | `192540Z` fail | Only the harness's `pending` sample fails: the outbound was 0.369 m from its end at the press, the sample's precondition (as on every run since `s18-c2`). Offline, both records pass the whole movement verifier (in time, late, untaken, level reversal, Q4). |
| `s15-turn-wings-pilot-open` | `184327Z` pass | `193001Z` pass | |
| `s15-turn-spell-open` | `184536Z` pass | `193232Z` pass | |
| `s15-turn-spell-pilot-open` | `184742Z` pass | `193454Z` pass | |
| `s16-realtime-open` | `184942Z` pass | `193715Z` pass | |
| `s16-realtime-spell-open` | `185218Z` pass | `194015Z` pass | |
| `s17-disable-open` (disable) | `185504Z` pass | `194321Z` pass | |
| `s17-lifecycle` | `185704Z` fail | `194542Z` fail | "fallen wing hit" and "unconscious in combat" fail, as on every Sprint 17 run (blocked there after two attempts: the downed flyer is not up again within the cell's window). Every other lifecycle check passes. |
| `s07-checks-open` | `190013Z` fail | `194913Z` fail | The aimed orders never become active, the key-failure check reads the height while the climb is still settling (3.997 m), and the turn-end cases follow. Identical on the base (`c2334b1`, product DLL `fc1f1aa0…` from `main`; run `20261227T200141Z` FA): the same 13 checks pass and the same 5 fail. The Sprint 7 harness last ran on 2026-12-15 and predates the later aim and settlement rules; not a Sprint 18 change. Carried forward. |
| `s16-orders-open` | `190207Z` fail | `195128Z` fail | "orders lockout" fails, as on every Sprint 16-17 run (blocked there); every other orders check passes. |

**Cold load** (block `s18-freeze1-saves`, `9dd4f75`, the same DLL and harness; the Sprint 17 writer and reader pairs:
the writer saves at rest, its reader is a fresh process that loads that slot cold with the writer's run ID):

| Pair | FA | CotW |
|---|---|---|
| `s17-save-passage-write` / `-read` (a planned passage ending at an unstepped height; loaded cold airborne at that height, unchanged before input, then landed on the saved floor) | pass `20261227T200909Z` / pass `201023Z` | pass `201334Z` / pass `201512Z` |
| `s17-save-fight-write` / `-read` (a real-time fight at 1.5 m, saved at rest after it; loaded cold out of combat, landed on the saved floor) | pass `201128Z` / pass `201254Z` | pass `201621Z` / pass `201811Z` |

FA fight writer attempt `201106Z` never reached the harness (launch failure) and was retried. Owner profile unchanged and
restoration clean on all eight.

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

**Change** (`13469e7`, `1ca4771`, `d6afb62`, `969231f`, `1c088b6`):

- One eligibility rule for the pilot's checks (Core `ManeuverEligibility`): the flyer's own turn-based turn or real-time
  combat. Keys, the flight panel and the controller through it, and aimed orders all ask it. Turn budgets, five-foot steps
  and native-move suppression keep their turn-based scope (`PilotAppliesTo`).
- A failed direct climb records the cross-mode lockout as an aimed failure does. In real time the refusal, the aimed
  label and the combat log say "until this flyer completes a round of combat time"; in turn-based combat, "next turn".
- Key offers per flyer (Core `ClimbConfirmations`), bound to flight, terms, combat mode, turn, height, rise, risk, the
  order they were offered over, the unit's command epoch (any command run or interrupted that Flight did not issue) and
  the mode epoch (any mode change in between); tests in `ClimbConfirmationTests`.
- The flight panel records a climb as offered only on frames where the climb gate would allow it; a frame shown refused
  never counts as the earlier frame a confirmation needs.
- A climb confirmed over a moving walk follows that walk's own stopping step (Core `StoppingStep`: once, within the
  frame's step, along the walk's heading) instead of ending as a 5 cm sideways move.

**Cell** `s18-climb-checks-open` (two Wings flyers, pilot on, destination controls off, Flight's own checks on fixed dice,
real-time combat against an acting enemy, the flyers' party AI held by skipping its brain tick):

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145419Z` FA, `145628Z` CotW | Pass: exploration unchanged, real-time offer (old walk kept moving), two selected (two own offers, two rolls), panel, failure (one log line), second flyer, lock to turn-based. Fail: real-time success (climb ended by the walk's stopping step); lock to real time (key part matched, real-time Ctrl aim never appeared). |
| `s18-c3` · `1f26d1f` | `152015Z` FA, `152227Z` CotW | Real-time success passes on both. Lock to real time failed on FA and lock to turn-based on CotW (each passed on the other stack): cause not recorded, so lockout-clear causes were added. |
| `s18-c4` · `9c0b72e` | `154050Z` FA, `154340Z` CotW | All behaviour cells pass on both, including the lock in both directions with its clearing cause (a real-time failure cleared when A's turn-based turn ends; a turn-based failure survives 8 s of pause with no round counted and is cleared by A's own real-time round). The lock-to-real-time check misreported (lab, `ad86966`). |
| `s18-c5` · `feecf17` | `172123Z` FA, `172338Z` CotW | Stale offer passes on both (walk A replaced by walk B: the next press offers again, no roll, B keeps walking). Panel after lock not made (A's lock had cleared during B's control; lab, moved to its own stage). |
| `s18-c6` · `09ccc4e` | `180413Z` FA | Every check passes, including stale offer and panel after lock (planned while locked; the confirm in the frame the lock clears is not rolled; the next confirm rolls once and climbs). |
| `s18-freeze1` · `9dd4f75` | `182005Z` FA, `190427Z` CotW | As c6 on both stacks. |

The real-time aimed attempt under the lock is not shown on any run (the Ctrl aim never became active in real time in this
cell); its refusal is unit-tested. A mode round trip inside the 5 s window is not reachable natively (the switch outlasts
it) and is unit-tested through the mode epoch.

## B · redirect with the controller while the old order moves

**Cause** (retained `s15-pad-open` runs `20261225T193720Z`, `211928Z`, `230329Z`, `20261226T004816Z`): the moving order had
no owner ("exploration walk not at the flyer (broken: moved 0.105-0.151 m between ticks (over 0.101-0.131 m))"), so no
route was requested (`requests` 0). The game's movement controller copies the agent's position into the unit's only after
`TickMovement` returns; Flight's tick hooks read the unit's position, so the whole step appeared between ticks and was
judged against the next frame's delta. The per-tick trace (`a2fd644`, now off by default) shows it: at each tick's end the
agent is one step ahead of the unit's data position (0.099-0.152 m), and with the fix the next tick begins with no gap.

**Change**: the walk's tick is judged on the agent's own position (`922071f`); the column's height change follows the
walk's stopping step (A).

**Measurement** (`09ccc4e`): for each trial, first green as it happens, a timing observation at 0.20-0.30 s after release
(more than 0.5 m along), and the press, each with the running command's identity, its owner and the selection; the flyer
still moving on the command that was running at first green; the old endpoint at least 1 m away. The column's mark may
trail the flyer by the recorded step of that frame's movement tick plus 0.01 m. The paid landing is ordered by frame. The
paused paid trial requires the game's own pause at the shown frame and at the press.

| Block · commit | Runs | Reading |
|---|---|---|
| `s18-c2` · `922071f` | `20261227T145859Z` FA | Reverse, column, stop pass the cell's checks (first since Sprint 15): one request each, first green 0.21 and 0.23 s while moving with 4.7-6.1 m to go. Column arrived at 2.47 m, not 3.47 m. |
| `s18-c3` · `1f26d1f` | `152503Z` FA, `152647Z` CotW | Same; column "moved 0.152 m sideways" (a second path bypassed the stopping step). |
| `s18-c4` · `9c0b72e` | `154651Z` FA, `155013Z` CotW | Every check of the cell passes on both, including the column (3.47 m), landing, recording and the controller turns. |
| `s18-c5` · `feecf17` | `172611Z` FA, `172952Z` CotW | Cancel while moving passes (B dismisses the new offer; the old order arrives at its own point; nothing else committed). FA: the stop trial's old 0.45 s observation at 0.506 s (restructured). CotW: paused trial not paused (below). |
| `s18-c6` · `09ccc4e` | `180640Z` FA | Every moving-stick clause passes (timing 0.25-0.27 s, 0.52-0.90 m along, same command at first green, timing and press, one selected). Only "bad combat pad pending". |
| `s18-freeze1` · `9dd4f75` | `182545Z` FA, `191043Z` CotW | See the frozen block: FA one long frame; CotW as c6. |

**Open: the paused paid trial.** On every run that recorded it (`172952Z`, `180640Z`, `191043Z`) the game was not paused at
the shown frame or at the press although the harness requested it: the game does not hold a requested pause in the lab's
turn-based acting turn. The climb then moves and is charged (0.21-0.23 m), which says nothing about motion under a real
pause. This is a setup failure, not a reading; two candidate attempts used. On the practice sheet.

Not shown: physical controller delivery (the lab drives the pad by virtual input).

## C · a mixed formation after the player changes selection

**Cause** (`s18-formation-open`, `20261227T152852Z` FA; `155422Z` FA and `155720Z` CotW): in all four original cells
(destination controls off and on, selection swapped to the walker and held) the area's dialogue cutscene `KressleDialogue`
runs its "Lock controls" command at one point of the travel back past the start: the game sets its cutscene lock and on the
next frame interrupts the commands of every controllable character, the walker included, and releases the lock two frames
later. The walker misses its slot by 1.8-4.1 m, the flyers by 0.37-2.7 m. The selection change is irrelevant (held and
swapped cells are identical). Flight stops the flyers as the game stops the walker; no product change. This accounts for
the Sprint 15-17 formation misses (up to 3.29 m) recorded in `docs/evidence/s17/FREEZE-2.md`.

**Away from the trigger** (cells redirecting sideways): `formation off-side` and `formation on-side` pass on both stacks
in `s18-c4`, `s18-c5` and `s18-freeze1`: the walker keeps its native slot and both flyers reach their own slots at the legal
heights after the selection swap, every member within 0.05 m, no member interrupted, and no movement, search or
replacement during pause.

**One member** (`37f1f00`, `09ccc4e`): `formation stop one` (Stop on one flyer while the group travels: it stops; the
others keep their slots; no stale order returns to it) and `formation replace one` (a new destination for the Fly
recipient alone, with it alone selected: it goes there; the Wings flyer and the walker keep their own slots; one order; no
leg or marker left) pass on both stacks in `s18-freeze1` (stop one also in `s18-c5`).

## D · what the player spent

- D1: the reversal's verifier derives Q4 (b) itself (`ecf4162`, `981e2f0`): the allowance max(0.10 m, 0.05 s x speed)
  from the speed in the accepted order's approved terms, which must equal the charge's speed reading, the flight speed
  read after the movement and the speed observed over the return's sampled frames; the charge no more than the quote plus
  that allowance. Rejected in the tests: the pilot-off sample (quote 4.05 m, charge 4.45 m, reported 0.41 m), an inflated
  allowance whose spend fits, a missing, invalid or foreign speed, a correlated wrong speed (3.5 m/s on both live reads)
  and a speed changed after acceptance; a 4.20 m charge with the correct 0.1524 m is accepted.
- D2: the climbing return after an ordinary native walk. The per-frame trace (`61db941`, run `20261227T150141Z`) showed the
  game agent's own reversal: the new command's first tick stepped 0.112 m outward on the old heading and the next charged
  0.107 m with no motion, G = walk + 2 - quote = 0.47 m against the unchanged 0.2 m bound. **Fixed** (`f9c80bf`): when a
  Flight order replaces a running native walk in turn-based combat, the walk's agent is stopped, as Sprint 16's R34 does
  for Flight's own legs. After the fix G = 0.020 m (`20261227T173859Z` FA) and -0.032 m (`174243Z` CotW); both records, and
  both `s18-freeze1` records, pass the whole movement verifier.
- Expired holds (`981e2f0`, `09ccc4e`): the handoff is sampled every frame from before the hold, with the product's own
  pending state. Late and untaken requests are judged frame by frame: no motion or charge on any frame while the
  confirmation is pending, then the original command. The in-time click keeps the old drift, held-time and held-debit
  clause.

## Codex review round 1 · corrections

Round 1 on `969231f` required fifteen corrections. Each is addressed on this branch:

| Finding | Correction |
|---|---|
| R1-F1 offers survive replaced commands and mode changes | Command and mode epochs on every offer (`1c088b6`); stale-offer cell (`feecf17`). |
| R1-F2 a refused panel climb recorded as allowed | Panel offers recorded only on frames the climb gate allows (`1c088b6`); panel-after-lock cell (`feecf17`, `09ccc4e`). |
| R1-F3 real-time risk hidden, log says next turn | Real-time label carries DC, chance and the round wording; the log's blocked line names the mode (`1c088b6`). |
| R1-F4 stopping step too permissive | Followed once, inside the movement tick, within that frame's step, along the walk's heading (`1c088b6`). |
| R1-F5 climb cell incomplete | Stale offer, combat-log delivery, panel after lock as its own stage, A's own clear (`feecf17`, `09ccc4e`); the real-time aimed attempt remains not shown (A). |
| R1-F6 moving-pad timing | Three observations with command identity (`09ccc4e`); B. |
| R1-F7 paused trial | Observed pause required (`981e2f0`); still open as a setup failure (B). |
| R1-F8 formation one-member controls | Stop one and replace one (`37f1f00`, `09ccc4e`, `9dd4f75`); C. |
| R1-F9 Q4 from live reads | Approved terms and observed speed (`981e2f0`); D1. |
| R1-F10 climbing return over the bound | Product fix (`f9c80bf`); D2. |
| R1-F11 handoff trace too late | Frame sampler from before the hold with the product's pending state (`981e2f0`, `09ccc4e`). |
| R1-F12 retained-record accounting | The table below. |
| R1-F13 frozen block | `s18-freeze1` above. |
| R1-F14 owner handoff | Private candidate ZIP verified against this DLL and manifest, private practice sheet; carry-forward below. |
| R1-F15 diagnostics allocate per tick | The walk-tick trace is off unless the lab turns it on (`1c088b6`). |

## Verifier changes reproduced on retained records (R1-F12)

Each changed clause was first run on the retained records that motivated it; historical verdicts are not re-judged and
stay as recorded. "Skipped" lists the independent checks a record never reached because the verifier stops at its first
failure.

| Clause (change) | Records | Original reading | Corrected rule on the same record |
|---|---|---|---|
| Moving stick: first green 0.20-0.30 s and 0.5 m along at that instant (now: first green after the 0.15 s dwell for route trials, a separate 0.20-0.30 s timing observation with 0.5 m along, and the press, each on the same running command) | Retained `s15-pad-open` 20261225T193720Z, 211928Z, 230329Z, 20261226T004816Z | Never reached: the harness check `moving pad: reverse` failed first (no route requested). | Not evaluable (no first green). New measurements: `20261227T145859Z` .. `180640Z`. |
| Moving stick, column trial: the same dwell | `20261227T154651Z` FA, `155013Z` CotW | `bad moving stick trial 1`: first green 0.000 s (the column's D-pad edit searches no route) | Passes (the dwell applies to route trials). |
| Column mark within 0.05 m of the flyer (now: within the recorded step of the frame's movement tick + 0.01 m) | same | `vertical mark left behind`: 0.1524 m = 3.81 m/s x 0.04 s | Passes on replay with the step from the run's own walk trace (`columnStep` postdates these runs: a replay assumption, labelled). |
| Paid landing ends later in game time (now: in a later frame; the landing path still shows the descent) | same; game clock checked on every retained controller turn back to 20261224T020736Z (14 records) | `missing paid moving Y`: press and end at the same game time in every record (the turn-based clock stands still during the turn) | Passes. Skipped after it on these records: the paused trial (fails: `bad combat pad pending`, the game did not hold the pause; open). |
| Paused paid trial (now: the game's own pause observed at the shown frame and the press) | `20261227T172952Z` CotW, `180640Z` FA | Requested pause only; drift 0.21-0.23 m, debit 0.41-0.46 m, not pending | Fails as a setup: `pausedAtShown` and `pausedAtPress` false. Skipped after it: the vertical reversals and opposite edits of `s15-pad-open`. |
| Q4 (b): positive allowance from the product (now: the allowance derived from the approved order's speed, equal to the charge's speed reading, the later flight speed and the observed speed) | 40 retained s15-turn records with a speed, 20261226T073044Z .. 20261227T032613Z | Recorded allowance = product's figure | Every recorded allowance equals max(0.10, 0.05 x speed); every charge within it (largest +0.181 m on the spell). These records have no approved terms or observed speed (new fields): not evaluable under the full rule. |
| Climbing return, in time: abs(walk + 2 - quote) <= 0.2 m (unchanged) | `20261227T150141Z` (before R1-F10) | 0.472 m: fails; skipped after it: late, untaken, level reversal (late: held 0/0/0, no order or settlement, answer 0.020 s after the deadline; untaken: 0.117 m drift read after expiry, no order; level reversal 2.648 m charged on a 2.691 m quote, Q4 allowance 0.152 m) | Still fails on that record (the bound is unchanged). After R1-F10: `20261227T173859Z` 0.020 m, `174243Z` -0.032 m, both records replay clean through the whole movement verifier. |
| Expired holds: drift, heldTime, heldDebit <= 0.001 (now: frame-by-frame, no motion or charge while the product's confirmation is pending, then the original command; the in-time click keeps the old clause) | `20261227T173859Z`, `174243Z` | untaken drift 0.119 / 0.107 m, heldTime 0.039 / 0.035 s | The sampled frames show zero motion and charge for every pending frame, the first movement on the original outbound command; passes. |

Skipped in the frozen block's failing records: `s15-pad-open` FA `182545Z` stops at the column's timing observation (not
reached: the column's later clauses, the stop trial, the paid pad, the paused trial, the vertical reversals and the
opposite edits; the c6 record `180640Z` on the same product reaches and passes all but the paused trial); CotW `191043Z`
stops at the paused trial (not reached: the vertical reversals and opposite edits). The s18 cells, `s15-turn-wings-open`,
`s17-lifecycle`, `s07-checks-open` and `s16-orders-open` evaluate every harness check (none stops at the first failure);
the turn-wings records were also replayed through the whole movement verifier offline (clean).

## Carried forward, unresolved

- Moving and spent Acid Splash.
- Outdoor gathering.
- Call of the Wild Shift.
- True controller doorway traversal.
- Real-time cancellation after disable.
- Saving during the grounded passage walk.
- The real-time aimed climb under the cross-mode lock (not shown natively; unit-tested).
- The paused paid controller edit in turn-based combat (the game does not hold the lab's pause there).
- The original formation cells past the dialogue trigger (the game's cutscene lock; not Flight).
- From Sprint 16-17, still blocked: the fallen wing hit and knock-out in combat (`s17-lifecycle`), the orders lockout
  (`s16-orders-open`).
- The Sprint 7 `s07-checks-open` harness (fails identically on the base and the candidate; predates the later aim and
  settlement rules).
- Product sensitivity, not changed: Flight's interrupt hook ends a vertical order on any `InterruptAll`, even a predicated
  one that touches none of the unit's commands (reached in the lab only through an inactive party brain).

Not in this sprint: controller teleport targeting, Mass Fly, falling, monster AI, 3D spell targeting.

## Lab corrections in this sprint (not product changes)

- Base attempt 2: an inactive party brain makes the game's brain tick call `InterruptAll` on the unit, which ended every
  real-time climb; the cell now skips the flyers' brain tick.
- The pilot's roll counter includes round-end hover and wing-hit checks; the climb cell counts maneuver rolls only.
- s18 scenarios use the later sprints' own-checks verdict branch; s18-formation-open chooses the Fly spell option.
- In turn-based combat the game clock stands still during the acting turn (equal at press and end in every retained
  controller turn since Sprint 17): the paid landing's end is ordered by frame.
- The panel-after-lock cell is its own stage after a fresh lock (in c5 A's lock cleared during B's control).
- The replace-one marker reading counts drawn lines (an all-zero reading is no marker).
