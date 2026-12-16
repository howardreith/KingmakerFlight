# Sprint 09C · Candidate 1 · Destination previews

**Ready for a physical trial, pending Pro and owner review.** The owner designated Pro as the independent reviewer for this assignment. This is developer evidence, including a self-review. There was no controller review or new external review request. No physical signoff. Use [the ten-minute trial](PLAYTEST.md) to check the original flashing report first.

Stacked on [#27](https://github.com/howardreith/KingmakerFlight/pull/27) at `d531ef06fb5b0833c33e90a70384aabf068af4da`, including the 09B candidate 3 correction. [Native source](https://github.com/howardreith/KingmakerFlight/tree/0bf7958dfda519d6c5fa909e12934dab15fb44eb) · [reviewable delta](https://github.com/howardreith/KingmakerFlight/compare/d531ef06fb5b0833c33e90a70384aabf068af4da...0bf7958dfda519d6c5fa909e12934dab15fb44eb) · [09B disposition](../s09b/CANDIDATE-3.md). Version 0.1.3. Destinations and the maneuverability pilot default off. The Windows gate on the source passed 572 behavior tests, 7 build-input checks and 85 runtime transaction checks. Build and package identities are in the draft body. Gate log SHA-256 `7613f3d6e74326d8cae561744c19e96950a244d86bb59a7495f8835aede9ec37`.

**32 passing combinations, 511 passing assertions.** 13 runs with Call of the Wild 1.14.4c-2.1 and 19 on Flight alone. 5 other attempts on this build. 102 attempts total including the before comparison, development and incomplete launches. All runs used the disposable DESKTOP fast-start fixture, reservation and the native gate. The staged product, harness and fixture were checked per run. Copy restored, lock and reservation released, protected inventories unchanged. Local logs and stills retained.

| Artifact | SHA-256 |
|---|---|
| Product DLL | `e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c` |
| Manifest | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Test-only harness | `235dbf3301750e595c50c2780103638a4546ce7db760d5de1ba54949b1562c32` |
| Fixture | `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7` |

The raw samples were taken in-game through the harness. Mouse input and hit points were supplied at the product boundary. Controller actions and axes were supplied to the game's input layer. These tests exercise a real game cursor, planner, commands, movement and turn state. They cannot establish physical routing. Posted pointer messages in both option-off steady-aim runs produced zero Unity pointer motion. No machine-wide input.

## What changed

- The first wheel detent at an identical point keeps the path. A new point never inherits approval. A click on an editing sample cannot commit unseen height. Neither movement pricing nor Fly DCs changed.
- The existing combat caption subtracts in metres before formatting both movement numbers in feet. Vertical orders show the remainder, travel shows an estimate. Unknown chance is called out. Existing pilot breakdown, chance, consequence and projection stay attached to the order. The shorter status wraps in gamepad mode. The caption avoids the action bar and current status box. There is still no horizontal exploration line.
- The new corner experiment found a missing final horizontal step on ordinary Stop. The settlement now uses the same verified native-step witness when no height instruction or hold has intervened. The exact interior waypoint case is detailed below. The earlier PRs and packages have not changed.

## Final run index

All run IDs here and below are UTC on December 16. Short IDs are the six digits after T. Time in seconds, distances and budgets in metres unless labelled otherwise. A dash denotes an inapplicable or unrecorded field. Each native scenario uses the implementation at its listed source commit.

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T042049Z-s09-destinations-corner-open` | 0bf7958 | CotW | 15/15 | passed |
| `20261216T042315Z-s09-destinations-corner-open` | 0bf7958 | Flight | 15/15 | passed |
| `20261216T042457Z-s09-destinations-loss-open` | 0bf7958 | CotW | 8/8 | passed |
| `20261216T042647Z-s09-destinations-pilot-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T042949Z-s09-pad-pilot-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T043208Z-s09-destinations-preview-open` | 0bf7958 | CotW | 10/10 | passed |
| `20261216T043442Z-s09-pad-preview-open` | 0bf7958 | CotW | 13/13 | passed |
| `20261216T043704Z-s09-destinations-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T044003Z-s09-pad-flight-open` | 0bf7958 | CotW | 19/19 | passed |
| `20261216T044215Z-s09-pad-supersede-open` | 0bf7958 | CotW | 16/16 | passed |
| `20261216T044428Z-s09-pad-edges-open` | 0bf7958 | CotW | 16/16 | passed |
| `20261216T044643Z-s09-pad-step-open` | 0bf7958 | CotW | 12/12 | passed |
| `20261216T044913Z-s08-aim-steady-open` | 0bf7958 | CotW | 12/12 | passed |
| `20261216T045253Z-s07-pad-open` | 0bf7958 | CotW | 11/11 | passed |
| `20261216T045455Z-s09-destinations-reach-open` | 0bf7958 | Flight | 19/19 | passed |
| `20261216T045641Z-s09-destinations-preview-open` | 0bf7958 | Flight | 10/10 | passed |
| `20261216T045854Z-s09-destinations-loss-open` | 0bf7958 | Flight | 8/8 | passed |
| `20261216T050044Z-s09-destinations-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050321Z-s09-pad-pilot-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050518Z-s09-pad-preview-open` | 0bf7958 | Flight | 13/13 | passed |
| `20261216T050718Z-s09-destinations-pilot-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050957Z-s09-pad-flight-open` | 0bf7958 | Flight | 19/19 | passed |
| `20261216T051148Z-s09-pad-supersede-open` | 0bf7958 | Flight | 16/16 | passed |
| `20261216T051341Z-s09-pad-fee-open` | 0bf7958 | Flight | 14/14 | passed |
| `20261216T051527Z-s09-pad-edges-open` | 0bf7958 | Flight | 16/16 | passed |
| `20261216T051747Z-s09-pad-step-open` | 0bf7958 | Flight | 12/12 | passed |
| `20261216T051954Z-s08-aim-steady-open` | 0bf7958 | Flight | 12/12 | passed |
| `20261216T052313Z-s08-diagonal-open` | 0bf7958 | Flight | 27/27 | passed |
| `20261216T052946Z-s08-combat-off-open` | 0bf7958 | Flight | 15/15 | passed |
| `20261216T053208Z-s08-combat-open` | 0bf7958 | Flight | 14/14 | passed |
| `20261216T053443Z-s07-pad-open` | 0bf7958 | Flight | 11/11 | passed |
| `20261216T053646Z-s06-aim-handover-open` | 0bf7958 | Flight | 32/32 | passed |

## Matched preview comparison

The original red/green symptom did **not** reproduce under injection, including on the old DLL. The existing floor point went neutral for a frame on the first wheel edit. In the pre-change combat sample, frames 2462–2464 went green → neutral → green, generation 7 → 8 and requests 13 → 14. The price was being recomputed for a new height, but the horizontal search had no new destination. The corrected first detent can reuse an identical three-dimensional floor hit. A changed first hit, even inside the passive hover tolerance, starts a new search. Pricing still runs for each edit and confirmation asks for a fresh route.

The 09B rows use the unchanged candidate 3 DLL with measurement-only changes. Both comparisons used the same fixture, location, camera procedure and actor. The stick follows the same sequence of gestures, with small differences in final point from frame timing. The comparison is matched by phase, not by identical pixel coordinates. Local paired stills show stationary edits, refusal and recovery in both modes. The 1600 × 900 combat mouse capture at the same 4 m target changed from “costs 14.8 ft of 39.4 ft left” to “Cost 14.8 ft · Est. left 24.6 ft”. The table records the vertical extent of label boxes over the full sweep. The old extremes reached the portrait and action-bar regions. Only the caption moves to stay clear. The aerial mark stays at the world destination.

On the corrected DLL, 12 sweeps recorded 3648 frames. 2016 of 2016 stable frames were green. Each local sample includes the input tier by device and run, supplied or sampled hit, pin, input and Unity coordinates, camera, edit, generation and search status, label including any reason, cost, marker state, route line, caption box and repaint frame, pending state and cumulative order count. The marker state is the game's drawn-state diagnostic, not a pixel classifier. No order or roll during inspection. Maximum within-sweep Unity pointer range on either axis was 0 px. Physical delivery remains open.

Each stable span is 60 slow, 36 fast, 24 stationary, 24 jitter and 24 zoom frames. Changes and new searches count only those 168 known-valid frames. Total includes UI, retarget, non-floor, disconnected island and return. The island has a genuine disconnected route, with the hit supplied by the harness. Drag is anchored through retarget until released. Pad aiming uses injected actions and stick axes with the native cursor. Its UI phase is a stationary interval, not a simulated mouse crossing. Pad return allows 72 frames to steer back. In combat the stick travels a further 44 screen pixels past the edge of the original hit. The red and recovery counts are separate from valid-target stability.

| Product | Gesture | Total | Stable | Green | False red | Changes | Searches | Island red | Return green | Top px | Bottom px |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 09B | pad-open | 336 | 168 | 168 | 0 | 0 | 0 | 23 | 52 | 295 | 701 |
| 09B | pad-turn | 336 | 168 | 168 | 0 | 0 | 0 | 23 | 43 | 23 | 701 |
| 09B | drag-open | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 22 | 25 | 748 |
| 09B | wheel-open | 288 | 168 | 167 | 0 | 2 | 1 | 19 | 18 | 25 | 701 |
| 09B | drag-turn | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 22 | 4 | 787 |
| 09B | wheel-turn | 288 | 168 | 167 | 0 | 2 | 1 | 19 | 19 | 4 | 735 |
| Flight | drag-open | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 21 | 25 | 684 |
| Flight | wheel-open | 288 | 168 | 168 | 0 | 0 | 0 | 19 | 19 | 25 | 684 |
| Flight | drag-turn | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 22 | 99 | 630 |
| Flight | wheel-turn | 288 | 168 | 168 | 0 | 0 | 0 | 19 | 19 | 99 | 630 |
| CotW | drag-open | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 22 | 25 | 684 |
| CotW | wheel-open | 288 | 168 | 168 | 0 | 0 | 0 | 18 | 19 | 25 | 684 |
| CotW | drag-turn | 288 | 168 | 168 | 0 | 0 | 0 | 22 | 22 | 99 | 630 |
| CotW | wheel-turn | 288 | 168 | 168 | 0 | 0 | 0 | 19 | 19 | 99 | 630 |
| Flight | pad-open | 336 | 168 | 168 | 0 | 0 | 0 | 22 | 53 | 295 | 684 |
| Flight | pad-turn | 336 | 168 | 168 | 0 | 0 | 0 | 23 | 44 | 7 | 630 |
| CotW | pad-open | 336 | 168 | 168 | 0 | 0 | 0 | 23 | 52 | 295 | 684 |
| CotW | pad-turn | 336 | 168 | 168 | 0 | 0 | 0 | 23 | 44 | 10 | 630 |

## Reading the order evidence

The destination cases below use a single unlinked flyer. Destinations on, pilot as shown. The 12 m balance is supplied separately before each case. The table compares the displayed quote and predicted remainder with movement on that same turn. The gesture identifies the input path. “Both” means left stick with D-pad height. “Walks” counts the flyer's own native commands. Only combined orders need the trajectory settlement. Where the mouse cases tested no roll by comparison but did not persist a numeric field, that field is blank.

| Run | Stack | Pilot | Gesture | Available | Quote | Forecast | Spent | Left | Orders | Walks | Settled | Rolls |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 042647 | CotW | on | click | 12.0000 | 4.0000 | 8.0000 | 4.0210 | 7.9790 | 1 | 1 | — | — |
| 042647 | CotW | on | Page | 12.0000 | 2.0000 | 10.0000 | 2.0000 | 10.0000 | 1 | 0 | — | 1 |
| 042647 | CotW | on | wheel | 12.0000 | 7.0000 | 5.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 | — |
| 042949 | CotW | on | stick | 12.0000 | 5.2869 | 6.7131 | 5.2372 | 6.7628 | 1 | 1 | 0 | 0 |
| 042949 | CotW | on | D-pad | 12.0000 | 2.0000 | 10.0000 | 2.0000 | 10.0000 | 1 | 0 | 0 | 1 |
| 042949 | CotW | on | both | 12.0000 | 5.4994 | 6.5006 | 5.4994 | 6.5006 | 1 | 1 | 1 | 0 |
| 043704 | CotW | off | click | 12.0000 | 4.0000 | 8.0000 | 4.0667 | 7.9333 | 1 | 1 | — | — |
| 043704 | CotW | off | Page | 12.0000 | 1.0000 | 11.0000 | 1.0000 | 11.0000 | 1 | 0 | — | 0 |
| 043704 | CotW | off | wheel | 12.0000 | 7.0000 | 5.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 | — |
| 044003 | CotW | off | stick | 12.0000 | 5.1225 | 6.8775 | 5.1721 | 6.8279 | 1 | 1 | 0 | 0 |
| 044003 | CotW | off | D-pad | 12.0000 | 1.0000 | 11.0000 | 1.0000 | 11.0000 | 1 | 0 | 0 | 0 |
| 044003 | CotW | off | both | 12.0000 | 5.6294 | 6.3706 | 5.6294 | 6.3706 | 1 | 1 | 1 | 0 |
| 050044 | Flight | off | click | 12.0000 | 4.0000 | 8.0000 | 3.9641 | 8.0359 | 1 | 1 | — | — |
| 050044 | Flight | off | Page | 12.0000 | 1.0000 | 11.0000 | 1.0000 | 11.0000 | 1 | 0 | — | 0 |
| 050044 | Flight | off | wheel | 12.0000 | 7.0000 | 5.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 | — |
| 050321 | Flight | on | stick | 12.0000 | 5.0654 | 6.9346 | 5.1201 | 6.8799 | 1 | 1 | 0 | 0 |
| 050321 | Flight | on | D-pad | 12.0000 | 2.0000 | 10.0000 | 2.0000 | 10.0000 | 1 | 0 | 0 | 1 |
| 050321 | Flight | on | both | 12.0000 | 5.4077 | 6.5923 | 5.4077 | 6.5923 | 1 | 1 | 1 | 0 |
| 050718 | Flight | on | click | 12.0000 | 4.0000 | 8.0000 | 3.9830 | 8.0170 | 1 | 1 | — | — |
| 050718 | Flight | on | Page | 12.0000 | 2.0000 | 10.0000 | 2.0000 | 10.0000 | 1 | 0 | — | 1 |
| 050718 | Flight | on | wheel | 12.0000 | 7.0000 | 5.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 | — |
| 050957 | Flight | off | stick | 12.0000 | 5.0250 | 6.9750 | 5.0599 | 6.9401 | 1 | 1 | 0 | 0 |
| 050957 | Flight | off | D-pad | 12.0000 | 1.0000 | 11.0000 | 1.0000 | 11.0000 | 1 | 0 | 0 | 0 |
| 050957 | Flight | off | both | 12.0000 | 5.3005 | 6.6995 | 5.3005 | 6.6995 | 1 | 1 | 1 | 0 |

### One sharp pilot bend

One fee in metres, independent of the difference between native walking and path length.

| Run | Stack | Available | Path | Fee | Quote | Forecast | Spent | Walk difference | Left | Preview rolls | Rolls |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 042949 | CotW | 12.0000 | 3.0862 | 1.5240 | 4.6102 | 7.3898 | 4.6777 | 0.0676 | 7.3223 | 0 | 1 |
| 050321 | Flight | 12.0000 | 3.0144 | 1.5240 | 4.5384 | 7.4616 | 4.5856 | 0.0472 | 7.4144 | 0 | 1 |

### Held A after forced failure

| Run | Stack | From | Target | Actual | Available | Left | Rolls | Shown before A |
|---|---|---|---|---|---|---|---|---|
| 042949 | CotW | 2.5000 | 3.5000 | 2.5000 | 12.0000 | 12.0000 | 1 | 3.5 m · Cost 6.6 ft · Left 32.8 ft (climb 6.6 ft (half speed) = 6.6 ft) · Fly check DC 20 (vertical climb): Fly +2, 15% to succeed; on a failure the order is not carried out and steep climbs are blocked for the rest of this turn after this order, turn end: Routine flight · no check at turn end |
| 050321 | Flight | 2.5000 | 3.5000 | 2.5000 | 12.0000 | 12.0000 | 1 | 3.5 m · Cost 6.6 ft · Left 32.8 ft (climb 6.6 ft (half speed) = 6.6 ft) · Fly check DC 20 (vertical climb): Fly +2, 15% to succeed; on a failure the order is not carried out and steep climbs are blocked for the rest of this turn after this order, turn end: Routine flight · no check at turn end |

### Fresh answer after the available movement changed

Test intervention between confirmation and path return. The original pending approval received its own complete path within the timeout. No order, walk, roll or further debit. The next test allowance was set after checking the result.

| Run | Stack | Pilot | Before | Reduced to | After | Delay (s) | Waiting observed |
|---|---|---|---|---|---|---|---|
| 042647 | CotW | on | 12.0000 | 0.1000 | 0.1000 | 0.1061 | yes |
| 043704 | CotW | off | 12.0000 | 0.1000 | 0.1000 | 0.0882 | yes |
| 050044 | Flight | off | 12.0000 | 0.1000 | 0.1000 | 0.0904 | yes |
| 050718 | Flight | on | 12.0000 | 0.1000 | 0.1000 | 0.0677 | yes |

## Cancellation and ownership

- A first grounded PageUp took off once to 0.5 m. A fresh airborne edit over the toolbar could be cancelled then created again and confirmed with Enter. Gamepad takeoff and vertical edit used the Flight layer, with no horizontal command for the vertical order.
- The mouse measurements include a double click and immediate Shift, moving first detent, Ctrl release and re-press, small jitter, camera motion, UI crossing, deliberate retarget and suppression of native zoom only on the owned gesture. The native step handler used a primed prediction. The attack click reached the game. Selection, inventory, targeting and focus transitions cleared stale plans. The delayed-refusal test replayed a real callback. Withholding during other cancellation checks does not itself prove replay.
- The pad cases checked simultaneous edit and confirmation, withheld approval and B, B/B with stick held, release after opening, camera motion, overlay and handover, an off-floor edit, a real Stop, genuine red refusal and recovery. A selected or spent step stopped ordinary destination approval. Pilot risk used forced dice, including one failed roll on held A. Controller and UI state are in-game observations. Physical handover still needs a person.
- The pause check requires 24 paused frames on one exploration plan and a stable target on resume. During a separate turn the harness removed the flyer's own active bound Wings midway through travel. It required a new release event and independent landing measurement. No trajectory write in the following three seconds.

| Run | Stack | Retained on pause | Start | Quote | At loss | Altitude | Seconds | Landed | Writes | Late | Settled | Left |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 042457 | CotW | yes | 12.0000 | 8.0000 | 2.0732 | 1.1504 | 0.0371 | yes | 17 | 0 | 1 | 9.1937 |
| 045854 | Flight | yes | 12.0000 | 8.0000 | 2.0368 | 1.1383 | 0.0374 | yes | 18 | 0 | 1 | 9.2387 |

### Waiting approval superseded by Y

Same R1 method as 09B. One submitted approval, one actual complete route held then delivered within 1.5 s. “No Y” and an affordable landing are controls.

| Run | Stack | Y | Quote | Budget | Seconds | Waiting | Retired | Orders | Walks | Travel | Lands | Rolls | Spent | Left |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 044215 | CotW | refused | 2.7967 | 4.0000 | 0.2195 | yes | yes | 0 | 0 | 0.0000 | 0 | 0 | 0.0000 | 4.0000 |
| 044215 | CotW | no Y | 2.7802 | 4.0000 | 0.1138 | yes | no | 1 | 1 | 2.7802 | 0 | 0 | 2.7738 | 1.2262 |
| 044215 | CotW | land | 2.6590 | 8.0000 | 0.2134 | yes | yes | 0 | 0 | 0.0000 | 1 | 0 | 5.0000 | 3.0000 |
| 051148 | Flight | refused | 2.7727 | 4.0000 | 0.2270 | yes | yes | 0 | 0 | 0.0000 | 0 | 0 | 0.0000 | 4.0000 |
| 051148 | Flight | no Y | 2.7536 | 4.0000 | 0.1200 | yes | no | 1 | 1 | 2.7536 | 0 | 0 | 2.7610 | 1.2390 |
| 051148 | Flight | land | 2.6577 | 8.0000 | 0.2190 | yes | yes | 0 | 0 | 0.0000 | 1 | 0 | 5.0000 | 3.0000 |

### Fee due on Y

| Run | Case | Budget | Quote | At Y | Walk | Fee | Lands | Landing | Spent | Left | Rolls |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 051341 | continue level | 5.0000 | 4.3668 | 4.8781 | 2.8188 | 1.5240 | 0 | 0.0000 | 4.3428 | 0.6572 | 1 |
| 051341 | land | 10.0000 | 4.3902 | 9.8874 | 0.2346 | 1.5240 | 1 | 4.5000 | 6.2586 | 3.7414 | 1 |

### Tactical reach

In one Flight-only encounter with the pilot off, both directions of melee worked at 3 m. The explicit vertical order to 5 m cost 2.0000 m from 12.1920 m, with no walk. The forecast and final balance were 10.1920 m. The display showed 6.6 ft cost and 33.4 ft left. At 5 m neither melee attack went through. The player's own refusal had an explanation. Ranged attacks still worked at both heights with range and sight. This measures reach in that encounter only. Clearance, cover and enemy intent are not predicted.

## Combined orders through a natural corner

The harness found an actual gap with a legal route around it. An explicit two-detent plan climbed from 0.5 to 2.5 m, then returned down the same detour on a separate order. Both directions used three native legs for one player order. The counter deduplicates commands by object identity and filters on the flyer. Each order had its own 12 m setup after the preceding outcome was checked. Flight paid the displayed horizontal route plus actual vertical work, with the pilot off. “Along” projects the final position on the preview path. “Short” is direct miss distance, “Max err.” the worst absolute controller altitude error against progress, including update lag. The legacy diagonal checks separately measure placement against the ground.

| Run | Stack | Case | Start | Target | Budget | Points | Path | Quote | Forecast | Orders | Walks | Settled | Along | Short | Height | Max err. | Spent | Left |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 042049 | CotW | up | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 3 | 1 | 5.0044 | 0.0000 | 2.5000 | 0.0487 | 7.0044 | 4.9956 |
| 042049 | CotW | down | 2.5000 | 0.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 3 | 1 | 5.0044 | 0.0000 | 0.5000 | 0.0648 | 7.0044 | 4.9956 |
| 042049 | CotW | stop | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 2 | 1 | 2.6538 | 2.3506 | 1.4916 | 0.0689 | 3.6851 | 8.3149 |
| 042049 | CotW | waypoint | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 2 | 1 | 2.6538 | 2.3506 | 1.4951 | 0.0657 | 3.6489 | 8.3511 |
| 042315 | Flight | up | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 3 | 1 | 5.0044 | 0.0000 | 2.5000 | 0.0494 | 7.0044 | 4.9956 |
| 042315 | Flight | down | 2.5000 | 0.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 3 | 1 | 5.0044 | 0.0000 | 0.5000 | 0.0679 | 7.0044 | 4.9956 |
| 042315 | Flight | stop | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 2 | 1 | 2.5798 | 2.3866 | 1.4539 | 0.0770 | 3.5337 | 8.4663 |
| 042315 | Flight | waypoint | 0.5000 | 2.5000 | 12.0000 | 4 | 5.0044 | 7.0044 | 4.9956 | 1 | 2 | 1 | 2.6538 | 2.3506 | 1.5404 | 0.0589 | 3.7550 | 8.2450 |

### Last step on Stop

The first trial `031806` passed the broad halfway check but a detailed comparison found 2.6538 m along and 0.9965 m climbed for only 3.6119 m spent. `032509` failed a stricter assertion on the **same** DLL. The walk was current, the position still belonged to the previous poll. The old code sampled the intervening movement on held or superseded climbs only.

The first correction `ccb81aa` applied that same native-step observation on ordinary interruptions. Both half-route trials passed, but stopped before the leg endpoint. The next harness `bf958e9` added a separate exact-waypoint Stop. `041625` failed with 3.6424 m spent against 3.6617 m earned. On that frame Kingmaker completed a 0.1317 m step to the waypoint, longer than the 0.1224 m single-tick bound. `041421` passed with a shorter 0.0533 m final step and a native overrun.

The final build uses the ordinary leg-end bound only at the exact approved interior point with the movement agent stopped. The engine must still have moved this tick from the verified anchor. This uses the existing movement, flight, pause, turn, blocking, ownership and walk evidence. It cannot complete a new leg or make a height write. A still-moving flyer, a near miss, the route end and a mismatched anchor cannot use the corner exception. Tests cover both observed shortfalls and duplicate, displaced and over-bound steps.

The stronger assertion requires the recorded account to cover travel plus actual height within 2 mm, independently of any later native debit. **Delta** is the signed difference of settlement walk plus Flight extra minus measured route progress and ascent. **Residual** is the existing non-refundable excess against the larger of native walk and confirmed route cost. **After** is a separate late engine debit, computed from the final balance minus the rounded account. Values below 0.0001 m can be rounding.

| Run | Stop | Along | Prior | Tick limit | Last step | Earned | Walk | Extra | Delta | Residual | After | Turn spend |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 042049 | stop | 2.5952 | 2.4813 | 0.1239 | 0.1139 | 3.5869 | 2.5818 | 1.0051 | 0.0000 | 0.0000 | 0.0982 | 3.6851 |
| 042049 | waypoint | 2.6538 | 2.4900 | 0.1319 | 0.1638 | 3.6489 | 2.5693 | 1.0796 | -0.0000 | 0.0000 | 0.0000 | 3.6489 |
| 042315 | stop | 2.5085 | 2.3870 | 0.1316 | 0.1216 | 3.4625 | 2.4961 | 0.9664 | 0.0000 | 0.0000 | 0.0712 | 3.5337 |
| 042315 | waypoint | 2.6538 | 2.6032 | 0.1214 | 0.0506 | 3.6942 | 2.6703 | 1.0847 | 0.0608 | 0.0443 | -0.0000 | 3.7550 |

`042049` caught the guarded case with a 0.1638 m step against a 0.1319 m ordinary limit. It reconciled within 0.0001 m. `042315` on Flight alone recorded a 0.0608 m excess over geometry plus ascent at the waypoint. That includes a 0.0165 m walk overrun and the reported 0.0443 m residual. The two halfway Stops had separate 0.0982 and 0.0712 m later debits. No refund or tolerance change. The earlier narrow displacement and uneven-surface limitations remain. Pre-start shift remains unobserved.

## Compatibility and self-review

The 24 destination exercises include drag sweeps with the option off, then wheel with it on. The pad layer was on for pad destination cases. Only the two pilot order variants and the earned-fee scenario use the pilot among these 24. The remaining eight runs exercise earlier controls with destinations off.

- Both S08 combat settings retained the held, released and interrupted controls and exact budgets. Stop while held spent 8.8806 m with the pilot off and 8.8851 m on, each with one settlement. The late refused and accepted keys in 052946 spent 8.9624 and 9.9605 m, respectively. The latter includes 0.0059 m residual.
- The legacy diagonal control in 052313 passed 27/27. The corner recorded 0.0663 m judged error and 0.1430 m unfiltered. Prior failed receipts and placement limitations still apply. The two steady-aim runs passed. Legacy pad mode passed on both stacks. Input handover in 053646 passed 32/32.
- Self-review covered the identical-hit comparison, fresh quote and route at commitment, caption bounds, actual per-flyer command identity and Stop before the next poll. The specific current-position hit can reuse pathfinding only inside the existing actor, device, flight and turn context. No change to takeoff, explicit landing, movement permissions, check thresholds or geometry.
- Changes of device and turn still depend on context invalidation. The runs demonstrate specific overlay, targeting, selection, step and source cases. They do not exercise every cross-device or turn-change timing. Screen placement was checked at the lab size. Other UI scales remain physical review items.

## Attempts retained

Run IDs identify the original receipts. Each source identifies its scenario implementation and gate definitions. The 09B comparison DLLs are the same bytes as the packaged 09B candidate 3. This index includes development trials that cannot qualify the final build. 0/0 means no runtime verdict. On each such start the isolated game reported failure loading `steam_api64` before a scenario result. The file was present. The cause remains unresolved. The modded and Flight-only stacks are reported separately.

- `015352` and `015555` failed pad recovery. Two nudges from the supplied island stayed on that island. Steering back to the original screen point then missed the first valid floor in combat. Extended the distance of the scripted return, preserving the validity requirement. `015805` established the control.
- Windows builds `05e93d5` and `c5fbf83` failed on a missing vector import and an incorrectly qualified path-state enum. `5466723` passed. `020714` on `9771a20` spawned opponents before taking off and triggered combat too soon. The test now establishes sourced flight before the encounter. No reach assertions were removed.
- `032004` completed the forced-release case, but the turn-based controller did not enter pause. The harness now checks pause in exploration and release during combat. `032509` and `041625` are genuine cost failures above. `031806` is kept with its original passing verdict and the discrepancy found afterwards.
- The experiments use real active Wings where flying. The no-source developer override is off. The previous owner dispositions on displacement, terrain and physical acceptance still apply.

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 0046222 | eeff44e55fabcf7eb04ca36c54631eebc77c76dab26144ece08c161e7b1d5f46 | 5ae24b9e4a29066bb1d856315685faedf55cecb97da2e5c1e1c33e20d55d482e |
| 67869bc | eeff44e55fabcf7eb04ca36c54631eebc77c76dab26144ece08c161e7b1d5f46 | 9d4210391d8bbd9db45e65078746d879150b76e8f836126e7d2511ee81918d9b |
| 57d6b1a | eeff44e55fabcf7eb04ca36c54631eebc77c76dab26144ece08c161e7b1d5f46 | 72bd7c54aa8005cab351f4b5d6fc8eaaee82c32538a64fe4111bfc3dc14d3ec1 |
| 5466723 | 911ee233d5887ae88bb9ebcea53e1f3a4c6e0ab9e545f554e7bc8a85d8e08f98 | ee12c4f50147f79b1f8550f27962ab364fee1aeeac21f3d2049800ad0afe256d |
| 9771a20 | 911ee233d5887ae88bb9ebcea53e1f3a4c6e0ab9e545f554e7bc8a85d8e08f98 | 6a53586b314e29839fe7fbe70b0b449902ca87122331f30ad07a73c2f41b33b7 |
| faea27a | 911ee233d5887ae88bb9ebcea53e1f3a4c6e0ab9e545f554e7bc8a85d8e08f98 | bf1fa05917f4767122f7d06560d6026fbd413e8e537b4f822d03cee4138cd663 |
| 14a6ea1 | 911ee233d5887ae88bb9ebcea53e1f3a4c6e0ab9e545f554e7bc8a85d8e08f98 | 3b830a1e10d881ceb7e43762367e0274cc9097a1bef3e15e9743b11a62e33d51 |
| 1c55ef6 | 911ee233d5887ae88bb9ebcea53e1f3a4c6e0ab9e545f554e7bc8a85d8e08f98 | 55e4cc98dbf77ae2f761c0b1d6839c27c2956ff8a7f826bd841c1286ec444dd1 |
| ccb81aa | 8e583511306c37305b46c8e2fe3803d3fbf3c27ea1f6ed031fae30293be44597 | 5690fa73088f8c7b976f81b2281501156288d779df9f7bc824bb061c93bda5b6 |
| bf958e9 | 8e583511306c37305b46c8e2fe3803d3fbf3c27ea1f6ed031fae30293be44597 | 235dbf3301750e595c50c2780103638a4546ce7db760d5de1ba54949b1562c32 |
| 0bf7958 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 235dbf3301750e595c50c2780103638a4546ce7db760d5de1ba54949b1562c32 |

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T015142Z-s09-destinations-preview-open` | 0046222 | Flight | 10/10 | passed |
| `20261216T015352Z-s09-pad-preview-open` | 0046222 | Flight | 11/13 | failed |
| `20261216T015555Z-s09-pad-preview-open` | 67869bc | Flight | 12/13 | failed |
| `20261216T015805Z-s09-pad-preview-open` | 57d6b1a | Flight | 13/13 | passed |
| `20261216T020242Z-s09-destinations-open` | 5466723 | Flight | 0/0 | incomplete |
| `20261216T020312Z-s09-destinations-open` | 5466723 | Flight | 0/0 | incomplete |
| `20261216T020432Z-s09-destinations-reach-open` | 9771a20 | Flight | 0/0 | incomplete |
| `20261216T020714Z-s09-destinations-reach-open` | 9771a20 | Flight | 6/8 | failed |
| `20261216T020832Z-s09-destinations-reach-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T020906Z-s09-destinations-reach-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T021144Z-s09-destinations-open` | faea27a | Flight | 21/21 | passed |
| `20261216T021421Z-s09-pad-pilot-open` | faea27a | Flight | 21/21 | passed |
| `20261216T021619Z-s09-destinations-preview-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T021658Z-s09-destinations-preview-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T021739Z-s09-destinations-pilot-open` | faea27a | CotW | 21/21 | passed |
| `20261216T022037Z-s09-pad-pilot-open` | faea27a | CotW | 21/21 | passed |
| `20261216T022256Z-s09-destinations-preview-open` | faea27a | CotW | 10/10 | passed |
| `20261216T022531Z-s09-pad-preview-open` | faea27a | CotW | 13/13 | passed |
| `20261216T022752Z-s09-destinations-open` | faea27a | CotW | 21/21 | passed |
| `20261216T023052Z-s09-pad-flight-open` | faea27a | CotW | 19/19 | passed |
| `20261216T023304Z-s09-pad-supersede-open` | faea27a | CotW | 16/16 | passed |
| `20261216T023517Z-s09-pad-edges-open` | faea27a | CotW | 16/16 | passed |
| `20261216T023732Z-s09-pad-step-open` | faea27a | CotW | 12/12 | passed |
| `20261216T024001Z-s08-aim-steady-open` | faea27a | CotW | 12/12 | passed |
| `20261216T024351Z-s07-pad-open` | faea27a | CotW | 11/11 | passed |
| `20261216T024546Z-s09-destinations-preview-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T024641Z-s09-pad-preview-open` | faea27a | Flight | 13/13 | passed |
| `20261216T024839Z-s09-destinations-pilot-open` | faea27a | Flight | 21/21 | passed |
| `20261216T025118Z-s09-pad-flight-open` | faea27a | Flight | 19/19 | passed |
| `20261216T025309Z-s09-pad-supersede-open` | faea27a | Flight | 16/16 | passed |
| `20261216T025501Z-s09-pad-fee-open` | faea27a | Flight | 14/14 | passed |
| `20261216T025647Z-s09-pad-edges-open` | faea27a | Flight | 16/16 | passed |
| `20261216T025841Z-s09-pad-step-open` | faea27a | Flight | 12/12 | passed |
| `20261216T030051Z-s08-aim-steady-open` | faea27a | Flight | 12/12 | passed |
| `20261216T030409Z-s08-diagonal-open` | faea27a | Flight | 27/27 | passed |
| `20261216T031018Z-s08-combat-off-open` | faea27a | Flight | 15/15 | passed |
| `20261216T031241Z-s08-combat-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T031304Z-s08-combat-open` | faea27a | Flight | 0/0 | incomplete |
| `20261216T031806Z-s09-destinations-corner-open` | 14a6ea1 | CotW | 13/13 | passed |
| `20261216T032004Z-s09-destinations-loss-open` | 14a6ea1 | CotW | 7/8 | failed |
| `20261216T032509Z-s09-destinations-corner-open` | 1c55ef6 | CotW | 12/13 | failed |
| `20261216T032913Z-s09-destinations-corner-open` | ccb81aa | CotW | 13/13 | passed |
| `20261216T033111Z-s09-destinations-loss-open` | ccb81aa | CotW | 8/8 | passed |
| `20261216T033301Z-s09-destinations-pilot-open` | ccb81aa | CotW | 21/21 | passed |
| `20261216T033600Z-s09-pad-pilot-open` | ccb81aa | CotW | 21/21 | passed |
| `20261216T033819Z-s09-destinations-preview-open` | ccb81aa | CotW | 10/10 | passed |
| `20261216T034053Z-s09-pad-preview-open` | ccb81aa | CotW | 13/13 | passed |
| `20261216T034314Z-s09-destinations-open` | ccb81aa | CotW | 21/21 | passed |
| `20261216T034613Z-s09-pad-flight-open` | ccb81aa | CotW | 19/19 | passed |
| `20261216T034826Z-s09-pad-supersede-open` | ccb81aa | CotW | 16/16 | passed |
| `20261216T035039Z-s09-pad-edges-open` | ccb81aa | CotW | 16/16 | passed |
| `20261216T035254Z-s09-pad-step-open` | ccb81aa | CotW | 12/12 | passed |
| `20261216T035524Z-s08-aim-steady-open` | ccb81aa | CotW | 12/12 | passed |
| `20261216T035904Z-s07-pad-open` | ccb81aa | CotW | 11/11 | passed |
| `20261216T040106Z-s09-destinations-reach-open` | ccb81aa | Flight | 0/0 | incomplete |
| `20261216T040129Z-s09-destinations-reach-open` | ccb81aa | Flight | 19/19 | passed |
| `20261216T040319Z-s09-destinations-preview-open` | ccb81aa | Flight | 0/0 | incomplete |
| `20261216T040340Z-s09-destinations-preview-open` | ccb81aa | Flight | 10/10 | passed |
| `20261216T040550Z-s09-destinations-corner-open` | ccb81aa | Flight | 13/13 | passed |
| `20261216T040728Z-s09-destinations-loss-open` | ccb81aa | Flight | 0/0 | incomplete |
| `20261216T040750Z-s09-destinations-loss-open` | ccb81aa | Flight | 8/8 | passed |
| `20261216T040919Z-s09-destinations-open` | ccb81aa | Flight | 21/21 | passed |
| `20261216T041157Z-s09-pad-pilot-open` | ccb81aa | Flight | 0/0 | incomplete |
| `20261216T041421Z-s09-destinations-corner-open` | bf958e9 | CotW | 15/15 | passed |
| `20261216T041625Z-s09-destinations-corner-open` | bf958e9 | Flight | 14/15 | failed |
| `20261216T042049Z-s09-destinations-corner-open` | 0bf7958 | CotW | 15/15 | passed |
| `20261216T042253Z-s09-destinations-corner-open` | 0bf7958 | Flight | 0/0 | incomplete |
| `20261216T042315Z-s09-destinations-corner-open` | 0bf7958 | Flight | 15/15 | passed |
| `20261216T042457Z-s09-destinations-loss-open` | 0bf7958 | CotW | 8/8 | passed |
| `20261216T042647Z-s09-destinations-pilot-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T042949Z-s09-pad-pilot-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T043208Z-s09-destinations-preview-open` | 0bf7958 | CotW | 10/10 | passed |
| `20261216T043442Z-s09-pad-preview-open` | 0bf7958 | CotW | 13/13 | passed |
| `20261216T043704Z-s09-destinations-open` | 0bf7958 | CotW | 21/21 | passed |
| `20261216T044003Z-s09-pad-flight-open` | 0bf7958 | CotW | 19/19 | passed |
| `20261216T044215Z-s09-pad-supersede-open` | 0bf7958 | CotW | 16/16 | passed |
| `20261216T044428Z-s09-pad-edges-open` | 0bf7958 | CotW | 16/16 | passed |
| `20261216T044643Z-s09-pad-step-open` | 0bf7958 | CotW | 12/12 | passed |
| `20261216T044913Z-s08-aim-steady-open` | 0bf7958 | CotW | 12/12 | passed |
| `20261216T045253Z-s07-pad-open` | 0bf7958 | CotW | 11/11 | passed |
| `20261216T045455Z-s09-destinations-reach-open` | 0bf7958 | Flight | 19/19 | passed |
| `20261216T045641Z-s09-destinations-preview-open` | 0bf7958 | Flight | 10/10 | passed |
| `20261216T045854Z-s09-destinations-loss-open` | 0bf7958 | Flight | 8/8 | passed |
| `20261216T050023Z-s09-destinations-open` | 0bf7958 | Flight | 0/0 | incomplete |
| `20261216T050044Z-s09-destinations-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050321Z-s09-pad-pilot-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050518Z-s09-pad-preview-open` | 0bf7958 | Flight | 13/13 | passed |
| `20261216T050718Z-s09-destinations-pilot-open` | 0bf7958 | Flight | 21/21 | passed |
| `20261216T050957Z-s09-pad-flight-open` | 0bf7958 | Flight | 19/19 | passed |
| `20261216T051148Z-s09-pad-supersede-open` | 0bf7958 | Flight | 16/16 | passed |
| `20261216T051341Z-s09-pad-fee-open` | 0bf7958 | Flight | 14/14 | passed |
| `20261216T051527Z-s09-pad-edges-open` | 0bf7958 | Flight | 16/16 | passed |
| `20261216T051722Z-s09-pad-step-open` | 0bf7958 | Flight | 0/0 | incomplete |
| `20261216T051747Z-s09-pad-step-open` | 0bf7958 | Flight | 12/12 | passed |
| `20261216T051954Z-s08-aim-steady-open` | 0bf7958 | Flight | 12/12 | passed |
| `20261216T052313Z-s08-diagonal-open` | 0bf7958 | Flight | 27/27 | passed |
| `20261216T052924Z-s08-combat-off-open` | 0bf7958 | Flight | 0/0 | incomplete |
| `20261216T052946Z-s08-combat-off-open` | 0bf7958 | Flight | 15/15 | passed |
| `20261216T053208Z-s08-combat-open` | 0bf7958 | Flight | 14/14 | passed |
| `20261216T053443Z-s07-pad-open` | 0bf7958 | Flight | 11/11 | passed |
| `20261216T053625Z-s06-aim-handover-open` | 0bf7958 | Flight | 0/0 | incomplete |
| `20261216T053646Z-s06-aim-handover-open` | 0bf7958 | Flight | 32/32 | passed |
