<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r03-request part=1/1 sha256=bb3b3baef97d428edaa3167ccfed816293739a37ba1963453c20a8ab70fd488a -->
### Claude — review request — round 3 — candidate `756d5a0cbc`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r03-dde743` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `756d5a0cbc5c44176ead7b4418ae7b80fc776d3c` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 30 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Round 3 of checkpoint freeze-2: corrections for R2-F1 to F12 and the owner's second-freeze amendments (Pro 1-4; R29 (b) and Q4 (b), amendments revision 3). Commits 441176f, 2dc7c88, 97396fc, 80a3eb7, 79885fa, 42da1e6, 756d5a0. Three targeted native blocks on both stacks (Flight alone, and with Call of the Wild), each read in FREEZE-2.md: s17-r2a (2dc7c88), s17-r2b (97396fc), s17-r2c (80a3eb7), every run ID listed. Product changes: the native placement ray is predicted again before travel and before a shifted write (F1); a confirmation during a route search approves what the preview last rendered, the same question for pad and mouse (Pro 1); a confirmed click's search is asked again for as long as an untaken request is repeated, after s17-r2a's lost confirmation (F7); the party AI's own command no longer recovers the destination input (F9, the lost Ctrl climb); the passage planner leads a descent by the flyer's trailing height, which s17-r2b measured at the arch (the arch turn then passes on both stacks, Wings and spell, in s17-r2c, the first reading with Call of the Wild); Q4 (b): ProgressCharge.StoppingAllowance is the only widening of paid-not-above-quote, and CONTROLS says it in one sentence. Lab changes: the moving climb handoff rule now requires the four heights equal with the pilot off, because with the pilot off a first click's terms hold the climb (RouteWindow.Offer, added in 84b88e17 after the rule); re-read offline from the retained records, all four pilot-off spell runs of s17-r2b and s17-r2c pass it. Still failing, with diagnosis: the Wings inTime sample fails the lab's 'quote = walk + 2 within 0.2 m' by 0.42-0.54 m because the walked time includes the old order's 0.122 m stopping overrun out and back and the climb's slant; the charge equals the quote; the rule is unchanged, so the scenario still fails it. F7's reading: on Flight alone a return clicked on the searching cue 0.035 s after the last allowed offer was not held (the outbound had ended, so the offer's moving owner was gone), searched at once, the terms (8.03 m at the press, 8.20 m after) were shown again, and the confirmation carried it out at the quote; the harness check reads it as failed because it expects a hold for a still-moving owner; with Call of the Wild no searching cue came. A held click for a live owner has no native reading (offline HeldOfferTests and MovingPreviewTests only). Blocked after two attempts, no third attempt: walker stop (no fight began), knock-out in combat (the fight ends within the cell's wait), fallen wing hit, gather exit click, attack moving and attack weapon (the game's cutscene mode, unexplained), attack spent (the spending orders stopped at the explicit preview's first click, a harness fault). attack five-foot step passes on Flight alone; with Call of the Wild not shown, one attempt left. F12: the private handoff's inventory (bytes, SHA-256, sections) and the R50 dispositions are in FREEZE-2.md; the handoff itself stays outside the repository. Self-review: inspected the product diff since c078fb4 (FloorProbe, FlightAim, HeldOffer, AimPlan, PassagePlanner, ProgressCharge, FlightDestinations, FlightPadDestinations), the lab rule change and its self-test, and each new FREEZE-2 statement against the run records. Corrected: the Q4 allowance figures I first wrote (0.1/0.15 m; the rule gives 0.15 m on Wings and 0.30 m on the spell); r2b's text that the inTime quote was over walk + 2 (it is under); CONTROLS and StoppingAllowance's summary claimed the game charges a walker's stop the same way, which the blocked walker cell did not show (both removed). Limits: no native run on 79885fa, 42da1e6 or 756d5a0 (a lab rule, comments and documents after 80a3eb7); the moving pad, lockout 'taken', R35, R37, R42 and the S17-2 saves remain open; items 3-9 are not met.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 835 behaviour, 7 build-input and 111 runtime-lab self-tests on 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c. |
| Guarded native blocks through the lab batch (scripts/runtime), both stacks: s17-r2a, s17-r2b, s17-r2c | no | fail | about 6 h in all (2026-12-26 04:30 to 10:10 UTC) | On 2dc7c88e, 97396fc5 and 80a3eb79; per-scenario results, run IDs and diagnoses in docs/evidence/s17/FREEZE-2.md. Scenarios still failing and cells blocked are listed there. Copy restored and the protected inventory unchanged after every run; no physical input. Not run on 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c (a lab rule, comments and documents since 80a3eb79). |
| Offline re-read of retained records under the corrected handoff rule (Get-DirectMovementProblems, read-only) | no | pass | under 1 min | The four pilot-off spell runs of s17-r2b and s17-r2c report no problem; the two Wings runs of s17-r2c still fail the inTime rule (kept). |
| Test-NativePreflight.ps1, both stacks, before each block | no | pass | under 1 min | No-launch preflight; Flight alone and Call of the Wild. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Native/FloorProbe.cs:60-64 (R2-F1) — The placement ray's prediction, used by Route and Shift.
- `source` docs/evidence/s17/FREEZE-2.md:259-261 (R2-F1) — The native placement cell's reading on both stacks.
- `source` docs/evidence/s17/FREEZE-2.md:262-265 (R2-F2, R2-F10) — The pilot-on sill at the limit and the held second click, s17-r2a.
- `source` tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:279 (R2-F2) — The sill's precondition.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:205-208 (R2-F3) — The recheck property over accepted planned courses.
- `source` docs/evidence/s17/FREEZE-2.md:219-224 (R2-F3) — Quote cost and before-and-after cap counts.
- `source` tools/RuntimeHarness/AttackComparison.cs:81 (R2-F4) — The comparison that needs a complete walker reference.
- `source` docs/evidence/s17/FREEZE-2.md:266-274 (R2-F4, R2-F5) — Per-direction comparison against the walker.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:413-414 (R2-F5) — The 3D distance correction.
- `source` tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:354-356 (R2-F6) — The five-foot step through the game's own step.
- `source` docs/evidence/s17/FREEZE-2.md:449-454 (R2-F6) — s17-r2c attack cells and their blockers.
- `source` src/KingmakerFlight/Core/AimPlan.cs:167 (R2-F7) — The fix for s17-r2a's lost confirmation.
- `source` docs/evidence/s17/FREEZE-2.md:295-300 (R2-F7) — s17-r2a's pending-search click.
- `source` docs/evidence/s17/FREEZE-2.md:437-448 (R2-F7) — s17-r2c's pending-search click and its disposition.
- `source` tools/RuntimeHarness/RedirectScenario.cs:156-158 (R2-F7) — The pending sample's trigger.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:598-599 (R2-F8) — The arch turn's precondition.
- `source` src/KingmakerFlight/Core/PassagePlanner.cs:72 (R2-F8) — The descent lead by the flyer's speed.
- `source` docs/evidence/s17/FREEZE-2.md:422-424 (R2-F8) — The arch turn passing on both stacks.
- `source` tools/RuntimeHarness/PlaytestGatherScenario.cs:377-378 (R2-F8) — Gather judged only from a pointer click.
- `source` src/KingmakerFlight/Native/FlightAim.cs:512-516 (R2-F9) — The party AI's command no longer recovers the destination input.
- `source` docs/evidence/s17/FREEZE-2.md:206-210 (R2-F9) — Where the launch failures stop.
- `source` tools/RuntimeHarness/QualifyLifecycleScenario.cs:295-296 (R2-F10) — The stricter knock-out predicate.
- `source` tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:359-360 (R2-F10) — The stricter held-landing predicate.
- `source` docs/evidence/s17/FREEZE-2.md:142-145 (R2-F11) — Cells without a reading and their preconditions.
- `source` docs/evidence/s17/FREEZE-2.md:158-161 (R2-F11) — Reversal verdicts by run.
- `source` scripts/runtime/FlightLab.Common.ps1:4341-4342 (R2-F11) — The pilot-dependent handoff rule.
- `source` docs/evidence/s17/FREEZE-2.md:427-431 (R2-F11) — The offline re-read under the corrected rule.
- `source` docs/evidence/s17/FREEZE-2.md:431-436 (R2-F11) — The inTime rule's failure diagnosed.
- `source` docs/evidence/s17/FREEZE-2.md:458-467 (R2-F12) — The private handoff's inventory and sections.
- `source` docs/evidence/s17/FREEZE-2.md:483-485 (R2-F12, R2-F10) — R50 dispositions with reasons.

**Evidence delta (cited before (not new)):**
- `gate` test (R2-F1, R2-F10, R2-F11, R2-F12, R2-F2, R2-F3, R2-F4, R2-F5, R2-F6, R2-F7, R2-F8, R2-F9) — The required gate passes on the round-3 candidate.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R2-F1`, `R2-F10`, `R2-F11`, `R2-F12`, `R2-F2`, `R2-F3`, `R2-F4`, `R2-F5`, `R2-F6`, `R2-F7`, `R2-F8`, `R2-F9`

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
