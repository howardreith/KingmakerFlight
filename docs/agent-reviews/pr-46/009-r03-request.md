<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r03-request part=1/1 sha256=ece9b8955b57afd2e90ec3675bf728df349f537fb4f5ab0ba953e12220c45058 -->
### Claude — review request — round 3 — candidate `43e1a62d9a`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r03-671319` |
| Checkpoint | `final` (final) |
| Candidate H | `43e1a62d9ae64bc3805d4e04269a4d895e90410a` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 3 on 43e1a62 (draft PR #46 from main 33091ee). Round-2 candidate: product source 4436f15d (unchanged through 5d9b5216; 43e1a62 adds the evidence page), DLL sha256 8663600dcdd421000f0b3bb505f091c94d20abc87130c82782b525d49c60e8d6 in every round-2 run. Product changes since round 2: R2-F1 (the R1-F10 handoff stop applies only to a genuine replacement, not under keepingWalk), R1-F1 (a Flight order that replaces the course bumps the command epoch even after it finishes; a held panel press compares command and mode epochs at release), and lab diagnostics off by default (committed order with unit, serial, approved speed, launched move; ordered handoff events; formation marker count). Verifier: Q4 from the commit event that ends the hold and its launched move; the hold from the first review-held frame/event to the decision; the pad press observed inside the product's own read; timing strictly 0.20-0.30 s; owner and selection identities; column step vectors; one-member formation controls from members shown travelling, off and on, material replacement, markers and clovers, selection asserted, FormationTake; climb both offers, the aimed click's own refusal with no move or balance change, serial before the switch, round clock asserted, a gamepad-mode controller cell. Runs (22, all restored, owner unchanged): climb passes every check on both stacks incl. the new ones (switch-to-clear 4.73-4.75 s); the controller cell is not shown on two attempts (gamepad flight mode did not open in real-time combat) and the real-time aimed attempt remains not shown: both carried forward and on the practice sheet. All four turn variants pass on both stacks under the event hold and commit-bound Q4 (turn-Wings attempt 2, s18-r2c 20261227T235835Z / 20261228T000248Z; attempt 1 in s18-r2b stopped at 'late missing shown', a preview that had not started its search at the click). The pad passes every R2 moving-stick clause on both stacks and stops at the paused trial (setup, as before). Formation: side cells, stop one (off), replace one (off and on), FormationTake pass on both; stop one (on) blocked after two attempts (cutscene, then a harness point collision corrected in 5d9b5216, not run since). R2-F1: the only lab cell reaching its path (s16-indoor arch turn) is not shown as in Sprint 17; the repair is in code, unobserved natively, on the practice sheet. Evidence page: verifier order and first failing predicates corrected (opposite edits run first; the turn-wings pending sample is not shown, its precondition oldActiveAtPress false), frozen moving-landing glide and landing accounts reconciled, receipts for the new private ZIP and practice sheet.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885 incl. PanelViewTests' held-press case), build-input checks and runtime-lab self-tests (114 incl. the event-hold, commit-bound Q4 and pad negatives) on 43e1a62d9ae64bc3805d4e04269a4d895e90410a. |
| targeted native blocks s18-r2a (9cb275b1), s18-r2b (9ccfc2ac), s18-r2c (5d9b5216) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 1.5 h | 22 runs on DLL 8663600d: climb, formation, pad, four turn variants, s16-indoor on FA and CotW. Recorded as fail because some checks are not shown or fail with the dispositions in docs/evidence/s18/README.md (controller cell and real-time aimed attempt not shown; paused pad trial setup; formation cutscene cells and stop one (on) blocked; arch turn not shown). Owner profile unchanged and restoration clean on every run. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F1`, `R1-F11`, `R1-F12`, `R1-F13`, `R1-F14`, `R1-F5`, `R1-F6`, `R1-F8`, `R1-F9`, `R2-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
