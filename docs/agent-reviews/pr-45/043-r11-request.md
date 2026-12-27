<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r11-request part=1/1 sha256=e6393ab2f834c7ac26039a50e95f23d94fa0ba9a41ed61889c52516fe0f0ac47 -->
### Claude — review request — round 11 — candidate `b5fb4e5b75`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r11-4af696` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 11 of 30 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Round 12 of checkpoint freeze-2, after the owner's decision on R2-F7 (authorize further native attempts to diagnose and qualify the device-level extraction); twenty-three findings verified, R2-F7 the last. Diagnosis: the round-10 regression was the lab's pointer, not the extraction. The game's own turn-based click walks only along the path its path display computed, and two game methods drop that path while PointerController.InGui is true (PathVisualizer.Update clears it, TurnController.Tick skips the prediction); InGui reads the real mouse, which rested over the turn-based action bar from about 20:00 UTC, while the lab read its scripted pointer as world-only only inside the pointer tick. Recorded at the click on both products (s17-r12a to s17-r12c): InGui true, no path, the flyer's own idle turn; f1a3cb9's product made no move either. Harness fix ef43dfe (those two methods read the scripted pointer while it is scripted); with it f1a3cb9's product passes the Wings turn's checks again (s17-r12d). The extraction is back (4045faa, source identical to 86aa5a2): Core AimConfirmation holds the rendered and last allowed offer, the route state, the press's one reading, the pad's frame and unapproved answer, the mouse's click, pending frame and preview, the decision and the timeout; FlightAim.Poll and FlightDestinations call it with the game behind IAimWorld. AimConfirmationTests drive both devices frame by frame through that handling against a fake game (scheduled callbacks, replaced answers discarded, a changeable owner, counted effects) across the requested cases. Natively (s17-r12e, both stacks) both Wings turns, the turn sill, real time and the pad's passage pass; the timeout variant fails only the lab's known inTime walk+2 rule; the indoor arch turn was not shown (the kobold took the turn). Self-review: re-read the extraction against f1a3cb9 (each moved branch and its order, the timeout's quote after its route is cleared, null-safe route copies; the dispatch now reads the height at dispatch, after the roll, which does not move the flyer), the harness fix's scope (only while scripted, unpatched at cleanup), each new FREEZE-2 statement against the records, and ran the gate. Limits: the fake's counts are not the game's; the live-owner pending click and the other exhausted cells stay blocked; items 3-9 are not met; earlier turn-based native walks depended on where the real mouse rested.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 871 behaviour, 7 build-input and 113 runtime-lab self-tests on b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f. |
| Guarded native blocks s17-r12a, s17-r12b, s17-r12c through the lab batch (scripts/runtime) | no | fail | about 25 min (2026-12-27 01:00 to 01:25 UTC) | Diagnostic: the Wings turn without the pending sample on the extraction (both stacks, then Flight alone) and on f1a3cb9's product (Flight alone), before the harness fix; the outbound click made no move on both, recorded with InGui true over the action bar. Copy restored and reservation released after every run. |
| Guarded native block s17-r12d (ef43dfe: harness fix, f1a3cb9's product), Flight alone | no | fail | about 4 min (01:31 UTC) | Every harness check of the Wings turn passes again; the verdict fails only the lab's known inTime walk+2 rule. Control for the harness fix, not evidence for b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f's product. |
| Guarded native block s17-r12e (4045faa), both stacks, with no-launch preflight on both stacks | no | fail | about 32 min (01:40 to 02:12 UTC) | On 4045faa (product identical to b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f): 12 runs, no launch failure; the pilot-on Wings turn, the turn sill, real time and the pad's passage pass on both stacks; the Wings turn without the pending sample passes every harness check and fails only the inTime walk+2 rule; the indoor arch turn was not shown on both stacks (the kobold took the turn after the climb). Copy restored and reservation released after every run. |

**Repair diagnosis for R2-F10**
- underlying blocker — Both devices' confirmation handling lived in the game-bound adapters, so offline tests could only feed extracted pieces in an order they supplied; the device-level extraction that removed this looked natively regressed in round 10.
- why repairs failed — Rounds 6 to 9 extracted decisions and then the wait and decision, leaving the press, preview, redirect and invalidation handling in the adapters; the round-10 extraction was withdrawn because the Wings turn's outbound click made no move, a cause not found in two attempts.
- required property — One Core routine is each device's production handling, tests drive it frame by frame as the adapters do, and it is qualified natively with the lab reading the game as a player would.
- changed approach — With the owner's authorization, read the game's turn-based click state at the failing click: the real mouse over the action bar made InGui true, so the game dropped its path; f1a3cb9's product failed the same way. Fixed the lab's pointer (ef43dfe) and restored the extraction unchanged (4045faa).
- new evidence — s17-r12a to s17-r12c (the reading on both products), s17-r12d (the fix restores f1a3cb9's cell), s17-r12e (the extraction passes the Wings turns, sill, real time and pad passage on both stacks) and AimConfirmationTests.

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Core/AimConfirmation.cs:70-74 (R2-F7) — The shared confirmation.
- `source` src/KingmakerFlight/Core/AimConfirmation.cs:192-195 (R2-F7) — The pad's frame.
- `source` src/KingmakerFlight/Core/AimConfirmation.cs:328-331 (R2-F7) — The mouse's click.
- `source` src/KingmakerFlight/Core/AimConfirmation.cs:374-377 (R2-F7) — The mouse's pending frame.
- `source` src/KingmakerFlight/Native/FlightAim.cs:973-974 (R2-F7) — Called by the pad's poll.
- `source` src/KingmakerFlight/Native/FlightAim.cs:1066-1078 (R2-F7) — The game side.
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:434 (R2-F7) — Called by the mouse's click.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:171-178 (R2-F7) — The pad's frame as its adapter runs it.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:181-191 (R2-F7) — The mouse's frame as its adapter runs it.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:224-244 (R2-F7) — Second searching frame.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:245-271 (R2-F7) — Either side of 0.5 s.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:272-318 (R2-F7) — Answer timing and a different route.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:328-348 (R2-F7) — Terms; no approval reuse.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:374-428 (R2-F7) — Invalidations.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:429-453 (R2-F7) — Edits and second presses.
- `source` tools/RuntimeHarness/DirectVerticalScenario.cs:86-98 (R2-F7) — The lab's pointer fix.
- `source` tools/RuntimeHarness/RedirectScenario.cs:21-51 (R2-F7) — The reading that found it.
- `source` docs/evidence/s17/FREEZE-2.md:1131-1181 (R2-F7) — Cause, fix, extraction, coverage.
- `source` docs/evidence/s17/FREEZE-2.md:1189-1211 (R2-F7) — The qualifying block.
- `source` docs/evidence/s17/FREEZE-2.md:1089-1090 (R2-F7) — Round 10 corrected in place.

**Evidence delta (cited before (not new)):**
- `gate` test (R2-F7) — The required gate, including AimConfirmationTests, passes on the round-12 candidate.
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:450 (R2-F7) — And its pending frame.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R2-F7`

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
