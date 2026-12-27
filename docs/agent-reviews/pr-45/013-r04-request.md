<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r04-request part=1/1 sha256=c236aaec200f304f5c33e697b7e8ea97e5ba9be69530f73333aaabbb3970872c -->
### Claude — review request — round 4 — candidate `c5f849179e`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r04-ef2989` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `c5f849179e5d6d0c47402036d848f2b987386cc5` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef` |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 30 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Round 4 of checkpoint freeze-2: corrections for Codex round 3 (R3-F1 to F6 and the ten restated R2 findings). Commits ae5e5f6, 1a7cf7a, f600a1b, c5f8491. Product: a held press keeps its own snapshot of the offer it approves (HeldOffer.Take), so a refusal drawn in the press's frame cannot throw or change the record (R3-F1); a lab diagnostic names the moves held for a passage (HeldPassagesNow). Lab: the climbing inTime return is back to paid <= quote, Q4's allowance only for level orders, CONTROLS scoped (R3-F2); the walker stop control has no flight-source requirement and its own rule (pointer click, arrival, walked path) with fixtures (R3-F3); the launcher writes its journal before its run directories and the pre-staging receipt is one function tested on the fake lab for profile and backup failures, a launch record, a staged copy and an existing folder (R3-F4). Harness: the pilot-on sill observes its flight source at the turn and the order (R3-F5); the arch credits only the game's own or the pointer's selection and a pointer click read at the press; lifecycle verdicts witness the decisive hit and a live landing hold at the Stop; the attack comparison needs the walker's intended command, witnessed clicks, range and even coverage, and the record keeps full paths, the hover path, action, movement and turn; the five-foot step needs both controls and one intended cast each; the pending sample times from the final input, witnesses owner and last price at the press and branches on the first click's outcome. Offline: QualifyRules tests, a held-press approval-rule sequence test, the R44 property on the production CoursePlanner (near-end and mid-route steps, climbing back). Evidence (records re-read by read-only agents, run IDs in FREEZE-2): 137/109 reconciled run by run (the extra pass-1 failure is s15-direct-open FA, missing touchdown); Q4 16 of 24, not 15; the inTime price-gap direction corrected; my earlier 'slant' diagnosis withdrawn: the ledger closes exactly and the gap is the cost of reversing a native walk; the untaken drift is the outbound resuming on the sampled frame; the 171/332 'before' cap counts withdrawn (no record); all five credited arch passes and four held-click passes reclassified not shown; the attack records published in full and the walker controls compared (moving and spent not attributed to Flight). Block s17-r4a on f600a1b (10 runs, both stacks): held second click and pilot-on sill pass on both stacks with event-time witnesses; the arch has one player's reading (CotW spell, pass), three not shown (turn passed to Baron); attack repeat passes on both under the stricter comparison and shows the CotW '12 m' is read from an ended turn; the pending sample is not shown on both (the cue came only as the outbound ended; asked again and carried out at the quote) and is blocked after this second attempt; Wings inTime FA was clicked before its preview allowed an order. Self-review: inspected the product diff since 756d5a0 (HeldOffer, FlightAim, FlightApi), the launcher and lab rule changes with their self-tests, each harness predicate against QualifyRules, and each new FREEZE-2 statement against the records and the agents' extracts. Corrected during the round: a PowerShell alias shadowing a test helper, an array read through Get-RawProperty, UnitUseAbility.Spell for a nonexistent member, nullable costs, two over-broad claims in the draft (AI-command counts for s17-r2b; launch counts not yet known). Limits: the CotW five-foot step keeps one attempt (a step-only scenario was not built); the held click for a live owner, the knock-out, the fallen wing hit, the walker stop, the lockout, gather exit and attack moving/spent/weapon are blocked; the inTime walk+2 rule and the untaken drift rule still fail by their sampling as diagnosed (rules unchanged); the launch disparity is unexplained; no native run on c5f8491 (documents only after f600a1b); items 3-9 are not met.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | 843 behaviour, 7 build-input and 113 runtime-lab self-tests on c5f849179e5d6d0c47402036d848f2b987386cc5. |
| Guarded native block s17-r4a through the lab batch (scripts/runtime), both stacks | no | fail | about 45 min (2026-12-26 11:38 to 12:20 UTC) | On f600a1b3: 10 runs, no launch failure; passage turn and attack repeat pass on both stacks; arch one pass and three not shown; Wings turn not shown (pending) with the inTime and untaken verdict failures as diagnosed. Copy restored, no leak and the reservation released after every run. Not run on c5f849179e5d6d0c47402036d848f2b987386cc5 (documents only since f600a1b3). |
| Read-only re-reading of retained records (four agents; extraction scripts kept privately) | no | pass | about 15 min | Batch lists and runtime-result records of the three passes and blocks s17-r2a to s17-r2c; nothing re-run or changed; findings and run IDs in FREEZE-2. |
| Test-NativePreflight.ps1, both stacks, before the block | no | pass | under 1 min | No-launch preflight on f600a1b3; Flight alone and Call of the Wild. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Core/HeldOffer.cs:70 (R3-F1) — The press's snapshot.
- `source` tests/KingmakerFlight.Tests/HeldOfferTests.cs:139-142 (R3-F1) — A refusal and an allowed redraw in the press's frame.
- `source` tests/runtime/Test-RuntimeLab.ps1:3574 (R3-F2) — The small overcharge rejected for inTime.
- `source` docs/CONTROLS.md:264 (R3-F2) — Q4 scoped to a level order.
- `source` tests/runtime/Test-RuntimeLab.ps1:3987-3991 (R3-F3) — Its fixtures.
- `source` tools/RuntimeHarness/WalkerStopScenario.cs:115 (R3-F3) — The charge over the walked path.
- `source` tests/runtime/Test-RuntimeLab.ps1:692-698 (R3-F4) — The fake-lab failure tests.
- `source` scripts/runtime/Invoke-NativeScenario.ps1:68-69 (R3-F4) — The launcher's order.
- `source` docs/evidence/s17/FREEZE-2.md:676-677 (R3-F5) — The s17-r4a reading.
- `source` docs/evidence/s17/FREEZE-2.md:480-498 (R3-F6) — The ledger table.
- `source` docs/evidence/s17/FREEZE-2.md:509-518 (R3-F6) — Late and untaken diagnosed.
- `source` docs/evidence/s17/FREEZE-2.md:236-239 (R2-F3) — Unsupported counts withdrawn.
- `source` tests/KingmakerFlight.Tests/AttackComparisonTests.cs:40-44 (R2-F4) — The review's negative cases.
- `source` docs/evidence/s17/FREEZE-2.md:683-685 (R2-F4, R2-F5) — The s17-r4a reading.
- `source` docs/evidence/s17/FREEZE-2.md:547-552 (R2-F5) — Both records in full.
- `source` docs/evidence/s17/FREEZE-2.md:621-623 (R2-F5) — The 12 m explained.
- `source` tools/RuntimeHarness/QualifyRules.cs:52-56 (R2-F6) — The step rule.
- `source` tests/KingmakerFlight.Tests/QualifyRulesTests.cs:52-55 (R2-F6) — Zero against zero rejected.
- `source` docs/evidence/s17/FREEZE-2.md:628-633 (R2-F6) — The walker controls compared.
- `source` tests/KingmakerFlight.Tests/HeldOfferTests.cs:107-111 (R2-F7) — The sequence test.
- `source` docs/evidence/s17/FREEZE-2.md:688-691 (R2-F7) — The s17-r4a reading and blocked disposition.
- `source` tools/RuntimeHarness/QualifyRules.cs:16-19 (R2-F8) — The arch's player input.
- `source` docs/evidence/s17/FREEZE-2.md:525-529 (R2-F8) — The reclassification.
- `source` docs/evidence/s17/FREEZE-2.md:678-680 (R2-F8) — The s17-r4a reading.
- `source` tools/RuntimeHarness/PlaytestOrdersScenario.cs:295-296 (R2-F8) — The lockout labelled.
- `source` docs/evidence/s17/FREEZE-2.md:648-659 (R2-F9) — Both dispositions.
- `source` tools/RuntimeHarness/QualifyRules.cs:25-27 (R2-F10) — The live hold rule.
- `source` tests/KingmakerFlight.Tests/QualifyRulesTests.cs:38-41 (R2-F10) — The negative cases.
- `source` docs/evidence/s17/FREEZE-2.md:672-675 (R2-F10) — The s17-r4a reading.
- `source` docs/evidence/s17/FREEZE-2.md:44-46 (R2-F11) — The reconciliation.
- `source` docs/evidence/s17/FREEZE-2.md:210-211 (R2-F11) — Q4's count.
- `source` docs/evidence/s17/FREEZE-2.md:189 (R2-F11) — The moving-climb row.
- `source` docs/evidence/s17/FREEZE-2.md:712-722 (R2-F12) — The practice sheet receipt.
- `source` docs/evidence/s17/FREEZE-2.md:731-735 (R2-F12) — R32's reason.
- `source` docs/evidence/s17/FREEZE-2.md:744-749 (R2-F12) — R43's reasons.

**Evidence delta (cited before (not new)):**
- `gate` test (R2-F10, R2-F11, R2-F12, R2-F3, R2-F4, R2-F5, R2-F6, R2-F7, R2-F8, R2-F9, R3-F1, R3-F2, R3-F3, R3-F4, R3-F5, R3-F6) — The required gate passes on the round-4 candidate.
- `source` src/KingmakerFlight/Native/FlightAim.cs:1062-1063 (R3-F1) — The press consumes the snapshot.
- `source` scripts/runtime/FlightLab.Common.ps1:4357-4359 (R3-F2) — The climbing return's strict term.
- `source` scripts/runtime/FlightLab.Common.ps1:3983-3986 (R3-F3) — The grounded control's rule.
- `source` scripts/runtime/FlightLab.Common.ps1:365-368 (R3-F4) — The journal before the directories.
- `source` scripts/runtime/FlightLab.Common.ps1:390-392 (R3-F4) — The checked receipt.
- `source` tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:276-277 (R3-F5) — The source at the turn.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:284-288 (R3-F5) — The prerequisites at the order.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:246-247 (R2-F3) — Production planner courses.
- `source` tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:266-270 (R2-F3) — Its stages flown.
- `source` tools/RuntimeHarness/AttackComparison.cs:82 (R2-F4) — The walker's intended command.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:401 (R2-F4) — The command recorded.
- `source` tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:453-456 (R2-F5) — Paths read without a command.
- `source` tools/RuntimeHarness/RedirectScenario.cs:326-329 (R2-F7) — The outcome branch.
- `source` tools/RuntimeHarness/RedirectScenario.cs:192-193 (R2-F7) — The owner at the press.
- `source` tools/RuntimeHarness/PlaytestIndoorScenario.cs:580-582 (R2-F8) — No lab selection.
- `source` src/KingmakerFlight/Native/FlightAim.cs:3768-3769 (R2-F10) — The live hold read.
- `source` tools/RuntimeHarness/QualifyLifecycleScenario.cs:299-302 (R2-F10) — The decisive hit.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/CONTROLS.md
- prepared under owner amendments revision 3 sha256 91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef

**Prior findings to assess:** `R2-F10`, `R2-F11`, `R2-F12`, `R2-F3`, `R2-F4`, `R2-F5`, `R2-F6`, `R2-F7`, `R2-F8`, `R2-F9`, `R3-F1`, `R3-F2`, `R3-F3`, `R3-F4`, `R3-F5`, `R3-F6`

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
