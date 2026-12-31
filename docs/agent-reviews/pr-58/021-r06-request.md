<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r06-request part=1/1 sha256=2c9560aef840e4bff968fd4fd5b6bc383d5299b07151b4dbe0ceb97f03a3d995 -->
### Claude — review request — round 6 — candidate `ac0e53d9f4`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r06-ac882f` |
| Checkpoint | `final` (final) |
| Candidate H | `ac0e53d9f4e97ea9f0847792fd10fac85c160b65` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 6: documents only (product unchanged since e1ee6e88, DLL f582c0f5; no native run). R1-F13: the combat walkthrough's 5 m rows rebuilt from both s19-height-open records: the flail is the flyer's (outgoing click from 5 m: no attack, no travel, standard kept; the game issued no attack command, so nothing was refused); the enemy turns (spear kobold and shortbow hunter) attacked the grounded companion with only the flyer up, and with the whole party up the kobold issued nothing and the hunter shot the airborne companion; opportunity attack at 0.5 m, none at 5 m; the 5.5 m Acid Splash click stays the player's unverified observation. R4-F2: every blocked declaration in the sprint pages (S12-S28) mapped to the FINAL checks; 'Attempts beyond two' now has three parts: cells blocked in a sprint before FINAL (every FINAL run diagnostic: the real-time lockout, the Flight-alone motion writer, the indoor arch, the pad passage, the lifecycle knock-out cells, the climb controller, the walk-owner reversals, the pad moving Land, the real-time disable cancellation, the Flight-alone arch setup), cells exhausted within FINAL (incl. Call of the Wild's walker spent comparison, whose 182501Z pass is diagnostic), and fresh allowances with their setup changes (gather exit, passage-turn sill, pad moving refusal, S18 stop one). The coverage table's double dagger now follows the affected cell, so the price checks and the Call of the Wild motion writer keep their credit; the unchanged-outcome sentence is replaced by the two outcome changes, both diagnostic.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on ac0e53d9: 965 / 7 / 123. No native run; corrections use existing records and sprint pages. |

**Repair diagnosis for R1-F1**
- underlying blocker — Attempt eligibility depends on history outside FINAL: the sprint pages' blocked declarations and later setup changes. The FINAL accounting read only FINAL's own ledger, so cells blocked in S17, S18 or S20 looked fresh, and a few walkthrough lines still paraphrased a scenario rather than its records.
- why repairs failed — Round 5's attempts table was generated from FINAL batches alone: it counted the lockout's final-r4 run as a second attempt though S17 had blocked the cell, left the Flight-alone motion writer credited, missed Call of the Wild's walker comparison, and treated final-1/k2/r2 runs of sprint-blocked cells as attempts. The 5 m walkthrough row was corrected for the spell but named the weapon's owner from the check text, not the record.
- required property — Each cell result in the handoff is classed against the full attempt history (sprint blocks, recorded setup changes, FINAL attempts) and each walkthrough expectation names actors and outcomes as the record holds them.
- changed approach — Cross-sprint survey: every 'blocked', 'exhausted', 'not credited' and 'both attempts' declaration in docs/evidence S12-S28 mapped to FINAL check prefixes and per-run check results in the records, with each later commit to the cell's harness code inspected for a case-specific setup change; markers placed per cell; the walkthrough rows rebuilt field by field from the height records (weapon, issued commands, enemy turn commands and attack rolls).
- new evidence — The three-part 'Attempts beyond two' section (sprint blocks with their run IDs, FINAL exhaustion, fresh allowances with commits), the per-cell double daggers in the coverage table, and the s19-height-open fields issuedStandard null, weapon StandardFlail, enemy commands UnitAttack->Baron and the party-high hunter hit.

**Evidence delta (new since the previous review):**
- `source` docs/PLAYTEST-CANDIDATE.md:159-160 (R1-F13) — The 5 m rows from the height records: the flyer's flail, no attack command issued, the enemies' recorded turns, the 5.5 m spell click left to the player.
- `source` docs/PLAYTEST-CANDIDATE.md:477-526 (R4-F2) — Attempts reconciled with the sprint blocks and FINAL: diagnostic results, counted failures and fresh allowances with their setup changes.
- `source` docs/PLAYTEST-CANDIDATE.md:191-259 (R4-F2) — The coverage table's per-cell diagnostic markers and the legend.

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/evidence/s18/README.md
- docs/evidence/s20/README.md
- docs/evidence/final/records

**Prior findings to assess:** `R1-F13`, `R4-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
