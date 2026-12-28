<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r04-dispositions-dd280b61c7 part=1/1 sha256=dd280b61c7149e575f9c94ba8555b756c8cd7251853f0bd843e518d4e48a06c5 -->
### Claude — finding dispositions — round 4

Candidate after corrections: `63df18de093a2557d6cacd7a31b7bd79bdc3b8d4`

- **R1-F5** — `fixed` — commits: `77b3fddc`, `139f1626`
  Each aimed attempt (turn-based and real-time) must raise the product's refusal count by exactly one within the click, issue no game move order (moveOrders 0), carry the mode's own refusal text ('this turn' / 'round of combat time'), and leave the flyer within 1 cm with no other command for 0.5 s after it (WatchStill, frame by frame). A's clear must be no more than 0.05 s before, and no more than 0.3 s after, six seconds from the start of the round A carried. The controller cell's precondition now includes GamepadAvailable and the panel candidate being A. s18-r4a 024303Z / 024529Z: all pass on both stacks (refused +1, no moves, drift 0; clear 6.016 / 6.027 s); the controller cell is not shown with GamepadAvailable false (carried forward).
- **R1-F6** — `fixed` — commits: `77b3fddc`, `139f1626`, `bd93d809`
  The verifier requires the target Flight approved at its consuming poll to equal the displayed target and the height flown to (the corrected synthetic column records 3.470), the trial to stay out of combat at the press and the end (exploration: no turn, nothing charged), and the flyer's final position to match the last movement tick the product traced (within 0.05 m). Negatives: the reverse's target on the column, a different target, combat at the end, a moved final position, no ticks. s18-r4b 031840Z / 032216Z pass every moving-stick clause on both stacks.
- **R1-F8** — `fixed` — commits: `77b3fddc`, `139f1626`
  FormationProbe records each command run for a watched member (frame, unit id, command identity, target). Issuance: each member's first move after the group's click targets its own slot (within 0.5 m); the affected member's first issued move is the command found travelling and at the intervention; unaffected members run no other move; the group order count is exactly two; the replacement is exactly one move; the individual order clover is hidden at the end (OrderCloverShown) besides the formation markers. s18-r4a 025559Z / 025940Z and s18-r4b 033017Z: all four one-member controls pass on both stacks with one move per member at slot miss 0.
- **R1-F11** — `fixed` — commits: `77b3fddc`, `139f1626`
  RetireCourse logs the retirement after the agent stop with the retired walk's identity, whether its agent was stopped and whether it still moves. The verifier requires the baseline tick, every tick held and the in-time retirement to name the outboundCommand recorded at the click, the retirement to have stopped the agent, the expiry to be the product's expiry event and the first moving tick after it the outbound. Negatives: outboundCommand changed, another retired command, a retirement that did not stop, a held tick of another command, a baseline of another command. s18-r4a 030745Z CotW and s18-r4b 032613Z FA pass.
- **R1-F12** — `fixed` — commits: `aed07425`, `63df18de`
  docs/evidence/s18/README.md: the retained pad rows say the one recorded trial never showed a preview (consistent with their description); the r3a formation row separates the original verifier result at a9b82611 (the shared take verifier stopped at an out-of-scope reader before any movement predicate) from the replay under 576de1cf (stationary member / wrong change of course); the round-4 register separates each block's first failing predicate from its follow-up attempt.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-4 negatives) on 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4. |
| targeted native blocks s18-r4a (aed07425) and s18-r4b (bd93d809) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 1 h | 12 runs on DLL 09bf0971: climb, pad x2, formation x2, turn-Wings x2. Recorded as fail because some checks are not shown or fail with the dispositions in docs/evidence/s18/README.md (controller cell not shown; paused pad trial setup; formation cutscene cells; FormationTake's own verifier; one off-side miss not repeated). Owner profile unchanged and restoration clean on every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
