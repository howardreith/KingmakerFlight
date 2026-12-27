<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r05-review part=1/2 sha256=d6225bcce6ea25ca4356de2909dc67e79f7993f6860749bf435870ce05fecdbc -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 5 — candidate `17f51da094`

**Decision:** `changes_required` — Six repairs are verified. Six findings remain open. The attack and walker controls can still certify incorrect outcomes, the pending-click tests miss the adapter behavior required by the owner, and the R44, R45 and R50 evidence remains incomplete.

Continuation for Claude

Preserve the three frozen passes and their corrected verdict reconciliation. Complete the R44 recheck property and comparable quote-cost measurement. Make the attack comparison distinguish a completed approach from a stationary unused command, and recover the initiating-turn action outcomes from the retained Call of the Wild records. Exercise both confirmation adapters through their actual decision sequences and correct the return timer's stale target. Require a positive excess attributable to the walker stopping frame. Reconcile the lifecycle-rule and practice-sheet dispositions with the current evidence.

Use retained evidence and deterministic tests first. Respect the two-attempt limit, including the blocked walker, pending-click, moving-pad and exhausted attack cases. Keep the strict climbing and held-movement checks, the isolated lab guard, the private handoff boundary, R29(b) and Q4(b). Preserve the frozen owner-item statuses and identify newer results by commit. S17-2, S17-3 and S17-4 remain later work.

#### Findings

**R2-F3** · P2 · evidence_gap · blocks readiness — The R44 property bypasses written height and the routed cost baseline remains missing
- Location: `tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs:271`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:236-246; origin: new_evidence (The new forecast property and recovered sampling records resolve previous omissions, but inspection of the new property reveals that its written-height input has no effect in the tested branch. The new publication confirms that the required quote-cost baseline remains absent.)
- Consequence: The property can pass while a descending flyer reaches the first recheck station above the modeled height. The owner also lacks the requested comparison of the cost of obtaining a routed quote.
- Evidence: HeadroomSamplingTests.cs:128,177-189,248-273, Trajectory.cs:231-234, FlightAim.cs:2592-2599 and 3118-3145, and FloorProbe.cs:478-492 show the difference at the starting station. FREEZE-2.md:232-246 supplies routed timings only after R44 and distinguishes the exploration preview from a routed sweep. Its arch diagnosis at 401-405 documents the relevance of lagging height.
- Trigger: A descending leg advances before its next height write and rechecks the route from the higher altitude actually written on the previous frame.
- Expected: The Core property uses the actual written height at the current station and the remaining-leg forecast thereafter, with the appropriate stage boundaries. Comparable measurements establish the routed quote cost on both sides of the change.
- Actual: The restored cap counts and zero exploration deltas answer substantial parts of R44. The new planned-course test computes a lagging written height, but Sweep calls forecast at the origin too. On the observed, height-controlled leg used here, Trajectory.Forecast ignores written and returns the height at current progress. Production checks the starting station at body.NativeHeight before writing that progress's height. The straight-order test still reuses its ideal quote interpolation. The evidence also explicitly lacks any pre-R44 routed quote count or timing.
- Why it blocks / does not: R44 explicitly requires accepted orders to survive their own remaining-route rechecks and directs that the quote's cost be reported before and after.
- Requested correction: Model the production starting-station inspection and subsequent forecast for accepted straight and planned orders. Include a case that distinguishes written height from current-progress height. Recover a comparable routed cost baseline or obtain a controlled comparison with equivalent instrumentation within the permitted lab scope. Preserve the historical refusal-location limitation and the recovered cap and exploration readings.
- Requested evidence: Show the corrected property passing for uneven floors, near-end and mid-route sills and accepted climb-backs. Supply commit-bound comparable route lengths, quote counts and elapsed quote costs, with the existing cap/fine counts and exploration deltas.

**R2-F4** · P1 · defect · blocks readiness — An unused direction still passes when the flyer makes no approach
- Location: `tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:305`; acceptance: R45, R47, Pro 2
- Basis: `requirement` — exit:1,exit:2,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:787-791; origin: new_evidence (The new targeted publication credits a lawful approach in every compared click. Following that claim through the repaired predicate exposes the remaining false pass for a genuine negative control.)
- Consequence: An airborne approach can fail completely in an unused walker direction while the full comparison still passes, masking a player-facing failure in an explicitly required direction.
- Evidence: QualifyAttackRepeatScenario.cs:305-308 and AttackComparison.cs:63-68,81-98,126-131. FREEZE-2.md:562,567,587,592 provides the genuine unused approach. Evaluating the repaired predicates with four positive directions and four stationary unused clicks in direction 0 yields zero short comparisons. AttackComparisonTests supplies ApproachValid as a flag and does not catch the distance calculation.
- Trigger: The walker reaches the approach radius but does not cast in one direction. The flyer receives the intended command in that direction, stops immediately and casts nothing while the other directions succeed.
- Expected: A matching unused command must show the applicable approach outcome. A flyer that stays at its out-of-range starting position cannot match a walker that approached the target to the legal radius.
- Actual: The repaired comparison checks command identity and Flight state. For a click without an intended cast, ApproachValid nevertheless accepts any final distance up to the starting distance plus 0.5 m, provided the farthest distance stays within another broad bound. The reference retains only cast booleans. In the published unused direction the walker approaches from 16.00 m to 10.14 m. A flyer with the intended command that remains at 16.00 m and casts nothing satisfies both the approach predicate and Compare in that direction.
- Why it blocks / does not: OWNER AMENDMENT 1 requires the actual approach and cast outcome to be compared for every expected direction and repeat.
- Requested correction: Carry the observed approach result into the reference and comparison, or enforce an equivalent valid approach condition for unused clicks. Preserve the distinction between incomplete input, a valid unused command, a failed approach and an intended successful cast.
- Requested evidence: Exercise the actual distance-to-verdict calculation with a walker that approaches but does not cast, a stationary flyer, a flyer stopping short and a genuine matching unused approach. Reassess retained direction records under the corrected rule without reopening exhausted attack cells.

**R2-F5** · P2 · evidence_gap · blocks readiness — Call of the Wild action consumption remains unestablished for unused clicks
- Location: `docs/evidence/s17/FREEZE-2.md:787`; acceptance: R45, R47, Pro 2
- Basis: `required_evidence` — exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:787-791; origin: new_evidence (The new action-consumption witness resolves the Flight-alone side. The new Call of the Wild setup failure leaves the original two-stack publication requirement incomplete, with earlier applicable records still undisposed of.)
- Consequence: The owner still cannot tell whether the unused Call of the Wild walker and flyer commands spent an action on their initiating turn. A value read from an ended turn can be misleading.
- Evidence: FREEZE-2.md:587-596,617-629,736,749-753,787-790. The f600a1b version of QualifyAttackRepeatScenario records the before/after and turn fields. The new watch at QualifyAttackRepeatScenario.cs:403-439 is a stronger witness, but only one stack has a published attributable result.
- Trigger: The Call of the Wild approach finishes without a cast and action availability is queried after the acting turn may have ended.
- Expected: The publication distinguishes action consumption on the initiating turn from availability observed after that turn ended for both participants and stacks.
- Actual: The new event-time action watch establishes consumption on the initiating turn for the published Flight-alone run. The new Call of the Wild run has an obscured walker reference and supplies no corresponding action outcomes. The earlier complete Call of the Wild run 20261226T121520Z recorded standardBefore, standardAfter and sameTurnAfter, but the publication discusses turn identity only for the high flyer's casting directions. The older full table lacks the walker's before-action and turn identity.
- Why it blocks / does not: R45 explicitly requires whether the action was spent for the flyer and disabled walker in one run per stack.
- Requested correction: Read the retained complete Call of the Wild record and publish the action observations and initiating-turn identity by direction, especially direction 0. Identify any genuinely unobservable outcomes explicitly. Preserve the later obscured-reference failure and the corrected interpretation of ended-turn movement.
- Requested evidence: Provide the retained before/after and same-turn values for the walker and flyer, with an event-time witness where available and an explicit limitation where the turn ended first. Use only independently permitted attempts if further observation is necessary.

**R2-F7** · P1 · evidence_gap · blocks readiness — The confirmation tests still bypass both adapters and the return timer reads a stale target
- Location: `tools/RuntimeHarness/RedirectScenario.cs:161`; acceptance: R46, Pro 1
- Basis: `required_evidence` — exit:1,amendment:1,evidence:source:src/KingmakerFlight/Native/FlightDestinations.cs:437,evidence:source:src/KingmakerFlight/Native/FlightPadDestinations.cs:139; origin: new_evidence (The new shared decision and its callers address the eligibility question, but their tests still omit the two adapter paths. The replacement rendering witness retains the original timing gap through a stale edit target.)
- Consequence: A dropped pad press, an incorrectly approved changed risk or a duplicate action can escape the tests. The timer can report a timeout or delay a return click even when the edited preview became ready promptly.
- Evidence: HeldOfferTests.cs:107-159, HeldOffer.cs:31-35, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-464 and FlightAim.cs:941-949,1050-1135 show separate input paths. RedirectScenario.cs:149-178 and 339-364 reads the old target and compares only cost. DestinationScenario.cs:24-28,53-57 and AimScenario.cs:375-378 establish when input is sent. DirectTurnScenario.cs:177-188 runs the pending sample with the pilot off. The published attempts had no live owner at the press.
- Trigger: A player presses during the second searching frame as the route callback crosses the press, or a native return changes its requested height immediately before the preview timer starts.
- Expected: Both production input paths consume one fresh confirmation against the rendered terms, independently of callback ordering. The timer identifies the first allowed rendering of the actual edited request.
- Actual: The new test loops over a padAdapter flag that changes only the assertion text. Both iterations call the same PressDecision.Of and HeldOffer.Take functions. The separate approval test constructs AimApproval manually. Neither drives the adapter sequence from callback through confirmation and observable effects. The native pending verdict compares committed cost alone when deciding whether fresh approval was needed. Its timing witness also reads product.AimTarget immediately after assigning input.Y, before DestinationSample.Send delivers that edit in Update. It can wait for the old target and miss the allowed redraw of the requested height.
- Why it blocks / does not: OWNER AMENDMENT 1 explicitly requires both adapters, callback ordering and observable approval outcomes. R46 requires an accurate frame-and-seconds measurement after the final input.
- Requested correction: Tie the timing witness to the edited request after its input has been consumed and retain its first allowed rendering. Exercise the production mouse and pad decision sequences with controlled callbacks and observable orders, rolls and debits. Include changed risk in the approval outcome, in addition to price. Preserve the new committed-term capture and before-press baselines.
- Requested evidence: Demonstrate both adapter paths with callbacks immediately before and after the press, the second pending frame, both sides of 0.5 seconds, equal/better price, higher price, changed risk, refusal, edit, Stop, timeout and held-button repetition. Include a height-edit timing case that rejects the previous target. Keep exhausted native attempts blocked.

**R3-F3** · P2 · defect · blocks readiness — The repaired walker control accepts a stopping overrun with zero net excess
- Location: `scripts/runtime/FlightLab.Common.ps1:4014`; acceptance: Q4, Rule 7
- Basis: `regression` — file:scripts/runtime/FlightLab.Common.ps1; origin: repair_regression (The new frame-split validator improves sampling but removes the previously enforced positive net excess. That change introduces a concrete zero-overrun false pass in the same unresolved Q4 control.)
- Consequence: A delayed ordinary movement debit or a later unrelated debit can be certified as the walker's stopping overrun even when the walker paid exactly its path cost.
- Evidence: WalkerStopScenario.cs:105-122,144-146 and FlightLab.Common.ps1:4007-4016. The repair removes the previous overPath > .005 condition from both gates. The zero-excess split satisfies the revised arithmetic with the other two moves charged exactly at their path lengths. Test-RuntimeLab.ps1:3989-4011 lacks this case.
- Trigger: A small portion of the ordinary route debit becomes visible immediately after the last observed movement, while total movement charged equals the measured path.
- Expected: At least one qualifying move shows a positive net excess attributable to its observed stop, with earlier movement accounted for and later unrelated debit excluded.
- Actual: The repair records 3D path and debit samples, but replaces the positive overPath requirement with stopDebit greater than 0.005 m and permits a 0.02 m discrepancy in moving debit. A 2.00 m path charged exactly 2.00 m, split into 1.99 m while moving and 0.01 m afterward, now qualifies. The harness also assigns every debit after the last displacement through the settling interval to the stopping frame.
- Why it blocks / does not: Q4(b) requires a walker observation supporting the stopping-frame explanation. The control must establish that a stopping charge actually exceeded route cost before it can support that claim.
- Requested correction: Require a positive charge over the measured path on the same move as the stopping-frame witness in both validators. Distinguish the actual stop from a delayed route debit or a charge later in the settling interval. Keep the two native blockers and omit walker equivalence until established.
- Requested evidence: Add fixtures rejecting an exactly paid path with a delayed final debit and a later unrelated debit, alongside a positive attributable stopping overrun and the existing dispatch, terrain and early-excess cases. No additional attempt at the exhausted native control is requested.

**R2-F12** · P2 · evidence_gap · blocks readiness — The lifecycle-test disposition contradicts the matrix and the handoff's own coverage claims
- Location: `docs/evidence/s17/FREEZE-2.md:844`; acceptance: R50, Stage 4 item 1, What Howie should find 1-5
- Basis: `required_evidence` — exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:839-845,evidence:source:docs/evidence/s17/FREEZE-2.md:819-822; origin: new_evidence (The newly regenerated inventory resolves the sill and adds genuine rule coverage, but its new blanket explanation conflicts with the referenced matrix and its own adjacent disposition. The new Wings arch readings also narrow the remaining practice scope.)
- Consequence: The owner cannot determine which lifecycle rules have offline coverage, why remaining rule tests were omitted, or which arch variant still needs a hand check.
- Evidence: FREEZE-2.md:779-783,813,819-822,839-850 conflicts with LIFECYCLE-MATRIX.md:44-55. FlightApi.cs:93-99, FlightPilot.cs:174-181 and PointTeleports.cs:58-81 demonstrate actual Flight-owned lifecycle behavior. The new WingHitRules test and existing HeightChangeEnds tests substantiate the positive coverage entry.
- Trigger: The owner consults the R50 and practice inventory to identify remaining lifecycle tests and hands-on checks.
- Expected: The handoff consistently identifies the offline-tested lifecycle rules, remaining Flight-owned rules and specific omission reasons. The practice sheet distinguishes the still-unshown spell arch from the successful Wings readings.
- Actual: The refreshed handoff extract identifies offline tests for the two 40b31b8 rules and then says both rules have no offline test. It categorizes gaps 2 and 4 through 9 as game hypotheses without a Flight rule. The matrix explicitly describes Flight's disable/lockout behavior, teleport-pin lifetime and handled passage or height-change transitions among those gaps. The practice inventory also continues to describe the arch generically as blocked after the corrected Wings cell passed on both stacks.
- Why it blocks / does not: R50 requires each outstanding item to be completed or given a reason in the handoff. The owner practice sheet is limited to attempted checks the lab could not drive.
- Requested correction: Reconcile the contradictory 40b31b8 statements. Give an accurate coverage or omission disposition for the remaining Flight-owned rule groups, distinguishing them from engine hypotheses and later native qualification. Update the arch practice entry to reflect the remaining spell limitation and regenerate the sanitized inventory as appropriate.
- Requested evidence: Provide a consistent content-bound handoff extract or receipt covering the R43 rule dispositions and revised practice scope, retaining the frozen package identity and private evidence boundary. The deferred S17-3 native cells remain later work.

#### Prior finding assessments

- **R2-F11** — `fix_verified` — The keyed K01-K37 execution order and five skipped-check lists now account for all 24 reversal IDs. The two historical moving-climb failures identify the 13 skipped checks. The frozen and current replays are separated, and the 137/109 totals reconcile with the touchdown failure.
- **R2-F12** — `fix_rejected` — The revised inventory removes the sill from the numbered practice checks and establishes genuine offline coverage for the AI-command and fallen-wing rules. Its contradictory coverage statements and inaccurate disposition of other Flight-owned lifecycle rules still leave R50 incomplete. The corrected Wings arch readings also narrow the remaining hand-check scope.
- **R2-F3** — `fix_rejected` — The restored 16-run baseline for cap sampling, 31 exploration counter readings and accepted climb-back population are credited. The new property still bypasses the written starting altitude in production rechecks, and the required comparable routed quote-cost baseline is absent.
- **R2-F4** — `fix_rejected` — Command identity, expected Flight state, positive comparisons and successful-cast range checks are improved. An unused walker direction still permits a flyer that makes no approach to pass the comparison.
- **R2-F5** — `fix_rejected` — The new action watch and Flight-alone reading establish consumption on the initiating turn. The Call of the Wild reference was unshown in that block. Its earlier complete record's action and turn observations remain unpublished for the unused commands.
- **R2-F6** — `fix_verified` — The isolated step scenario skips the exhausted moving, spent and weapon cells. It requires the actual step, correct Flight states, an airborne flyer, pointer target, in-range enemy, one intended cast each and no subsequent approach. The published 7504bf49 readings pass on both stacks.
- **R2-F7** — `fix_rejected` — Recording committed terms and starting accounting before the press fixes the disposable-preview and baseline defects. The new test still executes the same helper twice without driving the adapters. The revised timer samples the target before the height edit is sent, and the pending verdict still omits changed-risk approval.
- **R2-F8** — `fix_verified` — The corrected arch path clears prior selection, requires the game or pointer to select the flyer, and checks the actor, turn and handler at the order and confirmation presses. The earlier Call of the Wild spell credit is withdrawn. The new Wings readings pass on both stacks and the spell remains explicitly unshown.
- **R3-F3** — `fix_rejected` — The press observation, 3D path and frame-level debit split improve the control. Both validators now accept a delayed 0.01 m debit on an exactly paid 2.00 m path, so the required stopping overrun remains unproven. The native blockers are correctly retained.
- **R3-F5** — `fix_verified` — The sill cell now verifies the current flight's token, bound source, owner and active membership at the turn, order and any confirmation. The mismatch test rejects an available source differing from the bound source. Both targeted stack readings report the active BuffWingsDraconicRed binding.
- **R3-F6** — `fix_verified` — The publication now reports confirmed progress and written change, arrival walk, bends and residual for all four measured inTime settlements. It distinguishes the observed late sequence from the unrecorded untaken ordering, qualifies the resumed-frame explanation as a hypothesis and preserves the strict debit failure.
- **R4-F1** — `fix_verified` — The player wording now limits absorption to the remaining climb charge and acknowledges a residual on a very small climb. The test covers a 0.02 m climb with a 0.08 m overrun and a larger climb that absorbs it. The climbing validator remains strict and the unsupported walker equivalence stays out of the documentation.

#### Evidence assessment

- **Inspected:** The mission, all three owner amendments, applicable repository instructions, developer report, transcript guide, prior findings ledger, changed-file inventory and gate evidence.; The frozen and targeted evidence in docs/evidence/s17/FREEZE-2.md, the lifecycle matrix, player controls and the handoff inventory.; The product and harness changes for confirmation eligibility, committed terms, rendered offers, attack comparison and action observation, isolated five-foot steps, arch selection, sill source binding, walker accounting and wing-hit rules.
- **Executed verification:** Confirmed the detached HEAD and both controller-provided mission hashes. Inspected the 27-file repair diff from c5f849179e5d6d0c47402036d848f2b987386cc5 to the candidate and confirmed that only FREEZE-2.md changed after 7504bf49.; Verified the controller's candidate-bound scripts/Test.ps1 receipt, run 9d6dd3c52236481ca25a5d29e3d19111, exit code 0, and matched the recorded log SHA-256. The log reports 848 behavior tests, 7 build checks and 113 runtime-lab self-tests passing.; Recounted 260 distinct published frozen launch IDs, including 14 retries and 246 completed readings. Reconciled the harness totals of 157 passed, 65 failed and 24 unshown with the gate totals of 137 passed and 109 failed.; Checked the 24 reversal IDs and their first-failure groups against the frozen verifier's execution order, including the two moving-climb failures and the separate missing-touchdown verdict.; Evaluated the repaired attack and walker predicates with small independent arithmetic examples. A stationary unused direction produced zero short comparisons across 20 clicks. A three-move walker example with zero net excess satisfied the new debit split and positive-stop conditions.
- **Source inspection only:** Traced the running-leg recheck through FlightAim.FollowGlide, CheckRemaining, FloorProbe.Route and Trajectory.Forecast, and compared it with the Core property tests.; Traced input dispatch through FlightPadDestinations, FlightDestinations, FlightAim, HeldOffer, PadDestinationInput and the harness input injector. Inspected the pending-order and delayed-callback accounting paths.; Inspected attack command attribution, per-direction comparison, the action watch, native pointer dispatch and the five-foot-step gates, together with the C# and PowerShell walker validators and their fixtures.; Inspected the source binding, selection and confirmation checks, wing-hit and lifecycle reset paths, and the small-climb residual test. These inspections do not independently establish game behavior.
- **Required gaps:** R44 needs a recheck property that models the actual written starting altitude and a comparable pre/post routed quote-cost observation.; R45 still needs a meaningful approach comparison in unused directions and attributable action outcomes for the Call of the Wild reference and flyer.; R46 still needs the required adapter-level callback and approval sequences and a valid timing witness for the edited return.; The Q4 walker predicate must exclude a delayed debit with no net overrun.; The R50 handoff needs an accurate lifecycle-rule disposition and practice inventory consistent with the latest readings.
- **Limitations:** The review sandbox is read-only. I did not run a build, the game, a runtime workflow or a private verifier.; The foreground developer transcript is withheld. The supplied controller receipt verifies the offline gate. Native results were assessed through the sanitized published observations and their corresponding source, without access to the private run folders or raw game logs.; The private handoff and practice sheet were unavailable for direct inspection. Their published hashes and content inventory establish the submitted description, subject to the inconsistencies reported below.; The original R44 refusal location and historical pre-R44 quote timing were never recorded. The exhausted native cases remain bounded limitations.

#### Summary

- **Delivered behavior:** The offline gate passes at the candidate. The frozen record accounts for all 246 completed scenario runs and explicitly identifies the downstream readings lost to failed setups. The repaired targeted cells establish the isolated five-foot step, Wings arch selection and pilot-on sill binding on both stacks. The historical reversal reconciliation, settlement qualification and climbing-price wording are improved. Frozen owner items 1, 2 and 10 retain their measured scope, with items 3-9 open. The moving controller preview failure and mixed-party shortfall of up to 3.29 m remain distinct.
- **Scope reviewed:** Round-5 repairs to the twelve pending findings, their affected callers and evidence. Adjacent paths inspected include trajectory forecasting and the native starting-station sweep, pointer injection and preview rendering, mouse and pad confirmation, order commitment and movement accounting, attack control setup and command attribution, five-foot-step dispatch, arch selection, bound sill sources, lifecycle reset paths, the frozen and current verdict rules, and the private-handoff inventory. R29(b) follows OWNER AMENDMENT 3 and Q4(b) follows OWNER AMENDMENT 2 as retained by amendment 3.
- **Pending later-phase work:** S17-2 guarded save trials and qualification.; S17-3 disable and recovery cells, including the lockout and teleport-pin coverage.; S17-4 controller qualification.
- **Unresolved questions:** The exact original sill refusal location cannot be recovered from its historical record.; The timing of the untaken debit relative to expiry remains unobserved. The strict failure remains in force.; The blocked walker observation has not established native stopping-frame equivalence. The moving and spent attack failures also retain unresolved attribution.
- **Remaining owner review:** Visual acceptance of marker appearance, lifetime and glide behavior.; Hands-on checks for genuinely undrivable cases on the owner's setup, including the remaining spell arch and physical controller behavior.; Any owner playtest results that supersede the lab readings, and the eventual release decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: revision 3, sha256 `91e9e7a43c84cf088e6785995b4534be636c4dab7245d308bf6c5481132932ef`.

Codex CLI `0.179.0`, thread `01a2b2b0-595d-7f40-85bf-1a7cbcf9d4d6`, duration 692.5s, response sha256 `b3bd369eaa077c9fc30594ea8498de97104dbff87d44e253c417d2a3c38b21a0`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r05-1cb7cb`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "17f51da0945a46d787bf1716e2e0ba80e98b5d0a",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "Six repairs are verified. Six findings remain open. The attack and walker controls can still certify incorrect outcomes, the pending-click tests miss the adapter behavior required by the owner, and the R44, R45 and R50 evidence remains incomplete.\n\nContinuation for Claude\n\nPreserve the three frozen passes and their corrected verdict reconciliation. Complete the R44 recheck property and comparable quote-cost measurement. Make the attack comparison distinguish a completed approach from a stationary unused command, and recover the initiating-turn action outcomes from the retained Call of the Wild records. Exercise both confirmation adapters through their actual decision sequences and correct the return timer's stale target. Require a positive excess attributable to the walker stopping frame. Reconcile the lifecycle-rule and practice-sheet dispositions with the current evidence.\n\nUse retained evidence and deterministic tests first. Respect the two-attempt limit, including the blocked walker, pending-click, moving-pad and exhausted attack cases. Keep the strict climbing and held-movement checks, the isolated lab guard, the private handoff boundary, R29(b) and Q4(b). Preserve the frozen owner-item statuses and identify newer results by commit. S17-2, S17-3 and S17-4 remain later work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD and both controller-provided mission hashes. Inspected the 27-file repair diff from c5f849179e5d6d0c47402036d848f2b987386cc5 to the candidate and confirmed that only FREEZE-2.md changed after 7504bf49.",
      "Verified the controller's candidate-bound scripts/Test.ps1 receipt, run 9d6dd3c52236481ca25a5d29e3d19111, exit code 0, and matched the recorded log SHA-256. The log reports 848 behavior tests, 7 build checks and 113 runtime-lab self-tests passing.",
      "Recounted 260 distinct published frozen launch IDs, including 14 retries and 246 completed readings. Reconciled the harness totals of 157 passed, 65 failed and 24 unshown with the gate totals of 137 passed and 109 failed.",
      "Checked the 24 reversal IDs and their first-failure groups against the frozen verifier's execution order, including the two moving-climb failures and the separate missing-touchdown verdict.",
      "Evaluated the repaired attack and walker predicates with small independent arithmetic examples. A stationary unused direction produced zero short comparisons across 20 clicks. A three-move walker example with zero net excess satisfied the new debit split and positive-stop conditions."
    ],
    "inspected": [
      "The mission, all three owner amendments, applicable repository instructions, developer report, transcript guide, prior findings ledger, changed-file inventory and gate evidence.",
      "The frozen and targeted evidence in docs/evidence/s17/FREEZE-2.md, the lifecycle matrix, player controls and the handoff inventory.",
      "The product and harness changes for confirmation eligibility, committed terms, rendered offers, attack comparison and action observation, isolated five-foot steps, arch selection, sill source binding, walker accounting and wing-hit rules."
    ],
    "limitations": [
      "The review sandbox is read-only. I did not run a build, the game, a runtime workflow or a private verifier.",
      "The foreground developer transcript is withheld. The supplied controller receipt verifies the offline gate. Native results were assessed through the sanitized published observations and their corresponding source, without access to the private run folders or raw game logs.",
      "The private handoff and practice sheet were unavailable for direct inspection. Their published hashes and content inventory establish the submitted description, subject to the inconsistencies reported below.",
      "The original R44 refusal location and historical pre-R44 quote timing were never recorded. The exhausted native cases remain bounded limitations."
    ],
    "required_gaps": [
      "R44 needs a recheck property that models the actual written starting altitude and a comparable pre/post routed quote-cost observation.",
      "R45 still needs a meaningful approach comparison in unused directions and attributable action outcomes for the Call of the Wild reference and flyer.",
      "R46 still needs the required adapter-level callback and approval sequences and a valid timing witness for the edited return.",
      "The Q4 walker predicate must exclude a delayed debit with no net overrun.",
      "The R50 handoff needs an accurate lifecycle-rule disposition and practice inventory consistent with the latest readings."
    ],
    "source_inspection_only": [
      "Traced the running-leg recheck through FlightAim.FollowGlide, CheckRemaining, FloorProbe.Route and Trajectory.Forecast, and compared it with the Core property tests.",
      "Traced input dispatch through FlightPadDestinations, FlightDestinations, FlightAim, HeldOffer, PadDestinationInput and the harness input injector. Inspected the pending-order and delayed-callback accounting paths.",
      "Inspected attack command attribution, per-direction comparison, the action watch, native pointer dispatch and the five-foot-step gates, together with the C# and PowerShell walker validators and their fixtures.",
      "Inspected the source binding, selection and confirmation checks, wing-hit and lifecycle reset paths, and the small-climb residual test. These inspections do not independently establish game behavior."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The restored cap counts and zero exploration deltas answer substantial parts of R44. The new planned-course test computes a lagging written height, but Sweep calls forecast at the origin too. On the observed, height-controlled leg used here, Trajectory.Forecast ignores written and returns the height at current progress. Production checks the starting station at body.NativeHeight before writing that progress's height. The straight-order test still reuses its ideal quote interpolation. The evidence also explicitly lacks any pre-R44 routed quote count or timing.",
      "basis": {
        "consequence": "The property can pass while a descending flyer reaches the first recheck station above the modeled height. The owner also lacks the requested comparison of the cost of obtaining a routed quote.",
        "evidence": "HeadroomSamplingTests.cs:128,177-189,248-273, Trajectory.cs:231-234, FlightAim.cs:2592-2599 and 3118-3145, and FloorProbe.cs:478-492 show the difference at the starting station. FREEZE-2.md:232-246 supplies routed timings only after R44 and distinguishes the exploration preview from a routed sweep. Its arch diagnosis at 401-405 documents the relevance of lagging height.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new forecast property and recovered sampling records resolve previous omissions, but inspection of the new property reveals that its written-height input has no effect in the tested branch. The new publication confirms that the required quote-cost baseline remains absent.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:236-246",
        "related_to": []
      },
      "blocking_rationale": "R44 explicitly requires accepted orders to survive their own remaining-route rechecks and directs that the quote's cost be reported before and after.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The Core property uses the actual written height at the current station and the remaining-leg forecast thereafter, with the appropriate stage boundaries. Comparable measurements establish the routed quote cost on both sides of the change.",
      "id": "R2-F3",
      "location": {
        "file": "tests/KingmakerFlight.Tests/HeadroomSamplingTests.cs",
        "line": 271
      },
      "priority": "P2",
      "requested_correction": "Model the production starting-station inspection and subsequent forecast for accepted straight and planned orders. Include a case that distinguishes written height from current-progress height. Recover a comparable routed cost baseline or obtain a controlled comparison with equivalent instrumentation within the permitted lab scope. Preserve the historical refusal-location limitation and the recovered cap and exploration readings.",
      "requested_evidence": "Show the corrected property passing for uneven floors, near-end and mid-route sills and accepted climb-backs. Supply commit-bound comparable route lengths, quote counts and elapsed quote costs, with the existing cap/fine counts and exploration deltas.",
      "title": "The R44 property bypasses written height and the routed cost baseline remains missing",
      "trigger": "A descending leg advances before its next height write and rechecks the route from the higher altitude actually written on the previous frame."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The repaired comparison checks command identity and Flight state. For a click without an intended cast, ApproachValid nevertheless accepts any final distance up to the starting distance plus 0.5 m, provided the farthest distance stays within another broad bound. The reference retains only cast booleans. In the published unused direction the walker approaches from 16.00 m to 10.14 m. A flyer with the intended command that remains at 16.00 m and casts nothing satisfies both the approach predicate and Compare in that direction.",
      "basis": {
        "consequence": "An airborne approach can fail completely in an unused walker direction while the full comparison still passes, masking a player-facing failure in an explicitly required direction.",
        "evidence": "QualifyAttackRepeatScenario.cs:305-308 and AttackComparison.cs:63-68,81-98,126-131. FREEZE-2.md:562,567,587,592 provides the genuine unused approach. Evaluating the repaired predicates with four positive directions and four stationary unused clicks in direction 0 yields zero short comparisons. AttackComparisonTests supplies ApproachValid as a flag and does not catch the distance calculation.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new targeted publication credits a lawful approach in every compared click. Following that claim through the repaired predicate exposes the remaining false pass for a genuine negative control.",
        "reference": "exit:1,exit:2,amendment:1,evidence:source:docs/evidence/s17/FREEZE-2.md:787-791",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 requires the actual approach and cast outcome to be compared for every expected direction and repeat.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A matching unused command must show the applicable approach outcome. A flyer that stays at its out-of-range starting position cannot match a walker that approached the target to the legal radius.",
      "id": "R2-F4",
      "location": {
        "file": "tools/RuntimeHarness/QualifyAttackRepeatScenario.cs",
        "line": 305
      },
      "priority": "P1",
      "requested_correction": "Carry the observed approach result into the reference and comparison, or enforce an equivalent valid approach condition for unused clicks. Preserve the distinction between incomplete input, a valid unused command, a failed approach and an intended successful cast.",
      "requested_evidence": "Exercise the actual distance-to-verdict calculation with a walker that approaches but does not cast, a stationary flyer, a flyer stopping short and a genuine matching unused approach. Reassess retained direction records under the corrected rule without reopening exhausted attack cells.",
      "title": "An unused direction still passes when the flyer makes no approach",
      "trigger": "The walker reaches the approach radius but does not cast in one direction. The flyer receives the intended command in that direction, stops immediately and casts nothing while the other directions succeed."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47",
        "Pro 2"
      ],
      "actual": "The new event-time action watch establishes consumption on the initiating turn for the published Flight-alone run. The new Call of the Wild run has an obscured walker reference and supplies no corresponding action outcomes. The earlier complete Call of the Wild run 20261226T121520Z recorded standardBefore, standardAfter and sameTurnAfter, but the publication discusses turn identity only for the high flyer's casting directions. The older full table lacks the walker's before-action and turn identity.",
      "basis": {
        "consequence": "The owner still cannot tell whether the unused Call of the Wild walker and flyer commands spent an action on their initiating turn. A value read from an ended turn can be misleading.",
        "evidence": "FREEZE-2.md:587-596,617-629,736,749-753,787-790. The f600a1b version of QualifyAttackRepeatScenario records the before/after and turn fields. The new watch at QualifyAttackRepeatScenario.cs:403-439 is a stronger witness, but only one stack has a published attributable result.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new action-consumption witness resolves the Flight-alone side. The new Call of the Wild setup failure leaves the original two-stack publication requirement incomplete, with earlier applicable records still undisposed of.",
        "reference": "exit:1,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:787-791",
        "related_to": []
      },
      "blocking_rationale": "R45 explicitly requires whether the action was spent for the flyer and disabled walker in one run per stack.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The publication distinguishes action consumption on the initiating turn from availability observed after that turn ended for both participants and stacks.",
      "id": "R2-F5",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 787
      },
      "priority": "P2",
      "requested_correction": "Read the retained complete Call of the Wild record and publish the action observations and initiating-turn identity by direction, especially direction 0. Identify any genuinely unobservable outcomes explicitly. Preserve the later obscured-reference failure and the corrected interpretation of ended-turn movement.",
      "requested_evidence": "Provide the retained before/after and same-turn values for the walker and flyer, with an event-time witness where available and an explicit limitation where the turn ended first. Use only independently permitted attempts if further observation is necessary.",
      "title": "Call of the Wild action consumption remains unestablished for unused clicks",
      "trigger": "The Call of the Wild approach finishes without a cast and action availability is queried after the acting turn may have ended."
    },
    {
      "acceptance_ids": [
        "R46",
        "Pro 1"
      ],
      "actual": "The new test loops over a padAdapter flag that changes only the assertion text. Both iterations call the same PressDecision.Of and HeldOffer.Take functions. The separate approval test constructs AimApproval manually. Neither drives the adapter sequence from callback through confirmation and observable effects. The native pending verdict compares committed cost alone when deciding whether fresh approval was needed. Its timing witness also reads product.AimTarget immediately after assigning input.Y, before DestinationSample.Send delivers that edit in Update. It can wait for the old target and miss the allowed redraw of the requested height.",
      "basis": {
        "consequence": "A dropped pad press, an incorrectly approved changed risk or a duplicate action can escape the tests. The timer can report a timeout or delay a return click even when the edited preview became ready promptly.",
        "evidence": "HeldOfferTests.cs:107-159, HeldOffer.cs:31-35, FlightPadDestinations.cs:138-139, FlightDestinations.cs:437-464 and FlightAim.cs:941-949,1050-1135 show separate input paths. RedirectScenario.cs:149-178 and 339-364 reads the old target and compares only cost. DestinationScenario.cs:24-28,53-57 and AimScenario.cs:375-378 establish when input is sent. DirectTurnScenario.cs:177-188 runs the pending sample with the pilot off. The published attempts had no live owner at the press.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new shared decision and its callers address the eligibility question, but their tests still omit the two adapter paths. The replacement rendering witness retains the original timing gap through a stale edit target.",
        "reference": "exit:1,amendment:1,evidence:source:src/KingmakerFlight/Native/FlightDestinations.cs:437,evidence:source:src/KingmakerFlight/Native/FlightPadDestinations.cs:139",
        "related_to": []
      },
      "blocking_rationale": "OWNER AMENDMENT 1 explicitly requires both adapters, callback ordering and observable approval outcomes. R46 requires an accurate frame-and-seconds measurement after the final input.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Both production input paths consume one fresh confirmation against the rendered terms, independently of callback ordering. The timer identifies the first allowed rendering of the actual edited request.",
      "id": "R2-F7",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 161
      },
      "priority": "P1",
      "requested_correction": "Tie the timing witness to the edited request after its input has been consumed and retain its first allowed rendering. Exercise the production mouse and pad decision sequences with controlled callbacks and observable orders, rolls and debits. Include changed risk in the approval outcome, in addition to price. Preserve the new committed-term capture and before-press baselines.",
      "requested_evidence": "Demonstrate both adapter paths with callbacks immediately before and after the press, the second pending frame, both sides of 0.5 seconds, equal/better price, higher price, changed risk, refusal, edit, Stop, timeout and held-button repetition. Include a height-edit timing case that rejects the previous target. Keep exhausted native attempts blocked.",
      "title": "The confirmation tests still bypass both adapters and the return timer reads a stale target",
      "trigger": "A player presses during the second searching frame as the route callback crosses the press, or a native return changes its requested height immediately before the preview timer starts."
    },
    {
      "acceptance_ids": [
        "Q4",
        "Rule 7"
      ],
      "actual": "The repair records 3D path and debit samples, but replaces the positive overPath requirement with stopDebit greater than 0.005 m and permits a 0.02 m discrepancy in moving debit. A 2.00 m path charged exactly 2.00 m, split into 1.99 m while moving and 0.01 m afterward, now qualifies. The harness also assigns every debit after the last displacement through the settling interval to the stopping frame.",
      "basis": {
        "consequence": "A delayed ordinary movement debit or a later unrelated debit can be certified as the walker's stopping overrun even when the walker paid exactly its path cost.",
        "evidence": "WalkerStopScenario.cs:105-122,144-146 and FlightLab.Common.ps1:4007-4016. The repair removes the previous overPath > .005 condition from both gates. The zero-excess split satisfies the revised arithmetic with the other two moves charged exactly at their path lengths. Test-RuntimeLab.ps1:3989-4011 lacks this case.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The new frame-split validator improves sampling but removes the previously enforced positive net excess. That change introduces a concrete zero-overrun false pass in the same unresolved Q4 control.",
        "reference": "file:scripts/runtime/FlightLab.Common.ps1",
        "related_to": []
      },
      "blocking_rationale": "Q4(b) requires a walker observation supporting the stopping-frame explanation. The control must establish that a stopping charge actually exceeded route cost before it can support that claim.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "At least one qualifying move shows a positive net excess attributable to its observed stop, with earlier movement accounted for and later unrelated debit excluded.",
      "id": "R3-F3",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 4014
      },
      "priority": "P2",
      "requested_correction": "Require a positive charge over the measured path on the same move as the stopping-frame witness in both validators. Distinguish the actual stop from a delayed route debit or a charge later in the settling interval. Keep the two native blockers and omit walker equivalence until established.",
      "requested_evidence": "Add fixtures rejecting an exactly paid path with a delayed final debit and a later unrelated debit, alongside a positive attributable stopping overrun and the existing dispatch, terrain and early-excess cases. No additional attempt at the exhausted native control is requested.",
      "title": "The repaired walker control accepts a stopping overrun with zero net excess",
      "trigger": "A small portion of the ordinary route debit becomes visible immediately after the last observed movement, while total movement charged equals the measured path."
    },
    {
      "acceptance_ids": [
        "R50",
        "Stage 4 item 1",
        "What Howie should find 1-5"
      ],
      "actual": "The refreshed handoff extract identifies offline tests for the two 40b31b8 rules and then says both rules have no offline test. It categorizes gaps 2 and 4 through 9 as game hypotheses without a Flight rule. The matrix explicitly describes Flight's disable/lockout behavior, teleport-pin lifetime and handled passage or height-change transitions among those gaps. The practice inventory also continues to describe the arch generically as blocked after the corrected Wings cell passed on both stacks.",
      "basis": {
        "consequence": "The owner cannot determine which lifecycle rules have offline coverage, why remaining rule tests were omitted, or which arch variant still needs a hand check.",
        "evidence": "FREEZE-2.md:779-783,813,819-822,839-850 conflicts with LIFECYCLE-MATRIX.md:44-55. FlightApi.cs:93-99, FlightPilot.cs:174-181 and PointTeleports.cs:58-81 demonstrate actual Flight-owned lifecycle behavior. The new WingHitRules test and existing HeightChangeEnds tests substantiate the positive coverage entry.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly regenerated inventory resolves the sill and adds genuine rule coverage, but its new blanket explanation conflicts with the referenced matrix and its own adjacent disposition. The new Wings arch readings also narrow the remaining practice scope.",
        "reference": "exit:3,exit:5,mission,evidence:source:docs/evidence/s17/FREEZE-2.md:839-845,evidence:source:docs/evidence/s17/FREEZE-2.md:819-822",
        "related_to": []
      },
      "blocking_rationale": "R50 requires each outstanding item to be completed or given a reason in the handoff. The owner practice sheet is limited to attempted checks the lab could not drive.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The handoff consistently identifies the offline-tested lifecycle rules, remaining Flight-owned rules and specific omission reasons. The practice sheet distinguishes the still-unshown spell arch from the successful Wings readings.",
      "id": "R2-F12",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 844
      },
      "priority": "P2",
      "requested_correction": "Reconcile the contradictory 40b31b8 statements. Give an accurate coverage or omission disposition for the remaining Flight-owned rule groups, distinguishing them from engine hypotheses and later native qualification. Update the arch practice entry to reflect the remaining spell limitation and regenerate the sanitized inventory as appropriate.",
      "requested_evidence": "Provide a consistent content-bound handoff extract or receipt covering the R43 rule dispositions and revised practice scope, retaining the frozen package identity and private evidence boundary. The deferred S17-3 native cells remain later work.",
      "title": "The lifecycle-test disposition contradicts the matrix and the handoff's own coverage claims",
      "trigger": "The owner consults the R50 and practice inventory to identify remaining lifecycle tests and hands-on checks."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F11",
      "rationale": "The keyed K01-K37 execution order and five skipped-check lists now account for all 24 reversal IDs. The two historical moving-climb failures identify the 13 skipped checks. The frozen and current replays are separated, and the 137/109 totals reconcile with the touchdown failure."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F12",
      "rationale": "The revised inventory removes the sill from the numbered practice checks and establishes genuine offline coverage for the AI-command and fallen-wing rules. Its contradictory coverage statements and inaccurate disposition of other Flight-owned lifecycle rules still leave R50 incomplete. The corrected Wings arch readings also narrow the remaining hand-check scope."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F3",
      "rationale": "The restored 16-run baseline for cap sampling, 31 exploration counter readings and accepted climb-back population are credited. The new property still bypasses the written starting altitude in production rechecks, and the required comparable routed quote-cost baseline is absent."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F4",
      "rationale": "Command identity, expected Flight state, positive comparisons and successful-cast range checks are improved. An unused walker direction still permits a flyer that makes no approach to pass the comparison."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F5",
      "rationale": "The new action watch and Flight-alone reading establish consumption on the initiating turn. The Call of the Wild reference was unshown in that block. Its earlier complete record's action and turn observations remain unpublished for the unused commands."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F6",
      "rationale": "The isolated step scenario skips the exhausted moving, spent and weapon cells. It requires the actual step, correct Flight states, an airborne flyer, pointer target, in-range enemy, one intended cast each and no subsequent approach. The published 7504bf49 readings pass on both stacks."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F7",
      "rationale": "Recording committed terms and starting accounting before the press fixes the disposable-preview and baseline defects. The new test still executes the same helper twice without driving the adapters. The revised timer samples the target before the height edit is sent, and the pending verdict still omits changed-risk approval."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F8",
      "rationale": "The corrected arch path clears prior selection, requires the game or pointer to select the flyer, and checks the actor, turn and handler at the order and confirmation presses. The earlier Call of the Wild spell credit is withdrawn. The new Wings readings pass on both stacks and the spell remains explicitly unshown."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R3-F3",
      "rationale": "The press observation, 3D path and frame-level debit split improve the control. Both validators now accept a delayed 0.01 m debit on an exactly paid 2.00 m path, so the required stopping overrun remains unproven. The native blockers are correctly retained."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F5",
      "rationale": "The sill cell now verifies the current flight's token, bound source, owner and active membership at the turn, order and any confirmation. The mismatch test rejects an available source differing from the bound source. Both targeted stack readings report the active BuffWingsDraconicRed binding."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F6",
      "rationale": "The publication now reports confirmed progress and written change, arrival walk, bends and residual for all four measured inTime settlements. It distinguishes the observed late sequence from the unrecorded untaken ordering, qualifies the resumed-frame explanation as a hypothesis and preserves the strict debit failure."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "The player wording now limits absorption to the remaining climb charge and acknowledges a residual on a very small climb. The test c

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r05-review part=2/2 sha256=204d7f4f1d6e95981dfbc06a6bd1d0b77e4befb0aee36712e7e15823b7a23d01 -->
_Part 2 of 2._

overs a 0.02 m climb with a 0.08 m overrun and a larger climb that absorbs it. The climbing validator remains strict and the unsupported walker equivalence stays out of the documentation."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r05-1cb7cb",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The offline gate passes at the candidate. The frozen record accounts for all 246 completed scenario runs and explicitly identifies the downstream readings lost to failed setups. The repaired targeted cells establish the isolated five-foot step, Wings arch selection and pilot-on sill binding on both stacks. The historical reversal reconciliation, settlement qualification and climbing-price wording are improved. Frozen owner items 1, 2 and 10 retain their measured scope, with items 3-9 open. The moving controller preview failure and mixed-party shortfall of up to 3.29 m remain distinct.",
    "pending_later_phase_work": [
      "S17-2 guarded save trials and qualification.",
      "S17-3 disable and recovery cells, including the lockout and teleport-pin coverage.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "Visual acceptance of marker appearance, lifetime and glide behavior.",
      "Hands-on checks for genuinely undrivable cases on the owner's setup, including the remaining spell arch and physical controller behavior.",
      "Any owner playtest results that supersede the lab readings, and the eventual release decision."
    ],
    "scope_reviewed": "Round-5 repairs to the twelve pending findings, their affected callers and evidence. Adjacent paths inspected include trajectory forecasting and the native starting-station sweep, pointer injection and preview rendering, mouse and pad confirmation, order commitment and movement accounting, attack control setup and command attribution, five-foot-step dispatch, arch selection, bound sill sources, lifecycle reset paths, the frozen and current verdict rules, and the private-handoff inventory. R29(b) follows OWNER AMENDMENT 3 and Q4(b) follows OWNER AMENDMENT 2 as retained by amendment 3.",
    "unresolved_questions": [
      "The exact original sill refusal location cannot be recovered from its historical record.",
      "The timing of the untaken debit relative to expiry remains unobserved. The strict failure remains in force.",
      "The blocked walker observation has not established native stopping-frame equivalence. The moving and spent attack failures also retain unresolved attribution."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
