# PR #42 correction pass · Sprint 15

**Use [v0.1.4](https://github.com/howardreith/KingmakerFlight/releases/tag/v0.1.4) for actual play.** The corrected product has offline evidence. Gameplay, restoration, physical input and visual acceptance remain open. No corrected ZIP, gameplay captures or practice saves were produced at this checkpoint.

Start with the [ten-minute playtest sheet](PRACTICE.md) and [controls](../../CONTROLS.md). In the mixed-party take, look for a moving flyer that can be box-selected with the party, redirected twice and stopped mid-climb. In combat, watch whether the actor changes direction before reaching the old height and whether the spent balance matches the height actually gained.

## Measured differences

[Raw comparison](PR42.tsv) · [measurement code](../../../tests/KingmakerFlight.Tests/ReviewComparison.cs) · [reviewed implementation](https://github.com/howardreith/KingmakerFlight/tree/84def21e8c2d6de6101ce475c1a8129737e4c36d)

The same test executable loaded one product DLL per process. These are Core measurements on a simulated body and budget. The adapters supply a continuing order, an exact source speed or a landing press when the corresponding API exists. The test cannot establish that a physical input, a real buff or a native path callback supplies that value. The game was closed.

| Measurement | Reviewed | Corrected |
|---|---:|---:|
| F1. Stationary pointer, advancing start every 50 ms, preview due at 200 ms | No | Yes |
| F1. Level redirect after 1.37 → 1.42 m ascent | Refused | Approved |
| F1. Route shortened from 4 to 3.85 m | Refused | Approved |
| F1. More expensive route or foreign height change | Refused | Refused |
| F3. Selected speed 6 m/s while generic speed is 3 m/s, height at 100 ms | 0 m | 0.0631 m |
| F3. Final height and movement time billed | 0 m, 0 s | 0.5 m, 0.083333 s |
| F4. Midpoint Y price after one 60 Hz update, up and down | Changed | Held |
| F5. 0.5 m starting balance, 0.25 m flown, independent 0.05 m debit, Flight total at contact | 0.25 m | 0.45 m |
| F5. Halfway through a 0.5 m landing, speed doubled with enough balance, Flight total at original price | 0.25 m | 0.50 m |

To repeat, build the reviewed and current revisions separately. Use the corrected `KingmakerFlight.Tests.exe --sample-pr42` in two separate build directories, each with one matching `KingmakerFlight.dll`. Check both hash lines against the [TSV](PR42.tsv). The runner uses reflection for changed method signatures. No game binaries are needed for the replay after compilation. A different compiler or checkout may produce different binaries. Record those separately.

## Findings and remaining proof

| Item | Change and offline coverage | Required observation in Kingmaker |
|---|---|---|
| F1 | `a4896fd` separates dwell from progress, records the accepted motion and rechecks the connector, price and risk. Core replay above. | Complete a climb redirect on the acting turn, including a delayed answer. Check horizontal and diagonal redirects, a stationary stick, corners, final-frame swaps, Stop, stale answers and one settlement. |
| F2 | `b5601e8` scopes duplicate clicks to one held press and its selection. The decision test distinguishes a release and a different selection. | While paused, a held duplicate must not submit, a fresh press must replace A with B, and only B may execute. Repeat with one flyer, multiple flyers and a walker. |
| F3 | `0e36441` carries the requested effect into the first speed and eligibility check. Simulated loss and speed changes interrupt without billing. | Use the actual Fly button with Wings active. Check first height, token, speed, load and balance. Dispel before the first tick. Compare Wings and generic commands. |
| F4 | `d5b5063` holds the matching motion on the press frame. Tests cover both directions, affordability and turn loss. | Press Y or Triangle unpaused in both combat and exploration. A rejected landing must leave a legal climb moving. |
| F5 | `6708bca` settles the earned remainder only at confirmed ground contact on the original turn. Tests include failed writes, transfers and changed turns. | Check low descent with a competing debit and speed change, then dispel during a paid landing. |
| F6 | `8f7a2d0` retains a display-only command for the exact protected descent. Tests cover identity and the busy decision. | Inspect the rendered slot, click refusal, drift and removal at contact for actual expiry and dispel with Wings available. |
| F7 | `11d7ba7` retains the activating click until the exact motion acquires its source. Stop, disable, late refusal and acquired landing are covered in Core. | Check the actual toggle before the first write, including pre-enabled Wings, disable, and landing after a successful launch. |
| F8 | `690b14c` associates each key receipt with its timed order. Core tests cover full price, Stop, another debit and turn loss. | Read the on-screen receipt for a one-metre rise, partial Stop, another debit and newer feedback with destinations and pilot off. |
| Guide | `e9a7263` separates the thin green height line from the neutral ring. Synthetic verdicts reject grey or wide lines. | Check normal cursor, prolonged sweep, refusal, wheel, native rectangle and redirects at matching zoom. Compare arms, garments, lean and upright recovery from two angles. |

F2, F6, F7, F8 and the guide were traced in the reviewed source. No before-and-after native reproduction is claimed for any item.

## Guarded runs still required

The [first pass](CLOSEOUT.md) records the earlier automatic denials. After the owner authorized the existing guard's protective checks, no-launch preflights reached source and package validation on the reviewed build and the corrected build with Call of the Wild. The running mod manager blocked transaction entry. The protected comparison never ran. No staging, game launch, active Flight journal, lock or reservation resulted. Keep the guard intact.

| Test group | Flight | Flight + Call of the Wild |
|---|---|---|
| Release product with comparison harness | Unrun | Unrun |
| `s15-direct-open`, `s15-formation-open`, `s15-pad-open`, `s15-pose-open` | Unrun | Unrun |
| All four `s15-turn-*` source and pilot combinations | Unrun | Unrun |
| Ordinary spell, Wings, floor and protected descent | Unrun | Unrun |
| `s15-hover-write` and `s15-hover-read` with a fresh same-stack writer ID | Unrun | Unrun |

Use the pinned DESKTOP fast-start fixture explicitly. Replay the baseline first. Respect every failure and restoration comparison. The enhanced harness uses native click handlers, injected in-game pointer and Rewired samples, one synthetic null path answer, real path callback replay, fixed pilot dice, direct key-handler calls and explicitly triggered no-check dispel rules. Ordinary cast and expiry cases are separate. A raw renderer sample cannot certify a visible result. See [validation](../../VALIDATION.md#sprint-15-movement).

## Build identities and attempts

| Source | Product SHA-256 | Harness SHA-256 |
|---|---|---|
| Release comparison `3081485` | `5c67c70482462c8bc139964a7f1d2d5c147c7bf8cf89012ca8ba751d5156f44e` | `f692b07652e34b8956270c8e5e76ad28429a1421c997708c4ae75e98ae44c9ab` |
| Reviewed `84def21` | `234b7b614c9e53b20e97b4ba0cb54d641e511dd80511b85f0d3699aea5180e75` | `d9d437664ca72e23db5474e8484c5a089b47379602352fabc8c68198051e1c86` |
| Corrections `e9a7263` | `a9fef9a2bc3318eedfa092a9056a3c6fbbfcc1e0da1d70ddbbdb736acbfcb988` | `082301be056f8f6b22ffe3522887dc6e1a2e38404fac23180813e1c92bc7c26c` |
| Extended scenarios `2406315` | `a9fef9a2bc3318eedfa092a9056a3c6fbbfcc1e0da1d70ddbbdb736acbfcb988` | `a6b2626ba4326acca7634a323367ae71ab2f507496f2a12ab8a2503d472cd4c9` |

The comparison uses the verified release product and a separate harness. The unmodified tag lacks these scenarios. The clean Windows gate returned zero for the comparison (687 behavior, 7 build, 98 lab) and both correction checkpoints (736, 7, 107). The lab totals include synthetic evidence validation.

Initial red runs failed three redirect checks, two low-landing charges, one deferred source check and one controller price check. During test development an unsupported assertion and an incorrect enum namespace prevented compilation. A synthetic pad sample used the wrong object shape. These were corrected and rerun. Original logs and all binary snapshots stay private.

The manifest remains 0.1.4 with experimental options off. Mass Fly remains isolated. Keep a separate save before learning a standalone spell. [Fall and Glitterdust investigation](RESEARCH.md) remains a test design. No damage, global targeting change or in-game 3D targeting result is included.
