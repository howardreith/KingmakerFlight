# S01-A native evidence

Sanitized record of the Sprint 1 PR A native runs on DESKTOP. Full evidence (full-resolution screenshots, transition
videos, timelines, logs, owner inventories) stays in the lab's local `evidence\native\<runId>` folders; nothing here
contains raw logs, save data or personal paths. Reduced stills of the current product are in `s01a/` (each captioned
with its run ID and product DLL hash). Every run used the disposable, profile-isolated game copy and the owner-supplied,
mod-free development fixture (Human Ranger, Valerie, Linzi, Amiri; `SpiderCave` area). Combat mode: none (the party
was out of combat; real time). Turn-based combat is not exercised in PR A.

The controller's `native` gate (`-Scenario s01a-elevation`, which also runs the `s01a-teardown` abort scenario) prints the same record (checks, stage observations, writer trace, hold, sweep, stills,
input, teardown, runtime identity, restoration) for the candidate it ran on; its log is the authoritative record for
that candidate.

## Run history (PR A native runs, in order)

| Run | Commit | Outcome | Owner state |
|---|---|---|---|
| `20261128T041754Z` | `b9efaff` | Launcher stopped in its inventory step (PowerShell serialization defect); nothing staged or launched | unchanged |
| `20261128T041956Z` | `b9efaff` | **Isolation incident, stopped by the supervisor.** The copy's `app.info` still named `Owlcat Games`, so Unity wrote its player log to the owner's `output_log.txt` (a log the game rewrites on every launch). Saves, settings registry, Steam remote mirror and the live installation were unchanged. The previous log content (70,006 bytes) was not backed up and could not be restored. Fixed in `bd634b2`. | `output_log.txt` overwritten |
| `20261128T042409Z` | `bd634b2` | Fixture load failed (`Game.LoadGameFromMainMenu` skips base mechanics); fixed in `f6a5e0b` | unchanged |
| `20261128T043242Z` | `f6a5e0b` | **Real OS input passed** (record: `s01a/real-input-20261128T043242Z.json`); reach checks failed only because neither unit held a melee weapon | unchanged |
| `20261128T043446Z` – `20261128T044418Z` | `84b6979` – `b4f1ac7` | All product checks of the round-1 candidate passed; real input not run (foreground refused) | unchanged |
| `20261128T051743Z` | `be1e694` | All checks of the corrected harness passed **including real input** (balanced key pairs) | unchanged |
| `20261128T051934Z` | `f598496` | All checks passed; real input not run; writer trace attributed (below) | unchanged |

Product DLL bytes: `b36af6ba…` through `b4f1ac7`; `48ebfd13…` from the round-1 corrections on (deterministic build).

Real input: the harness sends OS key events only while the game window holds the Windows foreground and never sends
input to another application; a key-up always follows a key-down. On the unattended desktop another application often
held the foreground and Windows refused the request, so those runs record real input as `not_run`.

## Current product: native run `20261128T051934Z-s01a-elevation`

Scenario `s01a-elevation` · verdict **pass** (status passed, real input not_run) · candidate `f598496129762f51c9547b9a48917fae6cc61717` (clean: True) · product DLL SHA-256 `48ebfd13699dbed4ca5d5dc24ebce5c8b3547384d28f77ceeae3537355be1560` (MVID `c0bbeb55-b3bd-4da4-b82c-2b52f4d1d975`) · harness SHA-256 `c00620aef32f2e33ae6072f2e572cb796305706e674aa68d92192ac8d2362878` · fixture SHA-256 `3405d7c813668ad6…` · game exit code 0, terminated by launcher: False

### Environment and runtime identity (measured at launch)

- Disposable copy: Kingmaker.exe `94a779c5423199fc…`, Assembly-CSharp `3b6450ffec440e29…`, UMM runtime 0.33.2.0, Harmony12 1.2.0.1, app ID 640820, app.info company KMFlightTest; windowed 1600x900.
- Area `SpiderCave` (`b10e86516b6437d45a629931c30936fe`), mode Default, in combat: False, turn-based combat: False.
- Flyer **Valerie** (Valerie_Companion, HumanRace, corpulence 0.5); reference unit **Amiri**.

### Isolation (resolved in-process) and restoration

- `unityPersistentDataPath` → test identity (KMFlightTest)
- `unityConsoleLogPath` → run evidence folder
- `gamePersistentDataPath` → run-owned profile
- `savePath` → run-owned profile
- `areaCache` → run-owned profile
- Steam remote-storage replication blocked: Initialize, PullUpdates, RegisterSave, DeleteSave; save upload enabled: False.
- Owner inventory (profile tree, registry key, Steam remote mirror, live install Mods/loader/root), exact comparison: digest before `6b9055ea04b60ca0…`, after `6b9055ea04b60ca0…`; leak False; differences 0; repaired 0; copy Mods emptied True; clean True.

### Checks

| Result | Check |
|---|---|
| PASS | product loaded and enabled |
| PASS | fixture is inside the isolated profile |
| PASS | grounded move (before-flight): native move order moved, stopped near its target and stayed on sampled ground |
| PASS | baseline: flyer is grounded (carrier 0, entity on its surface) |
| PASS | baseline: ally is within native melee reach of the flyer |
| PASS | raised: takeoff accepted and carrier, entity and view measured at the requested altitude |
| PASS | raised: rendered model lifted with the entity (not a view-only offset) |
| PASS | raised: grounded ally unaffected |
| PASS | hold: idle unit stable at the owned altitude for 6 s (no drift, snap or competing writer) |
| PASS | sweep: every labelled altitude was accepted and measured at that height |
| PASS | attack query: native IsReach changes with mechanical altitude; reciprocal at every point; in reach at 0.5 m, not at 8 m |
| PASS | landed: landing from a measured 3 m completed; carrier 0, entity on its surface, nothing owned |
| PASS | landed: native melee reach restored |
| PASS | grounded move (after-landing): native move order moved, stopped near its target and stayed on sampled ground |
| PASS | interruption precondition (disable): takeoff accepted and measured at 4 m |
| PASS | interruption: disabling the mod while airborne lands the unit |
| PASS | interruption: re-enabled cleanly |
| PASS | interruption precondition (fault): takeoff accepted and measured at 4 m |
| PASS | interruption: a fault during a product write releases the unit to the ground |
| PASS | interruption precondition (foreign): takeoff accepted and measured at 3 m |
| PASS | interruption: a foreign height writer is never overridden; ownership is relinquished |
| PASS | interruption precondition (area-unload): takeoff accepted and measured at 3 m |
| PASS | interruption: area unload while airborne released this unit; reloaded unit grounded and unowned |
| PASS | repeat: five measured takeoff/land cycles end grounded with nothing owned |

Real input: **not_run** (Windows did not give the game window the foreground; no key was sent).

### Flyer observations at the visual stages (metres)

| Stage | Carrier (FlyHeight) | Entity Y | View Y | Entity−view | Surface Y | Entity above surface | Model lowest above surface | Overhead clearance (ground / any layer) | Nav anchor Y | Owned altitude |
|---|---|---|---|---|---|---|---|---|---|---|
| before | 0.000 | 0.276 | 0.276 | 0.0000 | 0.275 | 0.001 | -0.126 | - / - | 0.276 | - |
| raised | 3.000 | 3.275 | 3.275 | 0.0000 | 0.275 | 3.000 | 2.887 | - / - | 3.275 | 3.000 |
| restored | 0.000 | 0.275 | 0.275 | 0.0000 | 0.275 | -0.000 | -0.154 | - / - | 0.275 | - |

Grounded control (Amiri): carrier 0.000, entity above surface 0.000 before; 0.000 while the flyer was raised.

Hold: 169 frames over 6.0 s, unit moving: False, entity Y range 0.00000, max entity−view 0.00000, max carrier error 0.00000, owned altitude 3.0.

Grounded move (before-flight): travelled 2.54 m, 0.06 m from target, 26 sampled frames, 0 without ground, max distance from surface 0.002 m, carrier 0.0.

Grounded move (after-landing): travelled 2.51 m, 0.02 m from target, 27 sampled frames, 0 without ground, max distance from surface 0.001 m, carrier 0.0.

### Writer trace (engine position writers that apply the carrier, by caller, per stage)

| Stage | Writer ← caller | Calls |
|---|---|---|
| grounded-move-before | `UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement` | 24 |
| takeoff | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 1 |
| sweep | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 10 |
| landing | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 1 |
| grounded-move-after | `UnitMovementAgentBase.Move <- Kingmaker.View.UnitMovementAgent.TickMovement` | 25 |
| interrupt-disable | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 2 |
| interrupt-fault | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 2 |
| interrupt-foreign | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 1 |
| interrupt-foreign | `ForcePlaceAboveGround <- KingmakerFlight.RuntimeHarness.ElevationScenario+<Interruptions>d__19.MoveNext` | 1 |
| interrupt-area-unload | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 2 |
| cycles | `ForcePlaceAboveGround <- KingmakerFlight.Native.UnitFlightBody.Place` | 10 |

No stage listed means no writer call in it (the 6 s hold made none).

### Native melee query against altitude

`IsReach` via `DistanceTo` → `GeometryUtils.MechanicsDistance`; both directions.

| Altitude (m) | Measured above surface | Vertical (m) | Horizontal (m) | Mechanics distance (m) | Reach limit (m) | Flyer→ref | Ref→flyer |
|---|---|---|---|---|---|---|---|
| 0.5 | 0.500 | 0.51 | 1.30 | 1.30 | 1.61 | True | True |
| 1.0 | 1.000 | 1.01 | 1.30 | 1.30 | 1.61 | True | True |
| 1.5 | 1.500 | 1.51 | 1.30 | 1.30 | 1.61 | True | True |
| 2.0 | 2.000 | 2.01 | 1.30 | 1.30 | 1.61 | True | True |
| 3.0 | 3.000 | 3.01 | 1.30 | 1.51 | 1.61 | True | True |
| 4.0 | 4.000 | 4.01 | 1.30 | 2.01 | 1.61 | False | False |
| 5.0 | 5.000 | 5.01 | 1.30 | 2.51 | 1.61 | False | False |
| 6.0 | 6.000 | 6.01 | 1.30 | 3.01 | 1.61 | False | False |
| 8.0 | 8.000 | 8.01 | 1.30 | 4.01 | 1.61 | False | False |

### Stills (full-resolution originals in the lab evidence folder)

| Still | Bytes | SHA-256 | Committed reduction |
|---|---|---|---|
| 01-before.png | 2336968 | `1652da256bd4bd5df5cd3555bd96b72619706f04011ab4bda2dbb46ab0d95cea` | `s01a/20261128T051934Z-s01a-elevation-01-before.jpg` |
| 02-elevated.png | 2333952 | `2bc38d8652eda68c53961deb5cb47c64366a62f4b78f00633fedc3065d740744` | `s01a/20261128T051934Z-s01a-elevation-02-elevated.jpg` |
| 03-elevated-6m.png | 2336012 | `0e608c1173cd8f5239e69b41ace99ee169b99da1f07f5a2e9a66ee78a0052b01` | `s01a/20261128T051934Z-s01a-elevation-03-elevated-6m.jpg` |
| 04-restored.png | 2336873 | `13d818d59cd1d6b8327bde07ed7171047e3fc538a52494d6a9d64cd84b9db684` | `s01a/20261128T051934Z-s01a-elevation-04-restored.jpg` |
| 05-final.png | 2130707 | `5e17f53c79fe038e55747dc9c292db28e3e1d6cba9eb93c29c4aabdea2f475bb` | - |

Teardown: harness patches removed True; unit grounded and unowned: True.
