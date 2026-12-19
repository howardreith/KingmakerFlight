# Sprint 13 · Stage D results: saves of a spell flyer

Round 3, tested source `4713e6f`: Stage C's round 5 merged; the round-3 product (one valid-cast rule for live source selection and cold resume; a toolbar press holds a height only for its own flight's landing (Pro's W1); a combined order's kept-back extra scaled with its speed), the archive-level save checks, the Fly control cells and their verdicts. The product DLL `d6bcf61a…`, harness `0378c57d…` and Info.json `e5bc860d…` (version 0.1.3) are the same across the runs on this build. The Windows gate passed: 666 behavior tests, 7 build-input checks, 91 runtime-lab checks. Both experimental options stay off by default. Machine-readable record: [STAGE-D.json](STAGE-D.json).

Every run used the isolated game copy and the fast-start fixture, each with a fresh profile, and each was restored with its lock and reservation released. A writer process makes one save and exits; its reader is a separate cold process that loads that exact archive (the reader's input hash is its writer's archive hash). A Wizard recruit learns, prepares and casts Fly through the game's own operations. Test setup, named where used: an effect's end time shortened, the Wizard standing aside after the cast, injected input through the product's input boundary or the UI slots' own handlers. No physical input.

## The airborne save and its cold resume

| | Flight alone | Call of the Wild |
|---|---|---|
| Writer (`s13-air-write`) | `20261219T043748Z`, 13/13: the recipient on the Fly spell at 2.5 m, the Wings companion at 1.5 m, the Wizard on the ground; one save, archive `7b0782fb…`; 3/3 members read and verified on the ground (2 released), wait 0.0 s | `…044204Z`, 13/13, archive `e90e7da4…`; 3/3 members read and verified on the ground (2 released), wait 0.0 s |
| The archive itself (R1-F3) | recipient: carrier 0.00, position y 1.408, previous = position: True; Wings companion: carrier 0.00, position y 1.411, previous = position: True; the spell: caster level 5, the Wizard's, ends at 12:05:36.6860000; spellbook: Fly known 1, 1 slot(s), 0 available | recipient: carrier 0.00, position y 1.408, previous = position: True; Wings companion: carrier 0.00, position y 1.411, previous = position: True; the spell: caster level 5, the Wizard's, ends at 12:05:36.2990000; spellbook: Fly known 1, 1 slot(s), 0 available |
| Reader (`s13-air-read`) | `20261219T043845Z`, 17/17, input `7b0782fb…` (the writer's archive), read from the archive: recipient: carrier 0.00, position y 1.408, previous = position: True; Wings companion: carrier 0.00, position y 1.411, previous = position: True; the spell: caster level 5, the Wizard's, ends at 12:05:36.6860000; spellbook: Fly known 1, 1 slot(s), 0 available | `…044322Z`, 17/17, input `e90e7da4…` |
| Resumed | At 2.5 m on the same effect: `KingmakerFlightFlyBuff`, caster level 5, 294.3 s left, active; live after the load: caster level 5, ends at 12:05:36.6860000 (294.6 s left: the saved end less the clock); the command lit: "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:53 left."; the companion on its Wings at 1.5 m | At 2.5 m: `FlyBuff`, caster level 5, 294.4 s left, active; ends at 12:05:36.2990000 |
| Under the chandelier at 0.5 m | Continuous, 6 samples near the light, height error at most 0.006 m | 6 samples, at most 0.015 m |
| Then | The spell's end made to arrive (test setup): the controlled descent from 4.0 m in 1.337 s of game time (expected 1.312 s), 74 samples, landed, the companion still up; the companion lands; the command gone; a walk | from 4.0 m in 1.339 s of game time (expected 1.312 s), 73 samples, landed |

## A save during the descent (`s13-air-retry-write`)

Runs `20261219T043939Z` (12/12) and `…044437Z` (12/12). At 2.50 m, still descending, a save is asked for and refused before any slot is prepared: "Flight could not save here. Stop on clear ground and land before saving." The descent goes on to the ground (from 2.5 m in 0.835 s of game time (expected 0.820 s), 28 samples, landed), and the next save, on the ground, is written (archive `648d09bf…`, holding no Fly effect: True).

## Flight removed and restored (Call of the Wild)

- `s13-air-absent-write` (`…044708Z`, 11/11): a fresh airborne writer's save loads with Flight absent; the character stands on the ground, walks and saves.
- `s13-air-return-read` (`…044812Z`, 8/8, input `5dad5de1…`): with Flight restored that save loads; that mod's Fly is still running (`FlyBuff`, caster level 5, 291.4 s left, active), and its command takes off again: "flying at 0.5 m."

## One valid-cast rule for flying and resuming (R1-F1, R1-F2)

Live source selection and cold resume decide with the same rule (`FlySpellRules.CastRefusal`, Core): the recognized spell's own buff from its ability, a positive caster level, a caster that resolves to a unit in this game, an active and unsuppressed, unexpired effect, and spell flight admitted; resume adds the load rule (an overloaded recipient is not resumed). The saved graph is the loaded effect's own context, so a "changed" level cannot arise without a different effect. A refused row leaves its recipient on the save's grounded projection and the other flyer unaffected. The successful resume is observed natively on both stacks; the refusals are behavior tests and source.

## A press on the wrong icon (Pro's W1)

Cause: a press on either toolbar action took the height hold before asking what its click would do, so a refused wrong-source press froze a climb at the held height (Pro's model: 2.5 m instead of 4.5 m). Fix: the hold is taken only for a landing press of the flight's own source, bound to that order; only the press that took it releases it, and a stale release never rebases a newer order. Native, the bar slots' own handlers (`s13-fly-wrong-icon-open`), an 8 m climb from 0.5 to 4.5 m:

| Cell | Flight alone | Call of the Wild |
|---|---|---|
| Run | `20261219T052405Z`, [{'name': 'fly wrong icon', 'passed': True}, {'name': 'fly wrong icon', 'passed': True}, {'name': 'fly wrong icon', 'passed': True}] | `20261219T061433Z`, [{'name': 'fly wrong icon', 'passed': True}, {'name': 'fly wrong icon', 'passed': True}, {'name': 'fly wrong icon', 'passed': True}] |
| On the spell, no press | 4.50 m at 7.99 m along: "arrived at 4.5 m." | 4.50 m at 7.96 m along: "arrived at 4.5 m." |
| Wings pressed halfway through a spell climb | pressed at 2.40 m; 4.50 m at 7.98 m along: "arrived at 4.5 m."; the click: "Flight Tester: cannot land: flying on the Fly spell; land with its own Fly command first." | pressed at 2.38 m; 4.50 m at 7.97 m along: "arrived at 4.5 m."; the click: "Flight Tester: cannot land: flying on the Fly spell; land with its own Fly command first." |
| On the Wings, no press | 4.50 m at 7.99 m along: "arrived at 4.5 m." | 4.50 m at 7.96 m along: "arrived at 4.5 m." |
| The Fly command pressed halfway through a Wings climb | pressed at 2.45 m; 4.50 m at 7.98 m along: "arrived at 4.5 m."; the click: "Fly: flying on another source; land with that source's own command first." | pressed at 2.42 m; 4.50 m at 7.96 m along: "arrived at 4.5 m."; the click: "Fly: flying on another source; land with that source's own command first." |
| The Fly command pressed during its own climb (the right icon) | pressed at 2.49 m; 2.49 m at 7.95 m along: "arrived while a press on the Wings action held the height; the height reached stands (2.5 m)."; the click: "landed." | pressed at 2.45 m; 2.45 m at 8.00 m along: "arrived while a press on the Wings action held the height; the height reached stands (2.5 m)."; the click: "landed." |

## The Fly controls (R1-F7)

On the spell (no Wings), through the product's input boundary (keyboard and mouse) or injected Rewired actions (gamepad):

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| Keyboard and mouse, pilot off (`s13-fly-controls-open`) | `20261219T052559Z`, 23/23 | `20261219T061648Z`, 23/23 |
| Keyboard and mouse, pilot on (`s13-fly-controls-pilot-open`) | `20261219T052858Z`, 23/23 | `20261219T062009Z`, 23/23 |
| Gamepad (`s13-fly-pad-open`) | `20261219T053226Z`, 21/21 | `20261219T062339Z`, 21/21 |
| Real-time combat fallback (`s13-fly-realtime-open`) | `20261219T053418Z`, 10/10 | `20261219T062552Z`, 10/10 |

The spell's price table against the mission's (metres of movement; bend fees excluded):

| Order | Mission (pilot off / on) | Flight alone off | on | Call of the Wild off | on |
|---|---|---|---|---|---|
| level 4 m | 4 / 4 | 4.00 | 4.00 | 4.00 | 4.00 |
| 4 m forward and 2 m up | 8 / 6 | 8.00 | 6.00 | 8.00 | 6.00 |
| 2 m straight up | 4 / 4 | 4.00 | 4.00 | 4.00 | 4.00 |
| 4 m straight down | 2 / 2 | 2.00 | 2.00 | 2.00 | 2.00 |
| 4 m forward and 2 m down | 5 / 4 | 5.00 | 4.00 | 5.00 | 4.00 |

- First Ctrl+wheel edit, 6 m forward and 1 m up: Flight alone quote 8.000, spent 8.000 (reconciled); Call of the Wild quote 8.000, spent 8.000 (reconciled).
- Gamepad orders: Flight alone VerticalOnly quote 2.000 spent 2.000 (no receipt); MoveOnly quote 5.370 spent 5.431 (no receipt); Diagonal quote 6.280 spent 6.280 (reconciled). Call of the Wild VerticalOnly quote 2.000 spent 2.000 (no receipt); MoveOnly quote 4.982 spent 5.073 (no receipt); Diagonal quote 6.445 spent 6.445 (reconciled). Landing from 2.5 m: 1.250 m of the flight's movement (half the drop), at 6.096 m/s.
- Real time: an aimed order under way when real-time combat starts ends ("the flight ended (CombatStarted); the rest of the move was not made.") and the flyer is on the ground on the same effect (True); the Fly command refuses in real time ("cannot takeoff: flight in combat needs the game's turn-based mode in this build."); switched to turn-based, the command takes off on the flyer's turn for 0.50 m (same turn, at 6.096 m/s); back in real time the flyer is on the ground (True).

## The spell's combined orders were overcharged (found by these cells, fixed)

A combined order keeps back part of its extra charge until its end to absorb the game's own walk overrunning the arrival by a frame or two (`ProgressCharge`). That margin was a fixed 10 cm; the overrun grows with speed (about 5 cm at Wings' 30 ft, up to about 19 cm at the spell's 60 ft), so the spell's orders were charged up to 9 cm over their displayed total (e.g. first wheel: walked 6.1517 m of 6 m, charged 1.9 of 2, residual 0.0517). The margin is now 0.05 s of travel at the approved speed, never less than 10 cm (Wings unchanged). A behavior test reproduces the native numbers (6.8606 against a 6.7726 quote before the fix; exact after). The receipts above on this build show the settlement after the fix.

## Teardown

Each air trial lands and releases each party member independently, restores only a pause it set, and verifies every member on the ground and unowned within a bounded wait; every run above records its own (all members read and verified on the ground). Failure paths are covered by label-preserving gate negatives.

## Regressions with Wings records

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-indoor-write` | `20261219T044035Z`, 10/10 | `…044916Z`, 10/10 |
| `s12-indoor-read` | `20261219T044119Z`, 13/13 | `…045021Z`, 13/13 |

## The owner's practice (`s13-air-practice`)

A cold reader on a fresh air writer that witnesses the lit command and then hands the game to the owner for five minutes with the clock drawn; nothing is driven by the harness. On Flight alone `20261219T045222Z` (9/9) passed untouched on this build: `KingmakerFlightFlyBuff`, caster level 5, 293.1 s left, active at the load, the command "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:53 left.", 16236 frames with both labels drawn; hardware not assessed. 3/3 members read and verified on the ground (1 released), wait 0.0 s.

Practice writers for the owner's playtest, separate from the qualification writers: Flight alone `20261219T045803Z` (archive `eaf6fe3b…`); Call of the Wild `20261219T045858Z` (archive `58d5aa5c…`). Their saves stay private.

## The combined qualification on this build

| Stage | Scenario | Flight alone | Call of the Wild |
|---|---|---|---|
| A | `s13-spell-inventory` | `20261219T050248Z`, 11/11 | `20261219T054605Z`, 11/11 |
| A | `s13-spell-survey` | `20261219T050332Z`, 14/14 | `20261219T054708Z`, 14/14 |
| A | `s13-spell-cast` | `20261219T050415Z`, 13/13 | `20261219T054811Z`, 13/13 |
| A | `s13-learn-write` | `20261219T050508Z`, 12/12 | `20261219T054925Z`, 12/12 |
| A | `s13-learn-read` | `20261219T050559Z`, 6/6 | `20261219T055036Z`, 6/6 |
| A | `s13-learn-absent` | `20261219T050638Z`, 5/5 | `20261219T055135Z`, 7/7 |
| A | `s13-learn-absent-write` | — | `20261219T055235Z`, 8/8 |
| A | `s13-learn-return` | — | `20261219T055336Z`, 6/6 |
| B | `s13-fly-play-open` | `20261219T050738Z`, 19/19 | `20261219T055436Z`, 19/19 |
| B | `s13-fly-budget-open` | `20261219T050942Z`, 21/21 | `20261219T055701Z`, 21/21 |
| B | `s13-fly-budget-pilot-open` | `20261219T051304Z`, 27/27 | `20261219T060043Z`, 27/27 |
| B | `s07-travel-open` | `20261219T051719Z`, 16/16 | `20261219T060506Z`, 16/16 |
| B | `s13-fly-unrequested-open` | — | `20261219T060713Z`, 7/7 |
| C | `s13-fly-descent-open` | `20261219T051903Z`, 19/19 | `20261219T060850Z`, 19/19 |
| C | `s13-fly-descent-turn-open` | `20261219T052228Z`, 10/10 | `20261219T061237Z`, 10/10 |
| D | `s13-air-write` | `20261219T045803Z`, 13/13 | `20261219T045858Z`, 13/13 |
| D | `s13-air-read` | `20261219T043845Z`, 17/17 | `20261219T044322Z`, 17/17 |
| D | `s13-air-retry-write` | `20261219T043939Z`, 12/12 | `20261219T044437Z`, 12/12 |
| D | `s13-air-absent-write` | — | `20261219T044708Z`, 11/11 |
| D | `s13-air-return-read` | — | `20261219T044812Z`, 8/8 |
| D | `s13-air-practice` | `20261219T045222Z`, 9/9 | — |
| regression | `s12-indoor-write` | `20261219T044035Z`, 10/10 | `20261219T044916Z`, 10/10 |
| regression | `s12-indoor-read` | `20261219T044119Z`, 13/13 | `20261219T045021Z`, 13/13 |
| regression | `s12-late-write` | `20261219T053546Z`, 20/20 | `20261219T062740Z`, 20/20 |
| regression | `s03-hover-unload` | `20261219T053639Z`, 6/6 | `20261219T062854Z`, 6/6 |
| regression | `s07-budget-open` | `20261219T053726Z`, 11/11 | `20261219T063000Z`, 11/11 |
| regression | `s08-aim-steady-open` | `20261219T054055Z`, 12/12 | `20261219T063349Z`, 12/12 |
| regression | `s09-destinations-loss-open` | `20261219T054441Z`, 8/8 | `20261219T063753Z`, 8/8 |

54 passing runs on `4713e6f`; 0 failed or aborted runs on this build (kept on the stage pages).

## Failures kept

| Run | Scenario | Stack | Build | Checks | First problem or reason |
|---|---|---|---|---|---|
| `20261218T140239Z` | `s13-air-read` | Flight alone | `4242d0b` | 7/8 | check failed: save: under chandelier |
| `20261218T140651Z` | `s13-air-read` | Call of the Wild | `4242d0b` | 7/8 | check failed: save: under chandelier |
| `20261218T141856Z` | `s13-air-read` | Flight alone | `44e42f2` | 7/8 | check failed: save: under chandelier |
| `20261218T224819Z` | `s13-fly-wrong-icon-open` | Flight alone | `8a017bb` | 4/7 | check failed: fly wrong icon: a press on the Wings action halfway through a climb on the Fly spell is refused and holds nothing: the climb arrives at the uninterrupted order's height with its own arri |
| `20261218T225013Z` | `s13-fly-controls-open` | Flight alone | `8a017bb` | 22/23 | check failed: fly price table: on the spell (pilot off) level 4 m, 4 m forward and 2 m up, 2 m straight up, 4 m straight down and 4 m forward and 2 m down are each quoted at the spell's rates for the  |
| `20261218T225315Z` | `s13-fly-controls-pilot-open` | Flight alone | `8a017bb` | 22/23 | check failed: fly price table: on the spell (pilot on) level 4 m, 4 m forward and 2 m up, 2 m straight up, 4 m straight down and 4 m forward and 2 m down are each quoted at the spell's rates for the r |
| `20261218T225618Z` | `s13-fly-pad-open` | Flight alone | `8a017bb` | 18/21 | check failed: pad order MoveOnly: one displayed approval and matching native execution |
| `20261218T225814Z` | `s13-fly-realtime-open` | Flight alone | `8a017bb` | 8/10 | check failed: fly realtime refusal: in real-time combat the Fly command takes no one off (the turn-based mode named), the flyer stays on the ground |
| `20261218T225955Z` | `s13-fly-wrong-icon-open` | Call of the Wild | `8a017bb` | 4/7 | check failed: fly wrong icon: a press on the Wings action halfway through a climb on the Fly spell is refused and holds nothing: the climb arrives at the uninterrupted order's height with its own arri |
| `20261218T230212Z` | `s13-fly-controls-open` | Call of the Wild | `8a017bb` | 21/23 | check failed: destination first wheel: the moving detent replaces the near or 4 m hover with a newly approved 6 m route |
| `20261218T230537Z` | `s13-fly-controls-pilot-open` | Call of the Wild | `8a017bb` | 21/23 | check failed: destination first wheel: the moving detent replaces the near or 4 m hover with a newly approved 6 m route |
| `20261218T230908Z` | `s13-fly-pad-open` | Call of the Wild | `8a017bb` | 19/21 | check failed: pad order Diagonal: one displayed approval and matching native execution |
| `20261218T231128Z` | `s13-fly-realtime-open` | Call of the Wild | `8a017bb` | 8/10 | check failed: fly realtime refusal: in real-time combat the Fly command takes no one off (the turn-based mode named), the flyer stays on the ground |
| `20261218T232353Z` | `s13-fly-controls-pilot-open` | Flight alone | `5c1a009` | 22/23 | check failed: fly price table: on the spell (pilot on) level 4 m, 4 m forward and 2 m up, 2 m straight up, 4 m straight down and 4 m forward and 2 m down are each quoted at the spell's rates for the r |
| `20261218T233226Z` | `s13-fly-controls-open` | Call of the Wild | `5c1a009` | 22/23 | check failed: destination first wheel: the moving detent replaces the near or 4 m hover with a newly approved 6 m route |
| `20261218T233553Z` | `s13-fly-controls-pilot-open` | Call of the Wild | `5c1a009` | 22/23 | check failed: fly price table: on the spell (pilot on) level 4 m, 4 m forward and 2 m up, 2 m straight up, 4 m straight down and 4 m forward and 2 m down are each quoted at the spell's rates for the r |
| `20261219T005121Z` | `s12-indoor-write` | Flight alone | `34631e1` | - | interrupted by the supervisor stopping the series mid-run; recovered through the journal (Invoke-NativeScenario -RecoverOnly: leak=False); rerun as 20261219T010204Z |
| `20261219T005608Z` | `s13-air-retry-write` | Flight alone | `34631e1` | - | interrupted by the supervisor before staging; recovered (copy verified unstaged, nothing to restore); rerun as 20261219T010110Z |

The interim round-3 failures were the new cells' own harness faults (a level row aimed from the wrong point, a pilot row off the incoming heading, a landing measured at the ground speed, a refusal read as a takeoff, a debit across turns, comparison climbs interrupted on their heading) and the product's overcharge above. Attempts refused by the lab's clock guard at the Sprint 13 window boundary launched nothing and have no run.

Not covered: physical input and controller delivery; a resume refused for a mismatched caster, an expired effect or an overloaded recipient (behavior tests and source); a high crossing over real terrain (the gamepad cell's harness roof stands in); the pilot during a descent (source only, Stage C).
