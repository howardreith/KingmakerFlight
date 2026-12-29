<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r03-review part=1/1 sha256=47adc755e0a8103ec0adbb4acb36b97ec99a488c3605cddd2b7e5b4b19c92cc3 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `43e1a62d9a`

**Decision:** `changes_required` — Five prior findings are verified. Five remain open because the climb, moving-controller, formation and handoff checks can still credit incomplete observations, and the historical verifier accounting remains incomplete. The required automated gate passed on the submitted commit.

Continuation for Claude

Complete the remaining checks in R1-F5, R1-F6, R1-F8 and R1-F11. Establish which input actually reached Flight, which command was running at each intervention, when the lock or hold began and ended, and what movement and charge occurred throughout. Add rejecting examples for the identified false positives. Reconcile the retained-record and targeted-run register under R1-F12.

Preserve all existing failed and blocked dispositions. Use retained records and offline counterexamples first. Respect the two-attempt limit and use only materially different, eligible controlled setups for further native observations. Do not repeat the full qualification matrix per edit, loosen the movement bounds, suppress genuine interruptions or claim an unobserved case passed. Keep the draft, private evidence, lab protections and owner decisions within the existing mission.

#### Findings

**R1-F5** · P1 · evidence_gap · blocks readiness — Cross-mode climb checks still admit an ignored click and premature clearance
- Location: `tools/RuntimeHarness/ClimbChecksScenario.cs:443`; acceptance: A1, A2, A3, A4
- Basis: `required_evidence` — mission,exit:1; origin: earlier_omission (This continues R1-F5. The added readings improve the turn-based refusal and offer coverage, but the required real-time click, original controller path and qualifying round boundary remain unresolved at the final checkpoint.)
- Consequence: An ignored click, a controller setup with no loaded input layer, or a lock that clears prematurely during the second-flyer control can leave the required equivalence and retry behavior unproved.
- Evidence: ClimbChecksScenario.cs lines 274-305, 419-516. ElevationScenario.cs lines 364-369 excludes this scenario from pre-transition gamepad setup. GamepadFlightInput.cs lines 81-90 and 137-145 require loaded layers. PlaytestOrdersScenario.cs lines 252-273 documents party reselection after switching modes. FlightDestinations.cs lines 36-43 requires exactly one selected flyer. AimScenario.cs lines 474-497 records refusal and move-order deltas that the real-time verdict ignores. FlightPilot.cs lines 525-558 and RoundClock.cs lines 30-40 preserve the flyer's partial round. The evidence register lines 119-120 confirms both missing observations.
- Trigger: Switch from turn-based combat after A fails, attempt the real-time aim, request pause, and let A's lock clear during B's setup or climb. The current predicates can credit the timing and B control without showing the required overlap.
- Expected: Establish the actual input, failure, refusal and first legal retry in both directions. Observe the qualifying per-flyer clock, unchanged movement and charge on failure, a genuine pause, and B's eligibility while A remains locked.
- Actual: The turn-based aimed check now examines a refusal message, balance and height, and both flyers' displayed offers are checked. The real-time aimed verdict still accepts a refusal label and zero commits without proving that the click was refused or that no native fallback occurred. Neither stack reached that aim or the original controller confirmation. The controller trial changes ControllerMode after area load. The real-time trial does not re-establish the single-flyer selection after the mode switch. The clock verdict accepts any positive duration up to 6.5 seconds and samples the clearance after B's climb, without establishing A's carried round phase or whether A remained locked when B confirmed.
- Why it blocks / does not: The mission explicitly requires both refusal and first legal retry on the same flight and clock, pause preservation, the second flyer as a control and the original controller confirmation path.
- Requested correction: Verify the controller layer and selected flyer before attempting input. Bind each aim refusal to the current click and check the move and charge consequences. Capture A's round phase and clearance at the event itself, verify pause and B's confirmation against that interval, and retain failure accounting before switching. Preserve the bounded native blockers and exercise the corresponding offline controls.
- Requested evidence: Reject an inactive or ignored click, an unintended native move, a debit on failure, an early clear and B confirming only after clearance. Supply eligible observations of the original controller handler and real-time aimed refusal if available, with the actual clock boundary and same-flight retry. Keep unavailable native cases explicitly unobserved.

**R1-F6** · P1 · required_gap · blocks readiness — The moving-pad verdict still cannot prove the consuming press or actual Stop
- Location: `tools/RuntimeHarness/MovingPadScenario.cs:172`; acceptance: B
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F6. Strict timing and vector direction are repaired, but the original requirement to prove an actual moving confirmation, held-input behavior and the delayed-Stop outcome is still incomplete.)
- Consequence: A press sampled by a different consumer, an early release or an old course that continues after Stop can receive a passing moving-controller verdict.
- Evidence: VirtualPad.cs lines 46-69 and 148-181 patch all player reads and consume the callback once. FlightPadDestinations.cs lines 132-145 distinguishes held reads, the aim snapshot and Confirm down. MovingPadScenario.cs lines 102-113 and 162-205 samples the drawn owner and later records completion. FlightLab.Common.ps1 lines 4212-4252 never checks decidedHeld or the stopped position. The passing synthetic record at Test-RuntimeLab.ps1 lines 3278-3291 has no such observations.
- Trigger: A different game input consumer reads Confirm before Flight, or the delayed reply is discarded but the old order continues to its original destination. The current record can satisfy every moving-stick clause.
- Expected: Observe the input where Flight consumes it, with the actual selected flyer, current unfinished command, eligible issued leg and aim snapshot. Show one replacement, no replay, the intended final position and charge, and a stopped old order after a delayed reply.
- Actual: The timing window and signed column vectors are improved. VirtualPad.OnFirstRead is consumed by the first matching patched Rewired read anywhere, including a tap's held-button read. The frame comparison uses two values produced by that same callback. The observation uses the drawn owner and does not establish an unfinished, eligible leg at Flight's acceptance poll. The verifier ignores decidedHeld. The delayed-Stop case only requires one order, completion and a miss of at least 1 m from the proposed new destination. Continuing to the old endpoint also satisfies those conditions. No final exploration charge or stop-position reconciliation is recorded.
- Why it blocks / does not: The controller acceptance depends on distinguishing a legal moving press and a true Stop from a preview followed by an unrelated input read or continued travel.
- Requested correction: Bind the press observation to Flight's own Confirm decision and live owner. Record the tick positions and actual decision and completion while exercising held input. Enforce the held-decision result and reconcile the final movement and charge. For Stop, capture where the interruption occurred and prove the old course did not continue or restart. Preserve the cancel control and existing timing and vector bounds.
- Requested evidence: Keep the 0.17-second first-green positive and existing timing and direction negatives. Reject a foreign first reader, an ineligible or finished leg at the actual press, a released-before-decision record, travel to the old endpoint after Stop and duplicate execution. Report the scoped reversal, column, Stop and cancel results separately from the paused paid trial.

**R1-F8** · P1 · required_gap · blocks readiness — Formation controls do not bind the intervention to the live group command
- Location: `tools/RuntimeHarness/FormationScenario.cs:328`; acceptance: C
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F8. Progress, the replacement count, endpoint tolerance and one-member marker checks are improved. The remaining gap concerns the actual intervention and retained shared regressions explicitly required by C.)
- Consequence: A selection helper that stops the member can make a subsequent Stop a no-op or turn the replacement into a move from rest. Missing or extra group dispatches, source changes and leftover redirect markers can escape the reported controls.
- Evidence: FormationScenario.cs lines 176-215, 253-301, 319-388. The replacement waits two frames after Select without rechecking affectedCommand. FormationProbe.cs lines 27-43 and 78-88 observes interruption callers, while FlightAim.cs lines 331-345 lacks a complete per-member issue identity and destination history. FlightLab.Common.ps1 lines 4719-4805 and 7638-7640 limit the detailed selection verifier to s15. The register lines 126-127 retains the blocked destinations-on Stop and unrun harness correction.
- Trigger: The affected member moves 0.5 m, Select interrupts its group command, and Stop or the individual replacement follows. The stored pre-selection movement still qualifies and the final endpoint checks can pass.
- Expected: Bind each member's issued command, caller, frame, selection, intended slot and cancellation through the intervention. Verify the same running command survives selection, both flyers retain their legal heights and sources, the walker stays grounded, and no stale order or marker remains.
- Actual: UntilTravelling now requires progress and an unfinished move, but it samples before the member is selected. The saved command is never matched to the issued group slot or rechecked at Stop or replacement. The group order count can be one or more, and the one-member verdicts omit the original source and height checks for the whole party. The paused redirect verdict does not check formation markers or clovers. FormationTake now runs, but the full selection and motion verifier still applies only to s15-formation-open. Stop with destinations enabled remains unobserved after the cutscene and harness collision.
- Why it blocks / does not: The central formation requirement is that changing selection preserves the intended course until a genuine command replaces or stops it. The current control cannot distinguish those events reliably.
- Requested correction: Check the exact affected group command and destination immediately before and after selection and at the actual intervention. Reconcile per-member issue and cancellation counts, source and height continuity, and marker cleanup on the main and one-member paths. Apply the relevant shared selection checks to the diagnostic results and retain mixed-party passage coverage without bypassing legitimate game interrupts.
- Requested evidence: Reject a selection-induced cancellation before Stop or replacement, a move belonging to another target, an omitted or extra group order, a source or height loss and a stale paused-redirect marker. Preserve the existing 0.5 m and material-replacement checks. Report the matched controls and shared regressions within the native attempt limits.

**R1-F11** · P1 · evidence_gap · blocks readiness — The first held reading can conceal motion and debit at review entry
- Location: `scripts/runtime/FlightLab.Common.ps1:4057`; acceptance: D2
- Basis: `required_evidence` — mission,exit:1; origin: earlier_omission (This continues R1-F11. Ordered events and multiple held rows address later movement, but the missing start-of-hold comparison and decision identity leave the original handoff obligation partially unverified.)
- Consequence: A displacement or debit applied as the review begins can disappear into the baseline, and an unverified cancellation can be credited as the required expiry before resumption.
- Evidence: AimConfirmation.cs lines 187-193 and 464-468 start the review without a boundary reading. FlightLab.Common.ps1 lines 4048-4072 and 4456-4492 use the first held row as their baseline and accept ^(expired|cancelled). RedirectScenario.cs lines 315-333 starts the separate aggregate readings after the first response and two more frames. Test-RuntimeLab.ps1 lines 3522-3527 allows a commit without an old-command retirement event. FlightDestinations.cs line 517 records retirement before attempting the agent stop and without the old command identity.
- Trigger: The revised offer starts holding the outbound, movement or charge occurs before its first held tick, and all following observations remain constant until the decision. Both current comparisons begin after the change.
- Expected: Measure from the actual transition into review, allowing legitimate travel during the preceding search. Bind the final outbound tick, held interval, old-command retirement or expiry, and first subsequent movement to the correct identities and balances.
- Actual: Capture now begins before the first click, but Get-FlightHandoffHold establishes its origin, movement time and balance from the first event already marked held or review=1. The frame check likewise compares against the first held row. Neither reconciles that row with the actual review-start transition or the last outbound tick. The in-time positive fixture contains no retirement or cancellation event. The expired verdict also accepts a generic cancelled event as expiry.
- Why it blocks / does not: D2 requires zero movement and charge throughout the hold, an attributable cancellation and first new movement, and actual expiry before the original walk resumes.
- Requested correction: Capture the review-start position, movement time, balance and command at the transition and reconcile the first and every later held observation with it. Verify retirement of the actual outbound on acceptance and require the appropriate expiry event for late and untaken searches. Keep separate geometric and settlement checks.
- Requested evidence: Reject an initial 0.1 m movement and corresponding debit followed by constant held rows, a missing or foreign retirement, cancellation substituted for expiry, and movement before expiry. Preserve a positive with legitimate outbound progress during the first search. Show the in-time, late and untaken event ordering and independent charge components without changing the 0.2 m geometry ceiling.

**R1-F12** · P2 · evidence_gap · blocks readiness — Historical verifier and targeted-run accounting remains incomplete
- Location: `docs/evidence/s18/README.md:295`; acceptance: D3
- Basis: `required_evidence` — mission,exit:2; origin: earlier_omission (This continues R1-F12. D3 expressly requires the first failing clause and independent skipped checks. The corrected main examples do not resolve the remaining historical omissions and contradictory run count.)
- Consequence: The register understates which measurements exist and which independent checks were never evaluated, making historical failures and the scope of subsequent replay difficult to audit.
- Evidence: README.md lines 114-128, 208 and 289-296. At 33091eee, MovingPadScenario.cs lines 43-49 and 121 append the reverse row before the early exit, and the verifier requires three rows. The 61db941 and feecf17b turn verifiers continue after reversal into turn prices, balance continuity, deferred launch and moving handoff reconciliation, as does FlightLab.Common.ps1 lines 4575-4670. The targeted table has ten rows, one containing three runs per stack.
- Trigger: An early movement predicate throws before subsequent turn-price and moving-climb checks, or the reverse trial ends the controller sequence before the required three rows exist. The current register does not fully distinguish the resulting partial records from absent or evaluated measurements.
- Expected: For each affected record identify the original first failure, measured inputs, independent checks skipped and separate replay result. Reconcile the targeted register with the actual run inventory.
- Actual: The register corrects the opposite-edit ordering and pending-sample prerequisite. It still describes the retained reverse failures as recording no trials, although the historical harness appended the reverse row before testing it. The turn failure entries omit independent downstream checks, including the three turn prices and moving-climb accounting. The untaken failure entry gives no skipped-check list. The targeted table also contains 24 run IDs while its heading and developer report claim 22 runs.
- Why it blocks / does not: The mission requires complete, truthful failure and replay accounting while preserving historical verdicts.
- Requested correction: Reconcile the retained reverse trial count and the turn failures against their historical harness and verifier versions. Include the omitted later checks for the early failures, distinguish replays from original outcomes, and correct or explain the targeted-run tally. Preserve all original dispositions.
- Requested evidence: Provide a corrected run-linked register for the retained moving-pad records, 150141Z, 173859Z, 174243Z and the r2a/r2b turn failures, including the independent downstream checks each skipped. Account for every listed targeted run without exposing private records.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — RetireCourse now advances the unit's command epoch independently of Flight's issuing guard, including when no prior leg remains. Flight-issued level orders, formation slots and vertical replacements reach that path. PanelView captures command and mode history at pointer-down and compares it at release. The held-view regression passed in the candidate gate.
- **R1-F11** — `fix_rejected` — The earlier sampler, ordered movement events and multiple held rows are improvements. The first held observation remains its own baseline, and the verifier does not establish old-command retirement or distinguish generic cancellation from expiry.
- **R1-F12** — `fix_rejected` — The corrected opposite-edit order and actual pending prerequisite are credited. The retained reverse-row description, downstream skipped checks and targeted-run count remain inconsistent with the historical sources and register.
- **R1-F13** — `fix_verified` — The frozen register now supplies separate glide walk, earned-height charge, landing quote, landing charge and final spend for both directions on both stacks. The totals reconcile. The moving refusals identify the retained course, single glide settlement, no landing and matching expenditure for 183118Z and 191704Z.
- **R1-F14** — `fix_verified` — The sanitized receipt identifies the replacement archive, reopened entries, manifest comparison, tested DLL and candidate-specific practice sheet by hash. The manifest and tested DLL match, and the product is unchanged from the packaged source through H. The private artifacts themselves were unavailable to this reviewer.
- **R1-F5** — `fix_rejected` — The two displayed offers, pre-switch serial and improved turn-based refusal are credited. Both the real-time aim and controller confirmation remain unobserved. The real-time verdict permits an ignored click, and the timing check cannot establish the per-flyer boundary or the overlap with B's confirmation.
- **R1-F6** — `fix_rejected` — The strict timing window, signed column check, actor identity and distinct observations are credited. The first global Rewired read does not identify Flight's acceptance poll. Held-decision, actual Stop and final movement and charge remain insufficiently verified.
- **R1-F8** — `fix_rejected` — The repair requires measured progress, exactly one replacement, a material new target, the 0.5 m endpoint bound and marker counts in the one-member controls. It still does not establish that selection preserved the specific group command until intervention or apply the complete source, marker and shared selection checks.
- **R1-F9** — `fix_verified` — The commit event now carries the quoted speed and launched move. The verifier binds its unit and observed moving command, checks finite positive speed against the live and sampled readings, independently derives Q4(b), and enforces the original charge and climbing ceilings. The executed self-tests include the 4.45 m rejection, 4.20 m control and mismatched approval cases.
- **R2-F1** — `fix_verified` — The new native-agent stop now requires keepingWalk == 0. HoldFor and the retained exit walk establish keepingWalk around the vertical order, while genuine turn-based replacements retain the agent stop. The indoor trial did not reach the intended hold, so this repair is verified in source with the native limitation explicitly retained.

#### Evidence assessment

- **Inspected:** Mission, applicable AGENTS.md, CLAUDE.md and docs/VALIDATION.md, developer report and transcript, prior-findings ledger, changed-file list and the repair diff from 3aa7e1b9 to 43e1a62d.; The frozen 9dd4f75 register, cold-load pairs, targeted s18-r2a, s18-r2b and s18-r2c readings, historical verifier replays, separate landing and glide accounts, package receipt and carry-forward list in docs/evidence/s18/README.md.; Relevant historical harness and verifier versions, including 33091eee, 61db941, feecf17b and 9dd4f75, to check the recorded first failures and subsequent checks.
- **Executed verification:** Confirmed the controller receipt and matching log digest for test#ee23aed1c6 on 43e1a62d9ae64bc3805d4e04269a4d895e90410a. scripts/Test.ps1 exited 0 in 632.5 seconds with the worktree unchanged. The log reports 885 behavior tests, 7 build-input checks and 114 runtime-lab self-tests passed.; Confirmed the receipt's product DLL SHA-256 8663600dcdd421000f0b3bb505f091c94d20abc87130c82782b525d49c60e8d6 and the snapshot manifest SHA-256 6ab44cc428484db71b44fa820124bc82a82e7426f0515f87cdfcf458f61370c8 against the sanitized handoff receipt.; Verified the candidate, parent 5d9b5216e9ca7f4f5d4e45020ea932a5ceb29cae, local remote-tracking ref and integrated base through Git. Product source is unchanged from 4436f15d through the submitted commit.
- **Source inspection only:** The command and mode epochs invalidate stale key and held-panel approvals, including completed Flight replacements. The held-view behavior test ran, but the complete short-move sequence was verified by source inspection.; The keepingWalk guard prevents the new native-agent stop during a retained passage or exit walk. The indoor acting-turn trial never reached that hold.; The counterexamples concerning initial held movement, the input consumer, selection-induced interruptions and early clearance follow from the harness and verifier predicates. I did not execute modified fixtures.
- **Required gaps:** A2 and A3 still lack a demonstrated real-time aimed refusal and original controller climb confirmation. The clock and second-flyer verdicts cannot exclude premature clearance.; B still lacks a press observation bound to Flight's actual input consumer, a conclusive delayed-Stop endpoint and held-input verdict, and the requested final movement and charge record.; C still lacks a verified per-member command history through selection and intervention, complete marker and source checks, and the full shared selection regression in the diagnostic scenario.; D2 still lacks an independently established start of the held interval and a check binding retirement and expiry to the appropriate command.; D3 still lacks complete historical skipped-check accounting and a consistent targeted-run count.
- **Limitations:** The review was read-only. I did not run builds, tests, native scenarios, installation workflows or network operations.; The foreground transcript supplies the controller test receipt only. Native observations, restoration and reservation release are documented in the sanitized register. Raw native records, guard snapshots and gameplay clips were unavailable for independent replay.; The private archive and practice sheet were unavailable for direct inspection. Their sanitized receipts identify them, and the reported DLL and manifest digests match the tested candidate. The live remote was not queried.; The frozen full block used the previous product. The targeted runs report the current product DLL on earlier harness commits. The final formation harness adjustment at 5d9b5216 has no native observation.

#### Summary

- **Delivered behavior:** The candidate invalidates stale climb approvals across completed Flight replacements and held panel presses, preserves the native walk during passage adaptation, and records acceptance-bound speed for Q4(b). The automated gate passed. The sanitized register now supplies the frozen landing reconciliation and private handoff receipts. Several movement verdicts still cannot establish the behavior they credit.
- **Scope reviewed:** Round 3 repair and all ten pending findings. Inspected adjacent key, panel, command-epoch and vertical-order paths, native passage and exit retention, gamepad layer initialization and input consumption, single-flyer selection after combat switches, per-flyer round clocks, formation submission and interruption probes, FormationTake, movement tick and review transitions, reversal pricing, landing settlement, runtime verifier dispatch and historical records.
- **Pending later-phase work:** none
- **Unresolved questions:** The original controller climb, real-time aimed lockout, destinations-on formation Stop, paused paid pad edit and acting-turn native passage hold remain unobserved or blocked. The original formation route still encounters the game's dialogue lock.; The Flight-disabled walker comparison remains unproven. The observed reversal-speed estimate still begins at a fixed sampler index, so interpretation depends on where the outbound search ends.; Carry forward moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.; The register also retains the earlier combat wing-hit and knock-out, orders lockout and Sprint 7 harness limitations.
- **Remaining owner review:** Hands-on acceptance of movement, feedback, visual continuity, controller delivery and the candidate practice sequence.; Review of the private package and gameplay evidence, and any eventual merge or release decision. No release qualification is inferred.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2ba04-3fb6-7932-bda5-96a7f191f42f`, duration 651.0s, response sha256 `cd046550f2caa2786931601878f4c89e7a4094eb5b6187c280ccac975b75bd6c`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r03-671319`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "43e1a62d9ae64bc3805d4e04269a4d895e90410a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Five prior findings are verified. Five remain open because the climb, moving-controller, formation and handoff checks can still credit incomplete observations, and the historical verifier accounting remains incomplete. The required automated gate passed on the submitted commit.\n\nContinuation for Claude\n\nComplete the remaining checks in R1-F5, R1-F6, R1-F8 and R1-F11. Establish which input actually reached Flight, which command was running at each intervention, when the lock or hold began and ended, and what movement and charge occurred throughout. Add rejecting examples for the identified false positives. Reconcile the retained-record and targeted-run register under R1-F12.\n\nPreserve all existing failed and blocked dispositions. Use retained records and offline counterexamples first. Respect the two-attempt limit and use only materially different, eligible controlled setups for further native observations. Do not repeat the full qualification matrix per edit, loosen the movement bounds, suppress genuine interruptions or claim an unobserved case passed. Keep the draft, private evidence, lab protections and owner decisions within the existing mission.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller receipt and matching log digest for test#ee23aed1c6 on 43e1a62d9ae64bc3805d4e04269a4d895e90410a. scripts/Test.ps1 exited 0 in 632.5 seconds with the worktree unchanged. The log reports 885 behavior tests, 7 build-input checks and 114 runtime-lab self-tests passed.",
      "Confirmed the receipt's product DLL SHA-256 8663600dcdd421000f0b3bb505f091c94d20abc87130c82782b525d49c60e8d6 and the snapshot manifest SHA-256 6ab44cc428484db71b44fa820124bc82a82e7426f0515f87cdfcf458f61370c8 against the sanitized handoff receipt.",
      "Verified the candidate, parent 5d9b5216e9ca7f4f5d4e45020ea932a5ceb29cae, local remote-tracking ref and integrated base through Git. Product source is unchanged from 4436f15d through the submitted commit."
    ],
    "inspected": [
      "Mission, applicable AGENTS.md, CLAUDE.md and docs/VALIDATION.md, developer report and transcript, prior-findings ledger, changed-file list and the repair diff from 3aa7e1b9 to 43e1a62d.",
      "The frozen 9dd4f75 register, cold-load pairs, targeted s18-r2a, s18-r2b and s18-r2c readings, historical verifier replays, separate landing and glide accounts, package receipt and carry-forward list in docs/evidence/s18/README.md.",
      "Relevant historical harness and verifier versions, including 33091eee, 61db941, feecf17b and 9dd4f75, to check the recorded first failures and subsequent checks."
    ],
    "limitations": [
      "The review was read-only. I did not run builds, tests, native scenarios, installation workflows or network operations.",
      "The foreground transcript supplies the controller test receipt only. Native observations, restoration and reservation release are documented in the sanitized register. Raw native records, guard snapshots and gameplay clips were unavailable for independent replay.",
      "The private archive and practice sheet were unavailable for direct inspection. Their sanitized receipts identify them, and the reported DLL and manifest digests match the tested candidate. The live remote was not queried.",
      "The frozen full block used the previous product. The targeted runs report the current product DLL on earlier harness commits. The final formation harness adjustment at 5d9b5216 has no native observation."
    ],
    "required_gaps": [
      "A2 and A3 still lack a demonstrated real-time aimed refusal and original controller climb confirmation. The clock and second-flyer verdicts cannot exclude premature clearance.",
      "B still lacks a press observation bound to Flight's actual input consumer, a conclusive delayed-Stop endpoint and held-input verdict, and the requested final movement and charge record.",
      "C still lacks a verified per-member command history through selection and intervention, complete marker and source checks, and the full shared selection regression in the diagnostic scenario.",
      "D2 still lacks an independently established start of the held interval and a check binding retirement and expiry to the appropriate command.",
      "D3 still lacks complete historical skipped-check accounting and a consistent targeted-run count."
    ],
    "source_inspection_only": [
      "The command and mode epochs invalidate stale key and held-panel approvals, including completed Flight replacements. The held-view behavior test ran, but the complete short-move sequence was verified by source inspection.",
      "The keepingWalk guard prevents the new native-agent stop during a retained passage or exit walk. The indoor acting-turn trial never reached that hold.",
      "The counterexamples concerning initial held movement, the input consumer, selection-induced interruptions and early clearance follow from the harness and verifier predicates. I did not execute modified fixtures."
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
      "actual": "The turn-based aimed check now examines a refusal message, balance and height, and both flyers' displayed offers are checked. The real-time aimed verdict still accepts a refusal label and zero commits without proving that the click was refused or that no native fallback occurred. Neither stack reached that aim or the original controller confirmation. The controller trial changes ControllerMode after area load. The real-time trial does not re-establish the single-flyer selection after the mode switch. The clock verdict accepts any positive duration up to 6.5 seconds and samples the clearance after B's climb, without establishing A's carried round phase or whether A remained locked when B confirmed.",
      "basis": {
        "consequence": "An ignored click, a controller setup with no loaded input layer, or a lock that clears prematurely during the second-flyer control can leave the required equivalence and retry behavior unproved.",
        "evidence": "ClimbChecksScenario.cs lines 274-305, 419-516. ElevationScenario.cs lines 364-369 excludes this scenario from pre-transition gamepad setup. GamepadFlightInput.cs lines 81-90 and 137-145 require loaded layers. PlaytestOrdersScenario.cs lines 252-273 documents party reselection after switching modes. FlightDestinations.cs lines 36-43 requires exactly one selected flyer. AimScenario.cs lines 474-497 records refusal and move-order deltas that the real-time verdict ignores. FlightPilot.cs lines 525-558 and RoundClock.cs lines 30-40 preserve the flyer's partial round. The evidence register lines 119-120 confirms both missing observations.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F5. The added readings improve the turn-based refusal and offer coverage, but the required real-time click, original controller path and qualifying round boundary remain unresolved at the final checkpoint.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires both refusal and first legal retry on the same flight and clock, pause preservation, the second flyer as a control and the original controller confirmation path.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish the actual input, failure, refusal and first legal retry in both directions. Observe the qualifying per-flyer clock, unchanged movement and charge on failure, a genuine pause, and B's eligibility while A remains locked.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/ClimbChecksScenario.cs",
        "line": 443
      },
      "priority": "P1",
      "requested_correction": "Verify the controller layer and selected flyer before attempting input. Bind each aim refusal to the current click and check the move and charge consequences. Capture A's round phase and clearance at the event itself, verify pause and B's confirmation against that interval, and retain failure accounting before switching. Preserve the bounded native blockers and exercise the corresponding offline controls.",
      "requested_evidence": "Reject an inactive or ignored click, an unintended native move, a debit on failure, an early clear and B confirming only after clearance. Supply eligible observations of the original controller handler and real-time aimed refusal if available, with the actual clock boundary and same-flight retry. Keep unavailable native cases explicitly unobserved.",
      "title": "Cross-mode climb checks still admit an ignored click and premature clearance",
      "trigger": "Switch from turn-based combat after A fails, attempt the real-time aim, request pause, and let A's lock clear during B's setup or climb. The current predicates can credit the timing and B control without showing the required overlap."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The timing window and signed column vectors are improved. VirtualPad.OnFirstRead is consumed by the first matching patched Rewired read anywhere, including a tap's held-button read. The frame comparison uses two values produced by that same callback. The observation uses the drawn owner and does not establish an unfinished, eligible leg at Flight's acceptance poll. The verifier ignores decidedHeld. The delayed-Stop case only requires one order, completion and a miss of at least 1 m from the proposed new destination. Continuing to the old endpoint also satisfies those conditions. No final exploration charge or stop-position reconciliation is recorded.",
      "basis": {
        "consequence": "A press sampled by a different consumer, an early release or an old course that continues after Stop can receive a passing moving-controller verdict.",
        "evidence": "VirtualPad.cs lines 46-69 and 148-181 patch all player reads and consume the callback once. FlightPadDestinations.cs lines 132-145 distinguishes held reads, the aim snapshot and Confirm down. MovingPadScenario.cs lines 102-113 and 162-205 samples the drawn owner and later records completion. FlightLab.Common.ps1 lines 4212-4252 never checks decidedHeld or the stopped position. The passing synthetic record at Test-RuntimeLab.ps1 lines 3278-3291 has no such observations.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F6. Strict timing and vector direction are repaired, but the original requirement to prove an actual moving confirmation, held-input behavior and the delayed-Stop outcome is still incomplete.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The controller acceptance depends on distinguishing a legal moving press and a true Stop from a preview followed by an unrelated input read or continued travel.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Observe the input where Flight consumes it, with the actual selected flyer, current unfinished command, eligible issued leg and aim snapshot. Show one replacement, no replay, the intended final position and charge, and a stopped old order after a delayed reply.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/MovingPadScenario.cs",
        "line": 172
      },
      "priority": "P1",
      "requested_correction": "Bind the press observation to Flight's own Confirm decision and live owner. Record the tick positions and actual decision and completion while exercising held input. Enforce the held-decision result and reconcile the final movement and charge. For Stop, capture where the interruption occurred and prove the old course did not continue or restart. Preserve the cancel control and existing timing and vector bounds.",
      "requested_evidence": "Keep the 0.17-second first-green positive and existing timing and direction negatives. Reject a foreign first reader, an ineligible or finished leg at the actual press, a released-before-decision record, travel to the old endpoint after Stop and duplicate execution. Report the scoped reversal, column, Stop and cancel results separately from the paused paid trial.",
      "title": "The moving-pad verdict still cannot prove the consuming press or actual Stop",
      "trigger": "A different game input consumer reads Confirm before Flight, or the delayed reply is discarded but the old order continues to its original destination. The current record can satisfy every moving-stick clause."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "UntilTravelling now requires progress and an unfinished move, but it samples before the member is selected. The saved command is never matched to the issued group slot or rechecked at Stop or replacement. The group order count can be one or more, and the one-member verdicts omit the original source and height checks for the whole party. The paused redirect verdict does not check formation markers or clovers. FormationTake now runs, but the full selection and motion verifier still applies only to s15-formation-open. Stop with destinations enabled remains unobserved after the cutscene and harness collision.",
      "basis": {
        "consequence": "A selection helper that stops the member can make a subsequent Stop a no-op or turn the replacement into a move from rest. Missing or extra group dispatches, source changes and leftover redirect markers can escape the reported controls.",
        "evidence": "FormationScenario.cs lines 176-215, 253-301, 319-388. The replacement waits two frames after Select without rechecking affectedCommand. FormationProbe.cs lines 27-43 and 78-88 observes interruption callers, while FlightAim.cs lines 331-345 lacks a complete per-member issue identity and destination history. FlightLab.Common.ps1 lines 4719-4805 and 7638-7640 limit the detailed selection verifier to s15. The register lines 126-127 retains the blocked destinations-on Stop and unrun harness correction.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F8. Progress, the replacement count, endpoint tolerance and one-member marker checks are improved. The remaining gap concerns the actual intervention and retained shared regressions explicitly required by C.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The central formation requirement is that changing selection preserves the intended course until a genuine command replaces or stops it. The current control cannot distinguish those events reliably.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Bind each member's issued command, caller, frame, selection, intended slot and cancellation through the intervention. Verify the same running command survives selection, both flyers retain their legal heights and sources, the walker stays grounded, and no stale order or marker remains.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 328
      },
      "priority": "P1",
      "requested_correction": "Check the exact affected group command and destination immediately before and after selection and at the actual intervention. Reconcile per-member issue and cancellation counts, source and height continuity, and marker cleanup on the main and one-member paths. Apply the relevant shared selection checks to the diagnostic results and retain mixed-party passage coverage without bypassing legitimate game interrupts.",
      "requested_evidence": "Reject a selection-induced cancellation before Stop or replacement, a move belonging to another target, an omitted or extra group order, a source or height loss and a stale paused-redirect marker. Preserve the existing 0.5 m and material-replacement checks. Report the matched controls and shared regressions within the native attempt limits.",
      "title": "Formation controls do not bind the intervention to the live group command",
      "trigger": "The affected member moves 0.5 m, Select interrupts its group command, and Stop or the individual replacement follows. The stored pre-selection movement still qualifies and the final endpoint checks can pass."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "Capture now begins before the first click, but Get-FlightHandoffHold establishes its origin, movement time and balance from the first event already marked held or review=1. The frame check likewise compares against the first held row. Neither reconciles that row with the actual review-start transition or the last outbound tick. The in-time positive fixture contains no retirement or cancellation event. The expired verdict also accepts a generic cancelled event as expiry.",
      "basis": {
        "consequence": "A displacement or debit applied as the review begins can disappear into the baseline, and an unverified cancellation can be credited as the required expiry before resumption.",
        "evidence": "AimConfirmation.cs lines 187-193 and 464-468 start the review without a boundary reading. FlightLab.Common.ps1 lines 4048-4072 and 4456-4492 use the first held row as their baseline and accept ^(expired|cancelled). RedirectScenario.cs lines 315-333 starts the separate aggregate readings after the first response and two more frames. Test-RuntimeLab.ps1 lines 3522-3527 allows a commit without an old-command retirement event. FlightDestinations.cs line 517 records retirement before attempting the agent stop and without the old command identity.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F11. Ordered events and multiple held rows address later movement, but the missing start-of-hold comparison and decision identity leave the original handoff obligation partially unverified.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "D2 requires zero movement and charge throughout the hold, an attributable cancellation and first new movement, and actual expiry before the original walk resumes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Measure from the actual transition into review, allowing legitimate travel during the preceding search. Bind the final outbound tick, held interval, old-command retirement or expiry, and first subsequent movement to the correct identities and balances.",
      "id": "R1-F11",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4057
      },
      "priority": "P1",
      "requested_correction": "Capture the review-start position, movement time, balance and command at the transition and reconcile the first and every later held observation with it. Verify retirement of the actual outbound on acceptance and require the appropriate expiry event for late and untaken searches. Keep separate geometric and settlement checks.",
      "requested_evidence": "Reject an initial 0.1 m movement and corresponding debit followed by constant held rows, a missing or foreign retirement, cancellation substituted for expiry, and movement before expiry. Preserve a positive with legitimate outbound progress during the first search. Show the in-time, late and untaken event ordering and independent charge components without changing the 0.2 m geometry ceiling.",
      "title": "The first held reading can conceal motion and debit at review entry",
      "trigger": "The revised offer starts holding the outbound, movement or charge occurs before its first held tick, and all following observations remain constant until the decision. Both current comparisons begin after the change."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The register corrects the opposite-edit ordering and pending-sample prerequisite. It still describes the retained reverse failures as recording no trials, although the historical harness appended the reverse row before testing it. The turn failure entries omit independent downstream checks, including the three turn prices and moving-climb accounting. The untaken failure entry gives no skipped-check list. The targeted table also contains 24 run IDs while its heading and developer report claim 22 runs.",
      "basis": {
        "consequence": "The register understates which measurements exist and which independent checks were never evaluated, making historical failures and the scope of subsequent replay difficult to audit.",
        "evidence": "README.md lines 114-128, 208 and 289-296. At 33091eee, MovingPadScenario.cs lines 43-49 and 121 append the reverse row before the early exit, and the verifier requires three rows. The 61db941 and feecf17b turn verifiers continue after reversal into turn prices, balance continuity, deferred launch and moving handoff reconciliation, as does FlightLab.Common.ps1 lines 4575-4670. The targeted table has ten rows, one containing three runs per stack.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F12. D3 expressly requires the first failing clause and independent skipped checks. The corrected main examples do not resolve the remaining historical omissions and contradictory run count.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission requires complete, truthful failure and replay accounting while preserving historical verdicts.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "For each affected record identify the original first failure, measured inputs, independent checks skipped and separate replay result. Reconcile the targeted register with the actual run inventory.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 295
      },
      "priority": "P2",
      "requested_correction": "Reconcile the retained reverse trial count and the turn failures against their historical harness and verifier versions. Include the omitted later checks for the early failures, distinguish replays from original outcomes, and correct or explain the targeted-run tally. Preserve all original dispositions.",
      "requested_evidence": "Provide a corrected run-linked register for the retained moving-pad records, 150141Z, 173859Z, 174243Z and the r2a/r2b turn failures, including the independent downstream checks each skipped. Account for every listed targeted run without exposing private records.",
      "title": "Historical verifier and targeted-run accounting remains incomplete",
      "trigger": "An early movement predicate throws before subsequent turn-price and moving-climb checks, or the reverse trial ends the controller sequence before the required three rows exist. The current register does not fully distinguish the resulting partial records from absent or evaluated measurements."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "RetireCourse now advances the unit's command epoch independently of Flight's issuing guard, including when no prior leg remains. Flight-issued level orders, formation slots and vertical replacements reach that path. PanelView captures command and mode history at pointer-down and compares it at release. The held-view regression passed in the candidate gate."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "The earlier sampler, ordered movement events and multiple held rows are improvements. The first held observation remains its own baseline, and the verifier does not establish old-command retirement or distinguish generic cancellation from expiry."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The corrected opposite-edit order and actual pending prerequisite are credited. The retained reverse-row description, downstream skipped checks and targeted-run count remain inconsistent with the historical sources and register."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F13",
      "rationale": "The frozen register now supplies separate glide walk, earned-height charge, landing quote, landing charge and final spend for both directions on both stacks. The totals reconcile. The moving refusals identify the retained course, single glide settlement, no landing and matching expenditure for 183118Z and 191704Z."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F14",
      "rationale": "The sanitized receipt identifies the replacement archive, reopened entries, manifest comparison, tested DLL and candidate-specific practice sheet by hash. The manifest and tested DLL match, and the product is unchanged from the packaged source through H. The private artifacts themselves were unavailable to this reviewer."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The two displayed offers, pre-switch serial and improved turn-based refusal are credited. Both the real-time aim and controller confirmation remain unobserved. The real-time verdict permits an ignored click, and the timing check cannot establish the per-flyer boundary or the overlap with B's confirmation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The strict timing window, signed column check, actor identity and distinct observations are credited. The first global Rewired read does not identify Flight's acceptance poll. Held-decision, actual Stop and final movement and charge remain insufficiently verified."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "The repair requires measured progress, exactly one replacement, a material new target, the 0.5 m endpoint bound and marker counts in the one-member controls. It still does not establish that selection preserved the specific group command until intervention or apply the complete source, marker and shared selection checks."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F9",
      "rationale": "The commit event now carries the quoted speed and launched move. The verifier binds its unit and observed moving command, checks finite positive speed against the live and sampled readings, independently derives Q4(b), and enforces the original charge and climbing ceilings. The executed self-tests include the 4.45 m rejection, 4.20 m control and mismatched approval cases."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The new native-agent stop now requires keepingWalk == 0. HoldFor and the retained exit walk establish keepingWalk around the vertical order, while genuine turn-based replacements retain the agent stop. The indoor trial did not reach the intended hold, so this repair is verified in source with the native limitation explicitly retained."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r03-671319",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate invalidates stale climb approvals across completed Flight replacements and held panel presses, preserves the native walk during passage adaptation, and records acceptance-bound speed for Q4(b). The automated gate passed. The sanitized register now supplies the frozen landing reconciliation and private handoff receipts. Several movement verdicts still cannot establish the behavior they credit.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on acceptance of movement, feedback, visual continuity, controller delivery and the candidate practice sequence.",
      "Review of the private package and gameplay evidence, and any eventual merge or release decision. No release qualification is inferred."
    ],
    "scope_reviewed": "Round 3 repair and all ten pending findings. Inspected adjacent key, panel, command-epoch and vertical-order paths, native passage and exit retention, gamepad layer initialization and input consumption, single-flyer selection after combat switches, per-flyer round clocks, formation submission and interruption probes, FormationTake, movement tick and review transitions, reversal pricing, landing settlement, runtime verifier dispatch and historical records.",
    "unresolved_questions": [
      "The original controller climb, real-time aimed lockout, destinations-on formation Stop, paused paid pad edit and acting-turn native passage hold remain unobserved or blocked. The original formation route still encounters the game's dialogue lock.",
      "The Flight-disabled walker comparison remains unproven. The observed reversal-speed estimate still begins at a fixed sampler index, so interpretation depends on where the outbound search ends.",
      "Carry forward moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.",
      "The register also retains the earlier combat wing-hit and knock-out, orders lockout and Sprint 7 harness limitations."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
