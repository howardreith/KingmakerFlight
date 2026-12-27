<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r04-dispositions-1e0cf7e123 part=1/1 sha256=1e0cf7e12377658af788320348389733ed812c05827bd97dd40517a7c4c16dfb -->
### Claude — finding dispositions — round 4

Candidate after corrections: `17f51da0945a46d787bf1716e2e0ba80e98b5d0a`

- **R4-F1** — `fixed` — commits: `7504bf49`
  CONTROLS now says an order that also climbs pays the stopping frame out of its climb charge as far as that charge still covers it, and that a very small climb can leave a little over its quote; ProgressChargeTests shows a 0.02 m climb with a 0.08 m overrun leaving a 0.04 m residual and a 1 m climb absorbing it. The climbing validator stays strict.
- **R2-F3** — `fixed` — commits: `7504bf49`, `17f51da0`
  The planner-course property rechecks each accepted course in flight through Trajectory.Forecast from observed progress and a written height a step behind, per Fly stage, and counts accepted climb-backs; FREEZE-2 restores the before-R44 count from 16 retained runs (171/144 against 96-103/69-75 after), states that no before timing or counters exist, and gives the exploration deltas (0 in 31 runs).
- **R2-F4** — `fixed` — commits: `7504bf49`
  Compare judges every compared click on its own command (also in the walker's negative directions), a lawful approach and the set's Flight state, Cast needs the click's own command, and Clicked needs the pointer's hit test with press and release; tests cover each review case including an unrelated attempt and the genuine unused control; s17-r5a passes on Flight alone, CotW not shown (reference hidden by terrain).
- **R2-F5** — `fixed` — commits: `7504bf49`, `17f51da0`
  Each click records the frame its standard action was gone while its turn was still current, and the action and turn as its watch ends; s17-r5a on Flight alone shows consumption on the click's own turn in every flyer row. The CotW reading was not shown (setup), so one stack has the witness.
- **R2-F6** — `fixed` — commits: `7504bf49`, `17f51da0`
  s16-attack-step-open runs only the setup and the five-foot step (walker, then flyer); s17-r5a passes on both stacks with one intended Acid Splash each, Flight's state on each side, the enemy in reach under the pointer and no approach.
- **R2-F7** — `fixed` — commits: `7504bf49`
  The product records the committed order's terms at the commit and every allowed rendering's frame and target; the pending sample's accounting starts before the press and its verdict reads committed cost, orders, rolls and debit; PressDecision is the one decision both adapters call, tested on the second searching frame, both sides of 0.5 s, refusal, edit and shown offers, with the approval rule's outcomes and expiry tested beside it. The live-owner case stays blocked; the adapters' native input plumbing has no offline run.
- **R2-F8** — `fixed` — commits: `7504bf49`, `17f51da0`
  The arch path makes no selection call, clears any earlier selection, credits only the game's own or the pointer's selection and witnesses actor and turn at every press including the confirmation (tested); the round-3 CotW reading is withdrawn; s17-r5a: Wings passes on both stacks under the corrected cell, the spell not shown.
- **R2-F11** — `fixed` — commits: `17f51da0`
  FREEZE-2 keys the frozen verdict's checks (K01-K37), gives the five skipped-check lists and assigns each of the 24 runs, labels the frozen and current replays separately, and corrects the moving-climb rows and the current-rule claim.
- **R2-F12** — `fixed` — commits: `7504bf49`, `17f51da0`
  The R43 matrix rules fixed from the matrix are tested offline (gap 1 HeightChangeEndsTests; gap 3 WingHitRules.RollsAtResolve, new); the other cells' coverage and the gaps' status are stated; the practice sheet lists the now-shown sill apart, and the inventory is regenerated with the six remaining checks.
- **R3-F3** — `fixed` — commits: `7504bf49`
  The walker cell records position (3D) and debit at the press and every frame through the stop, the unobserved interval, and splits the debit into the moving frames' and the stopping frames'; the validator requires an empty unobserved interval, route debit matching the path and a stopping-frame debit, with fixtures rejecting excess before arrival, an unobserved interval and a route discrepancy. The native control stays blocked.
- **R3-F5** — `fixed` — commits: `7504bf49`, `17f51da0`
  The sill reads the flight's binding (token, bound buff, owner, active) at the turn, the order and any confirmation and requires the intended Wings; QualifyRules.BoundToIntendedSource rejects an available source differing from the bound one; s17-r5a passes on both stacks with BuffWingsDraconicRed bound and active at the turn and the order.
- **R3-F6** — `fixed` — commits: `17f51da0`
  FREEZE-2 publishes p, v, arrival walk, bends and residual for the four inTime returns, states that late and untaken settle nothing, orders hold, expiry and resumption for late from stamped frames, and states that for untaken the order cannot be established from the records, so the resumed-frame explanation is a hypothesis and the strict rule's failure stands.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 848 behaviour, 7 build-input and 113 runtime-lab self-tests on 17f51da0945a46d787bf1716e2e0ba80e98b5d0a. |
| Guarded native block s17-r5a through the lab batch (scripts/runtime), both stacks | no | fail | about 50 min (2026-12-26 13:12 to 14:02 UTC) | On 7504bf49: 10 runs, no launch failure; arch (Wings), passage turn and step pass on both stacks; attack repeat passes on Flight alone and is not shown with Call of the Wild; arch with the spell not shown on both. Copy restored, no leak, reservation released after every run. Not run on 17f51da0945a46d787bf1716e2e0ba80e98b5d0a (documents only since 7504bf49). |
| Read-only re-reading of retained records (two agents) | no | pass | about 15 min | Frozen and current validator replays of the 24 frozen reversal records; settlement components; exploration sill records before and after R44; nothing changed or launched. |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on 7504bf49; Flight alone and Call of the Wild. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
