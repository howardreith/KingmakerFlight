<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r10-request part=1/1 sha256=7d66b68ad00cc12db6463eeb1108be2a14bfb76e3e91ed17192f2ead790ac811 -->
### Claude — review request — round 10 — candidate `b22c991160`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r10-0b919e` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `b22c991160784e830603ab7cbaf816fb2dfe4467` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 10 of 30 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Round 10 of checkpoint freeze-2: corrections for Codex round 9's three open findings (R9-F1 new). Commits f1a3cb9 (code) and b22c991 (evidence). R9-F1: each press now reads the held-click clock once (PressSnapshot) and both adapters carry that reading: the pad's travels with the press to the confirmation (AimInput.Press, bound to the aim it was read for), the mouse's destination click uses its one reading for its decision and its note. R2-F7: the confirmation's wait and decision now run through ConfirmationSequence.Await and Decide, which both adapters call with their game side behind IConfirmationHost (route agent, clock, pause) and IOrderEffects (cancel, refuse, roll, dispatch); AwaitVerification and the commit are those calls and their former branches the effects. Seven tests run the production sequence for the pad (through its button gate) and the mouse with a controlled clock, scheduled route callbacks and counted effects: presses at 0.49 s with processing crossing to 0.51 s and at 0.51 s; the second pending frame; the answer just before and after the press; unchanged, cheaper, dearer, new-check and refused answers; a shown check rolled once and a failed roll; late and absent answers; a held button after the commitment. The evidence page's call sites are corrected (they were reversed). R2-F3: the before-R44 control now also refines the caps by the former rule (any positive lift) and the record gives cap samples: on the 4.60 m sill route (s17-r10a, both stacks) R44's whole quote takes 2.28-2.47 ms with 73-75 cap samples against 2.81-3.01 ms and 153-156 cap samples under the before-R44 policy, so on this route R44 is cheaper; this supersedes round 8's comparison, whose control kept R44's cap rule. Block s17-r10a after the refactor: the pilot-on Wings turn (roll through Decide), the pad's passage and the turn sill pass on both stacks; the Wings turn without the pending sample passes its harness checks and fails only the known inTime rule. Self-review: inspected the diff since 2d685ae (the snapshot in both adapters and the pad's carry, the commit split into Cancel/Refuse/Roll/Dispatch with unchanged bodies and order, the wait's host, the cap rule and record), ran the gate, and checked each new FREEZE-2 statement against the s17-r10a records. Limits: the effects' bodies and the game's input reading stay in the adapters and are covered natively; the live-owner pending click and the other exhausted cells stay blocked; items 3-9 are not met.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 864 behaviour, 7 build-input and 113 runtime-lab self-tests on b22c991160784e830603ab7cbaf816fb2dfe4467. |
| Guarded native block s17-r10a through the lab batch (scripts/runtime), both stacks | no | fail | about 22 min (2026-12-26 19:02 to 19:24 UTC) | On f1a3cb9c: 8 runs, no launch failure; the pilot-on Wings turn, the turn sill and the pad's passage pass on both stacks; the Wings turn without the pending sample passes every harness check and fails the lab's known inTime rule. Copy restored and reservation released after every run. Not run on b22c991160784e830603ab7cbaf816fb2dfe4467 (documents only since f1a3cb9c). |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on f1a3cb9c; Flight alone and Call of the Wild. |

**Repair diagnosis for R2-F10**
- underlying blocker — The confirmation's sequence (wait, decision, roll, dispatch) lived inside the game-bound adapters, so offline tests could only drive extracted decision pieces in an order the tests themselves supplied, never the production order.
- why repairs failed — Earlier rounds extracted decisions (PressDecision, PressFlow, ConfirmationWindow) while the ordering stayed in AwaitVerification and Commit; round 9 then argued the remainder was unreachable offline, which the review rejected because fake boundaries could carry it.
- required property — The production sequence is one Core routine that both adapters call, with the game behind interfaces, so tests drive the same ordering with a controlled clock, scheduled callbacks and counted effects.
- changed approach — Moved the sequence itself into Core (ConfirmationSequence.Await and Decide) behind IConfirmationHost and IOrderEffects, made AwaitVerification and the commit call it with their former branches as effects, and carried one press reading through both adapters.
- new evidence — ConfirmationSequenceTests (seven cases, both adapters, counted requests, rolls, dispatches and charges) and block s17-r10a after the refactor: the pilot-on Wings turn and the pad's passage pass on both stacks; the comparable before-R44 cost readings with cap samples.

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Core/ConfirmationSequence.cs:10-24 (R9-F1) — One reading per press.
- `source` src/KingmakerFlight/Native/FlightPadDestinations.cs:143-146 (R9-F1) — The pad's reading.
- `source` src/KingmakerFlight/Native/FlightAim.cs:1072-1076 (R9-F1) — The confirmation uses it.
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:438-443 (R9-F1) — The mouse's one reading.
- `source` tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:124-141 (R9-F1, R2-F7) — Crossing the cutoff.
- `source` tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:141-157 (R9-F1, R2-F7) — Beyond it.
- `source` src/KingmakerFlight/Core/ConfirmationSequence.cs:70-116 (R2-F7) — The shared sequence.
- `source` src/KingmakerFlight/Native/FlightAim.cs:1242-1258 (R2-F7) — The wait's game side.
- `source` src/KingmakerFlight/Native/FlightAim.cs:2371-2397 (R2-F7) — The decision and its effects.
- `source` tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:87-125 (R2-F7) — The sequence per adapter.
- `source` tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:169-185 (R2-F7) — Terms.
- `source` tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:158-168 (R2-F7) — Delivery around the press.
- `source` docs/evidence/s17/FREEZE-2.md:911 (R2-F7) — Call sites corrected.
- `source` docs/evidence/s17/FREEZE-2.md:1031-1044 (R2-F7) — Described.
- `source` src/KingmakerFlight/Native/FlightAim.cs:1183-1185 (R2-F3) — Cap samples recorded.
- `source` docs/evidence/s17/FREEZE-2.md:1042-1054 (R2-F3) — The figures.
- `source` docs/evidence/s17/FREEZE-2.md:1051-1065 (R2-F7, R2-F3) — The block.

**Evidence delta (cited before (not new)):**
- `gate` test (R2-F3, R2-F7, R9-F1) — The required gate passes on the round-10 candidate.
- `source` src/KingmakerFlight/Native/FlightPadDestinations.cs:220-221 (R9-F1) — Carried with the press.
- `source` src/KingmakerFlight/Core/HeadroomSampling.cs:68-74 (R2-F3) — The former cap rule.
- `source` src/KingmakerFlight/Native/FloorProbe.cs:319-320 (R2-F3) — Used by the control.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:383-391 (R2-F3) — Tested.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R2-F3`, `R2-F7`, `R9-F1`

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
