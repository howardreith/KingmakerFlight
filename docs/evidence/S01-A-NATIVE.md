# S01-A native evidence

Sanitized record of the Sprint 1 PR A native runs on DESKTOP. Full evidence (full-resolution screenshots, transition
videos, timelines, logs, owner inventories) stays in the lab's local `evidence\native\<runId>` folders; nothing here
contains raw logs, save data or personal paths. Reduced stills from run `20261128T055509Z` (commit `ff0a553`) are in `s01a/` (each captioned
with its run ID and product DLL hash). Every run used the disposable, profile-isolated game copy and the owner-supplied,
mod-free development fixture (Human Ranger, Valerie, Linzi, Amiri; `SpiderCave` area). Combat mode: none (the party
was out of combat; real time). Turn-based combat is not exercised in PR A.

The controller's `native` gate (`-Scenario s01a-elevation`, which also runs the `s01a-teardown` abort scenario) prints
the same record (checks, problems, stage observations, writer trace, hold, sweep, stills, input, teardown, runtime
identity, restoration) for the candidate it ran on; its log is the authoritative record for that candidate. The runs
below are developer runs, each labelled with the commit and builds it actually used; none of them stands in for a
later candidate's gate receipt.

## Run history (PR A native runs, in order)

| Run | Commit | Product DLL | Outcome | Owner state |
|---|---|---|---|---|
| `20261128T041754Z` | `b9efaff` | `b36af6ba…` | Launcher stopped in its inventory step (PowerShell serialization defect); nothing staged or launched | unchanged |
| `20261128T041956Z` | `b9efaff` | `b36af6ba…` | **Isolation incident, stopped by the supervisor.** The copy's `app.info` still named `Owlcat Games`, so Unity wrote its player log to the owner's `output_log.txt` (a log the game rewrites on every launch). Saves, settings registry, Steam remote mirror and the live installation were unchanged. The previous log content (70,006 bytes) was not backed up and could not be restored. Fixed in `bd634b2`. | `output_log.txt` overwritten |
| `20261128T042409Z` | `bd634b2` | `b36af6ba…` | Fixture load failed (`Game.LoadGameFromMainMenu` skips base mechanics); fixed in `f6a5e0b` | unchanged |
| `20261128T043242Z` | `f6a5e0b` | `b36af6ba…` | **Real OS input passed** (record `s01a/real-input-20261128T043242Z.json`); reach checks failed only because neither unit held a melee weapon | unchanged |
| `20261128T043446Z` – `20261128T044418Z` | `84b6979` – `b4f1ac7` | `b36af6ba…` | All product checks of the round-1 candidate passed; real input not run (foreground refused) | unchanged |
| `20261128T051743Z` | `be1e694` | `48ebfd13…` | All checks of the round-1 corrections passed **including real input** (record `s01a/real-input-20261128T051743Z.json`) | unchanged |
| `20261128T051934Z` – `20261128T052624Z` | `f598496` – `81ef85b` | `48ebfd13…` | All checks passed (elevation and teardown scenarios); real input not run | unchanged |
| `20261128T055441Z` | `ff0a553` | `4fb7a219…` | Stopped at staging: the new loader-settings baseline had not been recorded yet; recovered (`leak=False`) after re-preparing the copy | unchanged |
| `20261128T055509Z`, `20261128T055631Z` | `ff0a553` | `4fb7a219…` | Round-2 corrections (harness `d0b5e012…`): all elevation checks passed **including real input** (atomic `SendInput` pairs, record `s01a/real-input-20261128T055509Z.json`); teardown proof passed (below) | unchanged |
| `20261128T055831Z`, `20261128T055957Z` | `038f771` | `4fb7a219…` | Gate receipt of the round-3 candidate (harness `038eff8e…`): every check passed; real input **not_run** (foreground refused); teardown proof passed | unchanged |

Real input: the harness sends OS key events only while the game window holds the Windows foreground and never sends
input to another application. On the unattended desktop another application often held the foreground and Windows
refused the request, so those runs record real input as `not_run`.

## Developer run `20261128T055509Z-s01a-elevation` (commit `ff0a553`, harness `d0b5e012…`)

Scenario `s01a-elevation` · verdict **pass** (status passed, real input pass) · candidate `ff0a55343f1635e04193278397bc1e646856c4cb` (clean: True) · product DLL SHA-256 `4fb7a219a0e76ac558b44ca859b2a876116e8ac89bc492ce7543f1a362ab40c2` (MVID `421afb37-40da-4dfe-80ea-fb2e80951c61`) · harness SHA-256 `d0b5e012c3e4b7a78be74c1d40fb82dc27af9ee1c740866a445dd3779f04f67d` · fixture SHA-256 `3405d7c813668ad6…` · game exit code 0, terminated by launcher: False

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
- Owner inventory (profile tree, registry key, Steam remote mirror, live install Mods/loader/root), exact comparison: digest before `1bd900c0cf8beb2b…`, after `1bd900c0cf8beb2b…`; leak False; differences 0; repaired 0; copy Mods emptied True; clean True.

### Checks

| Result | Check |
|---|---|
| PASS | product loaded and enabled |
| PASS | fixture is inside the isolated profile |
| PASS | real input: atomic OS Space presses delivered to the game reach its native pause binding |
| PASS | grounded move (before-flight): native move order moved, stopped near its target and stayed on sampled ground |
| PASS | baseline: flyer is grounded (carrier 0, entity on its surface) |
| PASS | baseline: ally is within native melee reach of the flyer |
| PASS | raised: takeoff accepted and carrier, entity and view measured at the requested altitude |
| PASS | raised: rendered model lifted with the entity (not a view-only offset) |
| PASS | raised: grounded ally unaffected |
| PASS | hold: idle unit stayed put at the measured owned altitude for 6 s (no drift, snap or competing writer) |
| PASS | sweep: every labelled altitude was accepted and measured at that height |
| PASS | attack query: native IsReach changes with mechanical altitude; reciprocal at every point; in reach at 0.5 m, not at 8 m |
| PASS | pre-landing: return to 3 m accepted and measured |
| PASS | landed: landing completed; carrier 0, entity on its surface, nothing owned |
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

Real input: **pass**.

### Flyer observations at the visual stages (metres)

| Stage | Carrier (FlyHeight) | Entity Y | View Y | Entity−view | Surface Y | Entity above surface | Model lowest above surface | Overhead clearance (ground / any layer) | Nav anchor Y | Owned altitude |
|---|---|---|---|---|---|---|---|---|---|---|
| before | 0.000 | 0.276 | 0.276 | 0.0000 | 0.275 | 0.001 | -0.120 | - / - | 0.276 | - |
| raised | 3.000 | 3.275 | 3.275 | 0.0000 | 0.275 | 3.000 | 2.892 | - / - | 3.275 | 3.000 |
| restored | 0.000 | 0.275 | 0.275 | 0.0000 | 0.275 | -0.000 | -0.112 | - / - | 0.275 | - |

Grounded control (Amiri): carrier 0.000, entity above surface 0.000 before; 0.000 while the flyer was raised.

Hold: 171 frames over 6.0 s, unit moving: False, max entity displacement 0.00000 m, max view displacement 0.00000 m, max entity−view 0.00000 m, height above the measured surface 3.000–3.000 m (0 frames without ground), max carrier error 0.00000, owned altitude 3.0.

Pre-landing return to 3 m: measured 3.000 m above the surface, carrier 3.000.

Grounded move (before-flight): travelled 2.53 m, 0.06 m from target, 26 sampled frames, 0 without ground, max distance from surface 0.002 m, carrier 0.0.

Grounded move (after-landing): travelled 2.50 m, 0.02 m from target, 27 sampled frames, 0 without ground, max distance from surface 0.001 m, carrier 0.0.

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
| interrupt-foreign | `ForcePlaceAboveGround <- KingmakerFlight.RuntimeHarness.ElevationScenario+<Interruptions>d__24.MoveNext` | 1 |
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
| 01-before.png | 2337804 | `0997f4b49edfda960cdc80c8ac00ae867d8e3928a63cf7feb033f6c9f1267b2b` | `s01a/20261128T055509Z-s01a-elevation-01-before.jpg` |
| 02-elevated.png | 2336753 | `4118c50d80072c04bd5e81933fb46f4a7257a88e2a4fe6b16f624e3a5b86a0a5` | `s01a/20261128T055509Z-s01a-elevation-02-elevated.jpg` |
| 03-elevated-6m.png | 2335022 | `c63461b5ab76129dd3093aca56d60b2191c3149db35dbd196b9475b7179dd5eb` | `s01a/20261128T055509Z-s01a-elevation-03-elevated-6m.jpg` |
| 04-restored.png | 2337289 | `39608fdb8494949e4ec9c67d891d4064020f519852da6050a6700e89deb73ea6` | `s01a/20261128T055509Z-s01a-elevation-04-restored.jpg` |
| 05-final.png | 2132710 | `f00c71d9119667a5625d598c2b4c0687e6b2553926f7b971159e09aabbdbec82` | - |

Teardown: harness patches removed None; unit grounded and unowned: True.

## Teardown proof: native run `20261128T055631Z-s01a-teardown`

Scenario `s01a-teardown` on the same candidate: after the takeoff was measured at 3 m the
scenario threw outside any product call with the next diagnostic read armed to fail. Verdict **pass**
(status error, expected controlled abort). Teardown record: pre-cleanup observation `failed: harness injected diagnostic read failure`;
plan: land through the product (the product held the flyer); product landing `done` (landed: True);
after cleanup carrier 0.0, entity -0.0000 m above its surface,
entity−view 0.0000 m, product records 0; grounded and released: **True**.
Owner inventory: leak False, clean True; game exit code 0, terminated: False.

## DATA continuation (2026-12-04)

The sprint moved to the machine DATA (DESKTOP unreachable). DATA has the same qualified game build (Assembly-CSharp
`3b6450ff…`); its disposable copy was created on DATA and validated file by file (45,006 files) before use; the copy's
installed loader runtime is UMM 0.33.0.0 (`63e5baf7…`; DESKTOP's copy had 0.33.2) with Harmony12 1.2.0.1. Window
messages, not SendInput, deliver keys (see `docs/VALIDATION.md`). The DESKTOP runs above remain the historical record
for their own candidates; the `041956Z` output-log incident stays disclosed and is not erased by later clean runs.

**Scope of the DATA evidence.** Serialized Flight-only operation: every DATA run held Flight's neutral reservation and
lock from admission through restoration, and the other Kingmaker sessions on DATA (Gunslinger, Mounted Combat) held
their native work while Flight announced it held the lane; their entrypoints do not participate in the reservation, so
exclusion against them rests on that serialization plus Flight's process and lock checks (which end a run on any other
game or loader process). The entry-script self-tests exercise admission and release against disposable separate-process
contenders, not sibling labs.

**Fixture on DATA.** The DESKTOP SpiderCave fixture is not available on DATA. At the owner's request a mod-free fixture
was made by the supervised fixture tool `s00-make-fixture` (run `20261204T140913Z`, verdict passed, owner state
unchanged): a new vanilla campaign in `JamandisMansionThroneroom` (prologue) with the pregenerated fighter as main
character ("Flight Tester") and the pregenerated paladin recruited through the game's own recruitment and given a new
`StandardFlail` (a copy of the fighter's weapon blueprint); both melee-armed, out of combat. Master SHA-256
`964da49c…`. Five earlier tool runs (`134050Z`, `135323Z`, `135600Z`, `135850Z`, `140311Z`) failed while the tool was
developed (game not entered, empty-handed recruits, save completion observed on the wrong object); each restored
cleanly with owner state unchanged and released its reservation.

**Gate receipt on candidate `002fdd6`** (product DLL `2df405fd…`, MVID `a61ca078-…`; controller `native` gate, 190 s):

| Run | Scenario | Verdict | Notes |
|---|---|---|---|
| `20261204T141127Z` | `s01a-elevation` | **pass** | Every required check passed; window-message input **pass** (Space toggled the native pause and back while the game held the foreground). |
| `20261204T141307Z` | `s01a-teardown` | **pass** | Controlled abort after a confirmed 3 m takeoff with the diagnostic read and first ownership-count read armed to fail; both injected failures observed; product landing ran; grounded and released. |
| `20261204T141351Z` | `s01a-deadline` | **pass** | Airborne product record at the host's deadline; teardown released the unit before the outer cutoff. |

All three: owner inventories compared exactly with no difference, copy Mods emptied and loader settings restored,
Flight lock and reservation released, Unity test profile `…\LocalLow\KMFlightTest\Pathfinder Kingmaker` checked
before launch.

Measured on `20261204T141127Z` (fighter; reference unit the paladin with `StandardFlail`): surface Y 1.381; raised to
3 m with carrier, entity and view at Y 4.381 (entity/view delta 0); 6 s hold over 194 frames with zero displacement and
carrier error; altitude sweep 0.5–8 m each accepted and measured exactly; native `IsReach` in reach both ways at
0.5–3 m (mechanics distance 1.3–1.5) and out of reach both ways at 4–8 m (2.0–4.0); landing restored carrier 0 and the
surface; grounded move orders before flight (2.49 m, stopped 0.009 m from target) and after landing (2.50 m, 0.005 m);
the writer trace attributes the takeoff and landing placements to `UnitFlightBody.Place`. Interruptions (disable,
fault, foreign writer, area unload) and five takeoff/land cycles passed.

Reduced DATA stills (960 px, captioned with run, stage, commit and product DLL) are in `s01a/DATA-20261204T151448Z-s01a-elevation-0[1-4]-*.jpg`, from the developer run of the round-2 corrections (`b4d75bf`, product DLL `798e747e…`; that run also passed the new airborne loader-unload step); the controller gate receipts of the submitted candidate are the authoritative record for it.

Limitation: the throne room's pillars partly occlude the flyer in the raised stills (the raised model shows as the
engine's occlusion silhouette); the measurements, not the framing, establish the elevation. Visual acceptance of the
hover presentation remains the owner's.

## Round-4 head on DATA (2026-12-05)

The round-4 corrections (harness preconditions, cleanup retry, unload bookkeeping, the shared pause sequence, the
stricter verdict) were run natively on `cc93a1f` (product DLL `0890cd05…`) in the isolated DATA copy:

| Run | Scenario | Verdict |
|---|---|---|
| `20261205T022503Z` | s01a-elevation | passed: 35 of 35 checks; window-message input pass (toggle and back settled, no undo needed); summary `final` |
| `20261205T022645Z` | s01a-teardown | passed: controlled abort, both injected failures observed, product landing completed |
| `20261205T022721Z` | s01a-deadline | passed: deadline stop with the participant airborne, grounded teardown |

The elevation run includes the new handoff-acquisition precondition (paused, owned at the carrier value, no pit part
present), the harness cleanup yielding to the native writer, the refused-then-completed loader unload (teardown recorded
the unload only after the second callback confirmed it), and the persisted writer trace the verdict now certifies:
sweep 9 and return-to-3 m 1 placements, all by `UnitFlightBody.Place`, and no writer during the idle hold. Every run
released its Flight lock and reservation; owner profile, registry, Steam mirror and live install were unchanged.

## Round 5 on DATA (2026-12-05): corrections for the Pro review of `deebfc1`

**R3-F3 investigation: an unmarked writer assigning exactly Flight's 3 m.** The scenario stage (`SameValueHandoff`)
first lands from 3 m with no foreign write (the control), then takes off to 3 m again. While Flight owns the unit with
no native-writer marker (no pit part, no running flight ability), the harness assigns `UnitEntityData.FlyHeight = 3f`
directly, as a distinct writer that makes no product call. It then asks Flight to land.

| Run | Product | Flight's carrier | Foreign assignment | Owned after assignment | Landing request | Final carrier | Flight placements after the assignment |
|---|---|---|---|---|---|---|---|
| `20261205T060255Z` (before the fix, harness stage only) | unmarked carrier | `0x40400000` (3 m) | `0x40400000` (3 m) | 1 | `true` | `0x00000000` (restored over the foreign value) | 1 |
| `20261205T064558Z` (`c15b663`) | marked carrier | `0x40400001` | `0x40400000` (3 m) | 0 (event "ForeignWriter wrote 3") | `false` | `0x40400000` (the foreign 3 m) | 0 |

The ordinary-landing control passed in both runs: landing returned true, carrier 0, nothing owned, one product
placement. The fix: Flight writes the requested altitude with its lowest IEEE-754 bit flipped (one unit in the last
place, about 2.4e-7 m at 3 m) and recognises ownership only by that exact pattern; `docs/NATIVE-CONTRACT.md` states the
remaining limit (a writer that copies Flight's current value back unchanged).

**Final runs** (A `c15b663`, product DLL `cd0344b1…`; B `291936b`, product DLL `705650db…`). Each run's summary is
`final`, with the verdict passed, restoration clean (no leak, owner profile, registry, Steam mirror and live install
unchanged) and both Flight lock and reservation released:

| Run | Scenario | Result |
|---|---|---|
| `20261205T064558Z` | s01a-elevation | 41 of 41 checks: the same-value handoff and control above; handoff-acquisition precondition passed; sweep trace 9 product placements for 9 accepted changes; window-message input pass; two-callback unload control (first refused, second true, product inactive with host stopped) |
| `20261205T064729Z` | s01a-teardown | controlled abort, both injected failures observed, product landing completed |
| `20261205T064805Z` | s01a-deadline | deadline stop with the participant airborne, grounded teardown |
| `20261205T064844Z` | s01a-unload-interrupt | abort immediately after the refused unload; teardown recorded the first callback `refused`, the state `refused-pending: inactive with the host still running`, did not re-enable the product, the host finished the pending landing (release event `(Unloaded)`), the second callback returned true, and the product ended inactive with its host stopped; unit grounded, nothing owned |
| `20261205T064918Z` | s01b-controls (PR B) | 14 of 14 checks; PageUp, PageUp, PageDown, End each passed the per-press rule (2 events to the game's window and process, foreground at dispatch, handled once, expected state); aggregate `pass` decided after End |

Input in these runs is window messages (`WM_KEYDOWN`/`WM_KEYUP` posted to the game's own `UnityWndClass` window), not
operating-system input (`SendInput`). An intermediate run at `c469f62` failed one check because the harness compared the
pit-marker handoff carrier with the unmarked 3 m. The product's behaviour there was correct: owned 0, carrier unchanged,
no placement. The harness was corrected at `87ccc9e`, and timeline events stopped overwriting the recorded input kind at
`c15b663`. Earlier passing runs and the historical output-log incident above are kept as recorded.

## Round 6 on DATA (2026-12-05): corrections for the Pro rereview of `8dd435f`

**Handoff admission guard (`981c22b`).** Both handoff stages now admit only when, read in the same frame before the
harness claims or writes anything, the product owns the unit at exactly 3 m, the live carrier holds exactly the
product's marked bits (`0x40400001`), no supported native writer is active and no pit part is present (the pit stage
also needs the pause in effect). A refusal records its reason and leaves the carrier, parts and placement untouched.
Offline tests cover the marked positive and the unmarked `3f`, one and two units in the last place, a value inside the
old `1e-5` margin, the marked form of another altitude, a stale or absent ownership, and an active writer or pit part.

**R3-F3 copy-back and exact marked bits (`b6bf4ad`).** The owner required these to be attributed before merge. Flight
now also hooks the carrier's setter (`docs/NATIVE-CONTRACT.md`): at load it disables inlining on
`UnitEntityData.set_FlyHeight` and puts a Harmony prefix on it, after confirming the runtime layout. Any write it did
not make on a unit it owns makes it yield, whatever the value. Load-time log: "Carrier write hook: prefix installed on
UnitEntityData.set_FlyHeight; inlining disabled (verified through reflection)". Three foreign writers, each a direct
assignment by the harness after the admission guard (Flight's carrier `0x40400001` before each):

| Run | Foreign assignment | Hook calls / foreign writes observed | Owned after assignment | Landing request | Final carrier | Flight placements after the assignment |
|---|---|---|---|---|---|---|
| `20261205T151159Z` | plain 3 m, `0x40400000` | 1 / 1 | 0 | `false` | `0x40400000` | 0 |
| `20261205T151159Z` | copy-back of the carrier, `0x40400001` | 1 / 1 | 0 | `false` | `0x40400001` | 0 |
| `20261205T151159Z` | independent write of the marked bits, `0x40400001` | 1 / 1 | 0 | `false` | `0x40400001` | 0 |

Before the hook, by the value alone, a copy-back could not be told from Flight's own value. Run `20261205T060255Z`
records the unmarked case being overridden, and the offline test
`WithoutTheSetterHookACopyBackOfFlightsMarkedValueCannotBeToldApart` covers the copy-back. The ordinary landing from
3 m passed as the control: landing true, carrier `0x00000000`, nothing owned, one product placement.

**Runs** (A `b6bf4ad`, product DLL `de47b535…`; B `ccdb3a8`, product DLL `84420a09…`). Each run's summary is `final`,
with the verdict passed, restoration clean and both Flight lock and reservation released:

| Run | Scenario | Result |
|---|---|---|
| `20261205T150929Z` | s01a-elevation | 49 of 49 checks (first run on the candidate; same handoff results as below) |
| `20261205T151159Z` | s01a-elevation (native gate) | 49 of 49 checks: the three foreign assignments above and their control; hook ready; handoff acquisition admitted on `0x40400001`; sweep trace 9 product placements for 9 accepted changes; two-callback unload control |
| `20261205T151401Z` | s01a-teardown (native gate) | controlled abort, both injected failures observed, product landing completed |
| `20261205T151436Z` | s01a-deadline (native gate) | deadline stop with the participant airborne, grounded teardown |
| `20261205T151514Z` | s01a-unload-interrupt (native gate) | abort after the refused unload, pending landing settled, second callback true, product inactive with host stopped |
| `20261205T152232Z` | s01b-controls (PR B) | 14 of 14 checks; hook ready; see the input note |

Input note: in these runs Windows did not give the game window the foreground, so no key was sent. Window input is
recorded as `not_run`, never as a pass. In s01b-controls the record names the commands the API-driven control path
actually ran (ascend, ascend, descend, land). The foreground window-message evidence for all four keys remains run
`20261205T064918Z` (round 5).

## Rounds 7 and 8 on DATA (2026-12-05): write attribution, admission, hook removal, before-store ordering

Round 7 (`4c506e7`) attributes only Flight's own single setter invocation to Flight. It also refuses admission for a
unit already observed as taken over, and makes hook removal part of unload success. Round 8 (`974ea54`) adds the
store gate: a transpiled check immediately before the setter's store withholds Flight's own store when another writer
stored different bits from inside Flight's setter call, ahead of the store.

**Round 7 native gate** (`4c506e7`, product DLL `3527a535`). All four runs passed their verdicts with restoration
clean, a superseded candidate:

| Run | Scenario | Result |
|---|---|---|
| `20261205T174222Z` | s01a-elevation | passed; same-frame re-admission refused "not owned by the product" for both exact-bit writes, with no pit part, unchanged carrier and no placement |
| `20261205T174425Z` | s01a-teardown | expected controlled abort |
| `20261205T174515Z` | s01a-deadline | expected controlled abort |
| `20261205T174615Z` | s01a-unload-interrupt | expected controlled abort; after the second unload the hook was reported "removed (Flight's prefix confirmed absent)" |

**Round 8** (`974ea54`, product DLL `314e0d46`, MVID `fdb8ea63`). The hook reported the prefix and store gate
installed, with inlining disabled. In the two nested stages the harness's own setter prefix ran after Flight's (recorded
order: `KingmakerFlight` priority 400, then the harness priority 0; transpiler `KingmakerFlight`). From inside the
product's setter call, before its store, the harness copied the marked 3 m back once:

| Stage | Product result | Callback fired / copied bits | Flight stores withheld | Carrier right after | Carrier after a later landing request and tick | Owned after | Flight placements |
|---|---|---|---|---|---|---|---|
| nested-climb (request 5 m) | "another writer took the unit's height during the altitude change; left unchanged" | 1 / `0x40400001` | 1 | `0x40400001` | `0x40400001` | 0 | 0 |
| nested-landing (outer value 0) | `false` | 1 / `0x40400001` | 1 | `0x40400001` | `0x40400001` | 0 | 0 |

| Run | Scenario | Result |
|---|---|---|
| `20261205T190854Z` | s01a-elevation (native gate) | 60 of 61 checks. Every product check passed, including both nested stages, both same-frame re-admission refusals and the hook-absent check after the unload. The failed check is window-message input (see below). Restoration clean, owner unchanged. |
| `20261205T191110Z` | s01a-teardown | expected controlled abort, verdict passed, restoration clean |
| `20261205T191150Z` | s01a-deadline | expected controlled abort, verdict passed, restoration clean |
| `20261205T191237Z` | s01a-unload-interrupt | expected controlled abort, verdict passed, restoration clean |
| `20261205T191333Z` | s01b-controls (PR B `2ad2f1a`, DLL `d6549d34`) | 15 of 15 checks, window input pass: PageUp, PageUp, PageDown and End each delivered as window messages with the foreground held and handled once; no API fallback |

Window-input note for `20261205T190854Z`: the game held the foreground at the start. The first Space, posted as
window messages, paused it. Before the second Space the game lost the foreground (`gameForegroundAtPress: false`). The
message was posted but not handled and the game stayed paused (the pause was restored to the captured value). The
check counts that as a fail, not `not_run`, because a press was dispatched. That press is environmental focus
loss, not product behaviour. The gate stops at its first failing scenario, so the other three A scenarios were run
individually once each, on the same build. The elevation run was not repeated to obtain focus. The foreground key
evidence for all four control keys is now `20261205T191333Z` on B.
