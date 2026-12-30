# Sprint 28 evidence · enemy pilots (harness-confined)

## Scope and why it is confined

The mission's prerequisites are not met: S27's census and observation found no creature that Flight holds in play (the Airborne trait
grants bonuses, not height), the party candidate (S19–S26) is parked for owner decisions, and effect geometry beyond Glitterdust is not
qualified. Per the mission, the work stays in the disposable harness. **Nothing in the product gives any unit an AI controller**: no
option, no allowlist, no patch. The only product source touched is the game-free `Core/AerialShadow.cs` (not wired into play), which
the harness compiles from the same file. Version 0.1.6, defaults unchanged.

## J1 · one melee unit, in the lab

`s28-pilot-open` (`tools/RuntimeHarness/EnemyPilotScenario.cs`). The S27 lead, a Soul Eater (`CR7_SoulEaterStandart`, corpulence 0.9,
`ClawLarge1d6` 0.6096 m, 3.048 m/s), spawned 9 m from the party (where it does not notice it), is given the Wings in the lab and lifted
by Flight to 5 m on its own bound source with the developer override off; the party (on the ground) then walks towards it, it notices
the party at about 8.5 m and combat starts. Three of the creature's turns, its own AI throughout ("moved" is the horizontal displacement
from the turn's start to its end, not the path length):

1. **Control**, pilot off, at 5 m.
2. **Pilot**: once its turn is `Preparing` or `Acting`, the harness checks eligibility (its turn, AI on, alive, in combat, not in the
   party, hostile to the party, held by Flight, the maneuverability pilot off), takes a fresh snapshot (positions, Flight's holds, each
   unit's side, the move action's own travel left as the product's Sprint 19 approach budget reads it, the standard action) and replays
   it through `AerialShadow` (a Wings flyer, pilot off, reach kept over both the floor where the order is given and the floor at the
   target, whole 1 m steps). It first calls the player's descend command for the creature once, through Flight's command API as the height key does (no key input): **this build refuses it** ("only
   controllable party members can fly in this build", `FlightControls.NotControllable`), nothing moves and nothing is charged. Each 1 m
   step is then one lab order (`TrySetAltitude`), charged by Flight's turn budget at the Wings' rates. That order lands the step at
   once: it is not the player's timed, interruptible descent, which only the product pilot (an owner decision) could open to a
   creature. Any attack is still its own AI's.
3. **Flight disabled**: it lands; its own AI.

The launcher reads the stage itself (`Get-PilotProblems`, with negative controls in `tests/runtime/Test-RuntimeLab.ps1`): the
creature's own granted Wings and bound buff (`b00344e4…`, `BuffWingsDraconicRed`, developer override off), its blueprint, hostility and
carriers, both participants, each phase's ownership and carrier heights at the start and end, the party's explicit grounded fields,
travel consistent with positions, every turn ended by itself (a turn the harness had to end is a stall, R1-F7), and in the pilot turn
only: a step taken in the eligible creature's acting turn from a fresh snapshot with movement and the standard action, the player's key
refused for the creature at no cost, then accepted 1 m lab orders each charged against the turn's movement, reaching the ordered
altitude within Flight's bounds. It records what the AI did without prescribing it.

### Round 3 result (s28-12, commit `fdb98d4f`)

The pilot bound to the census creature (`2fa5425c75b55b5488bfc99d81538cca`) with each target's eligibility read from its own relationship
to the creature, no committed command at dispatch and both rechecked before every step; the launcher's stricter reading (the planned
target's weapon rule, continuous one-metre charges, the control's starting positions, the bound source instance at each active turn's
start and end).

| Turn | FA `20261230T215341Z` | CotW `20261230T215521Z` |
|---|---|---|
| Control (5 m) | no command, no move, no weapon rule; ended itself in 2.0 s; Flight refused 2 attacks (4.69 m counts 2.35 m, 4.67 m counts 2.33 m; reach 2.01 m); the standard action kept, move cooldown 0 | same, 1.5 s |
| Pilot | at +0.71 s: eligible, move action 9.144 m, plan "altitude 3.00 m (feet at 3.86 m), priced 7.96 m" on Flight Tester; the player's key refused at no cost; 5 → 4 → 3 m, each charged 0.3281 s; its own AI moved 6.06 m and made one weapon attack on Flight Tester (**miss**; distance 1.91 m within 2.01 m, sight clear, 2.96 m of height inside the reach rule); the standard action spent; ended itself in 5.7 s | priced 8.41 m; the same; moved 6.43 m; one attack on Flight Tester (**hit**; 1.98 m within 2.01 m, 2.97 m of height); 5.3 s |
| Flight disabled | landed; two weapon attacks on Baron (hits); ended itself | landed; two on Flight Tester (hits); 4.0 s |

The bound source instance was the same at the setup and at both active turns' start and end on both stacks. The move cooldown read at the
end of the pilot turn is 3.0 on both stacks: the engine fills it when the attack is made, so that reading does not itself show the move
fitting; the fit is the plan's price against the move action (7.96 / 8.41 of 9.144 m) and the charges (0.656 s) plus the walk.

### Round 2 result (s28-11, commit `d2368866`)

| Turn | FA `20261230T211854Z` | CotW `20261230T212028Z` |
|---|---|---|
| Control (5 m) | no command, no move, ended itself in 1.4 s; Flight refused 2 attacks (4.69 m counts 2.35 m and 4.67 m counts 2.33 m; reach 2.01 m) | same |
| Pilot | at +0.47 s: move action 9.144 m, plan "altitude 3.00 m (feet at 3.86 m), priced 8.49 m"; the player's key refused at no cost; 5 → 4 → 3 m, each step charged 0.328 s (6.000 → 5.672 → 5.344 s left); then its own AI moved 6.54 m and **hit the flyer**; no new refusal; ended itself in 5.6 s | priced 8.41 m; the same refusal and steps; moved 6.53 m; hit; 5.3 s |
| Flight disabled | landed; attacked the flyer twice (hits); ended itself in 4.2 s | same, 4.0 s |

### What the runs discriminated (first failures preserved)

| Run | Commit | Result | What it established |
|---|---|---|---|
| s28-1 | | fail | The pilot step called at the turn switch (status `Scrolling`) is refused by Flight's turn budget, which accepts only `Preparing` or `Acting`; the party's source watch does not follow an enemy flyer. |
| s28-2 | | pass | Called in the acting turn the order is carried out (6 → 4.35 m); the AI's attack is then refused **at the boundary** (4.02 m counts 2.0096 m against 2.0096 m): the plan now aims 0.1 m inside the reach. |
| s28-3 | | pass | Measured: round 1's single order (an immediate setter) set 6 → 4.147 m at +0.51 s (feet at 4.672 m: planned over the spawn floor, 0.525 m). The creature's own AI then walked 3.86 m; its end feet were at 4.872 m at the same altitude, so the floor under it rose from 0.525 m to about 0.726 m (+0.201 m, inferred as feet minus altitude). Flight refused an attack on A at 4.02 m (counts 2.01 m against 2.0096 m), then one on B at 4.04 m; no attack was rolled. (This memo earlier called it a mid-descent attack and a 0.32 m rise: the setter is immediate and the rise is 0.201 m.) The plan now keeps the reach over both floors, and since round 3 also refuses an unchanged-height attack that would leave the reach at the target (`AerialShadowTests.TheUnchangedHeightAttackKeepsReachAtTheTarget`). |
| s28-4 | | fail | Spawned at 6 m the creature started combat before the lab takeoff, which Flight refused outside its turn (fixture order; corrected by spawning at 9 m and walking the party closer). |
| s28-5, s28-6, s28-7 | `51cdfbaf` (s28-7) | pass | Round 1 (reviewed): one `TrySetAltitude` order 6 → 3.82 m, then the AI walked about 6.5 m and hit. Codex R1 found the snapshot stale, the budget unread, the order neither stepped nor timed, and the reach checked over one floor only. |
| s28-8 | `c4b758b7` | fail, both | The round-2 pilot called the player's descend command (the height key's API, no key input): refused for the creature by this build's party boundary. The snapshot read 18.288 m: the turn's remaining time also holds the standard action's movement. (The first FA launch, `204706Z`, produced no result and was relaunched by the batch; its own transaction is in `RECEIPTS.md`.) |
| s28-9 | `74b3b5fc` | CotW pass, FA fail | The key refusal recorded, lab steps charged 0.328 s each, the move action's own 9.144 m. On FA the party stood 8.49 m away: the walk and the 3 m whole-step descent, 9.49 m, exceeded the move, and the shadow ended the turn (the turn ended by itself, idle, like the control). |
| s28-10 | `580d5bd7` | fail, both | A 4 m party walk changed nothing: the creature notices the party at 8.49 m and combat starts there. From 6 m the plan is 9.49 m on both stacks: the shadow ends the turn. |
| s28-11 | `d2368866` | pass, both | From 5 m (the control still out of reach) the plan is 8.49 / 8.41 m: two charged steps, a walk and a hit (table above). |
| s28-12 | `fdb98d4f` | pass, both | Round 3: the same turns under the stricter binding and reading; FA's attack missed, CotW's hit (table above). |
| s28-13 | `157a2b87` | pass, both | The parked candidate (exactly one attack required; the committed-command check per step): FA `221808Z` and CotW `221943Z` each priced 8.41 m, two charged steps, a 6.45 m walk and one hit on Flight Tester at 1.97 m. |

From 9 m the corrected plan (6.99 m walk plus a 2.18 m descent) exceeds one move (9.144 m), and the shadow ends the turn; that case is a
test (`AerialShadowTests.TheAltitudeIsPlannedOverTheTargetsGround`). s28-9 FA and s28-10 are its native counterpart: when the plan
does not fit the move action the shadow changes nothing and the creature's turn is the control's.

## Not delivered (owner decision)

- Any product pilot: the allowlist, the off-by-default option, charm, faction and possession changes, story, unique and summon
  exclusions; opening the player's timed height key to a creature (refused by the party boundary, s28-8).
- The other J1 controls: a moving target, an obstruction, a range change, loss of the source mid-turn, an invalid landing, a newly
  available target, all targets unreachable with the pilot (s28-9 FA and s28-10 show the shadow's fallback natively; the control shows
  the native AI's idle turn), real-time combat.
- J2 (ranged or caster) and J3 (campaign non-interference across several decisions, scripted entry, summoning, loading).
- The pilot's own costs (maneuverability pilot on) and the Fly spell's takeoff remain refused in the shadow, as in S27.
- The planned route is straight-line travel to the approach radius; the creature's own AI chooses its actual path.
- Exercised natively only on the valid path: the per-step invalidation (a target changing sides, charm or possession, the creature's
  control or turn changing) and a move restriction exist in the harness and are not provoked; the approach is not revalidated while
  the creature's own AI walks; facing at the attack is not recorded.
- The packet's literal version (0.1.5) against the released 0.1.6 baseline: kept at 0.1.6 pending the owner's disposition.

## Receipts

`RECEIPTS.md` (sanitized: gate, preflight and provider identity per block s28-1 to s28-13, and the s28-8 no-result launch's own guarded transaction) and `records/` (the sanitized `pilot28`
stages of every run, with run IDs, commits, binary and fixture identities and verdicts; the counterexamples included).
