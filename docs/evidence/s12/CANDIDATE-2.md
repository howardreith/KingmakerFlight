# Sprint 12 · candidate 2

**The save, restart and removal loop passed on both stacks.** The human flyer stayed at 2.5 m during a manual save and resumed above the same carpet with a lit Wings slot in a fresh process. After an accepted descent to 0.5 m the character crossed under the chandelier, landed and walked. In another process with Flight absent, the very same starting archive loaded on the supporting floor. The character walked and saved there. Reintroducing Flight left the new position grounded.

[Full measurements and failures](CANDIDATE-2.json) · [Ten-minute practice](PLAYTEST.md) · [Save lifecycle](../../SAVE-LIFECYCLE.md) · [Original candidate and failed attempts](QUALIFICATION.md) · [Sprint 11 limits](../s11/FINAL.md)

This remains a disposable-profile experiment. **Land before saving in a valued campaign.** A declined autosave does not create a recovery point. A successful area change alone provides no assurance that the game saved. Keep a separate good grounded save.

## Evidence boundary

- [Draft #34](https://github.com/howardreith/KingmakerFlight/pull/34) on unchanged [#33](https://github.com/howardreith/KingmakerFlight/pull/33) at `3a71de32ff4e4dff91fcd2749ca1c1663104e0c1`. Pro cleared Sprint 11 candidate 2 within its published limits and reviewed Sprint 12 candidate 1 at `bbd691f8c51b9f2fcfe27ab44b9b53a652a8b13d`. The owner designated Pro for independent review. Candidate 2 awaits that review.
- [Matrix source](https://github.com/howardreith/KingmakerFlight/tree/b4fd50c1656c2d8ef9f57942fd339605d7b5c557) `b4fd50c1656c2d8ef9f57942fd339605d7b5c557`. Product SHA-256 `0039aba002536e466ed8fbe7fe8483a6b40582845218fdc2da5cf6ba94966df6`. Harness `92557ef48bccf477d98b540c2fcaa3eb56df706b2454212cfd68d507bf3a0045`. Manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` at 0.1.3. Windows `scripts/Test.ps1` exit 0, 619 behavior, 7 build and 86 lab checks passed. Gate transcript digest `c1e7890d42ec91d0c90ed094fa40e55f0208ad9afea5099f90fdcdc5d42443de`. The final draft body records the documentation delta, exact-head practice and verified package.
- 30 passing persistence scenarios across 30 game processes, 390 passed checks and 18 verified transfers. Fresh producers used the fast-start DESKTOP master with SHA-256 `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7`. No previous candidate's save supplied evidence. All persistence trials kept the pilot, experimental destinations and source override off. Input regressions set their own controls. Call of the Wild 1.14.4c-2.1 stayed on the modded stack, including the process without Flight.
- The matrix and regression runs on this revision had 47 distinct attempts. There were 43 passes, one failed scenario and three incomplete launches. Every attempt released the reservation and lock, restored the copy and matched the protected inventory. The original 73 attempts remain separate. Candidate 1 had 64 passes, eight failed scenarios and one incomplete launch, including the previously reported TR2 misses.
- Stored measurements include process and run identities, product presence, actual loaded mods, command state, native carrier, support, entity, view, source checks, optional data, hashes, timing and successful and unsuccessful checks. Game assets, logs and save files stay private.

## What changed in the save path

- **F1 · incomplete release.** [Preflight and header capture](../../../src/KingmakerFlight/Native/FlightPersistence.cs) follow the controller's custody of the unit through disable and refused unload. Both reads matter because Kingmaker can suspend the save iterator before preparation. A disabled session with no records saves normally. While a release is pending, an otherwise permitted manual, quick or automatic request stops before slot preparation. Flight raises the game's save error and records a refusal. If the state changes after admission, the saver still checks it at capture. A busy worker keeps the hooks in place.
- **F2 · changed position.** [FlightCapture](../../../src/KingmakerFlight/Core/FlightCapture.cs) records the actual airborne position. Each [archive copy](../../../src/KingmakerFlight/Native/ArchiveSnapshot.cs) must match the captured carrier, vertical position and radial XZ position before numeric edits. The last two comparisons use independent inclusive 5 cm limits. Current Y includes any contact lift. Historical PreviousPosition is allowed to differ. Both native positions in the output use the verified ground point.
- **F3 · supersession.** Each [flight record](../../../src/KingmakerFlight/Core/FlightController.cs) has its own interlocked revision. The controller invalidates captures on observed foreign writes (including identical values), height changes, source loss, release and removal. A replacement flight cannot inherit the old signal. The worker checks the detached signal while projecting each copy and again for the full group before adding resume data. A conflict aborts the entire operation through the game's precommit failure path after the serializer jobs have finished. There is no Unity query in the worker's ownership check.

## Reproduction and fault tests

Before changing the product, a local C# diagnostic compiled the reviewed controller, the production save admission, header, capture, copy and seal methods and the archive projection. The game boundary, support lookup, source, save destination and staged JSON were simulated. These results establish behavior under the supplied conditions, not incidence in play. The corrected diagnostic used the same inputs.

| Injected state | Candidate 1 | Candidate 2 |
|---|---|---|
| Disable at 2.5 m, placement still pending | Carrier 0, world Y 3.9, no recovery | Declined before preparation |
| Disable, height temporarily unreadable | Carrier 2.50000024, world Y 3.9, no recovery | Declined before preparation |
| Disable, placement complete | Grounded at 1.4 m | Grounded at 1.4 m |
| Current Y moves from 3.9 to 9.9 or −2.1 | Wrote 1.4 m plus resume | Both rejected before publication |
| Current X and Z each shift 4 cm | Wrote 1.4 m plus resume | Rejected |
| Current X shifts 6 cm | Rejected | Rejected |
| Same marked bits written by a foreign setter | Sealed stale flight | Rejected |
| Release and immediate takeoff on the same unit | Sealed old capture | Rejected |
| Unchanged current position, previous position at (2, 7, 9) | Grounded native data plus resume | Grounded native data plus resume |

Additional offline probes blocked a pending release arising before preparation, between preparation and header, or after the header. A same-value write after a completed entity copy still blocked the seal. A second matching representation passed, a changed-storey copy failed. A 3 cm contact lift and the 5 cm X boundary passed. The first successful retry enabled an ordinary grounded save. A relinquished foreign carrier of 1.75 m remained at world Y 3.15 with no resume record.

[Permanent tests](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) check both pending conditions, recovered and unaffected inactive sessions, non-finite positions, a mixed party, release and reacquisition, a late callback and another independent operation. The overwrite regression sends the initial commit and rejected replacement to a single disposable memory store, compares its digest, decodes the old slot and proves the next replacement reaches that same destination. [Harness tests](../../../tests/KingmakerFlight.Tests/HarnessLogicTests.cs) reject a missed chandelier, excess lateral travel, missing observations and transient errors. The unreadable carrier, injected positioning errors, same-value race and precommit I/O faults were tested offline. No destructive disk failure was induced.

## Automatic saves and recovery

Kingmaker requested a before-exit autosave during an actual move and again after disabling Flight with the placement call obstructed by the harness. The latter injected the obstruction at the game boundary and left the real release pending. In both cases the engine otherwise permitted a save and entered its own autosave routine. The movement was still active, or placement still pending, when Flight declined the request. No slot preparation or header capture occurred for these requests. The harness observed the product refusal and independently prohibited an unarmed write. The transition completed to Thorn River Camp and the character was grounded.

| Stack | UTC | Request | Enabled | Pending | Carrier m | Y m | Frames | Reload m | Same hash before and after refusal |
|---|---|---|---|---|---|---|---|---|---|
| Flight | 140920Z | moving | True | 0 | 2.50000 | 3.90840 | 107 | 2.5 | `529e05a397f4f205e4bc03cefc1d313eb257d22488ed7870343b852875aebc6e` |
| Flight | 140920Z | pending | False | 1 | 0.00000 | 3.90840 | 98 | 2.5 | `5aac7d8cface6d620b3d51e55b5ea96dd081f279e735c414ce090e1ad4149249` |
| CotW | 141522Z | moving | True | 0 | 2.50000 | 3.90840 | 109 | 2.5 | `51b1b104039dce78d222e541df046cb06752f3c57c31ed48c1ce9127fff9e8c2` |
| CotW | 141522Z | pending | False | 1 | 0.00000 | 3.90840 | 101 | 2.5 | `e160047eca0464d10b23d2046f277a4a4d85673c40efcbe7ed9de6ec644f6448` |

The protected recovery point was the existing **manual B** in each disposable profile. The hash covers B before the refusal and again after arriving in the new area. The reader then reloaded B through Kingmaker and measured 2.5 m. A normal load increments LoadedTimes, so the second pair has a different initial hash. This is not a test of overwriting an old automatic slot. After both refusals the ordinary grounded replacement of B succeeded, reloaded grounded and did not affect airborne A. The three authorized B writes and their hashes are recorded in `cycles`. In separate trials the before-exit autosave **from rest** succeeded and opened back in the original room. The moving manual request still declined before a successful quicksave at rest.

## Cold crossing

The native altitude API had to return acceptance. The reader then waited eight frames, checked the same flight serial, measured support and settled altitude at the original XZ, and only then issued the native walk. In the room it tracked entity, view, carrier, low ray, sphere, body top and continuity through movement and eight settled samples. At least one footprint had to include the Sprint 11 chandelier point (20.5, 13.125). The corridor permits at most 0.5 m lateral offset from the central line. A missing frame or lost contact fails. The unfiltered entity and view peak above the low ray and the sphere-corrected error must independently stay within 5 cm. A correct endpoint cannot compensate for a missed passage. The outside trial checks the accepted climb from 0.5 to 1.5 m without applying an indoor crossing test.

| Stack | Reader | UTC | Load m | Start m | Frames | Under | Peak cm | Contact cm | Offset m | Flew m | Walked m |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Flight | indoor | 140826Z | 2.5 | 0.5 | 70 | 7 | 1.7832 | 0.00010 | 0.1637 | 6.4919 | 1.5639 |
| Flight | party | 142449Z | 2.5 | 0.5 | 67 | 8 | 1.9669 | 0.00003 | 0.4000 | 6.1134 | 1.5560 |
| Flight | quick | 142821Z | 2.5 | 0.5 | 67 | 8 | 2.2003 | 0.00007 | 0.0469 | 6.5387 | 1.5519 |
| Flight | exit | 143013Z | 2.5 | 0.5 | 69 | 6 | 2.2969 | 0.00004 | 0.1635 | 6.4593 | 1.5678 |
| CotW | indoor | 141408Z | 2.5 | 0.5 | 70 | 6 | 2.3860 | 0.00005 | 0.1638 | 6.4862 | 1.5730 |
| CotW | party | 143512Z | 2.5 | 0.5 | 66 | 8 | 1.8152 | 0.00004 | 0.3955 | 6.0662 | 1.5534 |
| CotW | quick | 144005Z | 2.5 | 0.5 | 66 | 8 | 2.0457 | 0.00004 | 0.0195 | 6.4750 | 1.5542 |
| CotW | exit | 144238Z | 2.5 | 0.5 | 71 | 6 | 2.1127 | 0.00003 | 0.1640 | 6.4895 | 1.5943 |

## Native gate inventory

Times below give the UTC suffix of each 2026-12-17 run ID before the scenario name. The dedicated gate used the verified fixture and one new run profile per attempt. For the second stack the gate received `-WithMods CallOfTheWild`. These are native game operations with injected commands. A physical keyboard, mouse flashing, gamepad delivery and the very first rendered pose require owner observation.

| Scenario | Flight | Flight + CotW |
|---|---|---|
| s12-indoor-write | 140658Z 10/10 | 141253Z 10/10 |
| s12-indoor-read | 140752Z 0/0 no result, 140826Z 13/13 | 141408Z 13/13 |
| s12-absent-write | 141111Z 11/11 | 141740Z 11/11 |
| s12-return-read | 141204Z 7/7 | 141853Z 7/7 |
| s12-slots | 140920Z 36/36 | 141522Z 36/36 |
| s12-open-write | 141956Z 11/11 | 143106Z 11/11 |
| s12-open-read | 142110Z 0/0 no result, 142144Z 0/0 no result, 142257Z 12/12 | 143240Z 12/12 |
| s12-party-write | 142353Z 13/13 | 143355Z 13/13 |
| s12-party-read | 142449Z 15/15 | 143512Z 15/15 |
| s12-ground-write | 142544Z 10/10 | 143626Z 10/10 |
| s12-ground-read | 142636Z 7/7 | 143739Z 7/7 |
| s12-quick-write | 142725Z 13/13 | 143849Z 13/13 |
| s12-quick-read | 142821Z 13/13 | 144005Z 13/13 |
| s12-exit-write | 142915Z 11/11 | 144119Z 11/11 |
| s12-exit-read | 143013Z 13/13 | 144238Z 13/13 |
| r01-throne-crossing | 144352Z 19/19 | 145843Z 19/19 |
| r01-floor-guard | 144519Z 21/22 failed | 150030Z 22/22 |
| s10-floor-turn-open | 144736Z 14/14 | 150309Z 14/14 |
| s09-destinations-preview-open | 144929Z 18/18 | 150524Z 18/18 |
| s09-pad-floor-open | 145315Z 20/20 | 150932Z 20/20 |
| s03-hover-unload | 145514Z 6/6 | 151152Z 6/6 |
| s04-gamepad-open | 145609Z 26/26 | 151309Z 26/26 |

### Writer and reader pairs

The indoor writer supplied three independent copies for the cold reader, removal writer and slot stress test. The removal writer supplied the grounded return reader. Only a successful, fully restored producer on the same commit and stack supplied input. The lab independently reopened the archives, checked CRCs and required entries, examined every matching serialized entity's native coordinates and carrier, and resolved each optional source reference to the actual active Red Wings buff on its owner. The transferred bytes matched the producer before loading. Only the game's expected header load-counter increments were allowed afterward.

| Stack | Writer | UTC | Consumer UTC | Bytes | Transfer SHA-256 |
|---|---|---|---|---|---|
| Flight | indoor | 140658Z | 140826Z, 140920Z, 141111Z | 774057 | `b03dd19e9b4f4265528727fb5f8a32ae2872fe2a85b841a6eb418c3f44b6b7fd` |
| Flight | absent | 141111Z | 141204Z | 759505 | `3df239182ad1d1c534cf9fc5706497f93075ee00a1ac98cd4c26761c0b804aa1` |
| Flight | ground | 142544Z | 142636Z | 775679 | `f696302a808d785a9c3cd412d45635c89ceb89d1cdceac0f3a1f1a030f4a586e` |
| Flight | open | 141956Z | 142257Z | 565792 | `71d24b602f870d4df757b83f8f96fc30f6bd1ad41654a85e9f226e6ac201e46f` |
| Flight | party | 142353Z | 142449Z | 796764 | `4f28869c37ab51a0712a809372189e46ea396733df5f20bc1c3cb581c9c43803` |
| Flight | quick | 142725Z | 142821Z | 762337 | `6dae77ffa06d3d41ccdebccaaef393621d66b996f50c957e71d03ba6baf2ffc9` |
| Flight | exit | 142915Z | 143013Z | 758854 | `fec5ea5f71fb86930c7b279acd722f10455af34ba0a6df740942f11b7fad65c3` |
| CotW | indoor | 141253Z | 141408Z, 141522Z, 141740Z | 791857 | `91f86dbe22bf3c93361195fe06298bac0d9765c2d2c5d60ae5f9dc0aefb5a51b` |
| CotW | absent | 141740Z | 141853Z | 781880 | `9d63a5b4371ac616040171ab0469f53ad2202db2c24a70679b34538a3e4cf964` |
| CotW | ground | 143626Z | 143739Z | 785500 | `a34c4c8a71a8c58b6695750c411b5d20996c418921ff953e9519e154f99daaba` |
| CotW | open | 143106Z | 143240Z | 597216 | `76125705ff33b7130b5db1af30c75a7e305b434c2f59c13f040288a8783dbd92` |
| CotW | party | 143355Z | 143512Z | 815089 | `6c625aaa65ef623e95e6bc92b15ea794d700f6109ad45dae911f9640ae92cb07` |
| CotW | quick | 143849Z | 144005Z | 799431 | `f3c675de4e51a8ce1bfe1c443e61251a2043499c3377402fe75c7cc7640659c5` |
| CotW | exit | 144119Z | 144238Z | 783916 | `0258c6f0f7904cbb8a2cd62579d20b664f400d1b3179f1f79f4a5dfddc162c60` |

### Unsuccessful attempts

| Run | Stack | Checks | Finding |
|---|---|---|---|
| 20261217T140752Z-s12-indoor-read | Flight | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T142110Z-s12-open-read | Flight | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T142144Z-s12-open-read | Flight | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T144519Z-r01-floor-guard | Flight | 21/22 | floor: TR2-ordinary peak vertical error 0.00012 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 5.1559 cm short, outside 5 cm. This location remains limited. |

The same TR2 ordinary return finished 3.3453 cm from the target with Call of the Wild. The alternate exit toward X 24 finished 0.0595 cm away on Flight alone and 3.4765 cm away with Call of the Wild. The Tomb sill and the TR2 return toward X 26.5 remain excluded regardless of any individual pass. The carpet, TR2 exit toward X 24 and TR2 return are separate routes. No tolerance or movement rule changed. No result covers an OS failure during native file replacement, all mandatory save modes, new room geometry or campaign-wide safety.
