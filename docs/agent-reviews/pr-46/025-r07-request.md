<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r07-request part=1/1 sha256=126021d3f07a7bac8d18ba861d6a770b38b7031fcd95de2b1ca3f5a6910a9b4d -->
### Claude — review request — round 7 — candidate `b1f6246637`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r07-20f6ea` |
| Checkpoint | `final` (final) |
| Candidate H | `b1f624663775c2784d7ebd808a2f2d0cc32b22eb` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 7 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 7 on b1f6246 (draft PR #46 from main 33091ee). Product unchanged since round 5: source 77b3fddc, DLL 09bf0971 (the round-4 candidate; its private ZIP stands). Harness, verifier, fixtures and the evidence page only (5397137a, c88c24bb, 45648a24, b1f6246). Five runs (s18-r6a 4, s18-r6b 1), all restored with the owner profile unchanged. R6-F1: the dispatch checks run only where the probe runs, so s15-formation-open keeps its own conditions. Formation (20261228T050543Z / 050930Z): side cells pass on both stacks with every member's dispatches reconciled through the whole cell (one outbound move to its outbound slot, none while paused, one after the resume to its slot; misses <= 0.001 m), every dispatch row kept, clover gone; every one-member control passes with its full rows. Pad (045803Z FA, 051916Z CotW attempt 2): every moving-stick clause passes, every frame of each trial and of the cancel shows no combat, no turn and no settlement (76-131 frames), the cancel record required; stops at the paused trial (setup); CotW attempt 1 (050142Z) landed its timing observation at 0.3029 s (window unchanged; the observation now starts from 0.22 s). Register rows list the checks left unevaluated behind each failure.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-6 negatives) on b1f624663775c2784d7ebd808a2f2d0cc32b22eb. |
| targeted native blocks s18-r6a (c88c24bb) and s18-r6b (45648a24) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 25 min | 5 runs on DLL 09bf0971: pad FA, CotW x2, formation FA and CotW. Recorded as fail because of the paused pad trial (setup), the formation cutscene cells and FormationTake's own verifier, and CotW pad attempt 1's timing observation at 0.3029 s (docs/evidence/s18/README.md). Owner profile unchanged and restoration clean on every run. |

**Repair diagnosis for R1-F8**
- underlying blocker — The remaining movement-continuity checks recorded only parts of what they judged: dispatches before the resume, the original rows of the one-member controls, and the charge outside two sampled moments.
- why repairs failed — Round 6 judged the right facts but kept partial records (rows after the resume only; summaries for the original dispatches; tick rows capped at 40, cancel optional), so a dispatch before the boundary, a lost original row or a debit outside the retained ticks could not be shown absent.
- required property — Every judged quantity is observed for its whole span and kept: each member's dispatches from the cell's first click to its end, split at the pause and the resume; every row of each one-member trial; the charge on every frame of every controller trial and the cancel.
- changed approach — The probe rows are now kept whole per cell and judged per phase (outbound, paused, resumed), and a per-frame ChargeSampler replaces reliance on retained ticks for spend; the cancel record became mandatory; the shared check is guarded by where its instrument runs.
- new evidence — s18-r6a formation records: per member 1/0/1 dispatches with full rows; pad records: 76-131 frames per trial and cancel with no combat, no turn, no settlement; Test-RuntimeLab negatives for every charge reading and the missing cancel.

**Repair diagnosis for R1-F12**
- underlying blocker — The register's newest rows were written without walking the verifier past the recorded failure.
- why repairs failed — Each round's new rows named the first failure and some downstream checks, but not those in the same block after it (the cancel's tick checks) or inside the take verifier after its early throw.
- required property — Every recorded failure lists every check after it in the verifier's own order up to the end of the verdict, separately from any replay.
- changed approach — The cancel block and Assert-FormationTake were read line by line from the failing throw to the end of each verdict, and the resulting lists added to every row that names those failures, including earlier rounds' formation rows.
- new evidence — docs/evidence/s18/README.md at b1f6246: the round-5 pad row, every 'stationary member' row (rounds 3-6) and the round-6 CotW attempt-1 row.

**Evidence delta (new since the previous review):**
- `source` tools/RuntimeHarness/FormationScenario.cs:215-243 (R6-F1, R1-F8) — Dispatch reconciliation per phase, guarded by diagnose, rows kept.
- `source` tools/RuntimeHarness/ChargeSampler.cs:1-58 (R1-F6) — Every frame of a trial observed for combat, turn and settlements.
- `source` scripts/runtime/FlightLab.Common.ps1:4346-4351 (R1-F6) — The whole-trial charge required to be zero.
- `source` scripts/runtime/FlightLab.Common.ps1:4390-4396 (R1-F6) — The cancel record required, with its charge.
- `source` tests/runtime/Test-RuntimeLab.ps1:3315-3317 (R1-F6) — Rejecting fixtures for each charge reading and the missing cancel.
- `source` docs/evidence/s18/README.md:75-100 (R1-F12) — The round-6 register with the checks left unevaluated.

**Evidence delta (cited before (not new)):**
- `source` tools/RuntimeHarness/FormationScenario.cs:330-336 (R1-F8) — The stop-one control keeps every dispatch row.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F12`, `R1-F6`, `R1-F8`, `R6-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
