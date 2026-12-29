<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r08-review part=1/1 sha256=736d971d70eafedf999b87203385937c054bb84a455b31145587e64674f7475a -->
### Codex GPT-6.3 Astra — review — round 8 — candidate `6681d9fb1c`

**Decision:** `ready_for_owner_review` — All three pending findings are resolved. The moving-pad harness now measures actual expenditure, the failed-run register identifies the skipped checks, and lab release is explicitly reported. The controller gate passed on the exact candidate. The remaining native limitations are documented and remain outside any release qualification claim.

#### Findings

**R8-F1** · P3 · optional_polish · non-blocking — Describe debit sampling and cancel fixture coverage more precisely
- Location: `docs/evidence/s18/README.md:80`; acceptance: B
- Basis: `follow_up` — evidence:source:docs/evidence/s18/README.md:75-100,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3318-3319; origin: new_evidence (The round-7 evidence paragraph was introduced by this correction and can describe the verified measurements more precisely.)
- Consequence: A reader could infer more granular Flight measurements and more extensive cancel-specific fixture coverage than the implementation provides. The implemented measurements and verifier predicates still establish the required behavior on this candidate.
- Evidence: ChargeSampler.cs lines 35–38 and 48–53 read Flight's cumulative total at the boundaries. Lines 57–70 accumulate cooldown changes per frame. Test-RuntimeLab.ps1 lines 3315–3319 distinguish the redirect and cancel mutations.
- Trigger: Compare the new round-7 measurement and fixture description with ChargeSampler and the controller self-test.
- Expected: The evidence description distinguishes the whole-trial cumulative Flight delta from per-frame cooldown sampling and identifies which negative fixtures exercise each path.
- Actual: The round-7 evidence description says the movement debit is measured on every frame and describes the rejecting fixtures as the same for cancel. Flight's cumulative debit is read at trial boundaries, while cooldown increases are sampled per frame. The cancel fixtures exercise positive debits and an absent charge object, but the individual missing debit field and failed-read mutations are on redirect trials.
- Why it blocks / does not: The underlying cumulative debit observation is sufficient, and the verifier already rejects missing and failed readings for both paths. This is a narrow reporting clarification.
- Requested correction: Clarify the sampling intervals and narrow the cancel fixture description to the mutations actually present, or add the two corresponding cancel mutations.
- Requested evidence: The evidence paragraph agrees with the sampler and fixture source. No native rerun is needed for a wording change.

#### Prior finding assessments

- **R1-F12** — `fix_verified` — The register now explicitly connects 045803Z and 051916Z to bad combat pad pending on controller turn 2 and names the skipped pause readings, edit origin and price, and paid landing. The historical verifier versions confirm this order. The separate 050142Z timing failure is preserved, and the new 055217Z timing failure identifies the remaining Stop checks, cancel accounting and both controller turns as unevaluated.
- **R1-F6** — `fix_verified` — The sampler starts before each old order and spans completion or cancellation. It records Flight's cumulative debit delta and native cooldown increases, counts successful frame reads only, and separately records errors. The verifier requires both debit measurements, zero failed reads and the existing exploration and settlement conditions for every trial and cancel. The executed fixtures reject positive Flight and native debits with otherwise clean counters, a failed read and missing debit evidence. The 0.17-second preview and 3.470 m column controls remain. The sanitized register reports zero debit on both stacks while retaining the failed timing attempt.
- **R7-F1** — `fix_verified` — The aggregate release statement covers all 57 registered runs from 213523Z through 051916Z, including the five previously cited transactions and failed scenarios. It explicitly reports flight_lock_released true and neutral reservation release after clean restoration with the owner profile unchanged. The three additional runs carry the same explicit release statement.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, native contract, reservation protocol, developer report, transcript guide and prior findings ledger.; The complete correction diff from b1f62466 to 6681d9fb and the relevant historical verifier versions.; ChargeSampler, MovingPadScenario, DirectPadScenario, ProductAccess, FlightApi, TurnBudget, FlightPadDestinations, VirtualPad and the controller verifier and fixtures.; Sprint 18 evidence register, historical failed predicates, frozen qualification results, candidate package receipts, player guide and launcher release handling.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for 6681d9fb1c1163ae67252d61bc73c4e3c04cd11b, exit code 0 and unchanged worktree. The supplied log matches its recorded SHA-256 and reports 885 behavior tests, 7 build-input tests and 114 runtime-lab tests passing.; Confirmed execution of the controller-motion self-test containing the new debit, failed-read and missing-reading rejection cases, together with the existing timing, column, Stop and cancel controls.; Verified the candidate commit, merge base, integrated Sprint 17 ancestry and identical product source and manifest between 77b3fddc and H. The repair diff passes git diff --check.; Reconciled the 57 run IDs in the round 2–6 registers and the three additional round-7 run IDs against the reported release coverage.
- **Source inspection only:** FlightSpentSeconds exposes the cumulative TurnBudget debit. The sampler takes its before-and-after difference and independently accumulates positive changes in the flyer's native move-action cooldown during LateUpdate.; The controlled timing observation now retains the latest frame ending inside 0.20–0.30 seconds. First green and the subsequent press remain separate observations, with the existing movement, identity and endpoint bounds intact.; The historical and current paid-controller verifiers check the pending flag before the observed pause states, edit accounting and paid landing. The revised register follows that order.; The launcher writes restoration before final release and separately records the Flight lock and neutral reservation outcomes.
- **Required gaps:** none
- **Limitations:** The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log, without independent native execution transcripts.; Native results and release outcomes were reviewed from the sanitized run register. Private runtime records, guard snapshots, clips, candidate ZIP and practice sheet were unavailable for independent inspection.; The new native observations were recorded at 0b38cb66 and 03fe488a. The final commit changes documentation only. Flight alone used the earlier timing sampler, while the final timing sampler was exercised on Call of the Wild.; All three latest native scenarios failed overall. The successful moving-stick observations establish focused coverage only. The paid paused controller edit remains unobserved under a genuine pause.; No builds, native runs, network operations or workspace writes were performed during this read-only review.

#### Summary

- **Delivered behavior:** The correction adds measured exploration expenditure for reversal, vertical edit, delayed Stop and cancel, preserves the strict preview timing and continued-movement checks, and completes the requested historical failure and lab-release reporting. Product source and the packaged candidate remain unchanged. The development candidate is ready for owner review.
- **Scope reviewed:** Round 8 correction and its affected paths, including controller input consumption, exploration and paid-pad sequencing, charge sources, frame sampling, positive and rejecting verifier fixtures, historical failure ordering, launch transaction release and candidate identity. Earlier verified movement repairs were checked against the ledger and relevant evidence without reopening unrelated code.
- **Pending later-phase work:** none
- **Unresolved questions:** A genuine paused paid-controller edit, original controller climb confirmation in real-time combat and the Flight-disabled walker stopping comparison remain unobserved.; The original formation route still encounters the game's dialogue lock. The isolated Call of the Wild interruption and the historical FormationTake failures remain documented.; Other carried-forward cases include moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, physical controller doorway traversal, real-time cancellation after disable, saving during a grounded passage walk and the previously blocked lifecycle and combat controls.
- **Remaining owner review:** Hands-on controller delivery, original controller climb confirmation, visual behavior and playability using the candidate practice sheet.; Acceptance of the mixed-party behavior and the documented native setup limitations.; Merge, wider qualification and release decisions remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2bb47-8ce4-7f42-9c86-4badcb2cbe17`, duration 287.8s, response sha256 `89038e1f01b71d168b8a02f17abcfbf34d970940402ec54a488cb4488c1e6be5`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r08-48dc2f`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "6681d9fb1c1163ae67252d61bc73c4e3c04cd11b",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All three pending findings are resolved. The moving-pad harness now measures actual expenditure, the failed-run register identifies the skipped checks, and lab release is explicitly reported. The controller gate passed on the exact candidate. The remaining native limitations are documented and remain outside any release qualification claim.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for 6681d9fb1c1163ae67252d61bc73c4e3c04cd11b, exit code 0 and unchanged worktree. The supplied log matches its recorded SHA-256 and reports 885 behavior tests, 7 build-input tests and 114 runtime-lab tests passing.",
      "Confirmed execution of the controller-motion self-test containing the new debit, failed-read and missing-reading rejection cases, together with the existing timing, column, Stop and cancel controls.",
      "Verified the candidate commit, merge base, integrated Sprint 17 ancestry and identical product source and manifest between 77b3fddc and H. The repair diff passes git diff --check.",
      "Reconciled the 57 run IDs in the round 2\u20136 registers and the three additional round-7 run IDs against the reported release coverage."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, native contract, reservation protocol, developer report, transcript guide and prior findings ledger.",
      "The complete correction diff from b1f62466 to 6681d9fb and the relevant historical verifier versions.",
      "ChargeSampler, MovingPadScenario, DirectPadScenario, ProductAccess, FlightApi, TurnBudget, FlightPadDestinations, VirtualPad and the controller verifier and fixtures.",
      "Sprint 18 evidence register, historical failed predicates, frozen qualification results, candidate package receipts, player guide and launcher release handling."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log, without independent native execution transcripts.",
      "Native results and release outcomes were reviewed from the sanitized run register. Private runtime records, guard snapshots, clips, candidate ZIP and practice sheet were unavailable for independent inspection.",
      "The new native observations were recorded at 0b38cb66 and 03fe488a. The final commit changes documentation only. Flight alone used the earlier timing sampler, while the final timing sampler was exercised on Call of the Wild.",
      "All three latest native scenarios failed overall. The successful moving-stick observations establish focused coverage only. The paid paused controller edit remains unobserved under a genuine pause.",
      "No builds, native runs, network operations or workspace writes were performed during this read-only review."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "FlightSpentSeconds exposes the cumulative TurnBudget debit. The sampler takes its before-and-after difference and independently accumulates positive changes in the flyer's native move-action cooldown during LateUpdate.",
      "The controlled timing observation now retains the latest frame ending inside 0.20\u20130.30 seconds. First green and the subsequent press remain separate observations, with the existing movement, identity and endpoint bounds intact.",
      "The historical and current paid-controller verifiers check the pending flag before the observed pause states, edit accounting and paid landing. The revised register follows that order.",
      "The launcher writes restoration before final release and separately records the Flight lock and neutral reservation outcomes."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The round-7 evidence description says the movement debit is measured on every frame and describes the rejecting fixtures as the same for cancel. Flight's cumulative debit is read at trial boundaries, while cooldown increases are sampled per frame. The cancel fixtures exercise positive debits and an absent charge object, but the individual missing debit field and failed-read mutations are on redirect trials.",
      "basis": {
        "consequence": "A reader could infer more granular Flight measurements and more extensive cancel-specific fixture coverage than the implementation provides. The implemented measurements and verifier predicates still establish the required behavior on this candidate.",
        "evidence": "ChargeSampler.cs lines 35\u201338 and 48\u201353 read Flight's cumulative total at the boundaries. Lines 57\u201370 accumulate cooldown changes per frame. Test-RuntimeLab.ps1 lines 3315\u20133319 distinguish the redirect and cancel mutations.",
        "kind": "follow_up",
        "origin": "new_evidence",
        "origin_rationale": "The round-7 evidence paragraph was introduced by this correction and can describe the verified measurements more precisely.",
        "reference": "evidence:source:docs/evidence/s18/README.md:75-100,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3318-3319",
        "related_to": []
      },
      "blocking_rationale": "The underlying cumulative debit observation is sufficient, and the verifier already rejects missing and failed readings for both paths. This is a narrow reporting clarification.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The evidence description distinguishes the whole-trial cumulative Flight delta from per-frame cooldown sampling and identifies which negative fixtures exercise each path.",
      "id": "R8-F1",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 80
      },
      "priority": "P3",
      "requested_correction": "Clarify the sampling intervals and narrow the cancel fixture description to the mutations actually present, or add the two corresponding cancel mutations.",
      "requested_evidence": "The evidence paragraph agrees with the sampler and fixture source. No native rerun is needed for a wording change.",
      "title": "Describe debit sampling and cancel fixture coverage more precisely",
      "trigger": "Compare the new round-7 measurement and fixture description with ChargeSampler and the controller self-test."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F12",
      "rationale": "The register now explicitly connects 045803Z and 051916Z to bad combat pad pending on controller turn 2 and names the skipped pause readings, edit origin and price, and paid landing. The historical verifier versions confirm this order. The separate 050142Z timing failure is preserved, and the new 055217Z timing failure identifies the remaining Stop checks, cancel accounting and both controller turns as unevaluated."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The sampler starts before each old order and spans completion or cancellation. It records Flight's cumulative debit delta and native cooldown increases, counts successful frame reads only, and separately records errors. The verifier requires both debit measurements, zero failed reads and the existing exploration and settlement conditions for every trial and cancel. The executed fixtures reject positive Flight and native debits with otherwise clean counters, a failed read and missing debit evidence. The 0.17-second preview and 3.470 m column controls remain. The sanitized register reports zero debit on both stacks while retaining the failed timing attempt."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F1",
      "rationale": "The aggregate release statement covers all 57 registered runs from 213523Z through 051916Z, including the five previously cited transactions and failed scenarios. It explicitly reports flight_lock_released true and neutral reservation release after clean restoration with the owner profile unchanged. The three additional runs carry the same explicit release statement."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r08-48dc2f",
  "round": 8,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The correction adds measured exploration expenditure for reversal, vertical edit, delayed Stop and cancel, preserves the strict preview timing and continued-movement checks, and completes the requested historical failure and lab-release reporting. Product source and the packaged candidate remain unchanged. The development candidate is ready for owner review.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on controller delivery, original controller climb confirmation, visual behavior and playability using the candidate practice sheet.",
      "Acceptance of the mixed-party behavior and the documented native setup limitations.",
      "Merge, wider qualification and release decisions remain with the owner."
    ],
    "scope_reviewed": "Round 8 correction and its affected paths, including controller input consumption, exploration and paid-pad sequencing, charge sources, frame sampling, positive and rejecting verifier fixtures, historical failure ordering, launch transaction release and candidate identity. Earlier verified movement repairs were checked against the ledger and relevant evidence without reopening unrelated code.",
    "unresolved_questions": [
      "A genuine paused paid-controller edit, original controller climb confirmation in real-time combat and the Flight-disabled walker stopping comparison remain unobserved.",
      "The original formation route still encounters the game's dialogue lock. The isolated Call of the Wild interruption and the historical FormationTake failures remain documented.",
      "Other carried-forward cases include moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, physical controller doorway traversal, real-time cancellation after disable, saving during a grounded passage walk and the previously blocked lifecycle and combat controls."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
