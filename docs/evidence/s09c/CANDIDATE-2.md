# Sprint 09C candidate 2 · Flight controls and movement accounting

For Pro and owner review on [#28](https://github.com/howardreith/KingmakerFlight/pull/28). Includes the reviewed #27 controller changes. Both options default off, version 0.1.3. [Changes since candidate 1](https://github.com/howardreith/KingmakerFlight/compare/d014665d136ad0b999a878e880e94155470640cf...26647c1f9060a451cbe7b136ca03970b72c49ca6) · [Native source](https://github.com/howardreith/KingmakerFlight/tree/26647c1f9060a451cbe7b136ca03970b72c49ca6) · [Physical checklist](PLAYTEST-2.md) · [Candidate 1](CANDIDATE-1.md).

**22 passing combinations, 335 checks.** The Windows gate on `26647c1f9060a451cbe7b136ca03970b72c49ca6` passed 578 behavior tests, 7 build-input checks and 85 transaction checks. Pro remains the independent reviewer under the owner exception. This is developer testing and self-review. Physical acceptance is open.

| Source artifact | SHA-256 |
|---|---|
| Product | `9b1fe5dee61f429020933ac25b5efa7eea2cc82cb55c2d32e16497ed648552a4` |
| Manifest | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Harness | `345e6f2fd60b23c3f2e8db574b88e2a5c2497603510353257229ee826d5ded68` |
| Gate log | `1eefa29dce4b9a3dc3f59682d498aaf6830df5a2f112b85b96c86425d5fb4880` |

**Tester warning.** In separate [indoor evidence](https://github.com/howardreith/KingmakerFlight/blob/04b1b0912ae1f7e79eba647fb8d8b803df045475/docs/research/KF-RESEARCH-01-INDOOR.md) on the earlier DLL, movement under VT6 changed the flyer's support surface with both switches off. Release followed an induced placement. Natural landing recovery is unknown. Stay on open ground for this trial. No indoor changes or clearance claims in this candidate.

## First Ctrl + wheel after travel

On a real game turn, the flyer with active Wings executed a native level order. The harness supplied pointer coordinates and kept a single world hit unchanged from early in the move through the first edit. The same generation had to survive until the flight ended. The three readings are in motion, stopped before the detent and after editing to 1.5 m. A point exactly 0.5 m away qualifies as vertical. The radius column measures horizontal distance to the freshly snapped point. Orders and walks count only the fresh Enter after editing. Units are metres. IDs are UTC on 16 December 2026.

| Product, stack, UTC | Hit | Radius m | Vertical | Generation | Edited sequence | Allowed | Orders | Walks | End height | Spent |
|---|---|---|---|---|---|---|---|---|---|---|
| C1 Flight 151256 | leave radius | 0.0536 → 3.1917 → 3.1917 | yes → yes → yes | 11 → 11 → 11 | VerticalOnly | no | 0 | 0 | 0.5000 | 0.0000 |
| C1 Flight 151256 | enter radius | 3.2642 → 0.4800 → 0.4800 | no → no → no | 13 → 13 → 13 | Diagonal | yes | 1 | 1 | 1.2349 | 1.2149 |
| C2 Flight 152534 | leave radius | 0.0296 → 3.1947 → 3.1947 | yes → yes → no | 11 → 11 → 12 | Diagonal | yes | 1 | 1 | 1.5000 | 4.1947 |
| C2 Flight 152534 | enter radius | 3.2537 → 0.4800 → 0.4800 | no → no → yes | 14 → 14 → 15 | VerticalOnly | yes | 1 | 0 | 1.5000 | 1.0000 |
| C2 CotW 152810 | leave radius | 0.0193 → 3.2435 → 3.2435 | yes → yes → no | 11 → 11 → 12 | Diagonal | yes | 1 | 1 | 1.5000 | 4.2435 |
| C2 CotW 152810 | enter radius | 3.3808 → 0.4800 → 0.4800 | no → no → yes | 14 → 14 → 15 | VerticalOnly | yes | 1 | 0 | 1.5000 | 1.0000 |

The two C1 failures used the original DLL with new observation code. A legitimate busy refusal in motion changed to a stale “moved off that point” after leaving the radius. Entering it produced an unwanted diagonal. Candidate 2 resolves the first detent against the current flyer and reuses only an equivalent column and ground node. Both directions now replace the stale generation, spend nothing on edit and confirm one order. The inside case spends 1 m without a walk. The unchanged-hit sweeps below retained their route. Page-key anchoring, later edits and fresh route approval use the existing path. The offline boundary test also crosses 0.4999 ↔ 0.5001 m.

[Hit, snap, origin, actual pin, vertical flag, route, quote and label for each sample](COLUMN-SAMPLES.json). The vertical flag is read directly from the aim state even while a refusal masks the sequence. The harness supplies the hit at the product boundary. Physical pointer tracking remains unverified.

## Ordinary Stop

[Offline replay, method fixture and 28 measurements](SETTLEMENT-REPLAY.md). Against identical readings the original ordinary descent paid 2.56930 m instead of 2.65380 m, and the climb paid 10.61550 m instead of 10.65362 m. The held and superseded controls paid the full amount. Candidate 2 pays the full earned base in all three states. No second settlement. These exact shortages are synthetic.

The old conditional restricted payment of outstanding verified travel to holds and height supersession. Flight now uses the same production decision for all three. It takes the confirmed distance and the last written height fraction, deducts walk time and earlier payments, and collects only the uncovered portion on the acting flyer's original turn. Speed change, insufficient funds, actor, turn and duplicate-settlement tests are in the replay. No change to step bounds, displacement guards, fees or movement permissions.

### Native interruptions

The harness ran the updated detour test against both DLLs. Off-pilot orders climb or descend 2 m. The pilot-on descent is shallow and has zero vertical extra. The detour has a 5.0044 m route with a separately charged 1.524 m pilot bend and one DC 15 roll. The harness sets a fresh 12 m allowance between completed trials. The Stop fires before the next poll midway or at the exact interior waypoint. The harness records the actual projected distance along the approved route and delivered height, without granting the unwritten final height step.

Base earned is the measured distance plus the delivered fraction of the applicable vertical extra. Paid base is `walked + charged + arrivalWalk` at interruption, excluding the fee. Every adequately funded, unchanged-speed result must be within 2 mm on the short side, independent of the later tick. A zero residual alone says nothing about shortfall. Figures rounded to 4 decimals.

| Build, stack, UTC | Stop | Along | Height | Earned | Walk paid | Extra paid | Walk top-up | Paid − earned | Residual |
|---|---|---|---|---|---|---|---|---|---|
| C1 Flight 151630 | pilot-down | 2.6538 | 1.4620 | 2.6538 | 2.6820 | 0.0000 | 0.0000 | 0.0282 | 0.0000 |
| C1 CotW 151804 | pilot-down | 2.6538 | 1.4733 | 2.6538 | 2.7143 | 0.0000 | 0.0000 | 0.0605 | 0.0000 |
| C1 Flight 152000 | stop | 2.5867 | 1.4898 | 3.5766 | 2.6345 | 0.9421 | 0.0000 | 0.0000 | 0.0000 |
| C1 Flight 152000 | waypoint | 2.6538 | 1.5356 | 3.6894 | 2.7541 | 0.9937 | 0.0000 | 0.0584 | 0.0000 |
| C1 Flight 152000 | stop-down | 2.5890 | 1.5134 | 3.5757 | 2.6108 | 0.9649 | 0.0000 | 0.0000 | 0.0000 |
| C1 Flight 152000 | waypoint-down | 2.6538 | 1.4729 | 3.6809 | 2.7076 | 0.9907 | 0.0000 | 0.0174 | 0.0000 |
| C2 Flight 153106 | stop | 2.5940 | 1.4882 | 3.5821 | 2.5825 | 0.9997 | 0.0000 | 0.0001 | 0.0000 |
| C2 Flight 153106 | waypoint | 2.6538 | 1.5321 | 3.6859 | 2.7164 | 0.9755 | 0.0000 | 0.0060 | 0.0000 |
| C2 Flight 153106 | stop-down | 2.5870 | 1.5103 | 3.5767 | 2.6214 | 0.9553 | 0.0000 | -0.0000 | 0.0000 |
| C2 Flight 153106 | waypoint-down | 2.6538 | 1.5028 | 3.6510 | 2.6055 | 1.0456 | 0.0000 | 0.0001 | 0.0000 |
| C2 CotW 153305 | stop | 2.5923 | 1.4902 | 3.5825 | 2.6298 | 0.9527 | 0.0000 | -0.0000 | 0.0000 |
| C2 CotW 153305 | waypoint | 2.6538 | 1.5388 | 3.6926 | 2.6542 | 1.0860 | 0.0000 | 0.0476 | 0.0472 |
| C2 CotW 153305 | stop-down | 2.5792 | 1.5179 | 3.5613 | 2.5912 | 0.9701 | 0.0000 | 0.0000 | 0.0000 |
| C2 CotW 153305 | waypoint-down | 2.6538 | 1.4689 | 3.6849 | 2.6490 | 1.0795 | 0.0000 | 0.0436 | 0.0435 |
| C2 Flight 153527 | pilot-down | 2.6538 | 1.4602 | 2.6538 | 2.7009 | 0.0000 | 0.0000 | 0.0471 | 0.0000 |
| C2 CotW 153702 | pilot-down | 2.6538 | 1.4627 | 2.6538 | 2.6654 | 0.0000 | 0.0000 | 0.0116 | 0.0000 |

### Final turn balance

The later tick is the separate increase in the turn's native movement time after Stop, converted at unchanged speed. It can already appear by the settlement poll. Each ending balance must reconcile with paid base, bends and that tick. One player order, one settlement, no extra leg or height write after Stop in each row. The two completed off-pilot directions also passed. [Stop observations and paths](STOP-SAMPLES.json).

| UTC | Stop | Quote | Paid base | Bends | Later walk | Spent | Left | Final excess | Legs | Rolls |
|---|---|---|---|---|---|---|---|---|---|---|
| 151630 | pilot-down | 6.5284 | 2.6820 | 1.5240 | 0.0000 | 4.2060 | 7.7940 | 0.0282 | 2 | 1 |
| 151804 | pilot-down | 6.5284 | 2.7143 | 1.5240 | 0.0000 | 4.2383 | 7.7617 | 0.0606 | 2 | 1 |
| 152000 | stop | 7.0044 | 3.5766 | 0.0000 | 0.1003 | 3.6768 | 8.3232 | 0.1003 | 2 | 0 |
| 152000 | waypoint | 7.0044 | 3.7478 | 0.0000 | 0.0000 | 3.7477 | 8.2523 | 0.0583 | 2 | 0 |
| 152000 | stop-down | 7.0044 | 3.5757 | 0.0000 | 0.1214 | 3.6971 | 8.3029 | 0.1214 | 2 | 0 |
| 152000 | waypoint-down | 7.0044 | 3.6983 | 0.0000 | 0.0000 | 3.6983 | 8.3017 | 0.0174 | 2 | 0 |
| 153106 | stop | 7.0044 | 3.5822 | 0.0000 | 0.0949 | 3.6770 | 8.3230 | 0.0949 | 2 | 0 |
| 153106 | waypoint | 7.0044 | 3.6919 | 0.0000 | 0.0000 | 3.6919 | 8.3081 | 0.0060 | 2 | 0 |
| 153106 | stop-down | 7.0044 | 3.5767 | 0.0000 | 0.0871 | 3.6638 | 8.3362 | 0.0871 | 2 | 0 |
| 153106 | waypoint-down | 7.0044 | 3.6511 | 0.0000 | 0.0000 | 3.6510 | 8.3490 | 0.0000 | 2 | 0 |
| 153305 | stop | 7.0044 | 3.5825 | 0.0000 | 0.1008 | 3.6834 | 8.3166 | 0.1008 | 2 | 0 |
| 153305 | waypoint | 7.0044 | 3.7402 | 0.0000 | 0.0000 | 3.7403 | 8.2597 | 0.0477 | 2 | 0 |
| 153305 | stop-down | 7.0044 | 3.5613 | 0.0000 | 0.0868 | 3.6481 | 8.3519 | 0.0868 | 2 | 0 |
| 153305 | waypoint-down | 7.0044 | 3.7285 | 0.0000 | 0.0000 | 3.7284 | 8.2716 | 0.0435 | 2 | 0 |
| 153527 | pilot-down | 6.5284 | 2.7009 | 1.5240 | 0.0000 | 4.2249 | 7.7751 | 0.0471 | 2 | 1 |
| 153702 | pilot-down | 6.5284 | 2.6654 | 1.5240 | 0.0000 | 4.1894 | 7.8106 | 0.0116 | 2 | 1 |

For the four C2 halfway Stops, later movement was 0.0868–0.1008 m. C1 in the new off-pilot comparison recorded 0.1003 and 0.1214 m. At C2 waypoints there was no later movement tick. The largest measured base excess there was 0.0476 m, including cases where earlier debits already exceeded the geometry. In all four pilot cases the engine covered the horizontal distance before settlement. No additional walk debit was needed in these native cases. Thus there is no observed increase from the new debit in these samples, and no native demonstration of the exact synthetic shortfall. The effect of a shortfall coinciding with a later tick remains unobserved. Nothing was refunded. The earlier [0.0608 m overpayment and 0.0982 / 0.0712 m later ticks](https://github.com/howardreith/KingmakerFlight/blob/d014665d136ad0b999a878e880e94155470640cf/docs/evidence/s09c/CANDIDATE-1.md#L203-L220) remain recorded. Earlier terrain and small displacement limits remain in force. Pre-start shift remains unobserved.

### Held Stop controls

An injected Wings hold spans Stop and settlement. Each row used the original turn, one move and one settlement before release. Exact allowance and held-arrival checks remain separate.

| Build, stack, UTC | Pilot | Start | Quote | At Stop | Rise | Later tick | Expected | Spent | Left |
|---|---|---|---|---|---|---|---|---|---|
| C2 Flight 154328 | off | 9.0500 | 9.0000 | 7.8285 | 0.9401 | 0.1219 | 8.8905 | 8.8905 | 0.1595 |
| C2 CotW 154556 | off | 9.0500 | 9.0000 | 7.7599 | 0.9304 | 0.1044 | 8.7946 | 8.7946 | 0.2554 |
| C2 Flight 154845 | on | 9.0500 | 9.0000 | 7.8500 | 0.9396 | 0.0587 | 8.8483 | 8.8483 | 0.2017 |
| C2 CotW 155123 | on | 9.0500 | 9.0000 | 7.8633 | 0.9319 | 0.1188 | 8.9140 | 8.9140 | 0.1360 |

## Captions and input

A fresh sample requires an in-bounds rectangle of positive width and height painted in the current or immediately preceding game frame. A marker may first return before the label repaints. A stale rectangle then earns no credit. Later stale or invalid rectangles fail the phase. Each expected phase needs positive fresh coverage. The off-floor pad cross has no destination caption. Offline tests reject empty, stale, missing, zero-size and out-of-bounds evidence.

| UTC | Sweep | Phases | Fresh / visible | Stable green | False red | New searches | Genuine red | Recovery | Unity span px |
|---|---|---|---|---|---|---|---|---|---|
| 152534 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 152534 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 152534 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 152534 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 152810 | drag-open | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 21 | 0.0000 |
| 152810 | wheel-open | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 152810 | drag-turn | 10/10 | 284/286 | 168/168 | 0 | 0 | 22 | 22 | 0.0000 |
| 152810 | wheel-turn | 10/10 | 288/288 | 168/168 | 0 | 0 | 19 | 19 | 0.0000 |
| 153859 | pad-open | 9/9 | 311/312 | 168/168 | 0 | 0 | 23 | 51 | 0.0000 |
| 153859 | pad-turn | 9/9 | 303/306 | 168/168 | 0 | 0 | 23 | 45 | 0.0000 |
| 154103 | pad-open | 9/9 | 311/312 | 168/168 | 0 | 0 | 23 | 52 | 0.0000 |
| 154103 | pad-turn | 9/9 | 302/305 | 168/168 | 0 | 0 | 23 | 43 | 0.0000 |

All 116 expected phases had usable caption evidence. 3515 of 3531 visible marker frames had a fresh valid rectangle. The other 16 were reacquisitions. [Counts by phase](CAPTION-COVERAGE.json). Marker state is a drawn-state diagnostic. Rectangles measure GUI placement. Neither establishes physical input or pixel-level visibility. The 2,016 stable marker samples were green and genuine refusals recovered. No extra horizontal searches during stable edits. Unity pointer span was 0 px. Drag uses legacy controls. The wheel and pad sweeps use destinations. Mouse samples were injected at the product boundary and pad samples at the game input layer. Real delivery and flashing remain owner checks.

## Attempts and build identities

The first four attempts ran the candidate 1 DLL with measurement changes. 151256 failed both moving-hit cases as expected. The two pilot descents and the Flight-only comparison without the pilot passed. The remaining 24 attempts used candidate 2. Two launches (152455 and 161437) failed to load the Steam library before producing any runtime result. The isolated copy and reservation were verified clean before one same-build retry of each. Both retries passed. Startup cause unresolved.

Both stacks passed refused-Y supersession (4 m retained with no order, movement or roll) and moving landing in both directions (one settlement each). The level, vertical, combined, stale callback and handover checks passed with the pilot off and on. Each standard combined order cost 7.0000 m on a 7 m quote. Legacy pad and steady aim ran on Flight alone. The latter posted 300 moves to the game window with 0 px observed Unity motion. Full physical comparison remains open.

28 native attempts including baseline, failed and incomplete runs. 25 passed, 1 failed, 2 incomplete. 0/0 means no runtime result. The guarded Flight fixture and exact staged mod selection were checked on each completed trial. CotW means Call of the Wild 1.14.4c-2.1. Each receipt confirmed protected inventories, clean copy, restored parameters, released lock and released reservation. No owner installation or save was used for play.

| Native run (UTC) | Source | Stack | Checks | Verdict |
|---|---|---|---|---|
| `20261216T151256Z-s09-destinations-preview-open` | b6efda8 | Flight | 10/12 | failed |
| `20261216T151630Z-s09-destinations-corner-pilot-open` | 6e7ced1 | Flight | 9/9 | passed |
| `20261216T151804Z-s09-destinations-corner-pilot-open` | 6e7ced1 | CotW | 9/9 | passed |
| `20261216T152000Z-s09-destinations-corner-open` | 6e7ced1 | Flight | 19/19 | passed |
| `20261216T152455Z-s09-destinations-preview-open` | 26647c1 | Flight | 0/0 | incomplete |
| `20261216T152534Z-s09-destinations-preview-open` | 26647c1 | Flight | 12/12 | passed |
| `20261216T152810Z-s09-destinations-preview-open` | 26647c1 | CotW | 12/12 | passed |
| `20261216T153106Z-s09-destinations-corner-open` | 26647c1 | Flight | 19/19 | passed |
| `20261216T153305Z-s09-destinations-corner-open` | 26647c1 | CotW | 19/19 | passed |
| `20261216T153527Z-s09-destinations-corner-pilot-open` | 26647c1 | Flight | 9/9 | passed |
| `20261216T153702Z-s09-destinations-corner-pilot-open` | 26647c1 | CotW | 9/9 | passed |
| `20261216T153859Z-s09-pad-preview-open` | 26647c1 | Flight | 13/13 | passed |
| `20261216T154103Z-s09-pad-preview-open` | 26647c1 | CotW | 13/13 | passed |
| `20261216T154328Z-s08-combat-off-open` | 26647c1 | Flight | 15/15 | passed |
| `20261216T154556Z-s08-combat-off-open` | 26647c1 | CotW | 15/15 | passed |
| `20261216T154845Z-s08-combat-open` | 26647c1 | Flight | 14/14 | passed |
| `20261216T155123Z-s08-combat-open` | 26647c1 | CotW | 14/14 | passed |
| `20261216T155421Z-s09-pad-supersede-open` | 26647c1 | Flight | 16/16 | passed |
| `20261216T155627Z-s09-pad-supersede-open` | 26647c1 | CotW | 16/16 | passed |
| `20261216T155846Z-s09-pad-edges-open` | 26647c1 | Flight | 16/16 | passed |
| `20261216T160044Z-s09-pad-edges-open` | 26647c1 | CotW | 16/16 | passed |
| `20261216T160305Z-s09-destinations-open` | 26647c1 | Flight | 21/21 | passed |
| `20261216T160547Z-s09-destinations-open` | 26647c1 | CotW | 21/21 | passed |
| `20261216T160850Z-s09-destinations-pilot-open` | 26647c1 | Flight | 21/21 | passed |
| `20261216T161133Z-s09-destinations-pilot-open` | 26647c1 | CotW | 21/21 | passed |
| `20261216T161437Z-s07-pad-open` | 26647c1 | Flight | 0/0 | incomplete |
| `20261216T161516Z-s07-pad-open` | 26647c1 | Flight | 11/11 | passed |
| `20261216T161703Z-s08-aim-steady-open` | 26647c1 | Flight | 12/12 | passed |

| Commit | DLL SHA-256 | Harness SHA-256 |
|---|---|---|
| b6efda8 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 39d7343f537139543f549e518e21a4ea6e807b4156b89a4cb50d17b6676d2d8c |
| 6e7ced1 | e307a125ef29ed6fa83edbcc1871d624cf0003b149fee64890788f2c960ccf0c | 5c915977ee0a7b69c567261cb5fd1ec0a4c54428cf77dc8235f740f27664a97f |
| 26647c1 | 9b1fe5dee61f429020933ac25b5efa7eea2cc82cb55c2d32e16497ed648552a4 | 345e6f2fd60b23c3f2e8db574b88e2a5c2497603510353257229ee826d5ded68 |
