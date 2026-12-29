<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r09-review part=1/1 sha256=38893ace05858cfbf6f3a133492c4b75b59faf3dfebbf88962f2099536d76031 -->
### Codex GPT-6.3 Astra — review — round 9 — candidate `caf98d3624`

**Decision:** `changes_required` — R8-F1 is fixed and the clean candidate gate passed. Three gaps remain under OWNER AMENDMENT 1. The reversal verifier accepts an invalid lower committed DC, the new second-click climbing trial omits the independent geometry check, and the blocked descent's offline regression does not exercise production ownership transitions. None establishes that a player was overcharged in the recorded runs.

Continuation for Claude

Complete F2 by checking the committed reversal DC against the actual approval rules. Keep lawful cheaper prices and add a rejection that changes only DC 20 to DC 19. Complete F1's climbing evidence by applying the independent geometry bound to the second-click return and replaying the retained records. Exercise the production ownership transition in the offline descent regression so that restoring the previous unconditional loss of the tracked walk fails the test. Preserve the accepted work, historical verdicts, failed attempts, exact climbing ceiling and level-only allowance. Keep the arch blocked after its two attempts. Run the clean controller gate and follow the amendment's bounded isolated validation and private-package requirements if product source changes. Leave #46 in draft.

#### Findings

**R9-F1** · P2 · defect · blocks readiness — The reversal verifier accepts an invalid lower committed DC
- Location: `scripts/runtime/FlightLab.Common.ps1:4844`; acceptance: F2, D1
- Basis: `requirement` — amendment:1; origin: scope_change (OWNER AMENDMENT 1 added F2's requirement to validate the committed DC against the last confirmed offer and reject contradictory event-only mutations. This defect is in the new committed-terms check.)
- Consequence: A reversal can qualify with an impossible or unapproved committed check despite the correct preview, roll count and fee. This leaves a false positive in the evidence the owner explicitly requested to repair.
- Evidence: FlightLab.Common.ps1 lines 4197-4199 and 4843-4845 accept the lower value. Lines 4859-4862 enforce DC 20 only on the preview. AimPlan.cs lines 479-491 and 527-534 retain CheckDc when rebasing a cheaper redirect. Maneuverability.cs lines 69-75 define DC 20 for a reversal. The mutations at Test-RuntimeLab.ps1 lines 3708-3718 cover harder, absent and malformed DCs but omit a lower numeric one.
- Trigger: Change only reverse.handoffEvents[1] in the pilot-on positive fixture from dc=20 to dc=19, leaving the preview at 20, the full 3.048 m reversal fee and one roll.
- Expected: The matching pilot-on reversal commitment carries the approved DC 20 and one roll. Pilot-off carries explicit none and zero rolls. A lawful reduction in cost remains possible without changing the approved check.
- Actual: The verifier accepts any numeric committed DC from 0 through the preview DC when one roll is recorded. The later DC 20 assertion reads the preview field. An otherwise unchanged pilot-on fixture with commit dc=19 therefore passes.
- Why it blocks / does not: The committed reversal check is an explicit F2 acceptance condition. Counting one roll does not establish that the recorded check was valid for this reversal.
- Requested correction: Validate the committed DC against the actual approval and reversal rules. Retain the cheaper-cost allowance and existing rounding rules. Correct the evidence paragraph that currently describes any lower DC as lawful.
- Requested evidence: Starting with the valid pilot-on fixture at Test-RuntimeLab.ps1 lines 3595-3604, change only the event's dc=20 to dc=19 and require rejection. Show the untouched controls and cheaper same-DC commitment still pass, and preserve the retained-record replay results.

**R9-F2** · P2 · defect · blocks readiness — The new second-click climbing trial can pass with excessive handoff travel
- Location: `scripts/runtime/FlightLab.Common.ps1:4099`; acceptance: F1, F2, D2
- Basis: `requirement` — amendment:1,mission; origin: scope_change (OWNER AMENDMENT 1 introduced the second-click handoff trial and expressly retained the independent climbing geometry check. The omission is in that new verifier. The original standard native-return check remains intact.)
- Consequence: The new climbing handoff can receive a clean verifier result when excess native movement is hidden by a reduced remaining climb debit. The original mission specifically identifies this failure mode.
- Evidence: FlightLab.Common.ps1 lines 4085-4100 omit the independent in-time geometry predicate present at line 4802 for the equivalent standard native return. RedirectScenario.cs lines 527-529 record walk and debit independently. The valid second.inTime fixture at Test-RuntimeLab.ps1 lines 3512-3543 has a 0.5 m start, 1.5 m target, 4.05 m approved and committed price and 4.05 m debit. Setting only returnWalk to 2.52 produces 2.52 + 2 - 4.05 = 0.47 m while leaving every evaluated success predicate unchanged.
- Trigger: Use the passing second.inTime fixture with returnWalk=2.52, approved=4.05, committed cost=4.05 and charged=4.05.
- Expected: For the 0.5 m to 1.5 m second-click climbing return, independently require absolute native walk plus 2 m minus displayed revised quote to be at most 0.2 m, alongside the separate commitment-based debit check. Establish that the accepted return occurred before the old endpoint.
- Actual: Get-WalkOwnerProblems reads returnWalk but uses it only for expiry. Its in-time branch checks the final height against the row's own target and the debit against the commitment. A 0.47 m discrepancy between walk plus 2 m and the displayed quote passes the new second-click verifier.
- Why it blocks / does not: D2 requires the separate 0.2 m geometry bound even when the total reconciles. The published second-click results currently give commitment and charge alone.
- Requested correction: Apply the existing climbing geometry and applicable setup checks to the equivalent second-click trial, including the requested height change and remaining distance to the old endpoint. Keep the separate descent geometry and level allowance scoped to their own cases.
- Requested evidence: Add a rejection changing only second.inTime.returnWalk to 2.52 in the existing 4.05 m control and retain the untouched passing row. Replay the retained second-click samples on both stacks and report the measured geometry differences and verdicts separately from the debits.

**R9-F3** · P2 · evidence_gap · blocks readiness — The blocked descent's fallback test does not exercise production ownership transitions
- Location: `tests/KingmakerFlight.Tests/NativeWalkOwnershipTests.cs:13`; acceptance: F1
- Basis: `required_evidence` — amendment:1; origin: scope_change (OWNER AMENDMENT 1 explicitly requires a regression exercising the same ownership transitions when the native arch cannot be arranged. Both attempts were blocked, making this fallback the required evidence for the newly corrected path.)
- Consequence: The only fallback regression would remain green if RetireCourse again discarded the tracked player walk during internal descent. The resumed walk could lose its moving-owner status without any exercised test detecting the regression.
- Evidence: NativeWalkOwnership.cs defines KeepsOnRetire(adaptingSameWalk) as the identity function. NativeWalkOwnershipTests.cs lines 12-16 assign their own tracked string from literal true and false inputs. FlightDestinations.cs line 514 performs the actual field mutation. Test-RuntimeLab.ps1 lines 3536-3539 manufacture the post-descent state. WalkOwnerScenario.cs lines 60-69 correctly records both native descent cells as blocked.
- Trigger: Restore the former same-unit unconditional nativeWalk clear in RetireCourse while leaving the new helper defined. Both new ownership behavior tests and the synthetic walk-owner verifier fixtures still pass by inspection.
- Expected: A regression drives the production ownership transition from a tracked player walk through internal descent, continued eligibility after resumption and retirement by the accepted replacement. Invalidated walks must lose ownership.
- Actual: The offline test implements retention and clearing itself using a local string. The production helper it calls returns its Boolean argument unchanged. The PowerShell fixtures supply sameWalk and trackedAfter as synthetic facts. Neither exercises the production transition that the blocked arch trial was meant to cover.
- Why it blocks / does not: The source change appears narrowly scoped and the two-attempt limit was respected. The required fallback still needs to exercise the behavior that can lose the walk.
- Requested correction: Exercise the production retention and invalidation path with controlled command identities and state. A game-free production transition used by the adapter is one option. Keep native arch coverage explicitly unobserved and respect the existing attempt limit.
- Requested evidence: Show a regression that fails under the former unconditional drop, retains the same valid walk through descent and resumption, and clears it on genuine replacement or invalidation. Include Stop and landing controls and the clean controller gate result. No further arch attempt is requested.

#### Prior finding assessments

- **R8-F1** — `fix_verified` — docs/evidence/s18/README.md lines 150-159 now distinguish the start-to-finish FlightSpentSeconds difference from positive game cooldown changes between sampled frames. The paragraph accurately separates the redirect and cancel mutations at Test-RuntimeLab.ps1 lines 3315-3319. The handoff account also identifies 0.47 m as walk plus 2 m minus quote and preserves the controlled +0.020 m and -0.032 m observations, as requested in OWNER AMENDMENT 1.

#### Evidence assessment

- **Inspected:** The original mission, OWNER AMENDMENT 1, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, controller report, transcript guide, gate receipt and log, and prior findings ledger.; The complete 40-file feature change from 33091eee, including the ten-file correction since 14318609, the affected callers, offline tests, harness, movement verifiers and sanitized evidence register.; The recorded reproduction, retained-record replay, s18-p1a, s18-p1b and s18-p2a results, build identities, restoration and reservation statements, private package and practice-sheet receipts.
- **Executed verification:** Confirmed HEAD caf98d3624994244cf55bcc966ae436bc6579c16 and merge base 33091eee5f2f5d319ae809083bd2c186b984163c. The feature diff passed git diff --check.; Verified controller gate receipt d0d471bc585f43219d1bfa47d7d8b351 against this candidate and the recorded log SHA-256 3f86c6e6df599eef918e5d67da5bcd4a3ca8cf0f65a3a6101fade4087a48a542. scripts/Test.ps1 exited 0 with an unchanged worktree, 887/887 behavior tests, 7/7 build-input checks and 115/115 runtime-lab self-tests.; Confirmed that product source is unchanged from b88e8ade and that only docs/evidence/s18/README.md differs between the recorded native qualification head 395d6f9a and this candidate.
- **Source inspection only:** Traced the direct and aimed climb confirmation, maneuver failure and cross-mode lockout paths, controller movement and stopping-step handling, formation replacement and interruption behavior.; Traced GroundClickPrefix/Postfix, NativeWalk.Current, MovingOwner, NoteForeignCall, HoldFor, BeginVertical, RetireCourse, polling and flight-release cleanup.; Compared AimApproval.RedirectRefusal and maneuver DC rules with the commit-event parser and reversal verifier. Derived the DC 19 and 0.47 m geometry counterexamples from the passing fixtures.; Compared the corrected sampling description with ChargeSampler and the separate redirect and cancel mutations.
- **Required gaps:** Reject an invalid lower committed reversal DC while preserving lawful cheaper revalidation.; Enforce and report the independent climbing geometry bound in the new second-click return trial.; Provide a regression covering the production walk-ownership transitions across an internal descent and subsequent replacement.
- **Limitations:** The review was read-only. I did not rerun builds, tests, native workflows or the proposed counterexample mutations.; The foreground tool transcript, private raw captures, retained replay inputs, gameplay clips, ZIP, practice sheet and remote publication state were unavailable for independent inspection. Native outcomes and restoration are assessed from the sanitized register.; The second-click observations show A continuing in the tested setup. A distinct accepted B was not observed. LastGroundClick is a shared diagnostic string and cannot independently establish a fresh handler invocation for B.; The automatic descent at Vordakai's arch remains unobserved after two blocked attempts. The Flight-alone sill trial and paused paid-controller trial also retain their documented limitations.

#### Summary

- **Delivered behavior:** The candidate preserves the accepted climb, lockout, moving-stick and individual formation work. It adds committed-price checks, rejects the specified contradictory price fixtures, and preserves the tracked native walk during an internal descent in source. The sanitized register reports four successful turn variants on both stacks with DLL 7972a9b8, the second click keeping A in the observed setup, successful passage-off controls and clean restoration. The remaining findings concern verification coverage and do not demonstrate an actual overcharge.
- **Scope reviewed:** Reviewed the full Sprint 18 feature diff and OWNER AMENDMENT 1 correction. Adjacent paths included direct keyboard, panel and aimed confirmations, pilot failure recording and mode transitions, controller preview and movement ticks, formation selection and command interruption, GroundClickPrefix/Postfix, NativeWalk.Current, MovingOwner, HoldFor, BeginVertical, RetireCourse, Stop and flight-release cleanup, AimApproval, maneuver pricing, delayed route replies, handoff sampling, gate predicates, negative fixtures and evidence attribution.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether a distinct second plain click can become current in another supported configuration remains unobserved. The recorded target-build attempts kept A.; The automatic arch descent remains natively unobserved. The Flight-alone sill, paid-controller pause, strict formation check and separate 0.93 m formation miss retain their documented dispositions.; Carry forward the named moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, physical controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.; The five-foot-step mode-switch comparison and same-direction forced stopping tick remain conditional risks under OWNER AMENDMENT 1.
- **Remaining owner review:** Hands-on flight controls, physical controller delivery, visual acceptance and the private candidate practice session.; Final decisions about draft #46, merge and release qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 1, sha256 `d6a8922045a21c8be2ed9810d3844a1cf6c06f9d1c2def753d407f13a234cd9c`.

Codex CLI `0.179.0`, thread `01a2bed6-d23a-76f0-9b66-0052e09435d6`, duration 477.2s, response sha256 `fce3d10750e8d7e947e9aaf5fb7744c8ddac303724ce38f206144f9d86650167`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r09-4c43ee`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "caf98d3624994244cf55bcc966ae436bc6579c16",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "R8-F1 is fixed and the clean candidate gate passed. Three gaps remain under OWNER AMENDMENT 1. The reversal verifier accepts an invalid lower committed DC, the new second-click climbing trial omits the independent geometry check, and the blocked descent's offline regression does not exercise production ownership transitions. None establishes that a player was overcharged in the recorded runs.\n\nContinuation for Claude\n\nComplete F2 by checking the committed reversal DC against the actual approval rules. Keep lawful cheaper prices and add a rejection that changes only DC 20 to DC 19. Complete F1's climbing evidence by applying the independent geometry bound to the second-click return and replaying the retained records. Exercise the production ownership transition in the offline descent regression so that restoring the previous unconditional loss of the tracked walk fails the test. Preserve the accepted work, historical verdicts, failed attempts, exact climbing ceiling and level-only allowance. Keep the arch blocked after its two attempts. Run the clean controller gate and follow the amendment's bounded isolated validation and private-package requirements if product source changes. Leave #46 in draft.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD caf98d3624994244cf55bcc966ae436bc6579c16 and merge base 33091eee5f2f5d319ae809083bd2c186b984163c. The feature diff passed git diff --check.",
      "Verified controller gate receipt d0d471bc585f43219d1bfa47d7d8b351 against this candidate and the recorded log SHA-256 3f86c6e6df599eef918e5d67da5bcd4a3ca8cf0f65a3a6101fade4087a48a542. scripts/Test.ps1 exited 0 with an unchanged worktree, 887/887 behavior tests, 7/7 build-input checks and 115/115 runtime-lab self-tests.",
      "Confirmed that product source is unchanged from b88e8ade and that only docs/evidence/s18/README.md differs between the recorded native qualification head 395d6f9a and this candidate."
    ],
    "inspected": [
      "The original mission, OWNER AMENDMENT 1, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, controller report, transcript guide, gate receipt and log, and prior findings ledger.",
      "The complete 40-file feature change from 33091eee, including the ten-file correction since 14318609, the affected callers, offline tests, harness, movement verifiers and sanitized evidence register.",
      "The recorded reproduction, retained-record replay, s18-p1a, s18-p1b and s18-p2a results, build identities, restoration and reservation statements, private package and practice-sheet receipts."
    ],
    "limitations": [
      "The review was read-only. I did not rerun builds, tests, native workflows or the proposed counterexample mutations.",
      "The foreground tool transcript, private raw captures, retained replay inputs, gameplay clips, ZIP, practice sheet and remote publication state were unavailable for independent inspection. Native outcomes and restoration are assessed from the sanitized register.",
      "The second-click observations show A continuing in the tested setup. A distinct accepted B was not observed. LastGroundClick is a shared diagnostic string and cannot independently establish a fresh handler invocation for B.",
      "The automatic descent at Vordakai's arch remains unobserved after two blocked attempts. The Flight-alone sill trial and paused paid-controller trial also retain their documented limitations."
    ],
    "required_gaps": [
      "Reject an invalid lower committed reversal DC while preserving lawful cheaper revalidation.",
      "Enforce and report the independent climbing geometry bound in the new second-click return trial.",
      "Provide a regression covering the production walk-ownership transitions across an internal descent and subsequent replacement."
    ],
    "source_inspection_only": [
      "Traced the direct and aimed climb confirmation, maneuver failure and cross-mode lockout paths, controller movement and stopping-step handling, formation replacement and interruption behavior.",
      "Traced GroundClickPrefix/Postfix, NativeWalk.Current, MovingOwner, NoteForeignCall, HoldFor, BeginVertical, RetireCourse, polling and flight-release cleanup.",
      "Compared AimApproval.RedirectRefusal and maneuver DC rules with the commit-event parser and reversal verifier. Derived the DC 19 and 0.47 m geometry counterexamples from the passing fixtures.",
      "Compared the corrected sampling description with ChargeSampler and the separate redirect and cancel mutations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "F2",
        "D1"
      ],
      "actual": "The verifier accepts any numeric committed DC from 0 through the preview DC when one roll is recorded. The later DC 20 assertion reads the preview field. An otherwise unchanged pilot-on fixture with commit dc=19 therefore passes.",
      "basis": {
        "consequence": "A reversal can qualify with an impossible or unapproved committed check despite the correct preview, roll count and fee. This leaves a false positive in the evidence the owner explicitly requested to repair.",
        "evidence": "FlightLab.Common.ps1 lines 4197-4199 and 4843-4845 accept the lower value. Lines 4859-4862 enforce DC 20 only on the preview. AimPlan.cs lines 479-491 and 527-534 retain CheckDc when rebasing a cheaper redirect. Maneuverability.cs lines 69-75 define DC 20 for a reversal. The mutations at Test-RuntimeLab.ps1 lines 3708-3718 cover harder, absent and malformed DCs but omit a lower numeric one.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 added F2's requirement to validate the committed DC against the last confirmed offer and reject contradictory event-only mutations. This defect is in the new committed-terms check.",
        "reference": "amendment:1",
        "related_to": []
      },
      "blocking_rationale": "The committed reversal check is an explicit F2 acceptance condition. Counting one roll does not establish that the recorded check was valid for this reversal.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The matching pilot-on reversal commitment carries the approved DC 20 and one roll. Pilot-off carries explicit none and zero rolls. A lawful reduction in cost remains possible without changing the approved check.",
      "id": "R9-F1",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4844
      },
      "priority": "P2",
      "requested_correction": "Validate the committed DC against the actual approval and reversal rules. Retain the cheaper-cost allowance and existing rounding rules. Correct the evidence paragraph that currently describes any lower DC as lawful.",
      "requested_evidence": "Starting with the valid pilot-on fixture at Test-RuntimeLab.ps1 lines 3595-3604, change only the event's dc=20 to dc=19 and require rejection. Show the untouched controls and cheaper same-DC commitment still pass, and preserve the retained-record replay results.",
      "title": "The reversal verifier accepts an invalid lower committed DC",
      "trigger": "Change only reverse.handoffEvents[1] in the pilot-on positive fixture from dc=20 to dc=19, leaving the preview at 20, the full 3.048 m reversal fee and one roll."
    },
    {
      "acceptance_ids": [
        "F1",
        "F2",
        "D2"
      ],
      "actual": "Get-WalkOwnerProblems reads returnWalk but uses it only for expiry. Its in-time branch checks the final height against the row's own target and the debit against the commitment. A 0.47 m discrepancy between walk plus 2 m and the displayed quote passes the new second-click verifier.",
      "basis": {
        "consequence": "The new climbing handoff can receive a clean verifier result when excess native movement is hidden by a reduced remaining climb debit. The original mission specifically identifies this failure mode.",
        "evidence": "FlightLab.Common.ps1 lines 4085-4100 omit the independent in-time geometry predicate present at line 4802 for the equivalent standard native return. RedirectScenario.cs lines 527-529 record walk and debit independently. The valid second.inTime fixture at Test-RuntimeLab.ps1 lines 3512-3543 has a 0.5 m start, 1.5 m target, 4.05 m approved and committed price and 4.05 m debit. Setting only returnWalk to 2.52 produces 2.52 + 2 - 4.05 = 0.47 m while leaving every evaluated success predicate unchanged.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 introduced the second-click handoff trial and expressly retained the independent climbing geometry check. The omission is in that new verifier. The original standard native-return check remains intact.",
        "reference": "amendment:1,mission",
        "related_to": []
      },
      "blocking_rationale": "D2 requires the separate 0.2 m geometry bound even when the total reconciles. The published second-click results currently give commitment and charge alone.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "For the 0.5 m to 1.5 m second-click climbing return, independently require absolute native walk plus 2 m minus displayed revised quote to be at most 0.2 m, alongside the separate commitment-based debit check. Establish that the accepted return occurred before the old endpoint.",
      "id": "R9-F2",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4099
      },
      "priority": "P2",
      "requested_correction": "Apply the existing climbing geometry and applicable setup checks to the equivalent second-click trial, including the requested height change and remaining distance to the old endpoint. Keep the separate descent geometry and level allowance scoped to their own cases.",
      "requested_evidence": "Add a rejection changing only second.inTime.returnWalk to 2.52 in the existing 4.05 m control and retain the untouched passing row. Replay the retained second-click samples on both stacks and report the measured geometry differences and verdicts separately from the debits.",
      "title": "The new second-click climbing trial can pass with excessive handoff travel",
      "trigger": "Use the passing second.inTime fixture with returnWalk=2.52, approved=4.05, committed cost=4.05 and charged=4.05."
    },
    {
      "acceptance_ids": [
        "F1"
      ],
      "actual": "The offline test implements retention and clearing itself using a local string. The production helper it calls returns its Boolean argument unchanged. The PowerShell fixtures supply sameWalk and trackedAfter as synthetic facts. Neither exercises the production transition that the blocked arch trial was meant to cover.",
      "basis": {
        "consequence": "The only fallback regression would remain green if RetireCourse again discarded the tracked player walk during internal descent. The resumed walk could lose its moving-owner status without any exercised test detecting the regression.",
        "evidence": "NativeWalkOwnership.cs defines KeepsOnRetire(adaptingSameWalk) as the identity function. NativeWalkOwnershipTests.cs lines 12-16 assign their own tracked string from literal true and false inputs. FlightDestinations.cs line 514 performs the actual field mutation. Test-RuntimeLab.ps1 lines 3536-3539 manufacture the post-descent state. WalkOwnerScenario.cs lines 60-69 correctly records both native descent cells as blocked.",
        "kind": "required_evidence",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 explicitly requires a regression exercising the same ownership transitions when the native arch cannot be arranged. Both attempts were blocked, making this fallback the required evidence for the newly corrected path.",
        "reference": "amendment:1",
        "related_to": []
      },
      "blocking_rationale": "The source change appears narrowly scoped and the two-attempt limit was respected. The required fallback still needs to exercise the behavior that can lose the walk.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A regression drives the production ownership transition from a tracked player walk through internal descent, continued eligibility after resumption and retirement by the accepted replacement. Invalidated walks must lose ownership.",
      "id": "R9-F3",
      "location": {
        "file": "tests/KingmakerFlight.Tests/NativeWalkOwnershipTests.cs",
        "line": 13
      },
      "priority": "P2",
      "requested_correction": "Exercise the production retention and invalidation path with controlled command identities and state. A game-free production transition used by the adapter is one option. Keep native arch coverage explicitly unobserved and respect the existing attempt limit.",
      "requested_evidence": "Show a regression that fails under the former unconditional drop, retains the same valid walk through descent and resumption, and clears it on genuine replacement or invalidation. Include Stop and landing controls and the clean controller gate result. No further arch attempt is requested.",
      "title": "The blocked descent's fallback test does not exercise production ownership transitions",
      "trigger": "Restore the former same-unit unconditional nativeWalk clear in RetireCourse while leaving the new helper defined. Both new ownership behavior tests and the synthetic walk-owner verifier fixtures still pass by inspection."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "docs/evidence/s18/README.md lines 150-159 now distinguish the start-to-finish FlightSpentSeconds difference from positive game cooldown changes between sampled frames. The paragraph accurately separates the redirect and cancel mutations at Test-RuntimeLab.ps1 lines 3315-3319. The handoff account also identifies 0.47 m as walk plus 2 m minus quote and preserves the controlled +0.020 m and -0.032 m observations, as requested in OWNER AMENDMENT 1."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r09-4c43ee",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the accepted climb, lockout, moving-stick and individual formation work. It adds committed-price checks, rejects the specified contradictory price fixtures, and preserves the tracked native walk during an internal descent in source. The sanitized register reports four successful turn variants on both stacks with DLL 7972a9b8, the second click keeping A in the observed setup, successful passage-off controls and clean restoration. The remaining findings concern verification coverage and do not demonstrate an actual overcharge.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on flight controls, physical controller delivery, visual acceptance and the private candidate practice session.",
      "Final decisions about draft #46, merge and release qualification."
    ],
    "scope_reviewed": "Reviewed the full Sprint 18 feature diff and OWNER AMENDMENT 1 correction. Adjacent paths included direct keyboard, panel and aimed confirmations, pilot failure recording and mode transitions, controller preview and movement ticks, formation selection and command interruption, GroundClickPrefix/Postfix, NativeWalk.Current, MovingOwner, HoldFor, BeginVertical, RetireCourse, Stop and flight-release cleanup, AimApproval, maneuver pricing, delayed route replies, handoff sampling, gate predicates, negative fixtures and evidence attribution.",
    "unresolved_questions": [
      "Whether a distinct second plain click can become current in another supported configuration remains unobserved. The recorded target-build attempts kept A.",
      "The automatic arch descent remains natively unobserved. The Flight-alone sill, paid-controller pause, strict formation check and separate 0.93 m formation miss retain their documented dispositions.",
      "Carry forward the named moving and spent Acid Splash controls, outdoor gathering, Call of the Wild Shift, physical controller doorway traversal, real-time cancellation after disable and saving during the grounded passage walk.",
      "The five-foot-step mode-switch comparison and same-direction forced stopping tick remain conditional risks under OWNER AMENDMENT 1."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
