# Sprint 17 · the frozen candidate `4ec97f8`, three passes

**Superseded for status by the second freeze, `f5477ae`: see [FREEZE-2.md](FREEZE-2.md)** (items 1, 2 and 10 met). This
page stays the record of the first freeze and of the blocks between the two.

Stage 4 of the Sprint 17 continuation: product and harness frozen at `4ec97f8`, the full matrix run three times on both
stacks, all three passes published here. Rule 1 is applied to the three passes together. An item is "Met" only when
every cell for it passed in all three passes. A cell whose reading differs between passes is unstable, and its item is
not met. "Not shown" names its precondition (rule 5). A fault that 0.1.5 also has is classified, not closed (rule 4).

Nothing after `4ec97f8` is in these passes. The lifecycle fixes in `40b31b8` (see [LIFECYCLE-MATRIX.md](LIFECYCLE-MATRIX.md))
have not been run.

## The candidate

- Commit `4ec97f81eb875583cad073ceca88122672acd43b`, version 0.1.5 (Info.json unchanged), the three defaults.
- DLL SHA-256 `16117d49f43bb84a7c806b064049daacfac9f8455f85a0fceb9da746d8c87855`; harness SHA-256
  `1899745237333f65a9344d6131704e383b67c84116e0aca02dc3c2484813a2b3`; package ZIP SHA-256
  `85b6290a18d283d71e635f465dce418addd1c646cb51aff508d249c6d69e4111` (lab-only, not published).
- Source gate before the passes: 814 behaviour tests, 7 build checks, 111 lab checks, all passing. No-launch preflight
  passed on both stacks.
- Every run: the guarded native gate, the disposable profile-isolated copy, fixture
  `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`; the copy restored and the protected inventory unchanged after
  every run. "CotW" is Call of the Wild 1.14.4c-2.1; "FA" is Flight alone.

| Pass | Started (UTC) | Finished (UTC) | Launched runs | Passed | Failed | Launch failures (each retried once) |
|---|---|---|---|---|---|---|
| 1 | 2026-12-24 19:00 | 2026-12-24 22:24 | 76 | 37 | 39 | 10 |
| 2 | 2026-12-24 22:24 | 2026-12-25 01:47 | 76 | 37 | 39 | 6 |
| 3 | 2026-12-25 01:47 | 2026-12-25 05:20 | 78 | 31 | 47 | 6 |

A launch failure is a game start that never reached the harness: no runtime result, the copy restored. Where both
attempts failed, that cell has no run in that pass:
- pass 1, FA: `s16-orders-spell-open` and `s16-attack-spell-open`;
- pass 2, FA: `s15-direct-open`, and the second `s16-realtime-open`.

The passes were not topped up with a fourth run. Those cells have two passes, not three.

"Passed" in the table above is the lab's verdict for the run. The per-run table below used to mark a run "pass" when
every check passed, which gave 40, 42 and 33 (the four hover-save runs of each pass aside). The difference is ten runs
whose checks all passed and whose verdict failed on the lab's Sprint 15 evidence rules. They are now marked in the
per-run table:

| Pass | Run | Scenario · stack | Lab verdict |
|---|---|---|---|
| 1 | `20261224T195621Z` | `s15-turn-spell-open` · FA | unverified combat reversal |
| 1 | `20261224T214141Z` | `s15-turn-spell-open` · CotW | unverified combat reversal |
| 1 | `20261224T214406Z` | `s15-turn-spell-pilot-open` · CotW | unverified combat reversal |
| 2 | `20261225T005105Z` | `s15-direct-open` · CotW | missing touchdown |
| 2 | `20261225T010302Z` | `s15-turn-wings-pilot-open` · CotW | unverified combat reversal |
| 2 | `20261224T231930Z` | `s15-turn-spell-open` · FA | unverified combat reversal |
| 2 | `20261225T010522Z` | `s15-turn-spell-open` · CotW | missing or stale moving climb handoff |
| 2 | `20261224T232119Z` | `s15-turn-spell-pilot-open` · FA | unverified combat reversal |
| 3 | `20261225T043443Z` | `s15-turn-wings-pilot-open` · CotW | unverified combat reversal |
| 3 | `20261225T025039Z` | `s15-turn-spell-open` · FA | unverified combat reversal |

Across the passes, 922 checks (scenario, stack and check name) ran. 844 read the same in every launched run of every
pass, and 78 did not. Of the 78, 48 are later checks missing from a run because an earlier check failed or held
(counted as a different reading); 30 were read in every run and differed.

## Status by owner item

| Owner item | Status on `4ec97f8` (three passes) | Scope |
|---|---|---|
| 2 · bouncing | **Met** (measured). Pelvis against the carrier 0.028–0.035 m peak to peak on all six runs (0.1.5: 0.117 m). The glide's look: owner check. | Wings · both stacks · S16-20 |
| 10 · usable indoor heights | **Met** in exploration: cap, order and keys pass in all three passes on both stacks and both sources. Controller, mixed slots and changed support not run. | both sources · both stacks · exploration · S16-13, -14 |
| 1 · the marker after a click | **Not met: incomplete.** Every marker cell that ran passed in all three passes, but the Fly-spell orders run on FA did not launch in pass 1 (two launch failures), so that cell has two passes. Look and lifetime: owner check. | Wings and Fly · both stacks · S16-19 |
| 8 · readable Fly decisions | **Not met: incomplete.** Combat log, tooltip parts and the six wing-hit cells passed in all three passes on both stacks. Only the spell's tooltip cell (FA, `s16-orders-spell-open`) has two passes, for the same launch failure. Font and legibility: owner check. | both sources · both stacks · turn-based and real time · S16-06..09 |
| 6 · move again on the same turn | **Not met.** Stable passes: again, wobble, failed check, refused, onward, next turn. Stable fail: no movement left (`attack spent`, also in 0.1.5). The reversal fails in every pass on both stacks. In 6 of the 10 failing runs (Flight's outbound with Ctrl) the test clicked before the preview allowed the order, and the product asked for the cost to be checked, which is its rule: a harness fault, but the cell still fails. In the other 4 (the native outbound sample `inTime`, a plain click with destination controls off) the outbound did not move the flyer 1.45 m within 4 s in 3 runs, and in 1 the return was charged 0.99 m against 6.16 m approved. Those 4 are not diagnosed. The turn-based passage cells (Stop, Stop in landing, unaffordable) did not run in the passes where the tavern's turn-based start held. | Wings and Fly · both stacks · turn-based · S16-01..05 |
| 4 · Acid Splash on an enemy | **Not met.** Stable passes: open sky (single click), indoors low, at the limit, through the doorway, in range, explicit, weapon, grounded, Stop, death, the repeat cell's "away" and "told" checks. Stable fails: an enemy moving away and no movement left (also in 0.1.5). The 20-click repeat cell fails in every pass: 16 of 20 clicks end unused, the action spent, and the "was not used" message shows every time. Its cause is not shown (R45): the grounded control kept Flight on and used the lab's click. Read after the passes: only one of the five directions casts, for flyer and walker alike; the end distances do not separate cast from not cast (pass 3 FA: the flyer's direction 1 ends nearer, 10.07 m flat and 10.11 m in 3D, and never casts; direction 3 ends at 10.14 m and casts); the game's stored path is empty at every click. `attack indoor doorway high` fails in every pass but is not shown in substance: the approach was already in range at the limit, so no hold was needed (the cell lacks a not-shown precondition). The real mouse indoors: owner check. | Wings and Fly · both stacks · turn-based · S16-10..12 |
| 9 · low passages | **Not met.** Stable passes: the exploration sill (one order, at most 0.08 m under the limit, the climb key reaches it; both stacks, both sources, all passes), the pictured land-and-walk (all 12 runs), the floor guard, the hover reader's high route. Unstable: the turn-based passage cells. In 7 of 12 runs the tavern's turn-based combat stayed at round 0 for 44 s, so door, Stop, redirect, unaffordable and sill did not run. The turn-based sill failed in the one FA run where it ran (pass 1, pilot off): the order was quoted and committed as one straight descent from 1.18 m to 1.11 m ("descending to 1.11 m on the way"; no course was planned), and about a second later a recheck of the remaining route stopped it ("higher airspace is unverified indoors"). The course text in that run's record is an earlier preview's note. Fail: the turn-based arch in every pass (the flyer's selection does not hold; owner check). | Wings and Fly · both stacks · exploration and turn-based · S16-15..17 |
| 5 · teleports | **Not met.** Stable passes: level, floor, party, control. Stable fails: Shift on CotW (owner check; the test's pin is hidden behind the flyer); range on CotW; the indoor-ceiling arrival (the indoor hit test returns no point under the pointer). Unstable: the pinned height and escape (FA pass 3; CotW passes 2 and 3) and range on FA (pass 3). In those runs Flight's teleport aim state was absent under the pointer three frames after the pointer was placed, so the gesture never raised the arrival, and the cast arrived at 2.5 m. Found after the passes: a lab artifact (see the diagnostic block). | Wings and Fly · both stacks · exploration · S16-21, -22 |
| 7 · real time with pause | **Not met.** Fixed and stable: Stop passes in all 23 runs (it failed in all 8 at `b71c642`); the takeoff passes in all 23. Stable passes: entry, orders, own attack and spell, exit, pause, rounds, modes, expiry, dispel, wing hit. Unstable: the CONTROLS pace example on CotW with the spell (fails on 3 of 6 runs; on each failure the Ctrl climb never took and a level order ran, as at `b71c642`). Stable fail: the lockout across a mode switch (blocked). FA has three real-time runs in pass 2 rather than four. | Wings and Fly · both stacks · real time · S16-23..25 |
| 3 · gather to leave | **Not shown / not met.** In the tavern the flyers land within 1 s of the exit order, so "cancelled" and "carried" report not shown, with that precondition. Under open sky, "carried" fails in every pass (the exit command starts no move). "Ordinary" is unstable on CotW (passes 2 and 3: the second flyer was not airborne when its height was read). The gather is on the practice sheet. | Wings · both stacks · exploration · S16-18 |

## Checks that differed between passes

Each line: scenario and stack, the check, the reading per pass, and the cause as far as the records show it. A cause marked
"harness" is a test fault. It still leaves the item not met on this candidate.

| Scenario · stack | Check | Pass 1 / 2 / 3 | Cause |
|---|---|---|---|
| `s15-turn-wings-open` · CotW, `s15-turn-spell-open` · CotW, `-pilot` variants · both | `direct reversal: Flight outbound`, then every later check of the run | P / P / F (and P / F / F for wings on CotW) | Harness: the outbound click came 0.45 s after the pointer moved; the preview took about 16 frames to allow it, and the product asked for the cost to be checked. |
| `s15-turn-wings-open` · CotW | `paid opposite edit`, `direct reversal: inTime` | P / – / – and F / – / – | Missing after the failure above in passes 2 and 3. In pass 1 the native sample `inTime` failed: its outbound did not move the flyer. Not diagnosed. |
| `s15-turn-wings-pilot-open` · CotW | `direct turn take` and its later cells | F / P / P | Pass 1: the reversal passed, but the flyer was still at 0.5 m afterwards rather than landed, so the moving-turn cells did not run. Not diagnosed. |
| `s15-formation-open` · CotW | `formation take` | F / P / F | The game's own tick interrupts both selected flyers after the selection swap (classified in Sprint 17, R38). |
| `s15-direct-open` · FA | `direct Wings before recognition: acquire` | P / not launched / F | Pass 3: the launch reached 0.5 m and had not finished in the window. Not diagnosed. |
| `r01-floor-pairs` · FA | `floor pair: seam` | F / P / P | Pass 1 only; the record holds start and target only. Not diagnosed. |
| `s16-passage-turn`, `-off` · both | `passage setup` and every later check | mixed (7 of 12 runs held) | Fixture: the tavern's turn-based combat stayed at round 0 with no current unit for 44 s. |
| `s16-passage-turn-off` · FA | `passage sill` | F / – / – | Product: a straight order the quote accepted was stopped by a recheck of the same route (see item 9 and R44 below). One run. |
| `s16-indoor-spell` · CotW | `indoor arch turn` | P / F / F | The flyer's selection does not hold (the turn passes to Baron first); owner check. |
| `s16-gather-open` · CotW | `gather ordinary` | P / F / F | The second flyer was not airborne when read. Not diagnosed. |
| `s16-teleport-open`, `-spell-open` · both | `teleport pinned`, `teleport escape`, `teleport range` (FA) | P / P / F (FA); P / F / F (CotW) | Flight's teleport aim state absent under the pointer after three frames. Not diagnosed. |
| `s16-realtime-spell-open` · CotW | `realtime pace` | P P / P F / F F | The Ctrl climb never took and a level order ran. As at `b71c642`. |

## Checks that failed in every pass

| Check | Both stacks? | Classification |
|---|---|---|
| `orders lockout` | yes | Harness, found after the passes. The flyer was selected alone (`selectedForCell` 1). In real time the product finds the route only at the click, and the cell waited up to 1.5 s for a price before clicking the turn; by then the first order had arrived, and the turn was taken as an order from rest (pass 3 FA: the preview read "finding the route..." for 56 frames). The cell clicks after 0.3 s from `5e67b2f`. Continuation 2: the refusal works; the "taken" half is blocked after two attempts. |
| `attack moving`, `attack spent` | yes | Open product faults, also in 0.1.5 (item 4, item 6). |
| `attack repeat open`, `attack repeat grounded` | yes | Not classified (R45). The grounded control kept Flight on and used the lab's click, so "the game's behaviour" was not shown. Controls that change one thing are in the cell from `ce4cf2e`: the walker with Flight disabled, a player's click through the game's own pointer, the flyer at 3 m. Continuation 2: "open" and "grounded" pass against the game's walker; the 3 m control is blocked. |
| `attack indoor doorway high` | yes | Not shown in substance (no hold needed); the cell needs a not-shown precondition. |
| `indoor arch turn` | yes | The flyer's selection does not hold. No frame threw at the arch: `GroundClickErrors` read 0 in all 14 arch runs (12 in the passes, 2 in block `s17-h5`). From `55598c0` the cell selects and clicks through the game's own pointer (R47). Continuation 2: blocked after two attempts. |
| `indoor teleport` | yes | Lab artifact (corrected in block `s17-h8`, see "Continuation 2"): the scenario's aim injector was still running with no destination and gave Flight a floor point of (0,0,0) every frame, so Flight's own floor lookup never ran. The injector is paused for the cell from `b02e3d8`; passes on both stacks in block `s17-h9`. |
| `teleport shift`, `teleport range` | CotW | Range: the lab's headings were not ones the game's pointer finds; from `040e4c4` they are, and range passes on CotW in block `s17-h8`. Shift: still fails on CotW only (R35, not taken up). |
| `gather carried` | yes | Item 3 (see above). |
| `formation off`, `formation on` | yes | Product, cause not found. What a player sees: two flyers ordered together, then the group redirected while they move, stop short of their places, 0.4 to 2 m (pass 3 FA: 1.95, 0.39 and 1.34 m). The record shows Flight's own formation tick retiring both flyers' legs (`RetireCourse` from `TickFormation`) with their moves not started. |
| `moving pad` | yes | Product, open since Sprint 15 (item 6): the pad's reversal preview asks for no route while the earlier order moves (`requests` 0). The record has a leg of Flight's running and no moving owner; why it has no owner is recorded from `3e2cf85` on (`MovingOwnerWhy`). Continuation 2: the walk trace breaks between ticks; blocked after two attempts. |
| `lifecycle unconscious` | yes | Not reachable out of combat: the game keeps the character at 1 hit point. Reported not shown from `478c7f1`. A cell in real-time combat with the enemy's own damage rule is in the scenario from `3c732a2` (R48); it passes on both stacks in blocks `s17-h8` and `s17-h9`. |
| `cost hover repeats`, `cost readout` (CotW) | yes / CotW | Harness: the allocation counter steps in 4–8 KB heap chunks, and a chunk is charged to whichever system was running. On CotW the readout's 38.10 bytes a frame is exactly one 8 KB chunk over 215 frames. As built, the cells cannot decide "allocates nothing". |

## Cost (Q3 as answered: report, no budget)

Two-member fixture party, destination controls on, open area. Flight's own time per frame and the game's frame time
(mean / 95th percentile) over 10 s windows; bytes are the coarse heap counter above.

| Run | Grounded idle | Hovering idle | Flying |
|---|---|---|---|
| FA, pass 1 | 0.070 ms · 39.5 / 44.7 ms | 0.189 ms · 38.8 / 42.3 ms | 0.523 ms · 38.9 / 42.3 ms |
| FA, pass 2 | 0.114 ms · 52.9 / 56.2 ms | 0.296 ms · 50.5 / 53.9 ms | 0.881 ms · 49.2 / 52.1 ms |
| FA, pass 3 | 0.073 ms · 38.9 / 51.9 ms | 0.187 ms · 38.8 / 52.5 ms | 0.522 ms · 39.1 / 50.2 ms |
| CotW, pass 1 | 0.066 ms · 46.3 / 56.2 ms | 0.203 ms · 46.8 / 55.9 ms | 0.553 ms · 41.5 / 49.3 ms |
| CotW, pass 2 | 0.076 ms · 39.7 / 50.5 ms | 0.203 ms · 39.7 / 54.2 ms | 0.568 ms · 39.3 / 52.9 ms |
| CotW, pass 3 | 0.063 ms · 47.0 / 57.9 ms | 0.179 ms · 46.5 / 58.0 ms | 0.531 ms · 47.3 / 58.9 ms |

The six-member, three-option measurement in the tavern and the open area is not done: the fixture party has two members.

## Faults found in these passes and open

- **Item 9, turn-based sill (product):** one run of one (FA, pass 1); the other passes did not reach the cell. Read
  after the passes:
  - The level order at the limit was quoted as a straight descent from 1.18 m to 1.11 m along the route. It was not
    quoted as a staged course: the quote's sweep accepted the straight order, so no course was planned.
  - About a second after it began (1.178 m), the running leg refused with "higher airspace is unverified indoors", and
    the order ended at 1.18 m.
  - Two places report a refusal this way: the per-frame floor recheck of the remaining route (`FloorGuard.Recheck`, from
    `FollowGlide`) and the height write at a route point. The record does not say which. The recheck follows the leg's
    own trajectory, a straight descent that crosses the sill above its 1.11 m cap. The quote's sweep had accepted the
    order.
  - In exploration the same straight descent is one native move and passes in every run.
  - Not fixed; the next step is a run that records the corner's height and the cap there.
- **Item 5, teleport aim state:** a lab artifact, found after the passes (see the diagnostic block below).
- **Harness, fixed after the freeze if a later candidate is built:** the reversal's outbound click waits for the
  preview; the lifecycle knock-out and the two indoor cells report not shown with their preconditions; the readout and
  repeat cost cells count the product's own text joins and recomputations instead of heap bytes.

## After the passes: harness fixes and a diagnostic block (`478c7f1`, not a candidate)

`478c7f1` changes the harness:
- the reversal's outbound click waits for the preview;
- the knock-out and the high doorway report "not shown" with their preconditions;
- the cost rules count work: readout joins and same-text builds, route and preview requests;
- the teleport cells record the game's hit at the pointer.

It also changes the product: the pilot's readout line is kept while unchanged, where it was a new string on every
repaint in turn-based combat. Gate 814/7/111; preflight passed on both stacks. One run per scenario and stack (block
`s17-h5`, 2026-12-25 05:54–06:22 UTC). This is diagnosis only; it changes no status above.

| Scenario | FA | CotW | Read |
|---|---|---|---|
| `s17-cost-open` | pass · 20261225T055415Z | pass · 20261225T055600Z | Hovering idle: 0 readout joins, 0 same-text builds, 0 route and 0 preview requests. |
| `s17-lifecycle` | not shown: unconscious · 20261225T055806Z | not shown: unconscious · 20261225T060037Z | Out of combat the game keeps the character at 1 HP after the damage, so the knock-out never happens this way. The other lifecycle cells pass on this commit, which includes `40b31b8`. No cell drives a party AI command during a course, so gap 1's fix is still unshown. |
| `s16-indoor` | fail: indoor teleport, indoor arch turn · 20261225T060327Z | same · 20261225T060542Z | See below. The arch is the owner check. |
| `s16-teleport-open` | pass · 20261225T060813Z | fail: range, shift · 20261225T061017Z | As in the passes. |
| `s15-turn-wings-open` | fail: direct reversal inTime · 20261225T061241Z | same · 20261225T061510Z | See below. |
| `s15-turn-spell-open` | pass · 20261225T061755Z | pass · 20261225T061958Z | Flight's outbound with Ctrl now waits for the preview, and the reversal passes. |

**The teleport aim state is a lab artifact.** *Corrected after block `s17-h8`: the cause given here first was wrong.*
Flight's teleport aim does not read the game's pointer world position. It takes the floor point the lab's aim
injector supplies, and only when there is none, the game's own hit test under the pointer (`SelectClickObject`, with
the ability-targeting handler). In the indoor cell the injector was still running with no destination and supplied
(0,0,0) every frame, so Flight's own lookup never ran; that is the world origin the cell saw. The injector is paused for
the cell from `b02e3d8`, and the indoor teleport passes on both stacks in block `s17-h9`. The unstable pinned-height
cells in the open pass on both stacks in block `s17-h8` (range on CotW after `040e4c4`). This was a lab change, not a
product change. A pinned teleport by hand stays on the practice sheet.

**The native reversal sample (`inTime`, item 6) is a product finding.** The return is a Ctrl click aimed while the
game's own outbound move still runs. Its preview restarts the route search every few frames as the flyer moves: "drawn
allowed", then "finding the route…" again. The click came on an unsettled frame, and no order was committed. Both
stacks, this block. The same class as the moving-pad reversal preview (open since Sprint 15). Not fixed.

## Continuation 2: targeted blocks between freezes (`3e2cf85` to `459791a`, not candidates)

One run per scenario and stack, only the cells a change touched (rule 6 applies to the frozen passes, not here). No
launch failed in any block. These readings change no status in "Status by owner item"; the second freeze decides it.

| Block | Commit | Runs | First run · last run (UTC) |
|---|---|---|---|
| `s17-h6` | `3e2cf85` | 12 | 20261225T084755Z · 20261225T092103Z |
| `s17-h7` | `c94df36` | 24 | 20261225T093649Z · 20261225T111524Z |
| `s17-h8` | `040e4c4` | 22 | 20261225T114731Z · 20261225T125718Z |
| `s17-h9` | `b02e3d8` | 14 | 20261225T133403Z · 20261225T142605Z |
| `s17-h10` | `459791a` | 4 | 20261225T150004Z · 20261225T151114Z |

What the blocks found, by cell:

- **Wings reversal, native outbound (item 6, R46): product fault, fixed in `4e61576`.** Flight treated the game's own
  walk as the moving owner only while its move command was running. The game starts a move command only once the
  character is close enough, so during the walk it never was. The rule now needs the walk current and unfinished. The
  `inTime`, `late` and `untaken` samples pass on both stacks in `s17-h9`. No offline test can show this (a native rule).
- **Moving pad (item 6, R46): blocked after two attempts.** The pad's walk trace broke on 1 mm between ticks
  (`s17-h7`); with a 1 cm nudge allowed (`1d2367e`) it broke on 53 mm (`s17-h8`), one step at walking speed; with one
  game step allowed (`4e61576`) it broke at 152 mm off (`s17-h9`). The reversal preview still asks for no route.
- **Enemy click (item 4, R45).** The flyer's 20 player's clicks at 0.5 m cast 16 times. All four misses are in the one
  direction where the game's own walker, with Flight disabled and the same player's click, also casts nothing. So
  "open" passes on Flight alone, judged against the game's behaviour (rule 7). The grounded control (Flight on, the
  caster on the ground) casts 4 of 5, the walker's 4 (`s17-h9`). The 3 m control is blocked after two attempts: this
  caster's Fly is -3, so the vertical climb's DC 20 is out of reach of any d20 (20 - 3 = 17), and the control's rows
  shared one turn, so one failed climb refused all five.
- **Tavern turn-based start (R48): a game behaviour; blocked.** The game opened a surprise round
  for the flyer and skipped her because she had no attack queued. It handed the round to the surprised kobold, whose
  turn never comes. The game's combat start makes the party Surprising when the seconds part of the age of a member's
  last out-of-combat offensive action, `(GameTime - LastSurpriseActionTime).Seconds`, is under 6. It reads the seconds
  part (0 to 59), not the total. The fixture's age at the fight was 43260.4 s (721 min 0.4 s), seconds part 0, in every
  run. The lab then waited on the game's own expression (`459791a`). In `s17-h10` the seconds part was 7 when the
  lab started the fight, yet the flyer was still Surprising and acting. The party already read in combat at the first
  sample, so the fight most likely began during the wait. Blocked after two attempts; combat state around the wait is
  recorded from `f5477ae`. Item 9's turn-based sill has no reading while this holds.
- **Indoor teleport: lab, fixed in `b02e3d8`** (see the corrected paragraph above).
- **Teleport range (CotW): lab, fixed in `040e4c4`.** Shift on CotW still fails (R35, not taken up).
- **Indoor arch turn: blocked after two attempts.** It passed on Flight alone in `s17-h7` (20261225T105714Z) and failed
  on both stacks after. In `s17-h8` the select clicked Baron, another party member in front
  of the flyer on screen. In `s17-h9` the click found the flyer under the game's pointer at the first try, yet Baron stayed
  selected. In turn-based combat the game's unit click leaves selection alone, and the acting turn selects its own unit
  every tick. The click's spend was -6.1 m (the remaining time grew), so the flyer's turn had most likely ended before
  the click. Whose turn it is at the click is recorded from `459791a`.
- **Lockout, "taken" (R48): blocked after two attempts.** The refusal in real time works on both stacks. After the round,
  the turn drew nothing: the first route had bent (`s17-h8`), then the first move had ended by the click (`s17-h9`).
- **Fallen wing hit (R50): blocked after two attempts.** The knock-out in combat with a real hit passes on both stacks.
  Afterwards she had not got up 6 s after her damage was cleared, so no party member could join the new fight. Her life
  state and damage are recorded from `459791a`.
- **Direct turn take:** the first run to reach the moving turn (`s17-h9`). After the untaken sample the landing left
  her at 0.5 m. She lands on her next turn from `459791a`, and in `s17-h10` every check of the cell passes on both
  stacks. The lab verdict still failed: its own outbound flag made the product's old IsRunning mistake. Fixed in `f5477ae`.
- **Passed on both stacks in the last block that ran them** (`s17-h8`, after the lab fixes in `040e4c4`; they failed in
  `s17-h7` before them): cost, gather and the pace example (Ctrl climb with the spell). Teleport pinned and escape
  passed on both stacks in `s17-h7` and `s17-h8`.

## Every run of the three passes

Cells list every launched run (launch failures included) by its run id. "–" means the check did not run.

| Scenario | Stack | Pass 1 | Pass 2 | Pass 3 |
|---|---|---|---|---|
| `s16-orders-open` | FA | **fail**: orders lockout · 20261224T190053Z | **fail**: orders lockout · 20261224T222501Z | launch failed · 20261225T014707Z<br>**fail**: orders lockout · 20261225T014729Z |
| `s16-orders-open` | CotW | **fail**: orders lockout · 20261224T203040Z | **fail**: orders lockout · 20261224T235859Z | **fail**: orders lockout · 20261225T032507Z |
| `s16-attack-open` | FA | pass · 20261224T190305Z | pass · 20261224T222726Z | pass · 20261225T014949Z |
| `s16-attack-open` | CotW | pass · 20261224T203319Z | pass · 20261225T000231Z | pass · 20261225T032751Z |
| `s16-attack-cells-open` | FA | **fail**: attack moving, attack spent · 20261224T190430Z | **fail**: attack moving, attack spent · 20261224T222856Z | **fail**: attack moving, attack spent · 20261225T015122Z |
| `s16-attack-cells-open` | CotW | **fail**: attack moving, attack spent · 20261224T203517Z | **fail**: attack moving, attack spent · 20261225T000415Z | **fail**: attack moving, attack spent · 20261225T032945Z |
| `s16-indoor` | FA | **fail**: indoor arch turn, indoor teleport · 20261224T190743Z | **fail**: indoor arch turn, indoor teleport · 20261224T223221Z | **fail**: indoor arch turn, indoor teleport · 20261225T015449Z |
| `s16-indoor` | CotW | **fail**: indoor arch turn, indoor teleport · 20261224T203901Z | **fail**: indoor arch turn, indoor teleport · 20261225T000749Z | **fail**: indoor arch turn, indoor teleport · 20261225T033334Z |
| `s16-attack-indoor` | FA | launch failed · 20261224T190946Z<br>pass · 20261224T191006Z | pass · 20261224T223427Z | pass · 20261225T015702Z |
| `s16-attack-indoor` | CotW | pass · 20261224T204129Z | pass · 20261225T001008Z | pass · 20261225T033603Z |
| `s16-attack-indoor-cap` | FA | **fail**: attack indoor doorway high · 20261224T191128Z | **fail**: attack indoor doorway high · 20261224T223554Z | **fail**: attack indoor doorway high · 20261225T015830Z |
| `s16-attack-indoor-cap` | CotW | **fail**: attack indoor doorway high · 20261224T204317Z | **fail**: attack indoor doorway high · 20261225T001151Z | **fail**: attack indoor doorway high · 20261225T033753Z |
| `s16-teleport-open` | FA | pass · 20261224T191254Z | pass · 20261224T223722Z | **fail**: teleport escape, teleport pinned, teleport range · 20261225T020002Z |
| `s16-teleport-open` | CotW | **fail**: teleport range, teleport shift · 20261224T204509Z | **fail**: teleport escape, teleport pinned, teleport range, teleport shift · 20261225T001339Z | **fail**: teleport escape, teleport pinned, teleport range, teleport shift · 20261225T033950Z |
| `s16-realtime-open` | FA | pass · 20261224T191450Z<br>pass · 20261224T202520Z | launch failed · 20261224T223918Z<br>launch failed · 20261224T223937Z<br>pass · 20261224T235202Z | pass · 20261225T020207Z<br>pass · 20261225T031938Z |
| `s16-realtime-open` | CotW | pass · 20261224T204735Z<br>pass · 20261224T221453Z | pass · 20261225T001557Z<br>pass · 20261225T013658Z | pass · 20261225T034218Z<br>pass · 20261225T051035Z |
| `s16-winghit-open` | FA | pass · 20261224T191713Z | pass · 20261224T223957Z | launch failed · 20261225T020444Z<br>pass · 20261225T020506Z |
| `s16-winghit-open` | CotW | pass · 20261224T205032Z | launch failed · 20261225T001842Z<br>pass · 20261225T001904Z | pass · 20261225T034518Z |
| `s16-bounce-open` | FA | pass · 20261224T191851Z | pass · 20261224T224134Z | pass · 20261225T020650Z |
| `s16-bounce-open` | CotW | pass · 20261224T205235Z | pass · 20261225T002102Z | pass · 20261225T034724Z |
| `s16-passage-turn` | FA | pass · 20261224T192035Z | pass · 20261224T224319Z | **fail**: passage setup · 20261225T020836Z |
| `s16-passage-turn` | CotW | **fail**: passage setup · 20261224T205440Z | pass · 20261225T002308Z | **fail**: passage setup · 20261225T034935Z |
| `s16-passage-turn-off` | FA | **fail**: passage sill · 20261224T192256Z | **fail**: passage setup · 20261224T224532Z | **fail**: passage setup · 20261225T021159Z |
| `s16-passage-turn-off` | CotW | **fail**: passage setup · 20261224T205820Z | pass · 20261225T002549Z | **fail**: passage setup · 20261225T035319Z |
| `s16-gather` | FA | launch failed · 20261224T192521Z<br>not shown: gather cancelled, gather carried · 20261224T192540Z | not shown: gather cancelled, gather carried · 20261224T224848Z | not shown: gather cancelled, gather carried · 20261225T021521Z |
| `s16-gather` | CotW | not shown: gather cancelled, gather carried · 20261224T210201Z | not shown: gather cancelled, gather carried · 20261225T002838Z | not shown: gather cancelled, gather carried · 20261225T035704Z |
| `s16-gather-open` | FA | **fail**: gather carried · 20261224T192710Z | **fail**: gather carried · 20261224T225018Z | **fail**: gather carried · 20261225T021656Z |
| `s16-gather-open` | CotW | **fail**: gather carried · 20261224T210357Z | **fail**: gather carried, gather ordinary · 20261225T003030Z | **fail**: gather carried, gather ordinary · 20261225T035904Z |
| `s16-configs-open` | FA | pass · 20261224T192928Z | pass · 20261224T225236Z | pass · 20261225T021923Z |
| `s16-configs-open` | CotW | pass · 20261224T210643Z | pass · 20261225T003310Z | pass · 20261225T040151Z |
| `s16-orders-spell-open` | FA | launch failed · 20261224T193118Z<br>launch failed · 20261224T193137Z | **fail**: orders lockout · 20261224T225428Z | **fail**: orders lockout · 20261225T022128Z |
| `s16-orders-spell-open` | CotW | **fail**: orders lockout · 20261224T210907Z | **fail**: orders lockout · 20261225T003521Z | **fail**: orders lockout · 20261225T040415Z |
| `s16-attack-spell-open` | FA | launch failed · 20261224T193157Z<br>launch failed · 20261224T193217Z | pass · 20261224T225639Z | pass · 20261225T022351Z |
| `s16-attack-spell-open` | CotW | pass · 20261224T211151Z | pass · 20261225T003754Z | pass · 20261225T040700Z |
| `s16-indoor-spell` | FA | **fail**: indoor arch turn, indoor teleport · 20261224T193236Z | **fail**: indoor arch turn, indoor teleport · 20261224T225812Z | **fail**: indoor arch turn, indoor teleport · 20261225T022530Z |
| `s16-indoor-spell` | CotW | **fail**: indoor teleport · 20261224T211349Z | **fail**: indoor arch turn, indoor teleport · 20261225T003945Z | **fail**: indoor arch turn, indoor teleport · 20261225T040903Z |
| `s16-teleport-spell-open` | FA | pass · 20261224T193439Z | pass · 20261224T230021Z | **fail**: teleport escape, teleport pinned, teleport range · 20261225T022752Z |
| `s16-teleport-spell-open` | CotW | **fail**: teleport range, teleport shift · 20261224T211620Z | **fail**: teleport escape, teleport pinned, teleport range, teleport shift · 20261225T004208Z | **fail**: teleport escape, teleport pinned, teleport range, teleport shift · 20261225T041138Z |
| `s16-realtime-spell-open` | FA | pass · 20261224T193635Z<br>pass · 20261224T202755Z | pass · 20261224T230217Z<br>pass · 20261224T235454Z | pass · 20261225T022956Z<br>pass · 20261225T032220Z |
| `s16-realtime-spell-open` | CotW | pass · 20261224T211844Z<br>pass · 20261224T221757Z | pass · 20261225T004426Z<br>**fail**: realtime pace · 20261225T014006Z | **fail**: realtime pace · 20261225T041403Z<br>**fail**: realtime pace · 20261225T051341Z |
| `s16-attack-indoor-spell` | FA | pass · 20261224T193913Z | pass · 20261224T230448Z | pass · 20261225T023241Z |
| `s16-attack-indoor-spell` | CotW | pass · 20261224T212149Z | pass · 20261225T004725Z | pass · 20261225T041704Z |
| `s16-attack-indoor-cap-spell` | FA | **fail**: attack indoor doorway high · 20261224T194042Z | **fail**: attack indoor doorway high · 20261224T230614Z | launch failed · 20261225T023414Z<br>**fail**: attack indoor doorway high · 20261225T023437Z |
| `s16-attack-indoor-cap-spell` | CotW | **fail**: attack indoor doorway high · 20261224T212341Z | **fail**: attack indoor doorway high · 20261225T004911Z | **fail**: attack indoor doorway high · 20261225T041859Z |
| `s15-direct-open` | FA | launch failed · 20261224T194217Z<br>pass · 20261224T194237Z | launch failed · 20261224T230749Z<br>launch failed · 20261224T230808Z | **fail**: direct Wings before recognition · 20261225T023617Z |
| `s15-direct-open` | CotW | pass · 20261224T212540Z | **fail** (lab verdict: missing touchdown) · 20261225T005105Z | pass · 20261225T042104Z |
| `s15-formation-open` | FA | **fail**: formation off, formation on · 20261224T194444Z | **fail**: formation off, formation on · 20261224T230828Z | **fail**: formation off, formation on · 20261225T023835Z |
| `s15-formation-open` | CotW | **fail**: formation off, formation on, formation take · 20261224T212819Z | **fail**: formation off, formation on · 20261225T005332Z | **fail**: formation off, formation on, formation take · 20261225T042345Z |
| `s15-pad-open` | FA | launch failed · 20261224T194632Z<br>**fail**: moving pad · 20261224T194652Z | **fail**: moving pad · 20261224T231015Z | **fail**: moving pad · 20261225T024041Z |
| `s15-pad-open` | CotW | **fail**: moving pad · 20261224T213046Z | **fail**: moving pad · 20261225T005539Z | **fail**: moving pad · 20261225T042620Z |
| `s15-pose-open` | FA | pass · 20261224T194955Z | launch failed · 20261224T231319Z<br>pass · 20261224T231338Z | pass · 20261225T024352Z |
| `s15-pose-open` | CotW | pass · 20261224T213421Z | pass · 20261225T005858Z | pass · 20261225T043000Z |
| `s15-turn-wings-open` | FA | **fail**: direct reversal, direct turn take · 20261224T195139Z | **fail**: direct reversal, direct turn take · 20261224T231520Z | **fail**: direct reversal, direct turn take · 20261225T024557Z |
| `s15-turn-wings-open` | CotW | **fail**: direct reversal, direct turn take · 20261224T213652Z | **fail**: direct reversal, direct turn take · 20261225T010100Z | **fail**: direct reversal, direct turn take · 20261225T043231Z |
| `s15-turn-wings-pilot-open` | FA | launch failed · 20261224T195401Z<br>pass · 20261224T195421Z | pass · 20261224T231733Z | launch failed · 20261225T024830Z<br>**fail**: direct reversal, direct turn take · 20261225T024853Z |
| `s15-turn-wings-pilot-open` | CotW | **fail**: direct turn take · 20261224T213937Z | **fail** (lab verdict: unverified combat reversal) · 20261225T010302Z | **fail** (lab verdict: unverified combat reversal) · 20261225T043443Z |
| `s15-turn-spell-open` | FA | **fail** (lab verdict: unverified combat reversal) · 20261224T195621Z | **fail** (lab verdict: unverified combat reversal) · 20261224T231930Z | **fail** (lab verdict: unverified combat reversal) · 20261225T025039Z |
| `s15-turn-spell-open` | CotW | **fail** (lab verdict: unverified combat reversal) · 20261224T214141Z | **fail** (lab verdict: missing or stale moving climb handoff) · 20261225T010522Z | launch failed · 20261225T043714Z<br>**fail**: direct reversal, direct turn take · 20261225T043742Z |
| `s15-turn-spell-pilot-open` | FA | pass · 20261224T195819Z | **fail** (lab verdict: unverified combat reversal) · 20261224T232119Z | **fail**: direct reversal, direct turn take · 20261225T025243Z |
| `s15-turn-spell-pilot-open` | CotW | **fail** (lab verdict: unverified combat reversal) · 20261224T214406Z | pass · 20261225T010735Z | **fail**: direct reversal, direct turn take · 20261225T043953Z |
| `s13-fly-descent-open` | FA | pass · 20261224T200013Z | pass · 20261224T232310Z | launch failed · 20261225T025430Z<br>pass · 20261225T025454Z |
| `s13-fly-descent-open` | CotW | pass · 20261224T214628Z | pass · 20261225T010948Z | pass · 20261225T044201Z |
| `s13-fly-descent-turn-open` | FA | pass · 20261224T200400Z | pass · 20261224T232642Z | pass · 20261225T025839Z |
| `s13-fly-descent-turn-open` | CotW | pass · 20261224T215026Z | pass · 20261225T011341Z | pass · 20261225T044613Z |
| `r01-floor-pairs` | FA | launch failed · 20261224T200618Z<br>**fail**: floor pair · 20261224T200639Z | pass · 20261224T232851Z | pass · 20261225T030052Z |
| `r01-floor-pairs` | CotW | pass · 20261224T215305Z | pass · 20261225T011617Z | pass · 20261225T044858Z |
| `r01-floor-guard` | FA | pass · 20261224T200843Z | pass · 20261224T233101Z | pass · 20261225T030254Z |
| `r01-floor-guard` | CotW | pass · 20261224T215545Z | pass · 20261225T011840Z | pass · 20261225T045136Z |
| `s17-lifecycle` | FA | **fail**: lifecycle unconscious · 20261224T201046Z | **fail**: lifecycle unconscious · 20261224T233317Z | **fail**: lifecycle unconscious · 20261225T030456Z |
| `s17-lifecycle` | CotW | **fail**: lifecycle unconscious · 20261224T215821Z | **fail**: lifecycle unconscious · 20261225T012102Z | **fail**: lifecycle unconscious · 20261225T045416Z |
| `s17-cost-open` | FA | **fail**: cost hover repeats · 20261224T201306Z | **fail**: cost hover repeats · 20261224T233644Z | **fail**: cost hover repeats · 20261225T030716Z |
| `s17-cost-open` | CotW | **fail**: cost hover repeats, cost readout · 20261224T220114Z | **fail**: cost hover repeats, cost readout · 20261225T012341Z | **fail**: cost hover repeats, cost readout · 20261225T045704Z |
| `s17-attack-repeat-open` | FA | **fail**: attack repeat grounded, attack repeat open · 20261224T201443Z | **fail**: attack repeat grounded, attack repeat open · 20261224T234014Z | **fail**: attack repeat grounded, attack repeat open · 20261225T030854Z |
| `s17-attack-repeat-open` | CotW | **fail**: attack repeat grounded, attack repeat open · 20261224T220314Z | **fail**: attack repeat grounded, attack repeat open · 20261225T012537Z | **fail**: attack repeat grounded, attack repeat open · 20261225T045911Z |
| `s15-hover-write` | FA | pass · 20261224T222102Z | pass · 20261225T014304Z | pass · 20261225T051643Z |
| `s15-hover-write` | CotW | pass · 20261224T222241Z | pass · 20261225T014445Z | pass · 20261225T051831Z |
| `s15-hover-read` | FA | pass · 20261224T222148Z | pass · 20261225T014351Z | pass · 20261225T051734Z |
| `s15-hover-read` | CotW | pass · 20261224T222348Z | pass · 20261225T014552Z | pass · 20261225T051943Z |
