# Sprint 12 · candidate 4

**A full unload can no longer remove a save's final check.** Pro's F5 found that a save started with everyone on the ground never marked itself as in progress. A full unload during its serialization could then remove the copy and seal hooks after a late takeoff, so nothing remained to reject the write. Candidate 4 holds those hooks for every headed save, including an empty roster, until its seal or the end of its worker. The loader's unload is refused while any save is being written, before any flight is released or the host is torn down. Removal refuses again as a backstop. Unload succeeds normally once the save has ended.

[Measurements and failures](CANDIDATE-4.json) · [Candidate 3 and the full matrix](CANDIDATE-3.md) · [Ten-minute practice](PLAYTEST.md) · [Save lifecycle](../../SAVE-LIFECYCLE.md)

This remains a disposable-profile experiment. **Land before saving in a valued campaign.** Keep a separate good grounded save.

## Evidence boundary

- [Draft #35](https://github.com/howardreith/KingmakerFlight/pull/35) is stacked on [#34](https://github.com/howardreith/KingmakerFlight/pull/34) at `dd216001ac1b40136d98bd2fb758bb2080263204` and runs under the agent-review workflow, with Claude developing and Codex reviewing. Pro reviewed candidate 3, cleared F1–F4 and raised F5.
- Source [`c0ec108f55c88b4c714c94f6c9d627eae9b6188b`](https://github.com/howardreith/KingmakerFlight/tree/c0ec108f55c88b4c714c94f6c9d627eae9b6188b). Product SHA-256 `ae46149a52ea44f52277a97d0a988708eea460a89be1fe87c4546577fe769aae`. Harness `c47f63cb37fc9e68fa56ea7b01013b21f07d220006dd152dda6187cf66eafa00`. Manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` at 0.1.3, unchanged. Windows `scripts/Test.ps1` exit 0, 622 behavior, 7 build and 86 lab checks passed. Both experimental options stay off by default.
- **Focused requalification, not a new full matrix.** On this build, with fresh writers on both stacks, every save trial and the hover-unload path passed: 32 persistence scenarios in 32 processes, 430 passed checks and 18 verified transfers. The movement and gamepad regressions were not rerun. Their candidate 3 results on `2cc8bc5` stand, and candidate 4 does not change movement or input code.
- On this build there were 35 attempts, 34 passes, 0 failed scenarios and 1 incomplete launch. Every attempt released the reservation and lock, restored the copy and matched the protected inventory.

## What changed

- **Held for every header.** [`WriteOperations.Header`](../../../src/KingmakerFlight/Core/WriteOperations.cs) marks the operation in progress as soon as the header is captured, before the roster is read. Removal's decision is the Core `MayRemoveHooks`: no owned flight and no headed write. [`FlightPersistence`](../../../src/KingmakerFlight/Native/FlightPersistence.cs) uses both. A grounded save still keeps the game's own reference resolver and gains no archive member. Cleanup still happens at the seal, on a rejection, or when the worker ends.
- **Refused before teardown.** [`Main.OnUnload`](../../../src/KingmakerFlight/Main.cs) refuses while a save is being written, before releasing flights or destroying the host. The refusal is logged as `Unload refused: a save is being written. Try again when it has finished.` Flight stays fully active until the retry. An ordinary disable is unchanged.
- **Message.** A refused save logs its specific reason and shows *"Flight couldn't complete this save. Stop, land on clear ground and save again."* It no longer claims a rollback before one has been verified.

## Reproduction and regression

Pro's offline package was not available on this machine. A temporary test against `dd21600` mirrored the published removal decision and header order with the real controller and operation table. A grounded header, late takeoff and full unload removed the hooks both before the copy and before the seal, and no seal ran. The staged character kept carrier 2.50000024 at Y 3.9. With a flyer already up at the header, removal was refused and the seal rejected the write. Both match Pro's table.

[`FullUnloadWaitsForEveryHeadedWrite`](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) drives the production `Header` and `MayRemoveHooks` with the real controller, `SaveCustody.Seal` and the unload order. It covers a late takeoff with unload before the copy, unload after a copy has already rejected but before the seal, the grounded no-op, a flyer already at the header, an ordinary disable, an aborted worker, an unrelated operation ending and a successful unload retry. Every late write is rejected and the seal always runs. The refused unload leaves the flyer's save intact. A mutation that stops `Header` from holding the write fails the test.

## Native unload during a write

The late probe now also calls the loader's registered unload callback on the main thread, inside the hook directly after Flight's header capture and the late takeoff. Later serialization frames were not separately targeted. Those intervals are covered deterministically offline.

| Stack | UTC | Sequence | Owned at header | After takeoff | Unload during write | Write | Save folder after |
|---|---|---|---|---|---|---|---|
| Flight | 195107Z | two-late | 1 | 2 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| Flight | 195107Z | late-first | 0 | 1 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| CotW | 200754Z | two-late | 1 | 2 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| CotW | 200754Z | late-first | 0 | 1 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |

After the next save, both characters landed and the same callback unloaded Flight:

| Stack | UTC | Unload result | Active after | Owned | Pending | Carriers after |
|---|---|---|---|---|---|---|
| Flight | 195107Z | True | False | 0 | 0 | 0, 0 |
| CotW | 200754Z | True | False | 0 | 0 | 0, 0 |

Both native rows of the two-flyer save, read from the retained archive:

| Stack | UTC | Unit | Live carrier | Live Y | Support | Saved carrier | Saved Y | Saved previous Y |
|---|---|---|---|---|---|---|---|---|
| Flight | 195107Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| Flight | 195107Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |
| CotW | 200754Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| CotW | 200754Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |

**Scope of the slot claims.** Each refused native write was a new manual slot. Kingmaker removed the partial file and the loaded input fixture kept its hash. That shows nothing was published. It does not exercise replacing an existing slot. Rejected replacement of the same slot, with the prior slot's digest and resume rows kept, is proved offline only. Candidate 3's JSON now carries the companion's native row for its two late-probe archives as well. These were exported from the same retained archives, with no new measurement.

## Native gate inventory

Times are the UTC suffix of each 2026-12-17 run ID. Each attempt used the verified fixture and its own new run profile. The second stack used `-WithMods CallOfTheWild` 1.14.4c-2.1.

| Scenario | Flight | Flight + CotW |
|---|---|---|
| s12-late-write | 195007Z 0/0 no result, 195107Z 20/20 | 200754Z 20/20 |
| s12-indoor-write | 195321Z 10/10 | 200913Z 10/10 |
| s12-indoor-read | 195411Z 13/13 | 201024Z 13/13 |
| s12-absent-write | 195502Z 11/11 | 201134Z 11/11 |
| s12-return-read | 195551Z 7/7 | 201244Z 7/7 |
| s12-slots | 195637Z 36/36 | 201350Z 36/36 |
| s12-open-write | 195820Z 11/11 | 201559Z 11/11 |
| s12-open-read | 195928Z 12/12 | 201728Z 12/12 |
| s12-party-write | 200016Z 13/13 | 201836Z 13/13 |
| s12-party-read | 200109Z 15/15 | 201950Z 15/15 |
| s12-ground-write | 200200Z 10/10 | 202101Z 10/10 |
| s12-ground-read | 200248Z 7/7 | 202210Z 7/7 |
| s12-quick-write | 200334Z 13/13 | 202316Z 13/13 |
| s12-quick-read | 200427Z 13/13 | 202429Z 13/13 |
| s12-exit-write | 200516Z 11/11 | 202539Z 11/11 |
| s12-exit-read | 200610Z 13/13 | 202653Z 13/13 |
| s03-hover-unload | 200700Z 6/6 | 202804Z 6/6 |

### Writer and reader pairs

| Stack | Writer | UTC | Consumers | Transfer SHA-256 |
|---|---|---|---|---|
| Flight | indoor | 195321Z | 195411Z, 195502Z, 195637Z | `5c387a65ae603e0ab47827a92bad9ba52533790a4c7e4fb55d4bff9d7f8cc733` |
| Flight | absent | 195502Z | 195551Z | `b93d0525f7dc1f0a4dc64016ae4930bcfa0ae6d2e2f96c6598e6c575ceddea5b` |
| Flight | open | 195820Z | 195928Z | `46f47b847427adbb9e9ccf02ddfbffabb5fd6371949fb1e34d9d15511d62d965` |
| Flight | party | 200016Z | 200109Z | `ddcdb615fcc1f0ea194e6602b898a119baf9aff7ffe70c9dd45df169c6fa8201` |
| Flight | ground | 200200Z | 200248Z | `2aa1360b35944e0d279a890ea0c2de77c78b98b5d75c5d5704cf6238022e8e04` |
| Flight | quick | 200334Z | 200427Z | `d891ee863cd6a1e4b493d221ff2f46968393238f6bd5d43ff3f5553b2d80f1fc` |
| Flight | exit | 200516Z | 200610Z | `df63a884dba5ea3e6e9d2b68e8ec04ee219e1ab345c55e1e5b5aaace270f125c` |
| CotW | indoor | 200913Z | 201024Z, 201134Z, 201350Z | `993ad20e1dcab66da9654980308cccb65e65ca8f565175a7b20e20c6f6fed502` |
| CotW | absent | 201134Z | 201244Z | `79be441d695b286fbf5a9ca0b92f25bec51c15fdad79df889e12853c1dc10d6d` |
| CotW | open | 201559Z | 201728Z | `7c47645f1f3d8ffbe691af669ab7f18eb80a5d6e98571d704b17c7b5910b1b50` |
| CotW | party | 201836Z | 201950Z | `586fce2b1d1a813d9ad16e5813a9d473b43aa6c7f14dfefa6dc809a0dd81c487` |
| CotW | ground | 202101Z | 202210Z | `4be1753e537020abeaf10b3477ea40cefa97f35f8ff2e9f9380858aac8899b6e` |
| CotW | quick | 202316Z | 202429Z | `119f154525dbe6e2f4f8d265ce91d0dab7280f2abf96346a5dbd93c03847f1fe` |
| CotW | exit | 202539Z | 202653Z | `1f66baada62d36f5972ef5a701e72d94020a38c2c4a156610275805534e2af90` |

### Cold crossing

8 reader passages, peak raw error 2.3281 cm against 5 cm.

| Stack | Reader | UTC | Frames | Under | Peak cm | Offset m |
|---|---|---|---|---|---|---|
| Flight | indoor | 195411Z | 73 | 7 | 2.2757 | 0.1646 |
| Flight | party | 200109Z | 69 | 10 | 1.9969 | 0.3955 |
| Flight | quick | 200427Z | 70 | 10 | 2.1555 | 0.0440 |
| Flight | exit | 200610Z | 73 | 7 | 2.3067 | 0.1658 |
| CotW | indoor | 201024Z | 73 | 7 | 2.2924 | 0.1636 |
| CotW | party | 201950Z | 69 | 11 | 0.9499 | 0.3987 |
| CotW | quick | 202429Z | 70 | 9 | 1.9378 | 0.0186 |
| CotW | exit | 202653Z | 73 | 8 | 2.3281 | 0.1644 |

### Unsuccessful attempts

| Run | Stack | Source | Checks | Finding |
|---|---|---|---|---|
| 20261217T195007Z-s12-late-write | Flight | c0ec108 | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |

## Limits

These results come from disposable profiles and injected commands. The native unload ran at the main-thread point directly after the header. Other serialization intervals are deterministic offline coverage. A save whose routine dies between header and worker keeps unload refused until the game releases that saver. No result covers an OS failure during native file replacement, untested rooms or campaign-wide safety. The Tomb sill and the TR2 grounded return toward X 26.5 remain excluded. Physical controls, restart visuals and the original mouse flashing still need the owner.
