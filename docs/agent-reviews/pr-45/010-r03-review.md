<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r03-review part=1/2 sha256=03111fa92ba0c4a2d743b1e96b07cb2378f87b5609e93ab9a60368e7786a3b84 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 3 — candidate `756d5a0cbc`

**Decision:** `changes_required` — The placement repair and lawful pilot-on climb are supported, and the candidate's offline gate passed. A pad confirmation can still fail during redraw. The attack and lifecycle checks can certify invalid observations, the reversal records do not reconcile, and the R29 and Q4 implementations have remaining defects.

Continuation for Claude
Preserve the three frozen passes and their failures. Correct the confirmation path and exercise both adapters through an actual approval decision. Tighten the attack, passage, pointer and lifecycle predicates, then reassess retained results against those predicates. Reconcile the historical verdicts and movement accounts offline, including the previously skipped checks. Restrict Q4 to the owner's level-order decision, correct the disabled-walker verifier, and close the pre-journal gap in R29. Supply the missing R44 measurements, bounded R48 dispositions and reviewable private handoff evidence identified below.

Keep newer results attached to their own commits. Respect every exhausted two-attempt limit. Use retained observations and offline verification wherever another native attempt is excluded. Any remaining permitted native work stays targeted, guarded and isolated. Keep items 3–9 open, preserve the separate moving-pad and formation defects, and leave S17-2, S17-3 and S17-4 pending for the final checkpoint. Keep the PR in draft.

#### Findings

**R3-F1** · P1 · defect · blocks readiness — A pad confirmation can throw when its redraw invalidates the held offer
- Location: `src/KingmakerFlight/Native/FlightAim.cs:1080`; acceptance: R46, Pro 1
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightAim.cs; origin: repair_regression (The repair introduced the rendered-offer state and the post-redraw nullable timestamp read. The failure occurs on the callback ordering explicitly identified in OWNER AMENDMENT 1.); continues R2-F7
- Consequence: A player can lose the very confirmation this repair is meant to preserve, with an exception instead of a visible refusal or approval decision.
- Evidence: FlightAim.cs:1060-1087 captures most of the offer, redraws at 1069 and calls NoteHeld at 1080. Lines 1156-1159 dereference the mutable timestamp. Lines 4154-4156 and HeldOffer.Rendered clear it for a refusal. PreviewRouteWhenStill also runs before the snapshot at line 1002.
- Trigger: An allowed moving offer is followed by a searching cue. Within half a second, the same owner remains active and the route returns a refusal before the fresh A/Cross press is processed.
- Expected: A fresh press consumes one coherent snapshot of the last rendered offer before preview refresh. A changed or refused route receives the ordinary safe approval decision without an exception.
- Actual: The pad captures the held quote and route, then calls Quote and Draw before NoteHeld. Draw can render Other and clear HeldOffer.AllowedAt. NoteHeld subsequently reads AllowedAt.Value. A newly refused route therefore throws during the fresh confirmation, before the approval is installed. A newly allowed redraw instead overwrites the timestamp used by the diagnostic.
- Why it blocks / does not: This is a reachable failure in the required player input path.
- Requested correction: Capture the eligible cue, timestamp and complete approved terms before replacing route data or drawing. Use that snapshot throughout consumption and diagnostics. Preserve owner, cancellation, movement, route and risk checks.
- Requested evidence: Drive a pad press on the second searching frame with a callback returning an explicit refusal just before the press. Verify no exception, no charge or roll, a visible disposition and an accurate held-counter result. Cover an allowed callback on either side of the press as well.

**R2-F7** · P1 · evidence_gap · blocks readiness — The pending-click test assumes a second confirmation and misses the required adapter behavior
- Location: `tools/RuntimeHarness/RedirectScenario.cs:224`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:156-158,evidence:source:docs/evidence/s17/FREEZE-2.md:437-448; origin: new_evidence (The added pending sample and targeted results expose the remaining mismatch between the acceptance rule and the measured behavior.)
- Consequence: The tests can reject a correct one-press commitment and cannot establish that a live moving confirmation survives callback ordering, timeout or cancellation.
- Evidence: RedirectScenario.cs:141-184,189-225,292-302, HeldOfferTests.cs and FREEZE-2.md:295-300,437-445. The earlier FA confirmation was lost and the later measurement explicitly reports no live-owner reading.
- Trigger: The pending route returns unchanged terms that should commit on the original press, or the last input changes after the timer's preview was generated.
- Expected: The test distinguishes immediate acceptance of equal or better terms, one fresh approval for worse terms and safe expiry. Timing begins at the final input and ends with the first matching rendered offer.
- Actual: The new pending sample still performs a second click unconditionally and requires the old order to remain active with zero return commitments before that click. An unchanged offer correctly committed on the first press would fail this check. Its timer still starts three frames after the return input for ordinary reversals and can read an earlier allowed quote immediately after the native height edit. The latest FA sample had no live owner and heldDelta was zero. CotW had no qualifying searching cue. HeldOfferTests exercise eligibility and the pad button filter, without driving the mouse adapter, route callback, approval and actual outcome.
- Why it blocks / does not: The required R46 behavior remains unverified through both adapters.
- Requested correction: Branch the observation on the returned terms and actual first-click outcome. Witness the owner, rendered offer and pending state at the press. Correct the timing boundaries. Add deterministic adapter-level tests covering callback order, the second pending frame, both sides of the time limit, changed risk or price, edits, Stop, timeout and a held button.
- Requested evidence: Show one-commit and ask-again outcomes with order, roll and debit counts through both adapters. Publish any qualifying retained native trace and accurate timing. Keep genuinely exhausted live-owner and moving-pad cases explicitly unshown or blocked.

**R2-F4** · P1 · defect · blocks readiness — A missing or unrelated walker command can still certify the attack comparison
- Location: `tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:293`; acceptance: R45, R47, Pro 2
- Basis: `requirement` — exit:1,exit:2,amendment:1,evidence:source:tools/RuntimeHarness/AttackComparison.cs:81; origin: new_evidence (The new comparison object and its caller expose the remaining invalid-negative-reference path after the zero-coverage repair.)
- Consequence: The comparison can still hide a genuine failed approach behind an invalid walker control and certify a cast outside the cell's own legal-range verdict.
- Evidence: QualifyAttackRepeatScenario.cs:130-135,290-304,352-421 and AttackComparison.cs:56-95. The wrong-spell test covers a flyer in a positive direction. It does not exercise a wrong command on the walker reference. CastCounter now identifies successful intended casts, which fixes only part of the failure.
- Trigger: The pre-hover hit test finds the enemy, but the click yields no matching Acid Splash command in one direction while other directions cast successfully.
- Expected: Every comparison has the intended target and spell command, a valid input, the required Flight state and an attributable approach and outcome. A genuine command ending unused is distinguished from an absent or unrelated command.
- Actual: AttackComparison now rejects incomplete and all-negative references, but Shown is derived from the presence of a casts field and absence of notShown. The recorded clicked flag, matching command, approach, range verdict and Attempts are never used. A walker direction with no command or a wrong spell can become a valid negative reference whenever another direction casts. The comparison then ignores every flyer failure in that direction. The pointer hit is tested before the hover interval, without validating the dispatch against the resulting command.
- Why it blocks / does not: The reference determines whether a player-facing attack failure is attributed to Flight or to the game.
- Requested correction: Carry command identity, validated dispatch, intended attempt and outcome, approach and range validity into the comparison. Reject invalid controls and missing direction or repeat coverage. Apply the legal-range condition consistently to all sets.
- Requested evidence: Add negative tests with four valid walker casts and a fifth missing, wrong-target or wrong-spell command, plus invalid range and duplicate-direction cases. Show that a genuine matching unused command is handled separately. Reassess the recorded comparisons on both stacks.

**R2-F5** · P1 · evidence_gap · blocks readiness — The attack publication still omits the decisive path and action observations
- Location: `docs/evidence/s17/FREEZE-2.md:277`; acceptance: R45, R47, Pro 2
- Basis: `required_evidence` — exit:1,exit:2,mission,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:266-274,evidence:source:tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:413-414; origin: new_evidence (The added attack table and press/release instrumentation improve the evidence but leave explicitly requested fields and the path-display question unresolved.)
- Consequence: A reader cannot determine whether the walker and flyer approached on equivalent paths or whether a missed cast consumed the action. The claimed cause of the earlier failures cannot be checked.
- Evidence: FREEZE-2.md:266-294 ends several stored paths inside a coordinate and reports movement expenditure instead of action availability. QualifyAttackRepeatScenario.cs:374-396,415-441 and PlayerPointer.cs:94-112 show the measurement boundaries.
- Trigger: A walker or flyer reaches the edge of range and the attack ends unused, or the two stacks debit different movement for the same approach.
- Expected: One attributable run per stack provides the requested distance, command, action, stored and forced path measurements, stale clears and total comparison coverage. The path display's response is observed.
- Actual: The 3D calculation is corrected. The published table still gives truncated command and path strings for one FA row per direction, omits standard-action consumption, stored paths at the click, forced paths and stale-path deltas, and provides no full per-direction totals for the four repeats and grounded controls on both stacks. The CotW movement difference is unexplained. ApproachRecord returns before examining the stored path when no command exists, including the pre-command press. The actual path display following the scripted pointer is asserted without the required observation.
- Why it blocks / does not: These are the specific observations required to distinguish player input, stale paths and height-related reach.
- Requested correction: Read the visualizer independently of command availability and capture the matching command at its start. Publish complete sanitized fields and per-direction totals for both stacks. Separate established causes from unexplained differences.
- Requested evidence: For the retained FA and CotW records or permitted targeted replacements, show full click and start path endpoints, forced path, stale-clear count, action before and after, approach and result. Demonstrate whether the displayed path follows the scripted pointer.

**R2-F6** · P2 · required_gap · blocks readiness — The five-foot-step control accepts two empty attacks
- Location: `tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:333`; acceptance: R45, R47, Pro 2
- Basis: `requirement` — exit:1,exit:2,amendment:1,evidence:source:tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:354-356,evidence:source:docs/evidence/s17/FREEZE-2.md:449-454; origin: new_evidence (The added five-foot-step path and targeted record establish a remaining false-positive predicate and an incomplete R31 disposition.)
- Consequence: A step followed by no usable attack can pass. The moving and spent cases can be attributed to Flight despite the missing controlled comparison.
- Evidence: PlaytestAttackCellsScenario.cs:275-333,360-401,473-510 and PlaytestAttackScenario.cs:56-61. FREEZE-2.md:89,319-322,388-397,449-456 records the blockers and remaining step attempt.
- Trigger: Both actors take a recorded step and their enemy clicks produce zero casts, while the flyer moves less than 0.3 m.
- Expected: A valid step comparison witnesses the disabled walker and airborne flyer, the game's step, the intended in-range attack and one successful matching cast without an approach. Moving and spent failures remain open until the controls support attribution.
- Actual: The indoor pointer cases now pass and the moving and spent blockers are documented. The new step predicate accepts equal raw cast counts, including zero against zero or failed and unrelated casts. It ignores the recorded Flight state, intended spell, range and walker approach distance. CotW's step remains unshown with an attempt left. The disabled moving and spent controls have no published matched outcomes, yet the frozen failure table still calls both product faults.
- Why it blocks / does not: The required R31 control is still capable of passing without a legal cast.
- Requested correction: Require meaningful step outcomes and actual control state. Publish the recorded matched walker results or their blockers, and qualify the product attribution. Isolate any remaining permitted step attempt from exhausted attack cases.
- Requested evidence: Show rejected zero/zero, wrong-spell and active-walker step examples. Supply the FA and CotW step readings or allowed blocked disposition, with action, movement, range and cast outcomes. Do not repeat exhausted moving, spent or weapon attempts.

**R3-F5** · P2 · required_gap · blocks readiness — The repaired pilot-on sill still lacks the amended source prerequisite
- Location: `tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:274`; acceptance: R44, Pro 3
- Basis: `requirement` — amendment:1,exit:1; origin: scope_change (OWNER AMENDMENT 1 explicitly added verification of the actual source before the order. This is distinct from the repaired inability to attain the pilot-on height.); continues R2-F2
- Consequence: The cell can certify the intended source-specific setup without establishing that the actual flight was bound to the required source.
- Evidence: PlaytestPassageTurnScenario.cs:154-155,247-280, WorldProof.cs:181-203, ElevationScenario.cs:225-228 and PlaytestIndoorScenario.cs:223-225,269-284. The published result at FREEZE-2.md:262-265 supplies height and outcome but no source observation.
- Trigger: The setup grants or selects a different source from the one assumed by the passage cell, or the source changes before the order.
- Expected: The current source, local limit, height, pilot, acting turn and available movement are established for the actual order.
- Actual: The repaired climb reaches the limit legally. The pilot-on sill readiness predicate still has no check of the flyer's bound source. WorldStart attempts to grant Wings and the scenario labels the actor a Wings flyer, but this scenario is dispatched without WithSourceWatch. The order uses the attained height as cap after an earlier limit message, with no fresh source witness at dispatch.
- Why it blocks / does not: The owner explicitly requires a missing prerequisite to be unshown.
- Requested correction: Make the source binding an observed prerequisite and retain the independent limit observation through dispatch. Recheck order-sensitive prerequisites after the preview wait and classify any missing one as unshown.
- Requested evidence: Provide the source identity and active binding alongside the offered limit, actual height, pilot and turn/movement readings for each stack, or record the applicable bounded limitation.

**R2-F3** · P2 · evidence_gap · blocks readiness — The R44 property substitutes a constant-height route and the cost comparison remains incomplete
- Location: `tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:243`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:205-208,evidence:source:docs/evidence/s17/FREEZE-2.md:219-224; origin: new_evidence (The added property and cost paragraph are the submitted corrections. Neither covers the complete acceptance measurement, and the later arch recheck observations show why the trajectory distinction matters.)
- Consequence: The passing property can miss a refusal on an accepted staged trajectory, and the performance and exploration-hold conclusions cannot be independently checked.
- Evidence: HeadroomSamplingTests.cs:205-253 uses course = x => low. CoursePlanner.cs:142-178 and FlightAim.cs:1785-1819 select several different stage profiles. FloorProbe.cs:323-327 truncates LastCaps. FREEZE-2.md:219-224 supplies only the post-fix routed cost and acknowledges the absent original refusal location.
- Trigger: A straight sweep refuses an order and the planner accepts a varying-height course beside the sill.
- Expected: The property uses courses the production planner actually accepts and the corresponding remaining-route forecast. The report distinguishes measured cap and sweep counts, comparable quote costs and exploration hold activity.
- Actual: The new planned-course property substitutes a constant altitude at the lowest sampled cap for the real CoursePlanner and trajectory. It cannot exercise a glide into a low passage or a climb back. The evidence supplies post-fix routed timing, an explicitly unrouted exploration timing, and before/after cap counts without the corresponding run identities or comparable before timing. It does not give the exploration native descent and landing deltas. The stated 332 pre-fix cap samples also need a measurement source because the retained LastCaps diagnostic is capped at 240 entries.
- Why it blocks / does not: R44 explicitly requires a property over accepted routes and a before-and-after routed cost comparison.
- Requested correction: Exercise actual planned stages and trajectory rechecks, including a near-end sill and ordinary uneven floor. Recover or measure comparable routed quote costs and identify the provenance of sample counts. Publish exploration counter deltas and preserve the historical refusal limitation without inventing a location.
- Requested evidence: A passing property that produces and checks real accepted courses, plus a sanitized commit/run-bound table of route, samples, fine samples, quote counts and timings before and after, with exploration recheck, descent and landing deltas.

**R2-F8** · P2 · required_gap · blocks readiness — Arch and lockout checks still credit unwitnessed player input
- Location: `tools/RuntimeHarness/PlaytestIndoorScenario.cs:668`; acceptance: R47, R48
- Basis: `requirement` — exit:2,exit:4,mission,evidence:source:tools/RuntimeHarness/PlaytestIndoorScenario.cs:598-599,evidence:source:docs/evidence/s17/FREEZE-2.md:422-424; origin: new_evidence (The modified selection predicates and new arch passes allow the outstanding fallback and timing paths to be evaluated directly.)
- Consequence: Direct controls and stale selection state can be credited as player-pointer qualifications, concealing the failure the lab is meant to isolate.
- Evidence: PlaytestIndoorScenario.cs:567-623,644-671 and PlaytestOrdersScenario.cs:255-297. FREEZE-2.md:328,422-424 does not distinguish the actual dispatch branches for those results.
- Trigger: The arch target is off screen, a second confirmation is needed, or the lockout selection requires the direct fallback.
- Expected: The player qualification requires a witnessed pointer press and release, intended recipient or point, and the correct selected actor and turn at the event. Direct fallbacks are separate controls.
- Actual: The gather branch and its two failed exit attempts are now distinguished. The arch still retries direct selection before trying the pointer, records the selected flyer and turn before camera and hover waits, and can pass after a direct ground-handler fallback or direct confirmation. The lockout records its selection branch and flyerAloneSelected but its verdict ignores both. The publication does not identify which selection and click paths produced the credited arch runs or the blocked lockout outcome.
- Why it blocks / does not: R47 and rule 8 require an actual attempted player path and an accurate disposition of missing prerequisites.
- Requested correction: Bind the player verdict to the actual dispatch and event-time selection. Keep direct selection and handler fallbacks separately labelled and excluded from that verdict. Reclassify retained arch and lockout readings using their recorded branches.
- Requested evidence: Show the retained selection branch, hover hit, press/release, actor, turn and resulting command for the credited arch runs and the exhausted lockout attempt. Preserve the corrected gather blocker.

**R2-F9** · P2 · required_gap · blocks readiness — The launch disparity and Ctrl-climb hypothesis still lack final R48 dispositions
- Location: `docs/evidence/s17/FREEZE-2.md:326`; acceptance: R48
- Basis: `requirement` — exit:2,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:206-210,evidence:source:src/KingmakerFlight/Native/FlightAim.cs:512-516; origin: new_evidence (The new observations establish the failure stages but explicitly leave the proposed causal explanation unconfirmed.)
- Consequence: The checkpoint can close a recurrent real-time input failure and a stack-specific startup problem without the required demonstrated correction or bounded blocker.
- Evidence: FREEZE-2.md:206-215,326-330,399 reports the stage, failed and passing Ctrl traces, zero matching AI commands and subsequent FA launch failures. FlightAim.cs:512-517 changes only the AI-command branch.
- Trigger: FA again exits before the harness or a Ctrl gesture is suppressed by recovery while the real-time flyer is idle.
- Expected: Each R48 issue has a demonstrated correction or a supported bounded disposition. Hypotheses remain identified as such.
- Actual: The launch investigation identifies a Steamworks DLL load failure before the loader, but explicitly leaves the FA-only disparity unexplained. The Ctrl comparison exposes 31 frames behind the neutral and intent gates. The claimed party-AI cause remains a hypothesis because zero AI commands met the preview in the affected targeted block. Passing runs without that event cannot demonstrate the correction. Neither unresolved cause has a clear completed two-attempt disposition.
- Why it blocks / does not: The exit condition allows two controlled unsuccessful attempts with their observed blocker. A successful retry or an unexercised mitigation alone does not meet it.
- Requested correction: Use the retained records to document the distinct controlled attempts, changes and observations for the stack disparity and lost Ctrl climb. Reconcile the developer's causal claim with the zero-trigger observation. Record unresolved items as blocked where the attempt limit has been reached.
- Requested evidence: Commit- and run-bound launch-stage comparisons and Ctrl recovery observations that either demonstrate the trigger and correction or account for the two controlled attempts and the remaining obstacle.

**R2-F10** · P2 · defect · blocks readiness — Lifecycle verdicts still do not require the event being tested
- Location: `tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:362`; acceptance: R48, R50
- Basis: `requirement` — exit:2,exit:3,mission,evidence:source:tools/RuntimeHarness/QualifyLifecycleScenario.cs:295-296,evidence:source:tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:359-360; origin: new_evidence (The revised predicates correctly distinguish death and descent, but their newly recorded event state is still not required by the verdict.)
- Consequence: The harness can pass a knock-out from the wrong combat state or a second ordinary walk after a landing that was never interrupted by Stop.
- Evidence: QualifyLifecycleScenario.cs:114-122,266-298 and PlaytestPassageTurnScenario.cs:323-365. FREEZE-2.md:394-397 confirms a real case where combat at the hit and after the wait differed.
- Trigger: The first move disappears before Stop, a landing completes during the wait, or the second or third hit causes unconsciousness after the course stage changes.
- Expected: The damaging blow is witnessed in combat during the intended course stage. Stop interrupts a currently held landing on an identified first command, followed by independently observed progress on a second command.
- Actual: The knock-out predicate records inCombatAtHit but checks combat only after the hit sequence. RealHit can deal three hits across separate frames while stepAtFire is sampled once. The decisive blow need not occur in the required stage. The held-landing check observes a cumulative landing counter, waits another 0.1 seconds, and calls Stop without checking that the landing is still held. A missing firstMove is explicitly treated as finished, allowing any later non-null move to count as distinct.
- Why it blocks / does not: These predicates determine whether R48 and R41 can be reported as exercised.
- Requested correction: Bind combat and course state to the decisive hit. Require a live landing hold and identifiable first command immediately before Stop, its termination short of the target, and a distinct second command. Preserve the already exhausted knock-out and fallen-hit dispositions.
- Requested evidence: Show the retained event-time state where available. Add negative cases for a missing first move, a completed landing before Stop and a later hit outside the intended stage. Qualify any earlier pass lacking those witnesses.

**R2-F11** · P2 · evidence_gap · blocks readiness — The new reversal table leaves one gate failure unexplained and contradicts the status summary
- Location: `docs/evidence/s17/FREEZE-2.md:168`; acceptance: R49, Stage 4 items 2-3, Pro 4
- Basis: `required_evidence` — exit:4,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:158-161; origin: new_evidence (The new run-level table makes the residual discrepancy independently measurable. The corrected missing-cell inventory resolves the other part of the prior finding.)
- Consequence: The published three-pass totals still cannot be reproduced from the run-level verdicts. The sign error reverses the meaning of a movement-accounting discrepancy.
- Evidence: Independent count of FREEZE-2.md:490 onward and lines 168-191 gives 157 scenario passes, 65 failures, 24 unshown and 19 additional reversal failures. Lines 25-27 require 137 gate passes and 109 failures. Lines 178 and 182 omit handoff values. Lines 53 and 199-202 contradict the row-level arithmetic.
- Trigger: A reviewer derives gate totals and movement discrepancies from the published per-run tables.
- Expected: The retained historical gate outcomes reproduce each pass total. Every affected run identifies the first failing rule, its values and skipped checks, with the correct count and direction of each discrepancy.
- Actual: The missing downstream readings are now enumerated correctly. The new reversal table contains 7, 6 and 6 gate failures. Subtracting these from the scenario passes gives 46, 46 and 46 gate passes, while the summary claims 45, 46 and 46. Two moving-climb failures are explicitly unreconciled and show no values. The table identifies 16 Q4 overruns while the status says 15. All six published walk-plus-two-minus-price values are positive, contradicting the statement that the quote was higher.
- Why it blocks / does not: R49 and OWNER AMENDMENT 1 explicitly require an auditable reconciliation of scenario and gate outcomes by run.
- Requested correction: Reconcile the remaining first-pass verdict against the original receipts, supply both moving-climb failure measurements and skipped-rule identities, and correct the Q4 count and price-gap direction consistently. Keep historical gate verdicts separate from later validator replays.
- Requested evidence: A deterministic per-ID reconciliation that yields exactly the published three gate totals, including all 24 reversal rows, or corrected totals justified by the retained receipts.

**R3-F6** · P1 · evidence_gap · blocks readiness — The return-charge diagnosis lacks the required settlement and handoff evidence
- Location: `docs/evidence/s17/FREEZE-2.md:431`; acceptance: Pro 4, R46
- Basis: `required_evidence` — amendment:1,exit:4,evidence:source:docs/evidence/s17/FREEZE-2.md:431-436; origin: new_evidence (The targeted return measurements and newly exposed skipped untaken checks create a concrete accounting discrepancy under the owner's amended trace requirement.); continues R2-F11
- Consequence: Movement from the old order can be conflated with the new return. A debit during a held or expired approval could be hidden behind a plausible but incomplete explanation.
- Evidence: FREEZE-2.md:193-202,431-436, RedirectScenario.cs:224-272 and FlightAim.cs:3196-3209. The product exposes settlement components that are absent from the published reconciliation.
- Trigger: A moving Wings outbound is redirected into a climbing return, or a delayed confirmation expires untaken.
- Expected: The movement ledger accounts for the whole discrepancy and separates pre-handoff movement, held time, the return's confirmed walk, extra charge, separately paid walk and resumption.
- Actual: The new diagnosis attributes the return gap to the outbound stopping overrun and slanted climb, but omits the return's settlement components, separately paid walk and before/after balances. For FA the stated 0.122 m out and back plus 3.42 minus 3.24 m explains about 0.424 m of the reported 0.53 m. The first-movement sampler starts after DelayedAnswer returns and samples at 0.12-second intervals. The six newly exposed untaken drift and debit failures remain undiagnosed.
- Why it blocks / does not: The amended task expressly requires the return's own settlement and the first movement after handoff, with late and untaken resumption preserved.
- Requested correction: Reconcile the retained ledger components and identify the first moving command at handoff. Explain or retain as unresolved any residual. Examine the untaken drift and debit separately from Q4 under the original no-charge-while-held rule.
- Requested evidence: For both stacks, give the approval balance, handoff frame and command, first displacement and debit, return settlement, final balance and numerical residual. Include the late and untaken command-resumption and debit observations.

**R3-F2** · P1 · defect · blocks readiness — Q4's level-order allowance also relaxes the climbing-return gate
- Location: `scripts/runtime/FlightLab.Common.ps1:4276`; acceptance: Q4
- Basis: `requirement` — amendment:2,amendment:1; origin: scope_change (OWNER AMENDMENT 2 authorizes Q4(b) for level-order arrival overrun. It does not extend that exception to the independently investigated climbing return.)
- Consequence: The lab can accept an overcharge on a climbing redirect that the owner did not authorize it to tolerate.
- Evidence: FlightLab.Common.ps1:4256,4273-4276,4299-4300 and Test-RuntimeLab.ps1:3535. The frozen validator required paid <= price + 0.001 for inTime. The amended decision concerns a level order, and OWNER AMENDMENT 1 separately identifies the climbing return.
- Trigger: An otherwise valid inTime return charges a centimetre above its approved climbing price.
- Expected: The existing ProgressCharge stopping allowance applies to the authorized level-order term. The climbing return retains its prior paid-not-above-price requirement.
- Actual: The validator widens the paid-above-price term for the native inTime return as well as the level reversal. That return explicitly targets 1.5 m from 0.5 m and includes the 2 m climb charge. Its negative self-test was changed from a small overcharge to 0.12 m, allowing the earlier overcharge case through.
- Why it blocks / does not: This changes an existing movement-accounting acceptance boundary beyond the owner's decision.
- Requested correction: Restrict the widened term and player-facing scope to level arrival. Restore the prior climbing charge boundary and its negative test. Preserve the distinct walk-plus-climb diagnostic.
- Requested evidence: Show a small overcharge rejected for an otherwise valid inTime climbing sample, accepted for a qualifying level reversal within the product allowance, and rejected above that allowance.

**R3-F3** · P2 · defect · blocks readiness — The disabled-walker Q4 control requires a flight source it cannot produce
- Location: `scripts/runtime/FlightLab.Common.ps1:6036`; acceptance: Q4, Rule 7
- Basis: `requirement` — amendment:2,mission; origin: scope_change (OWNER AMENDMENT 2 requires the disabled-walker observation. The new scenario and its verifier implement incompatible prerequisites.)
- Consequence: The control cannot pass the outer gate and its inner predicate could misattribute ordinary path length to a stopping frame.
- Evidence: ElevationScenario.cs:608-612, SourceWatch.cs:183-186, FlightLab.Common.ps1:6035-6040,7225-7231 and WalkerStopScenario.cs:80-106. FREEZE-2.md:376-378,446-448 records the two unsuccessful attempts.
- Trigger: The walker obtains a valid turn and completes all three movement samples with Flight disabled.
- Expected: A grounded Flight-disabled control has compatible required checks, a player-equivalent input and a measurement that isolates the stopping-frame debit.
- Actual: The walker scenario now deliberately omits WithSourceWatch, yet its gate still requires a flight source check. A successful walker run cannot satisfy that requirement. The cell also dispatches a ground handler directly and interprets any excess of movement debit over straight horizontal displacement as a stopping-frame charge, without requiring arrival or excluding path curvature and elevation.
- Why it blocks / does not: The implementation cannot validate the owner's required control even when its combat setup succeeds.
- Requested correction: Align the walker gate with the grounded control. Require the appropriate input, arrival and movement observations, and distinguish route distance from the final stopping-frame debit. Keep the native control blocked after its two attempts and keep the unproven walker equivalence out of player documentation.
- Requested evidence: Offline verifier fixtures should accept a valid grounded walker record and reject missing input, non-arrival and excess distance caused only by a bent route. Preserve both native blockers without a third attempt.

**R3-F4** · P1 · defect · blocks readiness — R29 can still leave an unrecoverable empty evidence folder
- Location: `scripts/runtime/Invoke-NativeScenario.ps1:69`; acceptance: R29
- Basis: `requirement` — amendment:3; origin: scope_change (OWNER AMENDMENT 3 supersedes the earlier R29(a) decision and requires the checked never-staged receipt when the launcher stops before staging.)
- Consequence: An ordinary handled pre-staging error can strand the guarded lab with neither an acceptable receipt nor an interrupted transaction that recovery can resolve.
- Evidence: Invoke-NativeScenario.ps1:47,66-75,226-248, Test-NativePreflight.ps1:55-63 and FlightLab.Common.ps1:353-359,1292-1297. The R29 self-test at Test-RuntimeLab.ps1:683-688 checks source strings and does not exercise this failure.
- Trigger: Evidence creation succeeds and profile or backup preparation fails before the journal assignment.
- Expected: Once the launcher owns a run evidence folder, a handled pre-staging failure produces a checked never-staged receipt or leaves a durable recoverable transaction. Ambiguous or contradictory state remains fail-closed.
- Actual: The launcher creates the evidence directory before creating the profile, Saved Games directory and backup or assigning the journal. If any of those later preparation steps throws, the new receipt cleanup is skipped because journal is null. The next preflight rejects the orphan evidence directory, and recovery has no journal from which to issue the receipt.
- Why it blocks / does not: The stricter preflight and launcher cleanup do not yet form a recoverable transaction across the full pre-staging interval.
- Requested correction: Cover the interval between successful evidence-directory creation and journal initialization. Preserve run ownership, existing-directory protections, unstaged-copy and no-launch checks, baseline comparison and strict preflight.
- Requested evidence: Use disposable offline lab fixtures to fail profile and backup creation after evidence creation. Verify a checked receipt or recoverable journal, subsequent preflight behavior, and refusal to certify contradictory launch or staging evidence.

**R2-F12** · P2 · evidence_gap · blocks readiness — The handoff inventory still leaves required content and R50 omissions unverifiable
- Location: `docs/evidence/s17/FREEZE-2.md:472`; acceptance: R50, Stage 4 item 1, What Howie should find 1-5
- Basis: `required_evidence` — exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:458-467,evidence:source:docs/evidence/s17/FREEZE-2.md:483-485; origin: new_evidence (The submitted hashes and R50 summary resolve the artifact-identification portion of the finding. They expose missing dispositions and do not verify the requested contents.)
- Consequence: The reviewer cannot verify the required owner handoff or determine whether all R50 omissions have been deliberately and accurately disposed of.
- Evidence: FREEZE-2.md:458-485 supplies the inventory and partial R50 entries. The controller evidence folder contains the offline gate receipt and log only. The lifecycle matrix is a reading that still lists coverage gaps.
- Trigger: The controller evaluates the handoff against the five required sections and the outstanding R50 work.
- Expected: Reviewable private evidence confirms the owner decisions, item status, four-line R44–R46 summaries, constrained practice sheet, result commits, package identity and every R50 disposition.
- Actual: The new inventory provides file sizes, digests, section descriptions and a frozen package hash. The private content remains unavailable for verification. R32 says the several-point cell was not built without explaining why. R43 says no party-AI course cell exists without a reason or a disposition of the required offline matrix coverage. The shorter sheet's count alone does not establish that it contains only attempted, undrivable checks with actions and expected outcomes.
- Why it blocks / does not: The handoff and each R50 completion or reason are explicit checkpoint exit conditions.
- Requested correction: Complete the missing R32 and R43 reasons or work. Provide a private sanitized extract or an equivalent content-verification receipt covering the required sections and practice-sheet entries. Keep machine paths, game material and private artifacts outside the public repository.
- Requested evidence: Content-bound evidence of the five handoff requirements and each R50 completion or reason, including the offline lifecycle rule tests and party-AI course cell disposition, with the matching frozen package hash.

#### Prior finding assessments

- **R2-F1** — `fix_verified` — FloorProbe restores independent native placement prediction in route evaluation and the shifted write while retaining low-support sampling. The contract explains the distinction. The targeted placement records on both stacks show refusal beneath the thin surface at 1 m and successful travel at 0.5 m.
- **R2-F2** — `fix_verified` — The illegal in-combat pilot switch was removed. The flyer climbs out of combat until the product reports the indoor limit, then the harness checks the actual pilot, attained height, acting turn and movement. Both stacks report the 1.18 m order arriving without a recheck refusal. The additional source-verification requirement in OWNER AMENDMENT 1 is addressed separately in R3-F5.
- **R2-F3** — `fix_rejected` — The new cap counts and post-fix routed timing are useful. The test still models a constant low course, and comparable before timing, traceable count provenance and the exploration hold measurements remain missing.
- **R2-F4** — `fix_rejected` — The active-reference, missing-row and all-negative checks are improvements, and the intended successful cast is now counted separately. Missing or unrelated walker commands can still be treated as valid negative controls, and the comparison drops the approach and range verdict.
- **R2-F5** — `fix_rejected` — The duplicate height calculation is fixed and player documentation is more cautious. The published rows omit required path and action measurements, truncate other fields and do not establish that the displayed path followed the scripted pointer.
- **R2-F6** — `fix_rejected` — The indoor pointer attempts and documented moving and spent blockers receive credit. The new step check accepts equal empty or unrelated casts, CotW remains unshown, and matched walker outcomes do not support the remaining product attribution.
- **R2-F7** — `fix_rejected` — The new pending sample exposed a real lost confirmation and prompted the longer retry window. The latest measurement lacks a live moving owner. Its unconditional second click, timing boundaries and predicate-only offline coverage leave the required approval behavior unverified.
- **R2-F8** — `fix_rejected` — The gather diagnosis now correctly separates scripted transition commands from the player's exit click. The arch and lockout verdicts still accept fallback paths or selection observations taken before dispatch, without publishing the actual branch for the credited readings.
- **R2-F9** — `fix_rejected` — The recovered DLL-load stage and failed-versus-passing Ctrl gate traces are substantive. The stack disparity remains unexplained and the proposed AI trigger occurred zero times in the targeted observation. The claimed fix requires either supporting observations or the permitted bounded disposition.
- **R2-F10** — `fix_rejected` — Alive-unconscious and positive-damage checks, pilot verification and separate landing counts improve the harness. Combat and stage at the decisive hit and a live first landing command at Stop remain unenforced. The exhausted native blockers should remain recorded.
- **R2-F11** — `fix_rejected` — The 26 missing readings across five runs and 15 distinct downstream checks are now accounted for. The run-level reversal reconciliation still yields one extra gate pass, omits two handoff measurements and contradicts the published overrun count and gap direction.
- **R2-F12** — `fix_rejected` — The artifact digests, package identification and several R50 reasons are now present. R32 and R43 remain incompletely disposed of, and the inventory descriptions do not independently verify the handoff and practice-sheet contents.

#### Evidence assessment

- **Inspected:** Mission flight-s17-c2, OWNER AMENDMENTS 1–3, controller inputs, developer report, transcript guide, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; The 78-file feature change and subsequent repair commits, including Core planning and approval rules, native adapters, runtime harness, validation scripts, tests, documentation and sanitized evidence.; The published f5477ae frozen candidate hashes, preflight and gate record, all three pass tables, and targeted blocks s17-r2a at 2dc7c88e, s17-r2b at 97396fc5 and s17-r2c at 80a3eb79.
- **Executed verification:** Confirmed the detached snapshot HEAD is 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c and inspected its commit history and feature diff.; Verified the controller's candidate-bound scripts/Test.ps1 receipt, exit code 0 and unchanged worktree. The recorded log matches SHA-256 f05e1af3a69005676f68e13577708705a1f96dd82e28a2bbb6aab94a2fc79881 and reports 835 behavior tests, 7 build-input checks and 111 runtime-lab checks passing.; Independently counted 260 distinct launch IDs in the frozen table. The three passes contain respectively 53/21/8/7, 52/22/8/4 and 52/22/8/3 scenario passes, failures, unshown results and launch failures.; Independently counted 19 failed gate verdicts and 16 Q4 overrun entries in the 24-row reversal reconciliation. The published aggregate requires 20 additional gate failures.
- **Source inspection only:** The redraw exception, invalid attack-reference example, lifecycle false-positive paths, validator acceptance boundaries and pre-journal failure path are established by control-flow inspection. I did not execute those reproductions.; Inspected placement prediction, support sampling, course forecasting, route callbacks, movement handoff, settlement accounting, controller gating, player pointer dispatch, combat setup, teardown and recovery callers.
- **Required gaps:** Adapter-level R46 approval coverage and a valid pending-search disposition.; Complete R44 trajectory, source and cost evidence.; Attributable R45 attack comparisons, path-display evidence and valid remaining R31 controls.; Event-bound R47 and R48 observations and supported blocked dispositions.; Reconciled historical verdicts, movement accounting and verification of the amended R29 and Q4 behavior.; Reviewable handoff content and complete R50 dispositions.
- **Limitations:** The review sandbox permits read-only inspection. I did not build, launch the game, run lab workflows, access the network or modify files.; The foreground developer transcript is withheld. The controller receipt establishes the offline gate at H. The native observations available for review are the sanitized published records on earlier commits.; Raw native run folders, clips, private handoff files and the private package were unavailable. Their contents and individual restoration receipts could not be independently inspected.; The original sill refusal location is absent from the retained public record. The corrected moving-climb validator's reported replay is not accompanied by the underlying four run records.

#### Summary

- **Delivered behavior:** The candidate restores placement prediction, makes the pilot-on sill height reachable, improves attack targeting and counting, adds pending-click diagnostics, and appears to address the observed arch descent lag. The published frozen results support items 1, 2 and 10 within their measured scope. Items 3–9 remain open. The corrected inventory distinguishes 246 completed runs from 14 failed launches and identifies 26 absent downstream readings. The mixed-party shortfall of 0.04–3.29 m and failure to acquire a moving controller route remain separate player-facing defects.
- **Scope reviewed:** Intermediate freeze-2, Stages 1–3 and Stage 4 items 1–3 under all three owner amendments. Reviewed Core headroom, course and trajectory planning, native support and placement guards, mouse and pad approval, callback and timeout handling, Stop and handoff settlement, pilot and source state, attack and path-visualizer callers, teleport and gather dispatch, arch selection, lockout, real-time recovery, lifecycle damage and landing holds, validator and launcher failure paths, restoration and preflight, offline tests, three-pass evidence and handoff inventory.
- **Pending later-phase work:** S17-2 save qualification and the guarded save-trial expansion.; S17-3 disable and recovery qualification, including the remaining lockout and teleport-pin coverage.; S17-4 controller qualification, including independent cursor error, doorway crossing and final destination error.
- **Unresolved questions:** Which retained first-pass gate verdict accounts for the outstanding difference of one?; What accounts for the remaining native return measurement residual and the six untaken held-debit observations?; Why did the Steamworks load failures affect Flight alone, and what actually initiated the failing Ctrl recovery?; Why did the high CotW attack control consume 12 m and why did the direction-zero commands finish unused?
- **Remaining owner review:** Visual acceptance of markers, glide and hover presentation, and combat-log legibility.; Player experience of the controls and the bounded hand checks that remain genuinely undrivable after lab attempts.; Availability of the requested fixture party and areas for unsupported coverage. R29(b) and Q4(b) are already decided.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b1ed-9208-7c13-9d7d-e35821f59a1f`, duration 982.0s, response sha256 `110322b43698fc347a66e738a023a6d05dc3003146bb15b6b90334438c58c207`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r03-dde743`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "756d5a0cbc5c44176ead7b4418ae7b80fc776d3c",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The placement repair and lawful pilot-on climb are supported, and the candidate's offline gate passed. A pad confirmation can still fail during redraw. The attack and lifecycle checks can certify invalid observations, the reversal records do not reconcile, and the R29 and Q4 implementations have remaining defects.\n\nContinuation for Claude\nPreserve the three frozen passes and their failures. Correct the confirmation path and exercise both adapters through an actual approval decision. Tighten the attack, passage, pointer and lifecycle predicates, then reassess retained results against those predicates. Reconcile the historical verdicts and movement accounts offline, including the previously skipped checks. Restrict Q4 to the owner's level-order decision, correct the disabled-walker verifier, and close the pre-journal gap in R29. Supply the missing R44 measurements, bounded R48 dispositions and reviewable private handoff evidence identified below.\n\nKeep newer results attached to their own commits. Respect every exhausted two-attempt limit. Use retained observations and offline verification wherever another native attempt is excluded. Any remaining permitted native work stays targeted, guarded and isolated. Keep items 3\u20139 open, preserve the separate moving-pad and formation defects, and leave S17-2, S17-3 and S17-4 pending for the final checkpoint. Keep the PR in draft.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached snapshot HEAD is 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c and inspected its commit history and feature diff.",
      "Verified the controller's candidate-bound scripts/Test.ps1 receipt, exit code 0 and unchanged worktree. The recorded log matches SHA-256 f05e1af3a69005676f68e13577708705a1f96dd82e28a2bbb6aab94a2fc79881 and reports 835 behavior tests, 7 build-input checks and 111 runtime-lab checks passing.",
      "Independently counted 260 distinct launch IDs in the frozen table. The three passes contain respectively 53/21/8/7, 52/22/8/4 and 52/22/8/3 scenario passes, failures, unshown results and launch failures.",
      "Independently counted 19 failed gate verdicts and 16 Q4 overrun entries in the 24-row reversal reconciliation. The published aggregate requires 20 additional gate failures."
    ],
    "inspected": [
      "Mission flight-s17-c2, OWNER AMENDMENTS 1\u20133, controller inputs, developer report, transcript guide, prior findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "The 78-file feature change and subsequent repair commits, including Core planning and approval rules, native adapters, runtime harness, validation scripts, tests, documentation and sanitized evidence.",
      "The published f5477ae frozen candidate hashes, preflight and gate record, all three pass tables, and targeted blocks s17-r2a at 2dc7c88e, s17-r2b at 97396fc5 and s17-r2c at 80a3eb79."
    ],
    "limitations": [
      "The review sandbox permits read-only inspection. I did not build, launch the game, run lab workflows, access the network or modify files.",
      "The foreground developer transcript is withheld. The controller receipt establishes the offline gate at H. The native observations available for review are the sanitized published records on earlier commits.",
      "Raw native run folders, clips, private handoff files and the private package were unavailable. Their contents and individual restoration receipts could not be independently inspected.",
      "The original sill refusal location is absent from the retained public record. The corrected moving-climb validator's reported replay is not accompanied by the underlying four run records."
    ],
    "required_gaps": [
      "Adapter-level R46 approval coverage and a valid pending-search disposition.",
      "Complete R44 trajectory, source and cost evidence.",
      "Attributable R45 attack comparisons, path-display evidence and valid remaining R31 controls.",
      "Event-bound R47 and R48 observations and supported blocked dispositions.",
      "Reconciled historical verdicts, movement accounting and verification of the amended R29 and Q4 behavior.",
      "Reviewable handoff content and complete R50 dispositions."
    ],
    "source_inspection_only": [
      "The redraw exception, invalid attack-reference example, lifecycle false-positive paths, validator acceptance boundaries and pre-journal failure path are established by control-flow inspection. I did not execute those reproductions.",
      "Inspected placement prediction, support sampling, course forecasting, route callbacks, movement handoff, settlement accounting, controller gating, player pointer dispatch, combat setup, teardown and recovery callers."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The pad captures the held quote and route, then calls Quote and Draw before NoteHeld. Draw can render Other and clear HeldOffer.AllowedAt. NoteHeld subsequently reads AllowedAt.Value. A newly refused route therefore throws during the fresh confirmation, before the approval is installed. A newly allowed redraw instead overwrites the timestamp used by the diagnostic.",
      "basis": {
        "consequence": "A player can lose the very confirmation this repair is meant to preserve, with an exception instead of a visible refusal or approval decision.",
        "evidence": "FlightAim.cs:1060-1087 captures most of the offer, redraws at 1069 and calls NoteHeld at 1080. Lines 1156-1159 dereference the mutable timestamp. Lines 4154-4156 and HeldOffer.Rendered clear it for a refusal. PreviewRouteWhenStill also runs before the snapshot at line 1002.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair introduced the rendered-offer state and the post-redraw nullable timestamp read. The failure occurs on the callback ordering explicitly identified in OWNER AMENDMENT 1.",
        "reference": "file:src/KingmakerFlight/Native/FlightAim.cs",
        "related_to": [
          "R2-F7"
        ]
      },
      "blocking_rationale": "This is a reachable failure in the required player input path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A fresh press consumes one coherent snapshot of the last rendered offer before preview refresh. A changed or refused route receives the ordinary safe approval decision without an exception.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 1080
      },
      "priority": "P1",
      "requested_correction": "Capture the eligible cue, timestamp and complete approved terms before replacing route data or drawing. Use that snapshot throughout consumption and diagnostics. Preserve owner, cancellation, movement, route and risk checks.",
      "requested_evidence": "Drive a pad press on the second searching frame with a callback returning an explicit refusal just before the press. Verify no exception, no charge or roll, a visible disposition and an accurate held-counter result. Cover an allowed callback on either side of the press as well.",
      "title": "A pad confirmation can throw when its redraw invalidates the held offer",
      "trigger": "An allowed moving offer is followed by a searching cue. Within half a second, the same owner remains active and the route returns a refusal before the fresh A/Cross press is processed."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The new pending sample still performs a second click unconditionally and requires the old order to remain active with zero return commitments before that click. An unchanged offer correctly committed on the first press would fail this check. Its timer still starts three frames after the return input for ordinary reversals and can read an earlier allowed quote immediately after the native height edit. The latest FA sample had no live owner and heldDelta was zero. CotW had no qualifying searching cue. HeldOfferTests exercise eligibility and the pad button filter, without driving the mouse adapter, route callback, approval and actual outcome.",
      "basis": {
        "consequence": "The tests can reject a correct one-press commitment and cannot establish that a live moving confirmation survives callback ordering, timeout or cancellation.",
        "evidence": "RedirectScenario.cs:141-184,189-225,292-302, HeldOfferTests.cs and FREEZE-2.md:295-300,437-445. The earlier FA confirmation was lost and the later measurement explicitly reports no live-owner reading.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The added pending sample and targeted results expose the remaining mismatch between the acceptance rule and the measured behavior.",
        "reference": "exit:1,amendment:1,evidence:source:tools/RuntimeHarness/RedirectScenario.cs:156-158,evidence:source:docs/evidence/s17/FREEZE-2.md:437-448",
        "related_to": []
      },
      "blocking_rationale": "The required R46 behavior remains unverified through both adapters.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The test distinguishes immediate acceptance of equal or better terms, one fresh approval for worse terms and safe expiry. Timing begins at the final input and ends with the first matching rendered offer.",
      "id": "R2-F7",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 224
      },
      "priority": "P1",
      "requested_correction": "Branch the observation on the returned terms and actual first-click outcome. Witness the owner, rendered offer and pending state at the press. Correct the timing boundarie

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r03-review part=2/2 sha256=2f6d990b6b373572800d38fa411a919ff04c867d351cde614c1fa671cadb9a53 -->
_Part 2 of 2._

s. Add deterministic adapter-level tests covering callback order, the second pending frame, both sides of the time limit, changed risk or price, edits, Stop, timeout and a held button.",
      "requested_evidence": "Show one-commit and ask-again outcomes with order, roll and debit counts through both adapters. Publish any qualifying retained native trace and accurate timing. Keep genuinely exhausted live-owner and moving-pad cases explicitly unshown or blocked.",
      "title": "The pending-click test assumes a second confirmation and misses the required adapter behavior",
      "trigger": "The pending route returns unchanged terms that should commit on the original press, or the last input changes after the timer's preview was generated."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "AttackComparison now rejects incomplete and all-negative references, but Shown is derived from the presence of a casts field and absence of notShown. The recorded clicked flag, matching command, approach, range verdict and Attempts are never used. A walker direction with no command or a wrong spell can become a valid negative reference whenever another direction casts. The comparison then ignores every flyer failure in that direction. The pointer hit is tested before the hover interval, without validating the dispatch against the resulting command.",
      "basis": {
        "consequence": "The comparison can still hide a genuine failed approach behind an invalid walker control and certify a cast outside the cell's own legal-range verdict.",
        "evidence": "QualifyAttackRepeatScenario.cs:130-135,290-304,352-421 and AttackComparison.cs:56-95. The wrong-spell test covers a flyer in a positive direction. It does not exercise a wrong command on the walker reference. CastCounter now identifies successful intended casts, which fixes only part of the failure.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new comparison object and its caller expose the remaining invalid-negative-reference path after the zero-coverage repair.",
        "reference": "exit:1,exit:2,amendment:1,evidence:source:tools/RuntimeHarness/AttackComparison.cs:81",
        "related_to": []
      },
      "blocking_rationale": "The reference determines whether a player-facing attack failure is attributed to Flight or to the game.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every comparison has the intended target and spell command, a valid input, the required Flight state and an attributable approach and outcome. A genuine command ending unused is distinguished from an absent or unrelated command.",
      "id": "R2-F4",
      "location": {
        "file": "tools/RuntimeHarness/QualifyAttackRepeatScenario.cs",
        "line": 293
      },
      "priority": "P1",
      "requested_correction": "Carry command identity, validated dispatch, intended attempt and outcome, approach and range validity into the comparison. Reject invalid controls and missing direction or repeat coverage. Apply the legal-range condition consistently to all sets.",
      "requested_evidence": "Add negative tests with four valid walker casts and a fifth missing, wrong-target or wrong-spell command, plus invalid range and duplicate-direction cases. Show that a genuine matching unused command is handled separately. Reassess the recorded comparisons on both stacks.",
      "title": "A missing or unrelated walker command can still certify the attack comparison",
      "trigger": "The pre-hover hit test finds the enemy, but the click yields no matching Acid Splash command in one direction while other directions cast successfully."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The 3D calculation is corrected. The published table still gives truncated command and path strings for one FA row per direction, omits standard-action consumption, stored paths at the click, forced paths and stale-path deltas, and provides no full per-direction totals for the four repeats and grounded controls on both stacks. The CotW movement difference is unexplained. ApproachRecord returns before examining the stored path when no command exists, including the pre-command press. The actual path display following the scripted pointer is asserted without the required observation.",
      "basis": {
        "consequence": "A reader cannot determine whether the walker and flyer approached on equivalent paths or whether a missed cast consumed the action. The claimed cause of the earlier failures cannot be checked.",
        "evidence": "FREEZE-2.md:266-294 ends several stored paths inside a coordinate and reports movement expenditure instead of action availability. QualifyAttackRepeatScenario.cs:374-396,415-441 and PlayerPointer.cs:94-112 show the measurement boundaries.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The added attack table and press/release instrumentation improve the evidence but leave explicitly requested fields and the path-display question unresolved.",
        "reference": "exit:1,exit:2,mission,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:266-274,evidence:source:tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:413-414",
        "related_to": []
      },
      "blocking_rationale": "These are the specific observations required to distinguish player input, stale paths and height-related reach.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "One attributable run per stack provides the requested distance, command, action, stored and forced path measurements, stale clears and total comparison coverage. The path display's response is observed.",
      "id": "R2-F5",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 277
      },
      "priority": "P1",
      "requested_correction": "Read the visualizer independently of command availability and capture the matching command at its start. Publish complete sanitized fields and per-direction totals for both stacks. Separate established causes from unexplained differences.",
      "requested_evidence": "For the retained FA and CotW records or permitted targeted replacements, show full click and start path endpoints, forced path, stale-clear count, action before and after, approach and result. Demonstrate whether the displayed path follows the scripted pointer.",
      "title": "The attack publication still omits the decisive path and action observations",
      "trigger": "A walker or flyer reaches the edge of range and the attack ends unused, or the two stacks debit different movement for the same approach."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The indoor pointer cases now pass and the moving and spent blockers are documented. The new step predicate accepts equal raw cast counts, including zero against zero or failed and unrelated casts. It ignores the recorded Flight state, intended spell, range and walker approach distance. CotW's step remains unshown with an attempt left. The disabled moving and spent controls have no published matched outcomes, yet the frozen failure table still calls both product faults.",
      "basis": {
        "consequence": "A step followed by no usable attack can pass. The moving and spent cases can be attributed to Flight despite the missing controlled comparison.",
        "evidence": "PlaytestAttackCellsScenario.cs:275-333,360-401,473-510 and PlaytestAttackScenario.cs:56-61. FREEZE-2.md:89,319-322,388-397,449-456 records the blockers and remaining step attempt.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The added five-foot-step path and targeted record establish a remaining false-positive predicate and an incomplete R31 disposition.",
        "reference": "exit:1,exit:2,amendment:1,evidence:source:tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:354-356,evidence:source:docs/evidence/s17/FREEZE-2.md:449-454",
        "related_to": []
      },
      "blocking_rationale": "The required R31 control is still capable of passing without a legal cast.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "A valid step comparison witnesses the disabled walker and airborne flyer, the game's step, the intended in-range attack and one successful matching cast without an approach. Moving and spent failures remain open until the controls support attribution.",
      "id": "R2-F6",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestAttackCellsScenario.cs",
        "line": 333
      },
      "priority": "P2",
      "requested_correction": "Require meaningful step outcomes and actual control state. Publish the recorded matched walker results or their blockers, and qualify the product attribution. Isolate any remaining permitted step attempt from exhausted attack cases.",
      "requested_evidence": "Show rejected zero/zero, wrong-spell and active-walker step examples. Supply the FA and CotW step readings or allowed blocked disposition, with action, movement, range and cast outcomes. Do not repeat exhausted moving, spent or weapon attempts.",
      "title": "The five-foot-step control accepts two empty attacks",
      "trigger": "Both actors take a recorded step and their enemy clicks produce zero casts, while the flyer moves less than 0.3 m."
    },
    {
      "acceptance_ids": [
        "R44",
        "Pro 3"
      ],
      "actual": "The repaired climb reaches the limit legally. The pilot-on sill readiness predicate still has no check of the flyer's bound source. WorldStart attempts to grant Wings and the scenario labels the actor a Wings flyer, but this scenario is dispatched without WithSourceWatch. The order uses the attained height as cap after an earlier limit message, with no fresh source witness at dispatch.",
      "basis": {
        "consequence": "The cell can certify the intended source-specific setup without establishing that the actual flight was bound to the required source.",
        "evidence": "PlaytestPassageTurnScenario.cs:154-155,247-280, WorldProof.cs:181-203, ElevationScenario.cs:225-228 and PlaytestIndoorScenario.cs:223-225,269-284. The published result at FREEZE-2.md:262-265 supplies height and outcome but no source observation.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 1 explicitly added verification of the actual source before the order. This is distinct from the repaired inability to attain the pilot-on height.",
        "reference": "amendment:1,exit:1",
        "related_to": [
          "R2-F2"
        ]
      },
      "blocking_rationale": "The owner explicitly requires a missing prerequisite to be unshown.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The current source, local limit, height, pilot, acting turn and available movement are established for the actual order.",
      "id": "R3-F5",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestPassageTurnScenario.cs",
        "line": 274
      },
      "priority": "P2",
      "requested_correction": "Make the source binding an observed prerequisite and retain the independent limit observation through dispatch. Recheck order-sensitive prerequisites after the preview wait and classify any missing one as unshown.",
      "requested_evidence": "Provide the source identity and active binding alongside the offered limit, actual height, pilot and turn/movement readings for each stack, or record the applicable bounded limitation.",
      "title": "The repaired pilot-on sill still lacks the amended source prerequisite",
      "trigger": "The setup grants or selects a different source from the one assumed by the passage cell, or the source changes before the order."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The new planned-course property substitutes a constant altitude at the lowest sampled cap for the real CoursePlanner and trajectory. It cannot exercise a glide into a low passage or a climb back. The evidence supplies post-fix routed timing, an explicitly unrouted exploration timing, and before/after cap counts without the corresponding run identities or comparable before timing. It does not give the exploration native descent and landing deltas. The stated 332 pre-fix cap samples also need a measurement source because the retained LastCaps diagnostic is capped at 240 entries.",
      "basis": {
        "consequence": "The passing property can miss a refusal on an accepted staged trajectory, and the performance and exploration-hold conclusions cannot be independently checked.",
        "evidence": "HeadroomSamplingTests.cs:205-253 uses course = x => low. CoursePlanner.cs:142-178 and FlightAim.cs:1785-1819 select several different stage profiles. FloorProbe.cs:323-327 truncates LastCaps. FREEZE-2.md:219-224 supplies only the post-fix routed cost and acknowledges the absent original refusal location.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The added property and cost paragraph are the submitted corrections. Neither covers the complete acceptance measurement, and the later arch recheck observations show why the trajectory distinction matters.",
        "reference": "exit:1,mission,evidence:source:tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:205-208,evidence:source:docs/evidence/s17/FREEZE-2.md:219-224",
        "related_to": []
      },
      "blocking_rationale": "R44 explicitly requires a property over accepted routes and a before-and-after routed cost comparison.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The property uses courses the production planner actually accepts and the corresponding remaining-route forecast. The report distinguishes measured cap and sweep counts, comparable quote costs and exploration hold activity.",
      "id": "R2-F3",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs",
        "line": 243
      },
      "priority": "P2",
      "requested_correction": "Exercise actual planned stages and trajectory rechecks, including a near-end sill and ordinary uneven floor. Recover or measure comparable routed quote costs and identify the provenance of sample counts. Publish exploration counter deltas and preserve the historical refusal limitation without inventing a location.",
      "requested_evidence": "A passing property that produces and checks real accepted courses, plus a sanitized commit/run-bound table of route, samples, fine samples, quote counts and timings before and after, with exploration recheck, descent and landing deltas.",
      "title": "The R44 property substitutes a constant-height route and the cost comparison remains incomplete",
      "trigger": "A straight sweep refuses an order and the planner accepts a varying-height course beside the sill."
    },
    {
      "acceptance_ids": [
        "R47",
        "R48"
      ],
      "actual": "The gather branch and its two failed exit attempts are now distinguished. The arch still retries direct selection before trying the pointer, records the selected flyer and turn before camera and hover waits, and can pass after a direct ground-handler fallback or direct confirmation. The lockout records its selection branch and flyerAloneSelected but its verdict ignores both. The publication does not identify which selection and click paths produced the credited arch runs or the blocked lockout outcome.",
      "basis": {
        "consequence": "Direct controls and stale selection state can be credited as player-pointer qualifications, concealing the failure the lab is meant to isolate.",
        "evidence": "PlaytestIndoorScenario.cs:567-623,644-671 and PlaytestOrdersScenario.cs:255-297. FREEZE-2.md:328,422-424 does not distinguish the actual dispatch branches for those results.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The modified selection predicates and new arch passes allow the outstanding fallback and timing paths to be evaluated directly.",
        "reference": "exit:2,exit:4,mission,evidence:source:tools/RuntimeHarness/PlaytestIndoorScenario.cs:598-599,evidence:source:docs/evidence/s17/FREEZE-2.md:422-424",
        "related_to": []
      },
      "blocking_rationale": "R47 and rule 8 require an actual attempted player path and an accurate disposition of missing prerequisites.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The player qualification requires a witnessed pointer press and release, intended recipient or point, and the correct selected actor and turn at the event. Direct fallbacks are separate controls.",
      "id": "R2-F8",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestIndoorScenario.cs",
        "line": 668
      },
      "priority": "P2",
      "requested_correction": "Bind the player verdict to the actual dispatch and event-time selection. Keep direct selection and handler fallbacks separately labelled and excluded from that verdict. Reclassify retained arch and lockout readings using their recorded branches.",
      "requested_evidence": "Show the retained selection branch, hover hit, press/release, actor, turn and resulting command for the credited arch runs and the exhausted lockout attempt. Preserve the corrected gather blocker.",
      "title": "Arch and lockout checks still credit unwitnessed player input",
      "trigger": "The arch target is off screen, a second confirmation is needed, or the lockout selection requires the direct fallback."
    },
    {
      "acceptance_ids": [
        "R48"
      ],
      "actual": "The launch investigation identifies a Steamworks DLL load failure before the loader, but explicitly leaves the FA-only disparity unexplained. The Ctrl comparison exposes 31 frames behind the neutral and intent gates. The claimed party-AI cause remains a hypothesis because zero AI commands met the preview in the affected targeted block. Passing runs without that event cannot demonstrate the correction. Neither unresolved cause has a clear completed two-attempt disposition.",
      "basis": {
        "consequence": "The checkpoint can close a recurrent real-time input failure and a stack-specific startup problem without the required demonstrated correction or bounded blocker.",
        "evidence": "FREEZE-2.md:206-215,326-330,399 reports the stage, failed and passing Ctrl traces, zero matching AI commands and subsequent FA launch failures. FlightAim.cs:512-517 changes only the AI-command branch.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new observations establish the failure stages but explicitly leave the proposed causal explanation unconfirmed.",
        "reference": "exit:2,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:206-210,evidence:source:src/KingmakerFlight/Native/FlightAim.cs:512-516",
        "related_to": []
      },
      "blocking_rationale": "The exit condition allows two controlled unsuccessful attempts with their observed blocker. A successful retry or an unexercised mitigation alone does not meet it.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Each R48 issue has a demonstrated correction or a supported bounded disposition. Hypotheses remain identified as such.",
      "id": "R2-F9",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 326
      },
      "priority": "P2",
      "requested_correction": "Use the retained records to document the distinct controlled attempts, changes and observations for the stack disparity and lost Ctrl climb. Reconcile the developer's causal claim with the zero-trigger observation. Record unresolved items as blocked where the attempt limit has been reached.",
      "requested_evidence": "Commit- and run-bound launch-stage comparisons and Ctrl recovery observations that either demonstrate the trigger and correction or account for the two controlled attempts and the remaining obstacle.",
      "title": "The launch disparity and Ctrl-climb hypothesis still lack final R48 dispositions",
      "trigger": "FA again exits before the harness or a Ctrl gesture is suppressed by recovery while the real-time flyer is idle."
    },
    {
      "acceptance_ids": [
        "R48",
        "R50"
      ],
      "actual": "The knock-out predicate records inCombatAtHit but checks combat only after the hit sequence. RealHit can deal three hits across separate frames while stepAtFire is sampled once. The decisive blow need not occur in the required stage. The held-landing check observes a cumulative landing counter, waits another 0.1 seconds, and calls Stop without checking that the landing is still held. A missing firstMove is explicitly treated as finished, allowing any later non-null move to count as distinct.",
      "basis": {
        "consequence": "The harness can pass a knock-out from the wrong combat state or a second ordinary walk after a landing that was never interrupted by Stop.",
        "evidence": "QualifyLifecycleScenario.cs:114-122,266-298 and PlaytestPassageTurnScenario.cs:323-365. FREEZE-2.md:394-397 confirms a real case where combat at the hit and after the wait differed.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The revised predicates correctly distinguish death and descent, but their newly recorded event state is still not required by the verdict.",
        "reference": "exit:2,exit:3,mission,evidence:source:tools/RuntimeHarness/QualifyLifecycleScenario.cs:295-296,evidence:source:tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:359-360",
        "related_to": []
      },
      "blocking_rationale": "These predicates determine whether R48 and R41 can be reported as exercised.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The damaging blow is witnessed in combat during the intended course stage. Stop interrupts a currently held landing on an identified first command, followed by independently observed progress on a second command.",
      "id": "R2-F10",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestPassageTurnScenario.cs",
        "line": 362
      },
      "priority": "P2",
      "requested_correction": "Bind combat and course state to the decisive hit. Require a live landing hold and identifiable first command immediately before Stop, its termination short of the target, and a distinct second command. Preserve the already exhausted knock-out and fallen-hit dispositions.",
      "requested_evidence": "Show the retained event-time state where available. Add negative cases for a missing first move, a completed landing before Stop and a later hit outside the intended stage. Qualify any earlier pass lacking those witnesses.",
      "title": "Lifecycle verdicts still do not require the event being tested",
      "trigger": "The first move disappears before Stop, a landing completes during the wait, or the second or third hit causes unconsciousness after the course stage changes."
    },
    {
      "acceptance_ids": [
        "R49",
        "Stage 4 items 2-3",
        "Pro 4"
      ],
      "actual": "The missing downstream readings are now enumerated correctly. The new reversal table contains 7, 6 and 6 gate failures. Subtracting these from the scenario passes gives 46, 46 and 46 gate passes, while the summary claims 45, 46 and 46. Two moving-climb failures are explicitly unreconciled and show no values. The table identifies 16 Q4 overruns while the status says 15. All six published walk-plus-two-minus-price values are positive, contradicting the statement that the quote was higher.",
      "basis": {
        "consequence": "The published three-pass totals still cannot be reproduced from the run-level verdicts. The sign error reverses the meaning of a movement-accounting discrepancy.",
        "evidence": "Independent count of FREEZE-2.md:490 onward and lines 168-191 gives 157 scenario passes, 65 failures, 24 unshown and 19 additional reversal failures. Lines 25-27 require 137 gate passes and 109 failures. Lines 178 and 182 omit handoff values. Lines 53 and 199-202 contradict the row-level arithmetic.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new run-level table makes the residual discrepancy independently measurable. The corrected missing-cell inventory resolves the other part of the prior finding.",
        "reference": "exit:4,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:158-161",
        "related_to": []
      },
      "blocking_rationale": "R49 and OWNER AMENDMENT 1 explicitly require an auditable reconciliation of scenario and gate outcomes by run.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The retained historical gate outcomes reproduce each pass total. Every affected run identifies the first failing rule, its values and skipped checks, with the correct count and direction of each discrepancy.",
      "id": "R2-F11",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 168
      },
      "priority": "P2",
      "requested_correction": "Reconcile the remaining first-pass verdict against the original receipts, supply both moving-climb failure measurements and skipped-rule identities, and correct the Q4 count and price-gap direction consistently. Keep historical gate verdicts separate from later validator replays.",
      "requested_evidence": "A deterministic per-ID reconciliation that yields exactly the published three gate totals, including all 24 reversal rows, or corrected totals justified by the retained receipts.",
      "title": "The new reversal table leaves one gate failure unexplained and contradicts the status summary",
      "trigger": "A reviewer derives gate totals and movement discrepancies from the published per-run tables."
    },
    {
      "acceptance_ids": [
        "Pro 4",
        "R46"
      ],
      "actual": "The new diagnosis attributes the return gap to the outbound stopping overrun and slanted climb, but omits the return's settlement components, separately paid walk and before/after balances. For FA the stated 0.122 m out and back plus 3.42 minus 3.24 m explains about 0.424 m of the reported 0.53 m. The first-movement sampler starts after DelayedAnswer returns and samples at 0.12-second intervals. The six newly exposed untaken drift and debit failures remain undiagnosed.",
      "basis": {
        "consequence": "Movement from the old order can be conflated with the new return. A debit during a held or expired approval could be hidden behind a plausible but incomplete explanation.",
        "evidence": "FREEZE-2.md:193-202,431-436, RedirectScenario.cs:224-272 and FlightAim.cs:3196-3209. The product exposes settlement components that are absent from the published reconciliation.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The targeted return measurements and newly exposed skipped untaken checks create a concrete accounting discrepancy under the owner's amended trace requirement.",
        "reference": "amendment:1,exit:4,evidence:source:docs/evidence/s17/FREEZE-2.md:431-436",
        "related_to": [
          "R2-F11"
        ]
      },
      "blocking_rationale": "The amended task expressly requires the return's own settlement and the first movement after handoff, with late and untaken resumption preserved.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The movement ledger accounts for the whole discrepancy and separates pre-handoff movement, held time, the return's confirmed walk, extra charge, separately paid walk and resumption.",
      "id": "R3-F6",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 431
      },
      "priority": "P1",
      "requested_correction": "Reconcile the retained ledger components and identify the first moving command at handoff. Explain or retain as unresolved any residual. Examine the untaken drift and debit separately from Q4 under the original no-charge-while-held rule.",
      "requested_evidence": "For both stacks, give the approval balance, handoff frame and command, first displacement and debit, return settlement, final balance and numerical residual. Include the late and untaken command-resumption and debit observations.",
      "title": "The return-charge diagnosis lacks the required settlement and handoff evidence",
      "trigger": "A moving Wings outbound is redirected into a climbing return, or a delayed confirmation expires untaken."
    },
    {
      "acceptance_ids": [
        "Q4"
      ],
      "actual": "The validator widens the paid-above-price term for the native inTime return as well as the level reversal. That return explicitly targets 1.5 m from 0.5 m and includes the 2 m climb charge. Its negative self-test was changed from a small overcharge to 0.12 m, allowing the earlier overcharge case through.",
      "basis": {
        "consequence": "The lab can accept an overcharge on a climbing redirect that the owner did not authorize it to tolerate.",
        "evidence": "FlightLab.Common.ps1:4256,4273-4276,4299-4300 and Test-RuntimeLab.ps1:3535. The frozen validator required paid <= price + 0.001 for inTime. The amended decision concerns a level order, and OWNER AMENDMENT 1 separately identifies the climbing return.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 2 authorizes Q4(b) for level-order arrival overrun. It does not extend that exception to the independently investigated climbing return.",
        "reference": "amendment:2,amendment:1",
        "related_to": []
      },
      "blocking_rationale": "This changes an existing movement-accounting acceptance boundary beyond the owner's decision.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The existing ProgressCharge stopping allowance applies to the authorized level-order term. The climbing return retains its prior paid-not-above-price requirement.",
      "id": "R3-F2",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4276
      },
      "priority": "P1",
      "requested_correction": "Restrict the widened term and player-facing scope to level arrival. Restore the prior climbing charge boundary and its negative test. Preserve the distinct walk-plus-climb diagnostic.",
      "requested_evidence": "Show a small overcharge rejected for an otherwise valid inTime climbing sample, accepted for a qualifying level reversal within the product allowance, and rejected above that allowance.",
      "title": "Q4's level-order allowance also relaxes the climbing-return gate",
      "trigger": "An otherwise valid inTime return charges a centimetre above its approved climbing price."
    },
    {
      "acceptance_ids": [
        "Q4",
        "Rule 7"
      ],
      "actual": "The walker scenario now deliberately omits WithSourceWatch, yet its gate still requires a flight source check. A successful walker run cannot satisfy that requirement. The cell also dispatches a ground handler directly and interprets any excess of movement debit over straight horizontal displacement as a stopping-frame charge, without requiring arrival or excluding path curvature and elevation.",
      "basis": {
        "consequence": "The control cannot pass the outer gate and its inner predicate could misattribute ordinary path length to a stopping frame.",
        "evidence": "ElevationScenario.cs:608-612, SourceWatch.cs:183-186, FlightLab.Common.ps1:6035-6040,7225-7231 and WalkerStopScenario.cs:80-106. FREEZE-2.md:376-378,446-448 records the two unsuccessful attempts.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 2 requires the disabled-walker observation. The new scenario and its verifier implement incompatible prerequisites.",
        "reference": "amendment:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The implementation cannot validate the owner's required control even when its combat setup succeeds.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A grounded Flight-disabled control has compatible required checks, a player-equivalent input and a measurement that isolates the stopping-frame debit.",
      "id": "R3-F3",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 6036
      },
      "priority": "P2",
      "requested_correction": "Align the walker gate with the grounded control. Require the appropriate input, arrival and movement observations, and distinguish route distance from the final stopping-frame debit. Keep the native control blocked after its two attempts and keep the unproven walker equivalence out of player documentation.",
      "requested_evidence": "Offline verifier fixtures should accept a valid grounded walker record and reject missing input, non-arrival and excess distance caused only by a bent route. Preserve both native blockers without a third attempt.",
      "title": "The disabled-walker Q4 control requires a flight source it cannot produce",
      "trigger": "The walker obtains a valid turn and completes all three movement samples with Flight disabled."
    },
    {
      "acceptance_ids": [
        "R29"
      ],
      "actual": "The launcher creates the evidence directory before creating the profile, Saved Games directory and backup or assigning the journal. If any of those later preparation steps throws, the new receipt cleanup is skipped because journal is null. The next preflight rejects the orphan evidence directory, and recovery has no journal from which to issue the receipt.",
      "basis": {
        "consequence": "An ordinary handled pre-staging error can strand the guarded lab with neither an acceptable receipt nor an interrupted transaction that recovery can resolve.",
        "evidence": "Invoke-NativeScenario.ps1:47,66-75,226-248, Test-NativePreflight.ps1:55-63 and FlightLab.Common.ps1:353-359,1292-1297. The R29 self-test at Test-RuntimeLab.ps1:683-688 checks source strings and does not exercise this failure.",
        "kind": "requirement",
        "origin": "scope_change",
        "origin_rationale": "OWNER AMENDMENT 3 supersedes the earlier R29(a) decision and requires the checked never-staged receipt when the launcher stops before staging.",
        "reference": "amendment:3",
        "related_to": []
      },
      "blocking_rationale": "The stricter preflight and launcher cleanup do not yet form a recoverable transaction across the full pre-staging interval.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Once the launcher owns a run evidence folder, a handled pre-staging failure produces a checked never-staged receipt or leaves a durable recoverable transaction. Ambiguous or contradictory state remains fail-closed.",
      "id": "R3-F4",
      "location": {
        "file": "scripts/runtime/Invoke-NativeScenario.ps1",
        "line": 69
      },
      "priority": "P1",
      "requested_correction": "Cover the interval between successful evidence-directory creation and journal initialization. Preserve run ownership, existing-directory protections, unstaged-copy and no-launch checks, baseline comparison and strict preflight.",
      "requested_evidence": "Use disposable offline lab fixtures to fail profile and backup creation after evidence creation. Verify a checked receipt or recoverable journal, subsequent preflight behavior, and refusal to certify contradictory launch or staging evidence.",
      "title": "R29 can still leave an unrecoverable empty evidence folder",
      "trigger": "Evidence creation succeeds and profile or backup preparation fails before the journal assignment."
    },
    {
      "acceptance_ids": [
        "R50",
        "Stage 4 item 1",
        "What Howie should find 1-5"
      ],
      "actual": "The new inventory provides file sizes, digests, section descriptions and a frozen package hash. The private content remains unavailable for verification. R32 says the several-point cell was not built without explaining why. R43 says no party-AI course cell exists without a reason or a disposition of the required offline matrix coverage. The shorter sheet's count alone does not establish that it contains only attempted, undrivable checks with actions and expected outcomes.",
      "basis": {
        "consequence": "The reviewer cannot verify the required owner handoff or determine whether all R50 omissions have been deliberately and accurately disposed of.",
        "evidence": "FREEZE-2.md:458-485 supplies the inventory and partial R50 entries. The controller evidence folder contains the offline gate receipt and log only. The lifecycle matrix is a reading that still lists coverage gaps.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The submitted hashes and R50 summary resolve the artifact-identification portion of the finding. They expose missing dispositions and do not verify the requested contents.",
        "reference": "exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:458-467,evidence:source:docs/evidence/s17/FREEZE-2.md:483-485",
        "related_to": []
      },
      "blocking_rationale": "The handoff and each R50 completion or reason are explicit checkpoint exit conditions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Reviewable private evidence confirms the owner decisions, item status, four-line R44\u2013R46 summaries, constrained practice sheet, result commits, package identity and every R50 disposition.",
      "id": "R2-F12",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 472
      },
      "priority": "P2",
      "requested_correction": "Complete the missing R32 and R43 reasons or work. Provide a private sanitized extract or an equivalent content-verification receipt covering the required sections and practice-sheet entries. Keep machine paths, game material and private artifacts outside the public repository.",
      "requested_evidence": "Content-bound evidence of the five handoff requirements and each R50 completion or reason, including the offline lifecycle rule tests and party-AI course cell disposition, with the matching frozen package hash.",
      "title": "The handoff inventory still leaves required content and R50 omissions unverifiable",
      "trigger": "The controller evaluates the handoff against the five required sections and the outstanding R50 work."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "FloorProbe restores independent native placement prediction in route evaluation and the shifted write while retaining low-support sampling. The contract explains the distinction. The targeted placement records on both stacks show refusal beneath the thin surface at 1 m and successful travel at 0.5 m."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The illegal in-combat pilot switch was removed. The flyer climbs out of combat until the product reports the indoor limit, then the harness checks the actual pilot, attained height, acting turn and movement. Both stacks report the 1.18 m order arriving without a recheck refusal. The additional source-verification requirement in OWNER AMENDMENT 1 is addressed separately in R3-F5."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The new cap counts and post-fix routed timing are useful. The test still models a constant low course, and comparable before timing, traceable count provenance and the exploration hold measurements remain missing."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F4",
      "rationale": "The active-reference, missing-row and all-negative checks are improvements, and the intended successful cast is now counted separately. Missing or unrelated walker commands can still be treated as valid negative controls, and the comparison drops the approach and range verdict."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F5",
      "rationale": "The duplicate height calculation is fixed and player documentation is more cautious. The published rows omit required path and action measurements, truncate other fields and do not establish that the displayed path followed the scripted pointer."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F6",
      "rationale": "The indoor pointer attempts and documented moving and spent blockers receive credit. The new step check accepts equal empty or unrelated casts, CotW remains unshown, and matched walker outcomes do not support the remaining product attribution."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The new pending sample exposed a real lost confirmation and prompted the longer retry window. The latest measurement lacks a live moving owner. Its unconditional second click, timing boundaries and predicate-only offline coverage leave the required approval behavior unverified."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F8",
      "rationale": "The gather diagnosis now correctly separates scripted transition commands from the player's exit click. The arch and lockout verdicts still accept fallback paths or selection observations taken before dispatch, without publishing the actual branch for the credited readings."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F9",
      "rationale": "The recovered DLL-load stage and failed-versus-passing Ctrl gate traces are substantive. The stack disparity remains unexplained and the proposed AI trigger occurred zero times in the targeted observation. The claimed fix requires either supporting observations or the permitted bounded disposition."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F10",
      "rationale": "Alive-unconscious and positive-damage checks, pilot verification and separate landing counts improve the harness. Combat and stage at the decisive hit and a live first landing command at Stop remain unenforced. The exhausted native blockers should remain recorded."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F11",
      "rationale": "The 26 missing readings across five runs and 15 distinct downstream checks are now accounted for. The run-level reversal reconciliation still yields one extra gate pass, omits two handoff measurements and contradicts the published overrun count and gap direction."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F12",
      "rationale": "The artifact digests, package identification and several R50 reasons are now present. R32 and R43 remain incompletely disposed of, and the inventory descriptions do not independently verify the handoff and practice-sheet contents."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r03-dde743",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate restores placement prediction, makes the pilot-on sill height reachable, improves attack targeting and counting, adds pending-click diagnostics, and appears to address the observed arch descent lag. The published frozen results support items 1, 2 and 10 within their measured scope. Items 3\u20139 remain open. The corrected inventory distinguishes 246 completed runs from 14 failed launches and identifies 26 absent downstream readings. The mixed-party shortfall of 0.04\u20133.29 m and failure to acquire a moving controller route remain separate player-facing defects.",
    "pending_later_phase_work": [
      "S17-2 save qualification and the guarded save-trial expansion.",
      "S17-3 disable and recovery qualification, including the remaining lockout and teleport-pin coverage.",
      "S17-4 controller qualification, including independent cursor error, doorway crossing and final destination error."
    ],
    "remaining_owner_review": [
      "Visual acceptance of markers, glide and hover presentation, and combat-log legibility.",
      "Player experience of the controls and the bounded hand checks that remain genuinely undrivable after lab attempts.",
      "Availability of the requested fixture party and areas for unsupported coverage. R29(b) and Q4(b) are already decided."
    ],
    "scope_reviewed": "Intermediate freeze-2, Stages 1\u20133 and Stage 4 items 1\u20133 under all three owner amendments. Reviewed Core headroom, course and trajectory planning, native support and placement guards, mouse and pad approval, callback and timeout handling, Stop and handoff settlement, pilot and source state, attack and path-visualizer callers, teleport and gather dispatch, arch selection, lockout, real-time recovery, lifecycle damage and landing holds, validator and launcher failure paths, restoration and preflight, offline tests, three-pass evidence and handoff inventory.",
    "unresolved_questions": [
      "Which retained first-pass gate verdict accounts for the outstanding difference of one?",
      "What accounts for the remaining native return measurement residual and the six untaken held-debit observations?",
      "Why did the Steamworks load failures affect Flight alone, and what actually initiated the failing Ctrl recovery?",
      "Why did the high CotW attack control consume 12 m and why did the direction-zero commands finish unused?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
