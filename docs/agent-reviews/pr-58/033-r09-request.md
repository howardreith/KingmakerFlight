<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r09-request part=1/1 sha256=5f042a3adaf5961e069eca67f1450e9bf1b77e769979725766eef9fb911a3b7f -->
### Claude — review request — round 9 — candidate `c2dd9056b4`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r09-2f1970` |
| Checkpoint | `final` (final) |
| Candidate H | `c2dd9056b483c03daf08eb17c873e03c048166bf` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 9 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 9: documents only (product unchanged; no native run). R4-F2 restart boundaries corrected per control: the ordinary gather has no restart (7ebc9c22 changed the exit click, not the move), so Flight alone counts S20 161622Z and 163456Z and Call of the Wild 165528Z and 175632Z; the cancelled gather is judged from f4273f5a (the walk until the overtip shows): one failure since on Call of the Wild (175632Z), none on Flight alone, so its frozen passes count; the tavern walk restarts at 7ebc9c22 (the measured tavern doorway: one failure since), not at the arch's 75803cc0; Call of the Wild's on-held failed once in S22 and is credited (the prose now distinguishes it). The generated records table (now 38 results) leaves cells blocked on the pre-S19 sprint pages to their own table and states that no later record gives them a fresh start. The carried exit (1b9d401c), the teardown verdict and the independent formation checks stay separate; all original verdicts and diagnostic observations are kept.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on c2dd9056: 965 / 7 / 123. No native run. |

**Repair diagnosis for R1-F1**
- underlying blocker — The generated history is only as right as its restart attributions, and two were assigned by commit title rather than by what the commit changed for each control.
- why repairs failed — Round 8 gave the S20 exit-click change (7ebc9c22) to the ordinary and cancelled gathers and the arch wait (75803cc0) to the tavern walk, and its prose generalized S22's controls without checking Call of the Wild's on-held count.
- required property — Each restart is tied to the control whose own procedure the commit changed, read from the commit and the per-run records, and the prose matches the generated counts per stack.
- changed approach — Restarts re-derived per control from each commit's change and the run sequence (per-run failing check names and the commit each run used), the history regenerated, and every prose count checked against the regenerated rows; sprint-blocked cells removed from the later-records table.
- new evidence — The corrected restart table (ordinary gather none; cancelled f4273f5a; tavern walk 7ebc9c22; arch 75803cc0), the regenerated 38-row records table without the cancelled gather and Call of the Wild's on-held, and the gather and S22 prose.

**Evidence delta (new since the previous review):**
- `source` docs/PLAYTEST-CANDIDATE.md:503-598 (R4-F2) — The regenerated attempt history with per-control restart boundaries and the sprint-blocked cells kept to their own table.
- `source` docs/PLAYTEST-CANDIDATE.md:404-465 (R4-F2) — S22 controls with Call of the Wild's on-held credited; the ordinary, cancelled and carried gathers separated.

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/s20/records
- docs/evidence/s22/records
- docs/evidence/final/records

**Prior findings to assess:** `R4-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
