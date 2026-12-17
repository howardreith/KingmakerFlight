# Sprint 12 · candidate 3

**A flight that begins after the save header can no longer reach the slot.** Pro's F4 found that a character taking off after Flight captured the save header was written at airborne height into the ordinary party data with no resume record. Candidate 3 opens custody at the header for every save, including one where nobody flies. Any takeoff from then until the seal, on any controller, invalidates that save before its first carrier write. The write fails through the game's existing precommit rollback, the previous slot remains, the takeoff stands and nothing is held afterwards.

[Full measurements and failures](CANDIDATE-3.json) · [Ten-minute practice](PLAYTEST.md) · [Save lifecycle](../../SAVE-LIFECYCLE.md) · [Candidate 2](CANDIDATE-2.md) · [Original qualification](QUALIFICATION.md)

This remains a disposable-profile experiment. **Land before saving in a valued campaign.** Keep a separate good grounded save.

## Evidence boundary

- [Draft #34](https://github.com/howardreith/KingmakerFlight/pull/34) on unchanged [#33](https://github.com/howardreith/KingmakerFlight/pull/33) at `3a71de32ff4e4dff91fcd2749ca1c1663104e0c1`. Pro reviewed candidate 2 at `253840dd7870263090d9b49afd6978f50e43429f`, cleared F1–F3 and raised F4. Sprint 11 keeps its earlier clearance and limits.
- [Matrix source](https://github.com/howardreith/KingmakerFlight/tree/2cc8bc5be7a20d64bda26268000d4bda489d6530) `2cc8bc5be7a20d64bda26268000d4bda489d6530`. Product SHA-256 `f3867d97c91f0e652aa25a2a9ff8f0c8f0a9a1910ed115723187d0af1ab805eb`. Harness `0e7ef80470dc39d6f46592fe67edd7ca7258a4188d32df4e1cafd0f1145b3711`. Manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` at 0.1.3, unchanged. Windows `scripts/Test.ps1` exit 0, 621 behavior, 7 build and 86 lab checks passed. Both experimental options stay off by default.
- 32 passing persistence scenarios in 32 game processes on this build, 424 passed checks and 18 verified transfers. Fresh producers used the fast-start DESKTOP master `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7`. No earlier candidate's save supplied evidence.
- On this build: 47 attempts, 45 passes, 1 failed scenario and 1 incomplete launch. Every attempt released the reservation and lock, restored the copy and matched the protected inventory. Two earlier probe attempts on intermediate commits are listed below. Candidate 2's 53 attempts remain in [its report](CANDIDATE-2.md).

## What changed

- **Custody.** [SaveCustody](../../../src/KingmakerFlight/Core/FlightCapture.cs) holds one interlocked acquisition signal for the whole process. [The controller's takeoff](../../../src/KingmakerFlight/Core/FlightController.cs) advances it after every refusal check and before the new record or any carrier write. A refused takeoff, such as one over another mod's height, changes nothing. The signal is process-wide, so a controller replaced by disable and re-enable during the save is covered too.
- **Every save.** [Header capture](../../../src/KingmakerFlight/Native/FlightPersistence.cs) opens custody for the operation before reading the roster, even when nobody flies. A grounded save stays native. It keeps the game's reference resolver and adds no archive member, and unload still proceeds while it serializes.
- **Copy and seal.** [Each copy and the seal](../../../src/KingmakerFlight/Native/ArchiveSnapshot.cs) require the operation to be current. The seal is the shared production decision for the whole group. It checks custody, encodes and decodes the record, then checks custody again after every native buffer is frozen. A takeoff after that point found serialization already complete.
- **Report.** A save worker cannot log or show UI. Flight records the refusal and reports it on the next frame: *Flight stopped that save because a flight changed while it was written. The previous save is kept.*
- **Unchanged.** Ownership is never inferred from height. Other writers' heights stay untouched. F1–F3 guards, version 0.1.3 and both experimental defaults are unchanged.

## Reproduction and regressions

Pro's diagnostic ZIP was not available on this machine. Before changing the product, a temporary C# test compiled against the reviewed revision `253840d` reproduced the three sequences with the real controller and capture classes and a model of header, projection and seal ordering. The game boundary and saver were simulated.

| Sequence after header | `253840d` carrier | `253840d` world Y | Resume row | Candidate 3 |
|---|---:|---:|---|---|
| late-first: take off to 2.5 m | 2.50000024 | 3.9 | missing | rejected, prior slot intact |
| two-late: U flying, B takes off to 1.5 m | 1.50000012 | 2.9 | missing | rejected |
| two-late-and-land: B lands after staging | 1.50000012 | 2.9 | missing | rejected, roster at seal equals header |

[Permanent tests](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) run these sequences, a takeoff after the copy and before the seal, and a takeoff on a replacement controller through the production `SaveCustody.Seal` into one disposable store. Each rejection keeps the prior slot's digest and readable resume rows. Each is followed by an immediate independent takeoff and a successful save that carries every flyer. Controls cover a grounded save that stays native, a refused takeoff over a foreign 1.25 m carrier that leaves the save valid, and one- and two-flyer saves. Party data stays grounded at 1.4 m and the foreign carrier and position are unchanged. The overwrite regression now commits through the production seal rather than calling the checks itself.

Mutation checks confirmed that the tests guard the production code. Removing the acquisition signal from takeoff failed the late-flight test at late-first. Removing the two custody checks from the seal failed the late-flight test and the same-value takeover after copy. Logs are kept privately.

## Native late takeoff at the real boundary

A normal Kingmaker save serializes the header on the main thread, then runs `PreSave` handlers there, and the main thread keeps yielding frames while the workers serialize. `s12-late-write` places a harness postfix on the real `ZipSaver.SaveJson` immediately after Flight's header capture. This is the same main-thread point where those handlers run. It requests a takeoff through the public API with an active Red Wings source. The public path accepted it in every case. A takeoff during the later serialization frames was not separately injected.

| Stack | UTC | Sequence | Owned at header | After takeoff | Height m | Write | Save folder after | Takeoff |
|---|---|---|---|---|---|---|---|---|
| Flight | 172613Z | two-late | 1 | 2 | 1.5 | refused | Manual_1_FLIGHT_FIXTURE.zks | stood |
| Flight | 172613Z | late-first | 0 | 1 | 2.5 | refused | Manual_1_FLIGHT_FIXTURE.zks | stood |
| CotW | 182302Z | two-late | 1 | 2 | 1.5 | refused | Manual_1_FLIGHT_FIXTURE.zks | stood |
| CotW | 182302Z | late-first | 0 | 1 | 2.5 | refused | Manual_1_FLIGHT_FIXTURE.zks | stood |

Each refusal logged `Flight save rejected before commit. Flight snapshot rejected. A flight began during save.` and showed the player message. Kingmaker removed the partial slot and the loaded input kept its hash. Then the companion took off at once and an ordinary two-flyer save succeeded. Its party data holds both units grounded at their measured supports while they hovered:

| Stack | UTC | Unit | Live carrier | Live Y | Support | Saved carrier | Saved Y | Saved previous Y |
|---|---|---|---|---|---|---|---|---|
| Flight | 172613Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| Flight | 172613Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |
| CotW | 182302Z | flyer | 2.50000024 | 3.90840 | 1.40840 | 0 | 1.40840 | 1.40840 |
| CotW | 182302Z | companion | 1.50000012 | 2.91060 | 1.41060 | 0 | 1.41060 | 1.41060 |

The lab decoded both resume rows and resolved each to a distinct active, permanent Red Wings buff on its owner. Both units' native rows appear in each late-probe record's `archive.native` in the JSON. The companion's row was exported from the same retained archive in the next round, with no new measurement.

## Native gate inventory

Times are the UTC suffix of each 2026-12-17 run ID. Each attempt used the verified fixture and its own new run profile. The second stack used `-WithMods CallOfTheWild` 1.14.4c-2.1. Commands were injected. Physical input, mouse flashing, controller delivery and the very first rendered pose need owner observation.

| Scenario | Flight | Flight + CotW |
|---|---|---|
| s12-late-write | 172613Z 17/17 | 182302Z 17/17 |
| s12-indoor-write | 172750Z 10/10 | 182423Z 10/10 |
| s12-indoor-read | 172843Z 13/13 | 182537Z 13/13 |
| s12-absent-write | 172935Z 11/11 | 182650Z 11/11 |
| s12-return-read | 173028Z 7/7 | 182802Z 7/7 |
| s12-slots | 173116Z 36/36 | 182911Z 36/36 |
| s12-open-write | 173310Z 11/11 | 183132Z 11/11 |
| s12-open-read | 173424Z 12/12 | 183305Z 12/12 |
| s12-party-write | 173515Z 13/13 | 183416Z 13/13 |
| s12-party-read | 173611Z 15/15 | 183530Z 15/15 |
| s12-ground-write | 173704Z 10/10 | 183644Z 10/10 |
| s12-ground-read | 173755Z 7/7 | 183754Z 7/7 |
| s12-quick-write | 173844Z 13/13 | 183903Z 13/13 |
| s12-quick-read | 173940Z 13/13 | 184020Z 13/13 |
| s12-exit-write | 174034Z 11/11 | 184132Z 11/11 |
| s12-exit-read | 174133Z 13/13 | 184250Z 13/13 |
| r01-throne-crossing | 174228Z 19/19 | 184404Z 19/19 |
| r01-floor-guard | 174356Z 22/22 | 184550Z 20/22 failed |
| s10-floor-turn-open | 174616Z 14/14 | 184850Z 14/14 |
| s09-destinations-preview-open | 174811Z 0/0 no result, 181346Z 18/18 | 185057Z 18/18 |
| s09-pad-floor-open | 181741Z 20/20 | 185447Z 20/20 |
| s03-hover-unload | 181936Z 6/6 | 185657Z 6/6 |
| s04-gamepad-open | 182029Z 26/26 | 185810Z 26/26 |

### Writer and reader pairs

Only a successful, fully restored producer on the same commit and stack supplied input. The lab reopened each archive, checked CRCs and required members and examined every serialized copy of each flyer. It resolved each resume reference to the owner's active Red Wings buff. The transferred bytes matched the producer before loading, and only the game's own header load counter changed afterwards.

| Stack | Writer | UTC | Consumers | Bytes | Transfer SHA-256 |
|---|---|---|---|---|---|
| Flight | indoor | 172750Z | 172843Z, 172935Z, 173116Z | 754369 | `863fac0c9d53b500d025d317b8a1f143135c5ef9988320af5865b2ecca1531e1` |
| Flight | absent | 172935Z | 173028Z | 759961 | `50562bee107a87717de04e3ea1b14a213ff8e46b156fbcafc2e1c3a7a775e471` |
| Flight | open | 173310Z | 173424Z | 572284 | `aa48ca454974f88f2ad8faa2671c1d925a5889e6af03da264e5a707e28beb1b7` |
| Flight | party | 173515Z | 173611Z | 782191 | `01e3018c0ddd1fc21d21db9a4bea0cd9bce8a0668f95192592d027144725a322` |
| Flight | ground | 173704Z | 173755Z | 765530 | `1468dd069812f881a941e1fdc8da89d7fecb66c69a35ead8debc7133d7dd66b7` |
| Flight | quick | 173844Z | 173940Z | 785170 | `a02ef91a19b5a83d14466ac4c09b4d4d25b43b615f543a6250ccc605b05b0ed6` |
| Flight | exit | 174034Z | 174133Z | 754549 | `2ed27c5518d221bb167a84889b47c626c64bf4ff829ea548c4f2aea1dd59ae7c` |
| CotW | indoor | 182423Z | 182537Z, 182650Z, 182911Z | 783164 | `cc31cba2d2815e4efbe560a7f5d71b63d30571d0b59745cc8254772f0d8406be` |
| CotW | absent | 182650Z | 182802Z | 780173 | `5ac9016c51d6333c03d58f84b945297c13d6f11651a58d9bc72d5cf6cc0e5480` |
| CotW | open | 183132Z | 183305Z | 597027 | `f92753a45e0c0831a8259b70c3ab99b4fd95dc772749feba7a156db5abe56721` |
| CotW | party | 183416Z | 183530Z | 798066 | `1834d388876aca3ede3a722734b64c04381954bf68f05cdfb38251db41c8b4a0` |
| CotW | ground | 183644Z | 183754Z | 795773 | `52cd9f0eae15780288376c43499973a8c7ce62bf989bd833842eda7b994b7703` |
| CotW | quick | 183903Z | 184020Z | 777699 | `5c1808a9dcfdc1db44007c9744514c9f88f926658955076e321205b7134ab03d` |
| CotW | exit | 184132Z | 184250Z | 791221 | `1867de00dc26d198d49aa05091b9cd9b06f0391dbb0a19db122af43f19f0982f` |

### Cold crossing

8 reader passages recorded 542 samples, 55 of them under the light. The raw peak error was 2.4908 cm against the 5 cm limit.

| Stack | Reader | UTC | Load m | Start m | Frames | Under | Peak cm | Contact cm | Offset m | Flew m | Walked m |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Flight | indoor | 172843Z | 2.5 | 0.5 | 69 | 6 | 1.9771 | 0.00003 | 0.1642 | 6.4571 | 1.5668 |
| Flight | party | 173611Z | 2.5 | 0.5 | 66 | 8 | 1.1085 | 0.00005 | 0.3978 | 6.0907 | 1.5942 |
| Flight | quick | 173940Z | 2.5 | 0.5 | 67 | 8 | 2.4402 | 0.00005 | 0.0318 | 6.5108 | 1.5681 |
| Flight | exit | 174133Z | 2.5 | 0.5 | 70 | 6 | 2.3674 | 0.00006 | 0.1642 | 6.4838 | 1.5628 |
| CotW | indoor | 182537Z | 2.5 | 0.5 | 69 | 6 | 2.4908 | 0.00011 | 0.1642 | 6.4911 | 1.5846 |
| CotW | party | 183530Z | 2.5 | 0.5 | 66 | 8 | 1.8644 | 0.00004 | 0.3976 | 6.0882 | 1.5700 |
| CotW | quick | 184020Z | 2.5 | 0.5 | 66 | 7 | 2.2694 | 0.00004 | 0.0177 | 6.4967 | 1.5789 |
| CotW | exit | 184250Z | 2.5 | 0.5 | 69 | 6 | 1.9528 | 0.00009 | 0.1642 | 6.4629 | 1.5831 |

### Unsuccessful attempts

| Run | Stack | Source | Checks | Finding |
|---|---|---|---|---|
| 20261217T171907Z-s12-late-write | Flight | 0d18752 | 6/7 | Harness defect. The product refused the two-late write as intended: the companion took off at the header, the write failed and only the fixture remained. The probe wrongly required the game-prepared SaveInfo to be the requested object. The game log was not captured, so the product now reports its refusal on the next frame. |
| 20261217T172305Z-s12-late-write | Flight | 039f96c | 6/7 | Harness defect. The product refused the two-late write and logged "A flight began during save." The probe read a successful takeoff, which Newtonsoft stores as a null string token, as a refusal. |
| 20261217T174811Z-s09-destinations-preview-open | Flight | 2cc8bc5 | 0/0 | Incomplete launch. The game stopped responding during engine start-up, after the mod manager injected and before any mod or scenario loaded. The launcher terminated it and the lab restored. No qualification credit. The scenario was repeated. |
| 20261217T184550Z-r01-floor-guard | CotW | 2cc8bc5 | 20/22 | floor: TR2-low peak vertical error 0.00008 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 6.0360 cm short, outside 5 cm. This location remains limited. floor: TR2-ordinary peak vertical error 0.00012 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 5.1577 cm short, outside 5 cm. This location remains limited. |

## Limits

These results come from disposable profiles and injected commands. The native probe exercised the main-thread point after the header. A takeoff in a later serialization frame relies on the same signal and on the offline after-copy case. No result covers an OS failure during native file replacement, preservation of an existing autosave during a failed overwrite, untested rooms or campaign-wide safety. The Tomb sill and the TR2 grounded return toward X 26.5 remain excluded. Physical controls, restart visuals and the original mouse flashing still need the owner.
