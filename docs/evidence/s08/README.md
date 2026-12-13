# Sprint 08 evidence: a steady target and one continuous flight

**Input tiers.** Every native result below used injected gesture reads (Ctrl, the pointer's height and the pinned point
are supplied to the product's own input read each frame), the game's own moves, and harness-fixed dice where an outcome
was needed. One case also posted mouse-move messages to the game window: Unity's pointer did not move with them in this
lab (range 0 px, run `20261213T065745Z`), so the game's own pointer and cursor path was **not** exercised natively. No
physical mouse, keyboard or controller was used. Physical results belong to [PLAYTEST.md](PLAYTEST.md) and are open.

Shipped base: release 0.1.3 (tag `v0.1.3` → `c04dd78`; DLL `6175ea8d…`). PRs: #23 (A) → #24 (B) → #25 (C).

## A · Stop the red and green flashing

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

## B · Fly the diagonal mechanically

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

## C · Quote and charge the actual flight once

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

## The final matrix

Product `743eaba` (DLL `0e15226208d1bd5b…`, the candidate's), injected input, each scenario once per stack, first
attempts only (no rerun was needed):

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
| s07-budget | 10/10 `20261213T131257Z` | COTW_BUDGET |
| s07-budget-off | 10/10 `20261213T131616Z` | COTW_BUDGETOFF |
| s07-travel | 14/14 `20261213T131917Z` | COTW_TRAVEL |
| s07-review | 23/23 `20261213T132104Z` | COTW_REVIEW |
| s07-checks | 17/17 `20261213T140523Z` | COTW_CHECKS |
| s07-pad | 10/10 `20261213T140708Z` | COTW_PAD |
| s04-gamepad | 26/26 `20261213T140845Z` | COTW_GAMEPAD |

Earlier first-attempt failures on intermediate heads, each corrected and rerun (details in the PR comments): the own-move
test that never counted progress (`20261213T054303Z`, `054615Z`), a search taken over on the agent drawn as "no route"
(`054005Z`), the walk under-counted as it set off (`092145Z`), the corner correction bound (`101701Z`), harness faults
(an ended turn, a null settlement string, a fractional height after the key case, an over-strict exact-budget
predicate), and launches without a runtime result (`054555Z`, `102858Z`: the game did not load `steam_api64`).

## Review

Three rounds of independent read-only review (Codex, pinned to gpt-6.2-astra, the model of the S07 reviews; the user's
configured model was not available) on each PR; dispositions are on the PRs.

## Limitations

- The game's own pointer and cursor were not exercised natively (posted moves did not move Unity's pointer).
- Each glide write uses the engine's placement (`ForcePlaceAboveGround`); over a navmesh gap where the ground rays miss it
  could stack height. Orders follow walkable ground routes, so this was not met; it is not guarded.
- A forward shove landing in a frame where the flyer is also moving can be counted as progress.
- Pressing the Wings action during a flight holds its height while the press lasts; the click then decides.
- A move-only order publishes no account (as in 0.1.2, the game charges its walk).
- A shallow pilot descent has no extra to absorb a walk overrun; at an exhausted budget the engine itself stops the
  turn's movement at zero.
