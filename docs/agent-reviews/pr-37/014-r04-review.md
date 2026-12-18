<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r04-review part=1/1 sha256=e5932427141d59738e37f02ae737a296b9e3cab9b16d1f1a0a8ad42c9c70aacf -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `977f6b0235`

**Decision:** `changes_required` — The two Wings behavior repairs are verified, and the revised UI evidence establishes the displayed indicators. Readiness still requires closing the remaining spell-evidence validation gap, completing the documented regression qualification and correcting the mixed-source test's interpretation.

Continuation for Claude

Keep the verified Wings and UI repairs. Make the budget verdict reject incomplete or non-live spell readings and contradictory command actors throughout the landing and repeat-takeoff cycle. Complete the same-build regression set required by docs/VALIDATION.md, retaining the failed Wings budget run and investigating its settlement without relaxing the existing acceptance bounds. Reconcile the mixed-source qualification claim with the actual starting threshold recorded in both fixtures. The offline transition test already provides useful independent coverage.

Use the existing authorized gates, isolated lab, reservation protocol and retry limits. Keep Stage B's lab-only boundary and experimental defaults intact. Expiry, airborne persistence and combined candidate qualification remain outside this draft. If qualification cannot be completed within the authorized limits, retain the precise outstanding blocker.

#### Findings

**R1-F9** · P1 · evidence_gap · blocks readiness — Repeat-takeoff evidence can still qualify without a live original spell or matching command actor
- Location: `scripts/runtime/FlightLab.Common.ps1:1875`; acceptance: B1, B2, B5
- Basis: `required_evidence` — mission,exit:2,evidence:source:scripts/runtime/FlightLab.Common.ps1:1870-1878; origin: new_evidence (The repaired field comparison now makes the remaining gap directly inspectable. This continues R1-F9's requirement to establish a live original effect and reject contradictory or wrong-character evidence.)
- Consequence: A budget run can qualify a repeat flight whose retained evidence says the effect is suppressed, expired or missing its identity, or whose command record belongs to another character.
- Evidence: FlightApi.cs:275-284 defines the serialized fields. FlySpell.cs:483-505 returns inactive and suppressed readings too. FlightSourceRegistry.cs:285-286 requires active and unsuppressed effects. FlightLab.Common.ps1:1864-1880 checks field 5 and upper time bounds but skips field 6, positive lifetime, nonempty identity and the cycle click actors. The pilot solo fixture at lines 3070-3080 and 4041-4064 contains all these readings.
- Trigger: In an otherwise passing budget fixture, change only effectsAgain's suppression field to True or remaining time to zero, or replace the actor prefix of cycle.againClick. The current predicates do not reject those contradictions.
- Expected: The original cast and each cycle reading identify a live, unsuppressed effect with usable identity fields, positive non-increasing lifetime and the expected stack's spell. The landing and repeat takeoff are attributable to the recipient.
- Actual: The new comparison requires each cycle reading's active flag and compares several fields with the cast. It never checks suppression, positive remaining lifetime or the original cast's active state. Matching empty caster or instance fields also satisfy the equality tests. The budget verdict does not inspect cycle.landClick or cycle.againClick for recipient identity. The harness checks those action verbs without checking their actor.
- Why it blocks / does not: The mission explicitly requires rejection of missing, stale, empty and wrong-character evidence. The original-cast comparison is incomplete even though the newly added negative cases pass.
- Requested correction: Complete the existing effect validation for the cast and cycle, including suppression and remaining lifetime, and reject missing identity values. Bind the cycle's landing and repeat-takeoff command actors to the recipient. Preserve the repaired slot-owner, displayed-mark and original-caster comparisons.
- Requested evidence: Retain the successful fixtures on both stacks. Add Get-RunVerdict negatives with all named checks passing for a suppressed repeat effect, zero remaining time, an inactive original cast, empty matching caster identity and a repeat-takeoff click naming another actor.

**R4-F1** · P1 · evidence_gap · blocks readiness — The current build lacks the required passing regression set
- Location: `docs/evidence/s13/STAGE-B.md:106`; acceptance: B3, B6
- Basis: `regression` — file:docs/evidence/s13/STAGE-B.md; origin: repair_regression (Round 3 supplied a same-build set. The repair changed the product and replaced the qualification table with mixed-build evidence, including a newly failed current-build regression. This is a regression in required qualification coverage, without an unsupported attribution of the underlying engine behavior.)
- Consequence: The required same-build regression qualification is unavailable, and the current multi-piece Wings movement failure remains unresolved. The historical comparison cannot establish that the reviewed baseline already exhibits this failure.
- Evidence: docs/VALIDATION.md:549 explicitly requires the five regressions on the same build on both stacks. STAGE-B.json:793-854,1683-1744,2078-2089 identifies the split and failed current run. BudgetScenario.cs:133-151 requires spending no more than 1 mm above the displayed total. docs/evidence/s08/DESKTOP.md:754-758 documents the earlier failure, correction 472aae5 and successful retest. Git ancestry confirms that correction is in the feature's base.
- Trigger: Evaluate the round-4 product f6b7592b against the Stage B regression matrix, particularly the Flight-alone 40 ft multi-piece climb with one metre to spare.
- Expected: The documented Stage B regression set passes on both stacks for the same tested product and harness, with failures retained and explained.
- Actual: The round-4 regression table combines two product and harness builds. Both stacks' s12-late-write, s03-hover-unload and s08-aim-steady-open results are from 41a47f8. Flight alone's only completed s07-budget-open on 726c038 failed 10/11, with a reported 10.8 mm residual. Its passing table entry is from 41a47f8. The cited pre-Sprint-13 failure was followed by a specific settlement repair and successful retest.
- Why it blocks / does not: B6 and the checkpoint's validation condition require passing regressions under the repository's documented policy. An earlier build's pass cannot establish the failed current build's result.
- Requested correction: Complete the missing same-build regression qualification through the approved native gate. Investigate the Flight-alone Wings budget failure against the post-472aae5 baseline and preserve its actual result. Correct the unsupported historical attribution. Keep the existing spend bounds and observe the authorized retry limits.
- Requested evidence: Provide matching product and harness hashes, run IDs, results and restoration/release evidence for the missing same-build rows. For s07-budget-open, include the current 40 ft multi-piece spare case's quote, walk, Flight debit, bend fee, total and residual, with a passing verdict or a precisely documented unresolved blocker.

**R4-F2** · P2 · defect · blocks readiness — The mixed-source native test compares against an unobserved spell threshold
- Location: `tools/RuntimeHarness/FlyBudgetRound2.cs:245`; acceptance: B1, B3, B6
- Basis: `regression` — file:tools/RuntimeHarness/FlyBudgetRound2.cs; origin: repair_regression (The mixed-source scenario and its interpretation were added in round 4. The underlying product repair is independently verified by the new offline test. This finding concerns the newly introduced native qualification claim.); continues R3-F1
- Consequence: The new native test can appear to demonstrate the original threshold regression's absence while its solo case would also pass with the preceding threshold retained. This overstates the native coverage of the corrected behavior.
- Evidence: FlyBudgetRound2.cs:565-591 ends with a Slowed takeoff and removes the condition without ending the turn. MixedSourceTurn at lines 182-189 samples the existing turn, and lines 240-247 use the unrestricted speed constant. PanelScenario.cs:369-385 and EncounterSetup.cs:297-307 allow the current acting turn when previous is null. STAGE-B.json:745-769,1608-1632 records 9.144 m before both switches. STAGE-B.md:82 describes the comparison with 18.288 m.
- Trigger: Run the new mixed-source cell immediately after GroundStartTakeoffs finishes its Slowed takeoff. Removing Slowed does not resample that spell flight's sustain threshold.
- Expected: A native claim that the threshold changed from unrestricted Fly to Wings uses an observed unrestricted spell threshold before the transition and a distance between the two measured half-move thresholds.
- Actual: MixedSourceTurn follows the restricted spell takeoff without requiring a new acting turn. Its recorded pre-switch normal move is 9.144 m on both stacks. The assertion compares 7 m with a hard-coded half of 18.288 m instead of the measured preceding spell threshold. On Flight alone, retaining the preceding 9.144 m threshold would produce exactly the recorded routine forecast and zero checks. The public account presents this as distinguishing the Wings threshold from the spell's 18.288 m.
- Why it blocks / does not: The mission requires exact cell coverage and truthful separation of native and offline observations. The current comparison uses a starting value absent from this native transition.
- Requested correction: Either establish and check an unrestricted spell threshold before the mixed-source transition, or narrow the native claim and scenario description to the actual restricted starting threshold. Explicitly distinguish the unrestricted transition covered offline.
- Requested evidence: For the stronger native claim, show the measured 18.288 m pre-switch value, the appropriate Wings threshold after takeoff, the intervening flight distance, forecast and end-of-turn check count on both stacks. Otherwise reconcile the published claim and check description with the existing 9.144 m starting readings.

#### Prior finding assessments

- **R1-F9** — `fix_rejected` — The slot owners, displayed off/on/off sequence, mixed-toolbar marks and original caster/instance comparisons are repaired. The controller log confirms the requested new negative cases ran. The remaining live-effect and cycle-actor omissions still permit contradictory evidence under the same obligation.
- **R2-F4** — `fix_verified` — Both play fixtures now retain the actual displayed marks for Wings and Fly in both states. The verdict checks their values and owners. The revised table identifies the caster lookup, direct Fly command and internal hover readings, and marks the drawn Wings tooltip unobserved.
- **R3-F1** — `fix_verified` — TurnTravel retains a separate unit baseline and restores it when Wings take off after Fly. Both native record-creation paths supply that baseline. The passing offline regression directly exercises 18.288 m to 9.144 m with accumulated travel preserved. The native records confirm the resulting Wings thresholds and routine forecasts, subject to the separate starting-threshold qualification issue in R4-F2.
- **R3-F2** — `fix_verified` — The high-takeoff climb gate now requires a positive spell-specific TakeoffClimbFactor. Ordinary airborne climb checks are unchanged. The passing Wings-only refusing-gate test and both native mixed-source records show a 1.5 m takeoff charged 1.5 m with zero rolls and failures. The spell's high-takeoff success, failure and blocked retry remain covered.

#### Evidence assessment

- **Inspected:** Mission, owner instructions, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript guide, controller receipt and prior findings ledger.; The complete round-3-to-round-4 repair diff, corresponding native fixtures and STAGE-B.md/JSON, with targeted inspection of the full feature changes affecting movement settlement.; FlightControls, TurnTravel, FlightTravel, FlyReadings, FlightApi, FlightPilot, FlightSourceRegistry, FlySpell, both action bars, native scenario verdicts and associated tests.; Sprint 8 settlement history, including the cited failing run, its subsequent correction in 472aae5 and the current BudgetScenario acceptance bounds.
- **Executed verification:** Verified the detached snapshot HEAD, mission SHA-256 and controller gate log SHA-256 against the supplied inputs.; Confirmed the controller's scripts/Test.ps1 receipt for candidate 977f6b0235993381f0658398ffdd9cf75a2e1127, exit code 0, unchanged worktree, 648/648 behavior tests, 7/7 build-input checks and 88/88 runtime-lab self-tests.; Confirmed the gate log includes both new Wings regressions and the extended Stage B verdict self-test. The logged product DLL SHA-256 matches the round-4 native fixtures.; Compared tested source 726c03800c0c243812dc8e3da8bd679b32e5cdf9 with the candidate. Product and harness source are identical. The subsequent verdict change handles missing cast effects.; Inspected the recorded native results and sanitized fixtures for both stacks. The round-4 play, pilot-off budget, pilot-on budget and Wings travel scenarios report 19/19, 21/21, 27/27 and 16/16 respectively. The current Flight-alone Wings budget run reports 10/11.
- **Source inspection only:** The spell-specific high-takeoff gate and the independent Wings turn baseline were traced through source selection, combat pricing, turn tracking, forecast and settlement.; The remaining contradictory-evidence paths were established by inspecting validation predicates and the serialized fields. Their additional negative cases were not executed.; The current Wings settlement failure cannot be attributed conclusively to this repair from the available evidence. The cited historical failure predates a settlement correction.
- **Required gaps:** The budget evidence validator still accepts non-live or incomplete original-effect evidence and does not bind the landing and repeat-takeoff click records to the recipient.; The documented same-build regression set is incomplete, with a failed current Flight-alone s07-budget-open and earlier-build results for three other scenarios on both stacks.; The new mixed-source native test claims a distinction from a 60 ft spell threshold that its own starting measurements do not establish.
- **Limitations:** Read-only review. No build, test script, native runner, installation or game operation was executed by this reviewer.; The foreground transcript is withheld. Native observations are assessed from the supplied sanitized records and fixtures. Private run directories, raw inventories, screenshots and independent physical input were unavailable.; The mixed-source native scenarios enter the switch at 9.144 m on both stacks. The unrestricted 18.288 m to 9.144 m transition is established by the offline test.; The Wings tooltip and full-bar rendering remain unobserved. The current table distinguishes internal hint readings and direct command calls from drawn indicators.

#### Summary

- **Delivered behavior:** The recipient command, mixed-source indicators and spell movement scenarios have substantial two-stack evidence. The repair preserves unchecked Wings takeoffs and restores the Wings turn baseline after spell flight. The exact candidate passes the offline gate. Remaining issues concern qualification completeness, evidence validation and the interpretation of the new mixed-source measurement.
- **Scope reviewed:** Round 4 correction of Stage B, including all four pending findings. Adjacent paths inspected included source selection and the lab boundary, direct and explicit takeoffs, turn creation and rebinding, airborne travel sampling, pilot forecast and settlement, held gestures, active-mark rendering, effect serialization, native verdict dispatch, fixture negatives and the prior Wings settlement correction. Stage C termination and Stage D persistence and final combined qualification are outside this draft.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the current Flight-alone Wings settlement residual reproduces on the reviewed post-Sprint-8 baseline remains unestablished.
- **Remaining owner review:** Physical mouse, keyboard and controller delivery, first-frame appearance and the original flashing report.; Gameplay acceptance of the provisional movement and maneuverability choices, followed by the owner's eventual release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a2897c-e042-7ed0-ad17-6348a7e78d9c`, duration 458.0s, response sha256 `fdbb97619c03416800f3603680cfb1b253c3df2b63b8f22f578d497a76120ad6`, request `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r04-1ed7ef`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "977f6b0235993381f0658398ffdd9cf75a2e1127",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The two Wings behavior repairs are verified, and the revised UI evidence establishes the displayed indicators. Readiness still requires closing the remaining spell-evidence validation gap, completing the documented regression qualification and correcting the mixed-source test's interpretation.\n\nContinuation for Claude\n\nKeep the verified Wings and UI repairs. Make the budget verdict reject incomplete or non-live spell readings and contradictory command actors throughout the landing and repeat-takeoff cycle. Complete the same-build regression set required by docs/VALIDATION.md, retaining the failed Wings budget run and investigating its settlement without relaxing the existing acceptance bounds. Reconcile the mixed-source qualification claim with the actual starting threshold recorded in both fixtures. The offline transition test already provides useful independent coverage.\n\nUse the existing authorized gates, isolated lab, reservation protocol and retry limits. Keep Stage B's lab-only boundary and experimental defaults intact. Expiry, airborne persistence and combined candidate qualification remain outside this draft. If qualification cannot be completed within the authorized limits, retain the precise outstanding blocker.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached snapshot HEAD, mission SHA-256 and controller gate log SHA-256 against the supplied inputs.",
      "Confirmed the controller's scripts/Test.ps1 receipt for candidate 977f6b0235993381f0658398ffdd9cf75a2e1127, exit code 0, unchanged worktree, 648/648 behavior tests, 7/7 build-input checks and 88/88 runtime-lab self-tests.",
      "Confirmed the gate log includes both new Wings regressions and the extended Stage B verdict self-test. The logged product DLL SHA-256 matches the round-4 native fixtures.",
      "Compared tested source 726c03800c0c243812dc8e3da8bd679b32e5cdf9 with the candidate. Product and harness source are identical. The subsequent verdict change handles missing cast effects.",
      "Inspected the recorded native results and sanitized fixtures for both stacks. The round-4 play, pilot-off budget, pilot-on budget and Wings travel scenarios report 19/19, 21/21, 27/27 and 16/16 respectively. The current Flight-alone Wings budget run reports 10/11."
    ],
    "inspected": [
      "Mission, owner instructions, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript guide, controller receipt and prior findings ledger.",
      "The complete round-3-to-round-4 repair diff, corresponding native fixtures and STAGE-B.md/JSON, with targeted inspection of the full feature changes affecting movement settlement.",
      "FlightControls, TurnTravel, FlightTravel, FlyReadings, FlightApi, FlightPilot, FlightSourceRegistry, FlySpell, both action bars, native scenario verdicts and associated tests.",
      "Sprint 8 settlement history, including the cited failing run, its subsequent correction in 472aae5 and the current BudgetScenario acceptance bounds."
    ],
    "limitations": [
      "Read-only review. No build, test script, native runner, installation or game operation was executed by this reviewer.",
      "The foreground transcript is withheld. Native observations are assessed from the supplied sanitized records and fixtures. Private run directories, raw inventories, screenshots and independent physical input were unavailable.",
      "The mixed-source native scenarios enter the switch at 9.144 m on both stacks. The unrestricted 18.288 m to 9.144 m transition is established by the offline test.",
      "The Wings tooltip and full-bar rendering remain unobserved. The current table distinguishes internal hint readings and direct command calls from drawn indicators."
    ],
    "required_gaps": [
      "The budget evidence validator still accepts non-live or incomplete original-effect evidence and does not bind the landing and repeat-takeoff click records to the recipient.",
      "The documented same-build regression set is incomplete, with a failed current Flight-alone s07-budget-open and earlier-build results for three other scenarios on both stacks.",
      "The new mixed-source native test claims a distinction from a 60 ft spell threshold that its own starting measurements do not establish."
    ],
    "source_inspection_only": [
      "The spell-specific high-takeoff gate and the independent Wings turn baseline were traced through source selection, combat pricing, turn tracking, forecast and settlement.",
      "The remaining contradictory-evidence paths were established by inspecting validation predicates and the serialized fields. Their additional negative cases were not executed.",
      "The current Wings settlement failure cannot be attributed conclusively to this repair from the available evidence. The cited historical failure predates a settlement correction."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B5"
      ],
      "actual": "The new comparison requires each cycle reading's active flag and compares several fields with the cast. It never checks suppression, positive remaining lifetime or the original cast's active state. Matching empty caster or instance fields also satisfy the equality tests. The budget verdict does not inspect cycle.landClick or cycle.againClick for recipient identity. The harness checks those action verbs without checking their actor.",
      "basis": {
        "consequence": "A budget run can qualify a repeat flight whose retained evidence says the effect is suppressed, expired or missing its identity, or whose command record belongs to another character.",
        "evidence": "FlightApi.cs:275-284 defines the serialized fields. FlySpell.cs:483-505 returns inactive and suppressed readings too. FlightSourceRegistry.cs:285-286 requires active and unsuppressed effects. FlightLab.Common.ps1:1864-1880 checks field 5 and upper time bounds but skips field 6, positive lifetime, nonempty identity and the cycle click actors. The pilot solo fixture at lines 3070-3080 and 4041-4064 contains all these readings.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repaired field comparison now makes the remaining gap directly inspectable. This continues R1-F9's requirement to establish a live original effect and reject contradictory or wrong-character evidence.",
        "reference": "mission,exit:2,evidence:source:scripts/runtime/FlightLab.Common.ps1:1870-1878",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires rejection of missing, stale, empty and wrong-character evidence. The original-cast comparison is incomplete even though the newly added negative cases pass.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The original cast and each cycle reading identify a live, unsuppressed effect with usable identity fields, positive non-increasing lifetime and the expected stack's spell. The landing and repeat takeoff are attributable to the recipient.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 1875
      },
      "priority": "P1",
      "requested_correction": "Complete the existing effect validation for the cast and cycle, including suppression and remaining lifetime, and reject missing identity values. Bind the cycle's landing and repeat-takeoff command actors to the recipient. Preserve the repaired slot-owner, displayed-mark and original-caster comparisons.",
      "requested_evidence": "Retain the successful fixtures on both stacks. Add Get-RunVerdict negatives with all named checks passing for a suppressed repeat effect, zero remaining time, an inactive original cast, empty matching caster identity and a repeat-takeoff click naming another actor.",
      "title": "Repeat-takeoff evidence can still qualify without a live original spell or matching command actor",
      "trigger": "In an otherwise passing budget fixture, change only effectsAgain's suppression field to True or remaining time to zero, or replace the actor prefix of cycle.againClick. The current predicates do not reject those contradictions."
    },
    {
      "acceptance_ids": [
        "B3",
        "B6"
      ],
      "actual": "The round-4 regression table combines two product and harness builds. Both stacks' s12-late-write, s03-hover-unload and s08-aim-steady-open results are from 41a47f8. Flight alone's only completed s07-budget-open on 726c038 failed 10/11, with a reported 10.8 mm residual. Its passing table entry is from 41a47f8. The cited pre-Sprint-13 failure was followed by a specific settlement repair and successful retest.",
      "basis": {
        "consequence": "The required same-build regression qualification is unavailable, and the current multi-piece Wings movement failure remains unresolved. The historical comparison cannot establish that the reviewed baseline already exhibits this failure.",
        "evidence": "docs/VALIDATION.md:549 explicitly requires the five regressions on the same build on both stacks. STAGE-B.json:793-854,1683-1744,2078-2089 identifies the split and failed current run. BudgetScenario.cs:133-151 requires spending no more than 1 mm above the displayed total. docs/evidence/s08/DESKTOP.md:754-758 documents the earlier failure, correction 472aae5 and successful retest. Git ancestry confirms that correction is in the feature's base.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "Round 3 supplied a same-build set. The repair changed the product and replaced the qualification table with mixed-build evidence, including a newly failed current-build regression. This is a regression in required qualification coverage, without an unsupported attribution of the underlying engine behavior.",
        "reference": "file:docs/evidence/s13/STAGE-B.md",
        "related_to": []
      },
      "blocking_rationale": "B6 and the checkpoint's validation condition require passing regressions under the repository's documented policy. An earlier build's pass cannot establish the failed current build's result.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The documented Stage B regression set passes on both stacks for the same tested product and harness, with failures retained and explained.",
      "id": "R4-F1",
      "location": {
        "file": "docs/evidence/s13/STAGE-B.md",
        "line": 106
      },
      "priority": "P1",
      "requested_correction": "Complete the missing same-build regression qualification through the approved native gate. Investigate the Flight-alone Wings budget failure against the post-472aae5 baseline and preserve its actual result. Correct the unsupported historical attribution. Keep the existing spend bounds and observe the authorized retry limits.",
      "requested_evidence": "Provide matching product and harness hashes, run IDs, results and restoration/release evidence for the missing same-build rows. For s07-budget-open, include the current 40 ft multi-piece spare case's quote, walk, Flight debit, bend fee, total and residual, with a passing verdict or a precisely documented unresolved blocker.",
      "title": "The current build lacks the required passing regression set",
      "trigger": "Evaluate the round-4 product f6b7592b against the Stage B regression matrix, particularly the Flight-alone 40 ft multi-piece climb with one metre to spare."
    },
    {
      "acceptance_ids": [
        "B1",
        "B3",
        "B6"
      ],
      "actual": "MixedSourceTurn follows the restricted spell takeoff without requiring a new acting turn. Its recorded pre-switch normal move is 9.144 m on both stacks. The assertion compares 7 m with a hard-coded half of 18.288 m instead of the measured preceding spell threshold. On Flight alone, retaining the preceding 9.144 m threshold would produce exactly the recorded routine forecast and zero checks. The public account presents this as distinguishing the Wings threshold from the spell's 18.288 m.",
      "basis": {
        "consequence": "The new native test can appear to demonstrate the original threshold regression's absence while its solo case would also pass with the preceding threshold retained. This overstates the native coverage of the corrected behavior.",
        "evidence": "FlyBudgetRound2.cs:565-591 ends with a Slowed takeoff and removes the condition without ending the turn. MixedSourceTurn at lines 182-189 samples the existing turn, and lines 240-247 use the unrestricted speed constant. PanelScenario.cs:369-385 and EncounterSetup.cs:297-307 allow the current acting turn when previous is null. STAGE-B.json:745-769,1608-1632 records 9.144 m before both switches. STAGE-B.md:82 describes the comparison with 18.288 m.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The mixed-source scenario and its interpretation were added in round 4. The underlying product repair is independently verified by the new offline test. This finding concerns the newly introduced native qualification claim.",
        "reference": "file:tools/RuntimeHarness/FlyBudgetRound2.cs",
        "related_to": [
          "R3-F1"
        ]
      },
      "blocking_rationale": "The mission requires exact cell coverage and truthful separation of native and offline observations. The current comparison uses a starting value absent from this native transition.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A native claim that the threshold changed from unrestricted Fly to Wings uses an observed unrestricted spell threshold before the transition and a distance between the two measured half-move thresholds.",
      "id": "R4-F2",
      "location": {
        "file": "tools/RuntimeHarness/FlyBudgetRound2.cs",
        "line": 245
      },
      "priority": "P2",
      "requested_correction": "Either establish and check an unrestricted spell threshold before the mixed-source transition, or narrow the native claim and scenario description to the actual restricted starting threshold. Explicitly distinguish the unrestricted transition covered offline.",
      "requested_evidence": "For the stronger native claim, show the measured 18.288 m pre-switch value, the appropriate Wings threshold after takeoff, the intervening flight distance, forecast and end-of-turn check count on both stacks. Otherwise reconcile the published claim and check description with the existing 9.144 m starting readings.",
      "title": "The mixed-source native test compares against an unobserved spell threshold",
      "trigger": "Run the new mixed-source cell immediately after GroundStartTakeoffs finishes its Slowed takeoff. Removing Slowed does not resample that spell flight's sustain threshold."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The slot owners, displayed off/on/off sequence, mixed-toolbar marks and original caster/instance comparisons are repaired. The controller log confirms the requested new negative cases ran. The remaining live-effect and cycle-actor omissions still permit contradictory evidence under the same obligation."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F4",
      "rationale": "Both play fixtures now retain the actual displayed marks for Wings and Fly in both states. The verdict checks their values and owners. The revised table identifies the caster lookup, direct Fly command and internal hover readings, and marks the drawn Wings tooltip unobserved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "TurnTravel retains a separate unit baseline and restores it when Wings take off after Fly. Both native record-creation paths supply that baseline. The passing offline regression directly exercises 18.288 m to 9.144 m with accumulated travel preserved. The native records confirm the resulting Wings thresholds and routine forecasts, subject to the separate starting-threshold qualification issue in R4-F2."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F2",
      "rationale": "The high-takeoff climb gate now requires a positive spell-specific TakeoffClimbFactor. Ordinary airborne climb checks are unchanged. The passing Wings-only refusing-gate test and both native mixed-source records show a 1.5 m takeoff charged 1.5 m with zero rolls and failures. The spell's high-takeoff success, failure and blocked retry remain covered."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r04-1ed7ef",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The recipient command, mixed-source indicators and spell movement scenarios have substantial two-stack evidence. The repair preserves unchecked Wings takeoffs and restores the Wings turn baseline after spell flight. The exact candidate passes the offline gate. Remaining issues concern qualification completeness, evidence validation and the interpretation of the new mixed-source measurement.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Physical mouse, keyboard and controller delivery, first-frame appearance and the original flashing report.",
      "Gameplay acceptance of the provisional movement and maneuverability choices, followed by the owner's eventual release decision."
    ],
    "scope_reviewed": "Round 4 correction of Stage B, including all four pending findings. Adjacent paths inspected included source selection and the lab boundary, direct and explicit takeoffs, turn creation and rebinding, airborne travel sampling, pilot forecast and settlement, held gestures, active-mark rendering, effect serialization, native verdict dispatch, fixture negatives and the prior Wings settlement correction. Stage C termination and Stage D persistence and final combined qualification are outside this draft.",
    "unresolved_questions": [
      "Whether the current Flight-alone Wings settlement residual reproduces on the reviewed post-Sprint-8 baseline remains unestablished."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
