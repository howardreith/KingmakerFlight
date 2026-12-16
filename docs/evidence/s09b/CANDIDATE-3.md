# Sprint 09B candidate 3 · landing during an order

Review [the difference from candidate 2](https://github.com/howardreith/KingmakerFlight/compare/57a8893c68dc3c29817c72690fcfe00775bf7fd8...d2432a3748f7448f39cb0ba018257b8c421ef0d2) on draft #27 above #26 `6ee833e01e46f0b171d674710a2d7d382601a421`. Pro is the independent reviewer by owner exception. Pro cleared candidate 2's four original corrections and bend pricing in the tested cases. This update awaits review. [Earlier evidence and limits](CANDIDATE-2.md) still apply.

## A landing request supersedes a waiting approval

Flight alone with the original candidate 2 product reproduced the unintended flight. At 5 m height, A requested the displayed route with 4 m left. The harness kept the game's completed path alive, withheld acceptance and recorded the pending confirmation and the new request. After one unaffordable Y it passed that same path to the saved request delegate well before the 1.5 s timeout. Candidate 2 walked 2.6831 m and spent 2.6913 m.

On candidate 3 the same flyer's waiting approval is retired in the Y poll. The message keeps both the insufficient-movement reason and the cancellation. A late callback fails the ordinary identity check. The next fresh A without Y works. With 8 m available the landing succeeds exactly once. Each row has its own starting allowance and the same live turn throughout. Distances and spending are metres.

| Build | Y | Quote m | Pending | Delay s | Searches | Orders | Walks | Markers | Landings | Rolls | Travel m | Spent m | Left m |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| C2 | refused | 2.6831 | yes | 0.2145 | 1 | 1 | 1 | 1 | 0 | 0 | 2.6831 | 2.6913 | 1.3087 |
| C2 | no Y | 2.7907 | yes | 0.1060 | 1 | 1 | 1 | 1 | 0 | 0 | 2.7907 | 2.8161 | 1.1839 |
| C2 | land | 2.7930 | yes | 0.2960 | 1 | 0 | 0 | 0 | 1 | 0 | 0.0000 | 5.0000 | 3.0000 |
| C3 Flight | refused | 2.8799 | yes | 0.2310 | 1 | 0 | 0 | 0 | 0 | 0 | 0.0000 | 0.0000 | 4.0000 |
| C3 Flight | no Y | 2.6951 | yes | 0.1107 | 1 | 1 | 1 | 1 | 0 | 0 | 2.6951 | 2.7225 | 1.2775 |
| C3 Flight | land | 2.6707 | yes | 0.2020 | 1 | 0 | 0 | 0 | 1 | 0 | 0.0000 | 5.0000 | 3.0000 |
| C3 CotW | refused | 2.7342 | yes | 0.2301 | 1 | 0 | 0 | 0 | 0 | 0 | 0.0000 | 0.0000 | 4.0000 |
| C3 CotW | no Y | 2.8016 | yes | 0.1068 | 1 | 1 | 1 | 1 | 0 | 0 | 2.8016 | 2.7612 | 1.2388 |
| C3 CotW | land | 2.8824 | yes | 0.2168 | 1 | 0 | 0 | 0 | 1 | 0 | 0.0000 | 5.0000 | 3.0000 |

For an already moving combined order a refused Y now invokes the established height-command rule. The trajectory stops writing height immediately and keeps tracking real horizontal progress until settlement. All rows begin at 5 m with 4.8 m available, aiming for 6 m. No landing price is debited.

| Build | Quote | Height at Y | End height | Later writes | Travel | Spent | Left | Landings | Settlements |
|---|---|---|---|---|---|---|---|---|---|
| C2 | 3.7603 | 5.2140 | 6.0000 | 21 | 2.7603 | 3.7603 | 1.0397 | 0 | 1 |
| C3 Flight | 3.8888 | 5.2354 | 5.2354 | 0 | 2.8888 | 3.1242 | 1.6758 | 0 | 1 |
| C3 CotW | 3.9110 | 5.2310 | 5.2310 | 0 | 2.9110 | 3.1627 | 1.6373 | 0 | 1 |

## A turn fee can change affordability

The pilot was on with a known incoming heading, a roughly right-angle turn, a 4.5 m landing and one forced successful DC 15 check. The injected Y fired at the first poll with at least 5 cm travel and more than 0.01 s of native movement, before the fee. On the old DLL the fee made landing unaffordable and the panel refused after the walk had already stopped. The second old-product trial inherited that unfinished turn, saw a continued reversal and never pressed Y. Only the tight case was observed on candidate 2.

The corrected product charges the earned turn, then checks the displayed landing against the live quote again before interrupting. At 5 m the level walk finishes. At 10 m it stops and lands once. The harness reads native walk time and speed separately and reconciles the balance to 0.002 m.

| Build | Start | Quote | At Y | Paid before Y | Fee | Walk | Landing | Spent | Left | Short of target | Rolls |
|---|---|---|---|---|---|---|---|---|---|---|---|
| C2 | 5.0000 | 4.3766 | 4.8916 | 0.0000 | 1.5240 | 0.2303 | 0.0000 | 1.7543 | 3.2457 | 2.6223 | 1 |
| C3 Flight | 5.0000 | 4.3051 | 4.9209 | 0.0000 | 1.5240 | 2.8097 | 0.0000 | 4.3337 | 0.6663 | 0.0000 | 1 |
| C3 Flight | 10.0000 | 4.3112 | 9.8781 | 0.0000 | 1.5240 | 0.1549 | 4.5000 | 6.1789 | 3.8211 | 2.6322 | 1 |
| C3 CotW | 5.0000 | 4.3067 | 4.8781 | 0.0000 | 1.5240 | 2.8172 | 0.0000 | 4.3412 | 0.6588 | 0.0000 | 1 |
| C3 CotW | 10.0000 | 4.3108 | 9.8943 | 0.0000 | 1.5240 | 0.2277 | 4.5000 | 6.2517 | 3.7483 | 2.5591 | 1 |

## Paid landings and delayed native movement

All trials begin with 12 m and no turn fees. The native walk is measured from movement time and speed. The settlement's extra includes credited progress corrections as well as vertical work. The full spend equals native walk plus settlement extra plus landing within 0.002 m. Each landing used the displayed altitude and price, with no later height write. Values are rounded here.

| Run | Leg | Shown | Height earned | Native walk | Extra | Landing | Post-panel walk¹ | Spent | Left | Later writes | Settlements |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 011858 | ascent | 1.2909 | 0.7909 | 2.6015 | 0.7870 | 1.2909 | 0.1219 | 4.6794 | 7.3206 | 0 | 1 |
| 011858 | descent | 1.7655 | 0.7345 | 2.2434 | 0.7345 | 1.7655 | 0.1219 | 4.7434 | 7.2566 | 0 | 1 |
| 012058 | ascent | 1.2683 | 0.7683 | 2.4862 | 0.7786 | 1.2683 | 0.1127 | 4.5331 | 7.4669 | 0 | 1 |
| 012058 | descent | 1.7456 | 0.7544 | 2.3526 | 0.7544 | 1.7456 | 0.1017 | 4.8526 | 7.1474 | 0 | 1 |
| 012239 | ascent | 1.2643 | 0.7643 | 2.4481 | 0.7913 | 1.2643 | 0.1219 | 4.5037 | 7.4963 | 0 | 1 |
| 012239 | descent | 1.7553 | 0.7447 | 2.3652 | 0.7447 | 1.7553 | 0.1161 | 4.8652 | 7.1348 | 0 | 1 |

¹ The native walk already includes the post-panel debit. Adding it again would count one game tick twice. The independent geometry comparison retains the 0.15 m limit. Run 011858 failed that comparison on ascent. Its two-leg route curved around a bend, while the old harness measured a straight chord of 2.4210 m against 2.6015 m of native walk. The predicted total from the debit components agreed within 0.00003 m. The final harness sums actual horizontal displacements at each poll and retains the chord alongside that measurement.

## Verification

Native inputs are injected Rewired reads. Valid floor hits, routes, movement commands, active Wings, turn budgets and settlements are native. Dice are controlled. The opening test holds a deflected stick and checks that the release prompt appears before commands arm. The other cases repeat off-floor edits and Stop, held-stick B/B, step selection and consumption, straight and charged turns, and level, vertical and combined orders. See [the preceding ledger](CANDIDATE-2.md) for the unchanged controls and physical limits.

Runs 012441 and 012651 ended while loading the Steam library, before any scenario result. Both unchanged retries passed. The first harness-only build `3801d46` failed to compile due to nullable quotes. There was no launch. Run 011213 had no funded approach after climbing to 4.5 m. The separate setup approach now receives its own budget before the measured trial. The original DLL, all measured failures, and the intermediate corrected DLL with earlier instrumentation are distinguished below. All recorded game runs restored the isolated profile and copy, verified the owner's unchanged inventory and released the lock and reservation.

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T011027Z-s09-pad-supersede-open` | 0ef66bb | Flight | 13/16 | failed |
| `20261216T011213Z-s09-pad-fee-open` | c7aea56 | Flight | 11/12 | failed |
| `20261216T011342Z-s09-pad-fee-open` | 199d116 | Flight | 12/14 | failed |
| `20261216T011545Z-s09-pad-supersede-open` | 191e757 | Flight | 16/16 | passed |
| `20261216T011724Z-s09-pad-fee-open` | 191e757 | Flight | 14/14 | passed |
| `20261216T011858Z-s09-pad-edges-open` | 191e757 | Flight | 15/16 | failed |
| `20261216T012058Z-s09-pad-edges-open` | d2432a3 | Flight | 16/16 | passed |
| `20261216T012239Z-s09-pad-edges-open` | d2432a3 | CotW | 16/16 | passed |
| `20261216T012441Z-s09-pad-supersede-open` | d2432a3 | Flight | 0/0 | incomplete |
| `20261216T012512Z-s09-pad-supersede-open` | d2432a3 | Flight | 16/16 | passed |
| `20261216T012651Z-s09-pad-fee-open` | d2432a3 | Flight | 0/0 | incomplete |
| `20261216T012728Z-s09-pad-fee-open` | d2432a3 | Flight | 14/14 | passed |
| `20261216T012914Z-s09-pad-step-open` | d2432a3 | Flight | 12/12 | passed |
| `20261216T013123Z-s09-pad-pilot-open` | d2432a3 | Flight | 19/19 | passed |
| `20261216T013318Z-s09-pad-flight-open` | d2432a3 | Flight | 18/18 | passed |
| `20261216T013508Z-s09-pad-supersede-open` | d2432a3 | CotW | 16/16 | passed |
| `20261216T013721Z-s09-pad-fee-open` | d2432a3 | CotW | 14/14 | passed |
| `20261216T013928Z-s09-pad-step-open` | d2432a3 | CotW | 12/12 | passed |
| `20261216T014158Z-s09-pad-pilot-open` | d2432a3 | CotW | 19/19 | passed |
| `20261216T014414Z-s09-pad-flight-open` | d2432a3 | CotW | 18/18 | passed |

CotW denotes Flight with Call of the Wild 1.14.4c-2.1. The pilot is on for `pad-fee` and `pad-pilot`. The destination option is enabled during the exercise, after verifying both saved defaults are off. Native source `d2432a3748f7448f39cb0ba018257b8c421ef0d2` passed the Windows gate (566 / 7 / 85, all passed). Manifest 0.1.3 SHA-256 `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7`.

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| 0ef66bb | 2e570480b76cd18aba7481fe83f219c3d75f12a18061cebe1c026cdb51f9ed12 | 8892160c077f818954bf897efb0537177609327100ef3ec5a195bef56c2716c0 |
| c7aea56 | 2e570480b76cd18aba7481fe83f219c3d75f12a18061cebe1c026cdb51f9ed12 | c9c06ff956c03ff345b8af49a068d201396535ad56558b5325fb1186ccd72fec |
| 199d116 | 2e570480b76cd18aba7481fe83f219c3d75f12a18061cebe1c026cdb51f9ed12 | 60ec8bbc8a1ae1eb8620f6750cfc4199ae08753b6d6bd5f2bbddeb789ae24a4e |
| 191e757 | eeff44e55fabcf7eb04ca36c54631eebc77c76dab26144ece08c161e7b1d5f46 | 60ec8bbc8a1ae1eb8620f6750cfc4199ae08753b6d6bd5f2bbddeb789ae24a4e |
| d2432a3 | eeff44e55fabcf7eb04ca36c54631eebc77c76dab26144ece08c161e7b1d5f46 | 5c742605d5689d39af7e601b752ca4fb6cae829ce323f610f90aa5f622876eaa |

## Physical review

Hold D-pad right with the stick off centre. Release it and aim. Try Y immediately after confirming a floor destination with less movement than your current altitude, then try a fresh order. Check the cancellation and lack of a stale green marker. Check a mid-climb Y and B/B while still aiming. Physical delivery, controller feel and the original mouse flashing report remain open.
