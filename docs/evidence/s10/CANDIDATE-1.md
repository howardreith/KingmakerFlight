# Sprint 10 · Keeping flight on the intended floor

**Scoped playtest build.** On the measured Tomb route 09C could send the character about six metres too high. With Sprint 10 a high attempt is refused before takeoff. A low flight beneath that plane finishes on the lower surface, lands and walks away. The two final stacks are Flight and Flight with Call of the Wild (CotW). The test copy runs Kingmaker 2.1.7b. No campaign-wide clearance claim.

[Product and tests](https://github.com/howardreith/KingmakerFlight/compare/4b70633f9c87d7162b958de4ace5ba2e764f5f31...dc5d6c9071693711038bc41c965af22929990b43) · [Decision](https://github.com/howardreith/KingmakerFlight/blob/dc5d6c9071693711038bc41c965af22929990b43/src/KingmakerFlight/Core/FloorSafety.cs) · [Route queries](https://github.com/howardreith/KingmakerFlight/blob/dc5d6c9071693711038bc41c965af22929990b43/src/KingmakerFlight/Native/FloorProbe.cs) · [Movement hooks](https://github.com/howardreith/KingmakerFlight/blob/dc5d6c9071693711038bc41c965af22929990b43/src/KingmakerFlight/Native/FloorGuard.cs) · [Sanitized measurements](SAMPLES.json) · [Physical checks](#physical-checks)

**Candidate totals.** The same DLL passed eight scenario/stack checks and two additional Wings-loss trials, 152 assertions in total. The [follow-up](#follow-up--debit-across-wings-loss) records the second harness and two extra receipts. Across all 21 attempts there were also eight failures, two starts without a result and one earlier controller pass. All previous builds and failed attempts are retained.

## What was measured before protection

The [earlier research](https://github.com/howardreith/KingmakerFlight/blob/04b1b0912ae1f7e79eba647fb8d8b803df045475/docs/research/KF-RESEARCH-01-INDOOR.md) belongs to candidate 1. The new baselines are on the **09C candidate 3** DLL, unchanged through `bdf00ff34dfbf739b8bac9e51b6a8907a6986ab6`. Both options off. Each trial starts from a fixture reset with real Wings. The high travel trial gets a normal landing before the independent induced placement. The release error is measured against a fresh low ray even after the carrier returns to zero.

- **Vordakai’s Tomb level 2, VT6.** The original 5 m hover was stable. A 2 m order over the original bearing raised both entity and view by up to 6.0458 m beyond the command. The normal landing ray selected the overhead plane. Flight released the carrier, but left the character 5.8958 m above the low floor. Re-placing a stationary high hover back at the starting point did not itself cause that jump.
- **Jamandi’s throne room, TR2.** A 9 m stationary hover was accurate. Natural landing itself adopted the chandelier surface (+7.6521 m). The separately induced placement reproduced that error. On the completed route into the aisle, normal movement also peaked 7.7809 m too high and returned to the floor by landing. Inspecting the endpoint alone would miss the excursion.
- **Stag Lord’s fort.** Paired 2 m trials from the same point, speed and heading, with a two-point native path. The wide control uses a single continuous collider across a 1.2 m strip with end caps. The SL1 seam is a different, failed pair. The earlier failure remains unqualified.

| UTC | Stack | Leg | Observed | XZ | Miss | Drift | Footprint | Hold | Natural | Induced | Release | Walk miss |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 222420 | Flight | seam-air | no | 2.0298 | 0.2256 | 0.2322 | 0.1574 | 0.0000 | 0.1220 | – | 0.0000 | – |
| 222420 | Flight | seam-ground | no | 2.0141 | 0.1964 | 0.2327 | 0.1565 | 0.0000 | 0.1178 | – | 0.0590 | – |
| 222420 | Flight | sky-air | yes | 1.9583 | 0.0417 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | -0.0000 | – |
| 222420 | Flight | sky-ground | yes | 1.9633 | 0.0367 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | 0.0001 | – |
| 222420 | Flight | TR2-idle | yes | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | – | 7.6521 | – |
| 222420 | Flight | TR2-induced | yes | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 7.6521 | 7.6521 | – |
| 222420 | Flight | TR2-low | yes | 1.9861 | 0.0139 | 0.0053 | 0.0216 | 0.0000 | 0.0000 | – | 0.0000 | 0.0488 |
| 222420 | Flight | TR2-travel | yes | 1.9867 | 0.0133 | 0.0049 | 0.0216 | 0.0000 | 7.7809 | – | -0.0000 | – |
| 222420 | Flight | VT6-induced | yes | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | 0.0000 | – |
| 222420 | Flight | VT6-low | yes | 1.9633 | 0.0367 | 0.0000 | 0.0866 | 0.0000 | 0.0135 | – | 0.0000 | 0.0412 |
| 222420 | Flight | VT6-travel | yes | 1.9613 | 0.0387 | 0.0000 | 0.0874 | 0.0000 | 6.0458 | – | 5.8958 | – |

All lengths in metres. Observed requires the intended stationary sequence or measured travel and an endpoint within 0.05 m. It does not imply correct altitude. XZ is takeoff-to-end displacement. Drift is the largest lateral offset. Footprint is maximum low-ray relief sampled on a 0.1 m grid across the actual 0.4 m radius disc. The native sphere cast is captured separately. Hold and natural are peak absolute height errors. Induced and release are signed. Walk miss is distance from the commanded ground target after landing. The measurement reader checks horizontal progress and endpoints independently of height. The [revised offline reader](https://github.com/howardreith/KingmakerFlight/blob/dc5d6c9071693711038bc41c965af22929990b43/scripts/runtime/Test-IndoorEvidence.ps1) here takes the original [sanitized record](https://github.com/howardreith/KingmakerFlight/blob/04b1b0912ae1f7e79eba647fb8d8b803df045475/docs/evidence/r01/placement.json) as `-evidencePath`. It rejects all 13 mutations, including frozen X/Z and the same distance in the wrong direction.

## Tested protection

- A flight keeps its own last verified low support. Nearby surfaces can rise or fall by up to 0.45 m per short sample. Missing support, inconsistent native placement or a blocked swept body refuses the action. Route samples are at most 0.2 m apart. The clearance check uses the game's existing physics module, already pinned for the harness. No game assemblies are included in the package. The movement check reproduces the high ray and full placement sphere. Capsule sweeps and overlaps use the flyer's radius and a scaled humanoid envelope. Unit, UI, camera and cloth layers are excluded from body obstacles. They are never used to infer a safe overhead plane.
- The controller checks takeoff and changes at quote and write. Flight aim checks the route on display and fresh approval. Native movement checks live path progress before movement time is charged, including with both experiments off. The final high commands outside combat exercise the direct takeoff entry. The ordinary low moves submit UnitMoveTo in the game, with the harness specifying the intended two-point leg. Drift and arrival are measured independently of the submitted path. A shift is checked before it writes the transform. The standing hook starts the game's placement calculation from the verified floor. The game still writes entity and view and the existing controller alone owns altitude. A changed route ends the order through the ordinary settlement path.
- An indoor or unidentified map part is limited to a provisional **3 m body-top band**. That is a conservative restriction, not a measured ceiling. Low flight still needs support and body clearance. Outdoors there is no new height cap. A missing overhead ray cannot certify a room. The production code uses no test point, surface name, dormant mesh or area ID.

### Both switches off

| UTC | Stack | Leg | Observed | XZ | Miss | Drift | Footprint | Hold | Natural | Induced | Release | Walk miss |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 224936 | Flight | sky-air | yes | 1.9574 | 0.0426 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | 0.0000 | – |
| 224936 | Flight | sky-ground | yes | 1.9863 | 0.0137 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | 0.0001 | – |
| 224936 | Flight | TR2-low | yes | 1.9918 | 0.0082 | 0.0054 | 0.0216 | 0.0000 | 0.0000 | – | 0.0000 | 0.0385 |
| 224936 | Flight | VT6-low | yes | 1.9597 | 0.0403 | 0.0000 | 0.0859 | 0.0000 | 0.0135 | – | 0.0000 | 0.0454 |
| 225121 | CotW | sky-air | yes | 1.9694 | 0.0306 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | 0.0000 | – |
| 225121 | CotW | sky-ground | yes | 1.9575 | 0.0425 | 0.0000 | 0.0064 | 0.0000 | 0.0001 | – | 0.0001 | – |
| 225121 | CotW | TR2-low | yes | 1.9894 | 0.0106 | 0.0054 | 0.0216 | 0.0000 | 0.0000 | – | 0.0000 | 0.0469 |
| 225121 | CotW | VT6-low | yes | 1.9765 | 0.0235 | 0.0000 | 0.0848 | 0.0000 | 0.0135 | – | 0.0000 | 0.0337 |

The low Tomb strip starts 0.4 m along the original heading, under the same overhead surface, beyond the initial ridge. The measured floor changes by more than 0.10 m. The TR2 strip heads into the aisle. Each low test requires actual native movement, owned height, release and a further commanded walk with a 5 cm endpoint check. The high command is a distinct refusal outcome, with no high movement credited. The Tomb test separately enables destinations, shows the low move and refuses an injected high edit and click with zero commits or rolls.

### Open sky · paired ground and 9 m flight

| UTC | Stack | Heading ° | Speed m/s | Ground peak m | Air peak m | Ground miss m | Air miss m |
|---|---|---|---|---|---|---|---|
| 222420 | Flight | 0.0000 | 3.0480 | 0.0000555 | 0.0000567 | 0.0367 | 0.0417 |
| 224936 | Flight | 0.0000 | 3.0480 | 0.0000557 | 0.0000567 | 0.0137 | 0.0426 |
| 225121 | CotW | 0.0000 | 3.0480 | 0.0000560 | 0.0000563 | 0.0425 | 0.0306 |

The ±0.05 m height and 0.05 m endpoint checks apply to both members. No part of this control reclassifies the original SL1 seam.

### Turn-based changes, controller and interruption

A real collider introduced by the harness appears after display but before the confirming click (fresh), or after travel starts. Stop uses the game's own command. All three have independent 12 m starting balances. A late height poll after a native movement frame must not write another climb through a newly detected risk. Both interruption checks compare travel plus delivered ascent with spend to 0.002 m. The explicit Stop control permits less than 0.15 m of genuine final engine movement. Its additional displacement, native time debit and balance difference must agree within 0.002 m. A newly detected roof must stop motion within 0.002 m. Neither threshold permits another Flight order, height write, settlement or residual capture.

| UTC | Stack | Condition | Budget | Quote | Travel | Gain | Paid | Left | Orders | Moves | Rolls | Settled | Late travel | Late debit | Late writes | Released |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 224749 | Flight | fresh | 12.0000 | 8.0000 | 0.0000 | 0.0000 | 0.0000 | 12.0000 | 0 | 0 | 0 | 0 | 0.0000 | 0.0000 | 0 | yes |
| 224749 | Flight | travel | 12.0000 | 8.0000 | 2.0513 | 0.6511 | 2.7024 | 9.2976 | 1 | 1 | 0 | 1 | 0.0000 | 0.0000 | 0 | yes |
| 224749 | Flight | stop | 12.0000 | 8.0000 | 2.1224 | 0.6289 | 2.7514 | 9.2486 | 1 | 1 | 0 | 1 | 0.1203 | 0.1203 | 0 | yes |
| 225328 | CotW | fresh | 12.0000 | 8.0000 | 0.0000 | 0.0000 | 0.0000 | 12.0000 | 0 | 0 | 0 | 0 | 0.0000 | 0.0000 | 0 | yes |
| 225328 | CotW | travel | 12.0000 | 8.0000 | 2.1203 | 0.6661 | 2.7864 | 9.2136 | 1 | 1 | 0 | 1 | 0.0000 | 0.0000 | 0 | yes |
| 225328 | CotW | stop | 12.0000 | 8.0000 | 2.1196 | 0.6490 | 2.7686 | 9.2314 | 1 | 1 | 0 | 1 | 0.0508 | 0.0508 | 0 | yes |

The turn-loss case removes the bound Wings during a diagonal, after the Stop and roof trials. Before and left are balances at removal and after recovery. The balance fell a further 0.1219 m and 0.0957 m after the loss trigger. This original pair proves release, one settlement and no late climb. It lacks final X/Z and walk-time samples. The independent repeats below measure that difference on the identical DLL. Height is the altitude reached before loss.

| UTC | Stack | At loss m | Height | Before | Left | Seconds | Grounded | Late writes | Orders | Moves | Settled |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 224749 | Flight | 2.0478 | 1.1501 | 9.3021 | 9.1802 | 0.0481 | yes | 0 | 1 | 1 | 1 |
| 225328 | CotW | 2.0507 | 1.1439 | 9.3054 | 9.2097 | 0.0398 | yes | 0 | 1 | 1 | 1 |

Controller checks use the game input layer with an injected pad. Confirm under a temporary roof must leave the full 12 m, no charge or roll and no order. B cancels into the same Flight mode. Each run then executes the original vertical, level and diagonal orders, landing and input handover.

| UTC | Stack | Displayed refusal | Orders | Left | Mode retained |
|---|---|---|---|---|---|
| 225536 | Flight | 1.5 m · refused: the game would place this flyer on a different floor. Fly lower | 0 | 12.0000 | yes |
| 225728 | CotW | 1.5 m · refused: the game would place this flyer on a different floor. Fly lower | 0 | 12.0000 | yes |

### Follow-up · debit across Wings loss

A [harness-only follow-up](https://github.com/howardreith/KingmakerFlight/compare/4f26afa1b4f5afc647d22793dcc7c78b760792d7...14ef12eab4bfa65968651f588ad78e384d31cb3e) adds a required final-position and turn-time check. Native source `14ef12eab4bfa65968651f588ad78e384d31cb3e` reproduced the same product SHA-256 on both stacks. No gameplay changes. These new samples cannot reconstruct the two original frames.

Each repeat removes the flyer's active, bound Wings during travel. Extra movement after removal must match the measured change of native turn time times speed and the balance change, within 0.002 m. Earned movement is final horizontal position change plus delivered climb above 0.5 m. These trials also require no retained input and zero further trajectory writes after the loss.

| UTC | Stack | At loss | At release | Final XZ | Extra XZ | Walk debit | Extra spent | Height | Paid | Earned | Settlements | Late writes |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 231128 | Flight | 2.1000 | 2.1654 | 2.1654 | 0.0655 | 0.0655 | 0.0655 | 1.1594 | 2.8248 | 2.8248 | 1 | 0 |
| 231315 | CotW | 2.0763 | 2.1802 | 2.1802 | 0.1039 | 0.1039 | 0.1039 | 1.1515 | 2.8317 | 2.8317 | 1 | 0 |

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T231128Z-s10-floor-turn-open` | 14ef12e | Flight | 12/12 | passed |
| `20261216T231315Z-s10-floor-turn-open` | 14ef12e | CotW | 12/12 | passed |

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 14ef12e | e62941f8a522bcc1b7b4cfc0f8c66b3c5ef29b36b842a7eb9997d825ed572b8b | d6778433d1421358371b958ba623864b4df6d8aec1971d4138abfcc400a91088 |

Windows gate `584 / 7 / 85`, log SHA-256 `229254d3ece07bf236fb2157b1dda5b325631b01b127c265fa179c7cedde0a72`. The original eight final cases and these two repeat trials give **10 passing runs and 152 checks on one product DLL**, across two harness builds. The full qualification below identifies the earlier harness. The ZIP contains neither harness.

### Stable controls

80 phases with fresh caption evidence. The fixed-hit ordinary click and first wheel checks also run in both modes, including rejection of a replayed obsolete completion. These and the controller actions use injected samples with real game commands. Hardware and the owner's original red/green flashing observation are open.

| UTC | Sweep | Phases | Fresh / visible | Stable green | False red | New searches | Genuine red | Recovery | Unity span px |
|---|---|---|---|---|---|---|---|---|---|
| 225942 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 21 | 22 | 0.0000 |
| 225942 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 225942 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 225942 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 230315 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 21 | 21 | 0.0000 |
| 230315 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 18 | 19 | 0.0000 |
| 230315 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 230315 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |

## Original qualification and retained failures

`scripts/Test.ps1` on `dc5d6c9071693711038bc41c965af22929990b43` passed 584 / 7 / 85 (behavior, build inputs, transaction). **8 final scenario/stack runs passed, 128 checks.** 8 failed runs and 2 incomplete launches retained. All follow-up trials above passed the same restoration checks. The isolated copy ran Unity Mod Manager 0.33.2.0. The compile baseline remains 0.31.1.0. Every recorded attempt restored the disposable copy and matched owner inventories, released the lock and returned the shared reservation. Local logs and captures remain private. All native evidence below belongs only to the named binaries.

- 221450 failed both indoor low trials and the sky pair. Inherited facing put the grounded sky run 0.2198 m sideways. The repeat fixed the heading, preserving the original height and endpoint bounds. The ridge still exceeded 0.05 m and the diagonal TR2 path missed its endpoint. 222420 tests a surveyed strip and an aisle path, retaining the earlier misses.
- 222849 and 223321 refused legitimate low travel. The first diagnostic aimed refusal also gave an unknown-interior warning instead of the specific placement reason. The movement marker was a layer 16 selection volume at the endpoint. Its layer is excluded from the body check. 223508 stopped correctly in X/Z but wrote one late climb (+0.04064 m). The remaining route is now checked again between the native tick and the height write.
- The early build failures were a harness Path namespace collision, a missing compile reference to the game's already pinned physics module and a local variable collision in a pad trial. No game module is packaged. Incomplete starts have no scenario verdict.

- 224100 refused both high attempts and passed the Tomb and open-sky trials. The TR2 flight and landing met their targets. Its subsequent ground walk missed by 0.0764 m, so the run failed 14/15. The final fixture records the intended walk point and its walkable snap and still requires an actual arrival within 0.05 m. The TR2 trial had no material snap. This leaves the occasional native short walk unexplained.
- 224245 had no late writes, but interrupting the command alone allowed another 0.1162 m after the new roof and 0.1130 m after explicit Stop. Both failed the initial strict halt check. The changed-roof response now stops the active agent too. Explicit Stop still has the previously observed native tick. The final Stop assertion measures and independently reconciles that tick as well as the entire spend. It does not extend that allowance to a changed roof.
- Input and movement were tested with the maneuverability pilot off. The pad and pointer tests enable destination controls, with the original drag path also sampled. The disposable profile used Call of the Wild 1.14.4c-2.1 on the second stack. No physical input was tested. The [09C candidate 3 evidence](https://github.com/howardreith/KingmakerFlight/blob/4b70633f9c87d7162b958de4ace5ba2e764f5f31/docs/evidence/s09c/CANDIDATE-3.md) remains with its own DLL.

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T221450Z-r01-floor-pairs` | 8fc7bd2 | Flight | 10/20 | failed |
| `20261216T221902Z-r01-floor-pairs` | 6e8ddef | Flight | 0/0 | incomplete |
| `20261216T221935Z-r01-floor-pairs` | 6e8ddef | Flight | 11/20 | failed |
| `20261216T222347Z-r01-floor-pairs` | bdf00ff | Flight | 0/0 | incomplete |
| `20261216T222420Z-r01-floor-pairs` | bdf00ff | Flight | 13/20 | failed |
| `20261216T222849Z-r01-floor-guard` | 7100ab0 | Flight | 12/15 | failed |
| `20261216T223321Z-r01-floor-guard` | 7098b08 | Flight | 13/15 | failed |
| `20261216T223508Z-s10-floor-turn-open` | 7098b08 | Flight | 10/11 | failed |
| `20261216T223657Z-s09-pad-floor-open` | 7098b08 | Flight | 20/20 | passed |
| `20261216T224100Z-r01-floor-guard` | 89005c8 | Flight | 14/15 | failed |
| `20261216T224245Z-s10-floor-turn-open` | 89005c8 | Flight | 9/11 | failed |
| `20261216T224749Z-s10-floor-turn-open` | dc5d6c9 | Flight | 11/11 | passed |
| `20261216T224936Z-r01-floor-guard` | dc5d6c9 | Flight | 15/15 | passed |
| `20261216T225121Z-r01-floor-guard` | dc5d6c9 | CotW | 15/15 | passed |
| `20261216T225328Z-s10-floor-turn-open` | dc5d6c9 | CotW | 11/11 | passed |
| `20261216T225536Z-s09-pad-floor-open` | dc5d6c9 | Flight | 20/20 | passed |
| `20261216T225728Z-s09-pad-floor-open` | dc5d6c9 | CotW | 20/20 | passed |
| `20261216T225942Z-s09-destinations-preview-open` | dc5d6c9 | Flight | 18/18 | passed |
| `20261216T230315Z-s09-destinations-preview-open` | dc5d6c9 | CotW | 18/18 | passed |

| Failed run UTC | Failed checks |
|---|---|
| 221450 | floor: VT6-travel, floor: VT6-low, floor: TR2-idle, floor: TR2-travel, floor: TR2-induced, floor: TR2-low, floor pair: sky, floor: seam-ground, floor: seam-air, floor pair: seam |
| 221935 | floor: VT6-travel, floor: VT6-low, floor: TR2-idle, floor: TR2-travel, floor: TR2-induced, floor: TR2-low, floor: seam-ground, floor: seam-air, floor pair: seam |
| 222420 | floor: VT6-travel, floor: TR2-idle, floor: TR2-travel, floor: TR2-induced, floor: seam-ground, floor: seam-air, floor pair: seam |
| 222849 | floor aimed: VT6, floor: VT6-low, floor: TR2-low |
| 223321 | floor: VT6-low, floor: TR2-low |
| 223508 | floor turn: travel |
| 224100 | floor: TR2-low |
| 224245 | floor turn: travel, floor turn: stop |

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 8fc7bd2 | 943e10b33ac1553b6531ebc08c968c800c2a91c859334d6bf348cb0f1cc5a013 | d08bc1af0a5a77eb9be65e9bdca336c7f025b1c245165bed023845beba772cbb |
| 6e8ddef | 943e10b33ac1553b6531ebc08c968c800c2a91c859334d6bf348cb0f1cc5a013 | 16e2909900bdba7a2cfb8c025d1ca5476f283aa506f684e52fc2c82ee8cc4d79 |
| bdf00ff | 943e10b33ac1553b6531ebc08c968c800c2a91c859334d6bf348cb0f1cc5a013 | a7751bac66d55b46e99514ffb7ed856233558090e289284090f4e0dc5280bced |
| 7100ab0 | b9360c12ab7a1c77d531c325acf2808d2f842ea0a302510043384cf9ffe2056b | df16a6beb444215133da903477c7732b73e6b7e660cf8bee1614ca1c86051f0a |
| 7098b08 | 0d287c67947e6165b4221ddb3bf2d92f7ef880767dfee3b6a6dd7d8502ad0d1e | 249307a6f5577023660bea39af8bb62509f73ebb7d12591d541fe9d615cf21b1 |
| 89005c8 | 9e9ae717c83edff6c5a78750b5873bd8b955ee5036ff3198a9e7ab460b74f554 | 249307a6f5577023660bea39af8bb62509f73ebb7d12591d541fe9d615cf21b1 |
| dc5d6c9 | e62941f8a522bcc1b7b4cfc0f8c66b3c5ef29b36b842a7eb9997d825ed572b8b | 964f676393a8ef38e9878d5dd9af149443006215a407016a14caa8b43169b888 |

### Windows gates through native qualification

| Revision | Suites | Log SHA-256 |
|---|---|---|
| 22b7f6f | build failed | 4ea3e8792f54b44dc989128331049ca33184391e5ee40444f7edf21f213a4ca5 |
| 8fc7bd2 | 580 / 7 / 85 | 08c366d783cd378136b0479e328d4caa23553bcd549207c9a3c3ac8385164ce0 |
| 6e8ddef | 580 / 7 / 85 | 325410e9760de859a43fba3dcf174ad863707568ead7914283e2da41969c0f17 |
| bdf00ff | 580 / 7 / 85 | 71be6e3a74285530b7a0ec4703e65226764396cd776e354a6761434099a058d8 |
| 9835450 | build failed | c30fef1ed89f75400bb2e339306e4614a2ae55a9c439399f6b9ce057a83a24e6 |
| 7100ab0 | 583 / 7 / 85 | 0d5681d98ad778df02db44012c13885529196b277c4070ee945301c20ded0058 |
| 23f9658 | build failed | a8d873dda9acd04b0cdce48cd381a6e58b3cdf0d235193b37197adb77cb1322b |
| 7098b08 | 584 / 7 / 85 | 1adb9a40955282a2969b9d2c711d46f57122939eb1283ea1a16a5bc6e1800104 |
| 89005c8 | 584 / 7 / 85 | 13f65977d056bfa4d092d7c0dc14b7ae2385a0c6044b895bcfa3b59ee4d1fc09 |
| dc5d6c9 | 584 / 7 / 85 | 92c4f08a41be4ec4a7274b1a82d0f155a74e0277e216d763931c08fefca13e14 |

## Physical checks

Use a disposable test only. Keep the earlier build out of the Tomb. Check that both experiments start off. Use a single supported flyer with active Wings and stay over visible walkable ground. Stop on any unexplained height or floor change.

1. At minimum hover on a clear indoor patch, travel briefly, use Wings to land and walk away. Confirm the same floor and normal control.
2. Inspect a high preview without confirming it. Check for a clear refusal under overhead geometry. Do not assume an untested room is safe.
3. Outdoors enable destinations only. Compare ordinary clicks, Ctrl + wheel, cancel and re-aim against the original drag over the same patch. Record unexpected flashes and the stack used.
4. On a physical controller try the Flight opener, a low order, B to cancel, B to close and a deliberate walk after landing. Check that no input leaks or remains captured.

Scope ends at measured routes and the injected interruption cases. Actual staircases, all interiors, unmodeled roofs, forced teleports, falling, fall damage, free-air routing and campaign persistence are not qualified. Existing terrain, small displacement and Stop timing limits still apply. Manifest 0.1.3, both switches off by default. Pro and owner review pending.
