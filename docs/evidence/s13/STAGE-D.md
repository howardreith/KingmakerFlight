# Sprint 13 · Stage D results: saves of a spell flyer

Tested source `7c73717`, stacked on Stage C's first submission (`7b4b4b2`). The product DLL `9ab064d8…`, harness `9492972d…` and Info.json `e5bc860d…` (version 0.1.3) are the same across these runs. The Windows gate passed: 651 behavior tests, 7 build-input checks, 88 runtime-lab checks. Both experimental options stay off. Machine-readable record: [STAGE-D.json](STAGE-D.json). Rules: [FLY-SPELL.md](../../FLY-SPELL.md) (Saves of a spell flyer).

Every run used the isolated game copy and the fast-start fixture, each with a fresh profile, and each was restored with its lock and reservation released. A writer process makes one save and exits; its reader is a separate cold process that loads that exact archive (the Sprint 12 transfer rules). In the throne room a Wizard recruit learns, prepares and casts Fly on the main character through the game's own operations, then stands aside (test setup); a Wings companion hovers at 1.5 m. None of this is physical input. Spell flight is admitted because the harness requested it.

## The airborne save and its cold resume

| | Flight alone | Call of the Wild |
|---|---|---|
| Writer (`s13-air-write`) | `20261218T142435Z`, 13/13: the main character on the Fly spell at 2.5 m (taken off by its own command), the Wings companion at 1.5 m, the Wizard on the ground; one save | `…142831Z`, 13/13 |
| Reader (`s13-air-read`) | `20261218T142527Z`, 17/17 | `…142945Z`, 17/17 |
| Resumed | At 2.5 m on the same effect: `KingmakerFlightFlyBuff`, caster level 5, 294.9 s left (the writer's end time), active; the command lit: "Click to land from 2.5 m (the spell goes on). Free out of combat. Fly: 4:54 left."; the companion on its Wings at 1.5 m | The same, with `FlyBuff`, 294.9 s left |
| Under the chandelier at 0.5 m | Continuous, 8 samples under the light, height error at most 0.018 m | 9 samples, at most 0.020 m |
| Then | A climb at the far end; the spell's end made to arrive (test setup): the controlled descent from 4.0 m in 1.340 s (expected 1.312 s), the companion still up; the companion lands; the command gone; a walk | From 4.0 m in 1.296 s |

## A save during the descent (`s13-air-retry-write`)

Runs `20261218T142617Z` (12/12) and `…143057Z` (12/12). On the spell at 2.5 m the spell's end is made to arrive; while the character descends, a save is asked for and refused before any slot is prepared: "Flight could not save here. Stop on clear ground and land before saving." The descent goes on to the ground, and the next save, on the ground, is written and settles.

## Flight removed and restored (Call of the Wild)

- `s13-air-absent-write` (`…143324Z`, 11/11): a fresh airborne writer's save loads with Flight absent; the character stands on the ground, walks and saves.
- `s13-air-return-read` (`…143424Z`, 8/8): with Flight restored that save loads; that mod's Fly is still running (292.3 s left), and its command takes off again: "flying at 0.5 m."

## Regressions with Wings records

| Scenario | Flight alone | Call of the Wild |
|---|---|---|
| `s12-indoor-write` | `20261218T142709Z`, 10/10 | `…143523Z`, 10/10 |
| `s12-indoor-read` | `20261218T142750Z`, 13/13 | `…143625Z`, 13/13 |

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

Not covered: physical input and controller delivery; a resume refused for a mismatched or expired effect (source checks on the Sprint 12 path; the trials exercise the successful resume). Stage C's open review findings (the descent's last half metre, movement after a dispel, orders during a descent) apply to the descents seen here as well.
