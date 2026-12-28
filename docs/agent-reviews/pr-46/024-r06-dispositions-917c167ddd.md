<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r06-dispositions-917c167ddd part=1/1 sha256=917c167dddcf81ad690b78cc3c949ccbf17c812b583075851129bd4bd275b0c1 -->
### Claude — finding dispositions — round 6

Candidate after corrections: `b1f624663775c2784d7ebd808a2f2d0cc32b22eb`

- **R6-F1** — `fixed` — commits: `5397137a`
  DirectFormation's per-member dispatch reconciliation is computed only when diagnose is true (s18-formation-open, where FormationProbe is installed and watching the group); with diagnose false (s15-formation-open) dispatchOk stays true and its cells keep their own conditions; the order clover and formation marker readings come from the product in both. Natively both s15 off/on cells fail on the dialogue cutscene as they always have, so the correction is shown in source (FormationScenario.cs where the dispatch block is guarded by diagnose).
- **R1-F6** — `fixed` — commits: `5397137a`, `45648a24`
  ChargeSampler observes every frame of each trial and of the cancel, from before the old order is launched to the end: frames in combat, frames with a turn under way (the only state in which movement is charged), and settlements recorded; the verifier requires at least 30 frames and none of each, beside the zero consumed price and the tick rows, and requires the cancel record. Negatives: no charge record, a settlement, turn frames, combat frames, too few frames, no cancel, the cancel's charge missing or charged. s18-r6a 045803Z FA and s18-r6b 051916Z CotW pass (76-131 frames each, all zero).
- **R1-F8** — `fixed` — commits: `5397137a`
  Each main diagnostic cell reconciles every member's dispatches over the whole cell from the probe: exactly one before the pause to its slot of the outbound order, none while paused, exactly one from the resume on to its slot of the order in force; all rows (target, selection, caller) are kept in the record; the one-member controls keep every row of the trial (the group's and the replacement's) and each member's original row in its issuance. s18-r6a 050543Z / 050930Z: off-side and on-side 1/0/1 for every member at misses <= 0.001 m; stop one keeps 3 rows, replace one 4.
- **R1-F12** — `fixed` — commits: `c88c24bb`, `b1f62466`
  docs/evidence/s18/README.md: the round-5 pad row lists the cancel's own tick checks and both controller turns as left unevaluated behind the recorded cancel failure; every formation row that names 'stationary member' lists the take checks not reached behind it; the round-6 register lists what CotW attempt 1's timing failure left unevaluated.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-6 negatives) on b1f624663775c2784d7ebd808a2f2d0cc32b22eb. |
| targeted native blocks s18-r6a (c88c24bb) and s18-r6b (45648a24) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 25 min | 5 runs on DLL 09bf0971: pad FA, CotW x2, formation FA and CotW. Recorded as fail because of the paused pad trial (setup), the formation cutscene cells and FormationTake's own verifier, and CotW pad attempt 1's timing observation at 0.3029 s (docs/evidence/s18/README.md). Owner profile unchanged and restoration clean on every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
