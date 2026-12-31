<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r01-review part=1/2 sha256=6682bc43dbec1a22732a0371082d15b4e244237b5a75a01f187054981829983c -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `63d5461558`

**Decision:** `changes_required` — The exact-candidate offline gate passed, and the supplied records establish substantial two-stack testing. The candidate nevertheless contains an unapproved integration, a regression in pending climb confirmations and a practice check that can certify an unfinished session. Required qualification evidence and parts of the owner handoff are incomplete.

## Continuation for Claude
Resolve the source eligibility and inherited version conflict explicitly. Preserve the fallback and existing experimental results. If an approved composite is unavailable, use the mission's withheld-candidate path and identify exactly what each tested build contains. Correct or isolate the interruption regression and make the practice verdict distinguish genuine completion from cleanup. Supply the missing transaction, performance and journey evidence, reconcile the recorded failures and give the owner an executable, accurate practice sheet. The structured findings specify the observations needed. Preserve historical failures, existing tolerances, R29(b), Q4(b), attempt limits and all lab protections. A genuinely inaccessible prerequisite needs its precise remaining risk and smallest discriminating probe. No release, merge, rebaseline, live-game work or physical-controller qualification is requested.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The selected composite uses parked predecessors without an eligibility record
- Location: `docs/evidence/final/README.md:13`; acceptance: K1, K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The first review established the actual integration ancestry and compared it with K1.)
- Consequence: The owner cannot identify an eligible composite, determine which unresolved work it includes or reliably recover the last accepted combination.
- Evidence: Git shows parents 2c05d55b and 24bbb265. docs/evidence/final/README.md lines 11–18 and docs/PLAYTEST-CANDIDATE.md lines 3–14 and 164 acknowledge the parked inputs. The S19 evidence explicitly records outstanding findings requiring owner disposition. The local v0.1.6 tag and origin/main both resolve to 9b5cb3c385ebdb8a40c81c905491a466438e9dde, despite CONTROLS.md calling that merge tag-free.
- Trigger: Selecting the integrated DLL for the owner's practice or using it as the successor to the released baseline.
- Expected: Identify the newest accepted source, retain its known fallback, distinguish reviewed and experimental work, and integrate only eligible predecessors under the authorized process.
- Actual: c0950a9e is a two-parent merge of the assigned S28 tip and 24bbb265. The handoff says all ten drafts lack owner approval, S20 is blocked and the others are paused. No approval for integrating the S21 correction is supplied. The source table omits the draft-by-draft reviewed, tested, archived and remote identities and the associated open decisions. It directs the reader to unspecified review pages.
- Why it blocks / does not: K1 permits scoped integration only from approved predecessors and provides a separate reporting path when a safe composite is unavailable.
- Requested correction: Supply the approval and scope record for the integration if it exists. Otherwise withhold the composite as a qualified selection, preserve the experimental evidence and use the authorized non-destructive path to isolate unapproved work. Provide the draft graph, exact reviewed/tested/archive/tip identities, claimed features per build, fallback hashes and unresolved owner decisions. Correct the tag description.
- Requested evidence: A traceable source-selection table or graph tied to Git objects and approval records, plus the selected or withheld artifact identity and its corresponding test evidence. Preserve the prior branches and artifacts.

**R1-F2** · P2 · required_gap · blocks readiness — The inherited version conflict is missing from the final disposition
- Location: `docs/evidence/final/README.md:4`; acceptance: K1, K3
- Basis: `requirement` — mission,exit:3; origin: first_review (The conflict is inherited from the assigned successor and remains unresolved in this checkpoint.)
- Consequence: The final qualification silently resolves an explicit owner contract conflict and leaves two materially different 0.1.6 products without a recorded disposition.
- Evidence: Info.json, docs/PLAYTEST-CANDIDATE.md line 12 and docs/evidence/final/README.md line 4 retain 0.1.6. docs/evidence/s27/README.md lines 93–96 and docs/evidence/s28/README.md line 97 explicitly leave this conflict with the owner.
- Trigger: Accepting the draft under the unamended 0.1.5 instruction.
- Expected: Preserve newer work, flag conflicts and obtain a valid disposition for the version requirement before claiming compliance.
- Actual: The candidate and its assigned base use 0.1.6. The final handoff treats that choice as settled, although the effective mission explicitly says 0.1.5 and no amendment is listed.
- Why it blocks / does not: The newer release is good reason to preserve the existing files while resolving the conflict. It does not amend the enrolled mission.
- Requested correction: Expose the version conflict in the final decision and owner-decision list. Reconcile it through the authorized controller process or leave that qualification explicitly withheld. Avoid an unsupported downgrade or a new release action.
- Requested evidence: The governing disposition and matching manifest/build identity, or an explicit unresolved conflict with the affected qualification withheld.

**R1-F3** · P1 · defect · blocks readiness — Empty AI interruptions invalidate idle climb confirmations
- Location: `src/KingmakerFlight/Native/FlightAim.cs:569`; acceptance: K2
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightAim.cs; origin: first_review (The S21 integration introduced the narrower command-list eligibility test relative to B.)
- Consequence: An idle flyer with the pilot enabled can repeatedly receive a new preview instead of confirming a legal climb. The same empty interruption can invalidate a held confirmation.
- Evidence: FlightAim.cs lines 537–549, 569, 581–596 and 623. VerticalOrders.cs lines 101–106 return the preview before creating the motion. FlightPilot.cs lines 269–275 and 298–301 bind the offer to the epoch, as does FlightPanel.cs line 475. ClimbConfirmations.Same compares it. Before this change the predicated interruption was observed even in this interval. ClimbChecksScenario.cs lines 78–80 deliberately suppress the brain tick that exposed the original interruption problem.
- Trigger: Press Page Up for a risky climb while hovering in real-time combat, receive an empty inactive-brain InterruptAll before the second press, then confirm within five seconds.
- Expected: An interruption removing no command outside Stop or control lock preserves unchanged pending Flight approvals. Genuine command changes continue to invalidate them.
- Actual: FlightWorkOnList omits a pending keyboard climb offer and an idle held panel confirmation. With no active motion, route, marker, pad aim or pending takeoff, the new prefix skips observation. The postfix then handles an empty AI-only interruption as genuine and increments the command epoch. The second press no longer matches the offer, and a held panel click can become stale.
- Why it blocks / does not: This is a newly introduced failure of previously supported input and confirmation behavior.
- Requested correction: Include these pending approvals in the scoped interruption decision or otherwise prevent an empty AI-only interruption from changing their epoch. Preserve genuine Stop, lock, replacement, removal and prediction-list behavior without executing the game's predicate.
- Requested evidence: A regression through the actual dispatch path with an idle real-time flyer, pilot on and destinations off. Insert an empty AI-only interrupt between offer and confirmation and show exactly one roll and climb. Exercise a held panel press and matched genuine-interruption controls on both applicable stacks.

**R1-F4** · P1 · evidence_gap · blocks readiness — The new cutscene interruption behavior has no discriminating verification
- Location: `tests/KingmakerFlight.Tests/InterruptRuleTests.cs:20`; acceptance: K2
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The principal native behavioral change lacks a test that distinguishes it from its predecessor.)
- Consequence: The old adapter could pass the new test while leaving Flight orders active during genuine control loss. The one historical scenario known to encounter a dialogue lock cannot establish the corrected behavior.
- Evidence: InterruptRuleTests.cs lines 16–25 exercise EndsFlightOrder(true, 0, true) twice. FlightAim.cs lines 112–124 and 585 contain the new behavior. InterruptScenario.cs line 48 and runs 20261231T003231Z and 20261231T003403Z lack a lock event. docs/evidence/s22/README.md lines 29–32 identifies the camp cutscene. PLAYTEST-CANDIDATE.md lines 102–103 and 120 rely on pre-integration evidence.
- Trigger: A scripted control lock interrupts a character with a Flight order and no native command to remove.
- Expected: Verify that a genuine lock ends Flight work even with an empty command list, an ordinary empty AI interruption leaves it alone, and missing observers retain conservative behavior.
- Actual: The added control-lock test repeats the existing player's Stop input to the unchanged Boolean rule. The native interruption scenario exercises a scripted move, Stop, replacement, plain interruption and an empty predicate, but never the new CommandLockControls.OnRun path. The old camp formation result is reused on the premise that the merge changed nothing it exercises.
- Why it blocks / does not: The mission requires changed-path evidence and negative controls that fail on the old logic or a named false pass.
- Requested correction: Add a discriminating adapter or pipeline regression and obtain an authorized guarded observation of the lock and its paired control. Record observer installation and fallback separately. If the lock cannot be produced under the attempt rules, narrow the player-facing claim and identify the smallest valid next probe.
- Requested evidence: Per-actor evidence of lock entry, empty list, interruption outcome, release of control and the next legal action on both stacks where applicable. Show that removing the lock-specific behavior breaks the regression.

**R1-F5** · P1 · evidence_gap · blocks readiness — The failed launch and pre-integration comparisons lack auditable attempt evidence
- Location: `docs/evidence/final/README.md:27`; acceptance: K1, K2, K3
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The attempt inventory and supplied receipts differ in this first review.)
- Consequence: Restoration and release before the relaunch cannot be verified for that attempt. The claims that all failures were retained and none were new lack the comparison evidence needed to assess retry limits and regressions.
- Evidence: docs/evidence/final/README.md lines 24–32 lists final-1 through final-3 and the no-result relaunch. records/ begins with final-k2 and contains no 003209Z transaction or 20261230T200019Z Take record. RECEIPTS.md contains block preflights and provider identities. The separate no-result transaction in docs/evidence/s28/RECEIPTS.md illustrates the missing observations.
- Trigger: Checking the one permitted relaunch or relying on the assertion that no failure is new relative to final-1.
- Expected: Every attempt has its own sanitized summary or applicable recovery receipt, with exact identity, result, restoration and release. Comparisons and retries have identifiable evidence and reasons.
- Actual: The no-result launch 20261231T003209Z appears only in prose. The first three pre-integration blocks have preflight and provider lines without a complete result and transaction ledger. The cited first Take failure, repetition and historical comparisons cannot be reconciled from the supplied final records.
- Why it blocks / does not: The mission requires verification of restoration and release on every attempt, preservation of first failures and separate handling of no-result launches.
- Requested correction: Recover the existing guarded summary or recovery receipt for the failed launch and supply a compact attempt ledger for the earlier blocks, including skipped work, first failures, retries and discriminating setup differences. Qualify any comparison that cannot be substantiated. Do not rerun exhausted cells just to replace missing records.
- Requested evidence: The no-result attempt's own verdict, exit or termination state, contention, protected inventory, copy restoration, lock and reservation release, followed by the authorized relaunch ID. Include the earlier per-stack results supporting each reused claim and intermittent classification.

**R1-F6** · P1 · evidence_gap · blocks readiness — The final journey matrix omits required rule, input and hazard observations
- Location: `docs/PLAYTEST-CANDIDATE.md:116`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (Mapping the actual scenario checks to the K2 journey table exposed the missing distinctions.)
- Consequence: The party qualification misses interactions where movement, hazard membership, price, cancellation and subsequent input can diverge despite the reported neighboring passes.
- Evidence: The 56 final-k2 scenario identities and checks, especially 20261230T232438Z, 20261230T232938Z, 20261230T235256Z, 20261230T235533Z and the two s26-dust-open records. FlightLab.Common.ps1 lines 8092–8103 defines a grounded/airborne/landed Grease control. VALIDATION.md describes pilot turn, paid redirect and moving gamepad probes, including injected-input limitations.
- Trigger: Using the coverage table to assess the charter's rules, input and environment journeys.
- Expected: A small complementary set of exact-identity journeys demonstrates the surface/volume difference, maneuver price and log, and the required moving and rejected-input recovery cases on both supported stacks.
- Actual: The frozen battery omits several required journey distinctions. It supplies Glitterdust volume tests and floor geometry without a measured surface hazard. The sharp continuation in s19-next runs with the pilot off. The gamepad trace explicitly checks that no press dispatched a move, and its refusal, recovery and landing are stationary. The table does not account for the requested moving Land, rejected first destination with valid retry, or a priced and logged risky sharp turn.
- Why it blocks / does not: These are explicitly requested journey observations. A neighboring scenario or a historical result with another product identity cannot grant them.
- Requested correction: Complete the missing distinctions with eligible existing probes or materially different bounded setups. Map each requirement to a result, including the relevant interaction, actual input mechanism, forced outcomes, resource changes and next legal action. For genuinely blocked prerequisites preserve the history and state the precise risk and next probe.
- Requested evidence: Per-stack measured hazard membership before and after landing alongside the volume result, a pilot-enabled sharp maneuver with price and log, and input traces showing a rejected destination, valid retry and moving Land or refusal. Preserve the existing Q4(b) price checks and distinguish injected input from physical delivery.

**R1-F7** · P1 · evidence_gap · blocks readiness — The two save pairs leave major continuity requirements unverified
- Location: `docs/PLAYTEST-CANDIDATE.md:127`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The final battery was checked against the source-specific continuity requirements and the save contract.)
- Consequence: The owner cannot determine which source and recovery combinations survive a restart or mod change, or whether an unsafe moving save preserves the prior slot.
- Evidence: 20261231T010320Z through 011159Z show the two pairs per stack. s17-save-fight-write names the game's refusal, and s15-mass-pair-write identifies the harness request. The four reader records have null stage records. FLY-SPELL.md line 145 still lists Overland cold resume as unqualified. Existing guarded motion, learned-spell and absent/return trial contracts are present.
- Trigger: Saving during motion, loading a learned-spell flyer in a fresh process, recovering after loss or changing a supported mod configuration.
- Expected: Document source-specific loss, recovery, travel, save eligibility, fresh-process restore and supported removal/reinstallation with guarded transfer evidence and explicit open cells.
- Actual: The final continuity evidence consists principally of Wings after a fight and an explicitly requested Mass Fly pair. The combat writer observes the game's combat prohibition. The Mass Fly writer records ordinary=false. The supplied records do not establish Flight's moving-save refusal, learned Fly cold restore, Overland cold continuity, supported removal and return, or death/recovery on this product. Reader records omit the transfer observations.
- Why it blocks / does not: K2 requires continuity across the newly exposed sources and supported recovery routes. The current two pairs cannot establish that scope.
- Requested correction: Supply the applicable same-build, same-stack continuity journeys and sanitized writer-to-reader bindings. Distinguish ordinary spell admission from a lab request, voluntary disable from removal, and combat prohibition from Flight's save guard. Keep unsupported standalone removal out of the procedure and document blocked cases and their next safe probes.
- Requested evidence: Writer and reader IDs, archive identity, source and actor, saved and loaded state, relevant eligibility or refusal, previous-slot preservation where applicable, and first subsequent grounded or airborne action. Include the supported absent/return path and the remaining death, travel and source-specific risks.

**R1-F8** · P1 · defect · blocks readiness — The save and disable advice overstates the available protections
- Location: `docs/PLAYTEST-CANDIDATE.md:40`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The final player guidance was checked against the actual persistence and recovery paths.)
- Consequence: A player could rely on a save refusal that does not occur, attempt a rollback with a learned standalone spell, or expect a same-turn retry after disabling.
- Evidence: FlightPersistence.cs lines 124–132, docs/SAVE-LIFECYCLE.md lines 37–44, docs/evidence/s20/README.md lines 128–134 and FLY-SPELL.md lines 3 and 143–145 describe the restrictions. FlightApi.cs lines 101–104, FlightTravel.cs line 79 and FlightPilot.cs line 193 preserve the current turn's failures. CONTROLS.md line 353 says disable clears lockouts. The 0.1.6 release notes prescribe a disposable profile.
- Trigger: Following the handoff to save during a grounded passage walk, downgrade after learning Overland Flight or retry a failed maneuver after toggling Flight.
- Expected: Describe the tested conditions for refusal and resume, the defining-build dependency of learned standalone spells, and what a disable actually resets.
- Actual: The handoff says Flight refuses saves while anyone is travelling and a resting hover loads at the same height. The guard steps aside when nobody is Flight-owned, including the grounded passage walk. Resume depends on valid source, admission, placement and other checks. The page recommends keeping 0.1.6 for a campaign without explaining that the fallback lacks candidate-only spell definitions. The linked troubleshooting also promises that disable clears maneuver lockouts even though a turn's failed maneuvers survive.
- Why it blocks / does not: Accurate save dependencies, mod changes and safe recovery guidance are required parts of K3.
- Requested correction: Narrow the claims to tested sources and conditions. Explain grounded movement, conditional resume and grounded fallback. State that a save containing a candidate-only standalone spell requires its defining build and cannot safely be rolled back merely because both builds say 0.1.6. Preserve the separate pre-learning save and experimental-use warning. Correct the same-turn disable guidance.
- Requested evidence: Reconciled playtest, controls and spell guidance linked to the applicable source-specific receipts or explicitly labeled limitations, including a safe recovery sequence for each supported mod change.

**R1-F9** · P2 · evidence_gap · blocks readiness — Performance passes are reported without the required measurements
- Location: `docs/PLAYTEST-CANDIDATE.md:134`; acceptance: K2
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The cost check predicates and the delivered measurement records were compared with the requested performance report.)
- Consequence: A stationary or repeatedly reissued moving window could satisfy the reported checks, and the owner cannot assess recurring path work or the overhead remaining after disable.
- Evidence: 20261230T234903Z and 20261230T235050Z, QualifyCostScenario.cs lines 119–149 and its CostWindow implementation. FlightApi.Enable starts observers and Disable retains the host. FallObserver.Stop is in Shutdown. The s17-disable checks cover movement and speed restoration.
- Trigger: Evaluating the cost of flight during movement or the residual cost of leaving the mod disabled.
- Expected: Compare equivalent ground, hover and actual movement windows, record measurable costs and route activity, and account for observers and work after disable.
- Actual: Both cost records have null stage data and only three check outcomes. No frame-time, allocation, collection or moving route-request measurements are supplied. The probe accepts a flying window by frame counts and retries orders when motion stops. Its no-repeat check covers idle hover only. The disable results do not characterize persistent observers or their residual work.
- Why it blocks / does not: The mission expressly requires recording these measurements and evaluating persistent work. The two idle invariants alone cannot establish them.
- Requested correction: Extract sanitized measurements from the existing records where available. Verify actual movement and report route/preview activity relative to orders, plus retained observers and observed work after disable. State counter limitations without imposing a new time budget.
- Requested evidence: Per-stack sample durations and counts, frame mean and p95, available allocation and collection measurements, movement progress, route requests and an after-disable comparison sufficient to distinguish expected work from repeated requests.

**R1-F10** · P2 · defect · blocks readiness — The handoff misidentifies failed prerequisites and omits a usable defect reproduction
- Location: `docs/PLAYTEST-CANDIDATE.md:149`; acceptance: K2, K3
- Basis: `requirement` — mission,exit:2,exit:3; origin: first_review (The per-stack narrative conflicts with the supplied check and actor records.)
- Consequence: The owner would investigate the wrong setup, miss a successful adjacent result and be unable to reproduce the outstanding formation defect from the handoff.
- Evidence: 20261230T225815Z and 230739Z, CombatRules.cs lines 183–191 and CombatReliabilityScenario.cs lines 926–944 require less than 0.1 m. WalkOwnerScenario.cs lines 62–70 emits historical placeholders. Both 20261231T000717Z and 001352Z contain passing descent inTime and late checks. The exit is in the failed gather verdicts. Formation runs 004020Z and 004407Z record three on-side orders compared with four off-side, with the Wings outbound missing.
- Trigger: Following the retained-failure list to reproduce a spent approach, passage reversal or formation failure.
- Expected: Separate each stack's observed prerequisite and result, distinguish historical placeholders from newer setups, and give a concrete failure reproduction and next discriminating action.
- Actual: The page attributes both spent-movement misses to unavailable geometry and calls them the same on both stacks. Flight alone actually misses the walker comparison because the disabled walker has 0.107774921 m left, while its flyer passes. Call of the Wild misses the flyer at 0.103865273 m, while its walker comparison passes. The page also leaves the descent reversals described only as blocked despite the later passage checks, credits exits to the passage scenario and gives no reproducible remaining defect with its next action.
- Why it blocks / does not: Per-feature results, retained failures, actual remaining risks and one reproducible defect with the next action are explicit handoff requirements.
- Requested correction: Reconcile the table and failure list with the actual actors, thresholds and run IDs. Keep the obstructed-target miss separate. Credit the newer passage checks within their demonstrated scope and keep the failed exit teardown visible. Describe one remaining defect, such as the destinations-on missing Wings dispatch, with setup, steps, expected and actual behavior, passing neighbor and next probe.
- Requested evidence: A corrected per-stack mapping to the retained records and named verifier or harness outcomes, including the formation reproduction and a next action that respects prior attempt limits.

**R1-F11** · P1 · defect · blocks readiness — Combat practice can certify a calm end while Flight work remains active
- Location: `tools/RuntimeHarness/CombatPractice.cs:70`; acceptance: K3
- Basis: `protected_guarantee` — guarantee:false_readiness,instruction:docs/VALIDATION.md; origin: first_review (The new practice scenario and gate were checked for a misleading pass during pending Flight work.)
- Consequence: A rehearsal receipt can certify a calm end during an unfinished edit or descent, or certify the wrong setup charge. Cleanup can conceal the state at timer expiry.
- Evidence: CombatPractice.cs lines 52–59 and 70–81, FlightApi.cs lines 377, 699 and 798–803, FlightAim.cs lines 810 and 3769–3777. FlightLab.Common.ps1 lines 6838 and 8312 count passing prefixes. The two successful combat practice records contain null stage records.
- Trigger: The five-minute timer expires while the stationary flyer is editing an aim or descending vertically, or the result contains two ready checks and no clear check.
- Expected: Judge the actual pre-cleanup flight and input state and require distinct ready and clear evidence. Bind any claimed movement charge to the observed turn and balance.
- Actual: CombatPractice.Calm checks the native walk flag, AimCapturing and gamepad mode. FlightAim.Capturing always returns false. A vertical Flight order or an aim awaiting confirmation can therefore be active when clear passes. Teardown can subsequently land the flyer. The script requires any two passing practice combat prefixes, allowing duplicate ready checks to replace a missing clear. The advertised first-turn charge is also only bounded by after > 7 and the supplied practice records omit its values.
- Why it blocks / does not: The practice receipt explicitly promises a calm end and a specific first-turn setup. Its predicates do not establish those claims.
- Requested correction: Use live aim, pending commitment, motion, release and relevant input state to establish calm completion before teardown. Require distinct ready and clear checks. Check or narrow the advertised movement delta and retain the sanitized setup, timer and end readings.
- Requested evidence: Negative controls for timer expiry during a Ctrl edit and vertical order, a missing clear replaced by duplicate ready, and an incorrect setup balance. Provide successful guarded rehearsals on both stacks with the pre-cleanup observations and no claim of human input.

**R1-F12** · P1 · required_gap · blocks readiness — The private practice commands omit required identity and preflight steps
- Location: `docs/PLAYTEST-CANDIDATE.md:51`; acceptance: K3
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The supplied operator commands were compared with the actual guarded workflow.)
- Consequence: An operator following the page can build a different commit, omit mandatory continuity checks or use an unpinned practice fixture or provider while believing the rehearsed setup was reproduced.
- Evidence: PLAYTEST-CANDIDATE.md lines 51–73. Invoke-NativeGate.ps1 builds the current commit. Invoke-NativeScenario.ps1 lines 78–81 and 114 apply the special seed and roster checks to selected scenarios. Test-NativePreflight.ps1 separately verifies the exact gate, package, provider, seed and protected continuity. RECEIPTS.md identifies the rehearsed practice build as 0091b8bd8697dae5afbfdf7d5e5c8c2d3d168126.
- Trigger: Starting either practice session by copying the commands from the owner page.
- Expected: A supervisor can reproduce the exact rehearsed build on either stack through the full authorized sequence and stop on any identity or continuity mismatch.
- Actual: The two launch recipes invoke the native gate directly from an unspecified branch checkout. They omit the exact practice-capable commit, runtime loader identity, fixture and harness identities, successful exact-commit test prerequisite and protected no-launch preflight. The named product source e63cf9a9 predates combat practice.
- Why it blocks / does not: K3 requires a reproducible private practice path with exact loader, SHA, flags and commands, and the working agreement requires the protected preflight before game work.
- Requested correction: Add the clean practice-capable source and package identities, actual runtime loader identity separate from compile pins, fixture and provider pins, flags and exact gate/preflight sequence for each stack. Link the matching receipts and specify stopping on mismatch without accepting a new baseline.
- Requested evidence: A self-contained or precisely linked guarded recipe whose selected commit includes both practices and whose recorded preflight identities agree with the rehearsal records. Retain the existing safety boundaries.

**R1-F13** · P2 · defect · blocks readiness — The ten-minute checklist cannot reliably produce its expected combat observations
- Location: `docs/PLAYTEST-CANDIDATE.md:90`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The owner checklist was compared with the actual scene setup and player-visible reach behavior.)
- Consequence: The owner can follow the sheet exactly and never exercise the intended flight approach or see its promised signal, producing misleading feedback about working mechanics.
- Evidence: Practice.cs runs Gallery for 180 seconds then Aisle for 240 seconds. CeilingPoints.cs identifies Gallery as PA1 in Irovetti's palace and Aisle as TR2. CombatReliabilityScenario.cs lines 240–247 place the opponents. The s19-next records report 10.144 m. NATIVE-CONTRACT.md lines 55–62 describes half-weight vertical reach, ReachGuard.cs lines 307–313 limits displayed refusals to player orders, and s19-height uses 5 m.
- Trigger: Following the checklist from the first visible movement or combat frame without additional unstated setup.
- Expected: Give sequential, achievable steps matched to each session's timers, starting state, range, movement budget and observable feedback.
- Actual: The checklist interleaves two separate guarded sessions even though Gallery runs directly into Aisle. Combat starts grounded with the three enemies placed about 8–9.49 m away, within the measured 10.144 m Acid Splash radius. The checklist gives no positioning, takeoff or spending steps for the advertised refusal. It expects an enemy melee refusal message at 2–3 m, where native reach can still succeed and AI refusals are diagnostic only.
- Why it blocks / does not: The requested practice path must let the owner reach the stated observations within its actual sessions.
- Requested correction: Organize the checklist by session and actual area. Include the airborne repositioning and expenditure needed for an out-of-range attempt, use a demonstrated height and weapon for the reach check, and distinguish a player refusal from an enemy choosing another action. Leave physical delivery and subjective appearance to the owner.
- Requested evidence: A walkthrough reconciled with the staged starting state, ranges, turn budget and measured low/high controls. Identify any conditional or owner-only observation explicitly.

#### Evidence assessment

- **Inspected:** Mission, dispatch, empty prior ledger, developer report, transcript guide, exact gate receipt and log, AGENTS.md, CLAUDE.md, validation policy, native contract and reservation rules.; Full feature change set, integration history, available local remote-tracking refs and release tag, S18 carried risks, relevant S19–S28 evidence, final receipts, controls, maneuverability, spell and save guidance.; Native interruption hooks and lifecycle, key and panel confirmations, Wings activation, practice and combat setup, scenario dispatch, verdict contracts, cost probe, save trials, persistence and guarded launch scripts.
- **Executed verification:** Confirmed the controller's scripts/Test.ps1 receipt for 63d5461558bc9b0e101c9208049ca2129badd414, exit 0, unchanged worktree, 296.4 seconds. The log SHA-256 matches 65f6dca6ee798365d3366dab7c4979353da92dd50088876a53b8f2b95046aae0. The three suites passed 960/960, 7/7 and 122/122.; Compared Git ancestry, the integration patch and subsequent changes. The product/test patch from B matches the S21 correction. The product sources are unchanged from e63cf9a9 through H. The gate reports product SHA-256 b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5.; Inspected all 68 added native records against the block receipts. The 56 final-k2 results comprise 42 passes and 14 failed verdicts. Four initial practice failures are retained and four subsequent practice runs pass. Four earlier S21 records are separate. All 64 supplied final records report clean restoration, unchanged owner inventory, no owner writes and released locks and reservations.; Matched the recorded product, harness, fixture and pinned Call of the Wild identities to their respective blocks. Confirmed the two writer/reader pairs on each stack at the scripted-verdict level, along with the retained failed and unshown cells.
- **Source inspection only:** The pending-offer epoch regression and the practice calm-end false pass follow from the changed dispatch and state checks. They were not reproduced in a running game here.; Control-lock handling, observer fallback, persistence eligibility, disable observer lifetime and practice scene geometry were traced through source and compared with the available records.
- **Required gaps:** Approved predecessor and version disposition, complete draft provenance and owner decisions.; Discriminating interruption and practice regression evidence.; Attempt-level closure and comparison evidence, missing party journeys, continuity and performance observations.; Accurate, reproducible practice instructions and per-stack reconciliation of remaining risks.
- **Limitations:** Review was read-only. No build, native run, installation, network operation or independent game observation was performed.; The foreground developer transcript is withheld. Native execution was assessed from the sanitized candidate records and receipts. Private logs, archive contents, captures, runtime loader files and external draft review records were unavailable.; The supplied records do not include the failed Steam launch's transaction or the full pre-integration attempt ledger. Several scenario records contain check names and outcomes without the underlying measurements.; No physical controller, owner input, visual acceptance or campaign qualification was observed. Local remote-tracking refs establish the snapshot's recorded ancestry only.

#### Summary

- **Delivered behavior:** A scoped S21 correction was brought into the S28 stack, with unchanged experimental defaults and a consistent product DLL across the final batteries. The draft adds guarded combat practice, repairs both practice setups, retains their initial failures and supplies substantial two-stack evidence. The offline gate passes. Formation failures, unshown prerequisites and failed gather teardown verdicts remain visible. The supplied evidence supports an experimental partial result.
- **Scope reviewed:** Reviewed the complete feature change set and its evidence against K1–K3. Adjacent paths included inactive-brain ticks, Stop, control locks, prediction lists, command replacement, Wings submission, vertical orders, held panel and key offers, combat setup and reach, gamepad and formation input, source watches, practice cleanup, save transfer and restoration, cost sampling, disable/unload observers, verifier contracts and protected preflight. Checked the distinction between a real game result, a passing harness predicate, an unshown prerequisite and a historical failure.
- **Pending later-phase work:** none
- **Unresolved questions:** Which integrated predecessors have an approval record applicable to this enrollment?; What is the authorized disposition of the literal 0.1.5 requirement against the inherited 0.1.6 release?; Can the missing attempt and measurement records be recovered from the existing guarded evidence without repeating exhausted trials?
- **Remaining owner review:** Disposition of the parked predecessor drafts and the enrolled version conflict through the authorized process.; Physical controller delivery, visual quality, usability and the owner's own assessment of the revised practice sessions.; Any eventual campaign or release decision remains outside this qualification.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c9eb-e9ab-71a1-b55f-e84c01c722c2`, duration 852.5s, response sha256 `4a1bd86fa2897e72e0fef97be6a10619cb4241616914ab261c505213675b8ddb`, request `kingmaker-flight-claude-flight-final-20261230212033-4e06-r01-d12419`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "63d5461558bc9b0e101c9208049ca2129badd414",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The exact-candidate offline gate passed, and the supplied records establish substantial two-stack testing. The candidate nevertheless contains an unapproved integration, a regression in pending climb confirmations and a practice check that can certify an unfinished session. Required qualification evidence and parts of the owner handoff are incomplete.\n\n## Continuation for Claude\nResolve the source eligibility and inherited version conflict explicitly. Preserve the fallback and existing experimental results. If an approved composite is unavailable, use the mission's withheld-candidate path and identify exactly what each tested build contains. Correct or isolate the interruption regression and make the practice verdict distinguish genuine completion from cleanup. Supply the missing transaction, performance and journey evidence, reconcile the recorded failures and give the owner an executable, accurate practice sheet. The structured findings specify the observations needed. Preserve historical failures, existing tolerances, R29(b), Q4(b), attempt limits and all lab protections. A genuinely inaccessible prerequisite needs its precise remaining risk and smallest discriminating probe. No release, merge, rebaseline, live-game work or physical-controller qualification is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's scripts/Test.ps1 receipt for 63d5461558bc9b0e101c9208049ca2129badd414, exit 0, unchanged worktree, 296.4 seconds. The log SHA-256 matches 65f6dca6ee798365d3366dab7c4979353da92dd50088876a53b8f2b95046aae0. The three suites passed 960/960, 7/7 and 122/122.",
      "Compared Git ancestry, the integration patch and subsequent changes. The product/test patch from B matches the S21 correction. The product sources are unchanged from e63cf9a9 through H. The gate reports product SHA-256 b1dd925578f76a5fb8c864349cb07c6908bd28cc61dd674000a81b40fe2514a5.",
      "Inspected all 68 added native records against the block receipts. The 56 final-k2 results comprise 42 passes and 14 failed verdicts. Four initial practice failures are retained and four subsequent practice runs pass. Four earlier S21 records are separate. All 64 supplied final records report clean restoration, unchanged owner inventory, no owner writes and released locks and reservations.",
      "Matched the recorded product, harness, fixture and pinned Call of the Wild identities to their respective blocks. Confirmed the two writer/reader pairs on each stack at the scripted-verdict level, along with the retained failed and unshown cells."
    ],
    "inspected": [
      "Mission, dispatch, empty prior ledger, developer report, transcript guide, exact gate receipt and log, AGENTS.md, CLAUDE.md, validation policy, native contract and reservation rules.",
      "Full feature change set, integration history, available local remote-tracking refs and release tag, S18 carried risks, relevant S19\u2013S28 evidence, final receipts, controls, maneuverability, spell and save guidance.",
      "Native interruption hooks and lifecycle, key and panel confirmations, Wings activation, practice and combat setup, scenario dispatch, verdict contracts, cost probe, save trials, persistence and guarded launch scripts."
    ],
    "limitations": [
      "Review was read-only. No build, native run, installation, network operation or independent game observation was performed.",
      "The foreground developer transcript is withheld. Native execution was assessed from the sanitized candidate records and receipts. Private logs, archive contents, captures, runtime loader files and external draft review records were unavailable.",
      "The supplied records do not include the failed Steam launch's transaction or the full pre-integration attempt ledger. Several scenario records contain check names and outcomes without the underlying measurements.",
      "No physical controller, owner input, visual acceptance or campaign qualification was observed. Local remote-tracking refs establish the snapshot's recorded ancestry only."
    ],
    "required_gaps": [
      "Approved predecessor and version disposition, complete draft provenance and owner decisions.",
      "Discriminating interruption and practice regression evidence.",
      "Attempt-level closure and comparison evidence, missing party journeys, continuity and performance observations.",
      "Accurate, reproducible practice instructions and per-stack reconciliation of remaining risks."
    ],
    "source_inspection_only": [
      "The pending-offer epoch regression and the practice calm-end false pass follow from the changed dispatch and state checks. They were not reproduced in a running game here.",
      "Control-lock handling, observer fallback, persistence eligibility, disable observer lifetime and practice scene geometry were traced through source and compared with the available records."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "K1",
        "K3"
      ],
      "actual": "c0950a9e is a two-parent merge of the assigned S28 tip and 24bbb265. The handoff says all ten drafts lack owner approval, S20 is blocked and the others are paused. No approval for integrating the S21 correction is supplied. The source table omits the draft-by-draft reviewed, tested, archived and remote identities and the associated open decisions. It directs the reader to unspecified review pages.",
      "basis": {
        "consequence": "The owner cannot identify an eligible composite, determine which unresolved work it includes or reliably recover the last accepted combination.",
        "evidence": "Git shows parents 2c05d55b and 24bbb265. docs/evidence/final/README.md lines 11\u201318 and docs/PLAYTEST-CANDIDATE.md lines 3\u201314 and 164 acknowledge the parked inputs. The S19 evidence explicitly records outstanding findings requiring owner disposition. The local v0.1.6 tag and origin/main both resolve to 9b5cb3c385ebdb8a40c81c905491a466438e9dde, despite CONTROLS.md calling that merge tag-free.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review established the actual integration ancestry and compared it with K1.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "K1 permits scoped integration only from approved predecessors and provides a separate reporting path when a safe composite is unavailable.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Identify the newest accepted source, retain its known fallback, distinguish reviewed and experimental work, and integrate only eligible predecessors under the authorized process.",
      "id": "R1-F1",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 13
      },
      "priority": "P1",
      "requested_correction": "Supply the approval and scope record for the integration if it exists. Otherwise withhold the composite as a qualified selection, preserve the experimental evidence and use the authorized non-destructive path to isolate unapproved work. Provide the draft graph, exact reviewed/tested/archive/tip identities, claimed features per build, fallback hashes and unresolved owner decisions. Correct the tag description.",
      "requested_evidence": "A traceable source-selection table or graph tied to Git objects and approval records, plus the selected or withheld artifact identity and its corresponding test evidence. Preserve the prior branches and artifacts.",
      "title": "The selected composite uses parked predecessors without an eligibility record",
      "trigger": "Selecting the integrated DLL for the owner's practice or using it as the successor to the released baseline."
    },
    {
      "acceptance_ids": [
        "K1",
        "K3"
      ],
      "actual": "The candidate and its assigned base use 0.1.6. The final handoff treats that choice as settled, although the effective mission explicitly says 0.1.5 and no amendment is listed.",
      "basis": {
        "consequence": "The final qualification silently resolves an explicit owner contract conflict and leaves two materially different 0.1.6 products without a recorded disposition.",
        "evidence": "Info.json, docs/PLAYTEST-CANDIDATE.md line 12 and docs/evidence/final/README.md line 4 retain 0.1.6. docs/evidence/s27/README.md lines 93\u201396 and docs/evidence/s28/README.md line 97 explicitly leave this conflict with the owner.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The conflict is inherited from the assigned successor and remains unresolved in this checkpoint.",
        "reference": "mission,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The newer release is good reason to preserve the existing files while resolving the conflict. It does not amend the enrolled mission.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Preserve newer work, flag conflicts and obtain a valid disposition for the version requirement before claiming compliance.",
      "id": "R1-F2",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 4
      },
      "priority": "P2",
      "requested_correction": "Expose the version conflict in the final decision and owner-decision list. Reconcile it through the authorized controller process or leave that qualification explicitly withheld. Avoid an unsupported downgrade or a new release action.",
      "requested_evidence": "The governing disposition and matching manifest/build identity, or an explicit unresolved conflict with the affected qualification withheld.",
      "title": "The inherited version conflict is missing from the final disposition",
      "trigger": "Accepting the draft under the unamended 0.1.5 instruction."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "FlightWorkOnList omits a pending keyboard climb offer and an idle held panel confirmation. With no active motion, route, marker, pad aim or pending takeoff, the new prefix skips observation. The postfix then handles an empty AI-only interruption as genuine and increments the command epoch. The second press no longer matches the offer, and a held panel click can become stale.",
      "basis": {
        "consequence": "An idle flyer with the pilot enabled can repeatedly receive a new preview instead of confirming a legal climb. The same empty interruption can invalidate a held confirmation.",
        "evidence": "FlightAim.cs lines 537\u2013549, 569, 581\u2013596 and 623. VerticalOrders.cs lines 101\u2013106 return the preview before creating the motion. FlightPilot.cs lines 269\u2013275 and 298\u2013301 bind the offer to the epoch, as does FlightPanel.cs line 475. ClimbConfirmations.Same compares it. Before this change the predicated interruption was observed even in this interval. ClimbChecksScenario.cs lines 78\u201380 deliberately suppress the brain tick that exposed the original interruption problem.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The S21 integration introduced the narrower command-list eligibility test relative to B.",
        "reference": "file:src/KingmakerFlight/Native/FlightAim.cs",
        "related_to": []
      },
      "blocking_rationale": "This is a newly introduced failure of previously supported input and confirmation behavior.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An interruption removing no command outside Stop or control lock preserves unchanged pending Flight approvals. Genuine command changes continue to invalidate them.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 569
      },
      "priority": "P1",
      "requested_correction": "Include these pending approvals in the scoped interruption decision or otherwise prevent an empty AI-only interruption from changing their epoch. Preserve genuine Stop, lock, replacement, removal and prediction-list behavior without executing the game's predicate.",
      "requested_evidence": "A regression through the actual dispatch path with an idle real-time flyer, pilot on and destinations off. Insert an empty AI-only interrupt between offer and confirmation and show exactly one roll and climb. Exercise a held panel press and matched genuine-interruption controls on both applicable stacks.",
      "title": "Empty AI interruptions invalidate idle climb confirmations",
      "trigger": "Press Page Up for a risky climb while hovering in real-time combat, receive an empty inactive-brain InterruptAll before the second press, then confirm within five seconds."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The added control-lock test repeats the existing player's Stop input to the unchanged Boolean rule. The native interruption scenario exercises a scripted move, Stop, replacement, plain interruption and an empty predicate, but never the new CommandLockControls.OnRun path. The old camp formation result is reused on the premise that the merge changed nothing it exercises.",
      "basis": {
        "consequence": "The old adapter could pass the new test while leaving Flight orders active during genuine control loss. The one historical scenario known to encounter a dialogue lock cannot establish the corrected behavior.",
        "evidence": "InterruptRuleTests.cs lines 16\u201325 exercise EndsFlightOrder(true, 0, true) twice. FlightAim.cs lines 112\u2013124 and 585 contain the new behavior. InterruptScenario.cs line 48 and runs 20261231T003231Z and 20261231T003403Z lack a lock event. docs/evidence/s22/README.md lines 29\u201332 identifies the camp cutscene. PLAYTEST-CANDIDATE.md lines 102\u2013103 and 120 rely on pre-integration evidence.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The principal native behavioral change lacks a test that distinguishes it from its predecessor.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission requires changed-path evidence and negative controls that fail on the old logic or a named false pass.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify that a genuine lock ends Flight work even with an empty command list, an ordinary empty AI interruption leaves it alone, and missing observers retain conservative behavior.",
      "id": "R1-F4",
      "location": {
        "file": "tests/KingmakerFlight.Tests/InterruptRuleTests.cs",
        "line": 20
      },
      "priority": "P1",
      "requested_correction": "Add a discriminating adapter or pipeline regression and obtain an authorized guarded observation of the lock and its paired control. Record observer installation and fallback separately. If the lock cannot be produced under the attempt rules, narrow the player-facing claim and identify the smallest valid next probe.",
      "requested_evidence": "Per-actor evidence of lock entry, empty list, interruption outcome, release of control and the next legal action on both stacks where applicable. Show that removing the lock-specific behavior breaks the regression.",
      "title": "The new cutscene interruption behavior has no discriminating verification",
      "trigger": "A scripted control lock interrupts a character with a Flight order and no native command to remove."
    },
    {
      "acceptance_ids": [
        "K1",
        "K2",
        "K3"
      ],
      "actual": "The no-result launch 20261231T003209Z appears only in prose. The first three pre-integration blocks have preflight and provider lines without a complete result and transaction ledger. The cited first Take failure, repetition and historical comparisons cannot be reconciled from the supplied final records.",
      "basis": {
        "consequence": "Restoration and release before the relaunch cannot be verified for that attempt. The claims that all failures were retained and none were new lack the comparison evidence needed to assess retry limits and regressions.",
        "evidence": "docs/evidence/final/README.md lines 24\u201332 lists final-1 through final-3 and the no-result relaunch. records/ begins with final-k2 and contains no 003209Z transaction or 20261230T200019Z Take record. RECEIPTS.md contains block preflights and provider identities. The separate no-result transaction in docs/evidence/s28/RECEIPTS.md illustrates the missing observations.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The attempt inventory and supplied receipts differ in this first review.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission requires verification of restoration and release on every attempt, preservation of first failures and separate handling of no-result launches.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Every attempt has its own sanitized summary or applicable recovery receipt, with exact identity, result, restoration and release. Comparisons and retries have identifiable evidence and reasons.",
      "id": "R1-F5",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 27
      },
      "priority": "P1",
      "requested_correction": "Recover the existing guarded summary or recovery receipt for the failed launch and supply a compact attempt ledger for the earlier blocks, including skipped work, first failures, retries and discriminating setup differences. Qualify any comparison that cannot be substantiated. Do not rerun exhausted cells just to replace missing records.",
      "requested_evidence": "The no-result attempt's own verdict, exit or termination state, contention, protected inventory, copy restoration, lock and reservation release, followed by the authorized relaunch ID. Include the earlier per-stack results supporting each reused claim and intermittent classification.",
      "title": "The failed launch and pre-integration comparisons lack auditable attempt evidence",
      "trigger": "Checking the one permitted relaunch or relying on the assertion that no failure is new relative to final-1."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The frozen battery omits several required journey distinctions. It supplies Glitterdust volume tests and floor geometry without a measured surface hazard. The sharp continuation in s19-next runs with the pilot off. The gamepad trace explicitly checks that no press dispatched a move, and its refusal, recovery and landing are stationary. The table does not account for the requested moving Land, rejected first destination with valid retry, or a priced and logged risky sharp turn.",
      "basis": {
        "consequence": "The party qualification misses interactions where movement, hazard membership, price, cancellation and subsequent input can diverge despite the reported neighboring passes.",
        "evidence": "The 56 final-k2 scenario identities and checks, especially 20261230T232438Z, 20261230T232938Z, 20261230T235256Z, 20261230T235533Z and the two s26-dust-open records. FlightLab.Common.ps1 lines 8092\u20138103 defines a grounded/airborne/landed Grease control. VALIDATION.md describes pilot turn, paid redirect and moving gamepad probes, including injected-input limitations.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Mapping the actual scenario checks to the K2 journey table exposed the missing distinctions.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "These are explicitly requested journey observations. A neighboring scenario or a historical result with another product identity cannot grant them.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A small complementary set of exact-identity journeys demonstrates the surface/volume difference, maneuver price and log, and the required moving and rejected-input recovery cases on both supported stacks.",
      "id": "R1-F6",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 116
      },
      "priority": "P1",
      "requested_correction": "Complete the missing distinctions with eligible existing probes or materially different bounded setups. Map each requirement to a result, including the relevant interaction, actual input mechanism, forced outcomes, resource changes and next legal action. For genuinely blocked prerequisites preserve the history and state the pr

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r01-review part=2/2 sha256=ac6155cfd97a674bd6836388dc1c336275f936530c5c15ea200541f00d3c9ff5 -->
_Part 2 of 2._

ecise risk and next probe.",
      "requested_evidence": "Per-stack measured hazard membership before and after landing alongside the volume result, a pilot-enabled sharp maneuver with price and log, and input traces showing a rejected destination, valid retry and moving Land or refusal. Preserve the existing Q4(b) price checks and distinguish injected input from physical delivery.",
      "title": "The final journey matrix omits required rule, input and hazard observations",
      "trigger": "Using the coverage table to assess the charter's rules, input and environment journeys."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The final continuity evidence consists principally of Wings after a fight and an explicitly requested Mass Fly pair. The combat writer observes the game's combat prohibition. The Mass Fly writer records ordinary=false. The supplied records do not establish Flight's moving-save refusal, learned Fly cold restore, Overland cold continuity, supported removal and return, or death/recovery on this product. Reader records omit the transfer observations.",
      "basis": {
        "consequence": "The owner cannot determine which source and recovery combinations survive a restart or mod change, or whether an unsafe moving save preserves the prior slot.",
        "evidence": "20261231T010320Z through 011159Z show the two pairs per stack. s17-save-fight-write names the game's refusal, and s15-mass-pair-write identifies the harness request. The four reader records have null stage records. FLY-SPELL.md line 145 still lists Overland cold resume as unqualified. Existing guarded motion, learned-spell and absent/return trial contracts are present.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The final battery was checked against the source-specific continuity requirements and the save contract.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 requires continuity across the newly exposed sources and supported recovery routes. The current two pairs cannot establish that scope.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Document source-specific loss, recovery, travel, save eligibility, fresh-process restore and supported removal/reinstallation with guarded transfer evidence and explicit open cells.",
      "id": "R1-F7",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 127
      },
      "priority": "P1",
      "requested_correction": "Supply the applicable same-build, same-stack continuity journeys and sanitized writer-to-reader bindings. Distinguish ordinary spell admission from a lab request, voluntary disable from removal, and combat prohibition from Flight's save guard. Keep unsupported standalone removal out of the procedure and document blocked cases and their next safe probes.",
      "requested_evidence": "Writer and reader IDs, archive identity, source and actor, saved and loaded state, relevant eligibility or refusal, previous-slot preservation where applicable, and first subsequent grounded or airborne action. Include the supported absent/return path and the remaining death, travel and source-specific risks.",
      "title": "The two save pairs leave major continuity requirements unverified",
      "trigger": "Saving during motion, loading a learned-spell flyer in a fresh process, recovering after loss or changing a supported mod configuration."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The handoff says Flight refuses saves while anyone is travelling and a resting hover loads at the same height. The guard steps aside when nobody is Flight-owned, including the grounded passage walk. Resume depends on valid source, admission, placement and other checks. The page recommends keeping 0.1.6 for a campaign without explaining that the fallback lacks candidate-only spell definitions. The linked troubleshooting also promises that disable clears maneuver lockouts even though a turn's failed maneuvers survive.",
      "basis": {
        "consequence": "A player could rely on a save refusal that does not occur, attempt a rollback with a learned standalone spell, or expect a same-turn retry after disabling.",
        "evidence": "FlightPersistence.cs lines 124\u2013132, docs/SAVE-LIFECYCLE.md lines 37\u201344, docs/evidence/s20/README.md lines 128\u2013134 and FLY-SPELL.md lines 3 and 143\u2013145 describe the restrictions. FlightApi.cs lines 101\u2013104, FlightTravel.cs line 79 and FlightPilot.cs line 193 preserve the current turn's failures. CONTROLS.md line 353 says disable clears lockouts. The 0.1.6 release notes prescribe a disposable profile.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final player guidance was checked against the actual persistence and recovery paths.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Accurate save dependencies, mod changes and safe recovery guidance are required parts of K3.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Describe the tested conditions for refusal and resume, the defining-build dependency of learned standalone spells, and what a disable actually resets.",
      "id": "R1-F8",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 40
      },
      "priority": "P1",
      "requested_correction": "Narrow the claims to tested sources and conditions. Explain grounded movement, conditional resume and grounded fallback. State that a save containing a candidate-only standalone spell requires its defining build and cannot safely be rolled back merely because both builds say 0.1.6. Preserve the separate pre-learning save and experimental-use warning. Correct the same-turn disable guidance.",
      "requested_evidence": "Reconciled playtest, controls and spell guidance linked to the applicable source-specific receipts or explicitly labeled limitations, including a safe recovery sequence for each supported mod change.",
      "title": "The save and disable advice overstates the available protections",
      "trigger": "Following the handoff to save during a grounded passage walk, downgrade after learning Overland Flight or retry a failed maneuver after toggling Flight."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "Both cost records have null stage data and only three check outcomes. No frame-time, allocation, collection or moving route-request measurements are supplied. The probe accepts a flying window by frame counts and retries orders when motion stops. Its no-repeat check covers idle hover only. The disable results do not characterize persistent observers or their residual work.",
      "basis": {
        "consequence": "A stationary or repeatedly reissued moving window could satisfy the reported checks, and the owner cannot assess recurring path work or the overhead remaining after disable.",
        "evidence": "20261230T234903Z and 20261230T235050Z, QualifyCostScenario.cs lines 119\u2013149 and its CostWindow implementation. FlightApi.Enable starts observers and Disable retains the host. FallObserver.Stop is in Shutdown. The s17-disable checks cover movement and speed restoration.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The cost check predicates and the delivered measurement records were compared with the requested performance report.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires recording these measurements and evaluating persistent work. The two idle invariants alone cannot establish them.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Compare equivalent ground, hover and actual movement windows, record measurable costs and route activity, and account for observers and work after disable.",
      "id": "R1-F9",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 134
      },
      "priority": "P2",
      "requested_correction": "Extract sanitized measurements from the existing records where available. Verify actual movement and report route/preview activity relative to orders, plus retained observers and observed work after disable. State counter limitations without imposing a new time budget.",
      "requested_evidence": "Per-stack sample durations and counts, frame mean and p95, available allocation and collection measurements, movement progress, route requests and an after-disable comparison sufficient to distinguish expected work from repeated requests.",
      "title": "Performance passes are reported without the required measurements",
      "trigger": "Evaluating the cost of flight during movement or the residual cost of leaving the mod disabled."
    },
    {
      "acceptance_ids": [
        "K2",
        "K3"
      ],
      "actual": "The page attributes both spent-movement misses to unavailable geometry and calls them the same on both stacks. Flight alone actually misses the walker comparison because the disabled walker has 0.107774921 m left, while its flyer passes. Call of the Wild misses the flyer at 0.103865273 m, while its walker comparison passes. The page also leaves the descent reversals described only as blocked despite the later passage checks, credits exits to the passage scenario and gives no reproducible remaining defect with its next action.",
      "basis": {
        "consequence": "The owner would investigate the wrong setup, miss a successful adjacent result and be unable to reproduce the outstanding formation defect from the handoff.",
        "evidence": "20261230T225815Z and 230739Z, CombatRules.cs lines 183\u2013191 and CombatReliabilityScenario.cs lines 926\u2013944 require less than 0.1 m. WalkOwnerScenario.cs lines 62\u201370 emits historical placeholders. Both 20261231T000717Z and 001352Z contain passing descent inTime and late checks. The exit is in the failed gather verdicts. Formation runs 004020Z and 004407Z record three on-side orders compared with four off-side, with the Wings outbound missing.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The per-stack narrative conflicts with the supplied check and actor records.",
        "reference": "mission,exit:2,exit:3",
        "related_to": []
      },
      "blocking_rationale": "Per-feature results, retained failures, actual remaining risks and one reproducible defect with the next action are explicit handoff requirements.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Separate each stack's observed prerequisite and result, distinguish historical placeholders from newer setups, and give a concrete failure reproduction and next discriminating action.",
      "id": "R1-F10",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 149
      },
      "priority": "P2",
      "requested_correction": "Reconcile the table and failure list with the actual actors, thresholds and run IDs. Keep the obstructed-target miss separate. Credit the newer passage checks within their demonstrated scope and keep the failed exit teardown visible. Describe one remaining defect, such as the destinations-on missing Wings dispatch, with setup, steps, expected and actual behavior, passing neighbor and next probe.",
      "requested_evidence": "A corrected per-stack mapping to the retained records and named verifier or harness outcomes, including the formation reproduction and a next action that respects prior attempt limits.",
      "title": "The handoff misidentifies failed prerequisites and omits a usable defect reproduction",
      "trigger": "Following the retained-failure list to reproduce a spent approach, passage reversal or formation failure."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "CombatPractice.Calm checks the native walk flag, AimCapturing and gamepad mode. FlightAim.Capturing always returns false. A vertical Flight order or an aim awaiting confirmation can therefore be active when clear passes. Teardown can subsequently land the flyer. The script requires any two passing practice combat prefixes, allowing duplicate ready checks to replace a missing clear. The advertised first-turn charge is also only bounded by after > 7 and the supplied practice records omit its values.",
      "basis": {
        "consequence": "A rehearsal receipt can certify a calm end during an unfinished edit or descent, or certify the wrong setup charge. Cleanup can conceal the state at timer expiry.",
        "evidence": "CombatPractice.cs lines 52\u201359 and 70\u201381, FlightApi.cs lines 377, 699 and 798\u2013803, FlightAim.cs lines 810 and 3769\u20133777. FlightLab.Common.ps1 lines 6838 and 8312 count passing prefixes. The two successful combat practice records contain null stage records.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The new practice scenario and gate were checked for a misleading pass during pending Flight work.",
        "reference": "guarantee:false_readiness,instruction:docs/VALIDATION.md",
        "related_to": []
      },
      "blocking_rationale": "The practice receipt explicitly promises a calm end and a specific first-turn setup. Its predicates do not establish those claims.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Judge the actual pre-cleanup flight and input state and require distinct ready and clear evidence. Bind any claimed movement charge to the observed turn and balance.",
      "id": "R1-F11",
      "location": {
        "file": "tools/RuntimeHarness/CombatPractice.cs",
        "line": 70
      },
      "priority": "P1",
      "requested_correction": "Use live aim, pending commitment, motion, release and relevant input state to establish calm completion before teardown. Require distinct ready and clear checks. Check or narrow the advertised movement delta and retain the sanitized setup, timer and end readings.",
      "requested_evidence": "Negative controls for timer expiry during a Ctrl edit and vertical order, a missing clear replaced by duplicate ready, and an incorrect setup balance. Provide successful guarded rehearsals on both stacks with the pre-cleanup observations and no claim of human input.",
      "title": "Combat practice can certify a calm end while Flight work remains active",
      "trigger": "The five-minute timer expires while the stationary flyer is editing an aim or descending vertically, or the result contains two ready checks and no clear check."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The two launch recipes invoke the native gate directly from an unspecified branch checkout. They omit the exact practice-capable commit, runtime loader identity, fixture and harness identities, successful exact-commit test prerequisite and protected no-launch preflight. The named product source e63cf9a9 predates combat practice.",
      "basis": {
        "consequence": "An operator following the page can build a different commit, omit mandatory continuity checks or use an unpinned practice fixture or provider while believing the rehearsed setup was reproduced.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 51\u201373. Invoke-NativeGate.ps1 builds the current commit. Invoke-NativeScenario.ps1 lines 78\u201381 and 114 apply the special seed and roster checks to selected scenarios. Test-NativePreflight.ps1 separately verifies the exact gate, package, provider, seed and protected continuity. RECEIPTS.md identifies the rehearsed practice build as 0091b8bd8697dae5afbfdf7d5e5c8c2d3d168126.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The supplied operator commands were compared with the actual guarded workflow.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K3 requires a reproducible private practice path with exact loader, SHA, flags and commands, and the working agreement requires the protected preflight before game work.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "A supervisor can reproduce the exact rehearsed build on either stack through the full authorized sequence and stop on any identity or continuity mismatch.",
      "id": "R1-F12",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 51
      },
      "priority": "P1",
      "requested_correction": "Add the clean practice-capable source and package identities, actual runtime loader identity separate from compile pins, fixture and provider pins, flags and exact gate/preflight sequence for each stack. Link the matching receipts and specify stopping on mismatch without accepting a new baseline.",
      "requested_evidence": "A self-contained or precisely linked guarded recipe whose selected commit includes both practices and whose recorded preflight identities agree with the rehearsal records. Retain the existing safety boundaries.",
      "title": "The private practice commands omit required identity and preflight steps",
      "trigger": "Starting either practice session by copying the commands from the owner page."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The checklist interleaves two separate guarded sessions even though Gallery runs directly into Aisle. Combat starts grounded with the three enemies placed about 8\u20139.49 m away, within the measured 10.144 m Acid Splash radius. The checklist gives no positioning, takeoff or spending steps for the advertised refusal. It expects an enemy melee refusal message at 2\u20133 m, where native reach can still succeed and AI refusals are diagnostic only.",
      "basis": {
        "consequence": "The owner can follow the sheet exactly and never exercise the intended flight approach or see its promised signal, producing misleading feedback about working mechanics.",
        "evidence": "Practice.cs runs Gallery for 180 seconds then Aisle for 240 seconds. CeilingPoints.cs identifies Gallery as PA1 in Irovetti's palace and Aisle as TR2. CombatReliabilityScenario.cs lines 240\u2013247 place the opponents. The s19-next records report 10.144 m. NATIVE-CONTRACT.md lines 55\u201362 describes half-weight vertical reach, ReachGuard.cs lines 307\u2013313 limits displayed refusals to player orders, and s19-height uses 5 m.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The owner checklist was compared with the actual scene setup and player-visible reach behavior.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The requested practice path must let the owner reach the stated observations within its actual sessions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Give sequential, achievable steps matched to each session's timers, starting state, range, movement budget and observable feedback.",
      "id": "R1-F13",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 90
      },
      "priority": "P2",
      "requested_correction": "Organize the checklist by session and actual area. Include the airborne repositioning and expenditure needed for an out-of-range attempt, use a demonstrated height and weapon for the reach check, and distinguish a player refusal from an enemy choosing another action. Leave physical delivery and subjective appearance to the owner.",
      "requested_evidence": "A walkthrough reconciled with the staged starting state, ranges, turn budget and measured low/high controls. Identify any conditional or owner-only observation explicitly.",
      "title": "The ten-minute checklist cannot reliably produce its expected combat observations",
      "trigger": "Following the checklist from the first visible movement or combat frame without additional unstated setup."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-final-20261230212033-4e06-r01-d12419",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A scoped S21 correction was brought into the S28 stack, with unchanged experimental defaults and a consistent product DLL across the final batteries. The draft adds guarded combat practice, repairs both practice setups, retains their initial failures and supplies substantial two-stack evidence. The offline gate passes. Formation failures, unshown prerequisites and failed gather teardown verdicts remain visible. The supplied evidence supports an experimental partial result.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Disposition of the parked predecessor drafts and the enrolled version conflict through the authorized process.",
      "Physical controller delivery, visual quality, usability and the owner's own assessment of the revised practice sessions.",
      "Any eventual campaign or release decision remains outside this qualification."
    ],
    "scope_reviewed": "Reviewed the complete feature change set and its evidence against K1\u2013K3. Adjacent paths included inactive-brain ticks, Stop, control locks, prediction lists, command replacement, Wings submission, vertical orders, held panel and key offers, combat setup and reach, gamepad and formation input, source watches, practice cleanup, save transfer and restoration, cost sampling, disable/unload observers, verifier contracts and protected preflight. Checked the distinction between a real game result, a passing harness predicate, an unshown prerequisite and a historical failure.",
    "unresolved_questions": [
      "Which integrated predecessors have an approval record applicable to this enrollment?",
      "What is the authorized disposition of the literal 0.1.5 requirement against the inherited 0.1.6 release?",
      "Can the missing attempt and measurement records be recovered from the existing guarded evidence without repeating exhausted trials?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
