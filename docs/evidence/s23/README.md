# Sprint 23 · resolve a genuine fall once and land safely when protected · evidence

Draft PR #52 on `claude/flight-s23-falling`, stacked on Sprint 22's draft (#51, `claude/flight-s22-party` at `774c5b3d`).
Version 0.1.6 and the defaults unchanged. The one damaging behaviour added is **available only to the isolated test lab** until
it is qualified (Codex R2-F1): no setting, saved value or menu reaches it; with it off (everywhere outside the lab) every path is
as before. Native runs: the isolated
DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`, Flight alone (FA) and the pinned Call of the Wild
1.14.4c-2.1 (CotW); each block's gate, both no-launch preflights and the provider pin are in [`RECEIPTS.md`](RECEIPTS.md).
Sanitized per-run records are in [`records/`](records/). Inputs are the game's own calls and rules (the Wings toggle, the game's
`RuleDealDamage` with forced dice, Flight's enable switch, the land command); physical input is not tested.

This checkpoint delivers E1's damage-free observer (run first, before any injury existed) and E2's first positive case: a winged
check missed by five or more while airborne.

## What the lab exercises (not available to players)

With the maneuverability pilot and the lab's Falling switch on, a Wings flyer that misses the DC 10 check after a hit by five or more
falls instead of dropping 10 ft: Flight lands it safely at once, and on the ground it takes 1d6 per complete 10 ft of its height
above the floor (at most 20d6) through the game's own damage, once, and only after that same flight's landing has completed with
Flight's own restore and placement. A miss by one to four still drops 10 ft; the combat log names the miss, the distance and the dice ("Flight Tester misses the Fly check by 7 after a hit
to the wings and falls 5.00 m: 1d6 falling damage."). The product skips the damage when a buff whose blueprint name contains
"FeatherFall" is present; that protection is **not qualified** (no Feather Fall source exercised natively) and is claimed nowhere
a player sees.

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
| `Core/FallSettlement.cs` (new, Codex R2-F2) | When a pending fall may deal its damage: only when the same flight's release started for the failed check's landing and completed with Flight's restore and placement (the controller's `released` event whose detail is exactly the reason). Another reason, a yielded, foreign, gone or failed release, any release reported pending (a failed or unsafe placement, a missing floor: round 3, no later success revives it), a later flight, any further release or flight event between contact and the damage, the character gone, airborne again, or no confirmed landing within five game seconds ends it with no damage. |
| `Native/Falls.cs` (new) | One fall per character at a time: Flight's safe landing now; the settlement fed from `ReleaseStarting` and `Changed`; on confirmed contact, the dice through the game's `RuleDealDamage` as direct damage, once; held while paused; cleared on disable and unload. The lab switch: never saved, accepted only while the lab's harness assembly is loaded, refused while anyone is airborne, cleared on unload. |
| `Native/WingHits.cs` | A failed check that is a fall begins it instead of the 10 ft drop. |
| `Native/FlightSettings.cs`, `Main.cs` | Unchanged from Sprint 22 (round 2 removed the saved option and its menu toggle). |

Observer corrections (Codex round 1): release rows carry the flight's serial and source as its own events last saw them (R1-F1);
damage is keyed by the flight it belongs to and still counted five game seconds after a release (R1-F3); the observer cells require
the hit points lost to equal the hit's own dealt damage exactly (R1-F5).

Offline: `FallSettlementTests` (the same flight's completed landing settles once; a pending release waits, then settles or ends at
the time; yielded, foreign, gone and failed releases, another reason, another or a later flight, the character gone and airborne
again never injure); `FallEvidenceRulesTests` (the harness verdicts accept the measured cases and reject an extra injury, an omitted
or duplicated rule, a wrong recipient, a fabricated or duplicated product row, a wrong final height, an ungrounded release, an
impact before contact and an ineffective pause); `FallRulesTests` (only a miss by five with the option on is a fall; 3.047999 m none, 3.048 m one, 6.096 m two, 9.000 m two,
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

Both runs pass every check with passing guarded verdicts. Since round 4 (s23-7: FA `040155Z`, CotW `040535Z`, passing) the cells also compare the row's own before= height with the owned and
measured start, and the carrier after the drop (1.952 m) or touchdown (0.000). Since round 3 (s23-6: FA `032303Z`, CotW `032645Z`, passing) each hit cell also requires the row's own after-height (1.952 m for
the drop, 0.000 for the touchdown, matching the measured elevation and carrier), one rule to the flyer in all, the failed check and
a non-negative age; the touchdown is measured on the placement surface. Since round 2 (s23-4: FA `023324Z`, CotW `023706Z`, passing) each hit
cell also requires the current hit as the row's most recent entry (its damage, from the ally, within the window), the harness's own
listener seeing exactly that one rule, the hit points lost equal to it, and the movement measured: the 10 ft drop to exactly the
height before less 3.048 m, or the touchdown released and on the navigation floor.

Not observed in this checkpoint: the Fly spell's expiry and dispel through the observer (their descent itself is covered by
`s13-fly-descent-open`, passing in Sprints 16-18), a knock-out or death in the air, provider damage at a lift change, and every E2/E3
item (a measured single descent with damage, thresholds, Feather Fall, the player's notice and consent). Those are the next steps.

## E2 · the first fall (`s23-fall-open`)

The pilot on, a Wings flyer in the open area, hits by the game's own `RuleDealDamage` from the ally with the Fly check's d20
forced (the fall's own d6 are the game's). Since round 2 every verdict (`tools/RuntimeHarness/FallEvidenceRules.cs`) reconciles
what the harness measures itself (every engine damage rule to the flyer through its own rulebook listener, hit points before and
after, the height before the hit, and each frame whether the unit is released and on the navigation floor) with the product's
report. Since round 3 elevation is measured as the entity above the engine's placement raycast surface
(`NativeProbe.GroundBelow`; the navigation anchor keeps the query's height on this planar navmesh, as the native contract
records), grounded as released with the native carrier at zero on that surface; the measured elevation, the carrier and the owned
height must agree before the hit, and the dice follow the measured elevation. s23-6 (FA `032435Z`, CotW `032836Z`), every check
passing with guarded verdicts passed: before each hit elevation, carrier and owned height 5.000 m (2.500 m in the low cell); the
drops measured at 1.952 m (elevation and carrier); every fall measured on the surface with the carrier at 0.000; the 5 m impacts
4 and 3 (FA, CotW), the paused ones 4 and 1. Since round 4 (s23-7: FA `040325Z`, CotW `040726Z`, every check passing) the
harness also observes the Fly check itself through its own d20 listener: one die per hit, the margin DC 10 less the die and the Fly
modifier read before the hit (7 for every miss by five or more, 2 for the miss-by-two cell, on both stacks); the disable recovery
requires completed, measured contact; the pause is undone only where the harness made it, and the activation change is restored to
its captured value and read back. s23-5 (FA `024720Z`, CotW `024931Z`), before round 3's measurement:

| Cell | FA | CotW |
|---|---|---|
| Exposure | no saved setting holds the fall; the lab switch starts off | the same |
| Switch off, a miss by five or more at 5 m | the 10 ft drop; one hit rule, HP lost = the hit (3) | the same (4) |
| Switch on, a miss by two | the 10 ft drop; HP lost = the hit (4) | the same (3) |
| Switch on, a miss by five or more at 5 m | grounded (measured); one engine impact rule of 1d6 at or after the first grounded frame (5); HP lost 9 = hit 4 + impact 5; one agreeing product row; no later wing check | the same (impact 5, HP 7 = 2 + 5) |
| Switch on, a miss by five or more at 2.5 m | grounded; no impact rule; HP lost = the hit | the same |
| Switch on, Flight disabled on the first frame the fall is pending | the fall pending at the disable; no impact rule; HP lost = the hit (3); no fall row | the same |
| Switch on, paused the frame the fall begins | the pause in effect throughout (measured); the fall pending; no impact and no HP change while paused; after the resume one impact of 1d6 (5) | the same (6) |
| The switch changed while airborne | refused; changed on the ground | the same |

s23-4 (`a0987335`) passed the same cells but the disable one, whose disable in the hit's own frame came before the deferred wing
check (no fall began; no injury): the cell now disables on the first frame a fall is pending.

Not delivered yet: native recovery cells beyond the disable (a failed placement, a foreign carrier takeover, a replacement flight
and a source return are covered by `FallSettlementTests` only), the measured descent (the fall is a safe landing followed by the damage, not a descent with first contact),
an authenticated involuntary support loss as a second positive case, a ledge under the flyer (the fall uses the height above the
floor beneath), prone on lethal damage, saves during the event, a Feather Fall source qualified natively, the reaction rules, and
E3's consent, notice and preview (the fall is not available to players at all).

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
| s23-4 | `a098733` | observe FA `023324Z`, CotW `023706Z`; fall FA `023455Z`, CotW `023858Z` | the observer passes on both stacks with the independent hit verdicts; every fall check passes on both stacks but the disable cell (the cell's own timing) |
| s23-5 | disable cell | fall FA `024720Z`, CotW `024931Z` | every fall check passes on both stacks; guarded verdicts passed |
| s23-6 | round 3 corrections | observe FA `032303Z`, CotW `032645Z`; fall FA `032435Z`, CotW `032836Z` | every check passes on both stacks; guarded verdicts passed |
| s23-7 | round 4 harness corrections | observe FA `040155Z`, CotW `040535Z`; fall FA `040325Z`, CotW `040726Z` | every check passes on both stacks; guarded verdicts passed |

## Status (parked for the owner)

After four review rounds the fall's safety defects are closed (Codex rounds 3 and 4 cleared R2-F1, R2-F2 and R2-F4) and the
harness verdict refinements of round 4 are corrected and run (s23-7, not yet reviewed). What remains is E1-E3 scope not delivered
in this draft: the observer's complete event provenance and rule identity (R1-F1, R1-F3), the second positive fall cause (R1-F2),
the protected spell and gameplay controls (R1-F6), a measured descent with saves (R1-F7), first contact with ledges and prone
(R1-F8), a qualified Feather Fall with its reaction (R1-F9), and consent, previews and player outcome reporting (R1-F10). The fall
stays available only to the isolated lab; no player can reach it.
