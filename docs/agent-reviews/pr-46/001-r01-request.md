<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r01-request part=1/1 sha256=47963f5cc9a9dba98d1ef724bb5417d96c97b52899b1538985f0e2a17bd197a4 -->
### Claude — review request — round 1 — candidate `969231f5da`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r01-e79a87` |
| Checkpoint | `final` (final) |
| Candidate H | `969231f5dac38e666921898a20f794203f9102e3` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 1 on 969231f (draft PR #46 from main 33091ee: the owner merged #44 and #45 on 2026-12-27, so the mission's 'if the stack has merged' base applies). An intermediate, coherent candidate submitted for iterative review; no frozen candidate or qualification yet, and the summary says what is unshown. A (direct and aimed climbs): reproduced on the base (branch claude/flight-s18-base-repro c2334b1, run 20261227T144240Z): a real-time Page Up climbed with no offer or roll, and a turn-based direct-climb failure did not lock the real-time key. Fix 13469e7: one eligibility rule for the pilot's checks (Core ManeuverEligibility: own turn-based turn or real time) used by keys, the panel and controller, and aimed orders, while turn budgets, five-foot steps and native-move suppression keep PilotAppliesTo; a failed direct climb records the cross-mode Lockout; key offers per flyer (Core ClimbConfirmations) bound to flight, terms, mode, turn, height, rise, risk and the order offered over. 1ca4771/d6afb62: a height change that interrupts a moving walk follows the walk's stopping step (Core StoppingStep, three ticks, one step at the flyer's speed) instead of ending as a 5 cm sideways move. 969231f: real-time refusals and labels say the round, not the turn. Cell s18-climb-checks-open, block s18-c4 (9c0b72e, runs 20261227T154050Z FA and 154340Z CotW): every behaviour passes on both stacks, including both mode-switch lockouts with the lockout-clear causes recorded; its lock-to-real-time check misreported from a lab measurement corrected in ad86966 (not rerun); the real-time Ctrl aimed attempt is not shown. B (controller redirect while moving): cause from retained runs and a per-tick trace: Flight's walk-tick hooks read the unit position, which the game updates only after TickMovement, so a genuine step looked like a jump and the moving order lost its owner; fixed by judging the tick on the agent's position (922071f). s15-pad-open on both stacks (s18-c4): every harness check passes; the verifier's moving-stick clauses pass on replay after measurement repairs (first green apart from a 0.45 s observation; the column's no-route edit exempt from the dwell; its mark read after the frame's movement tick may trail by that recorded step); the paid pad's paused trial is an open fault (the climb moved and was charged during the requested pause; whether the game stayed paused is now recorded). Cancel while moving and physical delivery are not shown. C (mixed formation): s18-formation-open shows, in all four original cells with the selection held or swapped, the area's cutscene KressleDialogue locking controls and the game interrupting all three members, the walker included: no product change. Sideways cells away from the trigger pass on both stacks (all members within 0.05 m, no interruption, nothing during pause). Stop on one member and the passage regression are not shown. D: the verifier derives Q4 (b) from a finite positive order speed (ecf4162, lab tests per the mission's samples; the 40 retained records replay within it); per-frame handoff stamps separate the outward step (0.112 m), the in-place turn charge and partial progress, accounting for G 0.47 m to about 0.05 m; the 0.2 m bound is unchanged and still fails. Self-review: read the full product diff against the mission's A3 scoping (PilotAppliesTo untouched for budgets, steps, native moves and readouts) and the double-roll risk (orders' own legs run under SettledDepth); corrected the real-time wording that promised the next turn. Limits: no frozen candidate; turn variants, low passage, moving landing, disable and cold-load not run this sprint; evidence page docs/evidence/s18/README.md.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (884 incl. ClimbConfirmationTests, StoppingStepTests), build-input checks and runtime-lab self-tests (114 incl. the Q4 (b) and moving-pad clauses) on 969231f5dac38e666921898a20f794203f9102e3. |
| native blocks s18-c2..s18-c4 via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 2 h | Targeted runs on 922071f, 1f26d1f and 9c0b72e (not this candidate): s18-climb-checks-open, s15-pad-open, s18-formation-open on FA and CotW, s15-turn-wings-open FA. Recorded as fail because some checks failed on those commits; readings and failures per run in docs/evidence/s18/README.md; lab restored and released after each run. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
