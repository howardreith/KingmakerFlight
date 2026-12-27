<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r10-dispositions-53c2d6bff9 part=1/1 sha256=53c2d6bff9fc1b3c5cb8ba0d756fccc4d78bd26e5f42df86420be45366de836b -->
### Claude — finding dispositions — round 10

Candidate after corrections: `b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f`

- **R2-F7** — `fixed` — commits: `4045faaa`, `ef43dfe4`, `b5fb4e5b`
  Core AimConfirmation is the production handling of both devices' confirmation (PadFrame and PadUnapproved for the pad; MouseConfirm, MouseFrame and MousePreview for the mouse; Render, Edited, Answering, Expire, Decide), called by FlightAim.Poll and FlightDestinations with the game behind IAimWorld. AimConfirmationTests run each device's frames through it against a fake game: second searching frame; 0.49 s and 0.51 s presses; preview answer just before and after the press and a different verified route; cheaper, dearer and new-check answers with no approval reuse; one roll and a failed roll; owner change, height instruction, Stop, expiry without renewal and the pad's cancel; an edit and a second press. Natively s17-r12e (both stacks): the Wings turns, turn sill, real time and pad passage pass; the round-10 regression is traced to the lab's pointer (s17-r12a to s17-r12d) and fixed in the harness.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 871 behaviour, 7 build-input and 113 runtime-lab self-tests on b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f. |
| Guarded native blocks s17-r12a, s17-r12b, s17-r12c through the lab batch (scripts/runtime) | no | fail | about 25 min (2026-12-27 01:00 to 01:25 UTC) | Diagnostic: the Wings turn without the pending sample on the extraction (both stacks, then Flight alone) and on f1a3cb9's product (Flight alone), before the harness fix; the outbound click made no move on both, recorded with InGui true over the action bar. Copy restored and reservation released after every run. |
| Guarded native block s17-r12d (ef43dfe: harness fix, f1a3cb9's product), Flight alone | no | fail | about 4 min (01:31 UTC) | Every harness check of the Wings turn passes again; the verdict fails only the lab's known inTime walk+2 rule. Control for the harness fix, not evidence for b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f's product. |
| Guarded native block s17-r12e (4045faa), both stacks, with no-launch preflight on both stacks | no | fail | about 32 min (01:40 to 02:12 UTC) | On 4045faa (product identical to b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f): 12 runs, no launch failure; the pilot-on Wings turn, the turn sill, real time and the pad's passage pass on both stacks; the Wings turn without the pending sample passes every harness check and fails only the inTime walk+2 rule; the indoor arch turn was not shown on both stacks (the kobold took the turn after the climb). Copy restored and reservation released after every run. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
