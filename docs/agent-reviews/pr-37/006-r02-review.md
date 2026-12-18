<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r02-review part=1/1 sha256=add32c003c21db51efdc89b4441f3d964403739af7c7eecc962a2b11f2d7f697 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `9fc105b454`

**Decision:** `changes_required` — The repair resolves eight prior findings. Stale confirmations, incomplete native verdicts and full-range qualification remain open. The repair also introduces movement and Wings regressions, and the higher takeoff path bypasses a required pilot check.

Continuation for Claude
Complete the confirmation guards across panel redraws and height-key confirmations. Preserve effective movement restrictions when pricing spell flight, retain the original Wings turn threshold, and apply the pilot's steep-climb rules to the climb above minimum takeoff height. Strengthen the native verdicts with fresh caster and effect observations, actor checks and numerical preconditions. Measure the full three-second moves on both stacks and correct the distinctions between rendered UI, internal readings and direct mechanic calls in the evidence. Requalify affected Stage B cells through the existing isolated gates. Keep incomplete spell exposure lab-only. Expiry, dispel handling, spell-flight persistence and physical input qualification remain outside this correction.

#### Findings

**R1-F3** · P1 · defect · blocks readiness — Panel redraws and climb-key confirmations can still accept stale terms
- Location: `src/KingmakerFlight/Native/FlightPanel.cs:469`; acceptance: B1, B2, B3
- Basis: `requirement` — mission,exit:1,evidence:source:src/KingmakerFlight/Native/FlightApi.cs:1305-1320; origin: new_evidence (The new OrderTerms implementation and panel repair resolve part of R1-F3 but expose the remaining difference between the latest redraw and the terms originally pressed.)
- Consequence: A held confirmation can take off on a replacement effect, or a second height-key press can execute at a different movement-time price without fresh approval.
- Evidence: FlightPanel.cs:73-87,267-288,318-328,413-432,469-499 and Core/FlightPlan.cs:105-135 show the redraw and held-view paths. FlightPilot.cs:224-248 compares flight, turn, rise and worsening risk without speed. FlightApi.cs:1305-1320 provides terms but these paths do not retain them from the initiating action.
- Trigger: Hold the panel's Confirm button while the recipient's Fly effect is replaced, or preview a pilot climb at 40 ft and return to 60 ft before the second key press.
- Expected: Retain the initiating approval's identities and effective price across redraws and recheck them before any dispatch, roll or charge. Changed terms require a fresh confirmation.
- Actual: The aimed-order and toolbar repairs capture terms, but FlightPanel.NoteShownPlan replaces shownPlanTerms on each redraw. The held PanelView retains only the character, heights and displayed text. A replacement effect with identical displayed terms can therefore pass ChangedSincePress, and Confirm compares the replacement's newly drawn terms with that same replacement. The two-press climb confirmation in FlightPilot also omits speed and accepts a changed speed when the risk has not worsened.
- Why it blocks / does not: The owner expressly requires confirmations to remain bound to recipient, source, speed, risk and turn, including replacement-source protection.
- Requested correction: Bind panel pointer-down snapshots and pending climb-key confirmations to the relevant source, flight, speed and turn. Use the bound source while airborne and the prospective source on the ground. Preserve the original snapshot until the gesture ends.
- Requested evidence: Hold Confirm on a grounded plan across a same-price effect replacement and allow the panel to redraw before release. Change speed between pilot climb presses without worsening risk. Show zero movement, spend and rolls on stale confirmations, followed by success on freshly approved terms. Keep the changed speed in force for the fresh aimed-order test.

**R1-F9** · P1 · evidence_gap · blocks readiness — Stage B verdicts still permit stale and contradictory qualification evidence
- Location: `scripts/runtime/FlightLab.Common.ps1:1829`; acceptance: B5, B6
- Basis: `required_evidence` — mission,exit:2,evidence:source:scripts/runtime/FlightLab.Common.ps1:1760-1815; origin: new_evidence (The newly supplied scenario validators and fixtures allow a direct assessment of which observations the repaired verdict actually requires. Several obligations identified in R1-F9 remain unenforced.)
- Consequence: A run can qualify the wrong character, a load-speed mismatch, an incorrectly funded order, a missing visible roll or stale post-cycle state while all named checks pass.
- Evidence: FlightLab.Common.ps1:1760-1812,1819-1848,1868-1873. FlyBudgetScenario.cs:84-85,197-198,255-295,365-370 records the native load speed but tests the helper and copies the prior caster count. Test-RuntimeLab.ps1:2176-2195 changes effect tokens and stored constants without testing a mismatched UI actor or stale copied readings.
- Trigger: Keep the named checks passing while changing ui.slot.unit, setting load.speedLoaded to 6.096 under medium load, removing the sustain readout, or changing the second takeoff's actual effect or expenditure.
- Expected: The harness obtains fresh observations at each claimed transition and the full verdict verifies their actor, effect, timing, movement and rendered-result relationships.
- Actual: The new validators inspect many useful fields but still accept material omissions and contradictions. Get-FlyPlayProblems does not check the UI slot's actor or the displayed active mark. Get-FlyBudgetProblems ignores load.speedLoaded, the exact and 10 cm-short budget preconditions, arrival fields and the drawn sustain result. The repeat-takeoff record copies the caster's slot count from immediately after the original cast. Its effect comparison ends immediately after landing, before the second takeoff.
- Why it blocks / does not: The mission requires rejection of missing, stale, empty, wrong-character and wrong-stack evidence. The second takeoff's unchanged spell and expenditure are required Stage B observations.
- Requested correction: Read the caster's available slots and the recipient's effect instance and remaining time again after the second takeoff. Validate those readings against the original cast and landing. Require consistent actor identities, native load speed, exact and short budgets, arrival or refusal outcomes, and fresh rendered pilot evidence. Extend the negative tests while keeping all check labels passing.
- Requested evidence: Demonstrate full-verdict rejection when changing only the UI actor, removing or contradicting speedLoaded, changing the available exact or short budget, falsifying arrival, removing the rendered roll, or replacing the post-repeat effect or caster reading. Supply successful fresh fixtures on both stacks.

**R1-F11** · P2 · evidence_gap · blocks readiness — The new full-move cases stop 0.4 m short of the required range
- Location: `tools/RuntimeHarness/FlyBudgetRound2.cs:119`; acceptance: B3, B5
- Basis: `required_evidence` — mission,exit:2; origin: earlier_omission (This is the full-range observation originally missing in R1-F11. The owner specifies the expected distances for a controlled three-second move, and the repair still deliberately avoids that boundary.)
- Consequence: The qualification never reaches the normal-move boundary where final movement, exhaustion and settlement can differ from a shorter order.
- Evidence: FlyBudgetRound2.cs:115-136 subtracts 0.4 m before dispatch. FlyBudgetScenario.cs:223-229 and FlightLab.Common.ps1:1853-1856 require the positive remainder. All four budget fixtures contain the shortened distances.
- Trigger: Run either budget scenario's full60 or full40 case from its seeded three-second budget.
- Expected: Exercise a controlled three-second move through the 18.288 m and 12.192 m boundaries and report measured displacement, elapsed movement and remaining movement with justified engine tolerances.
- Actual: FullMove deliberately orders budget minus 0.4 m. The recorded distances are 17.888 m and 11.792 m, with approximately 0.221–0.447 m remaining and 2.898–2.964 seconds of measured movement. The harness and verdict require a positive remainder near 0.4 m. The Stop and priced-corner observations are now present.
- Why it blocks / does not: The required full-distance observation cannot be inferred from a shorter order and its unused budget. The explicit 0.4 m subtraction is a different test condition from measurement tolerance.
- Requested correction: Keep the partial-move, Stop and corner cases. Add a full-budget case at each speed that reaches the requested boundary and captures the acting turn's final movement readings even if the turn completes.
- Requested evidence: Provide gated readings on both stacks and both pilot settings for full requested distance, measured travel, movement time or cooldown before and after, and remainder. Make the verdict reject a deliberately shortened order presented as full range.

**R2-F1** · P1 · defect · blocks readiness — Spell budgets now ignore effective movement restrictions
- Location: `src/KingmakerFlight/Native/FlightApi.cs:1294`; acceptance: B3, B4, B5
- Basis: `regression` — file:src/KingmakerFlight/Native/TurnBudget.cs; origin: repair_regression (The first-round budget read the engine's effective airborne speed. The grounded takeoff repair replaced that reading for all spell movement, introducing this mismatch.)
- Consequence: A restricted flyer can receive an unaffordable quote, pay too little for height or get excessive walk credit. The approval speed and pilot threshold can also disagree with the engine's movement.
- Evidence: The repair changes TurnBudget.cs:23 and FlyReadings.cs:143-148. FlightApi.cs:1276-1297 bypasses CurrentSpeedMps for Fly. FlyActionBar.cs:126,293-299 patches BaseSpeedMps. FlightAim.cs:1441-1442,2394-2403,2602 and FlightTravel.cs:158 use the two different readings. MANEUVERABILITY.md:61-65 identifies entanglement as an effective-speed modifier.
- Trigger: An airborne spell recipient becomes entangled or otherwise has an effective speed below the spell's base rate and requests a height change or paid flight order.
- Expected: Use the effective restricted spell speed for movement and approval accounting while retaining the prospective spell rate for grounded takeoff and applying armor or load reduction once.
- Actual: The repair replaces TurnBudget's CurrentSpeedMps reading with FlightSpeedMps. For spell flight that helper returns the raw 60/40 ft rate, which is also the value installed by the BaseSpeedMps postfix. It bypasses effective movement restrictions applied after base speed. FlightTravel and parts of FlightAim still use CurrentSpeedMps for actual travel.
- Why it blocks / does not: The owner requires respecting movement restrictions and using actual flight speed consistently for travel, quotes, budgets and checks.
- Requested correction: Separate the spell's base speed from effective movement speed. Preserve the engine's applicable restrictions in airborne pricing and the corresponding prospective takeoff calculation. Keep the ground-speed and ordinary Wings paths intact.
- Requested evidence: On a spell flyer with a movement-speed restriction, compare engine speed, quote, charged seconds, actual travel and pilot threshold. Verify a speed change invalidates approval and retain the unrestricted 60/40 ft and grounded takeoff cases on both stacks.

**R2-F2** · P2 · defect · blocks readiness — The spell threshold repair changes Wings-only sustain rules
- Location: `src/KingmakerFlight/Native/FlightTravel.cs:177`; acceptance: B6
- Basis: `regression` — file:src/KingmakerFlight/Native/FlightTravel.cs; origin: repair_regression (The spell ground-start correction added an unconditional resample to a shared Wings path. This changes behavior even in ordinary Wings-only sessions.)
- Consequence: A Wings-only flyer can gain or lose a turn-end sustain check after a mid-turn speed change. For example, a change from 30 to 20 ft before takeoff changes the half-move threshold from 4.572 m to 3.048 m, making 4 m routine instead of slow flight.
- Evidence: The repair adds FlightTravel.cs:177 and TurnTravel.cs:98-101 without a source condition. FlightTravel.cs:81-104 samples the original turn threshold. MANEUVERABILITY.md:61-65 and PilotRulesTests.cs:164-175 establish the previous once-per-turn behavior. That test exercises TravelBook.For without the new Advance callback.
- Trigger: A Wings flyer starts its turn, changes effective movement speed, then takes off or lands and takes off again within that turn.
- Expected: Apply the spell-specific threshold when appropriate while retaining the established Wings-only turn sample and the existing distance, failure and bend history.
- Actual: FlightTravel.Advance calls FlightBegan on every transition into flight, including Wings-only takeoffs. FlightBegan overwrites the turn's normal-move threshold with the speed at that takeoff. Previously Wings sampled the threshold once when the turn was first seen.
- Why it blocks / does not: Stage B explicitly preserves prior Wings-only behavior. The altered threshold affects actual checks and potential forced landings.
- Requested correction: Make the threshold update source-aware and retain the Wings turn baseline when handling takeoffs and source changes.
- Requested evidence: Exercise a Wings-only turn whose effective speed changes before takeoff or retakeoff. Verify the original threshold, forecast and turn-end result survive. Retain spell ground-start coverage at both speeds and verify distance and failed-maneuver history remain intact.

**R2-F3** · P1 · defect · blocks readiness — Higher spell takeoffs bypass the pilot's steep-climb check
- Location: `src/KingmakerFlight/Core/FlightControls.cs:362`; acceptance: B3, B4
- Basis: `requirement` — mission,exit:1; origin: earlier_omission (Round 1 identified the high takeoff's price and admission defects but missed the independent pilot check. The repaired and explicitly qualified high-takeoff path makes the bypass material to the current draft's required climb behavior.)
- Consequence: The direct API permits a pilot-enabled flyer to perform an otherwise checkable vertical climb without risk, including after a failed steep climb followed by landing.
- Evidence: FlightApi.cs:710-714,1149-1164 routes the spell API through ExecuteTo and supplies the climb gate. FlightControls.cs:358-365 returns before lines 371-385 invoke that gate. FlyBudgetRound2.cs:307-318 qualifies a 1.5 m takeoff using price and altitude alone. MANEUVERABILITY.md:181-184,260 distinguishes the minimum takeoff from a vertical climb and prohibits repeating a failed maneuver.
- Trigger: Call TryTakeOff for a grounded spell recipient at 1.5 m or higher during its own pilot-enabled turn.
- Expected: Only the minimum takeoff is exempt. Further vertical ascent under the pilot must use the appropriate check and failed-maneuver guard, with consistent quoted and charged movement.
- Actual: A spell takeoff above 0.5 m now pays the additional climb price, but the grounded ChangeTo branch calls Controller.TryTakeOff and returns before the PilotClimbGate path. Under the pilot, the extra vertical climb therefore receives no steep-ascent check and bypasses the same-turn failed-climb restriction.
- Why it blocks / does not: The mission separates minimum takeoff from further climb and requires a steep-ascent check for a vertical pilot climb. This is an executable bypass of that rule.
- Requested correction: Apply the existing pilot admission and climb rules to the portion above minimum takeoff height, or require the additional climb through the checked airborne path. Preserve the minimum takeoff and Wings behavior.
- Requested evidence: Show a 0.5 m takeoff without a roll, a higher spell takeoff with the expected forced DC 20 check and charge, and a forced failure followed by a refused same-turn retry. Verify pilot-off pricing remains unchanged.

**R2-F4** · P2 · defect · blocks readiness — Round-2 evidence overstates rendered UI and changed-speed observations
- Location: `docs/evidence/s13/STAGE-B.md:50`; acceptance: B2, B3, B4, B5
- Basis: `regression` — file:docs/evidence/s13/STAGE-B.md; origin: repair_regression (These specific overstatements concern newly introduced round-2 qualification cells and claims. The ordinary UI interaction and rendered sustain roll requested in R1-F10 are independently verified.); continues R1-F10
- Consequence: The public qualification record overstates which UI and changed-speed behaviors were observed and obscures a real stack-specific baseline difference.
- Evidence: STAGE-B.md:17,50-55 and FLY-SPELL.md:159. FlyBudgetRound2.cs:66-83,201-209,345-350 distinguishes the restored-speed click, internal corner result and rendered sustain readout. FlyUiScenario.cs:213-234 and FlightApi.cs:290-305 use direct mechanic access for the full bar. STAGE-B.json records groundSpeed 4.064 in both Call of the Wild ground-start cells.
- Trigger: Use the published coverage tables to determine whether the full-bar command, corner roll and fresh changed-speed approval were observed through their claimed paths.
- Expected: Each published claim identifies the observation actually made, with correct per-stack baselines. Unmeasured presentation or interaction is explicitly marked unobserved.
- Actual: The updated evidence describes the DC 15 corner roll as drawn and the full-bar command as drawn and operated at slot 139. The corner records PilotLastCheck and a counter. The only fresh rendered roll in the fixtures is the DC 10 sustain check. FullBar queries the mechanic slot and invokes ClickFlyCommand directly. The report also describes a fresh click on changed terms although the harness restores the original load first, and gives 3.048 m/s for both ground-start stacks where the Call of the Wild fixtures record 4.064 m/s.
- Why it blocks / does not: The owner requires exact cell coverage and honest separation of injected UI, internal observations and missing measurements. The new evidence attributes observations to paths the harness did not exercise.
- Requested correction: Correct the results, validation description and rules documentation to distinguish direct mechanic calls and internal check results from drawn UI. Report the stack-specific ground speeds and the actual fresh-click conditions. Where retaining a stronger claim, capture the corresponding rendered slot, pointer events or fresh readout.
- Requested evidence: Reconcile the public tables with the persisted records. A claim of a drawn corner requires a fresh matching readout, and a claim of full-bar UI operation requires observation of the displayed slot and UI event path. Otherwise label those details unobserved and retain the supported logical results.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — Grounded spell takeoffs now use the prospective spell rate, including the direct API's admission and separate climb price. The fixtures show approximately 0.08202 s at 60 ft, 0.12303 s at 40 ft and 0.4101 s to 1.5 m, with short and overloaded refusals. Effective movement restrictions and the high-climb pilot check are separate findings.
- **R1-F2** — `fix_verified` — Spell takeoff now establishes the flight threshold while retaining travel and failures. Both pilot fixtures show an 18.288 m normal move and a 6 m slow-flight forecast and check. Offline tests cover the half-move boundary. The unintended Wings resampling is reported separately.
- **R1-F3** — `fix_rejected` — AimApproval and toolbar snapshots now compare terms, and the recorded slower-speed stale aim is refused. The held panel view still loses the initiating source across redraws, and the height-key confirmation omits speed. The fresh aim test also restores the original load before confirming.
- **R1-F4** — `fix_verified` — WithWingsOnly covers Wings state, hints, snapshots, activation and delayed handling. The command refuses a spell-owned flight, the action lights distinguish the sources and the panel names the bound source. Both play fixtures exercise the Wings toolbar beside Fly.
- **R1-F5** — `fix_verified` — IndexFor now supplies a last-slot overlay when full, Tick tracks placement changes, and the stored bindings survive the one-free and full-bar mechanic exercises. The evidence's stronger assertion about rendered full-bar operation is addressed separately.
- **R1-F6** — `fix_verified` — FlightAdmitted gates source enumeration, command creation and active-token eligibility. The no-request Call of the Wild fixture records recognition of the cast with no Flight command or source, refused takeoffs and working Wings. Resume eligibility was checked in source.
- **R1-F7** — `fix_verified` — Landing affordability now receives the actual drop separately from the discounted movement amount. The passing regression checks a 3 m drop with a 1.5 m price and consistent refusal.
- **R1-F8** — `fix_verified` — TrySetAltitude uses the null-safe owned-altitude lookup and checks availability and unit validity before dereferencing the controller or resolving rates. The disabled path is supported by source inspection.
- **R1-F9** — `fix_rejected` — The new scenario validators and negative fixtures improve coverage substantially. They still omit critical actor, speed, budget and rendered-result checks. The caster expenditure is copied from the cast and the effect comparison precedes the second takeoff.
- **R1-F10** — `fix_verified` — The ordinary recipient command is now observed through an active ActionBarSlot with a matching sprite, drawn hover, changing displayed mark and injected UGUI events. Holds, drag and Wings interactions are exercised. Both pilot fixtures contain a rendered CL 5 forced +8 DC 10 sustain result. New claims concerning the full bar and DC 15 corner exceed those observations and are reported separately.
- **R1-F11** — `fix_rejected` — The new Stop cases show approximately 5.96–6.17 m of travel charged once with no remaining leg, and the pilot corner records a 4.524 m quote and one check. The full-range requirement remains open because every long order subtracts 0.4 m before dispatch.

#### Evidence assessment

- **Inspected:** Mission, prior findings ledger, developer report, foreground transcript guide, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.; Repair and relevant feature changes in flight source selection, action bars, approval and confirmation paths, movement pricing, pilot accounting, isolation and shutdown handling.; Native scenario implementations, product accessors, PowerShell verdicts, adversarial fixture tests, STAGE-B.md, STAGE-B.json and FLY-SPELL.md.; Existing movement and Wings contracts in docs/MANEUVERABILITY.md and docs/NATIVE-CONTRACT.md.
- **Executed verification:** Confirmed the candidate HEAD, inspected the 39-file repair diff from a1f73b788525a7599866a8bf00ca173372bf085e and checked the diff for whitespace errors.; Verified the controller's candidate-bound Test.ps1 receipt and log. The gate exited successfully with 644 behavior tests, 7 build-input checks and 88 runtime-lab checks.; Confirmed that the product, harness and launcher sources are unchanged between the recorded native build e1cc1f59b9db78a1bb65427ec1eb251fe26a3925 and the candidate.; Parsed all seven Stage B fixtures and both updated cast fixtures. Their product hashes match STAGE-B.json, their recorded checks pass and their teardown records report grounded units.; Compared the recorded movement, takeoff, Stop, corner, UI and pilot readings across Flight alone and Call of the Wild.
- **Source inspection only:** The remaining panel and key confirmation failures, restricted-speed pricing regression, Wings threshold regression and high-takeoff pilot bypass were established by tracing source paths.; The disabled TrySetAltitude refusal and no-request spell resume exclusion were verified by source inspection.; The additional verdict weaknesses were established by tracing the fields consumed by Get-RunVerdict and its scenario-specific validators. I did not execute mutated fixtures.
- **Required gaps:** Full-budget 18.288 m and 12.192 m travel with measured elapsed movement and remainder on both stacks.; Fresh post-repeat-takeoff effect, clock and caster expenditure readings, with verdicts that reject missing, mismatched and contradictory observations.; Accurate reporting of the observation method for each claimed native UI and pilot result.
- **Limitations:** The review was read-only. I did not build, launch the game, run the native gates or execute additional adversarial fixtures.; The foreground transcript withholds the complete developer session. Native results and restoration are assessed from sanitized artifacts, not independently observed game processes or private launcher records.; The retained s03-source-play climb failure is reported as reproduced on Stage A. I did not count that attempt as a successful regression run.; Physical mouse and controller delivery, first-frame appearance and gameplay feel remain unobserved. Experimental Fly destination and gamepad qualification are explicitly outside this draft's required native cells.

#### Summary

- **Delivered behavior:** The candidate implements lab-gated spell flight, a transient recipient command, explicit and generic source selection, source-specific height pricing, pilot modifiers, mixed Wings controls and expanded native observations. Eight prior fixes are verified. Three prior obligations and four additional material findings prevent readiness.
- **Scope reviewed:** Final Stage B correction review covering all 11 pending findings. Inspected adjacent source admission and resume guards, pending Wings activation, panel and keyboard confirmations, aimed-order dispatch and settlement, engine speed hooks, turn-end sustain accounting, full-bar placement, drag and storage, landing, shutdown, scenario measurements and full-verdict validation. Stage C termination and Stage D persistence and combined qualification are outside this draft.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Physical keyboard, mouse and controller delivery, first-frame presentation and the existing flashing report.; Gameplay feel and acceptance of the provisional movement prices and maneuverability choices.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a28891-dbf0-7912-94d7-3cffeaa7cfd3`, duration 625.0s, response sha256 `ce5ac3795905f90e7a386366eb609282fdc6073181ca19a0fa4fce706e6261e6`, request `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r02-218b73`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "9fc105b4546ffc69ddd46bdfc886c4e286439486",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The repair resolves eight prior findings. Stale confirmations, incomplete native verdicts and full-range qualification remain open. The repair also introduces movement and Wings regressions, and the higher takeoff path bypasses a required pilot check.\n\nContinuation for Claude\nComplete the confirmation guards across panel redraws and height-key confirmations. Preserve effective movement restrictions when pricing spell flight, retain the original Wings turn threshold, and apply the pilot's steep-climb rules to the climb above minimum takeoff height. Strengthen the native verdicts with fresh caster and effect observations, actor checks and numerical preconditions. Measure the full three-second moves on both stacks and correct the distinctions between rendered UI, internal readings and direct mechanic calls in the evidence. Requalify affected Stage B cells through the existing isolated gates. Keep incomplete spell exposure lab-only. Expiry, dispel handling, spell-flight persistence and physical input qualification remain outside this correction.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the candidate HEAD, inspected the 39-file repair diff from a1f73b788525a7599866a8bf00ca173372bf085e and checked the diff for whitespace errors.",
      "Verified the controller's candidate-bound Test.ps1 receipt and log. The gate exited successfully with 644 behavior tests, 7 build-input checks and 88 runtime-lab checks.",
      "Confirmed that the product, harness and launcher sources are unchanged between the recorded native build e1cc1f59b9db78a1bb65427ec1eb251fe26a3925 and the candidate.",
      "Parsed all seven Stage B fixtures and both updated cast fixtures. Their product hashes match STAGE-B.json, their recorded checks pass and their teardown records report grounded units.",
      "Compared the recorded movement, takeoff, Stop, corner, UI and pilot readings across Flight alone and Call of the Wild."
    ],
    "inspected": [
      "Mission, prior findings ledger, developer report, foreground transcript guide, AGENTS.md, CLAUDE.md and docs/VALIDATION.md.",
      "Repair and relevant feature changes in flight source selection, action bars, approval and confirmation paths, movement pricing, pilot accounting, isolation and shutdown handling.",
      "Native scenario implementations, product accessors, PowerShell verdicts, adversarial fixture tests, STAGE-B.md, STAGE-B.json and FLY-SPELL.md.",
      "Existing movement and Wings contracts in docs/MANEUVERABILITY.md and docs/NATIVE-CONTRACT.md."
    ],
    "limitations": [
      "The review was read-only. I did not build, launch the game, run the native gates or execute additional adversarial fixtures.",
      "The foreground transcript withholds the complete developer session. Native results and restoration are assessed from sanitized artifacts, not independently observed game processes or private launcher records.",
      "The retained s03-source-play climb failure is reported as reproduced on Stage A. I did not count that attempt as a successful regression run.",
      "Physical mouse and controller delivery, first-frame appearance and gameplay feel remain unobserved. Experimental Fly destination and gamepad qualification are explicitly outside this draft's required native cells."
    ],
    "required_gaps": [
      "Full-budget 18.288 m and 12.192 m travel with measured elapsed movement and remainder on both stacks.",
      "Fresh post-repeat-takeoff effect, clock and caster expenditure readings, with verdicts that reject missing, mismatched and contradictory observations.",
      "Accurate reporting of the observation method for each claimed native UI and pilot result."
    ],
    "source_inspection_only": [
      "The remaining panel and key confirmation failures, restricted-speed pricing regression, Wings threshold regression and high-takeoff pilot bypass were established by tracing source paths.",
      "The disabled TrySetAltitude refusal and no-request spell resume exclusion were verified by source inspection.",
      "The additional verdict weaknesses were established by tracing the fields consumed by Get-RunVerdict and its scenario-specific validators. I did not execute mutated fixtures."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B1",
        "B2",
        "B3"
      ],
      "actual": "The aimed-order and toolbar repairs capture terms, but FlightPanel.NoteShownPlan replaces shownPlanTerms on each redraw. The held PanelView retains only the character, heights and displayed text. A replacement effect with identical displayed terms can therefore pass ChangedSincePress, and Confirm compares the replacement's newly drawn terms with that same replacement. The two-press climb confirmation in FlightPilot also omits speed and accepts a changed speed when the risk has not worsened.",
      "basis": {
        "consequence": "A held confirmation can take off on a replacement effect, or a second height-key press can execute at a different movement-time price without fresh approval.",
        "evidence": "FlightPanel.cs:73-87,267-288,318-328,413-432,469-499 and Core/FlightPlan.cs:105-135 show the redraw and held-view paths. FlightPilot.cs:224-248 compares flight, turn, rise and worsening risk without speed. FlightApi.cs:1305-1320 provides terms but these paths do not retain them from the initiating action.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new OrderTerms implementation and panel repair resolve part of R1-F3 but expose the remaining difference between the latest redraw and the terms originally pressed.",
        "reference": "mission,exit:1,evidence:source:src/KingmakerFlight/Native/FlightApi.cs:1305-1320",
        "related_to": []
      },
      "blocking_rationale": "The owner expressly requires confirmations to remain bound to recipient, source, speed, risk and turn, including replacement-source protection.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Retain the initiating approval's identities and effective price across redraws and recheck them before any dispatch, roll or charge. Changed terms require a fresh confirmation.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightPanel.cs",
        "line": 469
      },
      "priority": "P1",
      "requested_correction": "Bind panel pointer-down snapshots and pending climb-key confirmations to the relevant source, flight, speed and turn. Use the bound source while airborne and the prospective source on the ground. Preserve the original snapshot until the gesture ends.",
      "requested_evidence": "Hold Confirm on a grounded plan across a same-price effect replacement and allow the panel to redraw before release. Change speed between pilot climb presses without worsening risk. Show zero movement, spend and rolls on stale confirmations, followed by success on freshly approved terms. Keep the changed speed in force for the fresh aimed-order test.",
      "title": "Panel redraws and climb-key confirmations can still accept stale terms",
      "trigger": "Hold the panel's Confirm button while the recipient's Fly effect is replaced, or preview a pilot climb at 40 ft and return to 60 ft before the second key press."
    },
    {
      "acceptance_ids": [
        "B5",
        "B6"
      ],
      "actual": "The new validators inspect many useful fields but still accept material omissions and contradictions. Get-FlyPlayProblems does not check the UI slot's actor or the displayed active mark. Get-FlyBudgetProblems ignores load.speedLoaded, the exact and 10 cm-short budget preconditions, arrival fields and the drawn sustain result. The repeat-takeoff record copies the caster's slot count from immediately after the original cast. Its effect comparison ends immediately after landing, before the second takeoff.",
      "basis": {
        "consequence": "A run can qualify the wrong character, a load-speed mismatch, an incorrectly funded order, a missing visible roll or stale post-cycle state while all named checks pass.",
        "evidence": "FlightLab.Common.ps1:1760-1812,1819-1848,1868-1873. FlyBudgetScenario.cs:84-85,197-198,255-295,365-370 records the native load speed but tests the helper and copies the prior caster count. Test-RuntimeLab.ps1:2176-2195 changes effect tokens and stored constants without testing a mismatched UI actor or stale copied readings.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The newly supplied scenario validators and fixtures allow a direct assessment of which observations the repaired verdict actually requires. Several obligations identified in R1-F9 remain unenforced.",
        "reference": "mission,exit:2,evidence:source:scripts/runtime/FlightLab.Common.ps1:1760-1815",
        "related_to": []
      },
      "blocking_rationale": "The mission requires rejection of missing, stale, empty, wrong-character and wrong-stack evidence. The second takeoff's unchanged spell and expenditure are required Stage B observations.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The harness obtains fresh observations at each claimed transition and the full verdict verifies their actor, effect, timing, movement and rendered-result relationships.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 1829
      },
      "priority": "P1",
      "requested_correction": "Read the caster's available slots and the recipient's effect instance and remaining time again after the second takeoff. Validate those readings against the original cast and landing. Require consistent actor identities, native load speed, exact and short budgets, arrival or refusal outcomes, and fresh rendered pilot evidence. Extend the negative tests while keeping all check labels passing.",
      "requested_evidence": "Demonstrate full-verdict rejection when changing only the UI actor, removing or contradicting speedLoaded, changing the available exact or short budget, falsifying arrival, removing the rendered roll, or replacing the post-repeat effect or caster reading. Supply successful fresh fixtures on both stacks.",
      "title": "Stage B verdicts still permit stale and contradictory qualification evidence",
      "trigger": "Keep the named checks passing while changing ui.slot.unit, setting load.speedLoaded to 6.096 under medium load, removing the sustain readout, or changing the second takeoff's actual effect or expenditure."
    },
    {
      "acceptance_ids": [
        "B3",
        "B5"
      ],
      "actual": "FullMove deliberately orders budget minus 0.4 m. The recorded distances are 17.888 m and 11.792 m, with approximately 0.221\u20130.447 m remaining and 2.898\u20132.964 seconds of measured movement. The harness and verdict require a positive remainder near 0.4 m. The Stop and priced-corner observations are now present.",
      "basis": {
        "consequence": "The qualification never reaches the normal-move boundary where final movement, exhaustion and settlement can differ from a shorter order.",
        "evidence": "FlyBudgetRound2.cs:115-136 subtracts 0.4 m before dispatch. FlyBudgetScenario.cs:223-229 and FlightLab.Common.ps1:1853-1856 require the positive remainder. All four budget fixtures contain the shortened distances.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This is the full-range observation originally missing in R1-F11. The owner specifies the expected distances for a controlled three-second move, and the repair still deliberately avoids that boundary.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The required full-distance observation cannot be inferred from a shorter order and its unused budget. The explicit 0.4 m subtraction is a different test condition from measurement tolerance.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Exercise a controlled three-second move through the 18.288 m and 12.192 m boundaries and report measured displacement, elapsed movement and remaining movement with justified engine tolerances.",
      "id": "R1-F11",
      "location": {
        "file": "tools/RuntimeHarness/FlyBudgetRound2.cs",
        "line": 119
      },
      "priority": "P2",
      "requested_correction": "Keep the partial-move, Stop and corner cases. Add a full-budget case at each speed that reaches the requested boundary and captures the acting turn's final movement readings even if the turn completes.",
      "requested_evidence": "Provide gated readings on both stacks and both pilot settings for full requested distance, measured travel, movement time or cooldown before and after, and remainder. Make the verdict reject a deliberately shortened order presented as full range.",
      "title": "The new full-move cases stop 0.4 m short of the required range",
      "trigger": "Run either budget scenario's full60 or full40 case from its seeded three-second budget."
    },
    {
      "acceptance_ids": [
        "B3",
        "B4",
        "B5"
      ],
      "actual": "The repair replaces TurnBudget's CurrentSpeedMps reading with FlightSpeedMps. For spell flight that helper returns the raw 60/40 ft rate, which is also the value installed by the BaseSpeedMps postfix. It bypasses effective movement restrictions applied after base speed. FlightTravel and parts of FlightAim still use CurrentSpeedMps for actual travel.",
      "basis": {
        "consequence": "A restricted flyer can receive an unaffordable quote, pay too little for height or get excessive walk credit. The approval speed and pilot threshold can also disagree with the engine's movement.",
        "evidence": "The repair changes TurnBudget.cs:23 and FlyReadings.cs:143-148. FlightApi.cs:1276-1297 bypasses CurrentSpeedMps for Fly. FlyActionBar.cs:126,293-299 patches BaseSpeedMps. FlightAim.cs:1441-1442,2394-2403,2602 and FlightTravel.cs:158 use the two different readings. MANEUVERABILITY.md:61-65 identifies entanglement as an effective-speed modifier.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The first-round budget read the engine's effective airborne speed. The grounded takeoff repair replaced that reading for all spell movement, introducing this mismatch.",
        "reference": "file:src/KingmakerFlight/Native/TurnBudget.cs",
        "related_to": []
      },
      "blocking_rationale": "The owner requires respecting movement restrictions and using actual flight speed consistently for travel, quotes, budgets and checks.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Use the effective restricted spell speed for movement and approval accounting while retaining the prospective spell rate for grounded takeoff and applying armor or load reduction once.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightApi.cs",
        "line": 1294
      },
      "priority": "P1",
      "requested_correction": "Separate the spell's base speed from effective movement speed. Preserve the engine's applicable restrictions in airborne pricing and the corresponding prospective takeoff calculation. Keep the ground-speed and ordinary Wings paths intact.",
      "requested_evidence": "On a spell flyer with a movement-speed restriction, compare engine speed, quote, charged seconds, actual travel and pilot threshold. Verify a speed change invalidates approval and retain the unrestricted 60/40 ft and grounded takeoff cases on both stacks.",
      "title": "Spell budgets now ignore effective movement restrictions",
      "trigger": "An airborne spell recipient becomes entangled or otherwise has an effective speed below the spell's base rate and requests a height change or paid flight order."
    },
    {
      "acceptance_ids": [
        "B6"
      ],
      "actual": "FlightTravel.Advance calls FlightBegan on every transition into flight, including Wings-only takeoffs. FlightBegan overwrites the turn's normal-move threshold with the speed at that takeoff. Previously Wings sampled the threshold once when the turn was first seen.",
      "basis": {
        "consequence": "A Wings-only flyer can gain or lose a turn-end sustain check after a mid-turn speed change. For example, a change from 30 to 20 ft before takeoff changes the half-move threshold from 4.572 m to 3.048 m, making 4 m routine instead of slow flight.",
        "evidence": "The repair adds FlightTravel.cs:177 and TurnTravel.cs:98-101 without a source condition. FlightTravel.cs:81-104 samples the original turn threshold. MANEUVERABILITY.md:61-65 and PilotRulesTests.cs:164-175 establish the previous once-per-turn behavior. That test exercises TravelBook.For without the new Advance callback.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The spell ground-start correction added an unconditional resample to a shared Wings path. This changes behavior even in ordinary Wings-only sessions.",
        "reference": "file:src/KingmakerFlight/Native/FlightTravel.cs",
        "related_to": []
      },
      "blocking_rationale": "Stage B explicitly preserves prior Wings-only behavior. The altered threshold affects actual checks and potential forced landings.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Apply the spell-specific threshold when appropriate while retaining the established Wings-only turn sample and the existing distance, failure and bend history.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerFlight/Native/FlightTravel.cs",
        "line": 177
      },
      "priority": "P2",
      "requested_correction": "Make the threshold update source-aware and retain the Wings turn baseline when handling takeoffs and source changes.",
      "requested_evidence": "Exercise a Wings-only turn whose effective speed changes before takeoff or retakeoff. Verify the original threshold, forecast and turn-end result survive. Retain spell ground-start coverage at both speeds and verify distance and failed-maneuver history remain intact.",
      "title": "The spell threshold repair changes Wings-only sustain rules",
      "trigger": "A Wings flyer starts its turn, changes effective movement speed, then takes off or lands and takes off again within that turn."
    },
    {
      "acceptance_ids": [
        "B3",
        "B4"
      ],
      "actual": "A spell takeoff above 0.5 m now pays the additional climb price, but the grounded ChangeTo branch calls Controller.TryTakeOff and returns before the PilotClimbGate path. Under the pilot, the extra vertical climb therefore receives no steep-ascent check and bypasses the same-turn failed-climb restriction.",
      "basis": {
        "consequence": "The direct API permits a pilot-enabled flyer to perform an otherwise checkable vertical climb without risk, including after a failed steep climb followed by landing.",
        "evidence": "FlightApi.cs:710-714,1149-1164 routes the spell API through ExecuteTo and supplies the climb gate. FlightControls.cs:358-365 returns before lines 371-385 invoke that gate. FlyBudgetRound2.cs:307-318 qualifies a 1.5 m takeoff using price and altitude alone. MANEUVERABILITY.md:181-184,260 distinguishes the minimum takeoff from a vertical climb and prohibits repeating a failed maneuver.",
        "kind": "requirement",
        "origin": "earlier_omission",
        "origin_rationale": "Round 1 identified the high takeoff's price and admission defects but missed the independent pilot check. The repaired and explicitly qualified high-takeoff path makes the bypass material to the current draft's required climb behavior.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission separates minimum takeoff from further climb and requires a steep-ascent check for a vertical pilot climb. This is an executable bypass of that rule.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only the minimum takeoff is exempt. Further vertical ascent under the pilot must use the appropriate check and failed-maneuver guard, with consistent quoted and charged movement.",
      "id": "R2-F3",
      "location": {
        "file": "src/KingmakerFlight/Core/FlightControls.cs",
        "line": 362
      },
      "priority": "P1",
      "requested_correction": "Apply the existing pilot admission and climb rules to the portion above minimum takeoff height, or require the additional climb through the checked airborne path. Preserve the minimum takeoff and Wings behavior.",
      "requested_evidence": "Show a 0.5 m takeoff without a roll, a higher spell takeoff with the expected forced DC 20 check and charge, and a forced failure followed by a refused same-turn retry. Verify pilot-off pricing remains unchanged.",
      "title": "Higher spell takeoffs bypass the pilot's steep-climb check",
      "trigger": "Call TryTakeOff for a grounded spell recipient at 1.5 m or higher during its own pilot-enabled turn."
    },
    {
      "acceptance_ids": [
        "B2",
        "B3",
        "B4",
        "B5"
      ],
      "actual": "The updated evidence describes the DC 15 corner roll as drawn and the full-bar command as drawn and operated at slot 139. The corner records PilotLastCheck and a counter. The only fresh rendered roll in the fixtures is the DC 10 sustain check. FullBar queries the mechanic slot and invokes ClickFlyCommand directly. The report also describes a fresh click on changed terms although the harness restores the original load first, and gives 3.048 m/s for both ground-start stacks where the Call of the Wild fixtures record 4.064 m/s.",
      "basis": {
        "consequence": "The public qualification record overstates which UI and changed-speed behaviors were observed and obscures a real stack-specific baseline difference.",
        "evidence": "STAGE-B.md:17,50-55 and FLY-SPELL.md:159. FlyBudgetRound2.cs:66-83,201-209,345-350 distinguishes the restored-speed click, internal corner result and rendered sustain readout. FlyUiScenario.cs:213-234 and FlightApi.cs:290-305 use direct mechanic access for the full bar. STAGE-B.json records groundSpeed 4.064 in both Call of the Wild ground-start cells.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "These specific overstatements concern newly introduced round-2 qualification cells and claims. The ordinary UI interaction and rendered sustain roll requested in R1-F10 are independently verified.",
        "reference": "file:docs/evidence/s13/STAGE-B.md",
        "related_to": [
          "R1-F10"
        ]
      },
      "blocking_rationale": "The owner requires exact cell coverage and honest separation of injected UI, internal observations and missing measurements. The new evidence attributes observations to paths the harness did not exercise.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Each published claim identifies the observation actually made, with correct per-stack baselines. Unmeasured presentation or interaction is explicitly marked unobserved.",
      "id": "R2-F4",
      "location": {
        "file": "docs/evidence/s13/STAGE-B.md",
        "line": 50
      },
      "priority": "P2",
      "requested_correction": "Correct the results, validation description and rules documentation to distinguish direct mechanic calls and internal check results from drawn UI. Report the stack-specific ground speeds and the actual fresh-click conditions. Where retaining a stronger claim, capture the corresponding rendered slot, pointer events or fresh readout.",
      "requested_evidence": "Reconcile the public tables with the persisted records. A claim of a drawn corner requires a fresh matching readout, and a claim of full-bar UI operation requires observation of the displayed slot and UI event path. Otherwise label those details unobserved and retain the supported logical results.",
      "title": "Round-2 evidence overstates rendered UI and changed-speed observations",
      "trigger": "Use the published coverage tables to determine whether the full-bar command, corner roll and fresh changed-speed approval were observed through their claimed paths."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "Grounded spell takeoffs now use the prospective spell rate, including the direct API's admission and separate climb price. The fixtures show approximately 0.08202 s at 60 ft, 0.12303 s at 40 ft and 0.4101 s to 1.5 m, with short and overloaded refusals. Effective movement restrictions and the high-climb pilot check are separate findings."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "Spell takeoff now establishes the flight threshold while retaining travel and failures. Both pilot fixtures show an 18.288 m normal move and a 6 m slow-flight forecast and check. Offline tests cover the half-move boundary. The unintended Wings resampling is reported separately."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "AimApproval and toolbar snapshots now compare terms, and the recorded slower-speed stale aim is refused. The held panel view still loses the initiating source across redraws, and the height-key confirmation omits speed. The fresh aim test also restores the original load before confirming."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "WithWingsOnly covers Wings state, hints, snapshots, activation and delayed handling. The command refuses a spell-owned flight, the action lights distinguish the sources and the panel names the bound source. Both play fixtures exercise the Wings toolbar beside Fly."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "IndexFor now supplies a last-slot overlay when full, Tick tracks placement changes, and the stored bindings survive the one-free and full-bar mechanic exercises. The evidence's stronger assertion about rendered full-bar operation is addressed separately."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "FlightAdmitted gates source enumeration, command creation and active-token eligibility. The no-request Call of the Wild fixture records recognition of the cast with no Flight command or source, refused takeoffs and working Wings. Resume eligibility was checked in source."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "Landing affordability now receives the actual drop separately from the discounted movement amount. The passing regression checks a 3 m drop with a 1.5 m price and consistent refusal."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "TrySetAltitude uses the null-safe owned-altitude lookup and checks availability and unit validity before dereferencing the controller or resolving rates. The disabled path is supported by source inspection."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The new scenario validators and negative fixtures improve coverage substantially. They still omit critical actor, speed, budget and rendered-result checks. The caster expenditure is copied from the cast and the effect comparison precedes the second takeoff."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The ordinary recipient command is now observed through an active ActionBarSlot with a matching sprite, drawn hover, changing displayed mark and injected UGUI events. Holds, drag and Wings interactions are exercised. Both pilot fixtures contain a rendered CL 5 forced +8 DC 10 sustain result. New claims concerning the full bar and DC 15 corner exceed those observations and are reported separately."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F11",
      "rationale": "The new Stop cases show approximately 5.96\u20136.17 m of travel charged once with no remaining leg, and the pilot corner records a 4.524 m quote and one check. The full-range requirement remains open because every long order subtracts 0.4 m before dispatch."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r02-218b73",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements lab-gated spell flight, a transient recipient command, explicit and generic source selection, source-specific height pricing, pilot modifiers, mixed Wings controls and expanded native observations. Eight prior fixes are verified. Three prior obligations and four additional material findings prevent readiness.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Physical keyboard, mouse and controller delivery, first-frame presentation and the existing flashing report.",
      "Gameplay feel and acceptance of the provisional movement prices and maneuverability choices."
    ],
    "scope_reviewed": "Final Stage B correction review covering all 11 pending findings. Inspected adjacent source admission and resume guards, pending Wings activation, panel and keyboard confirmations, aimed-order dispatch and settlement, engine speed hooks, turn-end sustain accounting, full-bar placement, drag and storage, landing, shutdown, scenario measurements and full-verdict validation. Stage C termination and Stage D persistence and combined qualification are outside this draft.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
