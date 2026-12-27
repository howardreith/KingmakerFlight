<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r14-review part=1/1 sha256=7dceb36bbd7a74453bd33fdcb4442c42c48ce72e05111f4c62b60afff956b58a -->
### Codex GPT-6.3 Astra — review — round 14 — candidate `a6b4166b07`

**Decision:** `changes_required` — Four of the seven repairs are verified. The paced-disable and controller-passage verdicts still admit false positives, and the claimed different-floor save replay lacks independently inspectable observations.

Continuation for Claude
Preserve the verified repairs and all recorded attempts. For R13-F2, establish the interrupted command's termination independently of subsequent party AI movement. For R13-F3, test the actual passage predicate and require evidence that identifies the intended doorway. For R13-F4, reconcile the retained teleport writer and reader observations and publish the sanitized measurements. Where the existing records cannot establish a required observation, narrow the claim and retain the blocked or unshown disposition. Use offline tests and retained evidence without exceeding the two-attempt limit. Keep the lab protections, original frozen passes, owner decisions, version, defaults and draft status intact.

#### Findings

**R13-F2** · P1 · evidence_gap · blocks readiness — Later AI movement can conceal continuation of the disabled order
- Location: `tools/RuntimeHarness/DisableVerdicts.cs:49`; acceptance: S17-3, OWNER AMENDMENT 1
- Basis: `required_evidence` — amendment:1,exit:1,exit:2,evidence:source:tools/RuntimeHarness/DisableVerdicts.cs:45-57,evidence:source:tools/RuntimeHarness/DisableRecoveryScenario.cs:69-74; origin: new_evidence (The revised predicate and the newly observed AI attack expose a remaining cancellation ambiguity in the original disable obligation.)
- Consequence: An order can continue after disable, finish near its destination and then be replaced by an AI attack moving away. The verdict can credit cancellation despite the prohibited later movement.
- Evidence: DisableRecoveryScenario.cs:75-101 samples heights during landing, then takes a command snapshot and two positions. DisableVerdicts.cs:49-57 only checks net progress. Using HarnessVerdictTests.cs:42-51 with order (-2,0), disable (-0.5,0), rest (-1.9,0), end (-0.4,2.3) and UnitAttack gives 1.4 m progress by rest, yet the judged disabled movement is zero and onward is approximately -1.302 m. FREEZE-2.md:1446-1450 establishes that subsequent AI movement occurs in this cell. FlightAim.cs:3913-3923 clears tracking even after an interruption exception.
- Trigger: The paced move continues after disabling, ends or is replaced before the command snapshot, and the party AI subsequently moves the character away from the original destination.
- Expected: Verify that the particular paced move is interrupted and performs no further actions, while allowing separately identified game commands to act. Preserve the override and recovery checks.
- Actual: PacedOrder replaces the recorded disabled movement with net progress from atRest to endDisabled. Its other progress check compares atDisable directly with endDisabled. Neither check requires the flyer to have stayed short of the order during the intervening period. Commands are sampled once after landing and the additional wait, and the interrupted command's identity and termination are never checked.
- Why it blocks / does not: OWNER AMENDMENT 1 requires evidence of absence of later actions. The newly credited paced-order passes establish override removal and recovery but cannot establish that absence.
- Requested correction: Bind cancellation evidence to the interrupted move or observe its progress and command state across the relevant interval. Prevent later AI movement from erasing earlier progress. Retain the verified pin and recovery checks. Qualify the paced-order claim if the retained records cannot establish cancellation.
- Requested evidence: An offline case in which the order continues toward its destination before an unrelated attack moves away must fail. A genuinely interrupted move followed by the attack should pass. Show the corresponding retained command or interval evidence on each stack, or record cancellation as unshown without another exhausted attempt.

**R13-F3** · P2 · evidence_gap · blocks readiness — Controller passage tests a different doorway rule from the runtime verdict
- Location: `tools/RuntimeHarness/PadPassageScenario.cs:135`; acceptance: S17-4, OWNER AMENDMENT 1
- Basis: `required_evidence` — amendment:1,exit:1,exit:2,evidence:source:tools/RuntimeHarness/DoorwayCrossing.cs:37-51,evidence:source:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:80-94,evidence:source:docs/evidence/s17/FREEZE-2.md:1418-1438; origin: new_evidence (The second repair replaced the bounded crossing test after the estimated doorway point proved inaccurate. Its replacement separates the overhead observation from the crossing, leaving the original doorway-identification obligation unresolved.)
- Consequence: A detour past a different opening or another low obstruction can qualify as the intended doorway traversal. The passing negative test does not protect the runtime verdict against this case.
- Evidence: PadPassageScenario.cs:124-135,154 uses crossed && lintel. DoorwayCrossing.cs:37-53 calculates the lateral offset and separately implements the bounded test. UnderLowLintel at lines 60-65 has no location or crossing input. HarnessVerdictTests.cs:88-96 tests those helpers separately. Its detour crosses 3 m from the doorway and fails ThroughTheDoorway, but the runtime expression accepts that path with a grounded 1.1 m overhead elsewhere. FREEZE-2.md:1433-1457 correctly reports that neither native attempt established the doorway.
- Trigger: The flyer reaches the back room by a path crossing the estimated dividing line away from the intended opening and encounters a low overhead on another part of the walk.
- Expected: The runtime verdict and offline tests use the same crossing rule, which identifies traversal of the intended opening independently of the destination and unrelated overheads.
- Actual: The final scenario sets throughDoorway from lateral.HasValue and UnderLowLintel. This accepts a crossing anywhere along an infinite line together with any low overhead encountered while grounded anywhere on the path. The offline bypass test calls ThroughTheDoorway, which enforces a lateral bound and is no longer called by the scenario.
- Why it blocks / does not: The owner explicitly requires traversal of the intended doorway. The blocked native disposition is appropriate, but the repaired acceptance predicate can still certify a bypass and the submitted negative test exercises a different rule.
- Requested correction: Associate the crossing with a supported location or observation of the intended doorway. Keep the result unshown when that identification is unavailable. Exercise the actual combined runtime predicate in the offline tests. Preserve the independent cursor and final-error measurements and the exhausted native status.
- Requested evidence: Show the shared verdict rejecting a path around the opening even with a low grounded overhead elsewhere, a cursor miss and a path without a crossing. Include a valid traversal example. Preserve the two failed native attempts without retrying them.

**R13-F4** · P2 · evidence_gap · blocks readiness — Different-floor save qualification still lacks a traceable retained replay
- Location: `scripts/runtime/FlightSaveTrials.ps1:86`; acceptance: S17-2
- Basis: `required_evidence` — exit:1,exit:2,exit:3,evidence:source:tools/RuntimeHarness/SaveTrialsS17.cs:228-230,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3820-3827; origin: new_evidence (The repaired writer and negative fixtures establish prospective checks, but the new legacy acceptance case and claimed replay still leave the actual historical observation behind R13-F4 unverifiable.)
- Consequence: The owner cannot verify that the credited historical teleport trials reached the other floor at arrival and preserved that floor through saving and cold loading. The new offline tests establish the revised predicate's behavior only.
- Evidence: FREEZE-2.md:1296-1297,1320-1322 names the original runs without their support measurements. At 1776e5c, SaveTrialsS17.cs:205-226 checked the selected hit and PlaytestArrived. PlaytestTeleportScenario.cs:508-516 retained arrival Y and aboveFloor, and PersistenceTrial.cs:138-163 retained support. FlightSaveTrials.ps1:83-86 skips arrival verification when arrivalSupport is absent. Test-RuntimeLab.ps1:3826-3827 explicitly accepts that legacy shape. The controller evidence directory contains only the offline gate receipt and log.
- Trigger: The historical teleport writers are credited under the revised rule despite lacking the new arrivalSupport field and an inspectable reconciliation of their existing arrival observations.
- Expected: Reconcile the observed arrival support with the source and intended floor and with the saved, cold-loaded and landed support on both stacks, or explicitly mark unsupported observations unshown.
- Actual: The new writer checks a reached floor and the PowerShell verdict checks the saved support. The retained writers predate the new arrivalSupport field. Their replay accepts its absence using the later saved support alone. The developer report claims specific source, target, saved and restored values, but the supplied evidence contains no replay output or sanitized support reconciliation. The published teleport rows remain the original target-based readings.
- Why it blocks / does not: The different-floor persistence pass needs an observed support change. The developer's replay summary alone cannot establish that native precondition.
- Requested correction: Use the retained arrival measurements for legacy records where available, for example the recorded arrival Y and height above the raycast floor. Publish a sanitized reconciliation tied to the writer and reader IDs and commits. Distinguish any unavailable arrival observation from a verified saved support. Preserve archive and transfer protections.
- Requested evidence: For the retained 043811Z, 051612Z and 052516Z writers and their readers, show the observed source, intended, arrival, saved, loaded and landed supports and the replay disposition. A legacy record contradicting the reached floor must not earn arrival credit. No new native attempt is requested.

#### Prior finding assessments

- **R13-F1** — `fix_verified` — The settlement hook preserves both accounts. The shared ledger requires exactly one glide and one landing in order, checks residual, native walk, landing price and total spend at 2 mm precision, and rejects the requested negative cases. The retained readings are correctly classified as unshown and the earlier ascent credit is withdrawn.
- **R13-F2** — `fix_rejected` — The live pinned mode, removal before cleanup, successful cast, endpoint, support-relative height and recovery takeoff checks are verified improvements. The paced-order rule can still lose evidence of continuation when later AI movement reverses the net progress.
- **R13-F3** — `fix_rejected` — The independent cursor raycast, intended point, final errors and honest blocked disposition are verified. The final runtime predicate no longer uses the bounded crossing rule exercised by the bypass test, and the separate overhead measurement does not identify the intended opening.
- **R13-F4** — `fix_rejected` — The new writer-side floor checks, saved-support comparison and negative tests are verified. The retained native arrival and cold-load reconciliation is available only as a developer claim, and the legacy verdict expressly permits omission of the arrival witness.
- **R13-F5** — `fix_verified` — The published attempt ledger identifies both Flight-alone harness entries and their commits, marks the cell blocked, discloses the third run as outside the allowance and grants it no qualification credit. The first Call of the Wild attempt remains separately credited.
- **R13-F6** — `fix_verified` — The final lifecycle inventory explicitly records the grounded course walk as untested, explains the missing trial, distinguishes it from airborne refusals and identifies the source-level consequence. FlightPersistence.Preflight and Header confirm the zero-owned-flight bypass.
- **R13-F7** — `fix_verified` — Both late failure paths use Add-VerdictProblem to set passed=false and outcome=fail. The passing self-tests cover save-transfer failure, unconfirmed release, a clean pass and a clean unshown result. The pending-release and raw harness records remain separate.

#### Evidence assessment

- **Inspected:** Mission flight-s17-c2, all three owner amendments, checkpoint report, tool transcript, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; Complete repair diff b613ec7e5d2b30dd307d31cd5752d35425eeacbd..a6b4166b078a404a3f54017f4acbfd44358697c0, including the changes between the two native harness revisions.; FREEZE-2.md final-package evidence, attempt ledger, lifecycle inventory, controller results and s17-r14a/b observations.; MovingLandLedger, DisableVerdicts, DoorwayCrossing, their runtime callers, linked offline tests, save-trial validation, late transaction failures and associated self-tests.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for a6b4166b078a404a3f54017f4acbfd44358697c0, exit 0, with the worktree unchanged. Independently checked the supplied log's SHA-256 against the receipt.; The gate log confirms the product and harness builds, 878 behavior tests, 7 build-input tests and 114 runtime-lab tests passed, including all four HarnessVerdictTests.; Checked the repair with git diff and git diff --check. Confirmed that the product source is unchanged since 0efc0e37 and that the product manifest remains at 0.1.5.; Evaluated the repaired distance and doorway predicates arithmetically using the supplied test coordinates. The paced-order example can conceal 1.4 m of progress, and the passage scenario can accept a crossing that its offline doorway helper rejects.
- **Source inspection only:** Traced FlightAim.Reset, issued-command interruption, pace restoration, teleport aim clearing and the subsequent recovery cast.; Compared the glide and vertical settlement producers with the new ledger and the earlier movement-accounting checks.; Traced GroundOf, PlaytestBlink, persistence snapshots, writer replay, cold-position comparison and the grounded-course early returns in FlightPersistence.; Inspected the save-transfer and release failure paths through the pending and final native summaries.
- **Required gaps:** R13-F2 remains open for evidence that the interrupted paced command performed no later actions.; R13-F3 remains open because the runtime passage verdict does not enforce the doorway identity tested offline.; R13-F4 remains open for traceable retained observations of the actual floor change, save, cold load and landing.
- **Limitations:** The read-only review did not build, launch the game or run native workflows. The controller supplied the offline gate receipt and log. The foreground development transcript and private native run folders were unavailable.; Native observations were assessed from the sanitized evidence page and the source at the cited commits. The private handoff contents, archives and claimed offline replay of the retained teleport writers could not be inspected directly.; The developer report labels the correction as round 15 and one validation entry associates s17-r14a with 007522c. The controller identifies this as round 14, and the committed evidence identifies s17-r14a with 1b24df0b and s17-r14b with 007522ce.

#### Summary

- **Delivered behavior:** The repair restores independent moving-landing accounting, strengthens the teleport-pin recovery and floor checks, corrects transaction outcome reporting, and records exhausted save attempts and uncovered lifecycle work. The product source and version remain unchanged. The frozen qualification still credits items 1, 2 and 10 within their measured scope and leaves items 3–9 open.
- **Scope reviewed:** Round-13 corrections across S17-2 saves, S17-3 disable and recovery, and S17-4 controller qualification. Adjacent paths included native settlement production, late walk accounting, command interruption and AI takeover, teleport targeting and delivery, controller steering and trajectory sampling, save snapshots and cold transfer, and final transaction publication. The review also checked the frozen evidence boundaries and owner amendments.
- **Pending later-phase work:** none
- **Unresolved questions:** The retained moving-landing records lack the glide receipt. The corrected ledger has offline coverage only. The older extraPaid and reconciled diagnostic fields still read the last landing line and can be NaN, although the verdict now uses the separate receipts.; The maneuver lockout, moving controller reversal, real-time controller order and grounded course-walk save remain outside demonstrated native coverage as documented.
- **Remaining owner review:** Visual acceptance of marker lifetime, motion, pose and readability, and physical controller behavior.; The private practice sheet and package, including the documented blocked player-facing cases.; Any future authorization to revisit exhausted native cells and the eventual release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b6d4-db78-7fc2-92bd-43c420eebab0`, duration 503.2s, response sha256 `a52d0e59e1c9c13ce880a95cd83230b984fca4c47f98b423df398980b245f74d`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r14-425b6b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "a6b4166b078a404a3f54017f4acbfd44358697c0",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Four of the seven repairs are verified. The paced-disable and controller-passage verdicts still admit false positives, and the claimed different-floor save replay lacks independently inspectable observations.\n\nContinuation for Claude\nPreserve the verified repairs and all recorded attempts. For R13-F2, establish the interrupted command's termination independently of subsequent party AI movement. For R13-F3, test the actual passage predicate and require evidence that identifies the intended doorway. For R13-F4, reconcile the retained teleport writer and reader observations and publish the sanitized measurements. Where the existing records cannot establish a required observation, narrow the claim and retain the blocked or unshown disposition. Use offline tests and retained evidence without exceeding the two-attempt limit. Keep the lab protections, original frozen passes, owner decisions, version, defaults and draft status intact.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for a6b4166b078a404a3f54017f4acbfd44358697c0, exit 0, with the worktree unchanged. Independently checked the supplied log's SHA-256 against the receipt.",
      "The gate log confirms the product and harness builds, 878 behavior tests, 7 build-input tests and 114 runtime-lab tests passed, including all four HarnessVerdictTests.",
      "Checked the repair with git diff and git diff --check. Confirmed that the product source is unchanged since 0efc0e37 and that the product manifest remains at 0.1.5.",
      "Evaluated the repaired distance and doorway predicates arithmetically using the supplied test coordinates. The paced-order example can conceal 1.4 m of progress, and the passage scenario can accept a crossing that its offline doorway helper rejects."
    ],
    "inspected": [
      "Mission flight-s17-c2, all three owner amendments, checkpoint report, tool transcript, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "Complete repair diff b613ec7e5d2b30dd307d31cd5752d35425eeacbd..a6b4166b078a404a3f54017f4acbfd44358697c0, including the changes between the two native harness revisions.",
      "FREEZE-2.md final-package evidence, attempt ledger, lifecycle inventory, controller results and s17-r14a/b observations.",
      "MovingLandLedger, DisableVerdicts, DoorwayCrossing, their runtime callers, linked offline tests, save-trial validation, late transaction failures and associated self-tests."
    ],
    "limitations": [
      "The read-only review did not build, launch the game or run native workflows. The controller supplied the offline gate receipt and log. The foreground development transcript and private native run folders were unavailable.",
      "Native observations were assessed from the sanitized evidence page and the source at the cited commits. The private handoff contents, archives and claimed offline replay of the retained teleport writers could not be inspected directly.",
      "The developer report labels the correction as round 15 and one validation entry associates s17-r14a with 007522c. The controller identifies this as round 14, and the committed evidence identifies s17-r14a with 1b24df0b and s17-r14b with 007522ce."
    ],
    "required_gaps": [
      "R13-F2 remains open for evidence that the interrupted paced command performed no later actions.",
      "R13-F3 remains open because the runtime passage verdict does not enforce the doorway identity tested offline.",
      "R13-F4 remains open for traceable retained observations of the actual floor change, save, cold load and landing."
    ],
    "source_inspection_only": [
      "Traced FlightAim.Reset, issued-command interruption, pace restoration, teleport aim clearing and the subsequent recovery cast.",
      "Compared the glide and vertical settlement producers with the new ledger and the earlier movement-accounting checks.",
      "Traced GroundOf, PlaytestBlink, persistence snapshots, writer replay, cold-position comparison and the grounded-course early returns in FlightPersistence.",
      "Inspected the save-transfer and release failure paths through the pending and final native summaries."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "S17-3",
        "OWNER AMENDMENT 1"
      ],
      "actual": "PacedOrder replaces the recorded disabled movement with net progress from atRest to endDisabled. Its other progress check compares atDisable directly with endDisabled. Neither check requires the flyer to have stayed short of the order during the intervening period. Commands are sampled once after landing and the additional wait, and the interrupted command's identity and termination are never checked.",
      "basis": {
        "consequence": "An order can continue after disable, finish near its destination and then be replaced by an AI attack moving away. The verdict can credit cancellation despite the prohibited later movement.",
        "evidence": "DisableRecoveryScenario.cs:75-101 samples heights during landing, then takes a command snapshot and two positions. DisableVerdicts.cs:49-57 only checks net progress. Using HarnessVerdictTests.cs:42-51 with order (-2,0), disable (-0.5,0), rest (-1.9,0), end (-0.4,2.3) and UnitAttack gives 1.4 m progress by rest, yet the judged disabled movement is zero and onward is approximately -1.302 m. FREEZE-2.md:1446-1450 establishes that subsequent AI movement occurs in this cell. FlightAim.cs:3913-3923 clears tracking even after an interruption exception.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The revised predicate and the newly observed AI attack expose a remaining cancellation ambiguity in the original disable obligation.",
        "reference": "amendment:1,exit:1,exit:2,evidence:source:tools/RuntimeHarness/DisableVerdicts.cs:45-57,evidence:source:tools/RuntimeHarness/DisableRecoveryScenario.cs:69-74",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 requires evidence of absence of later actions. The newly credited paced-order passes establish override removal and recovery but cannot establish that absence.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify that the particular paced move is interrupted and performs no further actions, while allowing separately identified game commands to act. Preserve the override and recovery checks.",
      "id": "R13-F2",
      "location": {
        "file": "tools/RuntimeHarness/DisableVerdicts.cs",
        "line": 49
      },
      "priority": "P1",
      "requested_correction": "Bind cancellation evidence to the interrupted move or observe its progress and command state across the relevant interval. Prevent later AI movement from erasing earlier progress. Retain the verified pin and recovery checks. Qualify the paced-order claim if the retained records cannot establish cancellation.",
      "requested_evidence": "An offline case in which the order continues toward its destination before an unrelated attack moves away must fail. A genuinely interrupted move followed by the attack should pass. Show the corresponding retained command or interval evidence on each stack, or record cancellation as unshown without another exhausted attempt.",
      "title": "Later AI movement can conceal continuation of the disabled order",
      "trigger": "The paced move continues after disabling, ends or is replaced before the command snapshot, and the party AI subsequently moves the character away from the original destination."
    },
    {
      "acceptance_ids": [
        "S17-4",
        "OWNER AMENDMENT 1"
      ],
      "actual": "The final scenario sets throughDoorway from lateral.HasValue and UnderLowLintel. This accepts a crossing anywhere along an infinite line together with any low overhead encountered while grounded anywhere on the path. The offline bypass test calls ThroughTheDoorway, which enforces a lateral bound and is no longer called by the scenario.",
      "basis": {
        "consequence": "A detour past a different opening or another low obstruction can qualify as the intended doorway traversal. The passing negative test does not protect the runtime verdict against this case.",
        "evidence": "PadPassageScenario.cs:124-135,154 uses crossed && lintel. DoorwayCrossing.cs:37-53 calculates the lateral offset and separately implements the bounded test. UnderLowLintel at lines 60-65 has no location or crossing input. HarnessVerdictTests.cs:88-96 tests those helpers separately. Its detour crosses 3 m from the doorway and fails ThroughTheDoorway, but the runtime expression accepts that path with a grounded 1.1 m overhead elsewhere. FREEZE-2.md:1433-1457 correctly reports that neither native attempt established the doorway.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The second repair replaced the bounded crossing test after the estimated doorway point proved inaccurate. Its replacement separates the overhead observation from the crossing, leaving the original doorway-identification obligation unresolved.",
        "reference": "amendment:1,exit:1,exit:2,evidence:source:tools/RuntimeHarness/DoorwayCrossing.cs:37-51,evidence:source:tests/KingmakerFlight.Tests/HarnessVerdictTests.cs:80-94,evidence:source:docs/evidence/s17/FREEZE-2.md:1418-1438",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires traversal of the intended doorway. The blocked native disposition is appropriate, but the repaired acceptance predicate can still certify a bypass and the submitted negative test exercises a different rule.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The runtime verdict and offline tests use the same crossing rule, which identifies traversal of the intended opening independently of the destination and unrelated overheads.",
      "id": "R13-F3",
      "location": {
        "file": "tools/RuntimeHarness/PadPassageScenario.cs",
        "line": 135
      },
      "priority": "P2",
      "requested_correction": "Associate the crossing with a supported location or observation of the intended doorway. Keep the result unshown when that identification is unavailable. Exercise the actual combined runtime predicate in the offline tests. Preserve the independent cursor and final-error measurements and the exhausted native status.",
      "requested_evidence": "Show the shared verdict rejecting a path around the opening even with a low grounded overhead elsewhere, a cursor miss and a path without a crossing. Include a valid traversal example. Preserve the two failed native attempts without retrying them.",
      "title": "Controller passage tests a different doorway rule from the runtime verdict",
      "trigger": "The flyer reaches the back room by a path crossing the estimated dividing line away from the intended opening and encounters a low overhead on another part of the walk."
    },
    {
      "acceptance_ids": [
        "S17-2"
      ],
      "actual": "The new writer checks a reached floor and the PowerShell verdict checks the saved support. The retained writers predate the new arrivalSupport field. Their replay accepts its absence using the later saved support alone. The developer report claims specific source, target, saved and restored values, but the supplied evidence contains no replay output or sanitized support reconciliation. The published teleport rows remain the original target-based readings.",
      "basis": {
        "consequence": "The owner cannot verify that the credited historical teleport trials reached the other floor at arrival and preserved that floor through saving and cold loading. The new offline tests establish the revised predicate's behavior only.",
        "evidence": "FREEZE-2.md:1296-1297,1320-1322 names the original runs without their support measurements. At 1776e5c, SaveTrialsS17.cs:205-226 checked the selected hit and PlaytestArrived. PlaytestTeleportScenario.cs:508-516 retained arrival Y and aboveFloor, and PersistenceTrial.cs:138-163 retained support. FlightSaveTrials.ps1:83-86 skips arrival verification when arrivalSupport is absent. Test-RuntimeLab.ps1:3826-3827 explicitly accepts that legacy shape. The controller evidence directory contains only the offline gate receipt and log.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repaired writer and negative fixtures establish prospective checks, but the new legacy acceptance case and claimed replay still leave the actual historical observation behind R13-F4 unverifiable.",
        "reference": "exit:1,exit:2,exit:3,evidence:source:tools/RuntimeHarness/SaveTrialsS17.cs:228-230,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3820-3827",
        "related_to": []
      },
      "blocking_rationale": "The different-floor persistence pass needs an observed support change. The developer's replay summary alone cannot establish that native precondition.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Reconcile the observed arrival support with the source and intended floor and with the saved, cold-loaded and landed support on both stacks, or explicitly mark unsupported observations unshown.",
      "id": "R13-F4",
      "location": {
        "file": "scripts/runtime/FlightSaveTrials.ps1",
        "line": 86
      },
      "priority": "P2",
      "requested_correction": "Use the retained arrival measurements for legacy records where available, for example the recorded arrival Y and height above the raycast floor. Publish a sanitized reconciliation tied to the writer and reader IDs and commits. Distinguish any unavailable arrival observation from a verified saved support. Preserve archive and transfer protections.",
      "requested_evidence": "For the retained 043811Z, 051612Z and 052516Z writers and their readers, show the observed source, intended, arrival, saved, loaded and landed supports and the replay disposition. A legacy record contradicting the reached floor must not earn arrival credit. No new native attempt is requested.",
      "title": "Different-floor save qualification still lacks a traceable retained replay",
      "trigger": "The historical teleport writers are credited under the revised rule despite lacking the new arrivalSupport field and an inspectable reconciliation of their existing arrival observations."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F1",
      "rationale": "The settlement hook preserves both accounts. The shared ledger requires exactly one glide and one landing in order, checks residual, native walk, landing price and total spend at 2 mm precision, and rejects the requested negative cases. The retained readings are correctly classified as unshown and the earlier ascent credit is withdrawn."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R13-F2",
      "rationale": "The live pinned mode, removal before cleanup, successful cast, endpoint, support-relative height and recovery takeoff checks are verified improvements. The paced-order rule can still lose evidence of continuation when later AI movement reverses the net progress."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R13-F3",
      "rationale": "The independent cursor raycast, intended point, final errors and honest blocked disposition are verified. The final runtime predicate no longer uses the bounded crossing rule exercised by the bypass test, and the separate overhead measurement does not identify the intended opening."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R13-F4",
      "rationale": "The new writer-side floor checks, saved-support comparison and negative tests are verified. The retained native arrival and cold-load reconciliation is available only as a developer claim, and the legacy verdict expressly permits omission of the arrival witness."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F5",
      "rationale": "The published attempt ledger identifies both Flight-alone harness entries and their commits, marks the cell blocked, discloses the third run as outside the allowance and grants it no qualification credit. The first Call of the Wild attempt remains separately credited."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F6",
      "rationale": "The final lifecycle inventory explicitly records the grounded course walk as untested, explains the missing trial, distinguishes it from airborne refusals and identifies the source-level consequence. FlightPersistence.Preflight and Header confirm the zero-owned-flight bypass."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R13-F7",
      "rationale": "Both late failure paths use Add-VerdictProblem to set passed=false and outcome=fail. The passing self-tests cover save-transfer failure, unconfirmed release, a clean pass and a clean unshown result. The pending-release and raw harness records remain separate."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r14-425b6b",
  "round": 14,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair restores independent moving-landing accounting, strengthens the teleport-pin recovery and floor checks, corrects transaction outcome reporting, and records exhausted save attempts and uncovered lifecycle work. The product source and version remain unchanged. The frozen qualification still credits items 1, 2 and 10 within their measured scope and leaves items 3\u20139 open.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of marker lifetime, motion, pose and readability, and physical controller behavior.",
      "The private practice sheet and package, including the documented blocked player-facing cases.",
      "Any future authorization to revisit exhausted native cells and the eventual release decision."
    ],
    "scope_reviewed": "Round-13 corrections across S17-2 saves, S17-3 disable and recovery, and S17-4 controller qualification. Adjacent paths included native settlement production, late walk accounting, command interruption and AI takeover, teleport targeting and delivery, controller steering and trajectory sampling, save snapshots and cold transfer, and final transaction publication. The review also checked the frozen evidence boundaries and owner amendments.",
    "unresolved_questions": [
      "The retained moving-landing records lack the glide receipt. The corrected ledger has offline coverage only. The older extraPaid and reconciled diagnostic fields still read the last landing line and can be NaN, although the verdict now uses the separate receipts.",
      "The maneuver lockout, moving controller reversal, real-time controller order and grounded course-walk save remain outside demonstrated native coverage as documented."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
