<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r01-review part=1/2 sha256=4d17119395b823a2e341c27a597bf2672e7b7b564a77af57243413f27274de1a -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `969231f5da`

**Decision:** `changes_required` — The offline gate passed, and the candidate makes substantial progress on climb checks and moving controller previews. The final checkpoint remains incomplete. Confirmations can authorize stale orders, the stopping-step exception weakens displacement protection, the climbing return still exceeds the geometry bound, and required native checks and handoff evidence are missing.

Continuation for Claude
Repair the confirmation lifecycle, risk presentation and stopping-step handling. Complete the climb, controller and formation controls, bind Q4 to the accepted order, and distinguish held movement from resumed movement before correcting the native climbing return. Preserve the original geometry and spending limits, historical failures, blocked dispositions and genuine game interruptions. Use the existing guarded lab and attempt limits. Continue independent work when a setup is blocked. On one clean frozen candidate, perform the affected checks on both stacks and supply the scoped evidence and private handoff required by the mission. Keep physical acceptance and release decisions with Howie.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Climb offers survive genuine command replacements and intervening mode changes
- Location: `src/KingmakerFlight/Native/FlightPilot.cs:251`; acceptance: A3, A4
- Basis: `requirement` — mission; origin: first_review (The new confirmation implementation was reviewed against the explicit A3 invalidation requirement.)
- Consequence: A second press can roll a stale climb and interrupt a newer lawful movement command without presenting a fresh offer.
- Evidence: FlightPilot.cs lines 249-254, VerticalOrders.cs lines 47-52, FlightDestinations.cs lines 265-280 and ClimbConfirmations.cs lines 97-101 establish the native-walk case. FlightApi.OnCombatModeChanged and FlightAim.NoteForeignCall do not invalidate key offers. FlightPanel.NoteShownPlan and FlightPilot.NotePanelShown compare no order identity.
- Trigger: Offer a climb during real-time native travel with destination controls off, redirect at the same height and speed, then press Page Up again within five seconds.
- Expected: A confirmation belongs to the same flyer, flight, source, mode, applicable turn, lawful order and risk throughout its lifetime.
- Actual: The key offer captures only a Flight leg or vertical motion. An ordinary real-time native walk has neither, so replacing walk A with walk B can leave both offers with null Order. Same also accepts any later null order. Offers persist through an intervening mode change if the mode and terms match again at the next press. The panel's shown risk and held view lack the replacement identity as well.
- Why it blocks / does not: The mission expressly requires confirmations to lapse on replacement and combat-mode changes.
- Requested correction: Invalidate the affected flyer's pending confirmation when a genuine new command, Stop or mode transition occurs. Cover native walks, Flight orders and panel/controller confirmations. Preserve other flyers' offers, normal progress of the same order and the existing failure lockout.
- Requested evidence: Exercise Page Up over native walk A, replace it with B, then press within five seconds. Include B finishing before the press, a mode round trip, a held panel confirmation and the original controller. Each stale confirmation must require a fresh offer with zero rolls and no interruption of B. Keep positive controls for an unchanged order and two unchanged flyers.

**R1-F2** · P1 · defect · blocks readiness — A refused panel climb is recorded as an allowed offer
- Location: `src/KingmakerFlight/Native/FlightPanel.cs:327`; acceptance: A3
- Basis: `requirement` — mission; origin: first_review (The candidate extends these panel checks to real-time combat, where round completion can change eligibility during a poll.)
- Consequence: The original controller can roll a climb on the first frame it becomes legal while the player has only seen a refusal.
- Evidence: FlightPanel.cs lines 320-328 pass quote.Allowed && climbNote != null to NotePanelShown. FlightPilot.cs lines 803-807 return text for both refusal and approval. FlightApi.cs lines 1992-2005 process the round, refresh the panel and then poll the controller. FlightPilot.cs lines 702-716 retain the earlier allowed frame.
- Trigger: Leave a steep climb planned on the original controller panel through a real-time lockout and press Confirm as the round completes.
- Expected: A newly legal climb must have appeared as allowed with its actual risk on an earlier displayed frame before confirmation can roll it.
- Actual: ClimbNote returns a nonempty string for a failed-maneuver refusal. Render treats any non-null note on an affordable quote as an allowed risk. The preview quote omits the climb gate. When the lock clears, the earlier refused frames can therefore satisfy the prior-frame confirmation check.
- Why it blocks / does not: A refused maneuver must not count as an already displayed, approvable risk.
- Requested correction: Carry actual maneuver eligibility separately from the note text and reset the displayed-approval history while the maneuver is refused. Keep the earlier-frame protection on both panel and controller paths.
- Requested evidence: Show a locked climb, press Confirm on the frame the round clears, then confirm again after an allowed frame. Verify zero rolls on the first input and exactly one on the fresh confirmation. Include the unchanged ordinary takeoff and descent controls.

**R1-F3** · P2 · defect · blocks readiness — Real-time aimed risk is hidden and the combat log still promises next turn
- Location: `src/KingmakerFlight/Core/AimPlan.cs:1064`; acceptance: A1, A3
- Basis: `requirement` — mission; origin: first_review (The final wording change and its actual UI and combat-log callers were inspected together.)
- Consequence: An aimed confirmation can authorize an undisclosed check, and the durable combat log gives the wrong retry condition in real time.
- Evidence: AimPlan.cs lines 524 and 1064-1078, FlightAim.LabelBody and RollOrder, FlightPilot.cs lines 225-226 and 316, and PilotLog.cs line 41. The updated guide promises displayed risk and a real-time round-based lockout.
- Trigger: Preview an allowed steep aimed climb in real-time combat, or fail a direct or aimed climb and inspect the scrollable combat log.
- Expected: The real-time aimed offer displays the applicable Fly check and consequence. Failure messages and the game's combat log accurately describe the qualifying round in real time and the turn in turn-based combat.
- Actual: AimPlan.Label returns immediately for real time, before formatting the pilot's DC, chance and consequence. The new mode-aware formatting is unreachable for that case. Both direct and aimed failures still call PilotLog.Blocked, which always says unavailable until next turn. An added-risk refusal also retains turn-only wording.
- Why it blocks / does not: The required risk and failure feedback is inconsistent across the controls affected by this sprint.
- Requested correction: Format the real-time pilot risk alongside the game-time price and make all applicable failure and changed-risk wording mode-aware. Retain the existing turn-based and pilot-off behavior.
- Requested evidence: Add allowed real-time aimed-label tests and failure-message tests for both modes. Observe one correctly worded entry in the game's Combat channel for a real-time failure through each applicable control path.

**R1-F4** · P1 · defect · blocks readiness — The stopping-step exception accepts unrelated displacement for three ticks
- Location: `src/KingmakerFlight/Native/VerticalOrders.cs:171`; acceptance: A1, B
- Basis: `requirement` — mission; origin: first_review (The new stopping exception changes the existing displacement and interruption contract.)
- Consequence: Several unrelated sideways displacements can be absorbed by an ongoing climb. A genuine 0.122 m stopping step can also be rejected when the subsequent observation has a shorter delta.
- Evidence: VerticalOrders.cs lines 95-106 and 171-185 reset the anchor after every matching displacement. StoppingStep.cs lines 13-20 admit 0.10 m at 3.048 m/s and 0.04 s on each of three ticks, including a lateral move. The same rule rejects 0.12192 m at a later 0.03 s observation. StoppingStepTests checks isolated scalar values only.
- Trigger: Begin a height change over a moving walk, then receive another short sideways displacement during the first three vertical updates.
- Expected: Follow only the interrupted walk's legitimate stopping movement. Retain the existing displacement protection for unrelated movement and command changes.
- Actual: Any moving agent grants three opportunities to reset the vertical order's anchor. Each displacement is accepted solely by its magnitude against the current speed and delta. The allowance is never consumed after following a step, has no direction or ownership check and can use a different frame's delta from the movement it measures.
- Why it blocks / does not: Preserving shove, teleport and genuine replacement invalidation is explicit in the mission. The new exception has no evidence that an accepted displacement belongs to the interrupted walk.
- Requested correction: Bind the stopping exception to the actual interrupted motion and its observed tick, and consume it when that motion is accounted for. Avoid relaxing the general displacement tolerance.
- Requested evidence: Cover the observed direct-key and D-pad stopping steps, variable frame deltas, a comparable lateral or reverse shove, a second displacement after a legitimate step, a replacement command and a teleport. Verify arrival only for the legitimate stopping case.

**R1-F5** · P1 · evidence_gap · blocks readiness — The climb scenario does not establish the complete cross-mode and controller contract
- Location: `tools/RuntimeHarness/ClimbChecksScenario.cs:400`; acceptance: A1, A2, A3, A4
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The new scenario is the primary evidence submitted for the direct-climb acceptance cases.)
- Consequence: A missed aimed input, early lockout clear, flight replacement, undelivered combat entry or controller-specific double roll can escape the current readings.
- Evidence: ClimbChecksScenario.cs lines 222-244, 251-281, 298-336, 353-435 and 488. AimScenario.DestinationCommit already records refused and moveOrders. FlightCombatLog.cs lines 35-50 append to Recent before checking the game view. The Sprint 18 evidence page line 46 records the failed measurement and missing real-time aimed case.
- Trigger: Use the submitted climb scenario to qualify a turn-based failure followed by a real-time aimed attempt, pause, B's control climb and A's retry.
- Expected: Both mode directions establish the actual direct and aimed refusal, unchanged flight, correct qualifying turn or game-time round, pause exclusion and first legal retry. The control flyer and other maneuver remain independently usable.
- Actual: The real-time aimed lockout attempt remains unobserved and the corrected retry check has not run. The harness accepts a refusal label and zero commits without checking the click's actual refusal. It uses global round counts, starts the game-clock measurement after B's control, and never asserts that duration. The first flight serial is captured after the first switch. The log test counts Flight's internal recent list, which is populated before delivery to the game. The panel test invokes PanelPress directly and there is no new original-controller climb trial.
- Why it blocks / does not: The mission requires actual refusal and first legal retry on the same flight and appropriate clock, with the original controller and control cases exercised.
- Requested correction: Bind the observations to A before failure and through retry. Capture the qualifying clock and pause state throughout, verify that the aimed click reached the intended flyer and was refused, and measure the absence of new debit or motion. Observe actual combat-channel delivery and drive the original controller confirmation path. Check both selected flyers' displayed offers and the per-flyer control while A is still locked.
- Requested evidence: Provide corrected guarded readings on both stacks showing the two switch directions, actual refusal and legal retry, zero extra roll or cost, one timed success, one delivered failure entry and the original controller path. Preserve all earlier failed and unobserved dispositions.

**R1-F6** · P1 · required_gap · blocks readiness — Moving-pad verification no longer proves the intended timing or movement at confirmation
- Location: `tools/RuntimeHarness/MovingPadScenario.cs:92`; acceptance: B
- Basis: `requirement` — mission; origin: first_review (The revised timing and movement measurements are central to the requested controller repair.)
- Consequence: A preview that disappears during the intended timing window, a stopped flyer with an unfinished command, or a displaced column can qualify. Cancellation and held-input behavior remain unproved.
- Evidence: MovingPadScenario.cs lines 29-49 and 79-138, FlightLab.Common.ps1 lines 4145-4170, and Test-RuntimeLab.ps1 lines 3272-3277. The positive synthetic column accepts 0.1524 m without a measured displacement vector. The evidence page lines 57-67 acknowledges missing cancel.
- Trigger: Obtain first green at 0.17 s, then temporarily lose the preview or stop moving before the later observation and confirmation.
- Expected: Keep early legal previews such as 0.17 s, verify availability in the intended timing window, and independently prove continued travel and a fresh press while the old order is moving. A vertical edit follows the flyer's actual position.
- Actual: The controlled observation moved to 0.45 s and the verifier accepts 0.4-0.5 s, leaving no observation in the intended 0.20-0.30 s window. Moving is checked at first green only. Later cumulative progress and an unfinished command do not establish movement at the press. The column check substitutes speed times delta for an observed step and accepts an unsigned offset up to that value plus 1 cm. The trials omit cancel and do not hold the input through completion to test replay. The recorded command and owner types do not establish their identities across the press.
- Why it blocks / does not: The owner explicitly requires the original timing intent, independent continued-motion proof, cancel, stable targeting and absence of replay.
- Requested correction: Record separate first-green, controlled timing and actual press observations. Correlate selection, owner, command and issued-leg identities, positions and input/aim frames. Judge the column against the actual poll and tick displacement. Complete cancel, Stop with delayed reply and held-input trials, recording arrival and final charge. Retain the existing offline R46 coverage for both devices and callback orderings.
- Requested evidence: Show passing reversal, column, cancel and delayed-Stop cases on both stacks. Add rejecting verifier examples for a transient preview, stopped-at-press flyer, substituted command, wrong-direction column offset and duplicate execution. A valid early preview must still pass.

**R1-F7** · P1 · evidence_gap · blocks readiness — The paid-pad pause failure remains open and the new pause readings are ignored
- Location: `scripts/runtime/FlightLab.Common.ps1:4176`; acceptance: B
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The submitted evidence reports an open pause failure and an unexecuted measurement correction.)
- Consequence: A setup that never remained paused can be mistaken for a valid pause test, and the observed movement and debit remain unexplained.
- Evidence: MovingPadScenario.cs lines 189 and 203-238, FlightLab.Common.ps1 lines 4176-4194, Test-RuntimeLab.ps1 lines 3280-3284 and the reported 9c0b72e runs 20261227T154651Z and 20261227T155013Z in docs/evidence/s18/README.md line 65.
- Trigger: Request pause during an acting-turn climb and edit its height with the controller while the game may have cleared the pause.
- Expected: A verified pause holds position, height and movement balance until resume, then executes the latest legal edit once.
- Actual: The latest reported paid-pad trial moved 0.23 m and was charged during the requested pause. The harness now records pausedAtShown and pausedAtPress, but the verifier reads only the requested paused flag. The positive fixture contains neither actual pause observation. The new instrumentation has not run.
- Why it blocks / does not: The paid controller pause contract is affected and required by the validation instructions. The evidence cannot yet distinguish a setup failure from a product defect.
- Requested correction: Require actual game pause observations through the hold and resume. Separate a failed pause setup from movement under a confirmed pause, and correct any demonstrated product motion or debit under pause.
- Requested evidence: Provide rejecting fixtures for missing or false pause observations and guarded traces of both paused and unpaused paid edits, including command, height, balance, pending state and settlement counts.

**R1-F8** · P1 · required_gap · blocks readiness — Formation evidence omits the one-member Stop and replacement controls
- Location: `tools/RuntimeHarness/FormationScenario.cs:176`; acceptance: C
- Basis: `requirement` — mission; origin: first_review (The first review examined the formation diagnosis and the missing controls expressly required by C.)
- Consequence: The observed sideways arrivals cannot rule out stale resubmission after Stop, a replacement losing to queued formation work, or a selection helper that failed to perform the intended swap.
- Evidence: FormationScenario.cs lines 76-90, 170-220 and FormationProbe.cs lines 27-43 and 78-88. The evidence page lines 72-85 reports the KressleDialogue interruption, successful sideways swaps and missing Stop and passage controls.
- Trigger: After a paused mixed-party redirect resumes, select the walker, stop one flyer or give it a new destination while the other two members continue.
- Expected: Matched held and walker-selected trials demonstrate correct slots away from the cutscene, and real Stop and replacement commands independently supersede the corresponding member's movement.
- Actual: The cutscene trace usefully explains the original all-member interruption. The sideways cases only switch selection. The verdict does not assert the resulting selected identity, and the probe records interrupts without a complete issue-to-cancellation command history. Stop is issued to the reselected group after the trial. There is no in-transit one-member Stop or genuine replacement control, and the diagnostic path skips FormationTake.
- Why it blocks / does not: The mission requires latest-order wins, one-member Stop with no stale return, command provenance and shared mixed-party regressions.
- Requested correction: Complete the matched controls away from the cutscene, assert the actual selection and track per-unit issue frame, identity, caller, slot, cancellation and marker cleanup. Stop one member and issue a genuine replacement during travel. Retain the original cutscene outcomes and respect the game's interruption and AI ownership. Exercise the shared passage and selection regressions.
- Requested evidence: Show both destination settings on both stacks with the walker and each flyer bound to their own current slots, sources and heights, no paused work, no stale return or extra orders, and no leftover markers. Include the independent Stop, replacement and mixed-passage readings.

**R1-F9** · P1 · defect · blocks readiness — Q4 compares two live speed reads instead of verifying the accepted order's speed
- Location: `tools/RuntimeHarness/RedirectScenario.cs:446`; acceptance: D1
- Basis: `requirement` — mission; origin: first_review (The new verifier was checked against the mission's requirement to verify speed against the observed order.)
- Consequence: An inflated common speed can admit an excessive stopping debit, and an unrelated speed change after arrival can reject a correctly charged order.
- Evidence: RedirectScenario.cs lines 317, 433 and 444-447, FlightApi.cs lines 501 and 1505-1510, and FlightLab.Common.ps1 lines 4401-4404. The positive fixture at Test-RuntimeLab.ps1 line 3495 duplicates one scalar in both fields. At 8.2 m/s both fields would support 0.41 m even if the accepted order actually used 3.048 m/s.
- Trigger: Evaluate a level reversal whose reported speed is consistently wrong or whose effective speed changes after acceptance.
- Expected: An independently observed approval speed is matched to the speed bound to this specific accepted level order and used to derive max(0.10 m, 0.05 s × speed).
- Actual: The verifier independently calculates the formula, but speed and orderSpeed are two reads of product.FlightSpeedOf(a), one at review and one after the movement and five additional frames. Neither reading is tied to the accepted level command's captured approval speed. Comparing the two live values cannot detect a correlated incorrect speed.
- Why it blocks / does not: Q4 must be derived from a finite positive speed established for the actual accepted order.
- Requested correction: Capture the approved order's speed and identity at acceptance, compare it with the actor's observed effective speed for that approval, and reject missing, nonpositive or mismatched readings. Preserve the independent formula, rounding, charge reconciliation and separate climbing ceiling.
- Requested evidence: Retain the required 4.45 m rejection and 4.20 m positive control. Add a correlated inflated-speed counterexample against a 3.048 m/s accepted order, an after-arrival speed change and observed Wings and Fly order-speed controls. Keep the walker comparison explicitly unproven unless a materially suitable fixture becomes available.

**R1-F10** · P1 · defect · blocks readiness — The native climbing return still exceeds its independent geometry bound
- Location: `src/KingmakerFlight/Native/FlightDestinations.cs:504`; acceptance: D2
- Basis: `requirement` — mission; origin: first_review (D2 explicitly requires correction of demonstrated excess motion, and the candidate reports the independent check still failing.)
- Consequence: The flyer can continue away from its accepted destination and consume movement beyond the independently permitted geometry. Reducing the remaining climb debit hides the discrepancy in the total.
- Evidence: docs/evidence/s18/README.md lines 95-99 records run 20261227T150141Z. The retained freeze documents the recurring excess. FlightDestinations.RetireCourse clears nativeWalk and returns when there is no Flight leg, so its existing agent-stop handling for a running Flight leg does not cover this source of travel. FlightAim.DispatchOrder calls that path before the new course.
- Trigger: Start an ordinary native walk from rest with destinations and pilot off, then accept the in-time Ctrl climbing return while moving.
- Expected: The accepted climbing return takes over the lawful native walk without excess handoff travel, stays within the independent geometry bound and never exceeds the climbing quote.
- Actual: The new trace reports 0.112 m outward, 0.107 m charged without progress and partial subsequent progress, leaving walk + 2 - quote at 0.47 m. The bound remains 0.2 m and the verifier still fails. No product repair for the native-to-climbing-return handoff is present.
- Why it blocks / does not: The observed 0.47 m discrepancy exceeds the unchanged required 0.2 m bound. A balanced receipt alone cannot satisfy D2.
- Requested correction: Correct the demonstrated native handoff excess using the actual command ownership and tick sequence. Preserve genuine interruptions, the single position writer, the exact climbing ceiling and the existing geometry bound. Do not extend Q4 to climbing returns or mask movement with a balancing adjustment.
- Requested evidence: Provide controlled native return traces on both stacks with the outbound command's end, accepted return, actual first steps, measured walk, climb components, independent debit and one settlement. Demonstrate absolute walk + 2 - quote within 0.2 m and the separate spending ceiling.

**R1-F11** · P1 · evidence_gap · blocks readiness — The handoff trace starts too late to establish hold, expiry and resumption
- Location: `tools/RuntimeHarness/RedirectScenario.cs:394`; acceptance: D2
- Basis: `required_evidence` — mission; origin: first_review (The submitted instrumentation was compared with the specific missing observations identified in D2 and the retained freeze.)
- Consequence: A debit during the hold and a lawful debit after expiry remain indistinguishable. The source of the outward step cannot be assigned conclusively from the later frame samples.
- Evidence: RedirectScenario.cs lines 84-98, 331-375 and 389-426. FlightLab.Common.ps1 lines 4346-4386 checks aggregate readings only. FREEZE-2.md lines 708-716 identifies the unresolved 0.10-0.12 m untaken debit and the absent event sequence.
- Trigger: Deliver a late callback or clear the pending path for the untaken case and let the product poll before the answer is delivered.
- Expected: The observations order the last old tick, hold start, request and callback, deadline or cancellation, expiry, first subsequent movement tick and corresponding debit.
- Actual: The new handoffFrames series starts after the delayed answer helper returns. Timeout cases have already waited for resumption before sampling starts. The untaken helper yields an extra frame after moving the deadline, then samples drift and debit. Current-command labels on later frames cannot establish which movement tick occurred before cancellation or expiry. The verifier does not inspect these new stamps.
- Why it blocks / does not: The mission requires zero motion and charge while held and actual expiry before the old walk resumes.
- Requested correction: Begin event and balance capture before the hold and retain it through the first post-decision movement. Correlate actual command identities, accepted course and tick boundaries. Evaluate the in-time, late and untaken sequences independently, including the existing callback orderings.
- Requested evidence: Show no held displacement or charge, expiry before the same original command resumes in late and untaken cases, and no retry, extra roll, replacement or settlement. Include rejecting examples where movement precedes expiry or the resumed command differs.

**R1-F12** · P2 · evidence_gap · blocks readiness — Required retained-record and skipped-clause accounting is incomplete
- Location: `docs/evidence/s18/README.md:89`; acceptance: D3
- Basis: `required_evidence` — mission; origin: first_review (D3 independently requires retained-record reproduction and reporting of checks skipped by earlier failures.)
- Consequence: A repaired early clause can conceal another failure, and historical records missing newly required fields can be mistaken for passing evidence for a new rule.
- Evidence: docs/evidence/s18/README.md lines 57-67 and 89-109, FlightLab.Common.ps1 lines 4145-4166, 4205-4208 and 4346-4404. FREEZE-2.md lines 673-697 demonstrates the existing first-failure and skipped-check problem and the historical missing-field distinction.
- Trigger: Review a failed movement block where an early controller or in-time clause prevents subsequent independent checks from executing.
- Expected: Historical verdicts remain intact, with the original first failing clause and independently evaluated skipped checks distinguished from new-run results and offline counterexamples.
- Actual: The evidence summarizes Q4 replay and the new controller measurements, but does not give the clause-by-clause retained-record reproduction for the changed verifier rules or identify the independent checks skipped in the new failing blocks. The verifier still exits on the first exception, including inTime before late, untaken and the level reversal.
- Why it blocks / does not: The changed timing, column, landing and speed clauses need the required comparison with the original records and verdicts.
- Requested correction: Document the retained-record reproductions for affected verifier changes and the first failure and skipped independent checks for each affected block. Distinguish absent historical observations from successful new measurements. Preserve the original verdicts and bring the relevant failures into regression coverage.
- Requested evidence: Supply sanitized record identifiers, original clause and readings, skipped-check results and the corrected-rule evaluation where the record permits it. Include the moving-pad timing and column, paid landing timing, Q4 and climbing-return cases.

**R1-F13** · P1 · evidence_gap · blocks readiness — The mandatory frozen two-stack validation block has not run
- Location: `docs/evidence/s18/README.md:9`; acceptance: —
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The controller designated this as the final checkpoint, and the mission specifies a single frozen validation candidate.)
- Consequence: The final combination of product code, corrected harness and verifier has no common native evidence across the required stacks and affected lifecycle paths.
- Evidence: docs/evidence/s18/README.md lines 9-10, 42-46 and 61-99, together with the developer report's validation scope. The supplied controller evidence contains the test gate only.
- Trigger: Assess this submission against the final checkpoint's complete mission and validation exit conditions.
- Expected: One clean frozen candidate carries the affected native checks on Flight alone and pinned Call of the Wild, with accurate per-run qualification and restoration records.
- Actual: The evidence page explicitly states that no frozen candidate has run. The reported native blocks use earlier commits, and the last harness and wording changes have no native observations. The developer report also identifies missing turn variants, passage, landing, disable and cold-load work.
- Why it blocks / does not: The clean offline gate cannot establish the mandatory native acceptance block.
- Requested correction: After the targeted repairs, run the controller test gate on clean committed source and the mission's focused frozen block through the guarded launcher, preflight and Invoke-NativeGate.ps1 on the specified fixture. Include corrected climbs, controller, formation, all four Wings/Fly and pilot turn variants, real time, low passage, moving and refused Land with separate applicable receipts, and disable and guarded cold-load coverage for shared lifecycle changes. Honor all prior blocked dispositions and attempt limits.
- Requested evidence: Provide sanitized per-run candidate and harness hashes, stack, fixture, run IDs, observations, verdicts, limitations and confirmation of restoration and reservation release. Preserve failed attempts. Keep cases that cannot be safely exercised explicitly unobserved.

**R1-F14** · P2 · required_gap · blocks readiness — The candidate-specific owner handoff is incomplete
- Location: `docs/evidence/s18/README.md:1`; acceptance: —
- Basis: `requirement` — mission,exit:3; origin: first_review (The mission's finish requirements are due at this final checkpoint.)
- Consequence: The owner cannot reliably identify, practice with or assess the exact tested candidate and its remaining limitations.
- Evidence: The changed-file list, docs/evidence/s18/README.md and the submitted report and evidence references contain no completed Sprint 18 handoff. The only independently confirmed candidate hash outside Git is the gate's built DLL hash.
- Trigger: Prepare the final candidate for Howie's hands-on review.
- Expected: The owner receives an accurately labeled, verifiable candidate handoff, with exact source and build identifiers, practice instructions and remaining gaps.
- Actual: The submission is explicitly an in-progress evidence page. It contains no candidate-specific ten-minute practice sheet, verified private ZIP and manifest comparison, final remote-head and parent confirmation, or consolidated carry-forward of all named unresolved cases.
- Why it blocks / does not: The final handoff and explicit disclosure of unresolved work are required deliverables.
- Requested correction: Complete the approved draft publication and verify its remote head and parent. If safely buildable, deliver the private candidate ZIP, reopen it and compare the DLL and manifest with the tested build. Supply a fresh ten-minute practice sheet, hashes, run IDs and qualification limits. Carry forward moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during grounded passage walking by name.
- Requested evidence: Supply the sanitized handoff record with head and parent verification, package and DLL hashes, manifest verification, practice-sheet reference and unresolved-case list. Keep the ZIP, raw logs, clips, saves and guard snapshots private.

**R1-F15** · P3 · optional_polish · non-blocking — Detailed walk diagnostics allocate on every exploration tick
- Location: `src/KingmakerFlight/Native/FlightHandoff.cs:163`; acceptance: —
- Basis: `follow_up` — Exploration tick diagnostics; origin: first_review (This is an optional performance improvement identified while reviewing the new diagnostic trace.)
- Consequence: The additional allocations and list maintenance can add avoidable work to the movement hot path, especially with multiple airborne party members. No frame-time regression was established by this review.
- Evidence: FlightHandoff.cs lines 163-180 call NoteWalkTick unconditionally for qualifying exploration legs and format the numeric readings before retaining the last 48 entries.
- Trigger: Travel in exploration with one or more active Flight legs while no lab trace is being consumed.
- Expected: Detailed movement diagnostics have minimal cost during ordinary play.
- Actual: Every tracked exploration movement tick formats multiple diagnostic strings twice and shifts a bounded list once full, even when the diagnostic data is never requested.
- Why it blocks / does not: No measured performance failure or required acceptance violation was established.
- Requested correction: Consider enabling the detailed trace only for diagnostics or storing bounded numeric samples and formatting them when read.
- Requested evidence: If changed, retain the diagnostic observations and check the ordinary movement path for avoidable per-tick allocations.

#### Evidence assessment

- **Inspected:** The complete 2,140-line feature diff, all 25 changed files, mission, controller request, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.; AGENTS.md, CLAUDE.md, docs/VALIDATION.md, applicable native contracts, docs/CONTROLS.md, the Sprint 18 evidence page and relevant retained Sprint 17 freeze findings.; The reported base reproduction and targeted native readings, including failed and unobserved cases, were compared with their corresponding source revisions and current harness assertions.
- **Executed verification:** Verified the snapshot HEAD, integrated base ancestry and absence of product-source divergence from the stated earlier product baseline. The base reproduction commit c2334b1 differs from 33091ee only in the lab and harness.; The controller receipt test#ee23aed1c6 and its matching log establish that scripts/Test.ps1 ran on clean commit 969231f5dac38e666921898a20f794203f9102e3, exited 0 in 287.1 seconds and left the worktree unchanged. The log SHA-256 matches the receipt.; The recorded gate passed the build and reference checks, 884/884 behavior tests, 7/7 build-input checks and 114/114 runtime-lab self-tests. The recorded DLL SHA-256 is b7d532ea7866f2ea039c72047e5c797a8fc44c97ddf68686e481122c46f9a275.; The passing offline tests include the new climb-confirmation and stopping-step examples, Q4 counterexamples, moving-pad verifier fixtures and existing R46 confirmation-window and callback-order tests.
- **Source inspection only:** The shared maneuver eligibility rule and failure lockout, per-flyer offers, command and mode invalidation paths, panel rendering and confirmation, and separation from turn budgets, steps and native-move suppression.; Agent-position walk tracking, stopping-step handling, formation submission and cancellation, held search and redirect execution, charge accounting and verifier logic. Passing offline tests do not establish these Unity behaviors.
- **Required gaps:** Corrected direct and aimed climb checks across both modes, first legal retry on the same flight and qualifying clock, actual combat-channel delivery, and original controller confirmation.; Moving controller timing and ownership at the press, cancel, held-input replay protection, actual pause behavior, and the complete formation Stop, replacement and passage controls.; Accepted-order speed for Q4, a passing independent climbing-return geometry check, and evidence of expiry before resumption for late and untaken searches.; Historical verifier replay with skipped checks identified, one frozen two-stack validation block, and the candidate-specific evidence and private handoff.
- **Limitations:** The read-only review environment precluded builds, native execution, network access and inspection of the live remote. I used the controller's recorded gate for executed verification.; The foreground transcript supplies the gate receipt only. The private native records, clips, raw logs, guard snapshots, reservation and restoration receipts, and private ledger were unavailable. The sanitized earlier-run readings have narrower evidentiary scope than direct inspection of those records.; The reported targeted native blocks used earlier commits. No frozen native run or verified private package is supplied for H. Physical controller delivery and visual acceptance remain unobserved.

#### Summary

- **Delivered behavior:** The candidate shares maneuver eligibility across direct and aimed climbs, records direct failures in the cross-mode lockout, separates key offers by flyer, tracks exploration movement using agent positions and independently computes the Q4 formula. Earlier targeted readings support the original climb diagnosis and identify a cutscene as the common formation interruption. The native climbing return and paid pause remain unresolved.
- **Scope reviewed:** Reviewed the complete feature diff and checkpoint evidence. Traced FlightInput and FlightApi through FlightControls, FlightPilot, FlightPanel, GamepadFlightInput, FlightCombatLog, FlightTravel and round completion. Examined FlightAim confirmation, destination clicks, native walks, FloorGuard agent ticks, vertical orders, FlightHandoff, WalkTrace, FlightFormation queues, foreign-command interruption, glide and landing accounting, and the adjacent controller, redirect and formation harnesses and PowerShell verdicts. Checked both false-positive and false-negative risks, including stale offers, frame-skewed movement, ignored pause observations, cutscene-driven cancellation and reconciled charges hiding geometric excess.
- **Pending later-phase work:** none
- **Unresolved questions:** Did the game remain paused throughout the failed paid-pad trial, or did the setup lose pause before the recorded movement?; Which exact movement ticks account for the untaken-search debit relative to expiry and resumption?; The genuine Flight-disabled walker comparison remains blocked under the earlier two-attempt disposition. Its braking and debit behavior remains unproven.
- **Remaining owner review:** Hands-on keyboard and physical controller feel, visual clarity of risk and failure feedback, and formation behavior using the eventual candidate practice sheet.; Whether to accept, merge or release the eventual candidate. Review readiness does not establish release qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b858-9be1-7f90-b37a-90a5e788eefb`, duration 742.3s, response sha256 `e2f8e417b65662b8b3c948299b1ac9a3c4096ff7a545b3cc17d20d661396792f`, request `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r01-e79a87`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "969231f5dac38e666921898a20f794203f9102e3",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The offline gate passed, and the candidate makes substantial progress on climb checks and moving controller previews. The final checkpoint remains incomplete. Confirmations can authorize stale orders, the stopping-step exception weakens displacement protection, the climbing return still exceeds the geometry bound, and required native checks and handoff evidence are missing.\n\nContinuation for Claude\nRepair the confirmation lifecycle, risk presentation and stopping-step handling. Complete the climb, controller and formation controls, bind Q4 to the accepted order, and distinguish held movement from resumed movement before correcting the native climbing return. Preserve the original geometry and spending limits, historical failures, blocked dispositions and genuine game interruptions. Use the existing guarded lab and attempt limits. Continue independent work when a setup is blocked. On one clean frozen candidate, perform the affected checks on both stacks and supply the scoped evidence and private handoff required by the mission. Keep physical acceptance and release decisions with Howie.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, integrated base ancestry and absence of product-source divergence from the stated earlier product baseline. The base reproduction commit c2334b1 differs from 33091ee only in the lab and harness.",
      "The controller receipt test#ee23aed1c6 and its matching log establish that scripts/Test.ps1 ran on clean commit 969231f5dac38e666921898a20f794203f9102e3, exited 0 in 287.1 seconds and left the worktree unchanged. The log SHA-256 matches the receipt.",
      "The recorded gate passed the build and reference checks, 884/884 behavior tests, 7/7 build-input checks and 114/114 runtime-lab self-tests. The recorded DLL SHA-256 is b7d532ea7866f2ea039c72047e5c797a8fc44c97ddf68686e481122c46f9a275.",
      "The passing offline tests include the new climb-confirmation and stopping-step examples, Q4 counterexamples, moving-pad verifier fixtures and existing R46 confirmation-window and callback-order tests."
    ],
    "inspected": [
      "The complete 2,140-line feature diff, all 25 changed files, mission, controller request, developer report, transcript guide, gate receipt and log, and empty prior-findings ledger.",
      "AGENTS.md, CLAUDE.md, docs/VALIDATION.md, applicable native contracts, docs/CONTROLS.md, the Sprint 18 evidence page and relevant retained Sprint 17 freeze findings.",
      "The reported base reproduction and targeted native readings, including failed and unobserved cases, were compared with their corresponding source revisions and current harness assertions."
    ],
    "limitations": [
      "The read-only review environment precluded builds, native execution, network access and inspection of the live remote. I used the controller's recorded gate for executed verification.",
      "The foreground transcript supplies the gate receipt only. The private native records, clips, raw logs, guard snapshots, reservation and restoration receipts, and private ledger were unavailable. The sanitized earlier-run readings have narrower evidentiary scope than direct inspection of those records.",
      "The reported targeted native blocks used earlier commits. No frozen native run or verified private package is supplied for H. Physical controller delivery and visual acceptance remain unobserved."
    ],
    "required_gaps": [
      "Corrected direct and aimed climb checks across both modes, first legal retry on the same flight and qualifying clock, actual combat-channel delivery, and original controller confirmation.",
      "Moving controller timing and ownership at the press, cancel, held-input replay protection, actual pause behavior, and the complete formation Stop, replacement and passage controls.",
      "Accepted-order speed for Q4, a passing independent climbing-return geometry check, and evidence of expiry before resumption for late and untaken searches.",
      "Historical verifier replay with skipped checks identified, one frozen two-stack validation block, and the candidate-specific evidence and private handoff."
    ],
    "source_inspection_only": [
      "The shared maneuver eligibility rule and failure lockout, per-flyer offers, command and mode invalidation paths, panel rendering and confirmation, and separation from turn budgets, steps and native-move suppression.",
      "Agent-position walk tracking, stopping-step handling, formation submission and cancellation, held search and redirect execution, charge accounting and verifier logic. Passing offline tests do not establish these Unity behaviors."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A3",
        "A4"
      ],
      "actual": "The key offer captures only a Flight leg or vertical motion. An ordinary real-time native walk has neither, so replacing walk A with walk B can leave both offers with null Order. Same also accepts any later null order. Offers persist through an intervening mode change if the mode and terms match again at the next press. The panel's shown risk and held view lack the replacement identity as well.",
      "basis": {
        "consequence": "A second press can roll a stale climb and interrupt a newer lawful movement command without presenting a fresh offer.",
        "evidence": "FlightPilot.cs lines 249-254, VerticalOrders.cs lines 47-52, FlightDestinations.cs lines 265-280 and ClimbConfirmations.cs lines 97-101 establish the native-walk case. FlightApi.OnCombatModeChanged and FlightAim.NoteForeignCall do not invalidate key offers. FlightPanel.NoteShownPlan and FlightPilot.NotePanelShown compare no order identity.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new confirmation implementation was reviewed against the explicit A3 invalidation requirement.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires confirmations to lapse on replacement and combat-mode changes.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A confirmation belongs to the same flyer, flight, source, mode, applicable turn, lawful order and risk throughout its lifetime.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightPilot.cs",
        "line": 251
      },
      "priority": "P1",
      "requested_correction": "Invalidate the affected flyer's pending confirmation when a genuine new command, Stop or mode transition occurs. Cover native walks, Flight orders and panel/controller confirmations. Preserve other flyers' offers, normal progress of the same order and the existing failure lockout.",
      "requested_evidence": "Exercise Page Up over native walk A, replace it with B, then press within five seconds. Include B finishing before the press, a mode round trip, a held panel confirmation and the original controller. Each stale confirmation must require a fresh offer with zero rolls and no interruption of B. Keep positive controls for an unchanged order and two unchanged flyers.",
      "title": "Climb offers survive genuine command replacements and intervening mode changes",
      "trigger": "Offer a climb during real-time native travel with destination controls off, redirect at the same height and speed, then press Page Up again within five seconds."
    },
    {
      "acceptance_ids": [
        "A3"
      ],
      "actual": "ClimbNote returns a nonempty string for a failed-maneuver refusal. Render treats any non-null note on an affordable quote as an allowed risk. The preview quote omits the climb gate. When the lock clears, the earlier refused frames can therefore satisfy the prior-frame confirmation check.",
      "basis": {
        "consequence": "The original controller can roll a climb on the first frame it becomes legal while the player has only seen a refusal.",
        "evidence": "FlightPanel.cs lines 320-328 pass quote.Allowed && climbNote != null to NotePanelShown. FlightPilot.cs lines 803-807 return text for both refusal and approval. FlightApi.cs lines 1992-2005 process the round, refresh the panel and then poll the controller. FlightPilot.cs lines 702-716 retain the earlier allowed frame.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The candidate extends these panel checks to real-time combat, where round completion can change eligibility during a poll.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "A refused maneuver must not count as an already displayed, approvable risk.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A newly legal climb must have appeared as allowed with its actual risk on an earlier displayed frame before confirmation can roll it.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightPanel.cs",
        "line": 327
      },
      "priority": "P1",
      "requested_correction": "Carry actual maneuver eligibility separately from the note text and reset the displayed-approval history while the maneuver is refused. Keep the earlier-frame protection on both panel and controller paths.",
      "requested_evidence": "Show a locked climb, press Confirm on the frame the round clears, then confirm again after an allowed frame. Verify zero rolls on the first input and exactly one on the fresh confirmation. Include the unchanged ordinary takeoff and descent controls.",
      "title": "A refused panel climb is recorded as an allowed offer",
      "trigger": "Leave a steep climb planned on the original controller panel through a real-time lockout and press Confirm as the round completes."
    },
    {
      "acceptance_ids": [
        "A1",
        "A3"
      ],
      "actual": "AimPlan.Label returns immediately for real time, before formatting the pilot's DC, chance and consequence. The new mode-aware formatting is unreachable for that case. Both direct and aimed failures still call PilotLog.Blocked, which always says unavailable until next turn. An added-risk refusal also retains turn-only wording.",
      "basis": {
        "consequence": "An aimed confirmation can authorize an undisclosed check, and the durable combat log gives the wrong retry condition in real time.",
        "evidence": "AimPlan.cs lines 524 and 1064-1078, FlightAim.LabelBody and RollOrder, FlightPilot.cs lines 225-226 and 316, and PilotLog.cs line 41. The updated guide promises displayed risk and a real-time round-based lockout.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final wording change and its actual UI and combat-log callers were inspected together.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The required risk and failure feedback is inconsistent across the controls affected by this sprint.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The real-time aimed offer displays the applicable Fly check and consequence. Failure messages and the game's combat log accurately describe the qualifying round in real time and the turn in turn-based combat.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Core/AimPlan.cs",
        "line": 1064
      },
      "priority": "P2",
      "requested_correction": "Format the real-time pilot risk alongside the game-time price and make all applicable failure and changed-risk wording mode-aware. Retain the existing turn-based and pilot-off behavior.",
      "requested_evidence": "Add allowed real-time aimed-label tests and failure-message tests for both modes. Observe one correctly worded entry in the game's Combat channel for a real-time failure through each applicable control path.",
      "title": "Real-time aimed risk is hidden and the combat log still promises next turn",
      "trigger": "Preview an allowed steep aimed climb in real-time combat, or fail a direct or aimed climb and inspect the scrollable combat log."
    },
    {
      "acceptance_ids": [
        "A1",
        "B"
      ],
      "actual": "Any moving agent grants three opportunities to reset the vertical order's anchor. Each displacement is accepted solely by its magnitude against the current speed and delta. The allowance is never consumed after following a step, has no direction or ownership check and can use a different frame's delta from the movement it measures.",
      "basis": {
        "consequence": "Several unrelated sideways displacements can be absorbed by an ongoing climb. A genuine 0.122 m stopping step can also be rejected when the subsequent observation has a shorter delta.",
        "evidence": "VerticalOrders.cs lines 95-106 and 171-185 reset the anchor after every matching displacement. StoppingStep.cs lines 13-20 admit 0.10 m at 3.048 m/s and 0.04 s on each of three ticks, including a lateral move. The same rule rejects 0.12192 m at a later 0.03 s observation. StoppingStepTests checks isolated scalar values only.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new stopping exception changes the existing displacement and interruption contract.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "Preserving shove, teleport and genuine replacement invalidation is explicit in the mission. The new exception has no evidence that an accepted displacement belongs to the interrupted walk.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Follow only the interrupted walk's legitimate stopping movement. Retain the existing displacement protection for unrelated movement and command changes.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerFlight/Native/VerticalOrders.cs",
        "line": 171
      },
      "priority": "P1",
      "requested_correction": "Bind the stopping exception to the actual interrupted motion and its observed tick, and consume it when that motion is accounted for. Avoid relaxing the general displacement tolerance.",
      "requested_evidence": "Cover the observed direct-key and D-pad stopping steps, variable frame deltas, a comparable lateral or reverse shove, a second displacement after a legitimate step, a replacement command and a teleport. Verify arrival only for the legitimate stopping case.",
      "title": "The stopping-step exception accepts unrelated displacement for three ticks",
      "trigger": "Begin a height change over a moving walk, then receive another short sideways displacement during the first three vertical updates."
    },
    {
      "acceptance_ids": [
        "A1",
        "A2",
        "A3",
        "A4"
      ],
      "actual": "The real-time aimed lockout attempt remains unobserved and the corrected retry check has not run. The harness accepts a refusal label and zero commits without checking the click's actual refusal. It uses global round counts, starts the game-clock measurement after B's control, and never asserts that duration. The first flight serial is captured after the first switch. The log test counts Flight's internal recent list, which is populated before delivery to the game. The panel test invokes PanelPress directly and there is no new original-controller climb trial.",
      "basis": {
        "consequence": "A missed aimed input, early lockout clear, flight replacement, undelivered combat entry or controller-specific double roll can escape the current readings.",
        "evidence": "ClimbChecksScenario.cs lines 222-244, 251-281, 298-336, 353-435 and 488. AimScenario.DestinationCommit already records refused and moveOrders. FlightCombatLog.cs lines 35-50 append to Recent before checking the game view. The Sprint 18 evidence page line 46 records the failed measurement and missing real-time aimed case.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The new scenario is the primary evidence submitted for the direct-climb acceptance cases.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires actual refusal and first legal retry on the same flight and appropriate clock, with the original controller and control cases exercised.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both mode directions establish the actual direct and aimed refusal, unchanged flight, correct qualifying turn or game-time round, pause exclusion and first legal retry. The control flyer and other maneuver remain independently usable.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/ClimbChecksScenario.cs",
        "line": 400
      },
      "priority": "P1",
      "requested_correction": "Bind the observations to A before failure and through retry. Capture the qualifying clock and pause state throughout, verify that the aimed click reached the intended flyer and was refused, and measure the absence of new debit or motion. Observe actual combat-channel delivery and drive the original controller confirmation path. Check both selected flyers' displayed offers and the per-flyer control while A is still locked.",
      "requested_evidence": "Provide corrected guarded readings on both stacks showing the two switch directions, actual refusal and legal retry, zero extra roll or cost, one timed success, one delivered failure entry and the original controller path. Preserve all earlier failed and unobserved dispositions.",
      "title": "The climb scenario does not establish the complete cross-mode and controller contract",
      "trigger": "Use the submitted climb scenario to qualify a turn-based failure followed by a real-time aimed attempt, pause, B's control climb and A's retry."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The controlled observation moved to 0.45 s and the verifier accepts 0.4-0.5 s, leaving no observation in the intended 0.20-0.30 s window. Moving is checked at first green only. Later cumulative progress and an unfinished command do not establish movement at the press. The column check substitutes speed times delta for an observed step and accepts an unsigned offset up to that value plus 1 cm. The trials omit cancel and do not hold the input through completion to test replay. The recorded command and owner types do not establish their identities across the press.",
      "basis": {

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r01-review part=2/2 sha256=430c39a424f8e8cfbe032fae1687a02023a57ac488730ff34e8bd33a8e93df1f -->
_Part 2 of 2._


        "consequence": "A preview that disappears during the intended timing window, a stopped flyer with an unfinished command, or a displaced column can qualify. Cancellation and held-input behavior remain unproved.",
        "evidence": "MovingPadScenario.cs lines 29-49 and 79-138, FlightLab.Common.ps1 lines 4145-4170, and Test-RuntimeLab.ps1 lines 3272-3277. The positive synthetic column accepts 0.1524 m without a measured displacement vector. The evidence page lines 57-67 acknowledges missing cancel.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The revised timing and movement measurements are central to the requested controller repair.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires the original timing intent, independent continued-motion proof, cancel, stable targeting and absence of replay.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Keep early legal previews such as 0.17 s, verify availability in the intended timing window, and independently prove continued travel and a fresh press while the old order is moving. A vertical edit follows the flyer's actual position.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/MovingPadScenario.cs",
        "line": 92
      },
      "priority": "P1",
      "requested_correction": "Record separate first-green, controlled timing and actual press observations. Correlate selection, owner, command and issued-leg identities, positions and input/aim frames. Judge the column against the actual poll and tick displacement. Complete cancel, Stop with delayed reply and held-input trials, recording arrival and final charge. Retain the existing offline R46 coverage for both devices and callback orderings.",
      "requested_evidence": "Show passing reversal, column, cancel and delayed-Stop cases on both stacks. Add rejecting verifier examples for a transient preview, stopped-at-press flyer, substituted command, wrong-direction column offset and duplicate execution. A valid early preview must still pass.",
      "title": "Moving-pad verification no longer proves the intended timing or movement at confirmation",
      "trigger": "Obtain first green at 0.17 s, then temporarily lose the preview or stop moving before the later observation and confirmation."
    },
    {
      "acceptance_ids": [
        "B"
      ],
      "actual": "The latest reported paid-pad trial moved 0.23 m and was charged during the requested pause. The harness now records pausedAtShown and pausedAtPress, but the verifier reads only the requested paused flag. The positive fixture contains neither actual pause observation. The new instrumentation has not run.",
      "basis": {
        "consequence": "A setup that never remained paused can be mistaken for a valid pause test, and the observed movement and debit remain unexplained.",
        "evidence": "MovingPadScenario.cs lines 189 and 203-238, FlightLab.Common.ps1 lines 4176-4194, Test-RuntimeLab.ps1 lines 3280-3284 and the reported 9c0b72e runs 20261227T154651Z and 20261227T155013Z in docs/evidence/s18/README.md line 65.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The submitted evidence reports an open pause failure and an unexecuted measurement correction.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The paid controller pause contract is affected and required by the validation instructions. The evidence cannot yet distinguish a setup failure from a product defect.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A verified pause holds position, height and movement balance until resume, then executes the latest legal edit once.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4176
      },
      "priority": "P1",
      "requested_correction": "Require actual game pause observations through the hold and resume. Separate a failed pause setup from movement under a confirmed pause, and correct any demonstrated product motion or debit under pause.",
      "requested_evidence": "Provide rejecting fixtures for missing or false pause observations and guarded traces of both paused and unpaused paid edits, including command, height, balance, pending state and settlement counts.",
      "title": "The paid-pad pause failure remains open and the new pause readings are ignored",
      "trigger": "Request pause during an acting-turn climb and edit its height with the controller while the game may have cleared the pause."
    },
    {
      "acceptance_ids": [
        "C"
      ],
      "actual": "The cutscene trace usefully explains the original all-member interruption. The sideways cases only switch selection. The verdict does not assert the resulting selected identity, and the probe records interrupts without a complete issue-to-cancellation command history. Stop is issued to the reselected group after the trial. There is no in-transit one-member Stop or genuine replacement control, and the diagnostic path skips FormationTake.",
      "basis": {
        "consequence": "The observed sideways arrivals cannot rule out stale resubmission after Stop, a replacement losing to queued formation work, or a selection helper that failed to perform the intended swap.",
        "evidence": "FormationScenario.cs lines 76-90, 170-220 and FormationProbe.cs lines 27-43 and 78-88. The evidence page lines 72-85 reports the KressleDialogue interruption, successful sideways swaps and missing Stop and passage controls.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review examined the formation diagnosis and the missing controls expressly required by C.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The mission requires latest-order wins, one-member Stop with no stale return, command provenance and shared mixed-party regressions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Matched held and walker-selected trials demonstrate correct slots away from the cutscene, and real Stop and replacement commands independently supersede the corresponding member's movement.",
      "id": "R1-F8",
      "location": {
        "file": "tools/RuntimeHarness/FormationScenario.cs",
        "line": 176
      },
      "priority": "P1",
      "requested_correction": "Complete the matched controls away from the cutscene, assert the actual selection and track per-unit issue frame, identity, caller, slot, cancellation and marker cleanup. Stop one member and issue a genuine replacement during travel. Retain the original cutscene outcomes and respect the game's interruption and AI ownership. Exercise the shared passage and selection regressions.",
      "requested_evidence": "Show both destination settings on both stacks with the walker and each flyer bound to their own current slots, sources and heights, no paused work, no stale return or extra orders, and no leftover markers. Include the independent Stop, replacement and mixed-passage readings.",
      "title": "Formation evidence omits the one-member Stop and replacement controls",
      "trigger": "After a paused mixed-party redirect resumes, select the walker, stop one flyer or give it a new destination while the other two members continue."
    },
    {
      "acceptance_ids": [
        "D1"
      ],
      "actual": "The verifier independently calculates the formula, but speed and orderSpeed are two reads of product.FlightSpeedOf(a), one at review and one after the movement and five additional frames. Neither reading is tied to the accepted level command's captured approval speed. Comparing the two live values cannot detect a correlated incorrect speed.",
      "basis": {
        "consequence": "An inflated common speed can admit an excessive stopping debit, and an unrelated speed change after arrival can reject a correctly charged order.",
        "evidence": "RedirectScenario.cs lines 317, 433 and 444-447, FlightApi.cs lines 501 and 1505-1510, and FlightLab.Common.ps1 lines 4401-4404. The positive fixture at Test-RuntimeLab.ps1 line 3495 duplicates one scalar in both fields. At 8.2 m/s both fields would support 0.41 m even if the accepted order actually used 3.048 m/s.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new verifier was checked against the mission's requirement to verify speed against the observed order.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "Q4 must be derived from a finite positive speed established for the actual accepted order.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An independently observed approval speed is matched to the speed bound to this specific accepted level order and used to derive max(0.10 m, 0.05 s \u00d7 speed).",
      "id": "R1-F9",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 446
      },
      "priority": "P1",
      "requested_correction": "Capture the approved order's speed and identity at acceptance, compare it with the actor's observed effective speed for that approval, and reject missing, nonpositive or mismatched readings. Preserve the independent formula, rounding, charge reconciliation and separate climbing ceiling.",
      "requested_evidence": "Retain the required 4.45 m rejection and 4.20 m positive control. Add a correlated inflated-speed counterexample against a 3.048 m/s accepted order, an after-arrival speed change and observed Wings and Fly order-speed controls. Keep the walker comparison explicitly unproven unless a materially suitable fixture becomes available.",
      "title": "Q4 compares two live speed reads instead of verifying the accepted order's speed",
      "trigger": "Evaluate a level reversal whose reported speed is consistently wrong or whose effective speed changes after acceptance."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "The new trace reports 0.112 m outward, 0.107 m charged without progress and partial subsequent progress, leaving walk + 2 - quote at 0.47 m. The bound remains 0.2 m and the verifier still fails. No product repair for the native-to-climbing-return handoff is present.",
      "basis": {
        "consequence": "The flyer can continue away from its accepted destination and consume movement beyond the independently permitted geometry. Reducing the remaining climb debit hides the discrepancy in the total.",
        "evidence": "docs/evidence/s18/README.md lines 95-99 records run 20261227T150141Z. The retained freeze documents the recurring excess. FlightDestinations.RetireCourse clears nativeWalk and returns when there is no Flight leg, so its existing agent-stop handling for a running Flight leg does not cover this source of travel. FlightAim.DispatchOrder calls that path before the new course.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "D2 explicitly requires correction of demonstrated excess motion, and the candidate reports the independent check still failing.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The observed 0.47 m discrepancy exceeds the unchanged required 0.2 m bound. A balanced receipt alone cannot satisfy D2.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The accepted climbing return takes over the lawful native walk without excess handoff travel, stays within the independent geometry bound and never exceeds the climbing quote.",
      "id": "R1-F10",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightDestinations.cs",
        "line": 504
      },
      "priority": "P1",
      "requested_correction": "Correct the demonstrated native handoff excess using the actual command ownership and tick sequence. Preserve genuine interruptions, the single position writer, the exact climbing ceiling and the existing geometry bound. Do not extend Q4 to climbing returns or mask movement with a balancing adjustment.",
      "requested_evidence": "Provide controlled native return traces on both stacks with the outbound command's end, accepted return, actual first steps, measured walk, climb components, independent debit and one settlement. Demonstrate absolute walk + 2 - quote within 0.2 m and the separate spending ceiling.",
      "title": "The native climbing return still exceeds its independent geometry bound",
      "trigger": "Start an ordinary native walk from rest with destinations and pilot off, then accept the in-time Ctrl climbing return while moving."
    },
    {
      "acceptance_ids": [
        "D2"
      ],
      "actual": "The new handoffFrames series starts after the delayed answer helper returns. Timeout cases have already waited for resumption before sampling starts. The untaken helper yields an extra frame after moving the deadline, then samples drift and debit. Current-command labels on later frames cannot establish which movement tick occurred before cancellation or expiry. The verifier does not inspect these new stamps.",
      "basis": {
        "consequence": "A debit during the hold and a lawful debit after expiry remain indistinguishable. The source of the outward step cannot be assigned conclusively from the later frame samples.",
        "evidence": "RedirectScenario.cs lines 84-98, 331-375 and 389-426. FlightLab.Common.ps1 lines 4346-4386 checks aggregate readings only. FREEZE-2.md lines 708-716 identifies the unresolved 0.10-0.12 m untaken debit and the absent event sequence.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The submitted instrumentation was compared with the specific missing observations identified in D2 and the retained freeze.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The mission requires zero motion and charge while held and actual expiry before the old walk resumes.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The observations order the last old tick, hold start, request and callback, deadline or cancellation, expiry, first subsequent movement tick and corresponding debit.",
      "id": "R1-F11",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 394
      },
      "priority": "P1",
      "requested_correction": "Begin event and balance capture before the hold and retain it through the first post-decision movement. Correlate actual command identities, accepted course and tick boundaries. Evaluate the in-time, late and untaken sequences independently, including the existing callback orderings.",
      "requested_evidence": "Show no held displacement or charge, expiry before the same original command resumes in late and untaken cases, and no retry, extra roll, replacement or settlement. Include rejecting examples where movement precedes expiry or the resumed command differs.",
      "title": "The handoff trace starts too late to establish hold, expiry and resumption",
      "trigger": "Deliver a late callback or clear the pending path for the untaken case and let the product poll before the answer is delivered."
    },
    {
      "acceptance_ids": [
        "D3"
      ],
      "actual": "The evidence summarizes Q4 replay and the new controller measurements, but does not give the clause-by-clause retained-record reproduction for the changed verifier rules or identify the independent checks skipped in the new failing blocks. The verifier still exits on the first exception, including inTime before late, untaken and the level reversal.",
      "basis": {
        "consequence": "A repaired early clause can conceal another failure, and historical records missing newly required fields can be mistaken for passing evidence for a new rule.",
        "evidence": "docs/evidence/s18/README.md lines 57-67 and 89-109, FlightLab.Common.ps1 lines 4145-4166, 4205-4208 and 4346-4404. FREEZE-2.md lines 673-697 demonstrates the existing first-failure and skipped-check problem and the historical missing-field distinction.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "D3 independently requires retained-record reproduction and reporting of checks skipped by earlier failures.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The changed timing, column, landing and speed clauses need the required comparison with the original records and verdicts.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Historical verdicts remain intact, with the original first failing clause and independently evaluated skipped checks distinguished from new-run results and offline counterexamples.",
      "id": "R1-F12",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 89
      },
      "priority": "P2",
      "requested_correction": "Document the retained-record reproductions for affected verifier changes and the first failure and skipped independent checks for each affected block. Distinguish absent historical observations from successful new measurements. Preserve the original verdicts and bring the relevant failures into regression coverage.",
      "requested_evidence": "Supply sanitized record identifiers, original clause and readings, skipped-check results and the corrected-rule evaluation where the record permits it. Include the moving-pad timing and column, paid landing timing, Q4 and climbing-return cases.",
      "title": "Required retained-record and skipped-clause accounting is incomplete",
      "trigger": "Review a failed movement block where an early controller or in-time clause prevents subsequent independent checks from executing."
    },
    {
      "acceptance_ids": [],
      "actual": "The evidence page explicitly states that no frozen candidate has run. The reported native blocks use earlier commits, and the last harness and wording changes have no native observations. The developer report also identifies missing turn variants, passage, landing, disable and cold-load work.",
      "basis": {
        "consequence": "The final combination of product code, corrected harness and verifier has no common native evidence across the required stacks and affected lifecycle paths.",
        "evidence": "docs/evidence/s18/README.md lines 9-10, 42-46 and 61-99, together with the developer report's validation scope. The supplied controller evidence contains the test gate only.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The controller designated this as the final checkpoint, and the mission specifies a single frozen validation candidate.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The clean offline gate cannot establish the mandatory native acceptance block.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "One clean frozen candidate carries the affected native checks on Flight alone and pinned Call of the Wild, with accurate per-run qualification and restoration records.",
      "id": "R1-F13",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 9
      },
      "priority": "P1",
      "requested_correction": "After the targeted repairs, run the controller test gate on clean committed source and the mission's focused frozen block through the guarded launcher, preflight and Invoke-NativeGate.ps1 on the specified fixture. Include corrected climbs, controller, formation, all four Wings/Fly and pilot turn variants, real time, low passage, moving and refused Land with separate applicable receipts, and disable and guarded cold-load coverage for shared lifecycle changes. Honor all prior blocked dispositions and attempt limits.",
      "requested_evidence": "Provide sanitized per-run candidate and harness hashes, stack, fixture, run IDs, observations, verdicts, limitations and confirmation of restoration and reservation release. Preserve failed attempts. Keep cases that cannot be safely exercised explicitly unobserved.",
      "title": "The mandatory frozen two-stack validation block has not run",
      "trigger": "Assess this submission against the final checkpoint's complete mission and validation exit conditions."
    },
    {
      "acceptance_ids": [],
      "actual": "The submission is explicitly an in-progress evidence page. It contains no candidate-specific ten-minute practice sheet, verified private ZIP and manifest comparison, final remote-head and parent confirmation, or consolidated carry-forward of all named unresolved cases.",
      "basis": {
        "consequence": "The owner cannot reliably identify, practice with or assess the exact tested candidate and its remaining limitations.",
        "evidence": "The changed-file list, docs/evidence/s18/README.md and the submitted report and evidence references contain no completed Sprint 18 handoff. The only independently confirmed candidate hash outside Git is the gate's built DLL hash.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The mission's finish requirements are due at this final checkpoint.",
        "reference": "mission,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The final handoff and explicit disclosure of unresolved work are required deliverables.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The owner receives an accurately labeled, verifiable candidate handoff, with exact source and build identifiers, practice instructions and remaining gaps.",
      "id": "R1-F14",
      "location": {
        "file": "docs/evidence/s18/README.md",
        "line": 1
      },
      "priority": "P2",
      "requested_correction": "Complete the approved draft publication and verify its remote head and parent. If safely buildable, deliver the private candidate ZIP, reopen it and compare the DLL and manifest with the tested build. Supply a fresh ten-minute practice sheet, hashes, run IDs and qualification limits. Carry forward moving and spent Acid Splash, outdoor gathering, Call of the Wild Shift, true controller doorway traversal, real-time cancellation after disable and saving during grounded passage walking by name.",
      "requested_evidence": "Supply the sanitized handoff record with head and parent verification, package and DLL hashes, manifest verification, practice-sheet reference and unresolved-case list. Keep the ZIP, raw logs, clips, saves and guard snapshots private.",
      "title": "The candidate-specific owner handoff is incomplete",
      "trigger": "Prepare the final candidate for Howie's hands-on review."
    },
    {
      "acceptance_ids": [],
      "actual": "Every tracked exploration movement tick formats multiple diagnostic strings twice and shifts a bounded list once full, even when the diagnostic data is never requested.",
      "basis": {
        "consequence": "The additional allocations and list maintenance can add avoidable work to the movement hot path, especially with multiple airborne party members. No frame-time regression was established by this review.",
        "evidence": "FlightHandoff.cs lines 163-180 call NoteWalkTick unconditionally for qualifying exploration legs and format the numeric readings before retaining the last 48 entries.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "This is an optional performance improvement identified while reviewing the new diagnostic trace.",
        "reference": "Exploration tick diagnostics",
        "related_to": []
      },
      "blocking_rationale": "No measured performance failure or required acceptance violation was established.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Detailed movement diagnostics have minimal cost during ordinary play.",
      "id": "R1-F15",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightHandoff.cs",
        "line": 163
      },
      "priority": "P3",
      "requested_correction": "Consider enabling the detailed trace only for diagnostics or storing bounded numeric samples and formatting them when read.",
      "requested_evidence": "If changed, retain the diagnostic observations and check the ordinary movement path for avoidable per-tick allocations.",
      "title": "Detailed walk diagnostics allocate on every exploration tick",
      "trigger": "Travel in exploration with one or more active Flight legs while no lab trace is being consumed."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r01-e79a87",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate shares maneuver eligibility across direct and aimed climbs, records direct failures in the cross-mode lockout, separates key offers by flyer, tracks exploration movement using agent positions and independently computes the Q4 formula. Earlier targeted readings support the original climb diagnosis and identify a cutscene as the common formation interruption. The native climbing return and paid pause remain unresolved.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Hands-on keyboard and physical controller feel, visual clarity of risk and failure feedback, and formation behavior using the eventual candidate practice sheet.",
      "Whether to accept, merge or release the eventual candidate. Review readiness does not establish release qualification."
    ],
    "scope_reviewed": "Reviewed the complete feature diff and checkpoint evidence. Traced FlightInput and FlightApi through FlightControls, FlightPilot, FlightPanel, GamepadFlightInput, FlightCombatLog, FlightTravel and round completion. Examined FlightAim confirmation, destination clicks, native walks, FloorGuard agent ticks, vertical orders, FlightHandoff, WalkTrace, FlightFormation queues, foreign-command interruption, glide and landing accounting, and the adjacent controller, redirect and formation harnesses and PowerShell verdicts. Checked both false-positive and false-negative risks, including stale offers, frame-skewed movement, ignored pause observations, cutscene-driven cancellation and reconciled charges hiding geometric excess.",
    "unresolved_questions": [
      "Did the game remain paused throughout the failed paid-pad trial, or did the setup lose pause before the recorded movement?",
      "Which exact movement ticks account for the untaken-search debit relative to expiry and resumption?",
      "The genuine Flight-disabled walker comparison remains blocked under the earlier two-attempt disposition. Its braking and debit behavior remains unproven."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
