<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r07-dispositions-bb3963c870 part=1/1 sha256=bb3963c87040a863b40ce3615f6a880278fbc18e10b8a070eae476719a335db8 -->
### Claude — finding dispositions — round 7

Candidate after corrections: `33304b76ba551e93273d8449c3d2916034a1f7e0`

- **R7-F1** — `fixed` — commits: `71099e67`
  PadDestinationInput.Unapproved marks a fresh centred press with nothing approvable on screen; FlightPadDestinations answers it once with a retry message and counts it, and orders, approves, rolls and charges nothing; HeldOfferTests drives a green offer, searching frames and a press 0.51 s after it (answered, then no repeat while held), the eligible side (confirmed), an edit and a pending commit (not answered).
- **R2-F3** — `fixed` — commits: `71099e67`, `33304b76`
  The lab's side-by-side measurement times the whole quote (sweep, caps, planning, stage quotes, planned afresh) with the fine stations and with the comb everywhere, and records the route: 4.60 m, sweep 76 stations 0.50-0.55 ms against 24 stations 0.16-0.18 ms, whole quote 2.24-2.33 ms against 0.79-0.80 ms, both stacks in s17-r8a, labelled as this build's observation; the station counts agree with the sweep counter (23 steps of 0.2 m plus the start); the trailed planned-course property and the cap counts stand.
- **R2-F7** — `fixed` — commits: `71099e67`
  ConfirmationWindow holds the confirmation's state both adapters open and the wait drives, with AimState's fields delegating to it; tests drive both adapters' openings with route answers before the press, within and after the deadline and missing, a paused press resuming with a fresh deadline, the pad's height-only confirmation, and the redirect's RedirectRefusal risk rule; the timing witness compares with the target held just before the final edit and times nothing when the edit never reached Flight.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 855 behaviour, 7 build-input and 113 runtime-lab self-tests on 33304b76ba551e93273d8449c3d2916034a1f7e0. |
| Guarded native block s17-r8a through the lab batch (scripts/runtime), both stacks | no | pass | about 22 min (2026-12-26 17:19 to 17:40 UTC) | On 71099e67: 8 runs, no launch failure, no failure; one arch turn with Call of the Wild not shown (turn passed). Copy restored and reservation released after every run. Not run on 33304b76ba551e93273d8449c3d2916034a1f7e0 (documents only since 71099e67). |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on 71099e67; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
