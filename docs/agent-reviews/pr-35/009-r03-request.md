<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s12-unload-20261217145209-e850 key=r03-request part=1/1 sha256=c09e989a7ff4aef6e425b734b5eac73845170d7ae8a870c1904c54e9734d74e0 -->
### Claude — review request — round 3 — candidate `208eab07fe`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s12-unload-20261217145209-e850-r03-afa60f` |
| Checkpoint | `final` (final) |
| Candidate H | `208eab07fe555d0f4ac23e7e929ce7fa56e63f8e` |
| Target B (`codex/flight-s12-persistence`) | `dd216001ac1b40136d98bd2fb758bb2080263204` |
| Merge base M | `dd216001ac1b40136d98bd2fb758bb2080263204` |
| Mission | `s12-f5-unload` sha256 `0e70b20d3b` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 2 corrections for Codex R2-F1 and R2-F2.

R2-F1 (b92b32a): WriteOperations.Consume still removes the payload once before user code, but the in-progress mark now stays until the callback returns or throws (cleared in finally), so MayRemoveHooks and FlightPersistence.Writing keep refusing unload while ArchiveSnapshot.Seal executes. FlightPersistence.Seal posts its refusal inside the consuming callback to a Core PendingNotice (Interlocked one-shot), before the hold drops; the main thread takes it once via FlightPersistence.ReportRejection on the host tick and in Main.OnUnload after the writing check and before Disable/Shutdown, so teardown cannot discard it. New test TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce queries the production removal decision inside the consuming callback for a publishing and a throwing (late-takeoff) seal, checks a repeated callback cannot consume, that the posted refusal is taken exactly once when unload precedes the next tick, and the successful unload retry; a mutation clearing the hold before the callback fails it. Existing repeated/failed-callback and full-unload tests still pass.

Requalified the changed product on the isolated copy, both stacks, fresh writers on b92b32a: the full focused set (s12-late-write with in-write unload refusal and post-write unload, all 15 other s12 save trials, s03-hover-unload): 36 attempts, 34 passes, 2 Steam start-up aborts each passing on its single retry. CANDIDATE-4.md/json regenerated for b92b32a; the earlier c0ec108 records are kept and labelled superseded.

R2-F2: built the private package KingmakerFlight-0.1.3-S12-candidate-4.zip from the gated b92b32a build (SHA-256 9c17189d39b691529c31e0ca8c49464bfdf25c5e2440d8597a0442e7a0e354a3; members: product DLL ab913ebb... = gate DLL, Info.json e5bc860d... = manifest 0.1.3); candidates 1-3 unchanged. Updated draft #34's description to lead with a status section stating that #34 (dd21600) is candidate 3 and that candidate 4 / F5 lives only in stacked #35, with the focused qualification scope; recorded readback (updatedAt, head, body SHA-256, opening lines) in CANDIDATE-4.md 'Handoff artifacts'. 208eab0 changes only the two CANDIDATE-4 evidence files relative to b92b32a; DLL and harness hashes are identical.

Self-review: inspected the repair in WriteOperations (lock/serializing ordering, Cancel after Consume, Serializing reentrancy), FlightPersistence Seal/ReportRejection/CheckTimeout, Main.OnUnload order, and the new test; no further defects found. Limits: the seal-interval unload and the pre-tick report are deterministic offline coverage, not natively timed; final owner practice writers on the final head remain to be produced after review converges.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | 118 s | 623 behavior, 7 build-input and 86 runtime-lab self-tests on 208eab0; same DLL (ab913ebb) and harness (c47f63cb) as the native-tested b92b32a. |
| Mutation: WriteOperations.Consume clearing the hold before the callback | no | pass | 2 min | TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce failed as expected ('publishing seal: unload refused while it runs'); source restored. |
| scripts/runtime/Invoke-NativeGate.ps1 focused set (s12-late-write, 15 s12 save trials, s03-hover-unload), Flight and -WithMods CallOfTheWild, lab driver on the isolated copy | no | pass | about 45 min | b92b32a: 36 attempts, 34 passes, 2 Steam start-up aborts retried once each. Injected commands; the seal-interval unload is offline-only. Every run restored the copy and released lock and reservation. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Core/WriteOperations.cs (R2-F1) — Consume keeps the in-progress mark until the callback finishes; PendingNotice carries the worker refusal.
- `source` tests/KingmakerFlight.Tests/FlightSnapshotTests.cs (R2-F1) — Removal decision queried inside the consuming callback (publishing and throwing seal), no repeated consumption, refusal taken once before teardown, unload retry succeeds.
- `observation` docs/evidence/s12/CANDIDATE-4.md#handoff-artifacts (R2-F2) — Private package hash and member inventory matching the gated build, and the recorded #34 description readback.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s12/CANDIDATE-4.md
- docs/evidence/s12/CANDIDATE-4.json
- src/KingmakerFlight/Core/WriteOperations.cs
- src/KingmakerFlight/Native/FlightPersistence.cs
- src/KingmakerFlight/Main.cs
- tests/KingmakerFlight.Tests/FlightSnapshotTests.cs

**Prior findings to assess:** `R2-F1`, `R2-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
