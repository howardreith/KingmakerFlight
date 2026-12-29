# Sprint 19 · fight, reposition, fight again · evidence

Draft PR #48 on `claude/flight-s19-combat`, from `main` at `9b5cb3c` (release 0.1.6 over #46). Version 0.1.6 and the
defaults unchanged (spell flight, experimental destinations and the maneuverability pilot off); R29 (b), Q4 (b) and the
save protections unchanged. Native runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`
(sha256 `4735a069…f4d7`), Flight alone (FA) and Call of the Wild 1.14.4c-2.1 (CotW), through the guarded launcher after the
gate and the no-launch preflight on both stacks. Run folders, logs and saves stay private; this page cites run IDs and
readings only.

**This checkpoint is A1 and A2** of the mission (the counterfactual and the three casts). A3 (the next order) and A4
(height matters) follow as a stacked chunk; nothing here claims them.

## A1 · the counterfactual: one repeatable fight outside triggers

New lab cells `s19-combat-open` (turn-based, Wings), `s19-combat-spell-open` (turn-based, a wingless Fly recipient, spell
flight chosen at the main menu) and `s19-combat-rt-open` (real time with pause, Wings). One unit plays three matched
actors on the same site, opponents and placements, one after another: a **walker with Flight disabled** (the engine's
own behaviour), the **same walker with Flight active**, and the **flyer** at 0.5 m. Default controls (pilot and
destination controls off). Every order is a player's click through the game's pointer on the enemy with Acid Splash as
the auto-use ability; a cell that had to fall back to the handler click is labelled (none did in the runs below). Each
cell records, from the click: the turn object, the default ability, target identity and hostility, range and sight,
standard action and movement before and after, every command issued for the unit with its caller, every interruption with
its caller, cutscene locks, script zone entries, the casts (the intended spell at the intended target counted apart),
travel, height and Flight's message. Two opponents keep the fight alive; their AI is off so the cells are repeatable.

**The site.** The S17 attack cells were stopped by the camp's dialogue cutscene. The base runs found why:

| Run | Reading |
|---|---|
| `20261229T034134Z` | ThornRiverCamp's `KressleDialogueScriptZone` reports bounds 2.4 m across, 14.5 m from the open spot, yet contains 39 of 253 ground samples within 9 m of it. |
| `20261229T034948Z` | Measured by membership (a 2 m grid over 180 m), the zone reaches within 5.7 m of the open spot. |
| `20261229T040417Z` | No spot within 160 m of the camp meets the fight's footprint 20 m from the zone (ground missing under 2109 of 2153 candidates). |
| `20261229T041221Z` | Every other outdoor area loaded; only the camp met the altitude scenarios' level limits. |
| `20261229T042034Z` | With a fight footprint (`CombatRules.CombatFootprint`: gentle ground, 6 m of open sky, no enemy near), Nettles Crossing qualifies, 25.5 m from the nearest contained point. |

The site check needs 20 m from every point an active script zone contains, the fight turned away from the nearest, every
placement and spending line 3 m clear of any zone, and no party member inside one. Every run below then reports **no
cutscene lock and no zone entry in any cell** (`combat no interruption`).

## A2 · the three casts

Base: the main product (DLL `65371d46…`, the 0.1.6 release) with the S19 harness. Candidate: DLL `4bb9378f…`.

### Stationary (in range; 3 m beyond range)

Every actor, both modes, both sources, base and candidate: in range casts once with no travel; from 3 m beyond range
the approach travels about 3 m to legal range (finishing at 10.144 m, the approach radius) and casts once; the flyer stays
at 0.5 m. Real time: a two-second pause midway holds the unit (under 0.05 m) and the cast follows.

### Moving (the enemy moved 1 m farther after 0.3 m of approach)

| Actor (run `20261229T042034Z`, base) | Travel | Cast | Message | Re-order |
|---|---|---|---|---|
| Walker, Flight disabled | 3.00 m, to the approach end set at the click | none | none | one cast after 1.00 m |
| Walker, Flight active | 3.16 m | none | none | one cast after 1.04 m |
| Flyer | 3.14 m | none | "Acid Splash was not used: the approach ended out of reach or sight of the target." | one cast after 1.06 m |

The engine aims a unit approach where the target stood at the click and does not follow it (the S17 freeze's walker
control, now with a matched pair and the re-order). Flight's flyer does what the walker does, tells the player why, and
the immediate re-order casts once. No free recast and no retry. Retired with this control: "attack moving" is not a
Flight fault.

### Spent (the move action spent through play, the standard action kept)

The game counts travel past the move action (3 s of movement) as a second move, which takes the standard action. The cell
spends the move action with a player's ground orders sized to what is left (the precondition: under 0.2 m of it left,
the standard action held, the same turn), then clicks an enemy 1.5 m beyond range, then an enemy in range.

| Actor | Base (`20261229T044955Z`, main product) | Candidate (`20261229T052352Z`, `4bb9378f`) |
|---|---|---|
| Walker, Flight disabled (control) | approached 1.63 m on the standard action's movement, no cast, standard action gone; the in-range target then got nothing | same |
| Walker, Flight active | 1.50 m, no cast, standard gone, next nothing (as the walker) | same (judged against the walker) |
| Flyer | 1.51 m, no cast, standard gone, next nothing; message blamed reach or sight | **no travel, no cast, standard kept**, movement unchanged; "Acid Splash was not used: not enough movement left to reach range and still act (needs 4.9 ft, 0.1 ft left before the standard action)."; **the in-range target then got one cast**. The same on CotW (`055632Z`) and for the Fly recipient (`061650Z` FA, `060151Z` CotW) |

**The change (one, smallest).** `Core/ApproachBudget` and `ReachGuard.RefuseSpentApproach`: on the acting airborne
flyer's own turn-based turn, a player's own attack or ability that acts with the standard action and needs more travel to
its approach radius than its move action has left (5 cm tolerance) is refused before it moves, with the travel needed and
left. Grounded characters, real time and AI orders are left to the engine; the walker's outcome stays the recorded control.
Offline: `ApproachBudgetTests` (the run's readings, the tolerance, no standard action, an order that does not use it,
unknown distances) and `CombatRulesTests` (each cell's verdict with the S17 false passes: a cutscene-stopped approach, a
"spent" flyer that still had budget, a silent flyer, free recasts, the generic message).

## Runs

| Block | Commit | Product DLL | Runs (FA unless marked) | Result |
|---|---|---|---|---|
| base-1 … base-8 | `3d4ce37` … | `65371d46` | `20261229T031318Z` … `041221Z` | site selection (above); no cell reached |
| base-9 | | `65371d46` | `20261229T042034Z` | first full fight; spent not shown (a 30 m order double-moved) |
| base-10 | `6e050dd` | `65371d46` | TB `043126Z`, RT `043623Z`, spell `043927Z` | RT passes 16/16; spent not shown (a handler click followed the stale turn-based path) |
| base-11 | `f35dc99` | `65371d46` | `044955Z` | spent shown on all three actors: the base outcome above |
| cand-1 | `0b47c09` | `4bb9378f` | TB `050344Z`, spell `050844Z`, RT `051357Z` | flyer refused correctly; precondition 0.10 m left; message expired before read |
| cand-2 | | `4bb9378f` | TB `052352Z` **18/18**, spell `052851Z`, RT `053409Z` **16/16** | spell: a spending click landed on a unit |
| cand-3 | `300af9f` | `4bb9378f` | FA: TB `054313Z` **18/18**, spell `054811Z`, RT `055329Z` **16/16**; CotW: TB `055632Z` **18/18**, spell `060151Z` **19/19**, RT `060730Z` **16/16** | FA spell: a 6.06 m spending order with 6.113 m left was charged past it, the precondition not met (not shown) |
| cand-4 | `104eb0d` | `4bb9378f` | FA: spell `061650Z` **19/19**, TB `062214Z` **18/18** | |

Every run released its reservation and reported no leak; no launch failure. Each scenario passes on each stack with the
candidate DLL `4bb9378f…` (FA spell and TB on the final harness `104eb0d`; the other four on `300af9f`, whose harness
differs only in the spending margin).

## Remaining (this checkpoint)

- A2's manual ability selection, an ordinary ranged weapon and an obstructed target are not in these cells (the S16 cells'
  explicit cast and weapon cases stand on the 0.1.6 record).
- The spent refusal estimates the approach's travel as the straight horizontal distance less the approach radius; a path
  bent by obstacles can need more, and the engine then still takes the standard action (as for a walker).
- A3 and A4: the next chunk.
