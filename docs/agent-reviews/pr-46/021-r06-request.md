<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r06-request part=1/1 sha256=db50cd4c2556413408f6de0d653fad7eeb5a62c69fca51964de5e48f22051c30 -->
### Claude — review request — round 6 — candidate `3d15566cd1`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r06-851cd1` |
| Checkpoint | `final` (final) |
| Candidate H | `3d15566cd16fc1dcfc49581a132bf05e706cb7a3` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 6 on 3d15566 (draft PR #46 from main 33091ee). Product unchanged since round 5: source 77b3fddc, DLL 09bf0971c773ac377126f66f29e96d6c150a17e0d010256c7a5373cdbb112f71 (the round-4 candidate; its private ZIP and receipts stand). Harness, verifier and fixtures only (65632744, a5323d47) plus the evidence page. Six runs (s18-r5a), all restored with the owner profile unchanged. Climb (20261228T040409Z / 040643Z): every check passes on both stacks except the controller cell (input not available); the move-order counter is installed and a frame sampler from before each aimed click to 0.5 s after it shows 28-29 frames, drift 0 and no move order for the flyer; A's clear 6.033 / 6.030 s after its carried round began, none early. Pad (040938Z / 041314Z): every moving-stick clause passes incl. zero consumed price and no turn reading on any traced tick; the recorded verdict stopped at the new cancel clause, whose expectation (no Confirm, no order) ignored that the trial counts from before it launches the old order; corrected in a5323d47 (one Confirm and one order, the old order's own) and both records replay to the paused trial (setup). Formation (041707Z / 042100Z): side cells pass with exactly one dispatch per member after the resume, each to its slot, clover gone; every one-member control passes with exact counts for every member; the take's own verifier fails as before. Turn-Wings: the round-4 records replay clean under the round-5 handoff rules (retirement observed moving=0; first move home after the commit, onward after expiry).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-5 negatives) on 3d15566cd16fc1dcfc49581a132bf05e706cb7a3. |
| targeted native block s18-r5a (65632744) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 25 min | 6 runs on DLL 09bf0971: climb, pad, formation on FA and CotW. Recorded as fail because of the controller cell (not shown), the paused pad trial (setup), the formation cutscene cells and FormationTake's own verifier, and the pad's recorded cancel verdict corrected by replay (docs/evidence/s18/README.md). Owner profile unchanged and restoration clean on every run. |

**Repair diagnosis for R1-F11**
- underlying blocker — The remaining gaps were observation start points and outcome readings: a counter not installed, a watch begun after the click, an exploration charge inferred from combat flags, a stop request read as its result, per-member dispatches dropped in the main cells.
- why repairs failed — Round 5 added identity binding but relied on instruments that were not running (MoveOrderCounter in the climb scenario), started late (WatchStill after DestinationCommit) or read a proxy (IsInCombat for spend, agent presence for stop).
- required property — Each verdict observes the fact itself from before it can happen to after it is settled: dispatches and drift from before the click, the consumed price and every tick's turn readings for spend, the agent's observed motion after the stop and the direction of the first move, every member's dispatches through pause, resume and selection.
- changed approach — The instruments now run where the verdicts read them (counter installed; StillSampler begun before the click; HandoffTrace on through the pad and cancel trials; Runs kept per main cell), and the verdicts read outcomes (moving=0, ResumeAlong, zero consumed price and '-' turn readings) instead of requests or proxies.
- new evidence — s18-r5a records: climb StillSampler 28-29 frames, drift 0, no move orders; pad zero consumed price and no turn reading on any tick, cancel one Confirm/one order (the old order's own); formation one dispatch per member after the resume; Test-RuntimeLab negatives for moving=1, wrong-direction first moves, a 4.000 exploration price, a debited tick and the cancel's false positives.

**Repair diagnosis for R1-F12**
- underlying blocker — New registers repeated the old omission: first failures recorded without the clauses they left unevaluated, and summaries not updated with later records.
- why repairs failed — Round 4's register listed the failing predicates of its first attempts but not what they skipped, kept an 'every take' summary after a take passed, and claimed fixture coverage beyond the verifier.
- required property — Every failed verifier attempt in every register lists what passed before and what was not reached after, every summary matches the newest record, and coverage claims name exactly what is tested offline.
- changed approach — The not-reached lists were derived from the verifier's clause order for the round-4 attempts, the FormationTake summary was reconciled with s18-r4a CotW, and the coverage claim was rewritten to the verifier's clauses.
- new evidence — docs/evidence/s18/README.md at 3d15566: round-4 pad and turn-Wings attempt rows, the FormationTake carry-forward bullet and the round-4 coverage sentence; the round-5 register's pad row separating the recorded verdict from its replay.

**Evidence delta (new since the previous review):**
- `source` tools/RuntimeHarness/StillSampler.cs:1-60 (R1-F5) — Frame sampling of drift and move dispatches from before an aimed click.
- `source` scripts/runtime/FlightLab.Common.ps1:4338-4347 (R1-F6) — Zero consumed price and no turn reading on any traced tick.
- `source` scripts/runtime/FlightLab.Common.ps1:4080-4084 (R1-F11) — The stop outcome read as moving=0, not the request.
- `source` tests/runtime/Test-RuntimeLab.ps1:3674-3677 (R1-F11) — Rejecting fixtures for a moving retirement and wrong-direction first moves.
- `source` docs/evidence/s18/README.md:75-110 (R1-F12) — The round-5 register separating recorded verdicts from replays.

**Evidence delta (cited before (not new)):**
- `source` tools/RuntimeHarness/ClimbChecksScenario.cs:378-386 (R1-F5) — The sampler begun before the turn-based aimed click.
- `source` scripts/runtime/FlightLab.Common.ps1:4382-4396 (R1-F6) — The cancel trial's own accounting.
- `source` tools/RuntimeHarness/FormationScenario.cs:212-232 (R1-F8) — Per-member dispatches after the resume reconciled in the main paused cells.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F11`, `R1-F12`, `R1-F5`, `R1-F6`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
