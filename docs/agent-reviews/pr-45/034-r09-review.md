<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r09-review part=1/1 sha256=3d223a822d27bf320a339383a5f524b7a1b8cdb34542625a3ff72aa21ac944d2 -->
### Codex GPT-6.3 Astra — review — round 9 — candidate `2d685aedec`

**Decision:** `changes_required` — The timeout harness and completed-refusal feedback repairs are verified. The R44 control still omits historical planner work. R46 still has a double eligibility check that can lose an eligible confirmation, and the required adapter tests remain incomplete.

Continuation for Claude

Keep the verified repairs and the new rendering measurements. For R44, account for the former planner's positive-lift rule in the comparative workload, or demonstrate equivalent cap work on the measured route. Report the cap counts and full quote costs together.

For R46, preserve one eligibility decision from the fresh press through consumption, including when processing crosses the half-second boundary. Exercise both adapters' production confirmation sequences with controlled callback ordering and observable outcomes. Game-independent production code with injected input, clock, route delivery and effect observers can establish the sequencing without executing Unity offline. Keep engine claims limited to native observations. Correct the evidence page's descriptions of adapter coverage and call sites.

Preserve the original frozen passes, exhausted-cell limits, guarded runtime procedures, the owner's R29 and Q4 decisions, version and defaults, and the private evidence boundary. No new full matrix or repeat of the exhausted pending-click cell is requested. S17-2 through S17-4 remain later work.

#### Findings

**R2-F3** · P2 · evidence_gap · blocks readiness — The before-R44 control still uses R44's reduced cap workload
- Location: `src/KingmakerFlight/Native/FloorProbe.cs:317`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:993-1000; origin: new_evidence (The new comparison restores fine caps but exposes a remaining difference in the specific cap-refinement rule R44 changed. This is the existing unresolved cost comparison.)
- Consequence: The comparison can overstate the added cost of R44 because it omits the planner work saved by the new lift tolerance.
- Evidence: At 9450473, HeadroomSampling.cs:34 and FloorProbe.cs:266 refine caps for any positive lift. Current FloorProbe.cs:317 calls HeadroomSampling.cs:64–68 in both modes. HeadroomSamplingTests.cs:52 establishes that 3–4 mm of lift now produces zero extra samples over 0.2 m, where the former rule produced seven. FREEZE-2.md:237–242 records a substantial historical cap-count difference on the separate exploration route. Lines 993–998 omit this policy difference from the new comparison.
- Trigger: A route requires planning and has ordinary stations with positive support lift no greater than 5 mm.
- Expected: The comparable former workload includes the coarse route sweep and the historical positive-lift cap refinement, or demonstrates that the modeled cap workload is equivalent on the measured route.
- Actual: The repaired control retains planner refinement, but both modes call the current HeadroomSampling.Between. Before R44, any positive lift triggered extra cap samples. The current implementation requires more than 5 mm. The reported 1.58–1.65 ms control therefore includes R44's reduction in planner work. The new record reports sweep counts without the corresponding cap workloads or evidence that the two cap policies coincide on this route.
- Why it blocks / does not: R44 explicitly requires the quote's before-and-after cost. The current control isolates sweep refinement while retaining the new planner optimization on both sides.
- Requested correction: Account for the former lift predicate in the lab-only comparison or establish equivalent cap work from retained route observations. Preserve production safety checks and label any remaining modeled differences.
- Requested evidence: Give revision-bound route distance, sweep and cap sample counts, planning outcomes and elapsed uncached whole-quote costs for both policies. Retain the verified recheck properties and historical exploration readings.

**R2-F7** · P1 · evidence_gap · blocks readiness — The confirmation tests still bypass both adapters' event sequences
- Location: `tests/KingmakerFlight.Tests/HeldOfferTests.cs:171`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,mission,evidence:source:tools/RuntimeHarness/DirectTurnScenario.cs:185,evidence:source:tests/KingmakerFlight.Tests/KingmakerFlight.Tests.csproj:38-42,evidence:source:docs/evidence/s17/FREEZE-2.md:1004-1008; origin: new_evidence (The new timeout scenario and the test project's references are offered as grounds for the rebuttal. They establish the native dependency and the narrower scenario scope, leaving the owner-required adapter sequences untested.)
- Consequence: The passing tests can miss an eligible press discarded during processing, a changed approval, duplicate commitment or effects following cancellation or expiry.
- Evidence: HeldOfferTests.cs:161–249 calls the same helpers under both labels. FlightPadDestinations.cs:141–142 and FlightAim.cs:943–951,1004–1137 implement the pad path. FlightDestinations.cs:437–513 implements the mouse path. DirectTurnScenario.cs:185 excludes pending and PadPassageScenario.cs:94–119 requires drawnAllowed. FREEZE-2.md:754–760 records no live-owner reading, while lines 910–915 and 948–954 overstate the tested adapter coverage.
- Trigger: A moving return receives a route callback immediately before or after a fresh confirmation on the searching cue.
- Expected: Controlled tests drive both adapter paths, or their actual shared production sequence including input and callback handling, through approval and observable disposition.
- Actual: The offline tests still use the adapter flag only for assertion labels. Both callback timestamps are applied after approval in the orchestration test, and the window test operates independently of the input and dispatch paths. The new timeout variant deliberately excludes the pending press. The native pad passage confirms an already allowed stationary offer. Neither supplies the required controlled moving confirmation sequences. The evidence page also continues to identify the mouse and pad call sites in reverse.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries. The lack of game references in the offline project does not remove that requirement or preclude testing a shared production sequence against fakes.
- Requested correction: Exercise production event ordering with controllable input, clock, callback and observable effect boundaries. Correct the coverage and call-site descriptions. Retain the new rendering timestamps and keep exhausted native cells blocked.
- Requested evidence: Show each adapter on the second pending frame and either side of 0.5 seconds, with route delivery immediately before and after the press. Establish one commitment for unchanged or cheaper permitted terms, fresh approval for higher price or changed risk, and no stale reuse, duplicate action, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Distinguish observed test effects from native engine observations.

**R9-F1** · P2 · defect · blocks readiness — Both adapters can expire an eligible press while processing it
- Location: `src/KingmakerFlight/Native/FlightAim.cs:1064`; acceptance: R46, Pro 1
- Basis: `requirement` — exit:1,mission,amendment:1; origin: earlier_omission (Tracing the adapters to evaluate the rebuttal exposed a separate pre-consumption timing defect. The earlier redraw exception was fixed. This remaining double sample directly affects the half-second boundary and one-press behavior the owner explicitly requires at this checkpoint.); continues R2-F7, R3-F1
- Consequence: An unchanged permitted redirect can be refused or require another confirmation solely because processing the first press took it past the cutoff.
- Evidence: FlightPadDestinations.cs:141–142,216 forwards only the confirmation boolean. FlightAim.cs:1004,1052–1067 samples eligibility again after preview servicing. FlightDestinations.cs:437–450 repeats the eligibility check through FlightAim.cs:1213–1224. AimPlan.cs:440–444 accepts elapsed time through 0.5 seconds. The two production reads can therefore disagree on the same fresh edge.
- Trigger: A fresh confirmation is sampled just within the half-second window on a searching cue, and the clock crosses 0.5 seconds before the second eligibility read while the owner and approved terms remain unchanged.
- Expected: Eligibility is determined once at the fresh press and retained with the displayed offer. Later route, owner, movement and risk checks still govern whether the approved order can execute.
- Actual: PreparePad admits the fresh button edge using HeldSince, then FlightAim.Poll calls PreviewRouteWhenStill and samples HeldSince again. The mouse similarly calls HeldSince in PressDecision and immediately repeats it through HoldForSearch. Each call reads Time.realtimeSinceStartup. If the second read crosses the cutoff, the pad loses its held approval and the mouse falls through to an unapproved click even though the original press qualified.
- Why it blocks / does not: OWNER AMENDMENT 1 requires capturing the eligible offer before replacing route data and consuming it once on a fresh press. Re-evaluating the press time during processing violates that rule.
- Requested correction: Carry the press-time eligibility and rendered terms through both input paths without re-reading the eligibility clock. Continue to invalidate changed owners, targets, orders and unsafe or unapproved terms.
- Requested evidence: Use a controlled clock where the fresh press qualifies just inside 0.5 seconds and subsequent processing crosses the cutoff. Verify that the unchanged permitted order commits once on both adapters. A first press beyond the cutoff must approve nothing and receive the appropriate feedback.

#### Prior finding assessments

- **R2-F3** — `fix_rejected` — Restoring planner refinement and timing uncached complete quotes are verified improvements. The control still uses the new 5 mm lift tolerance instead of the former positive-lift predicate, and the new records do not establish equivalent cap workloads.
- **R2-F7** — `rebuttal_rejected` — The new latch records the start frame and time of an allowed rendering sequence, accepts delivery-frame rendering and supports the published native timing observations. The remaining rebuttal does not resolve OWNER AMENDMENT 1's explicit adapter tests. A production confirmation sequence can be exercised with fake input and effect boundaries without running the game's command, rule or debit systems offline. The reported native scenarios do not cover the missing sequences.
- **R8-F1** — `fix_verified` — The harness resolves fields or properties, writes and reads back the candidate's deadline, and reads the answer timestamp. The new scenario selects the three intended samples while omitting the exhausted pending case. Both stacks report exact deadline readback, a late answer 0.02 seconds beyond the deadline, no untaken answer, one request and refusal each, and outbound resumption. The separate inTime verdict failure remains visible.
- **R8-F2** — `fix_verified` — HeldOffer records the rendered cue and PreparePad selects the pending-search instruction or completed refusal reason accordingly. The candidate gate passed the new centered-press feedback test and existing held-button and expired-offer tests. The unapproved path does not forward a confirmation.

#### Evidence assessment

- **Inspected:** Mission, OWNER AMENDMENTS 1–3, applicable repository instructions, developer report, transcript guide, prior findings ledger and controller gate artifacts.; The six published s17-r9a run IDs and observations on 093eb308. Both stacks report passing turn-sill and pad-passage runs. Both timeout variants report passing harness checks and a failed outer inTime verdict.; Historical 9450473 sampling and quote implementation, current planner and sweep, comparison instrumentation, pending-click attempts, frozen status and sanitized handoff inventory.
- **Executed verification:** Confirmed HEAD and the mission and amendment hashes against the controller inputs. Inspected the complete 33304b76..2d685aed repair diff and confirmed that only FREEZE-2.md changed after 093eb308.; Verified the controller's candidate-bound test receipt, matching log SHA-256, exit code 0 and unchanged worktree. The log records 856 behavior tests, 7 build-input tests and 113 runtime-lab self-tests passing, including the new pad feedback test.; Independently counted 260 distinct frozen run IDs. The published table contains 246 completed runs and 14 launch failures, with harness pass counts of 53, 52 and 52. The documented verdict reconciliation gives 137 gate passes and 109 failures.
- **Source inspection only:** Traced field/property reflection, delayed callback delivery, deadline expiry, generation checks, route retries, cancellation and outbound resumption through the harness and product.; Traced pad sampling and feedback, mouse ground-click handling, offer capture, owner continuity, route verification, price and risk approval, commitment, roll and movement accounting.; Compared historical and current cap refinement, timed quote planning, cache invalidation, stage sweeps and the restoration of the production quote after measurement.
- **Required gaps:** The before-R44 timing control still uses the current lift tolerance for planner caps.; The required callback-boundary sequences through both input adapters have not been established. The production paths also resample eligibility after the fresh press.
- **Limitations:** The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log, without raw native run folders, preflight receipts or private handoff files. Native observations were assessed from the sanitized records and their implementation.; The read-only review did not execute a build, launch Kingmaker or access the live installation. The s17-r9a native observations belong to 093eb308.; The live-owner pending-click cell remains blocked after two attempts. The outer reversal verifier stops at inTime before independently checking late and untaken.

#### Summary

- **Delivered behavior:** The repair restores timeout diagnostics, distinguishes completed pad refusals from searching, retains planner refinement in the cost control and records the first allowed rendering of the current target sequence. The original frozen evidence retains items 1, 2 and 10 as met within their recorded scope and items 3–9 open.
- **Scope reviewed:** Round 8 repair against the effective freeze-2 contract. Examined the adjacent mouse and pad input paths, route callback and timeout handling, offer and redirect approval, order commitment, planner sampling and cache behavior, native scenario selection and verdict logic, gate receipt, frozen run inventory and handoff evidence.
- **Pending later-phase work:** S17-2 save qualification.; S17-3 disable and recovery cells, including the outstanding lockout and teleport-pin observations.; S17-4 controller qualification, including moving redirection and independent passage measurements.
- **Unresolved questions:** The actual cost of the former planner's cap workload on the timed turn-sill route remains unestablished.; The live-owner pending-click case has no native reading after the permitted attempts. The static pad passage does not establish moving redirection.
- **Remaining owner review:** Visual acceptance of the marker, glide and combat-log presentation, and physical controller feel.; The bounded practice checks for Shift, the spell arch, moving pad reversal, lockout, knock-out and open-sky exit.; Final product and release decisions. R29(b) and Q4(b) are already decided.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b3a5-733d-7382-9fb8-e6631ad62972`, duration 393.4s, response sha256 `f70936c8fe4dd3d4f2fa66fa2bfedb9bcf4ae6ea6f2266e3ce6e423cca9c7e8c`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r09-d60621`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "2d685aedec4aa0a96eda5c4f5c7de9cd106c4f16",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The timeout harness and completed-refusal feedback repairs are verified. The R44 control still omits historical planner work. R46 still has a double eligibility check that can lose an eligible confirmation, and the required adapter tests remain incomplete.\n\nContinuation for Claude\n\nKeep the verified repairs and the new rendering measurements. For R44, account for the former planner's positive-lift rule in the comparative workload, or demonstrate equivalent cap work on the measured route. Report the cap counts and full quote costs together.\n\nFor R46, preserve one eligibility decision from the fresh press through consumption, including when processing crosses the half-second boundary. Exercise both adapters' production confirmation sequences with controlled callback ordering and observable outcomes. Game-independent production code with injected input, clock, route delivery and effect observers can establish the sequencing without executing Unity offline. Keep engine claims limited to native observations. Correct the evidence page's descriptions of adapter coverage and call sites.\n\nPreserve the original frozen passes, exhausted-cell limits, guarded runtime procedures, the owner's R29 and Q4 decisions, version and defaults, and the private evidence boundary. No new full matrix or repeat of the exhausted pending-click cell is requested. S17-2 through S17-4 remain later work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD and the mission and amendment hashes against the controller inputs. Inspected the complete 33304b76..2d685aed repair diff and confirmed that only FREEZE-2.md changed after 093eb308.",
      "Verified the controller's candidate-bound test receipt, matching log SHA-256, exit code 0 and unchanged worktree. The log records 856 behavior tests, 7 build-input tests and 113 runtime-lab self-tests passing, including the new pad feedback test.",
      "Independently counted 260 distinct frozen run IDs. The published table contains 246 completed runs and 14 launch failures, with harness pass counts of 53, 52 and 52. The documented verdict reconciliation gives 137 gate passes and 109 failures."
    ],
    "inspected": [
      "Mission, OWNER AMENDMENTS 1\u20133, applicable repository instructions, developer report, transcript guide, prior findings ledger and controller gate artifacts.",
      "The six published s17-r9a run IDs and observations on 093eb308. Both stacks report passing turn-sill and pad-passage runs. Both timeout variants report passing harness checks and a failed outer inTime verdict.",
      "Historical 9450473 sampling and quote implementation, current planner and sweep, comparison instrumentation, pending-click attempts, frozen status and sanitized handoff inventory."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log, without raw native run folders, preflight receipts or private handoff files. Native observations were assessed from the sanitized records and their implementation.",
      "The read-only review did not execute a build, launch Kingmaker or access the live installation. The s17-r9a native observations belong to 093eb308.",
      "The live-owner pending-click cell remains blocked after two attempts. The outer reversal verifier stops at inTime before independently checking late and untaken."
    ],
    "required_gaps": [
      "The before-R44 timing control still uses the current lift tolerance for planner caps.",
      "The required callback-boundary sequences through both input adapters have not been established. The production paths also resample eligibility after the fresh press."
    ],
    "source_inspection_only": [
      "Traced field/property reflection, delayed callback delivery, deadline expiry, generation checks, route retries, cancellation and outbound resumption through the harness and product.",
      "Traced pad sampling and feedback, mouse ground-click handling, offer capture, owner continuity, route verification, price and risk approval, commitment, roll and movement accounting.",
      "Compared historical and current cap refinement, timed quote planning, cache invalidation, stage sweeps and the restoration of the production quote after measurement."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The repaired control retains planner refinement, but both modes call the current HeadroomSampling.Between. Before R44, any positive lift triggered extra cap samples. The current implementation requires more than 5 mm. The reported 1.58\u20131.65 ms control therefore includes R44's reduction in planner work. The new record reports sweep counts without the corresponding cap workloads or evidence that the two cap policies coincide on this route.",
      "basis": {
        "consequence": "The comparison can overstate the added cost of R44 because it omits the planner work saved by the new lift tolerance.",
        "evidence": "At 9450473, HeadroomSampling.cs:34 and FloorProbe.cs:266 refine caps for any positive lift. Current FloorProbe.cs:317 calls HeadroomSampling.cs:64\u201368 in both modes. HeadroomSamplingTests.cs:52 establishes that 3\u20134 mm of lift now produces zero extra samples over 0.2 m, where the former rule produced seven. FREEZE-2.md:237\u2013242 records a substantial historical cap-count difference on the separate exploration route. Lines 993\u2013998 omit this policy difference from the new comparison.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new comparison restores fine caps but exposes a remaining difference in the specific cap-refinement rule R44 changed. This is the existing unresolved cost comparison.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:993-1000",
        "related_to": []
      },
      "blocking_rationale": "R44 explicitly requires the quote's before-and-after cost. The current control isolates sweep refinement while retaining the new planner optimization on both sides.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The comparable former workload includes the coarse route sweep and the historical positive-lift cap refinement, or demonstrates that the modeled cap workload is equivalent on the measured route.",
      "id": "R2-F3",
      "location": {
        "file": "src/KingmakerFlight/Native/FloorProbe.cs",
        "line": 317
      },
      "priority": "P2",
      "requested_correction": "Account for the former lift predicate in the lab-only comparison or establish equivalent cap work from retained route observations. Preserve production safety checks and label any remaining modeled differences.",
      "requested_evidence": "Give revision-bound route distance, sweep and cap sample counts, planning outcomes and elapsed uncached whole-quote costs for both policies. Retain the verified recheck properties and historical exploration readings.",
      "title": "The before-R44 control still uses R44's reduced cap workload",
      "trigger": "A route requires planning and has ordinary stations with positive support lift no greater than 5 mm."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The offline tests still use the adapter flag only for assertion labels. Both callback timestamps are applied after approval in the orchestration test, and the window test operates independently of the input and dispatch paths. The new timeout variant deliberately excludes the pending press. The native pad passage confirms an already allowed stationary offer. Neither supplies the required controlled moving confirmation sequences. The evidence page also continues to identify the mouse and pad call sites in reverse.",
      "basis": {
        "consequence": "The passing tests can miss an eligible press discarded during processing, a changed approval, duplicate commitment or effects following cancellation or expiry.",
        "evidence": "HeldOfferTests.cs:161\u2013249 calls the same helpers under both labels. FlightPadDestinations.cs:141\u2013142 and FlightAim.cs:943\u2013951,1004\u20131137 implement the pad path. FlightDestinations.cs:437\u2013513 implements the mouse path. DirectTurnScenario.cs:185 excludes pending and PadPassageScenario.cs:94\u2013119 requires drawnAllowed. FREEZE-2.md:754\u2013760 records no live-owner reading, while lines 910\u2013915 and 948\u2013954 overstate the tested adapter coverage.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new timeout scenario and the test project's references are offered as grounds for the rebuttal. They establish the native dependency and the narrower scenario scope, leaving the owner-required adapter sequences untested.",
        "reference": "exit:1,amendment:1,mission,evidence:source:tools/RuntimeHarness/DirectTurnScenario.cs:185,evidence:source:tests/KingmakerFlight.Tests/KingmakerFlight.Tests.csproj:38-42,evidence:source:docs/evidence/s17/FREEZE-2.md:1004-1008",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires driving both adapters around the callback and half-second boundaries. The lack of game references in the offline project does not remove that requirement or preclude testing a shared production sequence against fakes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Controlled tests drive both adapter paths, or their actual shared production sequence including input and callback handling, through approval and observable disposition.",
      "id": "R2-F7",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeldOfferTests.cs",
        "line": 171
      },
      "priority": "P1",
      "requested_correction": "Exercise production event ordering with controllable input, clock, callback and observable effect boundaries. Correct the coverage and call-site descriptions. Retain the new rendering timestamps and keep exhausted native cells blocked.",
      "requested_evidence": "Show each adapter on the second pending frame and either side of 0.5 seconds, with route delivery immediately before and after the press. Establish one commitment for unchanged or cheaper permitted terms, fresh approval for higher price or changed risk, and no stale reuse, duplicate action, roll, debit or renewed hold after refusal, owner change, edit, Stop, cancellation or expiry. Distinguish observed test effects from native engine observations.",
      "title": "The confirmation tests still bypass both adapters' event sequences",
      "trigger": "A moving return receives a route callback immediately before or after a fresh confirmation on the searching cue."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "PreparePad admits the fresh button edge using HeldSince, then FlightAim.Poll calls PreviewRouteWhenStill and samples HeldSince again. The mouse similarly calls HeldSince in PressDecision and immediately repeats it through HoldForSearch. Each call reads Time.realtimeSinceStartup. If the second read crosses the cutoff, the pad loses its held approval and the mouse falls through to an unapproved click even though the original press qualified.",
      "basis": {
        "consequence": "An unchanged permitted redirect can be refused or require another confirmation solely because processing the first press took it past the cutoff.",
        "evidence": "FlightPadDestinations.cs:141\u2013142,216 forwards only the confirmation boolean. FlightAim.cs:1004,1052\u20131067 samples eligibility again after preview servicing. FlightDestinations.cs:437\u2013450 repeats the eligibility check through FlightAim.cs:1213\u20131224. AimPlan.cs:440\u2013444 accepts elapsed time through 0.5 seconds. The two production reads can therefore disagree on the same fresh edge.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Tracing the adapters to evaluate the rebuttal exposed a separate pre-consumption timing defect. The earlier redraw exception was fixed. This remaining double sample directly affects the half-second boundary and one-press behavior the owner explicitly requires at this checkpoint.",
        "reference": "exit:1,mission,amendment:1",
        "related_to": [
          "R2-F7",
          "R3-F1"
        ]
      },
      "blocking_rationale": "OWNER AMENDMENT 1 requires capturing the eligible offer before replacing route data and consuming it once on a fresh press. Re-evaluating the press time during processing violates that rule.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Eligibility is determined once at the fresh press and retained with the displayed offer. Later route, owner, movement and risk checks still govern whether the approved order can execute.",
      "id": "R9-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 1064
      },
      "priority": "P2",
      "requested_correction": "Carry the press-time eligibility and rendered terms through both input paths without re-reading the eligibility clock. Continue to invalidate changed owners, targets, orders and unsafe or unapproved terms.",
      "requested_evidence": "Use a controlled clock where the fresh press qualifies just inside 0.5 seconds and subsequent processing crosses the cutoff. Verify that the unchanged permitted order commits once on both adapters. A first press beyond the cutoff must approve nothing and receive the appropriate feedback.",
      "title": "Both adapters can expire an eligible press while processing it",
      "trigger": "A fresh confirmation is sampled just within the half-second window on a searching cue, and the clock crosses 0.5 seconds before the second eligibility read while the owner and approved terms remain unchanged."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "Restoring planner refinement and timing uncached complete quotes are verified improvements. The control still uses the new 5 mm lift tolerance instead of the former positive-lift predicate, and the new records do not establish equivalent cap workloads."
    },
    {
      "assessment": "rebuttal_rejected",
      "finding_id": "R2-F7",
      "rationale": "The new latch records the start frame and time of an allowed rendering sequence, accepts delivery-frame rendering and supports the published native timing observations. The remaining rebuttal does not resolve OWNER AMENDMENT 1's explicit adapter tests. A production confirmation sequence can be exercised with fake input and effect boundaries without running the game's command, rule or debit systems offline. The reported native scenarios do not cover the missing sequences."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F1",
      "rationale": "The harness resolves fields or properties, writes and reads back the candidate's deadline, and reads the answer timestamp. The new scenario selects the three intended samples while omitting the exhausted pending case. Both stacks report exact deadline readback, a late answer 0.02 seconds beyond the deadline, no untaken answer, one request and refusal each, and outbound resumption. The separate inTime verdict failure remains visible."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R8-F2",
      "rationale": "HeldOffer records the rendered cue and PreparePad selects the pending-search instruction or completed refusal reason accordingly. The candidate gate passed the new centered-press feedback test and existing held-button and expired-offer tests. The unapproved path does not forward a confirmation."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r09-d60621",
  "round": 9,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair restores timeout diagnostics, distinguishes completed pad refusals from searching, retains planner refinement in the cost control and records the first allowed rendering of the current target sequence. The original frozen evidence retains items 1, 2 and 10 as met within their recorded scope and items 3\u20139 open.",
    "pending_later_phase_work": [
      "S17-2 save qualification.",
      "S17-3 disable and recovery cells, including the outstanding lockout and teleport-pin observations.",
      "S17-4 controller qualification, including moving redirection and independent passage measurements."
    ],
    "remaining_owner_review": [
      "Visual acceptance of the marker, glide and combat-log presentation, and physical controller feel.",
      "The bounded practice checks for Shift, the spell arch, moving pad reversal, lockout, knock-out and open-sky exit.",
      "Final product and release decisions. R29(b) and Q4(b) are already decided."
    ],
    "scope_reviewed": "Round 8 repair against the effective freeze-2 contract. Examined the adjacent mouse and pad input paths, route callback and timeout handling, offer and redirect approval, order commitment, planner sampling and cache behavior, native scenario selection and verdict logic, gate receipt, frozen run inventory and handoff evidence.",
    "unresolved_questions": [
      "The actual cost of the former planner's cap workload on the timed turn-sill route remains unestablished.",
      "The live-owner pending-click case has no native reading after the permitted attempts. The static pad passage does not establish moving redirection."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
