# Sprint 17 · the second frozen candidate `f5477ae`, three passes

Stage 4 of Sprint 17 continuation 2: product and harness frozen at `f5477ae`, the first freeze's full matrix run three
times on both stacks. The rules are those of the first freeze ([README.md](README.md)). An item is "Met" only when every
cell for it passed in all three passes. A cell whose reading differs between passes is unstable. "Not shown" names its
precondition. A fault that 0.1.5 also has is classified, not closed. Rule 6: a pass is complete when every cell has a
reading. A launch that never reached the harness was retried on the same commit, up to three times.

Nothing after `f5477ae` is in these passes. The product is unchanged since `4e61576`.

## The candidate

- Commit `f5477aefd61e8e21dbb78ac616c45077b031fc1a`, version 0.1.5 (Info.json unchanged), the three defaults.
- DLL SHA-256 `ca720fb220f7ec76ed523422b0d466f40db222f890d460f61b37fecbfd287fc7` (the same DLL as blocks `s17-h9`
  and `s17-h10`); harness SHA-256 `c323765d0e61f3b3a9438006e109aed0062e36639ab8cb0ae13a7eb8fdf6bc6f`; package ZIP SHA-256
  `b7c400f72d787122bba6e4904030e44b7474f496eb256224e434a5c797052a49` (lab-only, not published).
- Source gate before the passes: 822 behaviour tests, 7 build checks, 111 lab checks, all passing. No-launch preflight
  passed on both stacks.
- Every run: the guarded native gate, the disposable profile-isolated copy, fixture
  `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`; the copy restored and the protected inventory unchanged after
  every run. "CotW" is Call of the Wild 1.14.4c-2.1; "FA" is Flight alone.

| Pass | Started (UTC) | Finished (UTC) | Launched runs | Lab verdict passed | Failed | Launch failures (retried) |
|---|---|---|---|---|---|---|
| 1 | 2026-12-25 15:22 | 2026-12-25 18:49 | 82 | 45 | 37 | 7 |
| 2 | 2026-12-25 18:49 | 2026-12-25 22:14 | 82 | 46 | 36 | 4 |
| 3 | 2026-12-25 22:14 | 2026-12-26 01:46 | 82 | 46 | 36 | 3 |

Every launch in every pass reached a verdict: each of the 39 scenarios on each stack (real time twice, the hover save as a
writer and reader pair) ran in all three passes, and no cell needed more than two retries. *Corrected after the second
freeze's review (R2-F11):* that is a complete launch inventory, not a reading of every cell. Where a setup check failed,
the scenario stopped and its later cells have no reading in that run (26 readings in 5 runs, listed under "Cells without a
reading"). The first freeze's lost cells (two launch failures in a row) did not recur.

Of the failed verdicts, 16 in pass 1 and 14 in passes 2 and 3 are runs whose checks all passed or were not shown:
- the four not-shown cells (`s16-attack-indoor-cap`, its `-spell` variant, `s17-lifecycle`, `s17-attack-repeat-open`)
  on both stacks (8 a pass): the scenario status is "failed" when a check is not shown;
- the reversal runs (`s15-turn-*`; 7, 6 and 6), on the lab's Sprint 15 evidence rules. See item 6 and, run by run, "The
  reversal verdicts by run";
- in pass 1 only, `s15-direct-open` on Flight alone (`20261225T160752Z`): its verdict failed "missing touchdown", the
  pilot-off landing's last sample reading 0.00002 m where the rule requires 0. *Added in round 3:* this run was omitted
  here, and "Every run of the three passes" below shows it as a pass because that table gives the harness status.

Over the three passes the harness passed 157 runs, failed 65 and left 24 with a check not shown (246 runs); 20 of the 157
failed the lab's verdict (the 19 reversal runs and the direct run above), which leaves 137 verdict passes (45, 46, 46) and
109 failures. Reconciled run by run from the batch lists in round 3.

Across the passes, 952 checks (scenario, stack and check name) ran. 927 read the same in every launched run of every
pass, and 25 did not. Of the 25, 15 are later checks missing from a run after an earlier check failed (counted as a
different reading); 10 were read in every run and differed.

## Status by owner item

| Owner item | Status on `f5477ae` (three passes) | Scope |
|---|---|---|
| 1 · the marker after a click | **Met** (measured). Every marker cell passed in all three passes on both stacks and both sources, the spell's orders run included (it had two passes on `4ec97f8`). Look and lifetime: owner check. | Wings and Fly · both stacks · S16-19 |
| 2 · bouncing | **Met** (measured). Bounce passed on all six runs. The glide's look: owner check. | Wings · both stacks · S16-20 |
| 10 · usable indoor heights | **Met** in exploration: cap, order and keys pass in all three passes on both stacks and both sources. Controller, mixed slots and changed support not run. | both sources · both stacks · exploration · S16-13, -14 |
| 8 · readable Fly decisions | **Not met.** Every item-8 check that ran passed in every pass on both stacks: combat log, the spell's line, the six wing-hit cells. But `configs setup` failed in pass 2 (both stacks) and pass 3 (CotW): the takeoff was refused out of combat ("the character cannot move now"), so `configs both` (S16-09) has readings in 3 of 6 runs. Cause not found. Font and legibility: owner check. | both sources · both stacks · S16-06..09 |
| 6 · move again on the same turn | **Not met.** Stable passes: again, wobble, onward, next turn, and every check of the four reversal cells (S16-03, all 24 runs: Wings and spell, pilot on and off, the native outbound `inTime`, `late` and `untaken` samples, the moving turn). The lab's Sprint 15 verdict still fails on those runs, on two rules: the reversal was charged 0.009–0.18 m over its quote on arrival in 16 of 24 runs (Q4, the owner's decision), and in the native `inTime` sample the quote is 0.34–0.41 m under the walk plus the climb's 2 m in all 6 Wings runs (the rule allows 0.2 m either way; diagnosed after round 3, below). *Corrected in round 3:* this said 15 runs and "exceeds"; the records give 16, and the quote is the lower figure. Stable fails: the lockout's "taken" half (blocked), no movement left (`attack spent`, also in 0.1.5), the moving pad (blocked). Unstable: `orders failed` and `orders refused` on CotW with the spell, pass 1 only: the lab's forced low roll did not apply (a natural 20 succeeded). | Wings and Fly · both stacks · turn-based · S16-01..05 |
| 4 · Acid Splash on an enemy | **Not met.** Stable passes: open sky (single click), indoors low, at the limit, through the doorway, in range, explicit, weapon, grounded, Stop, death, and the repeat cell's "open", "grounded", "away" and "told" (judged against the game's walker with Flight disabled, R45). Stable fails: an enemy moving away and no movement left (both also in 0.1.5). Not shown in every pass: `attack indoor doorway high` (the enemy was in reach from the limit, so no hold was needed) and the repeat cell's 3 m control (blocked: Fly -3 cannot meet the vertical climb's DC 20). The real mouse indoors: owner check. | Wings and Fly · both stacks · turn-based · S16-10..12 |
| 9 · low passages | **Not met.** Stable passes: the exploration sill, arch and doorway, the pictured land-and-walk, the floor guard, the hover reader's high route, and every turn-based passage cell with the pilot off (door, Stop, redirect, unaffordable, the sill, Stop in landing, the held second click), all six runs. The turn-based sill (R44) reads: one planned course from the limit (1.18 m), "descends here to 1.10 m", arrived, no landing, no recheck refusal, 0.08 m under the limit. Stable fail: the turn-based arch (blocked). With the pilot on, the tavern's turn-based start held on FA in passes 2 and 3, and where it ran the sill never reached the limit: the setup climb asked for the DC 20 vertical check although the cell had set the pilot off, so the order ran at 0.5 m. That cell reads "fail"; in substance it is not shown (a harness fault). | Wings and Fly · both stacks · exploration and turn-based · S16-15..17 |
| 5 · teleports | **Not met.** Stable passes: level, floor, pinned, escape, range, party, control, and the indoor teleport (both stacks, both sources). Stable fail: Shift on CotW (R35, not taken up; the test's pin is hidden behind the flyer). Shift by hand: owner check. | Wings and Fly · both stacks · exploration · S16-21, -22 |
| 7 · real time with pause | **Not met.** Stable passes: entry, orders, takeoff, own attack and spell, exit, pause, rounds, modes, expiry, dispel, wing hit, Stop. Unstable: the CONTROLS pace example with the spell on FA (fails on 1 of 6 runs, pass 3: the Ctrl climb never took and a level order ran, the class seen on `4ec97f8` and `b71c642`). Stable fail: the lockout's "taken" half across a mode switch (blocked). | Wings and Fly · both stacks · real time · S16-23..25 |
| 3 · gather to leave | **Not met.** In the tavern every gather cell passes in all three passes on both stacks, "cancelled" and "carried" shown (on `4ec97f8` they were not shown). Under open sky "carried" fails in every pass. *Corrected (R2-F8):* the game's hit test found the ground handler, not the exit, under the scripted pointer, so the cell took its scripted branch and started the exit as the game's overtip does (a group command and transition moves); with that start the flyers did not descend and the area did not change. The earlier reading here ("the game makes an ordinary move") was wrong. A player's click on the exit was never made, so this is not a reading of the player's exit either. "Ordinary" is unstable (FA pass 2, CotW pass 3). | Wings · both stacks · exploration · S16-18 |

## R44, R45 and R46 on the frozen candidate

- **R44 (an order the quote accepts and its own recheck refuses).** Fix `e9fa9dc`, `d2633d7`; tests
  `HeadroomSamplingTests`. Cell: the turn-based sill with the pilot off passes in all six runs (above), and the
  exploration sill in all twelve. No recheck refused a quoted order in any sill run.
- **R45 (the enemy click).** Fix `a2ab20b` (harness and documents). Cell: the repeat cell's "open" and "grounded" pass
  in all six runs against the game's walker with Flight disabled. Its 3 m control is not shown in every run (blocked).
- **R46 (a click while the preview finds its route).** Fixes `3e2cf85` and `4e61576`; tests `MovingPreviewTests`,
  `RouteWindowTests`. Cell: every check of the Wings native outbound samples and of the Ctrl reversals passes in all
  24 runs; the lab's Sprint 15 verdict fails on the two rules under item 6. The moving pad fails in every run (blocked).

## Checks that differed between passes

| Scenario · stack | Check | Pass 1 / 2 / 3 | Cause |
|---|---|---|---|
| `s16-configs-open` · FA, CotW | `configs setup`, and the four configs cells after it | P / F / P (FA); P / F / F (CotW) | Takeoff refused out of combat, "the character cannot move now". Not diagnosed. |
| `s16-passage-turn` · FA | `passage setup` and every later cell | P / F / F | The tavern's turn-based start held (round 0). In passes 2 and 3 the lab's wait began out of combat at seconds part 0 and ended in combat at 7: the fight began during the wait. Where it worked (four runs), the wait began at 59 and a party member's attack was queued. |
| `s16-passage-turn` · FA | `passage sill` | F / – / – | Harness: the setup climb did not reach the limit (above). |
| `s16-gather-open` · FA, CotW | `gather ordinary` | P / F / P (FA); P / P / F (CotW) | The second flyer was not airborne when read (as on `4ec97f8`). Not diagnosed. |
| `s16-orders-spell-open` · CotW | `orders failed`, `orders refused` | F / P / P | Lab: the forced low roll did not apply; the sharp turn rolled a natural 20 and succeeded. |
| `s16-realtime-spell-open` · FA | `realtime pace` | P P / P P / F P | The Ctrl climb never took and a level order ran. |
| `s15-formation-open` · CotW | `formation take` | P / P / F | The game's own tick interrupts both selected flyers after the selection swap (classified in Sprint 17, R38). |
| `r01-floor-pairs` · FA | `floor pair: seam` | F / P / P | Pass 1 only, as on `4ec97f8`; the record holds start and target only. Not diagnosed. |

## Checks that failed in every pass

| Check | Both stacks? | Classification |
|---|---|---|
| `orders lockout` | yes | The refusal works; the "taken" half is blocked after two attempts (continuation 2). |
| `attack moving`, `attack spent` | yes | Open product faults, also in 0.1.5 (items 4 and 6). |
| `indoor arch turn` | yes | Blocked after two attempts: the click found the flyer under the game's pointer, and Baron stayed selected. |
| `teleport shift` | CotW | R35, not taken up. |
| `gather carried` (open sky) | yes | Lab: the exit click finds the ground, not the exit (item 3). |
| `formation off`, `formation on` | yes | Product, cause not found (as on `4ec97f8`): the group redirected while moving stops up to 3.3 m short of its places (0.04–3.29 m over the 12 runs). |
| `moving pad` | yes | Product, open since Sprint 15; blocked after two attempts. |
| `passage sill` (pilot on), where it ran | yes | Harness: the flyer never reached the limit. |

Not shown in every pass, with their preconditions: `attack indoor doorway high` (no hold needed), `attack repeat
player` (the 3 m control, blocked), `lifecycle fallen wing hit` (blocked: she had not got up 6 s after her damage was
cleared).

## Cost (Q3 as answered: report, no budget)

`s17-cost-open` passed in all six runs (the readout and hover-repeat cells count the product's work, not heap bytes).

## What could not run

- The six-member, three-option cost measurement (the fixture party has two members).
- The controller, mixed slots and changed support (item 10), the five-foot step (item 6), line of sight past an
  obstacle (item 4): no fixture.
- The blocked cells above, by the two-attempt rule: no third attempt was made.

## After the freeze: S17-3 and S17-4 cells (not on the frozen candidate)

Harness only, no product change (the product is still `4e61576`'s, with the no-behaviour `c078fb4`). One run per stack,
targeted blocks; these readings change no status above.

| Block | Commit | Scenario | FA | CotW |
|---|---|---|---|---|
| `s17-h11` | `9da967b` | `s17-pad-passage` | not shown · 20261226T025452Z | not shown · 20261226T025627Z |
| `s17-h11` | `9da967b` | `s17-disable-open` | realtime not shown · 20261226T025823Z | realtime not shown · 20261226T030010Z |
| `s17-h12` | `c140415` | `s17-pad-passage` | pass · 20261226T032935Z | pass · 20261226T033050Z |
| `s17-h12` | `c140415` | `s17-disable-open` | pass · 20261226T033226Z | pass · 20261226T033400Z |

- **S17-4, the controller (`s17-pad-passage`).** In the tavern in the game's gamepad mode, a Wings flyer at 0.5 m beside
  the low doorway. The open button opens flight mode, the left stick steers the game's own cursor onto the back room,
  and Confirm orders the move. The order is planned as the mouse's pictured course ("lands before the low passage and
  walks through"). It is one order, the course completes, and it ends 0.01 m from the aimed point. In `s17-h11` the same
  order was carried the same way, but the game's cursor came to rest 0.89 m from the lab's point, outside the cell's
  0.6 m precondition. From `c140415` the aim counts anywhere in the back room beyond the doorway.
- **S17-3, disabling (`s17-disable-open`).** Recovery step 3 of CONTROLS, Flight's own switch:
  - hovering idle at 1.5 m, it lands in place;
  - during a flight order, the order ends and nothing of it runs after;
  - during a real-time climbing order Flight paces (speed override 0.64 m/s), the override is removed and the flyer
    lands.

  Enabled again, Flight is active and a takeoff works. In `s17-h11` the real-time cell gave a level order, which Flight
  does not pace (no override), so the cell was not shown. From `c140415` it gives the CONTROLS climbing example.
- Not covered by a cell: the maneuver lockout and the teleport height pin, which the same recovery step names. S17-2
  (saves) has no cells: its writer and reader trials need entries in the guarded save-trial script, left for a reviewed
  change. (Superseded: the teleport pin and S17-2 have cells from the final checkpoint; see
  "The final checkpoint" below.)

## Cells without a reading (R2-F11)

A setup check that fails ends its scenario, so the cells after it have no reading in that run. Every such cell, with the
precondition that was missing:

| Pass | Stack | Run | Scenario | Setup that failed (why) | Cells without a reading |
|---|---|---|---|---|---|
| 2 | FA | `20261225T191858Z` | `s16-configs-open` | `configs setup`: takeoff refused out of combat ("the character cannot move now") | original, both, pilot off, pace |
| 2 | CotW | `20261225T205736Z` | `s16-configs-open` | as above | original, both, pilot off, pace |
| 3 | CotW | `20261226T002429Z` | `s16-configs-open` | as above | original, both, pilot off, pace |
| 2 | FA | `20261225T190908Z` | `s16-passage-turn` | `passage setup`: the tavern's turn-based start held at round 0 (the lab's wait began out of combat at seconds part 0 and ended in combat at 7) | door, Stop, redirect, unaffordable, sill, Stop in landing, held second click |
| 3 | FA | `20261225T223409Z` | `s16-passage-turn` | as above | the same seven |

26 readings in all. The 15 "later checks missing" counted above are these cells by scenario and stack (configs 4 + 4,
passage 7). Their owner items (8 and 9) are not met in any case.

## The reversal verdicts by run (R2-F11, Pro 4)

Each reversal run's harness outcome (every check passed), the lab's verdict, the first rule the verdict failed on, every
rule that fails when the retained record is read through to the end, with values, and how many of the reconciled rules
come after the first (the gate stops at the first failure, so it never reports them). Read offline from the retained
records with the rules of `FlightLab.Common.ps1` (the native samples, then the reversal); nothing was re-run. Two runs fail
on the moving climb handoff as the frozen rule stood (pass 2, `s15-turn-spell-open`, both stacks: `20261225T194726Z` and
`20261225T213042Z`). *Corrected in round 3:* with the pilot off their shown, delayed, released and handoff heights are one
value (1.724 m Flight alone, 1.785 m Call of the Wild), as in all 12 pilot-off runs; under the corrected rule (`79885fa`)
they fail no rule and neither was charged over its quote. The column "Every failing rule" reads every run under the
corrected rule.

| Pass | Stack | Run | Scenario | Harness | Gate | Gate's first failing rule | Every failing rule (values) | Rules after the first, never reached |
|---|---|---|---|---|---|---|---|---|
| 1 | FA | `20261225T161621Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.092 + 2 - price 4.745 = 0.347 (allowed 0.2); unverified native outbound untaken (drift): drift=0.0994; unverified native outbound untaken (heldTime): heldTime=0.0326 s; unverified native outbound untaken (heldDebit): heldDebit=0.0326 s; unverified combat reversal (paid<=offer (Q4)): paid 2.591 offer 2.532 over 0.059 | 108 |
| 1 | FA | `20261225T161934Z` | `s15-turn-wings-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 5.521 offer 5.460 over 0.061 | 5 |
| 1 | FA | `20261225T162131Z` | `s15-turn-spell-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 3.707 offer 3.567 over 0.141 | 5 |
| 1 | FA | `20261225T162320Z` | `s15-turn-spell-pilot-open` | pass | pass | - | - | 0 |
| 1 | CotW | `20261225T175931Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.230 + 2 - price 4.836 = 0.394 (allowed 0.2); unverified native outbound untaken (drift): drift=0.0350; unverified native outbound untaken (heldTime): heldTime=0.0115 s; unverified native outbound untaken (heldDebit): heldDebit=0.0115 s; unverified combat reversal (paid<=offer (Q4)): paid 2.624 offer 2.561 over 0.063 | 108 |
| 1 | CotW | `20261225T180305Z` | `s15-turn-wings-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 5.682 offer 5.657 over 0.026 | 5 |
| 1 | CotW | `20261225T180523Z` | `s15-turn-spell-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 3.441 offer 3.304 over 0.137 | 5 |
| 1 | CotW | `20261225T180734Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.809 offer 6.726 over 0.083 | 5 |
| 2 | FA | `20261225T194218Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 2.921 + 2 - price 4.545 = 0.377 (allowed 0.2); unverified native outbound untaken (drift): drift=0.1219; unverified native outbound untaken (heldTime): heldTime=0.0400 s; unverified native outbound untaken (heldDebit): heldDebit=0.0400 s; unverified combat reversal (paid<=offer (Q4)): paid 2.623 offer 2.585 over 0.038 | 108 |
| 2 | FA | `20261225T194530Z` | `s15-turn-wings-pilot-open` | pass | pass | - | - | 0 |
| 2 | FA | `20261225T194726Z` | `s15-turn-spell-open` | pass | fail | missing or stale moving climb handoff (the frozen rule) | history: released ≤ delayed, all four heights 1.724 m; replayed under the frozen rules, every skipped check passes (paid 3.460 on an offer of 3.499) | SK-S0-hand (13 keys) |
| 2 | FA | `20261225T194915Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.804 offer 6.624 over 0.180 | 5 |
| 2 | CotW | `20261225T212449Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.097 + 2 - price 4.732 = 0.366 (allowed 0.2); unverified native outbound untaken (drift): drift=0.1219; unverified native outbound untaken (heldTime): heldTime=0.0400 s; unverified native outbound untaken (heldDebit): heldDebit=0.0400 s | 108 |
| 2 | CotW | `20261225T212823Z` | `s15-turn-wings-pilot-open` | pass | pass | - | - | 0 |
| 2 | CotW | `20261225T213042Z` | `s15-turn-spell-open` | pass | fail | missing or stale moving climb handoff (the frozen rule) | history: released ≤ delayed, all four heights 1.785 m; replayed under the frozen rules, every skipped check passes (paid 3.396 on an offer of 3.440) | SK-S0-hand (13 keys) |
| 2 | CotW | `20261225T213254Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.456 offer 6.442 over 0.014 | 5 |
| 3 | FA | `20261225T230816Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.051 + 2 - price 4.644 = 0.407 (allowed 0.2); unverified native outbound untaken (drift): drift=0.1064; unverified native outbound untaken (heldTime): heldTime=0.0349 s; unverified native outbound untaken (heldDebit): heldDebit=0.0349 s; unverified combat reversal (paid<=offer (Q4)): paid 2.328 offer 2.319 over 0.009 | 108 |
| 3 | FA | `20261225T231128Z` | `s15-turn-wings-pilot-open` | pass | pass | - | - | 0 |
| 3 | FA | `20261225T231326Z` | `s15-turn-spell-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 3.413 offer 3.378 over 0.035 | 5 |
| 3 | FA | `20261225T231519Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.455 offer 6.320 over 0.135 | 5 |
| 3 | CotW | `20261226T005358Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.050 + 2 - price 4.712 = 0.338 (allowed 0.2); unverified native outbound untaken (drift): drift=0.1061; unverified native outbound untaken (heldTime): heldTime=0.0348 s; unverified native outbound untaken (heldDebit): heldDebit=0.0348 s; unverified combat reversal (paid<=offer (Q4)): paid 2.649 offer 2.578 over 0.071 | 108 |
| 3 | CotW | `20261226T005746Z` | `s15-turn-wings-pilot-open` | pass | pass | - | - | 0 |
| 3 | CotW | `20261226T010015Z` | `s15-turn-spell-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 3.740 offer 3.658 over 0.082 | 5 |
| 3 | CotW | `20261226T010234Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.787 offer 6.774 over 0.013 | 5 |

Read through to the end, the records show a failure the published verdicts never named: in all six Wings runs with the
native outbound, the `untaken` sample (after the `inTime` sample the verdict stopped on) drifted 0.04–0.12 m during the
held click and charged 0.01–0.04 s of movement while held, where the rule allows none (`drift`, `heldTime`, `heldDebit`).
Not diagnosed; the return's settlement and the first movements after the handoff are recorded from `441176f`.

Kept apart, as the review asks:
- **Q4** (the owner's decision): 16 of 24 reversals charged over the approved price on arrival (0.009–0.18 m; the gate
  allows 0.001 m); the smallest, 0.009 m, is pass 3 Flight alone `s15-turn-wings-open` (`20261225T230816Z`). The existing
  ceiling is unchanged. *Corrected in round 3:* this said 15.
- **The native `inTime` price gap**: in all six Wings samples the return's quote is 0.34–0.41 m lower than the measured
  walk plus the climb's 2 m (walk + 2 − quote = +0.338 to +0.407 m); the charge equals the quote. *Corrected in round 3:*
  this said "higher". The diagnosis is after round 3, below.

## Diagnoses recovered from the records (second freeze review)

- **Launch failures (R2-F9).** All 14 were on Flight alone, none on CotW. Each stopped at the same stage: the copy's
  `steam_api64.dll` did not load ("The specified module could not be found"), Steamworks threw in `SteamManager.Awake`,
  and the game exited with code 0 before the mod loader reached the harness; a retry a minute later on the same copy
  loaded it. Why Flight alone fails this way more often is not found. The lab's guard and copy were not changed.
- **The lost Ctrl climb (R2-F9), `20261225T225405Z`.** At the Ctrl press Flight's mouse gates went to `needNeutral` and
  `waitForIntent` with no aim for 31 frames; on release, the click started a new level aim. In the two passing runs
  compared (`20261225T234731Z`, `160220Z`) the gates stayed open and the target rose frame by frame (1.50, 1.58, 1.74 m...).
  `needNeutral` is set when the destination input recovers while a gesture is held. One trigger fits the class seen before
  (R36): the party AI's own command on an idle flyer in real-time combat, which recovered the input. From `2dc7c88e` it no
  longer does, and the recovery's reason is recorded (`LastRecovery`); block `s17-r2a` reads it.
- **Settling (R2-F7).** From the pointer stopping to the first allowed return preview: 4–9 frames, 0.14–0.30 s, in all 42
  reversal samples of the three passes (Ctrl reversals 4–6 frames; native samples 7–9). A click on an unresolved search was
  not exercised by these passes; the `pending` sample (from `2dc7c88e`) does it.
- **R44's cost (R2-F3).** The turn-based sill (pilot off), all six runs: 31–32 quotes while the preview rested, 26.7–31.5
  ms in all (about 0.9 ms a quote), the routed sweep 69–84 stations of which 45–60 beside the step; no recheck refusal, no
  native passage descent or landing, 0.077–0.080 m under the limit. The exploration sill's preview takes no route sweep (1
  station, about 1 ms for 28 quotes): its timing does not measure a routed quote. After R44 (block `s17-h6`, `3e2cf85`, the exploration sill
  on CotW, `20261225T090451Z`): 102 cap samples on the 5.21 m route, 75 of them beside the step. *Corrected in round 4:* round 3 withdrew
  the "before" count of 171; it is supported after all. The 16 runs before R44 on the same 5.21 m course (`s17-l` on
  `5a0f45c`, `s17-m` on `b86581c`, the frozen candidate `4ec97f8` in all three of its passes, and `s17-h5` on `478c7f1`) keep
  the course's full cap list, which counts the way the harness counts it to 171 cap samples (172 in one run), 144 beside the
  step; after R44, 31 runs on that course read 96-103, 69-75 beside the step. The pictured route's 332 and 87 stay withdrawn
  (no record). No quote count, quote timing, sweep-station count or recheck counter exists from before R44 on any route
  (those fields arrived with R44), so only cap samples and outcome compare. In all 31 exploration-sill runs after R44 the
  recheck refusals, native descents and native landings rose by 0 over the order (one order, arrived 0.01-0.05 m from the
  point at 1.10 m); the preview's sweep counter read 1 station in every run, which is the last sweep of any kind, not this
  route's, so it measures nothing here. The original refusal's site (pass 1 of `4ec97f8`) cannot be
  recovered from its record; no refusal has recurred in any sill run since.

## After the second review: block `s17-r2a` (`2dc7c88e`)

Newer evidence, labelled as such: it changes no status above, and the frozen candidate stays `f5477ae`. `2dc7c88e` carries
the corrections for Pro's second freeze review (`441176f`) and Codex round 2 (R2-F1 to F10). One run per stack of every
affected scenario; a launch failure was retried (rule 6) and is listed.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-placement-open` | pass · `20261226T045308Z` | pass · `20261226T055317Z` |
| `s16-indoor` | pass · `20261226T045426Z` | fail · `20261226T055446Z` (not shown: indoor arch turn) |
| `s16-indoor-spell` | fail · `20261226T045622Z` (not shown: indoor arch turn) | fail · `20261226T055713Z` (failed: indoor arch turn) |
| `s16-passage-turn` | launch failed<br>pass · `20261226T045845Z` | pass · `20261226T055940Z` |
| `s16-passage-turn-off` | pass · `20261226T050124Z` | pass · `20261226T060241Z` |
| `s17-lifecycle` | launch failed<br>fail · `20261226T050429Z` (not shown: lifecycle fallen wing hit, lifecycle unconscious in combat) | fail · `20261226T060545Z` (not shown: lifecycle fallen wing hit, lifecycle unconscious in combat) |
| `s17-attack-repeat-open` | pass · `20261226T050709Z` | pass · `20261226T060845Z` |
| `s16-attack-cells-open` | fail · `20261226T051921Z` (failed: attack moving; not shown: attack spent) | fail · `20261226T062141Z` (failed: attack moving; not shown: attack spent) |
| `s16-gather` | launch failed<br>fail · `20261226T052320Z` (not shown: gather cancelled, gather carried) | fail · `20261226T062541Z` (not shown: gather cancelled, gather carried) |
| `s16-gather-open` | fail · `20261226T052448Z` (not shown: gather cancelled, gather carried) | fail · `20261226T062730Z` (not shown: gather cancelled, gather carried) |
| `s16-orders-open` | fail · `20261226T052706Z` (failed: orders lockout) | fail · `20261226T063008Z` (failed: orders lockout) |
| `s15-turn-wings-open` | fail · `20261226T052912Z` (failed: direct reversal, low landing) | fail · `20261226T063234Z` (failed: low landing; not shown: direct reversal) |
| `s15-turn-spell-open` | fail · `20261226T053244Z` (verdict: Sprint 15 evidence: unverified combat reversal) | fail · `20261226T063633Z` (verdict: Sprint 15 evidence: unverified combat reversal) |
| `s15-turn-wings-pilot-open` | pass · `20261226T053432Z` | pass · `20261226T063843Z` |
| `s15-turn-spell-pilot-open` | launch failed<br>pass · `20261226T053649Z` | pass · `20261226T064101Z` |
| `s16-realtime-spell-open` | pass · `20261226T053841Z` | pass · `20261226T064313Z` |
| `s16-realtime-open` | launch failed<br>pass · `20261226T054132Z` | pass · `20261226T064611Z` |
| `r01-floor-guard` | pass · `20261226T054354Z` | fail · `20261226T064855Z` (failed: floor) |
| `r01-floor-pairs` | pass · `20261226T054553Z` | pass · `20261226T065117Z` |
| `s16-teleport-open` | pass · `20261226T054752Z` | fail · `20261226T065337Z` (failed: teleport shift) |
| `s17-pad-passage` | launch failed<br>launch failed<br>pass · `20261226T055028Z` | pass · `20261226T065557Z` |
| `s17-disable-open` | pass · `20261226T055143Z` | pass · `20261226T065733Z` |

What it shows:

- **R2-F1, placement.** A thin surface on the placement mask 2.9 m over open ground. An order at 1 m under it, where the
  body clears it but the game's movement ray would land on it, is refused ("the game would place this flyer on a
  different floor. Fly lower"); the same order at 0.5 m flies straight and arrives. Both stacks.
- **R2-F2 and Pro 3, the pilot-on sill.** The flyer reached the offered indoor limit (1.18 m) out of combat with the
  pilot on, and the level order beside the step was one order that arrived, with no recheck refusal and no native passage
  descent, on both stacks. Pilot off the same. The held second click (R2-F10: a held landing, the game's Stop short of the
  point, a distinct second move) passes in all four runs.
- **R2-F4, R2-F5 and Pro 2, the attack comparison.** Every compared direction has the enemy under the game's pointer, a
  pressed and released click, the Flight state checked, and Acid Splash at that enemy counted. The flyer casts wherever the
  game's walker casts, with a player's click, at 0.5 m (four repeats) and at 3 m (the 3 m control, now set up lawfully out
  of combat). In direction 0 nobody casts: not the walker (the enemy 2.64 m above it), not the flyer at 0.5 m, not the
  flyer at 3 m (level with it). The cause there is not established: the 3 m flyer casts in the other four directions at
  larger 3D distances. The lab's handler click (`walker, Flight disabled, lab click`) cast in none of the five directions,
  even for the walker, so the earlier attack readings taken with that click measured the input, not the game. Flight alone,
  `20261226T050709Z`. The CotW run (`20261226T060845Z`) has the same distances, rises and casts to 0.01 m, but its flyer
  at 3 m was charged 12.00 m of movement in each direction it cast (5.90–6.33 m here). Not explained; it is noted for the
  next block:

| Run | Who | Direction | Start | Approach radius | End flat | End 3D | Rise | Command | Move spent | Casts | Stored path at start |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 20261226T050709Z | walker, Flight disabled, player's click | 0 | 16.00 | 10.144 | 10.14 | 10.48 | 2.64 | UnitUseAbility never started, finished S | 6.04 | 0 | - |
| 20261226T050709Z | walker, Flight disabled, player's click | 1 | 16.00 | 10.144 | 10.14 | 10.15 | 0.19 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-4.82, 0.62, 1 |
| 20261226T050709Z | walker, Flight disabled, player's click | 2 | 16.00 | 10.144 | 10.14 | 10.14 | -0.00 | UnitUseAbility started, finished Success | 5.93 | 1 | 2 points, ends (-10.75, 0.69,  |
| 20261226T050709Z | walker, Flight disabled, player's click | 3 | 16.00 | 10.144 | 10.14 | 10.14 | 0.06 | UnitUseAbility started, finished Success | 6.59 | 1 | 2 points, ends (-14.92, 0.83,  |
| 20261226T050709Z | walker, Flight disabled, player's click | 4 | 16.00 | 10.144 | 10.14 | 10.16 | -0.57 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-6.51, 0.50, - |
| 20261226T050709Z | flyer 0.5 m, player's click | 0 | 16.00 | 10.144 | 10.14 | 10.37 | 2.14 | UnitUseAbility never started, finished S | 6.05 | 0 | - |
| 20261226T050709Z | flyer 0.5 m, player's click | 1 | 16.00 | 10.144 | 10.14 | 10.15 | -0.31 | UnitUseAbility started, finished Success | 6.02 | 1 | 2 points, ends (-4.82, 1.12, 1 |
| 20261226T050709Z | flyer 0.5 m, player's click | 2 | 16.00 | 10.144 | 10.14 | 10.15 | -0.50 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-10.75, 1.19,  |
| 20261226T050709Z | flyer 0.5 m, player's click | 3 | 16.00 | 10.144 | 10.14 | 10.15 | -0.44 | UnitUseAbility started, finished Success | 5.93 | 1 | 2 points, ends (-14.92, 1.33,  |
| 20261226T050709Z | flyer 0.5 m, player's click | 4 | 16.00 | 10.144 | 10.14 | 10.20 | -1.07 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-6.51, 1.00, - |
| 20261226T050709Z | flyer 3 m, player's click | 0 | 16.00 | 10.144 | 10.14 | 10.15 | -0.36 | UnitUseAbility never started, finished S | 6.05 | 0 | - |
| 20261226T050709Z | flyer 3 m, player's click | 1 | 16.00 | 10.144 | 10.14 | 10.53 | -2.81 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-4.82, 3.62, 1 |
| 20261226T050709Z | flyer 3 m, player's click | 2 | 16.00 | 10.144 | 10.14 | 10.57 | -3.00 | UnitUseAbility started, finished Success | 6.33 | 1 | 2 points, ends (-10.75, 3.69,  |
| 20261226T050709Z | flyer 3 m, player's click | 3 | 16.00 | 10.144 | 10.14 | 10.56 | -2.94 | UnitUseAbility started, finished Success | 6.00 | 1 | 2 points, ends (-14.92, 3.83,  |
| 20261226T050709Z | flyer 3 m, player's click | 4 | 16.00 | 10.144 | 10.14 | 10.76 | -3.57 | UnitUseAbility started, finished Success | 5.90 | 1 | 2 points, ends (-6.51, 3.50, - |

- **Pro 1 and R2-F7, the pending click.** Flight alone: the click on the searching cue (0.025 s after the allowed offer) was
  taken as an order. Its route search was then taken over on the agent five times in five frames by the game's turn-based
  action prediction, which ran on twelve frames in a row (3981–3992). The order ended as "the character is still working
  out a move of its own; try again in a moment": a lost confirmation. From `97396fc` a confirmed click's search is asked
  again for as long as an untaken request is repeated (30 frames). CotW: not shown (no searching frame came within 0.4 s
  of an allowed offer).
- **A regression this block found.** In the Wings turn scenario the takeoff for the low landing was refused ("there is not
  enough clearance for the flyer at 0.000 m") on both stacks; it passed in every run before. The refusal comes from the
  body's capsule check, which `2dc7c88e` did not change; the `pending` sample added before it changes where the flyer
  lands. From `97396fc` the refusal names the collider the capsule met, and the cell records where it stood.
- **Q4, read under the rule as it stood.** The spell reversal was charged 0.188 m (FA) and 0.010 m (CotW) over its quote.
  Under the owner's decision (b) the allowance is the existing stopping rule, 0.05 s of travel at the order's speed: 0.30 m
  at the spell's 60 ft (6.10 m/s) and 0.15 m on Wings at 30 ft, so both pass. From `97396fc` each charge records its
  allowance.
- **The arch turn.** Flight alone with Wings: passes. Two runs not shown: the turn had passed to Baron by the click.
  CotW with the spell: the order was quoted, committed, and dropped about 1 m along ("the flight was stopped before the
  course was finished (higher airspace is unverified indoors...)"), as in every spell run that reached the click since
  `f5477ae`. A diagnosis from the records points at the en-route recheck, which crosses the room's band from the height
  written a tick behind the plan; it is not confirmed. From `97396fc` the recheck's own refusal and every frame's height
  are recorded.
- **Lifecycle.** The knock-out in combat is not shown on either stack: the character was in combat a second after the
  fight began and out of it at the hit, because the world start had moved her away from the passive enemy. From `97396fc`
  the enemy is brought beside the start and the fight renewed before the course. The fallen wing hit (combat never joined)
  has used its attempts: blocked.
- **The attack cells.** `attack moving` failed again: the game entered a cutscene mode at frame 2150, during the approach,
  and interrupted every command (blocked by the two-attempt rule). `attack spent` is not shown: the order meant to spend
  the movement was refused for clearance and moved nothing, and the enemy was hidden from the camera by the terrain. From
  `97396fc` the spend tries four bearings and the enemy is placed where the pointer sees it.
- **Gather.** Not shown on every run: the pointer found no exit (off screen on the tavern route; the ground under it in
  the open). An area exit is a map object, clicked through the game's map object handler. From `97396fc` the camera is
  brought over the exit and the exit's own map object is searched.
- **The Ctrl climb (R2-F9).** Not lost in any of the four real-time runs. No party AI command met the preview (0), so the
  hypothesis is neither confirmed nor ruled out.
- **Also.** The orders lockout failed as in every pass (blocked). The floor guard (CotW, once: a native move told "not
  enough clearance") and the teleport shift (CotW, once; three of six at `f5477ae`) failed on one stack. Six launch failures,
  all on Flight alone, at the same stage as before.

## Block `s17-r2b` (`97396fc`)

Newer evidence again: the owner's decisions R29 (b) and Q4 (b), the pending click's longer ask-again, and the setups `s17-r2a`
found wrong. One run per stack; launch failures retried.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-walker-stop-open` | fail · `20261226T072733Z` (failed: flight source, walker stop setup; not shown: walker stop) | fail · `20261226T080620Z` (failed: flight source, walker stop setup; not shown: walker stop) |
| `s15-turn-wings-open` | fail · `20261226T073044Z` (verdict: Sprint 15 evidence: native outbound inTime missing landed) | fail · `20261226T080952Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |
| `s15-turn-spell-open` | fail · `20261226T073352Z` (verdict: Sprint 15 evidence: missing or stale moving climb handoff) | fail · `20261226T081333Z` (verdict: Sprint 15 evidence: missing or stale moving climb handoff) |
| `s15-turn-wings-pilot-open` | pass · `20261226T073551Z` | pass · `20261226T081546Z` |
| `s15-turn-spell-pilot-open` | pass · `20261226T073801Z` | pass · `20261226T081815Z` |
| `s16-attack-cells-open` | fail · `20261226T074001Z` (failed: attack moving, attack weapon; not shown: attack spent) | fail · `20261226T082036Z` (failed: attack moving, attack weapon; not shown: attack spent) |
| `s16-gather` | launch failed<br>launch failed<br>fail · `20261226T074439Z` (not shown: gather cancelled, gather carried) | fail · `20261226T082455Z` (not shown: gather cancelled, gather carried) |
| `s16-gather-open` | fail · `20261226T074614Z` (failed: gather ordinary; not shown: gather cancelled, gather carried) | fail · `20261226T082650Z` (not shown: gather cancelled, gather carried) |
| `s17-lifecycle` | fail · `20261226T074839Z` (not shown: lifecycle fallen wing hit, lifecycle unconscious in combat) | fail · `20261226T082935Z` (not shown: lifecycle fallen wing hit, lifecycle unconscious in combat) |
| `s16-indoor` | launch failed<br>fail · `20261226T075206Z` (failed: indoor arch turn) | fail · `20261226T083303Z` (not shown: indoor arch turn) |
| `s16-indoor-spell` | fail · `20261226T075416Z` (failed: indoor arch turn) | fail · `20261226T083540Z` (not shown: indoor arch turn) |
| `r01-floor-guard` | pass · `20261226T075627Z` | pass · `20261226T083830Z` |
| `s17-placement-open` | launch failed<br>pass · `20261226T075902Z` | pass · `20261226T084104Z` |
| `s16-passage-turn` | fail · `20261226T080016Z` (failed: passage setup) | fail · `20261226T084239Z` (failed: passage setup) |
| `s16-realtime-open` | pass · `20261226T080342Z` | pass · `20261226T084627Z` |

What it shows:

- **Q4 under the owner's rule.** Every reversal's charge is within its recorded allowance (0.05 s of travel at the order's
  speed: 0.15 m on Wings, 0.30 m on the spell): the spell with the pilot on 0.126 m (FA) and 0.163 m (CotW) over its quote,
  without it 0.181 m (FA). Both pilot-on scenarios pass the lab's verdict on both stacks.
- **What Q4 hid.** With the reversal no longer failing first, the spell with the pilot off fails the next rule on both
  stacks: the moving climb's handoff. The height when the redirect is shown, when it is delayed, when the old order is
  released and at the handoff are one value (1.87 m FA, 1.88 m CotW), where the rule needs the climb to go on while the
  redirect is held. The retained records of every pilot-off spell run of the three passes and of `s17-r2a` read the same;
  pass 2 named it, the others stopped on Q4 first ("rules after the first, never reached" in the table above). Wings with
  the pilot off reads the same (1.45 m). Diagnosed from the code and the traces: with the pilot off the redirect is priced
  by a first click, and terms that click returned hold the running climb until the confirmation settles (`RouteWindow.Offer`,
  "only a deliberate order which returned reviewable terms can hold an order", added in `84b88e17` six hours after the
  rule); with the pilot on the terms come from a still preview, which never holds. The rule was stale for the pilot off.
  From the commit after `80a3eb79` it requires the four heights equal (within 1 mm) with the pilot off, and rising as
  before with it on; its self-test covers both.
- **The Wings reversal samples.** The `inTime` return is still priced 0.53–0.54 m under walk + 2 (0.34–0.41 m at the
  freeze). Its landing, accepted at 1.5 m, was not grounded one second later (FA; on CotW the `late` sample's), and the
  scenario stops its samples at a flyer still up, so `untaken` and `pending` were not reached: the pending click (Pro 1)
  has no reading at `97396fc`. From `80a3eb79` the landing is waited for up to 4 s. The low landing passed on both stacks:
  `s17-r2a`'s clearance refusal did not recur, and the new collider record had nothing to name.
- **The walker's stop (Q4).** Not shown: no turn of the walker's came on either stack, and the run also failed its flight
  source check, which needs a takeoff the cell never makes. From `80a3eb79` the cell has no source watch, the surprise
  window is waited out before the enemy appears, and the combat and every turn are recorded.
- **The arch turn, now recorded.** Flight alone, Wings and spell: the quoted order was committed and dropped 0.2 m before
  the room's unverified band, its recheck refusing the leg "at 1.252 m" (Wings) and "at 1.465 m" (spell) against a cap of
  1.18 m there. The flyer reached the band above the cap: its height trails the planned descent by an estimated 0.1 m (Wings) and
  0.2 m (spell) of travel, and the planner's lead (0.25 m, one sample step and a little) does not cover it. From `80a3eb79`
  the lead adds 0.05 s of travel at the flyer's speed, with a unit test. CotW: not shown, as in `s17-r2a`: the turn passed
  during the climb, and at the click the flyer was not selected on its turn.
- **The passage scenario's setup.** Both stacks held in a surprise round at 0 with no current unit (R48): the enemy, 2 m
  away, began the fight on sight during the wait for the surprise window, while the window was still open. From
  `80a3eb79` the window is waited out before the enemy appears. `s17-r2a` passed the same setup on both stacks.
- **The attack cells.** `attack weapon` failed on both stacks for the first time: the game's cutscene mode started during
  the approach (frame 2608) and interrupted the attack, as it interrupted `attack moving` in `s17-r2a` and again here (frames
  1905 and 1892, about 24 frames after the click, on both stacks). Not explained; it shifted with the cells' timing.
  `attack spent` is not shown: Flight refused every order meant to spend the movement ("not enough movement left: 90 ft
  needed, 40 ft left"), because a flyer's order beyond its reach is refused. From `80a3eb79` the flyer is sent just short of
  its reach.
- **Blocked by the two-attempt rule** (no third attempt): gather's exit click (the pointer met a stair and the ground before
  the exit on both stacks, with the camera over the exit); the knock-out in combat (now in combat at the hit, alive at −2 hit
  points, but the fight ended within the 1.5 s the cell waits, so "in combat" read after it was false, and the walk's step at
  the knock-out was not recorded); the fallen wing hit (no fight joined); `attack moving` (the cutscene).
- **Also.** `gather ordinary` failed on Flight alone: the second flyer was not up (heights 1.5 m and none). The floor guard,
  placement, real-time and both pilot-on reversal scenarios pass on both stacks. Four launch failures on Flight alone.

## Block `s17-r2c` (`80a3eb79`)

The setups `s17-r2b` found wrong and the arch's lead. One run per stack, no launch failures. The lab's verdicts were
taken under the rules of `80a3eb79`, before the moving climb's handoff rule was corrected; the spell's are re-read below.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | pass · `20261226T090845Z` | pass · `20261226T093723Z` |
| `s16-indoor-spell` | pass · `20261226T091052Z` | pass · `20261226T093959Z` |
| `s16-passage-turn` | pass · `20261226T091312Z` | pass · `20261226T094234Z` |
| `s16-passage-turn-off` | pass · `20261226T091606Z` | pass · `20261226T094544Z` |
| `s17-pad-passage` | pass · `20261226T091855Z` | pass · `20261226T094859Z` |
| `s17-walker-stop-open` | fail · `20261226T092020Z` (failed: walker stop setup; not shown: walker stop) | fail · `20261226T095045Z` (failed: walker stop setup; not shown: walker stop) |
| `s15-turn-wings-open` | fail · `20261226T092332Z` (failed: direct reversal) | fail · `20261226T095416Z` (not shown: direct reversal) |
| `s15-turn-spell-open` | fail · `20261226T092737Z` (verdict: Sprint 15 evidence: missing or stale moving climb handoff) | fail · `20261226T095836Z` (verdict: Sprint 15 evidence: missing or stale moving climb handoff) |
| `s16-attack-cells-open` | fail · `20261226T092941Z` (failed: attack moving, attack weapon; not shown: attack spent) | fail · `20261226T100057Z` (failed: attack moving, attack weapon; not shown: attack five-foot step, attack spent) |
| `s16-attack-indoor` | pass · `20261226T093420Z` | pass · `20261226T100554Z` |
| `s16-attack-indoor-spell` | pass · `20261226T093549Z` | pass · `20261226T100745Z` |

What it shows:

- **The arch turn.** Passes on both stacks, Wings and spell (`s16-indoor`, `s16-indoor-spell`): the flyer selected alone
  on its own turn at the click, and no recheck refused the leg. The first reading with Call of the Wild (not shown in
  `s17-r2a` or `s17-r2b`).
- **The passage scenario.** The setup passes on both stacks, and with it `s16-passage-turn`, `s16-passage-turn-off` and
  `s17-pad-passage`.
- **The spell with the pilot off.** The four handoff heights are again one value. The harness passes; the lab's verdict
  fails only the stale rule. Re-read offline under the corrected rule (read-only, from the retained records), the four
  pilot-off spell runs of `s17-r2b` and `s17-r2c` (`20261226T073352Z`, `20261226T081333Z`, `20261226T092737Z`,
  `20261226T095836Z`) have no problem.
- **The Wings `inTime` sample, diagnosed.** 0.53 m (FA) and 0.42 m (CotW) under walk + 2. The quote is the flat distance
  from the turning point home plus the 2 m price of the 1 m climb (2.995 + 2 = 4.995 m FA, 3.047 + 2 = 5.047 m CotW), and
  the charge equals the quote. The walked time counts what the quote does not: the old order's stopping overrun, 0.122 m
  out and the same back, and the slant of the climb (a path of 3.42 m against 3.24 m flat, FA). The lab's rule that the
  quote is walk + 2 within 0.2 m (`91fb540a`) does not hold for a return that starts with an overrun and climbs while it
  walks; the flyer is charged its quote, not more. The rule is not changed here, so the scenario still fails it.
- **The pending click (Pro 1, R2-F7).** Flight alone: the return was clicked on a frame drawing the searching cue, 0.035 s
  after the last allowed offer (the offer allowed 7 frames, 0.30 s, after the pointer stopped). The outbound had already
  ended (no owner at the press), so the click was not held for the search (held counter +0): the hold is only for the
  moving owner the offer was drawn for. The click started the order's search at once; the route came back at 6.20 m,
  the terms read 8.03 m at the press and 8.20 m after the search, were shown again, and the confirmation carried the
  return out: one order, 8.196 m charged on an 8.196 m quote, at the destination. The harness reads it as failed: its
  check expects a hold for an owner still moving. With Call of the Wild no searching cue came within 0.4 s of an allowed
  offer in 1.5 s (allowed after 7 frames, 0.30 s): not shown. A held click for a live owner has no native reading; the
  hold's predicate is covered offline (`MovingPreviewTests`).
- **The walker's stop (Q4).** Not shown, second attempt: the enemy appeared after the surprise window, but no fight began
  in 44 s of watching (out of combat, round 0, no current unit, no enemy in combat by the controller). Blocked by the
  two-attempt rule. `CONTROLS.md` no longer says the game charges a walker's stop the same way.
- **The attack cells.** `attack five-foot step` passes on Flight alone (the game's step, 0.57 m at 0.5 m up, then a
  player's click on the enemy under the game's pointer: one cast, no movement); with Call of the Wild not shown, the step
  not taken (0.33 m recorded); one attempt left. `attack spent`, second attempt: every spending order stopped at the
  explicit preview's first click ("Check the movement cost and click again to fly.") and none was confirmed, so 12.1 m
  stayed; blocked. `attack weapon`, second attempt: the cutscene mode again on both stacks (frames 2614 and 2646);
  blocked. `attack moving` (blocked) read the same.
- **The indoor attack pointer.** `s16-attack-indoor` and `s16-attack-indoor-spell` pass on both stacks with the enemy
  clicked through the player's pointer.

## After the third review: records re-read, cells corrected (round 3)

Codex's third review (round 3) verified R2-F1 and R2-F2 and asked for more on the rest. Corrections are in `ae5e5f6`,
`1a7cf7a` and `f600a1b`; the in-place corrections above are marked "corrected in round 3". The retained records were re-read
offline, read-only; every figure below names its runs. A targeted block on `f600a1b` is reported after this section.

### The `inTime` return's ledger (R3-F6)

The order's money closes exactly on every run: the balance before the return less the balance after equals the charge, and
the charge equals the quote. The settlement's walked figure is the harness's walk; Flight charges the base less the walk, so
whatever the walk runs over the flat route comes out of the climb's 2 m extra. The gap G = walk + 2 − quote is a split of the
same price between the game's walk and Flight's extra, not an overcharge.

| | Flight alone `20261226T092332Z` | Call of the Wild `20261226T095416Z` |
|---|---|---|
| balance at approval / quote / charge | 14.7934 / 4.9946 / 4.9946 | 14.7408 / 5.0472 / 5.0472 |
| confirm's route asked, answered; Flight's new move run (not the outbound), legs 1 | frames 2569, 2571; 2572 | 2456, 2458; 2459 |
| first moving sample | frame 2573: 0.122 m away from home, 0.235 m debited | 2460: 0.122 m away, 0.224 m |
| settlement: walked / route / base / Flight's share | 3.5219 / 2.9946 / 4.9946 / 1.4728 | 3.4673 / 3.0472 / 5.0472 / 1.5799 |
| balance after; residual | 9.7987; 0 (reconciled) | 9.6936; 0 (reconciled) |
| G | 0.5273 | 0.4201 |
| cost of the reversal in the first four frames after the handoff (debit less net progress home) | 0.444 (0.244 out and back + 0.200) | 0.434 (0.244 + 0.190) |
| G not accounted for by those frames | +0.083 m | −0.014 m (within the trace's rounding) |

- *Corrected:* the climb's slant is not walked. In the steady climb the debit is the flat distance plus twice the rise to
  within 0.003 m in all six runs (`2dc7c88`, `97396fc`, `80a3eb7`), so the "slanted climb" in the diagnosis after `s17-r2c`
  was wrong; the 0.424 it gave was a partial sum that happened to fit.
- The gap is the cost of reversing a moving native walk: 0.43–0.44 m debited in the four frames after the handoff for under
  0.03 m of progress home. Returns that do not reverse a native walk (the `pending` return from a standstill, the reversal
  with Flight's own leg) go straight home and over-walk by at most 0.03 m.
- Not established: the outward step is exactly 0.12192 m (0.040 s at 3.048 m/s) on every `inTime` sample over three commits;
  whether it is the paused outbound's queued movement tick or the new move stepping on the old heading is not shown. The
  ~0.20 m beyond the sampled out-and-back (time charged while turning, or an outward excursion the two-frame sampling missed)
  and Flight alone's 0.083 m residual are not located. On `2dc7c88` G is smaller (0.39 and 0.36 m) with shorter frames
  (0.026 s against 0.038 s), which fits a cost per frame; a hypothesis.
- `untaken` and `late`: `drift`, `heldTime` and `heldDebit` cover the time from the request's approval to the moment the
  confirmation's delayed answer is delivered. `late` reads 0, 0, 0 in every sample: the redirect's hold held. `untaken` reads
  0.11 m and 0.037 s (drift = heldTime × 3.048 to 1e-6, debit = time) in all seven samples that have it, back to `f5477ae`
  (0.099, 0.035 and 0.106 m there): the harness samples `untaken` one frame later than `late` (its answer is delivered after a
  poll), on the frame where the product's time-out has ended the click and the outbound resumes, which the expired rule itself
  requires (`resumeCommand`, `resumed ≥ 0.05`). The resumed command is the outbound (legs 0) and the debit is its walk. The
  lab's zero tolerance on `drift` meets the resumption it requires: a sampling boundary of the cell, not a charge while held.
  The rule and the cell are unchanged here; never reached before because `inTime` failed first. The order inside that frame
  (expiry, then the game's movement, then the sample) follows Unity's update order and is not recorded.
- Hidden behind `inTime` on Call of the Wild (`80a3eb7`): its `late` sample was clicked before the return's preview allowed
  an order (`shown` false, the preview not allowed after 0.25 s).

### Readings reclassified by the corrected cells (R2-F8, R2-F10)

The branch each credited reading took, from its record:

- **The arch turn**, every pass since it was recorded (`s17-r2a` `20261226T045426Z`; `s17-r2c` `20261226T090845Z`,
  `091052Z`, `093723Z`, `093959Z`): the flyer was selected by the lab's own selection call, and the order was a pointer press
  on the ground (`ClickGroundHandler`, no off-screen fallback, no second click), with the flyer alone selected on her turn
  when it was read. The selection was not the player's, so none of the five is a player's reading: they are not shown under
  the corrected cell. From `1a7cf7a` the lab never selects her: on her own turn the game selects the acting unit, which the
  cell waits for, then a pointer click; the selection and the turn are read as the button goes down. In the four runs where
  the lab's call failed, the pointer selection never left her alone selected (not shown then too).
- **The orders lockout** (`s17-r2a` `20261226T052706Z`, `063008Z`, its two attempts): the flyer was selected through the
  pointer, alone, and failed ("taken" committed 1 and rolled 0; committed 0, replaced). Every ground click in the cell is the
  lab's direct click: a control of Flight's rule, not a player's reading. The cell now says so and needs the pointer selection.
  Blocked.
- **The held second click** (`s17-r2a` `045845Z`, `055940Z`; `s17-r2c` `091312Z`, `094234Z`): one landing hold began, and
  the Stop came 0.1 s after the counter rose; whether the hold was still live at the Stop, and which move it held, were not
  recorded. After the Stop she was down, 8.28 m from the point (no progress before it), the first move interrupted; the
  second click's move was another and walked to 0.56–0.60 m. Not shown under the corrected cell. From `1a7cf7a` Flight names
  the moves it holds for a passage (`HeldPassagesNow`), the first move is identified at the click, the hold is read live in
  the Stop's frame, and the second move's own progress is required.
- **The knock-out in combat** (`s17-r2a` `050429Z`, `060545Z`; `s17-r2b` `074839Z`, `082935Z`): two hits each (334 then 84
  taken, 416 to −2), alive and unconscious; the second hit is the decisive one. Combat and the course stage were read before
  the first hit, not at the decisive one. From `1a7cf7a` each hit records its frame, combat and stage, and the verdict reads
  them at the decisive hit. Blocked after two attempts: not run again.

### The attack records in full (R2-F4, R2-F5, R2-F6)

The repeat records (`20261226T050709Z` Flight alone, `20261226T060845Z` Call of the Wild), every row, stored paths as kept
(point count, last point, its flat distance to the enemy; intermediate points were not recorded). The forced path is empty in
every snapshot, the stored path at the release equals the one at the click and at the cast's start in every player click, and
no stale path was cleared:

| stack | set | dir | n | FA on | h | std before | stored path at release (click) | stored path at start (cast) | forced | stale | start | apR | moved | endFlat | end3d | rise | spentMove | std after | casts / intended | commandEnd |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| FA | walker FD, player | 0 | 1 | F | - | - | 3 pts, ends (-16.55, 0.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.48 | 2.64 | 6.04 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | walker FD, player | 1 | 1 | F | - | - | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | 0.19 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | walker FD, player | 2 | 1 | F | - | - | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | -0.00 | 5.93 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | walker FD, player | 3 | 1 | F | - | - | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | 0.06 | 6.59 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | walker FD, player | 4 | 1 | F | - | - | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.16 | -0.57 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | flyer 0.5 m, player | 0 | 4 | T | 0.5 | T | 3 pts, ends (-16.55, 1.32, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.37 | 2.14 | 6.05/6.05/6.06/6.05 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | flyer 0.5 m, player | 1 | 4 | T | 0.5 | T | 2 pts, ends (-4.82, 1.12, 1.75), 10.14 m | 2 pts, ends (-4.82, 1.12, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.31 | 6.02/5.90/5.90/5.92 | F | 4 / 4 | UnitUseAbility started, finished Success |
| FA | flyer 0.5 m, player | 2 | 4 | T | 0.5 | T | 2 pts, ends (-10.75, 1.19, -4.25), 10.14 m | 2 pts, ends (-10.75, 1.19, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.50 | 5.90/5.90/6.42/5.90 | F | 4 / 4 | UnitUseAbility started, finished Success |
| FA | flyer 0.5 m, player | 3 | 4 | T | 0.5 | T | 2 pts, ends (-14.92, 1.33, -2.43), 10.14 m | 2 pts, ends (-14.92, 1.33, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.44 | 5.93/5.93/6.47/5.96 | F | 4 / 4 | UnitUseAbility started, finished Success |
| FA | flyer 0.5 m, player | 4 | 4 | T | 0.5 | T | 2 pts, ends (-6.51, 1.00, -2.50), 10.14 m | 2 pts, ends (-6.51, 1.00, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.20 | -1.07 | 5.90/5.90/5.90/6.19 | F | 4 / 4 | UnitUseAbility started, finished Success |
| FA | flyer 3 m, player | 0 | 1 | T | 3.0 | - | 3 pts, ends (-16.55, 3.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.15 | -0.36 | 6.05 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | flyer 3 m, player | 1 | 1 | T | 3.0 | - | 2 pts, ends (-4.82, 3.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 3.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.53 | -2.81 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | flyer 3 m, player | 2 | 1 | T | 3.0 | - | 2 pts, ends (-10.75, 3.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 3.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.57 | -3.00 | 6.33 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | flyer 3 m, player | 3 | 1 | T | 3.0 | - | 2 pts, ends (-14.92, 3.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 3.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.56 | -2.94 | 6.00 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | flyer 3 m, player | 4 | 1 | T | 3.0 | - | 2 pts, ends (-6.51, 3.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 3.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.76 | -3.57 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | grounded, Flight on, player | 0 | 1 | T | - | - | 3 pts, ends (-16.55, 0.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.48 | 2.64 | 6.06 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | grounded, Flight on, player | 1 | 1 | T | - | - | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | 0.19 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | grounded, Flight on, player | 2 | 1 | T | - | - | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | -0.00 | 6.32 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | grounded, Flight on, player | 3 | 1 | T | - | - | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | 0.06 | 6.20 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | grounded, Flight on, player | 4 | 1 | T | - | - | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.16 | -0.57 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| FA | walker FD, lab click | 0 | 1 | F | - | - | 2 pts, ends (0.20, 0.97, -1.52), 27.06 m | no start | - | 0 | 16.00 | 10.144 | 11.32 | 27.06 | 27.21 | 2.86 | 11.32 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | walker FD, lab click | 1 | 1 | F | - | - | 2 pts, ends (6.89, 0.73, -0.50), 2.63 m | no start | - | 0 | 16.00 | 10.144 | 5.99 | 10.08 | 10.09 | 0.22 | 5.99 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | walker FD, lab click | 2 | 1 | F | - | - | 2 pts, ends (1.95, 1.00, 1.95), 20.65 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 20.26 | 20.26 | -0.01 | 12.00 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | walker FD, lab click | 3 | 1 | F | - | - | 2 pts, ends (8.03, 1.00, 2.89), 32.55 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 26.26 | 26.26 | 0.19 | 12.00 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| FA | walker FD, lab click | 4 | 1 | F | - | - | 2 pts, ends (8.01, 1.00, 3.39), 15.02 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 11.11 | 11.11 | -0.33 | -0.19 | T | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, player | 0 | 1 | F | - | - | 3 pts, ends (-16.55, 0.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.48 | 2.64 | 6.03 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, player | 1 | 1 | F | - | - | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | 0.19 | 6.06 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | walker FD, player | 2 | 1 | F | - | - | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | -0.00 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | walker FD, player | 3 | 1 | F | - | - | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | 0.06 | 6.13 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | walker FD, player | 4 | 1 | F | - | - | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.16 | -0.57 | 6.06 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | flyer 0.5 m, player | 0 | 4 | T | 0.5 | T | 3 pts, ends (-16.55, 1.32, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.37 | 2.14 | 6.03/6.05/6.04/6.03 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | flyer 0.5 m, player | 1 | 4 | T | 0.5 | T | 2 pts, ends (-4.82, 1.12, 1.75), 10.14 m | 2 pts, ends (-4.82, 1.12, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.31 | 6.33/5.90/5.90/5.90 | F | 4 / 4 | UnitUseAbility started, finished Success |
| CotW | flyer 0.5 m, player | 2 | 4 | T | 0.5 | T | 2 pts, ends (-10.75, 1.19, -4.25), 10.14 m | 2 pts, ends (-10.75, 1.19, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.50 | 5.90/5.90/5.92/5.90 | F | 4 / 4 | UnitUseAbility started, finished Success |
| CotW | flyer 0.5 m, player | 3 | 4 | T | 0.5 | T | 2 pts, ends (-14.92, 1.33, -2.43), 10.14 m | 2 pts, ends (-14.92, 1.33, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | -0.44 | 6.09/6.37/5.98/6.34 | F | 4 / 4 | UnitUseAbility started, finished Success |
| CotW | flyer 0.5 m, player | 4 | 4 | T | 0.5 | T | 2 pts, ends (-6.51, 1.00, -2.50), 10.14 m | 2 pts, ends (-6.51, 1.00, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.20 | -1.07 | 5.90 | F | 4 / 4 | UnitUseAbility started, finished Success |
| CotW | flyer 3 m, player | 0 | 1 | T | 3.0 | - | 3 pts, ends (-16.55, 3.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.15 | -0.36 | 6.06 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | flyer 3 m, player | 1 | 1 | T | 3.0 | - | 2 pts, ends (-4.82, 3.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 3.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.53 | -2.81 | 12.00 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | flyer 3 m, player | 2 | 1 | T | 3.0 | - | 2 pts, ends (-10.75, 3.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 3.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.57 | -3.00 | 12.00 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | flyer 3 m, player | 3 | 1 | T | 3.0 | - | 2 pts, ends (-14.92, 3.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 3.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.56 | -2.94 | 12.00 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | flyer 3 m, player | 4 | 1 | T | 3.0 | - | 2 pts, ends (-6.51, 3.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 3.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.76 | -3.57 | 12.00 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | grounded, Flight on, player | 0 | 1 | T | - | - | 3 pts, ends (-16.55, 0.82, 2.25), 10.14 m | no start | - | 0 | 16.00 | 10.144 | 5.91 | 10.14 | 10.48 | 2.64 | 6.05 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | grounded, Flight on, player | 1 | 1 | T | - | - | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | 2 pts, ends (-4.82, 0.62, 1.75), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.15 | 0.19 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | grounded, Flight on, player | 2 | 1 | T | - | - | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | 2 pts, ends (-10.75, 0.69, -4.25), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | -0.00 | 6.84 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | grounded, Flight on, player | 3 | 1 | T | - | - | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | 2 pts, ends (-14.92, 0.83, -2.43), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.14 | 0.06 | 6.27 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | grounded, Flight on, player | 4 | 1 | T | - | - | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | 2 pts, ends (-6.51, 0.50, -2.50), 10.14 m | - | 0 | 16.00 | 10.144 | 5.86 | 10.14 | 10.16 | -0.57 | 5.90 | F | 1 / 1 | UnitUseAbility started, finished Success |
| CotW | walker FD, lab click | 0 | 1 | F | - | - | 2 pts, ends (0.20, 0.97, -1.52), 27.06 m | no start | - | 0 | 16.00 | 10.144 | 11.32 | 27.06 | 27.21 | 2.86 | 11.29 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, lab click | 1 | 1 | F | - | - | 2 pts, ends (6.89, 0.73, -0.50), 2.63 m | no start | - | 0 | 16.00 | 10.144 | 5.95 | 10.12 | 10.12 | 0.22 | 5.95 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, lab click | 2 | 1 | F | - | - | 2 pts, ends (1.92, 1.00, 1.95), 20.63 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 20.26 | 20.26 | -0.01 | 12.00 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, lab click | 3 | 1 | F | - | - | 2 pts, ends (8.03, 1.00, 2.89), 32.55 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 26.26 | 26.26 | 0.19 | 12.00 | F | 0 / 0 | UnitUseAbility never started, finished Success |
| CotW | walker FD, lab click | 4 | 1 | F | - | - | 2 pts, ends (8.01, 1.00, 3.39), 15.02 m | no start | - | 0 | 16.00 | 10.144 | 12.00 | 12.46 | 12.49 | -0.77 | 12.00 | F | 0 / 0 | UnitUseAbility never started, finished Success |

- Per direction, both stacks alike: the walker with Flight disabled, the flyer at 3 m and the grounded caster each cast in
  directions 1–4 and not in 0 (5 clicks, 4 casts, 4 intended); the flyer at 0.5 m 20, 16, 16; the lab's click 5, 0, 0.
- Direction 0 in full: "UnitUseAbility never started, finished Success" in every set (the game's command result, not a cast);
  the flyer's message "Acid Splash was not used: the approach ended out of reach or sight of the target"; none for the walker.
- Not recorded in these records: intermediate path points, any path while the pointer hovered or at the press (no command
  exists yet, and the record stopped there), the standard action before the click outside the 0.5 m set, the remaining
  movement and turn before and after, the click's own spell and target, and whether the displayed path followed the pointer
  (the pointer's world point is on the enemy's collider; the stored path was compared with the command's approach point). From
  `1a7cf7a` the record reads the path display whether or not a command exists (also as the hover ends), every point of it and
  of the forced path, the pointer's world point and the stored path's distance from it, the standard action and movement
  before and after and the turn after, and the click's own command (spell, target, intended).
- The Call of the Wild flyer at 3 m spent exactly 12.00 m in each direction it cast (exactly nothing left), on paths identical
  to Flight alone's to 0.01 m (5.90–6.33 m spent there). It happens only with a cast, and Flight alone's attack cells also end
  some casts and attacks with the whole 12.192 m spent. Not determinable from those records: none of turn, action or remaining
  movement was recorded. *Resolved by `s17-r4a`:* the extended record shows the flyer's turn had ended before every casting
  row was read, on both stacks (`sameTurnAfter` false in directions 1-4); the "movement spent" was read from an ended turn,
  which reads nothing left on Call of the Wild and the turn's last value on Flight alone. It is not a charge.

The attack cells' walker controls (Flight disabled), recorded in every run of `s17-r2a` to `s17-r2c` but compared by no check
until now:

- **Moving enemy:** the walker moved exactly 3.00 m, to the approach end computed at its click (13.144 − 10.144 m), and stopped
  11.144 m from the retreating enemy with no cast, in all six runs: the game's walker does not follow it either. The flyer was
  stopped 23–27 frames after its click by the game's cutscene mode (1.8–2.2 m moved, no cast, no message). The walker's
  message and whether a cutscene stopped it are not recorded (Flight's message and event list, read for it, are idle with
  Flight disabled). So "attack moving" is not attributed to Flight: the game's own walker also casts nothing at that enemy.
- **No movement left:** the walker spent its movement through play in `s17-r2b` and `s17-r2c`, and its click then made no
  command (no move, no cast); in `s17-r2a` its walk left 5.35 m. The flyer never reached a spent state (every spending order
  was refused or held for a second click), so there is nothing to match. "Attack spent" is not attributed either.
- **Weapon:** passed in `s17-r2a`; in `s17-r2b` and `s17-r2c` the cutscene mode stopped the attack 6–20 frames after its
  command, on both stacks. Not explained.
- **Five-foot step** (`s17-r2c` only): the walker stepped 1.38 m and cast once on each stack; the flyer stepped 0.57 m (Flight
  alone, credited then) and 0.33 m (Call of the Wild, under the 0.5 m threshold, not shown). The cells recorded any cast, not
  the intended spell, so the Flight alone pass does not meet the corrected rule (one intended cast each, Flight's state on
  each side, the enemy in reach): it is not shown under it. From `1a7cf7a` the cells count the intended spell at the enemy and
  record reach, action and movement. Call of the Wild keeps one attempt; running it alone needs a scenario that does not
  repeat the exhausted cells, which this round did not build.

The "failed in every pass" table above names `attack moving` and `attack spent` as faults; by these controls neither is
attributed to Flight.

### Final dispositions under R48 (R2-F9)

- **Launch failures:** every one on Flight alone (14 in the passes, 7 in `s17-r2a`, 4 in `s17-r2b`, none in `s17-r2c`), each stopping as the copy's `steam_api64.dll` fails to load before the mod loader. Why Flight
  alone is not found. The copy and the guard are the lab's infrastructure, which the mission does not allow to be changed or
  repaired; rule 6's retry gives every cell a reading. Recorded as an unexplained, bounded lab limitation.
- **The lost Ctrl climb:** the party AI's own command recovering the destination input is a hypothesis. In `s17-r2a` (four
  real-time runs) the climb was not lost and no party AI command met the preview (0); in `s17-r2b` real time passed on both
  stacks. So the change in
  `2dc7c88` is neither shown to be the cause nor shown to fix it; the recovery's reason is now recorded on every run. Two
  controlled blocks without a recurrence: open as a hypothesis, no third attempt.

## After the fourth review (round 4)

Codex round 4 verified R2-F9, R2-F10, R3-F1, R3-F2 and R3-F4 and asked for more on twelve findings. Corrections are in the
commits after `c5f8491`; the retained records were re-read offline, read-only.

### The reversal verdicts: what history skipped (R2-F11)

The frozen verdict (`f5477ae`'s `Get-DirectMovementProblems`) throws at its first failing check, so every later check went
unevaluated. Its checks in execution order, keyed (line numbers of the frozen file): K01-K03 setup; K04-K16 the native
samples of `s15-turn-wings-open` (the opposite edits, then `inTime` K10, `late`, `untaken` K15); K17-K18 the combat reversal
(its Q4 term inside K18); K19-K20 the turn's price; K21-K22 the launch; K23 the moving climb's handoff; K24-K30 travel,
command identity, continuity, the handoff frame, the climb and the budget; K31-K33 the spell only; K34-K37 the pilot-off
timed keys. Five lists cover every failed run's skipped checks:

| List | Variant, first failure | Checks never evaluated |
|---|---|---|
| SK-W0-inTime | `s15-turn-wings-open`, K10 | K11-K30, K34-K37 (24) |
| SK-WP-rev | `s15-turn-wings-pilot-open`, K18 | K19-K30 (12) |
| SK-S0-rev | `s15-turn-spell-open`, K18 | K19-K31, K33-K37 (18) |
| SK-SP-rev | `s15-turn-spell-pilot-open`, K18 | K19-K32 (14) |
| SK-S0-hand | `s15-turn-spell-open`, K23 | K24-K31, K33-K37 (13) |

The six `s15-turn-wings-open` runs skipped SK-W0-inTime; the eleven Q4 failures skipped SK-WP-rev, SK-S0-rev or SK-SP-rev by
variant; `20261225T194726Z` and `20261225T213042Z` skipped SK-S0-hand; the five passing runs skipped nothing. The column
"Rules after the first, never reached" in the table above gave counts that match none of these lists; the two moving-climb
rows now name theirs.

Replayed later on the retained records (not history): under the frozen rules every skipped check passes except K15 (the
`untaken` drift) in all six `s15-turn-wings-open` runs, K18's Q4 term in five of them, and K23 in all twelve pilot-off runs
(the frozen handoff rule). Under the current rules the 24 frozen records also lack the `stopAllowance` field the corrected
reversal rule requires (it arrived after the freeze), so they fail on it; "none under the corrected rule" above holds for
the corrected handoff rule (`79885fa`) alone.

### The return's settlement and the `untaken` debit (R3-F6)

Every settlement component of the `inTime` returns (`80a3eb7` `20261226T092332Z`, `095416Z`; `f600a1b` `114600Z`, `121118Z`):
confirmed progress p = 1.0000 and written change v = 1.0000 (the route's confirmed fraction and the height change written), no
arrival walk, no bends, residual 0, reconciled; the walk ran over the route by 0.527, 0.420, 0.475 and 0.382 m, and Flight
charged 2 m less that overrun of its 2 m extra, so the charge equals the quote in all four. `late` and `untaken` commit no
order and settle nothing: their charge is the outbound's own walk, resumed (the settlement strings they carry are the earlier
takeoff's).

The order of hold, expiry and resumption, from what the records stamp: in `late` the confirmation's route is asked, its answer
delivered two frames later with drift, held time and held debit all 0, and the product's expiry cue ("still working out a
move") is drawn one frame after that; the outbound has then moved 0.43-0.61 m by the next reading. So for `late`, hold, then
expiry, then resumption. For `untaken` the drift is 0.10-0.12 m and the held debit is the same walk; the window in which it
was debited is either the hold before the answer was captured or the frame that drew the expiry cue. The records cannot
tell them apart: there are no per-frame samples between the approval and the drift reading, the capture and delivery
frames are not stamped, the expiry writes no trace line, and the resumption has no frame. *Corrected in round 4:* the
resumed-frame explanation given after round 3 is a hypothesis, not established. The strict rule (no drift, no debit while
held) is unchanged and `untaken` still fails it.

### The arch turn's round-3 reading withdrawn (R2-F8)

The cell credited in `s17-r4a` (Call of the Wild, spell, `20261226T120551Z`) still called the lab's own selection twice
earlier on its path (when the flyer's turn was found, and again after a lost turn), so "selected by the game" cannot be
established for it: it is not shown. After round 4 the path makes no selection call at all, clears any selection left from
before, then waits for the game's own selection on her turn or selects through the pointer, and reads the actor and turn
at each press, the confirmation's included.

## Block `s17-r4a` (`f600a1b`): the corrected cells

One run per stack of the scenarios whose cells round 3 corrected; no launch failures. The exhausted cells (attack moving, spent
and weapon, the knock-out, the fallen wing hit, the walker's stop) were not run.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | fail · `20261226T113824Z` (not shown: indoor arch turn) | fail · `20261226T120315Z` (not shown: indoor arch turn) |
| `s16-indoor-spell` | fail · `20261226T114042Z` (not shown: indoor arch turn) | pass · `20261226T120551Z` |
| `s16-passage-turn` | pass · `20261226T114304Z` | pass · `20261226T120814Z` |
| `s15-turn-wings-open` | fail · `20261226T114600Z` (not shown: direct reversal) | fail · `20261226T121118Z` (not shown: direct reversal) |
| `s17-attack-repeat-open` | pass · `20261226T115004Z` | pass · `20261226T121520Z` |

- **The held second click (R41, R2-F10): passes on both stacks under the corrected cell.** In the Stop's own frame Flight held
  the identified first move for a landing (`HeldPassagesNow` "landing move UnitMoveTo#...", the same move running, airborne at
  0.50 m); the Stop ended it 8.28 m short; the second click's move was another (its own command) and took her 7.68 m (Flight
  alone) and 7.75 m (Call of the Wild) to 0.51 and 0.61 m from the point, walking.
- **The sill with the pilot on (R3-F5): passes on both stacks**, the flight source observed at the turn and again at the order
  (`BuffWingsDraconicRed`), the pilot on, 1.18 m at the 1.18 m limit, her own turn with 12.19 m to spare.
- **The arch turn (R2-F8): one reading credited then, withdrawn in round 4** (the lab had selected the flyer earlier on that
  path; see above). The order was a pointer press on the ground with her alone selected on her turn at the press; one order,
  committed. The other three are not shown: the turn had passed to Baron before the selection was
  read, and the pointer could not select her (off screen); in one the order point was off screen too. That is the cell's
  first attempt as corrected.
- **The attack repeat (R2-F4, R2-F5): passes on both stacks under the corrected comparison.** The walker's reference has the
  intended command (Acid Splash at the enemy) in every direction, witnessed clicks and the enemy out of reach; it casts in 1-4,
  not in 0, as before; the flyer at 0.5 m 16 of 16 where the walker casts, at 3 m and grounded 4 of 4. As the hover ends, the
  displayed path ends at the approach radius from the hovered enemy (9.5-10.2 m from the pointer's world point on its body):
  the game's approach to the unit under the pointer.
- **The pending click (Pro 1, R2-F7): not shown on both stacks, the second attempt of the corrected cell: blocked.** On both
  stacks the return was clicked on the searching cue 0.03-0.04 s after the last allowed offer (shown at 8.08 and 8.13 m), and
  on both the outbound had just ended (no owner at the press). The click was not held (held counter +0), the search returned
  8.20 m, the terms were shown again, and the confirmation carried the return out: one order at its quote. In this round's
  three readings (`s17-r2c` Flight alone, and both here) the searching cue beside an allowed offer came only as the outbound
  ended; with the outbound still running the preview's searches drew no searching cue. A held click for a live owner has no
  native reading; offline, `HeldOfferTests` drive the snapshot and the approval rule.
- **The Wings `inTime` sample (Flight alone):** the return's preview did not allow an order within the cell's 0.75 s, so the
  click came on terms not yet shown (as Call of the Wild's `late` sample in `s17-r2c`); the lab's verdict fails it as
  "missing shown". Call of the Wild's `inTime` is again 0.38 m under walk + 2 at its quote, and `untaken` reads the outbound's
  resumed frame (0.10-0.11 m).

## Block `s17-r5a` (`7504bf4`): the cells corrected after round 4

One run per stack; no launch failures; gate 848/7/113 at the commit. The pending click, the walker's stop and the exhausted
attack cells were not run.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | pass · `20261226T131239Z` | pass · `20261226T133601Z` |
| `s16-indoor-spell` | fail · `20261226T131452Z` (not shown: indoor arch turn) | fail · `20261226T133828Z` (not shown: indoor arch turn) |
| `s16-passage-turn` | pass · `20261226T131717Z` | pass · `20261226T134112Z` |
| `s17-attack-repeat-open` | pass · `20261226T132013Z` | fail · `20261226T134422Z` (not shown: attack repeat grounded, attack repeat open, attack repeat player, attack repeat walker player) |
| `s16-attack-step-open` | pass · `20261226T133340Z` | pass · `20261226T135748Z` |

- **The arch turn (R2-F8), Wings: passes on both stacks as a player's reading.** No selection call of the lab's on the path;
  the selection left from before was cleared (none selected), the game's own turn selected her, and the order was a pointer
  press on the ground with her alone selected on her own turn at the press; one order, charged its quote (7.172 m on Flight
  alone, 7.170 m with Call of the Wild). With the spell: not shown on both stacks (the turn had passed to Baron before her
  selection; the corrected cell's first attempt with the spell).
- **The sill with the pilot on (R3-F5): passes on both stacks** with the flight's binding read at the turn and at the order:
  a source token, bound to `BuffWingsDraconicRed`, owned by the flyer and among her active sources.
- **The held second click (R2-F10)** passes again on both stacks (same scenario).
- **The attack repeat (R2-F4, R2-F5): passes on Flight alone** under the comparison that judges every compared click on its own
  command, a lawful approach and Flight's state; in every row the standard action was gone on the click's own turn (its frame
  recorded), read before the turn ended. With Call of the Wild: not shown: the walker's enemy was off screen and then behind
  a terrain piece for the game's pointer in all five directions, so the reference is incomplete.
- **The five-foot step alone (R2-F6, `s16-attack-step-open`): passes on both stacks.** The walker with Flight disabled and the
  flyer aloft each took the game's step, clicked the enemy in reach under the pointer and cast one intended Acid Splash, with
  no approach. The scenario ran no other attack cell.

## After the fifth review (round 5)

Codex round 5 verified R2-F6, R2-F8, R2-F11, R3-F5, R3-F6 and R4-F1 and asked for more on six findings. Corrections are in
the commits after `17f51da`; no native run was needed for them (the remaining native cells are blocked or permitted only as
recorded below).

### The attack comparison's approach, recomputed (R2-F4)

The approach verdict is now computed in `AttackComparison.ApproachValid` from the distances and tested: a click, cast or not,
must end within the approach radius of the enemy (+0.25 m) without walking more than a metre farther away than it started.
In the direction where nobody casts the walker approaches from 16.00 m to 10.14 m; a flyer that stays at 16 m, or stops short,
now falls short. Re-read under the corrected rule, every compared row of the five retained repeat records (`20261226T050709Z`,
`060845Z`, `115004Z`, `121520Z`, `132013Z`; 35 rows each, the lab's click excluded) ends within the radius: no published
result changes.

### The standard action on the click's turn, both stacks (R2-F5)

From the complete repeat records of `s17-r4a` (`20261226T115004Z` Flight alone, `20261226T121520Z` Call of the Wild), the action
before the click, after it, and whether the click's turn was still current when it was read, by direction (both stacks alike):

| Set | Direction 0 (no cast) | Directions 1-4 (cast) |
|---|---|---|
| walker, Flight disabled | available before; gone after, same turn | available before; read after the turn had ended |
| flyer 0.5 m (4 repeats) | available before; gone after, same turn (all 4) | available before; read after the turn had ended |
| flyer 3 m | available before; gone after, same turn | available before; read after the turn had ended |
| grounded | available before; gone after, same turn | available before; read after the turn had ended |

So in the unused direction the standard action was consumed on the click's own turn, for the game's walker and every flyer
set alike, on both stacks. In the casting directions the turn ended before the reading, so those records cannot attribute
the action; the event-time watch added after round 4 does: in `s17-r5a` on Flight alone the action was gone on the click's
own turn in every row (its frame recorded). With Call of the Wild that block's reference was hidden by terrain (not shown),
so the event-time witness exists on Flight alone only.

### The R44 recheck at the written height; the routed cost baseline (R2-F3)

The offline property now models the production recheck of a running leg: the starting station is inspected at the height
written a tick behind the progress (FloorProbe.Route inspects it at the body's native height), the stations beyond it at
`Trajectory.Forecast`, for straight orders and for every accepted planner course (with the speed's lead), with a case showing
the written and the progress heights giving different verdicts. *Found by it:* with the starting station so modelled, 8 of
366 straight orders the quote accepted across a sill were stopped by their own recheck: a descending order's written height
trails above its plan by the slope times a tick of travel, more than the quote's 5 mm strictness. Fixed in the product, in two
steps. The first (`d5b7fc2`) judged a descending order's quote higher by a constant, its slope times `PassagePlanner.LagSeconds`
of travel; block `s17-r6a` showed it wrong: on the spell's steep course glide (up to 4 m of height a metre) it judged the body
about 1.2 m higher everywhere, the starting station included, and refused the arch's first stage ("too high for this room @
start") on both stacks. The fix that replaced it (`0270fe9`) judges each station at the higher of its planned height and the
planned height a trail earlier (`HeadroomSampling.QuotedHeight`, the trail `QuoteTrail`, both tested): the written height can
be that far behind on a descent, never above where the order set out, and a climb keeps its plan. With it the property stops
none; block `s17-r6b` checks it natively. A routed quote cost before R44 cannot be recovered (no count
or timing was recorded before R44), and a controlled build with R44's sampling removed would fail R44's own tests, so the
lab's gate, which the guarded launcher requires on the commit before any run, would refuse it: no comparison is possible
within the permitted lab. The cap and fine counts before and after R44 and the exploration deltas above stand.

### The pending timer and the approval's risk (R2-F7)

The return's requested target is read after the edit has been delivered to Flight (two frames on), and a target unchanged by
the edit is recorded; the approval outcome compares the committed check DC with the shown one as well as the price. The
adapters' own input sequences (the mouse click in `FlightAim`, the pad's button gate and confirmation) run only inside the
game: offline they share `PressDecision`, `HeldOffer` and the approval rule, which are tested; the native cell for a live
owner is blocked after two attempts.

### The walker's stop: an overrun, not a late debit (R3-F3)

The stop is now the first three frames after the last movement; debit later in the settling is recorded apart and must be
nil; and the same move must be charged over its path, by at least that much on its stop. Fixtures reject an exactly paid path
whose last centimetre is debited after the movement and an unrelated later debit, beside the earlier cases. The native control
stays blocked; CONTROLS makes no claim about the walker.

## Blocks `s17-r6a` (`d5b7fc2`) and `s17-r6b` (`0270fe9`): the quote's trail, checked natively

The scenarios whose quotes the R2-F3 fix changes, one run per stack; no launch failures.

`s17-r6a`, the first fix (a constant strictness):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | fail · `20261226T143802Z` (not shown: indoor arch turn) | fail · `20261226T144811Z` (not shown: indoor arch turn) |
| `s16-indoor-spell` | fail · `20261226T144017Z` (failed: indoor arch turn) | fail · `20261226T145047Z` (failed: indoor arch turn) |
| `s16-passage-turn` | pass · `20261226T144226Z` | pass · `20261226T145318Z` |
| `s16-passage-turn-off` | pass · `20261226T144520Z` | pass · `20261226T145626Z` |

`s17-r6b`, the fix that replaced it (the plan a trail earlier):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | fail · `20261226T151135Z` (not shown: indoor arch turn) | pass · `20261226T152202Z` |
| `s16-indoor-spell` | fail · `20261226T151358Z` (not shown: indoor arch turn) | fail · `20261226T152429Z` (not shown: indoor arch turn) |
| `s16-passage-turn` | pass · `20261226T151618Z` | pass · `20261226T152713Z` |
| `s16-passage-turn-off` | pass · `20261226T151913Z` | pass · `20261226T153034Z` |

- In `s17-r6a` the arch turn with the spell failed on both stacks: the course's first stage, a glide from 2.50 m to 1.08 m, was
  refused "too high for this room" at its starting station, the constant strictness having judged the body about 1.2 m too
  high. That is the regression the replacement fixes.
- In `s17-r6b` nothing fails. The arch turn with Wings passes with Call of the Wild (selected by the game's own turn, one
  order, 7.200 m charged on a 7.200 m quote); the other three arch-turn runs are not shown, the turn having passed to Baron
  before her selection (the course itself was planned in each: 2.50 m to 1.08 m and back up). The exploration arch and sill,
  and both passage scenarios with the pilot on and off, pass on both stacks.

## After the sixth review (round 6)

Codex round 6 verified R2-F4, R2-F5 and R3-F3 and asked for more on four findings, one new (R6-F1). Code `3bfc1ab`.

- **The clearance trail out of a turn (R6-F1).** The quote's trail and the passage lead took the turn's speed, which reads
  nothing outside an acting turn (exploration, real time), so out of a turn the trail and the speed's lead were lost. Both now
  take the turn's speed in a turn and the flight's own speed otherwise (`PassagePlanner.ClearanceSpeed`, tested), for the
  straight and the staged quotes and the native passage plan.
- **The planned courses with the trail (R2-F3).** The property now selects the orders the planner gets with the straight quote
  as production takes it (trailed) and quotes each flown stage over its own piece with the trail, as FlightAim does: near-end
  steps 5,763 courses accepted (96 of them sent to the planner by the trail alone), mid-route 6,000 accepted, all climbing back,
  none stopped by a recheck in flight. The comparable routed cost is now measured side by side in one build: on the
  turn-based sill's 4.60 m route (*corrected in round 7:* this said 5.2 m, the exploration sill's length; 4.60 m at the ordinary
0.2 m step is the 24 ordinary stations counted), the routed sweep with R44's fine stations takes 76 stations (52 beside the step) and 0.51-0.52
  ms, the 0.2 m comb before R44 24 stations and 0.165-0.168 ms, on both stacks (`s17-r7a`, ten sweeps each, the same route,
  height and strictness; both end at the same unverified-band refusal of the straight route, which the course then avoids). A
  native observation on this build, not a recovered measurement of the old one. The exploration sill's preview holds no route
  to measure (it sweeps only at the click), so it reads none.
- **The press-to-order orchestration (R2-F7).** `PressFlow` is the orchestration both adapters now call: at the press it turns
  `PressDecision`'s answer into the approval (the pad's confirmation in `FlightAim.Poll`; every mouse click, Ctrl-pinned or not, in `FlightDestinations` through
  `PrepareMouse` and the ground-click hook; corrected after rounds 9 and 10), and the commit
  (`FlightAim.Commit`) branches on its decision for the answered route. (Corrected after round 10: the tests below drive
  these Core pieces in an order the test supplies, labelled per device; they do not run either adapter's own handling.)
  Driven offline for both adapters' inputs with the
  callback before and after the press, the second searching frame, both sides of 0.5 s, the same, a better and a dearer price,
  a better and a worse chance (the pilot on), an edit, a refusal, Stop and expiry. Rolls and debits happen in the native
  commit that follows a Commit outcome, so offline the outcome is what is observed. The timing witness is now bound to the
  delivered edit: the frame Flight's target became the edited one, then the first allowed rendering after it for that target;
  an edit that never reached Flight times nothing. It runs in the Wings turn scenario, which also holds the exhausted pending
  sample, so it is not run natively this round.

## Block `s17-r7a` (`3bfc1ab`): regression check of round 6's product changes

One run per stack; no launch failures.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | pass · `20261226T161023Z` | fail · `20261226T162334Z` (not shown: indoor arch turn) |
| `s16-indoor-spell` | fail · `20261226T161234Z` (failed: indoor arch; not shown: indoor arch turn) | pass · `20261226T162610Z` |
| `s16-passage-turn-off` | pass · `20261226T161634Z` | pass · `20261226T162846Z` |
| `s17-pad-passage` | pass · `20261226T161930Z` | pass · `20261226T163203Z` |
| `s16-realtime-open` | pass · `20261226T162054Z` | pass · `20261226T163349Z` |

- The arch turn with the spell passes with Call of the Wild (selected by the game's own turn, one order, charged its quote):
  the first passing reading with the spell. With Wings it passes on Flight alone; with Call of the Wild not shown (turn passed).
- With the spell on Flight alone the exploration arch was refused at its click "no route to that point" (the game's path
  search returned none); the exploration sill before it, in the same run, passed. Not seen in any earlier block; recorded, not
  diagnosed. The arch turn there was not shown.
- The sill with the pilot off, the pad's passage (the pad's press path through `PressFlow`) and real time pass on both stacks.

## After the seventh review (round 7)

Codex round 7 verified R2-F12 and R6-F1 and asked for more on three findings, one new (R7-F1). Code `71099e6`.

- **A pad press just outside the hold window (R7-F1).** A fresh, centred pad press made while the route is still being found
  again and the last price was shown more than 0.5 s before approved nothing and was dropped without a word. It is now
  answered at once ("still finding the route; press again when the price shows"), once per press; nothing is ordered,
  approved, rolled or charged; a held button, a press with an edit and a press while a commit is pending are unchanged
  (`PadDestinationInput.Unapproved`, tested with a green offer, searching frames and a press 0.51 s after it).
- **The confirmation's stateful part (R2-F7).** `ConfirmationWindow` now holds what both adapters' confirmations share
  across frames: the deadline from the press, the search to resume once a paused game plays again, and when the route's
  answer came. The pad's confirmation (`FlightAim.Poll`) and every mouse click, Ctrl-pinned or not (`FlightDestinations`; corrected after
  rounds 9 and 10) open it, and the wait
  (`AwaitVerification`) drives it; `PressFlow` decides the outcome. Tests drive both adapters' openings with the answer before
  the press, within the deadline and after it, no answer, a press while paused (no route asked, a fresh 1.5 s once play
  resumes, the pause not running the deadline out), a pad height-only confirmation, and a destination redirect's risk rule
  (`RedirectRefusal`: any change of the displayed chance, a better one too, is asked again). The timing witness is bound to
  the final edit: for a native height edit, the target Flight held just before it; for the Ctrl samples, the target before
  the Ctrl press; never marked delivered without Flight's own target changing.
- **The routed cost, the whole quote (R2-F3).** The lab's side-by-side measurement now also times the full quote (the sweep,
  the planner's caps, the course planning and its stage quotes, each quote planned afresh) with the fine stations and with the
  comb everywhere (a lab switch set only inside the measurement and cleared after it), and records the route. On the turn
  sill's 4.60 m route (`s17-r8a`, both stacks): the routed sweep 76 stations (52 beside the step) in 0.50-0.55 ms against 24
  stations in 0.16-0.18 ms; the whole quote 2.24-2.33 ms against 0.79-0.80 ms, both an allowed planned course. A native
  observation on this build, not the old build's.

## Block `s17-r8a` (`71099e6`): regression check of round 7's changes

One run per stack; no launch failures.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-passage-turn-off` | pass · `20261226T171933Z` | pass · `20261226T172846Z` |
| `s17-pad-passage` | pass · `20261226T172230Z` | pass · `20261226T173157Z` |
| `s16-indoor` | pass · `20261226T172355Z` | fail · `20261226T173341Z` (not shown: indoor arch turn) |
| `s16-realtime-open` | pass · `20261226T172605Z` | pass · `20261226T173617Z` |

- The turn sill with the pilot off, the pad's passage (the pad's confirmation through `ConfirmationWindow`), the indoor cells on
  Flight alone (the mouse's click through it) and real time (pause and resume) pass. With Call of the Wild the arch turn is not
  shown (the turn passed to Baron); the rest of that run passes.

## After the eighth review (round 8)

Codex round 8 verified R7-F1 and asked for more on four findings, two new (R8-F1, R8-F2). Code `093eb30`.

- **The reversal harness after the confirmation-state extraction (R8-F1).** `71099e6` made AimState's deadline, answer time and
  resume flag properties backed by `ConfirmationWindow`; the reversal cell still read and wrote them as fields, so its timeout
  samples would have failed. It now reads and writes each as whichever member it is, reads the injected deadline back, and
  `s15-turn-wings-timeout-open` runs the native samples without the pending one (blocked after two attempts). In `s17-r9a` on
  both stacks the injected deadline read back exactly (`late` and `untaken`), the answer time was readable (`late` answered
  0.02 s after the deadline, expired; `untaken` none), one request and one refusal each, the outbound resumed.
- **The pad's answer (R8-F2).** A pad press that approved nothing is told what was on screen: while the searching cue shows,
  to press again when the price shows; on a completed refusal, the refusal's own reason (`PressFeedback`, from the cue the
  preview last rendered); once per press, nothing ordered (tested for an expired search and an unaffordable or unroutable
  point).
- **The comparable before-R44 quote (R2-F3).** The lab's comb now removes the fine stations from the route sweep only; the
  planner's caps keep theirs, as they did before R44. On the turn sill's 4.60 m route (`s17-r9a`, both stacks): the sweep 76-81
  stations (52-56 beside the step) in 0.51-0.53 ms against 24-25 stations in 0.17 ms; the whole quote 2.28-2.39 ms against
  1.58-1.65 ms, both an allowed planned course (superseded after round 9: this control still refined the caps by R44's
  5 mm rule; see round 9). The modelled policy differs from the old build in what R44 and its companions
  also changed and the comb leaves in place: the quote's 5 mm strictness, its trail, and the single support-check origin
  (`d2633d7`); a native observation on this build.
- **The first allowed rendering (R2-F7).** The product now latches when the current run of allowed renderings began, for its
  target (frame and time; a new target or a frame not rendering an allowed offer starts it again), and the timing witness reads
  that, a run begun in the delivery frame included. In `s17-r9a` every native sample's edit reached Flight 2 frames after the
  input and its first allowed rendering came 5 frames later (7 frames, 0.29-0.34 s from the input).

## Block `s17-r9a` (`093eb30`)

One run per stack; no launch failures.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261226T181346Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) | fail · `20261226T182141Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |
| `s16-passage-turn-off` | pass · `20261226T181722Z` | pass · `20261226T182531Z` |
| `s17-pad-passage` | pass · `20261226T182017Z` | pass · `20261226T182846Z` |

- The Wings turn without the pending sample: every harness check passes on both stacks; the lab's verdict fails the `inTime`
  rule (walk + 2 against the quote, 0.51 m; diagnosed above) as before, and `untaken` reads the outbound's resumed frame
  (0.11-0.12 m).

## After the ninth review (round 9)

Codex round 9 verified R8-F1 and R8-F2 and asked for more on three findings, one new (R9-F1). Code `f1a3cb9`.

- **One reading per press (R9-F1).** Both adapters read the held-click clock twice in one press (the pad at its button gate
  and again in the confirmation; the mouse's destination click in its decision and again in its note), so processing that
  crossed the 0.5 s cutoff could drop a press that qualified. The press's eligibility is now read once (`PressSnapshot`) and
  carried: the pad's reading travels with the press (`AimInput.Press`, for the aim it was read for), the mouse's click uses
  its one reading for its decision and its note. Tested with a press at 0.49 s whose processing reads the clock at 0.51 s
  (one commitment on both adapters; a re-read would have found the window closed) and a first press at 0.51 s (nothing
  approved, the pad's press answered).
- **The confirmation's sequence (R2-F7).** The wait for the route and the decision on its answer now run through
  `ConfirmationSequence` (`Await`, `Decide`), which both adapters call with their game side behind two interfaces: the route
  agent, clock and pause (`IConfirmationHost`) and the order's effects (`IOrderEffects`: cancel, refuse, the Fly check's
  roll, the dispatch). `AwaitVerification` and the commit are those calls; their former branches are the effects. Tests run
  those two steps (corrected after round 10: in an order the test supplies, between a press and an answer it also
  supplies; neither device's own press, preview or redirect handling runs) for the pad (through its button gate) and the
  mouse with a controlled clock, a route agent whose
  callback is scheduled, and counted requests, timeouts, refusals, rolls, dispatches and charges: a press inside and just
  beyond 0.5 s; the second pending frame; the route answering just before and just after the press; unchanged and cheaper
  terms (one commitment, at the answer's price), a higher price and a new check (asked again, nothing rolled or done), a
  refused answer; a shown check rolled once and a failed roll dispatching nothing; an answer after the window and none at
  all (timed out, nothing rolled, ordered or charged); a held button after the commitment (nothing reused). The game's
  own input reading (Rewired, the pointer) and the effects' bodies stay in the adapters; the native cells exercise those.
- **The comparable before-R44 quote (R2-F3).** The lab's before-R44 control now also refines the planner's caps by the former
  rule (any positive support lift a step, `HeadroomSampling.BetweenBeforeR44`; R44 counts only a lift beyond 5 mm), and the
  record gives each policy's cap samples. On the turn sill's 4.60 m route (`s17-r10a`, both stacks): with R44 the sweep takes
  74-76 stations (50-52 beside the step) in 0.52-0.53 ms and the caps 73-75 samples, the whole quote 2.28-2.47 ms; under the
  before-R44 policy 24 stations in 0.17-0.21 ms and 153-156 cap samples, the whole quote 2.81-3.01 ms; both an allowed planned
  course. On this route R44's 5 mm rule halves the planner's cap work and the whole quote is cheaper with R44 than under the
  modelled policy before it, which supersedes round 8's comparison (whose control kept R44's cap rule). Still a model on
  this build: the quote's 5 mm strictness, its trail and the single support-check origin (`d2633d7`) are left in place.

## Block `s17-r10a` (`f1a3cb9`): regression check of round 9's changes

One run per stack; no launch failures.

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261226T190259Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) | fail · `20261226T191302Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |
| `s15-turn-wings-pilot-open` | pass · `20261226T190634Z` | pass · `20261226T191659Z` |
| `s16-passage-turn-off` | pass · `20261226T190841Z` | pass · `20261226T191928Z` |
| `s17-pad-passage` | pass · `20261226T191138Z` | pass · `20261226T192238Z` |

- The pilot-on Wings turn (the order's Fly check through `Decide`'s roll) and the pad's passage (the pad's press carried to
  its confirmation) pass on both stacks; so does the turn sill.
- The Wings turn without the pending sample passes every harness check and fails the lab's known `inTime` rule (walk + 2
  against the quote, 0.42-0.54 m), as in `s17-r9a`; the late and untaken samples read their deadline back exactly, one request
  and one refusal each; every sample's first allowed rendering came 6-7 frames (0.29-0.33 s) after the input.

## After the tenth review (round 10)

Codex round 10 verified R2-F3 and R9-F1 (twenty-three in all) and kept R2-F7 open: the tests of round 9 still supplied the
handling between the press and the decision themselves (the preview callback, the redirect check, the mouse's retry, the
invalidations and the hold), so they do not establish either device's sequence.

- **An extraction of both devices' handling, tried and withdrawn.** The aim's confirmation (the rendered offer, the route state
  the preview and verification answers change, the pad's frame, the mouse's click, preview and pending frame, the decision
  and the timeout) was moved into one Core class driven by FlightAim through a game-side interface, with offline tests of
  both devices against a fake game (`22b91f8`, `28832be`, `86aa5a2`: the second searching frame, both sides of 0.5 s, the
  preview answering just before and after the press, cheaper, dearer and new-check answers, an owner change, a height
  instruction, Stop, the pad's cancel, the expiry, an edit, a second press). The gate passed. Natively the native samples of
  the Wings turn then failed on both stacks in both attempts (`s17-r11b`, `s17-r11c`): the outbound click went the game's
  way (recorded: no aim, the flyer's commands empty, at 0.5 m) and the game made no move, where the same cell passed four of
  four runs before (`s17-r9a`, `s17-r10a`). The cause was not found within the two attempts, so the product and its tests
  were `f1a3cb9`'s again (`2fcc62c`; source identical). (Corrected after the owner authorized further attempts: the cause
  was the lab's pointer, not the extraction; `f1a3cb9`'s product failed the same way once the real mouse rested where it did,
  and the extraction is back on the branch, `4045faa`: see "The regression traced to the lab's pointer" below.)
- **Call sites and coverage, corrected.** The pad's confirmation is `FlightAim.Poll`'s; every mouse click, Ctrl-pinned or not,
  is `FlightDestinations`' (through `PrepareMouse` and the ground-click hook): rounds 6, 7 and 9 named them wrongly. The tests of
  rounds 6 and 9 drive Core pieces in an order the test supplies; they do not run either device's own handling (corrected in
  place above).

## Blocks `s17-r11a`, `s17-r11b` and `s17-r11c`: the withdrawn extraction, natively

`s17-r11a` (`22b91f8`), one run per stack:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s16-indoor` | fail · `20261226T200148Z` (not shown: indoor arch turn) | pass · `20261226T201430Z` |
| `s16-realtime-open` | pass · `20261226T200403Z` | pass · `20261226T201659Z` |
| `s16-passage-turn-off` | pass · `20261226T200642Z` | pass · `20261226T202000Z` |
| `s17-pad-passage` | launch failed<br>pass · `20261226T200954Z` | fail · `20261226T202308Z` (not shown: pad passage) |
| `s15-turn-wings-pilot-open` | fail · `20261226T201119Z` (verdict: required check missing: flight source:; required check missing: direct turn take:; scenario status 'error'; Sprint 15 evidence: missing or invalid bytes) | fail · `20261226T202447Z` (verdict: required check missing: flight source:; required check missing: direct turn take:; scenario status 'error'; Sprint 15 evidence: missing or invalid bytes) |
| `s15-turn-wings-timeout-open` | fail · `20261226T201256Z` (verdict: required check missing: flight source:; required check missing: direct turn take:; scenario status 'error'; Sprint 15 evidence: missing or invalid bytes) | fail · `20261226T202638Z` (verdict: required check missing: flight source:; required check missing: direct turn take:; scenario status 'error'; Sprint 15 evidence: missing or invalid bytes) |

`s17-r11b` (`28832be`: the harness's readers of the extracted members fixed), the failed cells again:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-pilot-open` | launch failed<br>launch failed<br>pass · `20261226T203528Z` | pass · `20261226T204246Z` |
| `s15-turn-wings-timeout-open` | fail · `20261226T203726Z` (failed: direct reversal) | fail · `20261226T204505Z` (failed: direct reversal) |
| `s16-indoor` | launch failed<br>fail · `20261226T204041Z` (failed: indoor teleport; not shown: indoor arch turn) |  |
| `s17-pad-passage` |  | pass · `20261226T204819Z` |

`s17-r11c` (`86aa5a2`: the timeout's quote after its route is cleared; the outbound click's routing recorded):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261226T210018Z` (failed: direct reversal) | fail · `20261226T210329Z` (failed: direct reversal) |

- The Wings turns errored in `s17-r11a` in the harness's own reader of the extracted members (fixed in `28832be`); their
  native samples ran in `s17-r11b` and `s17-r11c` and failed as above. The pilot-on turn, the turn sill, real time and the
  pad's passage passed; the pad's passage with Call of the Wild missed its point once (the cursor never reached the back
  room) and passed on its second run; the indoor cells on Flight alone did not show their arch turn (the flyer was not
  selected) and in `s17-r11b` also their teleport (the pin was not read). (Corrected after `s17-r12a` to `s17-r12e`: the
  Wings turns' failures here were the lab's pointer, below; these runs are not evidence for either product's native samples.)

## The regression traced to the lab's pointer; the extraction back (R2-F7)

Round 11 stopped for the owner's decision; the owner authorized further native attempts to diagnose and qualify the
extraction. Harness `6a69634`, `9e1895f`, `ef43dfe`; product `4045faa`.

- **Cause.** The game's own turn-based click walks only along the path its path display computed for the acting unit, and
  two game methods drop that path while `PointerController.InGui` is true: the path display clears it every frame
  (`PathVisualizer.Update`) and the turn controller does not refresh its prediction (`TurnController.Tick`). `InGui` is the
  EventSystem's reading of the real mouse, not of the lab's scripted pointer; the lab already read its pointer as world-only
  inside the game's pointer tick, but not in those two methods. Recorded at the outbound click (`s17-r12a`, `s17-r12b`,
  before the hover, at the press and at the release): the flyer's own turn, no command running or startable, not moving,
  nothing highlighted, `InGui` true with the real mouse at (826, 196) of 1600 by 900 over the turn-based action bar, no path.
  On `f1a3cb9`'s product the outbound click made no move with the same reading (`s17-r12c`; the run then ended in a scenario
  error before that sample's check was written), so the round-10 regression was where the real mouse rested from about
  20:00 UTC, not the extraction.
- **The lab's fix (`ef43dfe`).** While the lab scripts the pointer, those two methods read it as the scripted world-only
  pointer, as the game's pointer tick already did. With it, `f1a3cb9`'s product passes the Wings turn's harness checks again
  (`s17-r12d`). Every turn-based native walk the lab clicked before this fix depended on where the real mouse rested.
- **The extraction (`4045faa`, source identical to `86aa5a2`).** The aim's confirmation is Core's `AimConfirmation`: the
  rendered offer and the last allowed one, the route state the preview and verification answers change, the press's one
  reading, the pad's frame (`PadFrame`: a pending press's cancellation, wait and decision; otherwise the preview and a press
  on what the frame began with) and its answer to an unapproved press (`PadUnapproved`), the mouse's click (`MouseConfirm`),
  pending frame (`MouseFrame`: cancellation, wait, route comparison, decision, or the price to check again) and preview
  (`MousePreview`), the decision and the timeout. `FlightAim.Poll` calls `PadFrame`; `FlightDestinations` calls the mouse's
  three; the game is behind `IAimWorld` (`AimWorld`: the clock, pause, route agent, flyer, owner, quote, drawing, messages and
  the order's effects). `AimConfirmationTests` run both devices through that handling, each frame as its adapter runs it
  (the pad's one reading, its button gate and answer, then `PadFrame`; the mouse's click, then its pending frame or preview),
  against a fake game with a controlled clock, a route agent whose callbacks are delivered when the test says (a replaced
  search's answer discarded), a moving owner it can change and counted effects: a press on the second searching frame (held,
  one verification, one dispatch at the shown price, nothing repeated); presses 0.49 s and 0.51 s after the price (held and
  committed once; nothing held, the pad's press answered, the mouse asked to check the price again, nothing dispatched,
  rolled or charged); the preview's answer just before the press (the drawn offer held) and just after it (the replaced
  answer discarded, the verification commits once), and a verification finding another route (not approved); cheaper,
  dearer and new-check answers (one dispatch at its price; asked again, nothing rolled, the old approval not reused, a fresh
  press commits once); a shown check rolled once, and a failed roll doing nothing more; an owner change, a height
  instruction, Stop, the expiry (no renewed hold) and the pad's cancel while the press waits; an edit during the search (no
  hold) and a second press (the pad's gate admits none; the mouse's click replaces the aim and nothing is dispatched).
  The fake's counts are not the game's; the native cells observe the game's own. (Corrected after round 12: "no renewed
  hold" there counted held clicks, not the movement review hold, whose methods the fake left empty; the pad's cancel was
  given to its frame directly, not through its Back; the second press was two fresh button-downs, not a held button; and
  the steps after a dispatch did not advance. Round 12 below replaces these.)

`s17-r12a` (`78fc2fc`: the extraction with the prediction reading), one run per stack:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261227T010026Z` (failed: direct reversal) | fail · `20261227T010342Z` (failed: direct reversal) |

`s17-r12b` (`3d6da1c`: the extraction, the reading adding the real mouse and the interface under it) and `s17-r12c`
(`9e1895f`: `f1a3cb9`'s product with the same reading), Flight alone:

| Scenario | Extraction (`s17-r12b`) | `f1a3cb9`'s product (`s17-r12c`) |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261227T011330Z` (failed: direct reversal) | fail · `20261227T012212Z` (verdict: required check missing: flight source:; required check missing: direct turn take:; scenario status 'error'; Sprint 15 evidence: missing or invalid bytes) |

`s17-r12d` (`ef43dfe`: the lab's fix, `f1a3cb9`'s product), Flight alone:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261227T013155Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |  |

`s17-r12e` (`4045faa`: the extraction with the lab's fix), one run per stack:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261227T014051Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) | fail · `20261227T014433Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |
| `s15-turn-wings-pilot-open` | pass · `20261227T014830Z` | pass · `20261227T015039Z` |
| `s16-passage-turn-off` | pass · `20261227T015308Z` | pass · `20261227T015557Z` |
| `s17-pad-passage` | pass · `20261227T015907Z` | pass · `20261227T020032Z` |
| `s16-realtime-open` | pass · `20261227T020216Z` | pass · `20261227T020455Z` |
| `s16-indoor` | fail · `20261227T020744Z` (not shown: indoor arch turn) | fail · `20261227T020955Z` (not shown: indoor arch turn) |

- In `s17-r12a` to `s17-r12c` the outbound click made no move on both products, with the reading above; the Wings turn's
  earlier samples passed. With the lab's fix the Wings turn passes every harness check on `f1a3cb9`'s product (`s17-r12d`) and on the
  extraction on both stacks (`s17-r12e`: the outbound, in-time, late and untaken reversals, the paid opposite edits, the
  timed keys, the redirect, the landing and the takes) and fails only the lab's known `inTime` rule (walk + 2), as in
  `s17-r9a` and `s17-r10a`.
- On the extraction the pilot-on Wings turn (the order's Fly check rolled through the decision), the turn sill, real time and
  the pad's passage pass on both stacks. The indoor cell's arch turn was not shown on both stacks: after the climb the turn
  passed to the kobold, so the flyer was not the acting unit when the lab selected it (its precondition; the arch turn is one of
  the cells blocked after two attempts); its real-time arch passed.

## After the twelfth review (round 12)

Codex round 12 (on `b5fb4e5`) kept R2-F7 open, the review hold not being observable, and found R11-F1 (a pad press lost on
the frame the preview's refresh starts) and R11-F2 (a harness reader, not blocking). Code `0efc0e3`.

- **The pad's press on the frame a refresh starts (R11-F1).** The pad's frame refreshed the preview before taking what was
  on screen: when the flyer had moved off its route's start, the refresh cleared the route and the shown flag, so a press
  admitted on the green offer was taken as unseen and refused at once ("finding the route"), with no retry instruction.
  The frame now takes the offer on screen and the press before the refresh, and a fresh press on the shown offer whose
  route the refresh has just cleared waits for its verification as a held press does: the verification decides it on the
  route, owner, price and risk shown, refuses another route or a changed price with its reason, and a missing answer times
  out with the instruction to confirm again. Tested on both devices (the mouse's click is taken before its frame): the
  matching answer dispatches once at the shown price; a dearer answer, another route and no answer do nothing but say why;
  the late answer does nothing; nothing is rolled or charged without approval. With the former order the pad's case fails
  as the review describes (checked by restoring it).
- **The movement review hold, observable (R2-F7).** The hold is the confirmation's own: its search window
  (`AimConfirmation.Search`, the aim's `RouteWindow`), opened for a redirect's revised terms (`OfferReview`: turn-based,
  with a destination, the terms allowed, the moving order), renewed once by a fresh press for its verification (the
  press's `Recheck`), ended by the timeout (`TimeOut`: a new search generation), an edit (the window's `Motion`) and a
  refused or unallowed answer (the refusal's review keeps a refused pad press's allowed terms under review), and read by
  `Holds` (no Stop or other order and no height instruction since, within its time), to which the adapter's walk adds the
  game's conditions (the same character and destination, an active source, the order still the flyer's moving one). These
  were the adapter's (`ReviewRedirect`, `TimeOut`, `RefuseOrder`, `Reviewing`); the behaviour is unchanged. The tests'
  fake now runs that window and its generation check, and each frame as its adapter runs it: the pad's as `PreparePad` does
  (its one reading, the button gate with the button's held state and its fresh edge, Back cancelling the plan, the answer to
  an unapproved press, the early return while a press waits) and the mouse's as `FlightDestinations` does (Escape and a
  click replacing a pending one, the click, the pending frame or preview); after an order the steps go on, and a
  confirmation the pad's gate would admit is counted. On both devices: the revised terms hold the moving order; unanswered,
  it lapses after 1.5 s with nothing asked or done; a fresh press renews it once past its first 1.5 s; with no answer the
  timeout ends it (at the same time as the renewed 1.5 s) with its message, and the late answer neither renews it nor does
  anything; answered in time, one dispatch at the revised price; an edit, Stop or a height instruction ends it and nothing
  renews it; the cancel (the pad's Back, the mouse's Escape) while the renewed verification waits ends the aim, and its
  answer is discarded; a button held through the decision and the revised terms confirms nothing more and renews nothing;
  out of turn-based combat no hold is opened. The earlier cases now also run through the device handling (the cancel through
  Back and Escape, the expiry with its late answer, the edit through the answers that follow, a held button after a
  dispatch and after a failed roll). The fake's counts and its walk are not the game's; the native cells observe the game's.
- **The harness reader (R11-F2).** A member that is a field on the comparison builds and a property since the extraction is
  read by which kind exists (`MemberRead`, tested with field and property stand-ins), so a null moving owner reads as null on
  either; the round-11 control's scenario error may have been this reader.

`s17-r13a` (`0efc0e3`), one run per stack:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` | fail · `20261227T025234Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) | fail · `20261227T025605Z` (verdict: Sprint 15 evidence: native outbound inTime missing shown) |
| `s15-turn-wings-pilot-open` | pass · `20261227T025959Z` | pass · `20261227T030208Z` |
| `s16-passage-turn-off` | pass · `20261227T030438Z` | pass · `20261227T030736Z` |
| `s17-pad-passage` | pass · `20261227T031045Z` | pass · `20261227T031210Z` |
| `s16-realtime-open` | pass · `20261227T031357Z` | pass · `20261227T031635Z` |

`s17-r13b` (`0efc0e3`), the Wings turn without the pending sample with Call of the Wild, its second attempt:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s15-turn-wings-timeout-open` |  | fail · `20261227T032613Z` (verdict: Sprint 15 evidence: unverified in-time default redirect) |

- The pilot-on Wings turn (the order's Fly check), the turn sill, the pad's passage and real time pass on both stacks after
  the change. The Wings turn without the pending sample passes every harness check on both stacks (its outbound, in-time,
  late and untaken reversals, the paid opposite edits, the timed keys, the redirect, the landing and the takes) and fails the
  lab's known `inTime` rule (walk + 2) on Flight alone. With Call of the Wild in `s17-r13a` the lab's 0.75 s real-time wait for
  the return's allowed drawing ran out within five frames (the edit delivered at frame 2524, the request clicked at 2527: the
  game stalled), so the request was clicked on the searching cue, held, and committed at the revised price; its validator
  records the missing shown reading. Its second attempt (`s17-r13b`) drew the allowed return 7 frames (0.31 s) after the
  input and fails only the known `inTime` rule.

## The final checkpoint: S17-2, S17-3 and S17-4

Harness, lab scripts and documents only after `0efc0e3`: the product's source is unchanged (DLL
`fc1f1aa0fd1f173460823587c2d7db54d8d6af11eda7a949f63f9f8d5f43edaf` in every run below); the one test change is R12-F1's
bounded preview wait (`745a605`). Failed and refused readings are kept. The two-attempt rule applies to each cell.

### S17-2, saves (`745a605`, `4e4d697`, `1776e5c`)

Writer and reader pairs through the guarded save-trial script (`scripts/runtime/FlightSaveTrials.ps1`): a writer saves
once, at rest, at the height it records, into a manual slot it names; its reader is a fresh process that loads that slot
cold, after its own preflight, with the writer's run ID. The record's own rules (`Get-S17SaveProblems`) judge each trial.

| Scenario | What it does | Flight alone | With Call of the Wild |
|---|---|---|---|
| `s17-save-motion-write` | Four saves asked for while the flyer climbs (0.5 to 1.5 m), travels, descends (1.5 to 0.5 m) and lands, by the player's own commands; each refused before any slot with Flight's message; then airborne again, at rest at 0.5 m, a save accepted | **blocked after two attempts** (`20261227T041049Z`, `20261227T043534Z`); a third run, `20261227T051302Z`, passed outside the allowance and is a diagnostic reading only | pass · `20261227T052101Z` (its first attempt on this stack) |
| `s17-save-passage-write` | A planned passage under the arch ending at an unstepped height (1.448 m, 5.2 cm off the half-metre steps), at rest, saved | pass · `20261227T051400Z` | pass · `20261227T052220Z` |
| `s17-save-passage-read` | Loaded cold: airborne out of combat at 1.448 m, the height unchanged before input, then landed on the saved floor | pass · `20261227T051522Z` | pass · `20261227T052404Z` |
| `s17-save-teleport-write` | Dimension Door to a floor 0.663 m lower, arriving 2.0 m above it, saved | pass · `20261227T051612Z` | pass · `20261227T052516Z` |
| `s17-save-teleport-read` | Loaded cold at 2.0 m over that floor; landed on it | pass · `20261227T051744Z` | pass · `20261227T052712Z` |
| `s17-save-fight-write` | Turn-based mode off, a real-time fight at 1.5 m: during it the game itself does not allow saving (`IsSaveAllowed` false); the fight won, at rest, saved | pass · `20261227T051834Z` | pass · `20261227T052822Z` |
| `s17-save-fight-read` | Loaded cold at 1.5 m out of combat; landed on the saved floor | pass · `20261227T052011Z` | pass · `20261227T053020Z` |

Block `s17-s2c` (`1776e5c`), both stacks, no launch failure. The attempt ledger (two controlled attempts per cell and
stack; a run that reached the harness counts, a refused launch does not):

| Cell | Stack | Attempt 1 | Attempt 2 | Qualifying disposition |
|---|---|---|---|---|
| `s17-save-motion-write` | Flight alone | `20261227T041049Z` (`745a605`): reached the harness, no motion to refuse (error) | `20261227T043534Z` (`4e4d697`): reached the harness, no motion to refuse (error) | **blocked**; `20261227T051302Z` (`1776e5c`, pass) was a third run outside the allowance (Codex round 14, R13-F5) and is not credited |
| `s17-save-motion-write` | Call of the Wild | `20261227T052101Z` (`1776e5c`): pass | none | pass |
| passage, teleport, fight writers and readers | Flight alone | `s17-s2b` (`4e4d697`): all pass | `s17-s2c` (`1776e5c`): all pass | pass (`s17-s2a`'s writers after the unresolved run were refused launch, no attempt) |
| passage, teleport, fight writers and readers | Call of the Wild | `s17-s2c` (`1776e5c`): all pass | none | pass |

The motion writer's refusal is credited on Call of the Wild alone; on Flight alone the cell is blocked.

The teleport pairs' floors, from the retained records (Codex rounds 14 and 15, R13-F4). The source is the floor under the
flyer before the cast; the intended floor is the cast's target; the arrival support is the arrival point less its height
above the floor beneath it, both recorded at arrival (these runs predate the harness's own `arrivalSupport` field); the
saved support is the writer's snapshot at the save; the loaded and landed supports are the reader's, after the cold load
and after its landing. Replayed with the corrected verdict (an arrival witness required, on the intended floor and 0.6 m or
more from the source, equal to the saved support), each writer has no problem.

| Writer (commit) | Reader | Stack | Source | Intended | Arrival (point − height) | Saved | Loaded | Landed | Replay |
|---|---|---|---|---|---|---|---|---|---|
| `20261227T043811Z` (`4e4d697`) | `20261227T043938Z` | Flight alone | 0.853 | 0.189 | 0.189 (2.189 − 2.000) | 0.189 | 0.189 | 0.189 | pass |
| `20261227T051612Z` (`1776e5c`) | `20261227T051744Z` | Flight alone | 0.853 | 0.189 | 0.189 (2.189 − 2.000) | 0.189 | 0.189 | 0.189 | pass |
| `20261227T052516Z` (`1776e5c`) | `20261227T052712Z` | Call of the Wild | 0.853 | 0.189 | 0.189 (2.189 − 2.000) | 0.189 | 0.189 | 0.189 | pass |

Earlier readings:

- `s17-s2a` (`745a605`, Flight alone): the motion writer's run `20261227T041049Z` timed out in its probes (an altitude set
  through the API is reached at once out of combat, so nothing was in motion to refuse), and the save trial's verdict
  then threw under strict mode after the copy was restored but before the run was released. The run was left unresolved
  with the reservation held; native work stopped, and the owner authorised the lab's supervised recovery
  (`-RecoverOnly`: recovered, no leak, no owner difference). The other writers were refused launch while it was held.
  Fixed in `4e4d697` (the verdict reads every field optionally and never throws; self-tests for a trial that stopped
  early).
- `s17-s2b` (`4e4d697`, Flight alone): the passage, teleport and fight pairs pass (`20261227T043619Z`, `043727Z`,
  `043811Z`, `043938Z`, `044020Z`, `044332Z`); the motion writer errored again (`20261227T043534Z`: the carrier also
  reaches an API height at once). From `1776e5c` it climbs, descends and lands by the player's commands, which move.

Not covered by a cell: a save asked for during the exit gather, during a native move Flight holds for a low passage, after
a wing hit's drop, between a teleport's cast and its arrival, and during a planned course's grounded walk (lifecycle gap 5,
below). The save refusal's rule is the same code path
(`FlightPersistence.Capture`: any unfinished leg or move, a landing, combat, or an unverified support refuses), but
these states were not driven. The snapshot format is unchanged (no product change).

### S17-3, disabling (`1776e5c`)

`s17-disable-open` gains its fourth state. Block `s17-s3s4a`: pass · `20261227T054230Z` (Flight alone), pass ·
`20261227T054438Z` (with Call of the Wild).

- Hovering, during a flight order and during a paced real-time order: as in `s17-h12` above, passing again on their former
  checks. Under the round-14 and round-15 rules the paced order's cancellation is not shown (see "Round 14 corrections,
  natively").
- **The teleport pin (new).** The flyer at 1.5 m aims Dimension Door at a floor point 3 m away, and the arrival height is
  pinned at 6.22 m by Ctrl and the pointer (the game's pointer on the floor, under the ability's handler). Flight is
  disabled: it is inactive, the flyer lands (0.1 s), nothing moves while disabled. Enabled again, Flight is active, the
  aim has no pin, a takeoff works, and an unpinned cast arrives at the flyer's height then (0.5 m), not at the pinned
  6.22 m.
- **The maneuver lockout: no cell.** Disabling clears lockouts in code (`FlightPilot.Reset` calls `Lockout.Clear()`), but
  the lockout's own precondition, "lockout taken", is a cell blocked after two attempts in this sprint, so no state
  with a lockout could be built to disable. Its rule is tested offline only.

The procedure a player follows is CONTROLS "When something looks stuck", step 3 (`1192dae`); the lab-cell sentence there
now names the teleport pin.

### S17-4, the controller (`f2d3aa98`, `e55ce48`, `026bb307`, `efbe63b3`)

The Sprint 16 behaviours given with the gamepad (the game in its gamepad mode, the lab's injected Rewired reads). Cells
run in this checkpoint, with the behaviour each covers:

| Behaviour | Cell (check) | Reading |
|---|---|---|
| A one-press order | `s09-pad-flight-open` and `s09-pad-pilot-open` (`pad order VerticalOnly`, `MoveOnly`, `Diagonal`: one displayed approval, one native execution at the quote) | pass, both stacks (`s17-s4b`) |
| A planned passage | `s17-pad-passage` (the pictured course through the tavern's low doorway) | passed both stacks on its former checks (`s17-s3s4a`); under R13-F3's checks **blocked after two attempts**: cursor and final errors shown, the doorway crossing not shown (see "Round 14 corrections, natively") |
| The teleport height equivalent | none | **not built**: CONTROLS says there is no controller equivalent in this candidate |
| A real-time order | `s17-pad-realtime-open` (new: in real-time combat, the stick's point, 1 m up, A on the displayed price) | **blocked after two attempts**: in both attempts the real-time fight against a passive opponent ended by itself while the aim was being made (in combat at selection; the panel already said landing is free out of combat by the stick's reading), and no aim started (the flyer alone selected in attempt 2); the cause of the missing aim is not established. Out of combat, where the game also runs in real time, the pad's orders pass (`s17-pad-passage`; `s04-gamepad-open`'s takeoff) |
| An invalid destination | `s09-pad-edges-open` (`pad cross`: a point off the floor gives no order, the edit is kept, a genuine Stop ends it); `s04-gamepad-open` (a climb beyond the movement left shown refused and refused on Confirm) | edges: those checks pass, both stacks; `s04-gamepad-open` passes, both stacks (`s17-s4e`) |
| A required check | `s09-pad-pilot-open` (`pad order VerticalOnly`: the climb's Fly check rolled once on Confirm; `pad held failure`); `s07-pad-open` (`pad panel`, `pad same poll`) | pass, both stacks; `s07-pad-open` see below |
| Cancellation | `s09-pad-*` (`pad cursor`: free cancel; `pad pending`; `pad forced close`; `pad fresh vertical`); `s04-gamepad-open` (Decline) | pass, both stacks |
| Landing | `s09-pad-flight-open`, `s09-pad-pilot-open` (`pad landing`); `s09-pad-edges-open` (`pad short land`, `pad moving land`); `s09-pad-supersede-open` (`pad waiting: land`) | pass, both stacks, except `pad moving land` (blocked; its ledger not shown, below) |

The Sprint 7 and 9 pad cells had last run on 2026-12-16/17. In `s17-s3s4a` (`1776e5c`, attempt 1) they failed on both
stacks on expectations older than rules 0.1.5 shipped: Wings climbs cost twice the rise (`74875ce3`), a height change
moves on game time and settles its earned share (`795bbbbd`), a refused Land keeps the legal glide (`6ac3fbd2`), and the
controller's native-move refusal was reworded (`be2d3b15`). `f2d3aa98` reads them with those rules (prices, the
vertical order's own settlement, readings after the height settles, the moving refusal's budget, the moving landing's
own settlement record; the moving landing no longer reconciles the glide's walked and residual fields, which are no
longer the last record, and is judged by its spend against walk, earned height and landing). Attempt 2, `s17-s4b`
(`f2d3aa98`):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s09-pad-flight-open` | pass · `20261227T064109Z` | pass · `20261227T064314Z` |
| `s09-pad-pilot-open` | pass · `20261227T064540Z` | pass · `20261227T064748Z` |
| `s09-pad-edges-open` | fail · `20261227T065018Z` (failed: pad moving land) | fail · `20261227T065223Z` (failed: pad moving land) |
| `s09-pad-supersede-open` | fail · `20261227T065448Z` (failed: pad moving refusal) | fail · `20261227T065648Z` (failed: pad moving refusal) |
| `s07-pad-open` | fail · `20261227T065912Z` (failed: pad unseen confirm) | pass · `20261227T070106Z` |

Blocked after two attempts (the corrections their readings point to are committed in `e55ce48`, not run):

- `pad moving refusal`: Land refused at 5.22 and 5.25 m ("not enough movement left"); the order then went on to its
  shown 6.0 m and point and charged its quote (4.745 m), as `6ac3fbd2`'s kept glide does. The check still expected the
  climb to stop at Y. The behaviour shown is the shipped rule; the cell has not passed under it.
- `pad moving land: descent`: every reading matches (landed, the landing at its shown 1.75 m price, spend within 0.01 m of
  walk + earned height + landing), but its precondition failed: the trial began at 10.6 m left, not 12, because the setup
  climb was still charging on game time. Those readings were judged without the glide's own account: the check kept only
  the last settlement line, which the landing's replaces (Codex round 14, R13-F1). The ledger is restored
  (`MovingLandLedger`: one glide account and one landing account, the glide reconciled with no residual and its walk equal to
  the game's walk debit, the landing at its shown price, the whole debit explained to 2 mm; tested offline with missing,
  duplicate, residual and 0.10 m unexplained-debit cases), but the retained readings of `s17-s3s4a` and `s17-s4b` do not hold
  the glide's account, so the ledger is **not shown** for either direction. The ascent's earlier passes, counted without
  it, are withdrawn. The cell stays blocked; no further attempt.
- `s07-pad-open` with Flight alone, `pad unseen confirm`: its descent, blank and refused-then-affordable cases are only
  shown and then carried out once, as required; the takeoff case's precondition failed (1.5 s after Land the flyer, 3 m
  up, was still landing on game time). It passes with Call of the Wild.

`s17-s4d` (`026bb307`): attempt 1, both cells failed:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-pad-realtime-open` | fail · `20261227T071631Z` (failed: pad realtime) | fail · `20261227T071811Z` (failed: pad realtime) |
| `s04-gamepad-open` | fail · `20261227T072019Z` (failed: gamepad combat) | fail · `20261227T072259Z` (failed: gamepad combat) |

- `s17-pad-realtime-open`: the flight mode opened (Flight alone) or not (Call of the Wild), and no aim started.
- `s04-gamepad-open`: the climb and the landing were read while still moving on game time (3.89 m of 4.0 m, then 2.68 m), and the climb's expected price was the pre-0.1.5 one (1 m of movement per metre; the plan showed 6.6 ft for 1 m). Its refused climb passed.

`s17-s4e` (`efbe63b3`), attempt 2 (the flyer alone selected; the gamepad cell read with twice the rise and after the motion ends):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-pad-realtime-open` | fail · `20261227T073910Z` (failed: pad realtime) | fail · `20261227T074052Z` (failed: pad realtime) |
| `s04-gamepad-open` | pass · `20261227T074253Z` | pass · `20261227T074538Z` |

`s04-gamepad-open` covers, on both stacks, the free takeoff by D-pad up and Confirm, a climb beyond the movement left shown refused and refused on Confirm, D-pad down recovering it and Confirm spending exactly its quote (twice the rise), the land button landing for its shown cost on the next turn, Decline cancelling a plan and closing the mode, and the closes forced by windows, layers, a changed flyer and disabling Flight. The real-time pad order stays uncovered by a passing cell. (`s17-s4c` stopped at its gate: the new cell did not compile; nothing was launched.)

## Round 14 corrections, natively

Codex round 14's verdict rules for the disable cell (R13-F2) and the pad passage (R13-F3), run as new versions of those
cells: two attempts each, both stacks. `s17-r14a` (`1b24df0b`), attempt 1:

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-disable-open` | fail · `20261227T084311Z` (failed: disable realtime) | fail · `20261227T084517Z` (failed: disable realtime) |
| `s17-pad-passage` | fail · `20261227T084745Z` (failed: pad passage) | fail · `20261227T084919Z` (failed: pad passage) |

- `disable teleport pin` passes the new rule on both stacks: the aim pinned at 6.22 m when Flight was disabled (its pinned
  mode read then), no pin while disabled or after enabling (read before the harness clears any input), the flyer landed,
  a takeoff worked, and the unpinned cast succeeded at its point at 0.5 m.
- `disable realtime` failed the new rule: after the disable the flyer moved 2.29 m, with a `UnitAttack` command of the game's
  own. The rule judged raw movement, so it could not tell the interrupted order from the party AI's attack.
- `pad passage`: the game's cursor, ray-cast to the floor at the confirmation, was in the back room 0.89 m from the lab's
  point, and Flight's point was 3 mm from it; the flyer ended 0.02-0.03 m from both. It crossed the line of the lab's doorway
  point 1.55-1.60 m from that point, outside the 0.75 m half-width. That point (TV3) is an estimate, so the reading does not
  show whether the flyer went through the intended opening or another. (The planner's record of a lowest 1.10 m at 2.37 m
  along the route is its altitude cap for the course, not an identification of the opening.)

`s17-r14b` (`007522ce`), attempt 2 (the paced order judged by progress toward its own point, with positions and command
targets recorded; the doorway judged by the low lintel walked under between the rooms):

| Scenario | Flight alone | With Call of the Wild |
|---|---|---|
| `s17-disable-open` | pass · `20261227T090451Z` | pass · `20261227T090700Z` |
| `s17-pad-passage` | fail · `20261227T090929Z` (failed: pad passage) | fail · `20261227T091103Z` (failed: pad passage) |

- `disable realtime` passes on both stacks: Flight disabled with the paced override on (0.66); afterwards no override, no
  flight leg, no move command; the flyer landed and moved 2.2-2.4 m toward the opponent under the game's `UnitAttack at
  Kobold`, away from the order's point (its distance to that point grew from 3.9 to 6.0 m, and to 5.7 m with Call of the Wild); enabled
  again, a takeoff to 0.5 m. Codex round 15 (R13-F2) found that this rule, net progress between three positions, could
  hide an order that ran on toward its point before the attack moved the flyer away. The rule now judges every 0.1 s sample
  of the disabled interval (no sample nearer the order's point by 0.3 m, no move command at any sample; tested offline with
  an order that runs on and then an attack that moves away, which fails). These records hold only the three positions, so
  the paced order's **cancellation is not shown**; its override removal, landing and recovery are. The cell's two attempts
  under the new rules are used; it is not run again. The teleport pin, hovering and the flight order pass on both stacks.
- `pad passage` fails again, and is **blocked after two attempts** under the new rules. The independent cursor
  measurement holds (in the back room, 0.89-0.92 m from the lab's point; Flight's point 5-9 mm from the cursor's; the flyer
  0.003-0.03 m from the order and the cursor), and the flyer crossed from the common room into the back room, but the lab's
  upward probe found no overhead at any sample (why is not established), so the passage through the doorway itself is
  **not shown** by an independent observation. The product's own messages say the course landed before the low passage
  and walked through it; that is the product's account, not the lab's. The cell and the offline tests now use one
  traversal rule (`DoorwayCrossing.Traversal`, Codex rounds 15 and 16, R13-F3): the crossing of the line between the rooms
  toward the back room within 0.75 m of the doorway point, and a low lintel walked under on the ground within 1 m of that
  crossing; a path round the opening 3 m sideways with the very observations of a valid traversal, a path round it with a
  low overhead elsewhere, a path without a crossing, a path with no lintel observed and one under the lintel only while
  airborne all fail. The doorway point being an estimate, these readings stay unshown, not shown as a bypass.

## The private handoff (R2-F12)

The owner's handoff stays outside the repository by rule (it carries machine paths and the owner's practice notes). What it
holds as submitted for round 4, so that its contents can be checked without publishing it:

| File | Bytes | SHA-256 | What it holds |
|---|---|---|---|
| `SPRINT_17_HANDOFF_2026-12-24.md` | 45439 | `c6cce8a6f72a6cb47f3df2ec6923b0dce46050b3cb4d03d1760a2ea8923b15a8` | At the top: the owner's decisions R29 (b) and Q4 (b), with the questions as they were put. Then the round-2 and round-3 status per finding with the blocks and commits; the status by owner item on `f5477ae`; R44, R45 and R46 in four lines each (cause, fix, test, cell); every block with its commit, runs and launch failures; the cells blocked after two attempts with their last readings; R49 and R50 dispositions; the frozen package with its hashes. |
| `SPRINT_17_PRACTICE_2026-12-25.md` | 3377 | `8e86f5ec576e069a38f6b16c225830e781bfef6887bb0a38d7dfaed14893566e` | The shorter practice sheet for `f5477ae` (44 lines; the sheet of 2026-12-24 had 49): only checks the lab could not show, each with what to do and what to expect, then three known issues that are not the player's error. |

The frozen package it names is the one above: `f5477ae`, ZIP `b7c400f7...` (the full hash in "The candidate").

The practice sheet's checks, by title, with why each is on the sheet and whether it gives an action and an expected result
(read from the sheet when this section was generated):

| # | Check | Why it is the owner's | Action | Expected |
|---|---|---|---|---|
| 1 | Shift on your own wizard | item 5; fails in the lab on CotW only, where its pin hides behind the flyer | yes | yes |
| 2 | The arch on the flyer's turn, on the Fly spell | item 9; with Wings the lab passes on both stacks, block `s17-r5a`; with the spell: passes with Call of the Wild in `s17-r7a`; on Flight alone not shown in `s17-r5a`, `s17-r6b` and `s17-r7a`, the turn passed or no route was found; failed in `s17-r6a` on `d5b7fc2`, that commit's own regression, fixed in `0270fe9` | yes | yes |
| 3 | Reverse while moving, by pad | item 6; the click reversal passes in the lab, the pad is blocked | yes | yes |
| 4 | A failed sharp turn, then real time | item 7; the lockout's second half is blocked in the lab | yes | yes |
| 5 | Knocked out while airborne | the fallen wing hit is blocked in the lab | yes | yes |
| 6 | Leave an area from open sky | item 3, exploration; the lab's click hits the ground beside the exit | yes | yes |

Revised after round 4: the sill with the pilot on, which the lab never reached on `f5477ae` and which passes on both stacks
in `s17-r4a`, is listed apart on the sheet as "shown in the lab since this candidate" (optional for this ZIP), so the
numbered checks are only those the lab still cannot drive. The arch turn passes in the lab with Wings on both stacks
(`s17-r5a`), so its practice entry is scoped to the Fly spell: it passes with Call of the Wild in `s17-r7a`; on Flight alone
it is not shown in `s17-r5a`, `s17-r6b` and `s17-r7a` (the turn passed, or no route was found), and failed in `s17-r6a` on
`d5b7fc2` (that commit's own regression, fixed in `0270fe9`).

R50 as the handoff disposes of it, each with its reason:

- **R32:** done (`d2633d73`): both support checks cast from one height. Not done: the cell that hovers at the offered limit at
  several points. It needs no new fixture (the tavern's sill and arch serve); it was not built because the round's native
  attempts went to R44-R48 and then to the reviews' findings. Carried to the final checkpoint as a gap. Round 2's placement
  prediction (R2-F1) is a separate question and is restored.
- **R35:** not done: Shift with Flight disabled and by a class caster needs a fixture party member with Shift by class
  (the party has two members, neither with it); requested from the owner.
- **R37:** not done: an exit between two local areas needs a fixture area with one, and the open-sky exit click does not
  reach the exit (blocked after two attempts: the pointer meets a stair and the ground).
- **R41:** done (`94d87557`); round 2's stricter predicate passed 4 of 4 in `s17-r2a`, but round 3 found the live hold at the
  Stop unrecorded, so those readings are not shown under the corrected cell (above). The corrected cell passes on both stacks in
  `s17-r4a`.
- **R42:** not done: needs a fixture save with six party members (two Wings, one Fly caster with Shift by class, three
  walkers); requested from the owner.
- **R43, the lifecycle matrix's rules** (`LIFECYCLE-MATRIX.md`, eight states by ten events). Tested offline: the two rules
  fixed from it, gap 1 (a party AI command does not end a course or height change: `HeightChangeEnds.EndsByCommand`,
  `HeightChangeEndsTests`) and gap 3 (no wing-hit roll for a flyer the hit left dead or unconscious: `WingHitRules.RollsAtResolve`,
  `WingHitRulesTests`, from round 4); the lockout's round rules (`RealTimeRulesTests`, `CoreRulePropertyTests`); the gather's
  bounded hold and pause (`ExitGatherTests`); the teleport pin's range (`RealTimeRulesTests`). Flight's own behaviour in the
  other gaps, each with its coverage or the reason it has none:
  - gap 2, Flight's leg or course stage kept while a knocked-out flyer cannot move: no offline test (decided in the native
    leg tick against the game's command list); its native cell is the knock-out in combat, blocked after two attempts;
  - gap 4, Flight's disable clearing the cross-mode lockout and keeping the turn's travel record (`FlightPilot`): the clear
    is native, not separated into a rule, so it has no offline test; the S17-3 disable cell has no lockout state (its
    precondition, "lockout taken", is blocked after two attempts);
  - gap 5, a course in its walk not saved and a save refused while airborne. Final status: the airborne refusal is the
    motion writer's cell (passes with Call of the Wild; blocked on Flight alone, R13-F5). The grounded walk of a planned
    course (landed before a low passage, walking under it) is **untested**: no save trial was built for it in S17-2, whose
    cells are airborne states, and none of their refusals is evidence for it. By the code path, Flight checks a save only
    while it owns a flight (`FlightPersistence.Preflight` returns early when no flyer is airborne), so with the walker the
    only flyer, nothing of Flight's would refuse it and the course (its walk and anything after) is not part of the save:
    a reload would leave the character on the ground wherever the save was made, the course gone. Not observed natively;
    the owner's practice sheet keeps "save only at rest";
  - gaps 6 and 7, Flight's exit gather against combat start and the before-exit autosave: no test (the open-sky exit cell
    is blocked after two attempts; the tavern gather passes);
  - gap 8, the teleport pin's lifetime against Wings off, combat or death (`PointTeleports`): no test; low risk, the pin is
    read only at a teleport's delivery;
  - gap 9, a held passage against Stop: covered natively by the held second click (passes on both stacks in `s17-r4a`,
    `s17-r5a` and `s17-r6b`). A held passage and a height change against a mode switch (the matrix: the descent, or the
    height change, stops): no offline test, because the switch is handled in the native mode-change path rather than a
    rule; no native cell, because no lab cell switches modes during a held passage or a height change, and one that does was
    not built this round.
- **R43:** partly. The knock-out in combat is blocked after two attempts (the fight ended within the cell's wait; combat and
  stage at the decisive hit are recorded from `1a7cf7a` for any later attempt). The fallen flyer's wing hit is blocked (no
  fight joined). No cell has the party AI command a flyer during a course: it needs the game's own AI to choose that command
  while a course runs, and a command marked as the AI's by the lab would test the mark, not the AI; no lawful trigger was
  found, so it is not built. The two `40b31b8` rules are tested offline (above); natively, neither has a passing reading:
  the fallen flyer's wing hit is blocked after two attempts, and the party AI command during a course has no cell.

## Every run of the three passes

| Scenario | Stack | Pass 1 | Pass 2 | Pass 3 |
|---|---|---|---|---|
| `s16-orders-open` | FA | **fail**: orders lockout · 20261225T152233Z | **fail**: orders lockout · 20261225T184932Z | **fail**: orders lockout · 20261225T221451Z |
| `s16-orders-open` | CotW | **fail**: orders lockout · 20261225T165819Z | **fail**: orders lockout · 20261225T202423Z | **fail**: orders lockout · 20261225T235008Z |
| `s16-attack-open` | FA | pass · 20261225T152436Z | pass · 20261225T185135Z | pass · 20261225T221654Z |
| `s16-attack-open` | CotW | pass · 20261225T170042Z | pass · 20261225T202647Z | pass · 20261225T235232Z |
| `s16-attack-cells-open` | FA | **fail**: attack moving, attack spent · 20261225T152600Z | **fail**: attack moving, attack spent · 20261225T185257Z | **fail**: attack moving, attack spent · 20261225T221817Z |
| `s16-attack-cells-open` | CotW | **fail**: attack moving, attack spent · 20261225T170227Z | **fail**: attack moving, attack spent · 20261225T202836Z | **fail**: attack moving, attack spent · 20261225T235419Z |
| `s16-indoor` | FA | launch failed · 20261225T152914Z<br>**fail**: indoor arch turn · 20261225T152933Z | **fail**: indoor arch turn · 20261225T185610Z | **fail**: indoor arch turn · 20261225T222130Z |
| `s16-indoor` | CotW | **fail**: indoor arch turn · 20261225T170601Z | **fail**: indoor arch turn · 20261225T203211Z | **fail**: indoor arch turn · 20261225T235753Z |
| `s16-attack-indoor` | FA | pass · 20261225T153134Z | pass · 20261225T185816Z | pass · 20261225T222335Z |
| `s16-attack-indoor` | CotW | pass · 20261225T170826Z | pass · 20261225T203433Z | pass · 20261226T000013Z |
| `s16-attack-indoor-cap` | FA | not shown: attack indoor doorway high · 20261225T153256Z | not shown: attack indoor doorway high · 20261225T185939Z | not shown: attack indoor doorway high · 20261225T222459Z |
| `s16-attack-indoor-cap` | CotW | not shown: attack indoor doorway high · 20261225T171010Z | not shown: attack indoor doorway high · 20261225T203616Z | not shown: attack indoor doorway high · 20261226T000156Z |
| `s16-teleport-open` | FA | pass · 20261225T153424Z | launch failed · 20261225T190106Z<br>pass · 20261225T190126Z | pass · 20261225T222626Z |
| `s16-teleport-open` | CotW | **fail**: teleport shift · 20261225T171158Z | **fail**: teleport shift · 20261225T203805Z | **fail**: teleport shift · 20261226T000345Z |
| `s16-realtime-open` | FA | pass · 20261225T153621Z<br>pass · 20261225T165322Z | pass · 20261225T190322Z<br>pass · 20261225T201921Z | pass · 20261225T222823Z<br>launch failed · 20261225T234446Z<br>pass · 20261225T234508Z |
| `s16-realtime-open` | CotW | pass · 20261225T171418Z<br>pass · 20261225T184002Z | pass · 20261225T204024Z<br>pass · 20261225T220520Z | pass · 20261226T000604Z<br>pass · 20261226T013539Z |
| `s16-winghit-open` | FA | launch failed · 20261225T153845Z<br>pass · 20261225T153904Z | pass · 20261225T190546Z | pass · 20261225T223047Z |
| `s16-winghit-open` | CotW | pass · 20261225T171702Z | pass · 20261225T204308Z | pass · 20261226T000848Z |
| `s16-bounce-open` | FA | pass · 20261225T154041Z | pass · 20261225T190723Z | pass · 20261225T223224Z |
| `s16-bounce-open` | CotW | pass · 20261225T171900Z | pass · 20261225T204505Z | pass · 20261226T001045Z |
| `s16-passage-turn` | FA | **fail**: passage sill · 20261225T154224Z | **fail**: passage setup · 20261225T190908Z | **fail**: passage setup · 20261225T223409Z |
| `s16-passage-turn` | CotW | **fail**: passage sill · 20261225T172105Z | **fail**: passage sill · 20261225T204711Z | **fail**: passage sill · 20261226T001251Z |
| `s16-passage-turn-off` | FA | pass · 20261225T154506Z | pass · 20261225T191229Z | launch failed · 20261225T223730Z<br>pass · 20261225T223750Z |
| `s16-passage-turn-off` | CotW | pass · 20261225T172403Z | pass · 20261225T205010Z | pass · 20261226T001555Z |
| `s16-gather` | FA | launch failed · 20261225T154756Z<br>launch failed · 20261225T154816Z<br>pass · 20261225T154836Z | pass · 20261225T191513Z | pass · 20261225T224033Z |
| `s16-gather` | CotW | pass · 20261225T172704Z | pass · 20261225T205309Z | pass · 20261226T001901Z |
| `s16-gather-open` | FA | **fail**: gather carried · 20261225T155004Z | **fail**: gather carried, gather ordinary · 20261225T191641Z | **fail**: gather carried · 20261225T224201Z |
| `s16-gather-open` | CotW | **fail**: gather carried · 20261225T172852Z | **fail**: gather carried · 20261225T205459Z | **fail**: gather carried, gather ordinary · 20261226T002049Z |
| `s16-configs-open` | FA | pass · 20261225T155221Z | **fail**: configs setup · 20261225T191858Z | pass · 20261225T224418Z |
| `s16-configs-open` | CotW | pass · 20261225T173135Z | **fail**: configs setup · 20261225T205736Z | **fail**: configs setup · 20261226T002429Z |
| `s16-orders-spell-open` | FA | **fail**: orders lockout · 20261225T155412Z | **fail**: orders lockout · 20261225T192010Z | **fail**: orders lockout · 20261225T224609Z |
| `s16-orders-spell-open` | CotW | **fail**: orders failed, orders lockout, orders refused · 20261225T173346Z | **fail**: orders lockout · 20261225T205908Z | **fail**: orders lockout · 20261226T002634Z |
| `s16-attack-spell-open` | FA | launch failed · 20261225T155623Z<br>pass · 20261225T155642Z | pass · 20261225T192220Z | launch failed · 20261225T224820Z<br>pass · 20261225T224839Z |
| `s16-attack-spell-open` | CotW | pass · 20261225T173617Z | pass · 20261225T210140Z | pass · 20261226T002916Z |
| `s16-indoor-spell` | FA | **fail**: indoor arch turn · 20261225T155813Z | **fail**: indoor arch turn · 20261225T192349Z | **fail**: indoor arch turn · 20261225T225008Z |
| `s16-indoor-spell` | CotW | **fail**: indoor arch turn · 20261225T173809Z | **fail**: indoor arch turn · 20261225T210329Z | **fail**: indoor arch turn · 20261226T003117Z |
| `s16-teleport-spell-open` | FA | pass · 20261225T160023Z | pass · 20261225T192553Z | pass · 20261225T225210Z |
| `s16-teleport-spell-open` | CotW | **fail**: teleport shift · 20261225T174036Z | **fail**: teleport shift · 20261225T210556Z | **fail**: teleport shift · 20261226T003350Z |
| `s16-realtime-spell-open` | FA | pass · 20261225T160220Z<br>pass · 20261225T165548Z | pass · 20261225T192750Z<br>pass · 20261225T202146Z | **fail**: realtime pace · 20261225T225405Z<br>pass · 20261225T234731Z |
| `s16-realtime-spell-open` | CotW | pass · 20261225T174256Z<br>pass · 20261225T184248Z | pass · 20261225T210816Z<br>pass · 20261225T220806Z | pass · 20261226T003619Z<br>pass · 20261226T013909Z |
| `s16-attack-indoor-spell` | FA | pass · 20261225T160451Z | pass · 20261225T193026Z | pass · 20261225T225637Z |
| `s16-attack-indoor-spell` | CotW | pass · 20261225T174553Z | pass · 20261225T211114Z | pass · 20261226T003925Z |
| `s16-attack-indoor-cap-spell` | FA | not shown: attack indoor doorway high · 20261225T160618Z | not shown: attack indoor doorway high · 20261225T193154Z | not shown: attack indoor doorway high · 20261225T225804Z |
| `s16-attack-indoor-cap-spell` | CotW | not shown: attack indoor doorway high · 20261225T174741Z | not shown: attack indoor doorway high · 20261225T211301Z | not shown: attack indoor doorway high · 20261226T004121Z |
| `s15-direct-open` | FA | pass · 20261225T160752Z | pass · 20261225T193328Z | pass · 20261225T225938Z |
| `s15-direct-open` | CotW | pass · 20261225T174936Z | pass · 20261225T211456Z | pass · 20261226T004325Z |
| `s15-formation-open` | FA | **fail**: formation off, formation on · 20261225T160958Z | **fail**: formation off, formation on · 20261225T193534Z | **fail**: formation off, formation on · 20261225T230143Z |
| `s15-formation-open` | CotW | **fail**: formation off, formation on · 20261225T175202Z | **fail**: formation off, formation on · 20261225T211721Z | **fail**: formation off, formation on, formation take · 20261226T004600Z |
| `s15-pad-open` | FA | **fail**: moving pad · 20261225T161142Z | **fail**: moving pad · 20261225T193720Z | **fail**: moving pad · 20261225T230329Z |
| `s15-pad-open` | CotW | **fail**: moving pad · 20261225T175409Z | **fail**: moving pad · 20261225T211928Z | **fail**: moving pad · 20261226T004816Z |
| `s15-pose-open` | FA | pass · 20261225T161440Z | launch failed · 20261225T194017Z<br>pass · 20261225T194037Z | pass · 20261225T230628Z |
| `s15-pose-open` | CotW | pass · 20261225T175727Z | pass · 20261225T212245Z | pass · 20261226T005143Z |
| `s15-turn-wings-open` | FA | pass · 20261225T161621Z | pass · 20261225T194218Z | pass · 20261225T230816Z |
| `s15-turn-wings-open` | CotW | pass · 20261225T175931Z | pass · 20261225T212449Z | pass · 20261226T005358Z |
| `s15-turn-wings-pilot-open` | FA | pass · 20261225T161934Z | pass · 20261225T194530Z | pass · 20261225T231128Z |
| `s15-turn-wings-pilot-open` | CotW | pass · 20261225T180305Z | pass · 20261225T212823Z | pass · 20261226T005746Z |
| `s15-turn-spell-open` | FA | pass · 20261225T162131Z | pass · 20261225T194726Z | pass · 20261225T231326Z |
| `s15-turn-spell-open` | CotW | pass · 20261225T180523Z | pass · 20261225T213042Z | pass · 20261226T010015Z |
| `s15-turn-spell-pilot-open` | FA | pass · 20261225T162320Z | pass · 20261225T194915Z | pass · 20261225T231519Z |
| `s15-turn-spell-pilot-open` | CotW | pass · 20261225T180734Z | pass · 20261225T213254Z | pass · 20261226T010234Z |
| `s13-fly-descent-open` | FA | pass · 20261225T162511Z | pass · 20261225T195105Z | pass · 20261225T231709Z |
| `s13-fly-descent-open` | CotW | pass · 20261225T180945Z | pass · 20261225T213506Z | pass · 20261226T010454Z |
| `s13-fly-descent-turn-open` | FA | pass · 20261225T162842Z | launch failed · 20261225T195436Z<br>pass · 20261225T195456Z | pass · 20261225T232040Z |
| `s13-fly-descent-turn-open` | CotW | pass · 20261225T181339Z | pass · 20261225T213859Z | pass · 20261226T010856Z |
| `r01-floor-pairs` | FA | **fail**: floor pair · 20261225T163051Z | pass · 20261225T195711Z | pass · 20261225T232255Z |
| `r01-floor-pairs` | CotW | pass · 20261225T181611Z | pass · 20261225T214131Z | pass · 20261226T011138Z |
| `r01-floor-guard` | FA | pass · 20261225T163251Z | pass · 20261225T195910Z | pass · 20261225T232453Z |
| `r01-floor-guard` | CotW | pass · 20261225T181832Z | pass · 20261225T214352Z | pass · 20261226T011407Z |
| `s17-lifecycle` | FA | launch failed · 20261225T163450Z<br>not shown: lifecycle fallen wing hit · 20261225T163509Z | launch failed · 20261225T200107Z<br>not shown: lifecycle fallen wing hit · 20261225T200127Z | not shown: lifecycle fallen wing hit · 20261225T232651Z |
| `s17-lifecycle` | CotW | not shown: lifecycle fallen wing hit · 20261225T182053Z | not shown: lifecycle fallen wing hit · 20261225T214613Z | not shown: lifecycle fallen wing hit · 20261226T011637Z |
| `s17-cost-open` | FA | launch failed · 20261225T163749Z<br>pass · 20261225T163809Z | pass · 20261225T200406Z | pass · 20261225T232931Z |
| `s17-cost-open` | CotW | pass · 20261225T182353Z | pass · 20261225T214913Z | pass · 20261226T011947Z |
| `s17-attack-repeat-open` | FA | not shown: attack repeat player · 20261225T163946Z | not shown: attack repeat player · 20261225T200544Z | not shown: attack repeat player · 20261225T233110Z |
| `s17-attack-repeat-open` | CotW | not shown: attack repeat player · 20261225T182603Z | not shown: attack repeat player · 20261225T215112Z | not shown: attack repeat player · 20261226T012156Z |
| `s15-hover-write` | FA | pass · 20261225T184546Z | pass · 20261225T221105Z | pass · 20261226T014226Z |
| `s15-hover-write` | CotW | pass · 20261225T184718Z | pass · 20261225T221238Z | pass · 20261226T014424Z |
| `s15-hover-read` | FA | pass · 20261225T184629Z | pass · 20261225T221149Z | pass · 20261226T014322Z |
| `s15-hover-read` | CotW | pass · 20261225T184822Z | pass · 20261225T221341Z | pass · 20261226T014542Z |
