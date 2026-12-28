<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r01-dispositions-57fb451f81 part=1/1 sha256=57fb451f8140cff61539c54cace68c849b086e353d6016bbd207d5e7c3caaaa1 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42`

- **R1-F1** — `fixed` — commits: `1c088b64`, `feecf17b`
  Offers carry the unit's command epoch (bumped by every command run or interrupted that Flight did not issue) and a mode epoch; Same() requires both equal. ClimbConfirmationTests.AnOfferDoesNotSurviveAChangedSituation covers a native walk B or Stop since the offer (command epoch), a mode round trip (mode epoch), a Flight course replaced by a native walk, and an order that merely ended (accepted only with equal epochs). Native: 'climb checks stale offer' (walk A replaced by walk B; the next press offers again, no roll, B keeps walking) passes in s18-c5 both stacks, s18-c6 FA and s18-freeze1 both stacks. A mode round trip inside 5 s is not reachable natively and is unit-tested.
- **R1-F2** — `fixed` — commits: `1c088b64`, `feecf17b`, `09ccc4e6`
  The panel records an offer only on frames where ClimbOfferAllowed holds (gate included); NotePanelShown and NoteShownPlan both use it, and the unseen-confirm rule uses ManeuverChecksApply. Native stage 7 'panel after lock': a climb planned while locked, confirmed in the frame the lock clears, is not rolled; the next confirm rolls once and climbs. Passes in s18-c6 FA and s18-freeze1 182005Z FA / 190427Z CotW.
- **R1-F3** — `fixed` — commits: `1c088b64`
  AimPlan's real-time label appends DC, chance and BlockedFor(mode); the added-risk refusal uses BlockedFor; PilotLog.Blocked takes the mode and says 'until this flyer completes a round of combat time' in real time. Native: the real-time failure's single combat-log line names the round and is delivered to the game's log (CombatLogDelivered >= 1) in s18-freeze1 both stacks.
- **R1-F4** — `fixed` — commits: `1c088b64`
  StoppingStep.Follows requires movement > 0.05 m, no more than speed x the tick's own delta + 0.01 m, and cosine >= 0.9 to the walk's heading captured at the interruption; it is applied once inside the movement tick (FloorGuard AfterTick, agent position from tick start) and shifts the anchor by exactly that step; the window only counts down otherwise. StoppingStepTests rejects a lateral or reverse shove of the same size, more than one step, a teleport, a step too long for a shorter tick's delta, no recorded heading and a paused tick; following at most once is enforced in VerticalOrders.StoppingTick. Native: realtime success and the column (3.47 m) pass in every block since.
- **R1-F5** — `fixed` — commits: `feecf17b`, `09ccc4e6`
  The climb cell now has the stale-offer case, combat-log delivery, A's own clear counted before B's control, a fresh real-time lock timed from a new round and the panel-after-lock stage with the click's actual refusal and per-flyer clears. All pass on both stacks in s18-freeze1. The real-time Ctrl aimed attempt under the lock is still not shown (the aim never becomes active in real time in this cell on any run); it is a named carry-forward and practice-sheet item, its refusal unit-tested.
- **R1-F6** — `fixed` — commits: `09ccc4e6`
  Three observations per trial (first green, a 0.20-0.30 s timing observation with more than 0.5 m along, the press), each with command identity, owner and selection; the verifier requires the same command at all three, moving and shown at timing and press, old endpoint >= 1 m away; the column mark is bound by the recorded columnStep + 0.01 m. Lab self-tests carry the negatives. Native: 180640Z FA (product identical to the candidate) passes every clause; s18-freeze1 CotW 191043Z passes them; FA 182545Z hit a 0.75 s frame (timing observation at 0.748 s), recorded as not evaluable.
- **R1-F7** — `fixed` — commits: `981e2f08`
  The verifier requires the game's own pause (pausedAtShown, pausedAtPress) and the positive fixture carries both. On every native run that recorded them (172952Z, 180640Z, 191043Z) the game was not paused although the harness requested it, so the trial is a setup failure, not motion under pause; two attempts used; carried forward by name and on the practice sheet.
- **R1-F8** — `fixed` — commits: `37f1f00b`, `09ccc4e6`, `9dd4f759`
  'formation stop one' (Stop on one flyer in transit; the others keep their slots; no stale order returns) and 'formation replace one' (a genuine new destination for the Fly recipient alone, selection identity asserted; the others keep their slots; one order; no leg or drawn marker left) are required checks; both pass in s18-freeze1 182232Z FA and 190716Z CotW.
- **R1-F9** — `fixed` — commits: `981e2f08`
  RedirectScenario records the accepted order's approvedTerms speed and an observedSpeed from the sampled handoff frames; the verifier derives max(0.10, 0.05 x speed) from the approved speed and requires it to equal the charge's speed reading, the later flight speed and the observed speed. Self-tests reject a correlated 3.5 m/s on both live reads and a speed changed after acceptance; the turn records of s18-c5 and s18-freeze1 pass.
- **R1-F10** — `fixed` — commits: `f9c80bfc`
  RetireCourse stops a running native walk's agent when a Flight order replaces it in turn-based combat (NativeWalksStoppedAtHandoff), as R34 does for Flight legs; the 0.2 m bound is unchanged. In-time G = 0.020 m (173859Z FA) and -0.032 m (174243Z CotW); those records and both s18-freeze1 s15-turn-wings-open records pass the whole movement verifier.
- **R1-F11** — `fixed` — commits: `981e2f08`, `09ccc4e6`
  HandoffSampler records every frame from before the hold with the product's own pending flag, command tag, charge and motion; the verifier judges late and untaken frame by frame (no motion or charge while pending, then the original command) and keeps the old held clause for the in-time click only. Self-tests include an untaken post-expiry drift positive and handoffFrames negatives.
- **R1-F12** — `fixed` — commits: `3aa7e1b9`
  docs/evidence/s18/README.md 'Verifier changes reproduced on retained records' gives each changed clause on the retained records that motivated it, the original and corrected readings and the checks skipped behind the first failure; it also lists what each failing frozen record skipped.
- **R1-F13** — `fixed` — commits: `3aa7e1b9`
  Frozen block s18-freeze1 on 9dd4f75 (34 runs) plus the cold-load pairs, reported per scenario and stack with run IDs, hashes and restoration in docs/evidence/s18/README.md.
- **R1-F14** — `fixed` — commits: `3aa7e1b9`
  Private candidate ZIP reopened and verified against the run DLL and 9dd4f75's manifest; private ten-minute practice sheet and handoff with the remote head and parent; the evidence page's 'Carried forward, unresolved' names every open case.
- **R1-F15** — `fixed` — commits: `1c088b64`
  FlightHandoff's per-tick walk trace is built only when TraceWalkTicks is set (off by default; the lab turns it on for its trace cells).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (884), build-input checks and runtime-lab self-tests (114) on 3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42. |
| frozen native block s18-freeze1 via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 2.5 h | 17 scenarios x FA/CotW on 9dd4f75 (product identical to 3aa7e1b). 10 pass on both; 7 fail on both with the dispositions in docs/evidence/s18/README.md (not shown, setup, game cutscene, stale or previously blocked harness cells). Owner profile restored on every run. |
| cold-load save pairs s17-save-passage and s17-save-fight (write, then read in a fresh process) on 9dd4f75, both stacks | no | pass | about 30 min | Cold load (s18-freeze1-saves, same DLL): the Sprint 17 passage and real-time-fight save pairs, writer then a cold reader in a fresh process, pass on both stacks (FA 20261227T200909Z/201023Z and 201128Z/201254Z; CotW 201334Z/201512Z and 201621Z/201811Z), owner profile unchanged on all eight. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
