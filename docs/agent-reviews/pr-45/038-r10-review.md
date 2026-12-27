<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r10-review part=1/1 sha256=4cf8fc77b0245c7aa000f4998180ee70366bb6392da512252b70567091a7c0b7 -->
### Codex GPT-6.3 Astra — review — round 10 — candidate `b22c991160`

**Decision:** `changes_required` — The R44 cost comparison and R9-F1 press-time repair are verified. R2-F7 remains open because the new tests bypass the input and callback interactions that OWNER AMENDMENT 1 explicitly requires.

## Continuation for Claude

Retain the single press-time reading, the shared wait and decision routines, and the corrected R44 measurements. Complete the controlled confirmation tests through the production input and callback handling for both devices. In particular, make the earlier preview callback observable to the press, exercise the actual moving redirect approval and mouse retry paths, and verify that cancellation, edits, owner changes and expiry cannot reuse or renew an approval. Correct the coverage descriptions to match what those tests establish.

Preserve the original three passes and the separately labelled regression blocks. Keep exhausted native cells blocked under the two-attempt rule. The remaining evidence can be obtained through controlled production logic with fake game boundaries. Keep the lab protections, owner decisions and later checkpoint scope unchanged.

#### Findings

**R2-F7** · P1 · evidence_gap · blocks readiness — The confirmation tests still bypass the callback and invalidation paths
- Location: `tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:94`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:87-125,evidence:source:tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:158-168,evidence:source:docs/evidence/s17/FREEZE-2.md:1031-1044; origin: new_evidence (The new production wait and effect boundaries resolve part of the previous finding. Inspection of the newly supplied sequence driver establishes that the callback ordering and invalidation cases remain outside those boundaries. This continues the existing owner-required evidence gap.)
- Consequence: The gate can pass even if a completed preview callback discards the old approval, a stale mouse click takes the wrong retry path, or an invalidated confirmation later dispatches or renews a hold. These are the input failures the owner specifically asked the tests to distinguish.
- Evidence: ConfirmationSequenceTests.cs:32-56,87-118,124-165,195-222. The two callback cases at lines 162-165 use the same answer time. FlightDestinations.cs:438-466,478-515 opens verification even for an unapproved horizontal mouse click and separately handles fresh terms. FlightHandoff.cs:194-202 uses RedirectRefusal for destinations. FlightAim.cs:947-959 routes mouse input to PollMouse, including Ctrl-held ground clicks handled by FlightDestinations.cs:242-295. FREEZE-2.md:911,950-955,1031-1041 overstates the exercised paths. DirectTurnScenario.cs:185 excludes the exhausted pending sample and PadPassageScenario.cs:94-119 requires an already allowed offer.
- Trigger: A moving flyer's preview displays a searching cue after an allowed offer, and the route answers immediately before or after the fresh confirmation, or the order is invalidated while verification is pending.
- Expected: Controlled tests drive each production adapter or its actual shared production sequence from a rendered offer and mutable route callback through fresh input, redirect approval, invalidation and observable disposition.
- Actual: The new tests exercise the real Await and Decide routines, but Run supplies the intervening behavior itself. The early Deliver changes only Waiting and HasRoute, which RequestRoute overwrites before either is read. Both timing variants then receive the same post-press answer. The driver hardcodes eligibility, supplies identical shown and held quotes, admits every mouse click, returns immediately on a missing approval and calls ordinary Refusal instead of the production redirect check. Its presses follow 17, 29 or 30 searching frames. PendingFrames counts the subsequent verification wait. No sequence introduces an edit, Stop, owner change or cancellation, or observes whether the movement hold is renewed.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries, including cancellation and duplicate-action checks. The current tests cannot distinguish the original callback-before-press failure from correct behavior.
- Requested correction: Exercise the production handling that connects the rendered offer, input edge, preview callback, verification request, redirect approval and cancellation. Keep game operations behind controllable boundaries. Let the callback alter the state the press actually reads, distinguish preview and verification responses, and exercise each device's real handling of an unapproved press. Correct the documentation's coverage and Ctrl-click call-site descriptions.
- Requested evidence: Show each device pressing on the second searching frame and on both sides of 0.5 seconds, with the preview callback delivered immediately before and after the press. Demonstrate one dispatch for unchanged or cheaper permitted terms, fresh approval for increased cost or changed risk, and no stale reuse, duplicate dispatch, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Distinguish fake effect counts from native observations and retain the exhausted-cell dispositions.

#### Prior finding assessments

- **R2-F3** — `fix_verified` — BetweenBeforeR44 restores the historical positive-lift predicate. FloorProbe uses it for the comparison while retaining the coarse sweep, and LabRouteCost measures uncached whole quotes and records cap counts under each policy. The s17-r10a record identifies the 4.60 m route, both stacks, allowed planned courses, 153–156 versus 73–75 cap samples and 2.81–3.01 versus 2.28–2.47 ms. The remaining modeled differences and superseded comparison are disclosed. The previously verified recheck properties and exploration readings remain intact.
- **R2-F7** — `fix_rejected` — The shared production wait and effect decision, controlled clock and counted fake effects are meaningful improvements. The new driver still erases the pre-press callback before any tested decision can observe it, bypasses production redirect and mouse retry handling, and never drives invalidation or hold renewal. The separate predicate tests and stationary native passage cannot establish the adapter sequences required by OWNER AMENDMENT 1.
- **R9-F1** — `fix_verified` — The pad now carries its original eligibility and timestamp through AimInput with the associated aim identity. The mouse uses one PressAt result for both approval selection and the held-click note. Neither path rechecks the eligibility clock for the same aim during consumption. The controlled 0.49-to-0.51-second case and the outside-window case passed. The broader adapter coverage gap remains separately recorded under R2-F7.

#### Evidence assessment

- **Inspected:** The effective mission, all three owner amendments, repository instructions, validation policy, prior findings ledger, developer report, transcript guide and candidate-bound gate receipt and log.; The complete nine-file repair diff from 2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16, the affected production callers and the existing confirmation, route-window and headroom tests.; FREEZE-2.md, including the historical pass inventory, missing readings, reversal reconciliation, exploration measurements, handoff inventory and eight s17-r10a run records.; The native passage, redirect, timeout and controller scenario implementations relevant to the repair.
- **Executed verification:** Verified the controller's test receipt for b22c991160784e830603ab7cbaf816fb2dfe4467, including its matching log SHA-256, exit code 0 and unchanged worktree. The log records 864 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passing, including all seven new ConfirmationSequenceTests and the historical cap-rule test.; Confirmed that f1a3cb9cd7d1d2efc0540537949ad95c80d5601c contains the repair and that only FREEZE-2.md changed between that commit and the reviewed candidate. The repair diff passes git diff --check.; Independently counted 260 distinct frozen launch IDs, including 14 launch failures and 246 completed runs. The harness counts and the 19 reversal verdict failures reconcile with the published 137 gate passes and 109 failures after the additional touchdown failure.; Compared BetweenBeforeR44 with the historical Between implementation at 9450473 and confirmed matching method bodies. Evaluated the new test's frame loop and found 17, 29 or 30 searching frames before its presses.
- **Source inspection only:** Traced the pad's PressSnapshot through PreparePad and FlightAim.Poll and the mouse's single snapshot through PrepareMouse, including route refresh, approval ownership, timeout, refusal, roll and dispatch.; Inspected the historical cap-refinement control, thread-local measurement switch, uncached whole-quote timing, stage sweeps and restoration of the production quote.; Inspected the difference between the test driver's approval and callback handling and the production redirect, retry and cancellation paths.
- **Required gaps:** R2-F7 still lacks controlled evidence that both production input paths preserve and consume the rendered approval across the requested callback ordering, cancellation and invalidation cases.
- **Limitations:** The sandbox permits read-only inspection. I did not rerun builds, native scenarios or installation workflows.; The foreground transcript withholds the full session log. Native observations are assessed from the published revision-bound records. The private run folders, restoration receipts, candidate ZIP and handoff contents were unavailable for independent inspection.; The eight s17-r10a runs belong to f1a3cb9c. Six passed and both timeout variants retained the documented inTime gate failure. The live-owner pending confirmation remains unshown after its bounded attempts.

#### Summary

- **Delivered behavior:** The repair preserves press-time eligibility and restores the historical cap workload for a comparable R44 cost measurement. The offline gate passes. Published native regression records retain the known inTime failures. The frozen status remains items 1, 2 and 10 met within their tested scope, with items 3–9 open.
- **Scope reviewed:** Round 10 correction of R2-F3, R2-F7 and R9-F1. Adjacent paths inspected include pad admission and feedback, mouse and Ctrl ground-click resolution, rendered-offer storage, route callbacks and generation checks, moving-owner continuity, route comparison, redirect terms, cancellation, timeout, pilot rolls and dispatch, plus floor sampling, course planning, stage clearance and native measurement callers. Reviewed the frozen run reconciliation and the new targeted evidence under owner amendments 1–3.
- **Pending later-phase work:** S17-2 guarded save trials.; S17-3 disable and recovery qualification.; S17-4 controller qualification.
- **Unresolved questions:** The live-owner pending confirmation remains unobserved natively after the permitted attempts. The required controlled adapter evidence is still incomplete.
- **Remaining owner review:** Visual acceptance of the marker, flight posture and readability.; Physical controller feel and the remaining bounded practice-sheet checks.; Owner acceptance of the eventual qualified candidate.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b3d6-9b07-7712-a69b-532ea6f06476`, duration 412.3s, response sha256 `37019f17f36dde5dd75e70aa912621d10a2afee7e4fd73f6cd9633af5a990954`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r10-0b919e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "b22c991160784e830603ab7cbaf816fb2dfe4467",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The R44 cost comparison and R9-F1 press-time repair are verified. R2-F7 remains open because the new tests bypass the input and callback interactions that OWNER AMENDMENT 1 explicitly requires.\n\n## Continuation for Claude\n\nRetain the single press-time reading, the shared wait and decision routines, and the corrected R44 measurements. Complete the controlled confirmation tests through the production input and callback handling for both devices. In particular, make the earlier preview callback observable to the press, exercise the actual moving redirect approval and mouse retry paths, and verify that cancellation, edits, owner changes and expiry cannot reuse or renew an approval. Correct the coverage descriptions to match what those tests establish.\n\nPreserve the original three passes and the separately labelled regression blocks. Keep exhausted native cells blocked under the two-attempt rule. The remaining evidence can be obtained through controlled production logic with fake game boundaries. Keep the lab protections, owner decisions and later checkpoint scope unchanged.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's test receipt for b22c991160784e830603ab7cbaf816fb2dfe4467, including its matching log SHA-256, exit code 0 and unchanged worktree. The log records 864 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passing, including all seven new ConfirmationSequenceTests and the historical cap-rule test.",
      "Confirmed that f1a3cb9cd7d1d2efc0540537949ad95c80d5601c contains the repair and that only FREEZE-2.md changed between that commit and the reviewed candidate. The repair diff passes git diff --check.",
      "Independently counted 260 distinct frozen launch IDs, including 14 launch failures and 246 completed runs. The harness counts and the 19 reversal verdict failures reconcile with the published 137 gate passes and 109 failures after the additional touchdown failure.",
      "Compared BetweenBeforeR44 with the historical Between implementation at 9450473 and confirmed matching method bodies. Evaluated the new test's frame loop and found 17, 29 or 30 searching frames before its presses."
    ],
    "inspected": [
      "The effective mission, all three owner amendments, repository instructions, validation policy, prior findings ledger, developer report, transcript guide and candidate-bound gate receipt and log.",
      "The complete nine-file repair diff from 2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16, the affected production callers and the existing confirmation, route-window and headroom tests.",
      "FREEZE-2.md, including the historical pass inventory, missing readings, reversal reconciliation, exploration measurements, handoff inventory and eight s17-r10a run records.",
      "The native passage, redirect, timeout and controller scenario implementations relevant to the repair."
    ],
    "limitations": [
      "The sandbox permits read-only inspection. I did not rerun builds, native scenarios or installation workflows.",
      "The foreground transcript withholds the full session log. Native observations are assessed from the published revision-bound records. The private run folders, restoration receipts, candidate ZIP and handoff contents were unavailable for independent inspection.",
      "The eight s17-r10a runs belong to f1a3cb9c. Six passed and both timeout variants retained the documented inTime gate failure. The live-owner pending confirmation remains unshown after its bounded attempts."
    ],
    "required_gaps": [
      "R2-F7 still lacks controlled evidence that both production input paths preserve and consume the rendered approval across the requested callback ordering, cancellation and invalidation cases."
    ],
    "source_inspection_only": [
      "Traced the pad's PressSnapshot through PreparePad and FlightAim.Poll and the mouse's single snapshot through PrepareMouse, including route refresh, approval ownership, timeout, refusal, roll and dispatch.",
      "Inspected the historical cap-refinement control, thread-local measurement switch, uncached whole-quote timing, stage sweeps and restoration of the production quote.",
      "Inspected the difference between the test driver's approval and callback handling and the production redirect, retry and cancellation paths."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The new tests exercise the real Await and Decide routines, but Run supplies the intervening behavior itself. The early Deliver changes only Waiting and HasRoute, which RequestRoute overwrites before either is read. Both timing variants then receive the same post-press answer. The driver hardcodes eligibility, supplies identical shown and held quotes, admits every mouse click, returns immediately on a missing approval and calls ordinary Refusal instead of the production redirect check. Its presses follow 17, 29 or 30 searching frames. PendingFrames counts the subsequent verification wait. No sequence introduces an edit, Stop, owner change or cancellation, or observes whether the movement hold is renewed.",
      "basis": {
        "consequence": "The gate can pass even if a completed preview callback discards the old approval, a stale mouse click takes the wrong retry path, or an invalidated confirmation later dispatches or renews a hold. These are the input failures the owner specifically asked the tests to distinguish.",
        "evidence": "ConfirmationSequenceTests.cs:32-56,87-118,124-165,195-222. The two callback cases at lines 162-165 use the same answer time. FlightDestinations.cs:438-466,478-515 opens verification even for an unapproved horizontal mouse click and separately handles fresh terms. FlightHandoff.cs:194-202 uses RedirectRefusal for destinations. FlightAim.cs:947-959 routes mouse input to PollMouse, including Ctrl-held ground clicks handled by FlightDestinations.cs:242-295. FREEZE-2.md:911,950-955,1031-1041 overstates the exercised paths. DirectTurnScenario.cs:185 excludes the exhausted pending sample and PadPassageScenario.cs:94-119 requires an already allowed offer.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new production wait and effect boundaries resolve part of the previous finding. Inspection of the newly supplied sequence driver establishes that the callback ordering and invalidation cases remain outside those boundaries. This continues the existing owner-required evidence gap.",
        "reference": "exit:1,amendment:1,mission,evidence:source:tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:87-125,evidence:source:tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs:158-168,evidence:source:docs/evidence/s17/FREEZE-2.md:1031-1044",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries, including cancellation and duplicate-action checks. The current tests cannot distinguish the original callback-before-press failure from correct behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Controlled tests drive each production adapter or its actual shared production sequence from a rendered offer and mutable route callback through fresh input, redirect approval, invalidation and observable disposition.",
      "id": "R2-F7",
      "location": {
        "file": "tests/KingmakerFlight.Tests/ConfirmationSequenceTests.cs",
        "line": 94
      },
      "priority": "P1",
      "requested_correction": "Exercise the production handling that connects the rendered offer, input edge, preview callback, verification request, redirect approval and cancellation. Keep game operations behind controllable boundaries. Let the callback alter the state the press actually reads, distinguish preview and verification responses, and exercise each device's real handling of an unapproved press. Correct the documentation's coverage and Ctrl-click call-site descriptions.",
      "requested_evidence": "Show each device pressing on the second searching frame and on both sides of 0.5 seconds, with the preview callback delivered immediately before and after the press. Demonstrate one dispatch for unchanged or cheaper permitted terms, fresh approval for increased cost or changed risk, and no stale reuse, duplicate dispatch, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Distinguish fake effect counts from native observations and retain the exhausted-cell dispositions.",
      "title": "The confirmation tests still bypass the callback and invalidation paths",
      "trigger": "A moving flyer's preview displays a searching cue after an allowed offer, and the route answers immediately before or after the fresh confirmation, or the order is invalidated while verification is pending."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "BetweenBeforeR44 restores the historical positive-lift predicate. FloorProbe uses it for the comparison while retaining the coarse sweep, and LabRouteCost measures uncached whole quotes and records cap counts under each policy. The s17-r10a record identifies the 4.60 m route, both stacks, allowed planned courses, 153\u2013156 versus 73\u201375 cap samples and 2.81\u20133.01 versus 2.28\u20132.47 ms. The remaining modeled differences and superseded comparison are disclosed. The previously verified recheck properties and exploration readings remain intact."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The shared production wait and effect decision, controlled clock and counted fake effects are meaningful improvements. The new driver still erases the pre-press callback before any tested decision can observe it, bypasses production redirect and mouse retry handling, and never drives invalidation or hold renewal. The separate predicate tests and stationary native passage cannot establish the adapter sequences required by OWNER AMENDMENT 1."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F1",
      "rationale": "The pad now carries its original eligibility and timestamp through AimInput with the associated aim identity. The mouse uses one PressAt result for both approval selection and the held-click note. Neither path rechecks the eligibility clock for the same aim during consumption. The controlled 0.49-to-0.51-second case and the outside-window case passed. The broader adapter coverage gap remains separately recorded under R2-F7."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r10-0b919e",
  "round": 10,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair preserves press-time eligibility and restores the historical cap workload for a comparable R44 cost measurement. The offline gate passes. Published native regression records retain the known inTime failures. The frozen status remains items 1, 2 and 10 met within their tested scope, with items 3\u20139 open.",
    "pending_later_phase_work": [
      "S17-2 guarded save trials.",
      "S17-3 disable and recovery qualification.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "Visual acceptance of the marker, flight posture and readability.",
      "Physical controller feel and the remaining bounded practice-sheet checks.",
      "Owner acceptance of the eventual qualified candidate."
    ],
    "scope_reviewed": "Round 10 correction of R2-F3, R2-F7 and R9-F1. Adjacent paths inspected include pad admission and feedback, mouse and Ctrl ground-click resolution, rendered-offer storage, route callbacks and generation checks, moving-owner continuity, route comparison, redirect terms, cancellation, timeout, pilot rolls and dispatch, plus floor sampling, course planning, stage clearance and native measurement callers. Reviewed the frozen run reconciliation and the new targeted evidence under owner amendments 1\u20133.",
    "unresolved_questions": [
      "The live-owner pending confirmation remains unobserved natively after the permitted attempts. The required controlled adapter evidence is still incomplete."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
