# Supporting floors · Sprint 10 candidate 2

[Source and regressions](https://github.com/howardreith/KingmakerFlight/compare/243fa90a809582bc2b605b605e954d8f9b798006...9265cedbf3de4dcb2d048c71ece7c5f9b8b4d2f9) · [All attempts with sanitized observations](CANDIDATE-2.json) · [Candidate 1](CANDIDATE-1.md)

[Draft #30](https://github.com/howardreith/KingmakerFlight/pull/30) now targets main `e510e5aabf12e87f4b6c9b4be1fef13314236ee5`. Its merge base is `4b70633f9c87d7162b958de4ace5ba2e764f5f31` with the identical tree. No gameplay changes from merging #23–28. #29 remains separate. The unguarded merged product is hazardous under the Tomb plane. This candidate keeps the 3 m top-of-body provisional rule in unverified interiors.

## Scope

- **Replacement view.** The contact belongs to a specific view and loaded area state. A different view must have a low contact corroborated by grounded feet, normal and a nearby walkable node before the host can finish placement. The same view keeps the low reference independently of high placement casts. Missing support defers placement. No timeout converts a failed restore into success.
- **Voluntary landing.** Preview and execution check the recorded body's floor and the descent before attaching the charge. A blocked or missing descent leaves the flight and budget intact. The rim test permits the support contact at the bottom of the sweep. This does not waive an obstruction above it. Emergency releases use the existing cleanup path. The landing does not demand permission to climb.
- **Corners.** The pre-tick guard asks the approved trajectory for height on the active piece. It shares projected forward progress and bounded corner catch-up with actual observations, without mutating them. A hold or newer instruction keeps the written altitude, and a resumed climb uses the rebased slope. Shift and height-write checks remain in place.

## Offline evidence

An added regression against the original `e62941f8` DLL failed with 3.75 s left out of 6 s at 2 m/s after the fake body reported missing support (584/585). The new tests use the real controls and controller. Missing support and a slab both leave all six seconds, then a safe retry uses 2.25 s once. The 0 → 2 m replacement, stacked floor, scene switch and foreign writer are simulated. They keep ownership while placement is absent across 120 ticks. The 2 + 6 m flight forecasts 1 m at the first corner from 0.5 to 2.5 m. The 3.6 and 2.7 m lintels are offline clearance checks with a 1.8 m body.

Windows gate for `9265cedbf3de4dcb2d048c71ece7c5f9b8b4d2f9` passed 587 / 7 / 85 (behavior, build inputs, transaction). Gate log SHA-256 65c691971167d050edb64f9f7f694d51c2c7ad6660fcff41dd77d37a3102bd7e.

## Native evidence

The eight rows selected for the comparison include 6 complete native passes. The other rows failed at least one check. See the full ledger below for every attempt, including intermediate harness builds. The payment, input and interruption tests used 4048fe411a5b7b27b9b77f0a9597df96f4eae040 (harness SHA-256 43457d379e4413490a9a21748942b0b8308d3810557beb42e8a505d14fdb17a6). The follow-up harness reports the original ground walk and repeats it using the game's own path. Kingmaker 2.1.7b, isolated fast-start fixture, Flight or Flight with Call of the Wild 1.14.4c-2.1. Real Wings binding checked. Heights and costs below in metres. Interactions include injected samples, game commands, controlled obstacles and an induced view lifecycle. No hardware or cold-load acceptance.

| Stack | Leg | Height | Travel | Miss | Peak error | Release error | Walk miss |
|---|---|---:|---:|---:|---:|---:|---:|
| Flight | VT6-low | 0.5 | 1.9704 | 0.0296 | 0.01354 | 0.00000 | 0.0494 |
| Flight | TR2-low | 0.5 | 1.9941 | 0.0059 | 0.00000 | 0.00000 | 0.0623 |
| Flight | TR2-ordinary | 0.5 | 1.9938 | 0.0062 | 0.00000 | 0.00000 | 0.0578 |
| Flight | sky-air | 9.0 | 1.9590 | 0.0410 | 0.00006 | 0.00000 | – |
| CotW | VT6-low | 0.5 | 1.9745 | 0.0255 | 0.01354 | 0.00000 | 0.0287 |
| CotW | TR2-low | 0.5 | 1.9985 | 0.0015 | 0.00000 | 0.00000 | 0.0408 |
| CotW | TR2-ordinary | 0.5 | 1.9864 | 0.0136 | 0.00000 | 0.00000 | 0.0822 |
| CotW | sky-air | 9.0 | 1.9511 | 0.0489 | 0.00006 | 0.00000 | – |

The Tomb low strip still starts 0.4 m along the original bearing. The high Tomb and chandelier attempts were refused. Both stacks also matched grounded and 9 m travel on the wide outdoor control. The separate SL1 seam remains unqualified. A deliberate slab between the floor and 4.5 m hover was measured using a low ray below the obstruction. The same turn retained the entire reserve, then paid once after the slab was removed.

| Stack | Initial floor Y | Low ray Y | Entity Y | View Y | Budget | After refusal | After retry | Rolls |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight | 0.8526 | 0.8526 | 5.3526 | 5.3526 | 12.0000 | 12.0000 | 7.5000 | 0 |
| CotW | 0.8526 | 0.8526 | 5.3526 | 5.3526 | 12.0000 | 12.0000 | 7.5000 | 0 |

With both options off, the game found its own path toward a controlled low beam. Flight displayed the refusal, ended the command and held position. This was exploration, so no tactical debit is inferred. The separate turn trials check paid travel, Stop and Wings loss. The same living entity was temporarily detached from its view. The first unload was refused, the game created a real replacement on the same strip, the host finished placement, and a subsequent unload succeeded.

- Flight · “Flight Tester: there is not enough clearance for the flyer.” Blocked displacement 0.0000 m. Clear retry travelled 1.9620 m, missed by 0.0380 m. After landing, walk error 0.0464 m.
- Flight by 20261217T005029Z · new view, 1 release, unload confirmed, ground walk ended 0.0373 m from target.
- CotW · “Flight Tester: there is not enough clearance for the flyer.” Blocked displacement 0.0000 m. Clear retry travelled 1.9763 m, missed by 0.0237 m. After landing, walk error 0.0194 m.
- CotW by 20261217T005230Z · new view, 1 release, unload confirmed, ground walk ended 0.0280 m from target.
- Flight · introduced obstacle during a climb. Travel 2.0655 + ascent 0.6627 m, charged 2.7282 m. 1 order, 1 settlement, late writes 0, late travel 0.0000 m.
- Flight · Wings removed. 0.0742 m final native travel, 0.0742 m time debit, 2.8560 m total for 2.8560 m earned. Settlements 1, writes after loss 0.
- CotW · introduced obstacle during a climb. Travel 2.0978 + ascent 0.6586 m, charged 2.7565 m. 1 order, 1 settlement, late writes 0, late travel 0.0000 m.
- CotW · Wings removed. 0.1087 m final native travel, 0.1087 m time debit, 2.7932 m total for 2.7932 m earned. Settlements 1, writes after loss 0.

## Attempts retained

The first build's fixed ground gap blocked landing on the Tomb ridge before the next trial. The first slab assertion also sampled the new obstacle as the floor despite the correct budget. The corrected probes measure the low contact and the rim separately. All thresholds remain at 0.05 m for height and endpoint. Counts include setup, source and teardown-related observations. A failed row stays failed even when another run passed.

The final room guard failed on both stacks. Its only failed checks were the one-metre ground walks in the throne room. On Flight the before-flight native walk was 7.87 cm short, then the supplied and game-selected paths after landing missed by 6.23 cm and 5.78 cm. With CotW those numbers were 5.75, 4.08 and 8.22 cm. The commands finished, the actor was released, and the entity and model agreed. This reproduces short stopping without an earlier flight in that area. It does not establish a cause or certify the endpoint. No ground movement or acceptance threshold changed. The earlier CotW run at ecefa72 missed the outdoor 3D landing threshold (4.87 cm planar error and 1.22 cm vertical difference, about 5.02 cm combined). That row stays failed. No performance or hardware conclusion follows from the repetitions. The exact final harness also passed all 13 turn checks on each stack. All qualifying payment and input receipts after the first correction use the same DLL.

The room scenario is partially qualified. The following measurements include failed scenarios. The ground control starts on the same strip before any flight in this area. Ordinary uses a native path, low uses the supplied ground segment. The endpoint threshold stays at 0.05 m.

| Run | Stack | Walk | Grounded | Finished | Ground miss (m) | Entire check |
|---|---|---|---|---|---:|---|
| 20261217T001930Z | Flight | TR2-low | – | – | 0.06241 | fail |
| 20261217T002309Z | Flight | TR2-low | – | – | 0.06182 | fail |
| 20261217T002502Z | CotW | TR2-low | – | – | 0.05598 | fail |
| 20261217T004249Z | Flight | TR2-low | True | True | 0.06629 | fail |
| 20261217T004249Z | Flight | TR2-ordinary | True | True | 0.07375 | fail |
| 20261217T004448Z | CotW | TR2-low | True | True | 0.03978 | pass |
| 20261217T004448Z | CotW | TR2-ordinary | True | True | 0.03829 | pass |
| 20261217T005029Z | Flight | TR2-ground | True | True | 0.07873 | fail |
| 20261217T005029Z | Flight | TR2-low | True | True | 0.06228 | fail |
| 20261217T005029Z | Flight | TR2-ordinary | True | True | 0.05778 | fail |
| 20261217T005230Z | CotW | TR2-ground | True | True | 0.05746 | fail |
| 20261217T005230Z | CotW | TR2-low | True | True | 0.04077 | pass |
| 20261217T005230Z | CotW | TR2-ordinary | True | True | 0.08220 | fail |


| Run (UTC) | Stack | Source | Checks | Verdict or failed checks |
|---|---|---|---:|---|
| 20261217T001035Z-r01-floor-guard | Flight | a80b43d | 7/8 | failed floor: VT6-low |
| 20261217T001142Z-s10-floor-turn-open | Flight | a80b43d | 12/13 | failed floor turn: obstructed landing |
| 20261217T001329Z-r01-floor-guard | CotW | a80b43d | 7/8 | failed floor: VT6-low |
| 20261217T001455Z-s10-floor-turn-open | CotW | a80b43d | 12/13 | failed floor turn: obstructed landing |
| 20261217T001930Z-r01-floor-guard | Flight | 4048fe4 | 17/18 | failed floor: TR2-low |
| 20261217T002121Z-s10-floor-turn-open | Flight | 4048fe4 | 13/13 | passed  |
| 20261217T002309Z-r01-floor-guard | Flight | 4048fe4 | 17/18 | failed floor: TR2-low |
| 20261217T002502Z-r01-floor-guard | CotW | 4048fe4 | 17/18 | failed floor: TR2-low |
| 20261217T002718Z-s10-floor-turn-open | CotW | 4048fe4 | 13/13 | passed  |
| 20261217T002927Z-s09-pad-floor-open | Flight | 4048fe4 | 20/20 | passed  |
| 20261217T003119Z-s09-pad-floor-open | CotW | 4048fe4 | 20/20 | passed  |
| 20261217T003332Z-s09-destinations-preview-open | Flight | 4048fe4 | 18/18 | passed  |
| 20261217T003706Z-s09-destinations-preview-open | CotW | 4048fe4 | 18/18 | passed  |
| 20261217T004249Z-r01-floor-guard | Flight | ecefa72 | 17/19 | failed floor: TR2-low, floor: TR2-ordinary |
| 20261217T004448Z-r01-floor-guard | CotW | ecefa72 | 18/19 | failed floor: native unforced move |
| 20261217T005029Z-r01-floor-guard | Flight | 9265ced | 17/20 | failed floor: TR2-ground, floor: TR2-low, floor: TR2-ordinary |
| 20261217T005230Z-r01-floor-guard | CotW | 9265ced | 18/20 | failed floor: TR2-ground, floor: TR2-ordinary |
| 20261217T005451Z-s10-floor-turn-open | Flight | 9265ced | 13/13 | passed  |
| 20261217T005639Z-s10-floor-turn-open | CotW | 9265ced | 13/13 | passed  |

Original raw captures and restoration receipts stay local. All attempts verified restoration and release. Settings remain off by default, version 0.1.3. Pro review pending. The [physical checklist](CANDIDATE-1.md#physical-checks) remains open, including the original mouse flashing report.

| Input | SHA-256 |
|---|---|
| Product | 9f45202683b84f05f75f64010087f5427e01e949859c5e72bfb6cdf776182390 |
| Manifest | e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7 |
| Harness | f153c585949a9502b880242b8a17a48f91611f052f86ef6b017b1f085e8a0e6c |
| Call of the Wild | 4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915 |
