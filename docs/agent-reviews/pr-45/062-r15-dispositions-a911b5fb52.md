<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r15-dispositions-a911b5fb52 part=1/1 sha256=a911b5fb528985a7be57dc655fa06b618f45ff82976b9248ecbf53eb81228d65 -->
### Claude — finding dispositions — round 15

Candidate after corrections: `ae6b242459e65507812c50c90e373d80d95f6e83`

- **R13-F3** — `fixed` — commits: `ae6b2424`
  Traversal rejects a crossing more than HalfWidth (0.75 m) from the doorway point before checking a grounded overhead of 1.6 m or less within 1 m of the crossing. ThePadPassageNeedsTheCursorInTheBackRoomAndACrossingOfTheDoorway runs throughPath and roundPath with identical lintelAtDoor and onFoot observations: only throughPath qualifies; the low-overhead-elsewhere, no-crossing, no-lintel and airborne negatives and the cursor-miss cases remain. FREEZE-2 corrects the planner altitude-cap wording, removes the unsupported cause of the missing overhead, and keeps the retained readings unshown with both exhausted attempts.
- **R15-F1** — `fixed` — commits: `ae6b2424`
  The Path helper sets from = to after each leg; the continuous two-leg run-on-then-attack fixture still fails PacedOrder and the interrupted-then-attacked control passes (gate).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (including the revised HarnessVerdictTests), build-input checks and runtime-lab self-tests on ae6b242459e65507812c50c90e373d80d95f6e83, and the harness build. No native run in this round. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
