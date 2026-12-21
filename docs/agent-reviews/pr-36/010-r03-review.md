<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r03-review part=1/1 sha256=bc9752ac3d57ba8797b20f06913b5b39afde09a701d301608f834fdd0fcf5045 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `9d9162eb44`

**Decision:** `changes_required` — The Wings inventory and existing-spell compatibility repairs are verified. Two Stage A validation obligations remain incomplete. The save experiment cannot establish the prepared shortcut's usability, and the qualification gate still accepts missing critical measurements.

Continuation for Claude

Complete R1-F5 by establishing whether the restored Wizard shortcut can use the remaining prepared Fly. Preserve the distinction between the two prepared copies, or demonstrate the game's equivalent shared-use behavior. Complete R1-F7 by rejecting missing acquisition observations, incomplete or mismatched reader state and contradictory refusal evidence through the normal verdict path. Make the positive gate fixtures contain the required observations and add negative cases that preserve passing labels. Retain the verified timing, rank, Wings and fixture corrections. Run the required Windows gate and requalify affected native observations with fresh matching writers through the isolated lab. Keep Flight's own registration confined to the lab and preserve the documented removal limitation. Recipient controls, airborne movement, descent and airborne persistence remain outside this draft.

#### Findings

**R1-F5** · P1 · evidence_gap · blocks readiness — Establish the restored prepared Fly shortcut's actual usability
- Location: `tools/RuntimeHarness/SpellTrial.cs:337`; acceptance: A5
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: earlier_omission (This continues the precise prepared-slot backing issue identified in R1-F5. The repair verifies ownership and other action identities, but the actual two-copy experiment still cannot establish whether access to the surviving prepared cast was preserved. A5 requires recording dead slots before this save representation receives credit.)
- Consequence: The experiment can report a preserved, usable Fly shortcut without establishing that the restored shortcut still provides access to the remaining prepared cast. This leaves the required dead-slot observation unresolved.
- Evidence: SpellTrial.cs lines 278–301 prepare two copies and cast one. Lines 317–320 serialize their availability separately. Lines 333–338 derive shortcut usability solely from membership and line 356 omits the backing slot. SpellStateCheck.cs lines 38–41 compare the resulting strings. SpellStateCheckTests.cs lines 24–30 supply preclassified usable or unusable strings. STAGE-A.md lines 58–65 claim actual shortcut usability.
- Trigger: The Wizard saves with two prepared Fly copies, one spent. A cold load restores the same book and bar GUID but changes the shortcut's backing to the spent copy or otherwise leaves the shortcut unable to use the available copy.
- Expected: The writer and successful readers establish that the Wizard's Fly shortcut has valid backing and can access the remaining prepared use. If the game treats identical prepared copies as interchangeable, establish that behavior through the native shortcut's effective availability.
- Actual: For a memorized spell, SpellState labels the shortcut usable whenever its SpellSlot is a member of the owner's spellbook. The bar record contains the spell GUID and ownership flag, but no backing slot identity, availability or native shortcut-validity observation. The separate prepared-slot array records one spent and one available Fly without identifying which one backs the shortcut. Both bindings therefore produce the same comparison record.
- Why it blocks / does not: The owner explicitly requires inspection of prepared slots and dead shortcuts in the early removal experiment. The existing evidence establishes spellbook membership but leaves the relevant shortcut behavior unobserved.
- Requested correction: Record the relevant spellbook and prepared-slot binding and its availability, or measure the shortcut's native validity and effective castable uses where the engine pools identical copies. Compare this observation across the writer and readers and validate the initial baseline. Keep the existing typed diagnostics and other action and effect comparisons.
- Requested evidence: Demonstrate a negative case in which a shortcut loses access to the available prepared use while the spellbook still contains the same two Fly entries. Provide refreshed writer and successful cold-reader observations on both stacks, including the Call of the Wild absent-write-return chain, showing that the surviving use remains accessible.

**R1-F7** · P2 · required_gap · blocks readiness — Reject incomplete acquisition, cold-load and refusal evidence in the S13 gate
- Location: `scripts/runtime/FlightLab.Common.ps1:1718`; acceptance: A1, A4, A5, A6
- Basis: `requirement` — mission,exit:2; origin: earlier_omission (This continues R1-F7's existing evidence-validation obligation. The repair adds several effective checks, yet its own passing full-verdict fixture demonstrates acceptance of empty measurements for required Stage A behavior. The mission explicitly requires these omissions to fail qualification.)
- Consequence: Mandatory acquisition, save-preservation and archive-integrity evidence can disappear or contradict the recorded outcome while the normal verdict remains green. This defeats the mission's explicit rejection of missing, empty and mismatched evidence.
- Evidence: Test-RuntimeLab.ps1 lines 2042–2049 and 2068–2075 construct and accept the abbreviated cast result through Get-RunVerdict. Lines 2127–2132 accept readers without typed diagnostic records or archive contents, and lines 2143–2149 and 2161–2166 accept abbreviated refusal and graph records. FlightLab.Common.ps1 lines 1703–1716, 1718–1739 and 1745–1769 leave these measurements unchecked. Its generic verdict at lines 3452–3459 checks names and passing flags. FlightSaveTrials.ps1 lines 94–120 verify the file against countedHash but never compare inputAfterSha256 with it. SpellTrial.cs lines 188–190 already emit the affirmative archive comparison.
- Trigger: Replay an otherwise passing S13 result after removing the level-up measurements, replacing reader members with empty or mismatched records, or contradicting the refusal's archive comparison while retaining its passing labels.
- Expected: The normal verdict requires the substantive measurements supporting each critical Stage A claim. Successful trial records contain complete, stack-consistent participants and observations. Refusal evidence includes an affirmative archive comparison consistent with the measured hashes. Missing measurements cannot be interpreted as successful empty values.
- Actual: The new positive full-verdict cast test fills every missing required check with null data, including both level-up observations, the grounded control and the injection control, and asserts that this passes. The survey accepts a graph containing only matches=true. Successful readers need only four party entries and a null difference, so even four empty objects or a party from the other stack can pass. The refusal branch checks hash syntax and a null refusalProblem but ignores the persisted archiveUnchanged observation and does not require inputAfterSha256 to agree with countedHash. Missing hook-after fields also convert to the expected empty string.
- Why it blocks / does not: The mission requires normal gates to reject missing, stale, empty, wrong-character and wrong-stack evidence. The remaining failures concern required casting and removal claims, including the central archive-preservation experiment.
- Requested correction: Validate the required level-up selections, grounded and injection controls, graph observations and hook state. Validate successful reader members, roles, stack-specific spell identities, diagnostic records and the state used by the returning reader. Require the refusal's affirmative archive comparison and consistency between recorded final hashes. Replace abbreviated positive fixtures with complete measurements and retain the repaired seed, cancellation and expenditure checks.
- Requested evidence: Through Get-RunVerdict with otherwise valid records and passing labels, reject null level-up data, a graph reduced to its verdict, a missing hook-after measurement, four empty or wrong-stack reader members, missing load diagnostics, a false or absent archive comparison and a conflicting final hash. Demonstrate complete passing records for both stacks and rerun scripts/Test.ps1 on the corrected candidate.

#### Prior finding assessments

- **R1-F2** — `fix_verified` — The inventory now obtains buff GUIDs from FlightSourceToggles backed by FlightSources.Supported, resolves all 14 before scanning and checks positive and ordinary-buff negative controls. Both fresh inventories report 14 declared, resolved and recognized. The empty-set control distinguishes the vanilla identity dependency from Call of the Wild's additional effect components. Gate negatives cover zero and incomplete counts.
- **R1-F4** — `fix_verified` — Native facts now require Standard timing without a full-round action and inspect the duration's selected ValueRank, base, progression and limits. FlyGraph rejects incompatible timing and rank facts, and the registration plan withholds a duplicate. The fresh Call of the Wild inventory reports Standard and Default:CasterLevel:AsIs with neither limit. The offline negative cases passed.
- **R1-F5** — `fix_rejected` — Verified the earlier log subscription, warning-level capture, non-spell identities, ownership checks, activity and suppression comparisons, and refreshed per-member records. The prepared shortcut still receives its usable flag from book membership alone. The experiment with one available and one spent copy cannot establish the shortcut's effective access to the available cast.
- **R1-F7** — `fix_rejected` — Verified the fixture hash pin and substantial improvements to inventory controls, casting recipient, cancellation, expenditure, writer baseline and refusal diagnostics. The passing full-verdict test still supplies null acquisition and control data, successful readers are checked only for party count, and the refusal verdict does not enforce its affirmative archive comparison or final-hash consistency.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, developer report, transcript, controller receipt and log, prior findings ledger and round 2 to round 3 repair diff.; FlightSourceToggles, the canonical Wings declarations, inventory detector and controls, spell registration plan, native graph extraction, effect recognition and survey.; Casting, level-up, cancellation, expenditure, dispel and negative-control paths, plus the corresponding offline and runtime-lab tests.; SpellTrial, SpellStateCheck, save boundaries, writer verification, fixture staging, scenario dispatch, mod roster verification, Get-RunVerdict and Get-SpellProblems.; Sanitized two-stack inventory, casting, cold-load, removal, return, late-write and hover-unload observations, including the retained failed attempts.
- **Executed verification:** Verified the detached candidate, merge base, mission digest and controller gate log digest against the supplied inputs.; The controller receipt for scripts/Test.ps1 binds to 9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b, records an unchanged worktree and exit code 0, and confirms 631 behavior tests, 7 build-input checks and 87 runtime-lab checks passed.; Confirmed the gate's product SHA-256 matches the published native product hash c288d92a3bd4e08e255010d5beb11b7a6abc5c478a901a56c8e2dd0e2c256e4e. The manifest hash also matches.; Checked all 18 completed native records in STAGE-A.json, covering 190 passing checks. Their source, product-presence status, harness, restoration and release fields are consistent. All six recorded transfers identify an earlier writer on the same stack.; Confirmed that fc187bdd2e9991d3c2d50ca61aef4785b83772d7 through the candidate changes only documentation and sanitized evidence. The repair diff passes git diff --check.
- **Source inspection only:** The native compatibility adapter reads standard versus full-round timing and the selected duration rank's configuration. Incompatible facts lead to withholding registration.; The inventory obtains the 14 canonical buff identities directly and resolves them before scanning. The Wings validators remain unchanged.; The save harness subscribes before opening the archive, records typed diagnostics, compares action identities and ownership, and checks Fly activity and suppression.; The launcher pins the fast-start fixture bytes for S13 scenarios and validates the staged Call of the Wild assembly and settings.
- **Required gaps:** The prepared shortcut observation cannot distinguish its backing available Fly slot from the spent copy or establish equivalent native shortcut usability.; The S13 gate still accepts records missing core acquisition observations, substantive reader state or affirmative, internally consistent refusal proof.
- **Limitations:** The sandbox permits source and evidence inspection only. I did not rerun builds, tests or native scenarios.; The foreground session transcript exposes the controller test receipt only. Native conclusions rely on the committed sanitized observations and inspected collection code. Private runtime results, game assemblies, archives, logs and reservation records were unavailable.; The incompatible timing and rank negatives exercise Core facts. Native observations establish the supported Call of the Wild graph, without exercising a modified third-party graph.

#### Summary

- **Delivered behavior:** Stage A implements lab-only Fly registration on the shared Sorcerer/Wizard list, recognizes the compatible Call of the Wild spell separately from Wings, and leaves spell takeoff disabled. Sanitized runs report legitimate acquisition, cancellation, expenditure, timed effects and exact dispel on both stacks. The Flight-alone save remains unloadable without registration, with the documented recovery configuration and pre-learning fixture retained. The Call of the Wild removal and return chain reports successful loads and walks. Both Wings regressions passed on each stack.
- **Scope reviewed:** Final Stage A correction review of R1-F2, R1-F4, R1-F5 and R1-F7. Adjacent paths inspected include source declarations and resolution, library registration and unload, native effect extraction, level-up and casting commands, shortcut initialization, archive transfer and comparison, absent-product roster checks, fixture staging and normal verdict replay.
- **Pending later-phase work:** Separate enrolled drafts B–D cover recipient controls and pricing, controlled descent, airborne persistence, combined qualification and owner handoff.
- **Unresolved questions:** Whether the native memorized-spell shortcut can use the remaining Fly when its backing copy is spent is unobserved.
- **Remaining owner review:** Gameplay feel, physical input, visual behavior and release decisions remain owner judgments after combined sprint qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a2877e-9ecb-7cc3-ba52-0fed1b1764fc`, duration 371.2s, response sha256 `a9ea680f3b48391e01520d067a66c2d131255c0f9ab55edc23521b874dc691f8`, request `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r03-ca1efd`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The Wings inventory and existing-spell compatibility repairs are verified. Two Stage A validation obligations remain incomplete. The save experiment cannot establish the prepared shortcut's usability, and the qualification gate still accepts missing critical measurements.\n\nContinuation for Claude\n\nComplete R1-F5 by establishing whether the restored Wizard shortcut can use the remaining prepared Fly. Preserve the distinction between the two prepared copies, or demonstrate the game's equivalent shared-use behavior. Complete R1-F7 by rejecting missing acquisition observations, incomplete or mismatched reader state and contradictory refusal evidence through the normal verdict path. Make the positive gate fixtures contain the required observations and add negative cases that preserve passing labels. Retain the verified timing, rank, Wings and fixture corrections. Run the required Windows gate and requalify affected native observations with fresh matching writers through the isolated lab. Keep Flight's own registration confined to the lab and preserve the documented removal limitation. Recipient controls, airborne movement, descent and airborne persistence remain outside this draft.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached candidate, merge base, mission digest and controller gate log digest against the supplied inputs.",
      "The controller receipt for scripts/Test.ps1 binds to 9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b, records an unchanged worktree and exit code 0, and confirms 631 behavior tests, 7 build-input checks and 87 runtime-lab checks passed.",
      "Confirmed the gate's product SHA-256 matches the published native product hash c288d92a3bd4e08e255010d5beb11b7a6abc5c478a901a56c8e2dd0e2c256e4e. The manifest hash also matches.",
      "Checked all 18 completed native records in STAGE-A.json, covering 190 passing checks. Their source, product-presence status, harness, restoration and release fields are consistent. All six recorded transfers identify an earlier writer on the same stack.",
      "Confirmed that fc187bdd2e9991d3c2d50ca61aef4785b83772d7 through the candidate changes only documentation and sanitized evidence. The repair diff passes git diff --check."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, developer report, transcript, controller receipt and log, prior findings ledger and round 2 to round 3 repair diff.",
      "FlightSourceToggles, the canonical Wings declarations, inventory detector and controls, spell registration plan, native graph extraction, effect recognition and survey.",
      "Casting, level-up, cancellation, expenditure, dispel and negative-control paths, plus the corresponding offline and runtime-lab tests.",
      "SpellTrial, SpellStateCheck, save boundaries, writer verification, fixture staging, scenario dispatch, mod roster verification, Get-RunVerdict and Get-SpellProblems.",
      "Sanitized two-stack inventory, casting, cold-load, removal, return, late-write and hover-unload observations, including the retained failed attempts."
    ],
    "limitations": [
      "The sandbox permits source and evidence inspection only. I did not rerun builds, tests or native scenarios.",
      "The foreground session transcript exposes the controller test receipt only. Native conclusions rely on the committed sanitized observations and inspected collection code. Private runtime results, game assemblies, archives, logs and reservation records were unavailable.",
      "The incompatible timing and rank negatives exercise Core facts. Native observations establish the supported Call of the Wild graph, without exercising a modified third-party graph."
    ],
    "required_gaps": [
      "The prepared shortcut observation cannot distinguish its backing available Fly slot from the spent copy or establish equivalent native shortcut usability.",
      "The S13 gate still accepts records missing core acquisition observations, substantive reader state or affirmative, internally consistent refusal proof."
    ],
    "source_inspection_only": [
      "The native compatibility adapter reads standard versus full-round timing and the selected duration rank's configuration. Incompatible facts lead to withholding registration.",
      "The inventory obtains the 14 canonical buff identities directly and resolves them before scanning. The Wings validators remain unchanged.",
      "The save harness subscribes before opening the archive, records typed diagnostics, compares action identities and ownership, and checks Fly activity and suppression.",
      "The launcher pins the fast-start fixture bytes for S13 scenarios and validates the staged Call of the Wild assembly and settings."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "For a memorized spell, SpellState labels the shortcut usable whenever its SpellSlot is a member of the owner's spellbook. The bar record contains the spell GUID and ownership flag, but no backing slot identity, availability or native shortcut-validity observation. The separate prepared-slot array records one spent and one available Fly without identifying which one backs the shortcut. Both bindings therefore produce the same comparison record.",
      "basis": {
        "consequence": "The experiment can report a preserved, usable Fly shortcut without establishing that the restored shortcut still provides access to the remaining prepared cast. This leaves the required dead-slot observation unresolved.",
        "evidence": "SpellTrial.cs lines 278\u2013301 prepare two copies and cast one. Lines 317\u2013320 serialize their availability separately. Lines 333\u2013338 derive shortcut usability solely from membership and line 356 omits the backing slot. SpellStateCheck.cs lines 38\u201341 compare the resulting strings. SpellStateCheckTests.cs lines 24\u201330 supply preclassified usable or unusable strings. STAGE-A.md lines 58\u201365 claim actual shortcut usability.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues the precise prepared-slot backing issue identified in R1-F5. The repair verifies ownership and other action identities, but the actual two-copy experiment still cannot establish whether access to the surviving prepared cast was preserved. A5 requires recording dead slots before this save representation receives credit.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires inspection of prepared slots and dead shortcuts in the early removal experiment. The existing evidence establishes spellbook membership but leaves the relevant shortcut behavior unobserved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The writer and successful readers establish that the Wizard's Fly shortcut has valid backing and can access the remaining prepared use. If the game treats identical prepared copies as interchangeable, establish that behavior through the native shortcut's effective availability.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/SpellTrial.cs",
        "line": 337
      },
      "priority": "P1",
      "requested_correction": "Record the relevant spellbook and prepared-slot binding and its availability, or measure the shortcut's native validity and effective castable uses where the engine pools identical copies. Compare this observation across the writer and readers and validate the initial baseline. Keep the existing typed diagnostics and other action and effect comparisons.",
      "requested_evidence": "Demonstrate a negative case in which a shortcut loses access to the available prepared use while the spellbook still contains the same two Fly entries. Provide refreshed writer and successful cold-reader observations on both stacks, including the Call of the Wild absent-write-return chain, showing that the surviving use remains accessible.",
      "title": "Establish the restored prepared Fly shortcut's actual usability",
      "trigger": "The Wizard saves with two prepared Fly copies, one spent. A cold load restores the same book and bar GUID but changes the shortcut's backing to the spent copy or otherwise leaves the shortcut unable to use the available copy."
    },
    {
      "acceptance_ids": [
        "A1",
        "A4",
        "A5",
        "A6"
      ],
      "actual": "The new positive full-verdict cast test fills every missing required check with null data, including both level-up observations, the grounded control and the injection control, and asserts that this passes. The survey accepts a graph containing only matches=true. Successful readers need only four party entries and a null difference, so even four empty objects or a party from the other stack can pass. The refusal branch checks hash syntax and a null refusalProblem but ignores the persisted archiveUnchanged observation and does not require inputAfterSha256 to agree with countedHash. Missing hook-after fields also convert to the expected empty string.",
      "basis": {
        "consequence": "Mandatory acquisition, save-preservation and archive-integrity evidence can disappear or contradict the recorded outcome while the normal verdict remains green. This defeats the mission's explicit rejection of missing, empty and mismatched evidence.",
        "evidence": "Test-RuntimeLab.ps1 lines 2042\u20132049 and 2068\u20132075 construct and accept the abbreviated cast result through Get-RunVerdict. Lines 2127\u20132132 accept readers without typed diagnostic records or archive contents, and lines 2143\u20132149 and 2161\u20132166 accept abbreviated refusal and graph records. FlightLab.Common.ps1 lines 1703\u20131716, 1718\u20131739 and 1745\u20131769 leave these measurements unchecked. Its generic verdict at lines 3452\u20133459 checks names and passing flags. FlightSaveTrials.ps1 lines 94\u2013120 verify the file against countedHash but never compare inputAfterSha256 with it. SpellTrial.cs lines 188\u2013190 already emit the affirmative archive comparison.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F7's existing evidence-validation obligation. The repair adds several effective checks, yet its own passing full-verdict fixture demonstrates acceptance of empty measurements for required Stage A behavior. The mission explicitly requires these omissions to fail qualification.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission requires normal gates to reject missing, stale, empty, wrong-character and wrong-stack evidence. The remaining failures concern required casting and removal claims, including the central archive-preservation experiment.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The normal verdict requires the substantive measurements supporting each critical Stage A claim. Successful trial records contain complete, stack-consistent participants and observations. Refusal evidence includes an affirmative archive comparison consistent with the measured hashes. Missing measurements cannot be interpreted as successful empty values.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 1718
      },
      "priority": "P2",
      "requested_correction": "Validate the required level-up selections, grounded and injection controls, graph observations and hook state. Validate successful reader members, roles, stack-specific spell identities, diagnostic records and the state used by the returning reader. Require the refusal's affirmative archive comparison and consistency between recorded final hashes. Replace abbreviated positive fixtures with complete measurements and retain the repaired seed, cancellation and expenditure checks.",
      "requested_evidence": "Through Get-RunVerdict with otherwise valid records and passing labels, reject null level-up data, a graph reduced to its verdict, a missing hook-after measurement, four empty or wrong-stack reader members, missing load diagnostics, a false or absent archive comparison and a conflicting final hash. Demonstrate complete passing records for both stacks and rerun scripts/Test.ps1 on the corrected candidate.",
      "title": "Reject incomplete acquisition, cold-load and refusal evidence in the S13 gate",
      "trigger": "Replay an otherwise passing S13 result after removing the level-up measurements, replacing reader members with empty or mismatched records, or contradicting the refusal's archive comparison while retaining its passing labels."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The inventory now obtains buff GUIDs from FlightSourceToggles backed by FlightSources.Supported, resolves all 14 before scanning and checks positive and ordinary-buff negative controls. Both fresh inventories report 14 declared, resolved and recognized. The empty-set control distinguishes the vanilla identity dependency from Call of the Wild's additional effect components. Gate negatives cover zero and incomplete counts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Native facts now require Standard timing without a full-round action and inspect the duration's selected ValueRank, base, progression and limits. FlyGraph rejects incompatible timing and rank facts, and the registration plan withholds a duplicate. The fresh Call of the Wild inventory reports Standard and Default:CasterLevel:AsIs with neither limit. The offline negative cases passed."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "Verified the earlier log subscription, warning-level capture, non-spell identities, ownership checks, activity and suppression comparisons, and refreshed per-member records. The prepared shortcut still receives its usable flag from book membership alone. The experiment with one available and one spent copy cannot establish the shortcut's effective access to the available cast."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "Verified the fixture hash pin and substantial improvements to inventory controls, casting recipient, cancellation, expenditure, writer baseline and refusal diagnostics. The passing full-verdict test still supplies null acquisition and control data, successful readers are checked only for party count, and the refusal verdict does not enforce its affirmative archive comparison or final-hash consistency."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r03-ca1efd",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "Stage A implements lab-only Fly registration on the shared Sorcerer/Wizard list, recognizes the compatible Call of the Wild spell separately from Wings, and leaves spell takeoff disabled. Sanitized runs report legitimate acquisition, cancellation, expenditure, timed effects and exact dispel on both stacks. The Flight-alone save remains unloadable without registration, with the documented recovery configuration and pre-learning fixture retained. The Call of the Wild removal and return chain reports successful loads and walks. Both Wings regressions passed on each stack.",
    "pending_later_phase_work": [
      "Separate enrolled drafts B\u2013D cover recipient controls and pricing, controlled descent, airborne persistence, combined qualification and owner handoff."
    ],
    "remaining_owner_review": [
      "Gameplay feel, physical input, visual behavior and release decisions remain owner judgments after combined sprint qualification."
    ],
    "scope_reviewed": "Final Stage A correction review of R1-F2, R1-F4, R1-F5 and R1-F7. Adjacent paths inspected include source declarations and resolution, library registration and unload, native effect extraction, level-up and casting commands, shortcut initialization, archive transfer and comparison, absent-product roster checks, fixture staging and normal verdict replay.",
    "unresolved_questions": [
      "Whether the native memorized-spell shortcut can use the remaining Fly when its backing copy is spent is unobserved."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
