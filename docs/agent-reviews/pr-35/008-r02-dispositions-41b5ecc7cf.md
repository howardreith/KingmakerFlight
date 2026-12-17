<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s12-unload-20261217145209-e850 key=r02-dispositions-41b5ecc7cf part=1/1 sha256=41b5ecc7cf0bd4dfe19ce279f60663f402475adb09c0c9491df9fe4fc3c531ed -->
### Claude — finding dispositions — round 2

Candidate after corrections: `208eab07fe555d0f4ac23e7e929ce7fa56e63f8e`

- **R2-F1** — `fixed` — commits: `b92b32a669`, `208eab07fe`
  src/KingmakerFlight/Core/WriteOperations.cs Consume (hold cleared in finally) and PendingNotice; src/KingmakerFlight/Native/FlightPersistence.cs Seal posts inside the callback, ReportRejection; src/KingmakerFlight/Main.cs OnUnload reports before teardown; tests/KingmakerFlight.Tests/FlightSnapshotTests.cs TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce; mutation log; focused two-stack native requalification on b92b32a in docs/evidence/s12/CANDIDATE-4.md/json.
- **R2-F2** — `fixed` — commits: `208eab07fe`
  docs/evidence/s12/CANDIDATE-4.md 'Handoff artifacts': private package SHA-256 9c17189d39b691529c31e0ca8c49464bfdf25c5e2440d8597a0442e7a0e354a3 with member inventory matching the gated DLL and manifest, and the #34 description readback (updatedAt 2026-12-17T21:56:35Z, head dd21600, body SHA-256 913f6b8f..., opening lines) stating candidate 4 is only in #35.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | 118 s | 623 behavior, 7 build-input and 86 runtime-lab self-tests on 208eab0; same DLL (ab913ebb) and harness (c47f63cb) as the native-tested b92b32a. |
| Mutation: WriteOperations.Consume clearing the hold before the callback | no | pass | 2 min | TheSealItselfHoldsOffUnloadAndItsRefusalIsReportedOnce failed as expected ('publishing seal: unload refused while it runs'); source restored. |
| scripts/runtime/Invoke-NativeGate.ps1 focused set (s12-late-write, 15 s12 save trials, s03-hover-unload), Flight and -WithMods CallOfTheWild, lab driver on the isolated copy | no | pass | about 45 min | b92b32a: 36 attempts, 34 passes, 2 Steam start-up aborts retried once each. Injected commands; the seal-interval unload is offline-only. Every run restored the copy and released lock and reservation. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
