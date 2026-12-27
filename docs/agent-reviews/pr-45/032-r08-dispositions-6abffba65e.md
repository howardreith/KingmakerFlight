<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r08-dispositions-6abffba65e part=1/1 sha256=6abffba65e40c25aa27f11da151e883d57d7c4a1cc29e67a66e293cb1b5cff87 -->
### Claude — finding dispositions — round 8

Candidate after corrections: `2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16`

- **R8-F1** — `fixed` — commits: `093eb308`, `2d685aed`
  The reversal harness reads and writes AimState's confirmation members as fields or properties and records the injected deadline's readback; s15-turn-wings-timeout-open runs the in-time, late and untaken samples without the exhausted pending one; s17-r9a on both stacks: deadline read back exactly in late and untaken, answer time readable (late after the deadline, expired; untaken none), one request and one refusal each.
- **R8-F2** — `fixed` — commits: `093eb308`
  HeldOffer records the cue last rendered and PressFeedback answers an unapproved pad press with the search message only while the searching cue shows, otherwise with the refusal's own reason; tests drive an expired search and an unaffordable and an unroutable refusal with a fresh centred press, one answer each, none while held, nothing confirmed.
- **R2-F3** — `fixed` — commits: `093eb308`, `2d685aed`
  The lab's comb removes the fine stations from the route sweep only, keeping the planner's fine caps as before R44; s17-r9a on the 4.60 m route, both stacks: whole quote 2.28-2.39 ms with R44 against 1.58-1.65 ms under the before-R44 policy, sweep 76-81 against 24-25 stations, both allowed planned courses; the modelled differences (strictness, trail, support origin) are named and the result labelled as this build's.
- **R2-F7** — `rebutted` — commits: `093eb308`
  The first allowed rendering is latched by the product and read by the timing witness (s17-r9a: delivery 2 frames after the input, first render 5 frames later, every sample). The remaining demand, to drive the adapters' own input and callback handling offline with observed dispatch, rolls and debits, cannot be met offline: the pad adapter reads Rewired input, the mouse the game's pointer, dispatch runs through the game's UnitCommands, the roll through the rule system and the debit through the turn controller, and the offline test project references no game or Unity assembly. The shared decisions are extracted and tested (PressDecision, PressFlow, ConfirmationWindow, HeldOffer, PadDestinationInput, AimApproval), and both adapters run end to end in native cells with observed orders, rolls and debits (the pointer's reversal samples; the pad's passage, passing in every block); the live-owner press is blocked by the attempt rule.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 856 behaviour, 7 build-input and 113 runtime-lab self-tests on 2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16. |
| Guarded native block s17-r9a through the lab batch (scripts/runtime), both stacks | no | fail | about 20 min (2026-12-26 18:13 to 18:31 UTC) | On 093eb308: 6 runs, no launch failure; the Wings turn without the pending sample passes every harness check and fails the lab's known inTime rule; the turn sill and the pad's passage pass on both stacks. Copy restored and reservation released after every run. Not run on 2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16 (documents only since 093eb308). |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on 093eb308; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
