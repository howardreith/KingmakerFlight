# Sprint 06 evidence: hover stance, 0.5 m takeoff, aerial aiming, no panel

## Candidate 5: the fourth review round (2026-12-11)

**After the owner's fourth review** (one correction on #16; #14, #15 and #17's product cleared; no new full matrix
required for the isolated change). It supersedes candidate 4 (commit `b8d435a`, DLL `0fb9c886…`), whose evidence is
kept below as it was.

Candidate 5: product DLL SHA-256 `73a07e9098a7b2afb1c6b4fb4139103dfdc373b1bc3ad9053ff666c4ab4e08be`, the same file
built from every commit from `1c92b2b` (the correction merged) to the documentation head; the focused runs below are
on `8075c5d`. The only product change since candidate 4 is `8029b56` (one condition).

### The finding and the correction

| Finding (#16) | Correction | Native (`s06-aim-handover-open`) |
|---|---|---|
| A refused click could bring its old aim back under a new press of Ctrl (released during the route check, pressed again over the interface): the old preview took the pointer and a further click could approve the old destination | A refused click keeps its preview only while the click's own press of Ctrl is still down (`ReleaseUnlessHeld` honours `CtrlReleasedSinceClick`) | New check: the click refused as dearer (the flyer 9 cm farther) with a new press down leaves no aim and no preview, the pointer is not held over the interface or the world, and a further click approves nothing. Kept: with the original press down, the refused preview stays and a second click approves the new cost ("aim drift: a second click on that preview approves the new cost") |

**Before** (`175446Z`, the regression on the candidate 4 product, DLL `0fb9c886…`): after the refusal the aim and its
preview were back, the pointer was held on 3 of 3 frames over the world, the further click was held, and an order was
committed: the flyer moved 3.09 m. **After** (four runs on `8075c5d`): no aim, no preview, 0 of 3 frames held, the
further click not held, nothing committed, nothing moved.

### The two evidence corrections

- **Input after Ctrl comes up.** The frames are now sampled one by one: in every run the pointer's tick was held on
  the first frame after the test released Ctrl and ran on the second and third. On that first frame the tick can
  still read the test's injected input of the frame before (the injector supplies a frame's input in its own Update,
  which may come after the tick), so the claim is narrowed to "within one frame". Real input is read in the frame
  itself; the physical check is step 16.
- **Ability targeting** with the kept Ctrl press is now step 18 of section 3 of `PLAYTEST.md`, and the refused click
  under a new press is step 19.

### Native runs on candidate 5

`s06-aim-handover-open` on `8075c5d`, 32 checks: Flight alone `190441Z` 32/32, `191545Z` 32/32; with Call of the Wild
1.14.4c-2.1 `190757Z` 32/32, `191141Z` 32/32. Offline gate on the documentation head: 364 / 7 / 79. No run left an
owner-state difference; every reservation was released. As the review allowed, the full matrix was not run again for
this one-condition change; candidate 4's matrix (below) stands for everything else.

### Runs of this round that did not pass, and what each was

| Run | Commit | What it was |
|---|---|---|
| `175424Z`, `190742Z`, no result | `3c5e431`, `8075c5d` | The game ended at startup (`steam_api64.dll` not loaded); the next start was fine |
| `175446Z` 28/32 | `3c5e431` | The "before" run on the candidate 4 product: the new check failed as it should. Two game-click checks also failed: see the next row. The Ctrl-up check failed on its first frame: narrowed, above |
| `180329Z` to `185958Z`, 12 runs, 30/32 each | `1c92b2b`, `a04dab7`, `8265039` | **Harness.** The two game-click checks: with the desktop's real pointer over the world, the game's ordinary move in turn-based combat (its click handler, its formation step, and a plain player move alike) follows the game's prediction for that pointer, not the test's point, so the character did not reach the test's point; two runs with Call of the Wild reached it and the airborne move reported "Interrupt". In all twelve Flight cancelled its order and asked for no route, and the new check passed. The test's game order now walks a straight forced path to the test's point, and arrival is judged by position (`8075c5d`) |

---

### Candidate 4: the third review round (2026-12-11)

**Replacement candidate after the owner's third review** ("Request changes on #16": three findings where Flight did not
respect the player's latest instruction, and one correction to the check sheet; #14, #15 and the product changes of #17
remain cleared). It supersedes candidate 3 (commit `1c3a2f1`, DLL `50beab4a…`), whose evidence is kept below as it was.

Candidate 4: commit `b8d435a` (the tested head of PRs #14 to #17; every product change of this round is on #16 and
reaches #17 by merge), product DLL SHA-256 `0fb9c8866d848ad967a5bf50465dbe58ccff421d0a0595a293e9c589e39184a6`. Every run below was made from a clean checkout of the commit named
for it, in the isolated copy, with a clean restoration (no owner-state difference) and the reservation released.
Physical mouse, keyboard and controller input, and how things read to the eye, are the owner's (`PLAYTEST.md`).

#### What the review asked for, and where it is answered

| Finding (#16) | Answer | Offline (`AimPlanTests`) | Native (`s06-aim-handover-open`) |
|---|---|---|---|
| 1. A cancelled flight could still request another route | Whether a waiting click is still the player's latest word (Escape, ability targeting, a newer height command, Stop or another order) is settled before anything more is asked of the pathfinder for it; an aim that ends in a frame asks for nothing in it | (native behaviour) | The game's click during a waiting order, twice: plain, and with Flight's search first taken over (and asked again) and the newer order's search on the agent before Flight looks again. No route request after the click; the character reaches the game's destination and stops |
| 2. A second click while holding Ctrl could become a ground order | After a confirmed click the press of Ctrl it was made with stays Flight's until Ctrl comes up: a second click is not handed to the game and starts no aim. Only that press; given up in ability targeting, outside ordinary play and in gamepad mode | (native behaviour) | A second click at another point with Ctrl still down, after a height change made at once and during a travelling order; Ctrl up; a new press; a Ctrl pressed anew during the route check |
| 3. Cancelling an old order hid the newer command's result | The newer command's message is never replaced. One neutral line is added under it ("Pending flight order cancelled."); the reasons no longer say the height changed | `AHeightKeyWhileTheClickWaits…`, `AHeightCommandDuringTheWalk…` (the two wordings) | The display read after a Page Up that was carried out, after one that was refused, and at arrival after keys on the way, through the keys' own handler |
| Check sheet: step 10 disagreed with step 15 | Step 10 now says a height key does not stop the move; only the height change on arrival is dropped | | |

#### Before and after

The regressions were first run against the candidate 3 product (harness only, commit `0ea8b2f`, DLL `50beab4a…`), then
against the corrected product. `s06-aim-handover-open`, Flight alone:

| | Candidate 3 product (`151629Z`, 21 of 30) | Corrected (`151934Z`, 30 of 30, on the first corrected merge `451c2bc`; 31 of 31 on candidate 4) |
|---|---|---|
| Route requests after the game's click (newer search already on the agent) | 1 | 0 |
| Pointer's tick held with Ctrl still down after a confirmed click (12 frames) | 1 of 12 (height change), 0 of 12 (travelling) | 12 of 12, 12 of 12 |
| Display after a Page Up carried out while a click waited | "flight order cancelled: the character's height was changed since the click." | "Flight Tester: flying at 4.0 m (3.3 ft of movement spent; 26.2 ft left this turn)." and "Pending flight order cancelled." |
| Display after a Page Up refused (1.6 ft left) while a click waited | the same line, for a height that never changed | "Flight Tester: cannot change altitude: not enough movement left: 3.3 ft of altitude needs 3.3 ft of movement, 1.6 ft left." and "Pending flight order cancelled." |
| Display at arrival after keys on the way | "Flight Tester: the character's height was changed since the order; the climb was not made." alone | the last key's receipt, and under it "Flight Tester: a height command was given since the order; the climb was not made." |

An earlier "before" run (`151209Z`, 22 of 30, commit `1971558`) showed findings 2 and 3 but not 1: the game had not yet
started its own search when Flight looked again, so the old order of checks did no harm in that timing. The regression
was then made to start the newer order's search on the agent in the step of the game's click (`0ea8b2f`).

#### Offline gate

`scripts/Test.ps1` on `b8d435a` (clean checkout): unit tests 364 of 364, build-input self-tests 7 of 7,
runtime-transaction self-tests 79 of 79; gate passed. (No new unit test methods in this round; the two height
wordings and the neutral line are asserted inside existing ones.)

#### Native runs on candidate 4

All on `b8d435a`, product DLL `0fb9c886…`. Run IDs are the time part of `20261211T…Z`; "n/n" is the scenario's own
checks. Every scenario of the earlier matrices was run again on both stacks.

| Scenario | Flight alone | + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| `s06-aim-handover-open` | `153727Z` 31/31; `155833Z` 31/31; `161350Z` 31/31 | `162019Z` 31/31; `164801Z` 31/31; `171410Z` 25/31 **did not pass** (see below); `172314Z`, `172610Z`, `172907Z` 31/31 on `13a4b48` |
| `s05-aim-open` | `154014Z` 31/31; `161634Z` 31/31 | `162329Z` 31/31; `171716Z` 31/31 |
| `s06-aim-marker-open` | `154401Z` 15/15 | `162813Z` 15/15 |
| `s06-exact-budget-open` | `154553Z` 10/10; `154731Z` 10/10; `154905Z` 10/10 | `163104Z` 10/10; `163340Z` 10/10; `163615Z` 10/10 |
| `s05-transition-open` | `155042Z` 9/9 | `163844Z` 9/9 |
| `s05-toolbar-open` | `155215Z` 21/21 | `164039Z` 21/21 |
| `s05-source-stack` | `160109Z` 13/13 | `165053Z` 13/13 |
| `s06-panel-hidden-open` | `155431Z` 11/11 | `164313Z` 11/11 |
| `s04-ui-panel-open` | `155540Z` 21/21 | `164438Z` 21/21 |
| `s06-key-cost-open` | `155725Z` 9/9 | `164638Z` 9/9 |
| `s03-hover-open` | `160245Z` 20/20 | `165236Z` 20/20 |
| `s03-hover-unload` | `160424Z` 6/6 | `165439Z` 6/6 |
| `s06-pose-bodies-open` | `160459Z` 10/10 | `165533Z` 10/10 |
| `s02-movement-open` | `160646Z` 16/16 | `165739Z` 16/16 |
| `s06-takeoff-open` | `160801Z` 24/24 | `165912Z` 24/24 |
| `s04-gamepad-open` | `160945Z` 26/26 | `170110Z` 26/26 |
| `s03-source-play` | `161156Z` 17/17 | `171151Z` 17/17 |
| `s01b-controls` | `161254Z` 16/16 | `171303Z` 16/16 |

46 runs on `b8d435a` (23 on Flight alone, 23 with Call of the Wild): 45 passed, 1 did not, `171410Z` `s06-aim-handover-open` with Call of the Wild (below). After a harness correction (`13a4b48`, test harness only; the product DLL is the same file, `0fb9c886…`) the scenario passed 31 of 31 three times with Call of the Wild and once on Flight alone (`173204Z`). No run left an owner-state difference, and every reservation was released. `s06-exact-budget-open` was run three times on each stack; `s06-aim-handover-open` three times on each stack on `b8d435a` and four more on `13a4b48`; `s05-aim-open` twice on each. In `s01b-controls` the keys were window messages to the game on both stacks (16 of 16).

#### What was measured (`s06-aim-handover-open`)

In all nine passing runs on candidate 4 (five with Call of the Wild), the same to the millimetre:

- **The game's click during a waiting order:** the character walked 2.50 m to the game's point and stopped there
  (0.00001 m from it), plain and with Flight's search first taken over and asked again once before the click (the
  newer order's search on the agent before Flight looked again). Route requests by the product after the game's
  click: 0 in both.
- **A second click with Ctrl still down:** the game's pointer tick was held on the second click and on 12 of 12
  observed frames, for the height change made at once and for the travelling order; no aim started, the first order
  arrived, nothing was superseded. With Ctrl up the tick ran again (sampled three frames later; the frame-by-frame figures are in candidate 5's section); a new press aimed again. A Ctrl
  pressed anew over the interface during the route check was not kept (the tick ran with it down, over the interface
  and over the world).
- **The display**, read after each height key through the keys' own handler:
  - Page Up carried out while a click waited: "Flight Tester: flying at 4.0 m (3.3 ft of movement spent; 26.2 ft
    left this turn)." and under it "Pending flight order cancelled.";
  - Page Up refused with 1.6 ft left: "Flight Tester: cannot change altitude: not enough movement left: 3.3 ft of
    altitude needs 3.3 ft of movement, 1.6 ft left." and the same line under it;
  - keys during a move-then-climb, on arrival: the last key's receipt, and under it "Flight Tester: a height command
    was given since the order; the climb was not made.".
- The rest of the scenario's stages (pointer while waiting, drift, competing search, camera at the edge, the readout
  at four screen sizes) gave the candidate 3 figures again.

#### Runs of this round that did not pass, and what each was

54 native runs of Flight were made in this round on five commits (and four by a research session in its own windows);
4 did not pass. None left an owner-state difference or an unreleased reservation.

| Run | Commit | What it was |
|---|---|---|
| `151143Z` `s06-aim-handover-open`, no result | `1971558` | The game ended at startup (`steam_api64.dll` not loaded); the next start was fine |
| `151209Z` `s06-aim-handover-open` 22/30 | `1971558` | The new regressions on the candidate 3 product: findings 2 and 3 shown; finding 1 not, because of its timing. The regression was made discriminating |
| `151629Z` `s06-aim-handover-open` 21/30 | `0ea8b2f` | The discriminating regressions on the candidate 3 product: all three findings shown (the "before" column above) |
| `171410Z` `s06-aim-handover-open` 25/31, with Call of the Wild | `b8d435a` | **Harness.** Midway through the run the flyer's turn object was replaced by the game, and the scenario kept setting the turn's movement through the old one: the product quoted "20 ft left" where 9 m had been asked for, and decided accordingly (a "refused" Page Up was carried out; an "exact total" order was refused as dearer, not for movement). Six checks failed. The product's decisions were consistent with the budget it read. The harness now sets and reads movement through the unit's live turn (`13a4b48`) and counts replacements; in the four reruns none occurred, so the correction itself was not exercised |

The matrix was paused once at a run boundary for another session's ten-minute window; the four remaining runs were
made after it.

#### Evidence kinds and limits of this round

- **Injected, not physical**, as before: the gesture is the product's own per-frame input read, supplied by the test.
  No physical mouse button, Ctrl or Shift key was pressed. That a second click does not reach the game is shown by
  the game's pointer tick not running on its frames, not by a click the game ignored.
- **The game's ordinary click** is the game's own handler; in every run it had no predicted path (the desktop's
  pointer was not over the world), so the handler's own next step was called
  (`ClickGroundHandler.MoveSelectedUnitsToPoint`). A Shift five-foot step was not run.
- **The newer order's search** in the replacement regression is started by the test on the flyer's agent in the step
  of the game's click. The game starts its own with the order's first tick; whether that comes before or after
  Flight's next frame in a real session is not known from a run (in `151209Z` it came after).
- **The height keys** go through the keys' own handler (`FlightApi.KeyCommand`: the command and the message, no key
  delivery). Real key presses are covered by `s01b-controls` and `s06-key-cost-open`, not in this interaction.
- **Not run:** ability targeting begun with the kept Ctrl press still down (the press is then given up); a landing
  (End) while a click waits; an Escape in the same frame as a height key; a route answered after the click's 1.5 s.
  These are at source level, from the independent review.
- **The startup failure** of the copy (`steam_api64.dll` not loaded) occurred again in this round (run `151143Z`; and the other sessions reported it in their own runs).
  Each time the next start was fine.

#### Stills

All 44 stills in this folder were taken again from the candidate 4 runs (same names, same crops). The readout's
lines are unchanged from candidate 3; the stills that show a message after a height key are not part of the set.

---

#### Candidate 3: the second review round (2026-12-11)

**Replacement candidate after the owner's second review** ("Request changes on #16": four findings on the aim, and
four corrections to the check sheet; #14, #15 and the product changes of #17 cleared). It supersedes candidate 2
(commit `ccc02da`, DLL `863a3a38…`), whose evidence is kept below as it was.

Candidate 3: commit `1c3a2f1` (the tested head of PRs #14 to #17; every product change of this round is on #16 and
reaches #17 by merge), product DLL SHA-256 `50beab4ab3e0fb46d1ee25412ef3f32c47b52b27246f3f7be38aad03a631efc9`. Every run below was made from a clean checkout of that commit,
in the isolated copy, with a clean restoration (no owner-state difference) and the reservation released. Physical
mouse, keyboard and controller input, and how things read to the eye, are the owner's (`PLAYTEST.md`).

##### What the review asked for, and where it is answered

| Finding (#16) | Answer | Offline (`AimPlanTests`) | Native (`s06-aim-handover-open`) |
|---|---|---|---|
| 1. A newer altitude command could be reversed | The click records what it approved (`AimApproval`). A height command, carried out or refused, cancels a waiting click and leaves a running order's own height change unmade, also when the height went away and back; the order's marker goes with it | `AHeightKeyWhileTheClickWaits…`, `AHeightCommandDuringTheWalk…` | Page Up while waiting; Page Down and Page Up while waiting; a refused Page Up while waiting; Page Up and Page Down during the walk |
| 2. Flight could still swallow a Shift-click | The pointer is held only while an aim is shaped, while the confirming button is down, or while Ctrl is held; a click that only waits for its route does not hold it, and a game order given then replaces it | (native behaviour) | The route answer withheld: the pointer's tick not held on any frame of the wait; the game's own ground click carried out and the flight order cancelled; with nothing else asked the click is carried out; with Ctrl held the tick is held |
| 3. The quote could use a stale starting position | The route's first piece follows the flyer while shown and again at dispatch; a dearer order needs a second click; with exactly the total it is refused before anything moves | `AFlyerThatDriftedNineCentimetres…`, `TheClickApprovesOneSequenceAndItsCostAsAMaximum` | 9 cm farther: shown; refused at exactly the total; refused as dearer then approved by a second click; 9 cm nearer carried out |
| 4. The Ctrl hint obscured the combat interface | The hints are lines of the altitude readout in the upper left; nothing of Flight's is drawn over the game's bars | hint texts | Idle and aiming in turn-based combat at four screen sizes: on screen, upper left, nothing of the game's interface under it |
| Tracked, not blocking: the intermittent "no route to that point" with Call of the Wild | Root-caused and fixed. The game's pathfinder serves one search per character's agent; its own click prediction for the acting character cancels Flight's search or hands it back unsmoothed and unanswered. Such a search is asked again (at most four times); nothing in the route's judging is relaxed | `ASearchThatAnotherSearchOnTheAgentTookThePlaceOf…` | Another search started in the call of Flight's own: four previews and two clicks. Before the fix every one was refused (`20261211T073252Z`) |
| Asked for as a test: screen-edge aiming with the game's camera scrolling on | The two collided by design (the gesture pushes against the edge the camera scrolls from). Added: the camera's edge reading is zero while an aim is shaped | (native behaviour) | The setting on and the camera's edge reading replaced by the test: the camera scrolls before and after the aim, not during it |

The four corrections to the check sheet are in `PLAYTEST.md` (3.5 m after three Page Ups; the takeoff refusal starts
grounded; the controller panel disappears on a switch, against the Sprint 04 sheet; the cost guarantee with its two
exceptions), with new steps for this round's changes.

##### Offline gate

`scripts/Test.ps1` on `1c3a2f1` (clean checkout): unit tests 364 of 364, build-input self-tests 7 of 7,
runtime-transaction self-tests 79 of 79; gate passed. (Candidate 2: 359 / 7 / 79.)

##### Native runs on candidate 3

All on `1c3a2f1`, product DLL `50beab4a…`. Run IDs are the time part of `20261211T…Z`; "n/n" is the scenario's own
checks. Every scenario of the candidate 2 matrix was run again on both stacks, not only the ones the aim touches.

| Scenario | Flight alone | + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| `s06-aim-handover-open` | `075939Z` 24/24; `082013Z` 24/24; `083445Z` 24/24 | `084129Z` 24/24; `090603Z` 24/24; `092349Z` 24/24 |
| `s05-aim-open` | `080154Z` 31/31; `083711Z` 31/31 | `084433Z` 31/31; `092620Z` 31/31 |
| `s06-aim-marker-open` | `080538Z` 15/15 | `084842Z` 15/15 |
| `s06-exact-budget-open` | `080725Z` 10/10; `080900Z` 10/10; `081039Z` 10/10 | `085051Z` 10/10; `085247Z` 10/10; `085441Z` 10/10 |
| `s05-transition-open` | `081214Z` 9/9 | `085634Z` 9/9 |
| `s05-toolbar-open` | `081350Z` 21/21 | `085831Z` 21/21 |
| `s05-source-stack` | `082224Z` 13/13 | `090834Z` 13/13 |
| `s06-panel-hidden-open` | `081610Z` 11/11 | `090106Z` 11/11 |
| `s04-ui-panel-open` | `081719Z` 21/21 | `090235Z` 21/21 |
| `s06-key-cost-open` | `081901Z` 9/9 | `090437Z` 9/9 |
| `s03-hover-open` | `082346Z` 20/20 | `091023Z` 20/20 |
| `s03-hover-unload` | `082527Z` 6/6 | `091224Z` 6/6 |
| `s06-pose-bodies-open` | `082607Z` 0/0 **did not pass**; `093107Z` 10/10 | `091320Z` 10/10 |
| `s02-movement-open` | `082619Z` 16/16 | `091528Z` 16/16 |
| `s06-takeoff-open` | `082739Z` 24/24 | `091702Z` 24/24 |
| `s04-gamepad-open` | `082950Z` 26/26 | `091901Z` 26/26 |
| `s03-source-play` | `083226Z` 17/17 | `092130Z` 17/17 |
| `s01b-controls` | `083340Z` 16/16 | `092240Z` 16/16 |

47 runs on `1c3a2f1` (24 on Flight alone, 23 with Call of the Wild): 46 passed, 1 did not. The one is `082607Z` `s06-pose-bodies-open` on Flight alone, which produced no result: the game ended at startup because Windows did not load `steam_api64.dll` ("The specified module could not be found"; the file is in the copy). The same scenario passed 10 of 10 when run again (`093107Z`), and with Call of the Wild (`091320Z`). Another session saw the same startup failure in the same copy that morning (`065017Z`, not a Flight run). No run left an owner-state difference, and every reservation was released. `s06-exact-budget-open` was run three times on each stack as before, `s06-aim-handover-open` three times and `s05-aim-open` twice. In `s01b-controls` the keys were window messages to the game on both stacks (16 of 16).

##### What was measured (Flight alone, first run of each)

`s06-aim-handover-open`, run `075939Z` (the other five runs, three of them with Call of the Wild, agree to the centimetre unless a range is given):

- **The pointer while a click waits** (route answer withheld, button and Ctrl up): 22 frames observed, the click waiting
  on all of them, the pointer's tick held on none. The readout then read "Flight order: checking the route... · Esc to
  cancel". With Ctrl kept down: held on 4 of 4 frames.
- **The game's click during that wait:** the character walked 2.19 m on the game's order (the turn had been left 2.5 m
  for it); the flight order was reported "cancelled: the character was given another order"; nothing of it was
  dispatched when the answer came. With nothing else asked, the waiting click was carried out and arrived.
- **Height keys against a waiting click:** Page Up: 4.0 m, no move, 1.000 m charged. Page Down and Page Up: back at
  3.0 m, no move, 2.000 m charged. A Page Up refused for lack of movement ("not enough movement left: 3.3 ft of
  altitude…"): cancelled as well, nothing charged. Each was reported "the character's height was changed since the
  click".
- **Height keys during the walk** (move 3 m, then climb): both keys accepted on the way, the marker gone at the first,
  arrived at the point at 3.0 m, "the climb was not made", 4.97 to 5.01 m charged for the 3 m walk and the two keys.
- **Drift:** 9 cm farther, before a click: route and cost shown 9.0 cm more. With exactly the total, then 9 cm farther
  while waiting: "not enough movement left: 13.7 ft needed, 13.4 ft left", nothing moved or charged. With movement to
  spare: "the order would cost more than was shown (14 ft, shown 13.7 ft)"; the second click was carried out, settled
  against a 3.27 m route, and charged 4.23 to 4.25 m of the 4.27 m then shown. 9 cm nearer with exactly the total:
  carried out, settled against 2.91 m, 3.89 to 3.91 m charged of the 4.00 m shown.
- **Another search on the agent in the call of Flight's own** (once or twice in a row): four previews showed 3.00 m as
  the undisturbed aim did, none refused; two clicks carried out and arrived. In the run, 8 searches were asked again.
- **The camera at the edge** (the game's setting on, the edge reading forced): the camera scrolled 3.9 m in half a
  second before the aim and 3.5 to 4.3 m after it; during the aim, 0.0 mm (0.1 mm in one run) while the target rose
  from 4 m to 9 m and the pinned point did not move; 18 to 22 edge readings were set aside.
- **The readout:** at 1600×900, 1280×720, 1366×768 and 1024×768 it is drawn at 12, 120 (pixels from the top left),
  556 × 28 idle and 704 × 62 while aiming, wholly on screen; the interface's raycast found nothing under it, visible or
  transparent.

The rest of the matrix is the candidate 2 matrix run again; its measurements (below) were not taken anew for this file
beyond the pass counts in the table.

##### Runs of this round that did not pass, and what each was

77 native runs were made in this round on ten commits; 7 did not pass. None left an owner-state difference or an
unreleased reservation.

| Run | Commit | What it was |
|---|---|---|
| `062426Z` `s06-aim-handover-open` 9/20 | `c13387c` | The new scenario's own first version: the game's click walked the flyer on its whole turn's movement and ended the turn, so the later stages were not on its turn. The two pointer checks passed. Scenario fixed (the game's move is given 2.5 m; the later stages run on the flyer's next turn) |
| `062755Z` `s06-aim-handover-open` 19/20 | `5711c14` | A check of the scenario counted the game's click prediction (a move run on a temporary command list) as a move order. It now counts Flight's own moves. The product had refused correctly |
| `065558Z` `s05-aim-open` 29/31 | `3ca95be` | **Product finding.** One aim showed a 4.32 m route for a 4.00 m walk, and the click was then refused "the route changed since the preview". The search had been handed back unsmoothed and unanswered. Root-caused in the game's pathfinder and fixed (`bdb7d89`, `203d1b8`, `4414e5b`) |
| `071432Z` `s06-aim-handover-open` 22/23 | `3ca95be` | The game's click handler did nothing: in turn-based combat it needs the game's predicted path for the pointer, and the desktop's pointer was not over the world. The scenario now calls the handler's own next step in that case |
| `072918Z` passed, `073252Z` `s06-aim-handover-open` 23/24 | `3dc5e1c`, `57a4f54` | The reproduction of the route finding on the unfixed product. The first attempt came too late in the frame and showed nothing; with the other search started in the call of Flight's own, all four previews and both clicks were refused "no route to that point" |
| `075438Z` `s06-aim-handover-open` 24/25 | `455fccc` | A test case for an agent that takes no search: its stand-in did not hold in the game, so the case proved nothing and was taken out |
| `082607Z` `s06-pose-bodies-open`, no result | `1c3a2f1` | The game ended at startup (`steam_api64.dll` not loaded); passed when run again (above) |

Two blocks of the matrix were stopped at a run boundary and started again on a later commit (after the first
independent review's corrections, and after the route finding): 19 runs on `3ca95be` and 2 on `83fc3f5` are not
listed one by one here; all but the two in the table passed.

##### Evidence kinds and limits of this round

- **Injected, not physical.** The gesture is the product's own per-frame input read, supplied by the test. No physical
  mouse button, Ctrl or Shift key was pressed in any run. The game's "ordinary click" is its own ground-click handler
  (`ClickGroundHandler.OnClick`), called as its pointer controller calls it; the five-foot step, which reads Shift
  itself, was not run.
- **The delayed route answer** is a test prefix on the product's own acceptance of a finished search. The product then
  finds the finished search again on a later frame, the path it already had for a callback that does not come.
- **The drifting flyer** has its position set (as the game's teleport does). Nothing in play was seen to move an idle
  flyer; the review's counterexample was at source level, and so is this proof's cause.
- **The camera at the edge.** No physical pointer was at the screen's edge. The camera's own reading of it
  (`CameraRig.GetCameraScrollShiftByMouse`) was replaced by the test for that stage, with the game's setting on.
  Every other scenario still runs with the setting off (the desktop's pointer is not the test's).
- **Screen sizes** were set with `Screen.SetResolution` in full-screen mode, as the copy runs (1600×900, 1280×720, 1366×768, 1024×768), and the starting size was restored; the interface's scale option and
  ultrawide or 4K sizes were not tried. The overlap test is the interface's own raycast on a grid of the readout's
  box (visible elements), plus the stills.
- **The game's ordinary click** in the handover stage: in all six runs the game's handler had no predicted path (the
  desktop's pointer was not over the world), so the handler's own next step was called
  (`ClickGroundHandler.MoveSelectedUnitsToPoint`), which runs the same player move for each selected character.
- **The route fix** is proven for a search cancelled in the call of Flight's own (the reproduction). The other two
  ways an answer can go missing are covered at source level and by the unit test only: a search already calculated
  and handed back unsmoothed, and an agent that takes no search because it waits for a path of its own (a stand-in for
  the latter did not hold in the game, run `075438Z`). Whether this removes every "no route" seen with Call of the
  Wild cannot be shown by its absence: it did not occur in the 10 Call of the Wild runs of the aim scenarios on
  candidate 3, and before the fix it was seen twice in 48 such runs (2026-12-09 and 12-10). Ten runs without it prove
  little on their own; the reproduction and the fix of its mechanism are the evidence.
- **The aerial label at the top of the screen.** With the target raised to 9 m near the top edge the label is kept on
  screen under the top edge, where it can lie over the game's initiative portraits
  (`edge-aiming-at-the-top-edge.jpg`). That is Sprint 05's rule for the label (always wholly on screen) and was not
  part of this review; noted for the owner's eye.
- **Other sessions on the machine.** A research session and a release session shared the native lane by "go" /
  "released" windows; none of their runs overlapped one of these.

##### Stills of this round

| File | What it shows |
|---|---|
| `hint-1600x900-idle.jpg`, `hint-1600x900-aiming.jpg` | The readout in turn-based combat at 1600×900: idle ("… Ctrl + mouse to aim") and aiming (two more lines); the game's bars clear |
| `hint-1280x720-idle.jpg`, `hint-1280x720-aiming.jpg` | The same at 1280×720 |
| `hint-1366x768-idle.jpg`, `hint-1366x768-aiming.jpg` | The same at 1366×768 |
| `hint-1024x768-idle.jpg`, `hint-1024x768-aiming.jpg` | The same at 1024×768 |
| `edge-aiming-at-the-top-edge.jpg` | Aiming with the pointer pushed against the top edge and the game's edge scrolling on: the target at 9 m, the view still on the flyer |

All 35 stills of the candidate 2 set were taken again from the candidate 3 runs (same names, same crops), so every
still in this folder now shows the build under review: the turn-based ones (`aim-m05-turn-based-preview.jpg`,
`pose-05-attack-lunge.jpg` and the others) no longer have a hint over the game's bar. The six clips (`clip-*.gif`)
are the candidate 2 recordings; the stance did not change in this round.

---

#### Candidate 2: the first review round (2026-12-10), as it was

**Replacement candidate after the owner's review of 2026-12-10** ("Do not merge or publish Sprint 06 yet"). It
supersedes candidate 1 (commit `683a7d5`, DLL `4552a409…`), whose evidence is in this file's history (`61b957f`).

Candidate 2: commit `ccc02da` (the tested head of PRs #14 to #17; the last product change is `eaa4d93`, merged at `06442f3`; everything after it is the test harness), product
DLL SHA-256 `863a3a381ef782bf82c072d66f01275b07b21b1e7db675414cbdfb9b8adc6183`. Every run below was made from a clean
checkout of the commit named for it, in the isolated copy, with a clean restoration (no owner-state difference) and the
reservation released. Evidence kinds are those of `docs/VALIDATION.md`. How the stance and the markers read to the eye,
and physical mouse, keyboard and controller input, are the owner's judgment (`PLAYTEST.md`).

##### What the review asked for, and where it is answered

| Finding | Answer | Offline | Native |
|---|---|---|---|
| 1 (#14): the stance did not guarantee 5 cm at full fold | No stance is written when no fold clears; both complete feet are measured after writing, with no tolerance; the pelvis is never moved | `HoverPoseTests` (3 tests) | `s03-hover-open` (hips lowered 0.6 m and 1.0 m), `s06-pose-bodies-open` (casting) |
| 2 (#16): a combined order approved with exactly its quote could walk and lose its climb | The arrival is settled against the approval (5 cm for each straight piece of the route); the route is measured from the flyer; an order is no longer ended by the game's own click prediction | `AimPlanTests` | `s06-exact-budget-open`, three runs per stack |
| 3 (#17): the full panel persisted in controller mode | Panel only while flight mode is open; one line in the readout when closed | `GamepadFlightTests`, `PanelViewTests` | `s04-gamepad-open` (five proofs and a per-frame watch) |
| 4 (#17): key cost text read the unit after the command | The text is the order's own receipt | `PanelViewTests`, `FlightPlanTests`, `CombatMovementTests` | `s06-key-cost-open` |

**The aim key is now Ctrl.** During the round the owner asked for the aim gesture to move from Shift to Ctrl (Shift
is the game's five-foot step in turn-based combat and its add-to-selection key). It is in the final candidate
(`1cd039e`, `da371f2`): the key read, both on-screen hints, the documents and the check sheet. No run presses a real
Ctrl key: the aim scenarios inject the gesture's own per-frame read, as they always have, and a unit test holds the
hints to the key's name. The real key is step 0 of section 3 of `PLAYTEST.md`.

##### Offline gate

`scripts/Test.ps1` on `ccc02da` (clean checkout): unit tests 359 of 359, build-input self-tests 7 of 7,
runtime-transaction self-tests 79 of 79; gate passed. (Candidate 1: 344 / 7 / 79. Main: 320 / 7 / 78.)

##### Native runs on the final candidate

All on `ccc02da`, product DLL `863a3a38…`. "n of n" is the scenario's own checks; every run listed as passed also
passed its transaction verdict.

| Scenario | Flight alone | Flight + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| `s05-source-stack` | `20261210T221241Z` 13 of 13 | `20261210T224739Z` 13 of 13 |
| `s05-toolbar-open` | `20261210T221414Z` 21 of 21 | `20261210T224956Z` 21 of 21 |
| `s05-aim-open` | `20261210T220710Z` 31 of 31; `20261210T221639Z` 31 of 31 | `20261210T225255Z` 31 of 31 |
| `s06-aim-marker-open` | `20261210T220534Z` 15 of 15; `20261210T222001Z` 15 of 15 | `20261210T225652Z` 14 of 15 **did not pass**; `20261210T234659Z` 15 of 15; `20261210T234914Z` 15 of 15 |
| `s06-exact-budget-open` | `20261210T222223Z` 10 of 10; `20261210T222416Z` 10 of 10; `20261210T222605Z` 10 of 10 | `20261210T225909Z` 10 of 10; `20261210T230118Z` 10 of 10; `20261210T230335Z` 10 of 10 |
| `s05-transition-open` | `20261210T222754Z` 9 of 9 | `20261210T230554Z` 9 of 9 |
| `s03-hover-open` | `20261210T222949Z` 20 of 20 | `20261210T230753Z` 20 of 20 |
| `s03-hover-unload` | `20261210T223141Z` 6 of 6 | `20261210T232946Z` 6 of 6 |
| `s06-pose-bodies-open` | `20261210T223223Z` 10 of 10 | `20261210T233047Z` 10 of 10 |
| `s04-ui-panel-open` | `20261210T223433Z` 21 of 21 | `20261210T233254Z` 21 of 21 |
| `s06-panel-hidden-open` | `20261210T223627Z` 11 of 11 | `20261210T233458Z` 11 of 11 |
| `s06-key-cost-open` | `20261210T223807Z` 9 of 9 | `20261210T233635Z` 9 of 9 |
| `s02-movement-open` | `20261210T223938Z` 16 of 16 | `20261210T233811Z` 16 of 16 |
| `s06-takeoff-open` | `20261210T224105Z` 24 of 24 | `20261210T233947Z` 24 of 24 |
| `s04-gamepad-open` | `20261210T224315Z` 26 of 26 | `20261210T234200Z` 26 of 26 |
| `s03-source-play` | `20261210T224516Z` 17 of 17 | `20261210T234433Z` 17 of 17 |
| `s01b-controls` | `20261210T224634Z` 15 of 15 | `20261210T234546Z` 16 of 16 |

42 runs on the final DLL (21 alone, 21 with Call of the Wild): 41 passed, 1 did not (each explained below). No owner-state difference in any run; every reservation released.

Stack identity, measured at each launch: game assembly `3b6450ff…` (the qualified 2.1.7 build), Unity Mod Manager
0.33.0.0 as installed in the copy (`63e5baf7…`), Harmony12 1.2.0.1 (`aa1cd483…`); Call of the Wild 1.14.4c-2.1, copied
read-only from the owner's installation.

Input tiers: clicks on the Wings icon and on the diagnostic panel are the game's UGUI events on the real buttons; the
Ctrl aim is the product's own per-frame input read, injected; gamepad presses are injected Rewired action reads; keys
are window messages to the game's window when the game holds the foreground, and otherwise the same command without
key delivery, recorded per key (in the final matrix: window messages in the Call of the Wild runs, `20261210T233635Z` key cost and `20261210T234546Z` controls 16 of 16; the handler without key delivery in the Flight-alone runs, when the game did not hold the foreground). No physical mouse, keyboard or controller was used.

##### Runs that did not pass during the correction round, and what each was

175 native runs were made in the correction round, on 15 commits, before and including the final matrix; 26 did not pass. No run left an owner-state difference or an unreleased reservation (leaks: 0, unreleased: 0). Three were product findings, fixed before the final matrix; the others were the new
scenarios' own assumptions, the test area or the environment.

An independent read-only review (Codex) was run twice in the round, on the first corrections and on the later ones;
what it found is in the PR comments. The product changes `8c70f65` and `ebc06ea` are its second pass: an excess
exactly at the bound is within it, and the controller readout stays on the screen. Its third point, that a shifted
pathfinder start should still count as a changed route at the click, I first added as a start-to-start distance; that
was stricter than what it was meant to preserve, and `eaa4d93` replaced it with exactly the Sprint 05 comparison, made
on the pathfinder's own two routes.

**Product findings, fixed:**
- `20261210T164909Z-s06-exact-budget-open` (8 of 9). An ordinary order on a route with an intermediate waypoint made
  its move and then reported "the order was stopped; the climb was not made". Nobody had stopped it. In turn-based
  combat, whenever the acting character is idle and the pointer has moved, the game predicts what a click would do: it
  puts a temporary command list in the character's place, simulates the click on it, interrupts it and puts the real
  list back (`TurnController.UpdateActionPredictions`, `UnitCommands.Temporary`). Flight compared interrupt calls with
  the character's current list, so between two pieces of a route, or before the height change on arrival, that
  housekeeping looked like the player's Stop. It is Sprint 05 code and would be likelier with a real mouse moving than
  in these runs. Fixed in `56ef8ed`: an order belongs to the command list the character had in Flight's own frame.
  `s06-exact-budget-open` now runs the game's own prediction context on the flyer during an order and requires the
  order to complete.
- `20261210T180535Z-s06-exact-budget-open` with Call of the Wild (9 of 10). A route the pathfinder returned in six
  pieces was shown as 2.87 m and its walk was charged 3.06 m, 19 cm more, so the height change was not made. Two
  causes, both fixed in `895cff3`. The shown length started at the pathfinder's snapped start, which near a navmesh
  edge stands some 13 cm from the flyer, while the order is walked from the flyer: the route is now measured, drawn and
  charged from the flyer. And each new start of a piece costs a little more, so the excess settled is now 5 cm for
  each straight piece of the route.
- The same run showed a mistake in this round's first rule: beyond the bound it refused the height change outright,
  even with movement left for it. Beyond the bound nothing is settled now and the ordinary rule decides, as before this
  sprint (`895cff3`).

**Not product defects:**
- **The Remote Desktop hour** (about 19:02Z to 19:55Z on 2026-12-10, during a matrix on the previous DLL). The desktop session the
  game runs in switched to Remote Desktop and back. `20261210T190154Z-s06-exact-budget-open` had just launched: it
  froze in the engine's startup and was ended by the run's own 25-minute limit, with a clean restoration (no checks).
  `20261210T194718Z-s04-gamepad-open` (20 of 26): the game's GUI pass drew nothing in that run (the screen was 1080
  high, the remote session's size), so the six checks that read Flight's drawn readout failed while every input check
  and the per-frame panel watch passed. Both scenarios passed before and after on the same DLL.
- **The test profile's turn-based setting** (`s02-movement-open`: `20261210T194323Z`, `200313Z`, `200554Z`,
  `201132Z`, and `200756Z` on the previous head, 6 of 7 each). The harness switches the game's turn-based setting on
  for a scenario and restores what it found. After run `175218Z` a restore did not reach the game's stored
  preferences; every later run found the setting on and put it back on. With it on, the movement scenario's enemies
  could start a turn-based fight in the second before the scenario switched the tutorials off, and the game's own
  turn-based tutorial window then held the game in its menu mode (seen in a still added for the purpose). No product
  code is involved, and the failure reproduced on the previous head. The harness now returns the setting to its
  baseline (off) at teardown and saves the preferences, and the movement scenario switches tutorials off before it
  spawns its enemies (`81a1822`).
- `20261210T201056Z-s02-movement-open` (no checks): the game exited at startup, as in `161911Z` below.
- **The desktop's pointer in the corner** (`s06-aim-marker-open` `20261210T213243Z`, `215107Z`, `215902Z`, and
  `215524Z` on an earlier head; `s05-aim-open` `214735Z`, `220045Z`). From about 21:30Z a Remote Desktop session
  reported the real pointer at 0,0 and would not let it be moved. With the game in front, a pointer at a screen edge
  scrolls the game's camera for the whole run; the scenarios' points and stills are placed by the camera, the route to
  the same point came back in a different shape between two searches, and clicks were refused as "the route changed
  since the preview" (before anything moved). It reproduced on a head that had passed an hour earlier. The harness now
  switches the game's screen-edge scrolling off for a run and puts it back afterwards (`ccc02da`); both scenarios pass
  with the pointer still in the corner. Whether my short-lived start-to-start comparison (above) also contributed to
  `213243Z` cannot be told from that run.
- **While the owner was typing at the machine** (about 21:12Z to 21:37Z): `20261210T211250Z-s06-pose-bodies-open`
  (9 of 10: one recruited body was in a low, lying pose when it was measured at 0.5 m; the stance was withheld for it,
  as it is built to be, and the scenario expects hanging legs) and `20261210T211501Z-s04-ui-panel-open` (19 of 21: in
  the landing turn the flyer moved at half speed, so the landing's cost was not covered and was refused with the
  reason). No scenario puts a body or the flyer in either state; both are what stray key presses in the game window
  would do, and neither reproduced. Stated as a likelihood, not a finding.
- One offline gate run (on `06442f3`) had a single runtime-lab self-test fail (a lease-contention test of the lab's
  own scripts); the gate passed when run again on the same commit, and has passed on every other run.
- `20261210T050215Z` and `20261210T160858Z` (`s06-exact-budget-open`, 7 of 9 each): the scenario. The first set its
  test debit while the flyer was still 0.3 m from its point. The second measured the route in one aim and clicked a
  second aim. The scenario now sets the excess as the arrival is entered, uses one held aim, and requires each approval
  to be for the route and total that aim showed.
- `20261210T050906Z`, `054652Z`, `055257Z` (`s06-pose-bodies-open`, 9 of 10 each): the new casting check had no caster.
  A recruited pregenerated character arrives with no class level and no spell. The scenario now gives it one sorcerer
  level and teaches it Shield for the test; the cast is then the game's own.
- **A refused aim, twice, both with Call of the Wild** (`s06-aim-marker-open`: `20261210T180124Z` on an earlier head,
  and `20261210T225652Z` in the final matrix; 14 of 15 each). In the turn-based stage the game's path to the
  scenario's point, three metres ahead on open ground, ended on the right navmesh node but more than 0.3 m from the
  point, so the aim was refused ("no route to that point") before anything moved, as Sprint 05's route rule requires.
  The same point had a route in the three other runs with Call of the Wild (two of them straight after the second
  refusal) and in every valid run on Flight alone. Not root-caused; whether the mod matters is not known. It is a false
  refusal, not a wrong flight: the player aims again.
- `20261210T161911Z-s04-ui-panel-open` (no checks): the game exited ten seconds after launch, before the mod loader
  started (the log ends in the engine's startup). Nothing of Flight had loaded. The same scenario passed on the next
  attempt and in the final matrix.

Candidate 1's three failed runs are described in `61b957f`'s version of this file; the aim run among them
(`20261210T025517Z`) is finding 2 above.

##### What was measured

**The stance** (`s03-hover-open`, run `20261210T222949Z`; one body, a man in scale mail with flail and shield).
"Complete foot" is the lowest foot bone less the 4 cm sole, measured by the scenario from the bones at the end of the
frame.

| Phase | Thighs from straight down | Knee bend | Complete feet above the ground | Drawn up | Withheld frames |
|---|---|---|---|---|---|
| Grounded idle (the game's own stance, for comparison) | up to 22° | 17° to 32° | on the ground | n/a | n/a |
| Hover idle at 0.5 m (55 frames) | at most 7.6° | 14° and 23° | 0.38 m | no | 0 |
| Hover idle at 3 m (60 frames) | at most 7.6° | 14° and 23° | 2.87 m | no | 0 |
| Travel at 0.5 m (73 frames) | at most 7.6° | 14° to 25° | 0.30 m | no | 0 |
| Melee attack at 0.5 m in turn-based combat (43 frames) | at most 28° | up to 104° in the lunge | **5.5 cm** at the least | up to 0.87 of the limit | 0 |
| Hips lowered 0.6 m by the test (12 frames) | at most 23° | 86° to 89° | **5.5 cm** on every frame | 0.74 of the limit | 0 |
| Hips lowered 1.0 m by the test (12 frames) | the animator's own | the animator's own | below the ground (the test's pelvis, not the stance) | nothing written | **12 of 12** |
| The test's lowering removed (8 frames) | at most 7.6° | 14° and 23° | 0.38 m | no | 0 |
| After landing | the game's own stance again | | on the ground | n/a | n/a |

The 5.5 cm is the 5 cm rule and the 5 mm the stance is solved with. While withheld, all six leg bones held the
animator's own rotations at the end of every frame, the product reported why, and the flyer's altitude and position did
not change. The unload (`s03-hover-unload`) gave the legs back to the animator's rotations.

**Other bodies and casting** (`s06-pose-bodies-open`, run `20261210T223223Z`): the fixture's man in scale mail, a
female pregenerated character in the outfit she arrives in, the same woman in a robe, and a male pregenerated character
in the same robe, each posed by Flight's own rig at 0.5 m and at 3 m and released on landing. The man in the robe then
cast Shield on himself while hovering at 0.5 m: 143 frames of the cast, legs hanging (nothing drawn up), complete feet
14.0 cm above the ground at the least, no frame withheld. These are the game's standard humanoid bodies; no other race,
size or shape is claimed.

**The takeoff** (`s06-takeoff-open`, `s05-toolbar-open`, `s04-ui-panel-open`, `s04-gamepad-open`, `s01b-controls`,
`s02-movement-open`): unchanged from candidate 1. 0.5 m by the Wings icon, the key command, the keys, the panel and the
gamepad; free out of combat; in turn-based combat quoted and charged 0.5 m (1.6 ft), accepted with 0.75 m left, refused
with 0.25 m left with nothing charged, written, placed or owned.

**The aim** (`s06-aim-marker-open`, `s05-aim-open`, `s05-transition-open`): unchanged from candidate 1. Out of combat
no route line, with the footprint, the vertical cue, the endpoint marker and the label; the confirmation marker while
the order runs; in turn-based combat the route line and an order that spends no more than its quote.

**An order approved with exactly its quote** (`s06-exact-budget-open`, three runs per stack, nine orders a run):
in the final matrix, 54 orders. The 24 that ran as they came (six of them with the game's click prediction run on the flyer on its way) all arrived at their point and height; their walks were charged between 4.5 cm and 1.1 cm less than the shown route, and each prediction was recorded as one call on a list that was not the flyer's own, with nothing superseded. The 24 whose walk was made to have cost 5 mm, 7.4 mm, 30 mm and 49 mm more than the route all completed, settled, with exactly the displayed total charged; one of them (`20261210T230118Z`, order 7) had a route of six pieces, shown as 3.01 m from the flyer. The six made 5 cm more than their bound were not settled and, with exactly the total approved, were refused by the ordinary rule with nothing else changed. Earlier in the round, before the scenario forced anything, ordinary walks were charged 9.6 mm, 11.7 mm and 14.4 mm more than their route with exactly the quote left (the review's defect, occurring naturally) and each order completed at exactly its total.

**No panel with mouse and keyboard** (`s06-panel-hidden-open`): unchanged from candidate 1.

**The controller** (`s04-gamepad-open`, 26 checks; Flight alone run `20261210T224315Z`):
- flight mode closed: no panel, none built in the session, and one line in the readout, "Flight Tester: Hold D-pad
  right for Flight", drawn 171 px from the left edge of a 900 px high screen, clear of the party portraits;
- hold D-pad right: the mode opens and the full panel appears in place of the line; close: the panel goes and the line
  is back, now "Flight Tester flying at 3.0 m  (Hold D-pad right for Flight)"; close while D-pad right is held: the
  panel is gone while Flight's layer still holds the release;
- with a height planned, each of these closed the mode and left no panel and no plan: the game leaving ordinary play
  for a full-screen window, a window taking the controller without leaving ordinary play, another selected character
  becoming the flyer, the Wings ending during a hold, and disable and the refused unload during a hold;
- a test component compared the panel with the mode at the end of every frame: 5,677 frames, 1,225 of them with the mode open (2,234 and 554 in the run with Call of the Wild): no frame with the panel shown and the mode closed, none with the mode open and no panel, none with a plan and no panel.

**Key cost text** (`s06-key-cost-open`; Flight alone run `20261210T223807Z`):
turn-based, the flyer's own turn, speed 2.03 m/s. Takeoff: "flying at 0.5 m (1.6 ft of movement spent; 27.9 ft left
this turn)". Climb: "flying at 1.5 m (3.3 ft of movement spent; 24.6 ft left this turn)". Landing from 1.5 m into
Grease: "landed (4.9 ft of movement spent; 19.7 ft left this turn)". Each equals the figures computed from the speed
and the movement read before the key, and the turn was charged that. For the landing the harness halved the flyer's
base speed in the instant the command returned (to 0.51 m/s); a message computed from the unit afterwards would have
read "1.2 ft of movement spent; 4.9 ft left this turn".

##### Stills and clips (for visual acceptance)

Stills are JPEG crops of the game's own screenshots, all retaken from the final candidate's Flight-alone runs (so the
hint lines in them name Ctrl); the files marked "new" did not exist for candidate 1. The clips are candidate 1's
GIFs (252 colours): the hanging stance has not changed since, and they are cropped to the character.

| File | Shows |
|---|---|
| `pose-01-grounded-idle.jpg` | Grounded idle, for comparison |
| `pose-02-hover-0.5m.jpg`, `clip-02-hover-idle.gif` | Hover idle at 0.5 m |
| `pose-03-hover-3m.jpg`, `clip-02b-hover-idle-3m.gif` | Hover idle at 3 m |
| `pose-04-travel-away.jpg`, `pose-04-travel-toward.jpg`, `clip-04-hover-travel.gif` | Travel at 0.5 m, away from the camera and back |
| `pose-05-attack-windup.jpg`, `pose-05-attack-lunge.jpg`, `clip-05-hover-attack.gif` | A melee attack at 0.5 m in turn-based combat; in the lunge the legs are drawn up for clearance |
| `pose-06-before-landing.jpg`, `pose-06-landed.jpg`, `clip-06-landing-grounded.gif` | The hover, then landed |
| `clip-01-grounded-idle.gif`, `clip-03-hover-pose-off.gif` | Grounded idle; the hover with the stance switched off (the animator's legs), for comparison |
| `pose-07-hips-lowered-legs-drawn-up.jpg` (new) | The test lowers the pelvis 0.6 m at 0.5 m: the legs are drawn up and stay 5.5 cm clear. An artificial body position, shown for the legs only |
| `pose-08-hips-too-low-stance-withheld.jpg` (new) | The test lowers the pelvis 1.0 m: no fold can clear, so the stance writes nothing and the legs are the animator's. The body is in the ground because the test put it there |
| `body-female-own-outfit-0.5m.jpg`, `-3m.jpg` | A woman (pregenerated) in her own outfit |
| `body-female-robe-0.5m.jpg`, `-3m.jpg`; `body-male-robe-0.5m.jpg`, `-3m.jpg` | The same woman, and a man, in a robe |
| `body-male-robe-casting-0.5m.jpg` (new) | The man in the robe casting Shield on himself at 0.5 m |
| `../s05/aim-a01-preview-climb-move.png` and `aim-after-a01-same-camera-as-s05.jpg` | Before and after, the same aim at the same camera position: the route from the flyer is gone |
| `aim-m01-out-of-combat-preview.jpg` | Out of combat in the open: footprint ring, vertical cue, endpoint marker, label; no route |
| `aim-m02-out-of-combat-confirmation.jpg` | The confirmation marker at the aerial endpoint while the flyer is on its way |
| `aim-m03-out-of-combat-around-the-gap.jpg` | The aim across the gap in the navmesh (the spot is under trees: see the limits) |
| `aim-m04-out-of-combat-refused.jpg` | A point without a route, drawn refused (under trees too) |
| `aim-m05-turn-based-preview.jpg`, `aim-a02-turn-based-refused.jpg` | Turn-based combat: the route is still drawn, with the cost; a refused plan in red |
| `panel-p01` to `panel-p07` | Mouse and keyboard: no panel on the ground, hovering, aiming, moving and landed; the diagnostic option on and off |
| `pad-01-flight-mode-closed-one-line.jpg` (new) | Controller, flight mode closed: no panel, the one line beside the portraits |
| `pad-02-flight-mode-open-panel.jpg` (new) | Controller, D-pad right held: flight mode open, the full panel |
| `pad-03-other-flyer-no-panel.jpg` (new) | Controller: another character became the flyer while the mode was open; the mode closed, no panel, the line names the new flyer |

##### Limits and things seen

- **The real Ctrl key** is not pressed by any run (see above), and nothing checks that Shift is free again for the
  game's five-foot step; both are on the check sheet. With an airborne flyer selected, the game's own Ctrl click (the
  ground even over a character) is Flight's aim.
- **Physical input and the eye.** No physical mouse, keyboard or controller was used, and no automated check judges how
  the stance, the markers or the controller line look. Both are the owner's signoff (`PLAYTEST.md`).
- **The owner's three review screenshots** named in the sprint brief were not on the test machine; the work followed the
  brief's written description of them.
- **Controller windows.** No real controller window or menu was opened by a button in any run. The inventory's own
  event opens nothing in the game's gamepad mode, so the full-screen case starts the full-screen game mode directly,
  and the other case pushes the harness's own input layer above Flight's. Both are what such windows do to Flight, not
  the windows themselves; `PLAYTEST.md` section 6 asks for the real thing.
- **A window that pushes a controller layer now closes flight mode.** If some part of ordinary controller play pushes
  an input layer for a moment (none did in these runs, in or out of turn-based combat), flight mode would close and
  D-pad right would have to be held again. Worth watching for in the physical check.
- **Combined orders.** Beyond the bound (5 cm for each straight piece of the route, never more than the height change),
  and when the character's speed changes between the click and the arrival, nothing is settled: the height change is
  made at its ordinary cost if the movement left covers it (the order then costs more than its quote by the walk's
  excess) and is refused if not, with the move made. Whatever the turn is charged between the click and the arrival
  counts as the walk. A route of several pieces was walked natively with its excess measured only a few times
  (one order in the final matrix, six pieces, 3.01 m; three six-piece orders in run `180535Z`, before the route was measured from the flyer); the six-piece numbers of run `180535Z` are a unit test.
- **The click prediction** was reproduced by running the game's own prediction context from the harness during an
  order, not by moving a real mouse between two pieces of a route. The natural occurrence was seen once (`164909Z`).
- **A refused aim, seen twice with Call of the Wild** (`180124Z` and `225652Z`, above): a point that normally has a
  route was refused "no route to that point" in a turn-based aim. Nothing moved. Not root-caused; unchanged Sprint 05
  route acceptance.
- **The casting sample's caster** was given one sorcerer level and the Shield spell by the scenario, because recruited
  pregenerated characters arrive without a class level. One spell, one body.
- **Markers and foliage.** The footprint, the vertical cue and the endpoint marker are drawn in the world and are hidden
  by anything in front of them, as the Sprint 05 route was. Under tree canopy the game shows the character as a blue
  silhouette while the marker is mostly hidden (`aim-m03`, `aim-m04`); the label is always drawn. Drawing the marker
  through scenery is possible but is a design choice (it would also show through walls and hills); not done here.
- **The stance.** One fold amount for both legs. While the stance is withheld the legs are the animation's own, which
  Flight does not judge, and entering that state is a one-frame change, not a blend. The legs' twist and the ankles
  take their reference from the first frame the stance can pose, so a takeoff in mid-stride keeps that stride's ankle
  pitch for the flight. No added body lean and no idle bob. The bones under each foot are listed when the rig is
  built. Bodies flown: the game's standard human man and woman, scale mail, the woman's own outfit and one robe. Other
  races, sizes, polymorph shapes and the inventory doll are not covered.
- **Takeoff.** The panel's and the gamepad's grounded takeoff in turn-based combat is covered by unit tests only (their
  takeoff is measured natively out of combat). A character whose Wings have no icon was not flown natively this sprint;
  its path (PageUp, the aim, End; on a controller, flight mode) is the path measured with the Red Draconic Wings.
- **Not in this sprint, by the brief:** Fly checks, hover and turn checks, minimum forward movement, wing damage,
  collision, wind, falling. Airborne save and load is still unsupported.
