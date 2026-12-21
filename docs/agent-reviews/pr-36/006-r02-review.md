<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r02-review part=1/1 sha256=41452d79d2ba7d9d5ea8b435505df9453fadace0eb62925e9774a1541fcee9ae -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `68f07577a6`

**Decision:** `changes_required` — Four Stage A obligations remain open. The Windows gate passed, and the repairs to lab isolation, single-list registration, archive integrity and hook cleanup are verified. The inventory, existing-spell compatibility check, missing-mod observations and qualification verdicts still have material gaps.

## Continuation for Claude

Complete the inventory with a populated, verified Wings identity set. Validate existing Fly action timing and the actual caster-level duration expression. Capture missing-reference warnings and compare action bindings and active effect state across the cold-load trials. Strengthen the S13 verdicts so incomplete or contradictory observations and a substituted fixture cannot qualify.

Add negative tests that exercise these remaining failure paths. Requalify affected native cells on both supported stacks through the authorized gate, using fresh matching writers where required. Update the sanitized evidence and rerun scripts/Test.ps1 on the resulting candidate.

Keep Flight's own Fly confined to the isolated lab and retain the documented removal blocker and recovery fixture. Preserve the existing Wings validators, experimental defaults and save protections. Recipient flight, descent and airborne persistence belong to the separate dependent drafts.

#### Findings

**R1-F2** · P1 · evidence_gap · blocks readiness — Populate and verify the Wings identities used by the baseline inventory
- Location: `tools/RuntimeHarness/FlySpellInventory.cs:56`; acceptance: A1
- Basis: `required_evidence` — mission,exit:1,evidence:observation:docs/evidence/s13/STAGE-A.md; origin: new_evidence (The new inventory and its published results expose an incomplete Wings detection path in the attempted R1-F2 repair. This continues the required baseline inventory obligation.)
- Consequence: A spell applying an existing Wings buff can escape the claimed effect-based inventory. The Flight-alone result cannot establish absence through this recognition path.
- Evidence: FlySpellInventory.cs lines 55–56 consume the cached report and lines 138–145 rely on it for Wings. FlightSourceRegistry.cs lines 35–44 and 86 initialize and populate that report. FlightApi.cs lines 165–169 and 211 distinguish resolution from report retrieval. The separate post-registration survey explicitly resolves first at FlySpellSurvey.cs lines 129–131. STAGE-A.md claims the inventory covered Wings on both stacks.
- Trigger: Run s13-spell-inventory in a fresh process on the mod-free fast-start fixture before any source-resolution query.
- Expected: The original-library inventory verifies its Wings identity inputs before scanning effects, accounts for the relevant lists and action relationships, and reports any unexamined or unreadable paths.
- Actual: The new inventory reads FlightSourcesReport() before requesting source resolution. That API returns a copy of the last report, which starts empty. The ordinary fast-start fixture has no Flight resume member to trigger ResumeLoad.Apply, and the inventory path never reads FlightSourcesReady. Consequently FliesBuff can receive an empty Wings GUID set and miss vanilla Wings grants. The inventory does not require the expected identities or even a nonzero Wings toggle count.
- Why it blocks / does not: A1 expressly requires identifying flight-granting actions before registration. A detector operating without its source identities cannot establish that inventory.
- Requested correction: Resolve and validate the complete Wings identity set before using it, or obtain the canonical identities independently. Make an incomplete inventory fail qualification. Record the Wings detector's coverage and relevant original-list coverage alongside the existing effect and ownership observations.
- Requested evidence: Provide fresh registration-off inventories on both stacks showing all 14 expected Wings identities available to the scan, a positive control using known Wings grants, the relevant list and effect results, and rejection of an empty or incomplete identity set.

**R1-F4** · P1 · defect · blocks readiness — Reject existing Fly graphs with incompatible timing or duration ranks
- Location: `src/KingmakerFlight/Native/FlySpell.cs:265`; acceptance: A2, A3
- Basis: `requirement` — mission,exit:1,evidence:source:tests/KingmakerFlight.Tests/SpellSourcesTests.cs; origin: new_evidence (The new compatibility tests demonstrate several repaired graph checks but omit the timing and rank-selection cases explicitly at issue in R1-F4.)
- Consequence: Flight can recognize an incompatible spell as its supported magical source, contrary to the standard-action and effective-caster-level rules.
- Evidence: FlySpell.cs lines 257–296 construct the compatibility facts without command timing and reduce duration scaling to ValueType == Rank plus the dice test. SpellSources.cs lines 130–194 contain no timing fact. SpellSourcesTests.cs lines 54–90 set the scaling conclusion directly and test a second effect action, which cannot detect incorrect command timing. FlySpellSurvey.cs lines 148–155 check timing only for Flight's own ability.
- Trigger: The expected Call of the Wild ability and buff identities remain listed, but the ability becomes full-round or its duration uses a different rank while retaining ContextValueType.Rank.
- Expected: The supported existing Fly must have ordinary standard-action timing and an actual minutes-per-effective-caster-level duration expression. An incompatible graph must be rejected without adding another listed Fly.
- Actual: The repaired verifier checks target flags and the number of effect actions but never reads the existing ability's ActionType or IsFullRoundAction. It also treats any rank-valued duration bonus with no effective dice as caster-level scaling, without checking ValueRank or the rank calculation. An otherwise matching Fly with different command timing or a non-caster-level rank still receives Verified.
- Why it blocks / does not: A2 requires refusal of incompatible integrations. Positive casts using the pinned compatible graph cannot establish that changed graphs are refused.
- Requested correction: Include command timing and the behavior-critical rank selection and calculation in the native compatibility facts and refusal decision. Retain the new distinction between absence and incompatibility.
- Requested evidence: Add negative cases for a swift or full-round existing Fly and an otherwise valid minute-duration action using a different or non-CL rank calculation. Show that each is refused without a duplicate grant, and reconfirm the supported existing spell.

**R1-F5** · P1 · evidence_gap · blocks readiness — Capture actual load warnings and the remaining action and effect identities
- Location: `tools/RuntimeHarness/SpellTrial.cs:50`; acceptance: A5
- Basis: `required_evidence` — mission,exit:1,exit:2,evidence:observation:docs/evidence/s13/STAGE-A.md; origin: new_evidence (The new cold-load results repeat the warning-free and preserved-action conclusions, but the repaired collection code still omits observations identified in R1-F5.)
- Consequence: A missing-reference warning, an unrelated shortcut rebound to another action of the same type, or a disabled Fly effect can coexist with the published conclusion that every member and action survived unchanged.
- Evidence: SpellTrial.cs lines 48–53 filter out warnings, lines 112–114 subscribe after opening the archive, lines 319–334 reduce non-spell actions to a placeholder and lines 337–339 serialize only buff GUID, caster, CL and time. SpellStateCheck.cs lines 38–49 compare those reduced records. STAGE-A.md lines 50–62 claim exact comparison and no warnings, while STAGE-A.json publishes counts and loadWarnings values.
- Trigger: Cold-load a learned save that emits a missing-reference warning, swaps two valid same-type toolbar actions, or restores a Fly buff in a suppressed state.
- Expected: Capture relevant warning-level diagnostics throughout archive opening and loading. Compare stable identities and backing for the actions actually present, and verify that the intended active Fly effects remain active and unsuppressed.
- Actual: LoadLog still discards LogType.Warning and is subscribed only after LoadZipSave. The successful-load records nevertheless report zero warnings. Non-spell bar entries still share a '-' identity and compare only index, runtime type and IsBad. Prepared shortcut usability checks membership in a spellbook without recording the precise bound slot or its owner. Fly effect records omit active and suppressed state. Equal-count substitutions and inactive effects can therefore survive Difference with no reported change.
- Why it blocks / does not: The early removal experiment explicitly requires inspection of other actions, missing-reference warnings and dead slots. These omissions affect the central safe-removal conclusion.
- Requested correction: Collect and distinguish warnings, errors and exceptions from the beginning of load. Record the actual non-spell action bindings, relevant spellbook and slot ownership, and Fly active/suppressed state. Validate the writer's baseline as well as equality on the reader. Correct or qualify the published observations until remeasured.
- Requested evidence: Add negatives for a warning-only missing reference, a same-type action substitution, an invalid or misbound shortcut and a suppressed effect. Provide fresh cold controls and the Call of the Wild absent-write-return chain with sanitized per-participant comparison and diagnostic outcomes.

**R1-F7** · P2 · required_gap · blocks readiness — Reject incomplete S13 measurements and substituted fast-start fixtures
- Location: `scripts/runtime/FlightLab.Common.ps1:1618`; acceptance: A1, A4, A5, A6
- Basis: `requirement` — mission,exit:2,evidence:source:tests/runtime/Test-RuntimeLab.ps1; origin: new_evidence (The new runtime self-tests provide concrete examples of incomplete measurements accepted by the attempted R1-F7 repair. The mission explicitly requires rejection of missing, empty and wrong-character evidence.)
- Consequence: Incomplete, wrong-character or contradictory evidence can pass qualification with passing labels. A different save under the fast-start filename can qualify the inventory, survey and cast scenarios.
- Evidence: FlightLab.Common.ps1 lines 1618–1675 implement these checks. The generic verdict at lines 3356–3363 checks prefixes and passed flags. Test-RuntimeLab.ps1 lines 2054–2062 accept a refusal with an empty unresolved list and a loaded reader without party state, and lines 2067–2071 accept a survey without graph observations. FlightSaveTrials.ps1 lines 46–49 check the filename and roster, while Invoke-NativeScenario.ps1 line 82 restricts SeedHash enforcement to $trial.
- Trigger: Replay an otherwise valid S13 result with passing labels but missing or contradictory observation data, or stage a different fixture under the authorized filename.
- Expected: The gate verifies critical persisted measurements for every S13 scenario, binds participants to independently recorded roles and the supported stack, validates the distinct successful and refused trial observations, and enforces the verified seed identity.
- Actual: Get-SpellProblems validates a subset of the required observations. A passing survey can lose its graph data, a Wizard recipient may be absent or any ID other than the caster, and expenditure and cancellation measurements are not checked. Successful readers need no recorded party state. The refusal branch accepts a nonempty inputAfterSha256 with a null or missing refusalProblem even without the observed exception, unresolved identities or archive comparison. The new self-tests explicitly accept such abbreviated trial and survey records. Assert-SpellRun also checks only the fixture name, while the seed hash check still applies exclusively to save trials.
- Why it blocks / does not: The normal qualification gate must reject missing and mismatched evidence. The new checks improve several branches but still permit the failure modes that prompted the original finding.
- Requested correction: Validate the missing inventory, graph, participant, expenditure, cancellation and cold-state measurements. Require affirmative refusal comparison and diagnostic evidence consistent with the input and final hashes. Distinguish absent fields from legitimate empty measurements. Apply the existing seed hash pin to all S13 scenarios and exercise the checks through the normal verdict path.
- Requested evidence: Show negative gate tests retaining all passing labels while removing the graph or party state, supplying a different non-caster recipient, contradicting slot expenditure, omitting refusal diagnostics or comparison, and substituting fixture bytes under the approved filename. Retain complete valid records for both stacks and rerun the required gate.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The persistent player option and settings field are gone. RequestFromLab requires the isolated company's identity, the lab request argument and a pre-library request. Ordinary settings cannot enable registration. The inventory, registered survey and matching Flight-present cold control support the documented lab-only recovery configuration and retained pre-learning fixture.
- **R1-F2** — `fix_rejected` — The new registration-off inventory separates the baseline from the registered survey and records direct effect relationships, ownership, spellbooks and debug exclusions. Its Wings identity lookup still reads an unpopulated cached report in the fresh inventory process, leaving a required detection path unverified.
- **R1-F3** — `fix_verified` — The manual grant is restricted to the shared Wizard list. The native survey scans actual list membership and rejects duplicate entries. The records show WizardSpellList@3 alone on Flight and no Flight-owned list entry alongside Call of the Wild. Both learning paths were recorded.
- **R1-F4** — `fix_rejected` — The tri-state decision, missing-list handling, target checks and withholding beside an incompatible Fly repair important branches. Existing-spell timing remains unchecked, and the native duration test cannot distinguish a caster-level rank from another rank.
- **R1-F5** — `fix_rejected` — The new spell GUID, prepared-slot, spontaneous-use and unrelated-character comparisons are substantive improvements. Warning-level messages remain excluded, non-spell action identities are still absent, and restored Fly activity and suppression are not compared.
- **R1-F6** — `fix_verified` — The refusal branch now compares the archive with its original bytes or validates the single native counter increment across all members. It requires zero save operations, no control, the game's load exception and exactly the two unresolved Flight identities. The recorded refusal reports a counter-only change, and the previous specific Player.PostLoad attribution was withdrawn. This verifies the observed refusal and archive protection, with the underlying deserialization cause still unobserved. Replay enforcement remains under R1-F7.
- **R1-F7** — `fix_rejected` — The pinned Call of the Wild roster, effect owner, CL, selected identity comparisons and walk checks improve the gate. The new positive self-test records demonstrate that missing graph, cold-state and refusal observations still pass the scenario-specific validator. The non-save scenarios also lack the seed hash pin.
- **R1-F8** — `fix_verified` — Localization installation is restricted to registered lab runs, the library postfix removes itself, and FlySpell.Remove participates in full unload. Both inventories report no text and no spell hooks, both registered surveys report localization only before unload and no hooks afterward, and both stacks retain passing late-write and hover-unload records.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, developer report, transcript guide, gate receipt and log, prior findings ledger and repair diff.; Core spell identities and compatibility rules, native registration, localization, unload, recognition and the unchanged Wings registry.; Inventory, survey, cast and save harnesses, the save boundary, archive comparison, producer transfer checks, scenario admission and verdict implementation.; New offline and runtime-lab tests, docs/FLY-SPELL.md and the Stage A Markdown and JSON evidence.
- **Executed verification:** Confirmed the detached candidate, merge base and tested parent with git. The only changes from tested source 9e16008b157554a296b86347b17e8823713936b9 to the candidate are four documentation and evidence files.; Verified the mission SHA-256 and controller gate log SHA-256 against the supplied inputs.; Confirmed the controller's scripts/Test.ps1 receipt on 68f07577a6259086b1b6035e6ca3d80d437e7020, exit code 0, unchanged worktree, 630 behavior tests, 7 build-input checks and 87 runtime-lab self-tests passed.; Matched the gate's product DLL SHA-256 b0c7fd6dfce6374fc98d153df2c3146f346ce64b7f8f9bca47b5625ed2193bc0 and the snapshot's Info.json hash to the Stage A record.; Checked the sanitized native records for 18 distinct completed runs, 188 reported passing checks, consistent build identities, six same-stack writer links and reported restoration and release. Twelve failed attempts are retained separately.; Ran git diff --check on the repair range with no reported whitespace errors.
- **Source inspection only:** Removal of the player-facing spell setting and the guarded lab request establish the ordinary and stale-setting registration boundary.; The compatibility, inventory, warning-capture and verdict failure paths were inspected in source. Their counterexamples were not executed in the game.; The archive comparison and hook-removal implementations were traced through their callers and compared with the recorded gate and native observations.
- **Required gaps:** The pre-registration inventory can evaluate Wings grants with an empty identity set.; The existing Fly verifier omits standard-action timing and does not establish that the selected rank actually represents effective caster level.; The removal experiment still discards warnings and cannot distinguish several action-binding and effect-state changes.; The S13 verdicts still accept incomplete structured observations, and non-save S13 scenarios do not enforce the fixture's pinned hash.
- **Limitations:** The read-only review did not build, launch the game, execute runtime workflows or access the network.; The foreground transcript supplies the controller's offline gate receipt only. Native observations are assessed from the committed sanitized records and their generating code. Private runtime results, saves, raw logs, screenshots and reservation receipts were unavailable.; The refusal record establishes the unresolved identities and observed load failure. The particular failing deserialization remains unobserved.; Casting evidence uses injected game operations. Physical input and metamagic behavior were not demonstrated.

#### Summary

- **Delivered behavior:** The candidate confines Flight's own Fly to requested lab sessions, limits its manual grant to the shared Sorcerer/Wizard list, and preserves the separate Wings validators. The recorded native runs demonstrate acquisition, preparation, cancellation, casting and successful exact-instance dispel on both stacks. Flight-alone removal still prevents loading the learned save, so ordinary use remains blocked under the authorized Stage A fallback. The Call of the Wild removal and return sequence completed, subject to the remaining observation gaps.
- **Scope reviewed:** Final Stage A correction review of all eight prior findings. Adjacent paths inspected include library and localization lifetimes, default settings, Wings registry initialization, effect recognition, native casting and dispel observation, save admission and cleanup, archive member comparisons, writer verification, roster and fixture enforcement, verdict replay and the existing unload regressions. Stages B through D are separate enrollments and were excluded from this verdict.
- **Pending later-phase work:** none
- **Unresolved questions:** The exact internal deserialization failure behind the Flight-absent refusal was not observed. The matching recovery control and unresolved GUIDs establish the practical limitation.
- **Remaining owner review:** Gameplay feel, physical input delivery and visual acceptance belong to the eventual combined sprint handoff.; The owner retains decisions about normal-use suitability and release after the separate dependent drafts and qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a2874a-a045-7d23-bf2c-4f3c38efecaa`, duration 601.1s, response sha256 `9d8363791847454cbd44a3fca6a794ed8903a163ef20b1a94ca23b302a6cda1b`, request `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r02-609af8`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "68f07577a6259086b1b6035e6ca3d80d437e7020",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Four Stage A obligations remain open. The Windows gate passed, and the repairs to lab isolation, single-list registration, archive integrity and hook cleanup are verified. The inventory, existing-spell compatibility check, missing-mod observations and qualification verdicts still have material gaps.\n\n## Continuation for Claude\n\nComplete the inventory with a populated, verified Wings identity set. Validate existing Fly action timing and the actual caster-level duration expression. Capture missing-reference warnings and compare action bindings and active effect state across the cold-load trials. Strengthen the S13 verdicts so incomplete or contradictory observations and a substituted fixture cannot qualify.\n\nAdd negative tests that exercise these remaining failure paths. Requalify affected native cells on both supported stacks through the authorized gate, using fresh matching writers where required. Update the sanitized evidence and rerun scripts/Test.ps1 on the resulting candidate.\n\nKeep Flight's own Fly confined to the isolated lab and retain the documented removal blocker and recovery fixture. Preserve the existing Wings validators, experimental defaults and save protections. Recipient flight, descent and airborne persistence belong to the separate dependent drafts.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached candidate, merge base and tested parent with git. The only changes from tested source 9e16008b157554a296b86347b17e8823713936b9 to the candidate are four documentation and evidence files.",
      "Verified the mission SHA-256 and controller gate log SHA-256 against the supplied inputs.",
      "Confirmed the controller's scripts/Test.ps1 receipt on 68f07577a6259086b1b6035e6ca3d80d437e7020, exit code 0, unchanged worktree, 630 behavior tests, 7 build-input checks and 87 runtime-lab self-tests passed.",
      "Matched the gate's product DLL SHA-256 b0c7fd6dfce6374fc98d153df2c3146f346ce64b7f8f9bca47b5625ed2193bc0 and the snapshot's Info.json hash to the Stage A record.",
      "Checked the sanitized native records for 18 distinct completed runs, 188 reported passing checks, consistent build identities, six same-stack writer links and reported restoration and release. Twelve failed attempts are retained separately.",
      "Ran git diff --check on the repair range with no reported whitespace errors."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, developer report, transcript guide, gate receipt and log, prior findings ledger and repair diff.",
      "Core spell identities and compatibility rules, native registration, localization, unload, recognition and the unchanged Wings registry.",
      "Inventory, survey, cast and save harnesses, the save boundary, archive comparison, producer transfer checks, scenario admission and verdict implementation.",
      "New offline and runtime-lab tests, docs/FLY-SPELL.md and the Stage A Markdown and JSON evidence."
    ],
    "limitations": [
      "The read-only review did not build, launch the game, execute runtime workflows or access the network.",
      "The foreground transcript supplies the controller's offline gate receipt only. Native observations are assessed from the committed sanitized records and their generating code. Private runtime results, saves, raw logs, screenshots and reservation receipts were unavailable.",
      "The refusal record establishes the unresolved identities and observed load failure. The particular failing deserialization remains unobserved.",
      "Casting evidence uses injected game operations. Physical input and metamagic behavior were not demonstrated."
    ],
    "required_gaps": [
      "The pre-registration inventory can evaluate Wings grants with an empty identity set.",
      "The existing Fly verifier omits standard-action timing and does not establish that the selected rank actually represents effective caster level.",
      "The removal experiment still discards warnings and cannot distinguish several action-binding and effect-state changes.",
      "The S13 verdicts still accept incomplete structured observations, and non-save S13 scenarios do not enforce the fixture's pinned hash."
    ],
    "source_inspection_only": [
      "Removal of the player-facing spell setting and the guarded lab request establish the ordinary and stale-setting registration boundary.",
      "The compatibility, inventory, warning-capture and verdict failure paths were inspected in source. Their counterexamples were not executed in the game.",
      "The archive comparison and hook-removal implementations were traced through their callers and compared with the recorded gate and native observations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A1"
      ],
      "actual": "The new inventory reads FlightSourcesReport() before requesting source resolution. That API returns a copy of the last report, which starts empty. The ordinary fast-start fixture has no Flight resume member to trigger ResumeLoad.Apply, and the inventory path never reads FlightSourcesReady. Consequently FliesBuff can receive an empty Wings GUID set and miss vanilla Wings grants. The inventory does not require the expected identities or even a nonzero Wings toggle count.",
      "basis": {
        "consequence": "A spell applying an existing Wings buff can escape the claimed effect-based inventory. The Flight-alone result cannot establish absence through this recognition path.",
        "evidence": "FlySpellInventory.cs lines 55\u201356 consume the cached report and lines 138\u2013145 rely on it for Wings. FlightSourceRegistry.cs lines 35\u201344 and 86 initialize and populate that report. FlightApi.cs lines 165\u2013169 and 211 distinguish resolution from report retrieval. The separate post-registration survey explicitly resolves first at FlySpellSurvey.cs lines 129\u2013131. STAGE-A.md claims the inventory covered Wings on both stacks.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new inventory and its published results expose an incomplete Wings detection path in the attempted R1-F2 repair. This continues the required baseline inventory obligation.",
        "reference": "mission,exit:1,evidence:observation:docs/evidence/s13/STAGE-A.md",
        "related_to": []
      },
      "blocking_rationale": "A1 expressly requires identifying flight-granting actions before registration. A detector operating without its source identities cannot establish that inventory.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The original-library inventory verifies its Wings identity inputs before scanning effects, accounts for the relevant lists and action relationships, and reports any unexamined or unreadable paths.",
      "id": "R1-F2",
      "location": {
        "file": "tools/RuntimeHarness/FlySpellInventory.cs",
        "line": 56
      },
      "priority": "P1",
      "requested_correction": "Resolve and validate the complete Wings identity set before using it, or obtain the canonical identities independently. Make an incomplete inventory fail qualification. Record the Wings detector's coverage and relevant original-list coverage alongside the existing effect and ownership observations.",
      "requested_evidence": "Provide fresh registration-off inventories on both stacks showing all 14 expected Wings identities available to the scan, a positive control using known Wings grants, the relevant list and effect results, and rejection of an empty or incomplete identity set.",
      "title": "Populate and verify the Wings identities used by the baseline inventory",
      "trigger": "Run s13-spell-inventory in a fresh process on the mod-free fast-start fixture before any source-resolution query."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "The repaired verifier checks target flags and the number of effect actions but never reads the existing ability's ActionType or IsFullRoundAction. It also treats any rank-valued duration bonus with no effective dice as caster-level scaling, without checking ValueRank or the rank calculation. An otherwise matching Fly with different command timing or a non-caster-level rank still receives Verified.",
      "basis": {
        "consequence": "Flight can recognize an incompatible spell as its supported magical source, contrary to the standard-action and effective-caster-level rules.",
        "evidence": "FlySpell.cs lines 257\u2013296 construct the compatibility facts without command timing and reduce duration scaling to ValueType == Rank plus the dice test. SpellSources.cs lines 130\u2013194 contain no timing fact. SpellSourcesTests.cs lines 54\u201390 set the scaling conclusion directly and test a second effect action, which cannot detect incorrect command timing. FlySpellSurvey.cs lines 148\u2013155 check timing only for Flight's own ability.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new compatibility tests demonstrate several repaired graph checks but omit the timing and rank-selection cases explicitly at issue in R1-F4.",
        "reference": "mission,exit:1,evidence:source:tests/KingmakerFlight.Tests/SpellSourcesTests.cs",
        "related_to": []
      },
      "blocking_rationale": "A2 requires refusal of incompatible integrations. Positive casts using the pinned compatible graph cannot establish that changed graphs are refused.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The supported existing Fly must have ordinary standard-action timing and an actual minutes-per-effective-caster-level duration expression. An incompatible graph must be rejected without adding another listed Fly.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerFlight/Native/FlySpell.cs",
        "line": 265
      },
      "priority": "P1",
      "requested_correction": "Include command timing and the behavior-critical rank selection and calculation in the native compatibility facts and refusal decision. Retain the new distinction between absence and incompatibility.",
      "requested_evidence": "Add negative cases for a swift or full-round existing Fly and an otherwise valid minute-duration action using a different or non-CL rank calculation. Show that each is refused without a duplicate grant, and reconfirm the supported existing spell.",
      "title": "Reject existing Fly graphs with incompatible timing or duration ranks",
      "trigger": "The expected Call of the Wild ability and buff identities remain listed, but the ability becomes full-round or its duration uses a different rank while retaining ContextValueType.Rank."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "LoadLog still discards LogType.Warning and is subscribed only after LoadZipSave. The successful-load records nevertheless report zero warnings. Non-spell bar entries still share a '-' identity and compare only index, runtime type and IsBad. Prepared shortcut usability checks membership in a spellbook without recording the precise bound slot or its owner. Fly effect records omit active and suppressed state. Equal-count substitutions and inactive effects can therefore survive Difference with no reported change.",
      "basis": {
        "consequence": "A missing-reference warning, an unrelated shortcut rebound to another action of the same type, or a disabled Fly effect can coexist with the published conclusion that every member and action survived unchanged.",
        "evidence": "SpellTrial.cs lines 48\u201353 filter out warnings, lines 112\u2013114 subscribe after opening the archive, lines 319\u2013334 reduce non-spell actions to a placeholder and lines 337\u2013339 serialize only buff GUID, caster, CL and time. SpellStateCheck.cs lines 38\u201349 compare those reduced records. STAGE-A.md lines 50\u201362 claim exact comparison and no warnings, while STAGE-A.json publishes counts and loadWarnings values.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new cold-load results repeat the warning-free and preserved-action conclusions, but the repaired collection code still omits observations identified in R1-F5.",
        "reference": "mission,exit:1,exit:2,evidence:observation:docs/evidence/s13/STAGE-A.md",
        "related_to": []
      },
      "blocking_rationale": "The early removal experiment explicitly requires inspection of other actions, missing-reference warnings and dead slots. These omissions affect the central safe-removal conclusion.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Capture relevant warning-level diagnostics throughout archive opening and loading. Compare stable identities and backing for the actions actually present, and verify that the intended active Fly effects remain active and unsuppressed.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/SpellTrial.cs",
        "line": 50
      },
      "priority": "P1",
      "requested_correction": "Collect and distinguish warnings, errors and exceptions from the beginning of load. Record the actual non-spell action bindings, relevant spellbook and slot ownership, and Fly active/suppressed state. Validate the writer's baseline as well as equality on the reader. Correct or qualify the published observations until remeasured.",
      "requested_evidence": "Add negatives for a warning-only missing reference, a same-type action substitution, an invalid or misbound shortcut and a suppressed effect. Provide fresh cold controls and the Call of the Wild absent-write-return chain with sanitized per-participant comparison and diagnostic outcomes.",
      "title": "Capture actual load warnings and the remaining action and effect identities",
      "trigger": "Cold-load a learned save that emits a missing-reference warning, swaps two valid same-type toolbar actions, or restores a Fly buff in a suppressed state."
    },
    {
      "acceptance_ids": [
        "A1",
        "A4",
        "A5",
        "A6"
      ],
      "actual": "Get-SpellProblems validates a subset of the required observations. A passing survey can lose its graph data, a Wizard recipient may be absent or any ID other than the caster, and expenditure and cancellation measurements are not checked. Successful readers need no recorded party state. The refusal branch accepts a nonempty inputAfterSha256 with a null or missing refusalProblem even without the observed exception, unresolved identities or archive comparison. The new self-tests explicitly accept such abbreviated trial and survey records. Assert-SpellRun also checks only the fixture name, while the seed hash check still applies exclusively to save trials.",
      "basis": {
        "consequence": "Incomplete, wrong-character or contradictory evidence can pass qualification with passing labels. A different save under the fast-start filename can qualify the inventory, survey and cast scenarios.",
        "evidence": "FlightLab.Common.ps1 lines 1618\u20131675 implement these checks. The generic verdict at lines 3356\u20133363 checks prefixes and passed flags. Test-RuntimeLab.ps1 lines 2054\u20132062 accept a refusal with an empty unresolved list and a loaded reader without party state, and lines 2067\u20132071 accept a survey without graph observations. FlightSaveTrials.ps1 lines 46\u201349 check the filename and roster, while Invoke-NativeScenario.ps1 line 82 restricts SeedHash enforcement to $trial.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new runtime self-tests provide concrete examples of incomplete measurements accepted by the attempted R1-F7 repair. The mission explicitly requires rejection of missing, empty and wrong-character evidence.",
        "reference": "mission,exit:2,evidence:source:tests/runtime/Test-RuntimeLab.ps1",
        "related_to": []
      },
      "blocking_rationale": "The normal qualification gate must reject missing and mismatched evidence. The new checks improve several branches but still permit the failure modes that prompted the original finding.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The gate verifies critical persisted measurements for every S13 scenario, binds participants to independently recorded roles and the supported stack, validates the distinct successful and refused trial observations, and enforces the verified seed identity.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 1618
      },
      "priority": "P2",
      "requested_correction": "Validate the missing inventory, graph, participant, expenditure, cancellation and cold-state measurements. Require affirmative refusal comparison and diagnostic evidence consistent with the input and final hashes. Distinguish absent fields from legitimate empty measurements. Apply the existing seed hash pin to all S13 scenarios and exercise the checks through the normal verdict path.",
      "requested_evidence": "Show negative gate tests retaining all passing labels while removing the graph or party state, supplying a different non-caster recipient, contradicting slot expenditure, omitting refusal diagnostics or comparison, and substituting fixture bytes under the approved filename. Retain complete valid records for both stacks and rerun the required gate.",
      "title": "Reject incomplete S13 measurements and substituted fast-start fixtures",
      "trigger": "Replay an otherwise valid S13 result with passing labels but missing or contradictory observation data, or stage a different fixture under the authorized filename."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The persistent player option and settings field are gone. RequestFromLab requires the isolated company's identity, the lab request argument and a pre-library request. Ordinary settings cannot enable registration. The inventory, registered survey and matching Flight-present cold control support the documented lab-only recovery configuration and retained pre-learning fixture."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The new registration-off inventory separates the baseline from the registered survey and records direct effect relationships, ownership, spellbooks and debug exclusions. Its Wings identity lookup still reads an unpopulated cached report in the fresh inventory process, leaving a required detection path unverified."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The manual grant is restricted to the shared Wizard list. The native survey scans actual list membership and rejects duplicate entries. The records show WizardSpellList@3 alone on Flight and no Flight-owned list entry alongside Call of the Wild. Both learning paths were recorded."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F4",
      "rationale": "The tri-state decision, missing-list handling, target checks and withholding beside an incompatible Fly repair important branches. Existing-spell timing remains unchecked, and the native duration test cannot distinguish a caster-level rank from another rank."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The new spell GUID, prepared-slot, spontaneous-use and unrelated-character comparisons are substantive improvements. Warning-level messages remain excluded, non-spell action identities are still absent, and restored Fly activity and suppression are not compared."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The refusal branch now compares the archive with its original bytes or validates the single native counter increment across all members. It requires zero save operations, no control, the game's load exception and exactly the two unresolved Flight identities. The recorded refusal reports a counter-only change, and the previous specific Player.PostLoad attribution was withdrawn. This verifies the observed refusal and archive protection, with the underlying deserialization cause still unobserved. Replay enforcement remains under R1-F7."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The pinned Call of the Wild roster, effect owner, CL, selected identity comparisons and walk checks improve the gate. The new positive self-test records demonstrate that missing graph, cold-state and refusal observations still pass the scenario-specific validator. The non-save scenarios also lack the seed hash pin."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "Localization installation is restricted to registered lab runs, the library postfix removes itself, and FlySpell.Remove participates in full unload. Both inventories report no text and no spell hooks, both registered surveys report localization only before unload and no hooks afterward, and both stacks retain passing late-write and hover-unload records."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r02-609af8",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate confines Flight's own Fly to requested lab sessions, limits its manual grant to the shared Sorcerer/Wizard list, and preserves the separate Wings validators. The recorded native runs demonstrate acquisition, preparation, cancellation, casting and successful exact-instance dispel on both stacks. Flight-alone removal still prevents loading the learned save, so ordinary use remains blocked under the authorized Stage A fallback. The Call of the Wild removal and return sequence completed, subject to the remaining observation gaps.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Gameplay feel, physical input delivery and visual acceptance belong to the eventual combined sprint handoff.",
      "The owner retains decisions about normal-use suitability and release after the separate dependent drafts and qualification."
    ],
    "scope_reviewed": "Final Stage A correction review of all eight prior findings. Adjacent paths inspected include library and localization lifetimes, default settings, Wings registry initialization, effect recognition, native casting and dispel observation, save admission and cleanup, archive member comparisons, writer verification, roster and fixture enforcement, verdict replay and the existing unload regressions. Stages B through D are separate enrollments and were excluded from this verdict.",
    "unresolved_questions": [
      "The exact internal deserialization failure behind the Flight-absent refusal was not observed. The matching recovery control and unresolved GUIDs establish the practical limitation."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
