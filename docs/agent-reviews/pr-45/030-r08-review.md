<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r08-review part=1/1 sha256=4d22cedd4a4e1519e5104293d5c245dbfb41eff44cfc9f5e4b35727581741712 -->
### Codex GPT-6.3 Astra — review — round 8 — candidate `33304b76ba`

**Decision:** `changes_required` — The candidate passes its recorded offline gate and fixes the silent expired-offer press. The repair breaks the reversal harness's timeout samples and introduces misleading feedback for completed refusals. The required adapter sequencing, preview timing and comparable pre-R44 quote cost remain unestablished.

Continuation for Claude

Restore the reversal harness's access to the confirmation deadline and answer time. Distinguish a searching preview from a completed refusal when answering pad presses. Complete the controlled mouse and pad tests through the production confirmation sequence, including actual callback ordering and observable order outcomes. Capture the first allowed rendering of the delivered final edit. Retain the new cost measurements and supply a comparable before-R44 workload that preserves the planner's former fine cap sampling.

Keep the original three passes on f5477ae intact and label subsequent evidence by commit. Preserve the two-attempt limit, guarded lab, accounting rules, owner decisions, version and defaults. Use controlled offline evidence for exhausted cases and only permitted targeted native checks on both stacks. Keep owner items 3–9 open and S17-2, S17-3 and S17-4 pending for the final checkpoint. Run the required gate on the corrected candidate.

#### Findings

**R8-F1** · P1 · defect · blocks readiness — The confirmation-state extraction breaks the reversal timeout harness
- Location: `tools/RuntimeHarness/RedirectScenario.cs:275`; acceptance: R46, Pro 4
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightAim.cs; origin: repair_regression (The round-8 extraction of ConfirmationWindow changed two previously reflected fields into properties without adapting their harness consumer. The recorded regression block does not exercise this scenario.)
- Consequence: The late and untaken reversal samples cannot establish timeout refusal, zero settlement and resumption of the outbound order. Failure in the earlier sample can also prevent the remaining samples from running.
- Evidence: FlightAim.cs:781,792 changes the members to properties. RedirectScenario.cs:264-275,282-295 uses field-only reflection for both. DelayedAnswer invokes LongFrame before delivering the retained callback. DirectTurnScenario.cs:176-188 orders the samples inTime, late, untaken and pending. FlightLab.Common.ps1:4331-4367 consumes their timeout observations.
- Trigger: A Wings pilot-off reversal reaches a delayed confirmation in the late or untaken sample and invokes LongFrame.
- Expected: The lab can move only the pending click's deadline, retain and deliver the actual callback, read the answer time and observe both timeout variants without a reflection failure.
- Actual: AimState.CommitDeadline and RouteAnsweredAt are now properties delegating to ConfirmationWindow. RedirectScenario still resolves both through GetField. LongFrame consequently dereferences a missing FieldInfo when setting CommitDeadline. The subsequent RouteAnsweredAt read has the same problem. The delayed real callback cannot complete the intended timeout observation through this path.
- Why it blocks / does not: OWNER AMENDMENT 1 requires preservation of late and untaken resumption. The candidate deterministically breaks the harness path that establishes those outcomes.
- Requested correction: Update the diagnostic access to match the candidate's confirmation state, preserving the scoped deadline injection and untaken-request behavior. Keep the existing verifier and callback protections intact.
- Requested evidence: Show a binding and readback check against the actual candidate members for both timeout variants, establishing that the injected deadline controls expiry and the answer time is readable. Preserve the existing native observations and respect exhausted-cell limits.

**R2-F7** · P1 · evidence_gap · blocks readiness — The new window tests still bypass adapter sequencing and first-render timing remains unreliable
- Location: `tests/KingmakerFlight.Tests/HeldOfferTests.cs:206`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:964-968; origin: new_evidence (The newly supplied confirmation-window tests, timing changes and s17-r8a observations are the proposed resolution. Inspection shows the tests still bypass the input sequence and the revision-bound runs do not supply the missing observations.)
- Consequence: The passing tests can miss a lost or duplicated confirmation, stale approval, or side effect after expiry. The reported settling interval can omit the first eligible rendering or attribute a later frame to the edit.
- Evidence: HeldOfferTests.cs:161-249, HeldOffer.cs:43-77 and RouteWindow.cs:126-127 show the isolated tests. FlightAim.cs:943-951,1004,1052-1067,1137,1226-1258,2353 and FlightDestinations.cs:437-513 show the differing production sequences. RedirectScenario.cs:141-198 and FlightAim.cs:4236-4239 show the timing issue. FREEZE-2.md:948-977 reverses the adapter call sites and lists ordinary regression scenarios without the requested callback-boundary cases.
- Trigger: A moving return receives its callback just before or after a fresh confirmation, or its final input and first allowed rendering occur in the same frame.
- Expected: Controlled tests exercise both production input paths through approval capture, route delivery, verification and disposition. The first allowed render associated with the delivered final edit is retained with its frame and timestamp.
- Actual: BothAdaptersOpenAndDriveTheSameConfirmationWindow uses its pad flag only to change assertion text. Both iterations operate directly on an isolated window. The pre-press answer is cleared by Asked, and the late assertion already expires by elapsed time. The earlier orchestration test still applies both callback timestamps after taking the approval and supplies independent verdicts to Decide. Neither test delivers the callback through the adapter sequence or counts dispatch, roll and debit effects. The new redirect-risk assertion is useful. The timing witness now captures the native pre-edit height, but it still requires last > deliveredFrame, reads a replaceable last-render value and measures seconds at polling time. It can miss the first matching render, including one in the delivery frame.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries. R46 requires the settling interval after the final input in frames and seconds. Isolated timing and verdict assertions do not establish either obligation.
- Requested correction: Drive the production adapters or a shared production sequence that includes their input and callback handling. Exercise real event ordering and count observable outcomes. Capture the first render for the delivered edit, including same-frame rendering, and correct the coverage and call-site descriptions.
- Requested evidence: Show both adapters on the second pending frame and either side of 0.5 seconds with callbacks immediately before and after the press. Demonstrate one commitment for unchanged or cheaper permitted terms, renewed approval for higher price or changed risk, and no stale reuse, duplicate action, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Include a controlled timing case that rejects the old edit and retains the first matching render. Keep exhausted native cells blocked.

**R2-F3** · P2 · evidence_gap · blocks readiness — The whole-quote control removes planner work that existed before R44
- Location: `src/KingmakerFlight/Native/FloorProbe.cs:317`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:src/KingmakerFlight/Native/FlightAim.cs:1162-1174,evidence:source:docs/evidence/s17/FREEZE-2.md:957-965; origin: new_evidence (The new whole-quote measurement resolves the distance inconsistency and missing planning phase. Its newly introduced control also reveals that the measured baseline excludes the pre-existing fine cap workload.)
- Consequence: The owner cannot determine how the complete routed quote's cost changed with R44. The all-coarse comparison removes existing planning expense and can overstate the added cost.
- Evidence: At 9450473, FloorProbe.cs:266 samples fine planner caps and Core/HeadroomSampling.cs:34-35 applies the former lift rule. The candidate's FloorProbe.cs:317,528 suppresses both cap and sweep refinement under LabCombOnly. FlightAim.cs:1162-1174 times that mode. FREEZE-2.md:232-246,957-962 distinguishes the historical cap counts from the new whole-quote measurements.
- Trigger: The owner uses the published comparison of 2.24–2.33 ms against 0.79–0.80 ms to assess R44's change in routed quote cost.
- Expected: The before-and-after comparison represents the applicable former and current sweep and planning workloads, or explicitly models their equivalent costs on a comparable route.
- Actual: The corrected 4.60 m distance agrees with the 24 ordinary stations, and the new measurement includes fresh planning. Its coarse control disables fine stations everywhere, including the planner's caps. Before R44 the straight sweep was coarse but planner caps already used HeadroomSampling.Between, including extra samples for any positive lift. Both new measurements produce planned courses. The 0.79–0.80 ms control therefore omits work performed by the former planner. The page accurately describes this as a current-build observation, leaving the requested historical comparison unresolved.
- Why it blocks / does not: R44 expressly requires reporting the quote's cost before and after. A useful all-coarse diagnostic does not model the former complete quote when the former planner already refined its caps.
- Requested correction: Retain the corrected route length, isolated sweep and all-coarse diagnostics. Supply a comparable before-R44 quote workload that accounts for the historical cap refinement and applicable planning work. Identify the modeled differences and preserve production safety checks.
- Requested evidence: Provide revision-bound route distances, sweep and cap workloads, planning outcomes and elapsed complete-quote costs under the comparable policies. Retain the verified trail-only property and exploration cap counts. No weakened production candidate or repeated frozen matrix is requested.

**R8-F2** · P2 · defect · blocks readiness — The new pad retry notice misreports completed refusals as pending searches
- Location: `src/KingmakerFlight/Native/FlightPadDestinations.cs:162`; acceptance: R46, Pro 1
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightPadDestinations.cs; origin: repair_regression (The round-8 retry notice added for R7-F1 is applied beyond the pending-search condition. The prior silent expired-search defect is fixed, while the new message creates a separate incorrect disposition for completed refusals.)
- Consequence: A player following the new instruction can wait indefinitely on a completed refusal instead of correcting the destination or movement constraint. The new notice contradicts the displayed reason.
- Evidence: PadDestinationInput.cs:51-56 does not distinguish search from refusal. FlightPadDestinations.cs:144-165 emits the retry notice based on that boolean. AimPlan.cs:936-951 supplies completed movement refusals, FlightAim.cs:4233-4235 clears the offer on other cues, and RouteWindow.cs:129-136 prevents an already offered stationary preview from automatically requesting another route.
- Trigger: The pad displays a completed nonvertical refusal and the player presses A/Cross once with the stick centered.
- Expected: A fresh press on an expired searching cue receives one retry indication. A completed refusal preserves or explains its actual reason without suggesting that an inactive search will finish.
- Actual: PadDestinationInput.Unapproved is set for every fresh centered confirmation with false eligibility. PreparePad gives all such nonvertical presses the same 'still finding the route' message. A completed red refusal, including a route that exceeds the remaining movement, also has false eligibility. With a stationary completed preview there may be no further search to produce the promised price.
- Why it blocks / does not: This changes player-facing confirmation behavior in the repaired R46 path. A completed refusal must remain distinguishable from a pending search so the player receives actionable feedback.
- Requested correction: Distinguish the rendered searching cue from completed ineligibility when selecting pad feedback. Preserve the immediate expired-search response, the refusal's actual reason and the prohibition on stale approvals.
- Requested evidence: Exercise an expired searching cue and a completed unaffordable or no-route refusal with the stick centered. Verify the appropriate feedback once per fresh press, no repetition while held, and zero order, roll or debit for both refused cases.

#### Prior finding assessments

- **R2-F3** — `fix_rejected` — The corrected 4.60 m workload reconciles the station counts, and the lab now times uncached complete quotes. The existing planned-course property remains verified. The new coarse control also disables the historical planner's fine cap sampling, leaving the required comparable before-R44 cost unresolved.
- **R2-F7** — `fix_rejected` — The shared ConfirmationWindow, corrected redirect-risk assertion and native pre-edit target capture are useful repairs. The new test still exercises identical isolated window operations for both adapter labels, without delivering callbacks through production input handling or observing side effects. The witness still excludes same-frame renders and reads a replaceable last-render record.
- **R7-F1** — `fix_verified` — The passing expired-offer test establishes that a fresh centered press at 0.51 seconds sets Unapproved without Confirm, with no repeat on the held frame. PreparePad consumes that signal once and shows the retry message. Edits and pending commitments remain suppressed. The separate completed-refusal feedback regression is recorded as R8-F2.

#### Evidence assessment

- **Inspected:** Controller mission, all three owner amendments, prior findings ledger, developer report, transcript guide, gate receipt and log, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; Complete repair diff from 8024bbf5169b3c4a141c20c83fdd88f617c6e7a0 through 33304b76ba551e93273d8449c3d2916034a1f7e0, including code commit 71099e67 and the subsequent evidence update.; Published freeze and supplemental records, per-item status, private handoff inventory, documented blocked attempts, controls and the relevant historical implementation at 9450473.; The s17-r8a table records eight launches on 71099e67, seven passes and one failed CotW indoor run, 20261226T173341Z, where the arch turn was unshown.
- **Executed verification:** Verified HEAD is 33304b76ba551e93273d8449c3d2916034a1f7e0 and checked the round-7-to-round-8 diff for whitespace errors.; Verified the controller's scripts/Test.ps1 receipt against the candidate and its log SHA-256 fe6a0163f54957f635939ddea0a45758264ac50460198e1385e60f958852ffa2. Run 6d115e78d7f64e84bbf5a33de7fb860d exited 0 with an unchanged worktree. The log records 855 behavior tests, 7 build-input tests and 113 runtime-lab stand-in tests passing.; Confirmed the new confirmation-window and expired-pad-press tests ran. The gate also records 5,763 accepted near-end courses including 96 trail-only fallbacks, and 6,000 accepted mid-route courses.; Recounted the published frozen matrix. There are 260 distinct run IDs, 14 failed launches and 246 completed readings across three passes. The harness totals of 157 passes, 65 failures and 24 unshown reconcile with 137 gate passes and 109 gate failures after the 19 reversal and one touchdown verdict differences.
- **Source inspection only:** Traced pad sampling and HUD notices, mouse and pad confirmation entry points, route callbacks, verification expiry, approval revalidation, dispatch and cancellation.; Checked the reflection accesses used by the reversal harness against the candidate's AimState declarations and the timeout verifier.; Compared the current lab cost switch with the historical sweep and planner cap rules. Verified that 24 ordinary stations agree with the corrected 4.60 m route.
- **Required gaps:** A functioning late-answer and untaken-request reversal witness after the AimState member changes.; Controlled production confirmation sequences for mouse and pad, with actual callback ordering and observable side effects, plus reliable first-render timing for the final edit.; A comparable complete routed-quote cost for the pre-R44 sampling policy.; Accurate pad feedback for a completed refusal while preserving the verified expired-search retry behavior.
- **Limitations:** The read-only review did not execute a build, game, installation or runtime workflow. Native observations are assessed from the published revision-bound records.; The foreground transcript, private native run folders, package, handoff and practice sheet were unavailable for direct inspection. The published inventory and hashes were available.; The two corrected live-owner pending-click attempts are exhausted. Neither established a held confirmation while the outbound owner remained active. The latest supplemental block contains no reversal timeout sample.; The historical frozen matrix retains the disclosed missing downstream checks after setup failures. Supplemental results do not replace those readings.

#### Summary

- **Delivered behavior:** The candidate adds shared confirmation timing state, answers expired searching pad presses, corrects the measured turn-sill distance and records fresh whole-quote timing. The frozen evidence supports owner items 1, 2 and 10 within their stated measured scope. Items 3–9 remain open, including the mixed-party shortfall and moving-controller route acquisition failure. The later supplemental runs remain separately attributed.
- **Scope reviewed:** Round-8 correction and all three pending findings. Adjacent paths inspected include mouse ground-click resolution, pad sampling and HUD feedback, preview refresh, held-offer capture, route callbacks, paused and expired verification, formation timing, redirect approval and settlement, reversal scenario sequencing and its verifier, floor sweeps, cap refinement, course planning and stage quotes. Checked the frozen matrix, supplemental evidence, amendment decisions and handoff inventory against the intermediate checkpoint.
- **Pending later-phase work:** S17-2 guarded save trials.; S17-3 disable and recovery cells.; S17-4 controller qualification.
- **Unresolved questions:** Whether a live moving-owner pending confirmation commits exactly once under the required callback timings remains unobserved in the exhausted native cell.; The comparable complete pre-R44 quote cost remains unknown. R29 and Q4 are settled as option (b) under OWNER AMENDMENTS 2 and 3.
- **Remaining owner review:** Visual acceptance of marker appearance and lifetime, glide appearance and Fly-decision legibility.; Physical controller experience and the documented practice-sheet checks that the guarded lab could not establish.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b376-5df9-71a0-a0d1-10008f152b14`, duration 804.8s, response sha256 `f29b8678b27ea67fdf2ea611216cd5f4387a445252a23b8f741aa5a902f6a157`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r08-d4067e`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "33304b76ba551e93273d8449c3d2916034a1f7e0",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The candidate passes its recorded offline gate and fixes the silent expired-offer press. The repair breaks the reversal harness's timeout samples and introduces misleading feedback for completed refusals. The required adapter sequencing, preview timing and comparable pre-R44 quote cost remain unestablished.\n\nContinuation for Claude\n\nRestore the reversal harness's access to the confirmation deadline and answer time. Distinguish a searching preview from a completed refusal when answering pad presses. Complete the controlled mouse and pad tests through the production confirmation sequence, including actual callback ordering and observable order outcomes. Capture the first allowed rendering of the delivered final edit. Retain the new cost measurements and supply a comparable before-R44 workload that preserves the planner's former fine cap sampling.\n\nKeep the original three passes on f5477ae intact and label subsequent evidence by commit. Preserve the two-attempt limit, guarded lab, accounting rules, owner decisions, version and defaults. Use controlled offline evidence for exhausted cases and only permitted targeted native checks on both stacks. Keep owner items 3\u20139 open and S17-2, S17-3 and S17-4 pending for the final checkpoint. Run the required gate on the corrected candidate.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified HEAD is 33304b76ba551e93273d8449c3d2916034a1f7e0 and checked the round-7-to-round-8 diff for whitespace errors.",
      "Verified the controller's scripts/Test.ps1 receipt against the candidate and its log SHA-256 fe6a0163f54957f635939ddea0a45758264ac50460198e1385e60f958852ffa2. Run 6d115e78d7f64e84bbf5a33de7fb860d exited 0 with an unchanged worktree. The log records 855 behavior tests, 7 build-input tests and 113 runtime-lab stand-in tests passing.",
      "Confirmed the new confirmation-window and expired-pad-press tests ran. The gate also records 5,763 accepted near-end courses including 96 trail-only fallbacks, and 6,000 accepted mid-route courses.",
      "Recounted the published frozen matrix. There are 260 distinct run IDs, 14 failed launches and 246 completed readings across three passes. The harness totals of 157 passes, 65 failures and 24 unshown reconcile with 137 gate passes and 109 gate failures after the 19 reversal and one touchdown verdict differences."
    ],
    "inspected": [
      "Controller mission, all three owner amendments, prior findings ledger, developer report, transcript guide, gate receipt and log, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "Complete repair diff from 8024bbf5169b3c4a141c20c83fdd88f617c6e7a0 through 33304b76ba551e93273d8449c3d2916034a1f7e0, including code commit 71099e67 and the subsequent evidence update.",
      "Published freeze and supplemental records, per-item status, private handoff inventory, documented blocked attempts, controls and the relevant historical implementation at 9450473.",
      "The s17-r8a table records eight launches on 71099e67, seven passes and one failed CotW indoor run, 20261226T173341Z, where the arch turn was unshown."
    ],
    "limitations": [
      "The read-only review did not execute a build, game, installation or runtime workflow. Native observations are assessed from the published revision-bound records.",
      "The foreground transcript, private native run folders, package, handoff and practice sheet were unavailable for direct inspection. The published inventory and hashes were available.",
      "The two corrected live-owner pending-click attempts are exhausted. Neither established a held confirmation while the outbound owner remained active. The latest supplemental block contains no reversal timeout sample.",
      "The historical frozen matrix retains the disclosed missing downstream checks after setup failures. Supplemental results do not replace those readings."
    ],
    "required_gaps": [
      "A functioning late-answer and untaken-request reversal witness after the AimState member changes.",
      "Controlled production confirmation sequences for mouse and pad, with actual callback ordering and observable side effects, plus reliable first-render timing for the final edit.",
      "A comparable complete routed-quote cost for the pre-R44 sampling policy.",
      "Accurate pad feedback for a completed refusal while preserving the verified expired-search retry behavior."
    ],
    "source_inspection_only": [
      "Traced pad sampling and HUD notices, mouse and pad confirmation entry points, route callbacks, verification expiry, approval revalidation, dispatch and cancellation.",
      "Checked the reflection accesses used by the reversal harness against the candidate's AimState declarations and the timeout verifier.",
      "Compared the current lab cost switch with the historical sweep and planner cap rules. Verified that 24 ordinary stations agree with the corrected 4.60 m route."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 4"
      ],
      "actual": "AimState.CommitDeadline and RouteAnsweredAt are now properties delegating to ConfirmationWindow. RedirectScenario still resolves both through GetField. LongFrame consequently dereferences a missing FieldInfo when setting CommitDeadline. The subsequent RouteAnsweredAt read has the same problem. The delayed real callback cannot complete the intended timeout observation through this path.",
      "basis": {
        "consequence": "The late and untaken reversal samples cannot establish timeout refusal, zero settlement and resumption of the outbound order. Failure in the earlier sample can also prevent the remaining samples from running.",
        "evidence": "FlightAim.cs:781,792 changes the members to properties. RedirectScenario.cs:264-275,282-295 uses field-only reflection for both. DelayedAnswer invokes LongFrame before delivering the retained callback. DirectTurnScenario.cs:176-188 orders the samples inTime, late, untaken and pending. FlightLab.Common.ps1:4331-4367 consumes their timeout observations.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-8 extraction of ConfirmationWindow changed two previously reflected fields into properties without adapting their harness consumer. The recorded regression block does not exercise this scenario.",
        "reference": "file:src/KingmakerFlight/Native/FlightAim.cs",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 requires preservation of late and untaken resumption. The candidate deterministically breaks the harness path that establishes those outcomes.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The lab can move only the pending click's deadline, retain and deliver the actual callback, read the answer time and observe both timeout variants without a reflection failure.",
      "id": "R8-F1",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 275
      },
      "priority": "P1",
      "requested_correction": "Update the diagnostic access to match the candidate's confirmation state, preserving the scoped deadline injection and untaken-request behavior. Keep the existing verifier and callback protections intact.",
      "requested_evidence": "Show a binding and readback check against the actual candidate members for both timeout variants, establishing that the injected deadline controls expiry and the answer time is readable. Preserve the existing native observations and respect exhausted-cell limits.",
      "title": "The confirmation-state extraction breaks the reversal timeout harness",
      "trigger": "A Wings pilot-off reversal reaches a delayed confirmation in the late or untaken sample and invokes LongFrame."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "BothAdaptersOpenAndDriveTheSameConfirmationWindow uses its pad flag only to change assertion text. Both iterations operate directly on an isolated window. The pre-press answer is cleared by Asked, and the late assertion already expires by elapsed time. The earlier orchestration test still applies both callback timestamps after taking the approval and supplies independent verdicts to Decide. Neither test delivers the callback through the adapter sequence or counts dispatch, roll and debit effects. The new redirect-risk assertion is useful. The timing witness now captures the native pre-edit height, but it still requires last > deliveredFrame, reads a replaceable last-render value and measures seconds at polling time. It can miss the first matching render, including one in the delivery frame.",
      "basis": {
        "consequence": "The passing tests can miss a lost or duplicated confirmation, stale approval, or side effect after expiry. The reported settling interval can omit the first eligible rendering or attribute a later frame to the edit.",
        "evidence": "HeldOfferTests.cs:161-249, HeldOffer.cs:43-77 and RouteWindow.cs:126-127 show the isolated tests. FlightAim.cs:943-951,1004,1052-1067,1137,1226-1258,2353 and FlightDestinations.cs:437-513 show the differing production sequences. RedirectScenario.cs:141-198 and FlightAim.cs:4236-4239 show the timing issue. FREEZE-2.md:948-977 reverses the adapter call sites and lists ordinary regression scenarios without the requested callback-boundary cases.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly supplied confirmation-window tests, timing changes and s17-r8a observations are the proposed resolution. Inspection shows the tests still bypass the input sequence and the revision-bound runs do not supply the missing observations.",
        "reference": "exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:964-968",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries. R46 requires the settling interval after the final input in frames and seconds. Isolated timing and verdict assertions do not establish either obligation.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Controlled tests exercise both production input paths through approval capture, route delivery, verification and disposition. The first allowed render associated with the delivered final edit is retained with its frame and timestamp.",
      "id": "R2-F7",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeldOfferTests.cs",
        "line": 206
      },
      "priority": "P1",
      "requested_correction": "Drive the production adapters or a shared production sequence that includes their input and callback handling. Exercise real event ordering and count observable outcomes. Capture the first render for the delivered edit, including same-frame rendering, and correct the coverage and call-site descriptions.",
      "requested_evidence": "Show both adapters on the second pending frame and either side of 0.5 seconds with callbacks immediately before and after the press. Demonstrate one commitment for unchanged or cheaper permitted terms, renewed approval for higher price or changed risk, and no stale reuse, duplicate action, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Include a controlled timing case that rejects the old edit and retains the first matching render. Keep exhausted native cells blocked.",
      "title": "The new window tests still bypass adapter sequencing and first-render timing remains unreliable",
      "trigger": "A moving return receives its callback just before or after a fresh confirmation, or its final input and first allowed rendering occur in the same frame."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The corrected 4.60 m distance agrees with the 24 ordinary stations, and the new measurement includes fresh planning. Its coarse control disables fine stations everywhere, including the planner's caps. Before R44 the straight sweep was coarse but planner caps already used HeadroomSampling.Between, including extra samples for any positive lift. Both new measurements produce planned courses. The 0.79\u20130.80 ms control therefore omits work performed by the former planner. The page accurately describes this as a current-build observation, leaving the requested historical comparison unresolved.",
      "basis": {
        "consequence": "The owner cannot determine how the complete routed quote's cost changed with R44. The all-coarse comparison removes existing planning expense and can overstate the added cost.",
        "evidence": "At 9450473, FloorProbe.cs:266 samples fine planner caps and Core/HeadroomSampling.cs:34-35 applies the former lift rule. The candidate's FloorProbe.cs:317,528 suppresses both cap and sweep refinement under LabCombOnly. FlightAim.cs:1162-1174 times that mode. FREEZE-2.md:232-246,957-962 distinguishes the historical cap counts from the new whole-quote measurements.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new whole-quote measurement resolves the distance inconsistency and missing planning phase. Its newly introduced control also reveals that the measured baseline excludes the pre-existing fine cap workload.",
        "reference": "exit:1,mission,evidence:source:src/KingmakerFlight/Native/FlightAim.cs:1162-1174,evidence:source:docs/evidence/s17/FREEZE-2.md:957-965",
        "related_to": []
      },
      "blocking_rationale": "R44 expressly requires reporting the quote's cost before and after. A useful all-coarse diagnostic does not model the former complete quote when the former planner already refined its caps.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The before-and-after comparison represents the applicable former and current sweep and planning workloads, or explicitly models their equivalent costs on a comparable route.",
      "id": "R2-F3",
      "location": {
        "file": "src/KingmakerFlight/Native/FloorProbe.cs",
        "line": 317
      },
      "priority": "P2",
      "requested_correction": "Retain the corrected route length, isolated sweep and all-coarse diagnostics. Supply a comparable before-R44 quote workload that accounts for the historical cap refinement and applicable planning work. Identify the modeled differences and preserve production safety checks.",
      "requested_evidence": "Provide revision-bound route distances, sweep and cap workloads, planning outcomes and elapsed complete-quote costs under the comparable policies. Retain the verified trail-only property and exploration cap counts. No weakened production candidate or repeated frozen matrix is requested.",
      "title": "The whole-quote control removes planner work that existed before R44",
      "trigger": "The owner uses the published comparison of 2.24\u20132.33 ms against 0.79\u20130.80 ms to assess R44's change in routed quote cost."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "PadDestinationInput.Unapproved is set for every fresh centered confirmation with false eligibility. PreparePad gives all such nonvertical presses the same 'still finding the route' message. A completed red refusal, including a route that exceeds the remaining movement, also has false eligibility. With a stationary completed preview there may be no further search to produce the promised price.",
      "basis": {
        "consequence": "A player following the new instruction can wait indefinitely on a completed refusal instead of correcting the destination or movement constraint. The new notice contradicts the displayed reason.",
        "evidence": "PadDestinationInput.cs:51-56 does not distinguish search from refusal. FlightPadDestinations.cs:144-165 emits the retry notice based on that boolean. AimPlan.cs:936-951 supplies completed movement refusals, FlightAim.cs:4233-4235 clears the offer on other cues, and RouteWindow.cs:129-136 prevents an already offered stationary preview from automatically requesting another route.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-8 retry notice added for R7-F1 is applied beyond the pending-search condition. The prior silent expired-search defect is fixed, while the new message creates a separate incorrect disposition for completed refusals.",
        "reference": "file:src/KingmakerFlight/Native/FlightPadDestinations.cs",
        "related_to": []
      },
      "blocking_rationale": "This changes player-facing confirmation behavior in the repaired R46 path. A completed refusal must remain distinguishable from a pending search so the player receives actionable feedback.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A fresh press on an expired searching cue receives one retry indication. A completed refusal preserves or explains its actual reason without suggesting that an inactive search will finish.",
      "id": "R8-F2",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightPadDestinations.cs",
        "line": 162
      },
      "priority": "P2",
      "requested_correction": "Distinguish the rendered searching cue from completed ineligibility when selecting pad feedback. Preserve the immediate expired-search response, the refusal's actual reason and the prohibition on stale approvals.",
      "requested_evidence": "Exercise an expired searching cue and a completed unaffordable or no-route refusal with the stick centered. Verify the appropriate feedback once per fresh press, no repetition while held, and zero order, roll or debit for both refused cases.",
      "title": "The new pad retry notice misreports completed refusals as pending searches",
      "trigger": "The pad displays a completed nonvertical refusal and the player presses A/Cross once with the stick centered."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The corrected 4.60 m workload reconciles the station counts, and the lab now times uncached complete quotes. The existing planned-course property remains verified. The new coarse control also disables the historical planner's fine cap sampling, leaving the required comparable before-R44 cost unresolved."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The shared ConfirmationWindow, corrected redirect-risk assertion and native pre-edit target capture are useful repairs. The new test still exercises identical isolated window operations for both adapter labels, without delivering callbacks through production input handling or observing side effects. The witness still excludes same-frame renders and reads a replaceable last-render record."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R7-F1",
      "rationale": "The passing expired-offer test establishes that a fresh centered press at 0.51 seconds sets Unapproved without Confirm, with no repeat on the held frame. PreparePad consumes that signal once and shows the retry message. Edits and pending commitments remain suppressed. The separate completed-refusal feedback regression is recorded as R8-F2."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r08-d4067e",
  "round": 8,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds shared confirmation timing state, answers expired searching pad presses, corrects the measured turn-sill distance and records fresh whole-quote timing. The frozen evidence supports owner items 1, 2 and 10 within their stated measured scope. Items 3\u20139 remain open, including the mixed-party shortfall and moving-controller route acquisition failure. The later supplemental runs remain separately attributed.",
    "pending_later_phase_work": [
      "S17-2 guarded save trials.",
      "S17-3 disable and recovery cells.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "Visual acceptance of marker appearance and lifetime, glide appearance and Fly-decision legibility.",
      "Physical controller experience and the documented practice-sheet checks that the guarded lab could not establish."
    ],
    "scope_reviewed": "Round-8 correction and all three pending findings. Adjacent paths inspected include mouse ground-click resolution, pad sampling and HUD feedback, preview refresh, held-offer capture, route callbacks, paused and expired verification, formation timing, redirect approval and settlement, reversal scenario sequencing and its verifier, floor sweeps, cap refinement, course planning and stage quotes. Checked the frozen matrix, supplemental evidence, amendment decisions and handoff inventory against the intermediate checkpoint.",
    "unresolved_questions": [
      "Whether a live moving-owner pending confirmation commits exactly once under the required callback timings remains unobserved in the exhausted native cell.",
      "The comparable complete pre-R44 quote cost remains unknown. R29 and Q4 are settled as option (b) under OWNER AMENDMENTS 2 and 3."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
