# Sprint 08 on DESKTOP: setup, gates and evidence

Sprint 08 was developed on DATA and continued on DESKTOP from 13 December 2026. This file records what was done on
DESKTOP: the lab setup the three PRs share, the gate and push order, and each part's native evidence. Each PR of the stack
adds its own section. Logs, receipts, raw clips and run folders stay in the lab (`<lab>` below); only sanitized results are
here. Times are UTC on 13 December 2026. Input in every native run is injected (no physical mouse, keyboard or controller).

**Two machines, two binaries.** DATA's and DESKTOP's builds of the same source are not byte-identical, so a result belongs
to the binary named with it (section 1.7). DATA's native results are DATA's; nothing here re-labels them.

## 1. Setup shared by the three PRs

| Step | Outcome |
|---|---|
| 1.1 Host and identity | DESKTOP; the owner's GitHub account; origin `howardreith/KingmakerFlight`. Remote tips equalled the handoff: main `c04dd78` (= `v0.1.3`), #23 `a250b77`, #24 `b6c83dd`, #25 `7f339ab`, aim-clip `a23b47e`, before-clip `3806733`. |
| 1.2 Controller | Installed agent-review package `84a5a013…` (source `c442e6d`). `check-project --project kingmaker-flight` against a current worktree: `problems []`, `machine_problems []`, `invalid_values []`, actor the owner, guarded push, gates `native` and `test`. The role preflight of 15:40 (before the handoff: developer and reviewer `gpt-6.2-astra`/max, read-only, both ok) was reused. |
| 1.3 Sprint 01 enrollment | PR #1 was merged on 5 December; `list --check-prs` marked the enrollment stale. Active-work check: worktree clean, nothing unpushed, no developer, helper or gate running, no runtime lock. `cancel` → `CANCELLED`; its state folder (3 rounds, 27 findings, amendments, evidence) is kept, and its worktree and branch are untouched. |
| 1.4 Enrollments | `enroll --pr 23` first answered "PR #23 is not an open draft from claude/flight-s08-aim into main": the controller adopts only an open draft. PRs #23, #24 and #25 were converted to drafts (they stay open) and enrolled in foreground mode, #24 against #23's branch and #25 against #24's. |
| 1.5 Game copy | `Initialize-GameCopy.ps1 -AdoptExistingCopy` (16:03): "Existing copy validated: 45013 files, 40297038604 bytes"; completion record written; game assembly `3b6450ff…` (the qualified build), loader 0.33.2.0, Harmony12 1.2.0.1, test company identity in both Unity sources; lock and reservation released. |
| 1.6 Fixture | The default-named master on DESKTOP is the owner's SpiderCave seed (`3405d7c8…`); it is unchanged. A DATA-equivalent fixture was made with the same tool: `s00-make-fixture` on `7f339ab`, run `20261213T162017Z`, 6/6, a new vanilla campaign with "Flight Tester" (pregenerated Fighter) and "Baron" (pregenerated Paladin) in ordinary play. The manual save was copied by hand to `<lab>\fixtures\FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks` (read-only, sha256 `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7`). Every DESKTOP run names it with `-Fixture`. |
| 1.7 Build | Offline gates on the handoff heads gave DATA's counts (table in section 2). The product DLL hashes differ from DATA's: #25's product is `0e152262…` on DATA and `0ce81ad9…` on DESKTOP; the shipped 0.1.3 DLL is `6175ea8d…` and DESKTOP builds the same source as `df72b8ad…`. Compared on the public 0.1.3 release DLL (disassembled both): apart from addresses, the IL differs only in three compiler-generated iterator `Dispose` methods (`FlightAim.<Hooks>`, `FlyReadings.<Own>`, `HoverPoseOverlay.Rig.<get_Bones>`), where DESKTOP's compiler also clears the hoisted locals and resets the state. DESKTOP compiles with .NET SDK 10.0.405 (Roslyn 5.9.0); the repository neither pins nor records the compiler, and DATA's version is not on record here. Builds on DESKTOP repeat exactly across worktrees. An attempt to rebuild with other compiler versions was not carried out. |
| 1.8 Call of the Wild | The owner's installation on DESKTOP does not hold the mod. The owner's downloaded release archive `CallOfTheWild-1-14-4c-2-1.zip` (sha256 `ade0f7e3…57ea9`) was unpacked by hand, unchanged, into `<lab>\third-party-mods\CallOfTheWild` (264 files, 55258405 bytes): version `1.14.4c-2.1`, `CallOfTheWild.dll` `4ebf8e1e…`, `settings.json` `24cc3f80…`, the two hashes DATA recorded in `docs/evidence/s05/SOURCE.md`. The owner's installation was not touched. |
| 1.9 Native gate arguments | The user-local project file's `native` gate now admits the 18 current scenarios, an optional `-Fixture <file name>.zks` and an optional `-WithMods CallOfTheWild`; nothing else in it changed. |
| 1.10 Smoke runs and restoration | The first launch was the fixture tool (1.6): game exit 0, owner state identical before and after (inventory digest `8094d1bc…` both times), copy Mods empty, loader settings restored, Flight lock and reservation released. The first scenario run, `20261213T162308Z` on `a23b47e`, restored as cleanly and failed 8/9 for the two harness reasons of section 3. Every later run in this file restored the same way; none left a journal, a lock or a reservation. |

Not a setup step, but found here: on DESKTOP the game copy runs as a borderless full-screen window at 1600×900 (the fresh
run profile's default), so the desktop's physical pointer is always inside the game view. The harness never moves it. Two
consequences so far: a hover tooltip it opened covered the first clips (closed since by the trigger's own hide, section 3),
and the game's own pointer-dependent turn logic can differ from DATA's runs (part C).

## 2. Gates and pushes

Every head was gated clean before it was pushed or filmed. `scripts/Test.ps1`, exit 0 and the final "Gate passed." line in
each case; counts are unit / build-input / runtime self-tests.

| Head | Worktree | Gate finished | Counts | Then |
|---|---|---|---|---|
| #23 `a250b77` (handoff) | `s08-aim` | 16:00:08 | 456 / 7 / 79 | already on origin |
| aim-clip `a23b47e` (handoff, ungated on DATA) | `s08-aim-clip` | 16:02:51 | 456 / 7 / 79 | already on origin; first native run 16:23 |
| #24 `b6c83dd` (handoff) | `s08-diagonal` | 16:05:40 | 469 / 7 / 79 | already on origin |
| #25 `7f339ab` (handoff) | `s08-cost` | 16:08:31 | 481 / 7 / 79 | already on origin; fixture tool 16:20 |
| before-clip `3806733` (handoff) | `s08-before-clip` | 16:11:21 | 449 / 7 / 79 | already on origin; not filmed at this commit |
| `bfecad8` | `s08-aim-clip` (clean, at that commit) | 16:31:13 | 456 / 7 / 83 | #23 fast-forwarded 16:31:46, pushed 16:32:20; aim-clip pushed 16:32:22 |
| `76dcd2e` | `s08-aim-clip` (clean, at that commit) | 16:40:19 | 456 / 7 / 83 | #23 fast-forwarded 16:40:29, pushed 16:40:32; aim-clip pushed 16:40:34 |
| before-clip `1247393` | `s08-before-clip` | 16:47:54 | 449 / 7 / 79 | filmed 16:47:54 to 16:50:46; pushed 16:51:39 |
| #24 `cb8098a` | `s08-diagonal` | 17:01:09 | 469 / 7 / 83 | pushed 17:01:27 |
| #25 `8950fa6` | `s08-cost` | 17:08:28 | 481 / 7 / 83 | pushed 17:08:40 |
| `7b997d8` | `s08-aim` (controller receipt) | 17:41:39 | 464 / 7 / 85 | not pushed by itself; the next head carries it |
| `5761275` (documents and the clip only) | `s08-aim` (controller receipt) | 17:48:46 | 464 / 7 / 85 | pushed 17:48:50 |
| before-clip `248103b` | `s08-before-clip` | 17:57:04 | 449 / 7 / 79 | filmed 17:57:05 to 18:00:00; pushed 18:00:02 |
| `b626201` (documents only) | `s08-aim` (controller receipt) | 18:03:54 | 464 / 7 / 85 | pushed 18:03:57 |
| `f3aad14` | `s08-aim` (controller receipt) | 22:45:32 | 467 / 7 / 85 | pushed 22:45:36 |
| before-clip `fb3661c` | `s08-before-clip` | 22:54:26 | 449 / 7 / 79 | filmed 22:54:26 to 22:57:21; pushed 22:57:23 |
| `9be48ae` (documents only) | `s08-aim` (controller receipt) | 23:00:31 | 467 / 7 / 85 | pushed 23:00:35 |
| `18c20e8` (with `907e51c`) | `s08-aim` (controller receipt) | 23:31:33 | 471 / 7 / 85 | pushed 23:31:37 |
| before-clip `3443629` | `s08-before-clip` | 23:37:13 | 449 / 7 / 79 | filmed 23:37:13 to 23:40:10; pushed 23:40:12 |

One thing to know about the order: for `bfecad8` and `76dcd2e` the gate before the push ran in the helper branch's
worktree, on the very commit #23 was then fast-forwarded to. The controller's own receipts on #23's worktree for those two
heads were taken after the push (16:34:29 and 16:42:29). From `7b997d8` on, the controller's test gate runs on #23's own
worktree before the push. No head was pushed or filmed before a completed gate on that commit.

## 3. Part A (#23): a steady aim target

Product on this branch: DESKTOP DLL `bb7035ec87f8b8a990b1d6565643746dd38b2bada45bba22a12dd536838dce8d`, the same bytes on
`a250b77` and on every later head of #23 (the commits after the handoff change the harness, scripts, tests and docs only).

| Run (`…-s08-aim-steady-open`) | Commit | Stack | Result | Notes |
|---|---|---|---|---|
| `20261213T162308Z` | `a23b47e` | Flight | 8/9, failed | First attempt, kept. Two harness faults, below. No frame drawn refused. |
| `20261213T163434Z` | `bfecad8` | Flight | 10/10 | Faults corrected; the clip still half covered by a hover tooltip. |
| `20261213T164234Z` | `76dcd2e` | Flight | 10/10 | Tooltip closed (1); clip clear. |
| `20261213T165135Z` | `76dcd2e` | Flight + Call of the Wild 1.14.4c-2.1 | 10/10 | Staged from the lab folder (1.8); the loader's log shows the mod loaded and active at that version. |
| `20261213T164754Z` | before-clip `1247393` | Flight (shipped 0.1.3 product, DESKTOP build `df72b8ad…`) | 6/10, failed as expected | The comparison: the four no-red checks fail, `aim steady sampling` passes. Vertical: 29 refused frames, 7 colour changes, as DATA measured. Harness hash `9b63d9d4…`, identical to `76dcd2e`'s. |
| `20261213T174145Z` | `7b997d8` | Flight | 11/11 | After the first DESKTOP review round's corrections; the clip below. |
| `20261213T174856Z` | `5761275` | Flight | 11/11 | The same product and harness (`65d72e91…`); this head adds documents only. |
| `20261213T175155Z` | `5761275` | Flight + Call of the Wild 1.14.4c-2.1 | 11/11 | The mod observed loaded: active, version `1.14.4c-2.1`, assembly `4ebf8e1e…` equal to the staged one. |
| `20261213T175705Z` | before-clip `248103b` | Flight (shipped 0.1.3 product, `df72b8ad…`) | 7/11, failed as expected | The comparison again, on the corrected harness (`65d72e91…`, identical to #23's): the four aim checks fail (vertical 29 refused frames, 7 colour changes; the competing search drawn refused on 239 frames), the film and sampling checks pass. |
| `20261213T224542Z` | `f3aad14` | Flight | 11/11 | After the second DESKTOP review round's corrections (harness `7fca4ea0…`). |
| `20261213T224843Z` | `f3aad14` | Flight + Call of the Wild 1.14.4c-2.1 | 11/11 | The mod observed loaded, active, with the staged assembly. |
| `20261213T225426Z` | before-clip `fb3661c` | Flight (shipped 0.1.3 product, `df72b8ad…`) | 7/11, failed as expected | The comparison on the same harness bytes (`7fca4ea0…`): the four aim checks fail (vertical 29 refused frames; competing 239 refused), film and sampling pass. |
| `20261213T230040Z`, `20261213T230341Z` | `9be48ae` | Flight; Flight + Call of the Wild | 11/11 each | The documents-only head. |
| `20261213T233143Z` | `18c20e8` | Flight | no result | The game quit at start-up: Unity could not load the copy's `steam_api64.dll` ("module could not be found"; the file present and unchanged). Owner state unchanged, lab restored. Kept as a launch failure. |
| `20261213T233202Z` | `18c20e8` | Flight + Call of the Wild 1.14.4c-2.1 | 11/11 | After the third DESKTOP review round's corrections (harness `598333d9…`). |
| `20261213T234034Z` | `18c20e8` | Flight | no result | The same launch failure again; lab restored. |
| `20261213T234154Z` | `18c20e8` | Flight | 11/11 | The retry, first attempt after a 20 s pause. |
| `20261213T233713Z` | before-clip `3443629` | Flight (shipped 0.1.3 product, `df72b8ad…`) | 7/11, failed as expected | The comparison on the same harness bytes (`598333d9…`): the endpoint ring's own renderer read red on 29 vertical frames. |

Every run: game exit 0, owner state identical before and after, copy Mods empty, loader settings restored, Flight lock and
reservation released. Runs taken on a later documents-only head of this branch are in the controller's gate receipts for
that head.

**The two faults the first run showed** (corrected in `51bcab8`):
- *Sampling.* The filmed sweep captured before each third step's frame. A capture waits for the end of the current frame and
  the harness resumes the sweep at once, so that step was counted on the frame already counted and its pointer value never
  reached the product: steps 2 to 233 spanned frames 2338 to 2492, 231 steps in 154 rendered frames. The capture now
  follows the count; each sweep records its rendered frames, and the check `aim steady sampling` requires one per step
  (since then: 240 of 240 in the filmed sweep, 232 steps in 232 frames between the same two events). No DATA result used
  the filmed sweep.
- *Competing search.* On DESKTOP the pathfinder answers Flight's search within the asking frame, so a competing search
  started later in the frame displaced nothing (one search; the check failed as not exercised). The competing searches
  now start in the call of the product's own request.

**What the first DESKTOP review round changed** (`4b61cb1`, `82ebf93`, `7b997d8`), as measured in run `20261213T174145Z`:
- the competing search displaces Flight's search and its four immediate repeats (5 displaced), Flight shows the busy cue
  (9 frames), asks again by itself and turns green: 8 searches, 16 neutral frames, 0 refused. This is the case that drew a
  red "no route" on 0.1.3;
- the recovery after the unreachable point is measured in its own sweep: answered on frame 4230, drawn allowed on 4231;
- the vertical aim: 240 frames, 210 allowed, 29 neutral, all 29 the current-height cue with the endpoint ring at the
  flyer's own height, 1 undrawn, 0 refused;
- a frame whose marker is not drawn is counted as undrawn, and a filmed sweep without its 80 frames and written clip
  fails its own check (`aim steady film`);
- the check's name says that the game's own pointer is not exercised: 300 mouse moves were posted to the game window with
  the game in the foreground and Unity's pointer travelled 0 px vertically, as on DATA (until `f3aad14` only the vertical
  axis was recorded, on both machines);
- every run records the mods the loader actually loaded, and the verdict requires exactly Flight, its harness and the
  staged mods (this run: `KingmakerFlight`, `KingmakerFlightHarness`, nothing else).

**What the second DESKTOP review round changed** (`f3aad14`), as measured in runs `20261213T224542Z` and `20261213T224843Z`:
- a neutral frame of the vertical aim counts as the current-height cue only when the sampled aimed height is the flyer's
  own altitude as well as the ring being at its height, so a stale cue fails; every allowed frame is placed by its aimed
  height and its ring: 134 allowed frames above the flyer, 76 below, none misplaced, 29 neutral at its own height;
- the recovery ends on the first frame on which the harness saw the live ring drawn allowed (the product's reported state,
  read from the ring's points): answered on frame 4229, seen allowed on 4230 (the product's own line, kept as a diagnostic,
  was also on 4230);
- the pointer record states what was measured: "300 mouse moves were posted to the game window and Unity's pointer did
  not move (0 px)", measured on the vertical axis only at this revision.

**What the third DESKTOP review round changed** (`907e51c`), as measured in runs `20261213T233202Z` and `20261213T234154Z`:
- the vertical aim fails if its marker is missing on more than two frames (1 undrawn, the press's first) and keeps the
  more-than-30 allowed frames in all beside the ten on each side;
- the recovery ends on the first frame on which the endpoint ring's own renderer (read through reflection) shows the
  allowed colour: answered on frame 4234, painted green on 4235 (Flight alone); the ring's renderer over the recovery
  sweep: 87 frames green, 2 pale, 1 without a ring; over the vertical sweep: 210 green, 29 pale, 1 without a ring;
- the pointer is compared on both axes with the posted point: "300 mouse moves were posted to the game window and Unity's
  pointer did not move (0 px on either axis)", at the posted point on 0 of 300 frames.

**Launch failures.** Three DESKTOP runs so far ended with no result because Unity could not load the copy's
`steam_api64.dll` at start-up and the game quit by itself (`20261213T232132Z` on #25, `20261213T233143Z` and
`20261213T234034Z` here). The file is present and unchanged (sha256 `2197363b…`); the cause is not established. Each such
run restored cleanly, and each was repeated; no verdict above counts one of them.

**The after clip.** [`aim-vertical-after.gif`](aim-vertical-after.gif) is a reduced copy (360×202, 80 frames, 64 colours,
no other change) of the clip run `20261213T174145Z` wrote (`clips/s08-aim-vertical.gif`, 80 frames, 1760426 bytes). All 80
frames were looked at on contact sheets: the first frame has no marker yet (the sweep's one undrawn frame); the flyer hovers at 3.0 m with its Wings; the marker (ring, diamond, vertical line, footprint)
and its label are green above and below the flyer ("4.0 m · free out of combat" and so on up to 7.0 m and down to 0.5 m)
and take the pale cue with "3.0 m · the current height: move the mouse up or down" each time the target passes the
flyer's own height; no frame is red; no tooltip or other interface element covers the scene. The comparison clip from the
shipped product (runs `20261213T164754Z` and `20261213T175705Z`, the same camera, fixture and framing) shows the same sweep
with the marker and label red at the flyer's own height; its reduced copy and the two clips side by side are part of #25's consolidated
evidence, as is the continuous-climb clip.

**PR #23 description** (https://github.com/howardreith/KingmakerFlight/pull/23, corrected on DESKTOP before the first
review round there; its pointer wording again after the third and fourth). Its measured-causes list now reads, for the cursor line: "The game's own cursor stayed
`NormalCursor` throughout, with no click-pointer decals. **Correction:** this was measured while Unity's pointer did not
move vertically; its horizontal travel was not recorded then. The posted mouse moves did not move Unity's pointer
vertically: range 0 px on DATA (run `20261213T065745Z`) and 0 px on DESKTOP (runs `20261213T164234Z` and
`20261213T164754Z`, 300 moves posted, game in the foreground; only the vertical axis was recorded in those runs, its
horizontal travel unmeasured). The DESKTOP runs that record both axes, `20261213T234936Z` and `20261213T235237Z`,
measured 0 px on either axis. The game's own pointer and cursor path was therefore not exercised natively on either
machine." It keeps: "The owner's original report was not reproduced beyond these causes, so it stays open for the
physical check." The scenario's case list names the posted moves as "recorded; it counts only if Unity's pointer follows
the posted points, which it did not: 0 px vertically in every recorded run, and 0 px on both axes in the DESKTOP runs
that record both".

**DATA's three review rounds on #23**, reconstructed from the commit messages, are posted as
https://github.com/howardreith/KingmakerFlight/pull/23#issuecomment-7677056864: round 1 → `c9495f0`, round 2 → `458d801`
(with the harness commit `c74e0f7`), round 3 → `a250b77`. The reviews' own texts, any rebutted finding and the reviewer's
closing verdicts are not on DESKTOP and are not claimed. Limitations kept: the owner's flashing report stays open for the
physical check, and the game's own pointer and cursor path is not exercised natively.

## 4. Part B (#24): one continuous flight out of combat

Product on this branch: DESKTOP DLL `cd82c97b94ed4d7f78e2d4512edcf500e23399386cddb652d5255c1fea0f6358` on the handoff head
`b6c83dd` and every head up to `a73db8a` (those commits merge #23's work and change the harness and documents only);
`55982c01b56ec593eda497fc09e5f7ebf7e823bbd74848e8c7b318a6bd9885a4` from `e24ced6`, after the product fix below.

### 4.1 Gates and pushes on #24

Every head pushed was gated on that commit before its push. "Offline gate" is `scripts/Test.ps1` run by the lab's
`run-gate.sh` in the clean worktree; "controller receipt" is the agent-review `verify --gate test` receipt. Totals are
unit / build-input / runtime self-tests.

| Head | Gate | Ran (UTC) | Totals | Push |
|---|---|---|---|---|
| `b6c83dd` (DATA's handoff head) | offline gate | 16:02:51 to 16:05:40 | 469 / 7 / 79 | not pushed from DESKTOP (DATA had pushed it) |
| `cb8098a` | offline gate | 16:59:13 to 17:01:09 | 469 / 7 / 83 | pushed 17:01:27; controller receipt 17:03:23, after the push |
| `2b1f5d0` | controller receipt | 18:13:26 | 477 / 7 / 85 | pushed 22:11:40 |
| `815dc3f` | controller receipt | 23:10:37 | 480 / 7 / 85 | pushed 23:10:41 |
| `8436502` | controller receipt | 00:06:16 | 484 / 7 / 85 | not pushed (its native run failed, 4.2) |
| `371ce23` | controller receipt | 00:17:13 | 485 / 7 / 85 | not pushed (native run failed) |
| `ff239f8` | controller receipt | 00:26:10 | 487 / 7 / 85 | not pushed (native run failed) |
| `e24ced6` | controller receipt | 00:32:28 | 487 / 7 / 85 | carried by the next head |

The offline gate logs (`gates/test-s08-diagonal-<head>-<time>.log`) and the controller receipts stay in the lab's
evidence and the enrollment's state; each records the commit, a clean worktree before and after, the three totals and
`Gate passed`. Every gate exited 0.

### 4.2 Native runs

| Run (`…-s08-diagonal-open`) | Commit | Result | Notes |
|---|---|---|---|
| `20261213T170328Z` | `cb8098a` | 10/10 | First DESKTOP run on #24. |
| `20261213T181332Z` | `2b1f5d0` | 11/11 | With `diagonal film`; its clip was the first committed one, now replaced. |
| `20261213T231047Z` | `815dc3f` | 11/11 | The head of the first DESKTOP review round. |
| `20261213T235637Z` | `a73db8a` | 10/15, failed | **Reproduction**: the new cases on the unfixed product (4.3). The corner also failed the new placement measurement (a navmesh step, 4.4). |
| `20261214T000622Z` | `8436502` | 8/15, failed | The first fix, wrong in two ways (4.3). |
| `20261214T001718Z` | `371ce23` | 10/15, failed | The second; ordinary arrivals lost their correction (4.3). |
| `20261214T002616Z` | `ff239f8` | 14/15, failed | The product right; the corner case's frame bound too tight for the re-based slope (4.3). |
| `20261214T003233Z` | `e24ced6` | no result | Launch failure: Unity could not load the copy's `steam_api64.dll` and the game quit at start-up (section 3). Lab restored. |
| `20261214T003325Z` | `e24ced6` | 15/15 | The retry; the measurements in 4.4 and the clip in 4.5. |

Every run: game exit 0, owner state identical before and after, copy Mods empty, loader settings restored, Flight lock and
reservation released.

### 4.3 The two product defects the review found, reproduced and fixed

Both were found by the DESKTOP review's first round on #24 and reproduced natively on `a73db8a` (the new harness cases on
the unfixed product), run `20261213T235637Z`:

- **A held press on the Wings action did not hold the height on every path.** Held across a corner, the corner's write
  added 2.86 m while the button was down; held across the arrival, the arrival wrote the remaining 2.0 m, and the press's
  own click was then refused because the height had changed. A press discarded by a change of selection left the hold set
  after the release, so the flyer stayed at 1.68 m and then jumped 2.8 m in one frame at the arrival.
- **A stationary displacement into the end of the route earned the rest of the climb.** A blocked at 4.0 m along the
  8 m climb and moved to 10 cm from the end without a new command rose 1.98 m: the anchor held near a piece's end kept
  the position from before the jump, and the next movement was credited the whole jump.

The fix (`371ce23`, `ff239f8`; the first attempt `8436502` and its two mistakes are kept in the history):

- While a press is held, progress is still recorded as the flyer flies on, but no height is written on any path (each
  frame, a piece's end, the arrival). On the release the trajectory is re-based: from the height actually held, the rest
  of the change is made over the rest of the route (`Trajectory.Rebase`). An arrival while the press is held ends the order
  at the height held, and the press's own click then decides. The hold ends whenever the press does: on the pressed
  button's click whatever it then does, and when a new press replaces it.
- Every observation credits movement only when the flyer's position is one plausible step from where it was at the last
  observation (its speed for the frame and one more, plus 5 cm; `Trajectory.PlausibleStep`); a jump is recorded as a
  displacement (`Trajectory.Displaced`), never credited, and the held anchor is dropped there. The backlog of small steps
  behind an anchor held near a piece's end still counts at the arrival.
- The arrival's correction stays bounded on the trajectory, and is refused when the altitude the flyer holds has fallen
  behind the trajectory by more than the largest correction (25 cm; `Trajectory.ArrivalCorrection`).

What the first two attempts got wrong, as the native runs showed: capping a piece's last observation at one frame's
flight cut that legitimate backlog (ordinary flights ended 4 to 5 cm short and skipped their correction) and did not
stop the displacement; crediting no progress during a press left the climb unfinished after the release; and measuring
plausibility from the held anchor rather than from the last frame made the backlog look like a jump. Bounding the
correction from the altitude held refused ordinary corrections, since that altitude trails the trajectory by the frame's
own unwritten step (4 cm).

Regressions: eight `TrajectoryTests` cases (a jump is not a plausible step and earns nothing; a jump while the anchor is
held is not the last step; a backlog behind a held anchor counts at the arrival; a genuine last step held over a frame
counts once; the arrival correction with the frame's ordinary lag and with a 2 m shortfall; a release spreads the rest of
the climb over the rest of the route; a release at the route's end leaves no correction from the height held), and four
native required checks (`diagonal held press discarded`, `diagonal held press corner`, `diagonal held press arrival`,
`diagonal displaced into the end`).

### 4.4 What run `20261214T003325Z` measured

Each flight is sampled on every rendered frame from the click on, after the product's writes (a `LateUpdate` probe), and
the entity and the rendered model are measured against the physics ground under them at that frame. The record keeps
every second frame with the time, the distance along the route, the expected altitude, the controller's altitude, the
carrier, the ground, and the entity's and the model's heights above it.

| Flight | Route | Frames probed | Worst controller error | Worst entity / model above ground | Final correction |
|---|---|---:|---:|---:|---:|
| Climb, 0.5 → 4.5 m | 8.00 m, 2 points | 161 | 6.1 cm | 6.1 / 6.1 cm | +1.5 cm |
| Descent, 4.5 → 0.5 m | 7.97 m, 2 points | 105 | 6.1 cm | 6.3 / 6.3 cm | −2.4 cm |
| Around an obstacle, 0.5 → 4.5 m | 7.37 m, 5 points | 106 | 6.6 cm | 6.6 / 6.6 cm | +1.9 cm |

The first probe is at the click, 0.00 m along the route (the movement starts 13, 15 and 5 frames later); the carrier
equals the controller to under a micrometre. Climb, expected against the entity above the ground at about 0, 2, 4, 6 and
8 m: 0.50 / 0.50, 1.51 / 1.44, 2.48 / 2.47, 3.49 / 3.47, 4.49 / 4.44 m (the entity trails by the frame's write). No ground
was missing on any travelling frame. Around the obstacle, 2 frames were listed apart because the game's own walking
surface there departs from the physics ground by more than 10 cm (a navmesh step by the obstacle; the reproduction run
showed one such frame with the entity 0.24 m above the trend for one frame, the carrier smooth). The game places the
entity on that surface itself, as it would a walking unit.

Pause and block, traced frame by frame from the trigger: each took effect one frame after the trigger (frames 2605 and
2938); from there to the release nothing moved and the height did not change (0.0 mm); the trigger's own frame changed
the height by 6.1 cm and 5.7 cm, one frame's flight; after the release both flights arrived at 4.5 m. The halfway Stop
kept 2.49 m and the Stop short of arrival kept 4.32 m, with no change for 3 s.

Held press: discarded by a change of selection, the click was refused, no height was written while held, and the climb
went on from 1.85 m to 4.5 m with no frame changing it by more than 9.7 cm (the re-based slope allows 14.3 cm). Held
across a corner of a six-point route, nothing was written while held, the corner included, and after the release the
climb went from 0.95 m to 4.5 m, at most 13.4 cm a frame (allowed 19.9 cm: 3.5 m over the 3.1 m left). Held across the
arrival, A stayed at 2.48 m, the order ended "arrived while a press on the Wings action held the height; the height
reached stands (2.5 m)", and the click then landed A. Displaced into the last 10 cm while blocked: the height rose 4.0 cm
(at most 20.7 cm allowed, one step's worth), and the order ended at 2.56 m, 3.89 m short of its course's end.

### 4.5 The continuous-climb clip

[`diagonal-climb.gif`](diagonal-climb.gif) is the clip run `20261214T003325Z` wrote (`clips/s08-diagonal-climb.gif`,
480×270, 44 frames, one for every third of the climb's 132 sampled frames, 1388860 bytes, sha256 `f47e5788…`), unchanged.
It replaces the clip of run `20261213T181332Z`, whose crop was pushed into the upper right corner: the caller passed
pixels where the recorder takes fractions of the screen, so the destination ring was cut at the top in the opening frames
and the footprint's line left the bottom at the end. The crop is now centred, in the recorder's own units, on the flyer,
the destination ring and its footprint together. All 44 frames were looked at on a contact sheet: the ring stands whole
at the top in the opening frames, A gains height as it travels toward it rather than climbing first, the ring, line and
footprint stay in view, and A ends at the ring; in the closing frames the edge of the action bar shows along the bottom.

### 4.6 DATA's review rounds and what stays limited

DATA's three review rounds on #24, reconstructed from the commit messages, are posted as
https://github.com/howardreith/KingmakerFlight/pull/24#issuecomment-7677553557: round 1 → `6a55863`, round 2 → `71b49f1`,
round 3 → `4005b84` and `34d4b78`, and the native correction `b6c83dd` after them. The reviews' own texts are not on
DESKTOP. Limitations kept: placement over a navmesh gap is not guarded, and the game's own placement over a navmesh step
can lift the entity for a frame (4.4); a forward shove in a frame where the flyer is also moving can count as progress
(a shove larger than one plausible step no longer does). The held press is no longer a limitation of this kind: it now
holds the height on every path and the climb resumes from the height held.
