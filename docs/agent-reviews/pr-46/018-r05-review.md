<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r05-review part=1/1 sha256=c8b39263a0b64f38858f24d850b86153cb1cc5cd379ed98bc0da54ccb48fbf7c -->
### Codex GPT-6.3 Astra — review — round 5 — candidate `63df18de09`

**Decision:** `changes_required` — The candidate passes the required offline gate. The repair improves all five pending areas, but the remaining verification gaps can still produce incorrect movement verdicts. The new evidence register also omits required skipped-check accounting.

Continuation for Claude

Complete the five existing findings below. Establish that the climb scenario actually observes native move dispatches from the click onward. Measure exploration expenditure directly, retain formation issuance through the paused selection trials, and distinguish an agent stop request from its observed outcome. Complete the run register with the independent checks skipped after each failure.

Preserve the verified improvements, existing movement bounds, Q4(b), the retained-walk exception and all historical dispositions. Use targeted counterexamples and the required committed-source gate. Respect the native attempt limits, use materially different eligible setups where available, and keep unavailable observations explicitly unobserved. No full qualification rerun or expansion of product scope is requested.

#### Findings

**R1-F5** · P1 · evidence_gap · blocks readiness — The climb refusal test reads an uninstalled move counter
- Location: `tools/RuntimeHarness/ClimbChecksScenario.cs:417`; acceptance: A1, A2, A3, A4
- Basis: `regression` — file:tools/RuntimeHarness/ClimbChecksScenario.cs; origin: repair_regression (The repair newly relies on an inactive counter and a delayed observation to certify the previously unresolved fallback case. Its revised clock comparison still permits materially more early clearance than timestamp rounding explains.)
- Consequence: The reported absence of a native fallback is unproved, and an early lockout release can still pass the repaired assertion.
- Evidence: ClimbChecksScenario.cs lines 73, 378–380, 417, 471–473, 561–562, 593–594 and 705–719. AimScenario.cs lines 474–498 reads the counter and waits. PanelScenario.cs lines 661–684 installs its Harmony observer only when EnsureMoveOrderCounter is called. Neither the climb scenario nor its setup calls it. FlightPilot.cs lines 493–509 records times to 0.001 seconds. ElevationScenario.cs lines 364–369 identifies the area-load requirement.
- Trigger: Dispatch a short native move during the aimed click and finish it before DestinationCommit and the following five frames complete. The uninstalled counter remains zero and WatchStill starts at the new position.
- Expected: Observe the intended flyer's move dispatches and position continuously from before each aimed click, and require clearance no earlier than completion of the qualifying round within timestamp precision.
- Actual: The new moveOrders assertions read MoveOrderCounter.Count, but ClimbChecks never installs that counter. DestinationCommit waits six frames and another 0.3 seconds before returning, then the scenario waits five more frames before WatchStill takes its starting position. A short fallback can finish in that interval. The clock predicate also accepts a clear at 5.96 seconds although both recorded timestamps have millisecond precision. The controller preconditions now expose the unavailable layer, but the scenario still switches after area load.
- Why it blocks / does not: A2 requires an attributable refusal and first legal retry on the qualifying clock. The repaired verdict still cannot exclude a short move or an early release.
- Requested correction: Activate and validate a dispatch observer for A before the clicks, cover the interval inside DestinationCommit, and tighten the lower clock boundary independently of the late-observation allowance. Retain the controller eligibility check and use a genuinely loaded controller route where permitted. Preserve exhausted attempts and cover unavailable cases offline.
- Requested evidence: Show a known move for A registering in the observer and a short fallback ending during the click helper failing the refusal check. Reject a 5.96-second clear while retaining the reported 6.016/6.027-second positives, genuine pause, B control and same-flight retries. Separate eligible controller observations from unavailable input.

**R1-F6** · P1 · required_gap · blocks readiness — The moving-pad verifier still infers zero spending from combat flags
- Location: `scripts/runtime/FlightLab.Common.ps1:4321`; acceptance: B
- Basis: `requirement` — mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4316-4328,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3307-3308; origin: new_evidence (The new exploration fixture and accounting predicate demonstrate that the previously requested final charge is still inferred from combat status despite a contradictory recorded cost.)
- Consequence: A record with a charge inconsistent with exploration can pass, and an unexpected debit during a redirect, Stop or cancel would not be detected by the new accounting.
- Evidence: Test-RuntimeLab.ps1 lines 3278–3282 supplies the positive fixture. FlightPadDestinations.cs lines 248–252 records Quote.CostMetres, which AimPlan.cs lines 929–935 sets to zero for uncharged exploration. FlightLab.Common.ps1 lines 4316–4328 reads the height and combat flags but ignores the cost and turn columns. MovingPadScenario.cs lines 216–227 and 239–277 records no spend delta. FlightApi.cs lines 498–499 exposes FlightSpentSeconds.
- Trigger: Use the passing exploration fixture with its existing 4.000 consumed cost, or supply tick rows showing a movement debit while leaving the press and final combat flags false.
- Expected: The consumed exploration quote and observed final debit must agree with zero movement charge throughout the trial, including Stop and cancel.
- Actual: The consumed height and terminal position are now compared. Exploration accounting consists of two IsInCombat samples. The verifier ignores the consumed cost and the turn readings in tickTrace, and the cancel trial records no expenditure. The passing exploration fixture still supplies 4.000 in the consumed CostMetres field for every trial.
- Why it blocks / does not: B explicitly requests the final charge. Combat status at two instants does not measure it.
- Requested correction: Record and reconcile actual spend and applicable settlement or turn observations across each exploration trial, including cancel. Validate the consumed cost separately from the target and correct the positive fixture. Preserve the timing, owner, held-confirmation and endpoint checks.
- Requested evidence: Reject the current nonzero exploration cost, a positive debit with both combat flags false, and a charged Stop or cancel. Retain the 0.17-second first-green control and the corrected 3.470 m column.

**R1-F8** · P1 · required_gap · blocks readiness — Formation issuance is discarded for the paused selection comparisons
- Location: `tools/RuntimeHarness/FormationScenario.cs:201`; acceptance: C
- Basis: `requirement` — mission,exit:1,evidence:source:tools/RuntimeHarness/FormationScenario.cs:412-440; origin: new_evidence (The new issuance helper reveals that the per-member evidence is restricted to the intervention controls. The mission's primary paused selection comparisons and no-extra-orders obligation remain uncovered.)
- Consequence: An extra or substituted native walker order during the actual paused redirect and selection swap can escape the verdict. The new 0.93 m CotW off-side miss also lacks the requested issuance history needed to distinguish competing dispatches from abandonment of the original command.
- Evidence: FormationScenario.cs lines 76–224 records the main cells without FormationProbe.Runs, line 260 clears those records, and lines 412–437 enforce moves.Count == 1 only in the unaffected branch. FormationProbe.cs lines 105–114 records frame, unit, command and point only. FlightFormation.cs lines 146 and 198 dispatch the walker outside the flyer commit counter. The evidence register records the off-side miss at 025940Z.
- Trigger: Resume the latest paused formation order, then dispatch a second native walker move to its same slot before or during selection of the walker. Both flyer counts and all final slot distances can remain correct.
- Expected: Preserve and reconcile effective per-member dispatches through the paused queue, resume, selection change and individual intervention, distinguishing legitimate route segments from duplicate orders.
- Actual: The new Runs collection is consumed only by the Stop-one and replace-one controls. The six main paused formation cells save interruption events, later target samples and aggregate Flight counts, then their accumulated run records are cleared before Stop-one. Ran also omits caller and selection. In the one-member controls Issuance checks an exact move count only for unaffected members.
- Why it blocks / does not: C explicitly requires preserving command identities, caller, issue frame, selection and destination per unit, with the latest order winning and no extra orders.
- Requested correction: Retain the run records separately for each main cell, including caller and selection at issuance. Bind the resumed dispatches to the latest slots and reconcile subsequent changes and cancellations. Account for all effective moves of the affected member as well as the others. Keep the individual clover and source checks.
- Requested evidence: Demonstrate rejection of a repeated same-slot walker dispatch after resume and an unexpected reissue to the stopped member. Preserve legitimate staged movement, the existing slot bounds and the separate cutscene, off-side and FormationTake outcomes.

**R1-F11** · P1 · evidence_gap · blocks readiness — The handoff stop result still measures agent presence
- Location: `src/KingmakerFlight/Native/FlightDestinations.cs:523`; acceptance: D2
- Basis: `required_evidence` — mission,exit:1,evidence:source:src/KingmakerFlight/Native/FlightDestinations.cs:520-528,evidence:source:scripts/runtime/FlightLab.Common.ps1:4583-4587; origin: new_evidence (The new producer and verifier establish the requested command identities, but expose that the purported outcome still measures a successful method call and agent presence rather than cessation or cancellation.)
- Consequence: A stop call that returns while movement continues can be credited as a successful stop. This is especially relevant because the original excess motion occurred on the new command's first tick under the old heading.
- Evidence: FlightDestinations.cs lines 520–528 sets stopped from agent existence and separately records IsReallyMoving. FlightLab.Common.ps1 lines 4079–4089 and 4583–4590 reads stopped=1 and the subsequent command but ignores moving. Test-RuntimeLab.ps1 lines 3533–3537 and 3666–3668 changes stopped to zero without testing continued movement. The historical outward step is documented in docs/evidence/s18/README.md lines 330–335.
- Trigger: Change the passing retirement record to stopped=1 moving=1 while retaining its correct outbound identity and subsequent committed command. The verifier does not inspect the changed movement outcome.
- Expected: Establish the actual stop or cancellation of the identified outbound and distinguish any initial outward step from progress on the replacement.
- Actual: The retirement event now names the correct walk. Its stopped flag is set from the agent being non-null after Stop returns. The separately recorded moving flag is ignored by the verifier. A retirement reporting stopped=1 moving=1 passes the same predicate as a stationary retirement. The first moving tick is checked by command identity and displacement magnitude without distinguishing outward carryover from return progress.
- Why it blocks / does not: D2 requires the old walk's cancellation and separate accounting of outward movement. The independent geometry bound alone cannot verify the stop outcome.
- Requested correction: Distinguish an attempted or completed Stop call from the observed agent or command outcome. Validate the latter against the movement trace, accounting for documented engine flag latency if applicable. Preserve the outbound identity, expiry, retained-walk and geometry checks.
- Requested evidence: Reject a record showing continued outbound motion despite stopped=1, including carryover on a replacement command. Show the actual retirement outcome and signed first movement on the corrected control, with the unchanged 0.2 m geometry and exact climbing charge bounds.

**R1-F12** · P2 · evidence_gap · blocks readiness — The newest run register omits checks skipped after verifier failures
- Location: `docs/evidence/s18/README.md:97`; acceptance: D3
- Basis: `regression` — file:docs/evidence/s18/README.md; origin: repair_regression (The repair resolves the retained reverse and r3a replay errors but introduces incomplete accounting for the newly added attempts, continuing the same D3 reporting obligation.)
- Consequence: The owner cannot reliably distinguish the checks actually evaluated on each attempt from later observations or determine which counterexamples have regression coverage.
- Evidence: docs/evidence/s18/README.md lines 82–101 and 401–402. FlightLab.Common.ps1 lines 4325–4359 shows that failing trial zero's tick reconciliation skips its remaining timing and handoff checks, the column and Stop trials and both paid controller turns. The repair's test diff adds pad and handoff fixture mutations only.
- Trigger: Read the first round-4 pad attempts alongside the verifier's execution order and compare the FormationTake carry-forward with the CotW result at 025940Z.
- Expected: Each failed verifier attempt identifies the first failure and downstream checks left unevaluated. Current summaries and regression-coverage claims agree with the individual records.
- Actual: The two previously identified historical rows are corrected. The new round-4 register names the failed tick reconciliation for 024823Z and 025200Z but omits the independent clauses skipped behind it. The current carry-forward also says FormationTake rejects every retained take despite the recorded 025940Z pass. The statement that every demonstrated false positive has a rejecting fixture exceeds the supplied climb and formation test coverage.
- Why it blocks / does not: D3 explicitly requires reporting the first failing clause and independent checks it skipped, separately from new runs. The latest attempt register does not consistently meet that requirement.
- Requested correction: Complete the round-4 skipped-check accounting, qualify the historical FormationTake summary with the recorded exception, and scope fixture claims to the cases actually covered. Preserve the corrected historical and replay rows.
- Requested evidence: Provide a consistent sanitized register tied to the existing run IDs and verifier revisions. This accounting correction needs no additional native launch.

#### Prior finding assessments

- **R1-F11** — `fix_rejected` — Verified the baseline, held-tick and retirement identity comparisons, the new foreign-command negatives, explicit expiry and the retained-walk guard. The stop outcome still relies on agent presence, and the verifier ignores reported continued movement.
- **R1-F12** — `fix_rejected` — Verified that the retained reversed-pad row now describes one incomplete trial and that the r3a formation row separates the original missing reader from the 576de1cf replay. The new run register repeats the skipped-check omission and conflicts with its own FormationTake summary.
- **R1-F5** — `fix_rejected` — Verified fresh refusal deltas, mode-specific messages, explicit controller availability and candidate readings, and the tighter clock window. The move observer is not installed in this scenario, monitoring starts late, and the lower boundary still permits a 50 ms early release. The controller confirmation remains explicitly unobserved.
- **R1-F6** — `fix_rejected` — Verified the corrected consumed-height comparison, 3.470 m column fixture, terminal position comparison and new rejecting fixtures. The positive fixture still carries a nonzero exploration cost, and actual spend remains unmeasured, including on cancel.
- **R1-F8** — `fix_rejected` — Verified the one-member slot and identity comparisons, exact group and replacement commit counts, unaffected-member counts and individual clover cleanup. The main paused trials discard the new issuance records and the affected-member count remains unrestricted.

#### Evidence assessment

- **Inspected:** The enrolled mission, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript guide, gate receipt and log, and prior findings ledger.; Sprint 18 frozen and targeted evidence, including the twelve reported s18-r4a and s18-r4b runs, prior blocked dispositions, package receipts and retained-record table.; Historical verifier sources at a9b82611 and 576de1cf, the original moving-pad trial prerequisite, and current verifier execution order.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4, exit code 0 and unchanged worktree. Independently matched the supplied log's SHA-256 to the receipt.; The gate log records 885 behavior tests, 7 build-input tests and 114 runtime-lab tests passing, including the controller and turn-verifier fixture groups.; Confirmed the detached HEAD, local tracking refs, integrated main ancestry and repair commit sequence. Verified that product source is unchanged from 77b3fddc through H and that H changes documentation only relative to bd93d809.; Inspected the complete round-4 repair diff and ran git diff --check successfully.
- **Source inspection only:** Traced the climb scenario through DestinationCommit, move-counter installation, source watching, controller setup, panel confirmation and the per-flyer round clock.; Traced the moving-pad consuming poll, exploration quote and spend accounting, movement tick producer, delayed answer and cancellation paths.; Traced formation slot submission, paused dispatch, native walker dispatch, interruption hooks, one-member interventions, marker cleanup and FormationTake.; Traced native retirement through RetireCourse, FloorGuard movement events, the handoff sampler, replacement dispatch, expiry and the retained low-passage walk.
- **Required gaps:** R1-F5 still lacks a functioning observation of short native fallback moves and a sufficiently precise lower clock boundary.; R1-F6 still lacks measured exploration charges through completion, Stop and cancel.; R1-F8 does not preserve and reconcile issuance for the principal paused formation comparisons.; R1-F11 does not validate the observed stop outcome of the retired native walk.; R1-F12 still lacks complete skipped-check reporting for the newest failed verifier attempts.
- **Limitations:** The foreground transcript is withheld. The supplied controller evidence contains the offline gate receipt and log, but no native gate logs or individual native result records. Native outcomes and restoration are assessed from the sanitized register.; The read-only review did not run builds, native scenarios, installation workflows or network operations. Remote state could only be compared with the snapshot's local tracking refs.; Private archives, practice sheets, recordings, guard snapshots and raw lab records were unavailable for independent inspection.

#### Summary

- **Delivered behavior:** The candidate implements shared climb eligibility and lockouts, per-flyer confirmations, exploration walk continuity and native reversal handling. The latest repair adds meaningful observations of refusal, consumed height, formation issuance, command retirement and marker cleanup. The offline gate passes. The supplied evidence does not yet establish all required movement outcomes.
- **Scope reviewed:** Round-4 repair through H, all five pending findings and their evidence. Adjacent paths inspected include aimed click dispatch and move observation, area-load gamepad setup, panel confirmation, per-unit combat clocks, pad approval and spending, formation queue and walker dispatch, selection and interruption, FormationTake, native retirement, passage retention, movement tick sampling, expiry and settlement verification.
- **Pending later-phase work:** none
- **Unresolved questions:** The original real-time controller confirmation and paused paid controller edit remain unobserved under the recorded setups.; The CotW off-side formation miss of 0.93 m remains unexplained. The subsequent pass does not resolve its cause.; Retain the documented blocked passage, lifecycle, lockout and FormationTake cases, together with moving and spent Acid Splash, outdoor gathering, CotW Shift, controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.
- **Remaining owner review:** Hands-on acceptance of physical controller delivery, movement feel, visible indicators and combat messages.; Merge and release decisions, including any later full qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2babd-399a-7b10-bca9-2c34f2754fd6`, duration 503.4s, response sha256 `acf0c503100d738775dc21518159fb4dbbd17b644bf7925569c05da615658e5b`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r05-756a98`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "63df18de093a2557d6cacd7a31b7bd79bdc3b8d4",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate passes the required offline gate. The repair improves all five pending areas, but the remaining verification gaps can still produce incorrect movement verdicts. The new evidence register also omits required skipped-check accounting.\n\nContinuation for Claude\n\nComplete the five existing findings below. Establish that the climb scenario actually observes native move dispatches from the click onward. Measure exploration expenditure directly, retain formation issuance through the paused selection trials, and distinguish an agent stop request from its observed outcome. Complete the run register with the independent checks skipped after each failure.\n\nPreserve the verified improvements, existing movement bounds, Q4(b), the retained-walk exception and all historical dispositions. Use targeted counterexamples and the required committed-source gate. Respect the native attempt limits, use materially different eligible setups where available, and keep unavailable observations explicitly unobserved. No full qualification rerun or expansion of product scope is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4, exit code 0 and unchanged worktree. Independently matched the supplied log's SHA-256 to the receipt.",
      "The gate log records 885 behavior tests, 7 build-input tests and 114 runtime-lab tests passing, including the controller and turn-verifier fixture groups.",
      "Confirmed the detached HEAD, local tracking refs, integrated main ancestry and repair commit sequence. Verified that product source is unchanged from 77b3fddc through H and that H changes documentation only relative to bd93d809.",
      "Inspected the complete round-4 repair diff and ran git diff --check successfully."
    ],
    "inspected": [
      "The enrolled mission, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript guide, gate receipt and log, and prior findings ledger.",
      "Sprint 18 frozen and targeted evidence, including the twelve reported s18-r4a and s18-r4b runs, prior blocked dispositions, package receipts and retained-record table.",
      "Historical verifier sources at a9b82611 and 576de1cf, the original moving-pad trial prerequisite, and current verifier execution order."
    ],
    "limitations": [
      "The foreground transcript is withheld. The supplied controller evidence contains the offline gate receipt and log, but no native gate logs or individual native result records. Native outcomes and restoration are assessed from the sanitized register.",
      "The read-only review did not run builds, native scenarios, installation workflows or network operations. Remote state could only be compared with the snapshot's local tracking refs.",
      "Private archives, practice sheets, recordings, guard snapshots and raw lab records were unavailable for independent inspection."
    ],
    "required_gaps": [
      "R1-F5 still lacks a functioning observation of short native fallback moves and a sufficiently precise lower clock boundary.",
      "R1-F6 still lacks measured exploration charges through completion, Stop and cancel.",
      "R1-F8 does not preserve and reconcile issuance for the principal paused formation comparisons.",
      "R1-F11 does not validate the observed stop outcome of the retired native walk.",
      "R1-F12 still lacks complete skipped-check reporting for the newest failed verifier attempts."
    ],
    "source_inspection_only": [
      "Traced the climb scenario through DestinationCommit, move-counter installation, source watching, controller setup, panel confirmation and the per-flyer round clock.",
      "Traced the moving-pad consuming poll, exploration quote and spend accounting, movement tick producer, delayed answer and cancellation paths.",
      "Traced formation slot submission, paused dispatch, native walker dispatch, interruption hooks, one-member interventions, marker cleanup and FormationTake.",
      "Traced native retirement through RetireCourse, FloorGuard movement events, the handoff sampler, replacement dispatch, expiry and the retained low-passage walk."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3",
        "A4"
      ],
      "actual": "The new moveOrders assertions read MoveOrderCounter.Count, but ClimbChecks never installs that counter. DestinationCommit waits six frames and another 0.3 seconds before returning, then the scenario waits five more frames before WatchStill takes its starting position. A short fallback can finish in that interval. The clock predicate also accepts a clear at 5.96 seconds although both recorded timestamps have millisecond precision. The controller preconditions now expose the unavailable layer, but the scenario still switches after area load.",
      "basis": {
        "consequence": "The reported absence of a native fallback is unproved, and an early lockout release can still pass the repaired assertion.",
        "evidence": "ClimbChecksScenario.cs lines 73, 378\u2013380, 417, 471\u2013473, 561\u2013562, 593\u2013594 and 705\u2013719. AimScenario.cs lines 474\u2013498 reads the counter and waits. PanelScenario.cs lines 661\u2013684 installs its Harmony observer only when EnsureMoveOrderCounter is called. Neither the climb scenario nor its setup calls it. FlightPilot.cs lines 493\u2013509 records times to 0.001 seconds. ElevationScenario.cs lines 364\u2013369 identifies the area-load requirement.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair newly relies on an inactive counter and a delayed observation to certify the previously unresolved fallback case. Its revised clock comparison still permits materially more early clearance than timestamp rounding explains.",
        "reference": "file:tools/RuntimeHarness/ClimbChecksScenario.cs",
        "related_to": []
      },
      "blocking_rationale": "A2 requires an attributable refusal and first legal retry on the qualifying clock. The repaired verdict still cannot exclude a short move or an early release.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Observe the intended flyer's move dispatches and position continuously from before each aimed click, and require clearance no earlier than completion of the qualifying round within timestamp precision.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/ClimbChecksScenario.cs",
        "line": 417
      },
      "priority": "P1",
      "requested_correction": "Activate and validate a dispatch observer for A before the clicks, cover the interval inside DestinationCommit, and tighten the lower clock boundary independently of the late-observation allowance. Retain the controller eligibility check and use a genuinely loaded controller route where permitted. Preserve exhausted attempts and cover unavailable cases offline.",
      "requested_evidence": "Show a known move for A registering in the observer and a short fallback ending during the click helper failing the refusal check. Reject a 5.96-second clear while retaining the reported 6.016/6.027-second positives, genuine pause, B control and same-flight retries. Separate eligible controller observations from unavailable input.",
      "title": "The climb refusal test reads an uninstalled move counter",
      "trigger": "Dispatch a short native move during the aimed click and finish it before DestinationCommit and the following five frames complete. The uninstalled counter remains zero and WatchStill starts at the new position."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The consumed height and terminal position are now compared. Exploration accounting consists of two IsInCombat samples. The verifier ignores the consumed cost and the turn readings in tickTrace, and the cancel trial records no expenditure. The passing exploration fixture still supplies 4.000 in the consumed CostMetres field for every trial.",
      "basis": {
        "consequence": "A record with a charge inconsistent with exploration can pass, and an unexpected debit during a redirect, Stop or cancel would not be detected by the new accounting.",
        "evidence": "Test-RuntimeLab.ps1 lines 3278\u20133282 supplies the positive fixture. FlightPadDestinations.cs lines 248\u2013252 records Quote.CostMetres, which AimPlan.cs lines 929\u2013935 sets to zero for uncharged exploration. FlightLab.Common.ps1 lines 4316\u20134328 reads the height and combat flags but ignores the cost and turn columns. MovingPadScenario.cs lines 216\u2013227 and 239\u2013277 records no spend delta. FlightApi.cs lines 498\u2013499 exposes FlightSpentSeconds.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new exploration fixture and accounting predicate demonstrate that the previously requested final charge is still inferred from combat status despite a contradictory recorded cost.",
        "reference": "mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4316-4328,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3307-3308",
        "related_to": []
      },
      "blocking_rationale": "B explicitly requests the final charge. Combat status at two instants does not measure it.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The consumed exploration quote and observed final debit must agree with zero movement charge throughout the trial, including Stop and cancel.",
      "id": "R1-F6",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4321
      },
      "priority": "P1",
      "requested_correction": "Record and reconcile actual spend and applicable settlement or turn observations across each exploration trial, including cancel. Validate the consumed cost separately from the target and correct the positive fixture. Preserve the timing, owner, held-confirmation and endpoint checks.",
      "requested_evidence": "Reject the current nonzero exploration cost, a positive debit with both combat flags false, and a charged Stop or cancel. Retain the 0.17-second first-green control and the corrected 3.470 m column.",
      "title": "The moving-pad verifier still infers zero spending from combat flags",
      "trigger": "Use the passing exploration fixture with its existing 4.000 consumed cost, or supply tick rows showing a movement debit while leaving the press and final combat flags false."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "The new Runs collection is consumed only by the Stop-one and replace-one controls. The six main paused formation cells save interruption events, later target samples and aggregate Flight counts, then their accumulated run records are cleared before Stop-one. Ran also omits caller and selection. In the one-member controls Issuance checks an exact move count only for unaffected members.",
      "basis": {
        "consequence": "An extra or substituted native walker order during the actual paused redirect and selection swap can escape the verdict. The new 0.93 m CotW off-side miss also lacks the requested issuance history needed to distinguish competing dispatches from abandonment of the original command.",
        "evidence": "FormationScenario.cs lines 76\u2013224 records the main cells without FormationProbe.Runs, line 260 clears those records, and lines 412\u2013437 enforce moves.Count == 1 only in the unaffected branch. FormationProbe.cs lines 105\u2013114 records frame, unit, command and point only. FlightFormation.cs lines 146 and 198 dispatch the walker outside the flyer commit counter. The evidence register records the off-side miss at 025940Z.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new issuance helper reveals that the per-member evidence is restricted to the intervention controls. The mission's primary paused selection comparisons and no-extra-orders obligation remain uncovered.",
        "reference": "mission,exit:1,evidence:source:tools/RuntimeHarness/FormationScenario.cs:412-440",
        "related_to": []
      },
      "blocking_rationale": "C explicitly requires preserving command identities, caller, issue frame, selection and destination per unit, with the latest order winning and no extra orders.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Preserve and reconcile effective per-member dispatches through the paused queue, resume, selection change and individual intervention, distinguishing legitimate route segments from duplicate orders.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 201
      },
      "priority": "P1",
      "requested_correction": "Retain the run records separately for each main cell, including caller and selection at issuance. Bind the resumed dispatches to the latest slots and reconcile subsequent changes and cancellations. Account for all effective moves of the affected member as well as the others. Keep the individual clover and source checks.",
      "requested_evidence": "Demonstrate rejection of a repeated same-slot walker dispatch after resume and an unexpected reissue to the stopped member. Preserve legitimate staged movement, the existing slot bounds and the separate cutscene, off-side and FormationTake outcomes.",
      "title": "Formation issuance is discarded for the paused selection comparisons",
      "trigger": "Resume the latest paused formation order, then dispatch a second native walker move to its same slot before or during selection of the walker. Both flyer counts and all final slot distances can remain correct."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "The retirement event now names the correct walk. Its stopped flag is set from the agent being non-null after Stop returns. The separately recorded moving flag is ignored by the verifier. A retirement reporting stopped=1 moving=1 passes the same predicate as a stationary retirement. The first moving tick is checked by command identity and displacement magnitude without distinguishing outward carryover from return progress.",
      "basis": {
        "consequence": "A stop call that returns while movement continues can be credited as a successful stop. This is especially relevant because the original excess motion occurred on the new command's first tick under the old heading.",
        "evidence": "FlightDestinations.cs lines 520\u2013528 sets stopped from agent existence and separately records IsReallyMoving. FlightLab.Common.ps1 lines 4079\u20134089 and 4583\u20134590 reads stopped=1 and the subsequent command but ignores moving. Test-RuntimeLab.ps1 lines 3533\u20133537 and 3666\u20133668 changes stopped to zero without testing continued movement. The historical outward step is documented in docs/evidence/s18/README.md lines 330\u2013335.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new producer and verifier establish the requested command identities, but expose that the purported outcome still measures a successful method call and agent presence rather than cessation or cancellation.",
        "reference": "mission,exit:1,evidence:source:src/KingmakerFlight/Native/FlightDestinations.cs:520-528,evidence:source:scripts/runtime/FlightLab.Common.ps1:4583-4587",
        "related_to": []
      },
      "blocking_rationale": "D2 requires the old walk's cancellation and separate accounting of outward movement. The independent geometry bound alone cannot verify the stop outcome.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish the actual stop or cancellation of the identified outbound and distinguish any initial outward step from progress on the replacement.",
      "id": "R1-F11",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightDestinations.cs",
        "line": 523
      },
      "priority": "P1",
      "requested_correction": "Distinguish an attempted or completed Stop call from the observed agent or command outcome. Validate the latter against the movement trace, accounting for documented engine flag latency if applicable. Preserve the outbound identity, expiry, retained-walk and geometry checks.",
      "requested_evidence": "Reject a record showing continued outbound motion despite stopped=1, including carryover on a replacement command. Show the actual retirement outcome and signed first movement on the corrected control, with the unchanged 0.2 m geometry and exact climbing charge bounds.",
      "title": "The handoff stop result still measures agent presence",
      "trigger": "Change the passing retirement record to stopped=1 moving=1 while retaining its correct outbound identity and subsequent committed command. The verifier does not inspect the changed movement outcome."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The two previously identified historical rows are corrected. The new round-4 register names the failed tick reconciliation for 024823Z and 025200Z but omits the independent clauses skipped behind it. The current carry-forward also says FormationTake rejects every retained take despite the recorded 025940Z pass. The statement that every demonstrated false positive has a rejecting fixture exceeds the supplied climb and formation test coverage.",
      "basis": {
        "consequence": "The owner cannot reliably distinguish the checks actually evaluated on each attempt from later observations or determine which counterexamples have regression coverage.",
        "evidence": "docs/evidence/s18/README.md lines 82\u2013101 and 401\u2013402. FlightLab.Common.ps1 lines 4325\u20134359 shows that failing trial zero's tick reconciliation skips its remaining timing and handoff checks, the column and Stop trials and both paid controller turns. The repair's test diff adds pad and handoff fixture mutations only.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair resolves the retained reverse and r3a replay errors but introduces incomplete accounting for the newly added attempts, continuing the same D3 reporting obligation.",
        "reference": "file:docs/evidence/s18/README.md",
        "related_to": []
      },
      "blocking_rationale": "D3 explicitly requires reporting the first failing clause and independent checks it skipped, separately from new runs. The latest attempt register does not consistently meet that requirement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each failed verifier attempt identifies the first failure and downstream checks left unevaluated. Current summaries and regression-coverage claims agree with the individual records.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 97
      },
      "priority": "P2",
      "requested_correction": "Complete the round-4 skipped-check accounting, qualify the historical FormationTake summary with the recorded exception, and scope fixture claims to the cases actually covered. Preserve the corrected historical and replay rows.",
      "requested_evidence": "Provide a consistent sanitized register tied to the existing run IDs and verifier revisions. This accounting correction needs no additional native launch.",
      "title": "The newest run register omits checks skipped after verifier failures",
      "trigger": "Read the first round-4 pad attempts alongside the verifier's execution order and compare the FormationTake carry-forward with the CotW result at 025940Z."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "Verified the baseline, held-tick and retirement identity comparisons, the new foreign-command negatives, explicit expiry and the retained-walk guard. The stop outcome still relies on agent presence, and the verifier ignores reported continued movement."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "Verified that the retained reversed-pad row now describes one incomplete trial and that the r3a formation row separates the original missing reader from the 576de1cf replay. The new run register repeats the skipped-check omission and conflicts with its own FormationTake summary."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "Verified fresh refusal deltas, mode-specific messages, explicit controller availability and candidate readings, and the tighter clock window. The move observer is not installed in this scenario, monitoring starts late, and the lower boundary still permits a 50 ms early release. The controller confirmation remains explicitly unobserved."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "Verified the corrected consumed-height comparison, 3.470 m column fixture, terminal position comparison and new rejecting fixtures. The positive fixture still carries a nonzero exploration cost, and actual spend remains unmeasured, including on cancel."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "Verified the one-member slot and identity comparisons, exact group and replacement commit counts, unaffected-member counts and individual clover cleanup. The main paused trials discard the new issuance records and the affected-member count remains unrestricted."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r05-756a98",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements shared climb eligibility and lockouts, per-flyer confirmations, exploration walk continuity and native reversal handling. The latest repair adds meaningful observations of refusal, consumed height, formation issuance, command retirement and marker cleanup. The offline gate passes. The supplied evidence does not yet establish all required movement outcomes.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on acceptance of physical controller delivery, movement feel, visible indicators and combat messages.",
      "Merge and release decisions, including any later full qualification."
    ],
    "scope_reviewed": "Round-4 repair through H, all five pending findings and their evidence. Adjacent paths inspected include aimed click dispatch and move observation, area-load gamepad setup, panel confirmation, per-unit combat clocks, pad approval and spending, formation queue and walker dispatch, selection and interruption, FormationTake, native retirement, passage retention, movement tick sampling, expiry and settlement verification.",
    "unresolved_questions": [
      "The original real-time controller confirmation and paused paid controller edit remain unobserved under the recorded setups.",
      "The CotW off-side formation miss of 0.93 m remains unexplained. The subsequent pass does not resolve its cause.",
      "Retain the documented blocked passage, lifecycle, lockout and FormationTake cases, together with moving and spent Acid Splash, outdoor gathering, CotW Shift, controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
