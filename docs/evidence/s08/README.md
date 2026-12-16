# Sprint 08 evidence: a steady target and one continuous flight

The shipped base is v0.1.3 (`c04dd78`). The three changes are stacked in order of aim (#23), exploration flight (#24) and combat accounting (#25).

## Candidate 3 held-Wings settlement

Native-tested `a941967` qualifies the Stop-while-held, held-arrival and uninterrupted cases on Flight alone and with Call of the Wild. The exact Stop regression charges 8.75 m for 7.8 m of travel and 0.95 m of ascent. The complete sixteen-scenario matrix below belongs to candidate 2. [Measured costs, focused receipts and local archive hashes](DESKTOP.md#candidate-3-held-wings-settlement)

## DESKTOP visual evidence

| Gesture | Run | Observation |
|---|---|---|
| [Vertical aim on shipped 0.1.3](aim-vertical-before.gif) | `20261214T004824Z` on `cb2e308` | The marker turned red as the aim crossed the flyer's height. The full sweep had 29 refused frames among 239 drawn, with seven colour changes. |
| [Vertical aim on #23](aim-vertical-after.gif) | `20261213T174145Z` | The same crossing showed the neutral current-height cue. Valid heights above and below stayed green. |
| [Continuous climb on #24](diagonal-climb.gif) | `20261214T040517Z` on `0a923b3` | The flyer gained height along the route. The later diagonal checks and their measurements are recorded separately. |

The recordings use injected gesture reads. DESKTOP posted 300 mouse-move messages and measured zero Unity pointer travel on both axes in runs `20261213T234936Z` and `20261213T235237Z`. DATA measured zero vertical travel and did not record horizontal travel in `20261213T065745Z`. The original physical flashing report remains open. [Physical checks](PLAYTEST.md) · [DESKTOP measurements and first attempts](DESKTOP.md)

## DESKTOP qualification matrix

The integrated product at `472aae52fb0b7a8bbf0b5055ccf96169e8f9ed3d` passed all 16 scenarios on Flight alone and with Call of the Wild 1.14.4c-2.1. Its offline gate passed 536 unit tests, seven build-input checks and 85 runner tests. Each native cell gives the check count and UTC run ID. The modded diagonal case recorded a 26/27 placement failure at the documented obstacle as well as its repeat. Each attempt retains its own verdict. Earlier receipts remain in the DESKTOP record.

| Scenario | Flight | Flight + Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| s04-gamepad | passed 26/26 `20261215T010208Z` | passed 26/26 `20261215T010426Z` |
| s05-aim | passed 31/31 `20261215T003422Z` | passed 31/31 `20261215T003809Z` |
| s05-transition | passed 9/9 `20261215T010703Z` | passed 9/9 `20261215T010847Z` |
| s06-aim-marker | incomplete no scenario result `20261215T011052Z`; passed 15/15 `20261215T011141Z` | passed 15/15 `20261215T011336Z` |
| s06-aim-handover | passed 32/32 `20261215T011553Z` | passed 32/32 `20261215T011848Z` |
| s06-exact-budget | passed 10/10 `20261215T000515Z` | passed 10/10 `20261215T000659Z` |
| s07-budget | passed 11/11 `20261214T234800Z` | passed 11/11 `20261214T234433Z` |
| s07-budget-off | passed 11/11 `20261214T235106Z` | passed 11/11 `20261214T235356Z` |
| s07-travel | passed 15/15 `20261215T000907Z` | passed 15/15 `20261215T001038Z` |
| s07-review | passed 24/24 `20261215T002820Z` | passed 24/24 `20261215T003111Z` |
| s07-checks | incomplete no scenario result `20261215T001230Z`; passed 18/18 `20261215T001319Z` | passed 18/18 `20261215T001502Z` |
| s07-pad | passed 11/11 `20261215T001706Z` | passed 11/11 `20261215T001836Z` |
| s08-aim-steady | incomplete no scenario result `20261215T002028Z`; incomplete no scenario result `20261215T002117Z`; passed 12/12 `20261215T002153Z` | passed 12/12 `20261215T002455Z` |
| s08-diagonal | passed 27/27 `20261215T004216Z` | failed 26/27 (result, receipt) `20261215T004850Z`; passed 27/27 `20261215T005553Z` |
| s08-combat | passed 12/12 `20261215T000052Z` | passed 12/12 `20261215T000250Z` |
| s08-combat-off | passed 11/11 `20261214T235707Z` | passed 11/11 `20261214T235849Z` |

The native runner verified the loaded product, requested mod stack, isolated `KMFlightTest` profile and fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`. After each qualifying run the owner digests matched, the disposable Mods directory was empty, the settings were restored, and the Flight lock and shared reservation were released.

| DESKTOP qualification artifact | SHA-256 |
|---|---|
| Local candidate 2 ZIP, version 0.1.3 | `9e2064e0bd6e24813b3480935c8bb2ab9339ae7e5acdacd599ca250208ee19b7` |
| Packaged and loaded Flight DLL | `34148930d373073eec11613fbf2a5e30342fc98ae1bf435991d8b2a0bcdffa0c` |
| Final runtime harness | `78ab906b7ef8944b7f9fff54a6ba2547507f37e149a8daae1d2015123abbacc1` |
| Packaged Info.json | `e5bc860d6fedfe044743364e25521de014e5e8732ef0b2bff352a56a099018e7` |
| Disposable fixture | `4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7` |
| Call of the Wild DLL loaded on modded runs | `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` |

The local candidate ZIP contains the Flight DLL and manifest. The manifest matches v0.1.3. Compared with DATA's tested `743eaba`, eight product source files changed, including trajectory timing, Wings input and combat accounting. The earlier same-source compiler comparison is in section 1.7 of the DESKTOP record. DATA reported candidate 1 ZIP `b977b7ee629bce6d2404f2553e14affd4c95d9f2211d80aca078fcb537e54e2d` and DLL `0e15226208d1bd5b96feccb838eeaa47e78e3fbeee1470bf121d7b9cf3e40dc2`. Its archive was unavailable on DESKTOP. [Combat, source and terrain measurements](DESKTOP.md#53-final-combined-build) · [Owner playtest](PLAYTEST.md)

## DATA evidence on the earlier product

The sections below preserve DATA's observations on `743eaba` and the intermediate builds they name. They used injected gesture reads, native game moves and fixed dice in cases requiring a particular roll.

### A · Stop the red and green flashing

**Measured on the shipped 0.1.3** (`s08-aim-steady-open`, run `20261213T044514Z`, product unchanged, Flight alone): every
rendered frame of each sweep counted by what the product drew.

| Sweep | Drawn frames | Drawn red | Why red |
|---|---:|---:|---|
| Fresh press, slow sweep through the current height | 559 | 1 | "finding the route..." (the first search pending) |
| Rapid sweep on the held press | 120 | 0 | |
| Near point, both screen edges, camera motion, posted pointer | 299 each | 2 each | the first search pending |
| 12 cm drift during the sweep | 299 | 4 | the route searched again (pending twice) |
| Competing search on the flyer's agent | 239 | 2 | pending (and, measured later, 234 frames of "no route" once the search was taken over five times: run `20261213T054005Z`) |
| Straight up and down through the flyer's own height | 239 | 29, 7 colour changes | "nothing to do: that is where the character is" |

The height changing alone never asked for a new route (the approved route was already reused). The game's own cursor
stayed `NormalCursor` throughout and no click-pointer decal appeared (CursorController and ClickPointerManager traced),
so the colour changes were Flight's own marker. The owner's original report was not reproduced beyond these causes; it
stays open for the physical check.

**After the change** (neutral cue for a pending or unknown route and for the flyer's own height; a search taken over on
the agent is unknown and asked again): every valid sweep drew **zero** refused frames, the competing search showed 30
neutral frames and then green, the vertical aim was neutral only at the flyer's own height, an unreachable point (a
navmesh triangle cut off, test setup) was red with "no route" on every answered frame, and the recovery was green at
once. Runs on the final product `743eaba`: `20261213T125016Z` (Flight alone) and `20261213T141117Z` (with Call of the Wild 1.14.4c-2.1), 9/9 each, first attempt.

### B · Fly the diagonal mechanically

`s08-diagonal-open` (run `20261213T060208Z` on B; on the final product `20261213T125315Z` and `20261213T141356Z` with Call of the Wild, 10/10 each, first attempt): on level ground, A flew 8 m forward from 0.5 m to
4.5 m, back down, and around a natural obstacle; every rendered frame compared the expected altitude at the distance
flown along the route with the flight controller, the carrier, the entity and the rendered model.

| Flight | Worst error while travelling | Final correction | Carrier vs controller | Model vs entity |
|---|---:|---:|---:|---:|
| Climb 8 m, 0.5 → 4.5 m | 6.1 cm | +2.8 cm | < 0.001 mm | 0 |
| Descent 8 m, 4.5 → 0.5 m | 5.9 cm | −3.7 cm | < 0.001 mm | 0 |
| Around an obstacle (5 route points, 7.3 m) | 6.5 cm | +6.4 cm | < 0.001 mm | 0 |

Samples near 0, 2, 4, 6 and 8 m on the climb: controller 0.59, 1.50, 2.40, 3.45, 4.47 m against 0.62, 1.53, 2.46, 3.51,
4.50 m expected at the measured distance (the error is the one-frame lag of a write after the move). Stopped halfway, A
stayed at 2.48 m for 3 s beyond every old completion delay; paused and blocked halfway, nothing moved or changed height,
and the flight then arrived at 4.5 m; stopped 15 cm short, it stayed at 4.35 m (no snap). A 46-frame clip of the climb
was recorded with the run (kept with the lab evidence; not in the repository).

### C · Quote and charge the actual flight once

`s08-combat-open` / `s08-combat-off-open` and the revised budget scenarios (final product `743eaba`: pilot on `20261213T125545Z` 10/10 and with Call of the Wild `20261213T141702Z` 10/10; pilot off `20261213T125750Z` 9/9 and `20261213T141950Z` 9/9; all first attempt).

- The 8 m climb in combat with the pilot on followed the distance flown (worst 6 cm) and the turn was charged 12.000 m of
  its 12 m quote, "reconciled" (run `20261213T070324Z`).
- Stopped halfway on 4 m forward and 4 m up: about 4 m spent (4.10 m), the height reached kept.
- `s06-exact-budget-open` (run `20261213T071730Z`): all nine orders reached their point and height within their totals;
  walks forced 30 mm and 49 mm over were absorbed (exactly 4.000 m each); a walk forced beyond the extra was capped by the
  engine itself at the movement left (4.0002 m).
- Native run `20261213T092145Z` found the walk under-counted as it set off (12.014 m on a 12 m quote; an exact-budget
  ascent 1 cm short of its height); corrected in `dbc0031` (the walk is the smaller of its own tick and the turn's actual
  drain less Flight's own charges, counted while the order's move runs).

## For Sprint 09: three orders as data

The movement rules read no key or device. Input (the gesture's Ctrl, pointer and click, `FlightAim.Read`) only fills an
order's state; everything after it works on that state: the actor, its flight serial, the turn and combat mode, the
pinned surface point and its navmesh node, the requested altitude, the route request number and the accepted route, the
quote (`AimPlan.Quote`, `ManeuverCost`, `AimApproval`) and the execution (`Trajectory`, `ProgressCharge`, the pending
leg). The three kinds, as the final matrix ran them:

| Kind | Example (native) | Sequence | Quote | Execution |
|---|---|---|---|---|
| Level | 4 m at the current height, turn-based, pilot off (`s05-aim`, `s07-budget`) | `MoveOnly` | H (the walk) | the native move, segment by segment; the game charges the walk |
| Vertical | A's own point, +3 m (`s05-aim` "changed only the height") | `VerticalOnly` | V (pilot off), 2V up / V down (pilot on) | one height command (`FlightApi.ExecuteTo`), with its Fly check under the pilot |
| Combined | 8 m forward, 0.5 m to 4.5 m (`s08-diagonal`, `s08-combat`) | `Diagonal` | H + V (pilot off), max(H, V) + V up or max(H, V) down (pilot on) | the native move with the height following the progress (`Trajectory`), the extra charged as earned in turn-based combat (`ProgressCharge`) |

## DATA qualification matrix

DATA recorded first-attempt passes for all 16 Flight-only scenarios and nine with Call of the Wild on `743eaba` (candidate 1 DLL `0e15226208d1bd5b…`).

| Scenario | Flight alone | With Call of the Wild 1.14.4c-2.1 |
|---|---|---|
| s08-aim-steady | 9/9 `20261213T125016Z` | 9/9 `20261213T141117Z` |
| s08-diagonal | 10/10 `20261213T125315Z` | 10/10 `20261213T141356Z` |
| s08-combat (pilot on) | 10/10 `20261213T125545Z` | 10/10 `20261213T141702Z` |
| s08-combat-off | 9/9 `20261213T125750Z` | 9/9 `20261213T141950Z` |
| s05-aim | 31/31 `20261213T125944Z` | 31/31 `20261213T142146Z` |
| s06-aim-marker | 15/15 `20261213T130343Z` | 15/15 `20261213T142612Z` |
| s06-aim-handover | 32/32 `20261213T130557Z` | 32/32 `20261213T142935Z` |
| s05-transition | 9/9 `20261213T130903Z` | 9/9 `20261213T143325Z` |
| s06-exact-budget | 10/10 `20261213T131056Z` | 10/10 `20261213T143607Z` |
| s07-budget | 10/10 `20261213T131257Z` | Not run on DATA |
| s07-budget-off | 10/10 `20261213T131616Z` | Not run on DATA |
| s07-travel | 14/14 `20261213T131917Z` | Not run on DATA |
| s07-review | 23/23 `20261213T132104Z` | Not run on DATA |
| s07-checks | 17/17 `20261213T140523Z` | Not run on DATA |
| s07-pad | 10/10 `20261213T140708Z` | Not run on DATA |
| s04-gamepad | 26/26 `20261213T140845Z` | Not run on DATA |

Earlier first-attempt failures on intermediate heads, each corrected and rerun (details in the PR comments): the own-move
test that never counted progress (`20261213T054303Z`, `054615Z`), a search taken over on the agent drawn as "no route"
(`054005Z`), the walk under-counted as it set off (`092145Z`), the corner correction bound (`101701Z`), harness faults
(an ended turn, a null settlement string, a fractional height after the key case, an over-strict exact-budget
predicate), and launches without a runtime result (`054555Z`, `102858Z`: the game did not load `steam_api64`).

## DATA review history

Three rounds of independent read-only review (Codex, pinned to gpt-6.2-astra, the model of the S07 reviews; the user's
configured model was not available) on each PR; dispositions are on the PRs.

## Limitations

- The game's own pointer and cursor were not exercised natively (posted moves did not move Unity's pointer).
- Each glide write uses the engine's placement (`ForcePlaceAboveGround`); over a navmesh gap where the ground rays miss it
  could stack height. Orders follow walkable ground routes, so this was not met; it is not guarded.
- A shove during the single movement step as a block clears can count toward flight progress. The observed 11.82 cm
  credit on `609dff0` fell within a measured 13.19 cm step. Speed, timing and slope determine the effect. The native
  pre-start shift remains unobserved when its trigger misses. The terrain corner retains its common-surface checks,
  raw placement measurements and 15 cm judged limit. [Diagonal evidence and scope amendment](DESKTOP.md#47-the-owners-amendment-of-2026-12-14)
- Pressing the Wings action during a flight holds its height while the press lasts; the click then decides.
- A move-only order publishes no account (as in 0.1.2, the game charges its walk).
- A shallow pilot descent has no extra to absorb a walk overrun; at an exhausted budget the engine itself stops the
  turn's movement at zero.
- A combined order can hold back up to 10 cm of its extra until settlement. Allow for millimetre-scale rounding when comparing the displayed quote with the final balance.
