# Sprint 12 · candidate 4

**A full unload can no longer remove a save's final check.** Pro's F5 found that a save started with everyone on the ground never marked itself as in progress. A full unload during its serialization could then remove the copy and seal hooks after a late takeoff, so nothing remained to reject the write. Candidate 4 holds those hooks for every headed save, including an empty roster, until its seal or the end of its worker. The loader's unload is refused while any save is being written, before any flight is released or the host is torn down. Removal refuses again as a backstop. Unload succeeds normally once the save has ended.

[Measurements and failures](CANDIDATE-4.json) · [Candidate 3 and the full matrix](CANDIDATE-3.md) · [Ten-minute practice](PLAYTEST.md) · [Save lifecycle](../../SAVE-LIFECYCLE.md)

This remains a disposable-profile experiment. **Land before saving in a valued campaign.** Keep a separate good grounded save.

## Evidence boundary

- [Draft #35](https://github.com/howardreith/KingmakerFlight/pull/35) is stacked on [#34](https://github.com/howardreith/KingmakerFlight/pull/34) at `dd216001ac1b40136d98bd2fb758bb2080263204` and runs under the agent-review workflow, with Claude developing and Codex reviewing. Pro reviewed candidate 3, cleared F1–F4 and raised F5.
- Source [`b92b32a669e31b7a6a3ad73fa530715820cdcab8`](https://github.com/howardreith/KingmakerFlight/tree/b92b32a669e31b7a6a3ad73fa530715820cdcab8). Product SHA-256 `ab913ebb5778a61134960b50a8d90c44f9983abe1e571430efb050562560d3c3`. Harness `c47f63cb37fc9e68fa56ea7b01013b21f07d220006dd152dda6187cf66eafa00`. Manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` at 0.1.3, unchanged. Windows `scripts/Test.ps1` exit 0, 623 behavior, 7 build and 86 lab checks passed. Both experimental options stay off by default.
- **Focused requalification, not a new full matrix.** On this build, with fresh writers on both stacks, every save trial and the hover-unload path passed: 32 persistence scenarios in 32 processes, 430 passed checks and 18 verified transfers. The movement and gamepad regressions were not rerun. Their candidate 3 results on `2cc8bc5` stand, and candidate 4 does not change movement or input code.
- Codex's first review (R2-F1) found that the seal callback itself was not held, so the product changed again. The earlier build `c0ec108` passed the same focused set on both stacks. Those records stay in the JSON and are superseded by the runs below.
- On this build there were 36 attempts, 34 passes, 0 failed scenarios and 2 incomplete launches. Every attempt released the reservation and lock, restored the copy and matched the protected inventory.

## What changed

- **Held for every header.** [`WriteOperations.Header`](../../../src/KingmakerFlight/Core/WriteOperations.cs) marks the operation in progress as soon as the header is captured, before the roster is read. Removal's decision is the Core `MayRemoveHooks`: no owned flight and no headed write. [`FlightPersistence`](../../../src/KingmakerFlight/Native/FlightPersistence.cs) uses both. A grounded save still keeps the game's own reference resolver and gains no archive member. Cleanup still happens at the seal, on a rejection, or when the worker ends.
- **Refused before teardown.** [`Main.OnUnload`](../../../src/KingmakerFlight/Main.cs) refuses while a save is being written, before releasing flights or destroying the host. The refusal is logged as `Unload refused: a save is being written. Try again when it has finished.` Flight stays fully active until the retry. An ordinary disable is unchanged.
- **The seal itself holds off unload (Codex R2-F1).** `WriteOperations.Consume` still hands the payload over exactly once, but the write stays in progress until the seal callback has returned or thrown. A seal refusal is posted inside that callback to a Core `PendingNotice`. The main thread takes it once, on the next host tick or in `Main.OnUnload` before any teardown, so an unload cannot discard it.
- **Message.** A refused save logs its specific reason and shows *"Flight couldn't complete this save. Stop, land on clear ground and save again."* It no longer claims a rollback before one has been verified.

## Reproduction and regression

Pro's offline package was not available on this machine. A temporary test against `dd21600` mirrored the published removal decision and header order with the real controller and operation table. A grounded header, late takeoff and full unload removed the hooks both before the copy and before the seal, and no seal ran. The staged character kept carrier 2.50000024 at Y 3.9. With a flyer already up at the header, removal was refused and the seal rejected the write. Both match Pro's table.

[`FullUnloadWaitsForEveryHeadedWrite`](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) drives the production `Header` and `MayRemoveHooks` with the real controller, `SaveCustody.Seal` and the unload order. It covers a late takeoff with unload before the copy, unload after a copy has already rejected but before the seal, the grounded no-op, a flyer already at the header, an ordinary disable, an aborted worker, an unrelated operation ending and a successful unload retry. Every late write is rejected and the seal always runs. The refused unload leaves the flyer's save intact. A mutation that stops `Header` from holding the write fails the test.

[`TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce`](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) queries the production removal decision from inside the consuming callback, for both a publishing and a throwing seal. It checks that a repeated callback cannot consume again and that the refusal posted inside the callback is taken exactly once when the unload comes before the next host tick. It ends with a successful unload retry. A mutation that drops the hold before the callback fails it.

## Native unload during a write

The late probe now also calls the loader's registered unload callback on the main thread, inside the hook directly after Flight's header capture and the late takeoff. Later serialization frames were not separately targeted. Those intervals are covered deterministically offline.

| Stack | UTC | Sequence | Owned at header | After takeoff | Unload during write | Write | Save folder after |
|---|---|---|---|---|---|---|---|
| Flight | 211728Z | two-late | 1 | 2 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| Flight | 211728Z | late-first | 0 | 1 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| CotW | 213446Z | two-late | 1 | 2 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |
| CotW | 213446Z | late-first | 0 | 1 | refused, Flight active | refused | Manual_1_FLIGHT_FIXTURE.zks |

After the next save, both characters landed and the same callback unloaded Flight:

| Stack | UTC | Unload result | Active after | Owned | Pending | Carriers after |
|---|---|---|---|---|---|---|
| Flight | 211728Z | True | False | 0 | 0 | 0, 0 |
| CotW | 213446Z | True | False | 0 | 0 | 0, 0 |

Both native rows of the two-flyer save, read from the retained archive:

| Stack | UTC | Unit | Live carrier | Live Y | Support | Saved carrier | Saved Y | Saved previous Y |
|---|---|---|---|---|---|---|---|---|
| Flight | 211728Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| Flight | 211728Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |
| CotW | 213446Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| CotW | 213446Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |

**Scope of the slot claims.** Each refused native write was a new manual slot. Kingmaker removed the partial file and the loaded input fixture kept its hash. That shows nothing was published. It does not exercise replacing an existing slot. Rejected replacement of the same slot, with the prior slot's digest and resume rows kept, is proved offline only. Candidate 3's JSON now carries the companion's native row for its two late-probe archives as well. These were exported from the same retained archives, with no new measurement.

## Handoff artifacts

The private package `KingmakerFlight-0.1.3-S12-candidate-4.zip` (not committed) has SHA-256 `9c17189d39b691529c31e0ca8c49464bfdf25c5e2440d8597a0442e7a0e354a3` and 187845 bytes. It was verified 2026-12-17T21:56:20Z from the gated build of `b92b32a669e31b7a6a3ad73fa530715820cdcab8`.

| Member | Bytes | SHA-256 | Matches |
|---|---|---|---|
| KingmakerFlight/KingmakerFlight.dll | 440832 | `ab913ebb5778a61134960b50a8d90c44f9983abe1e571430efb050562560d3c3` | gated product DLL |
| KingmakerFlight/Info.json | 307 | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` | repository manifest (0.1.3) |

Draft #34's description was updated so that it leads with this status. The readback at 2026-12-17T21:56:35Z shows the draft still open at head `dd21600`, with a body SHA-256 of `913f6b8f912e0ab24c16226f51db4564300d5fb79dca10df87ab310d70b4a1a2`. It begins:

> ## Current status · Sprint 12 candidate 4 is in stacked draft #35
>
> - **This draft, head `dd21600`, is candidate 3.** It fixes Pro's F4: a flight begun after the save header now invalidates the save. [Report](https://github.com/howardreith/KingmakerFlight/blob/dd216001ac1b40136d98bd2fb758bb2080263204/docs/evidence/s12/CANDIDATE-3.md) · [review comment with hashes and final-head receipts](https://github.com/howardreith/KingmakerFlight/pull/34#issuecomment-7817849619). Pro cleared F1–F4 on candidate 3.

## Native gate inventory

Times are the UTC suffix of each 2026-12-17 run ID. Each attempt used the verified fixture and its own new run profile. The second stack used `-WithMods CallOfTheWild` 1.14.4c-2.1.

| Scenario | Flight | Flight + CotW |
|---|---|---|
| s12-late-write | 211728Z 20/20 | 213446Z 20/20 |
| s12-indoor-write | 211828Z 10/10 | 213606Z 10/10 |
| s12-indoor-read | 211920Z 13/13 | 213716Z 13/13 |
| s12-absent-write | 212011Z 11/11 | 213826Z 11/11 |
| s12-return-read | 212101Z 7/7 | 213936Z 7/7 |
| s12-slots | 212149Z 36/36 | 214042Z 36/36 |
| s12-open-write | 212333Z 11/11 | 214252Z 11/11 |
| s12-open-read | 212442Z 12/12 | 214420Z 12/12 |
| s12-party-write | 212530Z 13/13 | 214528Z 13/13 |
| s12-party-read | 212623Z 15/15 | 214642Z 15/15 |
| s12-ground-write | 212714Z 10/10 | 214753Z 10/10 |
| s12-ground-read | 212803Z 7/7 | 214902Z 7/7 |
| s12-quick-write | 212849Z 13/13 | 215008Z 13/13 |
| s12-quick-read | 212942Z 0/0 no result, 213031Z 13/13 | 215121Z 13/13 |
| s12-exit-write | 213121Z 11/11 | 215232Z 11/11 |
| s12-exit-read | 213214Z 0/0 no result, 213303Z 13/13 | 215348Z 13/13 |
| s03-hover-unload | 213353Z 6/6 | 215458Z 6/6 |

### Writer and reader pairs

| Stack | Writer | UTC | Consumers | Transfer SHA-256 |
|---|---|---|---|---|
| Flight | indoor | 211828Z | 211920Z, 212011Z, 212149Z | `f5e8afc95b3e14d38a79322eed831073c828fc2591c740e0810a0c619c5a6e23` |
| Flight | absent | 212011Z | 212101Z | `a3a6dba55bef49ab6e3c5a812499ea101014300c8c756e78e965987bf149c88d` |
| Flight | open | 212333Z | 212442Z | `fbc3cdb69bd1dbbcfb3dbd1499d3671c13b4cbcfd5d07cf2886358377d7b4128` |
| Flight | party | 212530Z | 212623Z | `c6d29ebbf684cac2edae1716542e7e1385ba30b002a09373b02fd48c1cc65e4a` |
| Flight | ground | 212714Z | 212803Z | `83d00cc6b815ef07b9b53da79973206c7ad13935ddd2d9d6f86d218e5889d17b` |
| Flight | quick | 212849Z | 213031Z | `9f79b351759998ccb2e15f0ffc1be0eb73b78377c2c0beac7b6a73010fb6b42d` |
| Flight | exit | 213121Z | 213303Z | `d311aafe15cec028bb02a63ef49b55c50c0a81fb73989c0a274bae7fc75b78fd` |
| CotW | indoor | 213606Z | 213716Z, 213826Z, 214042Z | `2ea21e49774868315af99575e9f1c417e58e6a990acffcc288964b01b0206ae3` |
| CotW | absent | 213826Z | 213936Z | `4da194711eca7dac41e9837cfc7e2b6b287e228eee1b2068902a99683d31a14f` |
| CotW | open | 214252Z | 214420Z | `97fe9fcb72119faacb4791b4c42899ee757f9723347998339c4597dfba2dcdf3` |
| CotW | party | 214528Z | 214642Z | `2746986c7c8fbe0fa1dee3ffdac776cdd984099f62017314de5277a66b85f2f4` |
| CotW | ground | 214753Z | 214902Z | `83592705dde3204efa6533c48ff6f2d314176e527901ddec7f47d76dce406005` |
| CotW | quick | 215008Z | 215121Z | `7647cc84132e18a92d7c85b9e8947790b3faeb6ce2724a851b7e40b00122688f` |
| CotW | exit | 215232Z | 215348Z | `d2a20f2932890e4e0fd06021c2c254493ac4816781e607be6db5f391bf04633f` |

### Cold crossing

8 reader passages, peak raw error 2.4647 cm against 5 cm.

| Stack | Reader | UTC | Frames | Under | Peak cm | Offset m |
|---|---|---|---|---|---|---|
| Flight | indoor | 211920Z | 70 | 7 | 2.1923 | 0.1629 |
| Flight | party | 212623Z | 69 | 10 | 1.3992 | 0.3971 |
| Flight | quick | 213031Z | 70 | 10 | 1.8988 | 0.0190 |
| Flight | exit | 213303Z | 73 | 8 | 2.3309 | 0.1658 |
| CotW | indoor | 213716Z | 73 | 7 | 2.4292 | 0.1644 |
| CotW | party | 214642Z | 68 | 10 | 1.5875 | 0.3982 |
| CotW | quick | 215121Z | 68 | 10 | 2.4647 | 0.0204 |
| CotW | exit | 215348Z | 74 | 9 | 2.3937 | 0.1629 |

### Unsuccessful attempts

| Run | Stack | Source | Checks | Finding |
|---|---|---|---|---|
| 20261217T195007Z-s12-late-write | Flight | c0ec108 | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T212942Z-s12-quick-read | Flight | b92b32a | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T213214Z-s12-exit-read | Flight | b92b32a | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |

## Limits

These results come from disposable profiles and injected commands. The native unload ran at the main-thread point directly after the header. Other serialization intervals are deterministic offline coverage. A save whose routine dies between header and worker keeps unload refused until the game releases that saver. No result covers an OS failure during native file replacement, untested rooms or campaign-wide safety. The Tomb sill and the TR2 grounded return toward X 26.5 remain excluded. Physical controls, restart visuals and the original mouse flashing still need the owner.
