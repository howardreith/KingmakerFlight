# Sprint 23 · resolve a genuine fall once and land safely when protected · evidence

Draft PR #52 on `claude/flight-s23-falling`, stacked on Sprint 22's draft (#51, `claude/flight-s22-party` at `774c5b3d`).
Version 0.1.6 and the defaults unchanged. The one damaging behaviour added is behind a new option, **Falling, off by default**
(refused while anyone is airborne; its label says it can injure); with it off every path is as before. Native runs: the isolated
DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned Call of the Wild
1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md).
Sanitized per-run records are in [`records/`](records/). Inputs are the game's own calls and rules (the Wings toggle, the game's
`RuleDealDamage` with forced dice, Flight's enable switch, the land command); physical input is not tested.

This checkpoint delivers E1's damage-free observer (run first, before any injury existed) and E2's first positive case: a winged
check missed by five or more while airborne.

## What the player gets (with Falling on)

With the maneuverability pilot and the Falling option on, a Wings flyer that misses the DC 10 check after a hit by five or more
falls instead of dropping 10 ft: Flight lands it safely at once, and on the ground it takes 1d6 per complete 10 ft of its height
above the floor (at most 20d6) through the game's own damage, once. A miss by one to four still drops 10 ft; a Feather Fall effect
prevents the damage; the combat log names the miss, the distance and the dice ("Flight Tester misses the Fly check by 7 after a hit
to the wings and falls 5.00 m: 1d6 falling damage."). With the option off (the default) nothing changes.

## What Flight does today at a loss of lift

From the code (no damage anywhere in the product; `WingHits` only observes `RuleDealDamage`): every release writes the takeoff
height straight back (ordinary landing, a failed check's landing, a lost source, disable, unload, area unload, a fault); the Fly
spell's expiry or matching dispel runs its protected descent (3.048 m per game second) and then releases; a failed DC 10 wing
check drops 10 ft or touches down safely below the minimum hover. No path makes a flyer fall freely.

## Product changes

| File | Change |
|---|---|
| `Core/LiftEvents.cs` (new) | The category of one lift change from its release reason, a protected descent and a one-step lowering; every path today is "no fall" (a fall needs positive evidence; an unknown cause is harmless, never a fall). |
| `Native/FallObserver.cs` (new) | Subscribes to the game's `RuleDealDamage` and to Flight's controller events; for every release and every one-step lowering of 0.5 m or more records the unit, source, serial, the release's detail, the height before and after, the position, the hit points, the protected descent, every native damage event dealt to the unit in the five game seconds before, and the category. Changes nothing. |
| `Native/FlightApi.cs` | Starts it (and stops it on unload, Codex R1-F4); `FallObservations`, `FallDamageToFlyers`, `FallsObserved`; the Falling option and the falls' counts for the lab. |
| `Core/FallRules.cs` (new) | When a failed wing check is a fall (the option on, missed by five or more); its dice, exact at the game's unit boundaries (the distance to the micrometre, divided exactly); the log line. |
| `Native/Falls.cs` (new) | One fall per character at a time: Flight's safe landing now; once the flyer is grounded and released, the dice through the game's `RuleDealDamage` as direct damage, once; held while paused; none if still airborne after five game seconds; none with a Feather Fall effect; cancelled on disable and unload. |
| `Native/WingHits.cs` | A failed check that is a fall begins it instead of the 10 ft drop. |
| `Native/FlightSettings.cs`, `Main.cs` | The Falling option (off by default), its label, and its change refused while anyone is airborne. |

Observer corrections (Codex round 1): release rows carry the flight's serial and source as its own events last saw them (R1-F1);
damage is keyed by the flight it belongs to and still counted five game seconds after a release (R1-F3); the observer cells require
the hit points lost to equal the hit's own dealt damage exactly (R1-F5).

Offline: `FallRulesTests` (only a miss by five with the option on is a fall; 3.047999 m none, 3.048 m one, 6.096 m two, 9.000 m two,
9.144 m three, capped at 20; the log line); `LiftEventsTests` (every known release named and no fall; steps and unknown causes no fall; even a 9 m step is no fall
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

## E2 · the first fall (`s23-fall-open`)

The pilot on, a Wings flyer in the open area, hits by the game's own `RuleDealDamage` from the ally with the Fly check's d20
forced (the fall's own d6 are the game's). s23-2 (FA `013344Z`, CotW `013721Z`):

| Cell | FA | CotW |
|---|---|---|
| Option off, a miss by five or more at 5 m | the 10 ft drop, no fall | the same |
| Option on, a miss by two | the 10 ft drop, no fall | the same |
| Option on, a miss by five or more at 5 m | one fall, grounded, 1d6 dealt once (3), one wing check, none after | the same (6) |
| Option on, a miss by five or more at 2.5 m | one fall, grounded, no damage (under 10 ft) | the same |
| Option on, paused the frame the fall begins | nothing applied while paused; once after (5) | the same (5) |
| The option changed while airborne | refused; changed on the ground (the check misread a null token in s23-2; corrected) | the same |

s23-3 (FA `014521Z`, CotW `014656Z`), after the check's correction: every fall check passes on both stacks, guarded verdicts passed.

Not delivered yet: the measured descent (the fall is a safe landing followed by the damage, not a descent with first contact),
an authenticated involuntary support loss as a second positive case, a ledge under the flyer (the fall uses the height above the
floor beneath), prone on lethal damage, saves during the event, a Feather Fall source qualified natively, the reaction rules, and
E3's notice and preview before use beyond the option's label.

## The no-result launch `20261230T013151Z` (s23-2, Flight alone, observer)

Its own transaction record (the guard's run summary, sanitized): launched `True`, exit code `0`, not
terminated, no contention; verdict failed with the single problem "no runtime result" (the harness wrote no result).
Restoration: clean `True`, the owner digest after equal to the digest before (`True`), no leak
(`False`), no remaining differences, no owner file written (`False`), no owner snapshot, the copy's mods
emptied (`True`) and its launch parameters restored (`True`). Release: the Flight lock
released (`True`), the reservation `released`. Commit `7732ea38`, Flight alone, the
fixture as above. It was retried once under the launch rule as `013213Z`, which passed; it was not rerun again.

## Runs

| Block | Commit | Runs | Result |
|---|---|---|---|
| s23-1 | `f4a9b38` | FA `010538Z`, CotW `010707Z` | every check passes on both stacks; guarded verdicts passed |
| s23-2 | E2 + corrections | observe FA `013213Z` (attempt 1 `013151Z` a launch failure, retried under the launch rule), CotW `013518Z`; fall FA `013344Z`, CotW `013721Z` | the observer passes on both stacks; every fall cell passes on both stacks but the option check (a harness misread) |
| s23-3 | `2747b54` | fall FA `014521Z`, CotW `014656Z` | every fall check passes on both stacks; guarded verdicts passed |
