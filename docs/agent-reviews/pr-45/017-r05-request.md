<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r05-request part=1/1 sha256=11fdc3f1bddff852cb22f7a19734c055c8dc04b6cafbf1da84adcaa836a1c75b -->
### Claude — review request — round 5 — candidate `17f51da094`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r05-1cb7cb` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `17f51da0945a46d787bf1716e2e0ba80e98b5d0a` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 30 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Round 5 of checkpoint freeze-2: corrections for Codex round 4's twelve open findings (R4-F1 new). Commits 7504bf4 (code) and 17f51da (evidence). Product: the committed order's own terms recorded at the commit (LastCommitted), a per-frame record of the last allowed rendering with its target, and one PressDecision used by the mouse's click and the pad's gate and confirmation; the gap-3 wing-hit rule moved to Core (RollsAtResolve). Harness: no lab selection anywhere on the arch's path (selection cleared, the game's own or the pointer's, actor and turn at every press); the sill reads the flight's binding (token, bound buff, owner, active) at the turn, the order and any confirmation; compared attack clicks are judged on their own command, a lawful approach and the set's Flight state, and the standard action's consumption is witnessed on the click's own turn; s16-attack-step-open runs the five-foot step alone; the walker control witnesses the stopping frame's debit frame by frame from the press; the pending sample measures from before the press against the committed terms with a rendering witness. Offline: the R44 property's in-flight recheck reads Trajectory.Forecast, accepted climb-backs counted; tests for the binding rule, the confirmation press, the comparison's new outcomes, the walker's stopping-frame fixtures, PressDecision on the review's sequences, the wing-hit rule and a small climb's residual (CONTROLS no longer promises exact payment). Evidence (read-only agents): five keyed skipped-check lists for the 24 frozen reversal runs, frozen and current replays separate (the current verifier needs a field the frozen records lack, said); every settlement component published; the untaken hold/expiry/resumption order cannot be established, so my earlier explanation is now a hypothesis and the strict rule still fails; the before-R44 cap count of 171 is supported by 16 retained runs (round 3 withdrew it wrongly), no before timing exists; exploration recheck, descent and landing deltas are 0 in 31 runs; the round-3 arch reading is withdrawn. Block s17-r5a on 7504bf4 (10 runs, no launch failure, gate 848/7/113): the arch turn with Wings passes on both stacks as a player's reading; the sill passes on both with the binding witnessed; the five-foot step alone passes on both; the attack repeat passes on Flight alone with the action consumed on the click's turn, and is not shown with Call of the Wild (the walker's enemy hidden from the pointer by terrain); the arch with the spell is not shown on both (turn passed). Self-review: inspected the product diff since c5f8491 (FlightAim LastCommitted and rendering record, PressDecision call sites in FlightAim, FlightDestinations, FlightPadDestinations, WingHits), each harness predicate against QualifyRules and the comparison, the lab validator change with its fixtures, and each new FREEZE-2 statement against the agents' extracts and the r5a records. Corrected during the round: a nullable target, a pad test that misused the sampler, two harness edits made while a gate ran (re-gated at the commit). Limits: the adapters' pointer and button plumbing stays native; the held click for a live owner, the walker's stop natively, the knock-out, the fallen wing hit, gather exit, the lockout and attack moving/spent/weapon remain blocked; the untaken drift and the inTime walk+2 rules still fail as diagnosed; no native run on 17f51da (documents only after 7504bf4); items 3-9 are not met.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 848 behaviour, 7 build-input and 113 runtime-lab self-tests on 17f51da0945a46d787bf1716e2e0ba80e98b5d0a. |
| Guarded native block s17-r5a through the lab batch (scripts/runtime), both stacks | no | fail | about 50 min (2026-12-26 13:12 to 14:02 UTC) | On 7504bf49: 10 runs, no launch failure; arch (Wings), passage turn and step pass on both stacks; attack repeat passes on Flight alone and is not shown with Call of the Wild; arch with the spell not shown on both. Copy restored, no leak, reservation released after every run. Not run on 17f51da0945a46d787bf1716e2e0ba80e98b5d0a (documents only since 7504bf49). |
| Read-only re-reading of retained records (two agents) | no | pass | about 15 min | Frozen and current validator replays of the 24 frozen reversal records; settlement components; exploration sill records before and after R44; nothing changed or launched. |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on 7504bf49; Flight alone and Call of the Wild. |

**Repair diagnosis for R2-F10**
- underlying blocker — The R48/R50 cells (lifecycle events, preconditions, the private handoff) were judged on readings taken before or after the event, or on counters and summaries, rather than on the state at the event itself; and the handoff's content was asserted, not bound to a receipt the reviewer can check.
- why repairs failed — Rounds 2-4 tightened each predicate locally (a counter, a later combat read, a section list) while the verdict still read state captured at another time or by another path (the landing counter 0.1 s before Stop, combat before the first hit, an available source instead of the bound one, a lab selection earlier on the path, handoff sections described rather than generated), so each review found the gap one step further on.
- required property — Every R48/R50 verdict is decided only from observations taken at the event (the live hold of the identified move in the Stop's frame, combat and stage at the decisive hit, the flight's binding at the order and any confirmation, the actor and turn at each press), by a pure rule with negative tests; and the handoff's dispositions are generated from the private files into a content-bound public receipt.
- changed approach — Event-time witnesses supplied by the product itself (HeldPassagesNow, the binding resolved through the source registry, LastCommitted, the rendering record) and judged by QualifyRules, a game-free rule file linked into the offline tests with the review's negative cases; the handoff section regenerated from the files (digests, the practice sheet's checks parsed, R50 reasons) instead of written by hand; native confirmation in blocks s17-r4a and s17-r5a.
- new evidence — QualifyRulesTests.TheSillReadsTheFlightsBindingNotAnAvailableSource and the confirmation-press cases of TheArchCreditsOnlyTheGamesOrThePointersSelectionAndThePointersClickAtThePress, WingHitRulesTests.AFlyerTheHitLeftDeadOrUnconsciousRollsNoCheck, all passing in the gate on 17f51da; block s17-r5a: the sill passes on both stacks with BuffWingsDraconicRed bound and active at the turn and the order, and the held second click passes again.

**Evidence delta (new since the previous review):**
- `source` docs/CONTROLS.md:264 (R4-F1) — The corrected sentence.
- `source` tests/KingmakerFlight.Tests/ProgressChargeTests.cs:93-99 (R4-F1) — A small climb's residual.
- `source` docs/evidence/s17/FREEZE-2.md:236-246 (R2-F3) — The before count and exploration deltas.
- `source` docs/evidence/s17/FREEZE-2.md:787-791 (R2-F4, R2-F5) — The s17-r5a reading.
- `source` tools/RuntimeHarness/ElevationScenario.cs:671-674 (R2-F6) — Its dispatch.
- `source` docs/evidence/s17/FREEZE-2.md:791-794 (R2-F6) — The s17-r5a reading.
- `source` src/KingmakerFlight/Native/FlightPadDestinations.cs:139 (R2-F7) — The pad's gate.
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:437 (R2-F7) — The pad's confirmation.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:612 (R2-F8) — Selection cleared first.
- `source` docs/evidence/s17/FREEZE-2.md:717-723 (R2-F8) — The withdrawal.
- `source` docs/evidence/s17/FREEZE-2.md:779-784 (R2-F8) — The s17-r5a reading.
- `source` docs/evidence/s17/FREEZE-2.md:670-696 (R2-F11) — Keyed skipped checks.
- `source` docs/evidence/s17/FREEZE-2.md:189 (R2-F11) — The moving-climb row.
- `source` docs/evidence/s17/FREEZE-2.md:839-845 (R2-F12) — The matrix rules' coverage.
- `source` src/KingmakerFlight/Core/WingHitRules.cs:43 (R2-F12) — Gap 3 in Core.
- `source` tests/KingmakerFlight.Tests/WingHitRulesTests.cs:37-42 (R2-F12) — Its test.
- `source` docs/evidence/s17/FREEZE-2.md:819-822 (R2-F12) — The practice sheet revised.
- `source` docs/evidence/s17/FREEZE-2.md:784-786 (R3-F5) — The s17-r5a reading.
- `source` docs/evidence/s17/FREEZE-2.md:698-724 (R3-F6) — Settlement and order of events.

**Evidence delta (cited before (not new)):**
- `gate` test (R2-F11, R2-F12, R2-F3, R2-F4, R2-F5, R2-F6, R2-F7, R2-F8, R3-F3, R3-F5, R3-F6, R4-F1) — The required gate passes on the round-5 candidate.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:264-272 (R2-F3) — The forecast recheck.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:255 (R2-F3) — Accepted climb-backs.
- `source` tools/RuntimeHarness/AttackComparison.cs:79 (R2-F4) — Cast needs the command.
- `source` tools/RuntimeHarness/AttackComparison.cs:130-131 (R2-F4) — Command and approach judged.
- `source` tests/KingmakerFlight.Tests/AttackComparisonTests.cs:61-67 (R2-F4) — The review's cases.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:305-308 (R2-F4) — The approach observed.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:430-439 (R2-F5) — The consumption witness.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:419 (R2-F5) — Read on the click's turn.
- `source` tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:32 (R2-F6) — The step alone.
- `source` scripts/runtime/FlightLab.Common.ps1:6209-6213 (R2-F6) — Its required checks.
- `source` src/KingmakerFlight/Native/FlightAim.cs:2411-2412 (R2-F7) — Committed terms.
- `source` src/KingmakerFlight/Native/FlightAim.cs:4188-4189 (R2-F7) — The rendering record.
- `source` src/KingmakerFlight/Core/HeldOffer.cs:31-35 (R2-F7) — The shared decision.
- `source` tests/KingmakerFlight.Tests/HeldOfferTests.cs:139-144 (R2-F7) — Its sequences.
- `source` tools/RuntimeHarness/RedirectScenario.cs:203-205 (R2-F7) — Accounting from before the press.
- `source` tools/RuntimeHarness/RedirectScenario.cs:166-168 (R2-F7) — The rendering witness.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:553-554 (R2-F8) — No lab selection.
- `source` tests/KingmakerFlight.Tests/QualifyRulesTests.cs:16-17 (R2-F8) — The confirmation press.
- `source` tools/RuntimeHarness/WalkerStopScenario.cs:101-103 (R3-F3) — The unobserved interval.
- `source` tools/RuntimeHarness/WalkerStopScenario.cs:116-120 (R3-F3) — The stopping frame's debit.
- `source` scripts/runtime/FlightLab.Common.ps1:4009-4015 (R3-F3) — The validator's terms.
- `source` tests/runtime/Test-RuntimeLab.ps1:4005-4011 (R3-F3) — The fixtures.
- `source` tools/RuntimeHarness/QualifyRules.cs:34-35 (R3-F5) — The binding rule.
- `source` tests/KingmakerFlight.Tests/QualifyRulesTests.cs:54-60 (R3-F5) — An available source rejected.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:220-232 (R3-F5) — The binding read.
- `source` tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:279-281 (R3-F5) — At the turn.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R2-F11`, `R2-F12`, `R2-F3`, `R2-F4`, `R2-F5`, `R2-F6`, `R2-F7`, `R2-F8`, `R3-F3`, `R3-F5`, `R3-F6`, `R4-F1`

**Owner amendments to the mission — revision 3, captured-source sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.** Applied by the owner with `resume --amend-mission`; each owner message is preserved verbatim, in order. The effective task is the original mission plus these amendments. The reported work comes from a developer invocation whose input included them, and the reviewer of this round receives a byte-exact copy of the captured document. Public rendering after the controller's standard sanitization; the digest identifies the private captured bytes, which this rendering can differ from.

```text
# Owner amendments to the mission

Cumulative record kept by the agent-review controller. Each owner message below was applied by the owner through `resume --amend-mission` and is preserved verbatim, in order, between its labeled marker lines. Later amendments supersede conflicting earlier requirements; requirements they do not change still apply.

----- BEGIN OWNER AMENDMENT 1 (captured 2026-12-26T04:28:39Z; message sha256 0cd4175ff5405b2d1acddd07c3eae6661115adf8c2f76b0a183ef25c04828a2b) -----
# Owner update of 2026-12-26 (Howie)

Howie's own words:

> I approved the Codex sandbox, resume the review. Also I had Pro take a look at things as well as it could see. Here is the review, bearing in mind not everything you've done is pushed. Thank you Claude.

The review he relayed, verbatim:

# Kingmaker Flight · Sprint 17 · Second freeze review

**Disposition — changes requested on [draft #45](https://github.com/howardreith/KingmakerFlight/pull/45).** Keep the completed runs and work forward. The most useful next work is a targeted input fix and two repairs to the test harness. A fourth finding concerns how the published results can be checked.

Reviewed `c078fb430c8aad717f45ef8d2985a3bf55ae3463` against the [freeze-2 review request](https://github.com/howardreith/KingmakerFlight/pull/45#issuecomment-8082267365). The native results belong to `f5477ae`. The head also includes evidence, a diagnostic change and a comment correction. This is a read-only review of the published code and records, with an independent count and a small reproduction of the attack predicate. I did not run Kingmaker, the Windows gate or the private verifier. The [blocked round](https://github.com/howardreith/KingmakerFlight/pull/45#issuecomment-8082400434) inspected no source. This review leaves the controller’s checkpoint in place.

## 1 · High · R46 can still lose a confirmation

**Gamepad.** Show an allowed offer on a moving flyer, hold the target still, then let movement cause a fresh search. Let the neutral cue persist for at least one frame. With the stick centered, press A/Cross once 0.2 s after the last green offer. The [pad adapter](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightPadDestinations.cs#L136-L137) supplies only the current quote’s eligibility. The [button condition](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Core/PadDestinationInput.cs#L43-L48) drops the press. By the time [the route check](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightAim.cs#L1056-L1078) runs, there is no confirmation to test against the [half-second rule](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Core/AimPlan.cs#L428-L438). This can happen even when the route and price are unchanged. It is distinct from the existing moving-pad case in which no preview ever appears.

**Mouse.** Show the same green offer followed by a pending frame. Let the [route callback](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightAim.cs#L1510-L1515) finish before the next click, without another draw. The last displayed quote is still neutral, but [HoldForSearch](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightAim.cs#L1125-L1132) now sees a completed route. The [click](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightDestinations.cs#L427-L445) loses the old approval and [a priced move can demand another click](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightDestinations.cs#L489-L499). This is a source-level timing case to reproduce.

**Correction.** Capture the last rendered cue and the eligible offer before calling Draw or replacing route data. Let the pad and mouse ask the same side-effect-free eligibility question. Consume once on a fresh press. Preserve the target, altitude, flight, owner, turn, route, movement and risk checks. Never accept a price the player has not seen. A new edit, explicit refusal, Stop, changed owner or stale offer cannot reuse the old approval.

**Tests.** Drive both adapters. Move the callback from just before the press to just after it. Press on the second pending frame and on each side of 0.5 s. An unchanged permitted order should commit once. A higher price or changed risk needs fresh approval. An expired search, new edit or cancellation must never spend, roll or renew the hold. Check for duplicate actions with the button held. An isolated test of the time predicate misses the input failure.

## 2 · High · R45 can pass with zero meaningful attack comparisons

The [comparison](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/QualifyAttackRepeatScenario.cs#L277-L308) skips absent clicks and directions where the disabled walker did not cast. One shown airborne row out of 20 meets the threshold. The grounded and high checks each accept one out of five. The [outer verifier](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/scripts/runtime/FlightLab.Common.ps1#L7192-L7206) counts the summary checks.

I evaluated the predicate with the walker casting in directions 0–3 and missing in direction 4. Mark 19 flyer attempts unshown. Give the sole shown attempt index 4 and zero casts. The walker is complete, the airborne threshold passes, and the list of missed positive comparisons is empty. The open check passes with zero positive comparisons. Restoring a single failed comparison in direction 0 makes it fail. This demonstrates a weakness in the test. The published records do not establish that any actual run used those inputs.

**Correction.** Assert Flight is disabled before the reference. Verify the intended target under the pointer, for example with [the existing hit test](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/PlayerPointer.cs#L56-L75). Compare the intended spell, target, approach and cast outcome. The [current counter](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/PlaytestAttackScenario.cs#L47-L52) includes other spells and failed casts. Separate a cast attempt from its result and from a hit roll. Count every expected direction and repeat, including the controls. Report incomplete or all-negative controls as unshown. Publish the per-direction totals on both stacks. Test missing records, all-negative controls, wrong enemy, wrong spell and an active reference.

The [moving and spent tests](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/PlaytestAttackCellsScenario.cs#L124-L135) still call a unit handler directly. Keep both failures open. Use the same player-pointer path with a matched Flight-disabled walker before attributing either failure to Flight. For the 3 m control, [the recorded −3 modifier](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/docs/evidence/s17/README.md#L205-L210) makes DC 20 unreachable. Use a lawful setup that can reach the required height.

## 3 · Medium · R44’s pilot-on doorway setup defeats itself

The [acting-turn test](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/PlaytestPassageTurnScenario.cs#L234-L243) calls [PlaytestSill](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/PlaytestIndoorScenario.cs#L196-L224), which asks to turn off the pilot and ignores the result. [Flight refuses the switch](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightApi.cs#L1410-L1429) in combat and while anyone is airborne. The later request to enable an already-enabled pilot can return success without changing anything. The test records the height it reached as the ceiling and records a requested setting as true.

Keep the pilot enabled. Use a suitable legitimate flyer or establish the required height legally before combat. Verify the actual pilot state, local limit, height, source, acting turn and movement before the order. A missing prerequisite is unshown. Preserve the six successful pilot-off readings. The intermittent surprise-round startup is a separate problem. Respect the existing limit on repeat attempts.

## 4 · Medium · Make the gate verdict traceable to the run

I counted 260 distinct IDs in the [published table](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/docs/evidence/s17/FREEZE-2.md#L109). Fourteen launches failed before a verdict. The 246 completed runs break down as follows.

| Pass | Table pass | Table fail | Unshown | Gate pass | Gate fail |
|---|---:|---:|---:|---:|---:|
| 1 | 53 | 21 | 8 | 45 | 37 |
| 2 | 52 | 22 | 8 | 46 | 36 |
| 3 | 52 | 22 | 8 | 46 | 36 |
| Total | 157 | 65 | 24 | 137 | 109 |

The [summary explains the difference](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/docs/evidence/s17/FREEZE-2.md#L23-L36). Twenty more entries say pass in the table than passed the gate. For each reversal ID show the harness outcome, gate outcome, first failing rule, values and any checks skipped after a failure. The [inTime check](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/scripts/runtime/FlightLab.Common.ps1#L4242-L4283) can throw before the other samples are checked. Reconcile retained receipts offline first.

Keep the following measurements separate.

- **Q4** concerns 15 of 24 reversals charged 0.01–0.18 m over the approved price. Preserve the existing ceiling and await the owner’s decision.
- In six Wings samples, the native return quote was 0.34–0.41 m **higher** than measured walking plus climbing. The [record](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/tools/RuntimeHarness/RedirectScenario.cs#L235-L249) uses native movement time. Capture the return’s own settlement, confirmed walk, any separately paid distance and balances before and after. [RetireCourse](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/src/KingmakerFlight/Native/FlightDestinations.cs#L556-L576) clears the native walk and returns before the agent stop when no Flight leg exists. Trace the first movement after handoff. The cause remains unproven. Preserve late and untaken resumption.

## Continuation for Claude

Resume the existing enrollment at the requested snapshot once the sandbox is available. Preserve local commits `9da967b`, `c140415` and `e4f55a6` separately. Keep the existing review and push process. Reproduce the input and comparison cases first, make focused corrections, then run the affected checks on Flight alone and with Call of the Wild within the current mission rules. Preserve the original three passes and clearly label newer evidence. Keep R29 and Q4 with Howie. No relaxation of save protection, movement accounting or acceptance criteria.

The checkpoint explicitly defers S17-2, S17-3 and S17-4. Review the new work at its own SHA. For controller passage retain the intended back-room location, independent cursor error, doorway crossing and final error. For disable record the active override before disable, its removal, absence of later actions and successful re-enable. Keep the lockout and teleport pin gaps visible. Keep the guarded save-trial expansion behind its reviewed round. Static doorway success does not resolve moving redirection.

The [current status](https://github.com/howardreith/KingmakerFlight/blob/c078fb430c8aad717f45ef8d2985a3bf55ae3463/docs/evidence/s17/FREEZE-2.md#L46-L55) remains items 1, 2 and 10 within their tested scope. Keep items 3–9 open. Preserve the mixed-party shortfall of up to 3.29 m and the failure to acquire a route during moving controller travel as separate player-facing defects. Leave the PR in draft.
----- END OWNER AMENDMENT 1 -----

----- BEGIN OWNER AMENDMENT 2 (captured 2026-12-26T07:10:10Z; message sha256 10756358c09292bba1fd4c09d53cf0ee640d5057e8c257c5f714be017c026883) -----
# Owner decision of 2026-12-26 (Howie)

Howie's own words:

> For R29 I choose A. For Q4 I choose b.

Context, as the handoff put the two questions to him (unchanged):

- R29, the preflight rule relaxed in eef2e94 (an empty run folder no longer blocks the next run). (a) Keep eef2e94.
  (b) The stricter form with a launcher "never staged" receipt. Chosen: (a). The guard scripts stay as they are.
- Q4, a level order's arrival overrun (a combat reversal charged a little over its quote). (a) Quote the expected
  stopping overrun into every level price. (b) Keep the quote; the player can be charged a few centimetres over it on
  arrival; the validator's paid-not-above-quote term is widened by the rule that already exists (ProgressCharge.cs),
  not a new number; the player documents say in one sentence that the game counts its stopping frame, as it does for a
  walker, shown once with a walker and Flight disabled. Chosen: (b).
----- END OWNER AMENDMENT 2 -----

----- BEGIN OWNER AMENDMENT 3 (captured 2026-12-26T07:10:30Z; message sha256 d54114502b958d534ae35abdada8bbd1be9c6cd4809f245f9bdb89504bdb38f8) -----
# Owner decision of 2026-12-26, revised (Howie)

Howie's own words, a few minutes after the decision saved before this one:

> Actually, change R29 to b. That is fine.

So: R29 (b), the stricter form: when the launcher stops before staging, it writes the same "never staged" receipt the
recovery shortcut writes today (after checking that the copy is unstaged and no launch was recorded), and the preflight
goes back to requiring a summary or a receipt. Q4 stays (b) as decided before.
----- END OWNER AMENDMENT 3 -----
```

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
