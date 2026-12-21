<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s12-unload-20261217145209-e850 key=r02-review part=1/1 sha256=f449642e0f0ad7ca35c1080b2732efd985a9b4b855dc9e3805980e32a2cb2b9c -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `1ef9b7fd10`

**Decision:** `changes_required` — Both original F5 timings are addressed, and the focused native evidence supports the reported refusals and retries. Two issues remain. Unload can still interrupt the final save check while it executes, and the required candidate regeneration and draft update lack reviewable evidence.

Continuation for Claude

Keep the unload refusal effective through execution of the final seal and preserve the specific rejection reason through its main-thread reporting. Add deterministic coverage inside the production consumption callback, including failure and subsequent successful unload. Retain the existing protection against repeated consumption and the grounded save behavior. Requalify any changed product or harness under the mission's Windows and isolated two-stack requirements with fresh writers. Complete or substantiate the private candidate regeneration and the requested update to draft #34, accurately distinguishing the stacked correction from its base. Supply sanitized evidence only. Keep the existing restrictions on publication, installation, version changes and release actions.

#### Findings

**R2-F1** · P2 · defect · blocks readiness — Keep unload blocked through the final seal and its failure reporting
- Location: `src/KingmakerFlight/Core/WriteOperations.cs:79`; acceptance: F5
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (The new unload guard inherits the earlier consumption ordering. This matters at final review because the mission requires delaying unload during an active write and logging the specific seal failure. Both original timing tests can pass while this interval remains exposed.)
- Consequence: A full unload can turn an otherwise valid airborne save into a rejection while its final check is executing. The player can also lose Flight's failure message and specific diagnostic. The already-entered seal still protects against publishing the invalid snapshot.
- Evidence: WriteOperations.cs lines 61–83 remove the association and clear the marker before user code. FlightPersistence.cs lines 64, 93–103 and 245–252 use that marker for unload and defer rejection reporting. Main.cs lines 180–186 proceed to disable and shutdown. FlightController.cs lines 258–261 invalidate the captured revision on release. FlightCapture.cs lines 42–51 check it through the end of encoding. The new regression checks removal before Consume and after it returns, leaving the callback interval untested.
- Trigger: The save worker enters Consume and clears Serializing. Before the worker finishes the seal, the main thread invokes the registered unload callback. A second exposed interval exists after the worker queues a rejection and before FlightHost.Update consumes it.
- Expected: Full unload remains refused while the final safety decision executes. A seal failure reaches the main-thread diagnostic path before shutdown can discard it. Completion and failure both permit a subsequent retry without allowing repeated consumption.
- Actual: Consume calls Cancel(saver) at line 79 and invokes write(job) at line 82. The cancellation clears Serializing before ArchiveSnapshot.Seal starts. During that interval FlightPersistence.Writing is false, so Main.OnUnload can release the captured flyer and destroy the host. Release invalidates the revision that SaveCustody.Seal still checks. A rejection queued before the next host Update can also lose its only reporting path.
- Why it blocks / does not: The save worker and main-thread unload can overlap during the actual final check. The requested protection and feedback must remain effective through that decision.
- Requested correction: Separate one-shot consumption of the payload from the lifetime of the unload veto. Retain the veto through the actual seal callback and ensure shutdown cannot discard an unreported failure. Preserve cleanup on exceptions, aborted workers and successful completion.
- Requested evidence: Add deterministic tests querying the production removal decision from inside a consuming callback, including a throwing seal, a repeated callback and an unload retry. Demonstrate that a pending rejection is reported once even when unload is requested before the next normal reporting tick. Run the required gate and focused isolated requalification for the changed build.

**R2-F2** · P2 · evidence_gap · blocks readiness — Substantiate the regenerated candidate and requested draft update
- Location: `docs/evidence/s12/CANDIDATE-4.md:12`; acceptance: F5
- Basis: `required_evidence` — mission,exit:1; origin: earlier_omission (These are explicit final closeout deliverables in the enrolled mission. There is no later checkpoint or owner amendment deferring them, and the supplied evidence does not establish completion.)
- Consequence: The owner cannot establish that the private handoff contains the corrected build or that the draft identified in the mission directs review to the current candidate and its qualification limits.
- Evidence: Focused closeout instruction 4 explicitly requires regenerating the candidate and updating the linked draft description. The developer report, transcript guide, controller receipt and candidate 4 evidence provide no observation of either action. The existing Sprint 12 qualification record identifies the private package and draft as separate handoff artifacts.
- Trigger: The owner follows the Sprint 12 draft or uses the regenerated private candidate after final review.
- Expected: The corrected private candidate is regenerated and the requested draft #34 description identifies the current candidate, its stacked correction and the focused qualification scope.
- Actual: CANDIDATE-4.md identifies the source, DLL, harness and manifest and links the stacked drafts. The supplied records contain no candidate ZIP identity or contents verification and no readback of the requested #34 description. The controller test gate builds the assemblies without packaging them.
- Why it blocks / does not: The final checkpoint requires evidence for the complete mission. Product compilation and a new repository evidence page do not establish these two external handoff actions.
- Requested correction: Complete either action that remains outstanding and provide sanitized confirmation of both. Keep the package private and accurately describe which draft contains the correction.
- Requested evidence: Provide the private package SHA-256 and a member inventory verifying the gated product DLL and manifest, plus a readback or equivalent recorded observation of the updated #34 description. No binary, save or raw private log needs to be committed.

#### Evidence assessment

- **Inspected:** Mission, controller request, empty prior ledger, developer report, transcript guide, gate receipt and log, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; All 14 changed files in M..H, including the candidate 3 companion measurements, full candidate 4 inventory, practice sheet, production changes, offline regression, native harness and required-check definitions.; Adjacent save custody, archive projection, controller release, shutdown and feedback paths, registered unload dispatch, save permissions, trial cleanup, transfer validation and native verdict logic.
- **Executed verification:** Verified the controller's test receipt and matching log SHA-256 for clean commit 1ef9b7fd10128a696b5f6ff47ac011fc98c58f35. scripts/Test.ps1 exited 0 with 622 behavior tests, 7 build-input checks and 86 runtime-lab self-tests passed, including FullUnloadWaitsForEveryHeadedWrite.; Checked the candidate inventory programmatically. The sanitized native records contain 34 passes and one excluded startup failure across 35 attempts, 32 passing persistence processes, 430 persistence checks and 18 matching writer-to-consumer transfers. All 35 records report clean restoration, equal owner inventories and released locks and reservations.; Checked both native late-write records. All four attempted unloads returned false with Flight active and ownership retained. The refused requests left only the fixture, both subsequent archives contain two grounded native rows, and both final unload callbacks succeeded with zero owned units and carriers.; Verified the merge base, documentation-only delta from native source c0ec108 to H, matching product DLL hash in the controller log, unchanged manifest hash and clean git diff whitespace check.
- **Source inspection only:** The baseline empty-roster return bypasses Start. The candidate marks the header before reading ownership and skips the writer resolver for a job without a party.; WriteOperations.Consume clears the serialization marker before invoking the seal callback. Controller release invalidates captured revisions, and the host's Update is the sole consumer of the queued seal refusal.; The existing offline slot tests cover failed replacement of the same slot. The native late-write probes create new slots and verify preservation of their input fixture.
- **Required gaps:** The unload veto ends before the seal callback completes, and a queued refusal can lose its reporting host.; No supplied record establishes regeneration of the private candidate package or completion of the requested draft #34 description update.
- **Limitations:** Read-only review. I did not rerun builds or native scenarios, access the game installation, inspect private archives or retrieve GitHub PR bodies.; The foreground transcript withholds the temporary baseline reproduction and mutation runs. Their reported outcomes agree with the inspected source, but their execution and timing could not be independently confirmed.; Native observations come from the committed sanitized inventory at c0ec108. The subsequent commits change documentation only. The controller log prints the matching product hash but does not print the final harness hash.; The native unload probes run immediately after header capture. The later seal interleaving is a source-supported failure path, not an observed native failure.; The published practice writers belong to c0ec108. The transfer gate requires matching commit identities, and the developer reports that final-head practice writers are deferred until review converges.

#### Summary

- **Delivered behavior:** The candidate closes both reported pre-copy and pre-seal removal paths, retains native grounded saves, refuses unload before teardown during the tested interval, improves the failure wording and corrects the practice instructions. The two-stack records support the focused native claims and distinguish new-slot rejection from offline replacement coverage.
- **Scope reviewed:** Reviewed the complete F5 diff and whether a seal-only test could miss hook removal, whether the unload veto survives the seal itself, whether native refusals support the slot claims, and whether the tested source matches H. Traced PrepareSave, header capture, resolver selection, copy, seal, worker cancellation, toggle, full shutdown, controller release, host feedback, cold transfer, removal, party restore, native callback dispatch and teardown.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Physical controls, restart visuals, hover presentation and the original Ctrl-and-mouse flashing observation in the guarded disposable practice session.; Campaign use and release decisions remain with the owner. The existing geographic exclusions and land-before-saving guidance remain applicable.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a285d4-7bfd-7f23-b5a3-f3bf1ac678e1`, duration 369.4s, response sha256 `34dce92b9c0c123efb9b214f828e936dc839f938c2dd70fe8bebed253b1ceead`, request `kingmaker-flight-claude-flight-s12-unload-20261217145209-e850-r02-02e9e8`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "1ef9b7fd10128a696b5f6ff47ac011fc98c58f35",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Both original F5 timings are addressed, and the focused native evidence supports the reported refusals and retries. Two issues remain. Unload can still interrupt the final save check while it executes, and the required candidate regeneration and draft update lack reviewable evidence.\n\nContinuation for Claude\n\nKeep the unload refusal effective through execution of the final seal and preserve the specific rejection reason through its main-thread reporting. Add deterministic coverage inside the production consumption callback, including failure and subsequent successful unload. Retain the existing protection against repeated consumption and the grounded save behavior. Requalify any changed product or harness under the mission's Windows and isolated two-stack requirements with fresh writers. Complete or substantiate the private candidate regeneration and the requested update to draft #34, accurately distinguishing the stacked correction from its base. Supply sanitized evidence only. Keep the existing restrictions on publication, installation, version changes and release actions.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's test receipt and matching log SHA-256 for clean commit 1ef9b7fd10128a696b5f6ff47ac011fc98c58f35. scripts/Test.ps1 exited 0 with 622 behavior tests, 7 build-input checks and 86 runtime-lab self-tests passed, including FullUnloadWaitsForEveryHeadedWrite.",
      "Checked the candidate inventory programmatically. The sanitized native records contain 34 passes and one excluded startup failure across 35 attempts, 32 passing persistence processes, 430 persistence checks and 18 matching writer-to-consumer transfers. All 35 records report clean restoration, equal owner inventories and released locks and reservations.",
      "Checked both native late-write records. All four attempted unloads returned false with Flight active and ownership retained. The refused requests left only the fixture, both subsequent archives contain two grounded native rows, and both final unload callbacks succeeded with zero owned units and carriers.",
      "Verified the merge base, documentation-only delta from native source c0ec108 to H, matching product DLL hash in the controller log, unchanged manifest hash and clean git diff whitespace check."
    ],
    "inspected": [
      "Mission, controller request, empty prior ledger, developer report, transcript guide, gate receipt and log, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "All 14 changed files in M..H, including the candidate 3 companion measurements, full candidate 4 inventory, practice sheet, production changes, offline regression, native harness and required-check definitions.",
      "Adjacent save custody, archive projection, controller release, shutdown and feedback paths, registered unload dispatch, save permissions, trial cleanup, transfer validation and native verdict logic."
    ],
    "limitations": [
      "Read-only review. I did not rerun builds or native scenarios, access the game installation, inspect private archives or retrieve GitHub PR bodies.",
      "The foreground transcript withholds the temporary baseline reproduction and mutation runs. Their reported outcomes agree with the inspected source, but their execution and timing could not be independently confirmed.",
      "Native observations come from the committed sanitized inventory at c0ec108. The subsequent commits change documentation only. The controller log prints the matching product hash but does not print the final harness hash.",
      "The native unload probes run immediately after header capture. The later seal interleaving is a source-supported failure path, not an observed native failure.",
      "The published practice writers belong to c0ec108. The transfer gate requires matching commit identities, and the developer reports that final-head practice writers are deferred until review converges."
    ],
    "required_gaps": [
      "The unload veto ends before the seal callback completes, and a queued refusal can lose its reporting host.",
      "No supplied record establishes regeneration of the private candidate package or completion of the requested draft #34 description update."
    ],
    "source_inspection_only": [
      "The baseline empty-roster return bypasses Start. The candidate marks the header before reading ownership and skips the writer resolver for a job without a party.",
      "WriteOperations.Consume clears the serialization marker before invoking the seal callback. Controller release invalidates captured revisions, and the host's Update is the sole consumer of the queued seal refusal.",
      "The existing offline slot tests cover failed replacement of the same slot. The native late-write probes create new slots and verify preservation of their input fixture."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "F5"
      ],
      "actual": "Consume calls Cancel(saver) at line 79 and invokes write(job) at line 82. The cancellation clears Serializing before ArchiveSnapshot.Seal starts. During that interval FlightPersistence.Writing is false, so Main.OnUnload can release the captured flyer and destroy the host. Release invalidates the revision that SaveCustody.Seal still checks. A rejection queued before the next host Update can also lose its only reporting path.",
      "basis": {
        "consequence": "A full unload can turn an otherwise valid airborne save into a rejection while its final check is executing. The player can also lose Flight's failure message and specific diagnostic. The already-entered seal still protects against publishing the invalid snapshot.",
        "evidence": "WriteOperations.cs lines 61\u201383 remove the association and clear the marker before user code. FlightPersistence.cs lines 64, 93\u2013103 and 245\u2013252 use that marker for unload and defer rejection reporting. Main.cs lines 180\u2013186 proceed to disable and shutdown. FlightController.cs lines 258\u2013261 invalidate the captured revision on release. FlightCapture.cs lines 42\u201351 check it through the end of encoding. The new regression checks removal before Consume and after it returns, leaving the callback interval untested.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The new unload guard inherits the earlier consumption ordering. This matters at final review because the mission requires delaying unload during an active write and logging the specific seal failure. Both original timing tests can pass while this interval remains exposed.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The save worker and main-thread unload can overlap during the actual final check. The requested protection and feedback must remain effective through that decision.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Full unload remains refused while the final safety decision executes. A seal failure reaches the main-thread diagnostic path before shutdown can discard it. Completion and failure both permit a subsequent retry without allowing repeated consumption.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerFlight/Core/WriteOperations.cs",
        "line": 79
      },
      "priority": "P2",
      "requested_correction": "Separate one-shot consumption of the payload from the lifetime of the unload veto. Retain the veto through the actual seal callback and ensure shutdown cannot discard an unreported failure. Preserve cleanup on exceptions, aborted workers and successful completion.",
      "requested_evidence": "Add deterministic tests querying the production removal decision from inside a consuming callback, including a throwing seal, a repeated callback and an unload retry. Demonstrate that a pending rejection is reported once even when unload is requested before the next normal reporting tick. Run the required gate and focused isolated requalification for the changed build.",
      "title": "Keep unload blocked through the final seal and its failure reporting",
      "trigger": "The save worker enters Consume and clears Serializing. Before the worker finishes the seal, the main thread invokes the registered unload callback. A second exposed interval exists after the worker queues a rejection and before FlightHost.Update consumes it."
    },
    {
      "acceptance_ids": [
        "F5"
      ],
      "actual": "CANDIDATE-4.md identifies the source, DLL, harness and manifest and links the stacked drafts. The supplied records contain no candidate ZIP identity or contents verification and no readback of the requested #34 description. The controller test gate builds the assemblies without packaging them.",
      "basis": {
        "consequence": "The owner cannot establish that the private handoff contains the corrected build or that the draft identified in the mission directs review to the current candidate and its qualification limits.",
        "evidence": "Focused closeout instruction 4 explicitly requires regenerating the candidate and updating the linked draft description. The developer report, transcript guide, controller receipt and candidate 4 evidence provide no observation of either action. The existing Sprint 12 qualification record identifies the private package and draft as separate handoff artifacts.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "These are explicit final closeout deliverables in the enrolled mission. There is no later checkpoint or owner amendment deferring them, and the supplied evidence does not establish completion.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint requires evidence for the complete mission. Product compilation and a new repository evidence page do not establish these two external handoff actions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The corrected private candidate is regenerated and the requested draft #34 description identifies the current candidate, its stacked correction and the focused qualification scope.",
      "id": "R2-F2",
      "location": {
        "file": "docs/evidence/s12/CANDIDATE-4.md",
        "line": 12
      },
      "priority": "P2",
      "requested_correction": "Complete either action that remains outstanding and provide sanitized confirmation of both. Keep the package private and accurately describe which draft contains the correction.",
      "requested_evidence": "Provide the private package SHA-256 and a member inventory verifying the gated product DLL and manifest, plus a readback or equivalent recorded observation of the updated #34 description. No binary, save or raw private log needs to be committed.",
      "title": "Substantiate the regenerated candidate and requested draft update",
      "trigger": "The owner follows the Sprint 12 draft or uses the regenerated private candidate after final review."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s12-unload-20261217145209-e850-r02-02e9e8",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate closes both reported pre-copy and pre-seal removal paths, retains native grounded saves, refuses unload before teardown during the tested interval, improves the failure wording and corrects the practice instructions. The two-stack records support the focused native claims and distinguish new-slot rejection from offline replacement coverage.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Physical controls, restart visuals, hover presentation and the original Ctrl-and-mouse flashing observation in the guarded disposable practice session.",
      "Campaign use and release decisions remain with the owner. The existing geographic exclusions and land-before-saving guidance remain applicable."
    ],
    "scope_reviewed": "Reviewed the complete F5 diff and whether a seal-only test could miss hook removal, whether the unload veto survives the seal itself, whether native refusals support the slot claims, and whether the tested source matches H. Traced PrepareSave, header capture, resolver selection, copy, seal, worker cancellation, toggle, full shutdown, controller release, host feedback, cold transfer, removal, party restore, native callback dispatch and teardown.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
