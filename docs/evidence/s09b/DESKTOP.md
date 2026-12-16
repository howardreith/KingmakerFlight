# Sprint 09B · Gamepad destinations on DESKTOP

With experimental destinations enabled, a single airborne flyer can use the sticks and buttons to order level, vertical and combined flight. The isolated game executed all three kinds on both stacks with the pilot off and on. Physical controller acceptance remains open. See the [control guide](../../CONTROLS.md#gamepad).

## What the native cursor does

The first probe used the [09A product](../s09a/DESKTOP.md) with the original Flight input layer. It inspected the active game's bindings, passing X = 0.9 for 18 samples to an axis handler only when bound. This exercises the handler directly. It does not simulate a hardware event or a complete Rewired dispatch. In exploration the party had to be unlinked to isolate one selected character. Values are differences between the beginning and end of each trial.

| Mode | Flight layer | Stick | Handler calls | Cursor px | World point m | Camera m | Flyer m | Distinct walks |
|---|---|---|---:|---:|---:|---:|---:|---:|
| Exploration | Closed | Left | 18 | 0 | 0 | 2.8042 | 2.8250 | 1 |
| Exploration | Closed | Right | 18 | 0 | 0 | 6.6317 | 0 | 0 |
| Exploration | Open | Each separately | 0 | 0 | 0 | 0 | 0 | 0 |
| Turn-based | Closed | Left | 18 | 16.2004 | 0.2788 | 0 | 0 | 0 |
| Turn-based | Closed | Right | 18 | 0 | 6.3639 | 6.2573 | 0 | 0 |
| Turn-based | Open | Each separately | 0 | 0 | 0 | 0 | 0 | 0 |

In exploration the cursor was disabled and the left stick issued a continuous walk. In turn-based play the cursor was enabled on the normal layer only. Calling the normal unit movement handler from Flight would put exploration movement at risk. The original Flight layer had no stick bindings.

## Adapter and boundaries

The Flight layer now reads the game's Rewired stick actions when a single eligible flyer owns the layer. The left stick starts at the projected flyer or existing mark, accumulates screen motion above a 0.22 dead zone and positions the game's cursor. The normal click dispatcher identifies bare movement ground. Native cursor clicks stay disabled because they can feed the game outside Flight's own confirmation. Camera motion goes through the game's camera handler. With the left stick released the chosen world point stays fixed.

The gamepad poll defers the airborne sample to the shared aim poll. The latter ticks live legs and the order marker once and selects one device. The height panel retains grounded takeoff and landing validation. A destination uses the existing preview, approval, turn checks, pilot, movement and settlement. A simultaneous height edit or stick retarget and confirm only previews. Neutral input is required on context entry. Plan identity includes the acting flyer, flight, source state and turn. Approval also checks the current route. The marker remembers which device committed the order.

The five new offline tests cover drift and a fresh gesture, neutral rearming after interruption, edit and confirm ownership, pending approvals and device-specific hints. The tests are in [PadDestinationTests.cs](../../../tests/KingmakerFlight.Tests/PadDestinationTests.cs). The [binding probe](../../../tools/RuntimeHarness/PadDestinationScenario.cs) and [gameplay scenario](../../../tools/RuntimeHarness/PadOrderScenario.cs) distinguish availability of native handlers from the behavior of the new adapter.

## Native method

The scenario injected button reads and scoped stick vectors at Rewired's read boundary. It supplied no world endpoint, planned route or walk for any of the three orders. The game resolved hits and ran the actual commands. The fixture selected the flyer, managed party linking and combat entry, granted Wings and controlled test budgets. The source check required the flyer's active bound Wings with the override off. The pilot die was fixed at 20 for this successful execution test. This does not measure random success rates, physical input delivery or system-wide button conflicts.

In exploration the harness tested a short tap, a held release, takeoff, drift, free aiming, retargeting, a camera pan, cancellation and forced closure. A synthetic duplicate invoked a captured older route delegate after retargeting. The stale response was counted and discarded. Separately, the harness held back route acceptance, observed a real pending confirmation and canceled with B. Neither test issued a walk or committed a Flight order. The held opener retained its release even after the overlay closed Flight. Exit checks observed return to the game layer.

In combat the harness changed a 12 m allowance to 0.1 m after showing a climb. A declined confirmation left it intact. Restoring 12 m and confirming afresh allowed the climb. Each measured order started with **a separate 12 m allowance**, read again immediately before confirmation. There were no preview rolls or walks. The order marker was present after confirmation and again one frame later. The harness waited for the marker and movement to finish before measuring the remainder on the same turn. A separate Y landing from 2.5 m started with 6 m.

The expected price uses the displayed horizontal path length, plus the applicable ascent for these routes. The check allows 0.05 m in the quote, 0.01 m in spending for vertical and combined flight, 0.15 m for the native level walk and 0.15 m for endpoint error. Walks count distinct command objects attached to this flyer. Displayed legs, submitted legs and distinct walks must agree. Each row has one Flight order. Only a combined order needs a glide settlement. The vertical climb has no walk. The level order uses the game's walking debit.

## Tests on the candidate product

The final game runs used `af2f8f6d34c31da79e2be742b97f72d7434d95ab` on the 09B branch above `6ee833e01e46f0b171d674710a2d7d382601a421`. CotW denotes Call of the Wild 1.14.4c-2.1. The experimental destination option is independent of the maneuverability pilot. Both default to off, with version 0.1.3 unchanged.

| File | SHA-256 |
|---|---|
| Flight DLL | `7e7b4d390867b46ceab9f5344b890444ba7730204fee5a3f9cd3c8903532e192` |
| Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Runtime harness | `62d1f88caef37275c354f1cd9197d5e9a948582da83741e9dd207a331a209eab` |

Each stack passed 18/18 with the pilot off and 18/18 with it on. All twelve orders reached the displayed endpoint. Travel is the horizontal displacement, path is the sum of the displayed horizontal segments and error is the final horizontal miss. Values are rounded independently. Each series starts at 0.5 m.

| Stack / pilot | Order | Path m | Travel m | End height m | Error m | Quote m | Spent m | Left m | Walks | Rolls | Settlements |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight / off | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 | 0 |
| Flight / off | Level | 5.1228 | 5.1228 | 1.5 | 0.0000 | 5.1228 | 5.1688 | 6.8312 | 1 | 0 | 0 |
| Flight / off | Combined | 4.6395 | 4.6395 | 2.5 | 0.0000 | 5.6395 | 5.6395 | 6.3605 | 1 | 0 | 1 |
| Flight / on | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 2.0000 | 2.0000 | 10.0000 | 0 | 1 | 0 |
| Flight / on | Level | 4.9697 | 4.9697 | 1.5 | 0.0000 | 4.9697 | 5.0076 | 6.9924 | 1 | 0 | 0 |
| Flight / on | Combined | 4.5728 | 4.5728 | 2.5 | 0.0000 | 5.5728 | 5.5728 | 6.4272 | 1 | 0 | 1 |
| Flight + CotW / off | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 | 0 |
| Flight + CotW / off | Level | 5.0194 | 5.0194 | 1.5 | 0.0000 | 5.0194 | 5.0696 | 6.9304 | 1 | 0 | 0 |
| Flight + CotW / off | Combined | 4.3442 | 4.3442 | 2.5 | 0.0000 | 5.3442 | 5.3443 | 6.6557 | 1 | 0 | 1 |
| Flight + CotW / on | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 2.0000 | 2.0000 | 10.0000 | 0 | 1 | 0 |
| Flight + CotW / on | Level | 5.2508 | 5.2508 | 1.5 | 0.0000 | 5.2508 | 5.2633 | 6.7367 | 1 | 0 | 0 |
| Flight + CotW / on | Combined | 4.3340 | 4.3340 | 2.5 | 0.0000 | 5.3340 | 5.3341 | 6.6659 | 1 | 0 | 1 |

The aimed coordinates are the first latch in exploration. The camera pan left the selected world point fixed. The last column shows the separate combat landing result.

| Stack / pilot | Cursor start px | Aimed px | Camera pan m | Flyer motion m | Walks while aiming | Landing balance m |
|---|---|---|---:|---:|---:|---:|
| Flight / off | (800.0, 450.0) | (975.8, 450.0) | 2.1026 | 0.0000 | 0 | 3.5000 |
| Flight / on | (800.0, 450.0) | (978.6, 450.0) | 2.1574 | 0.0000 | 0 | 3.5000 |
| Flight + CotW / off | (800.0, 450.0) | (969.6, 450.0) | 2.0826 | 0.0000 | 0 | 3.5000 |
| Flight + CotW / on | (800.0, 450.0) | (969.1, 450.0) | 2.0732 | 0.0000 | 0 | 3.5000 |

## Run ledger

The original controller scenario checks the height panel and its pilot restrictions with destination controls off. The two mouse scenarios use injected product samples on the new DLL, including the two PageUp readers and the moving first Ctrl + wheel edit. The native step test primes cursor prediction. These focused regressions do not replace a physical playtest or extend earlier sprint matrices to this DLL.

| Run (UTC) | Source | Stack | Destinations | Pilot | Checks | Verdict |
|---|---|---|---|---|---:|---|
| `20261215T220827Z-s09-pad-probe-open` | `945a79b` | Flight | Off | Off | 11/15 | failed |
| `20261215T221007Z-s09-pad-probe-open` | `4f9e9b8` | Flight | Off | Off | 15/15 | passed |
| `20261215T221449Z-s09-pad-flight-open` | `97367f6` | Flight | On | Off | 13/16 | failed |
| `20261215T221718Z-s09-pad-pilot-open` | `ab758b4` | Flight | On | On | 10/11 | failed |
| `20261215T222000Z-s09-pad-flight-open` | `d6ac47a` | Flight | On | Off | 17/18 | failed |
| `20261215T222206Z-s09-pad-pilot-open` | `2e4bab5` | Flight | On | On | 16/18 | failed |
| `20261215T222406Z-s09-pad-pilot-open` | `af2f8f6` | Flight | On | On | 18/18 | passed |
| `20261215T222544Z-s09-pad-flight-open` | `af2f8f6` | Flight | On | Off | 18/18 | passed |
| `20261215T222722Z-s09-pad-flight-open` | `af2f8f6` | Flight + CotW | On | Off | 18/18 | passed |
| `20261215T222922Z-s09-pad-pilot-open` | `af2f8f6` | Flight + CotW | On | On | 18/18 | passed |
| `20261215T223120Z-s07-pad-open` | `af2f8f6` | Flight | Off | On | 11/11 | passed |
| `20261215T223250Z-s09-destinations-open` | `af2f8f6` | Flight | On | Off | 20/20 | passed |
| `20261215T223513Z-s09-destinations-pilot-open` | `af2f8f6` | Flight + CotW | On | On | 20/20 | passed |

## Retained development failures

- **945a79b** — The first cursor probe still had the party linked. Single-flyer selection was invalid. The corrected setup unlinked the test flyer and restored party linkage before combat.
- **97367f6** — The original movement helper integrated from an inactive mouse position. The cursor jumped toward a screen corner, the level and combined quotes exceeded the budget, and exit encountered a remaining plan. The adapter now accumulates the stick position and uses the game's cursor setter.
- **ab758b4** — Combat setup did not reach the flyer turn. The fixture now advances past another first actor.
- **d6ac47a** — The level test compared a 3.123 m straight displacement with a 3.4016 m path around an obstacle. The two-leg walk spent 3.4149 m. The check now sums the displayed route and records endpoint displacement separately.
- **2e4bab5** — The recording ended while the flyer was still moving, 0.9599 m short. The later debit also affected the combined case. The check now waits for completion and verifies the separate starting balance for each order.

All attempts are retained, including the failed checks. The isolated copy restored its loader settings and empty Mods folder, owner inventory digests matched and the Flight lock and shared reservation were released after each attempt. The older [09A measurements](../s09a/DESKTOP.md) remain attached to their own builds.

## Ten-minute physical controller check

Use a disposable save with active Wings. Record the device, stack and both option settings. Stop and note the visible prompt if a button also fires a game action.

1. **Two minutes** — In gamepad mode, unlink and select one flyer. Tap D-pad right for the native action. Hold for half a second for Flight. Take off to 0.5 m with up and A / Cross. Check the compact hints, then release everything and look for drift.
2. **Two minutes** — Aim with the left stick in exploration. Pan with the right stick. Expect a fixed world mark, no bright ground line and no walk. Change height and retarget. B / Circle cancels, another closes. Check native selection, abilities, triggers, attacks, interactions and menus after exit.
3. **Two minutes** — Open Flight, press up and confirm together. Expect only the preview. Confirm afresh for a vertical climb without a walk. Try a level flight and then a combined one. Confirm once each and check for a persistent marker, duplicate action or flashing.
4. **Two minutes** — In turn-based combat with the pilot on, check the price, risk, route and budget. Try a refusal and a cheaper order. Check a five-foot step, Stop/Hold and a canceled wait. Watch for an extra roll, unpriced walk or stale mark on a new turn.
5. **Two minutes** — Interrupt a hold with a menu. Release and check game control. Change selection or device with a preview open and check that it stays canceled. Try Y / Triangle landing. Turn destinations off and verify the original height panel and handover.

The original mouse flashing report, real wheel and key delivery, and physical gamepad routing remain owner checks. The [09A keyboard and mouse checklist](../../DESIGN-S09-DESTINATION-CONTROLS.md#ten-minute-owner-playtest) still applies.
