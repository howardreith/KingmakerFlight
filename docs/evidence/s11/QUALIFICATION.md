# Sprint 11C · The gallery and the low crossing

**Playtest the palace carpet and the Stag Lord watchtower.** Both worked on Flight alone and with Call of the Wild. The stone arch in Vordakai's Tomb remains partially qualified. None of these areas gives permission to cross a closed door or to leave the native ground route.

[Ten-minute practice](PLAYTEST.md) · [Room inventory and authoring](AIRSPACE.md) · [Before and after, performance and other rooms](RUNTIME.md) · [Measurements and receipt digests](QUALIFICATION.json) · [Controls](../../CONTROLS.md)

The following observations used the same product DLL throughout. Distances are metres. Flight and CotW respectively mean the standalone mod and the mod with Call of the Wild 1.14.4c-2.1. Each scenario used an isolated startup, a disposable fast-start fixture and a humanoid with active Wings. The harness arranged positions and suppressed interfering enemies for the crossing. After setup it used product input samples, commands and the game's own movement. These are controlled lab routes. No claim about progression, physical input or cold loading a saved flyer.

## New access

[The matched trial](RUNTIME.md) kept both options off. Corrected Sprint 10 refused 2.5 on the central gallery carpet and allowed 0.5. Sprint 11 selected Gallery, accepted 2.5, travelled and landed on both stacks. The west doors stayed shut. The atrium outer ring has a separate small grant and a retained 0.050894 endpoint miss on Flight alone. The original reverse walk also missed on both stacks. The doors did not admit a same-route open control. The two sites in practice use separate loads.

The additional trial below used destinations on, pilot off, the same 8 m gallery strip, PageUp and Enter after minimum hover, then a fresh click. The forward walk is a different ground command to a point 1.5 m beyond the flight target. The earlier reverse misses remain failures.

| Stack | Flown | Arrival miss | Peak error | Landed miss | Walked | Walk miss |
|---|---:|---:|---:|---:|---:|---:|
| Flight | 8.2469 | 0.0097 | 0.0000005 | 0.0097 | 1.4714 | 0.0224 |
| CotW | 8.2470 | 0.0085 | 0.0000005 | 0.0085 | 1.4945 | 0.0035 |

## Two continuous crossings

Both sides admitted 2.5. With the flyer already that high we aimed at the far side, waited for red and clicked. No travel, new order or roll. The messages named the archway or watchtower and advised descending. At each end two PageDown inputs and Enter set 0.5. A new green click crossed, then two PageUp inputs and Enter climbed in place. Without a teleport or reset, the same flyer repeated the sequence in reverse, landed and walked away. Seven confirmed orders including the initial climb. These are exploration orders with no movement charge. Midpoint margin below zero means the 2.5 m proposal exceeded the cap after accounting for body, lift and safety allowance.

| Site | Stack | Way | Midpoint margin | Low travel | Endpoint miss | Ray error | Contact error | Height |
|---|---|---|---:|---:|---:|---:|---:|---|
| Watchtower | Flight | out | -0.6174 | 6.1035 | 0.0277 | 0.00824 | 0.0078930 | pass |
| Watchtower | Flight | back | -0.6174 | 6.2896 | 0.0271 | 0.00851 | 0.0031752 | pass |
| Stone arch | Flight | out | -0.3197 | 5.5589 | 0.0317 | 0.09117 | 0.0000028 | fail |
| Stone arch | Flight | back | -0.3197 | 5.5704 | 0.0438 | 0.08935 | 0.0000023 | fail |
| Watchtower | CotW | out | -0.6174 | 6.0972 | 0.0345 | 0.00836 | 0.0078930 | pass |
| Watchtower | CotW | back | -0.6174 | 6.2561 | 0.0419 | 0.00851 | 0.0031750 | pass |
| Stone arch | CotW | out | -0.3197 | 5.5919 | 0.0019 | 0.09429 | 0.0000016 | fail |
| Stone arch | CotW | back | -0.3197 | 5.5927 | 0.0340 | 0.09782 | 0.0000013 | fail |

The watchtower is a real outdoor overhang. All four passes cleared the 0.05 height and endpoint checks. The arch is on level one. All four crossings reached the intended side but exceeded the height limit over the raised sill. The independent check against a sphere contact tracked the lift within 0.000003. The strict low-ray measurement still fails. An early harness stopped after the first miss because height was part of arrival. Separating the verdicts preserved the failing height test and allowed the reverse trial. No live placement or measurement tolerance changed.

## Both switches off

| Stack | Route | Height | Travel | Endpoint miss | Peak error | Landing error | Walk miss |
|---|---|---:|---:|---:|---:|---:|---:|
| Flight | VT6-low | 0.5 | 1.9702 | 0.0298 | 0.013535 | 0.000000 | 0.0497 |
| Flight | TR2-low | 0.5 | 1.9787 | 0.0213 | 0.000001 | 0.000000 | 0.0603 |
| Flight | TR2-ordinary | 0.5 | 1.9845 | 0.0155 | 0.000001 | 0.000000 | 0.0626 |
| Flight | sky-air | 9.0 | 1.9837 | 0.0163 | 0.000057 | 0.000000 | — |
| CotW | VT6-low | 0.5 | 1.9730 | 0.0270 | 0.013535 | 0.000000 | 0.0347 |
| CotW | TR2-low | 0.5 | 1.9660 | 0.0340 | 0.000001 | 0.000000 | 0.0777 |
| CotW | TR2-ordinary | 0.5 | 1.9874 | 0.0126 | 0.000001 | 0.000000 | 0.0793 |
| CotW | sky-air | 9.0 | 1.9690 | 0.0310 | 0.000057 | 0.000000 | — |

VT6 is a separate hazard on level two. Its high order and the 5.5 aimed click were blocked. The low strip uses the original 0.4 offset. TR2 refused 9 above the chandelier hazard. All low flights reached their ends, landed naturally and released. **TR2 ground returns failed** after both kinds of flight on both stacks. Even the unflown ground control missed by 0.0824 on Flight and 0.0473 on CotW. Only the second met the 0.05 criterion. The 9 m outdoor control used a matched ground path away from the unqualified SL1 seam.

With a controlled barrier in the path, an ordinary airborne game move produced a clearance message, zero travel and no lingering order. After removal the same move reached the target, then landing and a walk succeeded. A separate replacement-view trial completed one pending release and allowed unloading and walking on each stack. The different-storey replacement and foreign writer cases are [offline tests](../s10/CANDIDATE-2.md). The replacement trial used the same living unit and floor. For actual room limits see [tavern, cave, indoor fort and closed door](RUNTIME.md). The stacked same-column, second body size, edge and narrow strip cases use [the core rules](../../../tests/KingmakerFlight.Tests/AirspaceTests.cs) offline.

## Turn-based interruptions

The displayed diagonal cost 8 from a 12 budget. Fresh means a live obstruction after preview but before departure. Travel means a barrier introduced during the flight. The last two rows per stack use Stop or actual loss of Wings. Travel includes any observed final walk tick. The independent check compares the debit against the delivered rise and travel. No late height writes.

| Stack | Trigger | Travel | Rise | Paid | Left | Orders | Settlements | Late writes |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Flight | fresh | 0.0000 | 0.0000 | 0.0000 | 12.0000 | 0 | 0 | 0 |
| Flight | travel | 2.0961 | 0.6632 | 2.7593 | 9.2407 | 1 | 1 | 0 |
| Flight | stop | 2.1686 | 0.6609 | 2.8295 | 9.1705 | 1 | 1 | 0 |
| Flight | loss | 2.1574 | 0.6510 | 2.8083 | 9.1917 | 1 | 1 | 0 |
| CotW | fresh | 0.0000 | 0.0000 | 0.0000 | 12.0000 | 0 | 0 | 0 |
| CotW | travel | 2.0133 | 0.6484 | 2.6617 | 9.3383 | 1 | 1 | 0 |
| CotW | stop | 2.1955 | 0.6605 | 2.8560 | 9.1440 | 1 | 1 | 0 |
| CotW | loss | 2.1843 | 0.6586 | 2.8429 | 9.1571 | 1 | 1 | 0 |

The rejected landing left 12 intact at 4.5 m, with the same height, support and carrier. A fresh legal landing left 7.5 on each stack. See the JSON for trigger timing, extra walk ticks and release state.

## Input, recovery and price

The mouse/keyboard turn trial used destinations with the pilot on. PageUp over the toolbar followed by Enter raised the flyer a metre, cost two and rolled once. A height-adjusted click used one combined order. Pressing PageUp on the ground only took off. The checks also exercised a changed approval, interruption and handover. The harness primed native cursor prediction for the step and invoked the game's movement and attack handlers. The pilot scenarios used controlled dice. Roll counts measure calls into the check. The straight route uses the native walk debit. Each test gets its own budget.

| Stack | Action | Start | Quote | Paid | Left | Orders | Walks | Glide settlements |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| Flight | level | 12.000 | 4.0000 | 4.0366 | 7.9634 | 1 | 1 | — |
| Flight | vertical | 12.000 | 2.0000 | 2.0000 | 10.0000 | 1 | 0 | — |
| Flight | combined | 12.000 | 7.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 |
| CotW | level | 12.000 | 4.0000 | 4.0705 | 7.9295 | 1 | 1 | — |
| CotW | vertical | 12.000 | 2.0000 | 2.0000 | 10.0000 | 1 | 0 | — |
| CotW | combined | 12.000 | 7.0000 | 7.0000 | 5.0000 | 1 | 1 | 1 |

The controller trial with the pilot off offered a red refusal under an introduced obstruction, retained all 12 with no order, allowed cancellation within Flight, and then accepted valid orders. A separate stationary landing from 2.5 m left 3.5 of 6. With the pilot on, a vertical climb required a Fly check. The glide settlement counter applies to a combined order. A level-only move uses the native walker and a vertical-only move needs no walker.

| Stack | Pilot | Pad order | Start | Quote | Paid | Left | Rolls | Glide settlements |
|---|---|---|---:|---:|---:|---:|---:|---:|
| Flight | off | VerticalOnly | 12.000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 |
| Flight | off | MoveOnly | 12.000 | 5.1485 | 5.2168 | 6.7832 | 0 | 0 |
| Flight | off | Diagonal | 12.000 | 5.3787 | 5.3787 | 6.6213 | 0 | 1 |
| CotW | off | VerticalOnly | 12.000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 |
| CotW | off | MoveOnly | 12.000 | 5.1665 | 5.2015 | 6.7985 | 0 | 0 |
| CotW | off | Diagonal | 12.000 | 5.7002 | 5.7002 | 6.2998 | 0 | 1 |
| Flight | on | VerticalOnly | 12.000 | 2.0000 | 2.0000 | 10.0000 | 1 | 0 |
| Flight | on | MoveOnly | 12.000 | 5.0303 | 5.0081 | 6.9919 | 0 | 0 |
| Flight | on | Diagonal | 12.000 | 5.7207 | 5.7207 | 6.2793 | 0 | 1 |
| CotW | on | VerticalOnly | 12.000 | 2.0000 | 2.0000 | 10.0000 | 1 | 0 |
| CotW | on | MoveOnly | 12.000 | 5.4562 | 5.4835 | 6.5165 | 0 | 0 |
| CotW | on | Diagonal | 12.000 | 5.4370 | 5.4370 | 6.5630 | 0 | 1 |

The separate pilot bend began with a known incoming heading. The pilot charged one 5 ft (1.524 m) fee. Walk variance is the measured debit less that fee and the planned horizontal price. Existing input regressions use their own command and debit tolerances. The room and passage trials kept their 0.05 checks.

| Stack | Turn | DC | Budget | Path | Quote | Fee | Walk variance | Left | Preview rolls | Final rolls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight | 92.90° | 15.0 | 12.0000 | 3.1759 | 4.6999 | 1.5240 | 0.0167 | 7.2834 | 0 | 1 |
| CotW | 92.88° | 15.0 | 12.0000 | 3.1887 | 4.7127 | 1.5240 | -0.0123 | 7.2996 | 0 | 1 |

The following held the proposed point stable during each height sweep, then included a genuine refusal and recovery. Drag used legacy controls and wheel used destinations. Both ran with the pilot off. The scenarios also exercised an ordinary click and the first detent after arrival. Counts record observations in the test window. See the JSON for changes, clicks and balances. **The owner's physical Ctrl + wheel flashing report is open.** These are injected input samples. They cannot establish hardware delivery or real pointer stability.

| Stack | Mode | Valid frames | False red | Genuine red | Recovery | Orders | Rolls |
|---|---|---:|---:|---:|---:|---:|---:|
| Flight | drag-open | 168 | 0 | 21 | 21 | 0 | 0 |
| Flight | wheel-open | 168 | 0 | 19 | 19 | 0 | 0 |
| Flight | drag-turn | 168 | 0 | 22 | 22 | 0 | 0 |
| Flight | wheel-turn | 168 | 0 | 19 | 19 | 0 | 0 |
| CotW | drag-open | 168 | 0 | 22 | 22 | 0 | 0 |
| CotW | wheel-open | 168 | 0 | 19 | 19 | 0 | 0 |
| CotW | drag-turn | 168 | 0 | 22 | 22 | 0 | 0 |
| CotW | wheel-turn | 168 | 0 | 19 | 19 | 0 | 0 |

The timed practice scenario received no physical acceptance input. It performed a source check on entry to each location. Its timer and safe exit passed on the standalone setup. A load-time exception in Kingmaker's `BugReportCanvas.OnEnable` appeared in that log. There was no associated failed practice check.

## Build provenance

Same DLL SHA-256 `d08fb8306a0e2408e1999b24a2a6c7a33bebd649764b8b2de647138df7b97652`. Manifest 0.1.3 SHA-256 `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7`. Both experimental settings default off. The refusal text is part of the shared runtime change in 11B. This draft adds the scenario harness, evidence and guide. The published draft and package identify the exact documentation commit. No product change since the [runtime measurements](RUNTIME.md).

Each of these committed Windows builds passed 595 behavior tests, 7 build input checks and 85 transaction tests. The earlier crossing harness collected the gallery, arch and tower samples. The final harness adds timed practice and runs the controls and interruption regressions. Native fixture SHA-256 `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7`. CotW assembly SHA-256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`.

| Source | Harness SHA-256 | Windows gate log SHA-256 |
|---|---|---|
| [`b8a552a`](https://github.com/howardreith/KingmakerFlight/commit/b8a552af1b57b6612a1663dd33fb3cf67c931df6) | `88eb2bfc44e97377ddf1da3860492ed6f9d817f61bcd50766f35053a786647ff` | `c22c878030ee97aa82a361ca72bf5f210df7ed76b1e26551398516bd0bccb21f` |
| [`c8b2e50`](https://github.com/howardreith/KingmakerFlight/commit/c8b2e50c5817263a8e20968992705f3e33018431) | `f1833a9163b230313df7a84248fdf89d202a211e4b6c36fac31835a75716c768` | `2caf9b7bc9662403dac7d0f977b119d63a2aea75311f2d6dff5143b76f5ad7d9` |
| [`953a4bd`](https://github.com/howardreith/KingmakerFlight/commit/953a4bdac1796c776072639e7fb18156a8a784fd) | `81c655cffad41cea5a3dfcef27b54d7133dbcd4f27a6b872edbba277a4a66cf0` | `3b6d8f010d246ae6575b9439a847b9fc7ab3d54cbeeeb6fd2708636f0f23ac11` |
| [`8f46102`](https://github.com/howardreith/KingmakerFlight/commit/8f461022266ee6cea5b055ef038906df977119c4) | `efb70f69b830b8724c2c06999eafa8ec482bc0debdf532d26eaf6722e4f45e47` | `de97a429d171e673b8cd755e17cb6fd7ffad2e48e7cef33547267ddc9c9fba0b` |

## All attempts on this draft

26 attempts, 16 passed, 5 failed, 5 without result. Incomplete launches had Steam initialization errors and no scenario result. Each isolated attempt, including the failures, restored the copy and parameters, matched the owner digest and released the Flight lock and shared reservation. Per-check data omits raw logs, paths, full frame streams and private files. Earlier attempts are in [Sprint 10](../s10/CANDIDATE-2.md), [11A](AIRSPACE.md) and [11B](RUNTIME.md). Pro review pending. No physical, release or campaign qualification.

| Run | Stack | Source | Checks | Verdict |
|---|---|---|---:|---|
| 20261217T015053Z-r01-gallery-input | Flight | c8b2e50 | 11/11 | passed  |
| 20261217T015204Z-r01-crossing | Flight | c8b2e50 | 0/0 | incomplete  |
| 20261217T015237Z-r01-crossing | Flight | c8b2e50 | 9/11 | failed passage: out arrival, passage: out height |
| 20261217T015348Z-r01-watchtower | Flight | c8b2e50 | 0/0 | incomplete  |
| 20261217T015421Z-r01-watchtower | Flight | c8b2e50 | 0/0 | incomplete  |
| 20261217T015723Z-r01-watchtower | Flight | 953a4bd | 19/19 | passed  |
| 20261217T015848Z-r01-crossing | Flight | 953a4bd | 17/19 | failed passage: out height, passage: back height |
| 20261217T020011Z-r01-gallery-input | Flight | 953a4bd | 11/11 | passed  |
| 20261217T020124Z-r01-watchtower | CotW | 953a4bd | 19/19 | passed  |
| 20261217T020311Z-r01-crossing | CotW | 953a4bd | 17/19 | failed passage: out height, passage: back height |
| 20261217T020454Z-r01-gallery-input | CotW | 953a4bd | 11/11 | passed  |
| 20261217T021004Z-r01-floor-guard | Flight | 8f46102 | 17/20 | failed floor: TR2-ground, floor: TR2-low, floor: TR2-ordinary |
| 20261217T021205Z-r01-floor-guard | CotW | 8f46102 | 18/20 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T021429Z-r01-world-practice | Flight | 8f46102 | 0/0 | incomplete  |
| 20261217T021502Z-r01-world-practice | Flight | 8f46102 | 9/9 | passed  |
| 20261217T022320Z-s10-floor-turn-open | Flight | 8f46102 | 13/13 | passed  |
| 20261217T022507Z-s10-floor-turn-open | CotW | 8f46102 | 13/13 | passed  |
| 20261217T022717Z-s09-pad-floor-open | Flight | 8f46102 | 0/0 | incomplete  |
| 20261217T022750Z-s09-pad-floor-open | Flight | 8f46102 | 20/20 | passed  |
| 20261217T022942Z-s09-pad-floor-open | CotW | 8f46102 | 20/20 | passed  |
| 20261217T023155Z-s09-destinations-preview-open | Flight | 8f46102 | 18/18 | passed  |
| 20261217T023528Z-s09-destinations-preview-open | CotW | 8f46102 | 18/18 | passed  |
| 20261217T023919Z-s09-destinations-pilot-open | Flight | 8f46102 | 21/21 | passed  |
| 20261217T024157Z-s09-destinations-pilot-open | CotW | 8f46102 | 21/21 | passed  |
| 20261217T024456Z-s09-pad-pilot-open | Flight | 8f46102 | 21/21 | passed  |
| 20261217T024653Z-s09-pad-pilot-open | CotW | 8f46102 | 21/21 | passed  |
