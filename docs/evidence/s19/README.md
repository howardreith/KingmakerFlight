# Sprint 19 · fight, reposition, fight again · evidence

Draft PR #48 on `claude/flight-s19-combat`, from `main` at `9b5cb3c` (release 0.1.6 over #46). Version 0.1.6 and the
defaults unchanged (spell flight, experimental destinations and the maneuverability pilot off); R29 (b), Q4 (b) and the
save protections unchanged. Native runs: the isolated DESKTOP lab, fixture `FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks`
(sha256 `4735a069…f4d7`), Flight alone (FA) and Call of the Wild 1.14.4c-2.1 (CotW), through the guarded launcher after the
exact-commit gate and the no-launch preflight on both stacks. Run folders, logs and saves stay private; sanitized per-run
records (identities, guarded verdict, restoration and release, every check, the cell records) are in [`records/`](records/).

Three kinds of reading are kept apart below: the **harness assertion** (a check in the run, pass, fail or not shown when
its precondition was not met), the **guarded verdict** (the launcher's own outcome for the run: checks, restoration,
release), and the **observed behaviour** (the recorded readings the check judged). The cells' clicks are a player's clicks
through the game's pointer (injected input), except the five-foot step of `s19-next-open`, which the harness gives through
the game's ground-click handler directly (`PlaytestAttackCellsScenario`); physical mouse and controller input are not tested.

**Guarded verdicts, plainly (Codex R1-F14).** Every turn-based run from `r2-7` to `r4-1` has the guarded verdict **failed**:
the launcher fails a run with any check not shown, and each of them has at least one (the obstructed target on every one).
"No check failed" below means no harness assertion failed; it does not mean a passing guarded verdict. The real-time,
height and next runs of `r3-1` and `r4-1` have passing guarded verdicts. The real-time run `20261229T085221Z` failed its
approach check and its teardown ("did not leave the unit grounded and released"; the next run's restoration and release
were clean). The walker boundary outcome is not universal: across the earlier candidates six of twenty walker rows placed
inside a positive margin cast (both in `20261229T104744Z`), and the disabled walker of `134111Z` travelled 1.067 m with
0.984 m left. The Fly boundary stop of `135020Z` was shown at a 0.093 m ground step, inside the restored 0.1 m limit only
by that reading. `081453Z` (the per-tick stop on a longer path) is now in `records/`.

## What the player gets

- With Acid Splash on automatic use, a click on an enemy in range casts once; beyond range the character approaches to
  legal range at its height and casts once, in turn-based and real-time combat (paused or not), on Wings and the Fly spell,
  on both stacks.
- In turn-based combat an enemy that moves away during the approach is not followed: the game aims where it stood at the
  click, for a walking character too. Flight now says the target was out of range, and the next click casts. In real time
  the approach followed the moved enemy and cast, for walker and flyer alike.
- In turn-based combat, a flyer whose move action is spent no longer throws away its standard action on an approach it
  cannot finish: the order is refused before it moves, or stopped where the move action ends, with the reason, and a target
  in range can still be attacked. A walking character keeps the game's own behaviour (it spends the action and casts
  nothing). An approach the move action affords runs as before (boundary pursuit: walker and flyer cast).
- High above an enemy the flyer cannot be hit in melee and cannot hit back in melee; enemies under their own AI pick other
  targets or end their turns, with one or the whole party airborne; after landing, melee works again.

## Product changes (against `main`)

| Change | Where | Offline tests |
|---|---|---|
| A player's own standard-action attack or ability for a Flight-held airborne flyer, on its own turn-based turn, is refused before any travel when its straight travel to the approach radius exceeds the move action's remainder (5 mm of float noise), and the same check on every tick stops it on the way if the path proves longer; an affordable approach, final step included, always runs. Approach refusals have their own log, apart from the vertical-reach refusals. Grounded characters, real time and AI orders are unchanged. | `Core/ApproachBudget`, `Native/ReachGuard.RefuseSpentApproach`, `FlightApi.ApproachRefusalLog` | `ApproachBudgetTests` |
| The vertical-reach refusal of an attack runs first (Codex R1-F1). | `Native/ReachGuard.Prefix` | |
| The approach-ended message names the actual end: out of range (the game aims where the target stood), out of sight, or out of actions, and offers a re-order only when one can act (R1-F8). | `Core/ApproachOutcome`, `Native/FlightAim.TickApproaches` | `ApproachOutcomeTests` |
| A floor stop notice identical to the one still showing for the same character is not repeated within its display time (after another message replaced it, a new order meeting the same stop is told again) (the party AI re-issued Acid Splash after each stop in real time: 45 identical lines in one cell, run `20261229T085221Z`). The stop itself still applies every time. | `Core/RepeatNotice`, `Native/FlightAim.FloorStop` | `RepeatNoticeTests` |

Player guidance: [`docs/CONTROLS.md`](../../CONTROLS.md) (combat paragraph).

## A1 · the counterfactual

Lab cells `s19-combat-open` (turn-based, Wings), `s19-combat-spell-open` (turn-based, a wingless Fly recipient),
`s19-combat-rt-open` and `s19-combat-rt-spell-open` (real time with pause). One unit plays three matched actors on one
site: the **walker with Flight disabled** (the engine's own behaviour, the control), the **same walker with Flight
active**, and the **flyer** at 0.5 m. Default controls. Acid Splash on automatic use. Two opponents (AI off) keep the fight
alive.

**The site.** The S17 attack cells were stopped by the camp's dialogue cutscene. ThornRiverCamp's `KressleDialogueScriptZone`
reports bounds 2.4 m across and 14.5 m from the open spot, yet its membership reaches within 5.7 m of it (runs
`20261229T034134Z`, `034948Z`); no fight footprint within 160 m is 20 m clear of it (`040417Z`). The fights run at Nettles
Crossing, 25.5 m from the nearest contained point of any active zone, measured on a 2 m membership grid; placements and
spending lines keep 3 m from any zone. Every run reports **no cutscene lock and no zone entry** in any cell. The earlier
site failures are retained in the run list below.

**Matched geometry (R1-F4).** Every keyed cell starts from the fight's home point (a scripted placement, which Flight keeps
at its height and does not treat as a teleport; in real time the airborne flyer flies home on a ground order instead, with
the party AI held for the stand-down) and places the opponent on the bearing the walker's cell chose, at the same distance.
A pair is compared only when distance and placement sight match and the bearing is the same or both lines are level
(`CombatRules.MatchedGeometry`). Bearings, coordinates, line spans and end points are in the records.

**What a credited cell is (R1-F5, F6).** A player's click through the pointer (no handler stand-in), by the intended actor
(Flight's activation, airborne or not), whose dispatched order (captured at `UnitCommands.Run`, the game's click
predictions excluded) is the default ability at the intended target; one cast attempt, one cast and it the intended one,
within the approach radius and in sight at the cast's own moment, the height band through the approach, the cast after a
pause's resume and none during it.

## A2 · the three casts

Current candidate DLL `d891f1af…` (`r4-1`, both stacks); it differs from `7483c544…` (`r3-1`) only in the approach-ended
message's invitation (offered only when the movement left covers the travel, R1-F8). The earlier candidate `0c37ffce…`
(`r2-7`..`r2-9`) differed in the 5 cm tolerance, the shared refusal log and the notice suppression. Base DLL `65371d46…` (0.1.6).

| Cell | Walker, Flight disabled | Walker, Flight active | Flyer |
|---|---|---|---|
| In range | one cast, no travel | the same | the same, at 0.5 m |
| 3 m beyond range | approach ~3 m to 10.14 m, one cast | the same | the same, at 0.5 m throughout |
| Real time, paused midway | held 2 s (0 m), cast after the resume | the same | the same |
| Manual selection (game's targeting) | approach, one cast | — | the same, at 0.5 m |
| Ordinary ranged weapon (light crossbow) | one attack, no travel | — | the same, at 0.5 m |
| Moving, turn-based (enemy 1 m farther after 0.3 m) | stops at the approach end set at the click, no cast; re-order casts once | the same | the same; told "the target was out of range when the approach ended … Click the target again"; re-order casts once |
| Moving, real time | follows the moved target and casts once | the same | the same, at 0.5 m |
| Spent (move action under 0.1 m left, standard held), enemy 1.5 m beyond range | approaches on the standard action's movement, no cast, standard gone; the in-range target then gets nothing | the same as the walker | **refused before moving**: no travel, standard kept, "not enough movement left to reach range and still act (needs 4.9 ft, 0.2 ft left before the standard action)"; the in-range target on the same turn gets one cast |
| Boundary, 0.3 m inside the remainder | approach, one cast | the same | approach, one cast (pursuit preserved) |
| Boundary, 0.03 m beyond the remainder | runs past it, no cast, standard gone | the same | candidate `0c37ffce`: stopped 0.24 m before the move action's end (the path 10% longer than the straight line), standard kept, the reason given, the in-range target then cast at; candidates `7483c544` and `d891f1af` (no tolerance): refused before any travel, the reason given, the in-range target then cast at (r3-1 CotW; r4-1 FA needs 1.005 m with 0.975 m left, CotW 1.056 m with 1.026 m left, 0.0 m moved, movement unchanged, a fresh message) |
| Obstructed target | not shown: no point within range on the site where the pointer sees the enemy and the actor has no line of sight | | |

## A3 · the next order (`s19-next-open`)

The walker with Flight disabled and the flyer each, one turn per cell, both stacks (`20261229T104242Z` FA, `111933Z` CotW,
19/19 each): two affordable ground orders (2 m, then 2 m at a right angle) then a click in range casts once at height; a
Stop 0.3 m into an approach ends it with nothing cast and the same click again approaches and casts once; after an approach
that failed on a retreating enemy, a sharp turn and a straight continuation each travel as asked; the target's death during
the approach ends it with the standard action kept and another enemy in range is then cast at once; after the game's
five-foot step a click in range casts once with no approach; and the flyer's direct height order (Page Up through the game
window's key messages) after the step is either carried out and charged or refused with the reason.

## A4 · height (`s19-height-open`)

Both stacks (`20261229T103916Z` FA, `111550Z` CotW, 12/12 each). The flyer's own weapon (a flail; automatic use off) hits
the melee kobold beside it at 0.5 m. At 5 m the game's own turn-based click prediction rejects the attack before any order
exists: no attack, no travel, the standard action kept (an attack that is issued and then refused by Flight's vertical
reach guard is told its reason). Both enemies (melee and ranged, their own AI) take their turns with the flyer at 5 m and
again with the whole party at 5 m (the ally's takeoff and climb on its own turns); every enemy turn ends by itself, the melee
kobold attacking the grounded ally or doing nothing when no one is reachable. After a landing on its own turn the flyer's
weapon hits again on the next.

**Engagement** (`r2-9`: FA `20261229T122120Z`, CotW `122534Z`, 13/13 each). The melee kobold placed beside the actor, then a
player's 4 m ground order straight out of its reach: the grounded control (Flight active, landed) draws the kobold's attack of
opportunity on both stacks; the flyer at 0.5 m draws it the same; at 5 m it draws none.

## Runs

| Block | Commit | Product DLL | Runs | Result |
|---|---|---|---|---|
| base-1 … base-8 | `3d4ce37` … | `65371d46` | `20261229T031318Z` … `041221Z` | site selection (retained above); no cell reached |
| base-9 … base-11 | … `f35dc99` | `65371d46` | `042034Z`, `043126Z`, `043623Z`, `043927Z`, `044955Z` | first full fights; moving pair; the spent outcome on the base product |
| cand-1 … cand-4 | `0b47c09` … `104eb0d` | `4bb9378f` | `050344Z` … `062214Z` | the first refusal (round 1's candidate) |
| r2-1 … r2-6 | `e0866ea` … | `00070179`, `0c37ffce` | `070328Z` … `100111Z` | round-1 corrections, iterations (records of r2-7 onward) |
| **r2-7** | `fbd3248` | `0c37ffce` | FA `101225Z`…`104242Z`, CotW `104744Z`…`111933Z` | real time, Fly real time, height and next pass on both stacks; turn-based: no failure, spent preconditions not reached (short final spending orders pointed at the actor's own body) and the obstructed target not found |
| **r2-8** | `dbaaf01` | `0c37ffce` | FA TB `113116Z`, Fly TB `114021Z`; CotW TB `114934Z` (24/25), Fly TB `115832Z` (25/26) | CotW: every check passes except the obstructed target (not found). FA: the same, and the flyer's spent precondition missed (0.109 m left; the Fly flyer's last spending order was charged past its 1.097 m remainder) |

**Each flyer spent cell on the candidate DLL `0c37ffce`, shown and passing:** FA TB `20261229T093557Z` (r2-6), FA Fly
`101225Z` (r2-7), CotW TB `114934Z`, CotW Fly `115832Z` (r2-8); the unshown readings are retained in `records/`. Every
other cell passes on both stacks in r2-7/r2-8 except the obstructed target.

| **r2-9** | `da20eef` | `0c37ffce` | height FA `122120Z`, CotW `122534Z` (13/13 each); TB FA `123008Z` (24/25) | the engagement comparison; the wider obstructed search (24 bearings, 5 distances) still finds no obstructed point on the site |

| **r3-1** | `c57499d` | **`7483c544`** | FA `130833Z`…`133632Z`, CotW `134111Z`…`141115Z` | the current candidate (no tolerance; separate approach refusal log; notice suppression only while showing). No check failed. Real time, Fly real time, height (13/13) and next (19/19) pass on both stacks; CotW TB 24/25 with the boundary stop refused before any travel (needs 1.042 m, 1.012 m left; the walker with Flight disabled ran 1.07 m past its remainder and lost the action); unshown: the obstructed target (every TB run), one spent pair per stack, and the Fly boundary cells (no line level to 0.1 m, R2-F2's restored limit) |

| **r4-1** | `0e951f1` | **`d891f1af`** | FA `144117Z`…`151130Z`, CotW `151636Z`…`154827Z` | the current candidate. No check failed. Real time, Fly real time, height (13/13) and next (19/19) pass on both stacks; TB 24/25 on both stacks: the flyer's spent refusal and the boundary stop (R3-F1's narrow excess, no travel, fresh refusal) pass on FA and CotW, the walker controls lose the action; Fly TB (FA 23/26, CotW 22/26): the flyer's spent cell passes on FA, the Fly boundary cells unshown (no line level to 0.1 m) and the spent precondition missed on CotW; the obstructed target unshown on every TB run |

Every run released its reservation, reported no leak and left the owner profile unchanged; no launch failure in r2-7, r2-8,
r2-9, r3-1 or r4-1.

## Codex round 1 · dispositions

| Finding | Disposition |
|---|---|
| R1-F1 spent guard masks vertical reach | Fixed: the vertical-reach refusal runs first. |
| R1-F2 estimate admits unaffordable approaches | Fixed: re-measured every tick, stopped before the remainder is passed; native boundary cells above, the 0.100/0.058 m case in the tests. |
| R1-F3 threshold widened | Fixed: back at 0.1 m; 0.1003 m stays unshown (test); spending improved instead. |
| R1-F4 geometry | Fixed: home point, the walker's bearing, `MatchedGeometry` with its negatives. |
| R1-F5 handler stand-in | Fixed: pointer clicks only; the dispatched order's ability and target; actor state in the credit (`PlayerOrderShown`). |
| R1-F6 endpoint instead of execution | Fixed: `ExecutionLegal` at the cast's own moment, with rejection controls. |
| R1-F7 moving | Fixed: real shift (≥ 0.9 m, a precondition), real re-orders on the same turn and action, no early stop, the out-of-range reason (`MovingVerdict`). |
| R1-F8 message | Fixed: `ApproachOutcome`. A native sight-loss case needs an obstacle the site lacks; that branch is offline only. |
| R1-F9 spent follow-up | Fixed: `SpentFollowUp` (same turn object, another opponent, pointer, in range and sight, action held, no approach). |
| R1-F10 stationary and real-time spell | Fixed except the obstructed target (searched every run, not found on the site). |
| R1-F11 A3 | Mostly delivered (above). Not covered: an aimed order (destination controls are experimental and off by default), loss of sight (no obstacle), forced movement, and the forced stopping tick (it belongs to the real-time climb confirmation with the pilot on, a different setup). |
| R1-F12 A4 | Delivered: reach low and high, enemy AI choices and natural turn completion with one and all airborne, ranged opposition, landing and the next action, and the engagement (attack of opportunity) comparison, both stacks. Not covered: flank, reach-weapon and touch boundaries, cover. |
| R1-F13 cleanup | Fixed: pause, automatic use and selected ability restored only while they hold the scenario's value, with the readback recorded; Flight's activation left to the harness teardown's own undo. |
| R1-F14 records and reproduction | Fixed: `records/` and the reproduction below. |

## Codex rounds 2–3 · where the review stands

Verified by the reviewer in round 3: R1-F1 (separate approach refusal log), R1-F3, R2-F1 (an affordable step runs), R2-F2
(the 0.1 m placement limit), R2-F3 (notice suppression only while showing). Corrected after round 3 and run in `r4-1`: R1-F8
(the invitation to click again only when the movement left covers the travel), R3-F1 (the boundary stop needs the narrow
excess, no travel and a fresh refusal; passes on both stacks), R1-F13 (an abort restores the captured targeting only while
it is still the scenario's). Still open as the reviewer framed them: the deeper rigor of R1-F4..F7 and F9 (binding each
click to the native rule event, the last native aim and the first legal opportunity), R1-F2's sight and passage costs in
the estimate, R1-F14's record reconciliation as asked, and the native scope of R1-F10..F12 listed under Remaining risk. The
controller accepts deferring those only through an owner amendment, so this draft is parked for Howie's decision.

## Two-mode reproduction (for Howie, about ten minutes)

On a disposable profile with Flight enabled and its defaults (pilot and destination controls off). One character with
Wings (or the Fly spell, with spell flight enabled) and Acid Splash set to automatic use (right-click its action bar icon).
A fight against at least two enemies on open ground.

**Turn-based**

1. On her turn click the Wings icon: she takes off to 0.5 m. End the turn.
2. Click an enemy about 3 m beyond Acid Splash's range: she flies to range at 0.5 m and casts once.
3. Next turn, click an enemy in range: one cast, no movement.
4. Next turn, click the floor about 20 ft away (one move action; the move preview shows it): she flies there. Then click an
   enemy just outside range: nothing moves, the standard action stays, and the message reads "Acid Splash was not used:
   not enough movement left to reach range and still act (needs … ft, … ft left before the standard action)". Click an
   enemy that is in range: one cast. (Before this sprint the second click flew about 1.5 m, spent the standard action and
   cast nothing.)
5. Optional: Page Up to about 5 m, switch automatic use off and click a melee enemy directly below: no attack is made (the
   game's cursor refuses it), nothing moves.

**Real time**

1. Turn-based mode off. Airborne at 0.5 m, click an enemy beyond range and press Space while she is on the way. She holds
   still while paused; press Space again: she reaches range and casts once.
2. Click an enemy in range: one cast.

Expected in both: no silent click (a click either acts or says why), no cast from beyond range, no change of height on the
way, and the next click after a refusal works.

## Remaining risk

- **Open observation:** in one Wings real-time run (`20261229T085221Z`), after the harness's scripted 7.7 m return of the
  airborne flyer, Flight refused its approaches ("cannot verify the supporting floor here") where both walkers went through;
  the same return in Fly-spell real time and in turn-based combat was followed by ordinary approaches. Not reproduced since
  the real-time cells fly the flyer home; the floor guard's reading after a scripted relocation is not established.
- The travel estimate is the straight horizontal distance less the approach radius; the per-tick stop covers a longer path,
  so the flyer stops early rather than spending the standard action.
- The approach's sight branch, an obstructed target, loss of sight, forced movement, an aimed order, the forced stopping
  tick, flank, reach weapons, touch delivery and cover are not covered natively in this sprint. Smallest next probes: an
  obstructed target and loss of sight need a qualified site with an obstacle inside Acid Splash's range (none on the Nettles
  Crossing site; the tavern doorway of `s16-attack-indoor` is the nearest fixture); the aimed order needs the experimental
  destination controls (off by default) on the same cells; the forced stopping tick needs the real-time climb confirmation
  over a moving walk of `s18-climb-checks-open` with an external shove along the walk's heading.
- All inputs are injected through the game's pointer and key messages; physical mouse and controller input are not tested.
