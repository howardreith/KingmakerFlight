<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r06-review part=1/1 sha256=50fae5b497aa19c1ec6190c41e70390e2de4d0a7a76f9f974551e7036d4bb421 -->
### Codex GPT-6.3 Astra — review — round 6 — candidate `3d15566cd1`

**Decision:** `changes_required` — The climb-refusal and handoff repairs are verified. The shared formation harness now makes the original Sprint 15 scenario fail unconditionally. Exploration spending, formation intervention records and skipped-check reporting remain incomplete.

Continuation for Claude
Correct the shared formation verdict so both callers have the observations their checks require. Preserve the group dispatch details through Stop and replacement, and account for dispatches across the paused queue. Measure final exploration spending across each complete controller trial, including Stop and cancel. Keep the improved quote, timing and handoff checks. Complete the existing run register from the verifier's execution order, distinguishing recorded failures from subsequent replays. Demonstrate these corrections with focused regression cases and the required clean-candidate gate. Preserve historical failures, exhausted setup attempts, the geometry and charge bounds, and the isolated-lab restrictions. No repeat of the full frozen matrix is requested.

#### Findings

**R6-F1** · P1 · defect · blocks readiness — The shared dispatch check makes both original s15 formation cells fail
- Location: `tools/RuntimeHarness/FormationScenario.cs:234`; acceptance: C
- Basis: `regression` — file:tools/RuntimeHarness/FormationScenario.cs; origin: repair_regression (The repair introduced a mandatory dispatch predicate in the shared scenario without enabling its observer for the existing s15 caller.)
- Consequence: The original mixed-party regression scenario can never pass, masking whether the original redirect and selection behavior actually works.
- Evidence: ElevationScenario.cs lines 710-713 shares DirectFormation between s15 and s18. FormationScenario.cs lines 67-82 conditionally installs the probe and clears Runs. Lines 215-234 require a nonempty per-member dispatch record in both modes. FlightLab.Common.ps1 lines 6379-6384 requires both s15 formation checks.
- Trigger: Run s15-formation-open through ElevationScenario with the three members arriving correctly and all pre-existing formation conditions satisfied.
- Expected: Both formation callers must be capable of passing when their required movements and observations are correct. The diagnostic scenario must continue rejecting duplicate dispatches.
- Actual: DirectFormation installs FormationProbe and assigns its watched group only when diagnose is true. The new dispatchOk predicate runs unconditionally and requires one observed move for every member. The s15 caller passes false, clears Runs and has no producer for those entries. Both mandatory formation cells therefore fail even with correct movement.
- Why it blocks / does not: Mission C explicitly retains the original formation comparison and mixed-party regressions. This failure follows directly from the caller and predicate, independently of any cutscene or actual slot miss.
- Requested correction: Supply and clean up the dispatch observer for every caller that requires its output, or scope the additional diagnostic predicate to the caller that supplies it while preserving the original s15 checks. Keep the stricter s18 arrival and duplicate-order checks.
- Requested evidence: Demonstrate that a valid original s15 off/on comparison is no longer rejected solely because the observer is absent, and that s18 still accepts one legitimate dispatch and rejects a repeated same-slot walker dispatch. A focused harness regression is sufficient without reopening exhausted native setups.

**R1-F6** · P1 · required_gap · blocks readiness — The moving-pad verifier still lacks a complete final-charge observation
- Location: `scripts/runtime/FlightLab.Common.ps1:4340`; acceptance: B
- Basis: `requirement` — mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4338-4347; origin: new_evidence (The new accounting predicate shows exactly which observations are interpreted as final spending. They establish a zero quote and turn absence at sampled ticks while leaving the previously requested complete debit observation unresolved.)
- Consequence: The verifier can accept incomplete spending evidence. An earlier debit or a charge settled outside the retained movement ticks is invisible, and an omitted cancel record bypasses its accounting checks.
- Evidence: MovingPadScenario.cs lines 216-225 and 274-282 truncate both traces to 40 tick ends. FlightHandoff.cs lines 199-209 emits dashes when CurrentTurn is null. FlightPadDestinations.cs lines 248-252 records the quote. FlightApi.cs lines 498-499 and TurnBudget.cs lines 25-35 expose actual cumulative Flight debits. FlightLab.Common.ps1 lines 4340-4345 checks the price and turn columns, and lines 4386-4396 makes cancel accounting conditional on record presence.
- Trigger: Remove on.cancel from the otherwise passing synthetic record, or consider a trial with a debit before its last 40 clean tick ends. The current accounting has no required observation that distinguishes either case from a fully evidenced zero-charge trial.
- Expected: Every exploration trial must establish zero actual charge from the old order's launch through final settlement or cancellation, alongside its zero consumed quote and applicable turn observations. Required cancel evidence must be present.
- Actual: The repair validates the consumed quote and requires absent turn readings in retained tick rows. Each trial saves only the last 40 tick ends. Neither the redirect rows nor cancel record a complete debit or settlement delta. The verifier also skips the new cancel accounting entirely when on.cancel is absent.
- Why it blocks / does not: B explicitly requires the final charge. A zero quote and a bounded tail of turn-absence samples do not establish that amount across an entire trial.
- Requested correction: Record and reconcile complete-trial debit and applicable settlement observations for reversal, column, Stop and cancel. A cumulative before/after reading with appropriate settlement and turn coverage is one option. Require the cancel record and preserve the corrected one-old-Confirm and one-old-order expectation, timing, identity and endpoint checks.
- Requested evidence: Reject a missing cancel record, a positive measured debit despite a zero quote and clean final tick rows, and a charged Stop or cancel. Retain the zero-charge positive controls, 0.17-second first green and 3.470 m column. Keep any historical records lacking the new measurement explicitly unevaluable for that component.

**R1-F8** · P2 · required_gap · blocks readiness — Formation intervention records still discard original dispatch details
- Location: `tools/RuntimeHarness/FormationScenario.cs:452`; acceptance: C
- Basis: `requirement` — mission,exit:1,evidence:source:docs/evidence/s18/README.md:75-110; origin: new_evidence (The new evidence describes caller and selection on each dispatch and exact intervention counts. Following those newly collected fields to the stored control records shows the remaining loss of evidence for the same per-member issuance obligation.)
- Consequence: The control records cannot establish who issued each original group move or which destination and selection were in force at issuance. An extra native walker dispatch before resume is excluded from the new order-count check.
- Evidence: FormationProbe.cs lines 105-116 collects the required fields. FormationScenario.cs lines 315-323 and 397-408 retain only intervention summaries and the replacement moves. Issuance at lines 435-456 discards the original target, selection and caller. Runs is cleared between controls. Lines 127-172 and 215 use a later command sample and skip the pre-resume dispatches. FlightFormation.cs lines 138-146 and 185-199 issue native walker moves independently of the flyer order counter.
- Trigger: Complete Stop-one and begin replace-one. The next control clears Runs, leaving only the reduced issuance summary for the earlier group order. The same loss occurs for the original group moves in replace-one.
- Expected: The main and individual intervention comparisons must retain attributable original and replacement dispatches for every member and distinguish legitimate outbound movement, the paused queue and resumed execution.
- Actual: The main diagnostic cells now retain full run rows and correctly count post-resume moves. The Stop-one and replace-one controls still reduce each original group dispatch to command ID, frame, slot miss and count. The original target, caller and selection at issuance are discarded. Only the replacement's later moves are retained in full. The new main-cell count also excludes all runs before the resume boundary.
- Why it blocks / does not: C explicitly requires preservation and inspection of command identity, caller, issue frame, selection and destination per unit across the selection and intervention comparisons, with no extra orders.
- Requested correction: Preserve the complete original group dispatch records or equivalent fields for both individual controls before filtering or clearing Runs. Retain the expected destinations needed to interpret the recorded targets. Reconcile the outbound and paused intervals separately from the resumed moves so unexpected walker dispatches are visible. Preserve the exact affected-member counts, source checks and clover checks.
- Requested evidence: Show retained per-member command, caller, selection, frame and destination for Stop-one and replace-one, including the walker. Demonstrate that an extra walker dispatch during the paused queue or a reissue to the stopped member is detected while a legitimate group order followed by the individual replacement is accepted.

**R1-F12** · P2 · evidence_gap · blocks readiness — The latest register still omits independent checks skipped by verifier failures
- Location: `docs/evidence/s18/README.md:99`; acceptance: D3
- Basis: `required_evidence` — mission,exit:2,evidence:source:docs/evidence/s18/README.md:75-110; origin: new_evidence (The newly added run register repeats the earlier omission for the latest pad and formation failures despite correcting the specifically identified round-4 rows.)
- Consequence: Readers cannot distinguish all observations actually verified on the original runs from those evaluated only on replay or never reached.
- Evidence: docs/evidence/s18/README.md lines 98-103 records the new outcomes. At 65632744 the cancel predicate throws on the old launch's Confirm count before the tick-presence and no-turn checks. FlightLab.Common.ps1 lines 4386-4396 retains that execution order after a5323d47. Assert-FormationTake lines 4132-4172 throws stationary member at an early stage before subsequent selection, height, leg and change-of-course, Stop and landing checks.
- Trigger: Compare the s18-r5a register with the original cancel-verifier execution order and the early stationary-member throw in Assert-FormationTake.
- Expected: Each recorded verifier failure must identify the independent checks left unevaluated, with later replay results clearly distinguished.
- Actual: The round-4 corrections are present. The new register lists only the two controller turns as skipped after the recorded cancel failure. The original failure also prevented the independent cancel tick checks. The formation rows name the stationary-member failure without identifying the later take checks left unevaluated.
- Why it blocks / does not: D3 expressly requires the first failing verifier clause and the independent checks it skipped, separately from new runs and replays.
- Requested correction: Complete the skipped-check accounting for the recorded 040938Z and 041314Z cancel failures and the 041707Z and 042100Z formation-take failures. Reuse a shared failure-to-skipped-check mapping for recurring verdicts where appropriate. Keep the original revisions, replay outcomes and the 025940Z exception intact.
- Requested evidence: Provide a consistent sanitized register linked to the existing run IDs and verifier revisions that distinguishes original, replayed and unevaluated checks. No additional native launch is needed.

#### Prior finding assessments

- **R1-F11** — `fix_verified` — The verifier now requires both the Stop request and moving=0 on the identified outbound. It projects the first subsequent displacement onto the measured outbound heading and requires return progress after commit or onward progress after expiry. The gate includes rejecting fixtures for continued motion and both wrong directions. Command binding, held movement and charge checks, the 0.2 m geometry bound and exact climbing ceiling remain in force.
- **R1-F12** — `fix_rejected` — The round-4 pad and turn rows, the FormationTake exception and the narrowed fixture-coverage statement are corrected. The new register still omits independent cancel checks skipped by the original failure and downstream take checks skipped by stationary-member failures.
- **R1-F5** — `fix_verified` — ClimbChecks installs the move observer before the trials. StillSampler starts before each aimed click, spans DestinationCommit and the subsequent observation period, and checks the flyer's orders and maximum drift. The lower clock threshold is now 5.999 seconds, excluding the prior 5.96-second counterexample. The register reports 28-29 sampled frames and clearances at 6.033 and 6.030 seconds. Controller input remains explicitly unavailable, with offline controller and confirmation coverage and no claim of a native controller pass.
- **R1-F6** — `fix_rejected` — The consumed-price check, corrected positive fixture, numeric turn-reading negatives and cancel launch-count correction are verified. Actual expenditure across the whole trial remains unmeasured, and the new cancel accounting is optional when its record is missing.
- **R1-F8** — `fix_rejected` — The main diagnostic cells retain dispatch rows and reject repeated post-resume moves. The intervention controls now enforce exact counts for the affected member as well. They still discard the original group dispatch's caller, selection and target, and the new dispatch reconciliation starts after the paused queue. The separate failure introduced in the original s15 caller is recorded as R6-F1.

#### Evidence assessment

- **Inspected:** The enrolled mission, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript, prior findings ledger and controller gate artifacts.; The complete round-5 repair diff, relevant feature changes and callers, the intermediate cancel-verifier correction at a5323d47, and the sanitized Sprint 18 evidence register.; The six reported s18-r5a runs at 65632744 and the reported turn-record replays. Product and harness source are unchanged between that native block and the candidate.
- **Executed verification:** Confirmed the detached HEAD, mission SHA-256, integrated-base ancestry and the eight-file correction diff from 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4. The correction passes git diff --check.; Verified controller receipt test#ee23aed1c6 and its matching log SHA-256 e7495e2f72fb4ac8fd7fe43d61c0e44ef89296a7da5c44c89a45f8eb4b805017. scripts/Test.ps1 ran on clean candidate 3d15566cd16fc1dcfc49581a132bf05e706cb7a3 and exited successfully.; The gate log confirms the build and reference checks, 885 behavior tests, 7 build-input checks and 114 runtime-lab self-tests. The recorded DLL SHA-256 is 09bf0971c773ac377126f66f29e96d6c150a17e0d010256c7a5373cdbb112f71.
- **Source inspection only:** The installed move counter, pre-click StillSampler interval, per-flyer movement filtering and six-second clock threshold.; The controller quote and tick producers, cumulative Flight debit and settlement paths, and cancel-record handling.; The shared formation caller, probe installation, dispatch collection, intervention records and mandatory scenario checks.; The retirement outcome, signed first-displacement calculation, held movement and charge checks, and unchanged independent geometry and climbing ceilings.
- **Required gaps:** Restore a functioning original s15-formation-open verdict.; Measure and reconcile complete exploration-trial spending, including cancel and Stop.; Retain per-member issuance evidence in the individual formation controls and reconcile the paused dispatch interval.; Complete the independent checks skipped by the recorded verifier failures.
- **Limitations:** The read-only review did not execute builds, tests, native scenarios, preflight, restoration or network operations. The controller gate is the independently corroborated execution evidence.; The foreground transcript supplies the gate artifacts. Private native records, replay outputs, clips, guard snapshots, candidate ZIP and remote publication receipts were unavailable for independent inspection. Native outcomes and restoration are attributed to the sanitized register.; The gate exercises synthetic verifier records without executing the Unity harness scenarios. The new climb sampler lacks a supplied positive dispatch or short-fallback counterexample. The reported controller climb cell remains unobserved.; The earlier frozen matrix and cold-load block ran on an earlier candidate. The recent focused runs do not establish release qualification.

#### Summary

- **Delivered behavior:** The candidate preserves the previous product DLL and improves climb-refusal sampling, the qualifying clock boundary, controller quote validation, resumed formation dispatch counts and signed native-walk handoff verification. The verified offline gate passes. The reported native block remains a focused, partially failing block. The repair introduces a deterministic failure in the original formation harness and leaves three prior evidence obligations incomplete.
- **Scope reviewed:** Reviewed the five pending obligations and the repair's adjacent callers. These included ClimbChecks, DestinationCommit, MoveOrderCounter, StillSampler, panel and gamepad confirmation, MovingStick, FlightPadDestinations, FlightHandoff, TurnBudget, VerticalOrders, glide settlement, both ElevationScenario formation callers, FormationProbe, FlightFormation, FlightAim interruption and issuance paths, FormationTake, RedirectScenario, FlightDestinations, the PowerShell verdicts and their regression fixtures. Compared the original and corrected verifier revisions with the recent and historical evidence registers.
- **Pending later-phase work:** none
- **Unresolved questions:** Native controller climb confirmation, the paid controller pause setup, the original cutscene-interrupted formation comparison, the intermittent off-side miss, the shared FormationTake failure and the Flight-disabled walker comparison remain limited to their recorded dispositions.; The climb helper also reads a global move count during the click. An unrelated actor moving during that interval could cause a false refusal-test failure despite a clean per-flyer sample.; Several older controller identity-negative fixtures still contain the now-invalid 4.000 exploration price. Their rejection alone no longer isolates the intended identity predicate.; Carry forward moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.
- **Remaining owner review:** Hands-on movement feel, physical controller delivery, visual presentation and acceptance of the candidate practice session.; Merge and release decisions after the required corrections and applicable qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2baef-76cd-78e2-b654-f58c9608d03d`, duration 551.9s, response sha256 `bb6f4cc020f79c002940727e878ce1271ac715ad7c66d4aec236ed6034a65613`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r06-851cd1`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3d15566cd16fc1dcfc49581a132bf05e706cb7a3",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The climb-refusal and handoff repairs are verified. The shared formation harness now makes the original Sprint 15 scenario fail unconditionally. Exploration spending, formation intervention records and skipped-check reporting remain incomplete.\n\nContinuation for Claude\nCorrect the shared formation verdict so both callers have the observations their checks require. Preserve the group dispatch details through Stop and replacement, and account for dispatches across the paused queue. Measure final exploration spending across each complete controller trial, including Stop and cancel. Keep the improved quote, timing and handoff checks. Complete the existing run register from the verifier's execution order, distinguishing recorded failures from subsequent replays. Demonstrate these corrections with focused regression cases and the required clean-candidate gate. Preserve historical failures, exhausted setup attempts, the geometry and charge bounds, and the isolated-lab restrictions. No repeat of the full frozen matrix is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD, mission SHA-256, integrated-base ancestry and the eight-file correction diff from 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4. The correction passes git diff --check.",
      "Verified controller receipt test#ee23aed1c6 and its matching log SHA-256 e7495e2f72fb4ac8fd7fe43d61c0e44ef89296a7da5c44c89a45f8eb4b805017. scripts/Test.ps1 ran on clean candidate 3d15566cd16fc1dcfc49581a132bf05e706cb7a3 and exited successfully.",
      "The gate log confirms the build and reference checks, 885 behavior tests, 7 build-input checks and 114 runtime-lab self-tests. The recorded DLL SHA-256 is 09bf0971c773ac377126f66f29e96d6c150a17e0d010256c7a5373cdbb112f71."
    ],
    "inspected": [
      "The enrolled mission, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, developer report, transcript, prior findings ledger and controller gate artifacts.",
      "The complete round-5 repair diff, relevant feature changes and callers, the intermediate cancel-verifier correction at a5323d47, and the sanitized Sprint 18 evidence register.",
      "The six reported s18-r5a runs at 65632744 and the reported turn-record replays. Product and harness source are unchanged between that native block and the candidate."
    ],
    "limitations": [
      "The read-only review did not execute builds, tests, native scenarios, preflight, restoration or network operations. The controller gate is the independently corroborated execution evidence.",
      "The foreground transcript supplies the gate artifacts. Private native records, replay outputs, clips, guard snapshots, candidate ZIP and remote publication receipts were unavailable for independent inspection. Native outcomes and restoration are attributed to the sanitized register.",
      "The gate exercises synthetic verifier records without executing the Unity harness scenarios. The new climb sampler lacks a supplied positive dispatch or short-fallback counterexample. The reported controller climb cell remains unobserved.",
      "The earlier frozen matrix and cold-load block ran on an earlier candidate. The recent focused runs do not establish release qualification."
    ],
    "required_gaps": [
      "Restore a functioning original s15-formation-open verdict.",
      "Measure and reconcile complete exploration-trial spending, including cancel and Stop.",
      "Retain per-member issuance evidence in the individual formation controls and reconcile the paused dispatch interval.",
      "Complete the independent checks skipped by the recorded verifier failures."
    ],
    "source_inspection_only": [
      "The installed move counter, pre-click StillSampler interval, per-flyer movement filtering and six-second clock threshold.",
      "The controller quote and tick producers, cumulative Flight debit and settlement paths, and cancel-record handling.",
      "The shared formation caller, probe installation, dispatch collection, intervention records and mandatory scenario checks.",
      "The retirement outcome, signed first-displacement calculation, held movement and charge checks, and unchanged independent geometry and climbing ceilings."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "DirectFormation installs FormationProbe and assigns its watched group only when diagnose is true. The new dispatchOk predicate runs unconditionally and requires one observed move for every member. The s15 caller passes false, clears Runs and has no producer for those entries. Both mandatory formation cells therefore fail even with correct movement.",
      "basis": {
        "consequence": "The original mixed-party regression scenario can never pass, masking whether the original redirect and selection behavior actually works.",
        "evidence": "ElevationScenario.cs lines 710-713 shares DirectFormation between s15 and s18. FormationScenario.cs lines 67-82 conditionally installs the probe and clears Runs. Lines 215-234 require a nonempty per-member dispatch record in both modes. FlightLab.Common.ps1 lines 6379-6384 requires both s15 formation checks.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced a mandatory dispatch predicate in the shared scenario without enabling its observer for the existing s15 caller.",
        "reference": "file:tools/RuntimeHarness/FormationScenario.cs",
        "related_to": []
      },
      "blocking_rationale": "Mission C explicitly retains the original formation comparison and mixed-party regressions. This failure follows directly from the caller and predicate, independently of any cutscene or actual slot miss.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Both formation callers must be capable of passing when their required movements and observations are correct. The diagnostic scenario must continue rejecting duplicate dispatches.",
      "id": "R6-F1",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 234
      },
      "priority": "P1",
      "requested_correction": "Supply and clean up the dispatch observer for every caller that requires its output, or scope the additional diagnostic predicate to the caller that supplies it while preserving the original s15 checks. Keep the stricter s18 arrival and duplicate-order checks.",
      "requested_evidence": "Demonstrate that a valid original s15 off/on comparison is no longer rejected solely because the observer is absent, and that s18 still accepts one legitimate dispatch and rejects a repeated same-slot walker dispatch. A focused harness regression is sufficient without reopening exhausted native setups.",
      "title": "The shared dispatch check makes both original s15 formation cells fail",
      "trigger": "Run s15-formation-open through ElevationScenario with the three members arriving correctly and all pre-existing formation conditions satisfied."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The repair validates the consumed quote and requires absent turn readings in retained tick rows. Each trial saves only the last 40 tick ends. Neither the redirect rows nor cancel record a complete debit or settlement delta. The verifier also skips the new cancel accounting entirely when on.cancel is absent.",
      "basis": {
        "consequence": "The verifier can accept incomplete spending evidence. An earlier debit or a charge settled outside the retained movement ticks is invisible, and an omitted cancel record bypasses its accounting checks.",
        "evidence": "MovingPadScenario.cs lines 216-225 and 274-282 truncate both traces to 40 tick ends. FlightHandoff.cs lines 199-209 emits dashes when CurrentTurn is null. FlightPadDestinations.cs lines 248-252 records the quote. FlightApi.cs lines 498-499 and TurnBudget.cs lines 25-35 expose actual cumulative Flight debits. FlightLab.Common.ps1 lines 4340-4345 checks the price and turn columns, and lines 4386-4396 makes cancel accounting conditional on record presence.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new accounting predicate shows exactly which observations are interpreted as final spending. They establish a zero quote and turn absence at sampled ticks while leaving the previously requested complete debit observation unresolved.",
        "reference": "mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4338-4347",
        "related_to": []
      },
      "blocking_rationale": "B explicitly requires the final charge. A zero quote and a bounded tail of turn-absence samples do not establish that amount across an entire trial.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Every exploration trial must establish zero actual charge from the old order's launch through final settlement or cancellation, alongside its zero consumed quote and applicable turn observations. Required cancel evidence must be present.",
      "id": "R1-F6",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4340
      },
      "priority": "P1",
      "requested_correction": "Record and reconcile complete-trial debit and applicable settlement observations for reversal, column, Stop and cancel. A cumulative before/after reading with appropriate settlement and turn coverage is one option. Require the cancel record and preserve the corrected one-old-Confirm and one-old-order expectation, timing, identity and endpoint checks.",
      "requested_evidence": "Reject a missing cancel record, a positive measured debit despite a zero quote and clean final tick rows, and a charged Stop or cancel. Retain the zero-charge positive controls, 0.17-second first green and 3.470 m column. Keep any historical records lacking the new measurement explicitly unevaluable for that component.",
      "title": "The moving-pad verifier still lacks a complete final-charge observation",
      "trigger": "Remove on.cancel from the otherwise passing synthetic record, or consider a trial with a debit before its last 40 clean tick ends. The current accounting has no required observation that distinguishes either case from a fully evidenced zero-charge trial."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "The main diagnostic cells now retain full run rows and correctly count post-resume moves. The Stop-one and replace-one controls still reduce each original group dispatch to command ID, frame, slot miss and count. The original target, caller and selection at issuance are discarded. Only the replacement's later moves are retained in full. The new main-cell count also excludes all runs before the resume boundary.",
      "basis": {
        "consequence": "The control records cannot establish who issued each original group move or which destination and selection were in force at issuance. An extra native walker dispatch before resume is excluded from the new order-count check.",
        "evidence": "FormationProbe.cs lines 105-116 collects the required fields. FormationScenario.cs lines 315-323 and 397-408 retain only intervention summaries and the replacement moves. Issuance at lines 435-456 discards the original target, selection and caller. Runs is cleared between controls. Lines 127-172 and 215 use a later command sample and skip the pre-resume dispatches. FlightFormation.cs lines 138-146 and 185-199 issue native walker moves independently of the flyer order counter.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new evidence describes caller and selection on each dispatch and exact intervention counts. Following those newly collected fields to the stored control records shows the remaining loss of evidence for the same per-member issuance obligation.",
        "reference": "mission,exit:1,evidence:source:docs/evidence/s18/README.md:75-110",
        "related_to": []
      },
      "blocking_rationale": "C explicitly requires preservation and inspection of command identity, caller, issue frame, selection and destination per unit across the selection and intervention comparisons, with no extra orders.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The main and individual intervention comparisons must retain attributable original and replacement dispatches for every member and distinguish legitimate outbound movement, the paused queue and resumed execution.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 452
      },
      "priority": "P2",
      "requested_correction": "Preserve the complete original group dispatch records or equivalent fields for both individual controls before filtering or clearing Runs. Retain the expected destinations needed to interpret the recorded targets. Reconcile the outbound and paused intervals separately from the resumed moves so unexpected walker dispatches are visible. Preserve the exact affected-member counts, source checks and clover checks.",
      "requested_evidence": "Show retained per-member command, caller, selection, frame and destination for Stop-one and replace-one, including the walker. Demonstrate that an extra walker dispatch during the paused queue or a reissue to the stopped member is detected while a legitimate group order followed by the individual replacement is accepted.",
      "title": "Formation intervention records still discard original dispatch details",
      "trigger": "Complete Stop-one and begin replace-one. The next control clears Runs, leaving only the reduced issuance summary for the earlier group order. The same loss occurs for the original group moves in replace-one."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The round-4 corrections are present. The new register lists only the two controller turns as skipped after the recorded cancel failure. The original failure also prevented the independent cancel tick checks. The formation rows name the stationary-member failure without identifying the later take checks left unevaluated.",
      "basis": {
        "consequence": "Readers cannot distinguish all observations actually verified on the original runs from those evaluated only on replay or never reached.",
        "evidence": "docs/evidence/s18/README.md lines 98-103 records the new outcomes. At 65632744 the cancel predicate throws on the old launch's Confirm count before the tick-presence and no-turn checks. FlightLab.Common.ps1 lines 4386-4396 retains that execution order after a5323d47. Assert-FormationTake lines 4132-4172 throws stationary member at an early stage before subsequent selection, height, leg and change-of-course, Stop and landing checks.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly added run register repeats the earlier omission for the latest pad and formation failures despite correcting the specifically identified round-4 rows.",
        "reference": "mission,exit:2,evidence:source:docs/evidence/s18/README.md:75-110",
        "related_to": []
      },
      "blocking_rationale": "D3 expressly requires the first failing verifier clause and the independent checks it skipped, separately from new runs and replays.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each recorded verifier failure must identify the independent checks left unevaluated, with later replay results clearly distinguished.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 99
      },
      "priority": "P2",
      "requested_correction": "Complete the skipped-check accounting for the recorded 040938Z and 041314Z cancel failures and the 041707Z and 042100Z formation-take failures. Reuse a shared failure-to-skipped-check mapping for recurring verdicts where appropriate. Keep the original revisions, replay outcomes and the 025940Z exception intact.",
      "requested_evidence": "Provide a consistent sanitized register linked to the existing run IDs and verifier revisions that distinguishes original, replayed and unevaluated checks. No additional native launch is needed.",
      "title": "The latest register still omits independent checks skipped by verifier failures",
      "trigger": "Compare the s18-r5a register with the original cancel-verifier execution order and the early stationary-member throw in Assert-FormationTake."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F11",
      "rationale": "The verifier now requires both the Stop request and moving=0 on the identified outbound. It projects the first subsequent displacement onto the measured outbound heading and requires return progress after commit or onward progress after expiry. The gate includes rejecting fixtures for continued motion and both wrong directions. Command binding, held movement and charge checks, the 0.2 m geometry bound and exact climbing ceiling remain in force."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The round-4 pad and turn rows, the FormationTake exception and the narrowed fixture-coverage statement are corrected. The new register still omits independent cancel checks skipped by the original failure and downstream take checks skipped by stationary-member failures."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "ClimbChecks installs the move observer before the trials. StillSampler starts before each aimed click, spans DestinationCommit and the subsequent observation period, and checks the flyer's orders and maximum drift. The lower clock threshold is now 5.999 seconds, excluding the prior 5.96-second counterexample. The register reports 28-29 sampled frames and clearances at 6.033 and 6.030 seconds. Controller input remains explicitly unavailable, with offline controller and confirmation coverage and no claim of a native controller pass."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The consumed-price check, corrected positive fixture, numeric turn-reading negatives and cancel launch-count correction are verified. Actual expenditure across the whole trial remains unmeasured, and the new cancel accounting is optional when its record is missing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "The main diagnostic cells retain dispatch rows and reject repeated post-resume moves. The intervention controls now enforce exact counts for the affected member as well. They still discard the original group dispatch's caller, selection and target, and the new dispatch reconciliation starts after the paused queue. The separate failure introduced in the original s15 caller is recorded as R6-F1."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r06-851cd1",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the previous product DLL and improves climb-refusal sampling, the qualifying clock boundary, controller quote validation, resumed formation dispatch counts and signed native-walk handoff verification. The verified offline gate passes. The reported native block remains a focused, partially failing block. The repair introduces a deterministic failure in the original formation harness and leaves three prior evidence obligations incomplete.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on movement feel, physical controller delivery, visual presentation and acceptance of the candidate practice session.",
      "Merge and release decisions after the required corrections and applicable qualification."
    ],
    "scope_reviewed": "Reviewed the five pending obligations and the repair's adjacent callers. These included ClimbChecks, DestinationCommit, MoveOrderCounter, StillSampler, panel and gamepad confirmation, MovingStick, FlightPadDestinations, FlightHandoff, TurnBudget, VerticalOrders, glide settlement, both ElevationScenario formation callers, FormationProbe, FlightFormation, FlightAim interruption and issuance paths, FormationTake, RedirectScenario, FlightDestinations, the PowerShell verdicts and their regression fixtures. Compared the original and corrected verifier revisions with the recent and historical evidence registers.",
    "unresolved_questions": [
      "Native controller climb confirmation, the paid controller pause setup, the original cutscene-interrupted formation comparison, the intermittent off-side miss, the shared FormationTake failure and the Flight-disabled walker comparison remain limited to their recorded dispositions.",
      "The climb helper also reads a global move count during the click. An unrelated actor moving during that interval could cause a false refusal-test failure despite a clean per-flyer sample.",
      "Several older controller identity-negative fixtures still contain the now-invalid 4.000 exploration price. Their rejection alone no longer isolates the intended identity predicate.",
      "Carry forward moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
