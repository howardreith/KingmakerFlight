# DESKTOP destination-controls qualification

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

## Legacy controls and retained attempts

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

## Input evidence and owner acceptance

Destination input was injected at the mod’s input boundary. Camera movement, game hit selection, command dispatch, movement points, turn budgets, Fly rolls and the rendered clip were observed inside Kingmaker. The injected attack used the game’s enemy handler. The step used a primed native cursor prediction. Physical mouse, wheel and keyboard delivery, the original flashing report, and map-object interaction remain on the [ten-minute owner playtest](../../DESIGN-S09-DESTINATION-CONTROLS.md). The controls and maneuverability pilot remain independently opt-in. Gamepad destination orders, five-foot vertical increments and world-space height across ravines remain deferred.
