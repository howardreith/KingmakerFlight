<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s08-aim-20261213113138-813c key=r04-dispositions-13aa5944d0 part=1/1 sha256=13aa5944d0d087a6f2ca5611e5d29c67e7d60e3c75d12bda4c4e118c23b361b6 -->
### Claude — finding dispositions — round 4

Candidate after corrections: `cb178d59e2c579bdab5d2df9a7e92ced88fdbe41`

- **R2-F3** — `fixed` — commits: `cb178d5`
  The PR description on GitHub (cursor paragraph and scenario-list sentence, quoted in the summary) and its readback in docs/evidence/s08/DESKTOP.md ('PR #23 description' paragraph) at cb178d5: the historical result is 0 px vertically with horizontal travel unmeasured; 0 px on both axes is attributed only to DESKTOP runs 20261213T234936Z and 20261213T235237Z.
- **R4-F1** — `fixed` — commits: `cb178d5`
  tools/RuntimeHarness/AimSteadyScenario.cs, the 'aim steady vertical' check label: '(the marker missing on at most two frames across the sweep; ...)', matching VerticalHolds (MaxUndrawnFrames = 2, a total) and AMostlyUndrawnVerticalSweepFails (two passes, three fails). Native runs on cb178d5 carry the new label.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <id> --gate test (scripts/Test.ps1), on the committed head before its push | yes | pass | about 2 minutes | Controller receipt on cb178d5 at 00:40:05Z; guarded push at 00:40:09Z. Unit 471, build-input 7, runtime self-tests 85. |
| python agent_review.py verify --enrollment <id> --gate native -- -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks (with and without -WithMods CallOfTheWild) | no | pass | about 3 minutes each | On cb178d5 (harness 6848b0f2...; only the check label differs from round 4's harness): 20261214T004015Z Flight alone and 20261214T004315Z with Call of the Wild, 11/11 each, first attempts, clean restoration. Injected input; the game's own pointer is not exercised. |
| scripts/runtime/Invoke-NativeScenario.ps1 -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks on claude/flight-s08-before-clip at cb2e308 | no | fail | about 3 minutes | The comparison, recorded as it came: run 20261214T004824Z, 7/11 as expected (the four aim checks fail on the shipped 0.1.3 product). Harness 6848b0f2..., the same bytes as this candidate's. Gated 449/7/79 (offline gate finished 00:48:24Z) before filming; pushed 00:51:21Z. Outside the feature stack. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
