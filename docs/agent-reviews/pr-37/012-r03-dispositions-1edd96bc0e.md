<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r03-dispositions-1edd96bc0e part=1/1 sha256=1edd96bc0e34f29a3b544c647b7f4c0760d512ab7436fe6cb3f293847fcdcc9c -->
### Claude — finding dispositions — round 3

Candidate after corrections: `977f6b0235993381f0658398ffdd9cf75a2e1127`

- **R1-F9** — `fixed` — commits: `726c03800c`, `977f6b0235`
  Verdicts require the recipient's own drawn slot unit and its drawn active mark off/on/off, the Wings toolbar's drawn marks, and the cast's own effect through the cycle. Negatives through Get-RunVerdict: ui.slot.unit changed; activeMarkShown removed or inverted; the cast effect removed; another caster after the second takeoff with the instance kept; plus round 3's. Round-4 fixtures of both stacks.
- **R2-F4** — `fixed` — commits: `726c03800c`, `977f6b0235`
  STAGE-B.md: the Wings toolbar row separates UGUI clicks and drawn marks (now recorded and verdict-checked) from the slots' hint text (internal reading) and the Fly command's own click (command path); the caster's absence is the bar's slot lookup; the Wings icon's drawn tooltip unobserved.
- **R3-F1** — `fixed` — commits: `726c03800c`
  TurnTravel.OwnNormalMoveMetres beside the current threshold; FlightBegan(normal, false) returns to it. Offline: AWingsFlightAfterASpellFlightReturnsToTheTurnsOwnThreshold. Native (pilot, both stacks): Fly lands, the Wings take off, 7 m judged at 9.144 m (Flight alone) or 12.192 m (Call of the Wild): routine, no check at the turn's end; the travel Wings retakeoff and the spell ground-start threshold retained.
- **R3-F2** — `fixed` — commits: `726c03800c`
  The takeoff gate requires TakeoffClimbFactor > 0 (the spell only). Offline: AWingsTakeoffAboveTheMinimumRollsNothing. Native: a Wings takeoff to 1.5 m charged 1.5 m, 0 rolls, 0 failures, both stacks; the spell's minimum, high, failed and blocked-retry cases retained.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 648 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on 977f6b0235993381f0658398ffdd9cf75a2e1127. |
| Invoke-NativeGate.ps1 s13-fly-budget-pilot-open, s13-fly-play-open, s13-fly-budget-open, s07-travel-open, s07-budget-open on both stacks | no | fail | about 35 min | 726c03800c0c243812dc8e3da8bd679b32e5cdf9. Every cell passes on both stacks except Flight alone's s07-budget-open (pre-existing Wings residual, kept). Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed, speed and Wings grants. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
