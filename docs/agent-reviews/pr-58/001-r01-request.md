<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r01-request part=1/1 sha256=9d696d81356d4e15c55d74fe6b4cfa5888b15f5440eab0c6b52b7a47dad6bb73 -->
### Claude — review request — round 1 — candidate `63d5461558`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r01-d12419` |
| Checkpoint | `final` (final) |
| Candidate H | `63d5461558bc9b0e101c9208049ca2129badd414` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL qualification of the stacked drafts #48-#57 (S19-S28, all parked; none owner-approved). K1: S22 was branched from S21 at 5cc09462 before S21's round-3 correction d5df8460 (a cutscene control lock is an interruption, observers verified), so S22-S28 lacked it; c0950a9e merges origin/claude/flight-s21-recovery (24bbb265) into the S28 tip 2c05d55b cleanly (11 files, no conflict resolution, no other change). Candidate source e63cf9a9 (merge + K3 documents), product DLL b1dd9255 on this host; later commits are harness and documents only and every later run reports the same DLL. K2: battery final-k2 on e63cf9a9, 56 scheduled guarded runs on Flight alone and Call of the Wild 1.14.4c-2.1, plus one no-result relaunch (Steam start-up check, before the harness loaded). Every failure matches a retained or known historic failure (s19-combat unshown cells, s18-climb-checks controller cell, s18-walk-owner blocked reversal, s16-indoor arch turn, s21-interrupt brain-off cells, s22-formation known cells, s16-gather verdict failed only by the world-map teardown observation with every cell passing); none new versus final-1 on the pre-merge tip 94a37907. Passes on both stacks include direct controls, floor guard, real-time play with Wings and Fly, real-time combat, next move, height threat, passage, Glitterdust, falling damage, Fly descent, disable, wing hits, gamepad mode, the cost probe, Mass Fly, Overland Flight, and both save writer-to-reader pairs. K3: CONTROLS.md separates the installed 0.1.6 from the candidate, FLY-SPELL.md corrects the Mass Fly and Overland qualification statements, PLAYTEST-CANDIDATE.md gives the verdict (play in isolation on the disposable fixture only; keep 0.1.6 for the campaign; party bar not met), toggles, saves, recovery, two guarded practice commands with first frames, a ten-minute sheet, coverage and retained failures. New harness: s19-practice-open (owner combat practice on S19's fight, setup + 300 s timer + calm end; no input judged). The first rehearsal (final-k3 on 11a1f890) failed on both stacks and is kept: r01-world-practice waited a fixed 8 frames for a landing that is no longer immediate (last passed S12), and s19-practice-open had no bound takeoff for the source watch. 0091b8bd awaits each setup step (max 3 s) and adds a bound launch and landing before combat control (1.0 m of the first turn's movement, standard action kept), ready conditions unchanged; final-k3b passes all four. Self-review: inspected the full diff against the S28 tip (merge content identical to S21's reviewed head, documents against the batteries, the two harness files and their contract entry); corrected the coverage table's performance row (s17-cost is the cost probe, not route pricing) and the verdict wording; no product code changed beyond the S21 merge. Limits: no owner input or real controller on any cell; the drafts' own open findings remain owner decisions; no release action.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | 296 s | Offline gate on 63d54615: 960 / 7 / 122. |
| battery final-k2 on e63cf9a9: 24 scenarios x Flight alone and -WithMods CallOfTheWild, plus s17-save-fight and s15-mass-pair writer->reader on both stacks | no | fail | about 2 h 45 min | Run verdicts include failures, all retained or known (none new); every run guarded, reservation released, no leak, DLL b1dd9255. Per-feature results in docs/PLAYTEST-CANDIDATE.md, records in docs/evidence/final/records, receipts in docs/evidence/final/RECEIPTS.md. |
| rehearsal final-k3 (11a1f890) and final-k3b (0091b8bd): r01-world-practice and s19-practice-open on both stacks | no | pass | about 8.5 and 7 min per run | k3 failed in setup on all four (kept, causes recorded); k3b passes all four (014248Z, 015109Z, 015948Z, 020632Z). Certifies setup, timers and a calm end; no hands on the controls. |

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/final/RECEIPTS.md
- docs/evidence/final/records/
- docs/CONTROLS.md
- docs/FLY-SPELL.md
- tools/RuntimeHarness/CombatPractice.cs
- tools/RuntimeHarness/Practice.cs
- scripts/runtime/FlightLab.Common.ps1

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
