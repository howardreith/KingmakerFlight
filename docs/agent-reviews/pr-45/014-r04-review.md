<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r04-review part=1/2 sha256=7c159628db3efe3936a87cc81b3632f6601a4845ee5a93fc1422f560d35cdb8a -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 4 — candidate `c5f849179e`

**Decision:** `changes_required` — The candidate passes the offline gate and resolves several prior defects. The checkpoint still has material gaps in the confirmation and attack tests, the credibility of credited native readings, movement accounting evidence and the required handoff.

Continuation for Claude

Preserve the three frozen passes and their historical verdicts. Work forward from this candidate. Correct the pending-click measurement and exercise both confirmation adapters through their actual approval outcomes. Complete the attack comparison, publish attributable action observations and isolate the remaining permitted five-foot-step attempt. Remove direct selection from credited arch paths and verify the flight's actual source binding at the sill. Complete the R44 measurements, reversal reconciliation and R50 handoff dispositions. Keep uncertain movement timing explicitly unresolved unless the retained observations establish it. Correct the new unconditional climbing-price statement without widening the climbing validator.

Use retained records and offline fixtures first. Keep every exhausted native case blocked, including the live-owner pending click and disabled-walker stop. Do not repeat exhausted cases through a combined scenario. Preserve OWNER AMENDMENT 3's strict R29 receipt, OWNER AMENDMENT 2's level-only Q4 allowance, the lab guard, the public/private boundary, version 0.1.5 and the three defaults. Keep items 3–9 open and the mixed-party and moving-pad failures distinct. S17-2, S17-3 and S17-4 remain later checkpoint work.

#### Findings

**R2-F7** · P1 · evidence_gap · blocks readiness — The pending-click test still cannot establish a successful first-click commitment
- Location: `tools/RuntimeHarness/RedirectScenario.cs:325`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,evidence:source:tests/KingmakerFlight.Tests/HeldOfferTests.cs:107-111,evidence:source:docs/evidence/s17/FREEZE-2.md:688-691; origin: new_evidence (The repaired first-click branch, new sequence tests and s17-r4a readings expose the remaining measurement and adapter coverage gaps in the same obligation.)
- Consequence: A correct one-press commitment can fail the harness or lose its accounting evidence. Regressions that discard a press, approve changed risk or charge twice can escape the offline tests.
- Evidence: RedirectScenario.cs:145-167, 195-225 and 244-335, FlightAim.cs:877, 2355, 2400, 3570 and 4158-4162, FlightHandoff.cs:194-202, and HeldOfferTests.cs:107-155. FREEZE-2.md:688-694 records no live owner and heldDelta zero on both stacks.
- Trigger: A moving flyer presses once during the searching cue, and the route returns with unchanged or better terms so the order commits immediately.
- Expected: A fresh press on either adapter is decided against the rendered offer once, with its actual price, risk, order count, roll count and debit measured from before the press. Timing ends at the first allowed rendering of the edited request.
- Actual: The new branch skips a second click after a first-click commit, but reads approved from AimCostMetres after that commit. FlightAim clears the preview before incrementing OrdersCommitted, so this value can be null or belong to a later preview. The unconditional float conversion at line 325 can throw. The movement and settlement baselines also start after the first click. The verdict compares price alone, without establishing the roll, debit and changed-risk outcomes. The new tests combine HeldOffer and a manually constructed AimApproval rather than driving the two adapter paths. The timer searches a transition-only trace for the last allowed draw and can miss an allowed redraw after an edit or reuse a same-frame earlier draw.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires both adapters, callback ordering and observable approval outcomes. No qualifying native reading compensates for the incomplete offline coverage.
- Requested correction: Capture the approved and committed terms independently of the disposable preview, start accounting before the first press, and evaluate the actual approval disposition including risk and cancellation. Use a rendering witness tied to the final input. Exercise the production mouse and pad decision paths with controlled callbacks and observable effects.
- Requested evidence: Show deterministic equal/better, dearer, changed-risk, refusal, edit, Stop, timeout and held-button cases through both adapters, including the second searching frame and either side of 0.5 seconds. Report accurate retained timing or its limitation. Keep the exhausted live-owner and moving-pad cases blocked.

**R2-F4** · P1 · defect · blocks readiness — Compared attack clicks can still pass without a matching command or valid approach
- Location: `tools/RuntimeHarness/AttackComparison.cs:116`; acceptance: R45, R47, Pro 2
- Basis: `requirement` — exit:1,exit:2,amendment:1,evidence:source:tests/KingmakerFlight.Tests/AttackComparisonTests.cs:40-44,evidence:source:docs/evidence/s17/FREEZE-2.md:683-685; origin: new_evidence (The new walker-command tests close the original reference example but leave the same comparison obligation incomplete on the other side and at the approach outcome.)
- Consequence: A required direction can contain an unrelated or absent flyer command and still count as shown. An intended cast with an invalid approach can certify the high or grounded comparison. The resulting verdict cannot establish the required legal approach and meaningful player comparison.
- Evidence: AttackComparison.cs:69-85 and 97-118, QualifyAttackRepeatScenario.cs:130-135, 290-308, 334-345 and 375-435, and AttackComparisonTests.cs:61-77. A matching negative walker direction permits every corresponding flyer CommandMatches flag to be false without changing Passed.
- Trigger: The walker casts in four directions and has a genuine unused command in the fifth. The flyer produces no matching command in that fifth direction, or a control is credited with an intended cast despite an invalid approach.
- Expected: Each reference and compared click has a valid player dispatch, the required Flight state, an attributable command and outcome, and an approach meeting the applicable legal-range condition. A genuine matching unused command remains distinguishable from missing or unrelated input.
- Actual: The walker reference now requires its intended command. Compare still ignores CommandMatches, Attempts and FlightActive on the compared sets. Its Cast predicate only checks IntendedCasts == 1. RangeValid measures the starting distance, and none of the approach, final-range or walked-away measurements reaches Compare. The player Clicked flag is inferred from the existence of two observer snapshots that PlayerClickAt creates regardless of the resulting command. The wrong-flyer-command test also removes the successful cast, so it cannot detect the ignored command flag.
- Why it blocks / does not: The amended R45 comparison explicitly covers the intended spell, target, approach, cast outcome and every required direction and repeat.
- Requested correction: Carry actual command and approach observations into the comparison for all sets. Distinguish incomplete input from a valid click whose resulting command failed. Apply the legal-range and approach conditions consistently, including on the controls.
- Requested evidence: Add cases with a wrong or missing flyer command in a negative walker direction, a mismatched command despite an intended event, invalid final approach, wrong Flight state and an unrelated attempt. Retain the genuine unused-command control and reassess the published results using the recorded fields.

**R2-F8** · P2 · required_gap · blocks readiness — The arch still labels a lab-selected flyer as game-selected
- Location: `tools/RuntimeHarness/PlaytestIndoorScenario.cs:524`; acceptance: R47, R48
- Basis: `requirement` — exit:2,exit:4,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:678-680; origin: new_evidence (The new claimed player reading and the repaired selection classification expose direct calls earlier in the same execution path.)
- Consequence: The lab can supply the selection that a player could not obtain and publish a player-input pass for that same setup.
- Evidence: PlaytestIndoorScenario.cs:524, 547, 580-584, 635-643, 669-675 and 702-705, SourceStackScenario.cs:298 and QualifyRules.cs:16-19. FREEZE-2.md:678-680 credits 20261226T120551Z and states that the lab made no selection call.
- Trigger: Select(a) succeeds before the arch waits for automatic selection, leaving the acting flyer alone selected when selectBranch is assigned.
- Expected: Credited arch input comes from automatic game selection or a witnessed player-pointer selection, with the flyer alone on its turn at each relevant press. Direct setup remains separately classified.
- Actual: The arch still calls Select(a) directly after finding the acting turn and again after reacquiring it. Select calls SelectionManager.SelectUnit. The later branch labels any already-selected flyer as game, so the claimed game-selected CotW spell run cannot establish who selected it. The optional second pointer click also lacks the first click's actor and turn observation. The earlier five readings were correctly reclassified, and the lockout's direct orders are now identified as controls.
- Why it blocks / does not: R47 and rule 8 require the player selection and click to be tried and recorded accurately before owner classification.
- Requested correction: Remove or exclude all direct selection calls on the credited path, retain selection provenance through turn reacquisition, and validate any confirmation press. Reclassify the claimed CotW spell reading unless independent retained evidence establishes an intervening genuine selection.
- Requested evidence: Show the selection provenance, handler, actor, turn and resulting command for any credited order. Use only an independently remaining permitted attempt, otherwise record the bounded limitation. Preserve the lockout and gather blockers.

**R3-F5** · P2 · required_gap · blocks readiness — The pilot-on sill observes available Wings rather than the flight binding
- Location: `tools/RuntimeHarness/PlaytestPassageTurnScenario.cs:276`; acceptance: R44, Pro 3
- Basis: `requirement` — amendment:1,exit:1,evidence:source:docs/evidence/s17/FREEZE-2.md:676-677; origin: new_evidence (The new observation supplies a source name but uses the available-source selector in place of the current-flight binding required by the earlier finding.); continues R2-F2
- Consequence: The sill can be credited under an available Wings name while the current flight has another binding or a missing binding. The reported source prerequisite remains unproven.
- Evidence: PlaytestPassageTurnScenario.cs:276-285, PlaytestIndoorScenario.cs:286-303, FlightApi.cs:229, FlightSourceRegistry.cs:218-236 and ProductAccess.cs:192-209. SourceWatch.cs:123-128 demonstrates the distinct binding check. FREEZE-2.md:676-677 reports BuffWingsDraconicRed only.
- Trigger: Wings are available while a flight is bound to another source, or the binding changes during the preview wait.
- Expected: The acting flyer's current flight is bound to the intended active source, observed with the pilot, offered limit, attained height, turn and movement at dispatch.
- Actual: The turn and order checks require nonempty ActiveFlightSource names. This API selects an available source for a generic takeoff. It can prefer Wings while the existing flight is bound to a different effect. The gathered source list is unused, and the predicates never resolve the flight's token or compare its bound buff with the active buffs. A second click can also be dispatched without repeating the prerequisite observation.
- Why it blocks / does not: The amended pilot-on cell requires the actual source alongside the other prerequisites before the order.
- Requested correction: Resolve the binding of the current flight and verify its owner, intended source and active membership through dispatch, including any confirmation. Qualify the existing readings according to what they actually observed.
- Requested evidence: Supply the binding witness alongside the existing height, pilot and turn observations for both stacks where retained. Otherwise document the bounded missing prerequisite and demonstrate rejection of an available source that differs from the bound one.

**R2-F3** · P2 · evidence_gap · blocks readiness — The R44 baseline and exploration diagnosis remain missing
- Location: `docs/evidence/s17/FREEZE-2.md:236`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:236-239; origin: new_evidence (The new property addresses the planner substitution, while the corrected publication expressly removes the only purported before counts. The original comparison and exploration requirements remain unmet.)
- Consequence: The property can miss a discrepancy between quoted stages and the running leg. The owner cannot check the requested sampling and cost comparison or determine whether a native passage hold absorbed an exploration recheck.
- Evidence: HeadroomSamplingTests.cs:246-279 compared with FlightAim.cs:1893-1897 and 2580-2587 and FloorProbe.cs:478-492. PlaytestIndoorScenario.cs:271-282 and 315-320 collects the cost and counter fields. FREEZE-2.md:232-240 identifies only the after count and the missing baseline.
- Trigger: An accepted planned descent is rechecked from the current written altitude, or the owner attempts to compare the actual sampling work before and after R44.
- Expected: The property covers accepted planned courses with the corresponding remaining-leg forecast. Comparable native measurements distinguish cap counts, fine stations, routed quote cost and exploration hold activity.
- Actual: The property now invokes CoursePlanner and interpolates real stages, which improves the earlier constant-height model. Both sides still use the same ideal FlownHeight function, bypassing the remaining-route forecast from observed progress and written height. The publication withdraws the unsupported before counts and acknowledges that no comparable before timing was recorded. It gives the post-fix 102/75 cap count but omits the exploration recheck, native-descent and landing deltas.
- Why it blocks / does not: R44 explicitly requires the real-route before/after sampling and cost observations, exploration diagnosis and a test of accepted orders against their rechecks.
- Requested correction: Exercise the production trajectory forecast for accepted course stages and count accepted climb-back cases. Recover comparable before/after measurements or obtain a permitted controlled comparison. Publish the retained exploration counter deltas and preserve the historical refusal-location limitation.
- Requested evidence: Show an accepted near-end and mid-route course population and uneven-floor control using the actual forecast. Give run/commit-bound route lengths, sample and fine counts, quote counts and timings on comparable routes, plus exploration refusal, descent and landing deltas.

**R2-F5** · P2 · evidence_gap · blocks readiness — The attack records still do not establish action consumption on unused clicks
- Location: `docs/evidence/s17/FREEZE-2.md:611`; acceptance: R45, R47, Pro 2
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:547-552,evidence:source:docs/evidence/s17/FREEZE-2.md:621-623; origin: new_evidence (The complete path publication resolves substantial portions of the earlier finding. The new ended-turn observation leaves the explicit action-consumption requirement unresolved.)
- Consequence: An unavailable action on an ended turn can be presented as an action consumed by the click. The required diagnosis of an unused attack with an action spent remains incomplete.
- Evidence: FREEZE-2.md:549-562 and 607-623 and QualifyAttackRepeatScenario.cs:359-361, 404-416 and 431-434. The corrected record already distinguishes sameTurnAfter and demonstrates the danger of relying on ended-turn movement values.
- Trigger: An approach ends without a cast and the standard action is queried after the initiating turn has ended.
- Expected: The recorded attack outcome distinguishes a consumed standard action from an action observed only after the initiating turn ended.
- Actual: The expanded table supplies the path endpoints, commands, forced-path and stale-clear results and both stacks' totals. It still uses the older records with no recorded before-action value outside the low flyer set and no turn identity at the after reading. The newer evidence establishes that all casting rows examined for the high control were read after the acting turn ended. The harness reads standardAfter after an additional 1.5-second wait. The publication provides no corresponding same-turn or event-time action-consumption observation for the unused clicks.
- Why it blocks / does not: R45 explicitly asks whether the action was spent for the flyer and walker on each stack.
- Requested correction: Complete the publication from the newer retained records with action availability before and after and turn identity, especially for unused commands. Where the turn ended before observation, use an attributable consumption witness or identify the missing observation explicitly.
- Requested evidence: Provide one run per stack with flyer and disabled-walker action outcomes by direction, linked to the click and initiating turn. Preserve the now-published paths, hover observations and correction of the 12 m movement interpretation.

**R2-F6** · P2 · required_gap · blocks readiness — The five-foot-step comparison still has an unused permitted attempt
- Location: `docs/evidence/s17/FREEZE-2.md:642`; acceptance: R45, R47, Pro 2
- Basis: `requirement` — exit:1,exit:2,mission,amendment:1,evidence:source:tools/RuntimeHarness/QualifyRules.cs:52-56,evidence:source:docs/evidence/s17/FREEZE-2.md:628-633; origin: new_evidence (The corrected predicate invalidates the previous FA credit and the new publication confirms the unused remaining attempt. This continues the previously requested isolation of the step cell.)
- Consequence: The required five-foot-step comparison has neither a qualifying result nor a completed bounded disposition, despite a remaining permitted attempt.
- Evidence: QualifyRules.cs:52-59, the new QualifyRulesTests and FREEZE-2.md:638-643. The s17-r4a scenario list excludes the attack-cells scenario.
- Trigger: The corrected step rule is applied to s17-r2c, leaving neither stack with a qualifying matched comparison.
- Expected: A meaningful five-foot-step comparison is shown on each stack or the permissible attempts and their actual blockers are documented.
- Actual: The new step predicates correctly reject two empty attacks and require an intended cast by each participant. The older FA reading lacks the intended-cast witness and CotW did not establish a step. The evidence explicitly retains one CotW attempt and says it was omitted because an isolated scenario was not built.
- Why it blocks / does not: The five-foot step is an explicit R45 obligation. The two-attempt rule has not supplied a completed disposition for it.
- Requested correction: Isolate the five-foot-step control from the exhausted moving, spent and weapon cells. Use only remaining authorized attempts for the step and retain the actual outcome on each stack.
- Requested evidence: Show Flight state, step distance and action, approach range, pointer target, intended cast and subsequent movement for both participants, or the applicable bounded blocker. Preserve the corrected moving and spent attribution.

**R3-F3** · P2 · defect · blocks readiness — The walker control still treats any excess debit as a stopping-frame charge
- Location: `tools/RuntimeHarness/WalkerStopScenario.cs:115`; acceptance: Q4, Rule 7
- Basis: `requirement` — amendment:2,mission,evidence:source:tools/RuntimeHarness/WalkerStopScenario.cs:115,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3987-3991; origin: new_evidence (The new path-based measurement and its fixtures resolve the impossible source gate and bent-route example, but still accept a total difference as proof of the specific final-frame cause.)
- Consequence: A future walker run can certify the stopping-frame explanation from an unrelated difference in the total movement ledger.
- Evidence: WalkerStopScenario.cs:84-119, PlayerPointer.cs:96-113 and FlightLab.Common.ps1:3996-4008. The accepted fixture at Test-RuntimeLab.ps1:3989-3995 contains no stopping-frame observation at all.
- Trigger: A walker arrives on a nearly straight route with a small excess debit accumulated before its final stopping frame.
- Expected: The control distinguishes movement along the route and any earlier accounting difference from a debit attributable to the final stopping frame.
- Actual: The source requirement is removed and the cell now requires a pointer ground click, arrival and a nearly straight path. It sums horizontal positions only after PlayerClickAt returns and compares that total with the entire turn debit since before the hover. Neither the harness nor the verifier observes the debit on the stopping frame. Any positive difference above 0.005 m can qualify, including an earlier debit or motion omitted between the press and the first sample. Elevation is also discarded.
- Why it blocks / does not: The required Q4 control must isolate the claimed stopping-frame charge before it can support the player-facing walker equivalence.
- Requested correction: Align the position and movement observations from the player dispatch through the stop. Require a witnessed stopping-frame difference and exclude terrain or earlier sampling differences from that witness. Keep the native case blocked.
- Requested evidence: Offline fixtures should reject an excess arising only before arrival, an unobserved interval at dispatch and a route-distance discrepancy, while accepting an attributable stopping-frame debit. Preserve the two native blockers and omit walker equivalence from the player documentation until shown.

**R3-F6** · P1 · evidence_gap · blocks readiness — The untaken debit is attributed to resumption without a recorded timing witness
- Location: `docs/evidence/s17/FREEZE-2.md:515`; acceptance: Pro 4, R46
- Basis: `required_evidence` — amendment:1,exit:4,evidence:source:docs/evidence/s17/FREEZE-2.md:480-498,evidence:source:docs/evidence/s17/FREEZE-2.md:509-518; origin: new_evidence (The new ledger resolves the earlier slant arithmetic but introduces a definitive timing attribution that its own observations do not establish.); continues R2-F11
- Consequence: The evidence can dismiss a genuine debit during a hold as ordinary resumed movement, leaving the no-charge-while-held obligation unverified.
- Evidence: FREEZE-2.md:482-517, RedirectScenario.cs:20-54, 215-263 and 273-294, and FlightAim.cs:3172-3174 and 3202-3206. The frozen records still contain six nonzero untaken heldDebit measurements.
- Trigger: The delayed untaken callback is delivered after an extra poll and the measured interval contains a nonzero movement debit.
- Expected: The settlement components reconcile the return and distinguish movement debited while held from movement after the original command resumes. Unobserved execution order remains an explicit uncertainty.
- Actual: The new ledger gives the balances, first observed displacement, walked, route, base and extra charge, and identifies the remaining geometric residual. It omits the confirmed fraction and separately charged arrival walk and bends available in the settlement. More importantly, it concludes that untaken drift was charged after expiry, while acknowledging that the order of expiry, movement and sampling was never recorded. The harness takes the debit baseline before clip.Record(.2f), and untaken introduces another frame before delivering the answer. The later measurement cannot locate the debit within that interval.
- Why it blocks / does not: The amended movement-accounting investigation requires confirmed walk, separately paid distance and the first movement after handoff. Engine timing cannot be established by an assumed update order.
- Requested correction: Publish the retained confirmed progress, arrival-walk and bend components with the existing balances. Establish the hold/expiry/resumption ordering from actual observations or qualify the resumed-frame explanation as a hypothesis and retain the unresolved debit failure. Keep Q4 separate.
- Requested evidence: Provide the settlement fields and a frame-linked command, hold-state, displacement and debit sequence where available for late and untaken on both stacks. If unavailable, explicitly identify that limitation and preserve the original strict rule and failure.

**R2-F11** · P2 · evidence_gap · blocks readiness — Historical reversal verdicts still omit the checks skipped after failure
- Location: `docs/evidence/s17/FREEZE-2.md:189`; acceptance: R49, Stage 4 items 2-3, Pro 4
- Basis: `required_evidence` — exit:4,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:189,evidence:source:docs/evidence/s17/FREEZE-2.md:44-46; origin: new_evidence (The new per-ID reconciliation fixes the pass-count discrepancy but leaves the previously requested skipped-rule identities absent and produces misleading zeroes for the two repaired rows.)
- Consequence: A reader cannot determine which checks the original verifier executed for each run and can mistake a later offline replay for a historical successful check.
- Evidence: FREEZE-2.md:167-202, especially 20261225T194726Z and 20261225T213042Z. At f5477ae, FlightLab.Common.ps1:4349 throws before the rules starting at 4351. The Q4 failure also precedes subsequent turn-price and movement checks.
- Trigger: A reader follows a frozen moving-climb or inTime failure into the remaining validator rules.
- Expected: Every historical failed verdict identifies the first failure, measured values and actual skipped checks. Later validator replays are separately labelled.
- Actual: The revised totals, touchdown failure, Q4 count, price-gap direction and two moving-climb measurements reconcile. The reversal table still reports only counts of rules after the first failure. Both historical moving-climb failures show zero, although the frozen validator throws before its redirect travel, command identity, continuity, handoff and budget checks. The offline corrected-rule outcome is mixed into the column intended to describe historical execution.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires the checks skipped after a failure for each reversal ID.
- Requested correction: Map each failed reversal ID to the named checks the frozen validator skipped, using a common keyed list for identical branches if useful. Separate the corrected replay results from the original execution path.
- Requested evidence: A deterministic offline reconciliation of all 24 IDs with skipped-check identities, preserving the now-verified 45/46/46 gate totals and the additional touchdown failure.

**R2-F12** · P2 · evidence_gap · blocks readiness — The handoff still omits the lifecycle matrix test disposition
- Location: `docs/evidence/s17/FREEZE-2.md:744`; acceptance: R50, Stage 4 item 1, What Howie should find 1-5
- Basis: `required_evidence` — exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:744-749,evidence:source:docs/evidence/s17/FREEZE-2.md:712-722; origin: new_evidence (The newly generated inventory answers several previous questions but confirms that the matrix-rule disposition and current practice selection remain incomplete.)
- Consequence: The owner cannot determine which lifecycle rule cells have offline coverage or why the rest were omitted, and the submitted practice sheet is inconsistent with the current lab disposition.
- Evidence: FREEZE-2.md:707-729 and 744-748 compared with LIFECYCLE-MATRIX.md's eight states and ten event columns. Mission R50 separately calls for the matrix rule tests and the two native-fix cells.
- Trigger: The owner uses the R50 inventory to determine whether the matrix's offline rules were tested and which remaining checks require hands-on work.
- Expected: The handoff states which lifecycle rule cells are tested and gives reasons for omitted coverage. The shorter practice sheet reflects the supported lab and owner-only boundaries.
- Actual: The regenerated inventory supplies digests, practice titles, action/expectation flags, the frozen package hash and reasons for R32 and the missing party-AI course cell. R43 still discusses the two native fixes without disposing of the separate offline rule-test obligation for the lifecycle matrix. The practice inventory also retains a pilot-on sill check that the same page reports as drivable on both stacks and says can leave at the next revision.
- Why it blocks / does not: The checkpoint requires each R50 item to be done or explained in the handoff, and the practice sheet to contain only attempted checks the lab could not drive.
- Requested correction: Add the R43 matrix-rule coverage or its explicit omission reasons to the handoff. Update the practice sheet and content-verification inventory to agree with the corrected evidence, distinguishing historical frozen limitations from checks that remain undrivable.
- Requested evidence: A sanitized content-bound receipt or extract of the updated dispositions and practice entries, retaining the frozen package identity and the existing private boundary. No private paths or raw game material are needed.

**R4-F1** · P2 · defect · blocks readiness — The revised controls promise exact payment for every climbing order
- Location: `docs/CONTROLS.md:264`; acceptance: Q4
- Basis: `regression` — file:docs/CONTROLS.md; origin: repair_regression (The round-4 repair added an unconditional climbing-price assurance while correctly restoring the strict climbing validator. This separate documentation defect was introduced by the repair.)
- Consequence: The player guidance promises an exact movement price for climbs that the accounting rule cannot guarantee. This can mislead a player reserving movement for another order.
- Evidence: The added sentence at docs/CONTROLS.md:264 conflicts with ProgressCharge.cs:12-17, 71-86 and 153-166, FlightRates.cs:28-40 and AimPlan.cs:67-72 and 879-883. The example follows the existing accounting formula and is not a claim of a newly observed native overcharge.
- Trigger: A player makes a shallow continuous climb whose available extra charge is smaller than the final walking overrun.
- Expected: The player guidance accurately describes the authorized level-order stopping allowance without promising exact payment for every possible climb.
- Actual: The newly added sentence says that a climbing order's extra charge absorbs the stopping frame and therefore it pays its quote. ProgressCharge can only offset an overrun up to the extra still available. AimGesture permits continuous height changes, and the pilot-off Wings price adds only twice the rise. A 0.02 m climb adds 0.04 m, which cannot absorb a 0.08 m walking overrun. The settlement explicitly records residuals in this case.
- Why it blocks / does not: The owner authorized the level-order allowance and requires truthful player-facing movement accounting. The new assurance exceeds the product's actual guarantee.
- Requested correction: Remove the unconditional climbing-price guarantee or qualify it by the available remaining extra and the observed scope. Keep the climbing validator strict and the unsupported walker equivalence out of the documentation.
- Requested evidence: Show that the revised wording agrees with the existing ProgressCharge residual and holdback behavior, including a climb whose extra is smaller than the stopping overrun.

#### Prior finding assessments

- **R2-F10** — `fix_verified` — The decisive damaging hit now carries its own combat and course-stage observations. The Stop check requires the identified first move to be running and held for landing at Stop, its termination short of the target and progress by a distinct second move. Negative fixtures passed. The older readings are qualified and the two s17-r4a readings contain the new witnesses. The exhausted knock-out and fallen-hit cases remain blocked.
- **R2-F11** — `fix_rejected` — The 137/109 reconciliation, additional touchdown failure, 16 Q4 cases, price-gap direction and moving-climb measurements are verified. Named historical skipped checks are still missing, and the two moving-climb rows report zero despite the frozen verifier's early throw.
- **R2-F12** — `fix_rejected` — The revised handoff inventory establishes much more of the required content and explains R32 and the party-AI omission. It still leaves the independent R43 lifecycle-matrix offline-test requirement undisposed of and retains a practice entry the page says can now leave.
- **R2-F3** — `fix_rejected` — The new property uses production planner stages, but reuses an ideal height interpolation for the recheck. The corrected evidence withdraws the unsupported before figures without replacing the explicitly required comparison or giving the exploration hold-counter deltas.
- **R2-F4** — `fix_rejected` — Walker command identity, starting range and direction coverage are improved. Compared clicks can still pass without a matching command or an attributable legal approach, and the new wrong-command fixture also changes the cast count.
- **R2-F5** — `fix_rejected` — The path endpoints, forced paths, stale clears, per-direction totals and displayed-path observation are substantially improved. The newer ended-turn observation explains the movement discrepancy, but the evidence still does not establish action consumption for unused commands on the initiating turn.
- **R2-F6** — `fix_rejected` — The corrected step predicate rejects zero/zero and requires meaningful intended casts with the correct Flight states. The existing FA reading is unshown under it and CotW still has a permitted attempt that the combined scenario prevented the developer from using.
- **R2-F7** — `fix_rejected` — The harness now avoids a second click following a commitment, but its price and accounting sources are already cleared or sampled too late. The new tests exercise individual Core decisions without driving both adapters and observing the required outcomes. The live-owner native attempts remain properly blocked.
- **R2-F8** — `fix_rejected` — The older arch readings are correctly reclassified and the lockout's direct control is labelled. Direct Select calls remain earlier in the arch path, invalidating the new claim that the credited selection came from the game alone.
- **R2-F9** — `fix_verified` — The records identify the common pre-loader failure and the same-commit retries, retain the unexplained stack disparity as a bounded infrastructure limitation, and distinguish the Ctrl recovery observation from the unproven party-AI hypothesis. The two subsequent blocks are documented without claiming that a zero-trigger run proves the cause or authorizing a third attempt.
- **R3-F1** — `fix_verified` — FlightAim saves the eligible timestamp and complete held terms before the redraw and passes that saved timestamp to NoteHeld. It no longer dereferences the mutable offer timestamp after a refusal clears it. The snapshot regression tests passed. The broader adapter evidence remains tracked under R2-F7.
- **R3-F2** — `fix_verified` — The inTime climbing return again uses the original 0.001 m paid-above-quote boundary. The negative fixture rejects a 0.01 m overcharge, while the level reversal uses the product stopping allowance. The separate newly introduced player-facing assurance is recorded under R4-F1.
- **R3-F3** — `fix_rejected` — The contradictory flight-source requirement and direct ground-handler path are removed. Arrival and bent-route fixtures passed. The revised measurement still cannot identify the stopping frame as the source of the excess debit. Both native blockers are correctly retained.
- **R3-F4** — `fix_verified` — The launcher now checks directory ownership and writes the journal before creating any run directory. Unstaged cleanup checks copy state, launch evidence and the recorded baseline before issuing a receipt. The controller's disposable fixtures covered profile and backup failures, existing evidence and contradictory staging or launch evidence. The strict preflight remains in place.
- **R3-F5** — `fix_rejected` — The new pilot, height, turn and movement observations at dispatch are useful. ActiveFlightSource identifies a valid available source, while the actual bound buff is separately accessible and never checked by this scenario. The amended binding prerequisite remains open.
- **R3-F6** — `fix_rejected` — The reported balances and settlement shares reconcile to rounding and the unsupported slant explanation is withdrawn. Confirmed progress and separately paid walk remain absent from the publication. The conclusion that the untaken debit followed expiry relies on an execution order the page expressly says was unrecorded.

#### Evidence assessment

- **Inspected:** The mission, all three owner amendments, checkpoint contract, prior-finding ledger, developer report and transcript guide, AGENTS.md, CLAUDE.md and relevant validation and native-contract requirements.; The repair diff, affected callers, new offline tests, historical frozen validator, freeze evidence, targeted correction blocks, lifecycle matrix and sanitized private-handoff inventory.; The recorded f5477ae candidate hashes, preflight, three-pass results and newer commit-specific native observations, including the ten s17-r4a runs.
- **Executed verification:** Verified the detached HEAD and inspected the 23-file repair from 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c to c5f849179e5d6d0c47402036d848f2b987386cc5.; Verified the controller's candidate-bound scripts/Test.ps1 receipt, run e1b4d831bb9642b99cf0a5b6a4d06a2c, exit code 0, unchanged worktree and matching log SHA-256 c9d81903c41dd2cec238b6d9599db2da143b4d4d412a2c280e01e583160ead62. The log records 843/843 behavior tests, 7/7 build-input checks and 113/113 runtime-lab self-tests passing.; Independently recounted 260 distinct frozen run IDs, including 14 failed launches and 246 completed readings. Harness pass/fail/unshown counts are 53/21/8, 52/22/8 and 52/22/8. All 24 reversal IDs link to the pass table. The 7/6/6 reversal verdict failures and the additional pass-1 touchdown failure reconcile the gate totals to 45/46/46 passes and 109 failures overall.; Independently counted 16 Q4 price overruns and six positive walk-plus-climb-minus-quote discrepancies in the reversal table.; Verified that only docs/evidence/s17/FREEZE-2.md changed between the reported s17-r4a native commit f600a1b3 and the reviewed candidate.
- **Source inspection only:** FlightAim, FlightDestinations, FlightPadDestinations, FlightHandoff, HeldOffer, AimApproval and the pending reversal harness, including preview clearing and settlement timing.; CoursePlanner, Trajectory, FloorProbe, FlightSourceRegistry, SourceWatch, ProductAccess and the passage scenario prerequisites.; PlayerPointer, attack counters and comparison predicates, arch selection, lockout dispatch, lifecycle hit and Stop witnesses, walker movement sampling and the associated PowerShell verdicts.; Launcher journal initialization, unstaged cleanup, recovery and preflight paths. Actual interruption handling was exercised by the controller's disposable offline fixtures only.
- **Required gaps:** R44 still lacks comparable real-route before/after measurements, exploration hold-counter results and a verified pilot-on flight binding.; R45 still lacks a complete comparison of approach and cast outcomes, attributable action-consumption observations and a completed bounded five-foot-step disposition.; R46 still lacks the required adapter-level confirmation outcomes and reliable matching-offer timing.; The credited arch selection, walker stopping-frame predicate, reversal skipped-rule identities and untaken debit diagnosis need correction.; The R43 offline lifecycle-rule disposition and a current, verifiable practice-sheet inventory remain incomplete.
- **Limitations:** The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log. Raw native records, private handoff files, package bytes and the private verifier were unavailable in the snapshot.; The read-only review did not run builds, Kingmaker, installation workflows or native scenarios. Native conclusions are limited to the published commit-bound observations.; The original R44 refusal location and comparable historical cost measurements are unavailable in the published evidence. The current evidence explicitly withdraws unsupported historical sample counts.

#### Summary

- **Delivered behavior:** The repair fixes the held-offer timestamp exception, restores the level-only Q4 validator scope, closes the launcher journal creation gap and strengthens lifecycle event witnesses. The frozen gate totals now reconcile. The published evidence continues to support owner items 1, 2 and 10 within their measured scope. Items 3–9 remain open, including the distinct mixed-party shortfall of up to 3.29 m and inability to acquire a moving controller route.
- **Scope reviewed:** Round-4 correction of all 16 pending findings for Stages 1–3 and Stage 4 items 1–3. Inspected the repair and affected mouse and pad confirmation, command handoff, route forecast, settlement, source selection and binding, player pointer, attack approach and cast counters, passage selection, lockout, lifecycle, walker verdict, launcher recovery and preflight paths. Checked the historical three-pass table, correction blocks, handoff inventory and controller gate against the effective mission and amendments.
- **Pending later-phase work:** S17-2 saves and the guarded save-trial expansion.; S17-3 disable and recovery qualification cells.; S17-4 controller qualification, including the intended back-room target, independent cursor error, crossing and final error.
- **Unresolved questions:** The original R44 refusal location, the FA-only launch disparity and the exact Ctrl recovery trigger remain unestablished. The earlier s17-r2a prose says six launch failures while its table and final disposition show seven.; The source of the initial outward movement after a native reversal, the remaining geometric discrepancy and the ordering of untaken expiry and debit are unresolved.; The cause of the direction-zero unused attack, the disabled-walker stopping-frame equivalence and live-owner pending-click behavior remain unshown by native evidence.
- **Remaining owner review:** Visual judgment of marker appearance and lifetime, flight pose, glide and bounce, font readability and physical input feel.; Hands-on checks that remain genuinely undrivable after the bounded lab attempts, with the corrected practice-sheet instructions and expected outcomes.; The owner's eventual product and release decisions. R29(b) and Q4(b) have already been decided.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b25c-1e67-73b3-a7c4-a335c8a49617`, duration 822.2s, response sha256 `e21240ba82862d7567a8603aeef8f7e335bdd9aa6cd79c52b9f3d4a15b32f693`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r04-ef2989`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "c5f849179e5d6d0c47402036d848f2b987386cc5",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The candidate passes the offline gate and resolves several prior defects. The checkpoint still has material gaps in the confirmation and attack tests, the credibility of credited native readings, movement accounting evidence and the required handoff.\n\nContinuation for Claude\n\nPreserve the three frozen passes and their historical verdicts. Work forward from this candidate. Correct the pending-click measurement and exercise both confirmation adapters through their actual approval outcomes. Complete the attack comparison, publish attributable action observations and isolate the remaining permitted five-foot-step attempt. Remove direct selection from credited arch paths and verify the flight's actual source binding at the sill. Complete the R44 measurements, reversal reconciliation and R50 handoff dispositions. Keep uncertain movement timing explicitly unresolved unless the retained observations establish it. Correct the new unconditional climbing-price statement without widening the climbing validator.\n\nUse retained records and offline fixtures first. Keep every exhausted native case blocked, including the live-owner pending click and disabled-walker stop. Do not repeat exhausted cases through a combined scenario. Preserve OWNER AMENDMENT 3's strict R29 receipt, OWNER AMENDMENT 2's level-only Q4 allowance, the lab guard, the public/private boundary, version 0.1.5 and the three defaults. Keep items 3\u20139 open and the mixed-party and moving-pad failures distinct. S17-2, S17-3 and S17-4 remain later checkpoint work.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD and inspected the 23-file repair from 756d5a0cbc5c44176ead7b4418ae7b80fc776d3c to c5f849179e5d6d0c47402036d848f2b987386cc5.",
      "Verified the controller's candidate-bound scripts/Test.ps1 receipt, run e1b4d831bb9642b99cf0a5b6a4d06a2c, exit code 0, unchanged worktree and matching log SHA-256 c9d81903c41dd2cec238b6d9599db2da143b4d4d412a2c280e01e583160ead62. The log records 843/843 behavior tests, 7/7 build-input checks and 113/113 runtime-lab self-tests passing.",
      "Independently recounted 260 distinct frozen run IDs, including 14 failed launches and 246 completed readings. Harness pass/fail/unshown counts are 53/21/8, 52/22/8 and 52/22/8. All 24 reversal IDs link to the pass table. The 7/6/6 reversal verdict failures and the additional pass-1 touchdown failure reconcile the gate totals to 45/46/46 passes and 109 failures overall.",
      "Independently counted 16 Q4 price overruns and six positive walk-plus-climb-minus-quote discrepancies in the reversal table.",
      "Verified that only docs/evidence/s17/FREEZE-2.md changed between the reported s17-r4a native commit f600a1b3 and the reviewed candidate."
    ],
    "inspected": [
      "The mission, all three owner amendments, checkpoint contract, prior-finding ledger, developer report and transcript guide, AGENTS.md, CLAUDE.md and relevant validation and native-contract requirements.",
      "The repair diff, affected callers, new offline tests, historical frozen validator, freeze evidence, targeted correction blocks, lifecycle matrix and sanitized private-handoff inventory.",
      "The recorded f5477ae candidate hashes, preflight, three-pass results and newer commit-specific native observations, including the ten s17-r4a runs."
    ],
    "limitations": [
      "The foreground developer transcript is withheld. The controller supplied the offline gate receipt and log. Raw native records, private handoff files, package bytes and the private verifier were unavailable in the snapshot.",
      "The read-only review did not run builds, Kingmaker, installation workflows or native scenarios. Native conclusions are limited to the published commit-bound observations.",
      "The original R44 refusal location and comparable historical cost measurements are unavailable in the published evidence. The current evidence explicitly withdraws unsupported historical sample counts."
    ],
    "required_gaps": [
      "R44 still lacks comparable real-route before/after measurements, exploration hold-counter results and a verified pilot-on flight binding.",
      "R45 still lacks a complete comparison of approach and cast outcomes, attributable action-consumption observations and a completed bounded five-foot-step disposition.",
      "R46 still lacks the required adapter-level confirmation outcomes and reliable matching-offer timing.",
      "The credited arch selection, walker stopping-frame predicate, reversal skipped-rule identities and untaken debit diagnosis need correction.",
      "The R43 offline lifecycle-rule disposition and a current, verifiable practice-sheet inventory remain incomplete."
    ],
    "source_inspection_only": [
      "FlightAim, FlightDestinations, FlightPadDestinations, FlightHandoff, HeldOffer, AimApproval and the pending reversal harness, including preview clearing and settlement timing.",
      "CoursePlanner, Trajectory, FloorProbe, FlightSourceRegistry, SourceWatch, ProductAccess and the passage scenario prerequisites.",
      "PlayerPointer, attack counters and comparison predicates, arch selection, lockout dispatch, lifecycle hit and Stop witnesses, walker movement sampling and the associated PowerShell verdicts.",
      "Launcher journal initialization, unstaged cleanup, recovery and preflight paths. Actual interruption handling was exercised by the controller's disposable offline fixtures only."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The new branch skips a second click after a first-click commit, but reads approved from AimCostMetres after that commit. FlightAim clears the preview before incrementing OrdersCommitted, so this value can be null or belong to a later preview. The unconditional float conversion at line 325 can throw. The movement and settlement baselines also start after the first click. The verdict compares price alone, without establishing the roll, debit and changed-risk outcomes. The new tests combine HeldOffer and a manually constructed AimApproval rather than driving the two adapter paths. The timer searches a transition-only trace for the last allowed draw and can miss an allowed redraw after an edit or reuse a same-frame earlier draw.",
      "basis": {
        "consequence": "A correct one-press commitment can fail the harness or lose its accounting evidence. Regressions that discard a press, approve changed risk or charge twice can escape the offline tests.",
        "evidence": "RedirectScenario.cs:145-167, 195-225 and 244-335, FlightAim.cs:877, 2355, 2400, 3570 and 4158-4162, FlightHandoff.cs:194-202, and HeldOfferTests.cs:107-155. FREEZE-2.md:688-694 records no live owner and heldDelta zero on both stacks.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repaired first-click branch, new sequence tests and s17-r4a readings expose the remaining measurement and adapter coverage gaps in the same obligation.",
        "reference": "exit:1,amendment:1,evidence:source:tests/KingmakerFlight.Tests/HeldOfferTests.cs:107-111,evidence:source:docs/evidence/s17/FREEZE-2.md:688-691",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires both adapters, callback ordering and observable approval outcomes. No qualifying native reading compensates for the incomplete offline coverage.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A fresh press on either adapter is decided against the rendered offer once, with its actual price, risk, order count, roll count and debit measured from before the press. Timing ends at the first allowed rendering of the edited request.",
      "id": "R2-F7",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 325
      },
      "priority": "P1",
      "requested_correction": "Capture the approved and committed terms independently of the disposable preview, start accounting before the first press, and evaluate the actual approval disposition including risk and cancellation. Use a rendering witness tied to the final input. Exercise the production mouse and pad decision paths with controlled callbacks and observable effects.",
      "requested_evidence": "Show deterministic equal/better, dearer, changed-risk, refusal, edit, Stop, timeout and held-button cases through both adapters, including the second searching frame and either side of 0.5 seconds. Report accurate retained timing or its limitation. Keep the exhausted live-owner and moving-pad cases blocked.",
      "title": "The pending-click test still cannot establish a successful first-click commitment",
      "trigger": "A moving flyer presses once during the searching cue, and the route returns with unchanged or better terms so the order commits immediately."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The walker reference now requires its intended command. Compare still ignores CommandMatches, Attempts and FlightActive on the compared sets. Its Cast predicate only checks IntendedCasts == 1. RangeValid measures the starting distance, and none of the approach, final-range or walked-away measurements reaches Compare. The player Clicked flag is inferred from the existence of two observer snapshots that PlayerClickAt creates regardless of the resulting command. The wrong-flyer-command test also removes the successful cast, so it cannot detect the ignored command flag.",
      "basis": {
        "consequence": "A required direction can contain an unrelated or absent flyer command and still count as shown. An intended cast with an invalid approach can certify the high or grounded comparison. The resulting verdict cannot establish the required legal approach and meaningful player comparison.",
        "evidence": "AttackComparison.cs:69-85 and 97-118, QualifyAttackRepeatScenario.cs:130-135, 290-308, 334-345 and 375-435, and AttackComparisonTests.cs:61-77. A matching negative walker direction permits every corresponding flyer CommandMatches flag to be false without changing Passed.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new walker-command tests close the original reference example but leave the same comparison obligation incomplete on the other side and at the approach outcome.",
        "reference": "exit:1,exit:2,amendment:1,evidence:source:tests/KingmakerFlight.Tests/AttackComparisonTests.cs:40-44,evidence:source:docs/evidence/s17/FREEZE-2.md:683-685",
        "related_to": []
      },
      "blocking_rationale": "The amended R45 comparison explicitly covers the intended spell, target, approach, cast outcome and every required direction and repeat.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each reference and compared click has a valid player dispatch, the required Flight state, an attributable command and outcome, and an approach meeting the applicable legal-range condition. A genuine matching unused command remains distinguishable from missing or unrelated input.",
      "id": "R2-F4",
      "location": {
        "file": "tools/RuntimeHarness/AttackComparison.cs",
        "line": 116
      },
      "priority": "P1",
      "requested_correction": "Carry actual command and approach observations into the comparison for all sets. Distinguish incomplete input from a valid click whose resulting command failed. Apply the legal-range and approach conditions consistently, including on the controls.",
      "requested_evidence": "Add cases with a wrong or missing flyer command in a negative walker direction, a mismatched command despite an intended event, invalid final approach, wrong Flight state and an unrelated attempt. Retain the genuine unused-command control and reassess the published results using the recorded fields.",
      "title": "Compared attack clicks can still pass without a matching command or valid approach",
      "trigger": "The walker casts in four directions and has a genuine unused command in the fifth. The flyer produces no matching command in that fifth direction, or a control is credited with an intended cast despite an invalid approach."
    },
    {
      "acceptance_ids": [
        "R47",
        "R48"
      ],
      "actual": "The arch still calls Select(a) directly after finding the acting turn and again after reacquiring it. Select calls SelectionManager.SelectUnit. The later branch labels any already-selected flyer as game, so the claimed game-selected CotW spell run cannot establish who selected it. The optional second pointer click also lacks the first click's actor and turn observation. The earlier five readings were correctly reclassified, and the lockout's direct orders are now identified as controls.",
      "basis": {
        "consequence": "The lab can supply the selection that a player could not obtain and publish a player-input pass for that same setup.",
        "evidence": "PlaytestIndoorScenario.cs:524, 547, 580-584, 635-643, 669-675 and 702-705, SourceStackScenario.cs:298 and QualifyRules.cs:16-19. FREEZE-2.md:678-680 credits 20261226T120551Z and states that the lab made no selection call.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new claimed player reading and the repaired selection classification expose direct calls earlier in the same execution path.",
        "reference": "exit:2,exit:4,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:678-680",
        "related_to": []
      },
      "blocking_rationale": "R47 and rule 8 require the player selection and click to be tried and recorded accurately before owner classification.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Credited arch input comes from automatic game selection or a witnessed player-pointer selection, with the flyer alone on its turn at each relevant press. Direct setup remains separately classified.",
      "id": "R2-F8",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestIndoorScenario.cs",
        "line": 524
      },
      "priority": "P2",
      "requested_correction": "Remove or exclude all direct selection calls on the credited path, retain selection provenance through turn reacquisition, and validate any confirmation press. Reclassify the claimed CotW spell reading unless independent retained evidence establishes an intervening genuine selection.",
      "requested_evidence": "Show the selection provenance, handler, actor, turn and resulting command for any credited order. Use only an independently remaining permitted attempt, otherwise record the bounded limitation. Preserve the lockout and gather blockers.",
      "title": "The arch still labels a lab-selected flyer as game-selected",
      "trigger": "Select(a) succeeds before the arch waits for automatic selection, leaving the acting flyer alone selected when selectBranch is assigned."
    },
    {
      "acceptance_ids": [
        "R44",
        "Pro 3"
      ],
      "actual": "The turn and order checks require nonempty ActiveFlightSource names. This API selects an available source for a generic takeoff. It can prefer Wings while the existing flight is bound to a different effect. The gathered source list i

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r04-review part=2/2 sha256=e7529f94f28b64c392cd1d302bdc7347fb36feb5fc92006a430f47acba0e48f4 -->
_Part 2 of 2._

s unused, and the predicates never resolve the flight's token or compare its bound buff with the active buffs. A second click can also be dispatched without repeating the prerequisite observation.",
      "basis": {
        "consequence": "The sill can be credited under an available Wings name while the current flight has another binding or a missing binding. The reported source prerequisite remains unproven.",
        "evidence": "PlaytestPassageTurnScenario.cs:276-285, PlaytestIndoorScenario.cs:286-303, FlightApi.cs:229, FlightSourceRegistry.cs:218-236 and ProductAccess.cs:192-209. SourceWatch.cs:123-128 demonstrates the distinct binding check. FREEZE-2.md:676-677 reports BuffWingsDraconicRed only.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new observation supplies a source name but uses the available-source selector in place of the current-flight binding required by the earlier finding.",
        "reference": "amendment:1,exit:1,evidence:source:docs/evidence/s17/FREEZE-2.md:676-677",
        "related_to": [
          "R2-F2"
        ]
      },
      "blocking_rationale": "The amended pilot-on cell requires the actual source alongside the other prerequisites before the order.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The acting flyer's current flight is bound to the intended active source, observed with the pilot, offered limit, attained height, turn and movement at dispatch.",
      "id": "R3-F5",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestPassageTurnScenario.cs",
        "line": 276
      },
      "priority": "P2",
      "requested_correction": "Resolve the binding of the current flight and verify its owner, intended source and active membership through dispatch, including any confirmation. Qualify the existing readings according to what they actually observed.",
      "requested_evidence": "Supply the binding witness alongside the existing height, pilot and turn observations for both stacks where retained. Otherwise document the bounded missing prerequisite and demonstrate rejection of an available source that differs from the bound one.",
      "title": "The pilot-on sill observes available Wings rather than the flight binding",
      "trigger": "Wings are available while a flight is bound to another source, or the binding changes during the preview wait."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The property now invokes CoursePlanner and interpolates real stages, which improves the earlier constant-height model. Both sides still use the same ideal FlownHeight function, bypassing the remaining-route forecast from observed progress and written height. The publication withdraws the unsupported before counts and acknowledges that no comparable before timing was recorded. It gives the post-fix 102/75 cap count but omits the exploration recheck, native-descent and landing deltas.",
      "basis": {
        "consequence": "The property can miss a discrepancy between quoted stages and the running leg. The owner cannot check the requested sampling and cost comparison or determine whether a native passage hold absorbed an exploration recheck.",
        "evidence": "HeadroomSamplingTests.cs:246-279 compared with FlightAim.cs:1893-1897 and 2580-2587 and FloorProbe.cs:478-492. PlaytestIndoorScenario.cs:271-282 and 315-320 collects the cost and counter fields. FREEZE-2.md:232-240 identifies only the after count and the missing baseline.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new property addresses the planner substitution, while the corrected publication expressly removes the only purported before counts. The original comparison and exploration requirements remain unmet.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:236-239",
        "related_to": []
      },
      "blocking_rationale": "R44 explicitly requires the real-route before/after sampling and cost observations, exploration diagnosis and a test of accepted orders against their rechecks.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The property covers accepted planned courses with the corresponding remaining-leg forecast. Comparable native measurements distinguish cap counts, fine stations, routed quote cost and exploration hold activity.",
      "id": "R2-F3",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 236
      },
      "priority": "P2",
      "requested_correction": "Exercise the production trajectory forecast for accepted course stages and count accepted climb-back cases. Recover comparable before/after measurements or obtain a permitted controlled comparison. Publish the retained exploration counter deltas and preserve the historical refusal-location limitation.",
      "requested_evidence": "Show an accepted near-end and mid-route course population and uneven-floor control using the actual forecast. Give run/commit-bound route lengths, sample and fine counts, quote counts and timings on comparable routes, plus exploration refusal, descent and landing deltas.",
      "title": "The R44 baseline and exploration diagnosis remain missing",
      "trigger": "An accepted planned descent is rechecked from the current written altitude, or the owner attempts to compare the actual sampling work before and after R44."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The expanded table supplies the path endpoints, commands, forced-path and stale-clear results and both stacks' totals. It still uses the older records with no recorded before-action value outside the low flyer set and no turn identity at the after reading. The newer evidence establishes that all casting rows examined for the high control were read after the acting turn ended. The harness reads standardAfter after an additional 1.5-second wait. The publication provides no corresponding same-turn or event-time action-consumption observation for the unused clicks.",
      "basis": {
        "consequence": "An unavailable action on an ended turn can be presented as an action consumed by the click. The required diagnosis of an unused attack with an action spent remains incomplete.",
        "evidence": "FREEZE-2.md:549-562 and 607-623 and QualifyAttackRepeatScenario.cs:359-361, 404-416 and 431-434. The corrected record already distinguishes sameTurnAfter and demonstrates the danger of relying on ended-turn movement values.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The complete path publication resolves substantial portions of the earlier finding. The new ended-turn observation leaves the explicit action-consumption requirement unresolved.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:547-552,evidence:source:docs/evidence/s17/FREEZE-2.md:621-623",
        "related_to": []
      },
      "blocking_rationale": "R45 explicitly asks whether the action was spent for the flyer and walker on each stack.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The recorded attack outcome distinguishes a consumed standard action from an action observed only after the initiating turn ended.",
      "id": "R2-F5",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 611
      },
      "priority": "P2",
      "requested_correction": "Complete the publication from the newer retained records with action availability before and after and turn identity, especially for unused commands. Where the turn ended before observation, use an attributable consumption witness or identify the missing observation explicitly.",
      "requested_evidence": "Provide one run per stack with flyer and disabled-walker action outcomes by direction, linked to the click and initiating turn. Preserve the now-published paths, hover observations and correction of the 12 m movement interpretation.",
      "title": "The attack records still do not establish action consumption on unused clicks",
      "trigger": "An approach ends without a cast and the standard action is queried after the initiating turn has ended."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The new step predicates correctly reject two empty attacks and require an intended cast by each participant. The older FA reading lacks the intended-cast witness and CotW did not establish a step. The evidence explicitly retains one CotW attempt and says it was omitted because an isolated scenario was not built.",
      "basis": {
        "consequence": "The required five-foot-step comparison has neither a qualifying result nor a completed bounded disposition, despite a remaining permitted attempt.",
        "evidence": "QualifyRules.cs:52-59, the new QualifyRulesTests and FREEZE-2.md:638-643. The s17-r4a scenario list excludes the attack-cells scenario.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The corrected predicate invalidates the previous FA credit and the new publication confirms the unused remaining attempt. This continues the previously requested isolation of the step cell.",
        "reference": "exit:1,exit:2,mission,amendment:1,evidence:source:tools/RuntimeHarness/QualifyRules.cs:52-56,evidence:source:docs/evidence/s17/FREEZE-2.md:628-633",
        "related_to": []
      },
      "blocking_rationale": "The five-foot step is an explicit R45 obligation. The two-attempt rule has not supplied a completed disposition for it.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "A meaningful five-foot-step comparison is shown on each stack or the permissible attempts and their actual blockers are documented.",
      "id": "R2-F6",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 642
      },
      "priority": "P2",
      "requested_correction": "Isolate the five-foot-step control from the exhausted moving, spent and weapon cells. Use only remaining authorized attempts for the step and retain the actual outcome on each stack.",
      "requested_evidence": "Show Flight state, step distance and action, approach range, pointer target, intended cast and subsequent movement for both participants, or the applicable bounded blocker. Preserve the corrected moving and spent attribution.",
      "title": "The five-foot-step comparison still has an unused permitted attempt",
      "trigger": "The corrected step rule is applied to s17-r2c, leaving neither stack with a qualifying matched comparison."
    },
    {
      "acceptance_ids": [
        "Q4",
        "Rule 7"
      ],
      "actual": "The source requirement is removed and the cell now requires a pointer ground click, arrival and a nearly straight path. It sums horizontal positions only after PlayerClickAt returns and compares that total with the entire turn debit since before the hover. Neither the harness nor the verifier observes the debit on the stopping frame. Any positive difference above 0.005 m can qualify, including an earlier debit or motion omitted between the press and the first sample. Elevation is also discarded.",
      "basis": {
        "consequence": "A future walker run can certify the stopping-frame explanation from an unrelated difference in the total movement ledger.",
        "evidence": "WalkerStopScenario.cs:84-119, PlayerPointer.cs:96-113 and FlightLab.Common.ps1:3996-4008. The accepted fixture at Test-RuntimeLab.ps1:3989-3995 contains no stopping-frame observation at all.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new path-based measurement and its fixtures resolve the impossible source gate and bent-route example, but still accept a total difference as proof of the specific final-frame cause.",
        "reference": "amendment:2,mission,evidence:source:tools/RuntimeHarness/WalkerStopScenario.cs:115,evidence:source:tests/runtime/Test-RuntimeLab.ps1:3987-3991",
        "related_to": []
      },
      "blocking_rationale": "The required Q4 control must isolate the claimed stopping-frame charge before it can support the player-facing walker equivalence.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The control distinguishes movement along the route and any earlier accounting difference from a debit attributable to the final stopping frame.",
      "id": "R3-F3",
      "location": {
        "file": "tools/RuntimeHarness/WalkerStopScenario.cs",
        "line": 115
      },
      "priority": "P2",
      "requested_correction": "Align the position and movement observations from the player dispatch through the stop. Require a witnessed stopping-frame difference and exclude terrain or earlier sampling differences from that witness. Keep the native case blocked.",
      "requested_evidence": "Offline fixtures should reject an excess arising only before arrival, an unobserved interval at dispatch and a route-distance discrepancy, while accepting an attributable stopping-frame debit. Preserve the two native blockers and omit walker equivalence from the player documentation until shown.",
      "title": "The walker control still treats any excess debit as a stopping-frame charge",
      "trigger": "A walker arrives on a nearly straight route with a small excess debit accumulated before its final stopping frame."
    },
    {
      "acceptance_ids": [
        "Pro 4",
        "R46"
      ],
      "actual": "The new ledger gives the balances, first observed displacement, walked, route, base and extra charge, and identifies the remaining geometric residual. It omits the confirmed fraction and separately charged arrival walk and bends available in the settlement. More importantly, it concludes that untaken drift was charged after expiry, while acknowledging that the order of expiry, movement and sampling was never recorded. The harness takes the debit baseline before clip.Record(.2f), and untaken introduces another frame before delivering the answer. The later measurement cannot locate the debit within that interval.",
      "basis": {
        "consequence": "The evidence can dismiss a genuine debit during a hold as ordinary resumed movement, leaving the no-charge-while-held obligation unverified.",
        "evidence": "FREEZE-2.md:482-517, RedirectScenario.cs:20-54, 215-263 and 273-294, and FlightAim.cs:3172-3174 and 3202-3206. The frozen records still contain six nonzero untaken heldDebit measurements.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new ledger resolves the earlier slant arithmetic but introduces a definitive timing attribution that its own observations do not establish.",
        "reference": "amendment:1,exit:4,evidence:source:docs/evidence/s17/FREEZE-2.md:480-498,evidence:source:docs/evidence/s17/FREEZE-2.md:509-518",
        "related_to": [
          "R2-F11"
        ]
      },
      "blocking_rationale": "The amended movement-accounting investigation requires confirmed walk, separately paid distance and the first movement after handoff. Engine timing cannot be established by an assumed update order.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The settlement components reconcile the return and distinguish movement debited while held from movement after the original command resumes. Unobserved execution order remains an explicit uncertainty.",
      "id": "R3-F6",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 515
      },
      "priority": "P1",
      "requested_correction": "Publish the retained confirmed progress, arrival-walk and bend components with the existing balances. Establish the hold/expiry/resumption ordering from actual observations or qualify the resumed-frame explanation as a hypothesis and retain the unresolved debit failure. Keep Q4 separate.",
      "requested_evidence": "Provide the settlement fields and a frame-linked command, hold-state, displacement and debit sequence where available for late and untaken on both stacks. If unavailable, explicitly identify that limitation and preserve the original strict rule and failure.",
      "title": "The untaken debit is attributed to resumption without a recorded timing witness",
      "trigger": "The delayed untaken callback is delivered after an extra poll and the measured interval contains a nonzero movement debit."
    },
    {
      "acceptance_ids": [
        "R49",
        "Stage 4 items 2-3",
        "Pro 4"
      ],
      "actual": "The revised totals, touchdown failure, Q4 count, price-gap direction and two moving-climb measurements reconcile. The reversal table still reports only counts of rules after the first failure. Both historical moving-climb failures show zero, although the frozen validator throws before its redirect travel, command identity, continuity, handoff and budget checks. The offline corrected-rule outcome is mixed into the column intended to describe historical execution.",
      "basis": {
        "consequence": "A reader cannot determine which checks the original verifier executed for each run and can mistake a later offline replay for a historical successful check.",
        "evidence": "FREEZE-2.md:167-202, especially 20261225T194726Z and 20261225T213042Z. At f5477ae, FlightLab.Common.ps1:4349 throws before the rules starting at 4351. The Q4 failure also precedes subsequent turn-price and movement checks.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new per-ID reconciliation fixes the pass-count discrepancy but leaves the previously requested skipped-rule identities absent and produces misleading zeroes for the two repaired rows.",
        "reference": "exit:4,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:189,evidence:source:docs/evidence/s17/FREEZE-2.md:44-46",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires the checks skipped after a failure for each reversal ID.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Every historical failed verdict identifies the first failure, measured values and actual skipped checks. Later validator replays are separately labelled.",
      "id": "R2-F11",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 189
      },
      "priority": "P2",
      "requested_correction": "Map each failed reversal ID to the named checks the frozen validator skipped, using a common keyed list for identical branches if useful. Separate the corrected replay results from the original execution path.",
      "requested_evidence": "A deterministic offline reconciliation of all 24 IDs with skipped-check identities, preserving the now-verified 45/46/46 gate totals and the additional touchdown failure.",
      "title": "Historical reversal verdicts still omit the checks skipped after failure",
      "trigger": "A reader follows a frozen moving-climb or inTime failure into the remaining validator rules."
    },
    {
      "acceptance_ids": [
        "R50",
        "Stage 4 item 1",
        "What Howie should find 1-5"
      ],
      "actual": "The regenerated inventory supplies digests, practice titles, action/expectation flags, the frozen package hash and reasons for R32 and the missing party-AI course cell. R43 still discusses the two native fixes without disposing of the separate offline rule-test obligation for the lifecycle matrix. The practice inventory also retains a pilot-on sill check that the same page reports as drivable on both stacks and says can leave at the next revision.",
      "basis": {
        "consequence": "The owner cannot determine which lifecycle rule cells have offline coverage or why the rest were omitted, and the submitted practice sheet is inconsistent with the current lab disposition.",
        "evidence": "FREEZE-2.md:707-729 and 744-748 compared with LIFECYCLE-MATRIX.md's eight states and ten event columns. Mission R50 separately calls for the matrix rule tests and the two native-fix cells.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly generated inventory answers several previous questions but confirms that the matrix-rule disposition and current practice selection remain incomplete.",
        "reference": "exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:744-749,evidence:source:docs/evidence/s17/FREEZE-2.md:712-722",
        "related_to": []
      },
      "blocking_rationale": "The checkpoint requires each R50 item to be done or explained in the handoff, and the practice sheet to contain only attempted checks the lab could not drive.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The handoff states which lifecycle rule cells are tested and gives reasons for omitted coverage. The shorter practice sheet reflects the supported lab and owner-only boundaries.",
      "id": "R2-F12",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 744
      },
      "priority": "P2",
      "requested_correction": "Add the R43 matrix-rule coverage or its explicit omission reasons to the handoff. Update the practice sheet and content-verification inventory to agree with the corrected evidence, distinguishing historical frozen limitations from checks that remain undrivable.",
      "requested_evidence": "A sanitized content-bound receipt or extract of the updated dispositions and practice entries, retaining the frozen package identity and the existing private boundary. No private paths or raw game material are needed.",
      "title": "The handoff still omits the lifecycle matrix test disposition",
      "trigger": "The owner uses the R50 inventory to determine whether the matrix's offline rules were tested and which remaining checks require hands-on work."
    },
    {
      "acceptance_ids": [
        "Q4"
      ],
      "actual": "The newly added sentence says that a climbing order's extra charge absorbs the stopping frame and therefore it pays its quote. ProgressCharge can only offset an overrun up to the extra still available. AimGesture permits continuous height changes, and the pilot-off Wings price adds only twice the rise. A 0.02 m climb adds 0.04 m, which cannot absorb a 0.08 m walking overrun. The settlement explicitly records residuals in this case.",
      "basis": {
        "consequence": "The player guidance promises an exact movement price for climbs that the accounting rule cannot guarantee. This can mislead a player reserving movement for another order.",
        "evidence": "The added sentence at docs/CONTROLS.md:264 conflicts with ProgressCharge.cs:12-17, 71-86 and 153-166, FlightRates.cs:28-40 and AimPlan.cs:67-72 and 879-883. The example follows the existing accounting formula and is not a claim of a newly observed native overcharge.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-4 repair added an unconditional climbing-price assurance while correctly restoring the strict climbing validator. This separate documentation defect was introduced by the repair.",
        "reference": "file:docs/CONTROLS.md",
        "related_to": []
      },
      "blocking_rationale": "The owner authorized the level-order allowance and requires truthful player-facing movement accounting. The new assurance exceeds the product's actual guarantee.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The player guidance accurately describes the authorized level-order stopping allowance without promising exact payment for every possible climb.",
      "id": "R4-F1",
      "location": {
        "file": "docs/CONTROLS.md",
        "line": 264
      },
      "priority": "P2",
      "requested_correction": "Remove the unconditional climbing-price guarantee or qualify it by the available remaining extra and the observed scope. Keep the climbing validator strict and the unsupported walker equivalence out of the documentation.",
      "requested_evidence": "Show that the revised wording agrees with the existing ProgressCharge residual and holdback behavior, including a climb whose extra is smaller than the stopping overrun.",
      "title": "The revised controls promise exact payment for every climbing order",
      "trigger": "A player makes a shallow continuous climb whose available extra charge is smaller than the final walking overrun."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F10",
      "rationale": "The decisive damaging hit now carries its own combat and course-stage observations. The Stop check requires the identified first move to be running and held for landing at Stop, its termination short of the target and progress by a distinct second move. Negative fixtures passed. The older readings are qualified and the two s17-r4a readings contain the new witnesses. The exhausted knock-out and fallen-hit cases remain blocked."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F11",
      "rationale": "The 137/109 reconciliation, additional touchdown failure, 16 Q4 cases, price-gap direction and moving-climb measurements are verified. Named historical skipped checks are still missing, and the two moving-climb rows report zero despite the frozen verifier's early throw."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F12",
      "rationale": "The revised handoff inventory establishes much more of the required content and explains R32 and the party-AI omission. It still leaves the independent R43 lifecycle-matrix offline-test requirement undisposed of and retains a practice entry the page says can now leave."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The new property uses production planner stages, but reuses an ideal height interpolation for the recheck. The corrected evidence withdraws the unsupported before figures without replacing the explicitly required comparison or giving the exploration hold-counter deltas."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F4",
      "rationale": "Walker command identity, starting range and direction coverage are improved. Compared clicks can still pass without a matching command or an attributable legal approach, and the new wrong-command fixture also changes the cast count."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F5",
      "rationale": "The path endpoints, forced paths, stale clears, per-direction totals and displayed-path observation are substantially improved. The newer ended-turn observation explains the movement discrepancy, but the evidence still does not establish action consumption for unused commands on the initiating turn."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F6",
      "rationale": "The corrected step predicate rejects zero/zero and requires meaningful intended casts with the correct Flight states. The existing FA reading is unshown under it and CotW still has a permitted attempt that the combined scenario prevented the developer from using."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "The harness now avoids a second click following a commitment, but its price and accounting sources are already cleared or sampled too late. The new tests exercise individual Core decisions without driving both adapters and observing the required outcomes. The live-owner native attempts remain properly blocked."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F8",
      "rationale": "The older arch readings are correctly reclassified and the lockout's direct control is labelled. Direct Select calls remain earlier in the arch path, invalidating the new claim that the credited selection came from the game alone."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F9",
      "rationale": "The records identify the common pre-loader failure and the same-commit retries, retain the unexplained stack disparity as a bounded infrastructure limitation, and distinguish the Ctrl recovery observation from the unproven party-AI hypothesis. The two subsequent blocks are documented without claiming that a zero-trigger run proves the cause or authorizing a third attempt."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "FlightAim saves the eligible timestamp and complete held terms before the redraw and passes that saved timestamp to NoteHeld. It no longer dereferences the mutable offer timestamp after a refusal clears it. The snapshot regression tests passed. The broader adapter evidence remains tracked under R2-F7."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F2",
      "rationale": "The inTime climbing return again uses the original 0.001 m paid-above-quote boundary. The negative fixture rejects a 0.01 m overcharge, while the level reversal uses the product stopping allowance. The separate newly introduced player-facing assurance is recorded under R4-F1."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F3",
      "rationale": "The contradictory flight-source requirement and direct ground-handler path are removed. Arrival and bent-route fixtures passed. The revised measurement still cannot identify the stopping frame as the source of the excess debit. Both native blockers are correctly retained."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F4",
      "rationale": "The launcher now checks directory ownership and writes the journal before creating any run directory. Unstaged cleanup checks copy state, launch evidence and the recorded baseline before issuing a receipt. The controller's disposable fixtures covered profile and backup failures, existing evidence and contradictory staging or launch evidence. The strict preflight remains in place."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F5",
      "rationale": "The new pilot, height, turn and movement observations at dispatch are useful. ActiveFlightSource identifies a valid available source, while the actual bound buff is separately accessible and never checked by this scenario. The amended binding prerequisite remains open."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F6",
      "rationale": "The reported balances and settlement shares reconcile to rounding and the unsupported slant explanation is withdrawn. Confirmed progress and separately paid walk remain absent from the publication. The conclusion that the untaken debit followed expiry relies on an execution order the page expressly says was unrecorded."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r04-ef2989",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair fixes the held-offer timestamp exception, restores the level-only Q4 validator scope, closes the launcher journal creation gap and strengthens lifecycle event witnesses. The frozen gate totals now reconcile. The published evidence continues to support owner items 1, 2 and 10 within their measured scope. Items 3\u20139 remain open, including the distinct mixed-party shortfall of up to 3.29 m and inability to acquire a moving controller route.",
    "pending_later_phase_work": [
      "S17-2 saves and the guarded save-trial expansion.",
      "S17-3 disable and recovery qualification cells.",
      "S17-4 controller qualification, including the intended back-room target, independent cursor error, crossing and final error."
    ],
    "remaining_owner_review": [
      "Visual judgment of marker appearance and lifetime, flight pose, glide and bounce, font readability and physical input feel.",
      "Hands-on checks that remain genuinely undrivable after the bounded lab attempts, with the corrected practice-sheet instructions and expected outcomes.",
      "The owner's eventual product and release decisions. R29(b) and Q4(b) have already been decided."
    ],
    "scope_reviewed": "Round-4 correction of all 16 pending findings for Stages 1\u20133 and Stage 4 items 1\u20133. Inspected the repair and affected mouse and pad confirmation, command handoff, route forecast, settlement, source selection and binding, player pointer, attack approach and cast counters, passage selection, lockout, lifecycle, walker verdict, launcher recovery and preflight paths. Checked the historical three-pass table, correction blocks, handoff inventory and controller gate against the effective mission and amendments.",
    "unresolved_questions": [
      "The original R44 refusal location, the FA-only launch disparity and the exact Ctrl recovery trigger remain unestablished. The earlier s17-r2a prose says six launch failures while its table and final disposition show seven.",
      "The source of the initial outward movement after a native reversal, the remaining geometric discrepancy and the ordering of untaken expiry and debit are unresolved.",
      "The cause of the direction-zero unused attack, the disabled-walker stopping-frame equivalence and live-owner pending-click behavior remain unshown by native evidence."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
