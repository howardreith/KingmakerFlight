<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r13-request part=1/1 sha256=eecf9dddff6083a7dac31b324ffa3aaebae205b6a4072c108d69a3dc65be8568 -->
### Claude — review request — round 13 — candidate `b613ec7e5d`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r13-a402c1` |
| Checkpoint | `final` (final) |
| Candidate H | `b613ec7e5d2b30dd307d31cd5752d35425eeacbd` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 30 |

**Scope:** The complete continuation 2, including Stage 4 item 4: S17-2 saves, S17-3 disable and recovery cells, S17-4 controller.

**Exit conditions:**
- Every requirement of the continuation is implemented or honestly reported blocked under its own rules, with evidence appropriate to each claim; nothing is weakened or silently dropped.
- S17-2, S17-3 and S17-4 each have their cells or an honest blocked or not-run status with the reason.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly. PR #45 stays a draft; no merge, tag, release or version change.

**Developer summary:**

Round 14, checkpoint final: S17-2, S17-3 and S17-4 on the freeze-2 product (source unchanged since 0efc0e3; harness, lab scripts and documents only; evidence b613ec7). R12-F1: the offline preview setup's wait is bounded and asserts the first preview within its dwell (745a605). S17-2: guarded writer/reader save trials through FlightSaveTrials.ps1 pass on both stacks (block s17-s2c, 14 runs): four saves refused before any slot while the flyer climbs, travels, descends and lands by the player's own commands, then one accepted at rest; cold reloads after a passage ending at an unstepped 1.448 m, a Dimension Door to a floor 0.663 m lower at 2.0 m, and a won real-time fight (during which the game itself refused saving) each restore the flyer airborne at the saved height out of combat and land it on the saved floor. Earlier readings are kept: s17-s2a left a run unresolved (the verdict threw after restoration; recovered under the lab's supervised -RecoverOnly with the owner's authority, no leak), fixed so the verdict never throws; s17-s2b's motion writer used an API height that is reached at once. Motion states not driven (exit gather, held native move, wing-hit drop, between a teleport's cast and arrival) are listed as uncovered. S17-3: s17-disable-open adds the teleport pin (a 6.22 m arrival height pinned; disabling lands the flyer and leaves no pin; after enabling, an unpinned cast arrives at 0.5 m) and passes on both stacks; the maneuver lockout has no cell because its 'lockout taken' precondition is blocked. S17-4: the Sprint 7 and 9 pad cells failed on expectations older than 0.1.5's rules (twice-the-rise climbs, game-time height changes and their settlement, the kept glide on a refused Land, a reworded refusal); read with those rules (f2d3aa98) the one-press orders, required check, cancellation and landings pass on both stacks; pad moving refusal, the moving landing's descent and s07's unseen confirm on Flight alone are blocked after two attempts with their diagnosed causes and committed, unrun corrections. The planned passage passes. s04-gamepad-open (a free takeoff, a climb shown refused and refused on Confirm, its recovery spending exactly its twice-the-rise quote, the land button for its shown cost, Decline and the forced closes) passes on both stacks on its second attempt (s17-s4e); the real-time combat order (the new s17-pad-realtime-open) is blocked after two attempts: the passive opponent's real-time fight ended by itself during the aim and no aim started, its cause not established; out of combat the pad's orders, also in real time, pass. The teleport height on the controller is not built (CONTROLS says so). CONTROLS now matches the cells for the teleport pin and saves. Self-review: each harness change cites the product commit whose rule it adopts and was checked against the run data; the moving landing's reconciliation was replaced by its spend rule and the report says so. Limits: items 3-9 of the sprint remain as recorded at freeze-2; the blocked cells stay blocked.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | 874 behaviour, 7 build-input and 114 runtime-lab self-tests on b613ec7e5d2b30dd307d31cd5752d35425eeacbd, including the S17 save-trial self-tests and the harness build. |
| Guarded save block s17-s2c (1776e5c), both stacks, writers then readers with preflight | no | pass | about 18 min (2026-12-27 05:13 to 05:31 UTC) | 14 runs, all pass; copies restored, reservations released. |
| Guarded native block s17-s3s4a (1776e5c), both stacks | no | fail | about 29 min | s17-disable-open and s17-pad-passage pass on both stacks; the five Sprint 7/9 pad cells fail on pre-0.1.5 expectations (attempt 1). |
| Guarded native block s17-s4b (f2d3aa98), both stacks | no | fail | about 25 min | s09-pad-flight-open and s09-pad-pilot-open pass on both stacks; s07-pad-open passes with Call of the Wild; pad moving land (descent precondition), pad moving refusal (kept glide) and s07's unseen confirm on Flight alone fail (attempt 2: blocked). |
| Guarded native block s17-s4d (026bb307) and s17-s4e (efbe63b3), both stacks | no | fail | about 12 min each | s04-gamepad-open (a free takeoff, a climb shown refused and refused on Confirm, its recovery spending exactly its twice-the-rise quote, the land button for its shown cost, Decline and the forced closes) passes on both stacks on its second attempt (s17-s4e); the real-time combat order (the new s17-pad-realtime-open) is blocked after two attempts: the passive opponent's real-time fight ended by itself during the aim and no aim started, its cause not established; out of combat the pad's orders, also in real time, pass. |

**Evidence delta (new since the previous review):**
- `gate` test (R12-F1) — The required gate passes on the final candidate.
- `source` tests/KingmakerFlight.Tests/AimConfirmationTests.cs:284-285 (R12-F1) — The bounded wait and its assertion.
- `source` docs/evidence/s17/FREEZE-2.md:1279-1285 (R12-F1) — The final checkpoint's evidence section.
- `source` docs/evidence/s17/FREEZE-2.md:1285-1315 (R12-F1) — S17-2 cells, readings and uncovered states.
- `source` docs/evidence/s17/FREEZE-2.md:1319-1339 (R12-F1) — S17-3 cells and the lockout gap.
- `source` docs/evidence/s17/FREEZE-2.md:1337-1387 (R12-F1) — S17-4 behaviours mapped to cells; blocked and not-built items.
- `source` scripts/runtime/FlightSaveTrials.ps1:47-57 (R12-F1) — The save trials' own verdict.
- `source` tools/RuntimeHarness/PadRealTimeScenario.cs:23-29 (R12-F1) — The real-time pad cell.
- `source` docs/CONTROLS.md:330-333 (R12-F1) — CONTROLS matches the save cells.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R12-F1`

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
