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
   target, whole 1 m steps). It first presses the player's own height key for the creature once: **this build refuses it** ("only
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
| s28-3 | | pass | The AI attacks **mid-descent** (refused at 4.02 m), and Flight holds the altitude over the ground under the flyer: walking from its spawn ground (0.525) onto the party's (≈ 0.85) raised its feet 0.32 m and the retry was refused at 4.04 m. The plan now sets the altitude over the target's ground and prices the change of altitude Flight charges. |
| s28-4 | | fail | Spawned at 6 m the creature started combat before the lab takeoff, which Flight refused outside its turn (fixture order; corrected by spawning at 9 m and walking the party closer). |
| s28-5, s28-6, s28-7 | `51cdfbaf` (s28-7) | pass | Round 1 (reviewed): one `TrySetAltitude` order 6 → 3.82 m, then the AI walked about 6.5 m and hit. Codex R1 found the snapshot stale, the budget unread, the order neither stepped nor timed, and the reach checked over one floor only. |
| s28-8 | `c4b758b7` | fail, both | The round-2 pilot pressed the player's height key: refused for the creature by this build's party boundary. The snapshot read 18.288 m: the turn's remaining time also holds the standard action's movement. (The first FA launch, `204706Z`, produced no result and was relaunched by the batch.) |
| s28-9 | `74b3b5fc` | CotW pass, FA fail | The key refusal recorded, lab steps charged 0.328 s each, the move action's own 9.144 m. On FA the party stood 8.49 m away: the walk and the 3 m whole-step descent, 9.49 m, exceeded the move, and the shadow ended the turn (the turn ended by itself, idle, like the control). |
| s28-10 | `580d5bd7` | fail, both | A 4 m party walk changed nothing: the creature notices the party at 8.49 m and combat starts there. From 6 m the plan is 9.49 m on both stacks: the shadow ends the turn. |
| s28-11 | `d2368866` | pass, both | From 5 m (the control still out of reach) the plan is 8.49 / 8.41 m: two charged steps, a walk and a hit (table above). |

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

## Receipts

`RECEIPTS.md` (sanitized: gate, preflight and provider identity per block s28-1 to s28-11) and `records/` (the sanitized `pilot28`
stages of every run, with run IDs, commits, binary and fixture identities and verdicts; the counterexamples included).
