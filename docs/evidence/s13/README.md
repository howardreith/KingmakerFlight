# Sprint 13 · Fly for a companion without Wings

PF1's Fly spell (Sorcerer/Wizard 3, harmless touch, 1 minute per caster level, dispellable) lets its recipient fly with Flight, without Wings. The work is in four stacked drafts, each reviewed independently by Codex through the agent-review controller. This page summarizes the sprint; each stage's page has its runs and receipts.

| Stage | Draft | What it delivers | Results |
|---|---|---|---|
| A | #36 | The spell itself: found on Call of the Wild's stack (that mod's genuine Fly) and, in the lab only, Flight's own registration; cast, rank, duration, dispel; the missing-mod save chain | [STAGE-A.md](STAGE-A.md) |
| B | #37 | The recipient's Fly command on its own action bar; the source rules beside Wings; 60/40 ft; the spell's height prices; approvals bound to their terms; the pilot's check | [STAGE-B.md](STAGE-B.md) |
| C | #38 | The spell's end in flight: expiry and dispel descend at 60 ft per round to the ground; recasts and other casters release free; controls during a descent | [STAGE-C.md](STAGE-C.md) |
| D | #39 | Airborne saves of a spell flyer; the combined qualification; the candidate | [STAGE-D.md](STAGE-D.md) |

## The rules as built

| PF1 | Flight | Notes |
|---|---|---|
| Fly speed 60 ft; 40 ft in medium or heavy armor or with a medium or heavy load | Airborne on the spell, the base speed is 60 or 40 ft; the game's own restrictions still apply | Overloaded: no takeoff |
| Good maneuverability (+4 Fly) | The pilot's Fly check: Dex + armor/load penalty + size + 4 + half the caster level | +8 for a Medium Dex +2 recipient at CL 5 |
| Ascend at half speed, descend at double speed | Pilot off: H + 2V up, H + V/2 down. Pilot on: max(H,V) + V up, max(H,V/2) down | Height keys, aimed orders, takeoffs and landings alike |
| — | A takeoff to 0.5 m by the recipient's Fly command; higher takeoffs add the climb, and under the pilot the climb above 0.5 m is a checked climb | Free out of combat |
| The spell ends in flight: the PF1 grace of 1d6 rounds of 60 ft descent | Expiry or a successful dispel: a controlled descent at 60 ft per round of game time, straight down to the ground, then a free release | Always covered by the 9 m envelope |
| A helpless flyer falls | A spell flyer that loses all actions is released free to the ground | An adaptation pending general falling rules |
| Wings and Fly together | The Wings action uses the Wings only; the Fly command uses the spell only; generic takeoffs prefer the Wings | A flight is bound to one source and never moves silently to another |

**Boundary.** Spell flight is admitted only in an authorized lab run (`FlySpell.FlightAdmitted`). In ordinary play Call of the Wild's Fly stays an ordinary spell; admitting it is the owner's decision.

## Reviews

Codex (gpt-6.3-astra, max effort) reviewed each draft independently through the agent-review controller; each round's report, findings and dispositions are archived on its draft.

| Draft | Rounds | State at this summary | What the rounds changed |
|---|---|---|---|
| A (#36) | 7 | ready for owner review | Wings identities populated; Fly timing and rank checked; warnings in the load diagnostics; shortcut usability; verdict completeness; raw engine lines removed from fixtures (they remain in the history at `781e63c`) |
| B (#37) | 6 | ready for owner review | Takeoffs and thresholds at the spell's speed; approvals, held presses, panel presses and key confirmations bound to their terms; the Wings action uses the Wings only; full-bar placement; the lab-only boundary; effective speed restrictions; the pilot's check on higher spell takeoffs (spell only); the Wings' own threshold after a spell flight; verdicts that read actors, drawn marks, live effects and the cast through the cycle; the whole-budget moves; the Wings several-pieces residual documented (a Sprint 8 settlement limit) |
| C (#38) | 2 reviewed, round 3 in progress | changes required at round 2 | Round 2: the move stops at the removal; the player's moves, height changes and quotes refused during a descent; the descent continuous to contact; the pilot leaves a descent alone; a helpless spell flyer released free; a refused write never reported as a landing; forced-dice dispels, a second caster, frame traces, settlement readings; the full regression matrix. Round 3 (open): aimed orders during a descent with Wings on; contact only near the ground and landing only after a confirmed placement; frame-interval timing; stricter verdicts; the harness's ownership of its temporary changes; qualification on B's final head |
| D (#39) | 1 (submitted with this summary) | | |

## Qualification

The candidate build (Stage D `b1e52f8`: product DLL `626f1ffa…`, Info.json `e5bc860d…`, version 0.1.3) ran every scenario of the sprint and the regressions on both stacks:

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

Stage C's round-3 corrections (open review) are not in this build.

## Failures kept

Every failed native attempt is listed on its stage's page with its cause and the change it led to. Retained failures by stage: see "Failures kept" on STAGE-A.md, STAGE-B.md, STAGE-C.md and STAGE-D.md; the sprint's machine-readable records list each with its run, build and first problem.

## Checklist

- [x] Four stacked drafts, each with its own enrollment, gate and independent review.
- [x] Sanitized native records as gate fixtures for every stage's verdicts, with label-preserving negatives.
- [x] Rules and limits ([FLY-SPELL.md](../../FLY-SPELL.md), [VALIDATION.md](../../VALIDATION.md)).
- [x] Failures kept with their causes.
- [x] Version 0.1.3; both experimental options off; nothing installed in a live game.
- [ ] Owner: physical input, controller delivery, first-frame visuals, the ten-minute practice, the decision on ordinary play.
