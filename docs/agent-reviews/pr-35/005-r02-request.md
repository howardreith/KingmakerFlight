<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s12-unload-20261217145209-e850 key=r02-request part=1/1 sha256=76fd4b59db060bfc7b4133e3b8c238001b04137456324c6d5eacba6a920ed388 -->
### Claude — review request — round 2 — candidate `1ef9b7fd10`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s12-unload-20261217145209-e850-r02-02e9e8` |
| Checkpoint | `final` (final) |
| Candidate H | `1ef9b7fd10128a696b5f6ff47ac011fc98c58f35` |
| Target B (`codex/flight-s12-persistence`) | `dd216001ac1b40136d98bd2fb758bb2080263204` |
| Merge base M | `dd216001ac1b40136d98bd2fb758bb2080263204` |
| Mission | `s12-f5-unload` sha256 `0e70b20d3b` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Pro's F5 (Sprint 12 candidate 3 review): a save headed with nobody airborne never marked itself in progress, so a full unload during serialization could remove the copy and seal hooks after a late takeoff and nothing rejected the write. Reproduced first at dd21600 with a temporary test mirroring the published removal decision and header order (real controller and operation table): grounded header + late takeoff + full unload removed the hooks before copy and before seal, no seal ran, staged carrier 2.50000024 at Y 3.9; with a flyer at the header removal was refused and the seal rejected. Pro's offline package was not available on this machine.

Fix (c0ec108): Core WriteOperations.Header marks every headed operation in progress before the roster is read (FlightPersistence.Header uses it); removal's decision is Core WriteOperations.MayRemoveHooks(owned) used by FlightPersistence.Remove; Main.OnUnload refuses while any save is being written before releasing flights or tearing down the host (logged), so Flight stays usable until a retry; a grounded job keeps the native reference resolver (no party) and gains no archive member. Seal refusals now log the specific reason and show "Flight couldn't complete this save. Stop, land on clear ground and save again." (no unverified rollback claim). PLAYTEST step 3 adds PageDown twice at North and the 0.5 m check before returning beneath the light. Docs: SAVE-LIFECYCLE, VALIDATION, CANDIDATE-4.md/json; CANDIDATE-3.json gains the late-probe companion's native row exported from the same retained archives (no new measurement), and both reports separate new-slot native refusals from the offline-only same-slot replacement proof.

Tests: FullUnloadWaitsForEveryHeadedWrite drives the production Header and MayRemoveHooks with the real controller and SaveCustody.Seal over both timings (unload before copy; copy already rejected, unload before seal), grounded no-op, flyer at header (refused unload leaves its save intact), ordinary disable, aborted worker, an unrelated operation ending, and the successful unload retry. Mutation: removing the hold in Header fails it.

Native (isolated copy, both stacks, fresh writers on c0ec108): s12-late-write now calls the loader's registered unload callback on the main thread inside the hook right after the header capture and late takeoff: refused with Flight active in both sequences, writes rejected with no new slot, then after the two-flyer save both land and the callback unloads Flight. Focused requalification (not a full matrix): all 16 save trials plus s03-hover-unload passed on both stacks (32 persistence scenarios, 430 checks, 18 transfers); one Steam start-up abort retried. Movement/gamepad regressions were not rerun; candidate 3's results on 2cc8bc5 stand and movement/input code is unchanged.

Self-review: inspected the full dd21600..1ef9b7f diff and callers of WriteOperations (Header/Consume/Cancel/Serializer/Remove/Finished), the load-path header write (finds no job), capture-failure jobs (no party, rejected via Error), and the unload order. No defects found. Limits: unload during later serialization frames is covered deterministically offline, not natively targeted; a save routine that dies between header and worker keeps unload refused until the game releases that saver; final-head owner practice writers will be produced after review converges.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | 117 s | 622 behavior, 7 build-input and 86 runtime-lab self-tests on 1ef9b7f; same product and harness hashes as the native-tested c0ec108 (ae46149a / c47f63cb). |
| Temporary F5 reproduction test at dd21600 (not committed) | no | pass | 2 min | Mirrors the published removal decision and header order with the real controller and WriteOperations; loader, callbacks and saver simulated. Log kept privately. |
| Mutation: WriteOperations.Header without the in-progress mark | no | pass | 2 min | FullUnloadWaitsForEveryHeadedWrite failed at before-copy as expected; source restored. |
| scripts/runtime/Invoke-NativeGate.ps1 s12-late-write, s12 save trials and s03-hover-unload, Flight and -WithMods CallOfTheWild (lab driver, isolated copy) | no | pass | about 40 min | 35 attempts on c0ec108, 34 passes, 1 Steam start-up abort retried. Injected commands; physical input, restart visuals and mouse flashing remain owner checks. Every run restored the copy and released lock and reservation. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s12/CANDIDATE-4.md
- docs/evidence/s12/CANDIDATE-4.json
- tests/KingmakerFlight.Tests/FlightSnapshotTests.cs
- src/KingmakerFlight/Core/WriteOperations.cs
- src/KingmakerFlight/Native/FlightPersistence.cs
- src/KingmakerFlight/Main.cs
- tools/RuntimeHarness/LateFlight.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
