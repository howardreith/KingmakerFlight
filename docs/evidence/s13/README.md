# Sprint 13 · Fly for a companion without Wings

For the integrated laboratory build see [closeout and measured limits](CLOSEOUT.md), [attempts](qualification.json) and [practice](PRACTICE.md). The four original drafts below are the historical basis of the work. Their review histories and candidate counts are separate from the integrated qualification.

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

## Historical review notes for the predecessor drafts

Codex (gpt-6.3-astra, max effort) reviewed each draft independently through the agent-review controller; each round's report, findings and dispositions are archived on its draft.

| Draft | Rounds | State at this summary | What the rounds changed |
|---|---|---|---|
| A (#36) | 7 | ready for owner review | Wings identities populated; Fly timing and rank checked; warnings in the load diagnostics; shortcut usability; verdict completeness; raw engine lines removed from fixtures (they remain in the history at `781e63c`) |
| B (#37) | 6 | ready for owner review | Takeoffs and thresholds at the spell's speed; approvals, held presses, panel presses and key confirmations bound to their terms; the Wings action uses the Wings only; full-bar placement; the lab-only boundary; effective speed restrictions; the pilot's check on higher spell takeoffs (spell only); the Wings' own threshold after a spell flight; verdicts that read actors, drawn marks, live effects and the cast through the cycle; the whole-budget moves; the Wings several-pieces residual documented (a Sprint 8 settlement limit) |
| C (#38) | 7 reviewed, round 8 in review | changes required at round 7 (verdict-only items left) | Rounds 2-6: the move stops at the removal; every player order, the aim, the Wings action and the Fly command refuse with the descent's reason first, across unpaused presses too; contact only for the floor's own clearance with a verified landing; the outcome from the controller's own release; preceding-delta timing; ownership-aware harness. Rounds 7-8: flight identity over the owned interval and the toolbar cell's own cast (verdicts only) |
| D (#39) | 2 reviewed (round 2 recorded as blocked by the clock, then resumed); round 3 with this summary | changes required at round 1 | Round 2: the resumed effect's own cast verified, an overloaded recipient not resumed; substantive verdicts and teardown. Round 3: archive-level save checks (R1-F3), one valid-cast rule for flying and resuming, Pro's W1 wrong-icon hold fixed, the Fly controls on both stacks (R1-F7), the spell's combined-order overcharge found and fixed, Stage C's rounds 4-6 merged, the whole sprint requalified on one build (R1-F6, R1-F8) |

## Historical qualification for candidate 3

See [the receipt reconciliation](CLOSEOUT.md#historical-count) for corrections to the original total.

The candidate build (Stage D `3f0d7c0`, tested source `4713e6f`: Stage C round 6 and Stage D round 3; product DLL `d6bcf61a…`, harness `0378c57d…`, Info.json `e5bc860d…`, version 0.1.3) ran every scenario of the sprint and the regressions on both stacks:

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

No failed or aborted run on this build; every earlier failure is kept on its stage page. Stage C's rounds 7-8 change only its verdicts (no product or harness change).

## The candidate

`KingmakerFlight-0.1.3-S13-candidate-3.zip` (private: not published, not installed), sha256 `357142e77ff4a51d5c52109b76dce588145d3e5615bb19ad810890032dc9ecd0`, 215910 bytes, built from `3f0d7c0` by the gate and reopened after packing: every member compared with the gated build.

| Member | sha256 | Bytes |
|---|---|---|
| `KingmakerFlight/Info.json` | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` | 307 |
| `KingmakerFlight/KingmakerFlight.dll` | `d6bcf61a5d634ca65745a431e05f5dbd2eb43e11f4c46ed9b874cceba398c495` | 524800 |

The owner's practice runs from a practice checkout at the tested commit `4713e6f`, which produced its practice writers (Flight alone `20261219T045803Z`, Call of the Wild `20261219T045858Z`): the save-trial transfer rules refuse a writer from any other commit, even one with byte-identical DLL and harness such as the candidate's documentation head `3f0d7c0`. The exact-commit procedure, the guarded commands, the rollback, the difference from the retry probe and the demonstration checklist (including the dispel clip not yet recorded) are on [PRACTICE.md](PRACTICE.md); the saves and clips stay private.

## Failures kept

Every failed native attempt is listed on its stage's page with its cause and the change it led to. Retained failures by stage: see "Failures kept" on STAGE-A.md, STAGE-B.md, STAGE-C.md and STAGE-D.md; the sprint's machine-readable records list each with its run, build and first problem.

## Checklist

- [x] Four stacked drafts, each with its own enrollment, gate and independent review.
- [x] Sanitized native records as gate fixtures for every stage's verdicts, with label-preserving negatives.
- [x] Rules and limits ([FLY-SPELL.md](../../FLY-SPELL.md), [VALIDATION.md](../../VALIDATION.md)).
- [x] Failures kept with their causes.
- [x] Version 0.1.3; both experimental options off; nothing installed in a live game.
- [ ] Owner: physical input, controller delivery, first-frame visuals, the ten-minute practice, the decision on ordinary play.
