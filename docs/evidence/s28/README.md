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
by Flight to 6 m on its own bound source with the developer override off; the party (on the ground) then walks 3 m closer and combat
starts. Three of the creature's turns, its own AI throughout ("moved" is the horizontal displacement from the turn's start to its end, not the path length):

1. **Control**, pilot off, at 6 m.
2. **Pilot**: once its turn is `Preparing` or `Acting`, the harness checks eligibility (its turn, AI on, alive, in combat, not in the
   party, hostile to the party, held by Flight, the maneuverability pilot off), takes a fresh snapshot (positions, Flight's holds, each
   unit's side, the movement left in this turn, the standard action) and replays it through `AerialShadow` (a Wings flyer, pilot off,
   reach kept over both the floor where the order is given and the floor at the target, whole 1 m steps). The chosen height change is
   carried out through the player's own height key, one 1 m step at a time (Flight's timed, interruptible vertical motion, each step
   charged by its turn budget and waited until it settles). Any attack is still its own AI's. (Round 1 used one `TrySetAltitude` order;
   Codex S28 R1-F3.)
3. **Flight disabled**: it lands; its own AI.

The launcher reads the stage itself (`Get-PilotProblems`, with negative controls in `tests/runtime/Test-RuntimeLab.ps1`): the
creature's own granted Wings and bound buff (`b00344e4…`, `BuffWingsDraconicRed`, developer override off), its blueprint, hostility and
carriers, both participants, each phase's ownership and carrier heights at the start and end, the party's explicit grounded fields,
travel consistent with positions, every turn ended by itself (a turn the harness had to end is a stall, R1-F7), and in the pilot turn
only a step taken in the eligible creature's acting turn from a fresh snapshot with movement and the standard action, carried out in
accepted 1 m steps each charged against the turn's movement and reaching the ordered altitude within Flight's bounds. It records what
the AI did without prescribing it.

| Turn | s28-5 FA | s28-6 FA | s28-6 CotW |
|---|---|---|---|
| Control (6 m) | no command, no move, ended itself in 2.0 s; Flight refused 2 attacks (5.69 m counts 2.85 m; reach 2.01 m) | same, 2.1 s | same, 1.4 s |
| Pilot | ordered 6 → 3.82 m at +0.64 s; moved 6.44 m (horizontal displacement, start to end); **hit the flyer**; no new refusal; ended itself in 5.6 s | 6 → 3.82 m; 6.55 m displacement; hit; 5.3 s | 6 → 3.82 m; 6.45 m displacement; hit; 5.4 s |
| Flight disabled | landed; attacked the flyer twice (hits); ended itself | same | same |

### What the runs discriminated (first failures preserved)

| Run | Result | What it established |
|---|---|---|
| s28-1 | fail | The pilot step called at the turn switch (status `Scrolling`) is refused by Flight's turn budget, which accepts only `Preparing` or `Acting`; the party's source watch does not follow an enemy flyer. |
| s28-2 | pass | Called in the acting turn the order is carried out (6 → 4.35 m); the AI's attack is then refused **at the boundary** (4.02 m counts 2.0096 m against 2.0096 m): the plan now aims 0.1 m inside the reach. |
| s28-3 | pass | The AI attacks **mid-descent** (refused at 4.02 m), and Flight holds the altitude over the ground under the flyer: walking from its spawn ground (0.525) onto the party's (≈ 0.85) raised its feet 0.32 m and the retry was refused at 4.04 m. The plan now sets the altitude over the target's ground and prices the change of altitude Flight charges. |
| s28-4 | fail | Spawned at 6 m the creature started combat before the lab takeoff, which Flight refused outside its turn (fixture order; corrected by spawning at 9 m and walking the party closer). |
| s28-5, s28-6 | pass | The pilot's height step lets the creature's own AI reach and hit; the identical control stays idle; Flight disabled is the ground baseline. |
| s28-7 | pass | The final commit `51cdfbaf` with the launcher's own stage reader, both stacks: the same three turns (pilot 6 → 3.82 m, 6.43 / 6.50 m walked, a hit, ended itself). |

From 9 m the corrected plan (6.99 m walk plus a 2.18 m descent) exceeds one move (9.144 m), and the shadow ends the turn; that case is a
test (`AerialShadowTests.TheAltitudeIsPlannedOverTheTargetsGround`).

## Not delivered (owner decision)

- Any product pilot: the allowlist, the off-by-default option, charm, faction and possession changes, story, unique and summon exclusions.
- The other J1 controls: a moving target, an obstruction, a range change, loss of the source mid-turn, an invalid landing, a newly
  available target, all targets unreachable with the pilot (the control shows the native AI's idle turn), real-time combat.
- J2 (ranged or caster) and J3 (campaign non-interference across several decisions, scripted entry, summoning, loading).
- The pilot's own costs (maneuverability pilot on) and the Fly spell's takeoff remain refused in the shadow, as in S27.

## Receipts

`RECEIPTS.md` (sanitized: run IDs, commits, binary and fixture identities, verdicts) and `records/` (the sanitized `pilot28` stages of every run, the early counterexamples s28-1 to s28-4 included).
