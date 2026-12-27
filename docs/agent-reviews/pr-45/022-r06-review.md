<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r06-review part=1/1 sha256=d2d552dbc5720555dc03d378d37ab809e0009c5b0e5fc701f32f9978c0dba32f -->
### Codex GPT-6.3 Astra — review — round 6 — candidate `5a2186f465`

**Decision:** `changes_required` — Three prior repairs are verified. R44 still has a clearance defect outside an acting turn, and required evidence remains incomplete for R44, R46 and the handoff. The successful candidate gate and preserved three-pass matrix do not resolve those findings.

Continuation for Claude

Keep the three frozen passes and their original verdicts. Correct the clearance calculation for moving Flight orders without an acting turn, and exercise the same quoting and recheck rules for straight orders and planned stages. Complete the comparable R44 cost evidence within the permitted validation scope. Exercise the actual mouse and pad confirmation sequences with controlled callback ordering and observable effects, and bind preview timing to the first rendering of the delivered edit. Reconcile the lifecycle and spell-arch statements in the handoff with the published records.

Preserve the owner's R29(b) and Q4(b) decisions, the existing movement accounting, version and defaults, the lab guard, the public/private evidence boundary and the two-attempt limit. Keep exhausted native cells blocked. Record any permitted targeted observations against their own commits. S17-2, S17-3 and S17-4 remain later work.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — The new clearance protection disappears outside an acting turn
- Location: `src/KingmakerFlight/Native/FlightAim.cs:1796`; acceptance: R44
- Basis: `requirement` — exit:1,mission,evidence:source:src/KingmakerFlight/Core/HeadroomSampling.cs:57-58; origin: new_evidence (The new written-height model establishes the cause of eight previously missed stops. Following the new quoted-height calculation into its production callers reveals that the protection is disabled for an entire supported movement mode. This is a material instance of the required same-route guarantee.); continues R2-F3
- Consequence: A valid-looking descending order can be accepted and then stopped by its own clearance check on an unchanged sill outside turn-based movement.
- Evidence: TurnBudget.cs:23,40-45, FlightAim.cs:1768-1774,1795-1796,1905-1907,2452-2465,2594-2600,3122-3147 and FloorProbe.cs:479-495 establish the path. In the repository's sill model, take a 3 m route descending from 1.18 m to 0.98 m, a 0.20 m sill from 2.805 m to 2.990 m, and 0.12 m of written lag. The zero-trail sweep including its 5 mm strictness stays below 1.199 m. At 2.76 m the written height is 1.004 m and support lift is approximately 0.19746 m, exceeding the 1.20 m band. The intended Wings-speed trail catches this case.
- Trigger: A player issues a Flight-controlled descending move beside a sill in exploration or real-time combat, and movement advances before the next altitude write.
- Expected: Clearance and passage planning account for physical travel between height writes in every supported movement mode, while turn-budget charges retain their current eligibility rules.
- Actual: FlightAim obtains quotedSpeed from TurnBudget.SpeedMetresPerSecond. That method returns zero without a matching preparing or acting turn. Both straight and staged clearance quotes pass this value to QuoteTrail, and FloorProbe then bypasses the earlier-height calculation. An exploration or real-time Flight order can still create a descending trajectory and recheck its route at the previous written height. The repaired property always supplies 3.048 m/s.
- Why it blocks / does not: R44 requires an accepted order to survive rechecks of the same route. The new calculation leaves that product fault reachable outside an acting turn.
- Requested correction: Use an appropriate movement-speed input for clearance and passage lead independently of turn-charge eligibility. Apply it consistently to straight and staged quotes. Preserve the existing safety checks and uncharged movement behavior.
- Requested evidence: Exercise the production speed-selection policy with and without an acting turn, including a descending sill case that distinguishes zero trail from actual travel, staged routes and uneven floors. Show the corrected recheck results and any permitted targeted native readings by commit.

**R2-F3** · P2 · evidence_gap · blocks readiness — The R44 property misses newly planned courses and the routed cost baseline is absent
- Location: `tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:255`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:src/KingmakerFlight/Core/HeadroomSampling.cs:57-58; origin: new_evidence (The new quoted-height rule changes which straight orders reach the planner. The corrected written-height property exposes this difference between its two populations. The newly published cost explanation confirms the outstanding comparison gap.)
- Consequence: The property can pass without exercising a class of courses introduced by the repair, and the owner cannot compare the cost of obtaining the routed quote before and after R44.
- Evidence: HeadroomSamplingTests.cs:156-163,198-201,255,278 and FlightAim.cs:1795-1805,1902-1907 show the selection and stage-quote mismatch. FREEZE-2.md:232-246,842-845 reports the recovered cap counts and later quote timings, and explicitly states that the pre-change routed cost is absent.
- Trigger: A straight descent passes the old interpolation sweep but fails the new earlier-height sweep, so production attempts a staged course.
- Expected: The property selects rejected straight orders using the production quote rule, evaluates planned flight stages with their actual boundaries and trail, and rechecks accepted orders at written height. Comparable routed quote costs are reported for both sides of R44.
- Actual: The revised tests correctly inspect the written height at the first recheck station. However, LevelOrders applies QuotedHeight and skips rejected straight orders, while PlannedCourses selects its inputs using an untrailed straight sweep and quotes the resulting course with one untrailed whole-route sweep. Orders sent to the planner solely by the new trail are skipped by both properties. The published table also still contains routed quote timings only after R44.
- Why it blocks / does not: R44 expressly requires the same-route Core property and the quote's cost before and after. The cap-count comparison and the exploration preview without a routed sweep establish different measurements.
- Requested correction: Carry the production trail and stage boundaries through the planned-course property, including cases rejected solely by the trail. Obtain a controlled comparable cost measurement using permitted instrumentation or an equivalent side-by-side routed workload without removing the candidate's safety checks or bypassing the gate. Clearly distinguish modeled measurements from native observations.
- Requested evidence: Show nonempty coverage of trail-induced fallback courses, near-end and mid-route sills, accepted climb-backs and straight uneven-floor orders. Supply revision-bound route lengths, quote counts and elapsed costs for comparable before-and-after workloads, retaining the recovered cap counts and exploration observations.

**R2-F7** · P1 · evidence_gap · blocks readiness — Confirmation tests still bypass the adapters and preview timing can credit the wrong rendering
- Location: `tools/RuntimeHarness/RedirectScenario.cs:164`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:847-853,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:370-371; origin: new_evidence (The new delivered-target and check-DC changes improve the witness, but inspection of the revised sequence still shows that it can observe the wrong request or miss the first matching rendering. The new publication confirms that the explicitly requested adapter sequences remain untested.)
- Consequence: Lost or duplicate confirmations and approvals under changed risk can escape the tests. The timing record can credit an earlier height or report a later frame and time than the first allowed rendering.
- Evidence: HeldOfferTests.cs:107-159, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-464,487-513 and FlightAim.cs:941-949,1050-1135 show the separate adapter paths. RedirectScenario.cs:141-184,364-376 and FlightAim.cs:4188-4191 show the polling and overwritten rendering witness. DirectTurnScenario.cs:177-188 runs pending with the pilot off. AimPlan.cs:502-531 includes risk terms beyond DC. FREEZE-2.md:847-853 acknowledges the missing adapter execution.
- Trigger: A fresh mouse or pad press crosses a route callback during the second pending frame, or the native return changes height just before an allowed preview is rendered.
- Expected: Both input paths consume one eligible fresh press under either callback ordering and enforce the complete approval terms. Timing identifies the first allowed rendering belonging to the delivered final request.
- Actual: The adapter test still runs the same PressDecision and HeldOffer helpers twice, with the pad flag changing assertion text. Approval is constructed separately. The revised harness compares check DC, but its pending sample has the pilot off and cannot exercise a changed check. It also records a target before Ctrl starts the aim, waits three frames before the height edit and another two before polling, then accepts the current target without enforcing targetDelivered. The last-render record can already have overwritten the first matching frame.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires controlled tests of both adapters and observable confirmation outcomes. R46 also requires a meaningful elapsed time after the final input. The exhausted native cell does not substitute for those controlled tests.
- Requested correction: Exercise the production mouse and pad sequencing, or shared production orchestration reached by both adapters, with controlled input and callback delivery and observable orders, rolls and debits. Bind the timing witness to the actual final edit and retain its first matching render frame and elapsed time. Exercise changed risk beyond a price-only or pilot-off sample.
- Requested evidence: Demonstrate both adapters with callbacks immediately before and after the press, a second pending frame, presses on either side of 0.5 seconds, unchanged or improved terms, higher price, changed risk, refusal, edits, changed owner, Stop, cancellation, timeout and held-button repetition. Include a timing case that rejects the old height and retains the first matching rendering. Keep exhausted native attempts blocked.

**R2-F12** · P2 · evidence_gap · blocks readiness — The handoff still conflicts with the lifecycle and spell-arch records
- Location: `docs/evidence/s17/FREEZE-2.md:952`; acceptance: R50, Stage 4 item 1, What Howie should find 1-5
- Basis: `required_evidence` — exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:936-954,evidence:source:docs/evidence/s17/FREEZE-2.md:910; origin: new_evidence (The regenerated handoff inventory and newly published arch blocks narrow the previous gaps but introduce a directly checkable contradiction about the spell attempts. The new matrix disposition still does not explain the missing mode-switch rule coverage.)
- Consequence: The owner receives conflicting information about which lifecycle rules were exercised and why the spell arch remains a manual check. Native absence and a demonstrated product refusal have different implications for qualification.
- Evidence: FREEZE-2.md:871,884-889,910,936-958 and LIFECYCLE-MATRIX.md:24,30,54-55. The spell runs 20261226T144017Z and 20261226T145047Z failed on d5b7fc2. The later 0270fe9 spell turns were unshown. PlaytestIndoorScenario.cs:742-749 and QualifyRules.cs:16-20 distinguish an eligible arch attempt from an unmet input prerequisite.
- Trigger: The owner uses the handoff and practice sheet to determine which Flight lifecycle rules and spell-arch checks remain unverified.
- Expected: The lifecycle inventory distinguishes offline coverage, native observations, blocked attempts and unbuilt cells. Each omitted rule has a reason. The practice entry distinguishes the earlier spell refusal from the later unshown attempts.
- Actual: The inventory now identifies genuine offline coverage and limits the arch practice entry to the spell. Gap 9 still describes the mode-switch rules only as having no cell, without coverage or an omission reason. The closing R43 paragraph says both 40b31b8 rules were tested natively while reporting a blocked wing-hit cell and no AI-command cell. The practice entry says the spell turn passed before the click in every attempt, whereas s17-r6a records two actual spell-arch failures at the course's starting station.
- Why it blocks / does not: R50 requires completion or an explanation for each omitted item. The handoff must accurately identify what ran, what could not run and the commit of each result.
- Requested correction: Give the held-passage and height-change mode-switch rules an accurate coverage disposition or a concrete omission reason. Correct the native-coverage statement for the two 40b31b8 rules and identify the spell-arch outcomes by commit. Refresh the private handoff and sanitized content inventory consistently.
- Requested evidence: Provide the revised content-bound handoff inventory with consistent R43 dispositions and practice scope, preserving the frozen package identity and private evidence boundary. No additional exhausted native attempt or deferred disable qualification is requested.

#### Prior finding assessments

- **R2-F12** — `fix_rejected` — The refreshed inventory credits real offline tests, identifies several concrete omission reasons and correctly narrows the remaining arch practice check to the spell. The mode-switch disposition is incomplete, and the native-coverage and spell-attempt statements conflict with the published records.
- **R2-F3** — `fix_rejected` — The starting-station recheck now uses the written height, subsequent stations use Trajectory.Forecast, and the distinguishing regression case passed the gate. The planned-course selection and stage sweep still omit the new trail rule, and the comparable routed quote-cost baseline remains absent.
- **R2-F4** — `fix_verified` — AttackComparison.ApproachValid now enforces approach distance and excessive movement away for every click, including unused commands. The qualification caller supplies the measured distances, and the passing gate includes stationary, short, walk-away and genuine approach fixtures. The published reassessment identifies the retained compared rows on both stacks.
- **R2-F5** — `fix_verified` — The complete s17-r4a records on f600a1b now publish action readings for both stacks by direction and set. In the unused direction the standard action was available before the click and gone on that same turn for the disabled walker and the compared sets. Casting-direction observations after turn end are explicitly left unattributed. The separate event-time watch retains its one-stack limitation.
- **R2-F7** — `fix_rejected` — The repaired harness records a later target and compares committed check DC as well as price. It still cannot establish first rendering of the final edit, and the controlled tests do not drive either adapter's actual confirmation sequence. The pilot-off pending sample cannot establish the required changed-risk outcome.
- **R3-F3** — `fix_verified` — The harness and validator now require positive excess on the same move as the stopping debit, constrain moving debit against the measured 3D path and exclude later settling debit. The passing validator fixtures reject both the exactly paid path with a delayed final centimetre and the later unrelated debit. The two blocked native attempts remain recorded, and the player documentation makes no walker-equivalence claim.

#### Evidence assessment

- **Inspected:** Mission flight-s17-c2, OWNER AMENDMENTS 1–3, developer report, transcript guide, pending-findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; All twelve files in the correction diff, with focused inspection of affected callers and the wider feature diff for clearance, confirmation and qualification behavior.; The published freeze, cap and quote measurements, attack records, action observations, lifecycle matrix, handoff inventory and targeted native blocks s17-r6a and s17-r6b.; The candidate gate receipt and corresponding execution log, including the new headroom, attack-comparison and walker-validator cases.
- **Executed verification:** Confirmed the snapshot HEAD and the supplied mission and amendment hashes. Inspected the requested round-5-to-round-6 git diff and ran git diff --check successfully.; Verified the controller's test receipt for 5a2186f46581bba0b7d130541c6cf9e9444dd7ad, including the recorded log SHA-256, exit code 0 and clean candidate state. The log reports 851 behavior tests, 7 build-input tests and 113 runtime-lab tests passing.; Independently recounted the published freeze table. Its 260 distinct launch IDs comprise 14 launch failures and 246 completed readings, with 82 readings in each pass. The published gate reconciliation accounts for 137 passes and 109 failures.; Confirmed that only docs/evidence/s17/FREEZE-2.md changed between the latest native block's code commit 0270fe9e and the reviewed candidate.; Independently evaluated the sill geometry and written-height calculation using the test model. A zero-trail quote reaches approximately 1.19887 m against a 1.20 m band, while the subsequent written-height check reaches 1.20146 m. The 3.048 m/s trail rejects that straight quote.
- **Source inspection only:** Traced quoting through TurnBudget, FlightAim, FloorProbe, CoursePlanner, Trajectory, the destination adapters, movement rechecks and the native-passage exception.; Traced mouse and pad eligibility, callback completion, held-offer consumption, approval terms and the redirect harness's timing and verdict logic.; Inspected the attack comparison and qualification callers, the walker harness and PowerShell validator, and the Flight-owned lifecycle transitions discussed in the handoff.
- **Required gaps:** Clearance protection for a moving Flight order when the turn budget has no acting unit.; R44 coverage of the actual planned-course quote population and comparable before-and-after routed quote costs.; R46 controlled mouse and pad adapter sequences, changed-risk outcomes and an accurate first-render timing witness.; A consistent R50 lifecycle disposition and practice inventory reflecting the actual spell-arch attempts.
- **Limitations:** The review was read-only. I did not execute a build, launch the game, run installation or runtime workflows, or contact external services.; The supplied foreground transcript directs review to the gate receipts. Private native run folders, the private handoff, practice sheet and candidate ZIP were unavailable for direct inspection. Their sanitized records and content inventory were reviewed.; The latest corrected native block has five passing runs and three runs whose turn-based arch check was unshown. It does not demonstrate a successful corrected spell-arch turn on either stack.; The independent clearance reproduction is a mathematical check of the repository's model. It is not an additional native observation.

#### Summary

- **Delivered behavior:** The candidate preserves the three frozen passes on f5477ae and separately publishes subsequent repairs. It improves written-height rechecks, attack approach qualification, two-stack action reporting and walker stopping-debit attribution. The exact candidate gate passed. The latest targeted block demonstrates both passage configurations and the exploration readings on both stacks, plus the Wings turn arch with Call of the Wild. Three turn-arch readings remain unshown. Owner items 1, 2 and 10 retain their reported qualification scope, with items 3–9 open. OWNER AMENDMENT 3 selects R29(b), and OWNER AMENDMENT 2's Q4(b) remains in effect.
- **Scope reviewed:** Round 6 corrections against 17f51da through 5a2186f, all six pending findings, the exact candidate gate, the preserved freeze and subsequent evidence. The new clearance calculation required wider inspection of turn budgets, exploration and real-time destination dispatch, staged passage planning, native shifts and pre-write rechecks. Adjacent confirmation paths included mouse and pad input, callback ordering, held approval, risk comparison and rendering. Qualification review covered attack controls, walker sampling and validator arithmetic, lifecycle transitions and the handoff inventory.
- **Pending later-phase work:** S17-2 save qualification.; S17-3 disable and recovery cells.; S17-4 controller qualification.
- **Unresolved questions:** The corrected spell-arch turn remains unshown on both stacks. The earlier two-stack refusal belongs to the superseded implementation.; The exhausted live-owner pending-click and Flight-disabled walker controls remain native evidence limitations.; The combined attack fixture labels direction 0 as unused even though its synthetic Walker helper uses direction 4 for the unused direction. The distance predicate is now unconditional, so this fixture-label issue does not prevent verification of R2-F4.
- **Remaining owner review:** Visual acceptance of marker placement and lifetime, movement presentation and cue legibility.; The attempted checks the lab could not establish, including the spell arch on the flyer's turn, the obscured CotW Shift target, moving pad reversal, lockout continuation into real time, airborne knock-out and the open-sky exit.; Final acceptance of the qualified behavior and any release decision remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b303-e396-75c0-9f5a-5d4ab6683b12`, duration 777.8s, response sha256 `3744322bf07a7b7c74b42537776791564ab55460d8e4b99fb6b1ed556c93264c`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r06-c1daaf`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "5a2186f46581bba0b7d130541c6cf9e9444dd7ad",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "Three prior repairs are verified. R44 still has a clearance defect outside an acting turn, and required evidence remains incomplete for R44, R46 and the handoff. The successful candidate gate and preserved three-pass matrix do not resolve those findings.\n\nContinuation for Claude\n\nKeep the three frozen passes and their original verdicts. Correct the clearance calculation for moving Flight orders without an acting turn, and exercise the same quoting and recheck rules for straight orders and planned stages. Complete the comparable R44 cost evidence within the permitted validation scope. Exercise the actual mouse and pad confirmation sequences with controlled callback ordering and observable effects, and bind preview timing to the first rendering of the delivered edit. Reconcile the lifecycle and spell-arch statements in the handoff with the published records.\n\nPreserve the owner's R29(b) and Q4(b) decisions, the existing movement accounting, version and defaults, the lab guard, the public/private evidence boundary and the two-attempt limit. Keep exhausted native cells blocked. Record any permitted targeted observations against their own commits. S17-2, S17-3 and S17-4 remain later work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the snapshot HEAD and the supplied mission and amendment hashes. Inspected the requested round-5-to-round-6 git diff and ran git diff --check successfully.",
      "Verified the controller's test receipt for 5a2186f46581bba0b7d130541c6cf9e9444dd7ad, including the recorded log SHA-256, exit code 0 and clean candidate state. The log reports 851 behavior tests, 7 build-input tests and 113 runtime-lab tests passing.",
      "Independently recounted the published freeze table. Its 260 distinct launch IDs comprise 14 launch failures and 246 completed readings, with 82 readings in each pass. The published gate reconciliation accounts for 137 passes and 109 failures.",
      "Confirmed that only docs/evidence/s17/FREEZE-2.md changed between the latest native block's code commit 0270fe9e and the reviewed candidate.",
      "Independently evaluated the sill geometry and written-height calculation using the test model. A zero-trail quote reaches approximately 1.19887 m against a 1.20 m band, while the subsequent written-height check reaches 1.20146 m. The 3.048 m/s trail rejects that straight quote."
    ],
    "inspected": [
      "Mission flight-s17-c2, OWNER AMENDMENTS 1\u20133, developer report, transcript guide, pending-findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "All twelve files in the correction diff, with focused inspection of affected callers and the wider feature diff for clearance, confirmation and qualification behavior.",
      "The published freeze, cap and quote measurements, attack records, action observations, lifecycle matrix, handoff inventory and targeted native blocks s17-r6a and s17-r6b.",
      "The candidate gate receipt and corresponding execution log, including the new headroom, attack-comparison and walker-validator cases."
    ],
    "limitations": [
      "The review was read-only. I did not execute a build, launch the game, run installation or runtime workflows, or contact external services.",
      "The supplied foreground transcript directs review to the gate receipts. Private native run folders, the private handoff, practice sheet and candidate ZIP were unavailable for direct inspection. Their sanitized records and content inventory were reviewed.",
      "The latest corrected native block has five passing runs and three runs whose turn-based arch check was unshown. It does not demonstrate a successful corrected spell-arch turn on either stack.",
      "The independent clearance reproduction is a mathematical check of the repository's model. It is not an additional native observation."
    ],
    "required_gaps": [
      "Clearance protection for a moving Flight order when the turn budget has no acting unit.",
      "R44 coverage of the actual planned-course quote population and comparable before-and-after routed quote costs.",
      "R46 controlled mouse and pad adapter sequences, changed-risk outcomes and an accurate first-render timing witness.",
      "A consistent R50 lifecycle disposition and practice inventory reflecting the actual spell-arch attempts."
    ],
    "source_inspection_only": [
      "Traced quoting through TurnBudget, FlightAim, FloorProbe, CoursePlanner, Trajectory, the destination adapters, movement rechecks and the native-passage exception.",
      "Traced mouse and pad eligibility, callback completion, held-offer consumption, approval terms and the redirect harness's timing and verdict logic.",
      "Inspected the attack comparison and qualification callers, the walker harness and PowerShell validator, and the Flight-owned lifecycle transitions discussed in the handoff."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "FlightAim obtains quotedSpeed from TurnBudget.SpeedMetresPerSecond. That method returns zero without a matching preparing or acting turn. Both straight and staged clearance quotes pass this value to QuoteTrail, and FloorProbe then bypasses the earlier-height calculation. An exploration or real-time Flight order can still create a descending trajectory and recheck its route at the previous written height. The repaired property always supplies 3.048 m/s.",
      "basis": {
        "consequence": "A valid-looking descending order can be accepted and then stopped by its own clearance check on an unchanged sill outside turn-based movement.",
        "evidence": "TurnBudget.cs:23,40-45, FlightAim.cs:1768-1774,1795-1796,1905-1907,2452-2465,2594-2600,3122-3147 and FloorProbe.cs:479-495 establish the path. In the repository's sill model, take a 3 m route descending from 1.18 m to 0.98 m, a 0.20 m sill from 2.805 m to 2.990 m, and 0.12 m of written lag. The zero-trail sweep including its 5 mm strictness stays below 1.199 m. At 2.76 m the written height is 1.004 m and support lift is approximately 0.19746 m, exceeding the 1.20 m band. The intended Wings-speed trail catches this case.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new written-height model establishes the cause of eight previously missed stops. Following the new quoted-height calculation into its production callers reveals that the protection is disabled for an entire supported movement mode. This is a material instance of the required same-route guarantee.",
        "reference": "exit:1,mission,evidence:source:src/KingmakerFlight/Core/HeadroomSampling.cs:57-58",
        "related_to": [
          "R2-F3"
        ]
      },
      "blocking_rationale": "R44 requires an accepted order to survive rechecks of the same route. The new calculation leaves that product fault reachable outside an acting turn.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Clearance and passage planning account for physical travel between height writes in every supported movement mode, while turn-budget charges retain their current eligibility rules.",
      "id": "R6-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 1796
      },
      "priority": "P1",
      "requested_correction": "Use an appropriate movement-speed input for clearance and passage lead independently of turn-charge eligibility. Apply it consistently to straight and staged quotes. Preserve the existing safety checks and uncharged movement behavior.",
      "requested_evidence": "Exercise the production speed-selection policy with and without an acting turn, including a descending sill case that distinguishes zero trail from actual travel, staged routes and uneven floors. Show the corrected recheck results and any permitted targeted native readings by commit.",
      "title": "The new clearance protection disappears outside an acting turn",
      "trigger": "A player issues a Flight-controlled descending move beside a sill in exploration or real-time combat, and movement advances before the next altitude write."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The revised tests correctly inspect the written height at the first recheck station. However, LevelOrders applies QuotedHeight and skips rejected straight orders, while PlannedCourses selects its inputs using an untrailed straight sweep and quotes the resulting course with one untrailed whole-route sweep. Orders sent to the planner solely by the new trail are skipped by both properties. The published table also still contains routed quote timings only after R44.",
      "basis": {
        "consequence": "The property can pass without exercising a class of courses introduced by the repair, and the owner cannot compare the cost of obtaining the routed quote before and after R44.",
        "evidence": "HeadroomSamplingTests.cs:156-163,198-201,255,278 and FlightAim.cs:1795-1805,1902-1907 show the selection and stage-quote mismatch. FREEZE-2.md:232-246,842-845 reports the recovered cap counts and later quote timings, and explicitly states that the pre-change routed cost is absent.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new quoted-height rule changes which straight orders reach the planner. The corrected written-height property exposes this difference between its two populations. The newly published cost explanation confirms the outstanding comparison gap.",
        "reference": "exit:1,mission,evidence:source:src/KingmakerFlight/Core/HeadroomSampling.cs:57-58",
        "related_to": []
      },
      "blocking_rationale": "R44 expressly requires the same-route Core property and the quote's cost before and after. The cap-count comparison and the exploration preview without a routed sweep establish different measurements.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The property selects rejected straight orders using the production quote rule, evaluates planned flight stages with their actual boundaries and trail, and rechecks accepted orders at written height. Comparable routed quote costs are reported for both sides of R44.",
      "id": "R2-F3",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs",
        "line": 255
      },
      "priority": "P2",
      "requested_correction": "Carry the production trail and stage boundaries through the planned-course property, including cases rejected solely by the trail. Obtain a controlled comparable cost measurement using permitted instrumentation or an equivalent side-by-side routed workload without removing the candidate's safety checks or bypassing the gate. Clearly distinguish modeled measurements from native observations.",
      "requested_evidence": "Show nonempty coverage of trail-induced fallback courses, near-end and mid-route sills, accepted climb-backs and straight uneven-floor orders. Supply revision-bound route lengths, quote counts and elapsed costs for comparable before-and-after workloads, retaining the recovered cap counts and exploration observations.",
      "title": "The R44 property misses newly planned courses and the routed cost baseline is absent",
      "trigger": "A straight descent passes the old interpolation sweep but fails the new earlier-height sweep, so production attempts a staged course."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The adapter test still runs the same PressDecision and HeldOffer helpers twice, with the pad flag changing assertion text. Approval is constructed separately. The revised harness compares check DC, but its pending sample has the pilot off and cannot exercise a changed check. It also records a target before Ctrl starts the aim, waits three frames before the height edit and another two before polling, then accepts the current target without enforcing targetDelivered. The last-render record can already have overwritten the first matching frame.",
      "basis": {
        "consequence": "Lost or duplicate confirmations and approvals under changed risk can escape the tests. The timing record can credit an earlier height or report a later frame and time than the first allowed rendering.",
        "evidence": "HeldOfferTests.cs:107-159, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-464,487-513 and FlightAim.cs:941-949,1050-1135 show the separate adapter paths. RedirectScenario.cs:141-184,364-376 and FlightAim.cs:4188-4191 show the polling and overwritten rendering witness. DirectTurnScenario.cs:177-188 runs pending with the pilot off. AimPlan.cs:502-531 includes risk terms beyond DC. FREEZE-2.md:847-853 acknowledges the missing adapter execution.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new delivered-target and check-DC changes improve the witness, but inspection of the revised sequence still shows that it can observe the wrong request or miss the first matching rendering. The new publication confirms that the explicitly requested adapter sequences remain untested.",
        "reference": "exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:847-853,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:370-371",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires controlled tests of both adapters and observable confirmation outcomes. R46 also requires a meaningful elapsed time after the final input. The exhausted native cell does not substitute for those controlled tests.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both input paths consume one eligible fresh press under either callback ordering and enforce the complete approval terms. Timing identifies the first allowed rendering belonging to the delivered final request.",
      "id": "R2-F7",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 164
      },
      "priority": "P1",
      "requested_correction": "Exercise the production mouse and pad sequencing, or shared production orchestration reached by both adapters, with controlled input and callback delivery and observable orders, rolls and debits. Bind the timing witness to the actual final edit and retain its first matching render frame and elapsed time. Exercise changed risk beyond a price-only or pilot-off sample.",
      "requested_evidence": "Demonstrate both adapters with callbacks immediately before and after the press, a second pending frame, presses on either side of 0.5 seconds, unchanged or improved terms, higher price, changed risk, refusal, edits, changed owner, Stop, cancellation, timeout and held-button repetition. Include a timing case that rejects the old height and retains the first matching rendering. Keep exhausted native attempts blocked.",
      "title": "Confirmation tests still bypass the adapters and preview timing can credit the wrong rendering",
      "trigger": "A fresh mouse or pad press crosses a route callback during the second pending frame, or the native return changes height just before an allowed preview is rendered."
    },
    {
      "acceptance_ids": [
        "R50",
        "Stage 4 item 1",
        "What Howie should find 1-5"
      ],
      "actual": "The inventory now identifies genuine offline coverage and limits the arch practice entry to the spell. Gap 9 still describes the mode-switch rules only as having no cell, without coverage or an omission reason. The closing R43 paragraph says both 40b31b8 rules were tested natively while reporting a blocked wing-hit cell and no AI-command cell. The practice entry says the spell turn passed before the click in every attempt, whereas s17-r6a records two actual spell-arch failures at the course's starting station.",
      "basis": {
        "consequence": "The owner receives conflicting information about which lifecycle rules were exercised and why the spell arch remains a manual check. Native absence and a demonstrated product refusal have different implications for qualification.",
        "evidence": "FREEZE-2.md:871,884-889,910,936-958 and LIFECYCLE-MATRIX.md:24,30,54-55. The spell runs 20261226T144017Z and 20261226T145047Z failed on d5b7fc2. The later 0270fe9 spell turns were unshown. PlaytestIndoorScenario.cs:742-749 and QualifyRules.cs:16-20 distinguish an eligible arch attempt from an unmet input prerequisite.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The regenerated handoff inventory and newly published arch blocks narrow the previous gaps but introduce a directly checkable contradiction about the spell attempts. The new matrix disposition still does not explain the missing mode-switch rule coverage.",
        "reference": "exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:936-954,evidence:source:docs/evidence/s17/FREEZE-2.md:910",
        "related_to": []
      },
      "blocking_rationale": "R50 requires completion or an explanation for each omitted item. The handoff must accurately identify what ran, what could not run and the commit of each result.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The lifecycle inventory distinguishes offline coverage, native observations, blocked attempts and unbuilt cells. Each omitted rule has a reason. The practice entry distinguishes the earlier spell refusal from the later unshown attempts.",
      "id": "R2-F12",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 952
      },
      "priority": "P2",
      "requested_correction": "Give the held-passage and height-change mode-switch rules an accurate coverage disposition or a concrete omission reason. Correct the native-coverage statement for the two 40b31b8 rules and identify the spell-arch outcomes by commit. Refresh the private handoff and sanitized content inventory consistently.",
      "requested_evidence": "Provide the revised content-bound handoff inventory with consistent R43 dispositions and practice scope, preserving the frozen package identity and private evidence boundary. No additional exhausted native attempt or deferred disable qualification is requested.",
      "title": "The handoff still conflicts with the lifecycle and spell-arch records",
      "trigger": "The owner uses the handoff and practice sheet to determine which Flight lifecycle rules and spell-arch checks remain unverified."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F12",
      "rationale": "The refreshed inventory credits real offline tests, identifies several concrete omission reasons and correctly narrows the remaining arch practice check to the spell. The mode-switch disposition is incomplete, and the native-coverage and spell-attempt statements conflict with the published records."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The starting-station recheck now uses the written height, subsequent stations use Trajectory.Forecast, and the distinguishing regression case passed the gate. The planned-course selection and stage sweep still omit the new trail rule, and the comparable routed quote-cost baseline remains absent."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F4",
      "rationale": "AttackComparison.ApproachValid now enforces approach distance and excessive movement away for every click, including unused commands. The qualification caller supplies the measured distances, and the passing gate includes stationary, short, walk-away and genuine approach fixtures. The published reassessment identifies the retained compared rows on both stacks."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F5",
      "rationale": "The complete s17-r4a records on f600a1b now publish action readings for both stacks by direction and set. In the unused direction the standard action was available before the click and gone on that same turn for the disabled walker and the compared sets. Casting-direction observations after turn end are explicitly left unattributed. The separate event-time watch retains its one-stack limitation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The repaired harness records a later target and compares committed check DC as well as price. It still cannot establish first rendering of the final edit, and the controlled tests do not drive either adapter's actual confirmation sequence. The pilot-off pending sample cannot establish the required changed-risk outcome."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F3",
      "rationale": "The harness and validator now require positive excess on the same move as the stopping debit, constrain moving debit against the measured 3D path and exclude later settling debit. The passing validator fixtures reject both the exactly paid path with a delayed final centimetre and the later unrelated debit. The two blocked native attempts remain recorded, and the player documentation makes no walker-equivalence claim."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r06-c1daaf",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the three frozen passes on f5477ae and separately publishes subsequent repairs. It improves written-height rechecks, attack approach qualification, two-stack action reporting and walker stopping-debit attribution. The exact candidate gate passed. The latest targeted block demonstrates both passage configurations and the exploration readings on both stacks, plus the Wings turn arch with Call of the Wild. Three turn-arch readings remain unshown. Owner items 1, 2 and 10 retain their reported qualification scope, with items 3\u20139 open. OWNER AMENDMENT 3 selects R29(b), and OWNER AMENDMENT 2's Q4(b) remains in effect.",
    "pending_later_phase_work": [
      "S17-2 save qualification.",
      "S17-3 disable and recovery cells.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "Visual acceptance of marker placement and lifetime, movement presentation and cue legibility.",
      "The attempted checks the lab could not establish, including the spell arch on the flyer's turn, the obscured CotW Shift target, moving pad reversal, lockout continuation into real time, airborne knock-out and the open-sky exit.",
      "Final acceptance of the qualified behavior and any release decision remain with the owner."
    ],
    "scope_reviewed": "Round 6 corrections against 17f51da through 5a2186f, all six pending findings, the exact candidate gate, the preserved freeze and subsequent evidence. The new clearance calculation required wider inspection of turn budgets, exploration and real-time destination dispatch, staged passage planning, native shifts and pre-write rechecks. Adjacent confirmation paths included mouse and pad input, callback ordering, held approval, risk comparison and rendering. Qualification review covered attack controls, walker sampling and validator arithmetic, lifecycle transitions and the handoff inventory.",
    "unresolved_questions": [
      "The corrected spell-arch turn remains unshown on both stacks. The earlier two-stack refusal belongs to the superseded implementation.",
      "The exhausted live-owner pending-click and Flight-disabled walker controls remain native evidence limitations.",
      "The combined attack fixture labels direction 0 as unused even though its synthetic Walker helper uses direction 4 for the unused direction. The distance predicate is now unconditional, so this fixture-label issue does not prevent verification of R2-F4."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
