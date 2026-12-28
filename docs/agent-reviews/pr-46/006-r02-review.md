<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r02-review part=1/2 sha256=c15b272d264740685f13f760e8cf4174b9b581d92e996b7366a82e2b9fb11466 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 2 — candidate `3aa7e1b92a`

**Decision:** `changes_required` — The clean candidate gate passed, and six earlier findings are resolved. Nine remain open. The repair also stops a native walk that should remain held for a low passage. The remaining confirmation, measurement and evidence gaps prevent final readiness.

Continuation for Claude

Preserve the verified panel eligibility, risk wording, stopping-step, pause-detection, climbing-return and diagnostic repairs. Close the remaining confirmation gaps for completed Flight-issued replacements and held panel presses. Restrict the native-agent stop to genuine replacements and protect uninterrupted passage traversal.

Correct the climb, moving-pad, formation and handoff observations so they distinguish the required player actions from the false positives described in the findings. Bind Q4 to the accepted order. Reconcile the retained-record table with the actual verifier execution order and supply the missing sanitized settlement and handoff receipts.

Use targeted offline counterexamples first. Preserve every failed attempt and blocked disposition. Only materially different controlled setups may provide further native evidence within the existing attempt limits. Use the guarded isolated lab and approved controller workflow. Keep unavailable observations explicitly unobserved, retain the existing geometry and spending limits, and avoid repeating the full qualification matrix. Keep private materials private and leave merge, release and hands-on acceptance to the owner.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Climb approval can survive a completed Flight replacement or a held panel press
- Location: `src/KingmakerFlight/Native/FlightAim.cs:366`; acceptance: A3, A4
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F1. The repair covers external commands and mode epochs but leaves required Flight-issued replacement and held-input cases unresolved.)
- Consequence: A press intended to start a fresh confirmation can roll and initiate a climb against a different course history.
- Evidence: FlightAim.cs lines 364-367, 2335-2386 and 2499-2507 exclude Flight's own moves from the epoch. Lines 2555-2557 remove completed legs. ClimbConfirmations.cs lines 107-112 permit any later null order. FlightPanel.cs lines 471-502 omit the epoch from the held view, while FlightPilot.cs lines 720-743 refresh the shown risk.
- Trigger: On an acting turn with the pilot enabled, offer Page Up, complete a short level click at unchanged height and speed, then press Page Up again within the confirmation window. Alternatively, hold Confirm through an intervening command and a panel refresh.
- Expected: A genuine replacement invalidates that flyer's old confirmation even if the replacement has already finished. A held confirmation remains bound to the circumstances at pointer-down.
- Actual: The command epoch skips every command issued while Flight's issuing counter is positive. A new Flight-issued level course can finish before the next key press, leaving the original epoch unchanged and CurrentOrderOf null. ClimbConfirmations.Same accepts that null. A held panel press also records no command epoch, so a later panel refresh can rebind the displayed risk after a replacement while the original mouse press remains eligible.
- Why it blocks / does not: A3 explicitly prohibits confirmation surviving a replaced order.
- Requested correction: Track accepted independent Flight orders as well as external command changes. Preserve progress and natural completion of the original order. Bind held panel confirmation to the relevant command and mode history through release.
- Requested evidence: Offer a climb, issue a short Flight level move on the same turn, let it finish within five seconds, then press again. Require a new offer and zero rolls. Exercise replacement and Stop during a held panel press, alongside unchanged-order, mode-round-trip and two-flyer controls.

**R1-F5** · P1 · evidence_gap · blocks readiness — The climb checks still cannot establish control equivalence and cross-mode retry
- Location: `tools/RuntimeHarness/ClimbChecksScenario.cs:455`; acceptance: A1, A2, A3, A4
- Basis: `required_evidence` — mission,exit:1; origin: earlier_omission (This continues R1-F5. The added per-flyer clear and delivery counter improve the evidence, but the mission's required refusal, retry and original-input observations remain missing.)
- Consequence: A lost click, a different flight, an early clearance or a broken original pad route can still produce the claimed successful subchecks.
- Evidence: ClimbChecksScenario.cs lines 219-236, 244-262, 319-357, 389-456 and 479-504. DestinationCommit already records additional outcomes in AimScenario.cs. GamepadFlightInput.Handle routes the original confirm at lines 251-293. The frozen evidence at README.md lines 23 and 95 explicitly leaves real-time aiming unshown.
- Trigger: Fail a climb, switch combat modes, issue an aimed click that never reaches the intended refusal, and allow A's round to expire during B's control.
- Expected: Each switch demonstrates the same flyer's actual direct and aimed refusal, no extra execution or debit, and the first legal retry at the qualifying turn or game-clock boundary. The original controller path and both selected offers are observed.
- Actual: The real-time aimed lock attempt never became active. Both switch verdicts accept a refusal label and zero commits without establishing the click's refusal, absence of a fallback move or unchanged balance. The first flight serial is taken after the first switch. The game clock starts after B's control and its duration is unused. The original controller path is replaced by diagnostic PanelPress calls. The two-flyer verdict does not verify both displayed offers.
- Why it blocks / does not: The cross-mode consequence and control equivalence are central acceptance requirements.
- Requested correction: Bind the flight and clock before failure, observe the pause and qualifying boundary, and check the intended click's actual outcome and movement accounting. Verify B's eligibility while A is still locked. Drive the original controller confirmation handler and check both selected flyers' offers. Retain the real-time aim failure as unobserved until a valid setup exists.
- Requested evidence: Provide targeted observations or eligible controlled runs for both switch directions, the actual refusal and first retry, unchanged motion and balance on failure, one delivered failure message, one timed success and the original controller route. Include rejecting examples for an inactive or ignored click and premature clearance.

**R1-F6** · P1 · required_gap · blocks readiness — The moving-pad trial samples before the press and still admits invalid timing and column motion
- Location: `tools/RuntimeHarness/MovingPadScenario.cs:130`; acceptance: B
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F6. The new timing sample and cancel trial address portions of the original gap, but the required independent movement and actual press observations remain incomplete.)
- Consequence: The test can accept a flyer that stopped or changed ownership before the actual press, a late observation, or a mark displaced sideways by a plausible step. It cannot establish the full held-input and final-charge contract.
- Evidence: MovingPadScenario.cs lines 32-41, 92-144 and 146-156. VirtualPad.cs lines 89-95 and 114-119 schedule input for the following frame. FlightLab.Common.ps1 lines 4160-4183 permit the extended window and unsigned column displacement. Test-RuntimeLab.ps1 supplies distinct synthetic timing and press times that the harness does not actually sample.
- Trigger: Let the old order stop or change between the end-of-frame observation and the next virtual input poll, or supply a 0.32-second timing reading with a sideways offset equal to the estimated step.
- Expected: First green is independent of a controlled observation inside 0.20–0.30 seconds and the actual input poll. The same selected flyer, command and leg remain moving, and the column follows the measured directional tick.
- Actual: The timing and press observations are collected in the same frame before VirtualPad arms the next frame's input. Selection is a count, owner is a diagnostic description, and no issued-leg identity is checked. The verifier accepts timing through at least 0.33 seconds. The column allowance is still speed times delta applied to an unsigned distance. The held input ends when the delayed-answer helper returns, before completion is observed.
- Why it blocks / does not: The mission explicitly retains the 0.20–0.30 second observation and requires genuine confirmation while moving.
- Requested correction: Capture the actual input and aim polls, actor and leg identities, and the poll-to-tick displacement vector. Enforce the intended timing window without widening it. Hold confirmation through the relevant decision and completion observations and record the final movement and charge. Preserve the cancel and delayed-Stop controls.
- Requested evidence: Keep a 0.17-second first-green positive. Reject a 0.32-second controlled observation, a stop or substitution between the sample and actual press, a wrong-direction column offset, and duplicate execution. Report the resulting scoped reversal, column, cancel and Stop observations on each available stack.

**R1-F8** · P1 · required_gap · blocks readiness — The one-member formation controls can pass without the required intervention
- Location: `tools/RuntimeHarness/FormationScenario.cs:333`; acceptance: C
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F8. The cutscene diagnosis and newly added controls are useful, but their acceptance predicates do not establish the required in-transit behavior or retained regressions.)
- Consequence: A missing group dispatch, ineffective selection swap, dropped replacement, wrong endpoint or lingering formation marker can produce a passing control.
- Evidence: FormationScenario.cs lines 73-80, 176-212, 220-222, 234-277 and 290-334. FlightAim.OrderMarkerLive at line 4351 reads only confirmationMarker. FlightFormation.cs maintains separate slotMarkers and slotClovers. FormationProbe records interruptions without the complete required issue history. The frozen list contains single-flyer passage scenarios.
- Trigger: Leave Wings stationary when the group starts, or let the Fly recipient finish its earlier order before the replacement click. The current predicates do not require the intended change of command.
- Expected: The controls start from identified moving group members, demonstrate one genuine Stop or replacement, and establish the resulting slots, sources, heights, command history and marker cleanup.
- Actual: The new one-member trials wait 0.8 seconds without requiring a live group command on the affected member. Stop can pass when Wings never started. Replacement accepts zero new orders and a Fly-recipient miss below 1 m. Both controls force destinations off. The main verdict records the resulting selection without checking it. The marker observation excludes the formation markers and clovers, and the diagnostic scenario skips FormationTake.
- Why it blocks / does not: C requires the latest order, the existing 0.5 m tolerance, correct per-unit ownership and cleanup, and the shared passage and selection regressions.
- Requested correction: Require the old group command and measured progress before each intervention, assert selected identities, and account for actual replacement issuance and cancellation. Apply the 0.5 m bound and verify the relevant source, height and marker states. Complete the matched controls and shared passage and selection coverage away from the cutscene without suppressing legitimate interrupts.
- Requested evidence: Show rejecting cases for a never-started Wings move, zero replacements, a 0.75 m replacement miss and a leftover slot marker. Retain the original cutscene results and provide the eligible off/on mixed-party, Stop, replacement, passage and selection observations.

**R1-F9** · P1 · defect · blocks readiness — Q4 still derives its approval speed from live reads
- Location: `tools/RuntimeHarness/RedirectScenario.cs:310`; acceptance: D1
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (This continues R1-F9. The independent motion estimate rejects large errors, but no acceptance-bound speed is captured and a smaller correlated error still changes the required ceiling.)
- Consequence: A correlated speed error can still increase the permitted stopping charge beyond the accepted order's limit.
- Evidence: RedirectScenario.cs lines 308-320, 361-364 and 426-442. FlightApi.cs lines 508-511 and 1548-1559 recompute live terms. FlightAim.cs lines 2382-2386 omit committed speed and identity. In FlightLab.Common.ps1 lines 4447-4468, live readings of 3.16 and observed speed 3.048 permit allowance 0.158 and a 4.207 m debit on a 4.05 m quote. An actual 3.048 m/s approval permits only 4.2034 m including rounding.
- Trigger: Evaluate a reversal whose live speed readings consistently differ slightly from the speed actually bound to the accepted quote.
- Expected: The finite positive speed bound to the accepted level order is correlated with its identity and independently observed movement. The verifier derives the allowance from that approval.
- Actual: approvedTerms is computed from the current unit before the wait and confirming click. OrderTermsOf and FlightSpeedOf both read the live flight speed. The accepted order's diagnostic contains cost, DC and frame only. The verifier parses the first terms field and accepts a five-percent discrepancy from sampled movement, without identifying the actual accepted order.
- Why it blocks / does not: D1 explicitly requires verification against the observed accepted order before deriving Q4(b).
- Requested correction: Capture immutable approval terms and identity at the actual acceptance boundary and reconcile them with the relevant movement observations. Keep the independent formula, rounding, charge reconciliation and exact climbing ceiling.
- Requested evidence: Retain the 4.45 m rejection and 4.20 m positive. Reject the smaller correlated mismatch above, missing or foreign approval identity and an inappropriate post-acceptance speed substitution. Show scoped Wings and Fly controls. Keep the walker comparison unproven unless a materially suitable fixture exists.

**R1-F11** · P1 · evidence_gap · blocks readiness — The handoff trace misses the first review interval and cannot order expiry against movement
- Location: `tools/RuntimeHarness/RedirectScenario.cs:361`; acceptance: D2
- Basis: `required_evidence` — mission,exit:1; origin: earlier_omission (This continues R1-F11. Moving the sampler before the callback improves coverage but still misses the start of the required interval and the decision-to-tick ordering.)
- Consequence: Motion or debit at the beginning of the hold can escape detection, and movement before expiry can be attributed to resumption after expiry.
- Evidence: RedirectScenario.cs lines 302-320 and 358-370. AimConfirmation.OfferReview and Holds at lines 187-200 and FlightHandoff.cs lines 133-143 establish the earlier hold. FlightAim.cs line 3547 exposes commit pending only. HandoffSampler.cs lines 61-72 and FlightLab.Common.ps1 lines 4382-4415 do not compare the first held debit against the starting balance or order actual expiry against the movement tick.
- Trigger: Move or debit the flyer during the initial revised-offer review, then keep all recorded pending rows equal and resume the original command.
- Expected: The trace spans the last outbound tick, review start, confirmation, cancellation or expiry, first subsequent tick and corresponding debit, all bound to the actual commands.
- Actual: Sampling begins before the second click, after the revised offer has already held the old order for the review interval. AimCommitPending omits the review hold. LateUpdate snapshots provide no ordered expiry, cancellation or movement-tick events. The timeout verifier compares pending rows only with the first pending row, permits one such row and excludes aggregate held drift, time and debit.
- Why it blocks / does not: D2 requires zero motion and charge while held and evidence that expiry precedes resumption.
- Requested correction: Start capture before the first hold, observe the actual hold and decision events, and reconcile every held interval with its starting position, movement time and balance. Establish cancellation or expiry before the appropriate command moves. Keep the separate geometry and settlement checks.
- Requested evidence: Reject a 0.1 m displacement and debit during the initial review followed by constant pending rows, movement before expiry, and a substituted resumed command. Show in-time, late and untaken traces with the correct command, no extra request, roll, order or settlement, and the independent charge components.

**R1-F12** · P2 · evidence_gap · blocks readiness — The retained-record and frozen failure accounting contradicts the verifier
- Location: `docs/evidence/s18/README.md:211`; acceptance: D3
- Basis: `required_evidence` — mission,exit:2; origin: earlier_omission (This continues R1-F12. The requested table now exists, but its first-failure and skipped-check accounting remains materially inaccurate.)
- Consequence: The owner cannot distinguish evaluated checks, skipped checks and unobserved prerequisites or determine which failure needs correction.
- Evidence: README.md lines 30, 202-206 and 211-216 conflict with FlightLab.Common.ps1 lines 4088-4089, 4185-4228 and 7512-7536. RedirectScenario.cs lines 370 and 487-490 locate the distance reading and the actual pending prerequisite. MovingPadScenario.cs line 324 supplies VerticalReversals for the opposite-edit check.
- Trigger: Follow the frozen pad verdict to its timing or pending exception, or inspect the reported pending-sample precondition in the turn harness.
- Expected: Each retained and frozen result identifies the actual first failing predicate, the observations available at that point and the remaining independent checks, with later replay clearly separated.
- Actual: The evidence says a paused-pad failure skipped the vertical reversals and opposite edits. The verifier executes Assert-OppositeEdits first. The reported pending-sample precondition of 0.369 m is also read after the callback and is absent from the harness's CheckWhen prerequisite. The historical table attributes a skipped verifier to harness failure even though Get-RunVerdict invokes the movement verifier independently.
- Why it blocks / does not: D3 explicitly requires the actual first failing clause and independent checks it skipped, with historical verdicts preserved.
- Requested correction: Reconcile the table with the harness and verifier execution order. Identify the actual pending prerequisite or failed predicate and distinguish historical missing measurements from later observations. Preserve the recorded verdicts.
- Requested evidence: Provide run-linked first failures, relevant values, reached and skipped clauses and any separately executed replay results for the affected pad and turn records.

**R1-F13** · P1 · evidence_gap · blocks readiness — The frozen register omits the required separate landing and glide evidence
- Location: `docs/evidence/s18/README.md:26`; acceptance: —
- Basis: `required_evidence` — mission,exit:2; origin: earlier_omission (This narrows R1-F13 to the mission's explicitly required separate frozen records. The common candidate, scenario register, run IDs and reported restoration are credited.)
- Consequence: The previously missing glide account and the refused Land's continued legal course cannot be verified for the frozen candidate from the supplied evidence.
- Evidence: README.md lines 10-50, particularly 26-27. PadEdgeScenario.cs lines 268-304 produce separate settlement lines, native walk and expenditure. PadSupersessionScenario.cs lines 138-154 produces the moving-refusal readings. None of those readings appears in the supplied frozen record or controller transcript. Sprint 17 FREEZE-2.md lines 1400-1411 explain the earlier missing account.
- Trigger: Assess the frozen moving-landing and refused-Land results against the mission's explicit record requirement.
- Expected: The frozen run evidence includes the applicable separate glide and landing accounts and the refused-Land outcome, with independently reconciled expenditure on each stack.
- Actual: The frozen register now lists 34 scenario runs and eight cold-load processes against a common source and harness. The moving-land row gives only pass descriptions and the supersession row has no readings. The supplied evidence contains no separate glide and landing settlement readings or moving-refusal reconciliation for those runs.
- Why it blocks / does not: The finish requirements specifically include moving landing and refused Land with separate applicable records and sanitized per-run evidence.
- Requested correction: Extract the sanitized settlement observations from the retained frozen records, including both moving directions and the moving refusal. Preserve the existing run register and failed dispositions. Use the existing records before considering any additional permitted native work.
- Requested evidence: For FA 182920Z and CotW 191447Z give the glide and landing entries, native walk, shown price, spend and reconciliation. For 183118Z and 191704Z give the moving refusal, continued endpoint, quote, spend and settlement count. Keep raw logs private.

**R1-F14** · P2 · required_gap · blocks readiness — The private candidate handoff is asserted without a verifiable receipt
- Location: `docs/evidence/s18/README.md:191`; acceptance: —
- Basis: `requirement` — mission,exit:3; origin: earlier_omission (This continues R1-F14. The carry-forward list and recorded branch ancestry are resolved, while the required private delivery remains unverifiable from the supplied handoff record.)
- Consequence: The owner cannot independently identify the delivered archive and practice instructions as belonging to the exact tested candidate.
- Evidence: README.md lines 191 and 218-234, the developer report and the supplied evidence directory. The clean gate establishes the DLL hash, and Git establishes the source and parent. Neither establishes the contents of the private archive or the practice sheet.
- Trigger: Identify the exact archive and practice sheet delivered for the frozen candidate.
- Expected: The owner can identify the exact private package, its reopened DLL and manifest, the source and parent, and the fresh ten-minute practice sheet.
- Actual: The local tracking ref and parent agree with the submitted source, and the unresolved-case list is present. The evidence page says the ZIP was verified and a practice sheet exists, but supplies no package hash, manifest comparison receipt or candidate-specific practice-sheet reference. The controller evidence contains the test gate only.
- Why it blocks / does not: The candidate-specific verified package and practice handoff are explicit final deliverables.
- Requested correction: Supply a sanitized handoff receipt or an accessible controller evidence reference identifying the archive hash, reopened DLL and manifest comparison, candidate and parent, practice-sheet identifier and qualification limits. Keep private artifacts out of the public repository.
- Requested evidence: Provide the package digest, matching extracted DLL digest, manifest equality result bound to the tested source, and the candidate-specific practice-sheet reference alongside the confirmed head and parent.

**R2-F1** · P1 · defect · blocks readiness — The handoff repair stops a native walk that a low passage is supposed to retain
- Location: `src/KingmakerFlight/Native/FlightDestinations.cs:514`; acceptance: D2
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightDestinations.cs; origin: repair_regression (The R1-F10 repair added the native-agent stop to a shared retirement helper. Its existing low-passage caller deliberately retains the same walk, so this is a distinct regression in the repair.)
- Consequence: A default-controls click through a low passage can lose its native movement path or stall after the descent instead of continuing on the player's original move.
- Evidence: FlightDestinations.cs lines 265-280 and FlightHandoff.cs lines 47-51 track a native acting-turn click. FloorGuard.cs lines 134-140 and FlightAim.cs lines 3761-3823 adapt that move through HoldFor. VerticalOrders.cs lines 92-105 call RetireCourse unconditionally. The new FlightDestinations.cs lines 506-518 stop that agent with no keepingWalk exclusion. The frozen passage scenario uses destination controls on for its turn-based course and explicitly stops the separate held-move trial.
- Trigger: With the pilot and destination controls off, issue an ordinary airborne acting-turn click from rest whose remaining path requires Flight to descend or land before the native move continues.
- Expected: Only an actual replacement stops the tracked native agent. A descent or landing that adapts the same player's native move holds it and permits it to continue.
- Actual: RetireCourse now calls AgentASP.Stop for an unfinished tracked native walk in turn-based combat even when BeginVertical is executing under keepingWalk for the same native passage. The new stop occurs before the existing keepWalk guard that prevents interrupting that command.
- Why it blocks / does not: The mission requires preserving existing movement and interruption contracts while repairing the replacement handoff.
- Requested correction: Scope the new native-agent stop to retirement for a genuine replacement. Preserve the existing held-passage path and its original command while retaining the corrected reversal geometry.
- Requested evidence: Exercise an acting-turn native click from rest with pilot and destinations off through an uninterrupted low-passage hold. Show the same command continuing after the height change without an agent stop or extra order. Retain a genuine replacement control showing the old agent stopped and the climbing-return geometry within 0.2 m.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — External walk replacement and mode epochs are repaired. A completed Flight-issued replacement and a held panel press still escape the required invalidation.
- **R1-F2** — `fix_verified` — The panel now records actual maneuver eligibility separately from the note and resets AllowedSinceFrame while refused. Both panel and original controller confirmation use the prior-allowed-frame protection. The new panel-after-lock observation is reported on both stacks.
- **R1-F3** — `fix_verified` — The real-time label now reaches the pilot DC, chance and consequence formatting. Direct and aimed failure messages and the added-risk wording use the applicable mode. Native delivery coverage remains separately assessed under R1-F5.
- **R1-F4** — `fix_verified` — The exception now uses the measured movement-tick displacement, heading and tick delta, consumes the allowance once, and preserves the general displacement threshold. The stopping-step tests passed, including adverse direction and magnitude cases.
- **R1-F5** — `fix_rejected` — The per-flyer clear observation, stale native walk trial and combat-log delivery counter improve coverage. Actual aimed refusal, complete clock and flight continuity, both displayed offers and the original controller route remain unestablished.
- **R1-F6** — `fix_rejected` — First green, a later timing sample, command identity and cancel are now present. The press is still sampled before input, the timing predicate exceeds 0.30 seconds, and the column and held-input observations remain insufficient.
- **R1-F7** — `fix_verified` — The verifier now rejects false or missing game-pause observations, with passing negative fixtures. The instrumented records distinguish an unheld pause setup from movement under confirmed pause. The paid paused behavior itself remains unobserved after the bounded setup attempts.
- **R1-F8** — `fix_rejected` — The cutscene trace credibly identifies the common interruption and the new Stop and replacement trials are useful. Their predicates still admit incomplete dispatch, wrong replacement distance and unobserved marker or selection failures.
- **R1-F9** — `fix_rejected` — The independent formula, required 4.45 m rejection, 4.20 m positive and additional motion estimate are credited. The purported approval terms are another live read, and smaller correlated mismatches still pass.
- **R1-F10** — `fix_verified` — The new agent stop addresses the demonstrated reversal carryover. The reported controlled geometry discrepancies are +0.020 m and -0.032 m against the unchanged 0.2 m limit, with the separate climbing ceiling intact. The shared-helper regression and incomplete event trace are assessed separately.
- **R1-F11** — `fix_rejected` — Sampling now begins before the confirming callback and checks the resumed command tag. It still starts after review begins and does not establish the first held debit or actual expiry-to-tick order.
- **R1-F12** — `fix_rejected` — The retained-record table supplies useful values and replay distinctions. Its skipped-check claims and pending-sample explanation conflict with the executable predicates.
- **R1-F13** — `fix_rejected` — The frozen source, two-stack register, 34 reported scenario runs, eight cold-load processes and reported restoration are credited. The required separate moving-landing and glide readings remain absent from the supplied evidence.
- **R1-F14** — `fix_rejected` — The carry-forward list is complete and local tracking ancestry matches the submission. The private package verification and fresh practice sheet still lack a candidate-specific receipt or inspectable reference.
- **R1-F15** — `fix_verified` — Detailed walk-tick formatting and list maintenance are guarded by the diagnostic switch, which defaults off. The harness explicitly enables it for the trace trial and registers cleanup.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, prior findings and dispositions, developer report, foreground transcript guide and controller evidence.; All 22 repair files between 969231f5dac38e666921898a20f794203f9102e3 and the candidate, with targeted inspection of the feature diff and unchanged callers.; Sprint 18 sanitized run register, earlier retained-record evidence, controlled-trial descriptions, failed setups and reported cold-load pairs.; Offline confirmation, stopping-step, callback-order and verifier fixtures, including the reported passing R46 coverage on both devices.
- **Executed verification:** Confirmed HEAD, merge base, integrated ancestry and the local origin tracking ref. The tracking ref points to 3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42 with parent 9dd4f759e8c78f50a73f4800123492c4e8d27e7a. Only docs/evidence/s18/README.md changed after that frozen parent.; Inspected the controller's candidate-bound scripts/Test.ps1 receipt and matching log. Independently verified log SHA-256 132009f647adee582111ce6b116785ff2798ade8beea50382b4282def1d09262. Exit code was 0, the source was clean and unchanged, and 884 behavior tests, 7 build-input checks and 114 runtime-lab self-tests passed.; Confirmed the gate DLL SHA-256 ad31f098dde298a6bea3525a1a3004a82801d681c903752e660d14eb6e8c8796 and MVID 475a0e58-8b3c-4b12-a96e-614084c7e4ae match the frozen product identifiers.; Ran read-only Git comparisons of the repair and frozen source. The repair diff passes git diff --check.
- **Source inspection only:** Traced product behavior through the native command hooks, climb gate, panel, original gamepad handler, aim approval and dispatch, movement ticks, passage holds and settlement paths.; Evaluated verifier counterexamples by reading the harness and PowerShell predicates. These counterexamples were not executed in this sandbox.; Compared the reported frozen observations with the source that produces and accepts them. Reported native passes are scoped to those observations.
- **Required gaps:** Confirmation invalidation across all genuine order replacements and held panel inputs.; Cross-mode climb observations and the original controller confirmation path.; Actual moving-pad input timing, ownership and displacement, complete formation controls, and ordered native handoff observations.; Approval-bound Q4 verification and accurate historical failure accounting.; Separate frozen glide and landing readings and a verifiable private handoff record.
- **Limitations:** The read-only review did not execute a build, game, installation, native workflow or network operation.; The foreground transcript supplies the controller test receipt only. Native run IDs and measurements are reported in the sanitized evidence page. Their execution, restoration and reservation release could not be independently confirmed from launcher receipts.; The private ZIP, practice sheet and package comparison were unavailable. The local tracking ref establishes the recorded branch ancestry without a live remote query.; Physical controller delivery, visual quality and the explicitly blocked gameplay setups remain unobserved here.

#### Summary

- **Delivered behavior:** The repair improves native-command and mode invalidation, panel eligibility, risk communication, one-step stopping behavior, exploration diagnostics and climbing-return geometry. It adds targeted controls and reports a common frozen native block. The offline gate is confirmed green. Important required behavior and evidence remain unresolved.
- **Scope reviewed:** Reviewed all fifteen pending findings and the complete repair. Traced adjacent FlightInput, FlightApi, GamepadFlightInput, FlightPanel, FlightPilot, FlightAim, FlightDestinations, FlightHandoff, FloorGuard, VerticalOrders, FlightFormation and marker paths. Inspected AimPlan, AimConfirmation, RouteWindow, turn accounting, DestinationCommit, VirtualPad, moving-pad, formation, native passage, landing and redirect scenarios, their offline fixtures and PowerShell verdicts. Wider inspection was needed because the new agent stop shares a caller with native passage holds and the reported verifier outcomes depend on unchanged input, approval and verdict paths.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the real-time aimed lockout and a genuinely paused paid controller edit can be observed in a materially different eligible setup remains unresolved.; The Flight-disabled walking-stop comparison remains unproven. The previously named Acid Splash controls, outdoor gathering, Call of the Wild Shift, controller doorway traversal, post-disable real-time cancellation and grounded-passage save remain carried forward.
- **Remaining owner review:** Physical controller delivery, visual acceptance and hands-on flight feel.; Acceptance of the accurately identified candidate and its documented qualification limits.; Any subsequent merge or release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b933-f557-7c72-bab5-00355155eea5`, duration 834.0s, response sha256 `13d78b0c17be4296d3e137ec4bfd887dfe2ea330aa73de4007870892f518d236`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r02-b797a2`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The clean candidate gate passed, and six earlier findings are resolved. Nine remain open. The repair also stops a native walk that should remain held for a low passage. The remaining confirmation, measurement and evidence gaps prevent final readiness.\n\nContinuation for Claude\n\nPreserve the verified panel eligibility, risk wording, stopping-step, pause-detection, climbing-return and diagnostic repairs. Close the remaining confirmation gaps for completed Flight-issued replacements and held panel presses. Restrict the native-agent stop to genuine replacements and protect uninterrupted passage traversal.\n\nCorrect the climb, moving-pad, formation and handoff observations so they distinguish the required player actions from the false positives described in the findings. Bind Q4 to the accepted order. Reconcile the retained-record table with the actual verifier execution order and supply the missing sanitized settlement and handoff receipts.\n\nUse targeted offline counterexamples first. Preserve every failed attempt and blocked disposition. Only materially different controlled setups may provide further native evidence within the existing attempt limits. Use the guarded isolated lab and approved controller workflow. Keep unavailable observations explicitly unobserved, retain the existing geometry and spending limits, and avoid repeating the full qualification matrix. Keep private materials private and leave merge, release and hands-on acceptance to the owner.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD, merge base, integrated ancestry and the local origin tracking ref. The tracking ref points to 3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42 with parent 9dd4f759e8c78f50a73f4800123492c4e8d27e7a. Only docs/evidence/s18/README.md changed after that frozen parent.",
      "Inspected the controller's candidate-bound scripts/Test.ps1 receipt and matching log. Independently verified log SHA-256 132009f647adee582111ce6b116785ff2798ade8beea50382b4282def1d09262. Exit code was 0, the source was clean and unchanged, and 884 behavior tests, 7 build-input checks and 114 runtime-lab self-tests passed.",
      "Confirmed the gate DLL SHA-256 ad31f098dde298a6bea3525a1a3004a82801d681c903752e660d14eb6e8c8796 and MVID 475a0e58-8b3c-4b12-a96e-614084c7e4ae match the frozen product identifiers.",
      "Ran read-only Git comparisons of the repair and frozen source. The repair diff passes git diff --check."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, prior findings and dispositions, developer report, foreground transcript guide and controller evidence.",
      "All 22 repair files between 969231f5dac38e666921898a20f794203f9102e3 and the candidate, with targeted inspection of the feature diff and unchanged callers.",
      "Sprint 18 sanitized run register, earlier retained-record evidence, controlled-trial descriptions, failed setups and reported cold-load pairs.",
      "Offline confirmation, stopping-step, callback-order and verifier fixtures, including the reported passing R46 coverage on both devices."
    ],
    "limitations": [
      "The read-only review did not execute a build, game, installation, native workflow or network operation.",
      "The foreground transcript supplies the controller test receipt only. Native run IDs and measurements are reported in the sanitized evidence page. Their execution, restoration and reservation release could not be independently confirmed from launcher receipts.",
      "The private ZIP, practice sheet and package comparison were unavailable. The local tracking ref establishes the recorded branch ancestry without a live remote query.",
      "Physical controller delivery, visual quality and the explicitly blocked gameplay setups remain unobserved here."
    ],
    "required_gaps": [
      "Confirmation invalidation across all genuine order replacements and held panel inputs.",
      "Cross-mode climb observations and the original controller confirmation path.",
      "Actual moving-pad input timing, ownership and displacement, complete formation controls, and ordered native handoff observations.",
      "Approval-bound Q4 verification and accurate historical failure accounting.",
      "Separate frozen glide and landing readings and a verifiable private handoff record."
    ],
    "source_inspection_only": [
      "Traced product behavior through the native command hooks, climb gate, panel, original gamepad handler, aim approval and dispatch, movement ticks, passage holds and settlement paths.",
      "Evaluated verifier counterexamples by reading the harness and PowerShell predicates. These counterexamples were not executed in this sandbox.",
      "Compared the reported frozen observations with the source that produces and accepts them. Reported native passes are scoped to those observations."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A3",
        "A4"
      ],
      "actual": "The command epoch skips every command issued while Flight's issuing counter is positive. A new Flight-issued level course can finish before the next key press, leaving the original epoch unchanged and CurrentOrderOf null. ClimbConfirmations.Same accepts that null. A held panel press also records no command epoch, so a later panel refresh can rebind the displayed risk after a replacement while the original mouse press remains eligible.",
      "basis": {
        "consequence": "A press intended to start a fresh confirmation can roll and initiate a climb against a different course history.",
        "evidence": "FlightAim.cs lines 364-367, 2335-2386 and 2499-2507 exclude Flight's own moves from the epoch. Lines 2555-2557 remove completed legs. ClimbConfirmations.cs lines 107-112 permit any later null order. FlightPanel.cs lines 471-502 omit the epoch from the held view, while FlightPilot.cs lines 720-743 refresh the shown risk.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F1. The repair covers external commands and mode epochs but leaves required Flight-issued replacement and held-input cases unresolved.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A3 explicitly prohibits confirmation surviving a replaced order.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A genuine replacement invalidates that flyer's old confirmation even if the replacement has already finished. A held confirmation remains bound to the circumstances at pointer-down.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 366
      },
      "priority": "P1",
      "requested_correction": "Track accepted independent Flight orders as well as external command changes. Preserve progress and natural completion of the original order. Bind held panel confirmation to the relevant command and mode history through release.",
      "requested_evidence": "Offer a climb, issue a short Flight level move on the same turn, let it finish within five seconds, then press again. Require a new offer and zero rolls. Exercise replacement and Stop during a held panel press, alongside unchanged-order, mode-round-trip and two-flyer controls.",
      "title": "Climb approval can survive a completed Flight replacement or a held panel press",
      "trigger": "On an acting turn with the pilot enabled, offer Page Up, complete a short level click at unchanged height and speed, then press Page Up again within the confirmation window. Alternatively, hold Confirm through an intervening command and a panel refresh."
    },
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3",
        "A4"
      ],
      "actual": "The real-time aimed lock attempt never became active. Both switch verdicts accept a refusal label and zero commits without establishing the click's refusal, absence of a fallback move or unchanged balance. The first flight serial is taken after the first switch. The game clock starts after B's control and its duration is unused. The original controller path is replaced by diagnostic PanelPress calls. The two-flyer verdict does not verify both displayed offers.",
      "basis": {
        "consequence": "A lost click, a different flight, an early clearance or a broken original pad route can still produce the claimed successful subchecks.",
        "evidence": "ClimbChecksScenario.cs lines 219-236, 244-262, 319-357, 389-456 and 479-504. DestinationCommit already records additional outcomes in AimScenario.cs. GamepadFlightInput.Handle routes the original confirm at lines 251-293. The frozen evidence at README.md lines 23 and 95 explicitly leaves real-time aiming unshown.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F5. The added per-flyer clear and delivery counter improve the evidence, but the mission's required refusal, retry and original-input observations remain missing.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The cross-mode consequence and control equivalence are central acceptance requirements.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each switch demonstrates the same flyer's actual direct and aimed refusal, no extra execution or debit, and the first legal retry at the qualifying turn or game-clock boundary. The original controller path and both selected offers are observed.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/ClimbChecksScenario.cs",
        "line": 455
      },
      "priority": "P1",
      "requested_correction": "Bind the flight and clock before failure, observe the pause and qualifying boundary, and check the intended click's actual outcome and movement accounting. Verify B's eligibility while A is still locked. Drive the original controller confirmation handler and check both selected flyers' offers. Retain the real-time aim failure as unobserved until a valid setup exists.",
      "requested_evidence": "Provide targeted observations or eligible controlled runs for both switch directions, the actual refusal and first retry, unchanged motion and balance on failure, one delivered failure message, one timed success and the original controller route. Include rejecting examples for an inactive or ignored click and premature clearance.",
      "title": "The climb checks still cannot establish control equivalence and cross-mode retry",
      "trigger": "Fail a climb, switch combat modes, issue an aimed click that never reaches the intended refusal, and allow A's round to expire during B's control."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The timing and press observations are collected in the same frame before VirtualPad arms the next frame's input. Selection is a count, owner is a diagnostic description, and no issued-leg identity is checked. The verifier accepts timing through at least 0.33 seconds. The column allowance is still speed times delta applied to an unsigned distance. The held input ends when the delayed-answer helper returns, before completion is observed.",
      "basis": {
        "consequence": "The test can accept a flyer that stopped or changed ownership before the actual press, a late observation, or a mark displaced sideways by a plausible step. It cannot establish the full held-input and final-charge contract.",
        "evidence": "MovingPadScenario.cs lines 32-41, 92-144 and 146-156. VirtualPad.cs lines 89-95 and 114-119 schedule input for the following frame. FlightLab.Common.ps1 lines 4160-4183 permit the extended window and unsigned column displacement. Test-RuntimeLab.ps1 supplies distinct synthetic timing and press times that the harness does not actually sample.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F6. The new timing sample and cancel trial address portions of the original gap, but the required independent movement and actual press observations remain incomplete.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly retains the 0.20\u20130.30 second observation and requires genuine confirmation while moving.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "First green is independent of a controlled observation inside 0.20\u20130.30 seconds and the actual input poll. The same selected flyer, command and leg remain moving, and the column follows the measured directional tick.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/MovingPadScenario.cs",
        "line": 130
      },
      "priority": "P1",
      "requested_correction": "Capture the actual input and aim polls, actor and leg identities, and the poll-to-tick displacement vector. Enforce the intended timing window without widening it. Hold confirmation through the relevant decision and completion observations and record the final movement and charge. Preserve the cancel and delayed-Stop controls.",
      "requested_evidence": "Keep a 0.17-second first-green positive. Reject a 0.32-second controlled observation, a stop or substitution between the sample and actual press, a wrong-direction column offset, and duplicate execution. Report the resulting scoped reversal, column, cancel and Stop observations on each available stack.",
      "title": "The moving-pad trial samples before the press and still admits invalid timing and column motion",
      "trigger": "Let the old order stop or change between the end-of-frame observation and the next virtual input poll, or supply a 0.32-second timing reading with a sideways offset equal to the estimated step."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "The new one-member trials wait 0.8 seconds without requiring a live group command on the affected member. Stop can pass when Wings never started. Replacement accepts zero new orders and a Fly-recipient miss below 1 m. Both controls force destinations off. The main verdict records the resulting selection without checking it. The marker observation excludes the formation markers and clovers, and the diagnostic scenario skips FormationTake.",
      "basis": {
        "consequence": "A missing group dispatch, ineffective selection swap, dropped replacement, wrong endpoint or lingering formation marker can produce a passing control.",
        "evidence": "FormationScenario.cs lines 73-80, 176-212, 220-222, 234-277 and 290-334. FlightAim.OrderMarkerLive at line 4351 reads only confirmationMarker. FlightFormation.cs maintains separate slotMarkers and slotClovers. FormationProbe records interruptions without the complete required issue history. The frozen list contains single-flyer passage scenarios.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F8. The cutscene diagnosis and newly added controls are useful, but their acceptance predicates do not establish the required in-transit behavior or retained regressions.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "C requires the latest order, the existing 0.5 m tolerance, correct per-unit ownership and cleanup, and the shared passage and selection regressions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The controls start from identified moving group members, demonstrate one genuine Stop or replacement, and establish the resulting slots, sources, heights, command history and marker cleanup.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 333
      },
      "priority": "P1",
      "requested_correction": "Require the old group command and measured progress before each intervention, assert selected identities, and account for actual replacement issuance and cancellation. Apply the 0.5 m bound and verify the relevant source, height and marker states. Complete the matched controls and shared passage and selection coverage away from the cutscene without suppressing legitimate interrupts.",
      "requested_evidence": "Show rejecting cases for a never-started Wings move, zero replacements, a 0.75 m replacement miss and a leftover slot marker. Retain the original cutscene results and provide the eligible off/on mixed-party, Stop, replacement, passage and selection observations.",
      "title": "The one-member formation controls can pass without the required intervention",
      "trigger": "Leave Wings stationary when the group starts, or let the Fly recipient finish its earlier order before the replacement click. The current predicates do not require the intended change of command."
    },
    {
      "acceptance_ids": [
        "D1"
      ],
      "actual": "approvedTerms is computed from the current unit before the wait and confirming click. OrderTermsOf and FlightSpeedOf both read the live flight speed. The accepted order's diagnostic contains cost, DC and frame only. The verifier parses the first terms field and accepts a five-percent discrepancy from sampled movement, without identifying the actual accepted order.",
      "basis": {
        "consequence": "A correlated speed error can still increase the permitted stopping charge beyond the accepted order's limit.",
        "evidence": "RedirectScenario.cs lines 308-320, 361-364 and 426-442. FlightApi.cs lines 508-511 and 1548-1559 recompute live terms. FlightAim.cs lines 2382-2386 omit committed speed and identity. In FlightLab.Common.ps1 lines 4447-4468, live readings of 3.16 and observed speed 3.048 permit allowance 0.158 and a 4.207 m debit on a 4.05 m quote. An actual 3.048 m/s approval permits only 4.2034 m including rounding.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F9. The independent motion estimate rejects large errors, but no acceptance-bound speed is captured and a smaller correlated error still changes the required ceiling.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "D1 explicitly requires verification against the observed accepted order before deriving Q4(b).",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The finite positive speed bound to the accepted level order is correlated with its identity and independently observed movement. The verifier derives the allowance from that approval.",
      "id": "R1-F9",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 310
      },
      "priority": "P1",
      "requested_correction": "Capture immutable approval terms and identity at the actual acceptance boundary and reconcile them with the relevant movement observations. Keep the independent formula, rounding, charge reconciliation and exact climbing ceiling.",
      "requested_evidence": "Retain the 4.45 m rejection and 4.20 m positive. Reject the smaller correlated mismatch above, missing or foreign approval identity and an inappropriate post-acceptance speed substitution. Show scoped Wings and Fly controls. Keep the walker comparison unproven unless a materially suitable fixture exists.",
      "title": "Q4 still derives its approval speed from live reads",
      "trigger": "Evaluate a reversal whose live speed readings consistently differ slightly from the speed actually bound to the accepted quote."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "Sampling begins before the second click, after the revised offer has already held the old order for the review interval. AimCommitPending omits the review hold. LateUpdate snapshots provide no ordered expiry, cancellation or movement-tick events. The timeout verifier compares pending rows only with the first pending row, permits one such row and excludes aggregate held drift, time and debit.",
      "basis": {
        "consequence": "Motion or debit at the beginning of the hold can escape detection, and movement before expiry can be attributed to resumption after expiry.",
        "evidence": "RedirectScenario.cs lines 302-320 and 358-370. AimConfirmation.OfferReview and Holds at lines 187-200 and FlightHandoff.cs lines 133-143 establish the earlier hold. FlightAim.cs line 3547 exposes commit pending only. HandoffSampler.cs lines 61-72 and FlightLab.Common.ps1 lines 4382-4415 do not compare the first held debit against the starting balance or order actual expiry against the movement tick.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F11. Moving the sampler before the callback improves coverage but still misses the start of the required interval and the decision-to-tick ordering.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "D2 requires zero motion and charge while held and evidence that expiry precedes resumption.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The trace spans the last outbound tick, review start, confirmation, cancellation or expiry, first subsequent tick and corresponding debit, all bound to the actual commands.",
      "id": "R1-F11",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 361
      },
      "priority": "P1",
      "requested_correction": "Start capture before the first hold, observe the actual hold and decision events, and reconcile every held interval with its starting position, movement time and balance. Establish cancellation or expiry before the appropriate command moves. Keep the separate geometry and settlement checks.",
      "requested_evidence": "Reject a 0.1 m displacement and debit during the initial review followed by constant pending rows, movement before expiry, and a substituted resumed command. Show in-time, late and untaken traces with the correct command, no extra request, roll, order or settlement, and the independent charge components.",
      "title": "The handoff trace misses the first review interval and cannot order expiry against movement",
      "trigger": "Move or debit the flyer during the initial revised-offer review, then keep all recorded pending rows equal and resume the original command."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The evidence says a paused-pad failure skipped the vertical reversals and opposite edits. The verifier executes Assert-OppositeEdits first. The reported pending-sample precondition of 0.369 m is also read after the callback and is absent from the harness's CheckWhen prerequisite. The historical table attributes a skipped verifier to harness failure even though Get-RunVerdict invokes the movement verifier independently.",
      "basis": {
        "consequence": "The owner cannot distinguish evaluated checks, skipped checks and unobserved prerequisites or determine which failure needs correction.",
        "evidence": "README.md lines 30, 202-206 and 211-216 conflict with FlightLab.Common.ps1 lines 4088-4089, 4185-4228 and 7512-7536. RedirectScenario.cs lines 370 and 487-490 locate the di

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r02-review part=2/2 sha256=130806d281be790d7a211c2e7dcf92ddffa83287e7c0703bbaf22b637d0610d8 -->
_Part 2 of 2._

stance reading and the actual pending prerequisite. MovingPadScenario.cs line 324 supplies VerticalReversals for the opposite-edit check.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F12. The requested table now exists, but its first-failure and skipped-check accounting remains materially inaccurate.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "D3 explicitly requires the actual first failing clause and independent checks it skipped, with historical verdicts preserved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each retained and frozen result identifies the actual first failing predicate, the observations available at that point and the remaining independent checks, with later replay clearly separated.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 211
      },
      "priority": "P2",
      "requested_correction": "Reconcile the table with the harness and verifier execution order. Identify the actual pending prerequisite or failed predicate and distinguish historical missing measurements from later observations. Preserve the recorded verdicts.",
      "requested_evidence": "Provide run-linked first failures, relevant values, reached and skipped clauses and any separately executed replay results for the affected pad and turn records.",
      "title": "The retained-record and frozen failure accounting contradicts the verifier",
      "trigger": "Follow the frozen pad verdict to its timing or pending exception, or inspect the reported pending-sample precondition in the turn harness."
    },
    {
      "acceptance_ids": [],
      "actual": "The frozen register now lists 34 scenario runs and eight cold-load processes against a common source and harness. The moving-land row gives only pass descriptions and the supersession row has no readings. The supplied evidence contains no separate glide and landing settlement readings or moving-refusal reconciliation for those runs.",
      "basis": {
        "consequence": "The previously missing glide account and the refused Land's continued legal course cannot be verified for the frozen candidate from the supplied evidence.",
        "evidence": "README.md lines 10-50, particularly 26-27. PadEdgeScenario.cs lines 268-304 produce separate settlement lines, native walk and expenditure. PadSupersessionScenario.cs lines 138-154 produces the moving-refusal readings. None of those readings appears in the supplied frozen record or controller transcript. Sprint 17 FREEZE-2.md lines 1400-1411 explain the earlier missing account.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This narrows R1-F13 to the mission's explicitly required separate frozen records. The common candidate, scenario register, run IDs and reported restoration are credited.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The finish requirements specifically include moving landing and refused Land with separate applicable records and sanitized per-run evidence.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The frozen run evidence includes the applicable separate glide and landing accounts and the refused-Land outcome, with independently reconciled expenditure on each stack.",
      "id": "R1-F13",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 26
      },
      "priority": "P1",
      "requested_correction": "Extract the sanitized settlement observations from the retained frozen records, including both moving directions and the moving refusal. Preserve the existing run register and failed dispositions. Use the existing records before considering any additional permitted native work.",
      "requested_evidence": "For FA 182920Z and CotW 191447Z give the glide and landing entries, native walk, shown price, spend and reconciliation. For 183118Z and 191704Z give the moving refusal, continued endpoint, quote, spend and settlement count. Keep raw logs private.",
      "title": "The frozen register omits the required separate landing and glide evidence",
      "trigger": "Assess the frozen moving-landing and refused-Land results against the mission's explicit record requirement."
    },
    {
      "acceptance_ids": [],
      "actual": "The local tracking ref and parent agree with the submitted source, and the unresolved-case list is present. The evidence page says the ZIP was verified and a practice sheet exists, but supplies no package hash, manifest comparison receipt or candidate-specific practice-sheet reference. The controller evidence contains the test gate only.",
      "basis": {
        "consequence": "The owner cannot independently identify the delivered archive and practice instructions as belonging to the exact tested candidate.",
        "evidence": "README.md lines 191 and 218-234, the developer report and the supplied evidence directory. The clean gate establishes the DLL hash, and Git establishes the source and parent. Neither establishes the contents of the private archive or the practice sheet.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "This continues R1-F14. The carry-forward list and recorded branch ancestry are resolved, while the required private delivery remains unverifiable from the supplied handoff record.",
        "reference": "mission,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The candidate-specific verified package and practice handoff are explicit final deliverables.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The owner can identify the exact private package, its reopened DLL and manifest, the source and parent, and the fresh ten-minute practice sheet.",
      "id": "R1-F14",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 191
      },
      "priority": "P2",
      "requested_correction": "Supply a sanitized handoff receipt or an accessible controller evidence reference identifying the archive hash, reopened DLL and manifest comparison, candidate and parent, practice-sheet identifier and qualification limits. Keep private artifacts out of the public repository.",
      "requested_evidence": "Provide the package digest, matching extracted DLL digest, manifest equality result bound to the tested source, and the candidate-specific practice-sheet reference alongside the confirmed head and parent.",
      "title": "The private candidate handoff is asserted without a verifiable receipt",
      "trigger": "Identify the exact archive and practice sheet delivered for the frozen candidate."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "RetireCourse now calls AgentASP.Stop for an unfinished tracked native walk in turn-based combat even when BeginVertical is executing under keepingWalk for the same native passage. The new stop occurs before the existing keepWalk guard that prevents interrupting that command.",
      "basis": {
        "consequence": "A default-controls click through a low passage can lose its native movement path or stall after the descent instead of continuing on the player's original move.",
        "evidence": "FlightDestinations.cs lines 265-280 and FlightHandoff.cs lines 47-51 track a native acting-turn click. FloorGuard.cs lines 134-140 and FlightAim.cs lines 3761-3823 adapt that move through HoldFor. VerticalOrders.cs lines 92-105 call RetireCourse unconditionally. The new FlightDestinations.cs lines 506-518 stop that agent with no keepingWalk exclusion. The frozen passage scenario uses destination controls on for its turn-based course and explicitly stops the separate held-move trial.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The R1-F10 repair added the native-agent stop to a shared retirement helper. Its existing low-passage caller deliberately retains the same walk, so this is a distinct regression in the repair.",
        "reference": "file:src/KingmakerFlight/Native/FlightDestinations.cs",
        "related_to": []
      },
      "blocking_rationale": "The mission requires preserving existing movement and interruption contracts while repairing the replacement handoff.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only an actual replacement stops the tracked native agent. A descent or landing that adapts the same player's native move holds it and permits it to continue.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightDestinations.cs",
        "line": 514
      },
      "priority": "P1",
      "requested_correction": "Scope the new native-agent stop to retirement for a genuine replacement. Preserve the existing held-passage path and its original command while retaining the corrected reversal geometry.",
      "requested_evidence": "Exercise an acting-turn native click from rest with pilot and destinations off through an uninterrupted low-passage hold. Show the same command continuing after the height change without an agent stop or extra order. Retain a genuine replacement control showing the old agent stopped and the climbing-return geometry within 0.2 m.",
      "title": "The handoff repair stops a native walk that a low passage is supposed to retain",
      "trigger": "With the pilot and destination controls off, issue an ordinary airborne acting-turn click from rest whose remaining path requires Flight to descend or land before the native move continues."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "External walk replacement and mode epochs are repaired. A completed Flight-issued replacement and a held panel press still escape the required invalidation."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The panel now records actual maneuver eligibility separately from the note and resets AllowedSinceFrame while refused. Both panel and original controller confirmation use the prior-allowed-frame protection. The new panel-after-lock observation is reported on both stacks."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The real-time label now reaches the pilot DC, chance and consequence formatting. Direct and aimed failure messages and the added-risk wording use the applicable mode. Native delivery coverage remains separately assessed under R1-F5."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The exception now uses the measured movement-tick displacement, heading and tick delta, consumes the allowance once, and preserves the general displacement threshold. The stopping-step tests passed, including adverse direction and magnitude cases."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The per-flyer clear observation, stale native walk trial and combat-log delivery counter improve coverage. Actual aimed refusal, complete clock and flight continuity, both displayed offers and the original controller route remain unestablished."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "First green, a later timing sample, command identity and cancel are now present. The press is still sampled before input, the timing predicate exceeds 0.30 seconds, and the column and held-input observations remain insufficient."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "The verifier now rejects false or missing game-pause observations, with passing negative fixtures. The instrumented records distinguish an unheld pause setup from movement under confirmed pause. The paid paused behavior itself remains unobserved after the bounded setup attempts."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "The cutscene trace credibly identifies the common interruption and the new Stop and replacement trials are useful. Their predicates still admit incomplete dispatch, wrong replacement distance and unobserved marker or selection failures."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The independent formula, required 4.45 m rejection, 4.20 m positive and additional motion estimate are credited. The purported approval terms are another live read, and smaller correlated mismatches still pass."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The new agent stop addresses the demonstrated reversal carryover. The reported controlled geometry discrepancies are +0.020 m and -0.032 m against the unchanged 0.2 m limit, with the separate climbing ceiling intact. The shared-helper regression and incomplete event trace are assessed separately."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "Sampling now begins before the confirming callback and checks the resumed command tag. It still starts after review begins and does not establish the first held debit or actual expiry-to-tick order."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The retained-record table supplies useful values and replay distinctions. Its skipped-check claims and pending-sample explanation conflict with the executable predicates."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "The frozen source, two-stack register, 34 reported scenario runs, eight cold-load processes and reported restoration are credited. The required separate moving-landing and glide readings remain absent from the supplied evidence."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F14",
      "rationale": "The carry-forward list is complete and local tracking ancestry matches the submission. The private package verification and fresh practice sheet still lack a candidate-specific receipt or inspectable reference."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F15",
      "rationale": "Detailed walk-tick formatting and list maintenance are guarded by the diagnostic switch, which defaults off. The harness explicitly enables it for the trace trial and registers cleanup."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r02-b797a2",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair improves native-command and mode invalidation, panel eligibility, risk communication, one-step stopping behavior, exploration diagnostics and climbing-return geometry. It adds targeted controls and reports a common frozen native block. The offline gate is confirmed green. Important required behavior and evidence remain unresolved.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Physical controller delivery, visual acceptance and hands-on flight feel.",
      "Acceptance of the accurately identified candidate and its documented qualification limits.",
      "Any subsequent merge or release decision."
    ],
    "scope_reviewed": "Reviewed all fifteen pending findings and the complete repair. Traced adjacent FlightInput, FlightApi, GamepadFlightInput, FlightPanel, FlightPilot, FlightAim, FlightDestinations, FlightHandoff, FloorGuard, VerticalOrders, FlightFormation and marker paths. Inspected AimPlan, AimConfirmation, RouteWindow, turn accounting, DestinationCommit, VirtualPad, moving-pad, formation, native passage, landing and redirect scenarios, their offline fixtures and PowerShell verdicts. Wider inspection was needed because the new agent stop shares a caller with native passage holds and the reported verifier outcomes depend on unchanged input, approval and verdict paths.",
    "unresolved_questions": [
      "Whether the real-time aimed lockout and a genuinely paused paid controller edit can be observed in a materially different eligible setup remains unresolved.",
      "The Flight-disabled walking-stop comparison remains unproven. The previously named Acid Splash controls, outdoor gathering, Call of the Wild Shift, controller doorway traversal, post-disable real-time cancellation and grounded-passage save remain carried forward."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
