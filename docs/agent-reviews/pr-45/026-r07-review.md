<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r07-review part=1/1 sha256=f17582ef5b36ac309ea4c7498499963f7030e1cf25195c366ea68fd80b10a506 -->
### Codex GPT-6.3 Astra — review — round 7 — candidate `8024bbf516`

**Decision:** `changes_required` — The clearance-speed repair and revised handoff are verified. The routed cost comparison still contains an inconsistent distance, and the confirmation tests and timing witness do not establish the required input behavior. A stale pad confirmation also disappears without feedback.

Continuation for Claude

Keep the verified clearance and handoff corrections. Reconcile the turn-based sweep distance with its station counts and provide a comparable routed quote-cost measurement, identifying the work included in each timing.

For R46, preserve the rejection of stale approvals and acknowledge a fresh press that cannot be held while the preview is searching. Exercise the actual mouse and pad sequences, or shared production code that owns those sequences, with controlled callback delivery and observable order, review, roll and debit outcomes. Use the redirect approval rules, including changed risk. Bind the timing observation to delivery of the final edit and retain its first matching allowed render.

Preserve the original frozen passes and label newer results by commit. Keep exhausted native attempts blocked, preserve the guarded lab and private evidence boundary, and leave S17-2, S17-3 and S17-4 for the final checkpoint. The owner's R29(b) and Q4(b) decisions remain in force.

#### Findings

**R2-F7** · P1 · evidence_gap · blocks readiness — The confirmation tests still bypass adapter sequencing and the timer can credit the wrong render
- Location: `tests/KingmakerFlight.Tests/HeldOfferTests.cs:174`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:900-912,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:185; origin: new_evidence (The new PressFlow test and delivery-frame instrumentation are the proposed resolution of this finding. Their execution and source reveal that the callback order has no effect on the test and the timing record still cannot identify the first rendering of the final edit.)
- Consequence: A passing gate can conceal lost or duplicate confirmations, incorrect approval of changed risk, or an expired order reaching a side effect. The reported settling time can belong to the wrong height or a later rendering.
- Evidence: HeldOfferTests.cs:161-199, HeldOffer.cs:55-67, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-515 and FlightAim.cs:941-949,1050-1137,1209-1243,2336-2339 show the distinct paths. FlightHandoff.cs:194-202 and AimPlan.cs:470-488,524-531 establish the stricter redirect comparison. RedirectScenario.cs:141-202 and FlightAim.cs:4218-4225 show the timing attribution problem. FREEZE-2.md:909-917 overstates the adapter coverage and reverses the mouse and pad call sites.
- Trigger: A moving return's route callback arrives immediately before or after a fresh confirmation, or the native height edit is delayed after Ctrl has already created a return aim.
- Expected: Both adapters exercise the production press, wait, revalidation and disposition sequence. A permitted press commits once, changed terms request fresh approval, and invalidated or expired presses cannot dispatch, roll, debit or renew the hold. The timer identifies the first allowed render of the delivered final edit.
- Actual: BothAdaptersRunTheSamePressToOrderOrchestration changes only the assertion label for the pad iteration. Both callback timestamps are passed to Rendered after Take and Approve, and neither iteration delivers a route callback. The test then supplies independent verdicts to Decide. Production handles expiry in AwaitVerification, handles some mouse reviews before Commit, and uses RedirectRefusal for destination orders. The new better-chance assertion uses the less restrictive Refusal overload and expects commitment where the redirect's displayed-modifier check requests fresh approval. The timing witness also compares against a target sampled before Ctrl starts the return aim, unconditionally marks Ctrl-only delivery after waiting, excludes same-frame renderings and reads a replaceable last-render record.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires controlled adapter tests around the callback and half-second boundary. R46 requires elapsed frames and seconds after the final input. The existing helper assertions and published historical observations cannot establish those requirements.
- Requested correction: Drive both production adapter sequences or extract their stateful production orchestration for controlled tests. Deliver actual callback events on opposite sides of the press, use the destination approval rules, and observe dispatch and side-effect counts. Record delivery of the actual final input and latch the first corresponding allowed render with its frame and time. Correct the coverage claims on the evidence page.
- Requested evidence: Show both adapters on the second pending frame and either side of 0.5 seconds with callbacks before and after the press. Cover unchanged and cheaper orders, higher price, changed risk, explicit refusal, changed owner, edit, Stop, cancellation, timeout and held-button repetition. Include a timing case that rejects the old height and retains the first matching rendering, including delivery and rendering in one frame. Keep exhausted native cells blocked.

**R7-F1** · P2 · defect · blocks readiness — A pad press just outside the hold window is silently discarded
- Location: `src/KingmakerFlight/Native/FlightPadDestinations.cs:138`; acceptance: R46, Pro 1
- Basis: `requirement` — exit:1,mission,amendment:1; origin: earlier_omission (Tracing the adapter behind the new half-second test exposed an earlier omission in required behavior. R46 requires a press that cannot be held to receive immediate feedback, and OWNER AMENDMENT 1 explicitly requires testing the far side of the eligibility window. This is a player-visible failure in the current checkpoint's confirmation behavior.); continues R2-F7
- Consequence: The player cannot distinguish a discarded press from a confirmation waiting for its route. The original silent-input failure remains reachable outside the valid hold window.
- Evidence: FlightPadDestinations.cs:25-27,136-139,206, PadDestinationInput.cs:25-48,74-82, HeldOffer.cs:114-124 and GamepadFlightInput.cs:232-238 establish the complete destination input path. HeldOfferTests.cs:60 describes the player being asked again but asserts only that eligibility is false.
- Trigger: A moving flyer has shown a green offer, the route search remains unresolved for more than half a second, and the player presses A/Cross once with the stick centered and no commitment already pending.
- Expected: A fresh centered-stick confirmation during a pending search either captures an eligible offer or immediately tells the player that another confirmation is required. An expired offer never approves an order.
- Actual: When the last allowed offer is older than 0.5 seconds and the displayed cue is still searching, HeldSince returns null. PreparePad supplies false for eligibility, PadDestinationInput.Sample discards the fresh confirmation, and FlightAim receives ConfirmPressed=false. No retry message is issued. The existing static hint remains 'Choose a valid destination'.
- Why it blocks / does not: R46 requires the player to be told at once to confirm again when the press cannot be held. Rejecting a stale price is correct, but silently discarding the input leaves this requirement unmet.
- Requested correction: Retain enough information about a fresh, otherwise valid pad press during search to give immediate retry feedback when its offer is ineligible. Preserve the suppression of held-button repeats, simultaneous edits and presses during an existing commitment.
- Requested evidence: Drive an armed pad with a green offer followed by searching frames and a fresh centered-stick press just beyond 0.5 seconds. Observe one retry indication, zero orders, rolls and debits, no renewed approval, and no repeated indication while the button remains held. Verify the eligible side still commits once under unchanged terms.

**R2-F3** · P2 · evidence_gap · blocks readiness — The new routed cost record conflicts with the sweep counter and leaves the quote comparison incomplete
- Location: `docs/evidence/s17/FREEZE-2.md:904`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:900-912; origin: new_evidence (The new side-by-side measurement supplies the previously missing comparative sweep timings. Checking it against the production counter reveals an inconsistent route length and an unresolved distinction between the isolated sweep and the routed quote cost required by R44.)
- Consequence: The owner cannot reconcile the published workload with the measured stations or determine the comparable cost of obtaining the routed quote. The isolated straight-sweep timing remains useful but cannot establish the full quoted workload as published.
- Evidence: FREEZE-2.md:232-246,900-908 distinguishes the 5.21 m exploration route from the turn-based measurements. FlightAim.cs:1147-1163 and PlaytestIndoorScenario.cs:287-306 distinguish isolated sweep timing from quote timing. FloorSafety.cs:40 and FloorProbe.cs:445,460-473,479-488,507-549 bound the distance covered by 24 ordinary stations to 4.60 m and defer the reported unverified refusal.
- Trigger: The owner compares the reported turn-based 5.2 m workload with the 24 ordinary stations and the elapsed times presented as the R44 cost comparison.
- Expected: The published route distance agrees with the measured start, polyline and station counts, and the comparison makes clear which cost belongs to the complete routed quote and which belongs to an isolated sweep.
- Actual: The planned-course property now exercises the production trail and stage boundaries. The new cost record, however, associates a 5.2 m turn-based route with 24 ordinary sweep stations, also implied by 76 total minus 52 fine stations. FloorProbe counts the start and samples every horizontal segment at intervals no greater than 0.2 m. A complete 5.2 m sweep therefore needs at least 27 ordinary stations. The stated unverified-band outcome is deferred until the sweep ends. LabRouteCost records no route length and times only ten straight FloorProbe.Route calls per variant, with the default zero trail and no subsequent course planning.
- Why it blocks / does not: R44 expressly requires reporting the quote's cost before and after. The measurement must identify a consistent comparable workload. The corrected Core property satisfies the behavioral test portion of this finding.
- Requested correction: Reconcile the turn-based measurements against the retained records for 20261226T161634Z and 20261226T162846Z. Preserve the isolated fine-versus-comb timing with its correct distance and scope. Supply a controlled comparable routed quote workload for the before-and-after cost, including applicable planning work, or an equivalent explicitly identified model. Keep the safety checks and gate intact.
- Requested evidence: Provide revision-bound route distances, workload counts and elapsed costs that agree with the sweep counter, distinguishing full quote timing from component timing. Retain the recovered cap counts, exploration observations and verified trail-only course results. No weakened candidate or repeated frozen matrix is requested.

#### Prior finding assessments

- **R2-F12** — `fix_verified` — The regenerated inventory gives the held-passage and height-change mode-switch omissions their reasons, distinguishes offline coverage from the absence of passing native readings for both 40b31b8 fixes, and separates the d5b7fc2 spell-arch regression from later unshown attempts and the 3bfc1ab6 CotW pass. It preserves the frozen package identity, shorter practice sheet and private evidence boundary.
- **R2-F3** — `fix_rejected` — The planned-course property now selects with the trailed straight sweep, evaluates each flown stage with its own trail and rechecks at written height. The gate confirms 96 accepted trail-only fallback courses. The new timing comparison is useful, but the reported route length contradicts the sweep counter and the instrumentation times the isolated straight sweep only.
- **R2-F7** — `fix_rejected` — PressFlow centralizes approval selection and result classification. The new test still bypasses adapter-specific input, callback and wait sequencing, and its risk example uses a different approval mode from production redirects. The revised harness can accept the pre-edit Ctrl target and miss the first matching render. The owner's required observations remain unestablished.
- **R6-F1** — `fix_verified` — ClearanceSpeed now selects the flight's own speed when the turn budget supplies none. The straight, staged and fallback quotes and native passage plan use it while movement charging retains the original turn speed. The speed-selection test and same-route properties passed, and the prior descending-sill example is caught by the corrected trail.

#### Evidence assessment

- **Inspected:** Effective mission, all three owner amendments, repository instructions, validation policy, developer report and transcript guide, prior findings ledger and controller gate artifacts.; Clearance speed selection, budget eligibility, straight and staged sweeps, passage planning, native movement checks and the revised Core properties.; Mouse and gamepad confirmation entry points, displayed-offer capture, callback processing, path and owner continuity, approval comparison, timeout, review, commitment and preview timing.; The preserved f5477ae freeze, sanitized s17-r7a block on 3bfc1ab6, lifecycle dispositions, spell-arch outcomes and revised private handoff inventory.
- **Executed verification:** Confirmed the detached HEAD and inspected the requested 5a2186f46581bba0b7d130541c6cf9e9444dd7ad..8024bbf5169b3c4a141c20c83fdd88f617c6e7a0 repair diff. git diff --check passed.; Verified the controller's candidate-bound Test.ps1 receipt and matching log digest. The recorded gate passed 853 behavior tests, 7 build-input tests and 113 runtime-lab self-tests.; The gate log records 5,763 accepted near-end courses, including all 96 selected by the trail alone, and 6,000 accepted mid-route courses with 6,000 accepted climb-backs. The same-route recheck, uneven-floor and clearance-speed tests passed.; Independently recalculated the R6-F1 sill example. The untrailed quote peaks at approximately 1.19887 m, the written-height recheck reaches 1.20146 m, and the corrected Wings-speed trail raises the quote to 1.20903 m against the 1.20 m band.; Recounted the published frozen matrix. It contains 260 distinct launch IDs, 14 launch failures and 246 completed runs. The harness counts reconcile to 157 passes, 65 failures and 24 not shown.
- **Source inspection only:** The clearance fallback reaches the straight quote, staged flight pieces, course fallback plans and native passage plan without changing the turn-budget calculation.; The confirmation test invokes decision helpers with prepared arguments. The production adapters still own distinct sequencing and cancellation behavior.; The revised timing witness was not run in the native scenario this round. Its attribution and first-render limitations follow from the harness and product source.; The revised public inventory documents the protected handoff contents and hashes. Its private bytes could not be checked.
- **Required gaps:** A consistent, revision-bound comparison of routed quote costs before and after R44.; Controlled confirmation sequences for both adapters under OWNER AMENDMENT 1, including the actual redirect approval and expiry paths.; A timing witness for the first allowed rendering of the delivered final request, and visible feedback for an ineligible fresh pad press during search.
- **Limitations:** The read-only review did not execute builds, native runs or installation workflows. The foreground developer transcript supplies the controller gate receipt but withholds the broader session log.; The native block is available as sanitized published evidence. Its raw run folders, preflight and restoration records, and the private handoff files were unavailable for independent inspection.; Only FREEZE-2.md changed between 3bfc1ab6 and the candidate. Native observations remain attributed to their recorded commit. The static pad passage does not establish a moving pending confirmation.; The Flight-alone spell exploration arch refusal in 20261226T161234Z remains undiagnosed. The published record appropriately preserves that outcome.

#### Summary

- **Delivered behavior:** The repair restores clearance protection outside an acting turn and expands the planned-course property to cover trail-induced fallback. The handoff now accurately separates lifecycle coverage and spell-arch outcomes. The published s17-r7a block records passing turn-based sill, static pad passage and real-time scenarios on both stacks, alongside the failed and unshown arch readings. The frozen status remains items 1, 2 and 10 within their tested scope, with items 3–9 open.
- **Scope reviewed:** Round 7 repair against round 6, the four pending findings and their adjacent paths. Inspected turn-budget and flight-speed selection, clearance and course planning, quote and recheck sampling, route-cost instrumentation, mouse and pad input gates, rendered offers, callback timing, owner and route continuity, redirect approval, timeout, review and commitment, plus the frozen matrix and revised evidence and handoff inventory.
- **Pending later-phase work:** S17-2 save qualification.; S17-3 disable and recovery cells.; S17-4 controller qualification.
- **Unresolved questions:** What caused the Flight-alone spell exploration arch path-search refusal in run 20261226T161234Z remains unknown.; The documented mixed-party shortfall and moving-controller route acquisition failure remain separate open player-facing issues under OWNER AMENDMENT 1.
- **Remaining owner review:** The practice sheet's remaining manual checks, including the spell arch on Flight alone, moving controller reversal, Shift targeting, lockout transition, airborne knockout and open-sky exit.; Player-facing visual and control acceptance, and eventual release judgment. R29(b) and Q4(b) are already decided.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b342-96ce-74f3-9b70-b747e055e039`, duration 853.7s, response sha256 `4882e157f14f5ea4633d280f375295946a649cc9f8b4feb2f56a436281c40ded`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r07-6c559c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "8024bbf5169b3c4a141c20c83fdd88f617c6e7a0",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The clearance-speed repair and revised handoff are verified. The routed cost comparison still contains an inconsistent distance, and the confirmation tests and timing witness do not establish the required input behavior. A stale pad confirmation also disappears without feedback.\n\nContinuation for Claude\n\nKeep the verified clearance and handoff corrections. Reconcile the turn-based sweep distance with its station counts and provide a comparable routed quote-cost measurement, identifying the work included in each timing.\n\nFor R46, preserve the rejection of stale approvals and acknowledge a fresh press that cannot be held while the preview is searching. Exercise the actual mouse and pad sequences, or shared production code that owns those sequences, with controlled callback delivery and observable order, review, roll and debit outcomes. Use the redirect approval rules, including changed risk. Bind the timing observation to delivery of the final edit and retain its first matching allowed render.\n\nPreserve the original frozen passes and label newer results by commit. Keep exhausted native attempts blocked, preserve the guarded lab and private evidence boundary, and leave S17-2, S17-3 and S17-4 for the final checkpoint. The owner's R29(b) and Q4(b) decisions remain in force.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD and inspected the requested 5a2186f46581bba0b7d130541c6cf9e9444dd7ad..8024bbf5169b3c4a141c20c83fdd88f617c6e7a0 repair diff. git diff --check passed.",
      "Verified the controller's candidate-bound Test.ps1 receipt and matching log digest. The recorded gate passed 853 behavior tests, 7 build-input tests and 113 runtime-lab self-tests.",
      "The gate log records 5,763 accepted near-end courses, including all 96 selected by the trail alone, and 6,000 accepted mid-route courses with 6,000 accepted climb-backs. The same-route recheck, uneven-floor and clearance-speed tests passed.",
      "Independently recalculated the R6-F1 sill example. The untrailed quote peaks at approximately 1.19887 m, the written-height recheck reaches 1.20146 m, and the corrected Wings-speed trail raises the quote to 1.20903 m against the 1.20 m band.",
      "Recounted the published frozen matrix. It contains 260 distinct launch IDs, 14 launch failures and 246 completed runs. The harness counts reconcile to 157 passes, 65 failures and 24 not shown."
    ],
    "inspected": [
      "Effective mission, all three owner amendments, repository instructions, validation policy, developer report and transcript guide, prior findings ledger and controller gate artifacts.",
      "Clearance speed selection, budget eligibility, straight and staged sweeps, passage planning, native movement checks and the revised Core properties.",
      "Mouse and gamepad confirmation entry points, displayed-offer capture, callback processing, path and owner continuity, approval comparison, timeout, review, commitment and preview timing.",
      "The preserved f5477ae freeze, sanitized s17-r7a block on 3bfc1ab6, lifecycle dispositions, spell-arch outcomes and revised private handoff inventory."
    ],
    "limitations": [
      "The read-only review did not execute builds, native runs or installation workflows. The foreground developer transcript supplies the controller gate receipt but withholds the broader session log.",
      "The native block is available as sanitized published evidence. Its raw run folders, preflight and restoration records, and the private handoff files were unavailable for independent inspection.",
      "Only FREEZE-2.md changed between 3bfc1ab6 and the candidate. Native observations remain attributed to their recorded commit. The static pad passage does not establish a moving pending confirmation.",
      "The Flight-alone spell exploration arch refusal in 20261226T161234Z remains undiagnosed. The published record appropriately preserves that outcome."
    ],
    "required_gaps": [
      "A consistent, revision-bound comparison of routed quote costs before and after R44.",
      "Controlled confirmation sequences for both adapters under OWNER AMENDMENT 1, including the actual redirect approval and expiry paths.",
      "A timing witness for the first allowed rendering of the delivered final request, and visible feedback for an ineligible fresh pad press during search."
    ],
    "source_inspection_only": [
      "The clearance fallback reaches the straight quote, staged flight pieces, course fallback plans and native passage plan without changing the turn-budget calculation.",
      "The confirmation test invokes decision helpers with prepared arguments. The production adapters still own distinct sequencing and cancellation behavior.",
      "The revised timing witness was not run in the native scenario this round. Its attribution and first-render limitations follow from the harness and product source.",
      "The revised public inventory documents the protected handoff contents and hashes. Its private bytes could not be checked."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "BothAdaptersRunTheSamePressToOrderOrchestration changes only the assertion label for the pad iteration. Both callback timestamps are passed to Rendered after Take and Approve, and neither iteration delivers a route callback. The test then supplies independent verdicts to Decide. Production handles expiry in AwaitVerification, handles some mouse reviews before Commit, and uses RedirectRefusal for destination orders. The new better-chance assertion uses the less restrictive Refusal overload and expects commitment where the redirect's displayed-modifier check requests fresh approval. The timing witness also compares against a target sampled before Ctrl starts the return aim, unconditionally marks Ctrl-only delivery after waiting, excludes same-frame renderings and reads a replaceable last-render record.",
      "basis": {
        "consequence": "A passing gate can conceal lost or duplicate confirmations, incorrect approval of changed risk, or an expired order reaching a side effect. The reported settling time can belong to the wrong height or a later rendering.",
        "evidence": "HeldOfferTests.cs:161-199, HeldOffer.cs:55-67, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-515 and FlightAim.cs:941-949,1050-1137,1209-1243,2336-2339 show the distinct paths. FlightHandoff.cs:194-202 and AimPlan.cs:470-488,524-531 establish the stricter redirect comparison. RedirectScenario.cs:141-202 and FlightAim.cs:4218-4225 show the timing attribution problem. FREEZE-2.md:909-917 overstates the adapter coverage and reverses the mouse and pad call sites.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new PressFlow test and delivery-frame instrumentation are the proposed resolution of this finding. Their execution and source reveal that the callback order has no effect on the test and the timing record still cannot identify the first rendering of the final edit.",
        "reference": "exit:1,amendment:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:900-912,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:185",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires controlled adapter tests around the callback and half-second boundary. R46 requires elapsed frames and seconds after the final input. The existing helper assertions and published historical observations cannot establish those requirements.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both adapters exercise the production press, wait, revalidation and disposition sequence. A permitted press commits once, changed terms request fresh approval, and invalidated or expired presses cannot dispatch, roll, debit or renew the hold. The timer identifies the first allowed render of the delivered final edit.",
      "id": "R2-F7",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeldOfferTests.cs",
        "line": 174
      },
      "priority": "P1",
      "requested_correction": "Drive both production adapter sequences or extract their stateful production orchestration for controlled tests. Deliver actual callback events on opposite sides of the press, use the destination approval rules, and observe dispatch and side-effect counts. Record delivery of the actual final input and latch the first corresponding allowed render with its frame and time. Correct the coverage claims on the evidence page.",
      "requested_evidence": "Show both adapters on the second pending frame and either side of 0.5 seconds with callbacks before and after the press. Cover unchanged and cheaper orders, higher price, changed risk, explicit refusal, changed owner, edit, Stop, cancellation, timeout and held-button repetition. Include a timing case that rejects the old height and retains the first matching rendering, including delivery and rendering in one frame. Keep exhausted native cells blocked.",
      "title": "The confirmation tests still bypass adapter sequencing and the timer can credit the wrong render",
      "trigger": "A moving return's route callback arrives immediately before or after a fresh confirmation, or the native height edit is delayed after Ctrl has already created a return aim."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "When the last allowed offer is older than 0.5 seconds and the displayed cue is still searching, HeldSince returns null. PreparePad supplies false for eligibility, PadDestinationInput.Sample discards the fresh confirmation, and FlightAim receives ConfirmPressed=false. No retry message is issued. The existing static hint remains 'Choose a valid destination'.",
      "basis": {
        "consequence": "The player cannot distinguish a discarded press from a confirmation waiting for its route. The original silent-input failure remains reachable outside the valid hold window.",
        "evidence": "FlightPadDestinations.cs:25-27,136-139,206, PadDestinationInput.cs:25-48,74-82, HeldOffer.cs:114-124 and GamepadFlightInput.cs:232-238 establish the complete destination input path. HeldOfferTests.cs:60 describes the player being asked again but asserts only that eligibility is false.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Tracing the adapter behind the new half-second test exposed an earlier omission in required behavior. R46 requires a press that cannot be held to receive immediate feedback, and OWNER AMENDMENT 1 explicitly requires testing the far side of the eligibility window. This is a player-visible failure in the current checkpoint's confirmation behavior.",
        "reference": "exit:1,mission,amendment:1",
        "related_to": [
          "R2-F7"
        ]
      },
      "blocking_rationale": "R46 requires the player to be told at once to confirm again when the press cannot be held. Rejecting a stale price is correct, but silently discarding the input leaves this requirement unmet.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A fresh centered-stick confirmation during a pending search either captures an eligible offer or immediately tells the player that another confirmation is required. An expired offer never approves an order.",
      "id": "R7-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightPadDestinations.cs",
        "line": 138
      },
      "priority": "P2",
      "requested_correction": "Retain enough information about a fresh, otherwise valid pad press during search to give immediate retry feedback when its offer is ineligible. Preserve the suppression of held-button repeats, simultaneous edits and presses during an existing commitment.",
      "requested_evidence": "Drive an armed pad with a green offer followed by searching frames and a fresh centered-stick press just beyond 0.5 seconds. Observe one retry indication, zero orders, rolls and debits, no renewed approval, and no repeated indication while the button remains held. Verify the eligible side still commits once under unchanged terms.",
      "title": "A pad press just outside the hold window is silently discarded",
      "trigger": "A moving flyer has shown a green offer, the route search remains unresolved for more than half a second, and the player presses A/Cross once with the stick centered and no commitment already pending."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The planned-course property now exercises the production trail and stage boundaries. The new cost record, however, associates a 5.2 m turn-based route with 24 ordinary sweep stations, also implied by 76 total minus 52 fine stations. FloorProbe counts the start and samples every horizontal segment at intervals no greater than 0.2 m. A complete 5.2 m sweep therefore needs at least 27 ordinary stations. The stated unverified-band outcome is deferred until the sweep ends. LabRouteCost records no route length and times only ten straight FloorProbe.Route calls per variant, with the default zero trail and no subsequent course planning.",
      "basis": {
        "consequence": "The owner cannot reconcile the published workload with the measured stations or determine the comparable cost of obtaining the routed quote. The isolated straight-sweep timing remains useful but cannot establish the full quoted workload as published.",
        "evidence": "FREEZE-2.md:232-246,900-908 distinguishes the 5.21 m exploration route from the turn-based measurements. FlightAim.cs:1147-1163 and PlaytestIndoorScenario.cs:287-306 distinguish isolated sweep timing from quote timing. FloorSafety.cs:40 and FloorProbe.cs:445,460-473,479-488,507-549 bound the distance covered by 24 ordinary stations to 4.60 m and defer the reported unverified refusal.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new side-by-side measurement supplies the previously missing comparative sweep timings. Checking it against the production counter reveals an inconsistent route length and an unresolved distinction between the isolated sweep and the routed quote cost required by R44.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:900-912",
        "related_to": []
      },
      "blocking_rationale": "R44 expressly requires reporting the quote's cost before and after. The measurement must identify a consistent comparable workload. The corrected Core property satisfies the behavioral test portion of this finding.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The published route distance agrees with the measured start, polyline and station counts, and the comparison makes clear which cost belongs to the complete routed quote and which belongs to an isolated sweep.",
      "id": "R2-F3",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 904
      },
      "priority": "P2",
      "requested_correction": "Reconcile the turn-based measurements against the retained records for 20261226T161634Z and 20261226T162846Z. Preserve the isolated fine-versus-comb timing with its correct distance and scope. Supply a controlled comparable routed quote workload for the before-and-after cost, including applicable planning work, or an equivalent explicitly identified model. Keep the safety checks and gate intact.",
      "requested_evidence": "Provide revision-bound route distances, workload counts and elapsed costs that agree with the sweep counter, distinguishing full quote timing from component timing. Retain the recovered cap counts, exploration observations and verified trail-only course results. No weakened candidate or repeated frozen matrix is requested.",
      "title": "The new routed cost record conflicts with the sweep counter and leaves the quote comparison incomplete",
      "trigger": "The owner compares the reported turn-based 5.2 m workload with the 24 ordinary stations and the elapsed times presented as the R44 cost comparison."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F12",
      "rationale": "The regenerated inventory gives the held-passage and height-change mode-switch omissions their reasons, distinguishes offline coverage from the absence of passing native readings for both 40b31b8 fixes, and separates the d5b7fc2 spell-arch regression from later unshown attempts and the 3bfc1ab6 CotW pass. It preserves the frozen package identity, shorter practice sheet and private evidence boundary."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The planned-course property now selects with the trailed straight sweep, evaluates each flown stage with its own trail and rechecks at written height. The gate confirms 96 accepted trail-only fallback courses. The new timing comparison is useful, but the reported route length contradicts the sweep counter and the instrumentation times the isolated straight sweep only."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "PressFlow centralizes approval selection and result classification. The new test still bypasses adapter-specific input, callback and wait sequencing, and its risk example uses a different approval mode from production redirects. The revised harness can accept the pre-edit Ctrl target and miss the first matching render. The owner's required observations remain unestablished."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R6-F1",
      "rationale": "ClearanceSpeed now selects the flight's own speed when the turn budget supplies none. The straight, staged and fallback quotes and native passage plan use it while movement charging retains the original turn speed. The speed-selection test and same-route properties passed, and the prior descending-sill example is caught by the corrected trail."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r07-6c559c",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair restores clearance protection outside an acting turn and expands the planned-course property to cover trail-induced fallback. The handoff now accurately separates lifecycle coverage and spell-arch outcomes. The published s17-r7a block records passing turn-based sill, static pad passage and real-time scenarios on both stacks, alongside the failed and unshown arch readings. The frozen status remains items 1, 2 and 10 within their tested scope, with items 3\u20139 open.",
    "pending_later_phase_work": [
      "S17-2 save qualification.",
      "S17-3 disable and recovery cells.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "The practice sheet's remaining manual checks, including the spell arch on Flight alone, moving controller reversal, Shift targeting, lockout transition, airborne knockout and open-sky exit.",
      "Player-facing visual and control acceptance, and eventual release judgment. R29(b) and Q4(b) are already decided."
    ],
    "scope_reviewed": "Round 7 repair against round 6, the four pending findings and their adjacent paths. Inspected turn-budget and flight-speed selection, clearance and course planning, quote and recheck sampling, route-cost instrumentation, mouse and pad input gates, rendered offers, callback timing, owner and route continuity, redirect approval, timeout, review and commitment, plus the frozen matrix and revised evidence and handoff inventory.",
    "unresolved_questions": [
      "What caused the Flight-alone spell exploration arch path-search refusal in run 20261226T161234Z remains unknown.",
      "The documented mixed-party shortfall and moving-controller route acquisition failure remain separate open player-facing issues under OWNER AMENDMENT 1."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
