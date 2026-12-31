<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r02-review part=1/2 sha256=585fdd1f5a2933c0a161d8c3cbaf5aef099d54b5e486d671982c3e0956af78a6 -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 2 — candidate `959b8d0fa9`

**Decision:** `changes_required` — The exact-commit offline gate passed, and several round-one repairs are verified. A held panel order can still be invalidated by an empty interruption, the published practice sequence fails its own protected preflight, and required qualification evidence and player guidance remain incomplete or inaccurate.

## Continuation for Claude

Preserve the verified keyboard, control-lock, attempt-ledger and combat-practice repairs. Complete the held-pointer interruption path and its genuine-interruption controls. Correct the source comparison, save and removal guidance, formation comparison, practice commands and checklist. Recover the existing price, transfer and observer evidence where possible, and distinguish measured results from harness assertions and unavailable observations. The structured findings identify the remaining observations and affected paths.

Keep the experimental composite withheld, preserve the released fallback and all first failures, and leave integration and version decisions with the owner. Use only permitted guarded work on the disposable fixture. Preserve Q4(b), R29(b), the attempt limits and the existing safety checks. Do not repeat exhausted setups simply to obtain a passing result. Where an observation genuinely cannot be obtained, document the precise remaining risk and smallest discriminating next probe without claiming qualification.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The build comparison still misidentifies the pre-integration source
- Location: `docs/evidence/final/README.md:50`; acceptance: K1, K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The original source-selection finding required an accurate graph and tested-build attribution. The repaired graph and comparison table still disagree.)
- Consequence: The owner cannot reliably distinguish the tested early prototype from the actual merge parent or attribute differences between the compared builds to S21 alone.
- Evidence: git log 94a37907..2c05d55b and git diff 94a37907 2c05d55b show changes to AerialShadow.cs, CombatNextScenario.cs, EnemyPilotScenario.cs and the verifier. The parked source 157a2b87 has the same product and harness source as 2c05d55b. Its S28 receipt records product 85e27e43… while final-1 used 91763a42…. The tag v0.1.6 resolves to 9b5cb3c, the local origin/main identity.
- Trigger: Use the builds table to compare final-1 with the integrated round-one product or to recover the accepted fallback.
- Expected: Identify the actual integration parents, earlier experimental builds, intervening changes and corresponding binary receipts accurately. Preserve the accepted fallback separately.
- Actual: The graph correctly withholds the composite and identifies the actual S28 tip as 2c05d55b. The builds table nevertheless calls 94a37907 the pre-integration tip and describes the round-one build as that tip plus S21. Eleven S28 commits separate 94a37907 from the merge parent, including product and harness corrections. CONTROLS.md also still calls the tagged release merge tag-free.
- Why it blocks / does not: Exact source and binary provenance are required for the final selection and retained comparisons, even when the composite is withheld.
- Requested correction: Relabel 94a37907 as the earlier tested S28 prototype, identify the actual pre-merge source and its intervening corrections, and qualify comparisons accordingly. Link the exact fallback hashes and correct the remaining tag description. Keep the experimental selection withheld pending owner disposition.
- Requested evidence: A consistent source/build table reconciled with the Git ancestry, S28 receipts, FINAL receipts and release hashes. No additional merge or release action is needed.

**R1-F3** · P1 · defect · blocks readiness — Empty AI interruptions can still invalidate held panel orders
- Location: `src/KingmakerFlight/Native/FlightAim.cs:550`; acceptance: K2
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightAim.cs; origin: first_review (This is the remaining held-panel path of the interruption regression identified in round one. The repair covers the keyboard and displayed climb-risk cases.)
- Consequence: A legal panel action can be refused as though another order began while the player held the button, despite no command being removed or issued.
- Evidence: FlightAim.cs lines 538-550, 570, 597 and 640. FlightPilot.cs lines 93-99 and 226. FlightPanel.cs lines 324-330, 394-401, 471-512 and 544-549. FlightPlan.cs line 147 compares the situation token. ConfirmInterruptScenario.cs lines 151 and 184 use direct invocation without a held pointer event.
- Trigger: With an idle real-time flyer and destinations off, plan a lower altitude or hold Land. Let an empty inactive-brain InterruptAll occur before releasing the button, with no other pending Flight work.
- Expected: An empty AI-only interruption preserves an unchanged held Flight approval. Stop, actual command changes and genuine control loss must continue to invalidate it.
- Actual: ConfirmationWaiting recognizes keyboard offers and a displayed pilot climb risk. A held Land or Lower confirmation can have neither. FlightPanel records the command epoch for both buttons, but an empty AI interruption on an otherwise idle list still reaches CommandInterruptPrefix and changes that epoch. The new panel test invokes PanelPress directly, which bypasses ChangedSincePress.
- Why it blocks / does not: The integration still changes supported panel input behavior, and the passing direct-invocation control cannot detect this path.
- Requested correction: Include relevant held panel approvals in the scoped interruption decision or otherwise preserve their epoch across empty AI-only interruptions. Keep the genuine-interruption and prediction-list protections and avoid executing the game's predicate.
- Requested evidence: Exercise the actual uGUI pointer-down, interruption, pointer-up and click sequence on an idle flyer for a climb, Lower confirmation and Land. Show one intended action after an empty interruption and refusal after genuine Stop, replacement or lock on both applicable stacks. Retain the existing keyboard controls.

**R1-F6** · P1 · evidence_gap · blocks readiness — Sharp-turn pricing and first-destination recovery remain unverified
- Location: `docs/PLAYTEST-CANDIDATE.md:174`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The original journey finding specifically requested the priced sharp maneuver and rejected-first-destination recovery as well as the now demonstrated hazard and moving-Land cases.)
- Consequence: A wrong or missing sharp-turn price can pass the current assertion. A recovered preview can also pass while the next valid destination still fails to dispatch.
- Evidence: 080115Z and 080333Z have null stage records and retain the separate lockout failure. PlaytestOrdersScenario.cs lines 127-164, 381-383, 421-428 and 453-455 record drawnCost and spent without comparing them. PadEdgeScenario.cs lines 140-156 cancel the recovered preview and require no committed order. 094018Z and 094110Z fail the chandelier refusal prerequisite.
- Trigger: Rely on the s16-orders bend verdict or the s09 gamepad miss-and-edit verdict to certify the corresponding K2 journey.
- Expected: Demonstrate the shown and actual risky-turn price and log, and a rejected initial destination followed by a valid dispatched order on the same applicable input path.
- Actual: The new Grease and moving-Land cells supply important missing coverage. The sharp-turn row claims a verified price, but the bend check requires only a positive spend above 0.05 m, movement, one roll and a log entry. The supplied records omit the drawn and charged values. The gamepad miss test restores an allowed preview and cancels it with zero committed orders. The chandelier refusal remains unobserved, and the table does not establish the requested first rejected destination followed by a successful retry.
- Why it blocks / does not: The mission explicitly requires price, resource changes and a valid retry, with a script-gated check for each claimed behavior.
- Requested correction: Recover the relevant maneuver readings and apply the existing price rules. Identify forced dice and injected inputs explicitly. Map an existing qualifying first-refusal and retry sequence or use a permitted materially different setup. Preserve the lockout and chandelier failures and keep unavailable cells open.
- Requested evidence: Per-stack actor, turn, displayed quote, before/after balance, actual charge, roll and log observations, plus a rejected first destination with no unintended charge or dispatch followed by a valid retry that actually moves. Retain Q4(b) and the existing attempt limits.

**R1-F7** · P1 · evidence_gap · blocks readiness — Cold-save claims still lack auditable transfer and state evidence
- Location: `docs/PLAYTEST-CANDIDATE.md:198`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (Round one required sanitized writer-to-reader bindings and source-specific continuity observations. More processes ran, but the submitted evidence still omits those bindings and some required journeys.)
- Consequence: An independent reviewer cannot reconcile the serialized source, actor, archive and restored state for the claimed chains or qualify the remaining continuity behavior.
- Evidence: Examples include 085843Z to 085937Z, 090027Z to 090142Z, 095029Z to 095132Z, 095226Z to 095350Z, 084305Z to 084429Z and 105331Z to 105432Z. The ledger links producer IDs, but reader JSON has record:null and check labels only. docs/VALIDATION.md lines 588-594 and 728-742 describe archive and transfer checks. PLAYTEST-CANDIDATE.md lines 219-222 explicitly list the unobserved cases.
- Trigger: Use the final matrix to decide that a learned or airborne spell save can be restored, recovered or carried through the supported mod change.
- Expected: Bind every claimed cold restore to its verified writer archive and include the relevant saved and loaded actor, source, state, eligibility and subsequent action. Account explicitly for the remaining continuity requirements.
- Actual: The expanded save matrix names many successful writer and reader runs. The sanitized reader records still contain no transfer or loaded-state record, and the common fixture digest identifies the seed rather than the produced archive. The handoff also explicitly leaves Overland save/load and airborne death or recovery unobserved, without a concrete death/recovery probe.
- Why it blocks / does not: The mission expressly requires save receipts for serialized-state claims and coverage of loss, restoration and death/recovery.
- Requested correction: Extract compact sanitized transfer and state evidence from the existing guarded records. Preserve the distinction between ordinary admission, lab requests, native combat prohibition and Flight refusal. Complete eligible missing continuity observations or document the precise impediment, risk and smallest lawful next probe for each unavailable case.
- Requested evidence: Writer and reader identities, archive and transferred-input digest, matching build and roster, relevant source and actor, saved and restored state, previous-slot preservation where applicable and the first subsequent legal action. Include the actual Flight-absent chain and the disposition of Overland and death/recovery. Do not repeat indeterminate writes.

**R1-F8** · P1 · defect · blocks readiness — Save advice still excludes real refusal paths and reverses the tested mod change
- Location: `docs/PLAYTEST-CANDIDATE.md:60`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The original save-guidance finding required accurate refusal conditions, defining-build dependencies and safe recovery instructions for each supported mod change.)
- Consequence: A player can rely on an unavailable save point or infer that removing the spell provider is supported. Removing a defining mod can leave a dependent save unusable.
- Evidence: FlightPersistence.cs lines 123-146 and 176-196 and SAVE-LIFECYCLE.md lines 37-41 establish additional refusal conditions. FlightSaveTrials.ps1 lines 5 and 34-35 classify the absent writer as Flight absent. Record 100028Z says product absent, and RECEIPTS.md line 541 retains the pinned provider. VALIDATION.md lines 615 and 735 specify the stack's spell and Flight removal. PLAYTEST-CANDIDATE.md lines 59 and 207 contradict each other.
- Trigger: Save while stationary above an unsafe footprint, or follow the coverage table when deciding which mod can be removed from a provider-dependent save.
- Expected: Describe representative refusal conditions without excluding stationary failures. Identify the actual defining provider and the precise removal and reinstall sequence. Preserve disposable-profile restrictions for the fallback and candidate.
- Actual: The revised advice says Flight refuses saves only during airborne movement. Capture also rejects stationary unsafe landings, uncertain support, invalid or expired sources and pending ownership or release. The coverage table further says Call of the Wild was removed and returned, even though Flight was removed while the provider stayed installed. It labels both learned-spell chains as Flight's own Fly.
- Why it blocks / does not: Accurate save dependencies and recovery instructions are required player-facing protections.
- Requested correction: Remove the movement-only guarantee, explain safe landing and pending-release conditions, and qualify grounded-walk saves when other flyers still require capture. Correct rows 204 and 207 to identify the stack's Fly and Flight's removal with Call of the Wild retained. Reconcile the opening campaign recommendation with the disposable-profile restriction in the release notes. Retain the improved pre-learning, conditional resume and disable advice.
- Requested evidence: Consistent playtest, controls and spell guidance tied to the actual 095904Z to 100028Z to 100135Z chain, the slot-refusal checks and the documented save guard. Unsupported provider removal must remain excluded.

**R1-F9** · P2 · evidence_gap · blocks readiness — The disabled-work account still omits persistent observers
- Location: `docs/evidence/final/README.md:158`; acceptance: K2
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The original performance finding explicitly included retained observers and residual work. The corrected timing and movement samples address the other parts.)
- Consequence: The measured controller cost is presented as the complete disabled workload, concealing persistent event handling and work outside the sampled marker.
- Evidence: FlightApi.cs lines 76-115 start observers and distinguish Disable from shutdown. FallObserver.cs lines 44-79 subscribe and handle damage. FlightApi.cs lines 2100-2115 place timeout checking, gamepad closing, rollback retries and panel hiding outside the controller marker. The 092656Z and 092858Z records measure disabled idle and route activity without an observer inventory.
- Trigger: Use the disabled idle measurements to conclude that the controller is Flight's only remaining work after the mod switch is turned off.
- Expected: Distinguish measured per-frame controller work from other persistent host calls, installed observers and event-driven work that the probe does not measure.
- Actual: The corrected cost windows now demonstrate actual flight and provide useful measurements. The report still states that only the controller runs after disabling. The controller marker excludes other host calls, and disabling leaves event observers installed. For example, FallObserver remains subscribed until shutdown and can process damage to recently released flyers.
- Why it blocks / does not: K2 expressly requires recording persistent observers and residual work after disable.
- Requested correction: Inventory relevant observers and their lifetime, disabled guards and remaining activity. Scope the timing conclusion to the instrumented calls and identify unmeasured work. Keep the corrected flight windows and route counts.
- Requested evidence: A source-linked observer and residual-work account alongside the existing per-stack disabled measurements, with any additional observations explicitly distinguished from source inspection. No new timing threshold is requested.

**R1-F10** · P2 · defect · blocks readiness — The formation reproduction mislabels its passing control as matched
- Location: `docs/PLAYTEST-CANDIDATE.md:263`; acceptance: K2, K3
- Basis: `requirement` — mission,exit:2,exit:3; origin: first_review (The prior finding requested a reliable reproduction, passing neighbor and discriminating next action. The missing dispatch is now reproduced, but the claimed matched comparison is inaccurate.)
- Consequence: The proposed control cannot isolate the destination setting from the different terrain and approach. Treating it as matched can direct a repair toward the wrong cause or encourage bypassing a valid clearance refusal.
- Evidence: FormationScenario.cs lines 76-97, 119 and 145 change the closing target without resetting the next start. In 072357Z the off-side outbound is 14.24 m with three points and on-side is 8.12 m with five. In 072743Z they are 14.27 m and 8.13 m respectively. Only the latter route in each pair records the failed landing over the dip.
- Trigger: Use the stated off-side comparison to attribute the missing Wings dispatch to the destination toggle alone.
- Expected: Report the reproducible missing outbound and passing neighbors with their actual starting conditions. Identify which variable remains unisolated.
- Actual: The spent-movement, obstruction, reversal and exit descriptions are substantially corrected. The new formation reproduction calls off-side the same geometry with destinations off. The scenario runs the cells sequentially from different starting positions, and the recorded Wings routes differ materially on both stacks.
- Why it blocks / does not: The required defect handoff must distinguish established observations from an unisolated cause and preserve the clearance guarantees.
- Requested correction: Describe off-side as a different-start passing neighbor. State the measured route differences and qualify the causal inference. Define the next diagnostic comparison using fixed starting slots and equivalent geometry, preserving floor and clearance checks.
- Requested evidence: A corrected comparison grounded in the existing 072357Z and 072743Z traces and an accurately scoped next probe. A rerun of the exhausted formation sequence is unnecessary.

**R1-F12** · P1 · required_gap · blocks readiness — The guarded practice recipe fails its own preflight
- Location: `docs/PLAYTEST-CANDIDATE.md:91`; acceptance: K3
- Basis: `requirement` — mission,exit:1,exit:2; origin: first_review (The original practice-reproducibility finding requires a usable exact-identity gate and protected preflight sequence. The added commands fail those existing checks.)
- Consequence: Following the published private practice sequence stops at the protected no-launch preflight on either stack. The documented procedure cannot reproduce the rehearsals.
- Evidence: PLAYTEST-CANDIDATE.md lines 90-94. Get-GitMetadata in scripts/Common.ps1 lines 173-182 uses git status --porcelain. git check-ignore found no match for gate.txt. Test-NativePreflight.ps1 lines 24-29 reject dirty builds and require the exact gate filename, which is gate-d132b71.txt for this source. VALIDATION.md line 72 documents the convention.
- Trigger: Run the printed PowerShell sequence from a clean checkout of d132b716 and supply its generated gate.txt to Test-NativePreflight.ps1.
- Expected: The exact test log must be stored at a private location that preserves clean Git metadata and supplied under its required commit-derived filename. Each stack must complete the documented no-launch checks before any authorized launch.
- Actual: The rehearsal source and identities are now specified, but the printed commands redirect the test output to gate.txt in the checkout and pass that filename to preflight. The file is unignored, making the checkout dirty, and preflight independently requires a filename of gate-<first seven commit characters>.txt.
- Why it blocks / does not: A usable private practice path through the unmodified protection checks is an explicit final deliverable.
- Requested correction: Use a private log location outside the tracked checkout or a verified ignored location, with the correct gate-d132b71.txt basename for the selected source. Make the printed identity checks correspond to what the preflight and linked receipts actually expose. Keep both stack variants and every stop-on-mismatch condition.
- Requested evidence: A self-contained recipe reconciled with the existing protected preflight and the final-r2e identities, with matching successful gate and no-launch evidence for the selected source. Do not bypass dirty checks or rebaseline.

**R1-F13** · P2 · defect · blocks readiness — The revised checklist still promises feedback unavailable in its staged state
- Location: `docs/PLAYTEST-CANDIDATE.md:141`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The original checklist finding required achievable observations matched to mode, starting state, range and available actions. The revised checklist still omits these prerequisites.)
- Consequence: A player can follow the checklist exactly and see neither advertised price nor Flight refusal. A grounded approach can consume the standard action that the checklist promises to preserve.
- Evidence: FlightAim.cs lines 1085-1092 suppress allowed out-of-combat mouse labels. CONTROLS.md line 79 describes exploration and turn-based pricing. ReachGuard.cs lines 248-270 require a held airborne executor and compare travel with the move action's remaining budget. CONTROLS.md lines 375-380 explicitly leave walkers to the game. The practice hands over grounded.
- Trigger: Follow the Aisle price instructions or choose the walking alternative on the next combat turn before clicking a kobold.
- Expected: Match each expectation to the actual combat mode and input presentation. Require an airborne reposition and sufficient expenditure before testing the approach refusal, with conditional outcomes for changing enemy positions.
- Actual: The movement checklist expects an initial and revised price in the exploration Aisle, where the ordinary mouse preview suppresses the allowed price. The combat checklist starts grounded and allows walking away before the spent-approach test. Flight's guard applies only to an airborne participant. A fixed four-metre retreat also does not ensure the target is outside range after the enemies have acted.
- Why it blocks / does not: The owner-facing playtest cannot reliably exercise the advertised candidate behavior using the supplied steps.
- Requested correction: Describe the actual exploration guide and redirect feedback. In combat, explicitly take off before repositioning, check the current separation against the measured approach radius and compare the excess distance with remaining move-action travel. Give an achievable height selection for the ranged and melee checks. Preserve the distinction between AI behavior and player messages.
- Requested evidence: A walkthrough reconciled with the practice setup, exploration label logic, measured approach range, airborne predicate, movement budget and demonstrated low/high controls. Leave human delivery and subjective judgment to the owner.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The experimental hold, draft graph, archive policy and actual merge parents are now explicit. The builds table still confuses the earlier 94a37907 prototype with the S28 merge parent and omits intervening product corrections. The controls page retains the incorrect tag description.
- **R1-F2** — `fix_verified` — The owner-decision section explicitly records the 0.1.5 mission conflict, preserves inherited 0.1.6 and withholds version compliance. The manifest matches that disposition. No owner amendment or authorization to release is inferred.
- **R1-F3** — `fix_rejected` — The keyboard and displayed-risk corrections are supported by the old failures and the passing one-roll climbs on both stacks. Direct PanelPress skips the held-pointer comparison. Land and non-climbing confirmations still have an unprotected command epoch.
- **R1-F4** — `fix_verified` — The new lock-command and empty-interruption controls discriminate the implementation. The F3-only builds ignored two lock interruptions, while the corrected builds recorded zero ignored lock interruptions. Both final lock records show control release and a subsequent completed climb. The missing-observer fallback remains conservative in source. The campaign cutscene limitation is explicit.
- **R1-F5** — `fix_verified` — The ledger and receipts now distinguish 281 recorded runs, 14 pre-launch refusals and the 003209Z no-result transaction. Its exit, protected inventory, restoration, release and separate 003231Z relaunch are accounted for. The original Take failure and later passing neighbor remain identifiable.
- **R1-F6** — `fix_rejected` — The new Grease membership, volume, moving Land, refused Land and maneuver-log observations are useful. The bend assertion does not verify its displayed price against expenditure, and the recovered gamepad preview is canceled before dispatch. The requested initial rejection and valid retry remain unmapped.
- **R1-F7** — `fix_rejected` — The expanded matrix now includes motion refusals, walking, learned Fly, airborne Fly, Mass Fly, slots and absence chains on the relevant stacks. The published reader records still omit archive and restored-state evidence. Overland cold continuity and airborne death/recovery remain explicitly unobserved.
- **R1-F8** — `fix_rejected` — The defining-build warning, pre-learning fallback, conditional hover restoration and same-turn disable behavior are substantially improved. The movement-only save assertion excludes stationary refusal paths, and the provider-removal claim reverses the actual tested mod change.
- **R1-F9** — `fix_rejected` — The revised flying windows show 21.5 m and 22.3 m of progress with two orders and two route requests per stack, plus useful frame, allocation and collection readings. The report still omits persistent observer activity and overstates the scope of its timed controller marker.
- **R1-F10** — `fix_rejected` — The corrections accurately separate the walker and flyer spending misses, obstruction, newer passage reversals and exit teardown. The missing outbound is reproducible, but the reported same-geometry control uses different starts and materially different routes on both stacks.
- **R1-F11** — `fix_verified` — The practice now checks live aim, flight orders, pending work, release and input state before teardown, and the verifier requires distinct ready and clear results with a bounded charge. Negative controls cover the previous false passes. Runs 114638Z and 115322Z record the 12.192 m to 11.192 m setup balance and calm completion before cleanup. The earlier half-charge failures are retained.
- **R1-F12** — `fix_rejected` — The clean rehearsal source, product and harness hashes, runtime loader, fixture and provider are identified. The printed gate.txt sequence violates both the clean-checkout rule and the required commit-derived log filename.
- **R1-F13** — `fix_rejected` — The sessions, areas, timers, setup charge and AI-message distinction are corrected. Exploration price expectations and the grounded option for the airborne-only approach test still make the checklist unreliable.

#### Evidence assessment

- **Inspected:** Mission, prior findings, developer report and transcript guide, AGENTS.md, CLAUDE.md, validation policy, native contract, reservation rules and relevant controls, maneuverability, spell and save documentation.; Source graph, release identity, S28 predecessor changes, final evidence README, attempt ledger, receipts, runtime records and player handoff.; Interruption eligibility, command epochs, pending climb confirmations, panel pointer events, control locks, recovery and the new scenario assertions.; Maneuver pricing, injected gamepad destination handling, formation dispatch, save capture and transfers, cost instrumentation, disable lifecycle, practice readiness and preflight identity checks.
- **Executed verification:** Confirmed the controller's successful scripts/Test.ps1 receipt for clean commit 959b8d0fa9f43807d7ab2ee8c414df19085dbea7, run 34e465b17d4b415cbe1eee4b06d037e5. The recorded log digest matches. All three suites passed with 961, 7 and 123 tests respectively.; Inspected the repair diff from 63d5461558bc9b0e101c9208049ca2129badd414 through the candidate. git diff --check passed.; Reconciled the 296-entry attempt ledger against 281 sanitized runtime records, 14 pre-launch refusals and the separately documented no-result launch. Checked recorded build identities, verdicts, fixture, provider, restoration and release against the associated receipts.; Confirmed from Git history that product source is unchanged from 58304fbc through the candidate, and that product, harness and scripts are unchanged from rehearsal source d132b716 through the candidate.; Compared recorded old and corrected interruption results, including 034155Z/034401Z, 035437Z/035645Z, 040444Z/040653Z, 041835Z/042045Z and 042313Z/042427Z.; Inspected both stacks' corrected performance records 092656Z/092858Z, movement rehearsals 112943Z/113759Z and combat rehearsals 114638Z/115322Z, together with their retained earlier failures.
- **Source inspection only:** The remaining held-panel epoch failure and the direct-invocation bypass were established by tracing the production and harness code.; The practice log filename and clean-checkout conflict were established from the printed commands, Git ignore behavior and preflight implementation.; Save refusal conditions, provider identity handling, observer lifetimes, exploration label suppression and the airborne-only approach guard were checked in source.; The formation control's differing starting positions were traced through the scenario and corroborated by its recorded routes.
- **Required gaps:** Correct attribution of the pre-integration build and exact fallback provenance.; Held pointer-down through pointer-up confirmation behavior across empty and genuine interruptions.; An auditable sharp-turn quote and charge, and a rejected first destination followed by a valid dispatched retry.; Sanitized archive-to-reader continuity evidence, accurate provider-removal scope, and remaining source-specific and death/recovery observations.; Persistent observer inventory and the limits of disabled-work measurements.; A runnable guarded practice sequence and achievable player checklist.
- **Limitations:** The snapshot is read-only. I did not build, launch the game, run a preflight or access either installation. Executed test and native results above are confirmations from supplied records.; The foreground developer transcript is a receipt guide. Private raw traces, save archives, complete transaction files and captures were unavailable. Several sanitized records contain check labels without the underlying observations.; The native rehearsals used clean ancestor commits with matching product or harness source. The exact candidate has a controller-run offline gate. Native behavior was not independently observed at the final documentation commit.; Control-lock evidence uses the game's lock command on a constructed cutscene player. The post-unlock action was sampled after a delay, leaving the immediate two-frame grace interval untested.; Physical controls, visual quality, combat feel and campaign behavior remain unobserved.

#### Summary

- **Delivered behavior:** The candidate preserves the experimental hold and version conflict, repairs keyboard confirmation and scheduled lock handling, strengthens combat-practice verification, and supplies a much broader guarded evidence set. The offline gate is green. The complete party qualification remains withheld.
- **Scope reviewed:** Reviewed all thirteen pending findings against the round-one repair, developer claims, exact-commit gate and supplied native evidence. Adjacent paths inspected include panel pointer handling, command prediction and epochs, Stop and cutscene lock handling, maneuver and gamepad dispatch, formation route construction, save guards and archive transfers, provider removal, disable observers and frame counters, protected preflight, practice cleanup, exploration previews and airborne combat approaches. Wider history inspection addressed K1 provenance and the claimed formation comparison.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the owner will authorize any composite of the parked drafts or assign a distinct candidate version.; Whether a matched formation approach reproduces the missing Wings dispatch independently of the destination setting and differing terrain.; Whether the unavailable Overland restore, death/recovery and first-destination retry observations can be established within the remaining authorized attempt limits.; The immediate post-unlock interval, physical controls and campaign cutscenes remain outside the demonstrated native observations.
- **Remaining owner review:** Decide whether the parked predecessor drafts may be integrated and how to resolve the inherited version conflict.; Judge appearance, movement feel, physical mouse, keyboard and controller delivery, and the usefulness of the practice sessions once the guarded instructions are corrected.; Determine whether the demonstrated scope warrants any future distribution or release. No release or installation is authorized by this review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cc00-b910-79e2-a367-b1f08975af3d`, duration 926.2s, response sha256 `629a5c4b3ee4190dd75ec1429c6d36a28b161e4e5fab960cff87a0bf74f8a6f1`, request `kingmaker-flight-claude-flight-final-20261230212033-4e06-r02-0b366d`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "959b8d0fa9f43807d7ab2ee8c414df19085dbea7",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The exact-commit offline gate passed, and several round-one repairs are verified. A held panel order can still be invalidated by an empty interruption, the published practice sequence fails its own protected preflight, and required qualification evidence and player guidance remain incomplete or inaccurate.\n\n## Continuation for Claude\n\nPreserve the verified keyboard, control-lock, attempt-ledger and combat-practice repairs. Complete the held-pointer interruption path and its genuine-interruption controls. Correct the source comparison, save and removal guidance, formation comparison, practice commands and checklist. Recover the existing price, transfer and observer evidence where possible, and distinguish measured results from harness assertions and unavailable observations. The structured findings identify the remaining observations and affected paths.\n\nKeep the experimental composite withheld, preserve the released fallback and all first failures, and leave integration and version decisions with the owner. Use only permitted guarded work on the disposable fixture. Preserve Q4(b), R29(b), the attempt limits and the existing safety checks. Do not repeat exhausted setups simply to obtain a passing result. Where an observation genuinely cannot be obtained, document the precise remaining risk and smallest discriminating next probe without claiming qualification.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's successful scripts/Test.ps1 receipt for clean commit 959b8d0fa9f43807d7ab2ee8c414df19085dbea7, run 34e465b17d4b415cbe1eee4b06d037e5. The recorded log digest matches. All three suites passed with 961, 7 and 123 tests respectively.",
      "Inspected the repair diff from 63d5461558bc9b0e101c9208049ca2129badd414 through the candidate. git diff --check passed.",
      "Reconciled the 296-entry attempt ledger against 281 sanitized runtime records, 14 pre-launch refusals and the separately documented no-result launch. Checked recorded build identities, verdicts, fixture, provider, restoration and release against the associated receipts.",
      "Confirmed from Git history that product source is unchanged from 58304fbc through the candidate, and that product, harness and scripts are unchanged from rehearsal source d132b716 through the candidate.",
      "Compared recorded old and corrected interruption results, including 034155Z/034401Z, 035437Z/035645Z, 040444Z/040653Z, 041835Z/042045Z and 042313Z/042427Z.",
      "Inspected both stacks' corrected performance records 092656Z/092858Z, movement rehearsals 112943Z/113759Z and combat rehearsals 114638Z/115322Z, together with their retained earlier failures."
    ],
    "inspected": [
      "Mission, prior findings, developer report and transcript guide, AGENTS.md, CLAUDE.md, validation policy, native contract, reservation rules and relevant controls, maneuverability, spell and save documentation.",
      "Source graph, release identity, S28 predecessor changes, final evidence README, attempt ledger, receipts, runtime records and player handoff.",
      "Interruption eligibility, command epochs, pending climb confirmations, panel pointer events, control locks, recovery and the new scenario assertions.",
      "Maneuver pricing, injected gamepad destination handling, formation dispatch, save capture and transfers, cost instrumentation, disable lifecycle, practice readiness and preflight identity checks."
    ],
    "limitations": [
      "The snapshot is read-only. I did not build, launch the game, run a preflight or access either installation. Executed test and native results above are confirmations from supplied records.",
      "The foreground developer transcript is a receipt guide. Private raw traces, save archives, complete transaction files and captures were unavailable. Several sanitized records contain check labels without the underlying observations.",
      "The native rehearsals used clean ancestor commits with matching product or harness source. The exact candidate has a controller-run offline gate. Native behavior was not independently observed at the final documentation commit.",
      "Control-lock evidence uses the game's lock command on a constructed cutscene player. The post-unlock action was sampled after a delay, leaving the immediate two-frame grace interval untested.",
      "Physical controls, visual quality, combat feel and campaign behavior remain unobserved."
    ],
    "required_gaps": [
      "Correct attribution of the pre-integration build and exact fallback provenance.",
      "Held pointer-down through pointer-up confirmation behavior across empty and genuine interruptions.",
      "An auditable sharp-turn quote and charge, and a rejected first destination followed by a valid dispatched retry.",
      "Sanitized archive-to-reader continuity evidence, accurate provider-removal scope, and remaining source-specific and death/recovery observations.",
      "Persistent observer inventory and the limits of disabled-work measurements.",
      "A runnable guarded practice sequence and achievable player checklist."
    ],
    "source_inspection_only": [
      "The remaining held-panel epoch failure and the direct-invocation bypass were established by tracing the production and harness code.",
      "The practice log filename and clean-checkout conflict were established from the printed commands, Git ignore behavior and preflight implementation.",
      "Save refusal conditions, provider identity handling, observer lifetimes, exploration label suppression and the airborne-only approach guard were checked in source.",
      "The formation control's differing starting positions were traced through the scenario and corroborated by its recorded routes."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "K1",
        "K3"
      ],
      "actual": "The graph correctly withholds the composite and identifies the actual S28 tip as 2c05d55b. The builds table nevertheless calls 94a37907 the pre-integration tip and describes the round-one build as that tip plus S21. Eleven S28 commits separate 94a37907 from the merge parent, including product and harness corrections. CONTROLS.md also still calls the tagged release merge tag-free.",
      "basis": {
        "consequence": "The owner cannot reliably distinguish the tested early prototype from the actual merge parent or attribute differences between the compared builds to S21 alone.",
        "evidence": "git log 94a37907..2c05d55b and git diff 94a37907 2c05d55b show changes to AerialShadow.cs, CombatNextScenario.cs, EnemyPilotScenario.cs and the verifier. The parked source 157a2b87 has the same product and harness source as 2c05d55b. Its S28 receipt records product 85e27e43\u2026 while final-1 used 91763a42\u2026. The tag v0.1.6 resolves to 9b5cb3c, the local origin/main identity.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original source-selection finding required an accurate graph and tested-build attribution. The repaired graph and comparison table still disagree.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Exact source and binary provenance are required for the final selection and retained comparisons, even when the composite is withheld.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Identify the actual integration parents, earlier experimental builds, intervening changes and corresponding binary receipts accurately. Preserve the accepted fallback separately.",
      "id": "R1-F1",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 50
      },
      "priority": "P1",
      "requested_correction": "Relabel 94a37907 as the earlier tested S28 prototype, identify the actual pre-merge source and its intervening corrections, and qualify comparisons accordingly. Link the exact fallback hashes and correct the remaining tag description. Keep the experimental selection withheld pending owner disposition.",
      "requested_evidence": "A consistent source/build table reconciled with the Git ancestry, S28 receipts, FINAL receipts and release hashes. No additional merge or release action is needed.",
      "title": "The build comparison still misidentifies the pre-integration source",
      "trigger": "Use the builds table to compare final-1 with the integrated round-one product or to recover the accepted fallback."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "ConfirmationWaiting recognizes keyboard offers and a displayed pilot climb risk. A held Land or Lower confirmation can have neither. FlightPanel records the command epoch for both buttons, but an empty AI interruption on an otherwise idle list still reaches CommandInterruptPrefix and changes that epoch. The new panel test invokes PanelPress directly, which bypasses ChangedSincePress.",
      "basis": {
        "consequence": "A legal panel action can be refused as though another order began while the player held the button, despite no command being removed or issued.",
        "evidence": "FlightAim.cs lines 538-550, 570, 597 and 640. FlightPilot.cs lines 93-99 and 226. FlightPanel.cs lines 324-330, 394-401, 471-512 and 544-549. FlightPlan.cs line 147 compares the situation token. ConfirmInterruptScenario.cs lines 151 and 184 use direct invocation without a held pointer event.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "This is the remaining held-panel path of the interruption regression identified in round one. The repair covers the keyboard and displayed climb-risk cases.",
        "reference": "file:src/KingmakerFlight/Native/FlightAim.cs",
        "related_to": []
      },
      "blocking_rationale": "The integration still changes supported panel input behavior, and the passing direct-invocation control cannot detect this path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An empty AI-only interruption preserves an unchanged held Flight approval. Stop, actual command changes and genuine control loss must continue to invalidate it.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightAim.cs",
        "line": 550
      },
      "priority": "P1",
      "requested_correction": "Include relevant held panel approvals in the scoped interruption decision or otherwise preserve their epoch across empty AI-only interruptions. Keep the genuine-interruption and prediction-list protections and avoid executing the game's predicate.",
      "requested_evidence": "Exercise the actual uGUI pointer-down, interruption, pointer-up and click sequence on an idle flyer for a climb, Lower confirmation and Land. Show one intended action after an empty interruption and refusal after genuine Stop, replacement or lock on both applicable stacks. Retain the existing keyboard controls.",
      "title": "Empty AI interruptions can still invalidate held panel orders",
      "trigger": "With an idle real-time flyer and destinations off, plan a lower altitude or hold Land. Let an empty inactive-brain InterruptAll occur before releasing the button, with no other pending Flight work."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The new Grease and moving-Land cells supply important missing coverage. The sharp-turn row claims a verified price, but the bend check requires only a positive spend above 0.05 m, movement, one roll and a log entry. The supplied records omit the drawn and charged values. The gamepad miss test restores an allowed preview and cancels it with zero committed orders. The chandelier refusal remains unobserved, and the table does not establish the requested first rejected destination followed by a successful retry.",
      "basis": {
        "consequence": "A wrong or missing sharp-turn price can pass the current assertion. A recovered preview can also pass while the next valid destination still fails to dispatch.",
        "evidence": "080115Z and 080333Z have null stage records and retain the separate lockout failure. PlaytestOrdersScenario.cs lines 127-164, 381-383, 421-428 and 453-455 record drawnCost and spent without comparing them. PadEdgeScenario.cs lines 140-156 cancel the recovered preview and require no committed order. 094018Z and 094110Z fail the chandelier refusal prerequisite.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original journey finding specifically requested the priced sharp maneuver and rejected-first-destination recovery as well as the now demonstrated hazard and moving-Land cases.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires price, resource changes and a valid retry, with a script-gated check for each claimed behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Demonstrate the shown and actual risky-turn price and log, and a rejected initial destination followed by a valid dispatched order on the same applicable input path.",
      "id": "R1-F6",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 174
      },
      "priority": "P1",
      "requested_correction": "Recover the relevant maneuver readings and apply the existing price rules. Identify forced dice and injected inputs explicitly. Map an existing qualifying first-refusal and retry sequence or use a permitted materially different setup. Preserve the lockout and chandelier failures and keep unavailable cells open.",
      "requested_evidence": "Per-stack actor, turn, displayed quote, before/after balance, actual charge, roll and log observations, plus a rejected first destination with no unintended charge or dispatch followed by a valid retry that actually moves. Retain Q4(b) and the existing attempt limits.",
      "title": "Sharp-turn pricing and first-destination recovery remain unverified",
      "trigger": "Rely on the s16-orders bend verdict or the s09 gamepad miss-and-edit verdict to certify the corresponding K2 journey."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The expanded save matrix names many successful writer and reader runs. The sanitized reader records still contain no transfer or loaded-state record, and the common fixture digest identifies the seed rather than the produced archive. The handoff also explicitly leaves Overland save/load and airborne death or recovery unobserved, without a concrete death/recovery probe.",
      "basis": {
        "consequence": "An independent reviewer cannot reconcile the serialized source, actor, archive and restored state for the claimed chains or qualify the remaining continuity behavior.",
        "evidence": "Examples include 085843Z to 085937Z, 090027Z to 090142Z, 095029Z to 095132Z, 095226Z to 095350Z, 084305Z to 084429Z and 105331Z to 105432Z. The ledger links producer IDs, but reader JSON has record:null and check labels only. docs/VALIDATION.md lines 588-594 and 728-742 describe archive and transfer checks. PLAYTEST-CANDIDATE.md lines 219-222 explicitly list the unobserved cases.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Round one required sanitized writer-to-reader bindings and source-specific continuity observations. More processes ran, but the submitted evidence still omits those bindings and some required journeys.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires save receipts for serialized-state claims and coverage of loss, restoration and death/recovery.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Bind every claimed cold restore to its verified writer archive and include the relevant saved and loaded actor, source, state, eligibility and subsequent action. Account explicitly for the remaining continuity requirements.",
      "id": "R1-F7",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 198
      },
      "priority": "P1",
      "requested_correction": "Extract compact sanitized transfer and state evidence from the existing guarded records. Preserve the distinction between ordinary admission, lab requests, native combat prohibition and Flight refusal. Complete eligible missing continuity observations or document the precise impediment, risk and smallest lawful next probe for each unavailable case.",
      "requested_evidence": "Writer and reader identities, archive and transferred-input digest, matching build and roster, relevant source and actor, saved and restored state, previous-slot preservation where applicable and the first subsequent legal action. Include the actual Flight-absent chain and the disposition of Overland and death/recovery. Do not repeat indeterminate writes.",
      "title": "Cold-save claims still lack auditable transfer and state evidence",
      "trigger": "Use the final matrix to decide that a learned or airborne spell save can be restored, recovered or carried through the supported mod change."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The revised advice says Flight refuses saves only during airborne movement. Capture also rejects stationary unsafe landings, uncertain support, invalid or expired sources and pending ownership or release. The coverage table further says Call of the Wild was removed and returned, even though Flight was removed while the provider stayed installed. It labels both learned-spell chains as Flight's own Fly.",
      "basis": {
        "consequence": "A player can rely on an unavailable save point or infer that removing the spell provider is supported. Removing a defining mod can leave a dependent save unusable.",
        "evidence": "FlightPersistence.cs lines 123-146 and 176-196 and SAVE-LIFECYCLE.md lines 37-41 establish additional refusal conditions. FlightSaveTrials.ps1 lines 5 and 34-35 classify the absent writer as Flight absent. Record 100028Z says product absent, and RECEIPTS.md line 541 retains the pinned provider. VALIDATION.md lines 615 and 735 specify the stack's spell and Flight removal. PLAYTEST-CANDIDATE.md lines 59 and 207 contradict each other.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original save-guidance finding required accurate refusal conditions, defining-build dependencies and safe recovery instructions for each supported mod change.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Accurate save dependencies and recovery instructions are required player-facing protections.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Describe representative refusal conditions without excluding stationary failures. Identify the actual defining provider and the precise removal and reinstall sequence. Preserve disposable-profile restrictions for the fallback and candidate.",
      "id": "R1-F8",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 60
      },
      "priority": "P1",
      "requested_correction": "Remove the movement-only guarantee, explain safe landing and pending-release conditions, and qualify grounded-walk saves when other flyers still require capture. Correct rows 204 and 207 to identify the stack's Fly and Flight's removal with Call of the Wild retained. Reconcile the opening campaign recommendation with the disposable-profile restriction in the release notes. Retain the improved pre-learning, conditional resume and disable advice.",
      "requested_evidence": "Consistent playtest, controls and spell guidance tied to the actual 095904Z to 100028Z to 100135Z chain, the slot-refusal checks and the documented save guard. Unsupported provider removal must remain excluded.",
      "title": "Save advice still excludes real refusal paths and reverses the tested mod change",
      "trigger": "Save while stationary above an unsafe footprint, or follow the coverage table when deciding which mod can be removed from a provider-dependent save."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The corrected cost windows now demonstrate actual flight and provide useful measurements. The report still states that only the controller runs after disabling. The controller marker excludes other host calls, and disabling leaves event observers installed. For example, FallObserver remains subscribed until shutdown and can process damage to recently released flyers.",
      "basis": {
        "consequence": "The measured controller cost is presented as the complete disabled workload, concealing persistent event handling and work outside the sampled marker.",
        "evidence": "FlightApi.cs lines 76-115 start observers and distinguish Disable from shutdown. FallObserver.cs lines 44-79 subscribe and handle damage. FlightApi.cs lines 2100-2115 place timeout checking, gamepad closing, rollback retries and panel hiding outside the controller marker. The 092656Z and 092858Z records measure disabled idle and route activity without an observer inventory.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original performance finding explicitly included retained observers and residual work. The corrected timing and movement samples address the other parts.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 expressly requires recording persistent observers and residual work after disable.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Distinguish measured per-frame controller work from other persistent host calls, installed observers and event-driven work that the probe does not measure.",
      "id": "R1-F9",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 158
      },
      "priority": "P2",
      "requested_correction": "Inventory relevant observers and their lifetime, disabled guards and remaining activity. Scope the timing conclusion to the instrumented calls and identify unmeasured work. Keep the corrected flight windows and route counts.",
      "requested_evidence": "A source-linked observer and residual-work account alongside the existing per-stack disabled measurements, with any additional observations explicitly distinguished from source inspection. No new timing threshold is requested.",
      "title": "The disabled-work account still omits persistent observers",
      "trigger": "Use the disabled idle measurements to conclude that the controller is Flight's only remaining work after the mod switch is turned off."
    },
    {
      "acceptance_ids": [
        "K2",
        "K3"
      ],
      "actual": "The spent-movement, obstruction, reversal and exit descriptions are substantially corrected. The new formation reproduction calls off-side the same geometry with destinations off. The scenario runs the cells sequentially from different starting positions, and the recorded Wings routes differ materially on both stacks.",
      "basis": {
        "consequence": "The proposed control cannot isolate the destination setting from the different terrain and approach. Treating it as matched can direct a repair toward the wrong cause or encourage bypassing a valid clearance refusal.",
        "evidence": "FormationScenario.cs lines 76-97, 119 and 145 change the closing target without resetting the next start. In 072357Z the off-side outbound is 14.24 m with three points and on-side is 8.12 m with five. In 072743Z they are 14.27 m and 8.13 m respectively. Only the latter route in each pair records the failed landing over the dip.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The prior finding requested a reliable reproduction, passing neighbor and discriminating next action. The missing dispatch is now reproduced, but the claimed matched comparison is inaccurate.",
        "reference": "mission,exit:2,exit:3",
        "related_to": []
      },
      "blocking_rationale": "The required defect handoff must distinguish established observations from an unisolated cause and preserve the clearance guarantees.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Report the reproducible missing outbound and passing neighbors with their actual starting conditions. Identify wh

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r02-review part=2/2 sha256=fca95e2379b148a0b39c710f756b26669c0c848d52c008816d3fb6fb0e750041 -->
_Part 2 of 2._

ich variable remains unisolated.",
      "id": "R1-F10",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 263
      },
      "priority": "P2",
      "requested_correction": "Describe off-side as a different-start passing neighbor. State the measured route differences and qualify the causal inference. Define the next diagnostic comparison using fixed starting slots and equivalent geometry, preserving floor and clearance checks.",
      "requested_evidence": "A corrected comparison grounded in the existing 072357Z and 072743Z traces and an accurately scoped next probe. A rerun of the exhausted formation sequence is unnecessary.",
      "title": "The formation reproduction mislabels its passing control as matched",
      "trigger": "Use the stated off-side comparison to attribute the missing Wings dispatch to the destination toggle alone."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The rehearsal source and identities are now specified, but the printed commands redirect the test output to gate.txt in the checkout and pass that filename to preflight. The file is unignored, making the checkout dirty, and preflight independently requires a filename of gate-<first seven commit characters>.txt.",
      "basis": {
        "consequence": "Following the published private practice sequence stops at the protected no-launch preflight on either stack. The documented procedure cannot reproduce the rehearsals.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 90-94. Get-GitMetadata in scripts/Common.ps1 lines 173-182 uses git status --porcelain. git check-ignore found no match for gate.txt. Test-NativePreflight.ps1 lines 24-29 reject dirty builds and require the exact gate filename, which is gate-d132b71.txt for this source. VALIDATION.md line 72 documents the convention.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original practice-reproducibility finding requires a usable exact-identity gate and protected preflight sequence. The added commands fail those existing checks.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "A usable private practice path through the unmodified protection checks is an explicit final deliverable.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The exact test log must be stored at a private location that preserves clean Git metadata and supplied under its required commit-derived filename. Each stack must complete the documented no-launch checks before any authorized launch.",
      "id": "R1-F12",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 91
      },
      "priority": "P1",
      "requested_correction": "Use a private log location outside the tracked checkout or a verified ignored location, with the correct gate-d132b71.txt basename for the selected source. Make the printed identity checks correspond to what the preflight and linked receipts actually expose. Keep both stack variants and every stop-on-mismatch condition.",
      "requested_evidence": "A self-contained recipe reconciled with the existing protected preflight and the final-r2e identities, with matching successful gate and no-launch evidence for the selected source. Do not bypass dirty checks or rebaseline.",
      "title": "The guarded practice recipe fails its own preflight",
      "trigger": "Run the printed PowerShell sequence from a clean checkout of d132b716 and supply its generated gate.txt to Test-NativePreflight.ps1."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The movement checklist expects an initial and revised price in the exploration Aisle, where the ordinary mouse preview suppresses the allowed price. The combat checklist starts grounded and allows walking away before the spent-approach test. Flight's guard applies only to an airborne participant. A fixed four-metre retreat also does not ensure the target is outside range after the enemies have acted.",
      "basis": {
        "consequence": "A player can follow the checklist exactly and see neither advertised price nor Flight refusal. A grounded approach can consume the standard action that the checklist promises to preserve.",
        "evidence": "FlightAim.cs lines 1085-1092 suppress allowed out-of-combat mouse labels. CONTROLS.md line 79 describes exploration and turn-based pricing. ReachGuard.cs lines 248-270 require a held airborne executor and compare travel with the move action's remaining budget. CONTROLS.md lines 375-380 explicitly leave walkers to the game. The practice hands over grounded.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original checklist finding required achievable observations matched to mode, starting state, range and available actions. The revised checklist still omits these prerequisites.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The owner-facing playtest cannot reliably exercise the advertised candidate behavior using the supplied steps.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Match each expectation to the actual combat mode and input presentation. Require an airborne reposition and sufficient expenditure before testing the approach refusal, with conditional outcomes for changing enemy positions.",
      "id": "R1-F13",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 141
      },
      "priority": "P2",
      "requested_correction": "Describe the actual exploration guide and redirect feedback. In combat, explicitly take off before repositioning, check the current separation against the measured approach radius and compare the excess distance with remaining move-action travel. Give an achievable height selection for the ranged and melee checks. Preserve the distinction between AI behavior and player messages.",
      "requested_evidence": "A walkthrough reconciled with the practice setup, exploration label logic, measured approach range, airborne predicate, movement budget and demonstrated low/high controls. Leave human delivery and subjective judgment to the owner.",
      "title": "The revised checklist still promises feedback unavailable in its staged state",
      "trigger": "Follow the Aisle price instructions or choose the walking alternative on the next combat turn before clicking a kobold."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The experimental hold, draft graph, archive policy and actual merge parents are now explicit. The builds table still confuses the earlier 94a37907 prototype with the S28 merge parent and omits intervening product corrections. The controls page retains the incorrect tag description."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The owner-decision section explicitly records the 0.1.5 mission conflict, preserves inherited 0.1.6 and withholds version compliance. The manifest matches that disposition. No owner amendment or authorization to release is inferred."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The keyboard and displayed-risk corrections are supported by the old failures and the passing one-roll climbs on both stacks. Direct PanelPress skips the held-pointer comparison. Land and non-climbing confirmations still have an unprotected command epoch."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The new lock-command and empty-interruption controls discriminate the implementation. The F3-only builds ignored two lock interruptions, while the corrected builds recorded zero ignored lock interruptions. Both final lock records show control release and a subsequent completed climb. The missing-observer fallback remains conservative in source. The campaign cutscene limitation is explicit."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The ledger and receipts now distinguish 281 recorded runs, 14 pre-launch refusals and the 003209Z no-result transaction. Its exit, protected inventory, restoration, release and separate 003231Z relaunch are accounted for. The original Take failure and later passing neighbor remain identifiable."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The new Grease membership, volume, moving Land, refused Land and maneuver-log observations are useful. The bend assertion does not verify its displayed price against expenditure, and the recovered gamepad preview is canceled before dispatch. The requested initial rejection and valid retry remain unmapped."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The expanded matrix now includes motion refusals, walking, learned Fly, airborne Fly, Mass Fly, slots and absence chains on the relevant stacks. The published reader records still omit archive and restored-state evidence. Overland cold continuity and airborne death/recovery remain explicitly unobserved."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F8",
      "rationale": "The defining-build warning, pre-learning fallback, conditional hover restoration and same-turn disable behavior are substantially improved. The movement-only save assertion excludes stationary refusal paths, and the provider-removal claim reverses the actual tested mod change."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The revised flying windows show 21.5 m and 22.3 m of progress with two orders and two route requests per stack, plus useful frame, allocation and collection readings. The report still omits persistent observer activity and overstates the scope of its timed controller marker."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F10",
      "rationale": "The corrections accurately separate the walker and flyer spending misses, obstruction, newer passage reversals and exit teardown. The missing outbound is reproducible, but the reported same-geometry control uses different starts and materially different routes on both stacks."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F11",
      "rationale": "The practice now checks live aim, flight orders, pending work, release and input state before teardown, and the verifier requires distinct ready and clear results with a bounded charge. Negative controls cover the previous false passes. Runs 114638Z and 115322Z record the 12.192 m to 11.192 m setup balance and calm completion before cleanup. The earlier half-charge failures are retained."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F12",
      "rationale": "The clean rehearsal source, product and harness hashes, runtime loader, fixture and provider are identified. The printed gate.txt sequence violates both the clean-checkout rule and the required commit-derived log filename."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "The sessions, areas, timers, setup charge and AI-message distinction are corrected. Exploration price expectations and the grounded option for the airborne-only approach test still make the checklist unreliable."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-final-20261230212033-4e06-r02-0b366d",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate preserves the experimental hold and version conflict, repairs keyboard confirmation and scheduled lock handling, strengthens combat-practice verification, and supplies a much broader guarded evidence set. The offline gate is green. The complete party qualification remains withheld.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether the parked predecessor drafts may be integrated and how to resolve the inherited version conflict.",
      "Judge appearance, movement feel, physical mouse, keyboard and controller delivery, and the usefulness of the practice sessions once the guarded instructions are corrected.",
      "Determine whether the demonstrated scope warrants any future distribution or release. No release or installation is authorized by this review."
    ],
    "scope_reviewed": "Reviewed all thirteen pending findings against the round-one repair, developer claims, exact-commit gate and supplied native evidence. Adjacent paths inspected include panel pointer handling, command prediction and epochs, Stop and cutscene lock handling, maneuver and gamepad dispatch, formation route construction, save guards and archive transfers, provider removal, disable observers and frame counters, protected preflight, practice cleanup, exploration previews and airborne combat approaches. Wider history inspection addressed K1 provenance and the claimed formation comparison.",
    "unresolved_questions": [
      "Whether the owner will authorize any composite of the parked drafts or assign a distinct candidate version.",
      "Whether a matched formation approach reproduces the missing Wings dispatch independently of the destination setting and differing terrain.",
      "Whether the unavailable Overland restore, death/recovery and first-destination retry observations can be established within the remaining authorized attempt limits.",
      "The immediate post-unlock interval, physical controls and campaign cutscenes remain outside the demonstrated native observations."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
