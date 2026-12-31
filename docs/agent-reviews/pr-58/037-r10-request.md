<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r10-request part=1/1 sha256=7098997b40071c561b1ddc91c0effc8ecd88a047c5f3b5a9c0ea524533593e29 -->
### Claude — review request — round 10 — candidate `19aba8b634`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r10-f2ac44` |
| Checkpoint | `final` (final) |
| Candidate H | `19aba8b634e0415b1973b7b47ba53793b30abf00` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 10 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 10: documents only (product unchanged; no native run). R4-F2: the ordinary gather is exhausted before FINAL (movement unchanged since S16; failures FA S16 20261224T085040Z, S17 20261225T191641Z, then 20261226T074614Z and S20; CotW S17 20261225T003030Z, 035904Z, then 20261226T002049Z and S20) and moves to the sprint-page table, its FINAL passes diagnostic. The S22 formation controls off, off-held, on, on-held and off-side restart at the product's arrival correction 7762fdc4 (refined by 06600c7f), made for these moves: since it four passed every run on both stacks and off-side failed once, so their FINAL passes count (on-side, stop one, replace one, Take and the S18 controls assessed separately, still diagnostic). The descent reversals are placed at Vordakai's arch (7ebc9c22's held walk), not the tavern. Conservative exclusions (pad moving Land, disable cancellation, chandelier refusal, Flight alone's boundary stop, the touchdown wordings) are stated apart from exhaustion. Coverage markers and the 27-row generated table regenerated; cancellation and carried-exit dispositions unchanged.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on 19aba8b6: 965 / 7 / 123. No native run. |

**Repair diagnosis for R1-F1**
- underlying blocker — Restart and exhaustion depend on two kinds of history the generator could not see: failures recorded only on the pre-S19 sprint pages, and product corrections made for a specific control.
- why repairs failed — Round 9 started the ordinary gather's count at S20 (the first sprint with records) and listed only harness commits as restarts, so the S22 arrival correction never restarted the formation controls.
- required property — A control's count includes its page-only failures before S19 and restarts at any harness or product change made for that control, with uncertain allowances stated separately from exhaustion.
- changed approach — Page-only histories checked for every control the generator flags or credits (the gather cells against S16/S17 tables), product commits for each flagged control added to the restart map (7762fdc4 for the S22 arrivals), and a separate list of conservative exclusions.
- new evidence — The ordinary-gather row with its S16/S17 run IDs, the S22 restart row with the per-run outcomes since 7762fdc4, the regenerated coverage markers and 27-row table, and the conservative-exclusions paragraph.

**Evidence delta (new since the previous review):**
- `source` docs/PLAYTEST-CANDIDATE.md:504-592 (R4-F2) — The ordinary gather in the sprint-page table, the S22 arrival-correction restart, the conservative exclusions, the regenerated table.
- `source` docs/PLAYTEST-CANDIDATE.md:405-466 (R4-F2) — S22 formation and gather prose aligned with the dispositions; the reversal placed at Vordakai's arch.

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/s16/README.md
- docs/evidence/s17/README.md
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s22/records
- docs/evidence/final/records

**Prior findings to assess:** `R4-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
