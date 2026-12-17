# Sprint 12 · save, restart and resume

**Controlled exploration passed on both stacks.** The human flyer resumed at 2.5 m above the throne-room carpet with an active Red Draconic Wings source and a lit action-bar slot. The character descended to 0.5 m, crossed beneath the chandelier, landed and walked away. Without Flight the same starting archive put the character on that carpet, able to walk and save normally. A cold load with Flight back kept the new grounded position.

[Ten-minute guarded practice](PLAYTEST.md) · [All attempts and measurements](RUNS.json) · [Save and load boundaries](../../SAVE-LIFECYCLE.md) · [Lab procedures](../../VALIDATION.md#sprint-12-save-trials) · [Sprint 11 result](../s11/FINAL.md)

This is an experimental candidate for disposable profiles. **Land before saving in a valued campaign.** Existing legacy saves receive no speculative repair. Keep the original mod roster other than Flight for the removal test.

## Build and decision

- Native source [`4ce4870f26ef672e2c4ad1ec378b37c3e86409ae`](https://github.com/howardreith/KingmakerFlight/tree/4ce4870f26ef672e2c4ad1ec378b37c3e86409ae) on [#34](https://github.com/howardreith/KingmakerFlight/pull/34). Frozen [#33](https://github.com/howardreith/KingmakerFlight/pull/33) at `3a71de32ff4e4dff91fcd2749ca1c1663104e0c1`. The evidence commit follows the native source. The draft records final source equivalence, gate and local package hashes.
- Product SHA-256 `8c50c1c66aba635f6281e8ed0f29eacb00eb00aa7811a9bf30348c04c090e5fe`. Harness `0a2f34105caba58aad99f0e8b75cfc3bb9fefc999d2c53b6f9f5e5586efba21e`. Manifest `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` at 0.1.3. The maneuverability pilot and destination controls default off. They and the source override stayed off during product-present persistence tests. Dedicated input regressions set their own options.
- DESKTOP fast-start master `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7`. The companion stack adds Call of the Wild 1.14.4c-2.1, assembly `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`. Each run had its own process and profile. The removal process used the harness's separate manifest, omitted Flight from disk and checked assembly absence. CotW remained loaded in the modded removal process.
- The matrix source had 46 distinct attempts, 42 passes, 3 failed scenarios and 1 incomplete launches. Through this record, all revisions together had 70 attempts, 61 passes, 8 failed scenarios and 1 incomplete launches. Counts include the removal processes. The associated ZIP contains only Flight and its manifest. No private archives, game images, account data or raw logs accompany this record.
- All listed receipts report equal protected inventory before and after, clean copy restoration, released lock and shared reservation. Only successful restored producers with a matching commit, build, scenario and stack supplied input. No failed archive was transferred.
- The owner designated Pro as independent reviewer. This is the developer's verification. Independent review of this draft and physical acceptance remain pending. No external reviewer request was sent.

## Restart in the throne room

The low contact and visible body were measured separately. Units are metres, except the last column. Control means the first sample after the loading screen with the game in ordinary play and a live party view. The harness waited another ten frames before input. The initial selection, later icon observation and subsequent movement are separate from that sample. Every reader used the game's load path without a synthetic source, altitude write, unit relocation or special restore call.

| Stack | Stage | PID | Frame | X, Z | Floor Y | Entity Y | View Y | Carrier | Travel | Miss cm |
|---|---|---|---|---|---|---|---|---|---|---|
| Flight | Before save | 27348 | 521 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| Flight | After save | 27348 | 583 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| Flight | Cold control | 25036 | 461 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| Flight | After crossing | 25036 | 573 | 20.2500, 17.2498 | 1.41059 | 1.91059 | 1.91060 | 0.500 | 6.4998 | 0.02 |
| Flight | Landing | 25036 | 579 | 20.2500, 17.2498 | 1.41059 | 1.41059 | 1.41060 | 0.000 | — | — |
| Flight | Walk | 25036 | 628 | 20.2576, 15.6793 | 1.40847 | 1.41758 | 1.41760 | 0.000 | 1.5705 | 3.04 |
| Flight | Without Flight | 28376 | 457 | 20.2500, 10.7500 | 1.40840 | 1.40840 | 1.40840 | 0.000 | — | — |
| Flight | Walk and resave | 28376 | 512 | 20.2499, 8.7504 | 1.40840 | 1.40840 | 1.40840 | 0.000 | 1.9996 | 0.04 |
| Flight | Flight back | 25248 | 447 | 20.2499, 8.7504 | 1.40840 | 1.40840 | 1.40840 | 0.000 | — | — |
| Flight | Walk again | 25248 | 506 | 20.2537, 10.7315 | 1.40840 | 1.40840 | 1.40840 | 0.000 | 1.9812 | 1.88 |
| CotW | Before save | 26492 | 529 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| CotW | After save | 26492 | 592 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| CotW | Cold control | 26836 | 457 | 20.2500, 10.7500 | 1.40840 | 3.90840 | 3.90840 | 2.500 | — | — |
| CotW | After crossing | 26836 | 567 | 20.2496, 17.2341 | 1.41056 | 1.91056 | 1.91060 | 0.500 | 6.4841 | 1.59 |
| CotW | Landing | 26836 | 573 | 20.2496, 17.2341 | 1.41056 | 1.41056 | 1.41060 | 0.000 | — | — |
| CotW | Walk | 26836 | 622 | 20.2582, 15.6675 | 1.40846 | 1.42151 | 1.42150 | 0.000 | 1.5666 | 3.45 |
| CotW | Without Flight | 20240 | 455 | 20.2500, 10.7500 | 1.40840 | 1.40840 | 1.40840 | 0.000 | — | — |
| CotW | Walk and resave | 20240 | 509 | 20.2477, 8.7638 | 1.40840 | 1.40840 | 1.40840 | 0.000 | 1.9862 | 1.40 |
| CotW | Flight back | 28236 | 457 | 20.2477, 8.7638 | 1.40840 | 1.40840 | 1.40840 | 0.000 | — | — |
| CotW | Walk again | 28236 | 516 | 20.2504, 10.7480 | 1.40840 | 1.40840 | 1.40840 | 0.000 | 1.9842 | 0.21 |

The loaded Wings ability was lit, the active mark visible, the flyer posed and selected. After the accepted free exploration landing the active mark went dark and the owned altitude was absent. The buff can remain available while grounded. The flight column and endpoint tests retain the 0.05 m limit. The complete sequence is captured in the private lab. No first-person assertion about transient pop or input delivery follows from these samples.

## Pairs and archive integrity

Times identify the UTC portion of the 2026-12-17 run IDs in the matrix. Write frames span the request to the settled archive check. Read frames span the menu load to first control. The Rows column counts the independently verified optional flyer records in the archive. The indoor writer also feeds the removal and slot tests. The absent writer feeds the return reader.

| Stack | Pair | Writer | Reader | Write frames | Read frames | Bytes | Rows | Archive SHA-256 |
|---|---|---|---|---|---|---|---|---|
| Flight | indoor | 100036Z | 100129Z | 62 | 82 | 763154 | 1 | `d65c82f12953440d1bcfe146fb672cec1184878e215de2392a3ccfe68727658e` |
| Flight | absent | 100223Z | 100315Z | 61 | 81 | 773136 | 0 | `99eaeeacf955ca5931823f0b596946a6056a110ec230716597c96c96b720849f` |
| Flight | party | 095555Z | 095941Z | 62 | 80 | 774130 | 2 | `8b5ff1be0d608e30c2710f26d57047f30400db9dca738ec1e3a4078fa24db054` |
| Flight | open | 100530Z | 100643Z | 50 | 94 | 572108 | 1 | `321f40811fdd8a012f5e0b40ac527542867ec972fa5d7f5f2f5dcbaf91b7bc05` |
| Flight | ground | 100736Z | 100837Z | 61 | 83 | 784042 | 0 | `3ace48d98cfa154006546bd8cedec8cfd66e96725a8d5627c88fb45be7df04ae` |
| Flight | quick | 100929Z | 101035Z | 64 | 89 | 777718 | 1 | `4d77e5441742e688ad29a38ead68b3a0e25443a0c0590d5d9cd5f55e25fc019c` |
| Flight | exit | 101132Z | 101230Z | 144 | 83 | 776318 | 1 | `3d6471fc7232a9b7d3f65c6339af39d631409c96fd224fd386cea23977ce14e8` |
| CotW | indoor | 102712Z | 102827Z | 63 | 83 | 773471 | 1 | `068738ebfc5ffbbf682a64693e356932f8084546ed6662e1080607d2138bc644` |
| CotW | absent | 102941Z | 103052Z | 63 | 82 | 776999 | 0 | `8fee1f9db6a2f472cb834b3bc789a95c705c8766490b17639879507013205255` |
| CotW | party | 103637Z | 103754Z | 62 | 83 | 797612 | 2 | `3d4bb45e1e2f33ae26cc4111d9041a89afec31206f58386546e7202c75f9306a` |
| CotW | open | 103351Z | 103525Z | 53 | 95 | 602113 | 1 | `f14689d71fac44efa2792a2df6ed9fdd139b61525e0a8798f0b0fafbb9752a03` |
| CotW | ground | 103909Z | 104021Z | 62 | 79 | 797397 | 0 | `336bf4df0841bdf4f871c197cb0979253d76ff14eeacac0e1b7801205aa75267` |
| CotW | quick | 104130Z | 104246Z | 64 | 82 | 791262 | 1 | `e3685e29ee9fc4e242db6df3af82430ea449dd666ca24d4e9d2671d80a0264ea` |
| CotW | exit | 104400Z | 104519Z | 144 | 82 | 792427 | 1 | `e67e57284802e6780c027040991f37b486ca40ecbc4b87c0090d44a63e075a7b` |

The verification reopened each successful producer archive, read its compressed entries and checked the CRCs, size, SHA-256, required header, party, player and statistics members. It searched JSON graphs recursively for all matching entities. Each saved flyer had zero native carrier and both native positions on its supporting floor. A separate decoder checked the optional member, all three bound payload digests and each original party reference against a distinct active, unsuppressed Red Wings buff belonging to that unit. These sources were permanent. Tests do not establish expiring-source compatibility.

A consumer received an exact copy. After loading, every decompressed member except the native header was byte-identical. Only the expected LoadedTimes increment was allowed in that header. For the stress sequence, the transferred A was loaded three times. B was created on the ground, overwritten while flying, then overwritten on the ground. The six observed heights were 2.5, 0, 2.5, 2.5, 0 and 2.5 m. No old flight order reappeared. B is never a producer.

## Native matrix

Each cell is UTC time and passed checks over recorded checks. Full IDs, timestamps, process IDs, exact build hashes, input links, world and view coordinates, source and ownership observations, action outcomes and failed checks are in [RUNS.json](RUNS.json). The overall gate verdict controls acceptance even when a partial run recorded no failing check.

| Scenario | Flight | Flight + CotW |
|---|---|---|
| s12-indoor-write | 100036Z 10/10 | 102712Z 10/10 |
| s12-indoor-read | 100129Z 11/11 | 102827Z 11/11 |
| s12-absent-write | 100223Z 11/11 | 102941Z 11/11 |
| s12-return-read | 100315Z 7/7 | 103052Z 7/7 |
| s12-slots | 100405Z 26/26 | 103202Z 26/26 |
| s12-open-write | 100530Z 11/11 | 103351Z 11/11 |
| s12-open-read | 100643Z 11/11 | 103525Z 11/11 |
| s12-party-write | 095555Z 13/13 | 103637Z 13/13 |
| s12-party-read | 095941Z 13/13 | 103754Z 13/13 |
| s12-ground-write | 100736Z 10/10 | 103909Z 10/10 |
| s12-ground-read | 100837Z 7/7 | 104021Z 7/7 |
| s12-quick-write | 100929Z 13/13 | 104130Z 13/13 |
| s12-quick-read | 101035Z 11/11 | 104246Z 11/11 |
| s12-exit-write | 101132Z 11/11 | 104400Z 11/11 |
| s12-exit-read | 101230Z 11/11 | 104519Z 11/11 |
| r01-throne-crossing | 101324Z 19/19 | 104633Z 19/19 |
| r01-floor-guard | 101451Z 21/22 fail, 101714Z 20/22 fail | 104820Z 20/22 fail |
| s10-floor-turn-open | 101934Z 14/14 | 105057Z 14/14 |
| s09-destinations-preview-open | 102127Z 18/18 | 105310Z 18/18 |
| s09-pad-floor-open | 102513Z 20/20 | 105719Z 20/20 |
| s03-hover-unload | 105940Z 6/6 | 110313Z 6/6 |
| s04-gamepad-open | 110036Z 26/26 | 110429Z 26/26 |

- The never-flown control used the removal path without granting Wings. The outdoor test saved at 0.5 m in Thorn River Camp, loaded there, climbed to 1.5 m, moved, landed and walked. The party writer used two flyers and a recruited grounded control. The reader selected in a different order. Landing one left the other at 1.5 m until its own accepted landing.
- The harness invoked the native manual and quick commands. A real move was already under way when the manual request was refused before slot preparation. That move finished and the flyer returned for a native quicksave at rest. The exit test requested a real area change with before-exit autosave. The game chose and wrote the automatic slot. Area teardown released the old flight. The reader resumed in the original room.
- The combat check read the game's prohibition without attempting a write. The prior-behavior scenarios cover indoor travel, support, a paid interruption, mouse and controller adapters, held-button disable, pending unload and successful unload. Tool inputs and actual native commands are distinguished from hardware input. The owner still needs to assess keyboard delivery, mouse flashing, real controller delivery and visible transitions.

### Where the floor test still fails

The TR2 return walk toward X 26.5 remains outside the supported route. The floor scenario failed on that grounded walk even when the airborne movement and placement were within 5 cm. The path ended at X 26.4644 before the character started walking. The separate exit toward X 24 and the central carpet crossing are different targets. See the [previous native and never-flown comparisons](../s11/FINAL.md). No tolerance or movement code changed. The failures below remain failures.

## Failures retained

| Run | Stack | Build | Checks | Disposition |
|---|---|---|---|---|
| 20261217T091744Z-s12-indoor-write | Flight | 712c985 | 5/5 | Input check stopped before the first save request. Kingmaker updated LoadedTimes. Require exactly the observed increment and equality of every other uncompressed byte. |
| 20261217T094054Z-s12-party-write | Flight | 8fe1e7a | 5/6 | The fixture contained two party members. Flying both left no grounded control. This run had a request and no eligible transfer receipt. The revised writer recruits a third member on the seed side. |
| 20261217T094444Z-s12-ground-read | Flight | 8fe1e7a | 4/5 | Grounded control loaded correctly but its walk near spawn missed by 13.74 cm. Retain the failure. The current never-flown control matches the removal route on the carpet. |
| 20261217T094839Z-s12-party-write | Flight | 062debb | 5/6 | Before the request, a JSON null token failed a comparison with a null reference. Inspect the live source on the grounded control. |
| 20261217T095242Z-s12-party-read | Flight | 38ad9d6 | 9/10 | Both flyers recovered and landed but the test interpreted the landing status string incorrectly. Require structured acceptance and zero action cost together with actual position and ownership. |
| 20261217T095650Z-s12-party-read | Flight | 4ce4870 | 0/0 | Steam library startup failure before any scenario result or save request. The game closed and the lab restored. No qualification credit. |
| 20261217T101451Z-r01-floor-guard | Flight | 4ce4870 | 21/22 | floor: TR2-ordinary peak vertical error 0.00012 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 5.1157 cm short, outside 5 cm. This location remains limited. |
| 20261217T101714Z-r01-floor-guard | Flight | 4ce4870 | 20/22 | floor: TR2-low peak vertical error 0.00012 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 5.2210 cm short, outside 5 cm. This location remains limited. floor: TR2-ordinary peak vertical error 0.00010 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 5.8517 cm short, outside 5 cm. This location remains limited. |
| 20261217T104820Z-r01-floor-guard | CotW | 4ce4870 | 20/22 | floor: TR2-low peak vertical error 0.00012 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 8.0585 cm short, outside 5 cm. This location remains limited. floor: TR2-ordinary peak vertical error 0.00011 cm. Placement error 0.0000 cm. The grounded return to X 26.5 stopped 6.3423 cm short, outside 5 cm. This location remains limited. |

## Windows gate and adversarial checks

| Source | C# | Build inputs | Lab | Exit |
|---|---|---|---|---|
| a4da499 | 611/611 | 7/7 | 84/86 | 1 |
| 712c985 | 611/611 | 7/7 | 86/86 | 0 |
| dd88e99 | 613/613 | 7/7 | 86/86 | 0 |
| 8fe1e7a | 614/614 | 7/7 | 86/86 | 0 |
| 062debb | 615/615 | 7/7 | 86/86 | 0 |
| 38ad9d6 | 615/615 | 7/7 | 86/86 | 0 |
| 4ce4870 | 615/615 | 7/7 | 86/86 | 0 |

The first gate failed two lab assertions. The mock removal roster needed the harness stack attestation and the established missing-mod diagnostic needed to be preserved. The corrected gate passed before any native write. The matrix gate transcript has SHA-256 `11b3a2a6e538dcc4c40ef20362a4009cb9485e674afe4d59fb8018c89985f94f`.

[Save tests](../../../tests/KingmakerFlight.Tests/FlightSnapshotTests.cs) cover cancellation, stale and nested callbacks, distinct same-slot writers, an injected pre-commit failure, malformed or mismatched metadata, duplicate identities and limits. [Controller tests](../../../tests/KingmakerFlight.Tests/FloorSafetyTests.cs) exercise lost and replaced sources, changed expiry, missing views, changed support, a new roof, an extra zero write, a nonzero writer and one-shot restore. These are deterministic offline faults. The earlier replacement and takeover regressions remain in place. Native destructive failure injection, interruption during disk replacement, unsafe mandatory autosaves, hostile archives, active effects during scene construction, save-menu hardware interaction and slopes or stacked storeys outside these probes are unqualified. The game can delete a previous slot before final rename. Keep a separate known good grounded save.
