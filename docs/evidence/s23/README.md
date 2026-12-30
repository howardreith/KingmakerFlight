# Sprint 23 · resolve a genuine fall once and land safely when protected · evidence

Draft PR #52 on `claude/flight-s23-falling`, stacked on Sprint 22's draft (#51, `claude/flight-s22-party` at `774c5b3d`).
Version 0.1.6 and the defaults unchanged; no damaging behaviour exists or is added in this checkpoint. Native runs: the isolated
DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned Call of the Wild
1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md).
Sanitized per-run records are in [`records/`](records/). Inputs are the game's own calls and rules (the Wings toggle, the game's
`RuleDealDamage` with forced dice, Flight's enable switch, the land command); physical input is not tested.

This first checkpoint delivers E1's first step only: a damage-free observer, run on both stacks before any injury exists.

## What Flight does today at a loss of lift

From the code (no damage anywhere in the product; `WingHits` only observes `RuleDealDamage`): every release writes the takeoff
height straight back (ordinary landing, a failed check's landing, a lost source, disable, unload, area unload, a fault); the Fly
spell's expiry or matching dispel runs its protected descent (3.048 m per game second) and then releases; a failed DC 10 wing
check drops 10 ft or touches down safely below the minimum hover. No path makes a flyer fall freely.

## Product change (recording only)

| File | Change |
|---|---|
| `Core/LiftEvents.cs` (new) | The category of one lift change from its release reason, a protected descent and a one-step lowering; every path today is "no fall" (a fall needs positive evidence; an unknown cause is harmless, never a fall). |
| `Native/FallObserver.cs` (new) | Subscribes to the game's `RuleDealDamage` and to Flight's controller events; for every release and every one-step lowering of 0.5 m or more records the unit, source, serial, the release's detail, the height before and after, the position, the hit points, the protected descent, every native damage event dealt to the unit in the five game seconds before, and the category. Changes nothing. |
| `Native/FlightApi.cs` | Starts it; `FallObservations`, `FallDamageToFlyers`, `FallsObserved`. |

Offline: `LiftEventsTests` (every known release named and no fall; steps and unknown causes no fall; even a 9 m step is no fall
without positive evidence).

## E1 · the observer on real lift changes (`s23-observe-open`)

| Event | FA `010538Z` | CotW `010707Z` |
|---|---|---|
| Wings switched off at 3 m | "source lost, safe restore; no fall", no damage, HP unchanged | the same |
| A failed DC 10 wing check at 5 m (the game's `RuleDealDamage` from the ally, forced dice) | "wing drop of 10 ft; no fall", the hit listed (1), HP down by the hit only | the same |
| A failed check at 0.5 m | "failed check, safe landing; no fall" (`FlyCheckFailed`), the hits listed, HP down by them only | the same |
| Flight disabled at 2 m | "harmless recovery (Disabled); no fall", HP unchanged (the earlier hit inside the window is listed, as recorded) | the same |
| An ordinary landing | "ordinary landing; no fall", HP unchanged | the same |
| Any row a fall | none | none |

Both runs pass every check with passing guarded verdicts.

Not observed in this checkpoint: the Fly spell's expiry and dispel through the observer (their descent itself is covered by
`s13-fly-descent-open`, passing in Sprints 16-18), a knock-out or death in the air, provider damage at a lift change, and every E2/E3
item (a measured single descent with damage, thresholds, Feather Fall, the player's notice and consent). Those are the next steps.

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s23-1 | `f4a9b38` | FA `010538Z`, CotW `010707Z` | every check passes on both stacks; guarded verdicts passed |
