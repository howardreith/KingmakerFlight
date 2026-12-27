<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r13-review part=1/1 sha256=0e580ed66019aa8d34b7214a3740ae2a8f19adc9da8736c4fb6069db4fe8a9c0 -->
### Codex GPT-6.3 Astra — review — round 13 — candidate `b613ec7e5d`

**Decision:** `changes_required` — The offline gate passed and R12-F1 is fixed. The final qualification still weakens the moving-landing accounting check, credits a third attempt at a blocked save cell, and reports passes without establishing several required native observations. The final save and release verdict can also contradict its own outcome field.

Continuation for Claude
Preserve the completed runs and their original verdicts. Restore independent glide and landing reconciliation, establish the disable and controller-passage observations required by OWNER AMENDMENT 1, and verify the actual teleport support in the save trial. Reconcile the attempt history, the remaining lifecycle coverage and the final verdict fields. Use retained observations and offline negative cases first. Where a required observation cannot be recovered, report the cell as unshown or blocked with its reason and correct the associated player-facing claims. Do not perform a third attempt at an exhausted cell. Keep the reviewed save boundary, reservation and restoration safeguards, R29 and Q4 decisions, frozen results, version and defaults intact. Keep the PR in draft and the private evidence private.

#### Findings

**R13-F1** · P1 · defect · blocks readiness — Moving landing loses the independent glide accounting check
- Location: `tools/RuntimeHarness/PadEdgeScenario.cs:294`; acceptance: S17-4, OWNER AMENDMENT 1
- Basis: `requirement` — amendment:1,exit:1; origin: first_review (The final checkpoint introduces the revised moving-landing acceptance predicate.)
- Consequence: An omitted or duplicated glide settlement, an unexplained residual or a debit discrepancy of 0.10 m can pass the revised check. The reported ascent passes therefore do not establish the previous accounting guarantee.
- Evidence: PadEdgeScenario.cs:266–296 and its diff remove the three 0.002 m checks. ExactBudgetScenario.cs:295–301 returns NaN for absent fields. FlightAim.cs:3134–3168 emits the glide account, VerticalOrders.cs:104–107 emits the separate landing account, and FlightApi.cs:1230–1234 overwrites LastSettlement. docs/evidence/s09b/CANDIDATE-2.md:74–81 identifies 0.15 m as the displacement cross-check. FREEZE-2.md:1353–1359 acknowledges the removed reconciliation.
- Trigger: Press Land during an ascending or descending controller glide and let the vertical landing publish its own settlement.
- Expected: Observe and reconcile the interrupted glide and the landing separately, including settlement multiplicity, actual native walking, additional charges, residual, late movement debit and final turn balance.
- Actual: The moving-landing check accepts any increase in the settlement count and inspects only the last vertical landing receipt. It still calculates glide fields from that receipt, which lacks arrivalWalk and bends, so extraPaid and reconciled become NaN. The previous residual, native-walk and total-debit reconciliation assertions were removed. Only the 0.15 m displacement cross-check remains for the combined spend.
- Why it blocks / does not: OWNER AMENDMENT 1 expressly preserves movement accounting and acceptance criteria. Updating for game-time landing and twice-the-rise pricing does not authorize dropping the glide account.
- Requested correction: Capture the glide account before the landing replaces it and require the appropriate settlement for each operation. Restore independent ledger reconciliation at the existing precision while retaining the current vertical pricing and the displacement cross-check. Reclassify readings whose glide account cannot be established.
- Requested evidence: Show a valid two-settlement example and negative checks for a missing or duplicate glide account, nonzero residual and a 0.10 m unexplained debit. Reconcile retained native readings where possible and mark unavailable observations unshown without exceeding the attempt limit.

**R13-F2** · P1 · evidence_gap · blocks readiness — Disable verdicts can pass without proving cancellation and recovery
- Location: `tools/RuntimeHarness/DisableRecoveryScenario.cs:257`; acceptance: S17-3, OWNER AMENDMENT 1
- Basis: `required_evidence` — amendment:1,exit:1,exit:2; origin: first_review (This is the first final review of the completed S17-3 package and its new pin case.)
- Consequence: A pin surviving disable until the harness clears the ability, a failed teleport that leaves the flyer at its starting height, or an interrupted paced order continuing on the ground can all escape the corresponding verdict. The published recovery claims exceed what these checks establish.
- Evidence: DisableRecoveryScenario.cs:64–95,194–201,251–275. PlaytestAttackScenario.cs:56–61 counts failed spell events. PlaytestTeleportScenario.cs:498–525 records cast result, endpoint, support-relative height, movement and view agreement. TeleportAim.cs:45–52,130–139 ends targeting when the ability disappears. FlightAim.cs:3913–3923 catches command interruption failures. FREEZE-2.md:1321–1329 and CONTROLS.md:345–348 credit recovery and arrival.
- Trigger: Disable Flight while a teleport height is pinned or while Flight is pacing a real-time move, then re-enable and issue the recovery action.
- Expected: Establish that a genuine pin existed and disappeared because of disable, that the interrupted paced order issued no later actions, and that re-enable allowed a working takeoff and a successful unpinned teleport to the intended point at the current height.
- Actual: The teleport case accepts a numeric aim height above 2 m without requiring pinned mode. It samples stateAfterEnable only after clearing input, dropping the ability and clearing pointer mode, then ignores that state. A single cast event and unchanged owned altitude satisfy the arrival check. The paced case requires removal of the override, landing and Active, but ignores its recorded subsequent movement, remaining commands and recovery takeoff.
- Why it blocks / does not: The owner explicitly requires evidence of override removal, absence of later actions and successful re-enable. The new pin pass is also the basis for closing a previously visible coverage gap.
- Requested correction: Observe the pin before disable and during the disabled state before harness cleanup can erase it. Require the intended teleport to succeed and arrive using endpoint and support observations. Check the paced order's cancellation and the recovery takeoff, distinguishing the interrupted order from unrelated game commands. Narrow the coverage claims wherever the necessary evidence is unavailable.
- Requested evidence: Provide per-stack observations of the live pin, its removal before cleanup, the active and removed speed override, absence of later actions from the interrupted order, and successful recovery with actual arrival. Demonstrate rejection of a failed cast with unchanged altitude and of an order that continues after disable.

**R13-F3** · P2 · evidence_gap · blocks readiness — The controller passage lacks independent cursor and crossing evidence
- Location: `tools/RuntimeHarness/PadPassageScenario.cs:87`; acceptance: S17-4, OWNER AMENDMENT 1
- Basis: `required_evidence` — amendment:1,exit:1,exit:2; origin: first_review (The owner deferred this controller acceptance obligation to the final checkpoint.)
- Consequence: A cursor miss concealed by snapping or a course ending in the back room by a different path can receive the pictured-passage pass. The record cannot separate steering accuracy, destination selection and actual traversal.
- Evidence: PadPassageScenario.cs:84–119,145–162 records the snapped aim, both terminal errors and cursor positions. FlightApi.cs:626 and FlightAim.cs:889,1245–1268 show that Ground is the snapped endpoint and DestinationPoint retains the original hit. PlaytestSettle supports a per-frame observer at PlaytestIndoorScenario.cs:780. FREEZE-2.md:131–136 and 1345 credit the passage.
- Trigger: Steer the controller cursor toward the back room, confirm a snapped destination and complete the course.
- Expected: Retain the intended back-room destination, cursor error independently measured from the game's cursor at confirmation, observed passage through the intended doorway, and final errors relative to the order and intended location.
- Actual: aimToPoint and the steering loop's closest value use product.AimGround. That API returns Flight's snapped endpoint. The raw cursor is recorded only as screen coordinates without the corresponding target error. aimInBackRoom checks the endpoint's side of the doorway, and the completion predicate observes the final stage and distance to that endpoint. It never samples the flyer's crossing of the doorway.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires the intended back-room location, independent cursor error, doorway crossing and final error. The existing final distances cover only part of that requirement.
- Requested correction: Measure the cursor independently of Flight's snapped target and record a crossing of the intended doorway from the flyer's trajectory. Preserve the current final-error measurements. Publish the supported observations or mark the missing parts unshown.
- Requested evidence: For each stack, identify the run and commit and show the intended point, independent cursor error, snapped endpoint, doorway crossing observation and final errors. Show that a cursor miss or a path bypassing the doorway cannot qualify solely from the terminal position.

**R13-F4** · P2 · evidence_gap · blocks readiness — The teleport save trial verifies the target floor instead of the reached floor
- Location: `tools/RuntimeHarness/SaveTrialsS17.cs:226`; acceptance: S17-2
- Basis: `required_evidence` — exit:1,exit:2; origin: first_review (The different-floor save trial and its offline verdict were added for the final checkpoint.)
- Consequence: A teleport resolving on a nearby part of the original level could be saved and restored faithfully while the trial reports a successful transition to another floor.
- Evidence: SaveTrialsS17.cs:205–226 derives floorDelta from the candidate hit. PlaytestTeleportScenario.cs:508–525 records arrived and aboveFloor but checks no actual floor change. FlightSaveTrials.ps1:78–80,170–179,211–222 checks the target delta and writer-to-reader agreement. Test-RuntimeLab.ps1:3782 accepts a nominal teleport record with only casts, floorDelta and owned. FREEZE-2.md:1296–1297 claims a 0.663 m drop.
- Trigger: A teleport aimed at the lower floor resolves within the horizontal arrival tolerance on a different support.
- Expected: Verify the actual arrival support against the source and intended destination, confirm that support in the writer's saved snapshot, then retain the existing cold-load and landing comparison.
- Actual: floorDelta and toFloor describe the selected raycast target. PlaytestArrived checks horizontal proximity and height above whichever support the flyer reached. Neither the writer nor Get-S17SaveProblems compares the observed arrival support with the starting support and intended floor. The cold reader correctly compares its position with the writer, which could already be on the wrong level.
- Why it blocks / does not: The claimed different-floor persistence case requires an observed support change. A selected destination and a faithful reload alone cannot establish that precondition.
- Requested correction: Use the observed arrival support and writer snapshot to establish the floor change in both the harness and the save-trial verdict. Preserve the existing archive, transfer and cold-position protections.
- Requested evidence: Reconcile the retained source, target, arrival, saved, loaded and landed support heights on both stacks. Add an offline negative case in which the target is on another level but arrival and reload remain on the original level.

**R13-F5** · P1 · required_gap · blocks readiness — A third Flight-alone motion-save attempt is credited as qualification
- Location: `docs/evidence/s17/FREEZE-2.md:1293`; acceptance: S17-2, Two-attempt rule, Rule 6
- Basis: `requirement` — mission,exit:1,exit:3; origin: first_review (The three motion-writer attempts first appear in the final S17-2 submission.)
- Consequence: The handoff treats an exhausted cell as qualified and gives the motion case an additional opportunity unavailable to other blocked cells.
- Evidence: FREEZE-2.md:1283,1293,1301–1312 records the two failed probes, supervised recovery and third result. Both earlier runs reached the harness. The recorded owner recovery authorization concerns -RecoverOnly. The mission's rule 6 exception applies to launches that never reached the harness.
- Trigger: The second motion writer reaches its probes and fails again, followed by a new player-command implementation and another launch.
- Expected: After two controlled failed attempts at the same blocked item, move on and preserve its blocked disposition unless the effective task explicitly authorizes another attempt.
- Actual: Flight alone reached the harness in motion-writer run 20261227T041049Z on 745a605 and failed to establish motion. Run 20261227T043534Z on 4e4d697 failed to establish motion again. The page then credits run 20261227T051302Z on 1776e5c as the qualifying pass for that same cell.
- Why it blocks / does not: The two-attempt ceiling remains binding. A probe failure followed by repaired harness code does not qualify for the missing-launch exception.
- Requested correction: Keep all three readings and disclose that the third Flight-alone motion run was outside the two-attempt allowance. Record the qualifying disposition after the second attempt as blocked and distinguish the later diagnostic result from the eligible Call of the Wild result. Align the handoff and qualification summary. Do not retry this cell.
- Requested evidence: A per-stack attempt ledger with the run IDs, commits, harness-entry status and qualifying disposition, consistent with the published failed probes and the scope of the recovery authorization.

**R13-F6** · P2 · required_gap · blocks readiness — The grounded course-walk save case remains deferred past the final checkpoint
- Location: `docs/evidence/s17/FREEZE-2.md:1457`; acceptance: R43, R50, S17-2
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The earlier handoff accepted a deferral to S17-2. This final checkpoint is where that deferral needs its actual disposition.); continues R2-F12
- Consequence: The owner is left without a disposition for a known save case where a course can be lost on reload without a message. The airborne refusal check cannot establish the behaviour of this branch.
- Evidence: LIFECYCLE-MATRIX.md:46–47 identifies the grounded course-walk case. FlightPersistence.cs:130 and 165 bypass capture when OwnedCount is zero. SaveTrialsS17.cs:38–52,102–131,181–188 covers different states. FREEZE-2.md:1314–1317 and 1455–1457 leave the earlier deferral unresolved.
- Trigger: A course has landed and is walking to its destination with nobody airborne when the player saves.
- Expected: Give the grounded course-walk save case its own final coverage status and reason, including the distinction from an airborne save refusal.
- Actual: The handoff inventory still assigns lifecycle gap 5 to later S17-2 work. The completed save package exercises airborne movement and a completed airborne passage. Its uncovered-state list omits the distinct grounded walk of a planned course and supplies no final reason for leaving that state uncovered.
- Why it blocks / does not: R50 requires doing the outstanding lifecycle work or explaining why it was omitted. There is no later checkpoint to which this case can remain assigned.
- Requested correction: Update the final evidence and handoff to identify any existing observation of a save during the grounded course walk, or explicitly record it as untested with the reason and the known consequence. Keep the current save protections intact.
- Requested evidence: A traceable final R43 gap 5 disposition that identifies the actual state tested or the reason no such trial was performed, without attributing airborne refusal evidence to a grounded course.

**R13-F7** · P2 · defect · blocks readiness — Late save and release failures leave the new outcome field at pass
- Location: `scripts/runtime/FlightLab.Common.ps1:7514`; acceptance: S17-2, Validation and evidence
- Basis: `regression` — file:scripts/runtime/FlightLab.Common.ps1; origin: first_review (The new three-way outcome classification does not follow the existing post-verdict failure paths.)
- Consequence: A failed archive, changed cold position or unconfirmed release can be labelled pass in the new classification field. The Boolean still rejects the run, but the durable evidence contains contradictory gate classifications.
- Evidence: FlightLab.Common.ps1:7498–7517 computes outcome and then updates only passed and problems on release failure. Invoke-NativeScenario.ps1:198–205,235–243 does the same for save-result failure and publishes the final verdict. Invoke-NativeGate.ps1:36 prints both fields. The outcome field and gate output are introduced by this feature diff.
- Trigger: The harness and initial verifier pass, then archive validation, cold-position validation or release confirmation fails.
- Expected: The final verdict's classification agrees with its Boolean and problems after all save, restoration and release checks. A final transaction problem always produces a failure classification.
- Actual: Get-RunVerdict computes the new outcome field before the save-transfer and release checks. Assert-SaveResult failures and Add-ReleaseToVerdict failures change passed and append problems without updating outcome. The final run summary and native gate can consequently print verdict=False alongside outcome=pass.
- Why it blocks / does not: A final gate classification must remain truthful when the transaction fails. This is particularly material for the new save trials and the protected release boundary.
- Requested correction: Derive the final outcome after all validation stages or update it on every late failure path. Preserve the separate raw harness status and pending-release record.
- Requested evidence: Offline tests starting from a passing preliminary verdict, then introducing a failed save transfer and an unconfirmed release separately. Both final records must have passed=false and outcome=fail. Retain a clean pass and an otherwise clean unshown case.

#### Prior finding assessments

- **R12-F1** — `fix_verified` — AimConfirmationTests.cs:262–286 advances simulated time on each step, bounds the initial preview wait at 9.9 seconds from a 9.5-second start, and requires exactly one request with a device-specific assertion before delivery. A missing preview now reaches a bounded failure. The candidate gate passed the confirmation tests.

#### Evidence assessment

- **Inspected:** The mission, all three owner amendments, checkpoint contract, developer report and transcript, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; The full feature diff, the final-checkpoint changes since e0e4a41e, the affected product and harness callers, offline tests, native gate scripts and published Sprint 17 evidence.; The final save, disable and controller blocks attributed to 745a605, 4e4d697, 1776e5c, f2d3aa98, 026bb307 and efbe63b3, including failed attempts and documented unrun corrections.; The frozen candidate and subsequent targeted results, lifecycle matrix, handoff inventory, CONTROLS, native contract and earlier moving-landing accounting evidence.
- **Executed verification:** Confirmed the detached HEAD is b613ec7e5d2b30dd307d31cd5752d35425eeacbd and inspected the feature history from 92f49a0b48cb9f00d121940e49770bbf3bbb9e68.; Verified the controller's test#ee23aed1c6 receipt and corresponding log for this candidate. scripts/Test.ps1 exited successfully with 874/874 behaviour tests, 7/7 build-input tests and 114/114 runtime-lab self-tests, including the confirmation and S17 save-trial tests.; Independently recounted the frozen public run table. It contains 260 distinct launch IDs, 14 launch failures and 246 completed runs. The 157 harness passes, 65 failures and 24 unshown readings reconcile with 137 gate passes and 109 gate failures after the documented exceptions.
- **Source inspection only:** R44 quote and recheck sampling, R45 comparison completeness and pointer controls, R46 confirmation handling across both adapters, R47–R50 harness and lifecycle changes.; The R29 never-staged receipt and preflight paths, Q4 level-order allowance, save custody and transfer checks, teardown, and the final checkpoint's controller and recovery predicates.; The bounded failure path for R12-F1 and the failure paths identified below. No native failure was reproduced during this review.
- **Required gaps:** Independent reconciliation of the interrupted glide and the subsequent landing.; Direct evidence of pin removal, a successful unpinned arrival, and cessation of the paced order through disable and re-enable.; Independent controller cursor error and observed doorway crossing.; Observed support change for the teleport save and reload.; A qualification disposition consistent with the two-attempt ceiling and a final disposition for the grounded course-walk save case.; Consistent final outcome reporting after save-transfer and release validation.
- **Limitations:** The read-only review permitted no build, game launch, installation access or native workflow. The executed offline gate was verified from its controller receipt and log.; Private native run folders, raw observations, restoration records, the handoff files and the packaged ZIP were unavailable. Native assessments use the sanitized published records at their stated commits and the code that produced their verdicts.; The supplied developer transcript establishes the candidate gate evidence. It does not independently establish the reported engine behaviour or the current remote draft state.

#### Summary

- **Delivered behavior:** The candidate preserves the frozen three-pass record, implements the targeted product and harness corrections, and adds guarded save trials, disable recovery and controller coverage. The published frozen status remains items 1, 2 and 10 within their tested scope. The final package retains failed runs and identifies several blocked cases. Its offline gate passes. The findings above limit which final native results can currently be credited.
- **Scope reviewed:** Reviewed continuation 2 through Stage 4 item 4 under owner amendments 1–3. Adjacent paths included quote and running-leg clearance, cap sampling, placement prediction, attack and spell attribution, mouse and pad confirmation, pointer and path-display substitution, landing and glide settlement, pace release and command interruption, teleport pin lifetime and cast delivery, persistence preflight and snapshot capture, writer-to-reader transfer, native verdict finalization, reservation recovery and the evidence handoff. Checked both misleading passes and legitimate blocked or unshown outcomes.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether retained native records contain the missing independent glide account, disable observations, controller crossing and actual teleport support measurements.; The real-time controller aim failure and the maneuver-lockout precondition remain unresolved after their reported attempt limits.; The Flight-disabled walker comparison for Q4 remains unshown. No equivalence with walker stopping behaviour should be claimed from the existing readings.
- **Remaining owner review:** Physical controller feel, visual presentation and the remaining hand checks that the lab could not establish.; Availability of a class-based Shift caster and a six-member fixture party for the documented fixture-dependent cases.; Owner acceptance of the remaining gameplay limitations, including the mixed-party shortfall and moving-controller route acquisition failure. PR #45 remains a draft.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b685-916c-7012-9c12-56874921853a`, duration 696.3s, response sha256 `ae0afe7b514895dcbe81266d8c6355f973bee960f867a6cd8222d21ae143dbda`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r13-a402c1`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "b613ec7e5d2b30dd307d31cd5752d35425eeacbd",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The offline gate passed and R12-F1 is fixed. The final qualification still weakens the moving-landing accounting check, credits a third attempt at a blocked save cell, and reports passes without establishing several required native observations. The final save and release verdict can also contradict its own outcome field.\n\nContinuation for Claude\nPreserve the completed runs and their original verdicts. Restore independent glide and landing reconciliation, establish the disable and controller-passage observations required by OWNER AMENDMENT 1, and verify the actual teleport support in the save trial. Reconcile the attempt history, the remaining lifecycle coverage and the final verdict fields. Use retained observations and offline negative cases first. Where a required observation cannot be recovered, report the cell as unshown or blocked with its reason and correct the associated player-facing claims. Do not perform a third attempt at an exhausted cell. Keep the reviewed save boundary, reservation and restoration safeguards, R29 and Q4 decisions, frozen results, version and defaults intact. Keep the PR in draft and the private evidence private.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD is b613ec7e5d2b30dd307d31cd5752d35425eeacbd and inspected the feature history from 92f49a0b48cb9f00d121940e49770bbf3bbb9e68.",
      "Verified the controller's test#ee23aed1c6 receipt and corresponding log for this candidate. scripts/Test.ps1 exited successfully with 874/874 behaviour tests, 7/7 build-input tests and 114/114 runtime-lab self-tests, including the confirmation and S17 save-trial tests.",
      "Independently recounted the frozen public run table. It contains 260 distinct launch IDs, 14 launch failures and 246 completed runs. The 157 harness passes, 65 failures and 24 unshown readings reconcile with 137 gate passes and 109 gate failures after the documented exceptions."
    ],
    "inspected": [
      "The mission, all three owner amendments, checkpoint contract, developer report and transcript, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "The full feature diff, the final-checkpoint changes since e0e4a41e, the affected product and harness callers, offline tests, native gate scripts and published Sprint 17 evidence.",
      "The final save, disable and controller blocks attributed to 745a605, 4e4d697, 1776e5c, f2d3aa98, 026bb307 and efbe63b3, including failed attempts and documented unrun corrections.",
      "The frozen candidate and subsequent targeted results, lifecycle matrix, handoff inventory, CONTROLS, native contract and earlier moving-landing accounting evidence."
    ],
    "limitations": [
      "The read-only review permitted no build, game launch, installation access or native workflow. The executed offline gate was verified from its controller receipt and log.",
      "Private native run folders, raw observations, restoration records, the handoff files and the packaged ZIP were unavailable. Native assessments use the sanitized published records at their stated commits and the code that produced their verdicts.",
      "The supplied developer transcript establishes the candidate gate evidence. It does not independently establish the reported engine behaviour or the current remote draft state."
    ],
    "required_gaps": [
      "Independent reconciliation of the interrupted glide and the subsequent landing.",
      "Direct evidence of pin removal, a successful unpinned arrival, and cessation of the paced order through disable and re-enable.",
      "Independent controller cursor error and observed doorway crossing.",
      "Observed support change for the teleport save and reload.",
      "A qualification disposition consistent with the two-attempt ceiling and a final disposition for the grounded course-walk save case.",
      "Consistent final outcome reporting after save-transfer and release validation."
    ],
    "source_inspection_only": [
      "R44 quote and recheck sampling, R45 comparison completeness and pointer controls, R46 confirmation handling across both adapters, R47\u2013R50 harness and lifecycle changes.",
      "The R29 never-staged receipt and preflight paths, Q4 level-order allowance, save custody and transfer checks, teardown, and the final checkpoint's controller and recovery predicates.",
      "The bounded failure path for R12-F1 and the failure paths identified below. No native failure was reproduced during this review."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S17-4",
        "OWNER AMENDMENT 1"
      ],
      "actual": "The moving-landing check accepts any increase in the settlement count and inspects only the last vertical landing receipt. It still calculates glide fields from that receipt, which lacks arrivalWalk and bends, so extraPaid and reconciled become NaN. The previous residual, native-walk and total-debit reconciliation assertions were removed. Only the 0.15 m displacement cross-check remains for the combined spend.",
      "basis": {
        "consequence": "An omitted or duplicated glide settlement, an unexplained residual or a debit discrepancy of 0.10 m can pass the revised check. The reported ascent passes therefore do not establish the previous accounting guarantee.",
        "evidence": "PadEdgeScenario.cs:266\u2013296 and its diff remove the three 0.002 m checks. ExactBudgetScenario.cs:295\u2013301 returns NaN for absent fields. FlightAim.cs:3134\u20133168 emits the glide account, VerticalOrders.cs:104\u2013107 emits the separate landing account, and FlightApi.cs:1230\u20131234 overwrites LastSettlement. docs/evidence/s09b/CANDIDATE-2.md:74\u201381 identifies 0.15 m as the displacement cross-check. FREEZE-2.md:1353\u20131359 acknowledges the removed reconciliation.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final checkpoint introduces the revised moving-landing acceptance predicate.",
        "reference": "amendment:1,exit:1",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 expressly preserves movement accounting and acceptance criteria. Updating for game-time landing and twice-the-rise pricing does not authorize dropping the glide account.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Observe and reconcile the interrupted glide and the landing separately, including settlement multiplicity, actual native walking, additional charges, residual, late movement debit and final turn balance.",
      "id": "R13-F1",
      "location": {
        "file": "tools/RuntimeHarness/PadEdgeScenario.cs",
        "line": 294
      },
      "priority": "P1",
      "requested_correction": "Capture the glide account before the landing replaces it and require the appropriate settlement for each operation. Restore independent ledger reconciliation at the existing precision while retaining the current vertical pricing and the displacement cross-check. Reclassify readings whose glide account cannot be established.",
      "requested_evidence": "Show a valid two-settlement example and negative checks for a missing or duplicate glide account, nonzero residual and a 0.10 m unexplained debit. Reconcile retained native readings where possible and mark unavailable observations unshown without exceeding the attempt limit.",
      "title": "Moving landing loses the independent glide accounting check",
      "trigger": "Press Land during an ascending or descending controller glide and let the vertical landing publish its own settlement."
    },
    {
      "acceptance_ids": [
        "S17-3",
        "OWNER AMENDMENT 1"
      ],
      "actual": "The teleport case accepts a numeric aim height above 2 m without requiring pinned mode. It samples stateAfterEnable only after clearing input, dropping the ability and clearing pointer mode, then ignores that state. A single cast event and unchanged owned altitude satisfy the arrival check. The paced case requires removal of the override, landing and Active, but ignores its recorded subsequent movement, remaining commands and recovery takeoff.",
      "basis": {
        "consequence": "A pin surviving disable until the harness clears the ability, a failed teleport that leaves the flyer at its starting height, or an interrupted paced order continuing on the ground can all escape the corresponding verdict. The published recovery claims exceed what these checks establish.",
        "evidence": "DisableRecoveryScenario.cs:64\u201395,194\u2013201,251\u2013275. PlaytestAttackScenario.cs:56\u201361 counts failed spell events. PlaytestTeleportScenario.cs:498\u2013525 records cast result, endpoint, support-relative height, movement and view agreement. TeleportAim.cs:45\u201352,130\u2013139 ends targeting when the ability disappears. FlightAim.cs:3913\u20133923 catches command interruption failures. FREEZE-2.md:1321\u20131329 and CONTROLS.md:345\u2013348 credit recovery and arrival.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "This is the first final review of the completed S17-3 package and its new pin case.",
        "reference": "amendment:1,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires evidence of override removal, absence of later actions and successful re-enable. The new pin pass is also the basis for closing a previously visible coverage gap.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish that a genuine pin existed and disappeared because of disable, that the interrupted paced order issued no later actions, and that re-enable allowed a working takeoff and a successful unpinned teleport to the intended point at the current height.",
      "id": "R13-F2",
      "location": {
        "file": "tools/RuntimeHarness/DisableRecoveryScenario.cs",
        "line": 257
      },
      "priority": "P1",
      "requested_correction": "Observe the pin before disable and during the disabled state before harness cleanup can erase it. Require the intended teleport to succeed and arrive using endpoint and support observations. Check the paced order's cancellation and the recovery takeoff, distinguishing the interrupted order from unrelated game commands. Narrow the coverage claims wherever the necessary evidence is unavailable.",
      "requested_evidence": "Provide per-stack observations of the live pin, its removal before cleanup, the active and removed speed override, absence of later actions from the interrupted order, and successful recovery with actual arrival. Demonstrate rejection of a failed cast with unchanged altitude and of an order that continues after disable.",
      "title": "Disable verdicts can pass without proving cancellation and recovery",
      "trigger": "Disable Flight while a teleport height is pinned or while Flight is pacing a real-time move, then re-enable and issue the recovery action."
    },
    {
      "acceptance_ids": [
        "S17-4",
        "OWNER AMENDMENT 1"
      ],
      "actual": "aimToPoint and the steering loop's closest value use product.AimGround. That API returns Flight's snapped endpoint. The raw cursor is recorded only as screen coordinates without the corresponding target error. aimInBackRoom checks the endpoint's side of the doorway, and the completion predicate observes the final stage and distance to that endpoint. It never samples the flyer's crossing of the doorway.",
      "basis": {
        "consequence": "A cursor miss concealed by snapping or a course ending in the back room by a different path can receive the pictured-passage pass. The record cannot separate steering accuracy, destination selection and actual traversal.",
        "evidence": "PadPassageScenario.cs:84\u2013119,145\u2013162 records the snapped aim, both terminal errors and cursor positions. FlightApi.cs:626 and FlightAim.cs:889,1245\u20131268 show that Ground is the snapped endpoint and DestinationPoint retains the original hit. PlaytestSettle supports a per-frame observer at PlaytestIndoorScenario.cs:780. FREEZE-2.md:131\u2013136 and 1345 credit the passage.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The owner deferred this controller acceptance obligation to the final checkpoint.",
        "reference": "amendment:1,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires the intended back-room location, independent cursor error, doorway crossing and final error. The existing final distances cover only part of that requirement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Retain the intended back-room destination, cursor error independently measured from the game's cursor at confirmation, observed passage through the intended doorway, and final errors relative to the order and intended location.",
      "id": "R13-F3",
      "location": {
        "file": "tools/RuntimeHarness/PadPassageScenario.cs",
        "line": 87
      },
      "priority": "P2",
      "requested_correction": "Measure the cursor independently of Flight's snapped target and record a crossing of the intended doorway from the flyer's trajectory. Preserve the current final-error measurements. Publish the supported observations or mark the missing parts unshown.",
      "requested_evidence": "For each stack, identify the run and commit and show the intended point, independent cursor error, snapped endpoint, doorway crossing observation and final errors. Show that a cursor miss or a path bypassing the doorway cannot qualify solely from the terminal position.",
      "title": "The controller passage lacks independent cursor and crossing evidence",
      "trigger": "Steer the controller cursor toward the back room, confirm a snapped destination and complete the course."
    },
    {
      "acceptance_ids": [
        "S17-2"
      ],
      "actual": "floorDelta and toFloor describe the selected raycast target. PlaytestArrived checks horizontal proximity and height above whichever support the flyer reached. Neither the writer nor Get-S17SaveProblems compares the observed arrival support with the starting support and intended floor. The cold reader correctly compares its position with the writer, which could already be on the wrong level.",
      "basis": {
        "consequence": "A teleport resolving on a nearby part of the original level could be saved and restored faithfully while the trial reports a successful transition to another floor.",
        "evidence": "SaveTrialsS17.cs:205\u2013226 derives floorDelta from the candidate hit. PlaytestTeleportScenario.cs:508\u2013525 records arrived and aboveFloor but checks no actual floor change. FlightSaveTrials.ps1:78\u201380,170\u2013179,211\u2013222 checks the target delta and writer-to-reader agreement. Test-RuntimeLab.ps1:3782 accepts a nominal teleport record with only casts, floorDelta and owned. FREEZE-2.md:1296\u20131297 claims a 0.663 m drop.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The different-floor save trial and its offline verdict were added for the final checkpoint.",
        "reference": "exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The claimed different-floor persistence case requires an observed support change. A selected destination and a faithful reload alone cannot establish that precondition.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify the actual arrival support against the source and intended destination, confirm that support in the writer's saved snapshot, then retain the existing cold-load and landing comparison.",
      "id": "R13-F4",
      "location": {
        "file": "tools/RuntimeHarness/SaveTrialsS17.cs",
        "line": 226
      },
      "priority": "P2",
      "requested_correction": "Use the observed arrival support and writer snapshot to establish the floor change in both the harness and the save-trial verdict. Preserve the existing archive, transfer and cold-position protections.",
      "requested_evidence": "Reconcile the retained source, target, arrival, saved, loaded and landed support heights on both stacks. Add an offline negative case in which the target is on another level but arrival and reload remain on the original level.",
      "title": "The teleport save trial verifies the target floor instead of the reached floor",
      "trigger": "A teleport aimed at the lower floor resolves within the horizontal arrival tolerance on a different support."
    },
    {
      "acceptance_ids": [
        "S17-2",
        "Two-attempt rule",
        "Rule 6"
      ],
      "actual": "Flight alone reached the harness in motion-writer run 20261227T041049Z on 745a605 and failed to establish motion. Run 20261227T043534Z on 4e4d697 failed to establish motion again. The page then credits run 20261227T051302Z on 1776e5c as the qualifying pass for that same cell.",
      "basis": {
        "consequence": "The handoff treats an exhausted cell as qualified and gives the motion case an additional opportunity unavailable to other blocked cells.",
        "evidence": "FREEZE-2.md:1283,1293,1301\u20131312 records the two failed probes, supervised recovery and third result. Both earlier runs reached the harness. The recorded owner recovery authorization concerns -RecoverOnly. The mission's rule 6 exception applies to launches that never reached the harness.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The three motion-writer attempts first appear in the final S17-2 submission.",
        "reference": "mission,exit:1,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The two-attempt ceiling remains binding. A probe failure followed by repaired harness code does not qualify for the missing-launch exception.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "After two controlled failed attempts at the same blocked item, move on and preserve its blocked disposition unless the effective task explicitly authorizes another attempt.",
      "id": "R13-F5",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 1293
      },
      "priority": "P1",
      "requested_correction": "Keep all three readings and disclose that the third Flight-alone motion run was outside the two-attempt allowance. Record the qualifying disposition after the second attempt as blocked and distinguish the later diagnostic result from the eligible Call of the Wild result. Align the handoff and qualification summary. Do not retry this cell.",
      "requested_evidence": "A per-stack attempt ledger with the run IDs, commits, harness-entry status and qualifying disposition, consistent with the published failed probes and the scope of the recovery authorization.",
      "title": "A third Flight-alone motion-save attempt is credited as qualification",
      "trigger": "The second motion writer reaches its probes and fails again, followed by a new player-command implementation and another launch."
    },
    {
      "acceptance_ids": [
        "R43",
        "R50",
        "S17-2"
      ],
      "actual": "The handoff inventory still assigns lifecycle gap 5 to later S17-2 work. The completed save package exercises airborne movement and a completed airborne passage. Its uncovered-state list omits the distinct grounded walk of a planned course and supplies no final reason for leaving that state uncovered.",
      "basis": {
        "consequence": "The owner is left without a disposition for a known save case where a course can be lost on reload without a message. The airborne refusal check cannot establish the behaviour of this branch.",
        "evidence": "LIFECYCLE-MATRIX.md:46\u201347 identifies the grounded course-walk case. FlightPersistence.cs:130 and 165 bypass capture when OwnedCount is zero. SaveTrialsS17.cs:38\u201352,102\u2013131,181\u2013188 covers different states. FREEZE-2.md:1314\u20131317 and 1455\u20131457 leave the earlier deferral unresolved.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The earlier handoff accepted a deferral to S17-2. This final checkpoint is where that deferral needs its actual disposition.",
        "reference": "mission,exit:1,exit:2",
        "related_to": [
          "R2-F12"
        ]
      },
      "blocking_rationale": "R50 requires doing the outstanding lifecycle work or explaining why it was omitted. There is no later checkpoint to which this case can remain assigned.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Give the grounded course-walk save case its own final coverage status and reason, including the distinction from an airborne save refusal.",
      "id": "R13-F6",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 1457
      },
      "priority": "P2",
      "requested_correction": "Update the final evidence and handoff to identify any existing observation of a save during the grounded course walk, or explicitly record it as untested with the reason and the known consequence. Keep the current save protections intact.",
      "requested_evidence": "A traceable final R43 gap 5 disposition that identifies the actual state tested or the reason no such trial was performed, without attributing airborne refusal evidence to a grounded course.",
      "title": "The grounded course-walk save case remains deferred past the final checkpoint",
      "trigger": "A course has landed and is walking to its destination with nobody airborne when the player saves."
    },
    {
      "acceptance_ids": [
        "S17-2",
        "Validation and evidence"
      ],
      "actual": "Get-RunVerdict computes the new outcome field before the save-transfer and release checks. Assert-SaveResult failures and Add-ReleaseToVerdict failures change passed and append problems without updating outcome. The final run summary and native gate can consequently print verdict=False alongside outcome=pass.",
      "basis": {
        "consequence": "A failed archive, changed cold position or unconfirmed release can be labelled pass in the new classification field. The Boolean still rejects the run, but the durable evidence contains contradictory gate classifications.",
        "evidence": "FlightLab.Common.ps1:7498\u20137517 computes outcome and then updates only passed and problems on release failure. Invoke-NativeScenario.ps1:198\u2013205,235\u2013243 does the same for save-result failure and publishes the final verdict. Invoke-NativeGate.ps1:36 prints both fields. The outcome field and gate output are introduced by this feature diff.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The new three-way outcome classification does not follow the existing post-verdict failure paths.",
        "reference": "file:scripts/runtime/FlightLab.Common.ps1",
        "related_to": []
      },
      "blocking_rationale": "A final gate classification must remain truthful when the transaction fails. This is particularly material for the new save trials and the protected release boundary.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The final verdict's classification agrees with its Boolean and problems after all save, restoration and release checks. A final transaction problem always produces a failure classification.",
      "id": "R13-F7",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 7514
      },
      "priority": "P2",
      "requested_correction": "Derive the final outcome after all validation stages or update it on every late failure path. Preserve the separate raw harness status and pending-release record.",
      "requested_evidence": "Offline tests starting from a passing preliminary verdict, then introducing a failed save transfer and an unconfirmed release separately. Both final records must have passed=false and outcome=fail. Retain a clean pass and an otherwise clean unshown case.",
      "title": "Late save and release failures leave the new outcome field at pass",
      "trigger": "The harness and initial verifier pass, then archive validation, cold-position validation or release confirmation fails."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R12-F1",
      "rationale": "AimConfirmationTests.cs:262\u2013286 advances simulated time on each step, bounds the initial preview wait at 9.9 seconds from a 9.5-second start, and requires exactly one request with a device-specific assertion before delivery. A missing preview now reaches a bounded failure. The candidate gate passed the confirmation tests."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r13-a402c1",
  "round": 13,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the frozen three-pass record, implements the targeted product and harness corrections, and adds guarded save trials, disable recovery and controller coverage. The published frozen status remains items 1, 2 and 10 within their tested scope. The final package retains failed runs and identifies several blocked cases. Its offline gate passes. The findings above limit which final native results can currently be credited.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Physical controller feel, visual presentation and the remaining hand checks that the lab could not establish.",
      "Availability of a class-based Shift caster and a six-member fixture party for the documented fixture-dependent cases.",
      "Owner acceptance of the remaining gameplay limitations, including the mixed-party shortfall and moving-controller route acquisition failure. PR #45 remains a draft."
    ],
    "scope_reviewed": "Reviewed continuation 2 through Stage 4 item 4 under owner amendments 1\u20133. Adjacent paths included quote and running-leg clearance, cap sampling, placement prediction, attack and spell attribution, mouse and pad confirmation, pointer and path-display substitution, landing and glide settlement, pace release and command interruption, teleport pin lifetime and cast delivery, persistence preflight and snapshot capture, writer-to-reader transfer, native verdict finalization, reservation recovery and the evidence handoff. Checked both misleading passes and legitimate blocked or unshown outcomes.",
    "unresolved_questions": [
      "Whether retained native records contain the missing independent glide account, disable observations, controller crossing and actual teleport support measurements.",
      "The real-time controller aim failure and the maneuver-lockout precondition remain unresolved after their reported attempt limits.",
      "The Flight-disabled walker comparison for Q4 remains unshown. No equivalence with walker stopping behaviour should be claimed from the existing readings."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
