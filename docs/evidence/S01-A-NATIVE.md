# S01-A native evidence

Sanitized record of the Sprint 1 PR A native runs on DESKTOP. Full evidence (screenshots, transition videos, timelines,
logs, owner inventories) stays in the lab's local `evidence\native\<runId>` folders; nothing here contains raw logs,
save data or personal paths. Every run used the disposable, profile-isolated game copy and the owner-supplied,
mod-free development fixture (Human Ranger, Valerie, Linzi, Amiri; `SpiderCave` area). Combat mode: none (the party
was out of combat; real time). Turn-based combat is not exercised in PR A.

## Run history (all PR A native runs, in order)

| Run | Commit | Outcome | Owner state |
|---|---|---|---|
| `20261128T041754Z` | `b9efaff` | Launcher stopped in its inventory step (PowerShell serialization defect); nothing staged or launched | unchanged |
| `20261128T041956Z` | `b9efaff` | **Isolation incident, stopped by the supervisor.** The copy's `app.info` still named `Owlcat Games`, so Unity wrote its player log to the owner's `output_log.txt` (a log the game rewrites on every launch). Saves, settings registry, Steam remote mirror and the live installation were unchanged. The previous log content (70,006 bytes) was not backed up and could not be restored. Fixed in `bd634b2`. | `output_log.txt` overwritten |
| `20261128T042409Z` | `bd634b2` | Fixture load failed (`Game.LoadGameFromMainMenu` skips base mechanics); fixed in `f6a5e0b` | unchanged |
| `20261128T043242Z` | `f6a5e0b` | Elevation, hold, landing, grounded movement and all interruption releases passed; **real OS input passed** (game held the foreground; Space toggled the native pause twice); reach checks failed only because neither unit held a melee weapon | unchanged |
| `20261128T043446Z` | `84b6979` | All product checks passed with a melee-armed pair; real input failed (window not foreground) | unchanged |
| `20261128T043725Z`, `20261128T043948Z` | `01a87be`, `be8ee2b` | Same; foreground still refused by Windows | unchanged |
| `20261128T044203Z` | `9ffd6e6` | **All product checks passed** (controller `native` gate); real input recorded `not_run` | unchanged |

The product DLL is byte-identical across all of these runs (SHA-256 `b36af6ba…f884`, deterministic build); later commits
changed only the harness, launcher and documentation.

Real input: the harness sends OS key events only while the game window holds the Windows foreground and never sends
input to another application. On the unattended desktop another application usually held the foreground and Windows
refused the request, so later runs record real input as `not_run`. The demonstration is run `20261128T043242Z`:
foreground acquired, Space down/up delivered twice, `Game.IsPaused` went false → true → false through the game's own
pause binding.

## Native run `20261128T044203Z-s01a-elevation`

Scenario `s01a-elevation` · result **passed** · candidate `9ffd6e6b10dd3f3c795ff198898aac4b60dca7e8` (clean: True) · product DLL SHA-256 `b36af6ba0a2c03f8d8ec994a830f7838c568c799f7cc5cac6fb5a78cdb43f884` (MVID `f6931b54-06c8-4c7d-8212-25199cbf3bea`) · harness `6c124cec761eb999…` · fixture SHA-256 `3405d7c813668ad6…` · game exit code 0

### Environment

- Machine DESKTOP; disposable game copy (Assembly-CSharp `3b6450ffec440e29…`, UMM runtime 0.33.2.0, Harmony12 1.2.0.1), launched directly, windowed 1600x900.
- Area `SpiderCave` (`b10e86516b6437d45a629931c30936fe`), mode Default, in combat: False, turn-based combat: False.
- Flyer **Valerie** (Valerie_Companion, HumanRace, corpulence 0.5); reference unit **Amiri**.

### Isolation (resolved in-process)

- `unityPersistentDataPath` → test identity (KMFlightTest)
- `unityConsoleLogPath` → run evidence folder
- `gamePersistentDataPath` → run-owned profile
- `savePath` → run-owned profile
- `areaCache` → run-owned profile
- Steam remote-storage replication blocked: Initialize, PullUpdates, RegisterSave, DeleteSave; save upload enabled: False.
- Owner inventory (profile tree, registry key, Steam remote mirror, live install Mods/loader/root): digest before `6b9055ea04b60ca0…`, after `6b9055ea04b60ca0…`; changes 0; restored from backup 0; copy Mods emptied: True.

### Checks

| Result | Check |
|---|---|
| PASS | product loaded and enabled |
| PASS | fixture is inside the isolated profile |
| PASS | grounded move (before-flight): native move order completes on the ground |
| PASS | baseline: flyer is grounded (carrier 0, entity on its surface) |
| PASS | baseline: ally is within native melee reach of the flyer |
| PASS | takeoff accepted |
| PASS | raised: carrier, entity and view all at the requested altitude |
| PASS | raised: rendered model lifted with the entity (not a view-only offset) |
| PASS | raised: grounded ally unaffected |
| PASS | hold: stable raised idle for 6 s (no drift, snap or competing writer) |
| PASS | attack query: native IsReach changes with mechanical altitude (true grounded, false at 8 m) |
| PASS | attack query: reciprocal native query agrees at every sampled altitude |
| PASS | landed: carrier 0, entity back on its surface, product owns nothing |
| PASS | landed: native melee reach restored |
| PASS | grounded move (after-landing): native move order completes on the ground |
| PASS | interruption: disabling the mod while airborne lands the unit |
| PASS | interruption: re-enabled cleanly |
| PASS | interruption: a fault during a product write releases the unit to the ground |
| PASS | interruption: a foreign height writer is never overridden; ownership is relinquished |
| PASS | interruption: area unload while airborne releases ownership; reloaded unit grounded |
| PASS | repeat: five takeoff/land cycles end grounded with nothing owned |

Hold (6.0 s at the requested altitude): entity Y range 0.00000 m, max entity/view delta 0.00000 m, max carrier error 0.00000 m.

### Native melee query against altitude

`IsReach` via `DistanceTo` → `GeometryUtils.MechanicsDistance`; both directions.

| Altitude (m) | Vertical (m) | Horizontal (m) | Mechanics distance (m) | Reach limit (m) | Flyer→ref | Ref→flyer | Model lowest above surface (m) |
|---|---|---|---|---|---|---|---|
| 0.5 | 0.51 | 1.30 | 1.30 | 1.61 | True | True | -0.11 |
| 1.0 | 1.01 | 1.30 | 1.30 | 1.61 | True | True | 0.88 |
| 1.5 | 1.51 | 1.30 | 1.30 | 1.61 | True | True | 1.39 |
| 2.0 | 2.01 | 1.30 | 1.30 | 1.61 | True | True | 1.89 |
| 3.0 | 3.01 | 1.30 | 1.51 | 1.61 | True | True | 2.88 |
| 4.0 | 4.01 | 1.30 | 2.01 | 1.61 | False | False | 3.89 |
| 5.0 | 5.01 | 1.30 | 2.51 | 1.61 | False | False | 4.89 |
| 6.0 | 6.01 | 1.30 | 3.01 | 1.61 | False | False | 5.37 |
| 8.0 | 8.01 | 1.30 | 4.01 | 1.61 | False | False | 7.33 |

Full evidence (screenshots, transition videos, timeline, logs, inventories) is kept in the lab's local evidence folder under this run ID.
