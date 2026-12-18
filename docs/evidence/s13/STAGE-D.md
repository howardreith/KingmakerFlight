# Sprint 13 · Stage D results: saves of a spell flyer

Tested source `b1e52f8`, stacked on Stage C's round 2 (`f2583d8`, merged). This is the final product build: the combined qualification below ran on it too. The product DLL `626f1ffa…`, harness `e3f50cea…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 652 behavior tests, 7 build-input checks, 88 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-D.json](STAGE-D.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (Saves of a spell flyer).

Every run used the isolated game copy and the fast-start fixture, each with a fresh profile, and each was restored with its lock and reservation released. A writer process makes one save and exits; its reader is a separate cold process that loads that exact archive (the Sprint 12 transfer rules). In the throne room a Wizard recruit learns, prepares and casts Fly on the main character through the game's own operations, then stands aside (test setup); a Wings companion hovers at 1.5 m. None of this is physical input. Spell flight is admitted because the harness requested it.

## The airborne save and its cold resume

| | Flight alone | Call of the Wild |
|---|---|---|
| Writer (`s13-air-write`) | `20261218T170954Z`, 13/13: the main character on the Fly spell at 2.5 m (taken off by its own command), the Wings companion at 1.5 m, the Wizard on the ground; one save | `…171358Z`, 13/13 |
| Reader (`s13-air-read`) | `20261218T171049Z`, 17/17 | `…171511Z`, 17/17 |
| Resumed | At 2.5 m on the same effect: `KingmakerFlightFlyBuff`, caster level 5, 295.0 s left (the writer's end time), active; the command lit: "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:54 left."; the companion on its Wings at 1.5 m | The same, with `FlyBuff`, 295.0 s left |
| Under the chandelier at 0.5 m | Continuous, 8 samples under the light, height error at most 0.018 m | 7 samples, at most 0.008 m |
| Then | A climb at the far end; the spell's end made to arrive (test setup): the controlled descent from 4.0 m in 1.320 s (expected 1.312 s), the companion still up; the companion lands; the command gone; a walk | From 4.0 m in 1.320 s |

## A save during the descent (`s13-air-retry-write`)

Runs `20261218T171140Z` (12/12) and `…171622Z` (12/12). On the spell at 2.5 m the spell's end is made to arrive; while the character descends, a save is asked for and refused before any slot is prepared: "Flight could not save here. Stop on clear ground and land before saving." The descent goes on to the ground, and the next save, on the ground, is written and settles.

## Flight removed and restored (Call of the Wild)

- `s13-air-absent-write` (`…171847Z`, 11/11): a fresh airborne writer's save loads with Flight absent; the character stands on the ground, walks and saves.
- `s13-air-return-read` (`…171946Z`, 8/8): with Flight restored that save loads; that mod's Fly is still running (292.3 s left), and its command takes off again: "flying at 0.5 m."

## Regressions with Wings records

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-indoor-write` | `20261218T171234Z`, 10/10 | `…172047Z`, 10/10 |
| `s12-indoor-read` | `20261218T171316Z`, 13/13 | `…172148Z`, 13/13 |

## Demonstration clips

The writer and the reader each record a short captioned clip (480 px GIF, in each run's private evidence; not published): "a Wizard learns and prepares Fly and casts it on a companion without Wings… the companion stays on the floor until the Fly command takes off" and "after the restart: resumed at 2.5 m on the same spell… descend to 0.5 m and fly under the chandelier… climb at the far end". They are named in the owner handoff.

## The gate's verdicts

The air reader's and the retry writer's verdicts read their own records: the resumed effect, the lit command and the grounded descent; the refused save during the descent. The Sprint 12 transfer rules check the writer and reader pairs (matching builds, the archive, cold positions).

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T140239Z`, `…140651Z` reader | The walk to the aisle's goal routed around the companion hovering beside it: no sample under the chandelier (7/8) | Harness: the goal shifted as in the Sprint 12 pair trial |
| `…141856Z` reader | Still routed off the aisle: the Wizard stood on it beside the chandelier (7/8) | Harness: the Wizard stands aside after the cast (test setup) |
| (no run) `s13-air-absent-write` | The series script gave no producer run; the gate refused it before launch (nothing written) | Script: chained from a fresh air writer |
| (no run) | Stage C round 2 changed the descent watch the air trials use | The air trials take the new watch (the reader's spell end through its trigger, sampled from before the removal) |

## The owner's practice (`s13-air-practice`)

A cold reader on a fresh air writer that witnesses the lit command and then hands the game to the owner for five minutes with the clock drawn; nothing is driven by the harness. One trial on Flight alone (`20261218T172341Z`, 9/9) passed, untouched: the spell (4:53 left at the load) ran out near the window's end and the character descended and landed on its own. Fresh, unread practice writers for the owner: `20261218T172918Z-s13-air-write` (Flight alone) and `20261218T173010Z-s13-air-write` (Call of the Wild); the procedure is in the owner handoff.

## The combined qualification on this build

Every scenario of the sprint and its regressions, on both stacks, on this one build (product DLL `626f1ffa…`, harness `e3f50cea…`):

| Stage | Scenario | Flight alone | Call of the Wild |
|---|---|---|---|
| A | `s13-spell-inventory` | `20261218T173326Z`, 11/11 | `20261218T180119Z`, 11/11 |
| A | `s13-spell-survey` | `20261218T173407Z`, 14/14 | `20261218T180220Z`, 14/14 |
| A | `s13-spell-cast` | `20261218T173447Z`, 13/13 | `20261218T180321Z`, 13/13 |
| A | `s13-learn-write` | `20261218T173537Z`, 12/12 | `20261218T180435Z`, 12/12 |
| A | `s13-learn-read` | `20261218T173625Z`, 6/6 | `20261218T180546Z`, 6/6 |
| A | `s13-learn-absent` | `20261218T173701Z`, 5/5 | `20261218T180650Z`, 7/7 |
| A | `s13-learn-absent-write` | — | `20261218T180750Z`, 8/8 |
| A | `s13-learn-return` | — | `20261218T180855Z`, 6/6 |
| B | `s13-fly-play-open` | `20261218T173759Z`, 19/19 | `20261218T180951Z`, 19/19 |
| B | `s13-fly-budget-open` | `20261218T173955Z`, 21/21 | `20261218T181211Z`, 21/21 |
| B | `s13-fly-budget-pilot-open` | `20261218T174252Z`, 27/27 | `20261218T181538Z`, 27/27 |
| B | `s07-travel-open` | `20261218T174641Z`, 16/16 | `20261218T181949Z`, 16/16 |
| B | `s13-fly-unrequested-open` | — | `20261218T182144Z`, 7/7 |
| C | `s13-fly-descent-open` | `20261218T174815Z`, 15/15 | `20261218T182314Z`, 15/15 |
| C | `s13-fly-descent-turn-open` | `20261218T175050Z`, 10/10 | `20261218T182610Z`, 10/10 |
| D | `s13-air-write` | `20261218T172918Z`, 13/13 | `20261218T173010Z`, 13/13 |
| D | `s13-air-read` | `20261218T171049Z`, 17/17 | `20261218T171511Z`, 17/17 |
| D | `s13-air-retry-write` | `20261218T171140Z`, 12/12 | `20261218T171622Z`, 12/12 |
| D | `s13-air-absent-write` | — | `20261218T171847Z`, 11/11 |
| D | `s13-air-return-read` | — | `20261218T171946Z`, 8/8 |
| D | `s13-air-practice` | `20261218T172341Z`, 9/9 | — |
| regression | `s12-indoor-write` | `20261218T171234Z`, 10/10 | `20261218T172047Z`, 10/10 |
| regression | `s12-indoor-read` | `20261218T171316Z`, 13/13 | `20261218T172148Z`, 13/13 |
| regression | `s12-late-write` | `20261218T175217Z`, 20/20 | `20261218T182759Z`, 20/20 |
| regression | `s03-hover-unload` | `20261218T175306Z`, 6/6 | `20261218T182909Z`, 6/6 |
| regression | `s07-budget-open` | `20261218T175350Z`, 11/11 | `20261218T183013Z`, 11/11 |
| regression | `s08-aim-steady-open` | `20261218T175701Z`, 12/12 | `20261218T183340Z`, 12/12 |
| regression | `s09-destinations-loss-open` | `20261218T180002Z`, 8/8 | `20261218T183701Z`, 8/8 |

54 passing runs on `b1e52f8`; 0 failed or aborted runs on this build (kept on the stage pages).


Not covered: physical input and controller delivery; a resume refused for a mismatched or expired effect (source checks on the Sprint 12 path; the trials exercise the successful resume); the pilot during a descent (source only, Stage C).
