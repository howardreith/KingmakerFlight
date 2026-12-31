<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r08-request part=1/1 sha256=37bb32e068e4e11f66d515895ef2dd003b5689592836d1ae6da893654b9e47e7 -->
### Claude — review request — round 8 — candidate `ee92bbf75b`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r08-dabfca` |
| Checkpoint | `final` (final) |
| Candidate H | `ee92bbf75b3077b113d78c50338a4b23bfe8ec28` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 8 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 8: documents only (product unchanged since e1ee6e88, DLL f582c0f5; no native run). R4-F2: the attempt history is now generated, not hand-picked: for every cell result in the frozen blocks (final-r4/r4b/r4c, r3b, k3e), every earlier record since S19 (sprint and FINAL) of the same scenario, stack and cell is scanned in time order, a not-shown result and an independent-verifier rejection count as failures, and a count restarts only for runs whose commit includes a cited setup change (git ancestry of each record's commit). The 62 results beyond their attempts are listed with their two counted failures, passes included: S22's off, off-held, on, on-held and off-side controls, the ordinary and cancelled gathers (the carried exit stays credited after 1b9d401c), the spent cells, Take, the indoor arch. The pre-S19 sprint-page blocks follow (lockout, Flight-alone motion writer, pad moving Land, disable cancellation, S18 cells, lifecycle, pad passage, the chandelier) with the Call of the Wild touchdown and its two verifier wordings (uncertain whether one check; diagnostic either way). The coverage table's double daggers come from the same list; the boundary-stop prose excepts Call of the Wild's final-1 counted failure; the replace-one prose names its first and fourth S22 runs; the README's final-3 row is no longer a second attempt.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on ee92bbf7: 965 / 7 / 123. No native run; existing records only. |

**Repair diagnosis for R1-F1**
- underlying blocker — Hand-assembled accounting kept missing cells: each round fixed the cells a reviewer named, while passing controls and verifier-only rejections with the same history stayed unclassified.
- why repairs failed — Round 7 reconstructed only the cells that had failed on the frozen product or that had been named, so passing controls (S22's ordinary and off-side formation, the ordinary gather) and the touchdown verifier history were never scanned.
- required property — Every cell result on the frozen product, pass or fail, harness check or verifier rejection, is classified against all earlier records of the same cell and stack, with restarts limited to cited setup changes present in each run's commit.
- changed approach — A generator over all sanitized records (S19-S28 and FINAL) that classifies every frozen cell result mechanically, using git ancestry of each record's commit for the restart rule; the coverage markers and the attempts table are both produced from its output, and the pre-S19 page blocks are listed separately.
- new evidence — The generated 62-row table in 'Attempts beyond two' (passing controls such as S22 formation off/off-held/on/on-held/off-side and the ordinary/cancelled gathers with their counted S20/S22 runs), the restart-changes table, the touchdown history with both wordings, and the regenerated coverage markers.

**Evidence delta (new since the previous review):**
- `source` docs/PLAYTEST-CANDIDATE.md:500-616 (R4-F2) — The generated per-cell attempt history (62 results), the pre-S19 blocks, the counted cells and the restart changes.
- `source` docs/PLAYTEST-CANDIDATE.md:381-499 (R4-F2) — Retained-failures prose: boundary stop exception, replace-one sequence, S22 controls, gather ordinary/cancelled vs carried, touchdown.
- `source` docs/evidence/final/README.md:139 (R4-F2) — The final-3 row qualified as a run beyond the S22 cells' attempts.

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/s19/records
- docs/evidence/s20/records
- docs/evidence/s21/records
- docs/evidence/s22/records
- docs/evidence/final/records
- docs/evidence/s16/README.md
- docs/evidence/s17/README.md

**Prior findings to assess:** `R4-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
