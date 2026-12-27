<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r11-review part=1/1 sha256=38870b92b116dc9b6018d69041875231a10d59978a832ee3bb406d932b94fe30 -->
### Codex GPT-6.3 Astra — review — round 11 — candidate `b5fb4e5b75`

**Decision:** `changes_required` — The extraction substantially improves confirmation coverage. Two R46 obligations remain open. A pad press can still lose its displayed approval when movement starts a search in that same poll, and the new tests cannot observe renewal of the movement hold.

## Continuation for Claude

Preserve the eligible displayed offer across the pad's same-frame preview refresh. Verify the old route, owner, price and risk before dispatch. If the press cannot be honored, give an explicit retry instruction. Add a controlled regression for that ordering.

Complete R2-F7 by exercising an actual movement review hold through the device sequences, including expiry, edits, cancellation and late answers. Distinguish a held button from another button-down event and observe the resulting effects. The existing Core extraction provides a useful boundary for these tests. Correct the coverage descriptions to match what runs.

Keep the frozen passes and subsequent native observations separate. Preserve the exhausted-cell dispositions, the lab guard, movement accounting and the owner's R29 and Q4 decisions. No additional attempt at an exhausted native cell is requested. S17-2, S17-3 and S17-4 remain later work.

#### Findings

**R2-F7** · P1 · evidence_gap · blocks readiness — The confirmation tests still cannot observe movement-hold renewal
- Location: `tests/KingmakerFlight.Tests/AimConfirmationTests.cs:135`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:171-178,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:181-191,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:374-428,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:429-453,evidence:source:docs/evidence/s17/FREEZE-2.md:1131-1181; origin: new_evidence (The newly supplied device-level tests resolve the previous callback, approval and redirect coverage problems but expose the remaining difference between their diagnostic hold counter and the production movement hold explicitly identified in round 10.)
- Consequence: The gate can still pass if a cancellation, expired verification or edit improperly extends the movement hold, or if an input held across a decision causes another action. The reported hold count cannot detect those failures.
- Evidence: AimConfirmationTests.cs:135-150,171-198,219-241,408-451. FlightAim.cs:1055-1059 counts held clicks separately from the review mechanism at 1111-1112 and 1164-1174. FlightHandoff.cs:131-151 and RouteWindow.cs:93-121 implement the movement hold. FlightPadDestinations.cs:117-119,147-156 handles actual pad cancellation. FREEZE-2.md:1156-1168 claims coverage of renewal and cancellation.
- Trigger: A moving redirect returns revised terms and holds the existing order for review. Its verification then expires, the player edits or cancels, or the confirmation button remains down through the decision.
- Expected: Both device sequences demonstrate the lifetime of the actual movement hold and observable order effects across invalidation and held input.
- Actual: The new tests exercise the production confirmation methods, but Game.Holds increments only in NoteHeld, which counts a click borrowing an earlier price. EndReview, Recheck and ReviewRedirect are empty, and OfferTerms only increments a counter. No test establishes or observes the separate RouteWindow movement hold. The edit test stops before the mouse verification answers. The pad cancellation test passes cancel directly to PadFrame, although PreparePad handles Back and returns before that call. The duplicate test supplies two button-down events, and Pending stops advancing once Dispatch sets Ended.
- Why it blocks / does not: OWNER AMENDMENT 1 expressly requires testing that expired searches, edits and cancellations cannot renew the hold, spend or roll, and checking duplicate actions while the button remains held. The isolated RouteWindow and button-gate tests do not establish those effects through the repaired sequences.
- Requested correction: Give the controlled game an observable review hold using the existing RouteWindow behavior or an equivalent faithful boundary. Drive a reviewable redirect through its next verification, expiry, edit and cancellation, including late answers. Exercise the production cancellation decisions and distinguish a held input from a fresh edge. Correct the evidence page's coverage claims.
- Requested evidence: Passing controlled tests for both devices showing an initially active review hold, its release without renewal after invalidation, and no unauthorized dispatch, roll or debit after a late callback. Show one action for a fresh press held through the decision. Keep fake effects and native observations explicitly separate.

**R11-F1** · P1 · defect · blocks readiness — A pad press on the frame a fresh search starts loses its approval
- Location: `src/KingmakerFlight/Core/AimConfirmation.cs:220`; acceptance: R46, Pro 1
- Basis: `requirement` — mission,amendment:1,exit:1; origin: earlier_omission (The extraction preserves the earlier ordering from b22c9911. This is a material omission in the same required R46 behavior because motion-triggered refresh can discard a fresh, already admitted confirmation on the transition into searching. The owner specifically requires preserving the displayed approval before replacing route data.); continues R7-F1, R9-F1
- Consequence: A player pressing A/Cross on a green offer during the refresh poll must discover that another press is necessary. The same press one rendered searching frame later can be held successfully.
- Evidence: FlightPadDestinations.cs:142-145,162-168,219-221 captures and admits the shown offer. AimConfirmation.cs:220,255-265,294-317 reads mutable display state after refreshing and decides immediately on the missing route. FlightAim.cs:1219-1234 clears QuoteShown and starts the search, and 2262-2275 reports the pending refusal. AimConfirmationTests.cs:125-132,224-233 moves the flyer before the tested searching frames, so it misses the interleaving.
- Trigger: A moving flyer has a green horizontal offer. With the stick centered, the player presses A/Cross on the poll in which the flyer has moved beyond the cached start and the old route cannot reconnect, causing an asynchronous preview refresh.
- Expected: The fresh press retains the offer displayed at admission across the refresh. Verification applies the existing route, owner, price and risk restrictions, or the player receives an explicit retry instruction if the press cannot be retained.
- Actual: PreparePad admits the press as ShownOffer. PadFrame then calls PreviewWhenStill before reading QuoteShown. When movement forces a fresh search, PreviewRouteWhenStill clears QuoteShown and the route. PadFrame consequently marks the previously displayed approval as unseen and, because this was a ShownOffer rather than a HeldOffer, immediately calls Decide on the pending quote. The refusal says the route is being found. No verification is queued and the explicit retry feedback for unapproved pad presses is bypassed.
- Why it blocks / does not: R46 requires holding the click for the normal approval decision or immediately telling the player to confirm again. The refresh path does neither, despite the previous frame displaying an eligible offer.
- Requested correction: Preserve the displayed approval and route before the preview refresh can clear them. Handle an admitted press whose route becomes pending during that poll without treating the displayed offer as unseen. Keep all handoff and approval restrictions intact.
- Requested evidence: Drive a centered-stick fresh press on an allowed rendering with PreviewWhenStill invalidating the route during that same PadFrame. Deliver matching, changed and expired answers and demonstrate one permitted dispatch or explicit retry, with no unapproved spend or roll.

**R11-F2** · P2 · defect · non-blocking — The older control-build reader throws on a null movement owner
- Location: `tools/RuntimeHarness/MovingPadScenario.cs:26`; acceptance: R46
- Basis: `follow_up` — file:tools/RuntimeHarness/MovingPadScenario.cs; origin: repair_regression (The repair introduced the field-or-property fallback. The reviewed product exposes a property, so the failure is confined to comparisons with earlier field-based products.)
- Consequence: An older comparison build can abort the reversal scenario before recording its check precisely when the missing owner is the observation of interest.
- Evidence: MovingPadScenario.cs:26-31 reads DrawnOwner through the new fallback. The f1a3cb9 control declares it as a field. RedirectScenario.cs:294 calls this reader even after the outbound move failed to start. The s17-r12c record reports a scenario error before the check, although its exact exception is unavailable.
- Trigger: ReadOrderOrigin observes an existing aim with no moving owner on a field-based product such as f1a3cb9.
- Expected: A present field whose value is null is read successfully. Property lookup is used only when the field is absent.
- Actual: The compatibility reader falls back to GetProperty when GetField(name)?.GetValue(aim) returns null. On field-based control builds DrawnOwner is a legitimate nullable field. When the flyer has no moving owner, the fallback dereferences a missing property.
- Why it blocks / does not: The reviewed candidate's property-based reader works, and the older control's scenario error is already disclosed. This compatibility defect does not invalidate the candidate's own qualifying runs.
- Requested correction: Select the reflection member by its existence before reading its value, as the redirect deadline reader already does.
- Requested evidence: A read against field-based and property-based stand-ins returns a null DrawnOwner without throwing. No additional native control run is necessary.

#### Prior finding assessments

- **R2-F7** — `fix_rejected` — The extraction now drives distinct production mouse and pad sequences, mutable preview answers, redirect approval, the retry decision and counted fake effects. Those improvements are verified. The remaining no-renewal assertion counts held clicks while the movement-hold methods are empty. The cancellation and duplicate-input cases also bypass parts of the actual device handling. OWNER AMENDMENT 1 still requires those observations.

#### Evidence assessment

- **Inspected:** Mission, all three owner amendments, repository instructions, developer report, controller transcript and receipt, prior findings ledger and the complete repair diff from b22c9911.; AimConfirmation, ConfirmationSequence, HeldOffer, RouteWindow, AimApproval, PadDestinationInput and their tests, including the native mouse, pad, route callback, recheck, cancellation, movement hold and dispatch callers.; PointerWitness substitutions and cleanup, PlayerPointer, redirect observations, moving-column and moving-pad readers, frozen results, subsequent targeted blocks and private handoff inventory.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f, exit code 0 and unchanged worktree. The supplied log's SHA-256 matches the receipt.; Confirmed 871 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passed, including all seven AimConfirmationTests.; Independently recounted 260 distinct frozen run IDs, 246 completed runs and 14 launch failures. The harness totals reconcile to 157 passes, 65 failures and 24 unshown results.; Verified by Git comparison that 4045faaa and the reviewed head differ only in the evidence page, and that the extracted product and tests match 86aa5a2f. The repair diff passes git diff --check.
- **Source inspection only:** The same-frame pad approval loss and the nullable field-reader failure are established by source paths. Neither is claimed as a newly executed native observation.; The published s17-r12e block on 4045faa records eight passing verdicts, two failures of the known inTime walk-plus-climb rule and two unshown indoor arch turns. Its product and harness source match the reviewed candidate.
- **Required gaps:** R2-F7 still lacks an observable movement-hold renewal test through both device sequences and a held-input sequence with counted effects.; The pad's first search-refresh frame can discard a fresh confirmation without retaining it for verification or explicitly requesting another press.
- **Limitations:** The read-only review did not run a build or launch the game. The foreground transcript supplies the controller's offline gate receipt. Native observations were assessed from the published records, without private run folders, raw logs or an independent replay.; The private handoff and practice sheet were unavailable directly. Their sanitized inventory, hashes and descriptions are published.; The live-owner pending-click sample remains blocked after its recorded attempts. The latest timeout scenario excludes that sample, and the stationary pad passage does not establish moving redirection.

#### Summary

- **Delivered behavior:** The production confirmation sequence is now shared with controlled tests for both devices. The scripted pointer correction covers the turn-based prediction and path-display readers. The subsequent block restores the recorded Wings harness checks on both stacks while retaining the known validator failures. Frozen owner items 1, 2 and 10 remain met within their measured scope, and items 3–9 remain open.
- **Scope reviewed:** Round 10 repair through b5fb4e5b, focused on R2-F7 and adjacent preview refresh, input admission, Ctrl-click suppression, pad Back, route generation and callbacks, redirect ownership, movement review, roll and dispatch, harness reflection, scripted pointer cleanup and evidence attribution. Checked the frozen inventory and subsequent block against the effective mission and prior dispositions.
- **Pending later-phase work:** S17-2 save trials and their guarded expansion.; S17-3 disable and recovery qualification, including lockout and teleport-pin gaps.; S17-4 controller qualification, including moving redirection and independent passage measurements.
- **Unresolved questions:** The live-owner pending-click case and moving controller reversal remain unestablished natively under the attempt limit.; The exact cause of the older s17-r12c scenario exception cannot be confirmed without its private exception record.; The new timing tests straddle 0.5 seconds, but their frame increments place the presses at approximately 0.500 and 0.533 seconds after the offer. The evidence page's exact 0.49 and 0.51 second description should be qualified.
- **Remaining owner review:** Visual quality and lifetime of markers, hover and glide appearance, and the readability of feedback.; Physical mouse and controller behavior and the remaining bounded practice-sheet checks.; Final product acceptance and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b54d-5e3e-7be1-88d0-ec92f0aa99ba`, duration 576.2s, response sha256 `68d718a3a992522188d6856f1ff7c52e783c88871ac9657a2bfd7d11763223eb`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r11-4af696`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The extraction substantially improves confirmation coverage. Two R46 obligations remain open. A pad press can still lose its displayed approval when movement starts a search in that same poll, and the new tests cannot observe renewal of the movement hold.\n\n## Continuation for Claude\n\nPreserve the eligible displayed offer across the pad's same-frame preview refresh. Verify the old route, owner, price and risk before dispatch. If the press cannot be honored, give an explicit retry instruction. Add a controlled regression for that ordering.\n\nComplete R2-F7 by exercising an actual movement review hold through the device sequences, including expiry, edits, cancellation and late answers. Distinguish a held button from another button-down event and observe the resulting effects. The existing Core extraction provides a useful boundary for these tests. Correct the coverage descriptions to match what runs.\n\nKeep the frozen passes and subsequent native observations separate. Preserve the exhausted-cell dispositions, the lab guard, movement accounting and the owner's R29 and Q4 decisions. No additional attempt at an exhausted native cell is requested. S17-2, S17-3 and S17-4 remain later work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for b5fb4e5b758bfc0066518b1868c0f3fa90c7d91f, exit code 0 and unchanged worktree. The supplied log's SHA-256 matches the receipt.",
      "Confirmed 871 behavior tests, 7 build-input checks and 113 runtime-lab self-tests passed, including all seven AimConfirmationTests.",
      "Independently recounted 260 distinct frozen run IDs, 246 completed runs and 14 launch failures. The harness totals reconcile to 157 passes, 65 failures and 24 unshown results.",
      "Verified by Git comparison that 4045faaa and the reviewed head differ only in the evidence page, and that the extracted product and tests match 86aa5a2f. The repair diff passes git diff --check."
    ],
    "inspected": [
      "Mission, all three owner amendments, repository instructions, developer report, controller transcript and receipt, prior findings ledger and the complete repair diff from b22c9911.",
      "AimConfirmation, ConfirmationSequence, HeldOffer, RouteWindow, AimApproval, PadDestinationInput and their tests, including the native mouse, pad, route callback, recheck, cancellation, movement hold and dispatch callers.",
      "PointerWitness substitutions and cleanup, PlayerPointer, redirect observations, moving-column and moving-pad readers, frozen results, subsequent targeted blocks and private handoff inventory."
    ],
    "limitations": [
      "The read-only review did not run a build or launch the game. The foreground transcript supplies the controller's offline gate receipt. Native observations were assessed from the published records, without private run folders, raw logs or an independent replay.",
      "The private handoff and practice sheet were unavailable directly. Their sanitized inventory, hashes and descriptions are published.",
      "The live-owner pending-click sample remains blocked after its recorded attempts. The latest timeout scenario excludes that sample, and the stationary pad passage does not establish moving redirection."
    ],
    "required_gaps": [
      "R2-F7 still lacks an observable movement-hold renewal test through both device sequences and a held-input sequence with counted effects.",
      "The pad's first search-refresh frame can discard a fresh confirmation without retaining it for verification or explicitly requesting another press."
    ],
    "source_inspection_only": [
      "The same-frame pad approval loss and the nullable field-reader failure are established by source paths. Neither is claimed as a newly executed native observation.",
      "The published s17-r12e block on 4045faa records eight passing verdicts, two failures of the known inTime walk-plus-climb rule and two unshown indoor arch turns. Its product and harness source match the reviewed candidate."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The new tests exercise the production confirmation methods, but Game.Holds increments only in NoteHeld, which counts a click borrowing an earlier price. EndReview, Recheck and ReviewRedirect are empty, and OfferTerms only increments a counter. No test establishes or observes the separate RouteWindow movement hold. The edit test stops before the mouse verification answers. The pad cancellation test passes cancel directly to PadFrame, although PreparePad handles Back and returns before that call. The duplicate test supplies two button-down events, and Pending stops advancing once Dispatch sets Ended.",
      "basis": {
        "consequence": "The gate can still pass if a cancellation, expired verification or edit improperly extends the movement hold, or if an input held across a decision causes another action. The reported hold count cannot detect those failures.",
        "evidence": "AimConfirmationTests.cs:135-150,171-198,219-241,408-451. FlightAim.cs:1055-1059 counts held clicks separately from the review mechanism at 1111-1112 and 1164-1174. FlightHandoff.cs:131-151 and RouteWindow.cs:93-121 implement the movement hold. FlightPadDestinations.cs:117-119,147-156 handles actual pad cancellation. FREEZE-2.md:1156-1168 claims coverage of renewal and cancellation.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly supplied device-level tests resolve the previous callback, approval and redirect coverage problems but expose the remaining difference between their diagnostic hold counter and the production movement hold explicitly identified in round 10.",
        "reference": "exit:1,amendment:1,mission,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:171-178,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:181-191,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:374-428,evidence:source:tests/KingmakerFlight.Tests/AimConfirmationTests.cs:429-453,evidence:source:docs/evidence/s17/FREEZE-2.md:1131-1181",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 expressly requires testing that expired searches, edits and cancellations cannot renew the hold, spend or roll, and checking duplicate actions while the button remains held. The isolated RouteWindow and button-gate tests do not establish those effects through the repaired sequences.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both device sequences demonstrate the lifetime of the actual movement hold and observable order effects across invalidation and held input.",
      "id": "R2-F7",
      "location": {
        "file": "tests/KingmakerFlight.Tests/AimConfirmationTests.cs",
        "line": 135
      },
      "priority": "P1",
      "requested_correction": "Give the controlled game an observable review hold using the existing RouteWindow behavior or an equivalent faithful boundary. Drive a reviewable redirect through its next verification, expiry, edit and cancellation, including late answers. Exercise the production cancellation decisions and distinguish a held input from a fresh edge. Correct the evidence page's coverage claims.",
      "requested_evidence": "Passing controlled tests for both devices showing an initially active review hold, its release without renewal after invalidation, and no unauthorized dispatch, roll or debit after a late callback. Show one action for a fresh press held through the decision. Keep fake effects and native observations explicitly separate.",
      "title": "The confirmation tests still cannot observe movement-hold renewal",
      "trigger": "A moving redirect returns revised terms and holds the existing order for review. Its verification then expires, the player edits or cancels, or the confirmation button remains down through the decision."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "PreparePad admits the press as ShownOffer. PadFrame then calls PreviewWhenStill before reading QuoteShown. When movement forces a fresh search, PreviewRouteWhenStill clears QuoteShown and the route. PadFrame consequently marks the previously displayed approval as unseen and, because this was a ShownOffer rather than a HeldOffer, immediately calls Decide on the pending quote. The refusal says the route is being found. No verification is queued and the explicit retry feedback for unapproved pad presses is bypassed.",
      "basis": {
        "consequence": "A player pressing A/Cross on a green offer during the refresh poll must discover that another press is necessary. The same press one rendered searching frame later can be held successfully.",
        "evidence": "FlightPadDestinations.cs:142-145,162-168,219-221 captures and admits the shown offer. AimConfirmation.cs:220,255-265,294-317 reads mutable display state after refreshing and decides immediately on the missing route. FlightAim.cs:1219-1234 clears QuoteShown and starts the search, and 2262-2275 reports the pending refusal. AimConfirmationTests.cs:125-132,224-233 moves the flyer before the tested searching frames, so it misses the interleaving.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The extraction preserves the earlier ordering from b22c9911. This is a material omission in the same required R46 behavior because motion-triggered refresh can discard a fresh, already admitted confirmation on the transition into searching. The owner specifically requires preserving the displayed approval before replacing route data.",
        "reference": "mission,amendment:1,exit:1",
        "related_to": [
          "R7-F1",
          "R9-F1"
        ]
      },
      "blocking_rationale": "R46 requires holding the click for the normal approval decision or immediately telling the player to confirm again. The refresh path does neither, despite the previous frame displaying an eligible offer.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The fresh press retains the offer displayed at admission across the refresh. Verification applies the existing route, owner, price and risk restrictions, or the player receives an explicit retry instruction if the press cannot be retained.",
      "id": "R11-F1",
      "location": {
        "file": "src/KingmakerFlight/Core/AimConfirmation.cs",
        "line": 220
      },
      "priority": "P1",
      "requested_correction": "Preserve the displayed approval and route before the preview refresh can clear them. Handle an admitted press whose route becomes pending during that poll without treating the displayed offer as unseen. Keep all handoff and approval restrictions intact.",
      "requested_evidence": "Drive a centered-stick fresh press on an allowed rendering with PreviewWhenStill invalidating the route during that same PadFrame. Deliver matching, changed and expired answers and demonstrate one permitted dispatch or explicit retry, with no unapproved spend or roll.",
      "title": "A pad press on the frame a fresh search starts loses its approval",
      "trigger": "A moving flyer has a green horizontal offer. With the stick centered, the player presses A/Cross on the poll in which the flyer has moved beyond the cached start and the old route cannot reconnect, causing an asynchronous preview refresh."
    },
    {
      "acceptance_ids": [
        "R46"
      ],
      "actual": "The compatibility reader falls back to GetProperty when GetField(name)?.GetValue(aim) returns null. On field-based control builds DrawnOwner is a legitimate nullable field. When the flyer has no moving owner, the fallback dereferences a missing property.",
      "basis": {
        "consequence": "An older comparison build can abort the reversal scenario before recording its check precisely when the missing owner is the observation of interest.",
        "evidence": "MovingPadScenario.cs:26-31 reads DrawnOwner through the new fallback. The f1a3cb9 control declares it as a field. RedirectScenario.cs:294 calls this reader even after the outbound move failed to start. The s17-r12c record reports a scenario error before the check, although its exact exception is unavailable.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced the field-or-property fallback. The reviewed product exposes a property, so the failure is confined to comparisons with earlier field-based products.",
        "reference": "file:tools/RuntimeHarness/MovingPadScenario.cs",
        "related_to": []
      },
      "blocking_rationale": "The reviewed candidate's property-based reader works, and the older control's scenario error is already disclosed. This compatibility defect does not invalidate the candidate's own qualifying runs.",
      "blocks_readiness": false,
      "category": "defect",
      "expected": "A present field whose value is null is read successfully. Property lookup is used only when the field is absent.",
      "id": "R11-F2",
      "location": {
        "file": "tools/RuntimeHarness/MovingPadScenario.cs",
        "line": 26
      },
      "priority": "P2",
      "requested_correction": "Select the reflection member by its existence before reading its value, as the redirect deadline reader already does.",
      "requested_evidence": "A read against field-based and property-based stand-ins returns a null DrawnOwner without throwing. No additional native control run is necessary.",
      "title": "The older control-build reader throws on a null movement owner",
      "trigger": "ReadOrderOrigin observes an existing aim with no moving owner on a field-based product such as f1a3cb9."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The extraction now drives distinct production mouse and pad sequences, mutable preview answers, redirect approval, the retry decision and counted fake effects. Those improvements are verified. The remaining no-renewal assertion counts held clicks while the movement-hold methods are empty. The cancellation and duplicate-input cases also bypass parts of the actual device handling. OWNER AMENDMENT 1 still requires those observations."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r11-4af696",
  "round": 11,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The production confirmation sequence is now shared with controlled tests for both devices. The scripted pointer correction covers the turn-based prediction and path-display readers. The subsequent block restores the recorded Wings harness checks on both stacks while retaining the known validator failures. Frozen owner items 1, 2 and 10 remain met within their measured scope, and items 3\u20139 remain open.",
    "pending_later_phase_work": [
      "S17-2 save trials and their guarded expansion.",
      "S17-3 disable and recovery qualification, including lockout and teleport-pin gaps.",
      "S17-4 controller qualification, including moving redirection and independent passage measurements."
    ],
    "remaining_owner_review": [
      "Visual quality and lifetime of markers, hover and glide appearance, and the readability of feedback.",
      "Physical mouse and controller behavior and the remaining bounded practice-sheet checks.",
      "Final product acceptance and release decisions."
    ],
    "scope_reviewed": "Round 10 repair through b5fb4e5b, focused on R2-F7 and adjacent preview refresh, input admission, Ctrl-click suppression, pad Back, route generation and callbacks, redirect ownership, movement review, roll and dispatch, harness reflection, scripted pointer cleanup and evidence attribution. Checked the frozen inventory and subsequent block against the effective mission and prior dispositions.",
    "unresolved_questions": [
      "The live-owner pending-click case and moving controller reversal remain unestablished natively under the attempt limit.",
      "The exact cause of the older s17-r12c scenario exception cannot be confirmed without its private exception record.",
      "The new timing tests straddle 0.5 seconds, but their frame increments place the presses at approximately 0.500 and 0.533 seconds after the offer. The evidence page's exact 0.49 and 0.51 second description should be qualified."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
