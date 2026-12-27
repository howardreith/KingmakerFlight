<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r05-dispositions-63f4a10a81 part=1/1 sha256=63f4a10a8136d8388c3c40fa9ab183fd33986e514721f3c2162c50645324d647 -->
### Claude — finding dispositions — round 5

Candidate after corrections: `5a2186f46581bba0b7d130541c6cf9e9444dd7ad`

- **R2-F3** — `fixed` — commits: `d5b7fc23`, `0270fe9e`, `5a2186f4`
  The property inspects the recheck's starting station at the written height and the stations beyond at Trajectory.Forecast, for straight orders and accepted courses with the speed's lead, plus a written-versus-progress case; the 8 stopped straight orders it found are fixed in the product by judging each quoted station at the higher of its plan and the plan a trail earlier (QuotedHeight), verified in s17-r6b after the first attempt's regression in s17-r6a. No pre-R44 routed cost exists and a controlled build cannot pass the lab's gate; cap counts and exploration deltas stand.
- **R2-F4** — `fixed` — commits: `d5b7fc23`
  AttackComparison.ApproachValid computes the approach from start, final and farthest distances and the radius for every click, cast or unused; tests cover the walker's unused approach, a stationary flyer, one stopping short and one walking away, and four stationary direction-0 clicks falling short in Compare; all 175 retained compared rows of five records still pass.
- **R2-F5** — `fixed` — commits: `5a2186f4`
  FREEZE-2 publishes the action before and after and the turn identity by direction for walker, flyer 0.5 m (four repeats), flyer 3 m and grounded from both complete s17-r4a records: in the unused direction the action was consumed on the click's own turn on both stacks; in casting directions the turn ended before the reading, stated as unattributable there, with Flight alone's event-time witness from s17-r5a.
- **R2-F7** — `fixed` — commits: `d5b7fc23`
  The return's requested target is read two frames after the edit, once delivered, and a target unchanged by the edit is recorded; the pending verdict compares the committed check DC with the shown one as well as the price. The adapters' input sequences run only in the game; offline they share PressDecision, HeldOffer and the approval rule; the live-owner native cell stays blocked.
- **R2-F12** — `fixed` — commits: `5a2186f4`
  FREEZE-2's handoff section states which R43 matrix rules are tested offline (gap 1, gap 3, the lockout's round rules, the gather's hold, the pin's range) and gives each Flight-owned gap its coverage or reason (gaps 2, 4, 5, 6-7, 8, 9), without the contradictory sentence; the practice sheet's arch entry is scoped to the spell and the inventory regenerated.
- **R3-F3** — `fixed` — commits: `d5b7fc23`
  The stop is the first three frames after the last movement, later debit is recorded apart and must be nil, and a move qualifies only with a positive charge over its path carried by its stop, in harness and validator; fixtures reject an exactly paid path with a delayed final debit and a later unrelated debit beside the earlier cases. The native control stays blocked.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 851 behaviour, 7 build-input and 113 runtime-lab self-tests on 5a2186f46581bba0b7d130541c6cf9e9444dd7ad. |
| Guarded native blocks s17-r6a and s17-r6b through the lab batch (scripts/runtime), both stacks | no | pass | about 50 min (2026-12-26 14:38 to 15:31 UTC) | s17-r6a on d5b7fc23 found the first R2-F3 fix's regression (arch with the spell failed on both stacks); s17-r6b on 0270fe9e: 8 runs, no failure, no launch failure (arch with Wings passes with Call of the Wild; three arch-turn runs not shown; passage and exploration cells pass). Copy restored and reservation released after every run. Not run on 5a2186f46581bba0b7d130541c6cf9e9444dd7ad (documents only since 0270fe9e). |
| Test-NativePreflight.ps1, both stacks, before each block | no | pass | under 1 min | No-launch preflight on d5b7fc23 and 0270fe9e; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
