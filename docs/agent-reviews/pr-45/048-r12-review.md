<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r12-review part=1/1 sha256=33b5c67dca548e3fded0bc9aee3b586eb6136fc12285a63ec6f2e4ec72cbe9b8 -->
### Codex GPT-6.3 Astra — review — round 12 — candidate `e0e4a41e80`

**Decision:** `checkpoint_passed` — All three pending findings are verified. The repair preserves the displayed approval across a route refresh, exercises the production movement hold through both confirmation sequences, and handles nullable harness members correctly. The exact-candidate offline gate passed. The frozen matrix and subsequent targeted observations retain their failed and unshown outcomes, consistent with OWNER AMENDMENT 1. The remaining qualification work belongs to the final checkpoint. PR #45 stays in draft.

#### Findings

**R12-F1** · P3 · optional_polish · non-blocking — Bound the offline preview setup wait
- Location: `tests/KingmakerFlight.Tests/AimConfirmationTests.cs:282`; acceptance: R46
- Basis: `follow_up` — file:tests/KingmakerFlight.Tests/AimConfirmationTests.cs; origin: repair_regression (The new shared setup replaces the previous fixed-duration preview setup with an unbounded wait.)
- Consequence: A future preview regression could obscure its cause and consume the gate's available time.
- Evidence: AimConfirmationTests.cs line 282 uses an unbounded loop around the fake clock and frame driver.
- Trigger: A future change prevents the fake game from issuing its first preview request.
- Expected: Test setup fails promptly with a device-specific assertion if the initial preview is never requested.
- Actual: Shown waits indefinitely for PreviewRequests to become nonzero. A regression that suppresses the first preview would leave the offline suite spinning until an external timeout.
- Why it blocks / does not: The current candidate issues the preview and all affected tests pass. This is a test-diagnostics improvement.
- Requested correction: Bound the simulated preview wait and assert that a request arrived before delivering its answer.
- Requested evidence: The existing cases continue to pass, and suppressing preview issuance produces a bounded assertion failure.

#### Prior finding assessments

- **R11-F1** — `fix_verified` — PadFrame now captures the displayed quote, route, owner, movement and press before PreviewWhenStill can clear them. A shown offer whose route becomes pending proceeds to verification. The passing refresh-frame test covers matching, dearer, different-route, expired and late answers on both devices, with one permitted dispatch and no unauthorized charge or roll.
- **R11-F2** — `fix_verified` — MemberRead selects the field or property by existence before obtaining the value. Both affected harness readers use it. The executed test verifies null owners, non-null owner identity and Boolean flags against both member representations.
- **R2-F7** — `fix_verified` — The controlled tests now use the production RouteWindow and AimConfirmation.Holds, including the same offer, recheck, timeout and refusal handling as the native adapters. They observe the initial hold, its bounded renewal, lapse, edit, cancellation, Stop, height instruction and discarded late callbacks. Pad Back and mouse Escape are represented in adapter order, and held input advances through decisions without additional actions. The evidence page corrects the earlier coverage claim and distinguishes simulated effects from native observations.

#### Evidence assessment

- **Inspected:** Controller mission, all three owner amendments, developer report, transcript guide, prior-findings ledger, gate receipt and log, AGENTS.md, CLAUDE.md and the applicable validation policy.; The correction from b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f through e0e4a41e800d33a5e75794330da856c9922fc892, including the product, harness, tests and evidence changes.; The published frozen results, reversal reconciliation, bounded attempt dispositions, R44–R50 records, private handoff inventory and subsequent s17-r13a and s17-r13b observations.
- **Executed verification:** Confirmed the detached HEAD and merge base against the controller inputs and inspected the complete round 12 repair diff. Git diff --check passed.; Verified the controller's test receipt for e0e4a41e800d33a5e75794330da856c9922fc892, including its matching log SHA-256, exit code 0 and unchanged worktree. The log reports 874 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passing.; Confirmed all nine AimConfirmationTests and the nullable field/property MemberReadTests in the executed gate log.; Independently recounted 260 distinct frozen run IDs, 14 failed launches and 246 completed runs. The 24 reversal records and additional touchdown failure reconcile to gate totals of 45, 46 and 46 passes across the three matrices.
- **Source inspection only:** Traced the production press snapshots, refresh ordering, callback generations, approval and risk comparisons, cancellation paths, movement holds, and order effects through their native callers.; Compared the earlier field-based AimState with the candidate's property-based implementation and checked both harness consumers.; Checked that the evidence commit changes documentation alone relative to native code commit 0efc0e37. Reviewed the unchanged R29 preflight and recovery protections and the separate Q4 level and climbing rules.
- **Required gaps:** none
- **Limitations:** The read-only review did not run builds or Kingmaker. The foreground transcript provides the controller's offline gate receipts. Native observations were assessed from the sanitized publication without independently replaying private run folders.; The private ZIP, handoff and practice sheet were unavailable for direct inspection. Their published inventory preserves hashes, scope and contents.; The revised movement-hold tests use controlled game effects. Their natural expiry and verification timeout coincide. Source inspection confirms explicit invalidation of the search generation and review hold.; The latest timeout scenarios retain failed native verdicts. The validator exits during inTime, so those verdicts alone cannot establish success of subsequent strict late and untaken checks.; Five frozen setup failures prevented 26 downstream readings. These omissions are itemized and the affected owner items remain open.

#### Summary

- **Delivered behavior:** The three correction obligations are satisfied. The frozen candidate remains f5477ae, with its published hashes, preflight and three matrices preserved. Later results remain separately attributed. Owner items 1, 2 and 10 retain their measured scope. Items 3–9 remain open, including the mixed-party shortfall and moving-controller route acquisition failure.
- **Scope reviewed:** Round 12 correction review of R11-F1, R11-F2 and R2-F7 against freeze-2. Adjacent paths inspected include FlightPadDestinations, FlightDestinations, FlightAim, FlightHandoff, FlightFormation, FloorGuard, VerticalOrders, AimApproval, HeldOffer, ConfirmationSequence, RouteWindow, PadDestinationInput, RedirectScenario and the native reversal validator. Reviewed the retained qualification records and owner-amended checkpoint boundaries.
- **Pending later-phase work:** S17-2 save and persistence qualification through the reviewed guarded trials.; S17-3 disable and recovery qualification, including the remaining lockout and teleport-pin coverage.; S17-4 controller qualification, including independent doorway measurements and moving redirection.
- **Unresolved questions:** The live-owner pending-click and moving-controller cases remain bounded native limitations. Static controller passage does not establish moving redirection.; The native inTime price-versus-walk discrepancy and precise timing of the untaken debit remain unresolved. The Q4 walker comparison remains unshown after its bounded attempts.
- **Remaining owner review:** Visual acceptance of markers, pose and readability, and physical controller handling.; The bounded practice checks for Shift, the remaining spell-arch case, moving pad reversal, cross-mode maneuver lockout, airborne knockout and the outdoor exit.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b592-b44d-7fa2-a0c8-2c74e77b587c`, duration 465.3s, response sha256 `c8549c3c1185c3fa20bc2a63255d921e7a40af457051a3fcc26c5120e2df2593`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r12-30e6d7`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e0e4a41e800d33a5e75794330da856c9922fc892",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "checkpoint_passed",
  "decision_rationale": "All three pending findings are verified. The repair preserves the displayed approval across a route refresh, exercises the production movement hold through both confirmation sequences, and handles nullable harness members correctly. The exact-candidate offline gate passed. The frozen matrix and subsequent targeted observations retain their failed and unshown outcomes, consistent with OWNER AMENDMENT 1. The remaining qualification work belongs to the final checkpoint. PR #45 stays in draft.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD and merge base against the controller inputs and inspected the complete round 12 repair diff. Git diff --check passed.",
      "Verified the controller's test receipt for e0e4a41e800d33a5e75794330da856c9922fc892, including its matching log SHA-256, exit code 0 and unchanged worktree. The log reports 874 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passing.",
      "Confirmed all nine AimConfirmationTests and the nullable field/property MemberReadTests in the executed gate log.",
      "Independently recounted 260 distinct frozen run IDs, 14 failed launches and 246 completed runs. The 24 reversal records and additional touchdown failure reconcile to gate totals of 45, 46 and 46 passes across the three matrices."
    ],
    "inspected": [
      "Controller mission, all three owner amendments, developer report, transcript guide, prior-findings ledger, gate receipt and log, AGENTS.md, CLAUDE.md and the applicable validation policy.",
      "The correction from b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f through e0e4a41e800d33a5e75794330da856c9922fc892, including the product, harness, tests and evidence changes.",
      "The published frozen results, reversal reconciliation, bounded attempt dispositions, R44\u2013R50 records, private handoff inventory and subsequent s17-r13a and s17-r13b observations."
    ],
    "limitations": [
      "The read-only review did not run builds or Kingmaker. The foreground transcript provides the controller's offline gate receipts. Native observations were assessed from the sanitized publication without independently replaying private run folders.",
      "The private ZIP, handoff and practice sheet were unavailable for direct inspection. Their published inventory preserves hashes, scope and contents.",
      "The revised movement-hold tests use controlled game effects. Their natural expiry and verification timeout coincide. Source inspection confirms explicit invalidation of the search generation and review hold.",
      "The latest timeout scenarios retain failed native verdicts. The validator exits during inTime, so those verdicts alone cannot establish success of subsequent strict late and untaken checks.",
      "Five frozen setup failures prevented 26 downstream readings. These omissions are itemized and the affected owner items remain open."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Traced the production press snapshots, refresh ordering, callback generations, approval and risk comparisons, cancellation paths, movement holds, and order effects through their native callers.",
      "Compared the earlier field-based AimState with the candidate's property-based implementation and checked both harness consumers.",
      "Checked that the evidence commit changes documentation alone relative to native code commit 0efc0e37. Reviewed the unchanged R29 preflight and recovery protections and the separate Q4 level and climbing rules."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46"
      ],
      "actual": "Shown waits indefinitely for PreviewRequests to become nonzero. A regression that suppresses the first preview would leave the offline suite spinning until an external timeout.",
      "basis": {
        "consequence": "A future preview regression could obscure its cause and consume the gate's available time.",
        "evidence": "AimConfirmationTests.cs line 282 uses an unbounded loop around the fake clock and frame driver.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The new shared setup replaces the previous fixed-duration preview setup with an unbounded wait.",
        "reference": "file:tests/KingmakerFlight.Tests/AimConfirmationTests.cs",
        "related_to": []
      },
      "blocking_rationale": "The current candidate issues the preview and all affected tests pass. This is a test-diagnostics improvement.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Test setup fails promptly with a device-specific assertion if the initial preview is never requested.",
      "id": "R12-F1",
      "location": {
        "file": "tests/KingmakerFlight.Tests/AimConfirmationTests.cs",
        "line": 282
      },
      "priority": "P3",
      "requested_correction": "Bound the simulated preview wait and assert that a request arrived before delivering its answer.",
      "requested_evidence": "The existing cases continue to pass, and suppressing preview issuance produces a bounded assertion failure.",
      "title": "Bound the offline preview setup wait",
      "trigger": "A future change prevents the fake game from issuing its first preview request."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R11-F1",
      "rationale": "PadFrame now captures the displayed quote, route, owner, movement and press before PreviewWhenStill can clear them. A shown offer whose route becomes pending proceeds to verification. The passing refresh-frame test covers matching, dearer, different-route, expired and late answers on both devices, with one permitted dispatch and no unauthorized charge or roll."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R11-F2",
      "rationale": "MemberRead selects the field or property by existence before obtaining the value. Both affected harness readers use it. The executed test verifies null owners, non-null owner identity and Boolean flags against both member representations."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F7",
      "rationale": "The controlled tests now use the production RouteWindow and AimConfirmation.Holds, including the same offer, recheck, timeout and refusal handling as the native adapters. They observe the initial hold, its bounded renewal, lapse, edit, cancellation, Stop, height instruction and discarded late callbacks. Pad Back and mouse Escape are represented in adapter order, and held input advances through decisions without additional actions. The evidence page corrects the earlier coverage claim and distinguishes simulated effects from native observations."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r12-30e6d7",
  "round": 12,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The three correction obligations are satisfied. The frozen candidate remains f5477ae, with its published hashes, preflight and three matrices preserved. Later results remain separately attributed. Owner items 1, 2 and 10 retain their measured scope. Items 3\u20139 remain open, including the mixed-party shortfall and moving-controller route acquisition failure.",
    "pending_later_phase_work": [
      "S17-2 save and persistence qualification through the reviewed guarded trials.",
      "S17-3 disable and recovery qualification, including the remaining lockout and teleport-pin coverage.",
      "S17-4 controller qualification, including independent doorway measurements and moving redirection."
    ],
    "remaining_owner_review": [
      "Visual acceptance of markers, pose and readability, and physical controller handling.",
      "The bounded practice checks for Shift, the remaining spell-arch case, moving pad reversal, cross-mode maneuver lockout, airborne knockout and the outdoor exit."
    ],
    "scope_reviewed": "Round 12 correction review of R11-F1, R11-F2 and R2-F7 against freeze-2. Adjacent paths inspected include FlightPadDestinations, FlightDestinations, FlightAim, FlightHandoff, FlightFormation, FloorGuard, VerticalOrders, AimApproval, HeldOffer, ConfirmationSequence, RouteWindow, PadDestinationInput, RedirectScenario and the native reversal validator. Reviewed the retained qualification records and owner-amended checkpoint boundaries.",
    "unresolved_questions": [
      "The live-owner pending-click and moving-controller cases remain bounded native limitations. Static controller passage does not establish moving redirection.",
      "The native inTime price-versus-walk discrepancy and precise timing of the untaken debit remain unresolved. The Q4 walker comparison remains unshown after its bounded attempts."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
