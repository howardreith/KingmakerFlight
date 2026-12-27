<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r15-review part=1/1 sha256=54e9802df0106e1bcd749f53529b4c00c10c9c4a30183c1aa8310c3efc5740d7 -->
### Codex GPT-6.3 Astra — review — round 15 — candidate `758101e8c7`

**Decision:** `changes_required` — R13-F2 and R13-F4 are verified. R13-F3 remains open because the shared traversal rule still accepts a crossing through a different opening when a low overhead is near that crossing. The historical native results are correctly left unshown.

Continuation for Claude

Finish R13-F3 by binding the crossing to the intended opening using supported geometry or an independent observation that identifies it. The new test's roundPath passes Traversal with the positive example's lintelAtDoor and onFoot samples. Make that comparison fail while retaining a valid traversal and the existing cursor and final-error checks. Distinguish the planner's altitude cap from a physical floor-to-lintel measurement. Where identification is unavailable, withhold traversal credit. Preserve both exhausted native attempts and the other verified repairs. Run the required offline gate on the corrected commit. No further native attempt, new acceptance allowance or product change is requested.

#### Findings

**R13-F3** · P2 · evidence_gap · blocks readiness — A nearby low overhead still qualifies a crossing at the wrong doorway
- Location: `tools/RuntimeHarness/DoorwayCrossing.cs:81`; acceptance: S17-4, OWNER AMENDMENT 1
- Basis: `required_evidence` — amendment:1,exit:1,exit:2,evidence:source:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:105-119; origin: new_evidence (The repair introduced a shared traversal predicate and new paired path fixtures. Holding the new positive example's overhead and grounded observations constant exposes the remaining ambiguity in the original doorway-identification obligation.)
- Consequence: The controller cell can certify a route through a different opening as the pictured doorway traversal. The current negative test does not protect against that false qualification.
- Evidence: HarnessVerdictTests.cs:105-119 supplies both paths and the grounded overhead samples. For roundPath the intersection is (3,0), and its grounded samples at (3,-1) and (3,1) are exactly 1 m away with overheads of 1.10 and 1.12 m. DoorwayCrossing.cs:74-81 accepts either sample. PadPassageScenario.cs:124-136 records the lateral offset but does not use it in the verdict. FlightAim.cs:1963-1968 reports LowestCap, which FloorProbe.cs:383-412 computes as a legal altitude after body and clearance constraints. The 1.10 m value cited in FREEZE-2.md therefore does not independently establish the physical height or identity of a lintel.
- Trigger: A path crosses the room-dividing line away from the intended opening while a grounded trajectory sample registers a low overhead within 1 m of that alternate crossing.
- Expected: The shared verdict identifies the intended opening independently of the destination and of low obstructions at other crossings. Missing identification cannot earn traversal credit.
- Actual: Traversal measures the distance from each grounded overhead sample to the path's own intersection with an unbounded dividing line. It never constrains that intersection to the intended opening. The new bypass test changes both the path and the overhead readings. Using roundPath with the valid example's lintelAtDoor and onFoot values produces a passing traversal 3 m sideways from the intended doorway.
- Why it blocks / does not: OWNER AMENDMENT 1 requires the intended doorway crossing. The historical blocked status is appropriate, but the revised acceptance predicate still cannot establish which opening was traversed.
- Requested correction: Require a supported spatial bound or an independently identified feature of the intended opening in the shared traversal verdict. Keep the result unshown when that identification is unavailable. Correct the evidence description of the planner's altitude cap and avoid attributing the missing overhead to a particular cause without supporting observations.
- Requested evidence: Exercise the shared verdict with throughPath and roundPath using identical lintelAtDoor and onFoot observations. Only the intended traversal should qualify. Retain the cursor-miss, missing-lintel and airborne negatives, the independent final-error measurements and both exhausted native attempts.

**R15-F1** · P3 · optional_polish · non-blocking — The paced-order test trajectory restarts each leg at the disable position
- Location: `tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:48`; acceptance: S17-3
- Basis: `follow_up` — file:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs; origin: repair_regression (The multi-leg interpolation helper was added by this repair.)
- Consequence: The fixture is less representative of continuous movement, although its 1.4 m peak progress still exercises the repaired rejection correctly.
- Evidence: HarnessVerdictTests.cs:47-51 interpolates every segment from at. The second segment in the example at line 59 starts at approximately (-0.49,0.23) immediately after (-1.9,0).
- Trigger: The test helper receives more than one movement endpoint.
- Expected: Each interpolated leg starts at the preceding leg's endpoint.
- Actual: The Path test helper initializes from to the disable position and never advances it after a leg. The two-leg example consequently jumps about 1.43 m between samples when the simulated attack begins.
- Why it blocks / does not: The existing maximum-progress assertion remains effective, and the retained native cancellation claim has been withdrawn.
- Requested correction: Advance from to the completed endpoint after generating each leg.
- Requested evidence: The continuous two-leg fixture should still fail the paced-order verdict, while the interrupted-then-attacked control passes.

#### Prior finding assessments

- **R13-F2** — `fix_verified` — DisableAndWatch now samples positions and unfinished command types throughout the disabled interval. PacedOrder requires interval samples, checks maximum progress toward the order, rejects sampled move commands and retains the override, landing and recovery checks. The passing gate includes the continuation-then-attack rejection and interrupted-then-attack control. FREEZE-2.md explicitly withholds cancellation credit from both retained stacks because those records lack the interval.
- **R13-F3** — `fix_rejected` — The runtime and tests now share Traversal, and the independent cursor measurements, final errors and exhausted native status are preserved. The new proximity test still accepts the committed 3 m bypass when given the positive example's grounded overhead readings. The planner's altitude cap supplies no independent identification of that opening.
- **R13-F4** — `fix_verified` — The verdict requires an arrival witness and derives it from the recorded arrival Y and aboveFloor for older writers. The gate covers a valid legacy witness, an arrival on the starting floor and a missing witness. FREEZE-2.md:1320-1324 now ties all three requested writers to their readers and commits. Each published arrival is 2.189 minus 2.000, or 0.189 m, matching the intended, saved, loaded and landed supports and exceeding the required separation from the 0.853 m source. Archive and cold-transfer protections remain intact.

#### Evidence assessment

- **Inspected:** Mission, OWNER AMENDMENTS 1–3, developer report, transcript guide, pending findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; All eight files in the repair diff from a6b4166b078a404a3f54017f4acbfd44358697c0 to the candidate.; FREEZE-2.md qualification records, attempt ledger, historical native dispositions, owner-item status and private handoff inventory.; Historical teleport writer code at 4e4d697 and 1776e5c, arrival measurements, cold-load snapshots and transfer protection.
- **Executed verification:** Confirmed HEAD and its parent match the requested candidate and round-14 baseline. Verified the mission and amendment SHA-256 values and checked the repair diff for whitespace errors.; Verified the controller's scripts/Test.ps1 receipt for 758101e8c725f3c527b2675657a815bb34dbbafe against its log SHA-256. Exit code 0, unchanged worktree, product and harness built, 878/878 behavior tests, 7/7 build checks and 114/114 runtime-lab tests passed.; Confirmed the gate log includes the revised paced-order, teleport-pin, doorway and Sprint 17 save-trial tests.; Independently calculated the doorway intersections and sample distances from the committed test data. Both throughPath and roundPath satisfy the new proximity rule with the same grounded overhead readings.; Independently checked the published teleport arithmetic for all three writer-reader pairs and the paced-order example's maximum versus net progress.
- **Source inspection only:** Disable sampling, interruption, speed restoration, recovery and teleport-pin handling.; Controller cursor raycast, trajectory sampling, crossing geometry, clearance calculations and final position measurements.; Save writer arrival checks, legacy witness derivation, archive validation and reader support comparisons.
- **Required gaps:** R13-F3 still lacks a verdict that distinguishes the intended doorway from a different crossing with a nearby low overhead.
- **Limitations:** The read-only review did not execute builds, game workflows or runtime scripts. Gate execution was confirmed from the controller receipt and log.; The private native records and foreground-session transcript were unavailable. The historical teleport reconciliation was checked against the published measurements and recording code, without independently replaying the private files.; No native run exercised the newly revised interval and doorway predicates. The affected attempts are exhausted.

#### Summary

- **Delivered behavior:** The repair strengthens paced-order cancellation evidence, publishes the retained teleport support reconciliation and shares the controller traversal rule between the harness and offline tests. Product source remains unchanged since 0efc0e3. The exact-candidate offline gate passes. The controller verdict still needs the doorway-identification correction.
- **Scope reviewed:** Final correction review of S17-2 saves, S17-3 disabling and recovery, and S17-4 controller passage. Adjacent paths inspected included FlightAim.Reset and pace restoration, command issuance, PlaytestSettle, cursor and floor probes, planner cap calculations, historical PlaytestBlink observations, persistence snapshots, cold-transfer checks, outer scenario verdicts and the qualification attempt ledger.
- **Pending later-phase work:** none
- **Unresolved questions:** The retained controller runs do not independently establish the physical doorway crossing. Paced-order cancellation also remains unshown after its permitted attempts.; The Flight-alone motion-save cell, moving landing ledger, real-time controller order and other exhausted cells retain their documented limitations. Owner items 3–9 remain open.
- **Remaining owner review:** Visual acceptance of marker lifetime, hover motion, controller delivery and readability.; The documented practice checks that the lab could not complete, including moving controller redirection and the remaining fixture-dependent cases.; Owner disposition of the open product items and any eventual release decision. PR #45 remains a draft.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b6f3-d784-7133-be62-1b9f4771fc3d`, duration 400.0s, response sha256 `2891b49831d206eed9e80d8dea8dc6d82eaaf9744bf1f84a17352d8dd8a61cb7`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r15-ab2bf5`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "758101e8c725f3c527b2675657a815bb34dbbafe",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "R13-F2 and R13-F4 are verified. R13-F3 remains open because the shared traversal rule still accepts a crossing through a different opening when a low overhead is near that crossing. The historical native results are correctly left unshown.\n\nContinuation for Claude\n\nFinish R13-F3 by binding the crossing to the intended opening using supported geometry or an independent observation that identifies it. The new test's roundPath passes Traversal with the positive example's lintelAtDoor and onFoot samples. Make that comparison fail while retaining a valid traversal and the existing cursor and final-error checks. Distinguish the planner's altitude cap from a physical floor-to-lintel measurement. Where identification is unavailable, withhold traversal credit. Preserve both exhausted native attempts and the other verified repairs. Run the required offline gate on the corrected commit. No further native attempt, new acceptance allowance or product change is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD and its parent match the requested candidate and round-14 baseline. Verified the mission and amendment SHA-256 values and checked the repair diff for whitespace errors.",
      "Verified the controller's scripts/Test.ps1 receipt for 758101e8c725f3c527b2675657a815bb34dbbafe against its log SHA-256. Exit code 0, unchanged worktree, product and harness built, 878/878 behavior tests, 7/7 build checks and 114/114 runtime-lab tests passed.",
      "Confirmed the gate log includes the revised paced-order, teleport-pin, doorway and Sprint 17 save-trial tests.",
      "Independently calculated the doorway intersections and sample distances from the committed test data. Both throughPath and roundPath satisfy the new proximity rule with the same grounded overhead readings.",
      "Independently checked the published teleport arithmetic for all three writer-reader pairs and the paced-order example's maximum versus net progress."
    ],
    "inspected": [
      "Mission, OWNER AMENDMENTS 1\u20133, developer report, transcript guide, pending findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "All eight files in the repair diff from a6b4166b078a404a3f54017f4acbfd44358697c0 to the candidate.",
      "FREEZE-2.md qualification records, attempt ledger, historical native dispositions, owner-item status and private handoff inventory.",
      "Historical teleport writer code at 4e4d697 and 1776e5c, arrival measurements, cold-load snapshots and transfer protection."
    ],
    "limitations": [
      "The read-only review did not execute builds, game workflows or runtime scripts. Gate execution was confirmed from the controller receipt and log.",
      "The private native records and foreground-session transcript were unavailable. The historical teleport reconciliation was checked against the published measurements and recording code, without independently replaying the private files.",
      "No native run exercised the newly revised interval and doorway predicates. The affected attempts are exhausted."
    ],
    "required_gaps": [
      "R13-F3 still lacks a verdict that distinguishes the intended doorway from a different crossing with a nearby low overhead."
    ],
    "source_inspection_only": [
      "Disable sampling, interruption, speed restoration, recovery and teleport-pin handling.",
      "Controller cursor raycast, trajectory sampling, crossing geometry, clearance calculations and final position measurements.",
      "Save writer arrival checks, legacy witness derivation, archive validation and reader support comparisons."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S17-4",
        "OWNER AMENDMENT 1"
      ],
      "actual": "Traversal measures the distance from each grounded overhead sample to the path's own intersection with an unbounded dividing line. It never constrains that intersection to the intended opening. The new bypass test changes both the path and the overhead readings. Using roundPath with the valid example's lintelAtDoor and onFoot values produces a passing traversal 3 m sideways from the intended doorway.",
      "basis": {
        "consequence": "The controller cell can certify a route through a different opening as the pictured doorway traversal. The current negative test does not protect against that false qualification.",
        "evidence": "HarnessVerdictTests.cs:105-119 supplies both paths and the grounded overhead samples. For roundPath the intersection is (3,0), and its grounded samples at (3,-1) and (3,1) are exactly 1 m away with overheads of 1.10 and 1.12 m. DoorwayCrossing.cs:74-81 accepts either sample. PadPassageScenario.cs:124-136 records the lateral offset but does not use it in the verdict. FlightAim.cs:1963-1968 reports LowestCap, which FloorProbe.cs:383-412 computes as a legal altitude after body and clearance constraints. The 1.10 m value cited in FREEZE-2.md therefore does not independently establish the physical height or identity of a lintel.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repair introduced a shared traversal predicate and new paired path fixtures. Holding the new positive example's overhead and grounded observations constant exposes the remaining ambiguity in the original doorway-identification obligation.",
        "reference": "amendment:1,exit:1,exit:2,evidence:source:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:105-119",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 requires the intended doorway crossing. The historical blocked status is appropriate, but the revised acceptance predicate still cannot establish which opening was traversed.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The shared verdict identifies the intended opening independently of the destination and of low obstructions at other crossings. Missing identification cannot earn traversal credit.",
      "id": "R13-F3",
      "location": {
        "file": "tools/RuntimeHarness/DoorwayCrossing.cs",
        "line": 81
      },
      "priority": "P2",
      "requested_correction": "Require a supported spatial bound or an independently identified feature of the intended opening in the shared traversal verdict. Keep the result unshown when that identification is unavailable. Correct the evidence description of the planner's altitude cap and avoid attributing the missing overhead to a particular cause without supporting observations.",
      "requested_evidence": "Exercise the shared verdict with throughPath and roundPath using identical lintelAtDoor and onFoot observations. Only the intended traversal should qualify. Retain the cursor-miss, missing-lintel and airborne negatives, the independent final-error measurements and both exhausted native attempts.",
      "title": "A nearby low overhead still qualifies a crossing at the wrong doorway",
      "trigger": "A path crosses the room-dividing line away from the intended opening while a grounded trajectory sample registers a low overhead within 1 m of that alternate crossing."
    },
    {
      "acceptance_ids": [
        "S17-3"
      ],
      "actual": "The Path test helper initializes from to the disable position and never advances it after a leg. The two-leg example consequently jumps about 1.43 m between samples when the simulated attack begins.",
      "basis": {
        "consequence": "The fixture is less representative of continuous movement, although its 1.4 m peak progress still exercises the repaired rejection correctly.",
        "evidence": "HarnessVerdictTests.cs:47-51 interpolates every segment from at. The second segment in the example at line 59 starts at approximately (-0.49,0.23) immediately after (-1.9,0).",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The multi-leg interpolation helper was added by this repair.",
        "reference": "file:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs",
        "related_to": []
      },
      "blocking_rationale": "The existing maximum-progress assertion remains effective, and the retained native cancellation claim has been withdrawn.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Each interpolated leg starts at the preceding leg's endpoint.",
      "id": "R15-F1",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HarnessVerdictTests.cs",
        "line": 48
      },
      "priority": "P3",
      "requested_correction": "Advance from to the completed endpoint after generating each leg.",
      "requested_evidence": "The continuous two-leg fixture should still fail the paced-order verdict, while the interrupted-then-attacked control passes.",
      "title": "The paced-order test trajectory restarts each leg at the disable position",
      "trigger": "The test helper receives more than one movement endpoint."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F2",
      "rationale": "DisableAndWatch now samples positions and unfinished command types throughout the disabled interval. PacedOrder requires interval samples, checks maximum progress toward the order, rejects sampled move commands and retains the override, landing and recovery checks. The passing gate includes the continuation-then-attack rejection and interrupted-then-attack control. FREEZE-2.md explicitly withholds cancellation credit from both retained stacks because those records lack the interval."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R13-F3",
      "rationale": "The runtime and tests now share Traversal, and the independent cursor measurements, final errors and exhausted native status are preserved. The new proximity test still accepts the committed 3 m bypass when given the positive example's grounded overhead readings. The planner's altitude cap supplies no independent identification of that opening."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F4",
      "rationale": "The verdict requires an arrival witness and derives it from the recorded arrival Y and aboveFloor for older writers. The gate covers a valid legacy witness, an arrival on the starting floor and a missing witness. FREEZE-2.md:1320-1324 now ties all three requested writers to their readers and commits. Each published arrival is 2.189 minus 2.000, or 0.189 m, matching the intended, saved, loaded and landed supports and exceeding the required separation from the 0.853 m source. Archive and cold-transfer protections remain intact."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r15-ab2bf5",
  "round": 15,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair strengthens paced-order cancellation evidence, publishes the retained teleport support reconciliation and shares the controller traversal rule between the harness and offline tests. Product source remains unchanged since 0efc0e3. The exact-candidate offline gate passes. The controller verdict still needs the doorway-identification correction.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of marker lifetime, hover motion, controller delivery and readability.",
      "The documented practice checks that the lab could not complete, including moving controller redirection and the remaining fixture-dependent cases.",
      "Owner disposition of the open product items and any eventual release decision. PR #45 remains a draft."
    ],
    "scope_reviewed": "Final correction review of S17-2 saves, S17-3 disabling and recovery, and S17-4 controller passage. Adjacent paths inspected included FlightAim.Reset and pace restoration, command issuance, PlaytestSettle, cursor and floor probes, planner cap calculations, historical PlaytestBlink observations, persistence snapshots, cold-transfer checks, outer scenario verdicts and the qualification attempt ledger.",
    "unresolved_questions": [
      "The retained controller runs do not independently establish the physical doorway crossing. Paced-order cancellation also remains unshown after its permitted attempts.",
      "The Flight-alone motion-save cell, moving landing ledger, real-time controller order and other exhausted cells retain their documented limitations. Owner items 3\u20139 remain open."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
