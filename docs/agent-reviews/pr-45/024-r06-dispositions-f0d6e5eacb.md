<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r06-dispositions-f0d6e5eacb part=1/1 sha256=f0d6e5eacb5366130557bdc6a7efdcd3f342ddda6bca0a5adbeb56589db0b56e -->
### Claude — finding dispositions — round 6

Candidate after corrections: `8024bbf5169b3c4a141c20c83fdd88f617c6e7a0`

- **R6-F1** — `fixed` — commits: `3bfc1ab6`
  PassagePlanner.ClearanceSpeed takes the turn's speed while the flyer prepares or acts and the flight speed otherwise; FlightAim's straight and staged quote trails, the course leads and the native passage plan use it; tested; s17-r7a's exploration and real-time cells pass except one exploration arch path-search refusal on Flight alone with the spell, recorded.
- **R2-F3** — `fixed` — commits: `3bfc1ab6`, `8024bbf5`
  The planned-course property selects with the production trailed straight quote and quotes each flown stage with the trail inside its piece; orders sent by the trail alone are counted (96) and accepted, with no recheck stop; the routed cost is measured side by side in one build with and without the fine stations (76 stations 0.51 ms against 24 stations 0.165 ms on the turn sill route, both stacks), labelled as a native observation on this build.
- **R2-F7** — `fixed` — commits: `3bfc1ab6`
  PressFlow.Approve and PressFlow.Decide are the orchestration both adapters call (FlightAim's click, FlightDestinations' pad confirmation) and the commit branches on; tests drive both adapters' inputs with callbacks before and after the press, the second searching frame, both sides of 0.5 s, equal, better and dearer prices, better and worse chances, edit, refusal, Stop and expiry; the timing witness takes the frame the edited target reached Flight and the first allowed rendering after it, and an undelivered edit times nothing.
- **R2-F12** — `fixed` — commits: `8024bbf5`
  The handoff section gives gap 9's mode-switch rules an omission reason for both offline and native coverage, states that neither 40b31b8 rule has a passing native reading, and names the spell arch's outcomes by commit (s17-r5a and s17-r6b not shown, s17-r6a failed from d5b7fc2's regression, s17-r7a passing with Call of the Wild per the block section); the practice entry and inventory are regenerated.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 853 behaviour, 7 build-input and 113 runtime-lab self-tests on 8024bbf5169b3c4a141c20c83fdd88f617c6e7a0. |
| Guarded native block s17-r7a through the lab batch (scripts/runtime), both stacks | no | fail | about 30 min (2026-12-26 16:10 to 16:37 UTC) | On 3bfc1ab6: 10 runs, no launch failure; one failure (Flight alone, spell, exploration arch refused 'no route to that point'), arch turns otherwise pass or not shown, turn sill, pad passage and real time pass on both stacks. Copy restored and reservation released after every run. Not run on 8024bbf5169b3c4a141c20c83fdd88f617c6e7a0 (documents only since 3bfc1ab6). |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on 3bfc1ab6; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
