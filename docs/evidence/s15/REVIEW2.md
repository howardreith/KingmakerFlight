# Sprint 15 · PR #42 · second correction pass

**Keep [v0.1.4](https://github.com/howardreith/KingmakerFlight/releases/tag/v0.1.4) for play.** The corrections have passed the Windows offline gate. The standalone mod manager occupied the native lane. There are no new native run IDs, movement recordings, cold saves or qualified practice builds. No visual or physical input acceptance is claimed.

[Source changes](https://github.com/howardreith/KingmakerFlight/compare/57461ac0d9ec4cd02eb02481b7e1a70f65a841b7...2999206f883b71c8e8c6db0bddebe7030f15ce1e) · [Replay measurements](HANDOFF.tsv) · [Physical playtest sheet](PRACTICE-R2.md) · [Previous corrections](CORRECTIONS.md)

## Findings

| Item | Change and offline evidence | Prove in Kingmaker |
|---|---|---|
| R1 · Reversing | `84b88e1` gives an allowed revised offer a 1.5 s real-time window on the exact acting walk. Confirm can hold it through one bounded recheck. The existing movement prefix checks the floor first and skips the walking tick before the debit. The old move remains available. The price tolerance and risk gates stand. | `bded9c3` delays two real replies in the four turn cells. Require an advancing first answer, no walk or debit while reviewing, one change before the old endpoint and return within the approved price. Pilot cases require one DC 20 reversal and a 3.048 m fee. Also check Escape, timeout, failed validation, Stop and a changed check on the same proposal. |
| R2 · Settled stick | `bb15e84` measures exploration steps inside the existing agent tick against the current move, independent of cursor dwell. Outside displacement breaks continuity. `2999206` checks a direct extension from the live position on the navmesh. Paths with bends retain the connector test. | `e2e4fcf` uses the console layer and injected Rewired reads. Require a stationary quote during travel, a delayed reversal, a fixed mark, no speculative mouse searches and a real interruption before a late reply. |
| R3 · Vertical origin | `51a3093` copies the displayed footprint with the movement and owner before both vertical exits. The D-pad follows the flyer until a stick target is chosen. The previous plan set its follow flag even after a stick mark. | Inspect the drawn owner and nonzero origin on a paid rise, both advancing and paused. Check one replacement, two settlements, no stray roll, no paused debit and refusal after an outside displacement. Test a horizontal edit that moves over 0.50 m. |
| R4 · Awaiting Wings | `d24f1eb` captures the unit's actual command list before enabling Wings. Stop or a replacement on that list consumes the pending request. Recognition uses the same one-use claim. Rollback runs outside the command prefix. Temporary prediction and sibling lists cannot claim it. | Delay recognition for two updates in `s15-direct-open`. Check zero legs while pending, Stop, replacement walk to destination, a sibling command, temporary prediction, normal acquisition and ordinary landing. Retain the two post-submission Stop cases. Stock recognition latency remains unknown. |
| R5 · Final charge | `fc9a2e3` samples balance, TimeMoved, bend total, speed, source, flight, turn and height before the climb, at handoff, during the walk and before the next order. `0013c00` also corrupts the corresponding balance samples together. | Reconcile a nonzero native walk with the whole debit. Require one interrupted vertical settlement and a constant level after handoff. `4c4b2ba` adds real-turn low landing trials after another debit and a speed change. |

The code and harness describe intended game behavior. All five game-facing reproductions remain open on both stacks. The [earlier controls](PR42.tsv) still match for the twelve behavior rows, including cheaper, dearer and foreign redirects. All 120 [motion rows](MOTION.tsv) also replayed unchanged.

## What ran

At 3 m/s, the reviewed approval rejected the sequential offers 4.00 → 4.05 → 4.10 → 4.15 → 4.20 m when each next frame cost 0.05 m more. It accepted 4.20 → 4.15 m. A second model allowed 200 ms of reading time between attempts. The table reports that second model.

| Simulated FPS | First answer | Reviewed second answer | Revised second answer | First revised stick request |
|---:|---:|---:|---:|---:|
| 24 | 4.125 m | 4.850 m | 4.125 m | frame 4 |
| 60 | 4.050 m | 4.700 m | 4.050 m | frame 9 |
| 144 | 4.020833 m | 4.641667 m | 4.020833 m | frame 22 |

On all three schedules the reviewed reversal was still refused on click four. The revised second click was accepted. A simulated stick preview could confirm by 250 ms. The reviewed exploration model made no request in that interval. The mouse made none in either model.

Run [Measure-FlightHandoff.ps1](../../../scripts/Measure-FlightHandoff.ps1) in a separate Windows PowerShell process per trusted product, with `-Product` pointing to its DLL and `-Sha256` set to the independently verified digest below. Match the key and value lines to [HANDOFF.tsv](HANDOFF.tsv). The replay supplies synthetic native steps, a continuing actor, the offer event and a one-frame route answer. It uses the reviewed exploration branch's lack of an owner when that product lacks the trace type. The plan flag is measured offline. The actual mark transform needs the game. The launch claim type is absent in the reviewed DLL. Only the guarded game can show whether the input, movement and command hooks supply these values.

The reviewed verifier accepted all five corruptions in each turn variant. These were a missing walk debit, a duplicate debit, a missing end reading, a changed turn and zero final TimeMoved. Continued climb was rejected. The revised [lab test](../../../tests/runtime/Test-RuntimeLab.ps1) rejects all six. With a synthetic 3 m rise charge, 3.3 m walk and a 0.12 m first walking tick already present at handoff, 6.3 m passed. Both 3.0 and 9.6 m failed. With 0.1 m of independent spend, only 6.4 m passed among 3.1, 6.4 and 9.7 m. A single 1.524 m bend at overlap passed as well.

The verifier subtracts overlapping walk and bends from the handoff debit, then calculates the total from the two outer readings. The total must match rise plus native walk plus bends plus the scripted independent debit within 0.01 m. Walk plus bends must also agree with the displayed level quote within the existing 0.20 m walking tolerance. A separate reversal check rejects a return above its approved ceiling plus 0.001 m.

During development a non-pilot negative with zero distance left to the old endpoint initially passed. Grouping the pilot-only comparison fixed the verifier. A misplaced low-landing check caused a PowerShell parse failure and was moved to the turn branch before the gate. Neither attempt involved a launch.

## Identity and protection

The reviewed head was `57461ac0d9ec4cd02eb02481b7e1a70f65a841b7`. The clean product and scenario checkpoint `2999206f883b71c8e8c6db0bddebe7030f15ce1e` passed `scripts/Test.ps1` with 740 behavior, 7 build and 107 lab checks. The raw gate log stayed private. The replay and additional ledger mutations are at `0013c00eae6a71aca722f705821464b916516552`. The evidence commit follows those revisions.

| Identity | SHA-256 |
|---|---|
| Published ZIP, reopened and checked against release metadata | `8e88621a02b7940f152ae69efad152b3de8f4e0ced2f98f303a59f8f01b7b65c` |
| Released DLL and detached comparison DLL | `5c67c70482462c8bc139964a7f1d2d5c147c7bf8cf89012ca8ba751d5156f44e` |
| Comparison harness at `3081485ffc41e0ae073a7c2b3c992ed11c5e36dc` | `f692b07652e34b8956270c8e5e76ad28429a1421c997708c4ae75e98ae44c9ab` |
| Reviewed DLL | `a9fef9a2bc3318eedfa092a9056a3c6fbbfcc1e0da1d70ddbbdb736acbfcb988` |
| Reviewed harness | `a6b2626ba4326acca7634a323367ae71ab2f507496f2a12ab8a2503d472cd4c9` |
| Corrected DLL | `3cf8b68507e6b9a245ab5d492bb6bc6ea1902a6ba5f1c133f32707e71c18dcd4` |
| Corrected runtime harness | `8b161284f72455b9fc7a46dda9ae1b2ec2c6b6f808672a878c1b8a84a3d39408` |
| Offline runner | `8800d7e331cbcd1fec41e21ac2eda10187e090fc517c6832ad2cab7160799902` |
| Manifest, unchanged version 0.1.4 | `dfa7bd7c44bbe236eebc71d2e1c423b646f5403f9b2b8d7569e38e6cbd215ac1` |
| Source gate log for `2999206` | `f99af71b62f87e74068dd46de0e287539f5f341b033059fa40802035058dbfa5` |

The [detached comparison](https://github.com/howardreith/KingmakerFlight/compare/0d265ac85cb9062cdcfe38257feba6e81fe06293...3081485ffc41e0ae073a7c2b3c992ed11c5e36dc) changes only the harness and gate relative to the release. The tag itself lacks the new scenarios.

On December 21 the guard identified one conflict, the standalone Unity Mod Manager. No transaction was entered. The disposable copy identity, empty staging, loader parameters, pinned desktop fixture and Call of the Wild 1.14.4c-2.1 roster passed separate static checks. The lease, Flight lock and active journal were absent. No fresh protected continuity comparison or post-run restoration is claimed. The previous [preflight history](CORRECTIONS.md#guarded-runs-still-required) remains unchanged.

## Still required on Flight alone and with Call of the Wild

1. Once clear, run the complete protected no-launch preflight. Require unchanged inventories, continuity and release. Run the comparison product with its compatible harness through the [guarded gate](../../VALIDATION.md#sprint-15-movement) using `-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`. Keep baseline failures separate.
2. Run the corrected direct, formation, pad and pose scenarios and the four Wings and spell turn variants. Retain failed attempts, run identities, per-frame numbers, private matched clips and verified restoration for every run. Check the paused Ctrl submission sequence 1, 1, 2 and only B after resume.
3. Verify ordinary Fly, Wings, floor protection, expiry, dispel during paid landing, loss before the first write, key feedback and both `s13-fly-descent-open` and `s13-fly-descent-turn-open`. Pair a fresh `s15-hover-write` with `s15-hover-read` on each stack. Inspect fractional hover, high-slot refusal and the unaffected walker.
4. Keep the new build private and unqualified until both stacks pass and the private ZIP is reopened to verify the DLL and manifest. Physical input, selection, cursor stability, zoom and visual judgment remain with the owner. Preserve standalone spell saves. Keep Mass Fly isolated and defer damage and global targeting changes.
