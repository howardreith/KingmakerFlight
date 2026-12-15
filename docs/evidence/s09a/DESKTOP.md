# DESKTOP destination-controls qualification

## Candidate 3 corrections

The Windows lab exercised clean commit `2d3c5f66c1e2cbb0ea5b88f193afb4089746590f`. The product SHA-256 was `68936b0832a629f87c6231614abbebb02e555d5d642527a19d92a364a6de7464` and the harness SHA-256 was `a3a54ed510dec943e66dee0ee30c12a548df5de77e6ef224decec72ffab598af`. Both options were off at load. The destination scenarios used the controls with the pilot setting indicated below. Each run used the actor’s own active Wings and the isolated disposable fixture.

### Reproduction on candidate 2

Flight alone, pilot off, `20261215T132112Z-s09-destinations-open` at `ea47de9` passed 15/19. The harness added checks to the candidate 2 product `b46f9b2bf6310cef46911e901dfb756586453006b8c0f2ecba337cf1928b11e8`. The original failed receipt is retained.

- The original Page reader handled one press from the ground. The flyer took off to 0.5 m, and a second 1.5 m preview survived release. Enter committed that climb.
- Moving 20 pixels from the 4 m hover to the 6 m point while scrolling kept generation 10. It quoted 5.00 m, spent 5.0000 m and finished 2.00 m short. Moving from the flyer’s own point produced a vertical plan.
- The next frame after an accepted exploration click had both a confirmation and a red busy preview. The recording and live marker probes agree. The first harness also sampled the endpoint 3.577 m short while the order was running. That left the height hint obscured by the busy refusal. The revised probe waits for the movement and marker to finish before checking the hint.

### Focused results

| Run (UTC) | Stack | Pilot | Checks | A → B generation | Quote / spend (m) | Endpoint error (m) | B orders / moves |
|---|---|---|---|---|---|---|---|
| `20261215T132645Z` | Flight | Off | 20/20 | 8 → 9 | 7.00 / 7.00001 | 0.0000 | 1 / 1 |
| `20261215T132907Z` | Flight | On | 20/20 | 8 → 9 | 7.00 / 7.00001 | 0.0000 | 1 / 1 |
| `20261215T133130Z` | Flight + Call of the Wild | Off | 20/20 | 8 → 9 | 7.00 / 7.00001 | 0.0000 | 1 / 1 |
| `20261215T133415Z` | Flight + Call of the Wild | On | 20/20 | 8 → 9 | 7.00 / 7.00001 | 0.0000 | 1 / 1 |

A was a 4 m level hover. B was a 6 m destination rising from 0.5 to 1.5 m. The same sample moved the pointer 20 pixels and applied the first Ctrl + wheel detent. Each run showed a fresh allowed quote for B. The harness retained the original completion delegate for A and invoked it again with a synthetic duplicate answer after B was displayed. Flight counted the discarded answer, retained the quote and flew once on Enter. Starting over the flyer also produced a combined plan at B.

The separate Escape, selection, inventory and ability-targeting tests withheld acceptance and measured retirement of each pending plan. Those tests suppress the call to the acceptance method. Only the moving-detent regression replayed a completion delegate.

| Run (UTC) | Takeoff / next preview (m) | Orders on first Enter | Next frame after level click | Deliberate new aim | Exploration endpoint error (m) | Fallback PageUp / PageDown (m) |
|---|---|---|---|---|---|---|
| `20261215T132645Z` | 0.5 / 1.5 | 0 | Confirmation only | Busy | 0.0281 | 1.5 / 0.5 |
| `20261215T132907Z` | 0.5 / 1.5 | 0 | Confirmation only | Busy | 0.0004 | 1.5 / 0.5 |
| `20261215T133130Z` | 0.5 / 1.5 | 0 | Confirmation only | Busy | 0.0458 | 1.5 / 0.5 |
| `20261215T133415Z` | 0.5 / 1.5 | 0 | Confirmation only | Busy | 0.0436 | 1.5 / 0.5 |

The PageUp reader and destination reader ran in normal host order with the same injected key-down. The harness substituted the Unity Page key reads in the original reader and supplied the matching product sample to aim. The first key took off during free exploration with no extra roll or pending climb. Enter and Escape stayed available. The next level click moved once at 0.5 m. The confirmation was present at commitment and on the next frame. No competing preview appeared on that frame or during four further captures. Deliberately aiming again showed the busy refusal and the original movement completed.

A fresh PageUp over the toolbar prepared the vertical preview. Returning to minimum height displayed a neutral Page-key and wheel hint. With aim readiness temporarily set to false on the isolated product instance, the preference and bindings remained enabled, the destination mode became inactive, and both original Page commands executed. The harness restored the prior readiness value in its cleanup.

With the option off, `20261215T133659Z-s06-aim-handover-open` passed 32/32 on Flight. The four destination runs also repeated level, vertical and combined orders, approval changes, cancellation, camera motion, and step and attack handoff. The step used the native predictor primed with the sampled location. All transactions verified restoration and released their reservation.

The controls were injected. Game movement, camera projection, command counts, turn debits, and rendered frames were observed in Kingmaker. The original physical mouse flashing, keyboard delivery and hardware wheel behavior remain on the [owner playtest](../../DESIGN-S09-DESTINATION-CONTROLS.md#ten-minute-owner-playtest).

### Other retained attempts

- `20261215T132351Z-s09-destinations-open` on Flight at `a585ba4` recorded 19/19. First corrected Flight-only run. The final revision also pins hits inside the passive 2 cm tolerance, preserves the public label signature, records the moving edit, and exercises simulated aim failure.

## Candidate 2 historical qualification

The experimental mouse and keyboard controls were exercised on clean commit `9c5b44b8b0370d571f456b379f2deeba8721afcf`, above corrected Sprint 08 #25. The tested product SHA-256 is `b46f9b2bf6310cef46911e901dfb756586453006b8c0f2ecba337cf1928b11e8` and the harness SHA-256 is `583362fa0abb3844c60bcb9f452f44f01dad4af7e3ae8234f3ddc56eebc85d63`. The manifest remains 0.1.3. Both the destination option and maneuverability pilot were off when the isolated fixture loaded. Each destination run then enabled the option and selected the pilot setting shown below.

| Run (UTC) | Stack | Destination controls | Pilot | Checks | Level quote / spent | Vertical quote / spent / rolls | Combined quote / spent / settlements |
|---|---|---|---|---|---|---|---|
| `20261215T052134Z` | Flight | On | On | 15/15 | 4.00 / 4.0420 | 2.00 / 2.0000 / 1 | 7.00 / 7.0000 / 1 |
| `20261215T052421Z` | Flight | On | Off | 15/15 | 4.00 / 4.0459 | 1.00 / 1.0000 / 0 | 7.00 / 7.0000 / 1 |
| `20261215T052616Z` | Flight + Call of the Wild | On | On | 15/15 | 4.00 / 4.0085 | 2.00 / 2.0000 / 1 | 7.00 / 7.0000 / 1 |
| `20261215T052832Z` | Flight + Call of the Wild | On | Off | 15/15 | 4.00 / 3.9673 | 1.00 / 1.0000 / 0 | 7.00 / 7.0000 / 1 |

Metres are read from the acting turn. The ordinary level order uses the engine’s walk debit. Each 4 m level order issued one native move and the measured spend matched its native movement time within 0.002 m. PageUp over a toolbar followed by Enter issued zero walks and one altitude order. The 6 m combined route with a 1 m ascent issued a single move and settled once. The native turn balances, height, motion and command counts were captured in the game.

| Run (UTC) | Camera pan (screen pixels) | Step requested / travelled (m) | Engine step counter (m) | Flight commits from step and attack |
|---|---:|---:|---:|---:|
| `20261215T052134Z` | 113.48 | 1.389 / 1.389 | 1.407 | 0 |
| `20261215T052421Z` | 113.44 | 1.389 / 1.389 | 1.406 | 0 |
| `20261215T052616Z` | 113.44 | 1.389 / 1.389 | 1.374 | 0 |
| `20261215T052832Z` | 113.44 | 1.389 / 1.389 | 1.443 | 0 |

The retained world column survived Ctrl release, a measured game-camera pan, pointer jitter and a UI crossing. Deliberate pointer movement retargeted the chosen height. The installed zoom hook allowed plain wheel and claimed Ctrl + wheel. Hover-only Enter stayed available to the UI. The submit hook claimed explicit Enter. A budget change on confirmation refused the order, recovery displayed an allowed plan, and cancellation spent nothing. Escape, selection, inventory and ability targeting each retired a withheld route response.

Native step and enemy tests used the game’s actual screen hit-test and handlers. For a step the harness set the normal turn movement modifier, primed the game’s path prediction from the sampled floor point and dispatched the ground handler. It observed the native step counter and endpoint. With the pilot on, a later vertical preview was refused after the step. A click on the enemy collider, while a Flight preview was explicit, produced an actual game attack. Neither action committed a Flight order.

### Legacy controls and retained attempts

- `20261215T053048Z-s06-aim-handover-open` passed 32/32 on Flight with the destination controls off. The fixture recorded both option defaults at load.
- `20261215T053340Z-s08-combat-off-open` passed 15/15 on Flight + Call of the Wild with the destination controls off. The fixture recorded both option defaults at load.

The destination-option-off combat run also exercised #25 on this exact product. The starting balance was read on the confirming click. Distances and charges below are in metres.

| Late Page Up | Starting budget | Travel at key | Ascent earned | Key cost | Expected spend / actual | Remainder | Settlements |
|---|---:|---:|---:|---:|---:|---:|---:|
| Refused | 9.05 | 7.7966 | 0.9648 | 0.00 | 8.9648 / 8.9648 | 0.0852 | 1 |
| Accepted | 11.00 | 7.8066 | 0.9612 | 1.00 | 9.9612 / 9.9613 | 1.0387 | 1 |

Earlier attempts are retained with their original identities.

| Run (UTC) | Head | Result | Observation |
|---|---|---|---|
| `20261215T051013Z-s09-destinations-open` | `126a03f` | 14/15 | The intended floor sample hit a unit. The original verdict also applied unrelated Sprint 01 elevation stills and writer checks. Both issues were corrected. |
| `20261215T051239Z-s09-destinations-open` | `7fb8539` | 14/15 | The sample hit floor. The fixture observed step mode before the click and did not establish it at confirmation. Flight committed once and the check failed. |
| `20261215T051525Z-s09-destinations-pilot-open` | `911215c` | 14/15 | The real step travelled the engine’s full 2.286 m allowance. The original fixture asserted an idealized 1.53 m cap. |
| `20261215T051755Z-s09-destinations-pilot-open` | `3023f1a` | 14/15 | The turn’s native cursor path still pointed elsewhere. The step finished 2.205 m from the sampled point. The harness now supplies the sampled point to the native predictor immediately before the native ground click. |

The first option-snapshot build (`f2feab1`) failed before launch because a scenario-local variable was read before declaration. The harness now reads the request at load. A second gate invocation inside the same PowerShell process also stopped during build on a .NET assembly load error before launch. Subsequent gates used a fresh PowerShell process for each repository entry-point invocation. All game attempts have restoration and release receipts.

### Input evidence and owner acceptance

Destination input was injected at the mod’s input boundary. Camera movement, game hit selection, command dispatch, movement points, turn budgets, Fly rolls and the rendered clip were observed inside Kingmaker. The injected attack used the game’s enemy handler. The step used a primed native cursor prediction. Physical mouse, wheel and keyboard delivery, the original flashing report, and map-object interaction remain on the [ten-minute owner playtest](../../DESIGN-S09-DESTINATION-CONTROLS.md). The controls and maneuverability pilot remain independently opt-in. Gamepad destination orders, five-foot vertical increments and world-space height across ravines remain deferred.
