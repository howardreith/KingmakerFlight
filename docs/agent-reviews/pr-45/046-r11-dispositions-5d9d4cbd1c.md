<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r11-dispositions-5d9d4cbd1c part=1/1 sha256=5d9d4cbd1c859f9e283520ad236d4cc91c474e8b491b14be562be1cd9200254d -->
### Claude — finding dispositions — round 11

Candidate after corrections: `e0e4a41e800d33a5e75794330da856c9922fc892`

- **R11-F1** — `fixed` — commits: `0efc0e37`, `e0e4a41e`
  AimConfirmation.PadFrame takes the offer on screen and the press before PreviewWhenStill; a ShownOffer press whose route the refresh cleared is kept for verification (refreshed) instead of decided as unseen. APressOnTheFrameTheRefreshStartsKeepsTheShownOffer drives the centred-stick fresh press on the refresh frame on both devices: matching answer one dispatch at 5 m; dearer answer refused with its reason; another route refused with its reason; no answer timed out with the confirm-again message; late answer nothing; no roll or charge without approval. Restoring the former order fails the pad's case with the reported refusal.
- **R2-F7** — `fixed` — commits: `0efc0e37`, `e0e4a41e`
  The movement review hold is AimConfirmation's (Search, OfferReview, Holds, TimeOut, the refusal's review; moved unchanged from ReviewRedirect, TimeOut, RefuseOrder and Reviewing). The fake runs that RouteWindow and its generation check; frames follow PreparePad (held button, fresh edge, Back, early return) and FlightDestinations (Escape, click replacement). TheReviewHoldIsOpenedRenewedOnceAndEndedWithoutRenewal, both devices: opened for revised terms; lapses after 1.5 s; renewed once by a fresh press; ended by timeout, edit, cancel, Stop, height instruction without renewal; late answers discarded with no dispatch, roll or debit; held button confirms nothing more; one dispatch at the revised price when answered; no hold in real time. Earlier cases now run through Back, Escape, late answers and advancing steps; round 11's coverage corrected in place.
- **R11-F2** — `fixed` — commits: `0efc0e37`
  MemberRead selects the field or the property by existence; MovingPadScenario and MovingColumn use it; MemberReadTests reads a null DrawnOwner from field- and property-based stand-ins without throwing.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 874 behaviour, 7 build-input and 113 runtime-lab self-tests on e0e4a41e800d33a5e75794330da856c9922fc892, including nine AimConfirmationTests and MemberReadTests. |
| Mutation check: scripts/Test.ps1 with PadFrame's former order restored | no | fail | about 5 min | Expected failure: only APressOnTheFrameTheRefreshStartsKeepsTheShownOffer failed (pad: cannot fly there: finding the route); the fix was restored byte-identical and the gate above passed on it. |
| Guarded native block s17-r13a (0efc0e3), both stacks, with no-launch preflight on both stacks | no | fail | about 26 min (2026-12-27 02:52 to 03:18 UTC) | 10 runs, no launch failure: the pilot-on Wings turn, the turn sill, the pad's passage and real time pass on both stacks; the Wings turn without the pending sample passes every harness check on both stacks and fails only the lab's known inTime walk+2 rule on Flight alone; with Call of the Wild its return was clicked on the searching cue after the lab's 0.75 s wait ran out within five frames, and the validator records the missing shown reading. Copy restored and reservation released after every run. |
| Guarded native block s17-r13b (0efc0e3), Call of the Wild | no | fail | about 4 min | The Wings turn without the pending sample again, its second attempt: every harness check passes; the allowed return drawn 7 frames (0.31 s) after the input; the verdict fails only the known inTime walk+2 rule. Copy restored and reservation released. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
