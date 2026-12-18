# Sprint 13 · Stage C results: the spell's end in flight

Tested source `7a84210`, stacked on Stage B's round 3. The product DLL `3767a9c7…`, harness `22cb83f7…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 651 behavior tests, 7 build-input checks, 87 runtime-lab checks (88 at the head, with the Stage C verdict self-test). Both experimental options stay off. Machine-readable record: [STAGE-C.json](STAGE-C.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (When the spell ends in flight).

The branch head adds only Stage C's sanitized native records as gate fixtures, the Stage C verdict self-test and these documents; the product, harness and verdicts are the tested ones.

Every run used the isolated game copy and the fast-start fixture, and each was restored with its lock and reservation released. A Wizard recruit learns, prepares and casts Fly on the main character through the game's own operations. The spell's end is made by the game's own rules: its expiry by shortening the live effect's end time (test setup) and letting the game end it; in real time, a dispel is the Wizard's own Dispel Magic cast on the flyer with the game's natural dice, repeated until one succeeds; on the flyer's turn, the game's Dispel Magic rule against that effect with no check (test setup); a recast is the game's cast rule. Descents are measured every frame (height, position, the game time each frame applied, the game clock). Orders go through the player's command path and the injected aiming input. None of this is physical input.

## Real time (`s13-fly-descent-open`, 10/10 on each stack)

| | Flight alone (`20261218T134733Z`) | Call of the Wild (`…133219Z`) |
|---|---|---|
| Expiry from the top height (9 m) | Orders refused ("the Fly spell has ended: the character is drifting down to the ground"); the Fly command shows "The Fly spell has ended: the character is drifting down to the ground.", lit; straight down, landed in 2.979 s of game time (expected 2.953 s at 3.048 m/s), 101 samples; then a walk | The same: 2.982 s (expected 2.953 s) |
| Dispel Magic, real time | The first cast succeeded (no failure to observe on this run); descended from 5.63 m in 1.856 s (expected 1.849 s), landed | 4 casts: 3 failed, each leaving the flight up at its height; the successful one descended from 5.76 m in 1.911 s (expected 1.889 s), landed |
| A recast while airborne | The old flight released free: "released (no descent)", on the ground; the Fly command takes off again on the new effect | The same |
| Wings also on | The spell runs out at 3 m: descends on the spell in 0.989 s (expected 0.984 s), never moved to the Wings; the Wings stay on and take off afterwards | The same: 0.992 s |

## Turn-based combat (`s13-fly-descent-turn-open`, 9/9 on each stack)

In the game's turn-based combat the game clock stands still during a turn and moves between turns; each frame still passes game time as a move does.

| | Flight alone (`20261218T134923Z`) | Call of the Wild (`…133435Z`) |
|---|---|---|
| A 10 m order on the flyer's turn, dispelled mid-order | The order ends: 3.70 m charged of its 10 m quote, no further leg, 0.24 m moved after the loss (the stop); orders refused; the game clock still (0 s) and the turn still the flyer's | The same: 3.84 m charged, 0.24 m after the loss |
| Its descent, on that turn | From 3.32 m, landed in 1.111 s of the frames' game time (expected 1.090 s) while the clock stood still | From 3.34 m in 1.118 s (expected 1.094 s) |
| Recast by the cast rule, climb to 3 m, the effect runs out between turns | Descended from 3 m in 0.987 s (expected 0.984 s) after the flyer's turn had ended, as the game time passed between turns, landed | The same: 1.000 s |
| The flyer's next turn | On the ground, no Fly command, the takeoff refused, the turn ends normally | The same |

## The gate's verdicts

`Get-FlyDescentProblems` and `Get-FlyDescentTurnProblems` read each scenario's own record for its stack: the cause in the descent's report, landing, the measured game seconds against the height at 3.048 m/s, monotonic and straight down, the orders refused and the command's text during the descent, the failed dispels holding and the one success, the recast's free release and the takeoff on the new effect, the Wings kept beside the spell; on the flyer's turn, the paid order ended by the dispel with no further leg and a charge within its quote, the clock still; the expiry between turns; the flyer's next turn on the ground with no command. The positive fixtures are these records, sanitized (`tests/runtime/fixtures/s13c`); each named negative keeps every label passing and is rejected through `Get-RunVerdict`.

## Stage B's cells and regressions on the same build

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s13-fly-play-open` | `20261218T135057Z`, 19/19 | `…133635Z`, 19/19 |
| `s13-fly-budget-pilot-open` | `20261218T135254Z`, 27/27 | `…133900Z`, 27/27 |
| `s09-destinations-loss-open` | `20261218T135642Z`, 8/8 | `…134326Z`, 8/8 |
| `s12-late-write` | `20261218T135759Z`, 20/20 | `…134511Z`, 20/20 |
| `s03-hover-unload` | `20261218T135848Z`, 6/6 | `…134626Z`, 6/6 |

`s09-destinations-loss-open` is the Wings' loss in motion (grounded, no late climb): a Wings flight still takes the existing guarded release, not the spell's descent. `s03-source-play` fails on this lab's fast-start fixture as it does on Stage A's build (see Stage B), a limit of that fixture's spot.

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T040556Z` real time | The Wizard had no prepared Fly left for the recast and the Wings case (two 3rd-level slots, both spent) (8/10) | Harness: prepare Fly again and rest between casts (test setup) |
| `20261218T040751Z` | Game start-up abort (`steam_api64`), no result | Retried once |
| `20261218T041657Z` turn | Turn-based: the order was measured as if the spell ran out during the flyer's turn; the game clock stands still during a turn (6/7) | Harness: the dispel mid-order on the flyer's turn, the expiry between turns |
| `20261218T045414Z` turn | The descent was reported against the game clock, which stands still during a turn (5/9) | Product: the report gives the game time the frames applied, the clock beside it |
| `20261218T050155Z` | Game start-up abort (`steam_api64`), no result | Retried once |
| `20261218T050213Z` turn | The expiry between turns: the turns were not advanced, so no time passed (7/9) | Harness: every turn but the flyer's descending one ended, unpaused |
| `20261218T053224Z` turn | The after-check expected the next turn only; the flyer's current turn had to end first (8/9) | Harness: the flyer's current or next turn |
| `20261218T053805Z` turn | The after-check read the command's absence wrongly (a null string) (8/9) | Harness |
| `20261218T122540Z` | Game start-up abort (`steam_api64`), no result | Retried once |

Not covered in this stage: saves of a spell flyer and a save refused during the descent (Stage D). Physical input and controller delivery were not observed. Spell flight is admitted only in authorized lab runs.
