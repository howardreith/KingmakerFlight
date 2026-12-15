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

**The flight-source correction** (owner amendment of 2026-12-14, F3; `bd147b5`, corrected in `485e548` and `c5efe9e`
after review round 6). The product's developer override `AllowUnsourcedFlight` had stayed on for every scenario outside
Sprints 03 to 06 (the harness's exclusion list ended at `s06-`), so the Sprint 07 and 08 scenarios, this part's included,
could pass without the source rule players depend on.

- *The override's selection* (`SourceRules.UsesUnsourcedFlight`, from `485e548`): on only for the legacy scenarios whose
  wingless test flyer takes off: `s01a-*`, `s01b-*`, `s02-reach`, `s02-movement` and `s02-encounter` (and their `-open`
  variants). The fixture tool `s00-make-fixture` and the surveys `s02-survey` and `s02-open-survey`, which never take
  off, run without it, as does everything from Sprint 03 on (`bd147b5` had left it on for all of `s00-` to `s02-`;
  review R6-F2). Teardown restores the previous setting. `SourceRulesTests` holds the selection.
- *The first identity-based check on `c5efe9e`* (`SourceWatch.cs`): the override off; every
  Wings grant the scenario made succeeded; every takeoff bound to the very Wings buff the product's registry finds active
  on that flyer, owned by it and not the other flyer's active buff (by identity: two flyers' Red Wings are two buffs;
  `bd147b5` compared names, review R6-F1); every airborne sample bound to a buff of the flyer's own still on it. A sample
  on an ended source is accepted only in a stretch that ends with the flyer landed within 5 s (the source-lost landing);
  a foreign or missing binding always fails. `SourceRulesTests` holds the identity rule with two distinct objects
  standing for two Red Wings buffs.

Runs on `bd147b5` (the name comparison; superseded, kept as recorded):

| Run | Scenario | Checks | Takeoffs, `BuffWingsDraconicRed` active and bound by name | Airborne frames, unbound |
|---|---|---|---|---|
| `20261214T165935Z` | `s08-aim-steady-open` | 12/12 | 1 | 3150, 0 |
| `20261214T170242Z` | `s07-review-open` | 24/24 | 2 (A and B) | 5763, 0 |
| `20261214T170529Z` | `s07-budget-open` | 11/11 | 1 | 3489, 0 |
| `20261214T170834Z` | `s08-aim-steady-open` with Call of the Wild | 12/12 | 1 | 3150, 0 |

On `485e548` the three runs (`20261214T185231Z`, `185534Z`, `185925Z`) ended in a scenario error after the watch's last
sample (a dictionary serialized as an array by the game's Newtonsoft), so their `flight source` check is missing and they
failed; `c5efe9e` writes the counts field by field. Runs on `c5efe9e`, each with clean restoration:

| Run | Scenario | Checks | Takeoffs bound by identity | Airborne samples: bound / ended source / foreign / unbound | Source ended on purpose |
|---|---|---|---|---|---|
| `20261214T190725Z` | `s07-review-open` | 24/24 | 2: A and B, each with its own Red Wings, neither the other's | 5185 / 1 / 0 / 0 | B's Wings ended inside its turn. After 0.046 s the watch saw ownership end. |
| `20261214T191831Z` | `s07-rules-open` (diagnostic) | 12/12 | 1 | 21 / 1 / 0 / 0 | The chosen Red Wings ended. After 0.040 s the watch saw ownership end. |
| `20261214T191032Z` | `s08-aim-steady-open` | 12/12 | 1 | 3124 / 0 / 0 / 0 | none |
| `20261214T191423Z` | `s08-aim-steady-open` with Call of the Wild | 12/12 | 1 | 3124 / 0 / 0 / 0 | none |

`s07-rules-open` is outside the controller's permitted native-gate scenarios, so its run was made with the lab's
`Invoke-NativeScenario.ps1` (the same runner, lock and reservation) and has no controller receipt. Until that run,
`s07-rules` was not observed with the check (review R6-F3). The other Sprint 07 scenarios run with it in the final matrix
on #25. These runs do not show that earlier runs lacked Wings; they show that the runs now require the source.

The comparison branch takes the same harness files. At `0978841` (`tools/` identical to `bd147b5`, offline gate
449 / 7 / 79), run `20261214T182507Z` on the shipped 0.1.3 product gave 8/12: the four aim checks failed as before and the
name-based source check passed (1 takeoff). At `f99b3a3` (`tools/` identical to `c5efe9e`, offline gate 452 / 7 / 79),
run `20261214T192708Z` gave 8/12 again: the same four aim checks failed and the identity-based check passed (1 takeoff
bound by identity, 3122 bound samples). Its parent `cf654bc` left the source rules' test link out and did not build; it
was never run on its own.

**Round 7 and the deliberate-loss regression.** On `8b1b8a3`, the watch remembers the buff instance that powered
takeoff. Each airborne sample must still resolve to that instance in the flyer's active, unsuppressed sources.
The offline controls cover two flyers with Red Wings, suppression, substitution, an absent release, a pending
placement and a landing outside five seconds. A sampled loss requires a new `(SourceLost)` release for that flyer
and a ground measurement with no flight ownership. Run `20261214T191831Z` above remains diagnostic. Controller
qualification of `s07-rules-open` is unobserved.

| Tested commit | Permitted controller scenario | Run | Checks | Source observation |
|---|---|---|---:|---|
| `8b1b8a3` | `s07-review-open` | `20261214T195117Z` | 24/24 | 4,991 bound samples. One lost sample on B, then a new SourceLost release, zero flight height, zero entity height above the surface and no ownership within 0.049 s. |
| `8b1b8a3` | `s08-aim-steady-open`, Flight alone | `20261214T195432Z` | 12/12 | 3,120 bound samples. |
| `8b1b8a3` | `s08-aim-steady-open`, Call of the Wild 1.14.4c-2.1 | `20261214T195811Z` | 12/12 | 3,149 bound samples. |
| `58e869c` | `s07-review-open` | `20261214T205026Z` | 24/24 | The turn-end hook removed B's bound Red Wings. The scenario observed B's completed release and grounded state 0.0355 s after removal. The frame watch independently measured 0.033 s from its first lost sample. |

In the last run the developer override was off. A and B each received Red Wings, and each takeoff bound to its own
active instance. The watch counted 5,710 bound, one lost, zero foreign, zero substituted and zero unbound samples.
At release, B's flight height and entity height above the surface were both 0 m, with ownership false. The test reads
the event cursor immediately before removing the buff so a missed trigger or a fast transition between frames
cannot produce a pass without a release and a grounded flyer.

The controller's native receipt for that run records candidate `58e869c6002d3a2b712de66fa644470984945512`,
exit 0, a clean worktree and 167.6 s. The product DLL was `bb7035ec87f8b8a990b1d6565643746dd38b2bada45bba22a12dd536838dce8d`
and the harness was `419850daee626c17b94b66c11a32b866db1b5b41c9a8603d09f4c5dfc0b26c9d`. All four runs restored
the copy, matched the owner baseline and released the lock and reservation.

On the shipped comparison `b476b78`, attempt `20261214T200323Z` ended at startup without a result. Its root cause
is unestablished. A host-session restart interrupted retry `20261214T200841Z` after capture. Guarded recovery
restored the copy and verified matching owner-state hashes. Both attempts are incomplete.

The completed comparison used `a2da5b7`, with the same harness sources as `58e869c` and the product sources and
manifest from v0.1.3. Its offline gate passed 453 unit, 7 build-input and 79 transaction tests. Run
`20261214T205514Z` gave 8/12 on the shipped product. The valid-sweep, routine-refresh, vertical and invalid-target
checks failed. Film, sampling and source checks passed. There were 3,151 bound samples and zero lost, foreign,
substituted or unbound samples. The runner restored the copy and released the reservation.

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

Product on this branch, as built on DESKTOP:

| Product DLL | Heads |
|---|---|
| `cd82c97b94ed4d7f78e2d4512edcf500e23399386cddb652d5255c1fea0f6358` | the handoff head `b6c83dd` and every head up to `a73db8a` (those commits merge #23's work and change the harness and documents only) |
| `55982c01b56ec593eda497fc09e5f7ebf7e823bbd74848e8c7b318a6bd9885a4` | from `e24ced6`, after the first round's fix |
| `538315755c5a1285702ad92421c70a43864c5f9ab4ec4c66a3b55a079f017958` | from `350ca04`, after the second round's fix |
| `9c018a60f2fc87fbd9ec2c5d28a4cbc0a018e875903491c3fba7ee59dbbe538d` | from `c0e4009`, after the third round's fix |
| `fb6ab160486a68b8a8c844715cd9d7c2d30c8ab031f7026ff36decfd8bba91e2` | from `9b6c198`, after the fourth round's fix |
| `9bbbf8c67539f1a473aaa7134608c0a309678290596e934edac5e3d5b0b69c73` | from `0a10ddf`, after the fifth round's fix |
| `faa32a62996693336edcc9014c65c62a846325b8362abd4d036f83dc68a004c8` | from `2bc5749`, the owner's F2 (the pilot's approved climb after a release) |

### 4.1 Gates and pushes on #24

Every head pushed was gated on that commit before its push. Two kinds of gate appear below:
- *Offline gate:* `scripts/Test.ps1`, run by the lab's `run-gate.sh` in the clean worktree.
- *Controller receipt:* the agent-review `verify --gate test` receipt.

Totals are unit / build-input / runtime self-tests. Every gate exited 0.

| Head | Gate | Ran (UTC) | Totals | Push |
|---|---|---|---|---|
| `b6c83dd` (DATA's handoff head) | offline gate | 16:02:51 to 16:05:40 | 469 / 7 / 79 | not pushed from DESKTOP (DATA had pushed it) |
| `cb8098a` | offline gate | 16:59:13 to 17:01:09 | 469 / 7 / 83 | pushed 17:01:27; controller receipt 17:03:23, after the push |
| `2b1f5d0` | controller receipt | 18:11:31 to 18:13:26 | 477 / 7 / 85 | pushed 22:11:40 |
| `815dc3f` | controller receipt | 23:10:37 | 480 / 7 / 85 | pushed 23:10:41 |
| `8436502`, `371ce23`, `ff239f8` | controller receipts | 00:06:16, 00:17:13, 00:26:10 | 484, 485, 487 / 7 / 85 | not pushed (their native runs failed, 4.2) |
| `e24ced6` | controller receipt | 00:32:28 | 487 / 7 / 85 | carried by the next heads |
| `3266191` (merge of #23 `cb178d5`) | controller receipt | 00:54:08 | 491 / 7 / 85 | pushed 00:54:13 |
| `350ca04` | controller receipt | 01:34:18 | 499 / 7 / 85 | carried by the next head |
| `2302ebf` | controller receipt | 01:41:47 | 499 / 7 / 85 | pushed 01:41:52 |
| `c0e4009` | controller receipt | 02:18:30 | 503 / 7 / 85 | not pushed (its native run failed, 4.2) |
| `3099864` | controller receipt | 02:28:05 | 503 / 7 / 85 | carried by the next head |
| `71217be` | controller receipt | 02:38:36 | 503 / 7 / 85 | pushed 02:38:41 |
| `9b6c198`, `60400a8`, `30b5ad0` | controller receipts | 03:18:27, 03:36:34, 03:53:05 | 504 / 7 / 85 each | carried by the next head |
| `0a923b3` | controller receipt | 04:05:12 | 504 / 7 / 85 | carried by the next head |
| `08015dd` | controller receipt | 04:14:57 | 504 / 7 / 85 | pushed after its receipt (the head of the fifth DESKTOP review round) |
| `0a10ddf` | controller receipt | 05:02:31 | 506 / 7 / 85 | pushed 05:10:12 (the head the owner's decision was asked on) |
| `609dff0` (after the owner's amendment: merges of #23, F2, the amended checks, the documents) | controller receipt | 2026-12-14 19:37:25 | 512 / 7 / 85 | pushed 19:37:37 |

The three earlier gates, as their records read. The first two are the offline gate logs: the lab's
`gates/test-s08-diagonal-<head>-<time>.log`, with lines between the first and last left out. The third is the controller
receipt for `2b1f5d0`, kept in the enrollment's state:

```
test-s08-diagonal-b6c83dd-20261213T160251Z.log
HEAD=b6c83ddcb57cdf3c1d0f242679564c7a986a878f status=[] start=2026-12-13T16:02:51Z
RESULT total=469 passed=469 failed=0
RESULT total=7 passed=7 failed=0
RESULT total=79 passed=79 failed=0
Gate passed.
exit=0 end=2026-12-13T16:05:40Z HEAD=b6c83ddcb57cdf3c1d0f242679564c7a986a878f status=[]

test-s08-diagonal-cb8098a-20261213T165913Z.log   (the gate before the 17:01:27 push)
HEAD=cb8098a003736ad772f76c5f209cb0a5b98e8679 status=[] start=2026-12-13T16:59:13Z
RESULT total=469 passed=469 failed=0
RESULT total=7 passed=7 failed=0
RESULT total=83 passed=83 failed=0
Gate passed.
exit=0 end=2026-12-13T17:01:09Z HEAD=cb8098a003736ad772f76c5f209cb0a5b98e8679 status=[]

gate-test-2b1f5d0401dc-…-20261213T181326726500Z.json   (agent-review.gate-receipt.v1)
candidate=2b1f5d0401dcb4939f143b0ee0c1e0df038b3664 gate=test started=2026-12-13T18:11:31Z
recorded_at=20261213T181326726500Z duration_s=115.5 exit_code=0 passed=true worktree_unchanged=true
log tail: RESULT total=477 passed=477 failed=0 / RESULT total=7 passed=7 failed=0 /
          RESULT total=85 passed=85 failed=0 / Gate passed.
```

`status=[]` is `git status --porcelain` before and after: a clean worktree. No other record of these gates exists or is
claimed.

### 4.2 Native runs

| Run (`…-s08-diagonal-open`) | Commit | Result | Notes |
|---|---|---|---|
| `20261213T170328Z` | `cb8098a` | 10/10 | First DESKTOP run on #24. |
| `20261213T181332Z` | `2b1f5d0` | 11/11 | With `diagonal film`; its clip was the first committed one (43 frames, 1194307 bytes), since replaced. |
| `20261213T231047Z` | `815dc3f` | 11/11 | The head of the first DESKTOP review round. |
| `20261213T235637Z` | `a73db8a` | 10/15, failed | **Reproduction, round 1**: the new cases on the unfixed product (4.3). |
| `20261214T000622Z`, `001718Z`, `002616Z` | `8436502`, `371ce23`, `ff239f8` | 8/15, 10/15, 14/15, failed | The first fix's three attempts (4.3). |
| `20261214T003233Z` | `e24ced6` | no result | Launch failure (`steam_api64.dll`, section 3). Lab restored. |
| `20261214T003325Z` | `e24ced6` | 15/15 | The first round's fix. Its clip was committed in `b55efd6`, since replaced. |
| `20261214T005419Z` | `3266191` | 15/15 | The head of the second DESKTOP review round. Its own trace showed the pause and block writes of 4.3. |
| `20261214T012618Z` | `d29adc8` | 13/17, failed | **Reproduction, round 2**: the new judgements and cases on the round-1 product (4.3). |
| `20261214T013424Z` | `350ca04` | 17/17 | The second round's fix, first attempt. |
| `20261214T014247Z` | `2302ebf` | 17/17 | The head of the third DESKTOP review round, after a launch failure (`014157Z`). |
| `20261214T021130Z` | `e4a4373` | 19/21, failed | **Reproduction, round 3**: the new cases on the round-2 product (4.3), after a launch failure (`021041Z`). |
| `20261214T021835Z` | `c0e4009` | 19/21, failed | The product right; the harness counted the arrival's bounded completion as credit for a shift (4.3). |
| `20261214T022811Z` | `3099864` | 21/21 | The third round's fix. |
| `20261214T024426Z` | `71217be` | 21/21 | The head of the fourth DESKTOP review round, after three launch failures (`023846Z`, `023935Z`, `024337Z`). |
| `20261214T031011Z` | `b564f08` | 24/24 | **Reproduction, round 4**, on the round-3 product. Its checks passed, but its record shows the defect: the nudged flight's arrival completed 14.3 cm of route though the endpoint was 2 cm away. No check judged the completed frame then; `60400a8` adds that check. |
| `20261214T031922Z` | `9b6c198` | 24/24 | The fourth round's fix. |
| `20261214T032745Z` | scratch `c1c27bf` | 19/24, failed as expected | The round-4 harness on the round-2 product, before the completion guard (a local branch, never pushed): with the hold landing after the native move finished, the arrival was processed while held (5.3 cm paused, 2.7 cm blocked). |
| `20261214T033639Z` | `60400a8` | 23/24, failed | The corner: at the obstacle's step the nearest navmesh triangle did not contain the point, and the frame counted as unexplained (16.1 cm). `30b5ad0` looks for a containing triangle. |
| `20261214T034433Z` | scratch `8245665` | 18/24, failed as expected | The completion check on the round-2 product too: the drifted flight's arrival completed 18.9 cm of route. |
| `20261214T035311Z` | `30b5ad0` | 24/24 | |
| `20261214T040517Z` | `0a923b3` | 24/24 | The measurements in 4.4 and the clip in 4.5. |
| `20261214T041508Z` | `08015dd` | 24/24 | The head of the fifth DESKTOP review round. |
| `20261214T044401Z` | `460cf2b` | 25/27, failed | **Reproduction, round 5**: the round's cases on the round-4 product (4.3). |
| `20261214T045318Z` | `cdaefa1` | 24/27, failed | The idle case's revised trigger, still on the round-4 product; the corner failed once under the common-surface rule (4.7). |
| `20261214T050236Z` | `0a10ddf` | 25/27, failed | The fifth round's fix. The shove credited 11.8 cm and the idle shift missed its window: the owner's decision (4.7). Kept as 25/27. |
| `20261214T193744Z` | `609dff0` | 27/27 | Under the owner's amended scope (4.7), with F2 and the flight-source check: the shove credited 11.8 cm within its recorded 13.2 cm step (known limitation); the idle shift reported as not observed. |

Every run: game exit 0, owner state identical before and after, copy Mods empty, loader settings restored, Flight lock and
reservation released.

### 4.3 The product defects the review found, reproduced and fixed

**Round 1.** Reproduced on `a73db8a` (run `20261213T235637Z`) and fixed in `371ce23`, `ff239f8` and `e24ced6`:
- **A held Wings press did not hold the height on every path.** Held across a corner, 2.86 m was written while the button
  was down. Held across the arrival, 2.0 m was written, and the click was then refused. Discarded by a change of
  selection, the press left the hold set, and the flyer jumped 2.8 m at the arrival.
- **A displacement into the end of the route earned the rest of the climb.** A blocked A moved 3.9 m towards its point
  rose 1.98 m.

The fix has three parts:
- While a press is held, progress is recorded but nothing is written. On the release the trajectory is re-based
  (`Trajectory.Rebase`).
- A jump of more than one plausible step from the last observation is a displacement and is never credited
  (`Trajectory.PlausibleStep`, `Displaced`).
- The press's hold ends with the press.

The first attempt, `8436502`, and its mistakes are kept in the history.

**Round 2.** Reproduced on `d29adc8`, the round-1 product with the round-2 harness (run `20261214T012618Z`), and fixed in
`350ca04`:
- **Pause and block wrote one more step.** On the first paused frame, Flight wrote the height of the movement the engine
  had made on the frame before: 6.1 cm across the paused frames. The same happened under a block (6.1 cm). The first
  round's judgement measured from the first stationary frame, after that write, so it hid it.
  - *Fix:* while the game is paused nothing is credited or written.
  - *Fix:* while the unit cannot move nothing is written. A still unit keeps its anchor. Any shift while blocked is a
    displacement.
- **A small shift while blocked earned progress.** Standing still under a block 30 cm short, A shifted 12 cm into the
  arrival radius and was credited the 12 cm and 6 cm of height. The movement agent kept reporting it moving.
  - *Fix:* crediting needs the engine to let the unit move, on each frame and on the last step.
- **The arrival bound did not bound the write.** The trajectory's gap and the flyer's were bounded apart, so a steep
  arrival could write 40 cm and record 20.
  - *Fix:* the arrival makes the change actually needed from the altitude the flyer holds. It does so only when that
    change is at most 25 cm, and at most the order's own climb over the arrival radius, any corner shortfall and one
    unwritten step (`Trajectory.ArrivalCorrection`). The recorded correction is that change.
- **A late release jumped.** Released with 0.48 m of route left, the rest of the climb (2 m) was spread over it, about
  0.41 m in one frame.
  - *Fix:* a released press resumes at most at 2 m of height per metre of route, or at the order's own slope if steeper
    (`Trajectory.MaxReleaseSlope`). A release at the route's end keeps the height held, the arrival correction aside.
- **A failed press capture left its hold.** If the press's snapshot threw after the hold was taken, the press was
  discarded and the hold stayed.
  - *Fix:* the hold is taken through `HeldPressCapture`, which releases it if the capture fails.

**Round 3.** Reproduced on `e4a4373`, the round-2 product with the round-3 harness (run `20261214T021130Z`), where it
could be, and fixed in `c0e4009`:
- **A block dropped genuine travel or kept small drift.** On entering a block, movement since the last observation
  dropped the anchor even when the flyer had made that step before the block. Each sub-millimetre shift during a block
  kept the old anchor. In the reproduction a 12 cm shift made in 150 steps while blocked was credited (17 cm), and two
  blocks without any shift left a 29 cm progress deficit, so the flight ended 23 cm short.
  - *Fix:* on a block's first frame the move's step before it counts once. The position then is kept, and on the release
    any net shift from it, sudden or gradual, is a displacement.
- **Completion paths ran during a hold.** A move that finished just before a pause or block could still reach the corner
  or arrival writer on a held frame.
  - *Fix:* while the game is paused or the flyer cannot move, no corner and no arrival of a combined order is processed;
    they are processed once it resumes.
  - The new cases (a pause and a block applied as the move finishes) did not catch that one-frame window in either run;
    they triggered within 20 cm of the end. The fix rests on the code path, and both cases show nothing written and the
    arrival not processed while held.
- **A release credited the last held frame's travel as climb.** The re-base used the last confirmed progress, so the
  movement made since that observation counted as climb after the release.
  - *Fix:* the release first counts the movement flown under the hold up to that moment, then re-bases.
- **A reachable steeper resumed climb lost its arrival correction.** The correction converted height to distance at the
  order's original slope.
  - *Fix:* it uses the trajectory's own slope, the resumed one after a release.
- The trajectory's diagnostics state is now refreshed on frames that write nothing (paused, blocked, held).

The first fix run (`20261214T021835Z`) failed two checks. The product was right; my measure of a shift's credit counted
the arrival's own bounded completion of the last stretch (within the 15 cm radius). `3099864` measures the credit on the
frames the order is still pending and records the completion's step apart.

**Round 4.** Reproduced on `b564f08` (run `20261214T031011Z`, round-3 product) and, for the completion guard, on a local
scratch branch with the round-2 product (runs `20261214T032745Z` and `034433Z`); fixed in `9b6c198`:
- **An excluded shift came back at the arrival.** The arrival admitted the whole remaining distance against its 15 cm
  radius, so the 12 cm a block had excluded was completed there (14.3 cm completed for a 2 cm physical shortfall).
  - *Fix:* the trajectory remembers the distance displacements carried the flyer forward (`ExcludedMetres`). The arrival
    completes only the credited distance's shortfall (`CompleteRoute`), and the order completes at the height the
    credited distance earns (`CompletionTarget`). The nudged and drifted flights now arrive at 4.44 m, not 4.5 m.
- **A block's boundaries could lose or misattribute a step.**
  - *Fix:* a block's entry step counts as the move's own only when its agent was moving on the frame before.
  - *Fix:* on the release, the net shift during the block (from its first to its last blocked frame) is excluded, and
    the first resumed step counts from where the block left the flyer.
- **A release during a pause used stale progress.**
  - *Fix:* the release observes the travel flown under the hold also while paused (observing writes nothing).
- **The completion-path guard had no regression that told the paths apart.** Reading the native move's finished state
  directly (the leg's own `UnitMoveTo`, outside the product's tick), the harness now holds on a frame where the move has
  finished with the order pending. Both finished-move cases fail on the round-2 product and pass on the fix.

The commit message of `9b6c198` names its reproduction as on "6f0c3f3's parent harness"; that hash does not exist. The
reproduction was `b564f08` on the round-3 product (run `20261214T031011Z`), as `60400a8`'s message also records.

Regressions, offline:
- `TrajectoryTests`:
  - a jump, and a jump while the anchor is held;
  - the backlog behind a held anchor; a genuine last step;
  - the ordinary arrival change, a steep arrival with an unwritten step, and a 2 m shortfall;
  - a release spreading the rest; a release at the route's end; a late release at slope 2;
  - a failed capture releasing its hold.
- `DiagonalRulesTests`:
  - an isolated placement offset; the navmesh height from a triangle's own plane;
  - a press trace that must end on the completed order; the resumed climb against the distance flown;
  - a trace cut short;
  - a hold judged from its first frame;
  - the release frame's own change;
  - the release slope agreeing with the product's.

Regressions, native: six required checks for the presses and displacements:
- `diagonal held press discarded`, `diagonal held press corner`, `diagonal held press arrival` and
  `diagonal held press late`;
- `diagonal displaced into the end`, `diagonal nudged while blocked`, `diagonal drifted while blocked` and
  `diagonal reblocked`;
- `diagonal paused near the arrival` and `diagonal blocked near the arrival` (within 20 cm of the end);
- `diagonal paused after the move finished` and `diagonal blocked after the move finished` (the finished native move
  required);
- `diagonal held press released while paused`.

**Round 5.** The round's cases were committed before the fix (`460cf2b`, `cdaefa1`) and run on the round-4 product (runs
`20261214T044401Z`, 25/27, and `20261214T045318Z`, 24/27); fixed in `0a10ddf` (run `20261214T050236Z`, 25/27):
- **The accumulated exclusion of `9b6c198` could take back earned progress.** Shifted back and then forward to the same
  point while blocked, A lost progress it had flown.
  - *Fix:* `Trajectory.ArrivalCompletion` completes the confirmed progress by the physical shortfall to the route's end
    (and any corner shortfall still owed); progress never exceeds the flyer's position, so a displacement's distance stays
    out without being accumulated, and earned progress is never taken back. `ExcludedMetres`, `CompleteRoute(radius)`
    and `CompletionTarget` are removed.
- **The corner's terrain rule could set a frame apart on two different surfaces.**
  - *Fix:* a terrain step needs one common surface for the entity and the model, inside the triangle within a physical
    1 cm tolerance.
- **The shifted and released-while-paused checks did not require a completed order.**
  - *Fix:* they require the order completed at the height its credited progress earns, with the completion within the
    physical shortfall; a missed finished-move trigger starts no probe.
- **Two cases stayed open** and stopped the round for an owner decision (run `20261214T050236Z`, recorded as 25/27):
  - *shoved as released:* a 12 cm shift made in the frame a block clears was credited 11.8 cm, although the block's
    boundary frames admit only one frame's travel and 1 cm;
  - *shifted before moving:* the 5 cm shift never landed between the click and the move's start (the move had begun).
  - The corner on `cdaefa1` (run `20261214T045318Z`) also failed once under the common-surface rule, on a frame Flight's
    trajectory did not explain (4.7); it passed on `0a10ddf`.

The owner's amendment of 2026-12-14 decided the scope of those two cases and the corner (4.7).

### 4.4 What run `20261214T040517Z` measured

Each flight is sampled on every rendered frame from the click on, after the product's writes. The entity and the
rendered model are measured against the physics ground under them at that frame. The record keeps every second frame.
A flight's trace must reach within 20 cm of the route's end, with no probe failure; each did. The game rendered fewer
frames per second in this run than in the earlier ones (95 frames probed on the climb, against 158).

| Flight | Route | Frames probed | Last probe | Worst controller error | Entity / model above ground (unfiltered) | Arrival change |
|---|---|---:|---:|---:|---:|---:|
| Climb, 0.5 → 4.5 m | 8.00 m, 2 points | 95 | 7.95 m | 6.1 cm | 6.1 / 6.1 cm (6.1) | +7.1 cm |
| Descent, 4.5 → 0.5 m | 7.95 m, 2 points | 93 | 7.95 m | 6.1 cm | 6.3 / 6.3 cm (6.3) | −2.6 cm |
| Around an obstacle, 0.5 → 4.5 m | 7.29 m, 5 points | 93 | 7.29 m | 6.7 cm | 13.7 / 13.7 cm (13.7) | +3.5 cm |

At the obstacle's step there are two frames to account for:
- *Frame 1765, 4.99 m along:* set apart as a terrain step. The containing navmesh triangle's plane sits 0.205 m above the
  physics ground, and the entity and the model less the carrier stand 0.183 m above it, within 3 cm.
- *Frame 1761, 4.66 m along:* counted as an unexplained placement offset. The containing triangle there sits 0.239 m up,
  5.6 cm from the entity's 0.183 m.

The ground under the unit's footprint (a cast of its corpulence radius) caught the taller obstacle beside it on both
frames (0.69 and 0.74 m) and explains neither. The judged worst, 13.7 cm, includes the unexplained frame and is within
the 15 cm bound.

The terrain judgement used for each earlier run:
- `20261213T235637Z` (harness `a73db8a`): counted every ground-present frame (the corner failed).
- `20261214T000622Z` to `20261214T005419Z` (harness `c814b85` and later, up to `3266191`): set frames apart from the
  residual alone.
- `20261214T012618Z`, `20261214T013424Z` and `20261214T014247Z` (harness `d29adc8`): set frames apart from the nearest
  node's clamped position, which keeps the height it was asked at (`NATIVE-CONTRACT.md`).

Frames set apart in those runs are not independently explained. From `e4a4373` on, only a triangle's own plane (from
`b564f08`, only a triangle containing the point) or, from `0a923b3`, the footprint ground can set a frame apart.

Climb, expected against the entity above the ground at about 0, 2, 4, 6 and 8 m: 0.50 / 0.50, 1.45 / 1.39, 2.51 / 2.45,
3.45 / 3.39, 4.48 / 4.43 m. No ground was missing on any travelling frame.

Pause and block are judged from the engine's own state on each traced frame:
- Each took effect on the trigger's own frame (2355, 2637).
- On every paused frame (34), and on every frame A could not move (34), the height did not change, the first held frame
  included (under 0.04 mm).
- Both flights then arrived at 4.5 m.

Held as the move finished:
- *On a frame the harness saw A's native move finished with the order pending:* nothing was written and the arrival was
  not processed while held, paused or blocked. Released, both completed at 4.5 m.
- *Within 20 cm of the end:* the same.

The halfway Stop kept 2.44 m and the Stop short of arrival kept 4.34 m, with no change for 3 s.

Held press:
- *Discarded:* nothing was written while held. From the pointer-up at 4.16 m along and 1.68 m, the climb stayed within
  slope 0.74 on every pending frame (excess 0.0) and reached 4.5 m, with a completion of 6.6 cm.
- *Across a corner:* the same at slope 1.18 (excess 0.4 mm), completion 7.4 cm.
- *Released with 0.40 m left:* slope 2 (excess 0.0), completion 11.9 cm, ending at 3.28 m short.
- *Released during a pause:* nothing was written while paused, and the climb after it stayed within its slope.
- *Across the arrival:* A stayed at 2.47 m, and the click then landed A.

Blocked and moved:
- Blocked halfway and moved 3.9 m to 10 cm from the end: nothing was credited, and the order completed at the height its
  credited distance earned (2.59 m).
- Shifted 12 cm while blocked, at once or in 150 steps: no progress and no height while blocked, and no credit on any
  pending frame. The completion added at most 0.3 mm beyond the physical shortfall. Both arrived at 4.44 m.
- Blocked twice without being moved: confirmed progress within 12.2 cm of the distance flown at both releases, and
  arrived at 4.5 m.

### 4.5 The continuous-climb clip

[`diagonal-climb.gif`](diagonal-climb.gif) is the clip run `20261214T040517Z` wrote, unchanged. The source run, as its
own records read:

```
gate-native-0a923b3e2dbf-…-20261214T041106036018Z.json   (agent-review.gate-receipt.v1)
candidate=0a923b3e2dbf6f155138df0979b3a36b826441bd gate=native started=2026-12-14T04:05:13Z
recorded_at=20261214T041106036018Z duration_s=352.6 exit_code=0 passed=true worktree_unchanged=true
log tail: native gate: run=20261214T040517Z-s08-diagonal-open scenario=s08-diagonal-open verdict=True status=passed
          leak=False reservation=released commit=0a923b3e2dbf6f155138df0979b3a36b826441bd
          dll=fb6ab160486a68b8a8c844715cd9d7c2d30c8ab031f7026ff36decfd8bba91e2
          fixture=FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks
          fixture_sha256=4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7 third_party_mods=[]
          … "clip":{"frames":24,"steps":70,"every":3,"bytes":757009,"failure":null} …
          Native gate passed (s08-diagonal-open).

evidence/native/20261214T040517Z-s08-diagonal-open/run-summary.json
build_commit=0a923b3e2dbf6f155138df0979b3a36b826441bd dirty=false harness_sha256=953827d7…
restoration: clean=true leak=false owner_digest_before=owner_digest_after=8094d1bc… initial_differences={}
             remaining_differences=[] copy_mods_empty=true copy_params_restored=true
release: flight_lock_released=true reservation=released

clips/s08-diagonal-climb.gif   480×270, 24 frames, 757009 bytes,
sha256 3a60025cea59f3454cf491d7f157c6728a36e86b72d5bf23b505a49282f32b88 (the committed file's bytes)
```

The committed GIF has the same bytes as the run's own clip. Runs on later, documents-only heads write their own clips,
which are not committed.

The crop is centred, in the recorder's own units (fractions of the screen), on the flyer, the destination ring and its
footprint together. This run's lower frame rate gave 24 frames, against about 42 before.

Every third frame was looked at on a contact sheet:
- the ring stands whole at the top in the opening frames;
- A gains height as it travels toward it rather than climbing first;
- the ring, line and footprint stay in view, and A ends at the ring;
- in the closing frames the edge of the action bar shows along the bottom.

### 4.6 DATA's review rounds and what stays limited

DATA's three review rounds on #24, reconstructed from the commit messages, are posted as
https://github.com/howardreith/KingmakerFlight/pull/24#issuecomment-7677553557:
- round 1 → `6a55863`;
- round 2 → `71b49f1`;
- round 3 → `4005b84` and `34d4b78`;
- the native correction `b6c83dd` came after them.

The reviews' own texts are not on DESKTOP.

Limitations kept:
- Placement over a navmesh gap is not guarded.
- The game's own placement over a navmesh step can lift the entity for a frame (4.4, 4.7).
- A forward shove smaller than one plausible step, in a frame where the flyer is also moving and allowed to move, can
  still count as progress; at a block's boundary that step is speed × frame time + 1 cm (4.7, known limitation).
- A press released too late to make the rest of the change within its slope (2 m a metre without the pilot, the
  approved climb with it) ends the order below its height, and the order says so.
- After a displacement, the order completes at the height its credited distance earns, below its target by the
  displaced distance's share, and says so.

### 4.7 The owner's amendment of 2026-12-14

The owner accepted a narrow version of option (b) (`missions/owner-amendments/` in the lab, applied to the three
enrollments as revision 1). The failed run `20261214T050236Z` stays recorded as 25/27. Only these acceptance
requirements changed; every other diagonal check, and the ordinary-flight and restoration checks, stay required:

| Case | Before the amendment | Under the amendment (harness `e7a297f`) |
|---|---|---|
| `diagonal shoved as released` | nothing credited for the 12 cm shift (failed: 11.8 cm credited) | **known limitation**: the shift may be credited up to one plausible step at the block's boundary, the product's own bound recorded on the frames after the shift (speed × frame time + 1 cm), never more than the shift; the flight must still complete at the height its credited progress earns. The check is renamed `diagonal shoved as released (known limitation, owner amendment of 2026-12-14)`, and the run records the credit, the bound and the height effect under `knownLimitations`. |
| `diagonal shifted before moving` | required | **not observed** when the shift does not land between the click and the move's start: reported under `notObserved` with its measurements, no longer required, and judged as before when the window is reached. The offline regression `AShiftWhileTheAgentIsIdleIsNotCompletedAtTheArrival` stays. |

The bound is not a fixed cap. In run `20261214T050236Z` the flyer covered about 12.2 cm a frame (the trace's progress per
frame after the release), so one boundary step was about 13.2 cm, and the 11.8 cm credited is within it. Run
`20261214T193744Z` on `609dff0` records the bound itself on the five frames after the shift: speed 3.048 m/s, frame time
0.040 s, so 13.19 cm, and 11.82 cm credited (`knownLimitations`: height effect 5.9 cm). Its idle case again missed its
window: the move had begun when the shift landed (`shiftedBeforeMoving` false). It is reported under `notObserved` with
its raw record (`shiftCredited` 0.090 m, measured with the move already under way, so not a measurement of the idle
case; arrived at 4.5 m). On the 8 m course with a 4 m rise, 11.8 cm of route is about 5.9 cm of height. A faster flyer, a longer frame
or a steeper climb gives a larger bound and a larger effect. The cause inside the leg's resumption after a block is not
established. Shifts larger than one step, shifts during a block, pauses, ordinary resumed travel and bounded completion
keep their own required checks. `DiagonalRules.WithinBoundaryStep` holds the rule, with offline tests (the recorded
credit within 13.2 cm passes; the same credit against a 5 cm step, a larger shove, or a credit beyond the shift fails).

**Uneven ground at the corner.** The placement uncertainty accepted is the one recorded at this obstacle, with its raw
measurements; there is no blanket exemption. Columns: frame, metres along the route, then entity less carrier, navmesh
triangle plane, footprint ground and model less carrier, each minus the physics ground (metres):

| Run | Head | Frame | Along | Entity | Triangle plane | Footprint | Model | Judged |
|---|---|---:|---:|---:|---:|---:|---:|---|
| `20261214T040517Z` | `0a923b3` | 1761 | 4.655 | 0.183 | 0.239 | 0.735 | 0.183 | unexplained (5.6 cm off the plane), counted; worst 13.7 cm within the 15 cm bound |
| `20261214T040517Z` | `0a923b3` | 1765 | 4.994 | 0.183 | 0.205 | 0.687 | not in a step row | a step (entity above ground 3.378 m, expected 3.242 m) |
| `20261214T045318Z` | `cdaefa1` | 1751 | 4.668 | 0.207 | 0.239 | 0.735 | 0.207 | unexplained (3.2 cm off the plane); worst 16.1 cm, the corner failed |
| `20261214T050236Z` | `0a10ddf` | 1749 | 4.665 | 0.224 | 0.238 | 0.734 | not in a step row | a step on the common surface (entity above ground 3.238 m, expected 3.060 m) |
| `20261214T050236Z` | `0a10ddf` | 1753 | 5.000 | 0.192 | 0.204 | 0.686 | not in a step row | a step on the common surface (entity above ground 3.392 m, expected 3.245 m); unfiltered worst 17.8 cm, judged worst 6.7 cm |

A step row records the entity above the physics ground and the expected altitude in place of the model; the rule that
set it apart required the model on the same surface (`PlacementOfFrame`).

The record keeps every second sampled frame, so frame 1751 of run `20261214T045318Z` has no sample row. On the kept frames
either side, 1750 and 1752, the controller altitude rose from 2.963 to 3.055 m, so Flight was writing height through
that stretch; the record does not show whether it wrote on frame 1751 itself. A frame without a Flight write would not
establish that earlier Flight state made no contribution either. The current checks stay: one common surface for entity
and model, the point inside the triangle within 1 cm, the footprint ground recorded, unfiltered maxima kept, and the
15 cm bound on the judged worst.

**F2 (owner amendment): the pilot's approved climb after a release** (`2bc5749`). Under the maneuverability pilot a
released press resumed at up to 2 m a metre, so an order approved as an ordinary ascent could finish as a DC 20 steep
climb without a roll. `Trajectory.Rebase` now takes the approved maneuver's limit (`PilotRules.ResumedClimbLimit`: 45
degrees for an order approved as anything but a steep ascent); the order then ends below its height at its point and says
"arrived at its point at 3.0 m, below the 4.5 m ordered; the height reached stands." An approved steep climb keeps its
own slope; without the pilot nothing changed. Offline: the owner's example under the pilot ends at 3.0 m with the
resumed course no steep climb and nothing made up at the arrival; an approved steep climb resumes at its own slope 2;
pilot off reaches 4.5 m at slope 2; a descent has no limit. Its charge is #25's (F1).

**F3 (owner amendment): the flight source** (merged from #23, section 3). `s08-diagonal` runs under the source watch and
requires `flight source`: the override off, A's and B's Wings grants succeeded, every takeoff bound to the very Wings buff
active on that flyer, and every airborne frame bound to a buff of the flyer's own.
- At the corner's obstacle the game's placement sits on a surface the navmesh plane explains only within about 5 cm; one
  such frame counted as unexplained in run `20261214T040517Z` (13.7 cm, within the 15 cm bound).

### 4.8 Integrated source checks and two ordinary-flight regressions

On `2ae2a75`, the native gate for `20261214T211016Z-s08-diagonal-open` returned **25/27**. The 8 m ascent and descent each stayed within 6.1 cm of the expected altitude. The source watch counted 8,014 bound samples. The isolated copy restored and released its reservation.

- The Wings press across the six-point corner route held its altitude. The probe exhausted its ten-second observation window with the order still running. The last sampled position was 13.574 m along a 14.357 m route. Completion was unobserved and the check failed.
- The flight blocked twice without a shove reached its destination at 4.378 m against the ordered 4.5 m. The trace shows 12.1 cm of genuine travel immediately before each block went uncredited. The largest observed deficit at the release checks was 36.5 cm, including the current unsampled step.
- The separate deliberate 12 cm shove credited 12.0 cm against a measured 13.12 cm bound. The pre-start trigger missed its window. At the terrain corner, frame 1912 gave entity, triangle, footprint and model offsets of 0.192, 0.241, 0.737 and 0.192 m. That frame counted toward the 14.92 cm judged maximum. Frame 1917 met the common-surface check. The unfiltered maximum was 15.07 cm.

Commit `446e1e9` uses the delta passed by the game to its movement agents for the one-step boundary check. The earlier code used the incoming Unity frame duration. The diagnostic now reports the allowance used by the product at release. The test also records the game and Unity clocks. The corner probe waits up to 25 seconds and retains its frames through completion. Its arrival, maximum frame change, common-surface and source requirements still apply.


On `4028c31`, `20261214T212711Z` passed 27/27. Both block releases were measured, with a 12.21 cm maximum progress deficit, zero height change while blocked and a 4.5 m arrival. The held-corner trace reached completion and its largest frame change was 1.88 cm. The source watch counted 8,014 bound samples. The 12 cm shove credited 12.0 cm against a 13.19 cm boundary step. The pre-start trigger missed. The controller confirmed restoration and reservation release.

### 4.9 Steep screen-edge descent and the movement clock

**Focused result on `9e96ed4`.** The offline gate passed 514 unit tests, seven build-input checks and 85 runner tests. Run `20261214T221437Z` passed diagonal 27/27 after the incomplete startup `221348Z`. Run `20261214T222031Z` passed aim 31/31. Its screen-edge descent from 9 m reached 0.5 m over 3.004 m, with 30 native movement writes and a 13.8 cm final correction. Both completed runs used Flight alone and the DESKTOP fixture. The copy restored and released its lock and reservation.

The diagonal retest recorded two block releases, zero height change during the blocks, a 9.23 cm maximum progress deficit and a 4.5 m arrival. The held corner kept its height through the press and reached 4.5 m. Its largest change after release was 13.36 cm against the 19.17 cm limit. The source watch counted 7,581 bound samples. The deliberately injected 12 cm shove credited 12.0 cm within 13.192 cm, with a 6.00 cm height effect. Native pre-start coverage remained unobserved.

At the placement corner, frames 1960 and 1962 counted toward the judged maximum. Their entity, triangle, footprint and model offsets were respectively (0.155, 0.229, 0.726, 0.155) m and (0.175, 0.214, 0.696, 0.175) m. Frame 1961 satisfied the common-surface check, with 0.204, 0.221 and 0.717 m entity, triangle and footprint offsets. The maximum judged error was 13.45 cm and the unfiltered maximum was 15.76 cm.

The integrated combat branch first ran the 31-check aim scenario on `f259908`. Run `20261214T215017Z` passed 30/31. The upper and lower screen edges both selected the right height and kept the pin and label in place. On the return from 9 m to 0.5 m over 2.963 m, the flyer stopped 3.52 cm from its ground target at 0.857 m. The outstanding 35.7 cm of height exceeded the 25 cm arrival limit.

`33df9ef` followed a confirmed native step during the movement frame. It matched the unit, flight, game time, native starting position and trajectory anchor. Run `20261214T220003Z` then passed 31/31. The descent reached 0.5 m with a 1.4 cm arrival correction. The accompanying diagonal run `20261214T220344Z` remained **25/27**. Switching the sampling phase only at the end of an ordinary course produced a two-step display change after release. The straight held-press case measured 16.50 cm against 14.35 cm allowed, and the cornered one measured 26.77 cm against 20.12 cm allowed.

`53b2715` chooses the sampling clock for the whole approved route. A steep exploration route uses verified movement ticks when its slope over the normal arrival radius exceeds the 25 cm correction limit. An ordinary held or released route keeps its original sampling throughout. The existing maximum correction, release-slope and on-screen frame-change checks continue to apply.

## 5. Continuous flight in combat on DESKTOP

The full 8 m course rises from 0.5 m to 4.5 m. Its price is 12 m with either pilot setting. The combat harness computes the expected price from the measured route and height, and checks that it also matches the named course price. On the confirming click it records the active actor, turn identity, speed, displayed quote and available movement. It reads the remainder from that same turn and computes the spend from those two readings.

During a held Wings press the native move continues and altitude stays fixed. After release, the pilot limits a routine ascent to its approved maneuver category. Accounting tracks confirmed horizontal progress and the fraction of height actually gained separately. The owner's offline example ends at 7 m forward and 2 m of ascent and spends 9 m. Commits `c293157`, `2bc5749`, `febb14f` and `072acc4` contain the accounting, climb limit and combat tests. The held case starts with 5 cm spare. The dedicated exact-budget cases start with their quote plus the setup's 0.2 mm rounding allowance.

### 5.1 First focused combat runs

On `2d8a771`, Flight alone passed 10/11 with the pilot off (`20261214T210604Z`) and 10/12 with it on (`20261214T210746Z`). Both runs passed the held-Wings case. The pilot-off flyer travelled 7.2103 m, gained 1.8156 m and spent 9.0260 m. The pilot-on flyer travelled 7.1779 m, gained 1.3926 m and spent 8.5705 m. Each had a 12 m quote and 12.05 m available at the click.

The completed flights exposed an undercharge. The pilot-off flyer reached the exact point and height on the 12 m climb and spent 11.9875 m. Under the pilot, the 4 m exact ascent spent 3.9883 m, and the 6.15 m climb below 45 degrees spent 6.1206 m. The movement time charged by the game fell short of the distance covered. Flight had charged all the climb extra, so its existing cap left the confirmed walk partly unpaid.

In `f6541bb`, successful arrival settles that difference using the confirmed travel recorded before the trajectory's arrival correction. The settlement records the amount as `arrivalWalk`. The regression covers a flyer still short of its point, a completed climb, a shallow descent, repeat settlement and a changed speed. Commit `96461e7` also requires the same native turn object at the confirming click and checks the actual press, release and Stop positions.

### 5.2 Focused confirmation on 96461e7

The Windows gate passed 534 unit tests, seven build-input checks and 85 runner tests. All three completed native runs below used Flight alone. The first launch, `20261214T211853Z`, produced no scenario result. Its player log names a failure to load the Steam library. The underlying cause remains open. The runner restored the copy before retrying.

| Native scenario | Run (UTC) | Checks |
|---|---|---:|
| Combat, pilot off | `20261214T211942Z` | 11/11 |
| Combat, pilot on | `20261214T212124Z` | 12/12 |
| Dedicated exact-budget and overrun cases | `20261214T212322Z` | 10/10 |

| Observed order | Pilot | Quote (m) | Available at click (m) | Spent (m) | Remainder (m) |
|---|---|---:|---:|---:|---:|
| Full climb | Off | 12.000 | 12.050 | 12.0000 | 0.0500 |
| Held, released, stopped near 7 m | Off | 12.000 | 12.050 | 8.9992 | 3.0508 |
| Exact ascent | Off | 4.000 | 4.0002 | 4.0000 | 0.0002 |
| Exact descent | Off | 6.000 | 6.0002 | 6.0000 | 0.0002 |
| Full climb | On | 12.000 | 12.050 | 12.0000 | 0.0500 |
| Held, released, stopped near 7 m | On | 12.000 | 12.050 | 8.4155 | 3.6345 |
| Exact ascent | On | 4.000 | 4.0002 | 4.0000 | 0.0002 |
| Exact shallow descent | On | 4.000 | 4.0002 | 4.0000 | 0.0002 |
| Steep climb, failed DC 20 roll | On | 6.000 | 7.000 | 0.0000 | 7.0000 |

The full pilot-off climb settled 0.0395 m of confirmed travel beyond the native walk debit. The held-and-stopped flight settled zero arrival walk. Each accepted order had one matching settlement. The actor retained all 7 m after the failed steep climb and the repeat was refused. Each completed run recorded clean restoration, equal owner-state hashes and release of both the Flight lock and the shared reservation.

### 5.3 Final combined build

On `472aae52fb0b7a8bbf0b5055ccf96169e8f9ed3d`, all 32 stack/scenario pairs qualified with the same Release DLL and harness.

The earlier product at `436c5c3` passed 20 pairs before a budget fixture reused an expired turn. Its harness repair was tested at `4bac986`. That product's first modded pilot-on budget test passed 10/11 (`20261214T233727Z`). The 40 ft two-piece spare case spent 9.602672 m on a 9.592679 m quote. The walk charged 7.1786 m against 7.0687 m of travel, Flight had already charged 0.90 m of the 1 m extra, and bend fees were 1.524 m. Commit `472aae5` computes the remaining extra after walk overrun already observed, then preserves the existing 10 cm settlement allowance.

The focused modded retest `20261214T234433Z` passed 11/11. At 40 ft the walk on the spare case measured 7.1936 m for a 7.0687 m route. Flight charged 0.8750 m of the 1 m climb extra, with 1.5240 m of bend fees. The resulting 9.592723 m spend matched the 9.592679 m quote within 0.05 mm. The exact case also reconciled with a zero residual. Its regression and the original native assertions remain in the suite. The full table identifies each controller-backed native receipt, with any incomplete launches listed separately. [DESKTOP qualification matrix](README.md#desktop-qualification-matrix)

**Held Wings in combat.** The test reads the actor, turn instance, speed, quote and available movement on the confirming click. For the approved 8 m route rising 4 m, the independently computed price was 12 m. The held case adds 5 cm of available movement at setup. The harness pressed Wings near 2 m of travel, released the press near 6.5 m and stopped the flyer near 7 m. Altitude stayed fixed during the press. Travel and rise below are measured from the start. Spending is the click budget less the remainder on the same turn. Each completed order produced one settlement.

| Stack | Pilot | Run (UTC) | Quote (m) | Available at click (m) | Travel (m) | Rise (m) | Spent (m) | Remainder (m) |
|---|---|---|---:|---:|---:|---:|---:|---:|
| Flight | Off | `20261214T235707Z` | 12.000 | 12.050 | 7.1950 | 1.9112 | 9.1061 | 2.9439 |
| Flight + Call of the Wild | Off | `20261214T235849Z` | 12.000 | 12.050 | 7.1353 | 1.7370 | 8.8723 | 3.1777 |
| Flight | On | `20261215T000052Z` | 12.000 | 12.050 | 7.1868 | 1.4179 | 8.6047 | 3.4453 |
| Flight + Call of the Wild | On | `20261215T000250Z` | 12.000 | 12.050 | 7.2071 | 1.4222 | 8.6293 | 3.4207 |

The earlier pilot-on budget run `20261214T232525Z` passed 9/11. After the 40 ft exact flight reached its target, the exhausted turn ended. The following 40 ft spare, unrelated-debit and speed-change setups kept the old turn. Correction `b31e759` requires a live acting turn for each case. The retained checks on `20261214T233419Z` passed 11/11. The 40 ft spare flight spent 9.5927 m against a 9.5927 m quote with 10.5929 m available. The unrelated 0.20 m debit remained visible in the 4.2000 m total spend on the 4.0000 m flight. The speed-change flight reached its point and height and recorded the speed change in its settlement.

Both stacks also passed the dedicated exact-budget suite and the exact-cost cases within the two combat scenarios. Those combat cases start at the quoted cost plus 0.0002 m. The trigger at a failed steep climb and the subsequent same-turn refusal retain their own assertions.

**Deliberate loss at turn end.** The hook identifies B's own active, bound Wings before removing them, takes an event cursor, and checks for both B's new `SourceLost` release and the measured grounded state with no owned height. If either observation is missing the case fails. The independent frame watch can miss a transition between samples.

| Stack | Source-loss run (UTC) | Seconds from removal to confirmed landing | Bound airborne samples | Lost frame samples |
|---|---|---:|---:|---:|
| Flight | `20261215T002820Z` | 0.0411 | 5,651 | 1 |
| Flight + Call of the Wild | `20261215T003111Z` | 0.0365 | 5,624 | 1 |

**Diagonal scope.** Both runs observed two genuine block releases, no height change during either block, and arrival at 4.5 m. The separate injected shove is judged against the game’s measured boundary step. Each native receipt retains the credited distance, step bound, height effect and trigger status. The earlier missed pre-start triggers remain explicitly unobserved.

| Stack | Maximum progress deficit at ordinary block release | Height from the separate shove | Corner error after the common-surface check | Unfiltered corner error |
|---|---:|---:|---:|---:|
| Flight | 12.21 cm | 5.92 cm | 6.64 cm | 20.36 cm |
| Flight + Call of the Wild | 11.85 cm | 6.03 cm | 6.63 cm | 22.11 cm |

| Stack | Shove credit | Measured boundary step | Pre-start shift | Common-surface step frames | Frames with placement errors | Model error judged / unfiltered |
|---|---:|---:|---|---:|---:|---:|
| Flight | 11.82 cm | 12.94 cm | Unobserved. Movement began before the shift. | 2 | 0 | 6.64 / 20.36 cm |
| Flight + Call of the Wild | 12.00 cm | 13.19 cm | Unobserved. Movement began before the shift. | 3 | 0 | 6.63 / 22.11 cm |

The table below retains every frame identified by the common-surface test on either stack. The raw values are metres. At this corner the physics ground point, the navmesh triangle and the footprint can give different elevations. A frame is counted as a surface step only when both entity and model fit the same admissible surface. Other frames still count toward the 15 cm judged placement limit. The per-step records give the entity height and the surface offsets. The model maxima above are measured over the full trace.

| Stack | Frame | Along route | Entity less carrier above physics ground | Triangle above physics ground | Footprint above physics ground | Entity above physics ground | Expected altitude |
|---|---:|---:|---:|---:|---:|---:|---:|
| Flight | 1910 | 4.69 | 0.248 | 0.238 | 0.734 | 3.265 | 3.061 |
| Flight | 1914 | 5.024 | 0.225 | 0.205 | 0.687 | 3.405 | 3.244 |
| Flight + Call of the Wild | 1953 | 4.708 | 0.21 | 0.234 | 0.73 | 3.243 | 3.08 |
| Flight + Call of the Wild | 1954 | 4.761 | 0.25 | 0.229 | 0.725 | 3.33 | 3.109 |
| Flight + Call of the Wild | 1957 | 4.978 | 0.186 | 0.208 | 0.689 | 3.368 | 3.228 |

The first final-product modded corner run, `20261215T004850Z`, passed 26/27. On frame 1911 at 4.648 m, the entity, triangle, footprint and model offsets above the physics ground (with the carrier removed from the entity and model) were 0.183, 0.244, 0.740 and 0.183 m. On frame 1916 at 5.109 m they were 0.161, 0.198, 0.687 and 0.161 m. Neither frame met the common-surface rule. Both counted in the judged maximum of 16.47 cm, exceeding 15 cm. The controller tracked expected altitude within 6.65 cm. The run reached 4.5 m with a 4.70 cm correction. The failing frame region overlaps the earlier 16.1 cm miss in section 4.7. The cause of the intermittent placement error remains unresolved. The same-build repeat, `20261215T005553Z`, passed 27/27 under the same checks. It measured 6.63 cm judged and 22.11 cm unfiltered. Both receipts are in the matrix.

**Input observation.** The final steady-aim runs used injected gestures. Flight (`20261215T002153Z`) posted 300 window messages and measured Unity pointer travel of 0 px horizontally and 0 px vertically. Flight + Call of the Wild (`20261215T002455Z`) posted 300 window messages and measured Unity pointer travel of 0 px horizontally and 0 px vertically. All physical checklist cases and the original flashing report remain open. [Owner playtest](PLAYTEST.md)

## Candidate 3 held-Wings settlement

On native-tested `a9419679cb1fb875a717d9644beb2b6426d17ae3`, settlement reads verified horizontal travel from the trajectory and altitude change from its last successful height write. A held Wings press can advance the former while keeping the latter fixed. The regression uses the same cached state and final debit entry point as the game. On an 8 m route with a 1 m climb it flies to 7.6 m, holds at 1.45 m, and stops at 7.8 m. The charge is 8.750 m, including 0.950 m of ascent. Candidate 2 charged 8.699995 m in the executable reproduction. Holding a 4 m climb through arrival at 3.95 m of actual gain costs 11.950 m. The uninterrupted control costs 12.000 m.

### Focused native results

Travel and rise are in metres. Available movement is read on the committing click. Spent and left are read on the same turn. For Stop, travel is measured when the game receives Stop. A subsequent native walk debit and an independently measured unabsorbable walking overrun appear in separate columns. The test requires the full measured cost within 0.001 m and a single settlement while Wings is still held.

| Stack | Pilot | Run (UTC) | Ending | Quote | Available | Travel | Rise | Native debit after Stop | Walking residual | Spent | Left | Settlements |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight | off | `20261215T024249Z` | Stop while held | 9.0000 | 9.0500 | 7.8061 | 0.9331 | 0.1076 | 0.0000 | 8.8468 | 0.2032 | 1 |
| Flight | off | `20261215T024249Z` | Arrive while held | 12.0000 | 12.0500 | 8.0000 | 3.7297 | 0.0000 | 0.0111 | 11.7408 | 0.3092 | 1 |
| Flight | off | `20261215T024249Z` | Uninterrupted | 12.0000 | 12.0500 | 8.0000 | 4.0000 | 0.0000 | 0.0000 | 12.0000 | 0.0500 | 1 |
| Flight + Call of the Wild | off | `20261215T024459Z` | Stop while held | 9.0000 | 9.0500 | 7.8123 | 0.9329 | 0.1058 | 0.0000 | 8.8511 | 0.1989 | 1 |
| Flight + Call of the Wild | off | `20261215T024459Z` | Arrive while held | 12.0000 | 12.0500 | 8.0000 | 3.7558 | 0.0000 | 0.0000 | 11.7558 | 0.2942 | 1 |
| Flight + Call of the Wild | off | `20261215T024459Z` | Uninterrupted | 12.0000 | 12.0500 | 8.0000 | 4.0000 | 0.0000 | 0.0000 | 12.0000 | 0.0500 | 1 |
| Flight + Call of the Wild | on | `20261215T024731Z` | Stop while held | 9.0000 | 9.0500 | 7.7518 | 0.9394 | 0.1014 | 0.0000 | 8.7926 | 0.2574 | 1 |
| Flight + Call of the Wild | on | `20261215T024731Z` | Arrive while held | 12.0000 | 12.0500 | 8.0000 | 3.7583 | 0.0000 | 0.0371 | 11.7954 | 0.2546 | 1 |
| Flight + Call of the Wild | on | `20261215T024731Z` | Uninterrupted | 12.0000 | 12.0500 | 8.0000 | 4.0000 | 0.0000 | 0.0000 | 12.0000 | 0.0500 | 1 |
| Flight | on | `20261215T025019Z` | Stop while held | 9.0000 | 9.0500 | 7.8080 | 0.9345 | 0.1219 | 0.0000 | 8.8644 | 0.1856 | 1 |
| Flight | on | `20261215T025019Z` | Arrive while held | 12.0000 | 12.0500 | 8.0000 | 3.7664 | 0.0000 | 0.0000 | 11.7664 | 0.2836 | 1 |
| Flight | on | `20261215T025019Z` | Uninterrupted | 12.0000 | 12.0500 | 8.0000 | 4.0000 | 0.0000 | 0.0000 | 12.0000 | 0.0500 | 1 |

| Run | Stack | Result |
|---|---|---|
| `20261215T024249Z-s08-combat-off-open` | Flight | passed 13/13 |
| `20261215T024459Z-s08-combat-off-open` | Flight + Call of the Wild | passed 13/13 |
| `20261215T024731Z-s08-combat-open` | Flight + Call of the Wild | passed 14/14 |
| `20261215T025019Z-s08-combat-open` | Flight | passed 14/14 |
| `20261215T025240Z-s06-aim-handover-open` | Flight | passed 32/32 |
| `20261215T025540Z-s06-exact-budget-open` | Flight | passed 10/10 |
| `20261215T025727Z-s07-budget-open` | Flight | passed 11/11 |

The focused runs cover both pilot settings and both mod stacks. The two Flight-only Sprint 06 cases exercise a superseding height command and exact-budget arrival. The Flight-only Sprint 07 budget case checks a speed change and an unrelated movement debit, since the interrupt now closes the native walk account at Stop. Each qualifying controller receipt binds the loaded DLL and harness to this build, verifies the requested stack, and records the restored disposable copy, unchanged protected-owner digest and released reservation.

Candidate 2's full matrix applies to `472aae5`. All 32 scenario/stack pairs eventually passed in 37 attempts, including four incomplete launches and one retained corner failure. The same-build corner repeat met the judged limit. The accepted single-step displacement and uneven-ground limitations, the unobserved pre-start shift, and the pending physical-input checks carry forward. Pro closed F2 through F4 on candidate 2. The follow-up settlement correction awaits owner review.

| Local archive or component | SHA-256 |
|---|---|
| Candidate 3 ZIP | `91df3911b8536558ffe935cc0beedcf5bb4f38c85afe0d5503f40ea0870eae75` |
| KingmakerFlight.dll | `ff907745fa4be1ac37e92b2d314d51165559e0d20388786cbf0c67e88ca2f77a` |
| Runtime harness | `136cd85df6556de0778475a5c33918de79c76df305dd73b3be9bad4d47201f0e` |
| Info.json (0.1.3) | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |

### Earlier focused attempts

| Run | Revision | Checks |
|---|---|---:|
| `20261215T023413Z-s08-combat-off-open` | `075ceb4` | 11/13 |

## Candidate 4 — late Page Up during a climb

The pilot-off order starts at 0.5 m, travels 8 m and requests 1 m of ascent. An accepted or refused Page Up ends the old climb. Its native move keeps reporting verified travel to settlement. The height written before the key stays fixed in the original account. The key keeps its own price and message.

In the deterministic 0.1 m replay, a key at 7.8 m follows 0.975 m of ascent. The refused case spends 8.975 m of 9.05 m. The accepted case spends 9.975 m of 11 m, including the new 1 m climb. Candidate 3 spent 8.900 and 9.900 m. The held-Wings control spends 8.975 m and the earlier accepted key at 4 m spends 9.500 m.

In Kingmaker the key fell on different movement ticks. Each passing case below observed an outstanding ascent charge, continued level travel, a separately measured key debit and exactly one settlement on the committing turn. The expected total accounts for any independently measured native walking overrun the ascent could no longer absorb. Units are metres.

| Run (UTC) and stack | Key | Available on click | Travel at key | Ascent before key | Key cost | Actual travel | Native walk debit | Expected spend | Measured spend | Remaining |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 20261215T050121Z Flight | refused | 9.0500 | 7.7574 | 0.9544 | 0.0000 | 8.0000 | 8.0013 | 8.9544 | 8.9545 | 0.0955 |
| 20261215T050121Z Flight | accepted | 11.0000 | 7.8164 | 0.9618 | 1.0000 | 8.0000 | 8.0602 | 9.9618 | 9.9618 | 1.0382 |
| 20261215T050725Z Flight + Call of the Wild | refused | 9.0500 | 7.8008 | 0.9599 | 0.0000 | 8.0000 | 8.0141 | 8.9599 | 8.9599 | 0.0901 |
| 20261215T050725Z Flight + Call of the Wild | accepted | 11.0000 | 7.7704 | 0.9590 | 1.0000 | 8.0000 | 7.9931 | 9.9590 | 9.9590 | 1.0410 |

The harness-only predecessor `77a7fd0` loaded the exact candidate 3 DLL `ff907745fa4be1ac37e92b2d314d51165559e0d20388786cbf0c67e88ca2f77a`. Its 13/15 run `20261215T045846Z-s08-combat-off-open` retained the two witnessed failures. The refused key spent 8.8688 m against 8.9506 m expected. The accepted key spent 9.9254 m against 9.9602 m expected.

On product and harness commit `32a6348aa1929334f5f30c01a8d5c1080d5b849f`, 15/15 checks passed on Flight alone and 15/15 passed with Call of the Wild. Both runs include held Stop, held arrival and an uninterrupted climb. The tested DLL is `fc5c6fc5e2e117c976da38797d1dc6eb108ddaa46fd476f21835b7fb191c111b` and the harness is `8c1a631673bd97c5a77a8e144257b3bd6f25ca2ae9bf06d1bb23dd11cb199ccc`. The first modded attempt at this same head, `20261215T050350Z-s08-combat-off-open`, passed 12/15. The accepted-key window was unobserved because the order ended at 5.840 m after a speed change. Its exact-budget and next-actor checks also failed. The unchanged repeat passed. All four attempts verified restoration and released the reservation. The key command was delivered through the product handler. Hardware acceptance, including real-mouse flashing, remains open. Earlier matrix and corner receipts retain their original product identities.
