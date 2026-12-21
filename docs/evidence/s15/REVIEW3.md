# Sprint 15 · PR #42 review 3

**Draft. Keep v0.1.4 for play.** On December 21 the Flight guard still found the standalone Unity Mod Manager. No Kingmaker process was started by this pass. There are no new game run IDs, gameplay balances, matched clips or qualified practice ZIP.

[Reviewed head](https://github.com/howardreith/KingmakerFlight/tree/6464b889ac6e3b0991cb0c89ed65d9e2bb48489a) · [Correction diff](https://github.com/howardreith/KingmakerFlight/compare/6464b889ac6e3b0991cb0c89ed65d9e2bb48489a...91fb540ab856f6f7c49baaad2d540078135bce6e) · [Earlier findings](REVIEW2.md) · [Practice sheet](PRACTICE-R3.md)

## Findings

| Case | Change | Evidence still needed |
|---|---|---|
| S1 · reversing a paid climb or descent | [9dbd236](https://github.com/howardreith/KingmakerFlight/commit/9dbd2361fa148a4cd8cde5158415acedf9fc3db0) offers review on the exact moving order. The vertical tick validates ownership, rate and balance before holding the easing clock and debit. An independent hold stays independent. The cost rounding allowance remains 0.001 m. | A real D-pad edit and a fixed Ctrl mark 3 m away, in each direction. Check height during the offer and both settlements. |
| Default outbound click | [a47644d](https://github.com/howardreith/KingmakerFlight/commit/a47644dd57601125900ff17a9b25d8d0278f6627) observes a single acting flyer’s ordinary ground click from rest. Only the resulting player walk on that command list, turn and flight can qualify. Simulation, Shift step, AI and forced movement are excluded. The original walk remains Kingmaker’s command. | Prove the walk is running with zero Flight legs before the Ctrl redirect. Observe the reversal at a different height before arrival. |
| S2 · verification deadline | [85520f8](https://github.com/howardreith/KingmakerFlight/commit/85520f86607fb8cea2ebf0eaa16e4ff5fae7a50a) checks elapsed time and the callback timestamp before retries, route refresh and approval. Expiry invalidates that search generation and ends its hold. A paused order receives a fresh verification on resume. Pure vertical orders have no route deadline. | Deliver the matching answer before and after the deadline. Withhold it across the next poll for an untaken route. Require the original walk to resume without retry, approval, roll or renewed hold. |

## What was reproduced offline

The reviewed implementation recognized the vertical order but offered review only for a walk. In the [replay](REVERSAL.tsv) an unpaused Wings order starts at 2 or 4 m and is sampled at 3 m. The opposite edit targets the starting height. Allow one movement frame per answer and 200 ms to read the new offer. The 3 m horizontal route adds 3 m to all four prices.

| 60 fps, vertical only | First display | First answer | Second display | Second answer | Decision |
|---|---:|---:|---:|---:|---|
| Rising, reviewed | 1.000000 | 1.037492 | 1.470336 | 1.503562 | Refused |
| Rising, corrected | 1.000000 | 1.037492 | 1.037492 | 1.037492 | Accepted |
| Descending, reviewed | 2.000000 | 2.149875 | 3.675375 | 3.757000 | Refused |
| Descending, corrected | 2.000000 | 2.149875 | 2.149875 | 2.149875 | Accepted |

All 12 reviewed second approvals failed at 24, 60 and 144 fps. All 12 corrected second approvals passed with zero extra spend during review. A separate calculation using the cubic easing curve matched all 144 values within 0.000001 m. The [offline script](../../../scripts/Measure-VerticalRedirect.ps1) calls each build’s actual motion fixture, price, review window and approval logic. It supplies the continuing owner, route length and offer policy from the source trace. Unity input, callback scheduling, the native agent, actual frame rate and animation are unobserved. Run in separate Windows PowerShell processes with each corresponding DLL and runner in one directory.

```powershell
.\scripts\Measure-VerticalRedirect.ps1 -Directory $reviewed -ProductHash $oldDll -RunnerHash $oldRunner -Offer WalkOnly
.\scripts\Measure-VerticalRedirect.ps1 -Directory $corrected -ProductHash $newDll -RunnerHash $newRunner -Offer ExactOrder
```

For S2, the reviewed route window accepted the matching generation and the first untaken attempt was eligible for retry. In a source trace with a 1.50 s deadline, a 1.51 s callback clears waiting before a 1.52 s mouse poll. The old poll checked only waiting and serviced the search first. The new offline regression rejects both the delayed callback and the unanswered retry, permits a fresh request and rejects an obsolete generation. This is a timing trace and boundary test. No delayed native callback has been observed.

## Verification record

Clean source, harness and regression checkpoint `91fb540ab856f6f7c49baaad2d540078135bce6e`. The Windows gate passed 743 behavior, 7 build and 107 laboratory checks. The gate log SHA-256 is `167e42b1c8250c013240235c49c1e56b917ff225966db68ac22b81b77492897e`. All five intermediate builds passed their behavior suites. An edit stopped at a shifted line number before compilation. The partial change was inspected and completed. A read-only remote lookup failed at sandbox TLS setup, then succeeded through approved access. Neither event entered a game transaction.

| SHA-256 | Reviewed 6464b88 | Corrected 91fb540 |
|---|---|---|
| Product | `3cf8b68507e6b9a245ab5d492bb6bc6ea1902a6ba5f1c133f32707e71c18dcd4` | `afd361587113e6101f54af9641bf3e28342561559424dbf88ee1ece742652f59` |
| Runtime harness | `8b161284f72455b9fc7a46dda9ae1b2ec2c6b6f808672a878c1b8a84a3d39408` | `7a648c4dcc30905df8ee11af8cf57b50c114526c5123460273f28850446d0690` |
| Offline runner | `8800d7e331cbcd1fec41e21ac2eda10187e090fc517c6832ad2cab7160799902` | `30ba4134063a3a5ebd4235b34e917639914d5ae039002ef422c70381a84fa7af` |

The v0.1.4 archive was reopened. ZIP `8e88621a02b7940f152ae69efad152b3de8f4e0ced2f98f303a59f8f01b7b65c`, product `5c67c70482462c8bc139964a7f1d2d5c147c7bf8cf89012ca8ba751d5156f44e` and manifest `dfa7bd7c44bbe236eebc71d2e1c423b646f5403f9b2b8d7569e38e6cbd215ac1` matched. The [comparison worktree](https://github.com/howardreith/KingmakerFlight/compare/0d265ac85cb9062cdcfe38257feba6e81fe06293...3081485ffc41e0ae073a7c2b3c992ed11c5e36dc) preserves that product and uses a separate compatible harness `f692b07652e34b8956270c8e5e76ad28429a1421c997708c4ae75e98ae44c9ab`.

The release control comparison, [vertical samples](MOTION.tsv), [inventory](AIRBORNE.tsv), [earlier controls](PR42.tsv) and [horizontal handoff](HANDOFF.tsv) replayed without a behavioral delta from the prior corrections. The [new verifier](../../../scripts/runtime/FlightLab.Common.ps1) also rejected synthetic changes to command identity, delay, partial and final debits, held height, settlement count, retry, resumption and roll count.

## Native work still open

The static disposable copy identity, empty mod staging, loader parameters, pinned DESKTOP fixture and Call of the Wild roster passed. The reservation, Flight lock and active journal were absent. The occupied lane prevented a fresh protected comparison, launch and post-run restoration check. The [previous attempts](CORRECTIONS.md#guarded-runs-still-required) remain on record.

Once the lane is clear, run the full protected no-launch preflight, then the release comparison and [Sprint 15 matrix](../../VALIDATION.md#sprint-15-movement) with `-Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`. Preserve every failure and verify protected continuity and release after every transaction.

- On Flight alone and with pinned Call of the Wild, run direct, formation, pad, pose and all four Wings and Fly turns. The [vertical trials](../../../tools/RuntimeHarness/VerticalReversalScenario.cs) use injected Rewired reads and resolved ground clicks. The [default walk trials](../../../tools/RuntimeHarness/RedirectScenario.cs) retain an actual callback and move only the pending click’s deadline to model a long frame.
- All R1–R5 and earlier native checks remain open, including paused formation replacement, pilot risk, early and submitted Wings cancellation, movement receipts, ordinary Fly with Wings, floor protection, expiry, dispel during landing and both protected descent cases. Include `s13-fly-descent-open` and `s13-fly-descent-turn-open`. Pair `s15-hover-write` with `s15-hover-read`. Use a fresh 1.37 m hover writer and cold reader per stack.
- Keep clips, saves, inventories and any builds private. Physical input, cursor flashing, wheel zoom, drag feel, costume clearance, arm motion, upright stops and restart acceptance remain with the owner. Keep Mass Fly isolated and preserve pre-spell saves.
