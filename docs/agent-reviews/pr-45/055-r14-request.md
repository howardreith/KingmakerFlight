<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r14-request part=1/1 sha256=087c228efd93a136dc6facb5dd859c41ffa64aa616bc78baed235b24dc19084a -->
### Claude — review request — round 14 — candidate `a6b4166b07`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r14-425b6b` |
| Checkpoint | `final` (final) |
| Candidate H | `a6b4166b078a404a3f54017f4acbfd44358697c0` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 30 |

**Scope:** The complete continuation 2, including Stage 4 item 4: S17-2 saves, S17-3 disable and recovery cells, S17-4 controller.

**Exit conditions:**
- Every requirement of the continuation is implemented or honestly reported blocked under its own rules, with evidence appropriate to each claim; nothing is weakened or silently dropped.
- S17-2, S17-3 and S17-4 each have their cells or an honest blocked or not-run status with the reason.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly. PR #45 stays a draft; no merge, tag, release or version change.

**Developer summary:**

Round 15, checkpoint final: corrections for Codex round 14 (R13-F1..F7); code 1b24df0 and 007522c, evidence a6b4166; product source unchanged since 0efc0e3. R13-F7: a failed save transfer or unconfirmed release now sets outcome=fail with passed=false (Add-VerdictProblem), with self-tests from a passing preliminary verdict and unchanged clean-pass and unshown cases. R13-F4: the teleport save writer and its verdict judge the floor reached (the saved snapshot's support, and an observed arrival support) against the start and intended floors; an offline case with the target on another level but arrival on the original fails; the three retained teleport writers re-judged under the new rule pass (saved support 0.189 m = target, 0.664 m from the start floor). R13-F1: the moving landing keeps every settlement line and judges both accounts with MovingLandLedger (one glide and one landing account in order, no residual, the glide's walk equal to the game's walk debit, the landing at its shown price, the whole debit explained to 2 mm), tested offline with missing, duplicate, residual and 0.10 m unexplained-debit cases; the retained readings lack the glide account, so the ledger is not shown and the ascent's earlier passes are withdrawn; the cell stays blocked. R13-F2: DisableVerdicts judges the paced order (override before and removed, no movement while disabled, no flight leg or move command left, a working takeoff) and the teleport pin (pinned mode at disable, gone while disabled and after enabling, read before cleanup, then a successful cast at its point at the flyer's height, not the pin), with offline negatives for a failed cast and an order continuing after disable. R13-F3: the pad passage records the game's cursor floor point independently of Flight's snapped point and the flyer's doorway crossing (DoorwayCrossing), tested offline against a cursor miss and a path round another opening. Natively the corrected cells ran as new versions with two attempts each (s17-r14a on 1b24df0, s17-r14b on 007522c, both stacks): the teleport pin passed the new rule in both blocks; the paced order failed attempt 1 because raw movement could not tell the interrupted order from the game's own UnitAttack on the opponent, and with progress toward the order's own point it passes on both stacks (the flyer moved 2.2-2.4 m toward the kobold, its distance to the order's point growing from 3.9 to 6.0 or 5.7 m), so s17-disable-open passes under R13-F2's rules; the pad passage shows the independent cursor (in the back room, 0.89-0.92 m from the lab's point, Flight's point within 9 mm of it, the flyer within 0.03 m) but not the doorway crossing (the lab's doorway point is an estimate, and the lab's upward lintel probe found no overhead), so it is blocked after two attempts with the crossing not shown. R13-F5: the Flight-alone motion writer is recorded blocked after two attempts with an attempt ledger; its third run is a diagnostic reading only. R13-F6: the grounded course-walk save (lifecycle gap 5) is recorded untested with its reason and the code-path consequence, not attributed to the airborne refusals. Self-review: each rule's negative cases were run; the rules match the record fields the harness writes. Limits: the moving landing and other blocked cells stay blocked; items 3-9 as recorded.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | 878 behaviour (including four HarnessVerdictTests), 7 build-input and 114 runtime-lab self-tests (with the R13-F4 and R13-F7 cases) on a6b4166b078a404a3f54017f4acbfd44358697c0, and the harness build. |
| Offline re-judgement of the retained teleport writers with the R13-F4 verdict (Get-S17SaveProblems on their trial records) | no | pass | under 1 min | 20261227T051612Z, 052516Z, 043811Z: no problems; source 0.853, target 0.189, saved support 0.189. |
| Guarded native block s17-r14a (007522c), both stacks, preflight on both stacks | no | fail | about 20 min | Natively the corrected cells ran as new versions with two attempts each (s17-r14a on 1b24df0, s17-r14b on 007522c, both stacks): the teleport pin passed the new rule in both blocks; the paced order failed attempt 1 because raw movement could not tell the interrupted order from the game's own UnitAttack on the opponent, and with progress toward the order's own point it passes on both stacks (the flyer moved 2.2-2.4 m toward the kobold, its distance to the order's point growing from 3.9 to 6.0 or 5.7 m), so s17-disable-open passes under R13-F2's rules; the pad passage shows the independent cursor (in the back room, 0.89-0.92 m from the lab's point, Flight's point within 9 mm of it, the flyer within 0.03 m) but not the doorway crossing (the lab's doorway point is an estimate, and the lab's upward lintel probe found no overhead), so it is blocked after two attempts with the crossing not shown. |

**Repair diagnosis for R2-F10**
- underlying blocker — Native check predicates were written as end-state comparisons (a final distance, a count increase, the last receipt, a numeric height) and loosened when product rules changed, so a cell could pass without observing the event it claims: the glide's own account, a live pin and its removal, the interrupted order as distinct from the game's own commands, the cursor apart from Flight's snapped point, the doorway crossing.
- why repairs failed — Each repair adjusted thresholds or fields inside the scenario to match a new reading, without a separately tested rule that names what must be observed and what must be rejected; the round-14 pad updates replaced the moving landing's reconciliation with a spend tolerance for the same reason.
- required property — Each verdict is a rule over recorded observations, taken before the harness can change the state, that accepts the claimed behaviour and rejects the named counterfeits (missing or duplicate accounts, residuals, unexplained debits, an unpinned aim, a surviving pin, a failed cast, an order running on, a cursor miss, a path round another opening); an observation the cell cannot make is reported as not shown.
- changed approach — Moved the verdicts into rule classes linked into the offline tests (MovingLandLedger, DisableVerdicts, DoorwayCrossing) with valid and negative cases; the scenarios record the observations those rules read (every settlement line, the teleport aim state at each step, positions and command targets, the cursor's own floor point, the trajectory and overheads); readings that lack an observation are reclassified, and corrected cells run as new versions under the two-attempt rule.
- new evidence — HarnessVerdictTests (four tests, negative cases) in the gate; s17-r14a/b: the disable cell passes the new verdicts on both stacks, the pad passage is blocked with its doorway crossing not shown, the moving landing's retained readings are reclassified as ledger not shown.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:7510-7517 (R13-F7) — The late failure sets outcome.
- `source` scripts/runtime/Invoke-NativeScenario.ps1:202 (R13-F7) — The save transfer path.
- `source` tests/runtime/Test-RuntimeLab.ps1:1404-1414 (R13-F7) — Self-tests.
- `source` tools/RuntimeHarness/SaveTrialsS17.cs:228-230 (R13-F4) — The harness observes it.
- `source` tests/runtime/Test-RuntimeLab.ps1:3820-3827 (R13-F4) — Negative case.
- `source` tools/RuntimeHarness/MovingLandLedger.cs:35-55 (R13-F1) — The ledger rule.
- `source` tools/RuntimeHarness/PadEdgeScenario.cs:293-294 (R13-F1) — Applied in the cell.
- `source` tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:19-33 (R13-F1) — Valid and negative ledgers.
- `source` tools/RuntimeHarness/DisableVerdicts.cs:45-57 (R13-F2) — The paced order rule.
- `source` tools/RuntimeHarness/DisableVerdicts.cs:69-87 (R13-F2) — The pin rule.
- `source` tools/RuntimeHarness/DisableRecoveryScenario.cs:69-74 (R13-F2) — Observed before cleanup.
- `source` tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:60-80 (R13-F2) — Negative cases.
- `source` tools/RuntimeHarness/DoorwayCrossing.cs:37-51 (R13-F3) — The crossing rule.
- `source` tools/RuntimeHarness/PadPassageScenario.cs:96-108 (R13-F3) — The independent cursor.
- `source` tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:80-94 (R13-F3) — Negative cases.
- `source` docs/evidence/s17/FREEZE-2.md:1304-1312 (R13-F5) — The attempt ledger.
- `source` docs/evidence/s17/FREEZE-2.md:1516-1523 (R13-F6) — Gap 5 final status.
- `source` docs/evidence/s17/FREEZE-2.md:1388-1394 (R13-F1) — Retained readings reclassified.
- `source` docs/evidence/s17/FREEZE-2.md:1418-1438 (R13-F2, R13-F3) — The block on the corrected cells.

**Evidence delta (cited before (not new)):**
- `gate` test (R13-F1, R13-F2, R13-F3, R13-F4, R13-F5, R13-F6, R13-F7) — The required gate passes on the round-15 candidate, including the new rule tests.
- `source` scripts/runtime/FlightSaveTrials.ps1:81-87 (R13-F4) — The verdict reads the floor reached.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R13-F1`, `R13-F2`, `R13-F3`, `R13-F4`, `R13-F5`, `R13-F6`, `R13-F7`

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
