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

Every pass is complete: each of the 39 scenarios on each stack (real time twice, the hover save as a writer and reader
pair) has a reading in all three passes.
No cell needed more than two retries. The first freeze's lost cells (two launch failures in a row) did not recur.

Of the failed verdicts, 14 or 16 a pass are runs whose checks all passed or were not shown:
- the four not-shown cells (`s16-attack-indoor-cap`, its `-spell` variant, `s17-lifecycle`, `s17-attack-repeat-open`)
  on both stacks: the scenario status is "failed" when a check is not shown;
- the reversal runs (`s15-turn-*`), on the lab's Sprint 15 evidence rules. See item 6.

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
| 3 · gather to leave | **Not met.** In the tavern every gather cell passes in all three passes on both stacks, "cancelled" and "carried" shown (on `4ec97f8` they were not shown). Under open sky "carried" fails in every pass. The scripted exit click finds the ground handler beside the exit, not the exit, so the game makes an ordinary move (a lab pointer fault, R47; not a reading of Flight). "Ordinary" is unstable (FA pass 2, CotW pass 3). | Wings · both stacks · exploration · S16-18 |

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
