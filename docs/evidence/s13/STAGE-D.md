# Sprint 13 · Stage D results: saves of a spell flyer

Round 2, tested source `2c5ed2c`: the Stage D round-2 product (the resumed effect's own cast verified, an overloaded recipient not resumed), its verdicts, fixtures and teardown, on Stage C's round 3 (`9b6079c`, merged). The product DLL `ef28ca76…`, harness `1b4d430f…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 652 behavior tests, 7 build-input checks, 91 runtime-lab checks (with the Stage B, C and D verdict self-tests). Both experimental options stay off. Machine-readable record: [STAGE-D.json](STAGE-D.json).

Every run used the isolated game copy and the fast-start fixture, each with a fresh profile, and each was restored with its lock and reservation released. A writer process makes one save and exits; its reader is a separate cold process that loads that exact archive (the Sprint 12 transfer rules: the reader's input hash is its writer's archive hash). In the throne room a Wizard recruit learns, prepares and casts Fly on the main character through the game's own operations. Test setup, named where used: an effect's end time shortened (its expiry), the Wizard standing aside after the cast. No physical input.

## The airborne save and its cold resume

| | Flight alone | Call of the Wild |
|---|---|---|
| Writer (`s13-air-write`) | `20261218T195958Z`, 13/13: the main character on the Fly spell at 2.5 m, the Wings companion at 1.5 m, the Wizard on the ground; one save, archive `83edc217…` (803065 bytes); slots 1 requested, 1 prepared; 3/3 members read and verified on the ground (2 released), wait 0.0 s | `…200407Z`, 13/13, archive `3b48d4c3…`; 3/3 members read and verified on the ground (2 released), wait 0.0 s |
| Reader (`s13-air-read`) | `20261218T200052Z`, 17/17, input `83edc217…` (the writer's archive); no slot requested or prepared; 3/3 members read and verified on the ground (0 released), wait 0.0 s | `…200524Z`, 17/17, input `3b48d4c3…`; 3/3 members read and verified on the ground (0 released), wait 0.0 s |
| Resumed | At 2.5 m on the same effect: `KingmakerFlightFlyBuff`, caster level 5, 294.2 s left, active; the command lit: "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:53 left."; the companion on its Wings at 1.5 m | At 2.5 m: `FlyBuff`, caster level 5, 294.5 s left, active |
| Under the chandelier at 0.5 m | Continuous, 5 samples near the light, height error at most 0.014 m | 6 samples, at most 0.021 m |
| Then | The spell's end made to arrive (test setup): the controlled descent from 4.0 m in 1.333 s of game time (expected 1.312 s), 74 samples, landed, the companion still up; the companion lands; the command gone; a walk | from 4.0 m in 1.338 s of game time (expected 1.312 s), 73 samples, landed |

## A save during the descent (`s13-air-retry-write`)

Runs `20261218T200145Z` (12/12) and `…200637Z` (12/12). On the spell at 2.5 m the spell's end is made to arrive; at 2.50 m, still descending, a save is asked for and refused before any slot is prepared: "Flight could not save here. Stop on clear ground and land before saving." The descent goes on to the ground (from 2.5 m in 0.849 s of game time (expected 0.820 s), 28 samples, landed), and the next save, on the ground, is written (archive `c67aafed…`).

## Flight removed and restored (Call of the Wild)

- `s13-air-absent-write` (`…200907Z`, 11/11): a fresh airborne writer's save loads with Flight absent; the character stands on the ground, walks and saves (archive `1fea855b…`).
- `s13-air-return-read` (`…201011Z`, 8/8, input `1fea855b…`): with Flight restored that save loads; that mod's Fly is still running (`FlyBuff`, caster level 5, 291.4 s left, active), and its command takes off again: "flying at 0.5 m."

## Teardown (Codex R1-F5)

Each air trial now lands and releases each party member independently (a failure on one does not skip the others), restores only a pause the trial itself set, and verifies every member on the ground and unowned within a 5 s wait; each member's result is recorded and the verdict fails if grounding or cleanup is not established. Every run above records its own: all three members read and verified on the ground. A failed or partial teardown has not occurred natively; it is covered by label-preserving negatives in the gate (a failed read, a failed release, an owned flight not released, a member counted twice, a pause not restored, a wait past its bound, a teardown verifying no one, a mixed party).

## Regressions with Wings records

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-indoor-write` | `20261218T200239Z`, 10/10 | `…201114Z`, 10/10 |
| `s12-indoor-read` | `20261218T200323Z`, 13/13 | `…201218Z`, 13/13 |

## The owner's practice (`s13-air-practice`)

A cold reader on a fresh air writer that witnesses the lit command and then hands the game to the owner for five minutes with the clock drawn; nothing is driven by the harness. On Flight alone `20261218T201419Z` (9/9) passed untouched on this build: `KingmakerFlightFlyBuff`, caster level 5, 293.1 s left, active at the load, the command "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:53 left.", 16564 frames with both labels drawn; hardware not assessed. 3/3 members read and verified on the ground (1 released), wait 0.0 s.

Practice writers for the owner's playtest, separate from the qualification writers above (Codex R1-F8): Flight alone `20261218T201958Z` (archive `06789485…`); Call of the Wild `20261218T202053Z` (archive `f9b56315…`). Their saves stay private (game saves are never published).

## The gate's verdicts (Codex R1-F4)

Every D record is read for substance, not labels: the producer and inputs (each reader names its exact writer type; the reader's input is its writer's archive), the slots (1/1/0 for writers, none for readers), the cast (the stack's own spell, the Wizard's, on the main character, caster level 5, a dispellable spell, one slot spent), the remaining time against the clock, each actor's snapshot (the right unit at its height on its own source), the passage, the descent (bound to the resumed flight and the loaded effect, refusing orders, landed), the companion independent, the probe (in the air, still descending, nothing prepared or counted) and the teardown. The nine records of this build are the gate's fixtures, with label-preserving negatives for missing, null, empty, stale, wrong-actor and wrong-stack observations, a missing passage or descent, a prepared probe slot and invalid transfers.

## The resume's own checks (Codex R1-F1, R1-F2)

A flight on the spell resumes only as the verified spell's own effect: the recognized spell's buff from its ability, a positive caster level and a caster that resolves to a unit in this game, from the save's own graph (nothing derived from the duration or current statistics; no format change); only where spell flight is admitted; never for an overloaded recipient (the spell carries at most a heavy load). Any refusal leaves the save's grounded projection: the character on the ground. The resume diagnostic is written after the final check. These refusals are source and gate only; the trials exercise the successful resume.

## The combined qualification on this build

Every scenario of the sprint and its regressions, on both stacks, on this one build:

| Stage | Scenario | Flight alone | Call of the Wild |
|---|---|---|---|
| A | `s13-spell-inventory` | `20261218T202424Z`, 11/11 | `20261218T205322Z`, 11/11 |
| A | `s13-spell-survey` | `20261218T202507Z`, 14/14 | `20261218T205423Z`, 14/14 |
| A | `s13-spell-cast` | `20261218T202551Z`, 13/13 | `20261218T205524Z`, 13/13 |
| A | `s13-learn-write` | `20261218T202643Z`, 12/12 | `20261218T205635Z`, 12/12 |
| A | `s13-learn-read` | `20261218T202733Z`, 6/6 | `20261218T205744Z`, 6/6 |
| A | `s13-learn-absent` | `20261218T202813Z`, 5/5 | `20261218T205840Z`, 7/7 |
| A | `s13-learn-absent-write` | — | `20261218T205936Z`, 8/8 |
| A | `s13-learn-return` | — | `20261218T210036Z`, 6/6 |
| B | `s13-fly-play-open` | `20261218T202917Z`, 19/19 | `20261218T210132Z`, 19/19 |
| B | `s13-fly-budget-open` | `20261218T203119Z`, 21/21 | `20261218T210350Z`, 21/21 |
| B | `s13-fly-budget-pilot-open` | `20261218T203420Z`, 27/27 | `20261218T210711Z`, 27/27 |
| B | `s07-travel-open` | `20261218T203812Z`, 16/16 | `20261218T211115Z`, 16/16 |
| B | `s13-fly-unrequested-open` | — | `20261218T211311Z`, 7/7 |
| C | `s13-fly-descent-open` | `20261218T204006Z`, 16/16 | `20261218T211441Z`, 16/16 |
| C | `s13-fly-descent-turn-open` | failed (`20261218T204254Z`) | `20261218T211751Z`, 10/10 |
| D | `s13-air-write` | `20261218T201958Z`, 13/13 | `20261218T202053Z`, 13/13 |
| D | `s13-air-read` | `20261218T200052Z`, 17/17 | `20261218T200524Z`, 17/17 |
| D | `s13-air-retry-write` | `20261218T200145Z`, 12/12 | `20261218T200637Z`, 12/12 |
| D | `s13-air-absent-write` | — | `20261218T200907Z`, 11/11 |
| D | `s13-air-return-read` | — | `20261218T201011Z`, 8/8 |
| D | `s13-air-practice` | `20261218T201419Z`, 9/9 | — |
| regression | `s12-indoor-write` | `20261218T200239Z`, 10/10 | `20261218T201114Z`, 10/10 |
| regression | `s12-indoor-read` | `20261218T200323Z`, 13/13 | `20261218T201218Z`, 13/13 |
| regression | `s12-late-write` | `20261218T204426Z`, 20/20 | `20261218T211953Z`, 20/20 |
| regression | `s03-hover-unload` | `20261218T204515Z`, 6/6 | `20261218T212114Z`, 6/6 |
| regression | `s07-budget-open` | `20261218T204559Z`, 11/11 | `20261218T212219Z`, 11/11 |
| regression | `s08-aim-steady-open` | `20261218T204904Z`, 12/12 | `20261218T212553Z`, 12/12 |
| regression | `s09-destinations-loss-open` | `20261218T205205Z`, 8/8 | `20261218T212938Z`, 8/8 |

53 passing runs on `2c5ed2c`; 2 failed or aborted runs on this build (kept on the stage pages).

## Failures kept

| Run | What happened | Change |
|---|---|---|
| `20261218T140239Z`, `…140651Z` reader (`4242d0b`) | The walk to the aisle's goal routed around the companion hovering beside it: no sample under the chandelier (7/8) | Harness: the goal shifted as in the Sprint 12 pair trial |
| `…141856Z` reader (`44e42f2`) | Still routed off the aisle: the Wizard stood on it beside the chandelier (7/8) | Harness: the Wizard stands aside after the cast (test setup) |
| (no run) `s13-air-absent-write` | The series script gave no producer run; the gate refused it before launch (nothing written) | Script: chained from a fresh air writer |
| `20261218T203947Z` `s13-fly-descent-open`, Flight alone (`2c5ed2c`) | A game start-up abort: no runtime result (0/0) | None: retried once, recorded as a retry (`…204006Z`, 16/16) |
| `20261218T204254Z` `s13-fly-descent-turn-open`, Flight alone (`2c5ed2c`) | 9/10: the turn's standard action read unavailable at the order's settlement and after the landing, though available at the removal; the settlement itself correct (one receipt: walked 3.157 m of the 8 m route, charged 0.773 m, reconciled; remaining movement 4.361 s at the removal, 4.277 s at the settlement and after landing, nothing debited later; no leg or move after the loss). The six earlier runs of this cell (four builds, both stacks) and Call of the Wild on this build (`…211751Z`, 10/10) kept the standard action. Stage D's changes do not touch this path. | Open: not explained in this sprint; not rerun to overwrite it |

Not covered (Codex R1-F7, open): the level click, Ctrl+wheel and vertical previews, the gamepad, and combat fallback during a resumed spell flight are not exercised by the air trials; physical input and controller delivery; a resume refused for a mismatched caster, an expired effect or an overloaded recipient (source and gate only); the archive's grounded projection fields are shown by the cold readers' positions and the absent-Flight load, not parsed from the archive itself (R1-F3, partial).
