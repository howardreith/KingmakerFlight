<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r10-review part=1/1 sha256=337a2106f61cd3496ae8af881c869efa73df3274c5308ed7f80d348e34f40823 -->
### Codex GPT-6.3 Astra — review — round 10 — candidate `ef15df5d96`

**Decision:** `ready_for_owner_review` — All three round 9 findings are verified fixed. The reversal verifier now enforces the approved DC, the second-click climbing return independently enforces the geometry bound, and the descent regression exercises production ownership transitions. The clean controller gate passed on the exact candidate. OWNER AMENDMENT 1 permits offline regression coverage for the blocked arch setup, which remains explicitly unobserved natively. No remaining finding blocks owner review. This decision does not establish release qualification.

#### Findings

None.

#### Prior finding assessments

- **R9-F1** — `fix_verified` — FlightLab.Common.ps1 now requires the committed DC to equal the offer's DC. The independent reversal checks still require DC 20 and one roll with the pilot, or explicit none and zero rolls without it. The executed verifier fixtures reject the event-only DC 19 mutation alongside DC 21 and preserve both untouched controls and cheaper same-DC commitments. The evidence register corrects the earlier wording and retains the historical verdicts.
- **R9-F2** — `fix_verified` — The second-click verifier now checks the 0.5 m starting height, 1.5 m target, outbound progress, remaining endpoint distance and revised offer. Its in-time branch independently limits absolute walk plus 2 m minus displayed quote to 0.2 m while retaining the separate committed debit ceiling. The executed fixtures include the otherwise unchanged 2.52 m walk rejection. The eight published replay differences range from -0.0322 m to +0.0417 m, with debit differences reported separately.
- **R9-F3** — `fix_verified` — WalkOwnership and WalkIdentity now implement the production state transitions used by the native adapter. The executed regression tracks a valid command, retains it through descent and resumption, and drops it on replacement. Additional controls exercise Stop, landing, changed command, turn or flight, forced movement, AI and reset. The former unconditional drop would fail the resumption assertion. This supplies the fallback regression required by OWNER AMENDMENT 1 while preserving the blocked native arch disposition.

#### Evidence assessment

- **Inspected:** The complete nine-file repair diff from caf98d3624994244cf55bcc966ae436bc6579c16, applicable repository instructions, mission, OWNER AMENDMENT 1, developer report, prior findings ledger and controller gate artifacts.; Committed cost and DC parsing, approval matching, charge reconciliation, Q4(b), climbing geometry, hold and expiry verification, and the corresponding positive and mutation fixtures.; The sanitized Sprint 18 evidence register, including eight second-click geometry readings, retained turn verdicts, the 16-run s18-p3a block, historical failures, restoration records and package receipts.
- **Executed verification:** Confirmed the controller-recorded scripts/Test.ps1 gate on ef15df5d962214eb8303f618d0c67687539ddfbe with exit code 0, clean source and unchanged worktree. The supplied log matches its receipt's SHA-256.; The gate passed 889 behavior tests, 7 build-input tests and 115 runtime-lab self-tests. The log explicitly records all four NativeWalkOwnershipTests and both relevant verifier test groups passing.; Verified the built DLL SHA-256 65371d463ecad831a9450d930d5e52798d17d11af64a8a0194664032bfd7ec43 against the published native block and private package records.; Confirmed the product tree is identical at a308a7be, cdc40a36 and the candidate. The harness and scripts are unchanged between the native block commit and the candidate. The manifest is version 0.1.5, 307 working-tree bytes, with the documented Git blob.; Confirmed the supplied mission and amendment hashes, base and archive ancestry, candidate parent and local remote-tracking references. Both repair and feature diffs passed git diff --check.
- **Source inspection only:** Traced the production ownership transitions from ground-click capture through current-command validation, internal descent, retirement, command interruption, flight release, polling and reset.; Checked the moving-owner and review-hold conditions, vertical-order retention guard, floor movement guard, handoff reflection adapter and passage Stop controls.; Confirmed that restoring the former unconditional same-unit retirement would fail the new descent regression by dropping its tracked walk before the resumption assertion.
- **Required gaps:** none
- **Limitations:** The foreground developer session transcript was withheld. The controller receipt independently confirms the offline gate. Native runs, private replay inputs, the temporary mutation run and laboratory restoration are documented in the sanitized register without independently inspectable raw captures.; The private ZIP and practice sheet were unavailable for direct inspection. Their recorded identities agree with the candidate build and manifest where independently comparable.; The native arch descent remains unobserved after the permitted attempts. The target build retained walk A during the second plain click, so a genuine replacement by B was not observed.; No builds, native experiments, network access or writes were performed during this read-only review.

#### Summary

- **Delivered behavior:** The corrected candidate preserves a valid tracked player walk during an internal descent and retires it when a replacement takes ownership. Reversal evidence now enforces the committed check and price, with independent climbing geometry and level-only stopping allowance checks. The published focused block records passing turn variants and passage scenarios on both stacks. The arch and paused controller failures remain separately identified.
- **Scope reviewed:** Round 9 corrections under the original mission and OWNER AMENDMENT 1. Adjacent paths inspected include ground-click provenance, prediction and command interruption, moving-owner eligibility, hold and expiry, low-passage descent and landing, Stop, release and reset, native handoff sampling, reversal approvals and charges, and the guarded verdict dispatch.
- **Pending later-phase work:** none
- **Unresolved questions:** Native resumption after the arch descent and an engine-accepted second plain walk remain unobserved. The published runs retained the original walk.; The paused paid controller edit, original controller confirmation in real-time combat, dialogue-interrupted formation crossings, separate 0.93 m formation miss and strict formation-take verdict remain open.; Previously documented carry-forwards include moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, controller doorway traversal, real-time cancellation after disable and saving during a grounded passage walk.; The conditional five-foot-step mode-switch comparison and forced stopping-tick comparison remain unexercised, as permitted by OWNER AMENDMENT 1.
- **Remaining owner review:** Hands-on acceptance of movement, controller delivery and visual behavior using the candidate-specific practice sheet.; Decisions about draft PR #46, merge and any later release qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `d6a8922045a21c8be2ed9810d3844a1cf6c06f9d1c2def753d407f13a234cd9c`.

Codex CLI `0.179.0`, thread `01a2bf1d-e823-7132-a5b0-1e330bf89a83`, duration 222.1s, response sha256 `5e3f3d22036e6ecb377070cedd113b54f14c0592b167b84d10f1543f7413792f`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r10-159613`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "ef15df5d962214eb8303f618d0c67687539ddfbe",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All three round 9 findings are verified fixed. The reversal verifier now enforces the approved DC, the second-click climbing return independently enforces the geometry bound, and the descent regression exercises production ownership transitions. The clean controller gate passed on the exact candidate. OWNER AMENDMENT 1 permits offline regression coverage for the blocked arch setup, which remains explicitly unobserved natively. No remaining finding blocks owner review. This decision does not establish release qualification.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller-recorded scripts/Test.ps1 gate on ef15df5d962214eb8303f618d0c67687539ddfbe with exit code 0, clean source and unchanged worktree. The supplied log matches its receipt's SHA-256.",
      "The gate passed 889 behavior tests, 7 build-input tests and 115 runtime-lab self-tests. The log explicitly records all four NativeWalkOwnershipTests and both relevant verifier test groups passing.",
      "Verified the built DLL SHA-256 65371d463ecad831a9450d930d5e52798d17d11af64a8a0194664032bfd7ec43 against the published native block and private package records.",
      "Confirmed the product tree is identical at a308a7be, cdc40a36 and the candidate. The harness and scripts are unchanged between the native block commit and the candidate. The manifest is version 0.1.5, 307 working-tree bytes, with the documented Git blob.",
      "Confirmed the supplied mission and amendment hashes, base and archive ancestry, candidate parent and local remote-tracking references. Both repair and feature diffs passed git diff --check."
    ],
    "inspected": [
      "The complete nine-file repair diff from caf98d3624994244cf55bcc966ae436bc6579c16, applicable repository instructions, mission, OWNER AMENDMENT 1, developer report, prior findings ledger and controller gate artifacts.",
      "Committed cost and DC parsing, approval matching, charge reconciliation, Q4(b), climbing geometry, hold and expiry verification, and the corresponding positive and mutation fixtures.",
      "The sanitized Sprint 18 evidence register, including eight second-click geometry readings, retained turn verdicts, the 16-run s18-p3a block, historical failures, restoration records and package receipts."
    ],
    "limitations": [
      "The foreground developer session transcript was withheld. The controller receipt independently confirms the offline gate. Native runs, private replay inputs, the temporary mutation run and laboratory restoration are documented in the sanitized register without independently inspectable raw captures.",
      "The private ZIP and practice sheet were unavailable for direct inspection. Their recorded identities agree with the candidate build and manifest where independently comparable.",
      "The native arch descent remains unobserved after the permitted attempts. The target build retained walk A during the second plain click, so a genuine replacement by B was not observed.",
      "No builds, native experiments, network access or writes were performed during this read-only review."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Traced the production ownership transitions from ground-click capture through current-command validation, internal descent, retirement, command interruption, flight release, polling and reset.",
      "Checked the moving-owner and review-hold conditions, vertical-order retention guard, floor movement guard, handoff reflection adapter and passage Stop controls.",
      "Confirmed that restoring the former unconditional same-unit retirement would fail the new descent regression by dropping its tracked walk before the resumption assertion."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F1",
      "rationale": "FlightLab.Common.ps1 now requires the committed DC to equal the offer's DC. The independent reversal checks still require DC 20 and one roll with the pilot, or explicit none and zero rolls without it. The executed verifier fixtures reject the event-only DC 19 mutation alongside DC 21 and preserve both untouched controls and cheaper same-DC commitments. The evidence register corrects the earlier wording and retains the historical verdicts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F2",
      "rationale": "The second-click verifier now checks the 0.5 m starting height, 1.5 m target, outbound progress, remaining endpoint distance and revised offer. Its in-time branch independently limits absolute walk plus 2 m minus displayed quote to 0.2 m while retaining the separate committed debit ceiling. The executed fixtures include the otherwise unchanged 2.52 m walk rejection. The eight published replay differences range from -0.0322 m to +0.0417 m, with debit differences reported separately."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R9-F3",
      "rationale": "WalkOwnership and WalkIdentity now implement the production state transitions used by the native adapter. The executed regression tracks a valid command, retains it through descent and resumption, and drops it on replacement. Additional controls exercise Stop, landing, changed command, turn or flight, forced movement, AI and reset. The former unconditional drop would fail the resumption assertion. This supplies the fallback regression required by OWNER AMENDMENT 1 while preserving the blocked native arch disposition."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r10-159613",
  "round": 10,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The corrected candidate preserves a valid tracked player walk during an internal descent and retires it when a replacement takes ownership. Reversal evidence now enforces the committed check and price, with independent climbing geometry and level-only stopping allowance checks. The published focused block records passing turn variants and passage scenarios on both stacks. The arch and paused controller failures remain separately identified.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on acceptance of movement, controller delivery and visual behavior using the candidate-specific practice sheet.",
      "Decisions about draft PR #46, merge and any later release qualification."
    ],
    "scope_reviewed": "Round 9 corrections under the original mission and OWNER AMENDMENT 1. Adjacent paths inspected include ground-click provenance, prediction and command interruption, moving-owner eligibility, hold and expiry, low-passage descent and landing, Stop, release and reset, native handoff sampling, reversal approvals and charges, and the guarded verdict dispatch.",
    "unresolved_questions": [
      "Native resumption after the arch descent and an engine-accepted second plain walk remain unobserved. The published runs retained the original walk.",
      "The paused paid controller edit, original controller confirmation in real-time combat, dialogue-interrupted formation crossings, separate 0.93 m formation miss and strict formation-take verdict remain open.",
      "Previously documented carry-forwards include moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, controller doorway traversal, real-time cancellation after disable and saving during a grounded passage walk.",
      "The conditional five-foot-step mode-switch comparison and forced stopping-tick comparison remain unexercised, as permitted by OWNER AMENDMENT 1."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
