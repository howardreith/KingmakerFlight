<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r02-review part=1/2 sha256=59d5bbb591c8976c2098f2df07b67f6474c7da11593772461545006318b665b4 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 2 — candidate `c078fb430c`

**Decision:** `changes_required` — The offline gate is verified and the published matrix accounts for all 246 launched runs. A movement safety regression, invalid qualification controls and missing required observations prevent this checkpoint from passing.

Continuation for Claude
Restore protection against native movement adopting a different floor. Correct the sill, attack, reversal and pointer checks so their reported outcomes require the conditions they claim to measure. Recover the requested observations from existing records wherever possible, including the R44 cost comparison, R45 approach measurements and R46 settling times. Resolve the outstanding R48 dispositions, distinguish missing checks from completed readings, and supply reviewable confirmation of the private handoff and R50 dispositions.

Keep every failed reading. Respect the two-attempt limit on exhausted cells, the guarded lab, the private evidence boundary, version 0.1.5 and the three defaults. Do not implement R29 or Q4. Bind any new native claims to the product and harness actually exercised. S17-2, S17-3 and S17-4 remain for the final checkpoint.

#### Findings

**R2-F1** · P1 · defect · blocks readiness — The unified contact origin no longer guards the native movement ray
- Location: `src/KingmakerFlight/Native/FloorProbe.cs:519`; acceptance: R44, R50
- Basis: `protected_guarantee` — guarantee:safety; origin: earlier_omission (The unchanged candidate removes an established protection against a previously observed native placement failure. This safety risk must be addressed before accepting the freeze.)
- Consequence: An accepted move can jump to another surface and leave the flyer at an unintended elevation. Checking the capsule alone cannot prevent this.
- Evidence: d2633d7 removed the height-dependent contact checks at FloorProbe.cs:435 and 519. FloorGuard.cs:44-47 and 171-178 leave the movement calculation native. docs/research/KF-RESEARCH-01.md:137-146 describes its origin. docs/evidence/s10/CANDIDATE-1.md:13-14 and 35 document actual movement excursions and the high-ray protection.
- Trigger: A 1.8 m body hovering at 1 m moves under a thin placement-mask surface at 2.9 m above an otherwise clear floor. The capsule fits and the 2.5 m contact ray misses the surface, while the game's 3 m movement ray can select it.
- Expected: The route and actual shift must reject a native placement that would adopt a different floor, while retaining consistent low-support sampling.
- Actual: ContactFrom always starts at the floor plus 2.5 m. Both Route and Shift now use that origin. Native Move still casts from the shifted raised position plus 2 m. FloorGuard changes the standing placement origin only. A surface above the capsule but below the native ray can therefore escape the guard and become the game's new supporting floor.
- Why it blocks / does not: The R50 support-origin change must preserve safe native placement. The existing low-route passes do not exercise the missing ray comparison.
- Requested correction: Restore an independent check of the placement the native movement ray would select, both before accepting travel and before the actual shifted write. Explain the distinct purposes of support sampling and placement prediction in the native contract.
- Requested evidence: Exercise an overhead placement-mask surface outside the swept body but inside the raised movement ray, alongside a legal low control. Show refusal before unsafe displacement, uninterrupted safe travel in the control, and correct floor and landing state.

**R2-F2** · P1 · required_gap · blocks readiness — The pilot-on sill cell cannot reach its required starting height
- Location: `tools/RuntimeHarness/PlaytestIndoorScenario.cs:200`; acceptance: R44
- Basis: `requirement` — exit:1,mission; origin: earlier_omission (The missing pilot-on observation is an explicit R44 acceptance cell and is independently explained by a deterministic harness error. It remains material despite the pilot-off passes.)
- Consequence: Neither stack has a pilot-on reading of the required level order at the indoor limit. The failure of the setup cannot establish the behavior of the order.
- Evidence: PlaytestIndoorScenario.cs:196-224, PlaytestPassageTurnScenario.cs:234-242, FlightApi.cs:1410-1429 and FREEZE-2.md:52,73-74,133-134.
- Trigger: The pilot-on passage scenario enters PlaytestSill on the flyer's combat turn and calls SetPilot(false).
- Expected: The flyer reaches the actual offered limit and issues a level order beside the step with the intended pilot state verified. A missing prerequisite is reported as not shown.
- Actual: PlaytestSill asks to disable the pilot during the acting turn and ignores the returned refusal. FlightApi expressly rejects that switch in combat. The harness then labels the attained height as the cap and records pilotForOrder as true without checking the switch. FREEZE-2 reports all four pilot-on runs that reached this cell flew at 0.5 m. The other two never reached it.
- Why it blocks / does not: The checkpoint requires the R44 cell on both stacks with the pilot on and off. The exhausted tavern-start attempts do not explain the separate invalid climb setup.
- Requested correction: Use a setup compatible with the product's pilot-switch rules, check all switch results, and establish the offered limit independently of the attained altitude. Gate the verdict on reaching that limit with the intended pilot state. Preserve the existing failed readings and any exhausted attempt limits.
- Requested evidence: Provide the pilot state, offered and attained heights, order, route outcome and recheck result on each stack, tied to the exercised commit. If this distinct prerequisite has exhausted its allowed attempts, document them and leave the cell explicitly unshown.

**R2-F3** · P2 · evidence_gap · blocks readiness — R44 lacks the required native diagnosis and before-and-after measurements
- Location: `docs/evidence/s17/FREEZE-2.md:59`; acceptance: R44
- Basis: `required_evidence` — exit:1,mission; origin: earlier_omission (These measurements and the same-route property are explicitly required by R44. They were omitted from the earlier assessment and are needed now to establish the fix and its cost.)
- Consequence: The proposed mechanism and its cost remain unverified against the original native failure. A planned course can escape the central recheck property even though the frozen sill succeeds through that branch.
- Evidence: README.md:113-142 and 188-194, FREEZE-2.md:52,59-61,98-100, PlaytestIndoorScenario.cs:266-308 and HeadroomSamplingTests.cs:176-202. QualifyCostScenario.cs:94-116 samples an exploration preview, where FlightAim.cs:1750 can skip the route sweep.
- Trigger: A level order fails its straight sweep and is accepted as a course, or exploration finishes through a native passage hold.
- Expected: The refusal site, altitude and cap are identified or the alternate cause is established. A comparable real routed quote has before-and-after cap counts and costs. Exploration records whether a native passage hold intervened. The Core property covers accepted routes through both planning paths.
- Actual: The original refusal record still says it cannot identify the refusing operation or the corner's height and cap. The new page reports passing sill checks and a passing cost scenario without the requested real-route sample counts, before-and-after quote costs or exploration NativePassageDescents readings. The new sliding-recheck property skips routes rejected by its straight sweep, including those subsequently accepted as planned courses by the product.
- Why it blocks / does not: An offline model and a passing scenario label do not supply the native observations and cost comparison the mission requests.
- Requested correction: Publish the requested comparisons and exploration counters with their run IDs and commits. Ensure quote timing measures an actual routed sweep. Extend the recheck test to the accepted planned trajectories, including the endpoint beside the sill.
- Requested evidence: A sanitized before-and-after table with the measured route, cap and fine-sample counts, quote count and time, the original refusal observation or supported alternate diagnosis, exploration recheck and descent deltas, and a passing Core test exercising accepted planned courses.

**R2-F4** · P1 · defect · blocks readiness — The enemy-click control can pass without a valid player comparison
- Location: `tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:281`; acceptance: R45, R47
- Basis: `requirement` — exit:1,exit:2,exit:4,mission; origin: earlier_omission (The reference determines whether a player-facing failure is attributed to the game. Its ability to pass without the required click or comparison is a material defect under rules 5 and 7.)
- Consequence: A missed pointer click can become a valid no-cast walker reference. Missing flyer directions or an unrelated spell can then produce a passing comparison and hide a genuine approach failure.
- Evidence: QualifyAttackRepeatScenario.cs:259-308 and 318-354, PlayerPointer.cs:46-77 and PlaytestAttackScenario.cs:39-52. The arch records already demonstrate that an on-screen unit's projected position can hit another unit.
- Trigger: The projected enemy point hits the ground, a different unit receives the click, or the flyer's turn fails to start for one or more comparison directions.
- Expected: Every compared direction has a verified player click on the intended enemy, the required Flight state, and an attributable command and cast outcome. Missing comparisons remain explicitly unshown.
- Actual: The reference treats any walker row with a casts field as shown. It never requires the disabled state, an enemy hit under the pointer or a command for the intended ability and target. AttackRepeatClick records clicked but the verdict ignores it. Short ignores missing rows and compares raw cast counts, and the main comparison needs only one shown flyer row out of twenty. CastCounter also counts any spell by the caster.
- Why it blocks / does not: The control can certify behavior without demonstrating that the player performed the same action in the two cases.
- Requested correction: Verify the active state and pointer target, identify the matching attack command and Acid Splash event, and require the claimed comparison coverage. Distinguish a genuine enemy click that produces no cast from an invalid or missing input. Apply the legal-range verdict consistently.
- Requested evidence: Show the verified walker and flyer rows for each direction on both stacks. Demonstrate that a wrong hit, missing direction, unsuccessful disable or unrelated cast cannot certify the comparison. Retain the exhausted 3 m control as blocked.

**R2-F5** · P1 · evidence_gap · blocks readiness — The attack diagnostics mismeasure height and omit the required path evidence
- Location: `tools/RuntimeHarness/QualifyAttackRepeatScenario.cs:363`; acceptance: R45, R47
- Basis: `required_evidence` — exit:1,exit:2,mission; origin: earlier_omission (The omitted and inaccurate measurements go directly to R45's disputed engine classification. Correct attribution is required before retaining the explanation for players.)
- Consequence: The distance error and late path sampling can conceal a reach or stale-path fault. The player-facing explanation presents an engine cause the supplied observations do not establish.
- Evidence: QualifyAttackRepeatScenario.cs:333-363 and 376-388, PlayerPointer.cs:95-107, NATIVE-CONTRACT.md:17 and 26-32, README.md:205-210, FREEZE-2.md:51 and 62-63, CONTROLS.md:332-336.
- Trigger: An airborne caster ends an approach near the legal radius, particularly when the target stands above or below it.
- Expected: World-space distance uses the two entity positions once. Stored and forced paths are observed at the actual click and command start. The published diagnosis is supported by those observations.
- Actual: end3d adds OwnedAltitude to a.Position even though entity Y already includes the carrier. The atClick snapshot is taken after PlayerClickAt has waited through three pressed and three released frames. The evidence provides aggregate cast counts without the required per-stack approach and path numbers or a demonstrated path-display reading. CONTROLS.md nevertheless attributes misses to an enemy about 2.5 m higher and states that level-ground approaches cast.
- Why it blocks / does not: The mission explicitly requires these numbers and a demonstrated player click before attributing the failure to the game.
- Requested correction: Correct the distance calculation, recover existing distances from flat separation and rise where possible, and capture path state at the relevant events. Publish one run per stack with the requested flyer and walker measurements and establish whether the path display follows the scripted pointer. Remove or qualify unsupported causes in CONTROLS.md while retaining the unused-action message.
- Requested evidence: For each stack, give start distance, approach radius, flat and corrected 3D end distances, rise, command outcome, action spend, stored paths at click and start, forced path and stale-path count. Explain each observed group and identify the run and commit.

**R2-F6** · P2 · required_gap · blocks readiness — The remaining R31 attack cases were not completed under R45
- Location: `tools/RuntimeHarness/PlaytestAttackCellsScenario.cs:183`; acceptance: R45, R47
- Basis: `requirement` — exit:1,exit:2,mission; origin: earlier_omission (R45 explicitly carries the R31 cases into this checkpoint. They are required controls, and their absence leaves the existing item 4 and 6 failures without the requested diagnosis.)
- Consequence: The two persistent attack failures remain unclassified against genuine player controls. The lab also transfers a drivable check to the owner without establishing why it could not drive it.
- Evidence: PlaytestAttackCellsScenario.cs:157-199 and 259-272, PlaytestAttackIndoorScenario.cs:188-198, PlaytestAttackScenario.cs:177-184, FREEZE-2.md:51 and 102-107. DestinationScenario.cs:683-795 already contains a native five-foot-step setup, although its enemy click occurs on a later turn.
- Trigger: The enemy moves during an approach, the caster has spent its movement through play, or the player uses the five-foot step.
- Expected: R31 cases 2 and 3 have matching Flight-disabled walker controls, actual movement expenditure through play and the five-foot-step case. The indoor enemy click receives the required pointer attempt before an owner handoff.
- Actual: The moving-enemy and spent-movement cases still use handler clicks. The spent setup writes MoveAction cooldown directly. Its grounded comparison keeps Flight enabled and clears the stored path. The disabled walker controls in the repeat scenario only cover stationary targets with movement available. The page lists the five-foot step as lacking a fixture and sends the indoor mouse check to the owner without a corresponding scripted-pointer attempt.
- Why it blocks / does not: A stationary repeat control cannot settle the behavior of a moving target or a character that exhausted movement through play.
- Requested correction: Complete the missing player-click controls using the game's movement and step mechanisms, or document the controlled attempts and precise blockers where the mission permits. Keep the existing failures visible.
- Requested evidence: Provide per-case commit and run IDs, verified input and Flight state, movement and action balances, step state, target movement, command and cast outcomes, and any bounded failure records.

**R2-F7** · P1 · evidence_gap · blocks readiness — The reversal evidence does not exercise the lost-click condition
- Location: `tools/RuntimeHarness/RedirectScenario.cs:150`; acceptance: R46
- Basis: `required_evidence` — exit:1,mission; origin: earlier_omission (The missing observation is the precise trigger R46 was commissioned to fix. Passing clicks made after settlement do not establish that behavior.)
- Consequence: All ordinary reversal checks can pass while a click on an unresolved preview still disappears. The reported evidence also cannot establish the player's actual wait after the pointer stops.
- Evidence: RedirectScenario.cs:89-96 and 140-165, MovingPadScenario.cs:20-33, FlightAim.cs:1120-1132, FlightDestinations.cs:427-452 and FREEZE-2.md:64-66. MovingPreviewTests verifies the hold predicate, not the native click sequence.
- Trigger: The moving flyer is searching again when the player clicks a return order.
- Expected: A click on a demonstrably unresolved search has a visible disposition under the approval rule. Settling time starts at the final pointer input and ends at the first matching allowed preview.
- Actual: The reversal cell generally waits for AimAllowed before clicking. DelayedAnswer delays the subsequent verification. The held-click counter is sampled before the click. The timing starts after an initial 0.45 s wait or three frames, and the native return can read the previous allowed state immediately after its final height edit. No measured frames or seconds appear in the frozen report.
- Why it blocks / does not: The required native cell and timing report are incomplete for the moving-search failure.
- Requested correction: Record the final input frame and the first valid offer for that input. Exercise or identify an actual pending-search click and capture its disposition, including the held-counter delta when applicable. Report frames and seconds. Preserve the blocked moving-pad result and leave Q4 untouched.
- Requested evidence: A commit-bound native trace showing the unresolved preview at the button edge, last shown terms, returned terms or timeout, confirmation count, resulting order and debit, plus settling times on both stacks. Retain offline coverage of equal, better, worse and expired approval outcomes.

**R2-F8** · P2 · required_gap · blocks readiness — Several pointer qualifications still bypass or misclassify the player action
- Location: `tools/RuntimeHarness/PlaytestGatherScenario.cs:390`; acceptance: R47, R48
- Basis: `requirement` — exit:2,exit:4,mission; origin: earlier_omission (The mission specifically requires pointer use for these cells and classification by actual preconditions. The unchanged fallback paths undermine that obligation.)
- Consequence: Scripted command behavior can be mistaken for player input, and absent turn or selection preconditions can be counted as product failures.
- Evidence: PlaytestGatherScenario.cs:136,174,326,351 and 382-410, PlaytestOrdersScenario.cs:254-259, SourceStackScenario.cs:298, PlaytestIndoorScenario.cs:551-576 and 633-636, FREEZE-2.md:55 and 85-89.
- Trigger: The exit projects onto a ground handler, the mode switch selects the party, or a different character remains selected at the arch.
- Expected: The lab records the actual selected flyer, acting turn, pointer hit, press and release, and resulting command. A fallback is separately identified and a missing prerequisite is classified as not shown.
- Actual: StartExitAsPlayer sends a pointer click only when its preliminary hit test finds a transition. On a ground hit it directly builds transition commands. The tavern exit cases also call StartExit directly. The lockout selects through SelectionManager calls. At the arch, CheckWhen accepts a missing turn or any one selected unit, including Baron. The published open-sky gather diagnosis attributes an ordinary move to a ground click without establishing which branch ran.
- Why it blocks / does not: The current records do not separate genuine pointer attempts from scripted fallbacks sufficiently to support the published classification.
- Requested correction: Separate pointer attempts from direct-command controls. Establish which gather branch ran and correct the diagnosis accordingly. Use the scripted pointer where still permitted for the named selection and exit cases. Require the actual flyer and current turn in the arch precondition. Do not repeat exhausted attempts.
- Requested evidence: Supply the recorded exitPointer, exitClick, hover and resulting command for gather, actual selection and turn witnesses for lockout and arch, and the attempted inputs and their outcomes for blocked cells.

**R2-F9** · P2 · required_gap · blocks readiness — Launch failures and the recurrent Ctrl-climb failure lack R48 dispositions
- Location: `docs/evidence/s17/FREEZE-2.md:31`; acceptance: R48
- Basis: `requirement` — exit:2,mission; origin: earlier_omission (Both problems are explicitly named R48 obligations. Their recurrence on the frozen candidate makes the missing investigation material to the current qualification.)
- Consequence: The launch reliability problem remains unexplained, and a genuine player-facing real-time climb failure cannot be distinguished from an input fixture failure.
- Evidence: FREEZE-2.md:23-31,54,77 and 151, README.md:236-238 and PlaytestRealTimeScenario.cs:451-489. The latter adds gate and frame diagnostics whose failing readings are absent from the publication.
- Trigger: Flight alone fails before harness startup, or Ctrl produces a level order instead of the requested real-time climb.
- Expected: Each outstanding R48 precondition has a demonstrated fix or two documented controlled attempts with what changed and what the game did.
- Actual: All 14 second-freeze launch failures occurred on Flight alone. The evidence records successful retries but gives no diagnosis or bounded investigation of the stack disparity. The spell pace cell again lost its Ctrl climb in run 20261225T225405Z. The page describes the symptom and the earlier targeted pass without reporting the captured gates, cause or two-attempt disposition.
- Why it blocks / does not: Rule 6 retries fill launch readings. R48 separately requires investigating the cause or documenting the bounded attempts and observed blocker.
- Requested correction: Analyze the existing launch records by stack and failure stage, and the failing pace trace against a successful input. Record the cause and correction or the permitted blocked disposition. Preserve the failed run and avoid additional attempts on any exhausted item.
- Requested evidence: Sanitized per-attempt launch-stage observations and the failing Ctrl gate, target and command timeline, each tied to a commit and run ID, with the resulting R48 disposition.

**R2-F10** · P2 · defect · blocks readiness — Lifecycle checks can pass without the required knock-out or stopped landing
- Location: `tools/RuntimeHarness/QualifyLifecycleScenario.cs:275`; acceptance: R48, R50
- Basis: `requirement` — exit:2,exit:3,mission; origin: earlier_omission (The checkpoint specifically requires a real in-combat knock-out and a second click following a stopped held landing. The verdict predicates admit materially different events.)
- Consequence: A dead or immobilized character, a disabled pilot, or completion of the first passage can satisfy the wrong lifecycle condition. These checks can pass without exercising the fixes they are meant to establish.
- Evidence: QualifyLifecycleScenario.cs:106-115,189-190,226-250 and 256-279, FlightApi.cs:1416-1428, WingHits.cs:59-66 and PlaytestPassageTurnScenario.cs:279-317.
- Trigger: Movement becomes unavailable without unconsciousness, the course stage changes during the extra wait, or the first passage completes before the second click.
- Expected: The knock-out occurs during combat and the intended stage through positive damage, leaving the character alive and unconscious. The held-landing case witnesses Stop during the hold, termination short of the destination and a new move after the second click.
- Actual: The knock-out predicate accepts any loss of movement or consciousness, including death, without requiring the recorded combat state or damage. The walking stage is sampled before another wait of up to four seconds. The fallen-wing branch tries to enable the pilot in combat and ignores refusal. The held-second-click check accepts a descent instead of a landing and judges only final proximity, without requiring that Stop interrupted the first move or that a distinct second move ran.
- Why it blocks / does not: The reported passing lifecycle and held-click cells do not enforce their defining preconditions.
- Requested correction: Require the recorded event state at the time of the hit or Stop. Verify pilot eligibility before using absence of a wing roll as evidence. Distinguish descent from landing and prove that the second click has its own command and progress. Retain exhausted or unshown R50 cases with their reasons.
- Requested evidence: Show existing hit, combat, life-state and course-stage values, plus first-hold type, position and command after Stop, and second-command identity and movement. Supply valid event readings or an explicit allowed disposition for each missing case.

**R2-F11** · P2 · evidence_gap · blocks readiness — The three-pass completeness claim exceeds the recorded cell coverage
- Location: `docs/evidence/s17/FREEZE-2.md:29`; acceptance: R49, Stage 4 items 2-3
- Basis: `required_evidence` — exit:4,mission; origin: earlier_omission (Rule 6 explicitly requires a reading for every cell. The distinction affects the current freeze's completeness claim and remains material even though the affected owner items are conservatively marked not met.)
- Consequence: The owner cannot distinguish a complete scenario launch from a reading of every required cell, or reconstruct which reversal runs failed qualification from the published IDs.
- Evidence: FREEZE-2.md:29-40,49-52,72-74,133-142 and 165-172. PlaytestConfigsScenario.cs:76-77 and PlaytestPassageTurnScenario.cs:150-151 skip subsequent checks. The independent check-level recount is 53/52/52 passes, 21/22/22 failures and 8/8/8 not shown, versus 45/46/46 passing lab verdicts.
- Trigger: A setup check fails and the scenario exits before executing its remaining cells, or an additional lab verdict rule rejects a run whose scenario checks passed.
- Expected: Each required cell has an actual result or an explicit, supported missing-precondition disposition. Published check outcomes and lab verdicts are distinguishable for each affected run.
- Actual: The page declares all passes complete while acknowledging 15 later checks missing after earlier failures. The configs and passage scenarios exit immediately on failed setup. The new per-run table also labels all 24 reversal runs pass at check level, while the lab verdict rejects 8, 6 and 6 of those runs by pass. The report explains the additional rules but does not identify the failing verdicts by run.
- Why it blocks / does not: The launch inventory is complete, but the publication treats missing downstream checks as differing readings without establishing their individual dispositions.
- Requested correction: Reconcile the missing downstream checks against the required cell inventory, name their preconditions and correct the completeness statement wherever readings remain absent. Identify the reversal verdict failures by run while retaining their passing scenario checks. Fill only genuinely missing readings where the mission permits.
- Requested evidence: A per-pass inventory accounting for the 15 missing checks and an auditable mapping from run IDs to check outcomes and lab verdicts that reproduces the published totals without replacing existing failures.

**R2-F12** · P2 · evidence_gap · blocks readiness — The required private handoff and R50 dispositions cannot be verified
- Location: `—`; acceptance: R50, Stage 4 item 1, What Howie should find 1-5
- Basis: `required_evidence` — exit:3,exit:5,mission; origin: earlier_omission (Exit 5 and R50 explicitly require this handoff at the intermediate checkpoint. A private delivery can remain private while its required contents are verified.)
- Consequence: The checkpoint cannot establish that the owner receives the required decisions, usable practice checks, complete dispositions and result-to-commit mapping.
- Evidence: The supplied developer-tool-transcript.md directs review only to the exact-candidate test receipt. FREEZE-2.md:13-18 and 102-107 give hashes and selected exclusions. The supplied inputs contain no handoff content or independent receipt attesting to it.
- Trigger: The freeze is handed to the owner based on the public pages and developer summary alone.
- Expected: Private, reviewable evidence confirms R29 and Q4 at the top, per-item status, four-line R44-R46 summaries, the shorter practice sheet, all run and omission dispositions with commits, and the candidate ZIP and hashes.
- Actual: The supplied evidence contains no reviewable confirmation of the private packet's contents. The public page records hashes and some omissions, but does not establish the required reasons for every outstanding R50 item, the shorter practice sheet, the four-line R44-R46 entries or inclusion of the matching ZIP. The developer report only states that the private materials are outside the repository.
- Why it blocks / does not: The handoff and reasoned dispositions are required deliverables. Their completion cannot be inferred from the public evidence page or a readiness claim.
- Requested correction: Provide the controller with a private reviewable extract or equivalent content-verification receipt. Include reasons for outstanding R32 multi-point coverage, R35 controls, R37 local-area exit, R42 party fixture and R43 lifecycle work, plus the actual R41 disposition. Keep private artifacts out of the repository.
- Requested evidence: A sanitized private handoff inventory and relevant excerpts demonstrating the five requested sections, each R50 completion or reason, and a matching frozen package hash. No raw game logs, binaries or private paths need to be published.

#### Evidence assessment

- **Inspected:** Controller mission, request, report, prior ledger, developer transcript and gate receipt.; AGENTS.md, CLAUDE.md, docs/VALIDATION.md, docs/NATIVE-CONTRACT.md and the relevant historical native floor-placement evidence.; The complete feature diff, commit history, changes since f5477ae, Sprint 17 evidence pages, lifecycle matrix, document map and player-facing corrections.; Core sampling, course planning, route approval and walk tracking, native movement and input adapters, scenario implementations, runtime verdict rules and associated tests.
- **Executed verification:** Verified the detached HEAD and reviewed the feature diff from 92f49a0b through c078fb43. The read-only diff whitespace check passed.; Verified the controller's test receipt and corresponding log for c078fb430c8aad717f45ef8d2985a3bf55ae3463. scripts/Test.ps1 exited successfully with 822 behavior tests, 7 build-input checks and 111 runtime-lab self-tests passing.; Independently recounted the published second-freeze table. It contains 260 distinct run IDs, including 246 launched runs and 14 launch failures. The three passes contain 82 launched runs each, with 7, 4 and 3 launch failures respectively.; The published native records identify f5477aefd61e8e21dbb78ac616c45077b031fc1a as the frozen product and harness. They report both preflights, package and assembly hashes, 137 passing lab verdicts, 109 failing verdicts and restoration after each run.
- **Source inspection only:** The common support-ray origin removes the previous comparison with the native movement ray. The resulting unsafe geometry is supported by the repository's earlier native placement observations, but I did not reproduce it on this candidate.; The finer sampling, quote strictness, first-piece reconnection, held-click approval and cancellation paths are present. Their offline tests cannot establish the requested native outcomes.; The harness records several useful diagnostics that do not appear in the supplied evidence. Their presence in source establishes instrumentation, not recorded values.
- **Required gaps:** Native placement safety at heights above minimum hover.; R44 pilot-on limit coverage, original refusal observation, sampling and cost comparisons, and exploration hold evidence.; R45 valid player-click controls, accurate approach measurements, published diagnoses and outstanding R31 cases.; R46 measured settling time and evidence of a click made during an unresolved search.; R47 pointer coverage and R48 launch, pace and knock-out dispositions.; Complete and accurately classified cell readings, R50 dispositions and reviewable confirmation of the required private handoff.
- **Limitations:** Review was read-only. I did not build, run the game, access an installation or execute runtime workflows.; The supplied developer transcript contains only a pointer to the controller test receipt. Individual native run folders, raw observations and the pre-freeze gate and preflight receipts were unavailable for independent inspection.; The private handoff, practice sheet, night log and candidate ZIP were unavailable. Their absence from the public repository is appropriate.; The native matrix covers f5477ae. The reviewed HEAD additionally changes documentation, an XML comment and teleport diagnostic formatting. I found no reason in that delta alone to require another matrix.

#### Summary

- **Delivered behavior:** The candidate adds finer headroom sampling, stricter quote checks, moving-route reconnection, held-click approval, scripted pointer support and expanded native scenarios. The original R49 evidence-page corrections are present. The second freeze reports measured success for items 1, 2 and exploration item 10, with items 3-9 remaining unmet. The exact-candidate offline gate passed. The safety and evidence findings prevent accepting the checkpoint.
- **Scope reviewed:** Reviewed Stages 1-3 and Stage 4 items 1-3 across the full feature diff. Adjacent paths included standing versus moving placement, actual agent shifts, native passage holds and staged courses, mouse and pad approval, interrupted walks and timeout handling, path visualization and attack command attribution, teleport targeting, gather fallback commands, selection and combat transitions, wing-hit eligibility, lifecycle event handling and runtime verdict aggregation. I checked for false passes from absent prerequisites and distinguished failed lab verdicts, missing readings and outstanding later-phase work.
- **Pending later-phase work:** S17-2 saves.; S17-3 disable and recovery cells.; S17-4 controller qualification.
- **Unresolved questions:** Which native operation refused the original R44 order, and what were the measured height and cap at that point?; What do the corrected attack distances and contemporaneous stored paths establish about the missed enemy clicks?; What caused the recurring Flight-alone startup failures and the failed real-time Ctrl climb?; The native inTime quote excess of 0.34-0.41 m remains undiagnosed in the published evidence.
- **Remaining owner review:** R29 preflight form and Q4 arrival-overrun policy remain Howie's decisions. No implementation of either was required.; Visual acceptance of the marker, glide, animation and text legibility.; Physical-input and other hand checks that remain genuinely unavailable after the required bounded lab attempts.; Final product acceptance and release decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2b08e-5c57-74e2-a613-1d3510d817ac`, duration 798.8s, response sha256 `b8870d0e92056b2e79c56f19efa4df4e89ce68b9642349bc445d9ddee38a5e10`, request `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r02-2f9074`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "c078fb430c8aad717f45ef8d2985a3bf55ae3463",
  "checkpoint_id": "freeze-2",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The offline gate is verified and the published matrix accounts for all 246 launched runs. A movement safety regression, invalid qualification controls and missing required observations prevent this checkpoint from passing.\n\nContinuation for Claude\nRestore protection against native movement adopting a different floor. Correct the sill, attack, reversal and pointer checks so their reported outcomes require the conditions they claim to measure. Recover the requested observations from existing records wherever possible, including the R44 cost comparison, R45 approach measurements and R46 settling times. Resolve the outstanding R48 dispositions, distinguish missing checks from completed readings, and supply reviewable confirmation of the private handoff and R50 dispositions.\n\nKeep every failed reading. Respect the two-attempt limit on exhausted cells, the guarded lab, the private evidence boundary, version 0.1.5 and the three defaults. Do not implement R29 or Q4. Bind any new native claims to the product and harness actually exercised. S17-2, S17-3 and S17-4 remain for the final checkpoint.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the detached HEAD and reviewed the feature diff from 92f49a0b through c078fb43. The read-only diff whitespace check passed.",
      "Verified the controller's test receipt and corresponding log for c078fb430c8aad717f45ef8d2985a3bf55ae3463. scripts/Test.ps1 exited successfully with 822 behavior tests, 7 build-input checks and 111 runtime-lab self-tests passing.",
      "Independently recounted the published second-freeze table. It contains 260 distinct run IDs, including 246 launched runs and 14 launch failures. The three passes contain 82 launched runs each, with 7, 4 and 3 launch failures respectively.",
      "The published native records identify f5477aefd61e8e21dbb78ac616c45077b031fc1a as the frozen product and harness. They report both preflights, package and assembly hashes, 137 passing lab verdicts, 109 failing verdicts and restoration after each run."
    ],
    "inspected": [
      "Controller mission, request, report, prior ledger, developer transcript and gate receipt.",
      "AGENTS.md, CLAUDE.md, docs/VALIDATION.md, docs/NATIVE-CONTRACT.md and the relevant historical native floor-placement evidence.",
      "The complete feature diff, commit history, changes since f5477ae, Sprint 17 evidence pages, lifecycle matrix, document map and player-facing corrections.",
      "Core sampling, course planning, route approval and walk tracking, native movement and input adapters, scenario implementations, runtime verdict rules and associated tests."
    ],
    "limitations": [
      "Review was read-only. I did not build, run the game, access an installation or execute runtime workflows.",
      "The supplied developer transcript contains only a pointer to the controller test receipt. Individual native run folders, raw observations and the pre-freeze gate and preflight receipts were unavailable for independent inspection.",
      "The private handoff, practice sheet, night log and candidate ZIP were unavailable. Their absence from the public repository is appropriate.",
      "The native matrix covers f5477ae. The reviewed HEAD additionally changes documentation, an XML comment and teleport diagnostic formatting. I found no reason in that delta alone to require another matrix."
    ],
    "required_gaps": [
      "Native placement safety at heights above minimum hover.",
      "R44 pilot-on limit coverage, original refusal observation, sampling and cost comparisons, and exploration hold evidence.",
      "R45 valid player-click controls, accurate approach measurements, published diagnoses and outstanding R31 cases.",
      "R46 measured settling time and evidence of a click made during an unresolved search.",
      "R47 pointer coverage and R48 launch, pace and knock-out dispositions.",
      "Complete and accurately classified cell readings, R50 dispositions and reviewable confirmation of the required private handoff."
    ],
    "source_inspection_only": [
      "The common support-ray origin removes the previous comparison with the native movement ray. The resulting unsafe geometry is supported by the repository's earlier native placement observations, but I did not reproduce it on this candidate.",
      "The finer sampling, quote strictness, first-piece reconnection, held-click approval and cancellation paths are present. Their offline tests cannot establish the requested native outcomes.",
      "The harness records several useful diagnostics that do not appear in the supplied evidence. Their presence in source establishes instrumentation, not recorded values."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "R44",
        "R50"
      ],
      "actual": "ContactFrom always starts at the floor plus 2.5 m. Both Route and Shift now use that origin. Native Move still casts from the shifted raised position plus 2 m. FloorGuard changes the standing placement origin only. A surface above the capsule but below the native ray can therefore escape the guard and become the game's new supporting floor.",
      "basis": {
        "consequence": "An accepted move can jump to another surface and leave the flyer at an unintended elevation. Checking the capsule alone cannot prevent this.",
        "evidence": "d2633d7 removed the height-dependent contact checks at FloorProbe.cs:435 and 519. FloorGuard.cs:44-47 and 171-178 leave the movement calculation native. docs/research/KF-RESEARCH-01.md:137-146 describes its origin. docs/evidence/s10/CANDIDATE-1.md:13-14 and 35 document actual movement excursions and the high-ray protection.",
        "kind": "protected_guarantee",
        "origin": "earlier_omission",
        "origin_rationale": "The unchanged candidate removes an established protection against a previously observed native placement failure. This safety risk must be addressed before accepting the freeze.",
        "reference": "guarantee:safety",
        "related_to": []
      },
      "blocking_rationale": "The R50 support-origin change must preserve safe native placement. The existing low-route passes do not exercise the missing ray comparison.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The route and actual shift must reject a native placement that would adopt a different floor, while retaining consistent low-support sampling.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FloorProbe.cs",
        "line": 519
      },
      "priority": "P1",
      "requested_correction": "Restore an independent check of the placement the native movement ray would select, both before accepting travel and before the actual shifted write. Explain the distinct purposes of support sampling and placement prediction in the native contract.",
      "requested_evidence": "Exercise an overhead placement-mask surface outside the swept body but inside the raised movement ray, alongside a legal low control. Show refusal before unsafe displacement, uninterrupted safe travel in the control, and correct floor and landing state.",
      "title": "The unified contact origin no longer guards the native movement ray",
      "trigger": "A 1.8 m body hovering at 1 m moves under a thin placement-mask surface at 2.9 m above an otherwise clear floor. The capsule fits and the 2.5 m contact ray misses the surface, while the game's 3 m movement ray can select it."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "PlaytestSill asks to disable the pilot during the acting turn and ignores the returned refusal. FlightApi expressly rejects that switch in combat. The harness then labels the attained height as the cap and records pilotForOrder as true without checking the switch. FREEZE-2 reports all four pilot-on runs that reached this cell flew at 0.5 m. The other two never reached it.",
      "basis": {
        "consequence": "Neither stack has a pilot-on reading of the required level order at the indoor limit. The failure of the setup cannot establish the behavior of the order.",
        "evidence": "PlaytestIndoorScenario.cs:196-224, PlaytestPassageTurnScenario.cs:234-242, FlightApi.cs:1410-1429 and FREEZE-2.md:52,73-74,133-134.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The missing pilot-on observation is an explicit R44 acceptance cell and is independently explained by a deterministic harness error. It remains material despite the pilot-off passes.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The checkpoint requires the R44 cell on both stacks with the pilot on and off. The exhausted tavern-start attempts do not explain the separate invalid climb setup.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The flyer reaches the actual offered limit and issues a level order beside the step with the intended pilot state verified. A missing prerequisite is reported as not shown.",
      "id": "R2-F2",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestIndoorScenario.cs",
        "line": 200
      },
      "priority": "P1",
      "requested_correction": "Use a setup compatible with the product's pilot-switch rules, check all switch results, and establish the offered limit independently of the attained altitude. Gate the verdict on reaching that limit with the intended pilot state. Preserve the existing failed readings and any exhausted attempt limits.",
      "requested_evidence": "Provide the pilot state, offered and attained heights, order, route outcome and recheck result on each stack, tied to the exercised commit. If this distinct prerequisite has exhausted its allowed attempts, document them and leave the cell explicitly unshown.",
      "title": "The pilot-on sill cell cannot reach its required starting height",
      "trigger": "The pilot-on passage scenario enters PlaytestSill on the flyer's combat turn and calls SetPilot(false)."
    },
    {
      "acceptance_ids": [
        "R44"
      ],
      "actual": "The original refusal record still says it cannot identify the refusing operation or the corner's height and cap. The new page reports passing sill checks and a passing cost scenario without the requested real-route sample counts, before-and-after quote costs or exploration NativePassageDescents readings. The new sliding-recheck property skips routes rejected by its straight sweep, including those subsequently accepted as planned courses by the product.",
      "basis": {
        "consequence": "The proposed mechanism and its cost remain unverified against the original native failure. A planned course can escape the central recheck property even though the frozen sill succeeds through that branch.",
        "evidence": "README.md:113-142 and 188-194, FREEZE-2.md:52,59-61,98-100, PlaytestIndoorScenario.cs:266-308 and HeadroomSamplingTests.cs:176-202. QualifyCostScenario.cs:94-116 samples an exploration preview, where FlightAim.cs:1750 can skip the route sweep.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "These measurements and the same-route property are explicitly required by R44. They were omitted from the earlier assessment and are needed now to establish the fix and its cost.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "An offline model and a passing scenario label do not supply the native observations and cost comparison the mission requests.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The refusal site, altitude and cap are identified or the alternate cause is established. A comparable real routed quote has before-and-after cap counts and costs. Exploration records whether a native passage hold intervened. The Core property covers accepted routes through both planning paths.",
      "id": "R2-F3",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 59
      },
      "priority": "P2",
      "requested_correction": "Publish the requested comparisons and exploration counters with their run IDs and commits. Ensure quote timing measures an actual routed sweep. Extend the recheck test to the accepted planned trajectories, including the endpoint beside the sill.",
      "requested_evidence": "A sanitized before-and-after table with the measured route, cap and fine-sample counts, quote count and time, the original refusal observation or supported alternate diagnosis, exploration recheck and descent deltas, and a passing Core test exercising accepted planned courses.",
      "title": "R44 lacks the required native diagnosis and before-and-after measurements",
      "trigger": "A level order fails its straight sweep and is accepted as a course, or exploration finishes through a native passage hold."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47"
      ],
      "actual": "The reference treats any walker row with a casts field as shown. It never requires the disabled state, an enemy hit under the pointer or a command for the intended ability and target. AttackRepeatClick records clicked but the verdict ignores it. Short ignores missing rows and compares raw cast counts, and the main comparison needs only one shown flyer row out of twenty. CastCounter also counts any spell by the caster.",
      "basis": {
        "consequence": "A missed pointer click can become a valid no-cast walker reference. Missing flyer directions or an unrelated spell can then produce a passing comparison and hide a genuine approach failure.",
        "evidence": "QualifyAttackRepeatScenario.cs:259-308 and 318-354, PlayerPointer.cs:46-77 and PlaytestAttackScenario.cs:39-52. The arch records already demonstrate that an on-screen unit's projected position can hit another unit.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The reference determines whether a player-facing failure is attributed to the game. Its ability to pass without the required click or comparison is a material defect under rules 5 and 7.",
        "reference": "exit:1,exit:2,exit:4,mission",
        "related_to": []
      },
      "blocking_rationale": "The control can certify behavior without demonstrating that the player performed the same action in the two cases.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every compared direction has a verified player click on the intended enemy, the required Flight state, and an attributable command and cast outcome. Missing comparisons remain explicitly unshown.",
      "id": "R2-F4",
      "location": {
        "file": "tools/RuntimeHarness/QualifyAttackRepeatScenario.cs",
        "line": 281
      },
      "priority": "P1",
      "requested_correction": "Verify the active state and pointer target, identify the matching attack command and Acid Splash event, and require the claimed comparison coverage. Distinguish a genuine enemy click that produces no cast from an invalid or missing input. Apply the legal-range verdict consistently.",
      "requested_evidence": "Show the verified walker and flyer rows for each direction on both stacks. Demonstrate that a wrong hit, missing direction, unsuccessful disable or unrelated cast cannot certify the comparison. Retain the exhausted 3 m control as blocked.",
      "title": "The enemy-click control can pass without a valid player comparison",
      "trigger": "The projected enemy point hits the ground, a different unit receives the click, or the flyer's turn fails to start for one or more comparison directions."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47"
      ],
      "actual": "end3d adds OwnedAltitude to a.Position even though entity Y already includes the carrier. The atClick snapshot is taken after PlayerClickAt has waited through three pressed and three released frames. The evidence provides aggregate cast counts without the required per-stack approach and path numbers or a demonstrated path-display reading. CONTROLS.md nevertheless attributes misses to an enemy about 2.5 m higher and states that level-ground approaches cast.",
      "basis": {
        "consequence": "The distance error and late path sampling can conceal a reach or stale-path fault. The player-facing explanation presents an engine cause the supplied observations do not establish.",
        "evidence": "QualifyAttackRepeatScenario.cs:333-363 and 376-388, PlayerPointer.cs:95-107, NATIVE-CONTRACT.md:17 and 26-32, README.md:205-210, FREEZE-2.md:51 and 62-63, CONTROLS.md:332-336.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "The omitted and inaccurate measurements go directly to R45's disputed engine classification. Correct attribution is required before retaining the explanation for players.",
        "reference": "exit:1,exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires these numbers and a demonstrated player click before attributing the failure to the game.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "World-space distance uses the two entity positions once. Stored and forced paths are observed at the actual click and command start. The published diagnosis is supported by those observations.",
      "id": "R2-F5",
      "location": {
        "file": "tools/RuntimeHarness/QualifyAttackRepeatScenario.cs",
        "line": 363
      },
      "priority": "P1",
      "requested_correction": "Correct the distance calculation, recover existing distances from flat separation and rise where possible, and capture path state at the relevant events. Publish one run per stack with the requested flyer and walker measurements and establish whether the path display follows the scripted pointer. Remove or qualify unsupported causes in CONTROLS.md while retaining the unused-action message.",
      "requested_evidence": "For each stack, give start distance, approach radius, flat and corrected 3D end distances, rise, command outcome, action spend, stored paths at click and start, forced path and stale-path count. Explain each observed group and identify the run and commit.",
      "title": "The attack diagnostics mismeasure height and omit the required path evidence",
      "trigger": "An airborne caster ends an approach near the legal radius, particularly when the target stands above or below it."
    },
    {
      "acceptance_ids": [
        "R45",
        "R47"
      ],
      "actual": "The moving-enemy and spent-movement cases still use handler clicks. The spent setup writes MoveAction cooldown directly. Its grounded comparison keeps Flight enabled and clears the stored path. The disabled walker controls in the repeat scenario only cover stationary targets with movement available. The page lists the five-foot step as lacking a fixture and sends the indoor mouse check to the owner without a corresponding scripted-pointer attempt.",
      "basis": {
        "consequence": "The two persistent attack failures remain unclassified against genuine player controls. The lab also transfers a drivable check to the owner without establishing why it could not drive it.",
        "evidence": "PlaytestAttackCellsScenario.cs:157-199 and 259-272, PlaytestAttackIndoorScenario.cs:188-198, PlaytestAttackScenario.cs:177-184, FREEZE-2.md:51 and 102-107. DestinationScenario.cs:683-795 already contains a native five-foot-step setup, although its enemy click occurs on a later turn.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "R45 explicitly carries the R31 cases into this checkpoint. They are required controls, and their absence leaves the existing item 4 and 6 failures without the requested diagnosis.",
        "reference": "exit:1,exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "A stationary repeat control cannot settle the behavior of a moving target or a character that exhausted movement through play.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "R31 cases 2 and 3 have matching Flight-disabled walker controls, actual movement expenditure through play and the five-foot-step case. The indoor enemy click receives the required pointer attempt before an owner handoff.",
      "id": "R2-F6",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestAttackCellsScenario.cs",
        "line": 183
      },
      "priority": "P2",
      "requested_correction": "Complete the missing player-click controls using the game's movement and step mechanisms, or document the controlled attempts and precise blockers where the mission permits. Keep the existing failures visible.",
      "requested_evidence": "Provide per-case commit and run IDs, verified input and Flight state, movement and action balances, step state, target movement, command and cast outcomes, and any bounded failure records.",
      "title": "The remaining R31 attack cases were not completed under R45",
      "trigger": "The enemy moves during an approach, the caster has spent its movement through play, or the player uses the five-foot step."
    },
    {
      "acceptance_ids": [
        "R46"
      ],
      "actual": "The reversal cell generally waits for AimAllowed before clicking. DelayedAnswer delays the subsequent verification. The held-click counter is sampled before the click. The timing starts after an initial 0.45 s wait or three frames, and the native return can read the previous allowed state immediately after its final height edit. No measured frames or seconds appear in the frozen report.",
      "basis": {
        "consequence": "All ordinary reversal checks can pass while a click on an unresolved preview still disappears. The reported evidence also cannot establish the player's actual wait after the pointer stops.",
        "evidence": "RedirectScenario.cs:89-96 and 140-165, MovingPadScenario.cs:20-33, FlightAim.cs:1120-1132, FlightDestinations.cs:427-452 and FREEZE-2.md:64-66. MovingPreviewTests verifies the hold predicate, not the native click sequence.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "The missing observation is the precise trigger R46 was commissioned to fix. Passing clicks made after settlement do not establish that behavior.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The required native cell and timing report are incomplete for the moving-search failure.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A click on a demonstrably unresolved search has a visible disposition under the approval rule. Settling time starts at the final pointer input and ends at the first matching allowed preview.",
      "id": "R2-F7",
      "location": {
        "file": "tools/RuntimeHarness/RedirectScenario.cs",
        "line": 150
      },
      "priority": "P1",
      "requested_correction": "Record the final input frame and the first valid offer for that input. Exercise or identify an actual pending-search click and capture its disposition, including the held-counter

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r02-review part=2/2 sha256=ab84308ac1b15de243b104219b6beb7aa1b0c6a052357d5532a2ef3fcb4a2d12 -->
_Part 2 of 2._

 delta when applicable. Report frames and seconds. Preserve the blocked moving-pad result and leave Q4 untouched.",
      "requested_evidence": "A commit-bound native trace showing the unresolved preview at the button edge, last shown terms, returned terms or timeout, confirmation count, resulting order and debit, plus settling times on both stacks. Retain offline coverage of equal, better, worse and expired approval outcomes.",
      "title": "The reversal evidence does not exercise the lost-click condition",
      "trigger": "The moving flyer is searching again when the player clicks a return order."
    },
    {
      "acceptance_ids": [
        "R47",
        "R48"
      ],
      "actual": "StartExitAsPlayer sends a pointer click only when its preliminary hit test finds a transition. On a ground hit it directly builds transition commands. The tavern exit cases also call StartExit directly. The lockout selects through SelectionManager calls. At the arch, CheckWhen accepts a missing turn or any one selected unit, including Baron. The published open-sky gather diagnosis attributes an ordinary move to a ground click without establishing which branch ran.",
      "basis": {
        "consequence": "Scripted command behavior can be mistaken for player input, and absent turn or selection preconditions can be counted as product failures.",
        "evidence": "PlaytestGatherScenario.cs:136,174,326,351 and 382-410, PlaytestOrdersScenario.cs:254-259, SourceStackScenario.cs:298, PlaytestIndoorScenario.cs:551-576 and 633-636, FREEZE-2.md:55 and 85-89.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The mission specifically requires pointer use for these cells and classification by actual preconditions. The unchanged fallback paths undermine that obligation.",
        "reference": "exit:2,exit:4,mission",
        "related_to": []
      },
      "blocking_rationale": "The current records do not separate genuine pointer attempts from scripted fallbacks sufficiently to support the published classification.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The lab records the actual selected flyer, acting turn, pointer hit, press and release, and resulting command. A fallback is separately identified and a missing prerequisite is classified as not shown.",
      "id": "R2-F8",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestGatherScenario.cs",
        "line": 390
      },
      "priority": "P2",
      "requested_correction": "Separate pointer attempts from direct-command controls. Establish which gather branch ran and correct the diagnosis accordingly. Use the scripted pointer where still permitted for the named selection and exit cases. Require the actual flyer and current turn in the arch precondition. Do not repeat exhausted attempts.",
      "requested_evidence": "Supply the recorded exitPointer, exitClick, hover and resulting command for gather, actual selection and turn witnesses for lockout and arch, and the attempted inputs and their outcomes for blocked cells.",
      "title": "Several pointer qualifications still bypass or misclassify the player action",
      "trigger": "The exit projects onto a ground handler, the mode switch selects the party, or a different character remains selected at the arch."
    },
    {
      "acceptance_ids": [
        "R48"
      ],
      "actual": "All 14 second-freeze launch failures occurred on Flight alone. The evidence records successful retries but gives no diagnosis or bounded investigation of the stack disparity. The spell pace cell again lost its Ctrl climb in run 20261225T225405Z. The page describes the symptom and the earlier targeted pass without reporting the captured gates, cause or two-attempt disposition.",
      "basis": {
        "consequence": "The launch reliability problem remains unexplained, and a genuine player-facing real-time climb failure cannot be distinguished from an input fixture failure.",
        "evidence": "FREEZE-2.md:23-31,54,77 and 151, README.md:236-238 and PlaytestRealTimeScenario.cs:451-489. The latter adds gate and frame diagnostics whose failing readings are absent from the publication.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Both problems are explicitly named R48 obligations. Their recurrence on the frozen candidate makes the missing investigation material to the current qualification.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "Rule 6 retries fill launch readings. R48 separately requires investigating the cause or documenting the bounded attempts and observed blocker.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Each outstanding R48 precondition has a demonstrated fix or two documented controlled attempts with what changed and what the game did.",
      "id": "R2-F9",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 31
      },
      "priority": "P2",
      "requested_correction": "Analyze the existing launch records by stack and failure stage, and the failing pace trace against a successful input. Record the cause and correction or the permitted blocked disposition. Preserve the failed run and avoid additional attempts on any exhausted item.",
      "requested_evidence": "Sanitized per-attempt launch-stage observations and the failing Ctrl gate, target and command timeline, each tied to a commit and run ID, with the resulting R48 disposition.",
      "title": "Launch failures and the recurrent Ctrl-climb failure lack R48 dispositions",
      "trigger": "Flight alone fails before harness startup, or Ctrl produces a level order instead of the requested real-time climb."
    },
    {
      "acceptance_ids": [
        "R48",
        "R50"
      ],
      "actual": "The knock-out predicate accepts any loss of movement or consciousness, including death, without requiring the recorded combat state or damage. The walking stage is sampled before another wait of up to four seconds. The fallen-wing branch tries to enable the pilot in combat and ignores refusal. The held-second-click check accepts a descent instead of a landing and judges only final proximity, without requiring that Stop interrupted the first move or that a distinct second move ran.",
      "basis": {
        "consequence": "A dead or immobilized character, a disabled pilot, or completion of the first passage can satisfy the wrong lifecycle condition. These checks can pass without exercising the fixes they are meant to establish.",
        "evidence": "QualifyLifecycleScenario.cs:106-115,189-190,226-250 and 256-279, FlightApi.cs:1416-1428, WingHits.cs:59-66 and PlaytestPassageTurnScenario.cs:279-317.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "The checkpoint specifically requires a real in-combat knock-out and a second click following a stopped held landing. The verdict predicates admit materially different events.",
        "reference": "exit:2,exit:3,mission",
        "related_to": []
      },
      "blocking_rationale": "The reported passing lifecycle and held-click cells do not enforce their defining preconditions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The knock-out occurs during combat and the intended stage through positive damage, leaving the character alive and unconscious. The held-landing case witnesses Stop during the hold, termination short of the destination and a new move after the second click.",
      "id": "R2-F10",
      "location": {
        "file": "tools/RuntimeHarness/QualifyLifecycleScenario.cs",
        "line": 275
      },
      "priority": "P2",
      "requested_correction": "Require the recorded event state at the time of the hit or Stop. Verify pilot eligibility before using absence of a wing roll as evidence. Distinguish descent from landing and prove that the second click has its own command and progress. Retain exhausted or unshown R50 cases with their reasons.",
      "requested_evidence": "Show existing hit, combat, life-state and course-stage values, plus first-hold type, position and command after Stop, and second-command identity and movement. Supply valid event readings or an explicit allowed disposition for each missing case.",
      "title": "Lifecycle checks can pass without the required knock-out or stopped landing",
      "trigger": "Movement becomes unavailable without unconsciousness, the course stage changes during the extra wait, or the first passage completes before the second click."
    },
    {
      "acceptance_ids": [
        "R49",
        "Stage 4 items 2-3"
      ],
      "actual": "The page declares all passes complete while acknowledging 15 later checks missing after earlier failures. The configs and passage scenarios exit immediately on failed setup. The new per-run table also labels all 24 reversal runs pass at check level, while the lab verdict rejects 8, 6 and 6 of those runs by pass. The report explains the additional rules but does not identify the failing verdicts by run.",
      "basis": {
        "consequence": "The owner cannot distinguish a complete scenario launch from a reading of every required cell, or reconstruct which reversal runs failed qualification from the published IDs.",
        "evidence": "FREEZE-2.md:29-40,49-52,72-74,133-142 and 165-172. PlaytestConfigsScenario.cs:76-77 and PlaytestPassageTurnScenario.cs:150-151 skip subsequent checks. The independent check-level recount is 53/52/52 passes, 21/22/22 failures and 8/8/8 not shown, versus 45/46/46 passing lab verdicts.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "Rule 6 explicitly requires a reading for every cell. The distinction affects the current freeze's completeness claim and remains material even though the affected owner items are conservatively marked not met.",
        "reference": "exit:4,mission",
        "related_to": []
      },
      "blocking_rationale": "The launch inventory is complete, but the publication treats missing downstream checks as differing readings without establishing their individual dispositions.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Each required cell has an actual result or an explicit, supported missing-precondition disposition. Published check outcomes and lab verdicts are distinguishable for each affected run.",
      "id": "R2-F11",
      "location": {
        "file": "docs/evidence/s17/FREEZE-2.md",
        "line": 29
      },
      "priority": "P2",
      "requested_correction": "Reconcile the missing downstream checks against the required cell inventory, name their preconditions and correct the completeness statement wherever readings remain absent. Identify the reversal verdict failures by run while retaining their passing scenario checks. Fill only genuinely missing readings where the mission permits.",
      "requested_evidence": "A per-pass inventory accounting for the 15 missing checks and an auditable mapping from run IDs to check outcomes and lab verdicts that reproduces the published totals without replacing existing failures.",
      "title": "The three-pass completeness claim exceeds the recorded cell coverage",
      "trigger": "A setup check fails and the scenario exits before executing its remaining cells, or an additional lab verdict rule rejects a run whose scenario checks passed."
    },
    {
      "acceptance_ids": [
        "R50",
        "Stage 4 item 1",
        "What Howie should find 1-5"
      ],
      "actual": "The supplied evidence contains no reviewable confirmation of the private packet's contents. The public page records hashes and some omissions, but does not establish the required reasons for every outstanding R50 item, the shorter practice sheet, the four-line R44-R46 entries or inclusion of the matching ZIP. The developer report only states that the private materials are outside the repository.",
      "basis": {
        "consequence": "The checkpoint cannot establish that the owner receives the required decisions, usable practice checks, complete dispositions and result-to-commit mapping.",
        "evidence": "The supplied developer-tool-transcript.md directs review only to the exact-candidate test receipt. FREEZE-2.md:13-18 and 102-107 give hashes and selected exclusions. The supplied inputs contain no handoff content or independent receipt attesting to it.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "Exit 5 and R50 explicitly require this handoff at the intermediate checkpoint. A private delivery can remain private while its required contents are verified.",
        "reference": "exit:3,exit:5,mission",
        "related_to": []
      },
      "blocking_rationale": "The handoff and reasoned dispositions are required deliverables. Their completion cannot be inferred from the public evidence page or a readiness claim.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Private, reviewable evidence confirms R29 and Q4 at the top, per-item status, four-line R44-R46 summaries, the shorter practice sheet, all run and omission dispositions with commits, and the candidate ZIP and hashes.",
      "id": "R2-F12",
      "location": {
        "file": null,
        "line": null
      },
      "priority": "P2",
      "requested_correction": "Provide the controller with a private reviewable extract or equivalent content-verification receipt. Include reasons for outstanding R32 multi-point coverage, R35 controls, R37 local-area exit, R42 party fixture and R43 lifecycle work, plus the actual R41 disposition. Keep private artifacts out of the repository.",
      "requested_evidence": "A sanitized private handoff inventory and relevant excerpts demonstrating the five requested sections, each R50 completion or reason, and a matching frozen package hash. No raw game logs, binaries or private paths need to be published.",
      "title": "The required private handoff and R50 dispositions cannot be verified",
      "trigger": "The freeze is handed to the owner based on the public pages and developer summary alone."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r02-2f9074",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds finer headroom sampling, stricter quote checks, moving-route reconnection, held-click approval, scripted pointer support and expanded native scenarios. The original R49 evidence-page corrections are present. The second freeze reports measured success for items 1, 2 and exploration item 10, with items 3-9 remaining unmet. The exact-candidate offline gate passed. The safety and evidence findings prevent accepting the checkpoint.",
    "pending_later_phase_work": [
      "S17-2 saves.",
      "S17-3 disable and recovery cells.",
      "S17-4 controller qualification."
    ],
    "remaining_owner_review": [
      "R29 preflight form and Q4 arrival-overrun policy remain Howie's decisions. No implementation of either was required.",
      "Visual acceptance of the marker, glide, animation and text legibility.",
      "Physical-input and other hand checks that remain genuinely unavailable after the required bounded lab attempts.",
      "Final product acceptance and release decisions."
    ],
    "scope_reviewed": "Reviewed Stages 1-3 and Stage 4 items 1-3 across the full feature diff. Adjacent paths included standing versus moving placement, actual agent shifts, native passage holds and staged courses, mouse and pad approval, interrupted walks and timeout handling, path visualization and attack command attribution, teleport targeting, gather fallback commands, selection and combat transitions, wing-hit eligibility, lifecycle event handling and runtime verdict aggregation. I checked for false passes from absent prerequisites and distinguished failed lab verdicts, missing readings and outstanding later-phase work.",
    "unresolved_questions": [
      "Which native operation refused the original R44 order, and what were the measured height and cap at that point?",
      "What do the corrected attack distances and contemporaneous stored paths establish about the missed enemy clicks?",
      "What caused the recurring Flight-alone startup failures and the failed real-time Ctrl climb?",
      "The native inTime quote excess of 0.34-0.41 m remains undiagnosed in the published evidence."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
