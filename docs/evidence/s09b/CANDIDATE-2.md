# Sprint 09B candidate 2 · Gamepad corrections

[Draft #27](https://github.com/howardreith/KingmakerFlight/pull/27) · [Controls](../../CONTROLS.md#gamepad) · [Candidate 1 evidence](DESKTOP.md)

The owner designated Pro as independent reviewer and waived the development-controller workflow. Pro cleared the 09A candidate 3 product in #26. The closeout at `6ee833e01e46f0b171d674710a2d7d382601a421` changed only its evidence wording. Pro's review of #27 at `92cb46bec875b4cb29c004b5b31573fd5d360464` requested the four corrections below. Neither draft had a GitHub review submission at intake. No controller archive was generated. **Candidate 2 awaits Pro and owner review.**

## Source and test boundaries

The two baseline runs loaded the verified candidate 1 DLL (`7e7b4d390867b46ceab9f5344b890444ba7730204fee5a3f9cd3c8903532e192`) with additional harness instrumentation at `293bc294a14028e6dc7a33413de298c335830b15`. These are native observations independent of Pro's offline reproductions. The measured candidate 2 product was built from `6d4d8f2b3d4000f267362203019b9e27c380cfb7`. The final PR description records the gated packaging commit and comparison. The manifest remains 0.1.3. Both experiments default to off.

| Candidate 2 file | SHA-256 |
|---|---|
| Product DLL | `2e570480b76cd18aba7481fe83f219c3d75f12a18061cebe1c026cdb51f9ed12` |
| Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Runtime harness | `9e9aa7a9a3e7ab37161cfb2b699caa6f73df287a3238b62f0b6b42be70b36c92` |

The isolated fixture granted the flyer's own Wings, verified source identity and ran with the developer override off. The pad tests injected Rewired axis and button reads in gamepad mode. The product placed the cursor and initiated the flight orders. The fixture prepared selection, initiative, allowances and a successful die of 20. A targeted miss simulated a non-floor hit. The harness also invoked a native stick handler to check handover. The mouse scenarios injected product input samples and primed the step prediction. No physical controller, keyboard, wheel or mouse input is claimed. The original mouse flashing report remains open.

## F1 · Selected and spent steps

[FlightAim.Quote](../../../src/KingmakerFlight/Native/FlightAim.cs) now checks the acting turn's step state for horizontal destinations even with pilot pricing off. It runs again at commitment, including after the route callback and before any roll or move. The existing step rule gives spent counters priority over the mode switch. The pilot's vertical restriction and legacy path remain in place.

The game was in turn-based mode with the pilot off. Each pair began on a fresh flyer turn with 12 m of ordinary movement. The harness called the turn's movement modifier to set step mode. For the spent-step pair only, the harness issued a separate native setup walk with the modifier on, then restored the modifier. This verifies native turn state and does not establish how a physical controller toggles the step. The step counters are the game's own readings. This fixture reported a native step limit of 2.286 m. The separate turn fee in the pilot test is 1.524 m. The pending case selected step mode in the response hook after the original quote and A press. A new step selection there must prevent dispatch.

The turn IDs below are process-local object hashes. Each attempt also checked reference identity. Step counters are metres and seconds. Target means horizontal distance. Price is the numeric order quote even when the label shows a refusal. The A column counts Rewired reads of one press. A positive read count alone does not establish a committed order. Debit is the change in ordinary allowance. Step counters are separate.

### Candidate 1 observations

| Run | Case | Turn ID | Step on | Step m / s | Budget m | Target m | Quote m | Allowed | A reads | Orders / walks | Travel m | Height Δ m | Debit m | Rolls |
|---|---|---:|---|---|---:|---:|---:|---|---:|---|---:|---:|---:|---:|
| 231216Z | selected level | 1469595136 | yes | 0.000 / 0.000 | 12.00 | 3.867 | 3.8667 | yes | 2 | 1 / 1 | 2.1946 | 0.0000 | 0.0000 | 0 |
| 231216Z | selected + climb | 1469595136 | yes | 2.286 / 0.750 | 12.00 | 3.165 | 4.1654 | yes | 2 | 1 / 1 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 231216Z | pending level | 1985148928 | no | 0.000 / 0.000 | 12.00 | 3.165 | 3.1647 | yes | 2 | 1 / 1 | 2.0726 | 0.0000 | 0.0000 | 0 |
| 231216Z | pending + climb | 1985148928 | yes | 2.195 / 0.720 | 12.00 | 3.167 | 4.1668 | yes | 2 | 1 / 1 | 0.0914 | 0.0289 | 0.1203 | 0 |
| 231216Z | taken level | -1776227968 | no | 2.286 / 0.750 | 12.00 | 3.555 | 3.5550 | yes | 2 | 1 / 1 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 231216Z | taken + climb | -1776227968 | no | 2.286 / 0.750 | 12.00 | 3.123 | 4.1231 | yes | 2 | 1 / 1 | 0.0000 | 0.0000 | 0.0000 | 0 |

The first level attempt in each of the first two pairs consumed step movement. The climb in those pairs consequently ran with a nonzero step counter. The second pending attempt already had step mode enabled. The baseline proves an invalid dispatch, with a clean transition during the first pending attempt only. A submitted command with no travel still violates the admission rule.

### Candidate 2 observations

| Run | Case | Turn ID | Step on | Step m / s | Budget m | Target m | Quote m | Allowed | A reads | Orders / walks | Travel m | Height Δ m | Debit m | Rolls |
|---|---|---:|---|---|---:|---:|---:|---|---:|---|---:|---:|---:|---:|
| 232058Z | selected level | -805037824 | yes | 0.000 / 0.000 | 12.00 | 3.758 | 3.7583 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 232058Z | selected + climb | -805037824 | yes | 0.000 / 0.000 | 12.00 | 3.701 | 4.7008 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 232058Z | pending level | -271447424 | no | 0.000 / 0.000 | 12.00 | 3.692 | 3.6920 | yes | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 232058Z | pending + climb | -271447424 | no | 0.000 / 0.000 | 12.00 | 3.617 | 4.6166 | yes | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 232058Z | taken level | 469712384 | no | 2.286 / 0.750 | 12.00 | 3.171 | 3.1707 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 232058Z | taken + climb | 469712384 | no | 2.286 / 0.750 | 12.00 | 3.297 | 4.2967 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | selected level | 1536699264 | yes | 0.000 / 0.000 | 12.00 | 3.566 | 3.5662 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | selected + climb | 1536699264 | yes | 0.000 / 0.000 | 12.00 | 3.843 | 4.8430 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | pending level | 460770432 | no | 0.000 / 0.000 | 12.00 | 3.817 | 3.8171 | yes | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | pending + climb | 460770432 | no | 0.000 / 0.000 | 12.00 | 3.586 | 4.5860 | yes | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | taken level | -615158400 | no | 2.286 / 0.750 | 12.00 | 3.149 | 3.1493 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |
| 233859Z | taken + climb | -615158400 | no | 2.286 / 0.750 | 12.00 | 3.313 | 4.3133 | no | 2 | 0 / 0 | 0.0000 | 0.0000 | 0.0000 | 0 |

The allowance, step state and counters were sampled at A on the corrected build. All six attempts per stack retained their allowance, height and step counter. Pending previews were initially legal. Each was refused when the step became selected. The spent-step label said the character had already stepped. The mouse regressions also checked Enter on a height-edited horizontal plan after a native step.

## F2 · Landing during a glide

A Y / Triangle press checks the prior displayed height and cost, active flyer, flight, turn and current affordability. A valid press ends altitude control before the single movement tick. That tick follows verified travel, settles the existing account and interrupts the native move before the panel charges the landing. The held mouse press checks remain in the original panel path.

The test aimed a shallow 2 m change using the stick and pressed Y in flight. The table shows the metre values behind the rounded panel line. The price was sampled just before the glide tick, and again inside the landing handler. Writes are successful trajectory height writes. Candidate 1 rejected the landing because height changed between the two reads. Their end balances are sampled while the original orders were still in progress.

| Run | Direction | Shown m | At handler m | Left at Y m | Landing debit m | Glide writes before / since | Landed | Settlements | End balance m |
|---|---|---:|---:|---:|---:|---|---|---:|---:|
| 230851Z | up | 1.28654 | 1.32605 | 8.6644 | 0.00000 | 20 / 28 | no | 0 | 4.1444 |
| 230851Z | down | 1.74939 | 1.73753 | 9.1440 | 0.00000 | 17 / 28 | no | 0 | 4.5809 |
| 231911Z | up | 1.26695 | 1.26695 | 8.8975 | 1.26695 | 23 / 0 | yes | 1 | 7.5466 |
| 231911Z | down | 1.75089 | 1.75089 | 8.9892 | 1.75089 | 21 / 0 | yes | 1 | 7.1462 |
| 233657Z | up | 1.27738 | 1.27738 | 8.8790 | 1.27738 | 21 / 0 | yes | 1 | 7.4930 |
| 233657Z | down | 1.77476 | 1.77476 | 9.0250 | 1.77476 | 20 / 0 | yes | 1 | 7.1417 |

For the corrected orders starting at 12 m, the glide account reconciled independently of the panel debit. The game can finish a movement tick as the move stops. Further debit is the change after the observed panel charge through the final balance sample. The checks require no new leg, no later height write and under 0.01 m movement during the subsequent 1.2 s observation. A displacement-based cross-check allows 0.15 m for route shape and stop timing. The landing itself must agree with the displayed height within 0.002 m.

| Run | Direction | Walk m | Glide extra m | Residual m | Landing m | Further native debit m | Total m | Later writes |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 231911Z | up | 2.2918 | 0.8107 | 0.0000 | 1.2670 | 0.0839 | 4.4534 | 0 |
| 231911Z | down | 2.2617 | 0.7491 | 0.0000 | 1.7509 | 0.0921 | 4.8538 | 0 |
| 233657Z | up | 2.3767 | 0.7443 | 0.0000 | 1.2774 | 0.1086 | 4.5070 | 0 |
| 233657Z | down | 2.2497 | 0.7252 | 0.0000 | 1.7748 | 0.1086 | 4.8583 | 0 |

In the separate stationary control, landing from 2.5 m with 6 m available had to leave 3.5 m within 0.002 m. The insufficient-budget control kept the flyer at 0.5 m with 0.1 m available.

## F3 and F4 · Cancel, close and off-floor input

[PadDestinationInput](../../../src/KingmakerFlight/Core/PadDestinationInput.cs) keeps the fresh B / Circle edge independent of the neutral gate. The first press cancels. A second press with the stick at 0.70 requests closure and displays a release prompt. Flight retains the layer until neutral to avoid a leaked exploration walk. The stationary control closes with the same two presses.

[FlightPadDestinations](../../../src/KingmakerFlight/Native/FlightPadDestinations.cs) retains one editable plan while the hit is missing. It has no confirmable endpoint. It participates in the real flyer's command tracking, including the existing prediction-list, other-unit and own-command exclusions. The test injected a missing hit on the same poll as D-pad up, pressed A over the cross, then returned to a game-resolved floor point. A separate pair began with a 1.5 m plan at 0.5 m. One retained the edit and one received the game's Stop command. Hints were sampled on the cross, during a neutral search, after a red refusal and on a green quote. Only the actionable green plan offered A / Cross to fly.

| Run | Same-frame edit m | Retain m | After Stop m | Two B presses closed | Drift m | Deliberate walks |
|---|---:|---:|---:|---|---:|---:|
| 230851Z | 0.5 | 1.5 | 1.5 | no | 0.0000 | 1 |
| 231911Z | 1.5 | 1.5 | 0.5 | yes | 0.0000 | 1 |
| 233657Z | 1.5 | 1.5 | 0.5 | yes | 0.0000 | 1 |

The last column is deliberate movement through the bound native handler after release. Before the fix the harness needed a cleanup press to return input. It was excluded from the two-press result. The existing pending-route cancel and stale-callback tests still apply.

## Pilot pricing and straight controls

A separate turn on a known incoming heading tested one priced bend. The heading is a direction vector from the game's travel tracker. The harness compared the price to the displayed path plus 1.524 m, observed DC 15, no preview roll and one successful check on fresh A. The fee is the change in the bend charge counter. Native walk is the total debit less that fee. Walk variance compares this with the displayed path.

| Run | Incoming X / Z | Bend | Route m | Quote m | DC | Rolls before / after A | Fee m | Native walk m | Walk variance m | Total m | Remainder m |
|---|---|---:|---:|---:|---:|---|---:|---:|---:|---:|---:|
| 232256Z | 0.000 / -4.357 | 92.96° | 3.0420 | 4.5660 | 15 | 0 / 1 | 1.5240 | 2.9952 | -0.0468 | 4.5192 | 7.4808 |
| 232816Z | -0.000 / -4.521 | 92.93° | 3.0772 | 4.6012 | 15 | 0 / 1 | 1.5240 | 3.0322 | -0.0450 | 4.5562 | 7.4438 |

Each straight control starts with a separately verified 12 m allowance. These trips require one Flight order each. Distinct walks count native command objects for that flyer. The vertical pilot climb rolls once. Only diagonal flight uses a glide settlement.

| Stack / pilot | Order | Path m | Travel m | End height m | Error m | Quote m | Spent m | Left m | Walks | Rolls | Settlements |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Flight / off | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 | 0 |
| Flight / off | Level | 5.3627 | 5.3627 | 1.5 | 0.0000 | 5.3627 | 5.3690 | 6.6310 | 1 | 0 | 0 |
| Flight / off | Combined | 4.4830 | 4.4830 | 2.5 | 0.0000 | 5.4830 | 5.4830 | 6.5170 | 1 | 0 | 1 |
| Flight / on | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 2.0000 | 2.0000 | 10.0000 | 0 | 1 | 0 |
| Flight / on | Level | 5.2407 | 5.2407 | 1.5 | 0.0000 | 5.2407 | 5.2463 | 6.7537 | 1 | 0 | 0 |
| Flight / on | Combined | 4.3566 | 4.3566 | 2.5 | 0.0000 | 5.3566 | 5.3566 | 6.6434 | 1 | 0 | 1 |
| Flight + CotW / off | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 1.0000 | 1.0000 | 11.0000 | 0 | 0 | 0 |
| Flight + CotW / off | Level | 5.3144 | 5.3144 | 1.5 | 0.0000 | 5.3144 | 5.3303 | 6.6697 | 1 | 0 | 0 |
| Flight + CotW / off | Combined | 4.4732 | 4.4732 | 2.5 | 0.0000 | 5.4732 | 5.4732 | 6.5268 | 1 | 0 | 1 |
| Flight + CotW / on | Vertical | 0.0000 | 0.0000 | 1.5 | 0.0000 | 2.0000 | 2.0000 | 10.0000 | 0 | 1 | 0 |
| Flight + CotW / on | Level | 5.2029 | 5.2029 | 1.5 | 0.0000 | 5.2029 | 5.2102 | 6.7898 | 1 | 0 | 0 |
| Flight + CotW / on | Combined | 4.5214 | 4.5214 | 2.5 | 0.0000 | 5.5214 | 5.5214 | 6.4786 | 1 | 0 | 1 |

## Regressions and retained attempts

The original gamepad panel ran with destination controls off and the pilot on (11/11). The two 09A mouse regressions passed 20/20 each. In both, the game moved the flyer 1.3891 m during the step and a later Enter on an edited 3 m destination issued no flight order. The attack handover remained native. The focused Sprint 08 combat control passed 15/15 with both options off. It covers movement accounting when holding Wings, stopping, arriving and spending an exact budget. The historical full matrix remains evidence for its original product.

The first two attempts below expected the corrected behavior on the old product. Candidate 1 failed on the off-floor, held-stick and moving landing checks (12/16) and the step check (11/12). The server restart interrupted `20261215T231712Z-s09-pad-edges-open` on `6d4d8f2` before a scenario result. It is excluded from the counts. The Flight recovery operation reported a clean restoration and matching owner inventory. The unchanged retry was `20261215T231911Z-s09-pad-edges-open`.

The tables use UTC times from the run IDs. CotW means Call of the Wild 1.14.4c-2.1. Every completed run restored the isolated copy, matched the owner inventory and released its lock and reservation. The private game logs, fixture, packages and raw receipts remain in the lab.

| Run (UTC) | Source | Stack | Destinations | Pilot | Checks | Verdict |
|---|---|---|---|---|---:|---|
| `20261215T230851Z-s09-pad-edges-open` | `293bc29` | Flight | On | Off | 12/16 | failed |
| `20261215T231216Z-s09-pad-step-open` | `293bc29` | Flight | On | Off | 11/12 | failed |
| `20261215T231911Z-s09-pad-edges-open` | `6d4d8f2` | Flight | On | Off | 16/16 | passed |
| `20261215T232058Z-s09-pad-step-open` | `6d4d8f2` | Flight | On | Off | 12/12 | passed |
| `20261215T232256Z-s09-pad-pilot-open` | `6d4d8f2` | Flight | On | On | 19/19 | passed |
| `20261215T232439Z-s09-pad-flight-open` | `6d4d8f2` | Flight | On | Off | 18/18 | passed |
| `20261215T232617Z-s09-pad-flight-open` | `6d4d8f2` | Flight + CotW | On | Off | 18/18 | passed |
| `20261215T232816Z-s09-pad-pilot-open` | `6d4d8f2` | Flight + CotW | On | On | 19/19 | passed |
| `20261215T233019Z-s07-pad-open` | `6d4d8f2` | Flight | Off | On | 11/11 | passed |
| `20261215T233149Z-s09-destinations-open` | `6d4d8f2` | Flight | On | Off | 20/20 | passed |
| `20261215T233412Z-s09-destinations-pilot-open` | `6d4d8f2` | Flight + CotW | On | On | 20/20 | passed |
| `20261215T233657Z-s09-pad-edges-open` | `6d4d8f2` | Flight + CotW | On | Off | 16/16 | passed |
| `20261215T233859Z-s09-pad-step-open` | `6d4d8f2` | Flight + CotW | On | Off | 12/12 | passed |
| `20261215T234126Z-s08-combat-off-open` | `6d4d8f2` | Flight | Off | Off | 15/15 | passed |

## Physical acceptance

Use one unlinked flyer with Wings and enable experimental destinations. Check the [gamepad controls](../../CONTROLS.md#gamepad) on your hardware.

1. With the pilot off, select a step, aim a combined order and press A. Take the native step, then try an ordinary order again. Check that the message now describes a spent step.
2. Press Y once while climbing and once while descending. Verify landing and the remaining movement. Try again with too little movement.
3. Hold the left stick deflected, cancel and press B again. Release the stick at the closing prompt. Look for an unwanted walk before moving deliberately.
4. Edit height on a cross, return to valid ground and check that the edit survived. Repeat with Stop and check that it cleared. Inspect the fly hint on an unavailable route, a refusal and a green quote.
5. With the pilot on, fly straight, aim a right-angle turn and confirm once. Check the displayed fee and the roll count. Confirm that menus, selection and attacks still work after exit. Check mouse flashing separately with a physical pointer.
