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
| C (#38) | 3 reviewed, round 4 in progress | changes required at round 3 | Round 2: the move stops at the removal; the player's moves, height changes and quotes refused during a descent; the descent continuous to contact; the pilot leaves a descent alone; a helpless spell flyer released free. Round 3: the aim refused during a descent whatever other source is active; contact only near the support; landing only after a confirmed placement; aligned frame timing; ownership-aware harness cleanup. Round 4 (open): the descent's reason before the pilot's and the lost source's; contact only for the floor's own clearance; the outcome from the controller's own release; preceding-delta timing; stricter verdicts |
| D (#39) | 1 reviewed; round 2 recorded with this summary | changes required at round 1 | Round 2: the resumed effect's own cast verified (caster in the game, positive caster level), an overloaded recipient not resumed, the diagnostic after the final check; substantive D verdicts with fixtures and negatives; independent, verified air-trial teardown; Stage C round 3 merged and the whole sprint requalified on that build; numerical receipts. Open: control and movement cells on Fly (R1-F7), the archive's own grounded fields (R1-F3), receipts for every combined cell (R1-F8), Stage C round 4 (R1-F6) |

## Qualification

The candidate build (Stage D `498f348`, tested source `2c5ed2c`: Stage C round 3 and Stage D round 2; product DLL `ef28ca76…`, harness `1b4d430f…`, Info.json `e5bc860d…`, version 0.1.3) ran every scenario of the sprint and the regressions on both stacks:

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

The two failures on this build are kept on [STAGE-D.md](STAGE-D.md): a game start-up abort (retried once) and one turn-based descent whose standard action read unavailable at the settlement (Flight alone; the settlement itself correct; unexplained). Stage C's round 4 (open review) is not in this build.

## The candidate

`KingmakerFlight-0.1.3-S13-candidate-2.zip` (private: not published, not installed), sha256 `211ea45152dafff0ef3b4d55c90c9bb1d39d8934d9d656622e90c8f4a3725b6d`, 214964 bytes, built from `498f348` by the gate and reopened after packing: every member compared with the gated build.

| Member | sha256 | Bytes |
|---|---|---|
| `KingmakerFlight/Info.json` | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` | 307 |
| `KingmakerFlight/KingmakerFlight.dll` | `ef28ca7657caba09f972578d04714105bae5f7b36161b1023d14e041dc894a3c` | 521728 |

The owner's practice worktree is a clean checkout of `498f348` whose build is byte-identical (DLL `ef28ca76…`, harness `1b4d430f…`). Its practice writers are separate from the qualification writers and are listed on STAGE-D.md; their saves stay private. The candidate's handoff (private) carries the guarded ten-minute procedure: the isolated test copy only, a fresh profile, the practice writer's save, the Fly command, a level flight, a height change, the spell's end and its descent, a save refused during the descent, and the restore.

## Failures kept

Every failed native attempt is listed on its stage's page with its cause and the change it led to. Retained failures by stage: see "Failures kept" on STAGE-A.md, STAGE-B.md, STAGE-C.md and STAGE-D.md; the sprint's machine-readable records list each with its run, build and first problem.

## Checklist

- [x] Four stacked drafts, each with its own enrollment, gate and independent review.
- [x] Sanitized native records as gate fixtures for every stage's verdicts, with label-preserving negatives.
- [x] Rules and limits ([FLY-SPELL.md](../../FLY-SPELL.md), [VALIDATION.md](../../VALIDATION.md)).
- [x] Failures kept with their causes.
- [x] Version 0.1.3; both experimental options off; nothing installed in a live game.
- [ ] Owner: physical input, controller delivery, first-frame visuals, the ten-minute practice, the decision on ordinary play.
