<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r01-review part=1/2 sha256=3e4238032806b68912cb24d4aaaeedc17f948686bf209811b7873be850554e9b -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `a1f73b7885`

**Decision:** `changes_required` — Stage B has working spell-flight functionality and a confirmed passing offline gate. Takeoff pricing, pilot checks, approval validity, source selection and the boundary around normal saves still have material defects. The native verdicts also leave required behavior unverified.

## Continuation for Claude
Correct the source-dependent movement accounting, including takeoffs from the ground and pilot checks on turns that start grounded. Require fresh approval when the displayed terms change. Preserve the Wings action as a Wings action, expose the actual chosen source, and keep the recipient command available without overwriting shortcuts. Keep incomplete spell-flight behavior isolated from normal saves. Repair the altitude-command regression and landing refusal text.

Strengthen the Stage B verdicts and negative fixtures, then requalify affected cells on both supported stacks through the approved isolated gates. Record actual movement time, visible command and roll observations, held-action behavior, Stop and corner outcomes. The structured findings specify the individual acceptance observations. Preserve the existing defaults, Wings guarantees and lab safeguards. Spell termination and complete airborne persistence remain assigned to Stages C and D. This review authorizes no live installation, publication, merge or expansion of those boundaries.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Spell takeoff is charged at ground speed and the direct API bypasses spell rules
- Location: `src/KingmakerFlight/Native/FlightApi.cs:1114`; acceptance: B3, B5
- Basis: `requirement` — mission,exit:1; origin: first_review (Found while tracing the candidate's takeoff pricing and its passing native assertion.)
- Consequence: A legal takeoff can be refused or consume twice its intended movement. The direct command can also lift an overloaded spell recipient or avoid the additional climb price.
- Evidence: FlightApi.cs:702-710,1114-1122,1246-1251, TurnBudget.cs:22, FlightControls.cs:351-355,429-433 and CombatMovement.cs:239-255. FlyBudgetScenario.cs:262-269 multiplies by groundSpeed. STAGE-B.json:260-270 records 4.064 m/s airborne, 2.032 m/s grounded and a reported 0.5 m repeat takeoff. That represents about 0.246 s, double the required 0.123 s. The offline test supplies 6.096 m/s directly.
- Trigger: A grounded recipient with 30 ft ground speed takes off on 60 ft Fly, or the armored recipient in the recorded repeat-takeoff case takes off at 20 ft ground speed on 40 ft Fly.
- Expected: The prospective spell source determines takeoff affordability and the 0.5 m debit, without changing ordinary ground movement. Every spell takeoff refuses overload and keeps additional climb separate.
- Actual: Takeoff quotes and execution read CurrentSpeedMps before the controller owns an airborne flight. The spell speed postfix therefore returns the ground speed. The native repeat-takeoff check explicitly converts elapsed time back to metres using that ground speed, masking the overcharge. The non-pilot public TryTakeOff path also bypasses TakeoffRefusal and accepts the entire requested altitude as an ordinary takeoff cost.
- Why it blocks / does not: The owner explicitly requires the spell's speed for quotes and turn budgets and prohibits dividing by ground speed. Excess load and additional climb pricing are also required.
- Requested correction: Use the selected spell's effective flight speed for the grounded takeoff quote and movement receipt. Apply the same admission and minimum-height rules to every spell takeoff path, including TryTakeOff. Preserve Wings pricing and ground speed.
- Requested evidence: On both stacks, capture remaining seconds and cooldown before and after takeoff at 60 and 40 ft with different ground speeds. Show 0.5/6.096 s and 0.5/4.064 s respectively, exact affordability, insufficient-budget refusal, overload refusal, and a separately priced further climb. Cover generic and explicit commands.

**R1-F2** · P1 · defect · blocks readiness — Ground-start turns retain the wrong pilot sustain threshold
- Location: `src/KingmakerFlight/Native/FlightTravel.cs:103`; acceptance: B3, B4, B5
- Basis: `requirement` — mission,exit:1; origin: first_review (The new speed source was traced into the existing turn-travel and sustain machinery.)
- Consequence: The pilot can omit a required slow-flight check and give the player an incorrect risk preview on the first turn of flight.
- Evidence: FlightTravel.cs:81-85,103-115,174-178, FlyReadings.cs:142-147, TurnTravel.cs:39-44,75-91,180-185 and FlightPilot.cs:343-359,576-609. A 30 ft ground move gives a 4.572 m half-speed threshold. A 60 ft spell move requires 9.144 m. The budget scenario starts combat already airborne at FlyBudgetScenario.cs:132-155.
- Trigger: With the pilot enabled, a character starts its turn grounded at 30 ft, takes off on 60 ft Fly and travels 6 m before ending the turn.
- Expected: The pilot's normal-move threshold and projections use the applicable spell flight speed when a grounded unit begins flying, while retaining the turn's earned travel and failures.
- Actual: FlightTravel.Begin records a normal move from CurrentSpeedMps at turn start, including when the unit is grounded. TurnTravel retains that value throughout the turn. Taking off clears heading only. FlightPilot uses the retained normal move for projections and the end-of-turn sustain check.
- Why it blocks / does not: The mission requires actual spell speed to govern maneuver checks as well as movement. An omitted DC 10 check changes gameplay outcomes.
- Requested correction: Make the turn's flight threshold source-aware when flight begins. Preserve existing Wings behavior and the turn record's distance, failure and bend accounting.
- Requested evidence: Test grounded turn starts followed by spell takeoff at both speeds. Verify forecasts and actual turn-end checks below, at and above half the applicable normal move, including 6 m on a 60 ft flyer with 30 ft ground speed. Retain airborne-start and Wings regressions.

**R1-F3** · P1 · defect · blocks readiness — Approvals can survive changes to speed, source or turn
- Location: `src/KingmakerFlight/Core/AimPlan.cs:393`; acceptance: B1, B2, B3
- Basis: `requirement` — mission,exit:1; origin: first_review (Found by comparing what the new quotes calculate with what each confirmation actually retains.)
- Consequence: A player can be charged more time than approved or execute an order on a replacement effect or later turn without a fresh approval.
- Evidence: AimPlan.cs:393-400,419-459, FlightAim.cs:1439-1465,1714-1717,1779, FlyActionBar.cs:342-351, WingsAction.cs:123-126 and FlightPanel.cs:261-274,402-418,436-448. The destination session's source and turn checks do not provide the missing speed comparison in AimApproval.
- Trigger: Encumbrance changes after an aimed order is displayed but before fresh-route dispatch. A 5 m order still fits, although its time cost changes from about 0.82 s to 1.23 s.
- Expected: A change to any approved term invalidates the previous approval and presents a fresh quote before an order, roll or charge can occur.
- Actual: AimApproval records route cost in metres and risk but no speed or time price. A fresh route quote can therefore pass approval at a different speed, and dispatch uses the new quotedSpeed. FlyActionBar's held snapshot similarly retains metres without speed or turn identity. The panel tracks unit and height, only drops plans at turn changes with the pilot enabled, and does not bind a grounded plan to its prospective effect.
- Why it blocks / does not: The owner's Stage B instructions expressly require binding recipient, source, speed, risk and turn and confirming only approved terms.
- Requested correction: Carry the effective speed and relevant source, flight and turn identities through the displayed quote and confirmation paths. Recheck them before dispatch or release, including held commands and grounded panel plans. Keep existing settlement for changes after travel has begun.
- Requested evidence: Show an approved 5 m order changing from 60 to 40 ft while still affordable, a held action across a turn or speed change, and a grounded plan whose effect is replaced. Each stale confirmation must spend nothing, move nobody and roll nothing. A fresh confirmation should succeed on the new terms.

**R1-F4** · P1 · defect · blocks readiness — The Wings toolbar can take off on Fly and the chosen source is not shown
- Location: `src/KingmakerFlight/Native/WingsActionBar.cs:456`; acceptance: B1, B2, B6
- Basis: `requirement` — mission,exit:1; origin: first_review (The expanded active-source lookup changes the meaning of existing Wings toolbar callers.)
- Consequence: The Wings icon can silently launch a spell flight, leaving the user unable to select Wings as advertised. When both icons are lit, the player cannot reliably identify the source carrying the flight.
- Evidence: FlightSourceRegistry.cs:218-238, WingsActionBar.cs:349-365,456,518,598-600 and WingsAction.cs:96-110. FlightInput.cs:87, FlightPanel.cs:303-305 and FlightPlan.cs:210-215 omit the bound source in airborne status. FlyPlayScenario.cs:94-113 turns Wings on directly before the generic test. docs/CONTROLS.md:29-37 describes the Wings icon activating its Wings.
- Trigger: A grounded recipient has a valid Fly effect and a usable Wings toggle that is currently off, then clicks the Wings icon.
- Expected: A Wings action activates and selects Wings or explains its refusal. The Fly action selects its own spell. Generic commands follow the documented fallback, and the player can see the bound source.
- Actual: The Wings toolbar considers any active flight source sufficient. With Wings switched off and Fly active, WingsAction.Decide chooses TakeOff without activating Wings, and the generic execution chooses Fly. The delayed activation path also accepts any active source. Both Wings light paths use airborne state alone. The ordinary airborne readout and result omit the chosen source, while the Fly refusal merely says another source.
- Why it blocks / does not: Explicit source selection, visible source feedback and preservation of the Wings toolbar are required interaction behavior.
- Requested correction: Separate Wings-specific activation and selection from generic source availability, including prospective quotes and delayed activation. Show the actual bound source in ordinary flight feedback and make mixed-source indicators unambiguous. Align the controls documentation with that behavior.
- Requested evidence: Exercise the Wings toolbar with Wings initially off and Fly active, an unavailable Wings toggle, a pending activation, and both sources active. Verify the selected buff, visible status, marks and refusal behavior through the actual toolbar, alongside Wings-only and explicit Fly cases.

**R1-F5** · P2 · defect · blocks readiness — A full action bar removes the recipient's Fly command
- Location: `src/KingmakerFlight/Native/FlyActionBar.cs:211`; acceptance: B2, B5
- Basis: `requirement` — mission,exit:1; origin: first_review (Found during inspection of the new virtual slot's placement and refresh boundaries.)
- Consequence: A player with a populated toolbar loses the required recipient command. With active Wings, generic controls choose Wings and provide no equivalent explicit choice of Fly.
- Evidence: FlyActionBar.cs:210-228,264-285 and FlightApi.cs:290-305. The placement algorithm has no full-bar path. Its refresh comparison contains the effect reference only.
- Trigger: A recipient whose stored action slots are all occupied receives Fly, or the player fills the last available slot while Fly is active.
- Expected: The recipient can reach exactly one transient Fly command with a populated toolbar and after rearranging shortcuts, without losing or storing any existing action.
- Actual: IndexFor returns -1 when every stored slot is occupied. GetSlotPostfix only substitutes an empty slot, so the recipient gets no Fly command in that state. Tick also tracks changes to the effect without tracking changes to the chosen empty slot.
- Why it blocks / does not: The mission requires a discoverable recipient action while Fly is available and preservation of unrelated toolbar entries. It contains no empty-slot prerequisite.
- Requested correction: Provide a non-destructive action-bar placement or fallback for a full bar and refresh the displayed command when its placement changes. Keep the command transient and preserve the no-permanent-panel constraint.
- Requested evidence: Use a fully populated recipient bar and a bar with one free slot. Show that Fly remains reachable when a shortcut fills its current position, all unrelated bindings survive, and the transient command disappears cleanly when the effect ends.

**R1-F6** · P1 · defect · blocks readiness — Verified Call of the Wild Fly bypasses the incomplete-feature isolation boundary
- Location: `src/KingmakerFlight/Native/FlightSourceRegistry.cs:267`; acceptance: B1, B2
- Basis: `requirement` — mission,exit:1; origin: first_review (Found while checking the Stage A isolation boundary against the newly admitted existing spell source.)
- Consequence: Ordinary Call of the Wild saves can enter spell-flight lifecycle and persistence behavior before the required loss and resume dependencies have been completed or qualified.
- Evidence: FlySpell.cs:67-73,123-138,194-203,445-453, FlightSourceRegistry.cs:262-269,337-345 and FlyActionBar.cs:198-204. FlightPersistence.cs:184-201 serializes recognized active sources, and ResumeLoad.cs:63-78 accepts them through IsActive. The owner's section 3 explicitly defers exposure of incomplete spell behavior to normal saves.
- Trigger: Flight and the verified Call of the Wild build load without an accepted lab request, and a party member receives that mod's normal Fly buff.
- Expected: Until the later dependencies are ready, the new spell-flight integration stays within the authorized isolated environment on both stacks. Existing Call of the Wild spell behavior and ordinary Wings flight remain intact.
- Actual: The lab request protects registration of Flight's own blueprints. Verification of Call of the Wild's existing Fly occurs independently of that request. The new registry, command and active-token paths admit the verified effect without a lab boundary, making incomplete spell flight available in ordinary sessions and eligible for the existing save and resume paths.
- Why it blocks / does not: Keeping each dependent draft safe on its own is a current requirement. Complete Stage C or D behavior is not being demanded in this review.
- Requested correction: Enforce the Stage B exposure boundary consistently for spell source admission, the recipient command and spell resume eligibility. Preserve independent existing-spell inventory and verification and avoid modifying Call of the Wild's assets.
- Requested evidence: Provide a no-request negative control in the isolated environment with verified Call of the Wild Fly. Show that its ordinary spell remains available but Flight cannot begin or resume spell flight there, while Wings still works. Demonstrate positive admission in authorized Stage B runs on both stacks.

**R1-F7** · P2 · defect · blocks readiness — An insufficient landing quote reports half the actual drop
- Location: `src/KingmakerFlight/Core/FlightControls.cs:432`; acceptance: B2, B3
- Basis: `requirement` — mission,exit:1; origin: first_review (The new half-price descent makes the previous equality between drop and movement cost invalid.)
- Consequence: An unaffordable landing from 3 m is described as requiring only 1.5 m of altitude change. The displayed refusal contradicts the character's height and the refusal returned on execution.
- Evidence: FlightControls.cs:407-411,432-433 versus 262-264. CombatMovement.cs:201-209 falls back to the charged metres when altitudeMetres is null. FlyAction.cs:95-96 exposes that refusal in the command tooltip.
- Trigger: A spell flyer requests a voluntary landing when the remaining movement is below half its altitude.
- Expected: An insufficient landing quote gives the full height to descend and the separate half-drop movement requirement, matching execution.
- Actual: The quote multiplies the landing drop by the descent share and passes a null altitude to Affordability. That method then describes the discounted movement as the height. Execution passes the actual altitude separately, producing a different refusal.
- Why it blocks / does not: The recipient command must give an accurate price or refusal, and previews must agree with the order they describe.
- Requested correction: Pass the actual drop as the altitude for landing affordability in the quote, independently of its discounted movement cost.
- Requested evidence: Add a 3 m spell landing with less than 1.5 m of movement left. Assert that preview, tooltip and execution name the same 3 m drop and 1.5 m cost, with no movement spent. Retain Wings refusal behavior.

**R1-F8** · P2 · defect · blocks readiness — TrySetAltitude dereferences the controller after shutdown
- Location: `src/KingmakerFlight/Native/FlightApi.cs:884`; acceptance: B3, B6
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightApi.cs; origin: first_review (Introduced by moving the rise calculation ahead of the existing availability check.)
- Consequence: An altitude command against an unavailable Flight instance throws instead of returning its existing disabled refusal, which can abort the calling harness or integration.
- Evidence: FlightApi.cs:47-51,119-121,876-888,1519-1530. The feature diff moves the Controller dereference out of the branch previously guarded by !Active.
- Trigger: A caller retaining a unit invokes the public altitude command before Flight is enabled or after FlightApi.Shutdown has cleared Controller.
- Expected: A command against a disabled or shut-down Flight instance returns its normal refusal without accessing an absent controller or changing state.
- Actual: TrySetAltitude now reads Controller.OwnedAltitude before the disabled-state refusal. Controller is null before initialization and after shutdown. The surrounding Guarded method logs and rethrows the resulting exception.
- Why it blocks / does not: The changed public command lost an existing safe refusal path during the lifecycle whose unload behavior this draft must preserve.
- Requested correction: Perform the availability and unit checks before reading the controller or resolving the rates. Keep the source check ahead of any charge or write.
- Requested evidence: Exercise TrySetAltitude with a non-null unit before activation or after successful shutdown, and after normal activation. Verify a clean disabled refusal in the former case and the correct source-specific cost in the latter.

**R1-F9** · P1 · evidence_gap · blocks readiness — The new native verdicts accept passing labels without the required observations
- Location: `scripts/runtime/FlightLab.Common.ps1:3351`; acceptance: B5, B6
- Basis: `required_evidence` — mission,exit:2; origin: first_review (Found by tracing the newly registered scenarios through the final run verdict and negative-test coverage.)
- Consequence: A result can qualify with missing measurements, evidence for a different recipient or pilot mode, or stale slot data. These gates cannot reliably detect a regression in the behavior they claim to qualify.
- Evidence: FlightLab.Common.ps1:1741-1748,3351-3368,3612-3620,3656. Removing Stage B check data while retaining passing labels leaves the scenario-specific checks satisfied. FlyBudgetScenario.cs:193-194,212-225,265-269,339-344 illustrates unvalidated measurements and copied state. The new runtime tests register these scenarios without equivalent Stage B payload rejection fixtures.
- Trigger: A Stage B scenario result retains all required check names and passed flags but loses its data objects, or carries a pilot-off measurement payload under the pilot-on scenario.
- Expected: The verdict independently checks required Stage B measurements and their relationship to the run, stack, actor, source and pilot setting. Claimed postconditions are observed after the action.
- Actual: The three new scenario registrations require passing check-name prefixes. Get-SpellProblems has no case validating their Stage B payloads. Both budget modes use the same prefix set. The harness also tests the load helper instead of its measured native speed and copies the earlier wizard-slot count into the repeat-takeoff result instead of rereading it.
- Why it blocks / does not: The owner's verification section requires new evidence and safety tests through normal gates and explicit rejection of missing, stale, empty, wrong-character and wrong-stack evidence.
- Requested correction: Add scenario-specific validation and adversarial fixtures for the play and both budget modes. Validate the expected effect and recipient, measured speeds, route and budget preconditions, exact and short outcomes, pilot mode and roll, and fresh post-cycle spell identity, clock and caster expenditure. Retain the existing launcher identity and isolation checks.
- Requested evidence: Demonstrate full verdict rejection for removed or empty measurement data, a mismatched actor or effect, exchanged pilot-mode payloads, wrong-stack spell identity, stale cycle state and contradictory numerical results. Show valid fixtures for both stacks and a passing repaired gate.

**R1-F10** · P1 · evidence_gap · blocks readiness — The reported visible command and roll were checked only through internal state
- Location: `tools/RuntimeHarness/FlyPlayScenario.cs:59`; acceptance: B1, B2, B4, B5, B6
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The reported visible UI claims were compared with the actual observation points in the harness.)
- Consequence: The checks can pass with an invisible or unusable button, a missing tooltip or mark, broken held-press protection, or a roll that never reaches the player.
- Evidence: FlightApi.cs:290-305, FlyPlayScenario.cs:59-89 and FlyBudgetScenario.cs:178-186. FlightPilot.cs:316-325 assigns LastCheck before displaying it. ToolbarScenario.cs:530-629 already demonstrates native slot and pointer observations. ProductAccess.cs:311,504 exposes drawn readout lines and frame.
- Trigger: The virtual mechanic slot exists but its bar fails to refresh or display it, or the pilot records a check whose message is not rendered.
- Expected: The gated native evidence observes the rendered recipient command and visible pilot result, and exercises held actions through the real UI event path. Injected input is acceptable when identified.
- Actual: FlyCommandShown calls the product's own IndexFor and UISettings.GetSlot and reads the mechanic object's title, description and state. ClickFlyCommand invokes OnClick directly. These checks bypass the displayed ActionBarSlot, its actual icon, hover, mark and pointer lifecycle. The pilot assertion reads PilotLastCheck and checks for a substring, without observing a fresh drawn roll.
- Why it blocks / does not: B5 requires the command shown on the recipient and a visible forced roll on both stacks. Stage B also explicitly requires verification of a held action. Direct mechanic calls do not establish those observations.
- Requested correction: Observe the active UI slot bound to the recipient, its icon, hover text, mark and actual injected press/release behavior. Cover selection, effect and displayed-order changes during a hold, drag refusal and unrelated bindings. Record a fresh drawn pilot roll with the expected actor, die, modifier, DC and outcome. Include affected Wings toolbar regressions.
- Requested evidence: Provide gated observations on both stacks showing the command appearing, operating, lighting and disappearing correctly, stale holds producing no action, unrelated shortcuts remaining usable, and the CL 5 forced +8 roll in a newly rendered readout. Physical input is not required.

**R1-F11** · P2 · evidence_gap · blocks readiness — Spell movement qualification omits the full range, Stop and a priced corner
- Location: `tools/RuntimeHarness/FlyBudgetScenario.cs:299`; acceptance: B3, B5
- Basis: `required_evidence` — mission,exit:2; origin: first_review (Found when mapping the exact recorded movement cells to the owner's Stage B verification instructions.)
- Consequence: The evidence leaves the spell's full movement boundary, partial-order settlement and bend accounting unqualified. A defect at the end of the budget or on a stopped or turning spell order could pass the presented cells.
- Evidence: FlyBudgetScenario.cs:195-228,299-325. STAGE-B.json:238-258 records 10 m traveled at each speed with 8.314089 m and 2.17011952 m left in one run. These are useful partial-move observations. The 18.288 m and 12.192 m figures are initial budget conversions. The owner's sections 2 and 3 require measured travel, movement left, Stop and a corner.
- Trigger: A spell flyer spends its full normal move, stops partway through an order, or completes a route with a chargeable bend.
- Expected: Measure the full three-second flight range and remaining time at both speeds, and verify ordinary Stop and a priced bend with spell rates and the pilot's existing accounting.
- Actual: The spell budget cases exercise straight 3 m climb orders and a 10 m level order from a seeded three-second budget. They do not measure travel through the full normal move or exercise Stop and a priced corner on the new spell profile. The cited corner and settlement regressions exercise Wings.
- Why it blocks / does not: These are current movement acceptance obligations. Spell loss during paid travel and the final combined qualification remain outside this draft.
- Requested correction: Retain the partial-move checks and add controlled full-budget travel observations with start and end movement time and measured displacement. Exercise an ordinary stopped spell order and a spell route with a priced bend, including earned costs and absence of duplicate charges.
- Requested evidence: Supply gated measurements on both stacks for the 18.288 m and 12.192 m normal moves with stated engine tolerances and remaining seconds. Show Stop settling earned movement once and a corner preserving the expected route, bend fee and pilot outcome. Spell expiry or dispel during travel is reserved for Stage C.

#### Evidence assessment

- **Inspected:** The enrolled mission, owner instructions, developer report, transcript guide, prior-findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; The complete supplied feature diff and changed files, including the Core rules, Native adapters and controls, runtime harness, gate scripts, offline tests and cast fixtures.; docs/FLY-SPELL.md, docs/CONTROLS.md, maneuverability and save contracts, and docs/evidence/s13/STAGE-B.md and STAGE-B.json, including retained failures and stack-specific observations.
- **Executed verification:** Confirmed the controller's test#ee23aed1c6 receipt and matching log digest for the clean candidate a1f73b788525a7599866a8bf00ca173372bf085e. scripts/Test.ps1 exited successfully with 639 behavior tests, 7 build-input checks and 87 runtime-lab checks passing.; Verified from Git history and the intervening diff that the recorded native source 63674217ccf03ec4af84a19723a704a1ec1ca7ea and the candidate have identical product and harness source. The intervening changes concern documentation, cast fixtures and gate tests.; Inspected the sanitized native records for both stacks. They report successful spell-cast, Fly play, both Fly budget scenarios, late-write, hover-unload, Wings budget and steady-aim runs, with restoration and release recorded. The product digest matches the candidate's build receipt.
- **Source inspection only:** Traced movement receipts and affordability through FlightControls, CombatMovement, TurnBudget, FlightApi and the speed postfix.; Traced pilot travel sampling, sustain classification, aim approvals, height confirmations, held gestures and source selection through their adjacent callers.; Inspected ordinary-session spell resolution, flight-source admission, save projection and resume validation without exercising any save or runtime workflow.
- **Required gaps:** Independent measurement of the spell-speed takeoff debit and ground-start pilot thresholds.; A fresh rendered observation of the recipient command, its interactions and the forced pilot roll, including held-action and mixed-source behavior.; Spell-flight Stop and corner coverage and measured travel through the full normal-move budget at both speeds.; Stage B gate validation of scenario-specific measurements, identity, mode and effect continuity, with negative fixtures rejecting invalid evidence.
- **Limitations:** The review sandbox permits read-only inspection. I did not build, launch Kingmaker or run native scenarios.; The foreground transcript provides gate-receipt guidance. Private native result archives, raw journals and physical UI captures were unavailable for independent inspection. The sanitized records support the measurements they contain.; Physical input, controller delivery and experimental Fly destination cells remain unobserved as disclosed. CL 6's +9 is supported offline only.; Call of the Wild's own grounded speed increase was recorded separately. I found no basis to attribute that increase to Flight's airborne speed patch.

#### Summary

- **Delivered behavior:** The candidate adds exact-instance spell sources, a transient recipient command, airborne speed selection, spell-specific ascent and descent formulas and the caster-level Fly modifier. Recorded native measurements support the tested 60/40 ft speeds, straight-order prices, half-price landing, independent flyers and airborne casting. The offline gate passed. The remaining defects and evidence gaps prevent Stage B readiness.
- **Scope reviewed:** Reviewed the complete Stage B feature diff against B1–B6 and the owner's governing mission. Checked for misleading passes from ground-speed conversion, internal UI state and check-prefix verdicts, and for unwarranted failures from the documentation-only head delta or Call of the Wild's own ground-speed change. Adjacent paths inspected include Wings activation and gesture handling, FlightPlan and FlightPanel, Ctrl aiming and destination sessions, pilot confirmation and sustain, TurnTravel, TurnBudget, movement settlement, ordinary spell resolution, save projection, resume and unload. Reviewed the gate receipt, both-stack evidence, retained failures, runtime verdicts and fixtures.
- **Pending later-phase work:** Stage C covers expiration, dispel, recasts, overlapping casters and interruption on loss of magic.; Stage D covers complete airborne spell persistence, mixed-party saves, combined qualification and the final candidate handoff. Experimental Fly destination and gamepad qualification remains deferred or explicitly unobserved under the enrollment.
- **Unresolved questions:** none
- **Remaining owner review:** Assess the provisional movement and maneuverability adaptations after engineering qualification.; Evaluate physical mouse, keyboard and controller delivery, first-frame presentation and the previously reported flashing behavior in guarded playtesting.; Make the final candidate and release decision after the dependent stages are complete.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a287ff-fbff-7580-9150-c7a41b5927f6`, duration 694.0s, response sha256 `20821806c099ed72d2c9b9e09ed6795aabf031490a3fae1d5fbb2ac050794de0`, request `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r01-4b3577`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "a1f73b788525a7599866a8bf00ca173372bf085e",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Stage B has working spell-flight functionality and a confirmed passing offline gate. Takeoff pricing, pilot checks, approval validity, source selection and the boundary around normal saves still have material defects. The native verdicts also leave required behavior unverified.\n\n## Continuation for Claude\nCorrect the source-dependent movement accounting, including takeoffs from the ground and pilot checks on turns that start grounded. Require fresh approval when the displayed terms change. Preserve the Wings action as a Wings action, expose the actual chosen source, and keep the recipient command available without overwriting shortcuts. Keep incomplete spell-flight behavior isolated from normal saves. Repair the altitude-command regression and landing refusal text.\n\nStrengthen the Stage B verdicts and negative fixtures, then requalify affected cells on both supported stacks through the approved isolated gates. Record actual movement time, visible command and roll observations, held-action behavior, Stop and corner outcomes. The structured findings specify the individual acceptance observations. Preserve the existing defaults, Wings guarantees and lab safeguards. Spell termination and complete airborne persistence remain assigned to Stages C and D. This review authorizes no live installation, publication, merge or expansion of those boundaries.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's test#ee23aed1c6 receipt and matching log digest for the clean candidate a1f73b788525a7599866a8bf00ca173372bf085e. scripts/Test.ps1 exited successfully with 639 behavior tests, 7 build-input checks and 87 runtime-lab checks passing.",
      "Verified from Git history and the intervening diff that the recorded native source 63674217ccf03ec4af84a19723a704a1ec1ca7ea and the candidate have identical product and harness source. The intervening changes concern documentation, cast fixtures and gate tests.",
      "Inspected the sanitized native records for both stacks. They report successful spell-cast, Fly play, both Fly budget scenarios, late-write, hover-unload, Wings budget and steady-aim runs, with restoration and release recorded. The product digest matches the candidate's build receipt."
    ],
    "inspected": [
      "The enrolled mission, owner instructions, developer report, transcript guide, prior-findings ledger, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "The complete supplied feature diff and changed files, including the Core rules, Native adapters and controls, runtime harness, gate scripts, offline tests and cast fixtures.",
      "docs/FLY-SPELL.md, docs/CONTROLS.md, maneuverability and save contracts, and docs/evidence/s13/STAGE-B.md and STAGE-B.json, including retained failures and stack-specific observations."
    ],
    "limitations": [
      "The review sandbox permits read-only inspection. I did not build, launch Kingmaker or run native scenarios.",
      "The foreground transcript provides gate-receipt guidance. Private native result archives, raw journals and physical UI captures were unavailable for independent inspection. The sanitized records support the measurements they contain.",
      "Physical input, controller delivery and experimental Fly destination cells remain unobserved as disclosed. CL 6's +9 is supported offline only.",
      "Call of the Wild's own grounded speed increase was recorded separately. I found no basis to attribute that increase to Flight's airborne speed patch."
    ],
    "required_gaps": [
      "Independent measurement of the spell-speed takeoff debit and ground-start pilot thresholds.",
      "A fresh rendered observation of the recipient command, its interactions and the forced pilot roll, including held-action and mixed-source behavior.",
      "Spell-flight Stop and corner coverage and measured travel through the full normal-move budget at both speeds.",
      "Stage B gate validation of scenario-specific measurements, identity, mode and effect continuity, with negative fixtures rejecting invalid evidence."
    ],
    "source_inspection_only": [
      "Traced movement receipts and affordability through FlightControls, CombatMovement, TurnBudget, FlightApi and the speed postfix.",
      "Traced pilot travel sampling, sustain classification, aim approvals, height confirmations, held gestures and source selection through their adjacent callers.",
      "Inspected ordinary-session spell resolution, flight-source admission, save projection and resume validation without exercising any save or runtime workflow."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B3",
        "B5"
      ],
      "actual": "Takeoff quotes and execution read CurrentSpeedMps before the controller owns an airborne flight. The spell speed postfix therefore returns the ground speed. The native repeat-takeoff check explicitly converts elapsed time back to metres using that ground speed, masking the overcharge. The non-pilot public TryTakeOff path also bypasses TakeoffRefusal and accepts the entire requested altitude as an ordinary takeoff cost.",
      "basis": {
        "consequence": "A legal takeoff can be refused or consume twice its intended movement. The direct command can also lift an overloaded spell recipient or avoid the additional climb price.",
        "evidence": "FlightApi.cs:702-710,1114-1122,1246-1251, TurnBudget.cs:22, FlightControls.cs:351-355,429-433 and CombatMovement.cs:239-255. FlyBudgetScenario.cs:262-269 multiplies by groundSpeed. STAGE-B.json:260-270 records 4.064 m/s airborne, 2.032 m/s grounded and a reported 0.5 m repeat takeoff. That represents about 0.246 s, double the required 0.123 s. The offline test supplies 6.096 m/s directly.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Found while tracing the candidate's takeoff pricing and its passing native assertion.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires the spell's speed for quotes and turn budgets and prohibits dividing by ground speed. Excess load and additional climb pricing are also required.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The prospective spell source determines takeoff affordability and the 0.5 m debit, without changing ordinary ground movement. Every spell takeoff refuses overload and keeps additional climb separate.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightApi.cs",
        "line": 1114
      },
      "priority": "P1",
      "requested_correction": "Use the selected spell's effective flight speed for the grounded takeoff quote and movement receipt. Apply the same admission and minimum-height rules to every spell takeoff path, including TryTakeOff. Preserve Wings pricing and ground speed.",
      "requested_evidence": "On both stacks, capture remaining seconds and cooldown before and after takeoff at 60 and 40 ft with different ground speeds. Show 0.5/6.096 s and 0.5/4.064 s respectively, exact affordability, insufficient-budget refusal, overload refusal, and a separately priced further climb. Cover generic and explicit commands.",
      "title": "Spell takeoff is charged at ground speed and the direct API bypasses spell rules",
      "trigger": "A grounded recipient with 30 ft ground speed takes off on 60 ft Fly, or the armored recipient in the recorded repeat-takeoff case takes off at 20 ft ground speed on 40 ft Fly."
    },
    {
      "acceptance_ids": [
        "B3",
        "B4",
        "B5"
      ],
      "actual": "FlightTravel.Begin records a normal move from CurrentSpeedMps at turn start, including when the unit is grounded. TurnTravel retains that value throughout the turn. Taking off clears heading only. FlightPilot uses the retained normal move for projections and the end-of-turn sustain check.",
      "basis": {
        "consequence": "The pilot can omit a required slow-flight check and give the player an incorrect risk preview on the first turn of flight.",
        "evidence": "FlightTravel.cs:81-85,103-115,174-178, FlyReadings.cs:142-147, TurnTravel.cs:39-44,75-91,180-185 and FlightPilot.cs:343-359,576-609. A 30 ft ground move gives a 4.572 m half-speed threshold. A 60 ft spell move requires 9.144 m. The budget scenario starts combat already airborne at FlyBudgetScenario.cs:132-155.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new speed source was traced into the existing turn-travel and sustain machinery.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires actual spell speed to govern maneuver checks as well as movement. An omitted DC 10 check changes gameplay outcomes.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The pilot's normal-move threshold and projections use the applicable spell flight speed when a grounded unit begins flying, while retaining the turn's earned travel and failures.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightTravel.cs",
        "line": 103
      },
      "priority": "P1",
      "requested_correction": "Make the turn's flight threshold source-aware when flight begins. Preserve existing Wings behavior and the turn record's distance, failure and bend accounting.",
      "requested_evidence": "Test grounded turn starts followed by spell takeoff at both speeds. Verify forecasts and actual turn-end checks below, at and above half the applicable normal move, including 6 m on a 60 ft flyer with 30 ft ground speed. Retain airborne-start and Wings regressions.",
      "title": "Ground-start turns retain the wrong pilot sustain threshold",
      "trigger": "With the pilot enabled, a character starts its turn grounded at 30 ft, takes off on 60 ft Fly and travels 6 m before ending the turn."
    },
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B3"
      ],
      "actual": "AimApproval records route cost in metres and risk but no speed or time price. A fresh route quote can therefore pass approval at a different speed, and dispatch uses the new quotedSpeed. FlyActionBar's held snapshot similarly retains metres without speed or turn identity. The panel tracks unit and height, only drops plans at turn changes with the pilot enabled, and does not bind a grounded plan to its prospective effect.",
      "basis": {
        "consequence": "A player can be charged more time than approved or execute an order on a replacement effect or later turn without a fresh approval.",
        "evidence": "AimPlan.cs:393-400,419-459, FlightAim.cs:1439-1465,1714-1717,1779, FlyActionBar.cs:342-351, WingsAction.cs:123-126 and FlightPanel.cs:261-274,402-418,436-448. The destination session's source and turn checks do not provide the missing speed comparison in AimApproval.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Found by comparing what the new quotes calculate with what each confirmation actually retains.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The owner's Stage B instructions expressly require binding recipient, source, speed, risk and turn and confirming only approved terms.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A change to any approved term invalidates the previous approval and presents a fresh quote before an order, roll or charge can occur.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Core/AimPlan.cs",
        "line": 393
      },
      "priority": "P1",
      "requested_correction": "Carry the effective speed and relevant source, flight and turn identities through the displayed quote and confirmation paths. Recheck them before dispatch or release, including held commands and grounded panel plans. Keep existing settlement for changes after travel has begun.",
      "requested_evidence": "Show an approved 5 m order changing from 60 to 40 ft while still affordable, a held action across a turn or speed change, and a grounded plan whose effect is replaced. Each stale confirmation must spend nothing, move nobody and roll nothing. A fresh confirmation should succeed on the new terms.",
      "title": "Approvals can survive changes to speed, source or turn",
      "trigger": "Encumbrance changes after an aimed order is displayed but before fresh-route dispatch. A 5 m order still fits, although its time cost changes from about 0.82 s to 1.23 s."
    },
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B6"
      ],
      "actual": "The Wings toolbar considers any active flight source sufficient. With Wings switched off and Fly active, WingsAction.Decide chooses TakeOff without activating Wings, and the generic execution chooses Fly. The delayed activation path also accepts any active source. Both Wings light paths use airborne state alone. The ordinary airborne readout and result omit the chosen source, while the Fly refusal merely says another source.",
      "basis": {
        "consequence": "The Wings icon can silently launch a spell flight, leaving the user unable to select Wings as advertised. When both icons are lit, the player cannot reliably identify the source carrying the flight.",
        "evidence": "FlightSourceRegistry.cs:218-238, WingsActionBar.cs:349-365,456,518,598-600 and WingsAction.cs:96-110. FlightInput.cs:87, FlightPanel.cs:303-305 and FlightPlan.cs:210-215 omit the bound source in airborne status. FlyPlayScenario.cs:94-113 turns Wings on directly before the generic test. docs/CONTROLS.md:29-37 describes the Wings icon activating its Wings.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The expanded active-source lookup changes the meaning of existing Wings toolbar callers.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Explicit source selection, visible source feedback and preservation of the Wings toolbar are required interaction behavior.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A Wings action activates and selects Wings or explains its refusal. The Fly action selects its own spell. Generic commands follow the documented fallback, and the player can see the bound source.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerFlight/Native/WingsActionBar.cs",
        "line": 456
      },
      "priority": "P1",
      "requested_correction": "Separate Wings-specific activation and selection from generic source availability, including prospective quotes and delayed activation. Show the actual bound source in ordinary flight feedback and make mixed-source indicators unambiguous. Align the controls documentation with that behavior.",
      "requested_evidence": "Exercise the Wings toolbar with Wings initially off and Fly active, an unavailable Wings toggle, a pending activation, and both sources active. Verify the selected buff, visible status, marks and refusal behavior through the actual toolbar, alongside Wings-only and explicit Fly cases.",
      "title": "The Wings toolbar can take off on Fly and the chosen source is not shown",
      "trigger": "A grounded recipient has a valid Fly effect and a usable Wings toggle that is currently off, then clicks the Wings icon."
    },
    {
      "acceptance_ids": [
        "B2",
        "B5"
      ],
      "actual": "IndexFor returns -1 when every stored slot is occupied. GetSlotPostfix only substitutes an empty slot, so the recipient gets no Fly command in that state. Tick also tracks changes to the effect without tracking changes to the chosen empty slot.",
      "basis": {
        "consequence": "A player with a populated toolbar loses the required recipient command. With active Wings, generic controls choose Wings and provide no equivalent explicit choice of Fly.",
        "evidence": "FlyActionBar.cs:210-228,264-285 and FlightApi.cs:290-305. The placement algorithm has no full-bar path. Its refresh comparison contains the effect reference only.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Found during inspection of the new virtual slot's placement and refresh boundaries.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires a discoverable recipient action while Fly is available and preservation of unrelated toolbar entries. It contains no empty-slot prerequisite.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The recipient can reach exactly one transient Fly command with a populated toolbar and after rearranging shortcuts, without losing or storing any existing action.",
      "id": "R1-F5",
      "location": {
        "file": "src/KingmakerFlight/Native/FlyActionBar.cs",
        "line": 211
      },
      "priority": "P2",
      "requested_correction": "Provide a non-destructive action-bar placement or fallback for a full bar and refresh the displayed command when its placement changes. Keep the command transient and preserve the no-permanent-panel constraint.",
      "requested_evidence": "Use a fully populated recipient bar and a bar with one free slot. Show that Fly remains reachable when a shortcut fills its current position, all unrelated bindings survive, and the transient command disappears cleanly when the effect ends.",
      "title": "A full action bar removes the recipient's Fly command",
      "trigger": "A recipient whose stored action slots are all occupied receives Fly, or the player fills the last available slot while Fly is active."
    },
    {
      "acceptance_ids": [
        "B1",
        "B2"
      ],
      "actual": "The lab request protects registration of Flight's own blueprints. Verification of Call of the Wild's existing Fly occurs independently of that request. The new registry, command and active-token paths admit the verified effect without a lab boundary, making incomplete spell flight available in ordinary sessions and eligible for the existing save and resume paths.",
      "basis": {
        "consequence": "Ordinary Call of the Wild saves can enter spell-flight lifecycle and persistence behavior before the required loss and resume dependencies have been completed or qualified.",
        "evidence": "FlySpell.cs:67-73,123-138,194-203,445-453, FlightSourceRegistry.cs:262-269,337-345 and FlyActionBar.cs:198-204. FlightPersistence.cs:184-201 serializes recognized active sources, and ResumeLoad.cs:63-78 accepts them through IsActive. The owner's section 3 explicitly defers exposure of incomplete spell behavior to normal saves.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "Found while checking the Stage A isolation boundary against the newly admitted existing spell source.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Keeping each dependent draft safe on its own is a current requirement. Complete Stage C or D behavior is not being demanded in this review.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Until the later dependencies are ready, the new spell-flight integration stays within the authorized isolated environment on both stacks. Existing Call of the Wild spell behavior and ordinary Wings flight remain intact.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightSourceRegistry.cs",
        "line": 267
      },
      "priority": "P1",
      "requested_correction": "Enforce the Stage B exposure boundary consistently for spell source admission, the recipient command and spell resume eligibility. Preserve independent existing-spell inventory and verification and avoid modifying Call of the Wild's assets.",
      "requested_evidence": "Provide a no-request negative control in the isolated environment with verified Call of the Wild Fly. Show that its ordinary spell remains available but Flight cannot begin or resume spell flight there, while Wings still works. Demonstrate positive admission in authorized Stage B runs on both stacks.",
      "title": "Verified Call of the Wild Fly bypasses the incomplete-feature isolation boundary",
      "trigger": "Flight and the verified Call of the Wild build load without an accepted lab request, and a party member receives that mod's normal Fly buff."
    },
    {
      "acceptance_ids": [
        "B2",
        "B3"
      ],
      "actual": "The quote multiplies the landing drop by the descent share and passes a null altitude to Affordability. That method then describes the discounted movement as the height. Execution passes the actual altitude separately, producing a different refusal.",
      "basis": {
        "consequence": "An unaffordable landing from 3 m is described as requiring only 1.5 m of altitude change. The displayed refusal contradicts the character's height and the refusal returned on execution.",
        "evidence": "FlightControls.cs:407-411,432-433 versus 262-264. CombatMovement.cs:201-209 falls back to the charged metres when altitudeMetres is null. FlyAction.cs:95-96 exposes that refusal in the command tooltip.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new half-price descent makes the previous equality between drop and movement cost invalid.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The recipient command must give an accurate price or refusal, and previews must agree with the order they describe.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An insufficient landing quote gives the full height to descend and the separate half-drop movement requirement, matching execution.",
      "id": "R1-F7",
      "location": {
        "file": "src/KingmakerFlight/Core/FlightControls.cs",
        "line": 432
      },
      "priority": "P2",
      "requested_correction": "Pass the actual drop as the altitude for landing affordability in the quote, independently of its discounted movement cost.",
      "requested_evidence": "Add a 3 m spell landing with less than 1.5 m of movement left. Assert that preview, tooltip and execution name the same 3 m drop and 1.5 m cost, with no movement spent. Retain Wings refusal behavior.",
      "title": "An insufficient landing quote reports half the actual drop",
      "trigger": "A spell flyer requests a voluntary landing when the remaining movement is below half its altitude."
    },
    {
      "acceptance_ids": [
        "B3",
        "B6"
      ],
      "actual": "TrySetAltitude now reads Controller.OwnedAltitude before the disabled-state refusal. Controller is null before initialization and after shutdown. The surrounding Guarded method logs and rethrows the resulting exception.",
      "basis": {
        "consequence": "An altitude command against an unavailable Flight instance throws instead of returning its existing disabled refusal, which can abort the calling harness or integration.",
        "evidence": "FlightApi.cs:47-51,119-121,876-888,1519-1530. The feature diff moves the Controller dereference out of the branch previously guarded by !Active.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "Introduced by moving the rise calculation ahead of the existing availability check.",
        "reference": "file:src/KingmakerFlight/Native/FlightApi.cs",
        "related_to": []
      },
      "blocking_rationale": "The changed public command lost an existing safe refusal path during the lifecycle whose unload behavior this draft must preserve.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A command against a disabled or shut-down Flight instance returns its normal refusal without accessing an absent controller or changing state.",
      "id": "R1-F8",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightApi.cs",
        "line": 884
      },
      "priority": "P2",
      "requested_correction": "Perform the availability and unit checks before reading the controller or resolving the rates. Keep the source check ahead of any charge or write.",
      "requested_evidence": "Exercise TrySetAltitude with a non-null unit before activation or after successful shutdown, and after normal activation. Verify a clean disabled refusal in the former case and the correct source-specific cost in the latter.",
      "title": "TrySetAltitude dereferences the controller after shutdown",
      "trigger": "A caller retaining a unit invokes the public altitude command before Flight is enabled or after FlightApi.Shutdown has cleared Controller."
    },
    {
      "acceptance_ids": [
        "B5",
        "B6"
      ],
      "actual": "The three new scenario registrations require passing check-name prefixes. Get-SpellProblems has no case validating their Stage B payloads. Both budget modes use the same prefix set. The harness also tests the load helper instead of its measured native speed and copies the earlier wizard-slot count into the repeat-takeoff result instead of rereading it.",
      "basis": {
        "consequence": "A result can qualify with missing measurements, evidence for a different recipient or pilot mode, or stale slot data. These gates cannot reliably detect a regression in the behavior they claim to qualify.",
        "evidence": "FlightLab.Common.ps1:1741-1748,3351-3368,3612-3620,3656. Removing Stage B check data while retaining passing labels leaves the scenario-specific checks satisfied. FlyBudgetScenario.cs:193-194,212-225,265-269,339-344 illustrates unvalidated measurements and copied state. The new runtime tests register these scenarios without equivalent Stage B payload rejection fixtures.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Found by tracing the newly registered scenarios through the final run verdict and negative-test coverage.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The owner's verification section requires new evidence and safety tests through normal gates and explicit rejection of missing, stale, empty, wrong-character and wrong-stack evidence.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The verdict independently checks required Stage B measurements and their relationship to the run, stack, actor, source and pilot setting. Claimed postconditions are observed after the action.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 3351
      },
      "priority": "P1",
      "requested_correction": "Add scenario-specific validation and adversarial fixtures for the play and both budget modes. Validate the expected effect and recipient, measured speeds, route and budget preconditions, exact and short outcomes, pilot mode and roll, and fresh post-cycle spell identity

---

<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r01-review part=2/2 sha256=2e0daf9bfc74c4d96b6688f82c5194d5b3b7a7cc25a2279bc0d0e89fcc0f47e1 -->
_Part 2 of 2._

, clock and caster expenditure. Retain the existing launcher identity and isolation checks.",
      "requested_evidence": "Demonstrate full verdict rejection for removed or empty measurement data, a mismatched actor or effect, exchanged pilot-mode payloads, wrong-stack spell identity, stale cycle state and contradictory numerical results. Show valid fixtures for both stacks and a passing repaired gate.",
      "title": "The new native verdicts accept passing labels without the required observations",
      "trigger": "A Stage B scenario result retains all required check names and passed flags but loses its data objects, or carries a pilot-off measurement payload under the pilot-on scenario."
    },
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B4",
        "B5",
        "B6"
      ],
      "actual": "FlyCommandShown calls the product's own IndexFor and UISettings.GetSlot and reads the mechanic object's title, description and state. ClickFlyCommand invokes OnClick directly. These checks bypass the displayed ActionBarSlot, its actual icon, hover, mark and pointer lifecycle. The pilot assertion reads PilotLastCheck and checks for a substring, without observing a fresh drawn roll.",
      "basis": {
        "consequence": "The checks can pass with an invisible or unusable button, a missing tooltip or mark, broken held-press protection, or a roll that never reaches the player.",
        "evidence": "FlightApi.cs:290-305, FlyPlayScenario.cs:59-89 and FlyBudgetScenario.cs:178-186. FlightPilot.cs:316-325 assigns LastCheck before displaying it. ToolbarScenario.cs:530-629 already demonstrates native slot and pointer observations. ProductAccess.cs:311,504 exposes drawn readout lines and frame.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The reported visible UI claims were compared with the actual observation points in the harness.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "B5 requires the command shown on the recipient and a visible forced roll on both stacks. Stage B also explicitly requires verification of a held action. Direct mechanic calls do not establish those observations.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The gated native evidence observes the rendered recipient command and visible pilot result, and exercises held actions through the real UI event path. Injected input is acceptable when identified.",
      "id": "R1-F10",
      "location": {
        "file": "tools/RuntimeHarness/FlyPlayScenario.cs",
        "line": 59
      },
      "priority": "P1",
      "requested_correction": "Observe the active UI slot bound to the recipient, its icon, hover text, mark and actual injected press/release behavior. Cover selection, effect and displayed-order changes during a hold, drag refusal and unrelated bindings. Record a fresh drawn pilot roll with the expected actor, die, modifier, DC and outcome. Include affected Wings toolbar regressions.",
      "requested_evidence": "Provide gated observations on both stacks showing the command appearing, operating, lighting and disappearing correctly, stale holds producing no action, unrelated shortcuts remaining usable, and the CL 5 forced +8 roll in a newly rendered readout. Physical input is not required.",
      "title": "The reported visible command and roll were checked only through internal state",
      "trigger": "The virtual mechanic slot exists but its bar fails to refresh or display it, or the pilot records a check whose message is not rendered."
    },
    {
      "acceptance_ids": [
        "B3",
        "B5"
      ],
      "actual": "The spell budget cases exercise straight 3 m climb orders and a 10 m level order from a seeded three-second budget. They do not measure travel through the full normal move or exercise Stop and a priced corner on the new spell profile. The cited corner and settlement regressions exercise Wings.",
      "basis": {
        "consequence": "The evidence leaves the spell's full movement boundary, partial-order settlement and bend accounting unqualified. A defect at the end of the budget or on a stopped or turning spell order could pass the presented cells.",
        "evidence": "FlyBudgetScenario.cs:195-228,299-325. STAGE-B.json:238-258 records 10 m traveled at each speed with 8.314089 m and 2.17011952 m left in one run. These are useful partial-move observations. The 18.288 m and 12.192 m figures are initial budget conversions. The owner's sections 2 and 3 require measured travel, movement left, Stop and a corner.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "Found when mapping the exact recorded movement cells to the owner's Stage B verification instructions.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "These are current movement acceptance obligations. Spell loss during paid travel and the final combined qualification remain outside this draft.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Measure the full three-second flight range and remaining time at both speeds, and verify ordinary Stop and a priced bend with spell rates and the pilot's existing accounting.",
      "id": "R1-F11",
      "location": {
        "file": "tools/RuntimeHarness/FlyBudgetScenario.cs",
        "line": 299
      },
      "priority": "P2",
      "requested_correction": "Retain the partial-move checks and add controlled full-budget travel observations with start and end movement time and measured displacement. Exercise an ordinary stopped spell order and a spell route with a priced bend, including earned costs and absence of duplicate charges.",
      "requested_evidence": "Supply gated measurements on both stacks for the 18.288 m and 12.192 m normal moves with stated engine tolerances and remaining seconds. Show Stop settling earned movement once and a corner preserving the expected route, bend fee and pilot outcome. Spell expiry or dispel during travel is reserved for Stage C.",
      "title": "Spell movement qualification omits the full range, Stop and a priced corner",
      "trigger": "A spell flyer spends its full normal move, stops partway through an order, or completes a route with a chargeable bend."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r01-4b3577",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds exact-instance spell sources, a transient recipient command, airborne speed selection, spell-specific ascent and descent formulas and the caster-level Fly modifier. Recorded native measurements support the tested 60/40 ft speeds, straight-order prices, half-price landing, independent flyers and airborne casting. The offline gate passed. The remaining defects and evidence gaps prevent Stage B readiness.",
    "pending_later_phase_work": [
      "Stage C covers expiration, dispel, recasts, overlapping casters and interruption on loss of magic.",
      "Stage D covers complete airborne spell persistence, mixed-party saves, combined qualification and the final candidate handoff. Experimental Fly destination and gamepad qualification remains deferred or explicitly unobserved under the enrollment."
    ],
    "remaining_owner_review": [
      "Assess the provisional movement and maneuverability adaptations after engineering qualification.",
      "Evaluate physical mouse, keyboard and controller delivery, first-frame presentation and the previously reported flashing behavior in guarded playtesting.",
      "Make the final candidate and release decision after the dependent stages are complete."
    ],
    "scope_reviewed": "Reviewed the complete Stage B feature diff against B1\u2013B6 and the owner's governing mission. Checked for misleading passes from ground-speed conversion, internal UI state and check-prefix verdicts, and for unwarranted failures from the documentation-only head delta or Call of the Wild's own ground-speed change. Adjacent paths inspected include Wings activation and gesture handling, FlightPlan and FlightPanel, Ctrl aiming and destination sessions, pilot confirmation and sustain, TurnTravel, TurnBudget, movement settlement, ordinary spell resolution, save projection, resume and unload. Reviewed the gate receipt, both-stack evidence, retained failures, runtime verdicts and fixtures.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
