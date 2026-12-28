<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r04-review part=1/1 sha256=c6168e3696da06e0cd1d8b7433a8699749b2fd7b83bd963e2044631152792ab2 -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `e075b8f6db`

**Decision:** `changes_required` — The candidate passes the required offline gate and repairs several previously identified measurements. Five existing obligations remain incomplete. The revised checks can still credit an ignored climb click, a mismatched controller target, duplicate formation orders and retirement of an unidentified walk. The evidence register also conflates an original verifier failure with a later replay.

Continuation for Claude
Complete the five existing findings below. Bind the climb refusal to the attempted input and enforce the qualifying round boundary. Reconcile the controller's consumed target and final charge, trace formation orders from issuance through intervention, and identify the actual outbound command retired at handoff. Correct the run-linked historical register using the original verifier revisions and distinguish subsequent replays. Add rejecting offline controls for the demonstrated false positives and retain the positive controls and existing movement bounds. Use retained records where possible. Preserve failed and blocked attempts, the two-attempt rule, isolated-lab protections, existing geometry and charge limits, and the distinction between observed behavior and unavailable native cases. No repeat of the full qualification matrix is requested.

#### Findings

**R1-F5** · P1 · evidence_gap · blocks readiness — Cross-mode climb checks still admit a stale refusal and early clearance
- Location: `tools/RuntimeHarness/ClimbChecksScenario.cs:583`; acceptance: A1, A2, A3, A4
- Basis: `required_evidence` — mission,exit:1,evidence:source:tools/RuntimeHarness/ClimbChecksScenario.cs:546-575; origin: new_evidence (The new per-flyer readings address part of R1-F5 but expose a symmetric timing tolerance that still admits early clearance. The same finding's click and controller obligations remain incomplete.)
- Consequence: An ignored click or short native fallback can be credited as a refused aimed climb. A premature retry can satisfy the clock verdict, and an unloaded controller layer leaves the original confirmation route unexercised.
- Evidence: ClimbChecksScenario.cs lines 274-305, 378-412, 461-469 and 546-585. AimScenario.cs lines 474-497 records refusal and move-order deltas. FlightAim.cs lines 2294-2306 retains the refusal in LastOrder. RoundClock.cs lines 30-40 requires a completed six-second round. ElevationScenario.cs lines 364-369 excludes this scenario from pre-transition gamepad setup, and GamepadFlightInput.cs lines 81-90 and 137-145 requires loaded input layers.
- Trigger: After the turn-based aimed refusal, switch to real time with A selected and the matching preview active. Ignore the new click or allow a short native fallback. The prior LastOrder still matches, committed remains zero and no unfinished new move need remain at the later sample.
- Expected: Each aimed attempt must produce its own refusal for the intended flyer with no fallback order, movement or charge. Clearance must occur after the qualifying round, allowing only timestamp precision for an apparent early reading. The original controller trial must establish input eligibility.
- Actual: The revised scenario establishes single selection, genuine pause, A's lock at B's confirmation and reported clear times of 6.038 and 6.021 seconds. However, the aimed verdict still accepts a persistent LastOrder string without requiring the current click's refusal delta. The preceding turn-based trial produces the same accepted refusal prefix. The later move sample misses a fallback that has already finished. The clock predicate also accepts clearance up to 0.3 seconds early. The controller cell still switches mode after area load without establishing GamepadAvailable or the selected candidate.
- Why it blocks / does not: A2 explicitly requires observation of the refusal and first legal retry on the correct clock. A3 requires checking the original controller confirmation path. The current assertions cannot reliably distinguish these outcomes.
- Requested correction: Require a fresh refusal attributable to the click in each direction and observe any native move dispatch for A across the attempt. Enforce the lower clock boundary separately from delayed observation tolerance. Establish the selected flyer and loaded controller layer before exercising the original handler. Preserve exhausted native attempts and cover unavailable cases offline.
- Requested evidence: Reject a stale matching refusal with zero new refusals, a fallback move that finishes before the final sample, and a clear at 5.75 seconds. Retain the reported pause, B-confirmation and same-flight retry controls. Supply eligible controller-path observations where available and keep unavailable native behavior explicitly unobserved.

**R1-F6** · P1 · required_gap · blocks readiness — The moving-pad verifier accepts a different confirmed height and omits final exploration accounting
- Location: `scripts/runtime/FlightLab.Common.ps1:4303`; acceptance: B
- Basis: `requirement` — mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4296-4306; origin: new_evidence (The new consuming-poll record and its passing control demonstrate that R1-F6's stable-target obligation remains unenforced. Final exploration accounting was already requested under this finding.)
- Consequence: A confirmation associated with a different height can pass as the displayed order. Correct arrival alone cannot demonstrate stable approval or exclude an unintended exploration debit.
- Evidence: FlightLab.Common.ps1 lines 4298-4314 reads only fields 0-5 and 9 of padConfirm. Test-RuntimeLab.ps1 lines 3272-3292 uses the same 2.470 m confirmation for all three passing trials. FlightPadDestinations.cs lines 219-252 records the target and quote. MovingPadScenario.cs lines 147-214 and 226-264 records the exploration results without final charge accounting. FlightHandoff.cs lines 173-183 logs movement gaps rather than tick positions.
- Trigger: Run the existing passing synthetic s15-pad-open record. Its column uses the reverse trial's consumed height while its displayed and final heights assert the one-metre climb. The verifier accepts all three rows.
- Expected: The approved intent at Flight's consuming poll must agree with the displayed target and the executed replacement, including the vertical edit. Exploration must establish the actual charge outcome, including zero charge where applicable.
- Actual: Flight now records the poll that consumes Confirm and the verifier checks its frame, flyer, selection, command, owner, running status and approval. It ignores the recorded target and price. The passing synthetic column trial records a consumed target of 2.470 m while requiring a 3.47 m preview and endpoint. The exploration rows still lack final charge reconciliation and a movement-tick position trace. The recorded movement is sampled before confirmation, and WalkTickLog reports gaps and allowances.
- Why it blocks / does not: B expressly requires a stable target, the actual press, movement tick positions, the new endpoint and final charge. The passing fixture contradicts the required target relationship.
- Requested correction: Capture and compare the actual approved press intent with the displayed and executed target while preserving legitimate held-cue approval. Retain the relevant tick positions and endpoints and reconcile the exploration charge or absence of a debit through completion, Stop and cancel. Correct the inconsistent positive fixture.
- Requested evidence: Reject the existing 2.470 m confirmation for a 3.47 m column, an unexpected exploration debit and duplicate execution. Preserve the 0.17-second first-green positive, controlled timing window, signed column checks, held-decision controls and delayed-Stop reconciliation.

**R1-F8** · P1 · required_gap · blocks readiness — Formation interventions still lack per-member issuance and complete marker accounting
- Location: `tools/RuntimeHarness/FormationScenario.cs:426`; acceptance: C
- Basis: `requirement` — mission,exit:1,evidence:source:tools/RuntimeHarness/FormationScenario.cs:395-430; origin: new_evidence (The revised intervention check improves selection continuity but still samples after issuance. This leaves R1-F8's per-member order accounting and cleanup obligations unresolved.)
- Consequence: A duplicate or substituted group command can reach the right slot and pass. An unaffected member can be reissued without detection, and a stale individual replacement clover can remain visible despite the reported cleanup.
- Evidence: FormationScenario.cs lines 256-304, 331-378 and 404-429. FormationProbe.cs lines 27-43 and 78-88 observes interrupts. FlightAim.cs lines 331-345 logs command type and caller without an issued move identity or slot. FlightFormation.cs lines 146, 198, 254 and 275 distinguishes walker dispatch and flyer commits. FlightAim.cs lines 4118-4124 and 4264-4278 hides the lines when displaying the individual clover. FlightApi.cs line 513 exposes OrderCloverLive separately.
- Trigger: Issue the group order, then reissue an unaffected flyer's move to its same slot before the travel sample. The affected move can remain unchanged across selection, all endpoints can be correct and the aggregate group count still passes its minimum of one.
- Expected: Bind each member's slot to its effective issued order, follow that identity through selection and intervention, and reconcile all effective orders and cancellations. Verify both formation and individual marker cleanup.
- Actual: AtIntervention now compares the affected member's unfinished command before and after selection, checks the slot, counts interruptions and verifies party state. The initial identity is sampled only after at least 0.5 m of travel. Both one-member verdicts still accept any positive group commit count. The probe captures interrupts and cutscene locks without capturing each member's issued move. The marker checks read line-renderer point counts and formation markers while omitting the separate individual order clover.
- Why it blocks / does not: C requires per-member command identity, issue frame, caller, selection, cancellation and destination, with no extra orders or leftover markers. Endpoint accuracy and a positive aggregate count cannot establish those requirements.
- Requested correction: Record effective group dispatches for both flyers and the native walker at issuance, preserving identity, frame, caller, selection and destination. Reconcile the expected per-member orders and cancellations through Stop or replacement, accounting for legitimate staged movement. Check the individual clover as well as line and formation markers.
- Requested evidence: Reject an extra order for an unaffected member, an omitted order, a substituted same-target command before the travel sample and a stale individual clover. Retain the source, height, material replacement, 0.5 m slot and shared selection checks. Preserve cutscene and FormationTake failures separately.

**R1-F11** · P1 · evidence_gap · blocks readiness — The handoff verifier credits an unidentified retirement of the outbound walk
- Location: `scripts/runtime/FlightLab.Common.ps1:4075`; acceptance: D2
- Basis: `required_evidence` — mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4040-4084,evidence:source:scripts/runtime/FlightLab.Common.ps1:4556-4562; origin: new_evidence (The revised retirement predicate closes the missing-event case but does not close the foreign-retirement case explicitly requested in R1-F11.)
- Consequence: A different native walk can be retired, or the stop can fail, while the evidence still credits cancellation of the original outbound. This leaves the old-to-new handoff unproved despite a reconciled charge and correct subsequent command.
- Evidence: FlightLab.Common.ps1 lines 4065-4082 and 4555-4564. FlightDestinations.cs lines 508-523 clears the tracked walk and emits the retirement label before the nullable, exception-guarded Stop call. Test-RuntimeLab.ps1 lines 3528-3534 uses outbound #11, an anonymous retirement and committed move #55. The in-time verifier only requires the supplied outbound ID to be nonempty.
- Trigger: Change only the passing in-time fixture's outboundCommand from UnitMoveTo#11 to UnitMoveTo#99. The held events remain #11, retirement remains anonymous and the first moving tick remains the committed #55. No in-time comparison detects the inconsistent outbound identity.
- Expected: The last outbound tick, held observations and actual retirement must identify the same outbound command. The in-time path must establish its retirement before the replacement moves, and expiry must resume the original command.
- Actual: The hold now compares movement and balance with the preceding tick and requires the explicit expiry event. For an in-time decision, any same-unit event beginning with 'retire native=1' establishes retirement. The verifier never compares the baseline, held or retired command with outboundCommand. RetireCourse emits that anonymous event before attempting the agent stop and does not record its outcome. The first subsequent moving command is checked only against the new commit.
- Why it blocks / does not: D2 requires the old command's last tick and cancellation, followed by the first new tick. An anonymous retirement attempt cannot establish the cancellation of that specific walk.
- Requested correction: Carry the outbound identity through the review and retirement events, verify it against the recorded original command and establish the actual stop or cancellation outcome. Retain the corrected entry baseline, explicit expiry and resumed-command checks without changing the protected keepingWalk behavior.
- Requested evidence: Reject a fixture whose in-time outboundCommand is #99 while the baseline and held ticks are #11, a foreign retirement and an unsuccessful retirement. Preserve legitimate pre-review progress, entry motion and debit negatives, explicit expiry, the independent 0.2 m geometry bound and settlement reconciliation.

**R1-F12** · P2 · evidence_gap · blocks readiness — The evidence register still conflates original verifier failures with later replays
- Location: `docs/evidence/s18/README.md:111`; acceptance: D3
- Basis: `regression` — file:docs/evidence/s18/README.md; origin: repair_regression (The repaired register adds a new r3a account that again merges original verdicts with corrected replay results. This continues R1-F12's historical accounting obligation alongside the remaining contradictory reverse-row description.)
- Consequence: Readers cannot determine which predicates actually ran during the recorded native attempts, which were skipped and which results arose from a corrected replay.
- Evidence: docs/evidence/s18/README.md lines 111 and 337. At a9b82611, FlightLab.Common.ps1 lines 4086-4093 calls Read-FlightNumber before the reported movement predicates, lines 4143-4144 defines it inside Get-DirectMovementProblems and lines 7657-7658 invokes the shared verifier directly for s18. The a9b82611-to-576de1cf script diff adds the missing local function.
- Trigger: Follow the documented s18-formation-open invocation at a9b82611 for the two r3a records. Once the initial boolean prerequisites pass, the first numeric read requires an out-of-scope helper before either reported movement predicate can be evaluated.
- Expected: Each retained run must distinguish its original harness result, first verifier failure and unevaluated checks from any later replay under a corrected verifier.
- Actual: The register now counts 24 round-2 runs and documents the downstream turn clauses previously omitted. Its retained reverse row still says 'Not evaluable (no trials)' alongside the corrected description of one retained trial. The new r3a formation row attributes the failures to movement predicates without distinguishing the original verifier failure from a later replay. At a9b82611, Assert-FormationTake depended on Read-FlightNumber defined locally inside Get-DirectMovementProblems. The s18 path invoked Assert-FormationTake directly from Get-RunVerdict. The missing local reader was added in 576de1cf.
- Why it blocks / does not: D3 requires preservation of the original first failing clause and independent skipped checks separately from corrected replays. The historical verifier revision could not reach the movement predicates through the documented s18 invocation.
- Requested correction: Reconcile 013443Z and 013845Z against their original verdict receipts and verifier revision. Document the original failure and skipped checks, then label the later movement-predicate readings with the replay revision. Correct the retained reverse row to distinguish one available trial from an incomplete three-trial set.
- Requested evidence: Provide a sanitized run-linked account that explains the original r3a verifier outcome and the subsequent replay, preserving both movement failures, the original blocked dispositions and the corrected run counts. No new native launch is needed for this accounting.

#### Prior finding assessments

- **R1-F11** — `fix_rejected` — The preceding tick baseline, explicit expiry and missing-retirement negatives are verified improvements. Retirement remains anonymous and the in-time verdict does not bind it to the recorded outbound command or establish its outcome.
- **R1-F12** — `fix_rejected` — Verified the corrected round-2 tally and expanded skipped-check lists for the turn failures. The reverse row remains internally inconsistent, and the newly recorded r3a formation failures need original-verdict and replay separation.
- **R1-F5** — `fix_rejected` — Credit the reported active real-time aim, single selection, zero failure movement and debit, per-flyer clock, genuine pause and B's confirmation during A's lock. The verdict still accepts a stale refusal and early clearance. The original controller trial still lacks an established loaded layer.
- **R1-F6** — `fix_rejected` — Verified the product-side Confirm observation, owner and running-leg checks, held-decision assertion and delayed-Stop reconciliation. The passing column fixture contains a contradictory consumed height, and final exploration accounting is still absent.
- **R1-F8** — `fix_rejected` — Verified the post-selection command comparison, interruption check, party source and height checks, new destinations-on Stop observations and shared verifier invocation. Issuance is still inferred from a later sample, group counts remain permissive and individual clover cleanup is unchecked.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, developer report, tool-transcript guide, prior findings ledger, changed-file inventory and controller gate artifacts.; Round-3-to-round-4 repair across all ten changed files, with relevant feature and historical revisions inspected for the five pending obligations.; Sanitized native run register for both stacks, including the r3a and r3b attempts, historical replay table, retained blockers and owner package receipts.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for e075b8f6db4026b4fcc45245c6f771fda69ceaa2, run 961102259a034345be61fffdb4540c84. The clean candidate completed with exit code 0 and an unchanged worktree.; Verified the gate log SHA-256 against its receipt. The log reports 885/885 behavior tests, 7/7 build-input checks and 114/114 runtime-lab self-tests passing.; Confirmed the gate's product DLL SHA-256 was 08c7f041adf9c4d8e9f885b16c3619d0dd90259be98ab7f5ac83473f16e86ab1, matching the sanitized round-3 native and package register.; Checked Git HEAD, parent, ancestry, repair diff and whitespace. Product source is unchanged from e0325ac2 through the candidate. The final commit changes the evidence register over 576de1cf.
- **Source inspection only:** Traced climb confirmation, gamepad layer availability, refusal counters, per-flyer round tracking and native move observation.; Traced controller press snapshots, moving-owner identity, exploration walk diagnostics, held confirmation, Stop, cancel and the separate paid controller trials.; Traced group slot submission, native walker dispatch, interruption probes, marker and clover rendering, FormationTake invocation and its historical helper scope.; Traced handoff event production, held-event and frame verification, retirement, expiry, resumed command identity, independent geometry and settlement checks. Counterexamples identified by inspection were not executed in this sandbox.
- **Required gaps:** R1-F5 — fresh aimed refusal, qualifying clock boundary and eligible original controller confirmation coverage.; R1-F6 — consumed controller target, movement positions and final exploration charge.; R1-F8 — per-member group issuance, cancellation and complete marker reconciliation.; R1-F11 — identity and outcome of the retired native outbound command.; R1-F12 — historical verifier failure versus replay accounting.
- **Limitations:** The read-only review did not run builds, launch the game, access the network or modify the workspace.; The foreground developer session transcript was withheld. The supplied controller artifacts establish the offline gate execution. Native results and restoration are documented in the sanitized register, without independently inspectable raw native receipts or captures in the supplied inputs.; The private ZIP, practice sheet, lab ledger, guard snapshots, physical controller delivery and live remote were unavailable for independent inspection. Matching recorded hashes and local Git references do not establish those external observations.

#### Summary

- **Delivered behavior:** The repair improves per-flyer lockout observations, controller consumption diagnostics, formation intervention checks, handoff entry accounting and historical reporting. The required offline gate passes. The sanitized targeted runs report materially improved climb, moving-controller, formation and turn-based observations on both stacks, subject to the outstanding verification gaps.
- **Scope reviewed:** Reviewed all five pending findings against the repair and candidate evidence. Adjacent paths included direct and aimed climb confirmation, controller layer initialization, movement dispatch, per-flyer round completion, controller approval and route ownership, exploration and paid movement accounting, native walker and flyer formation dispatch, interruption and marker cleanup, shared selection checks, native-walk retirement and expiry, geometric and settlement checks, and historical verifier invocation order.
- **Pending later-phase work:** none
- **Unresolved questions:** The original controller climb confirmation remains unobserved in an eligible native setup. The paused paid controller trial, original cutscene-interrupted formation cases and shared FormationTake failures remain separately documented.; The retained movement records require reconciliation against their original and replay verifier versions. The other named carry-forwards remain subject to the mission's bounded-work and qualification rules.
- **Remaining owner review:** Hands-on movement feel, visual feedback and physical controller delivery.; Owner acceptance of the private candidate and practice exercise, followed by any merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2ba70-6a82-77f1-bb84-0db6d6eb1a35`, duration 617.8s, response sha256 `d9354d248bdd5db5686efe2b89af2df091b9d3badd37bf512d6fa2b50aca3878`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r04-2920a9`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e075b8f6db4026b4fcc45245c6f771fda69ceaa2",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate passes the required offline gate and repairs several previously identified measurements. Five existing obligations remain incomplete. The revised checks can still credit an ignored climb click, a mismatched controller target, duplicate formation orders and retirement of an unidentified walk. The evidence register also conflates an original verifier failure with a later replay.\n\nContinuation for Claude\nComplete the five existing findings below. Bind the climb refusal to the attempted input and enforce the qualifying round boundary. Reconcile the controller's consumed target and final charge, trace formation orders from issuance through intervention, and identify the actual outbound command retired at handoff. Correct the run-linked historical register using the original verifier revisions and distinguish subsequent replays. Add rejecting offline controls for the demonstrated false positives and retain the positive controls and existing movement bounds. Use retained records where possible. Preserve failed and blocked attempts, the two-attempt rule, isolated-lab protections, existing geometry and charge limits, and the distinction between observed behavior and unavailable native cases. No repeat of the full qualification matrix is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for e075b8f6db4026b4fcc45245c6f771fda69ceaa2, run 961102259a034345be61fffdb4540c84. The clean candidate completed with exit code 0 and an unchanged worktree.",
      "Verified the gate log SHA-256 against its receipt. The log reports 885/885 behavior tests, 7/7 build-input checks and 114/114 runtime-lab self-tests passing.",
      "Confirmed the gate's product DLL SHA-256 was 08c7f041adf9c4d8e9f885b16c3619d0dd90259be98ab7f5ac83473f16e86ab1, matching the sanitized round-3 native and package register.",
      "Checked Git HEAD, parent, ancestry, repair diff and whitespace. Product source is unchanged from e0325ac2 through the candidate. The final commit changes the evidence register over 576de1cf."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, developer report, tool-transcript guide, prior findings ledger, changed-file inventory and controller gate artifacts.",
      "Round-3-to-round-4 repair across all ten changed files, with relevant feature and historical revisions inspected for the five pending obligations.",
      "Sanitized native run register for both stacks, including the r3a and r3b attempts, historical replay table, retained blockers and owner package receipts."
    ],
    "limitations": [
      "The read-only review did not run builds, launch the game, access the network or modify the workspace.",
      "The foreground developer session transcript was withheld. The supplied controller artifacts establish the offline gate execution. Native results and restoration are documented in the sanitized register, without independently inspectable raw native receipts or captures in the supplied inputs.",
      "The private ZIP, practice sheet, lab ledger, guard snapshots, physical controller delivery and live remote were unavailable for independent inspection. Matching recorded hashes and local Git references do not establish those external observations."
    ],
    "required_gaps": [
      "R1-F5 \u2014 fresh aimed refusal, qualifying clock boundary and eligible original controller confirmation coverage.",
      "R1-F6 \u2014 consumed controller target, movement positions and final exploration charge.",
      "R1-F8 \u2014 per-member group issuance, cancellation and complete marker reconciliation.",
      "R1-F11 \u2014 identity and outcome of the retired native outbound command.",
      "R1-F12 \u2014 historical verifier failure versus replay accounting."
    ],
    "source_inspection_only": [
      "Traced climb confirmation, gamepad layer availability, refusal counters, per-flyer round tracking and native move observation.",
      "Traced controller press snapshots, moving-owner identity, exploration walk diagnostics, held confirmation, Stop, cancel and the separate paid controller trials.",
      "Traced group slot submission, native walker dispatch, interruption probes, marker and clover rendering, FormationTake invocation and its historical helper scope.",
      "Traced handoff event production, held-event and frame verification, retirement, expiry, resumed command identity, independent geometry and settlement checks. Counterexamples identified by inspection were not executed in this sandbox."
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
      "actual": "The revised scenario establishes single selection, genuine pause, A's lock at B's confirmation and reported clear times of 6.038 and 6.021 seconds. However, the aimed verdict still accepts a persistent LastOrder string without requiring the current click's refusal delta. The preceding turn-based trial produces the same accepted refusal prefix. The later move sample misses a fallback that has already finished. The clock predicate also accepts clearance up to 0.3 seconds early. The controller cell still switches mode after area load without establishing GamepadAvailable or the selected candidate.",
      "basis": {
        "consequence": "An ignored click or short native fallback can be credited as a refused aimed climb. A premature retry can satisfy the clock verdict, and an unloaded controller layer leaves the original confirmation route unexercised.",
        "evidence": "ClimbChecksScenario.cs lines 274-305, 378-412, 461-469 and 546-585. AimScenario.cs lines 474-497 records refusal and move-order deltas. FlightAim.cs lines 2294-2306 retains the refusal in LastOrder. RoundClock.cs lines 30-40 requires a completed six-second round. ElevationScenario.cs lines 364-369 excludes this scenario from pre-transition gamepad setup, and GamepadFlightInput.cs lines 81-90 and 137-145 requires loaded input layers.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new per-flyer readings address part of R1-F5 but expose a symmetric timing tolerance that still admits early clearance. The same finding's click and controller obligations remain incomplete.",
        "reference": "mission,exit:1,evidence:source:tools/RuntimeHarness/ClimbChecksScenario.cs:546-575",
        "related_to": []
      },
      "blocking_rationale": "A2 explicitly requires observation of the refusal and first legal retry on the correct clock. A3 requires checking the original controller confirmation path. The current assertions cannot reliably distinguish these outcomes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each aimed attempt must produce its own refusal for the intended flyer with no fallback order, movement or charge. Clearance must occur after the qualifying round, allowing only timestamp precision for an apparent early reading. The original controller trial must establish input eligibility.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/ClimbChecksScenario.cs",
        "line": 583
      },
      "priority": "P1",
      "requested_correction": "Require a fresh refusal attributable to the click in each direction and observe any native move dispatch for A across the attempt. Enforce the lower clock boundary separately from delayed observation tolerance. Establish the selected flyer and loaded controller layer before exercising the original handler. Preserve exhausted native attempts and cover unavailable cases offline.",
      "requested_evidence": "Reject a stale matching refusal with zero new refusals, a fallback move that finishes before the final sample, and a clear at 5.75 seconds. Retain the reported pause, B-confirmation and same-flight retry controls. Supply eligible controller-path observations where available and keep unavailable native behavior explicitly unobserved.",
      "title": "Cross-mode climb checks still admit a stale refusal and early clearance",
      "trigger": "After the turn-based aimed refusal, switch to real time with A selected and the matching preview active. Ignore the new click or allow a short native fallback. The prior LastOrder still matches, committed remains zero and no unfinished new move need remain at the later sample."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "Flight now records the poll that consumes Confirm and the verifier checks its frame, flyer, selection, command, owner, running status and approval. It ignores the recorded target and price. The passing synthetic column trial records a consumed target of 2.470 m while requiring a 3.47 m preview and endpoint. The exploration rows still lack final charge reconciliation and a movement-tick position trace. The recorded movement is sampled before confirmation, and WalkTickLog reports gaps and allowances.",
      "basis": {
        "consequence": "A confirmation associated with a different height can pass as the displayed order. Correct arrival alone cannot demonstrate stable approval or exclude an unintended exploration debit.",
        "evidence": "FlightLab.Common.ps1 lines 4298-4314 reads only fields 0-5 and 9 of padConfirm. Test-RuntimeLab.ps1 lines 3272-3292 uses the same 2.470 m confirmation for all three passing trials. FlightPadDestinations.cs lines 219-252 records the target and quote. MovingPadScenario.cs lines 147-214 and 226-264 records the exploration results without final charge accounting. FlightHandoff.cs lines 173-183 logs movement gaps rather than tick positions.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new consuming-poll record and its passing control demonstrate that R1-F6's stable-target obligation remains unenforced. Final exploration accounting was already requested under this finding.",
        "reference": "mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4296-4306",
        "related_to": []
      },
      "blocking_rationale": "B expressly requires a stable target, the actual press, movement tick positions, the new endpoint and final charge. The passing fixture contradicts the required target relationship.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The approved intent at Flight's consuming poll must agree with the displayed target and the executed replacement, including the vertical edit. Exploration must establish the actual charge outcome, including zero charge where applicable.",
      "id": "R1-F6",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4303
      },
      "priority": "P1",
      "requested_correction": "Capture and compare the actual approved press intent with the displayed and executed target while preserving legitimate held-cue approval. Retain the relevant tick positions and endpoints and reconcile the exploration charge or absence of a debit through completion, Stop and cancel. Correct the inconsistent positive fixture.",
      "requested_evidence": "Reject the existing 2.470 m confirmation for a 3.47 m column, an unexpected exploration debit and duplicate execution. Preserve the 0.17-second first-green positive, controlled timing window, signed column checks, held-decision controls and delayed-Stop reconciliation.",
      "title": "The moving-pad verifier accepts a different confirmed height and omits final exploration accounting",
      "trigger": "Run the existing passing synthetic s15-pad-open record. Its column uses the reverse trial's consumed height while its displayed and final heights assert the one-metre climb. The verifier accepts all three rows."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "AtIntervention now compares the affected member's unfinished command before and after selection, checks the slot, counts interruptions and verifies party state. The initial identity is sampled only after at least 0.5 m of travel. Both one-member verdicts still accept any positive group commit count. The probe captures interrupts and cutscene locks without capturing each member's issued move. The marker checks read line-renderer point counts and formation markers while omitting the separate individual order clover.",
      "basis": {
        "consequence": "A duplicate or substituted group command can reach the right slot and pass. An unaffected member can be reissued without detection, and a stale individual replacement clover can remain visible despite the reported cleanup.",
        "evidence": "FormationScenario.cs lines 256-304, 331-378 and 404-429. FormationProbe.cs lines 27-43 and 78-88 observes interrupts. FlightAim.cs lines 331-345 logs command type and caller without an issued move identity or slot. FlightFormation.cs lines 146, 198, 254 and 275 distinguishes walker dispatch and flyer commits. FlightAim.cs lines 4118-4124 and 4264-4278 hides the lines when displaying the individual clover. FlightApi.cs line 513 exposes OrderCloverLive separately.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The revised intervention check improves selection continuity but still samples after issuance. This leaves R1-F8's per-member order accounting and cleanup obligations unresolved.",
        "reference": "mission,exit:1,evidence:source:tools/RuntimeHarness/FormationScenario.cs:395-430",
        "related_to": []
      },
      "blocking_rationale": "C requires per-member command identity, issue frame, caller, selection, cancellation and destination, with no extra orders or leftover markers. Endpoint accuracy and a positive aggregate count cannot establish those requirements.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Bind each member's slot to its effective issued order, follow that identity through selection and intervention, and reconcile all effective orders and cancellations. Verify both formation and individual marker cleanup.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 426
      },
      "priority": "P1",
      "requested_correction": "Record effective group dispatches for both flyers and the native walker at issuance, preserving identity, frame, caller, selection and destination. Reconcile the expected per-member orders and cancellations through Stop or replacement, accounting for legitimate staged movement. Check the individual clover as well as line and formation markers.",
      "requested_evidence": "Reject an extra order for an unaffected member, an omitted order, a substituted same-target command before the travel sample and a stale individual clover. Retain the source, height, material replacement, 0.5 m slot and shared selection checks. Preserve cutscene and FormationTake failures separately.",
      "title": "Formation interventions still lack per-member issuance and complete marker accounting",
      "trigger": "Issue the group order, then reissue an unaffected flyer's move to its same slot before the travel sample. The affected move can remain unchanged across selection, all endpoints can be correct and the aggregate group count still passes its minimum of one."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "The hold now compares movement and balance with the preceding tick and requires the explicit expiry event. For an in-time decision, any same-unit event beginning with 'retire native=1' establishes retirement. The verifier never compares the baseline, held or retired command with outboundCommand. RetireCourse emits that anonymous event before attempting the agent stop and does not record its outcome. The first subsequent moving command is checked only against the new commit.",
      "basis": {
        "consequence": "A different native walk can be retired, or the stop can fail, while the evidence still credits cancellation of the original outbound. This leaves the old-to-new handoff unproved despite a reconciled charge and correct subsequent command.",
        "evidence": "FlightLab.Common.ps1 lines 4065-4082 and 4555-4564. FlightDestinations.cs lines 508-523 clears the tracked walk and emits the retirement label before the nullable, exception-guarded Stop call. Test-RuntimeLab.ps1 lines 3528-3534 uses outbound #11, an anonymous retirement and committed move #55. The in-time verifier only requires the supplied outbound ID to be nonempty.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The revised retirement predicate closes the missing-event case but does not close the foreign-retirement case explicitly requested in R1-F11.",
        "reference": "mission,exit:1,evidence:source:scripts/runtime/FlightLab.Common.ps1:4040-4084,evidence:source:scripts/runtime/FlightLab.Common.ps1:4556-4562",
        "related_to": []
      },
      "blocking_rationale": "D2 requires the old command's last tick and cancellation, followed by the first new tick. An anonymous retirement attempt cannot establish the cancellation of that specific walk.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The last outbound tick, held observations and actual retirement must identify the same outbound command. The in-time path must establish its retirement before the replacement moves, and expiry must resume the original command.",
      "id": "R1-F11",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4075
      },
      "priority": "P1",
      "requested_correction": "Carry the outbound identity through the review and retirement events, verify it against the recorded original command and establish the actual stop or cancellation outcome. Retain the corrected entry baseline, explicit expiry and resumed-command checks without changing the protected keepingWalk behavior.",
      "requested_evidence": "Reject a fixture whose in-time outboundCommand is #99 while the baseline and held ticks are #11, a foreign retirement and an unsuccessful retirement. Preserve legitimate pre-review progress, entry motion and debit negatives, explicit expiry, the independent 0.2 m geometry bound and settlement reconciliation.",
      "title": "The handoff verifier credits an unidentified retirement of the outbound walk",
      "trigger": "Change only the passing in-time fixture's outboundCommand from UnitMoveTo#11 to UnitMoveTo#99. The held events remain #11, retirement remains anonymous and the first moving tick remains the committed #55. No in-time comparison detects the inconsistent outbound identity."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The register now counts 24 round-2 runs and documents the downstream turn clauses previously omitted. Its retained reverse row still says 'Not evaluable (no trials)' alongside the corrected description of one retained trial. The new r3a formation row attributes the failures to movement predicates without distinguishing the original verifier failure from a later replay. At a9b82611, Assert-FormationTake depended on Read-FlightNumber defined locally inside Get-DirectMovementProblems. The s18 path invoked Assert-FormationTake directly from Get-RunVerdict. The missing local reader was added in 576de1cf.",
      "basis": {
        "consequence": "Readers cannot determine which predicates actually ran during the recorded native attempts, which were skipped and which results arose from a corrected replay.",
        "evidence": "docs/evidence/s18/README.md lines 111 and 337. At a9b82611, FlightLab.Common.ps1 lines 4086-4093 calls Read-FlightNumber before the reported movement predicates, lines 4143-4144 defines it inside Get-DirectMovementProblems and lines 7657-7658 invokes the shared verifier directly for s18. The a9b82611-to-576de1cf script diff adds the missing local function.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repaired register adds a new r3a account that again merges original verdicts with corrected replay results. This continues R1-F12's historical accounting obligation alongside the remaining contradictory reverse-row description.",
        "reference": "file:docs/evidence/s18/README.md",
        "related_to": []
      },
      "blocking_rationale": "D3 requires preservation of the original first failing clause and independent skipped checks separately from corrected replays. The historical verifier revision could not reach the movement predicates through the documented s18 invocation.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each retained run must distinguish its original harness result, first verifier failure and unevaluated checks from any later replay under a corrected verifier.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 111
      },
      "priority": "P2",
      "requested_correction": "Reconcile 013443Z and 013845Z against their original verdict receipts and verifier revision. Document the original failure and skipped checks, then label the later movement-predicate readings with the replay revision. Correct the retained reverse row to distinguish one available trial from an incomplete three-trial set.",
      "requested_evidence": "Provide a sanitized run-linked account that explains the original r3a verifier outcome and the subsequent replay, preserving both movement failures, the original blocked dispositions and the corrected run counts. No new native launch is needed for this accounting.",
      "title": "The evidence register still conflates original verifier failures with later replays",
      "trigger": "Follow the documented s18-formation-open invocation at a9b82611 for the two r3a records. Once the initial boolean prerequisites pass, the first numeric read requires an out-of-scope helper before either reported movement predicate can be evaluated."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "The preceding tick baseline, explicit expiry and missing-retirement negatives are verified improvements. Retirement remains anonymous and the in-time verdict does not bind it to the recorded outbound command or establish its outcome."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "Verified the corrected round-2 tally and expanded skipped-check lists for the turn failures. The reverse row remains internally inconsistent, and the newly recorded r3a formation failures need original-verdict and replay separation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "Credit the reported active real-time aim, single selection, zero failure movement and debit, per-flyer clock, genuine pause and B's confirmation during A's lock. The verdict still accepts a stale refusal and early clearance. The original controller trial still lacks an established loaded layer."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "Verified the product-side Confirm observation, owner and running-leg checks, held-decision assertion and delayed-Stop reconciliation. The passing column fixture contains a contradictory consumed height, and final exploration accounting is still absent."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "Verified the post-selection command comparison, interruption check, party source and height checks, new destinations-on Stop observations and shared verifier invocation. Issuance is still inferred from a later sample, group counts remain permissive and individual clover cleanup is unchecked."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r04-2920a9",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair improves per-flyer lockout observations, controller consumption diagnostics, formation intervention checks, handoff entry accounting and historical reporting. The required offline gate passes. The sanitized targeted runs report materially improved climb, moving-controller, formation and turn-based observations on both stacks, subject to the outstanding verification gaps.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on movement feel, visual feedback and physical controller delivery.",
      "Owner acceptance of the private candidate and practice exercise, followed by any merge or release decision."
    ],
    "scope_reviewed": "Reviewed all five pending findings against the repair and candidate evidence. Adjacent paths included direct and aimed climb confirmation, controller layer initialization, movement dispatch, per-flyer round completion, controller approval and route ownership, exploration and paid movement accounting, native walker and flyer formation dispatch, interruption and marker cleanup, shared selection checks, native-walk retirement and expiry, geometric and settlement checks, and historical verifier invocation order.",
    "unresolved_questions": [
      "The original controller climb confirmation remains unobserved in an eligible native setup. The paused paid controller trial, original cutscene-interrupted formation cases and shared FormationTake failures remain separately documented.",
      "The retained movement records require reconciliation against their original and replay verifier versions. The other named carry-forwards remain subject to the mission's bounded-work and qualification rules."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
