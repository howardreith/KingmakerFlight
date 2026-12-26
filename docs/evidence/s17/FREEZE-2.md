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

Of the failed verdicts, 14 or 16 a pass are runs whose checks all passed or were not shown:
- the four not-shown cells (`s16-attack-indoor-cap`, its `-spell` variant, `s17-lifecycle`, `s17-attack-repeat-open`)
  on both stacks: the scenario status is "failed" when a check is not shown;
- the reversal runs (`s15-turn-*`), on the lab's Sprint 15 evidence rules. See item 6 and, run by run, "The reversal
  verdicts by run".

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
| 6 · move again on the same turn | **Not met.** Stable passes: again, wobble, onward, next turn, and every check of the four reversal cells (S16-03, all 24 runs: Wings and spell, pilot on and off, the native outbound `inTime`, `late` and `untaken` samples, the moving turn). The lab's Sprint 15 verdict still fails on those runs, on two rules: the reversal was charged 0.01–0.18 m over its quote on arrival in 15 of 24 runs (Q4, the owner's decision), and in the native `inTime` sample the quote exceeds the walk plus the climb by 0.34–0.41 m in all 6 Wings runs (the rule allows 0.2 m; not diagnosed). Stable fails: the lockout's "taken" half (blocked), no movement left (`attack spent`, also in 0.1.5), the moving pad (blocked). Unstable: `orders failed` and `orders refused` on CotW with the spell, pass 1 only: the lab's forced low roll did not apply (a natural 20 succeeded). | Wings and Fly · both stacks · turn-based · S16-01..05 |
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
  change.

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
on the moving climb handoff, a rule this table does not reconcile.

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
| 2 | FA | `20261225T194726Z` | `s15-turn-spell-open` | pass | fail | not reconciled here: Sprint 15 evidence: missing or stale moving climb handoff | - | 0 |
| 2 | FA | `20261225T194915Z` | `s15-turn-spell-pilot-open` | pass | fail | unverified combat reversal (paid<=offer (Q4)) | unverified combat reversal (paid<=offer (Q4)): paid 6.804 offer 6.624 over 0.180 | 5 |
| 2 | CotW | `20261225T212449Z` | `s15-turn-wings-open` | pass | fail | unverified in-time default redirect (walk+2 vs price) | unverified in-time default redirect (walk+2 vs price): walk 3.097 + 2 - price 4.732 = 0.366 (allowed 0.2); unverified native outbound untaken (drift): drift=0.1219; unverified native outbound untaken (heldTime): heldTime=0.0400 s; unverified native outbound untaken (heldDebit): heldDebit=0.0400 s | 108 |
| 2 | CotW | `20261225T212823Z` | `s15-turn-wings-pilot-open` | pass | pass | - | - | 0 |
| 2 | CotW | `20261225T213042Z` | `s15-turn-spell-open` | pass | fail | not reconciled here: Sprint 15 evidence: missing or stale moving climb handoff | - | 0 |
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
- **Q4** (the owner's decision): 15 of 24 reversals charged 0.01–0.18 m over the approved price on arrival. The existing
  ceiling is unchanged.
- **The native `inTime` price gap**: in all six Wings samples the return's quote is 0.34–0.41 m higher than the measured
  walk plus the climb (the record uses native movement time). The cause is not proven.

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
  station, about 1 ms for 28 quotes): its timing does not measure a routed quote. Before and after R44 (continuation 2 blocks, the exploration
  sill on CotW): cap samples on the same 5.21 m route 171 before, 102 after; on the pictured route 332 before, 87 after. The original refusal's site (pass 1 of `4ec97f8`) cannot be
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

## The private handoff (R2-F12)

The owner's handoff stays outside the repository by rule (it carries machine paths and the owner's practice notes). What it
holds as submitted for round 3, so that its contents can be checked without publishing it:

| File | Bytes | SHA-256 | What it holds |
|---|---|---|---|
| `SPRINT_17_HANDOFF_2026-12-24.md` | 32032 | `0e53c5e7de9fde45aeb00a34cb21a315557c3367839c7995681db430e565d06c` | At the top: the owner's decisions R29 (b) and Q4 (b), with the questions as they were put. Then the round-2 status per finding (R2-F1 to F12) with blocks `s17-r2a` to `s17-r2c`; the status by owner item on `f5477ae`; R44, R45 and R46 in four lines each (cause, fix, test, cell); every block with its commit, runs and launch failures; the cells blocked after two attempts with their last readings; R49 and R50 dispositions; the frozen package with its hashes. |
| `SPRINT_17_PRACTICE_2026-12-25.md` | 2811 | `bb63c234152dbb61cb0c2b1119f0b1ebac6a4f363264c3a8ff2c4e685842b158` | The shorter practice sheet for `f5477ae` (38 lines; the sheet of 2026-12-24 had 49). |

The frozen package it names is the one above: `f5477ae`, ZIP `b7c400f7...` (the full hash in "The candidate").

R50 as the handoff disposes of it:

- **R32:** done (`d2633d73`): both support checks cast from one height. The cell that hovers at the offered limit at several
  points was not built; the exploration and turn-based sills each order one level move at the limit. Round 2's placement
  prediction (R2-F1) is a separate question and is restored.
- **R35:** not done: Shift with Flight disabled and by a class caster needs a fixture party member with Shift by class
  (the party has two members).
- **R37:** not done: an exit between two local areas needs a fixture area with one, and the open-sky exit click does not
  reach the exit (blocked after two attempts: the pointer meets a stair and the ground).
- **R41:** done (`94d87557`); under round 2's stricter predicate (R2-F10) the held second click passed 4 of 4 in `s17-r2a`,
  and the passage scenario passes on both stacks in `s17-r2c`.
- **R42:** not done: needs a fixture save with six party members (two Wings, one Fly caster with Shift by class, three
  walkers); requested from the owner.
- **R43:** partly: the knock-out in combat is blocked under the stricter predicate (the fight ends within the cell's wait);
  the fallen flyer's wing hit is blocked (no fight joined); no cell yet has the party AI command a flyer during a course.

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
