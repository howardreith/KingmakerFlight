<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r05-dispositions-1319bd5c3b part=1/1 sha256=1319bd5c3bc1beb60e242df072d6579689f41dafa990d9fe43c018ecd99a3b68 -->
### Claude — finding dispositions — round 5

Candidate after corrections: `3d15566cd16fc1dcfc49581a132bf05e706cb7a3`

- **R1-F5** — `fixed` — commits: `65632744`
  EnsureMoveOrderCounter is installed at the climb scenario's start; StillSampler begins just before each aimed click and runs through WatchStill's half second, recording the flyer's greatest drift and every move order dispatched for it by executor; the verdict requires none, under 1 cm and more than 10 sampled frames, beside the click's refusal delta of one. A's clear must be no earlier than six seconds after its carried round began (1 ms precision) and no later than 0.3 s after. s18-r5a 040409Z / 040643Z: 28-29 frames, drift 0, no move orders; clear 6.033 / 6.030 s. The controller cell stays not shown (GamepadAvailable false); a dedicated scenario starting in gamepad mode would be needed and is not attempted (carried forward).
- **R1-F6** — `fixed` — commits: `65632744`, `a5323d47`
  The verifier requires the price Flight consumed to be zero in exploration and every traced movement tick of the trial to carry no turn movement or balance; the cancel trial records its own Confirm count, orders, exploration and ticks and must show one Confirm and one order (the old order's own, the trial counting from before its launch), the old order at its own point and no turn reading. The positive fixture now carries a zero consumed price; negatives: a 4.000 price, a tick with turn readings, the cancel acting, leaving exploration or missing ticks. s18-r5a 040938Z / 041314Z replay through every moving-stick clause and the cancel's accounting.
- **R1-F8** — `fixed` — commits: `65632744`
  Each dispatch now carries the selection and the caller. The main paused cells keep their dispatches and require, from the resume on, exactly one move per member to its slot of the order in force (the paused queue, resume and selection change included) and the order clover gone; the one-member controls require exactly one move of the group's order for every member, the affected one included. s18-r5a 041707Z / 042100Z: off-side and on-side one dispatch per member at slot miss <= 0.001 m, clover gone; every one-member control passes.
- **R1-F11** — `fixed` — commits: `65632744`
  The verifier treats stopped=1 as the stop request and requires the observed outcome moving=0; it derives the outbound's heading from its last two tick ends before the hold and requires the first move after the decision to go back (in time) or onward (expired). Negatives: moving=1 at the retirement, an in-time first move outward, an expired first move backward. The round-4 records 030745Z / 032613Z replay clean.
- **R1-F12** — `fixed` — commits: `3d15566c`
  docs/evidence/s18/README.md: the round-4 pad and turn-Wings first attempts list the clauses passed before and those not reached after their first failure; the FormationTake carry-forward records its one pass (s18-r4a CotW 025940Z); the fixture-coverage statement is limited to the verifier's clauses, with the climb and formation conditions named as harness checks without offline fixtures; the round-5 register separates the pad's recorded verdict from its replay under a5323d47.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-5 negatives) on 3d15566cd16fc1dcfc49581a132bf05e706cb7a3. |
| targeted native block s18-r5a (65632744) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 25 min | 6 runs on DLL 09bf0971: climb, pad, formation on FA and CotW. Recorded as fail because of the controller cell (not shown), the paused pad trial (setup), the formation cutscene cells and FormationTake's own verifier, and the pad's recorded cancel verdict corrected by replay (docs/evidence/s18/README.md). Owner profile unchanged and restoration clean on every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
