<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s08-aim-20261213113138-813c key=r01-review part=1/1 sha256=43fa47db7a97076059d59b01adc8fc8f0dec05fdbf3f2e52e4624e005c95c618 -->
### Codex GPT-6.2 Astra — review — round 1 — candidate `76dcd2e186`

**Decision:** `changes_required` — The candidate passed the offline gate and both recorded native runs restored the lab cleanly. The Flight-only trace shows the intended aim behavior in this run. Several qualification checks can still pass on the wrong observation, fixture selection leaves a physical isolation gap, and the supplied records do not establish the required pre-push gates or visual inspection.

## Continuation for Claude

Close the fixture and mod-identity gaps in the shared native workflow. Correct the aim harness so it measures the recovery request that just ran, exercises the known retry-limit failure, distinguishes missing markers from green ones, and reports capture and pointer outcomes accurately. Supply the existing DESKTOP gate, setup, clip, and PR records where available. Reconcile the push timestamps explicitly and identify any historical deviation. Gate corrections before further pushes and rerun the affected qualification on the clean corrected head. Keep the comparison branch separate, use the isolated Flight lab, and leave the seven matrix rows and consolidated evidence publication to their assigned enrollments.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The supplied gate for #23 started after the push
- Location: `—`; acceptance: Document 1 §2.1, Document 1 §2.2, Document 1 §2.3
- Trigger: Checking the original worktree, helper, and fast-forward gates against the recorded branch updates.
- Expected: The original #23 and clip-helper revisions have separate full gate records, the resulting branch heads are gated before their pushes, and the comparison revision is gated before filming.
- Actual: The only supplied offline receipt is for H. The local reflogs show #23 fast-forwarding to H at 16:40:29 UTC and origin/#23 updating by push at 16:40:32. That receipt started at 16:40:35 and finished at 16:42:29. The packet contains no earlier receipt for H or separate DESKTOP receipts for a250b77, a23b47e, the pushed bfecad8 head, or the comparison head before filming.
- Why it blocks / does not: The owner conditioned branch advancement on completed per-head gates. A later successful gate establishes candidate quality at that time but cannot establish the required sequence.
- Requested correction: Reconcile the DESKTOP gate and push ledger. Supply any earlier qualifying runs and disclose any ordering deviation. Preserve the existing branch history.
- Requested evidence: For each relevant head, provide the clean SHA, worktree, command, completion time, three test counts, exit status, and final success line alongside the corresponding push or filming time.

**R1-F2** · P1 · defect · blocks readiness — Fixture selection checks the name but leaves the physical source unchecked
- Location: `scripts/runtime/Invoke-NativeScenario.ps1:63`; acceptance: Document 1 §3, Document 2, fixture selection and campaign-save isolation
- Trigger: A validly named master or its fixtures directory refers to a file outside the lab.
- Expected: The selected master physically belongs to the lab's fixtures directory before the runner reads or stages it.
- Actual: Assert-FixtureName checks the spelling. The runner then checks that the joined path is a leaf, hashes it, and copies it. A linked fixture file or redirected fixtures directory can therefore supply an external save. Matching source and staged hashes would still pass.
- Why it blocks / does not: The new controller-facing selector can load a save outside the authorized lab fixture collection, including a campaign save, while recording a valid-looking fixture receipt.
- Requested correction: Validate the physical source and its ancestors under the lab root before hashing and copying. Apply the repository's file-identity checks to aliases as appropriate.
- Requested evidence: Disposable self-tests reject a redirected fixture directory and a linked fixture master before staging. An ordinary lab master still stages with matching hashes.

**R1-F3** · P1 · required_gap · blocks readiness — A staged Call of the Wild installation can receive credit without activation
- Location: `scripts/runtime/Invoke-NativeGate.ps1:39`; acceptance: Document 1 §3, Call of the Wild qualification, Document 2, native gate setup
- Trigger: The requested files stage successfully but Unity Mod Manager disables the mod or fails to load it.
- Expected: A result credited to a mod stack has a run-bound observation of the actual active mod and version.
- Actual: The gate compares requested IDs with third_party_mods from the file copy. The S08 log proves the staged version, hashes, and file count. Its in-process product record covers Flight. The S08 scenario and the seven S07/S04 matrix cases do not call the existing loaded-stack comparison. The loader observation cited by the developer was not supplied.
- Why it blocks / does not: A disabled or failed Call of the Wild load can earn a passing compatibility receipt while the scenario exercises Flight alone.
- Requested correction: Bind compatibility qualification to the loaded stack, using the existing in-process comparison or a verified loader observation accompanying the run. Label a staging-only result accordingly.
- Requested evidence: Provide a sanitized observation for the run identifying the active Call of the Wild version and matching assembly. Show how an inactive or mismatched load is excluded from compatibility credit.

**R1-F4** · P2 · defect · blocks readiness — Recovery timing is calculated from an earlier sweep
- Location: `tools/RuntimeHarness/AimSteadyScenario.cs:202`; acceptance: Document 1 §3, genuine refusal and recovery
- Trigger: A previous sweep and the recovery sweep both leave route-answer and drawn-allowed events in the retained trace.
- Expected: Recovery latency is measured from the reachable request following the invalid point to that request's first allowed frame.
- Actual: Each sweep stores the last 40 events from the global trace. FramesFromAnswerToAllowed returns the first qualifying pair. In the Flight-only recovery record it selects frames 2566–2567. The recovery being certified occurred at 4240–4241. Both intervals happen to equal one.
- Why it blocks / does not: A slow recovery can pass the two-frame check using a fast answer from an earlier aim.
- Requested correction: Scope the trace to the current sweep and request. Require its own answer and subsequent drawn transition when deciding recovery.
- Requested evidence: Show that an earlier fast transition cannot satisfy a delayed or missing recovery transition. Report the actual recovery answer and draw frames in the corrected run.

**R1-F5** · P2 · required_gap · blocks readiness — The revised competing-search case stops before the known flashing regression
- Location: `tools/RuntimeHarness/AimSteadyScenario.cs:115`; acceptance: Document 1 §2.1, Document 1 §3, held-Ctrl legal sweep
- Trigger: The acting unit's movement agent displaces Flight's search beyond its four immediate retries.
- Expected: The competing-search case still exercises the documented failure on a reachable point, including the busy cue and subsequent automatic recovery.
- Actual: The new postfix arms three competing searches. Flight permits four immediate retries. Both candidate runs ended this stage with four requests and three displacements, before the fifth displacement that caused the documented sustained red refusal. The pass condition requires only one displacement.
- Why it blocks / does not: The revised competition case can pass if the specific false refusal fixed in #23 returns after the immediate retries are exhausted.
- Requested correction: Drive contention through the immediate retry limit, then release it and check the resulting cue and re-request.
- Requested evidence: A candidate trace shows retry exhaustion, the neutral busy cue, a later request under the same held gesture, and return to green with zero refused frames.

**R1-F6** · P2 · defect · blocks readiness — An undrawn endpoint can count as a green frame
- Location: `tools/RuntimeHarness/AimSteadyScenario.cs:273`; acceptance: Document 1 §2.1, Document 1 §3, drawn sweep and neutral current height
- Trigger: The preview holder stays active while its ring is disabled or empty, or the vertical cue shows an unexpected neutral reason.
- Expected: A counted frame has an observed marker state. Vertical neutral frames correspond to the measured current height and cue.
- Actual: AimDrawnState returns null when the endpoint ring has no live points. SteadySweep then uses the legacy cached-colour fallback even on a product that exposes the new API, typically counting that frame as allowed. The neutral-height check also examines an off-height neutral frame only if its label already contains the expected current-height wording.
- Why it blocks / does not: Missing geometry or an incorrect neutral cue can contribute to a passing visual tally.
- Requested correction: Distinguish an absent legacy API from a present API reporting no live marker. Classify and validate the current product's cue from the rendered marker and independently measured height.
- Requested evidence: Show that an active holder with an undrawn ring counts as undrawn, and that an off-height neutral frame with an unexpected label fails the vertical check. Retain the comparison path for 0.1.3.

**R1-F7** · P2 · defect · blocks readiness — Capture failure does not fail filming qualification
- Location: `tools/RuntimeHarness/AimSteadyScenario.cs:81`; acceptance: Document 1 §2.1, Document 1 §3, visual evidence runs
- Trigger: Screenshot capture fails while the aim coroutine continues to advance normally.
- Expected: Filming has an explicit unsuccessful outcome if the required clip is missing, empty, or incomplete after a capture error.
- Actual: ClipRecorder catches capture errors and Save returns zero when it has no frames. AimSteady records frames, bytes, and failure, but none affects qualification. The sampling check can pass for all 240 steps with no GIF.
- Why it blocks / does not: The recording helper can report success for a required filming run that produced no usable recording.
- Requested correction: Use the capture result in the filming verdict and preserve the separate outcome of the aim-behavior checks, including expected baseline failures.
- Requested evidence: Show a failed or empty capture receiving a failed filming outcome and a successful sweep producing its expected 80 frames and nonzero GIF bytes.

**R1-F8** · P1 · evidence_gap · blocks readiness — The after clip cannot be inspected from the supplied evidence
- Location: `—`; acceptance: Document 1 §3, after clip and visual inspection
- Trigger: Checking whether the tooltip correction produced the owner-requested visual comparison.
- Expected: The Flight-only after clip is inspectable and tied to its source run. Its marker, label, and height sweep are legible in the comparison.
- Actual: The Flight-only receipt reports 80 frames, 1,892,018 bytes, and one tooltip closed. The supplied package contains no GIF or visual inspection record. The available #25 handoff tree contains only the README and playtest sheet.
- Why it blocks / does not: The earlier tooltip problem concerned what covered the marker. Frame and byte counts cannot establish that the final footage is readable or comparably framed.
- Requested correction: Supply the sanitized after GIF through the review evidence, with its run ID and the result of visual inspection. Keep consolidated publication and distinct before/after filenames on #25 as assigned.
- Requested evidence: A playable copy from the cited Flight-only run, or its corrected successor, with identifiable framing and visible cue changes. Include the run-bound comparison verdict and restoration record when citing the before footage.

**R1-F9** · P2 · defect · blocks readiness — The passing check credits a pointer path that measured zero travel
- Location: `tools/RuntimeHarness/AimSteadyScenario.cs:159`; acceptance: Document 1 §4, mouse-movement correction, docs/VALIDATION.md, input evidence
- Trigger: Window messages are posted successfully while Unity's pointer stays at the same height.
- Expected: The passing check identifies the injected sweeps it exercised and reports the Unity pointer path separately as unobserved at 0 px.
- Actual: Both receipts mark a valid-sweeps check naming “the game's own pointer” as passed. The code excludes that sweep from the checked set when pointerMoved is false. Both stage records report 300 posted moves, 0 px of Unity Y travel, and gamePointerMovedByPostedMoves false.
- Why it blocks / does not: The named passing check repeats the input-coverage claim the owner explicitly asked to correct.
- Requested correction: Make the check name, scenario description, and recorded input outcome agree with the measured pointer movement.
- Requested evidence: A zero-travel result that credits the injected sweep and explicitly records the game's own pointer path as unexercised. Physical input remains an owner check.

**R1-F10** · P2 · evidence_gap · blocks readiness — The DESKTOP setup dispositions are missing from the review record
- Location: `—`; acceptance: Document 1 §1, Document 2, DESKTOP native testing setup
- Trigger: Reconciling the shared native prerequisites against the owner's December 13 authorization.
- Expected: The authorized setup steps have verifiable dispositions, including any valid readiness results reused from before the handoff.
- Actual: The candidate receipts establish KMFlightTest isolation, the new fixture name and party, and restoration for the two S08 runs. The packet supplies no readiness ledger covering controller preflight, supervised copy adoption, fixture provenance and SpiderCave preservation, the designated smoke result, or history-preserving Sprint 01 retirement.
- Why it blocks / does not: The final checkpoint lacks evidence for the shared DESKTOP setup actions in the enrollment.
- Requested correction: Supply a sanitized DESKTOP setup ledger referencing the existing controller and lab records. Identify any outstanding step and its specific blocker.
- Requested evidence: The applicable check-project result including machine_problems, adoption and fixture records, smoke run and restoration, and supported retirement outcome after the active-work check.

**R1-F11** · P2 · evidence_gap · blocks readiness — The #23 description correction and historical disposition are unverified
- Location: `—`; acceptance: Document 1 §4, #23 description and review disposition
- Trigger: Verifying the owner-facing record without network access to the PR.
- Expected: The #23 description records both hosts' measured input limits and keeps the flashing report open. The PR disposition identifies the earlier fixes and available evidence.
- Actual: Commit bodies identify the three DATA corrections at c9495f0, 458d801, and a250b77. The developer report says the #23 description was corrected. The supplied evidence contains neither a readback of that text nor the #23 disposition.
- Why it blocks / does not: The public-facing correction and historical review handoff are explicit #23 deliverables whose contents cannot be verified from a commit tree.
- Requested correction: Provide a sanitized readback of the corrected #23 description and its DATA review disposition, identifying any unavailable historical records.
- Requested evidence: PR text and a comment identifier showing the measured pointer ranges, open physical check, fix SHAs, and retained limitations.

#### Evidence assessment

- **Inspected:** The pinned mission, applicable repository instructions, developer report, transcript guide, empty prior-findings ledger, all 15 files in the feature diff, and the controller receipts and logs.; The aim quote and click paths, renderer diagnostics, harness coroutine driver, clip recorder, competing-search instrumentation, fixture and mod staging, native verdict, and runtime self-tests.; Local commit trees, branch ancestry, push reflogs, DATA correction commit bodies, and the published handoff README and playtest sheet available in the local Git objects.
- **Executed verification:** All three supplied controller log SHA-256 values match their receipts. Each receipt names the candidate SHA, records exit 0, and reports an unchanged worktree.; The candidate's scripts/Test.ps1 log ends with 456/456 unit tests, 7/7 build-input tests, 83/83 runtime self-tests, and Gate passed.; Flight-only run 20261213T164234Z-s08-aim-steady-open passed 10/10. Its 240 vertical samples comprise 210 allowed, 29 neutral at the current height, one undrawn, and zero refused. The recorder reports 80 GIF frames and 1,892,018 bytes. The unreachable point produced 177 refused frames. The recovery trace shows an answer at frame 4240 and green at 4241.; Run 20261213T165135Z-s08-aim-steady-open passed 10/10 with 264 Call of the Wild files staged from the lab source. The staged version was 1.14.4c-2.1. Both runs posted 300 mouse moves and measured 0 px of Unity pointer Y travel.; Both runs used fixture SHA-256 4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7, product bb7035ec87f8b8a990b1d6565643746dd38b2bada45bba22a12dd536838dce8d, and harness 9b63d9d439ee2c1dad649b42dce1bee4d1842da1c2ebdf57a64c892d98b6e263. Each game exited normally with code 0, matching owner inventories, empty copy Mods, restored loader settings, and both locks released.
- **Source inspection only:** a23b47e changes only AimSteadyScenario.cs relative to a250b77. The product source and Info.json at the candidate match a250b77. The manifest remains 0.1.3 and the maneuverability pilot defaults off.; The corrected comparison head 1247393 shares only the shipped base with the feature branch. Its product and manifest match the shipped tree, and its RuntimeHarness source matches the candidate.; The candidate moves capture after sampling and yields a frame for each pointer step. The recorded rendered-frame totals agree with the step totals in all supplied sweeps.
- **Required gaps:** Separate revision gates and their ordering against pushes, plus the DESKTOP setup and historical run records.; Physical fixture-source validation and run-bound evidence of the active compatibility stack.; Reliable measurement of the drawn marker, retry exhaustion, recovery latency, capture success, and input coverage.; An inspectable Flight-only after clip and verifiable #23 description and review disposition.
- **Limitations:** Reviewer activity was read-only. Executed test and game results above come from the supplied controller records.; The package omits the GIFs, the loader activation record, the first-attempt and comparison run records, and a readback of the PR text. The reported 8/9 first attempt and 6/10 comparison verdict therefore remain developer-reported.; Native input evidence covers injected gestures and posted window messages. Physical input and the owner's original flashing report remain unobserved. DATA results retain their original host and binary attribution.

#### Summary

- **Delivered behavior:** On the tested DESKTOP binary, the injected legal sweeps produced zero refused frames. The vertical aim showed the current-height cue, the unreachable point showed a genuine refusal, and the subsequent reachable aim turned green one frame after its answer. The helper produced a nonempty recording according to the receipt.
- **Scope reviewed:** Final #23 candidate against main, including the full feature diff and a focused review of the recording helper and DESKTOP native setup added since a250b77. The #24 climb, #25 compatibility matrix, and consolidated publication belong to their separate enrollments.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether earlier DESKTOP receipts establish the gate-before-push sequence and the reported first-attempt and comparison outcomes.; Whether the final Flight-only GIF visibly resolves the tooltip obstruction and whether the staged Call of the Wild assembly was active in the cited run.
- **Remaining owner review:** Howie's physical Ctrl-and-mouse playtest, including the original flashing report and the appearance of the neutral cue.; At the consolidated stack handoff, the owner's decisions on continuous pilot pricing, the up-to-10 cm holdback, and the default-off pilot.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.2-astra` | `gpt-6.2-astra` (turns ['gpt-6.2-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.172.0`, thread `01a27055-8ab3-7e91-b7c7-2a05a8c0f0c3`, duration 981.2s, response sha256 `5b65d426c10fb91cf556008e8e35caad9be57a6d6cabe26773cbaf828d7a6a36`, request `kingmaker-flight-claude-flight-s08-aim-20261213113138-813c-r01-c3d239`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "76dcd2e1860b6cce21c257a59cf95eabd466aa6c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The candidate passed the offline gate and both recorded native runs restored the lab cleanly. The Flight-only trace shows the intended aim behavior in this run. Several qualification checks can still pass on the wrong observation, fixture selection leaves a physical isolation gap, and the supplied records do not establish the required pre-push gates or visual inspection.\n\n## Continuation for Claude\n\nClose the fixture and mod-identity gaps in the shared native workflow. Correct the aim harness so it measures the recovery request that just ran, exercises the known retry-limit failure, distinguishes missing markers from green ones, and reports capture and pointer outcomes accurately. Supply the existing DESKTOP gate, setup, clip, and PR records where available. Reconcile the push timestamps explicitly and identify any historical deviation. Gate corrections before further pushes and rerun the affected qualification on the clean corrected head. Keep the comparison branch separate, use the isolated Flight lab, and leave the seven matrix rows and consolidated evidence publication to their assigned enrollments.",
  "evidence_assessment": {
    "executed_verification": [
      "All three supplied controller log SHA-256 values match their receipts. Each receipt names the candidate SHA, records exit 0, and reports an unchanged worktree.",
      "The candidate's scripts/Test.ps1 log ends with 456/456 unit tests, 7/7 build-input tests, 83/83 runtime self-tests, and Gate passed.",
      "Flight-only run 20261213T164234Z-s08-aim-steady-open passed 10/10. Its 240 vertical samples comprise 210 allowed, 29 neutral at the current height, one undrawn, and zero refused. The recorder reports 80 GIF frames and 1,892,018 bytes. The unreachable point produced 177 refused frames. The recovery trace shows an answer at frame 4240 and green at 4241.",
      "Run 20261213T165135Z-s08-aim-steady-open passed 10/10 with 264 Call of the Wild files staged from the lab source. The staged version was 1.14.4c-2.1. Both runs posted 300 mouse moves and measured 0 px of Unity pointer Y travel.",
      "Both runs used fixture SHA-256 4735a069a2a29e91c22de9e4c16ce1ded088f3df75d373cb4459d26f1211f4d7, product bb7035ec87f8b8a990b1d6565643746dd38b2bada45bba22a12dd536838dce8d, and harness 9b63d9d439ee2c1dad649b42dce1bee4d1842da1c2ebdf57a64c892d98b6e263. Each game exited normally with code 0, matching owner inventories, empty copy Mods, restored loader settings, and both locks released."
    ],
    "inspected": [
      "The pinned mission, applicable repository instructions, developer report, transcript guide, empty prior-findings ledger, all 15 files in the feature diff, and the controller receipts and logs.",
      "The aim quote and click paths, renderer diagnostics, harness coroutine driver, clip recorder, competing-search instrumentation, fixture and mod staging, native verdict, and runtime self-tests.",
      "Local commit trees, branch ancestry, push reflogs, DATA correction commit bodies, and the published handoff README and playtest sheet available in the local Git objects."
    ],
    "limitations": [
      "Reviewer activity was read-only. Executed test and game results above come from the supplied controller records.",
      "The package omits the GIFs, the loader activation record, the first-attempt and comparison run records, and a readback of the PR text. The reported 8/9 first attempt and 6/10 comparison verdict therefore remain developer-reported.",
      "Native input evidence covers injected gestures and posted window messages. Physical input and the owner's original flashing report remain unobserved. DATA results retain their original host and binary attribution."
    ],
    "required_gaps": [
      "Separate revision gates and their ordering against pushes, plus the DESKTOP setup and historical run records.",
      "Physical fixture-source validation and run-bound evidence of the active compatibility stack.",
      "Reliable measurement of the drawn marker, retry exhaustion, recovery latency, capture success, and input coverage.",
      "An inspectable Flight-only after clip and verifiable #23 description and review disposition."
    ],
    "source_inspection_only": [
      "a23b47e changes only AimSteadyScenario.cs relative to a250b77. The product source and Info.json at the candidate match a250b77. The manifest remains 0.1.3 and the maneuverability pilot defaults off.",
      "The corrected comparison head 1247393 shares only the shipped base with the feature branch. Its product and manifest match the shipped tree, and its RuntimeHarness source matches the candidate.",
      "The candidate moves capture after sampling and yields a frame for each pointer step. The recorded rendered-frame totals agree with the step totals in all supplied sweeps."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "Document 1 \u00a72.1",
        "Document 1 \u00a72.2",
        "Document 1 \u00a72.3"
      ],
      "actual": "The only supplied offline receipt is for H. The local reflogs show #23 fast-forwarding to H at 16:40:29 UTC and origin/#23 updating by push at 16:40:32. That receipt started at 16:40:35 and finished at 16:42:29. The packet contains no earlier receipt for H or separate DESKTOP receipts for a250b77, a23b47e, the pushed bfecad8 head, or the comparison head before filming.",
      "blocking_rationale": "The owner conditioned branch advancement on completed per-head gates. A later successful gate establishes candidate quality at that time but cannot establish the required sequence.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The original #23 and clip-helper revisions have separate full gate records, the resulting branch heads are gated before their pushes, and the comparison revision is gated before filming.",
      "id": "R1-F1",
      "location": {
        "file": null,
        "line": null
      },
      "priority": "P1",
      "requested_correction": "Reconcile the DESKTOP gate and push ledger. Supply any earlier qualifying runs and disclose any ordering deviation. Preserve the existing branch history.",
      "requested_evidence": "For each relevant head, provide the clean SHA, worktree, command, completion time, three test counts, exit status, and final success line alongside the corresponding push or filming time.",
      "title": "The supplied gate for #23 started after the push",
      "trigger": "Checking the original worktree, helper, and fast-forward gates against the recorded branch updates."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a73",
        "Document 2, fixture selection and campaign-save isolation"
      ],
      "actual": "Assert-FixtureName checks the spelling. The runner then checks that the joined path is a leaf, hashes it, and copies it. A linked fixture file or redirected fixtures directory can therefore supply an external save. Matching source and staged hashes would still pass.",
      "blocking_rationale": "The new controller-facing selector can load a save outside the authorized lab fixture collection, including a campaign save, while recording a valid-looking fixture receipt.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The selected master physically belongs to the lab's fixtures directory before the runner reads or stages it.",
      "id": "R1-F2",
      "location": {
        "file": "scripts/runtime/Invoke-NativeScenario.ps1",
        "line": 63
      },
      "priority": "P1",
      "requested_correction": "Validate the physical source and its ancestors under the lab root before hashing and copying. Apply the repository's file-identity checks to aliases as appropriate.",
      "requested_evidence": "Disposable self-tests reject a redirected fixture directory and a linked fixture master before staging. An ordinary lab master still stages with matching hashes.",
      "title": "Fixture selection checks the name but leaves the physical source unchecked",
      "trigger": "A validly named master or its fixtures directory refers to a file outside the lab."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a73, Call of the Wild qualification",
        "Document 2, native gate setup"
      ],
      "actual": "The gate compares requested IDs with third_party_mods from the file copy. The S08 log proves the staged version, hashes, and file count. Its in-process product record covers Flight. The S08 scenario and the seven S07/S04 matrix cases do not call the existing loaded-stack comparison. The loader observation cited by the developer was not supplied.",
      "blocking_rationale": "A disabled or failed Call of the Wild load can earn a passing compatibility receipt while the scenario exercises Flight alone.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "A result credited to a mod stack has a run-bound observation of the actual active mod and version.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/runtime/Invoke-NativeGate.ps1",
        "line": 39
      },
      "priority": "P1",
      "requested_correction": "Bind compatibility qualification to the loaded stack, using the existing in-process comparison or a verified loader observation accompanying the run. Label a staging-only result accordingly.",
      "requested_evidence": "Provide a sanitized observation for the run identifying the active Call of the Wild version and matching assembly. Show how an inactive or mismatched load is excluded from compatibility credit.",
      "title": "A staged Call of the Wild installation can receive credit without activation",
      "trigger": "The requested files stage successfully but Unity Mod Manager disables the mod or fails to load it."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a73, genuine refusal and recovery"
      ],
      "actual": "Each sweep stores the last 40 events from the global trace. FramesFromAnswerToAllowed returns the first qualifying pair. In the Flight-only recovery record it selects frames 2566\u20132567. The recovery being certified occurred at 4240\u20134241. Both intervals happen to equal one.",
      "blocking_rationale": "A slow recovery can pass the two-frame check using a fast answer from an earlier aim.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Recovery latency is measured from the reachable request following the invalid point to that request's first allowed frame.",
      "id": "R1-F4",
      "location": {
        "file": "tools/RuntimeHarness/AimSteadyScenario.cs",
        "line": 202
      },
      "priority": "P2",
      "requested_correction": "Scope the trace to the current sweep and request. Require its own answer and subsequent drawn transition when deciding recovery.",
      "requested_evidence": "Show that an earlier fast transition cannot satisfy a delayed or missing recovery transition. Report the actual recovery answer and draw frames in the corrected run.",
      "title": "Recovery timing is calculated from an earlier sweep",
      "trigger": "A previous sweep and the recovery sweep both leave route-answer and drawn-allowed events in the retained trace."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a72.1",
        "Document 1 \u00a73, held-Ctrl legal sweep"
      ],
      "actual": "The new postfix arms three competing searches. Flight permits four immediate retries. Both candidate runs ended this stage with four requests and three displacements, before the fifth displacement that caused the documented sustained red refusal. The pass condition requires only one displacement.",
      "blocking_rationale": "The revised competition case can pass if the specific false refusal fixed in #23 returns after the immediate retries are exhausted.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The competing-search case still exercises the documented failure on a reachable point, including the busy cue and subsequent automatic recovery.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/AimSteadyScenario.cs",
        "line": 115
      },
      "priority": "P2",
      "requested_correction": "Drive contention through the immediate retry limit, then release it and check the resulting cue and re-request.",
      "requested_evidence": "A candidate trace shows retry exhaustion, the neutral busy cue, a later request under the same held gesture, and return to green with zero refused frames.",
      "title": "The revised competing-search case stops before the known flashing regression",
      "trigger": "The acting unit's movement agent displaces Flight's search beyond its four immediate retries."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a72.1",
        "Document 1 \u00a73, drawn sweep and neutral current height"
      ],
      "actual": "AimDrawnState returns null when the endpoint ring has no live points. SteadySweep then uses the legacy cached-colour fallback even on a product that exposes the new API, typically counting that frame as allowed. The neutral-height check also examines an off-height neutral frame only if its label already contains the expected current-height wording.",
      "blocking_rationale": "Missing geometry or an incorrect neutral cue can contribute to a passing visual tally.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A counted frame has an observed marker state. Vertical neutral frames correspond to the measured current height and cue.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/AimSteadyScenario.cs",
        "line": 273
      },
      "priority": "P2",
      "requested_correction": "Distinguish an absent legacy API from a present API reporting no live marker. Classify and validate the current product's cue from the rendered marker and independently measured height.",
      "requested_evidence": "Show that an active holder with an undrawn ring counts as undrawn, and that an off-height neutral frame with an unexpected label fails the vertical check. Retain the comparison path for 0.1.3.",
      "title": "An undrawn endpoint can count as a green frame",
      "trigger": "The preview holder stays active while its ring is disabled or empty, or the vertical cue shows an unexpected neutral reason."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a72.1",
        "Document 1 \u00a73, visual evidence runs"
      ],
      "actual": "ClipRecorder catches capture errors and Save returns zero when it has no frames. AimSteady records frames, bytes, and failure, but none affects qualification. The sampling check can pass for all 240 steps with no GIF.",
      "blocking_rationale": "The recording helper can report success for a required filming run that produced no usable recording.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Filming has an explicit unsuccessful outcome if the required clip is missing, empty, or incomplete after a capture error.",
      "id": "R1-F7",
      "location": {
        "file": "tools/RuntimeHarness/AimSteadyScenario.cs",
        "line": 81
      },
      "priority": "P2",
      "requested_correction": "Use the capture result in the filming verdict and preserve the separate outcome of the aim-behavior checks, including expected baseline failures.",
      "requested_evidence": "Show a failed or empty capture receiving a failed filming outcome and a successful sweep producing its expected 80 frames and nonzero GIF bytes.",
      "title": "Capture failure does not fail filming qualification",
      "trigger": "Screenshot capture fails while the aim coroutine continues to advance normally."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a73, after clip and visual inspection"
      ],
      "actual": "The Flight-only receipt reports 80 frames, 1,892,018 bytes, and one tooltip closed. The supplied package contains no GIF or visual inspection record. The available #25 handoff tree contains only the README and playtest sheet.",
      "blocking_rationale": "The earlier tooltip problem concerned what covered the marker. Frame and byte counts cannot establish that the final footage is readable or comparably framed.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The Flight-only after clip is inspectable and tied to its source run. Its marker, label, and height sweep are legible in the comparison.",
      "id": "R1-F8",
      "location": {
        "file": null,
        "line": null
      },
      "priority": "P1",
      "requested_correction": "Supply the sanitized after GIF through the review evidence, with its run ID and the result of visual inspection. Keep consolidated publication and distinct before/after filenames on #25 as assigned.",
      "requested_evidence": "A playable copy from the cited Flight-only run, or its corrected successor, with identifiable framing and visible cue changes. Include the run-bound comparison verdict and restoration record when citing the before footage.",
      "title": "The after clip cannot be inspected from the supplied evidence",
      "trigger": "Checking whether the tooltip correction produced the owner-requested visual comparison."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a74, mouse-movement correction",
        "docs/VALIDATION.md, input evidence"
      ],
      "actual": "Both receipts mark a valid-sweeps check naming \u201cthe game's own pointer\u201d as passed. The code excludes that sweep from the checked set when pointerMoved is false. Both stage records report 300 posted moves, 0 px of Unity Y travel, and gamePointerMovedByPostedMoves false.",
      "blocking_rationale": "The named passing check repeats the input-coverage claim the owner explicitly asked to correct.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The passing check identifies the injected sweeps it exercised and reports the Unity pointer path separately as unobserved at 0 px.",
      "id": "R1-F9",
      "location": {
        "file": "tools/RuntimeHarness/AimSteadyScenario.cs",
        "line": 159
      },
      "priority": "P2",
      "requested_correction": "Make the check name, scenario description, and recorded input outcome agree with the measured pointer movement.",
      "requested_evidence": "A zero-travel result that credits the injected sweep and explicitly records the game's own pointer path as unexercised. Physical input remains an owner check.",
      "title": "The passing check credits a pointer path that measured zero travel",
      "trigger": "Window messages are posted successfully while Unity's pointer stays at the same height."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a71",
        "Document 2, DESKTOP native testing setup"
      ],
      "actual": "The candidate receipts establish KMFlightTest isolation, the new fixture name and party, and restoration for the two S08 runs. The packet supplies no readiness ledger covering controller preflight, supervised copy adoption, fixture provenance and SpiderCave preservation, the designated smoke result, or history-preserving Sprint 01 retirement.",
      "blocking_rationale": "The final checkpoint lacks evidence for the shared DESKTOP setup actions in the enrollment.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The authorized setup steps have verifiable dispositions, including any valid readiness results reused from before the handoff.",
      "id": "R1-F10",
      "location": {
        "file": null,
        "line": null
      },
      "priority": "P2",
      "requested_correction": "Supply a sanitized DESKTOP setup ledger referencing the existing controller and lab records. Identify any outstanding step and its specific blocker.",
      "requested_evidence": "The applicable check-project result including machine_problems, adoption and fixture records, smoke run and restoration, and supported retirement outcome after the active-work check.",
      "title": "The DESKTOP setup dispositions are missing from the review record",
      "trigger": "Reconciling the shared native prerequisites against the owner's December 13 authorization."
    },
    {
      "acceptance_ids": [
        "Document 1 \u00a74, #23 description and review disposition"
      ],
      "actual": "Commit bodies identify the three DATA corrections at c9495f0, 458d801, and a250b77. The developer report says the #23 description was corrected. The supplied evidence contains neither a readback of that text nor the #23 disposition.",
      "blocking_rationale": "The public-facing correction and historical review handoff are explicit #23 deliverables whose contents cannot be verified from a commit tree.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The #23 description records both hosts' measured input limits and keeps the flashing report open. The PR disposition identifies the earlier fixes and available evidence.",
      "id": "R1-F11",
      "location": {
        "file": null,
        "line": null
      },
      "priority": "P2",
      "requested_correction": "Provide a sanitized readback of the corrected #23 description and its DATA review disposition, identifying any unavailable historical records.",
      "requested_evidence": "PR text and a comment identifier showing the measured pointer ranges, open physical check, fix SHAs, and retained limitations.",
      "title": "The #23 description correction and historical disposition are unverified",
      "trigger": "Verifying the owner-facing record without network access to the PR."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s08-aim-20261213113138-813c-r01-c3d239",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "On the tested DESKTOP binary, the injected legal sweeps produced zero refused frames. The vertical aim showed the current-height cue, the unreachable point showed a genuine refusal, and the subsequent reachable aim turned green one frame after its answer. The helper produced a nonempty recording according to the receipt.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie's physical Ctrl-and-mouse playtest, including the original flashing report and the appearance of the neutral cue.",
      "At the consolidated stack handoff, the owner's decisions on continuous pilot pricing, the up-to-10 cm holdback, and the default-off pilot."
    ],
    "scope_reviewed": "Final #23 candidate against main, including the full feature diff and a focused review of the recording helper and DESKTOP native setup added since a250b77. The #24 climb, #25 compatibility matrix, and consolidated publication belong to their separate enrollments.",
    "unresolved_questions": [
      "Whether earlier DESKTOP receipts establish the gate-before-push sequence and the reported first-attempt and comparison outcomes.",
      "Whether the final Flight-only GIF visibly resolves the tooltip obstruction and whether the staged Call of the Wild assembly was active in the cited run."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
