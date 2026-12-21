<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r03-review part=1/1 sha256=542c6f912bf64c6471c67049bfb33c51f8fcd143e5a9c87fb06ad8d72631b8f4 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `eed63ac19c`

**Decision:** `changes_required` — Five prior repairs are verified. The qualification verdict still accepts contradictory recipient and spell evidence, the published UI coverage remains overstated, and two changes to shared flight logic introduce Wings regressions.

Continuation for Claude

Complete the Stage B verdict checks for the actual slot owner, displayed active mark and original spell identity through the second takeoff. Correct the mixed-source UI evidence labels or capture the corresponding rendered observations. Preserve the Wings turn threshold when switching back from Fly, and keep the new high-takeoff pilot check scoped to the spell. Add focused regression tests and requalify affected native cells on both stacks through the approved isolated gates. Retain the verified full-move, restricted-speed, held-confirmation and spell-climb coverage. Keep the experimental defaults, lab-only registration and existing safety boundaries intact. Stages C and D remain separate work.

#### Findings

**R1-F9** · P1 · evidence_gap · blocks readiness — Stage B verdicts still accept contradictory recipient and effect evidence
- Location: `scripts/runtime/FlightLab.Common.ps1:1783`; acceptance: B2, B5, B6
- Basis: `required_evidence` — mission,exit:2; origin: earlier_omission (This continues the explicitly pending R1-F9 obligation. The revised validator addresses several other contradictions but leaves the original wrong-slot and displayed-mark triggers unenforced. Mission section 4 explicitly requires rejection of missing, stale and wrong-character evidence.)
- Consequence: A run can qualify a slot belonging to another character, an invisible airborne indicator or a repeat flight whose recorded effect disagrees with the original cast.
- Evidence: scripts/runtime/FlightLab.Common.ps1:1769-1785,1857-1864, tests/runtime/Test-RuntimeLab.ps1:2199,2207 and tools/RuntimeHarness/ToolbarScenario.cs:561-565. FlightApi.cs:275-284 supplies the caster and instance fields. The supplied fixtures contain distinct unit, lit and activeMarkShown readings.
- Trigger: Keep the named checks passing and change ui.slot.unit to another character, set ui.takeoff.after.activeMarkShown to false while lit remains true, or change the caster field of effectsAgain while retaining its instance token.
- Expected: The verdict binds each observed slot to the recipient, requires the displayed mark to follow the grounded, airborne and grounded sequence, and verifies the live original cast's identity and non-increasing lifetime through landing and repeat takeoff.
- Actual: Get-FlyPlayProblems compares selected click prefixes with ui.actor but never compares ui.slot.unit, ui.takeoff.after.unit or ui.landing.after.unit with that actor. It checks the mechanic's lit value while ignoring activeMarkShown. The new negative test changes ui.actor rather than the slot owner named in the prior trigger. Get-FlyBudgetProblems now reads the repeat effect and expenditure, but compares the effect token only within the cycle and does not establish continuity with cast.effects or check its caster identity.
- Why it blocks / does not: Required qualification evidence can still contradict the claimed recipient, visible indicator and original spell while the named scenario checks remain successful.
- Requested correction: Validate the actual slot units and displayed active marks alongside the click actor and mechanic state. Validate each cycle effect against the original cast, including caster, expected blueprint, instance, live state and remaining time. Preserve the fresh expenditure readings and the new movement and rendered-roll checks.
- Requested evidence: Run negative cases through Get-RunVerdict with passing named checks that change only ui.slot.unit, remove or invert the airborne activeMarkShown value, remove the original cast effect or change the post-repeat caster while preserving the instance field. Retain successful fixtures for both stacks.

**R2-F4** · P2 · defect · blocks readiness — Mixed-source indicator coverage is still overstated as drawn UI
- Location: `docs/evidence/s13/STAGE-B.md:26`; acceptance: B2, B5
- Basis: `regression` — file:docs/evidence/s13/STAGE-B.md; origin: repair_regression (The rewritten round-3 evidence adds an explicit drawn-UI classification to these mixed-source claims while correcting the previous full-bar and corner classifications. This continues the same evidence-accuracy obligation.); continues R1-F10
- Consequence: The coverage table gives the owner confidence in rendered mixed-source indicators and text that the persisted observations cannot establish. Wings has a separate rendering hook specifically because its animated mark can differ from IsActive.
- Evidence: docs/evidence/s13/STAGE-B.md:8-11,17,26, tools/RuntimeHarness/FlyUiScenario.cs:300-331, ToolbarScenario.cs:561-565,585-593, FlyPlayScenario.cs:59-63 and src/KingmakerFlight/Native/WingsActionBar.cs:358-369. The mixed-source fixtures retain wingsLit and flyLit values without the corresponding activeMarkShown or drawn hint readings.
- Trigger: Use the published table to determine whether the Wings and Fly marks and refusal text were actually rendered correctly when both sources were available.
- Expected: The published record distinguishes injected pointer events, direct command calls, internal slot and hint readings, and observed rendered marks and text.
- Actual: The revised results classify the mixed Wings/Fly icon row as drawn UI and describe both lights and the refusal text. The harness sends real injected Wings pointer events, but persists only the mechanic's IsActive result for the four light readings. It reads WingsHoverHint directly and invokes ClickFlyCommand for the spell takeoff. The caster-bar absence in the first drawn-UI row likewise comes from FlyCommandShown's slot lookup.
- Why it blocks / does not: The mission requires exact cell coverage and explicit treatment of missing measurements. A mechanism that independently controls the visible mark makes this distinction material.
- Requested correction: Separate the observed Wings pointer interactions from the internal light and hint readings and the direct spell command. Identify the caster absence as a slot lookup. Mark unavailable rendered details unobserved, or capture and validate them if retaining the stronger claims.
- Requested evidence: Reconcile the revised public coverage table with the persisted fields on both stacks. Retaining a rendered mixed-source claim requires actual displayed-mark and drawn-text readings for those states.

**R3-F1** · P1 · defect · blocks readiness — Returning to Wings retains the previous spell's sustain threshold
- Location: `src/KingmakerFlight/Core/TurnTravel.cs:106`; acceptance: B1, B3, B6
- Basis: `regression` — file:src/KingmakerFlight/Core/TurnTravel.cs; origin: repair_regression (The previous implementation resampled on every takeoff. The repair correctly preserves a Wings-only turn sample but newly prevents a Wings transition from replacing a previously installed spell threshold. This is a distinct mixed-source failure.); continues R1-F2, R2-F2
- Consequence: A Wings flyer can receive an undeserved DC 10 sustain check and be forced to land on failure. The spell's speed continues to affect a different flight source.
- Evidence: src/KingmakerFlight/Core/TurnTravel.cs:39-44,79-106, Native/FlightTravel.cs:103-104,174-180 and Native/FlightPilot.cs:342-364,581-614. FlightSourceRegistry.cs:218-239 permits the explicit spell takeoff and subsequent generic Wings choice. FlySpellFlightTests.cs:117-127 stops after switching from Wings to Fly.
- Trigger: Start a pilot-enabled solo turn with 30 ft Wings and Fly available, explicitly take off on Fly, land, use generic ascend to take off on Wings, and finish with 6 m of airborne travel.
- Expected: A spell flight uses the spell threshold. Returning to Wings uses the appropriate Wings turn baseline while retaining movement already flown and the turn's maneuver history.
- Actual: FlightBegan overwrites NormalMoveMetres for a spell flight and does nothing on a subsequent Wings takeoff. No separate Wings baseline survives. A turn sampled at 9.144 m can therefore retain the spell's 18.288 m threshold after landing and taking off on Wings. At 6 m flown, the resulting forecast and settlement classify routine Wings movement as slow flight.
- Why it blocks / does not: The required source-selection and movement rules prohibit applying another source's speed to the current flight. The incorrect threshold affects both the player-facing forecast and actual turn-end resolution.
- Requested correction: Keep the Wings turn baseline separately from the active spell threshold and select the appropriate threshold on flight-source transitions. Account for a turn first observed with Fly available before Wings activation. Preserve the repaired Wings-only sampling behavior and existing turn history.
- Requested evidence: Exercise a pilot turn with both sources, an explicit Fly takeoff, landing and a Wings takeoff. Verify the correct Wings threshold, forecast and turn-end classification at a distance between the two half-move thresholds. Retain Wings-only speed-change and spell ground-start coverage.

**R3-F2** · P2 · defect · blocks readiness — The spell high-takeoff correction adds a new Wings climb check
- Location: `src/KingmakerFlight/Core/FlightControls.cs:365`; acceptance: B3, B6
- Basis: `regression` — file:src/KingmakerFlight/Core/FlightControls.cs; origin: repair_regression (The R2-F3 correction introduced a shared high-takeoff gate without the spell-specific distinction already used for the extra climb price. The spell case is repaired, but the new Wings behavior conflicts with the preservation requirement.)
- Consequence: A previously valid Wings-only API takeoff can fail or block a subsequent climb on the same turn. This affects the existing developer override and harness callers that use high Wings takeoffs.
- Evidence: src/KingmakerFlight/Core/FlightControls.cs:365-377,407-408 and Native/FlightApi.cs:710-714,1151-1171. The pre-repair takeoff branch called Controller.TryTakeOff without the climb gate. FlightPilot.cs:217-224 applies the vertical climb check, and Maneuverability.cs:256 identifies Red Draconic Wings as qualified.
- Trigger: During a qualified Red Draconic Wings flyer's own pilot-enabled turn, call FlightApi.TryTakeOff(unit, 1.5f) with no Fly effect and sufficient movement.
- Expected: The spell's above-minimum takeoff portion receives its checked climb admission. Wings-only takeoffs retain their pre-repair admission and pricing behavior.
- Actual: The new takeoff gate is enabled solely by target height and the presence of PilotClimbGate. FlightApi supplies that gate for qualified Wings as well as Fly. A Wings-only high takeoff through TryTakeOff now rolls the steep-climb check and can be refused or record a failed maneuver, although its existing takeoff price remains unchanged.
- Why it blocks / does not: The mission explicitly preserves prior Wings-only behavior. The new refusal and failed-maneuver state are observable changes to an existing supported command path.
- Requested correction: Scope the new above-minimum takeoff gate to the spell-specific climb portion, preserving the existing Wings path and ordinary airborne climb checks.
- Requested evidence: Add a Wings-only pilot regression using a high takeoff and a counting or refusing climb gate. Verify the original price, zero takeoff climb rolls and no new failed-maneuver state. Retain the minimum, successful high, failed high and blocked-retry spell cases.

#### Prior finding assessments

- **R1-F11** — `fix_verified` — The new full-move cases request the native boundary with only 1 mm of rounding allowance, retain the acting turn's final movement readings and reject deliberately shortened orders. Both speeds on both stacks and pilot settings reach the expected distance within that allowance.
- **R1-F3** — `fix_verified` — The panel retains its pointer-down terms across redraws, and pending climb confirmations retain source, speed, flight and turn terms. Both-stack records show the same-price recast refusal, changed-speed climb re-preview without spend or roll, and fresh approval with the restriction still applied.
- **R1-F9** — `fix_rejected` — The repair adds useful native load-speed, exact and short budget, arrival, rendered-roll and fresh repeat-takeoff readings. The validator still ignores the actual slot owner and displayed mark and does not establish original-cast continuity. The new actor mutation changes a separate label.
- **R2-F1** — `fix_verified` — Airborne pricing now uses the engine's modified spell speed, with the corresponding restriction applied to prospective grounded takeoff. The supplied slowed cases show 3.048 m/s, approximately 0.99 seconds for 3 m and the 9.144 m pilot threshold. Unrestricted 60/40 ft and load cases remain covered.
- **R2-F2** — `fix_verified` — The Wings-only retakeoff now retains the original turn sample. Both travel records retain 9.144 m and the slow-flight forecast after the effective speed changes, and the offline test preserves prior distance. R3-F1 addresses the distinct transition back to Wings after a spell flight.
- **R2-F3** — `fix_verified` — The spell high-takeoff path now checks affordability and controller admission before applying the pilot climb gate. The records show minimum takeoff without a roll, a forced successful DC 20 high takeoff, a grounded uncharged failure and refusal of the same-turn retry. R3-F2 addresses the separate Wings regression introduced by the shared gate.
- **R2-F4** — `fix_rejected` — The repair correctly labels the full bar as unobserved on screen, supplies fresh drawn corner and sustain readouts, retains the changed speed for fresh approval and reports the stack-specific ground speeds. The revised mixed-source row still attributes rendered lights and hover text to internal observations.

#### Evidence assessment

- **Inspected:** Controller mission, developer report, tool transcript, gate receipt and log, prior findings ledger, changed-file inventory, repository instructions and validation policy.; The round-2-to-round-3 repair diff, targeted feature history, affected Core and Native callers, harness scenarios, PowerShell verdicts, negative tests and both-stack Stage B fixtures.; Published Stage B results and machine-readable evidence, flight rules, maneuverability and native-contract documentation.
- **Executed verification:** Confirmed the controller's test#ee23aed1c6 receipt is bound to eed63ac19c4eed845ed7f33c7e98755e8503ab30, records exit code 0 and an unchanged worktree, and matches the recorded log SHA-256. The log reports 646 behavior tests, 7 build-input checks and 88 runtime-lab checks passing.; Confirmed the recorded product DLL SHA-256 is 97e11732aecabc0772e622e1781667791a422ac6087e1143c97822a1fa0ceeef. The candidate differs from native-tested source 41a47f83b5646c630aa0ea16826c7cccf273f58e only in documentation, evidence fixtures and the extended runtime-lab self-test.; Inspected the sanitized native records reporting 19 successful scenario runs across Flight alone and Call of the Wild, including the play, budget, pilot, Wings travel, late-write, hover-unload, budget and aiming regressions. The records retain unsuccessful attempts and report restoration and reservation release.; Confirmed the supplied full-move readings cover both pilot settings and both stacks at 18.287 m and 12.191 m, with approximately three seconds consumed and at most about 0.015 m remaining. The restricted-speed records retain the restriction for the fresh approved order.
- **Source inspection only:** Traced the held panel, pending climb-key and aimed-order approval paths through source selection, price, flight identity and turn identity.; Traced effective speed selection through grounded and airborne pricing, native movement accounting and pilot sustain calculations.; Traced the mixed-source turn threshold through FlightTravel.Advance, TurnTravel.FlightBegan, forecast and end-of-turn settlement, and the Wings high-takeoff path through FlightApi.TryTakeOff and FlightControls.ExecuteTo.; Compared the fields read by Get-RunVerdict and its Stage B validators with the harness's actual slot, effect, movement and rendered-readout measurements.
- **Required gaps:** The full verdict does not enforce the recorded UI slot owner, visible active mark or continuity with the original cast across the landing and second takeoff.; The mixed Wings/Fly evidence describes rendered lights and hover text using internal readings. Those presentation claims need correction or corresponding observations.; The repaired shared logic lacks protection against retaining a spell threshold on a subsequent Wings flight and applying a spell-specific climb admission check to Wings.
- **Limitations:** The review was read-only. I did not execute builds, tests, native scenarios or mutation tests. Executed verification is attributed to the supplied controller and native records.; The developer transcript points to the gate receipts. Private native logs and the running game were unavailable for independent observation.; Physical input, controller delivery, first-frame appearance and mouse flashing remain unobserved. Experimental destination and gamepad Fly qualification is expressly outside this draft.

#### Summary

- **Delivered behavior:** The recipient command, spell-source binding, held approvals, restricted-speed accounting, full-budget movement and spell-specific pilot checks have substantial implementation and recorded qualification coverage. Five pending findings are resolved. Two evidence obligations and two shared Wings regressions remain blocking.
- **Scope reviewed:** Reviewed the complete Stage B correction against the mission, all seven pending findings and the recorded gates. Adjacent paths included Wings and Fly source selection, toolbar rendering and held presses, panel confirmation, aimed orders, direct high takeoff, movement restrictions, turn tracking, sustain forecasting and settlement, Stop, corner checks, repeat casting and landing, runtime verdict dispatch and the supplied regression records. Stage C termination and Stage D persistence and combined qualification are outside this draft.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Assess the provisional movement and pilot pricing choices during guarded playtesting.; Observe physical keyboard, mouse and controller delivery, first-frame visuals, indicator presentation and possible mouse flashing.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a28917-2b39-7b30-92bf-7f683eb1363d`, duration 511.0s, response sha256 `7408b4be105de310c1a567d5a97a8792d4f00eeb11f501fe3dd9bdc06538b7d5`, request `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r03-c631c7`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "eed63ac19c4eed845ed7f33c7e98755e8503ab30",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "Five prior repairs are verified. The qualification verdict still accepts contradictory recipient and spell evidence, the published UI coverage remains overstated, and two changes to shared flight logic introduce Wings regressions.\n\nContinuation for Claude\n\nComplete the Stage B verdict checks for the actual slot owner, displayed active mark and original spell identity through the second takeoff. Correct the mixed-source UI evidence labels or capture the corresponding rendered observations. Preserve the Wings turn threshold when switching back from Fly, and keep the new high-takeoff pilot check scoped to the spell. Add focused regression tests and requalify affected native cells on both stacks through the approved isolated gates. Retain the verified full-move, restricted-speed, held-confirmation and spell-climb coverage. Keep the experimental defaults, lab-only registration and existing safety boundaries intact. Stages C and D remain separate work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's test#ee23aed1c6 receipt is bound to eed63ac19c4eed845ed7f33c7e98755e8503ab30, records exit code 0 and an unchanged worktree, and matches the recorded log SHA-256. The log reports 646 behavior tests, 7 build-input checks and 88 runtime-lab checks passing.",
      "Confirmed the recorded product DLL SHA-256 is 97e11732aecabc0772e622e1781667791a422ac6087e1143c97822a1fa0ceeef. The candidate differs from native-tested source 41a47f83b5646c630aa0ea16826c7cccf273f58e only in documentation, evidence fixtures and the extended runtime-lab self-test.",
      "Inspected the sanitized native records reporting 19 successful scenario runs across Flight alone and Call of the Wild, including the play, budget, pilot, Wings travel, late-write, hover-unload, budget and aiming regressions. The records retain unsuccessful attempts and report restoration and reservation release.",
      "Confirmed the supplied full-move readings cover both pilot settings and both stacks at 18.287 m and 12.191 m, with approximately three seconds consumed and at most about 0.015 m remaining. The restricted-speed records retain the restriction for the fresh approved order."
    ],
    "inspected": [
      "Controller mission, developer report, tool transcript, gate receipt and log, prior findings ledger, changed-file inventory, repository instructions and validation policy.",
      "The round-2-to-round-3 repair diff, targeted feature history, affected Core and Native callers, harness scenarios, PowerShell verdicts, negative tests and both-stack Stage B fixtures.",
      "Published Stage B results and machine-readable evidence, flight rules, maneuverability and native-contract documentation."
    ],
    "limitations": [
      "The review was read-only. I did not execute builds, tests, native scenarios or mutation tests. Executed verification is attributed to the supplied controller and native records.",
      "The developer transcript points to the gate receipts. Private native logs and the running game were unavailable for independent observation.",
      "Physical input, controller delivery, first-frame appearance and mouse flashing remain unobserved. Experimental destination and gamepad Fly qualification is expressly outside this draft."
    ],
    "required_gaps": [
      "The full verdict does not enforce the recorded UI slot owner, visible active mark or continuity with the original cast across the landing and second takeoff.",
      "The mixed Wings/Fly evidence describes rendered lights and hover text using internal readings. Those presentation claims need correction or corresponding observations.",
      "The repaired shared logic lacks protection against retaining a spell threshold on a subsequent Wings flight and applying a spell-specific climb admission check to Wings."
    ],
    "source_inspection_only": [
      "Traced the held panel, pending climb-key and aimed-order approval paths through source selection, price, flight identity and turn identity.",
      "Traced effective speed selection through grounded and airborne pricing, native movement accounting and pilot sustain calculations.",
      "Traced the mixed-source turn threshold through FlightTravel.Advance, TurnTravel.FlightBegan, forecast and end-of-turn settlement, and the Wings high-takeoff path through FlightApi.TryTakeOff and FlightControls.ExecuteTo.",
      "Compared the fields read by Get-RunVerdict and its Stage B validators with the harness's actual slot, effect, movement and rendered-readout measurements."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "B2",
        "B5",
        "B6"
      ],
      "actual": "Get-FlyPlayProblems compares selected click prefixes with ui.actor but never compares ui.slot.unit, ui.takeoff.after.unit or ui.landing.after.unit with that actor. It checks the mechanic's lit value while ignoring activeMarkShown. The new negative test changes ui.actor rather than the slot owner named in the prior trigger. Get-FlyBudgetProblems now reads the repeat effect and expenditure, but compares the effect token only within the cycle and does not establish continuity with cast.effects or check its caster identity.",
      "basis": {
        "consequence": "A run can qualify a slot belonging to another character, an invisible airborne indicator or a repeat flight whose recorded effect disagrees with the original cast.",
        "evidence": "scripts/runtime/FlightLab.Common.ps1:1769-1785,1857-1864, tests/runtime/Test-RuntimeLab.ps1:2199,2207 and tools/RuntimeHarness/ToolbarScenario.cs:561-565. FlightApi.cs:275-284 supplies the caster and instance fields. The supplied fixtures contain distinct unit, lit and activeMarkShown readings.",
        "kind": "required_evidence",
        "origin": "earlier_omission",
        "origin_rationale": "This continues the explicitly pending R1-F9 obligation. The revised validator addresses several other contradictions but leaves the original wrong-slot and displayed-mark triggers unenforced. Mission section 4 explicitly requires rejection of missing, stale and wrong-character evidence.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Required qualification evidence can still contradict the claimed recipient, visible indicator and original spell while the named scenario checks remain successful.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The verdict binds each observed slot to the recipient, requires the displayed mark to follow the grounded, airborne and grounded sequence, and verifies the live original cast's identity and non-increasing lifetime through landing and repeat takeoff.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 1783
      },
      "priority": "P1",
      "requested_correction": "Validate the actual slot units and displayed active marks alongside the click actor and mechanic state. Validate each cycle effect against the original cast, including caster, expected blueprint, instance, live state and remaining time. Preserve the fresh expenditure readings and the new movement and rendered-roll checks.",
      "requested_evidence": "Run negative cases through Get-RunVerdict with passing named checks that change only ui.slot.unit, remove or invert the airborne activeMarkShown value, remove the original cast effect or change the post-repeat caster while preserving the instance field. Retain successful fixtures for both stacks.",
      "title": "Stage B verdicts still accept contradictory recipient and effect evidence",
      "trigger": "Keep the named checks passing and change ui.slot.unit to another character, set ui.takeoff.after.activeMarkShown to false while lit remains true, or change the caster field of effectsAgain while retaining its instance token."
    },
    {
      "acceptance_ids": [
        "B2",
        "B5"
      ],
      "actual": "The revised results classify the mixed Wings/Fly icon row as drawn UI and describe both lights and the refusal text. The harness sends real injected Wings pointer events, but persists only the mechanic's IsActive result for the four light readings. It reads WingsHoverHint directly and invokes ClickFlyCommand for the spell takeoff. The caster-bar absence in the first drawn-UI row likewise comes from FlyCommandShown's slot lookup.",
      "basis": {
        "consequence": "The coverage table gives the owner confidence in rendered mixed-source indicators and text that the persisted observations cannot establish. Wings has a separate rendering hook specifically because its animated mark can differ from IsActive.",
        "evidence": "docs/evidence/s13/STAGE-B.md:8-11,17,26, tools/RuntimeHarness/FlyUiScenario.cs:300-331, ToolbarScenario.cs:561-565,585-593, FlyPlayScenario.cs:59-63 and src/KingmakerFlight/Native/WingsActionBar.cs:358-369. The mixed-source fixtures retain wingsLit and flyLit values without the corresponding activeMarkShown or drawn hint readings.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The rewritten round-3 evidence adds an explicit drawn-UI classification to these mixed-source claims while correcting the previous full-bar and corner classifications. This continues the same evidence-accuracy obligation.",
        "reference": "file:docs/evidence/s13/STAGE-B.md",
        "related_to": [
          "R1-F10"
        ]
      },
      "blocking_rationale": "The mission requires exact cell coverage and explicit treatment of missing measurements. A mechanism that independently controls the visible mark makes this distinction material.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The published record distinguishes injected pointer events, direct command calls, internal slot and hint readings, and observed rendered marks and text.",
      "id": "R2-F4",
      "location": {
        "file": "docs/evidence/s13/STAGE-B.md",
        "line": 26
      },
      "priority": "P2",
      "requested_correction": "Separate the observed Wings pointer interactions from the internal light and hint readings and the direct spell command. Identify the caster absence as a slot lookup. Mark unavailable rendered details unobserved, or capture and validate them if retaining the stronger claims.",
      "requested_evidence": "Reconcile the revised public coverage table with the persisted fields on both stacks. Retaining a rendered mixed-source claim requires actual displayed-mark and drawn-text readings for those states.",
      "title": "Mixed-source indicator coverage is still overstated as drawn UI",
      "trigger": "Use the published table to determine whether the Wings and Fly marks and refusal text were actually rendered correctly when both sources were available."
    },
    {
      "acceptance_ids": [
        "B1",
        "B3",
        "B6"
      ],
      "actual": "FlightBegan overwrites NormalMoveMetres for a spell flight and does nothing on a subsequent Wings takeoff. No separate Wings baseline survives. A turn sampled at 9.144 m can therefore retain the spell's 18.288 m threshold after landing and taking off on Wings. At 6 m flown, the resulting forecast and settlement classify routine Wings movement as slow flight.",
      "basis": {
        "consequence": "A Wings flyer can receive an undeserved DC 10 sustain check and be forced to land on failure. The spell's speed continues to affect a different flight source.",
        "evidence": "src/KingmakerFlight/Core/TurnTravel.cs:39-44,79-106, Native/FlightTravel.cs:103-104,174-180 and Native/FlightPilot.cs:342-364,581-614. FlightSourceRegistry.cs:218-239 permits the explicit spell takeoff and subsequent generic Wings choice. FlySpellFlightTests.cs:117-127 stops after switching from Wings to Fly.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The previous implementation resampled on every takeoff. The repair correctly preserves a Wings-only turn sample but newly prevents a Wings transition from replacing a previously installed spell threshold. This is a distinct mixed-source failure.",
        "reference": "file:src/KingmakerFlight/Core/TurnTravel.cs",
        "related_to": [
          "R1-F2",
          "R2-F2"
        ]
      },
      "blocking_rationale": "The required source-selection and movement rules prohibit applying another source's speed to the current flight. The incorrect threshold affects both the player-facing forecast and actual turn-end resolution.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A spell flight uses the spell threshold. Returning to Wings uses the appropriate Wings turn baseline while retaining movement already flown and the turn's maneuver history.",
      "id": "R3-F1",
      "location": {
        "file": "src/KingmakerFlight/Core/TurnTravel.cs",
        "line": 106
      },
      "priority": "P1",
      "requested_correction": "Keep the Wings turn baseline separately from the active spell threshold and select the appropriate threshold on flight-source transitions. Account for a turn first observed with Fly available before Wings activation. Preserve the repaired Wings-only sampling behavior and existing turn history.",
      "requested_evidence": "Exercise a pilot turn with both sources, an explicit Fly takeoff, landing and a Wings takeoff. Verify the correct Wings threshold, forecast and turn-end classification at a distance between the two half-move thresholds. Retain Wings-only speed-change and spell ground-start coverage.",
      "title": "Returning to Wings retains the previous spell's sustain threshold",
      "trigger": "Start a pilot-enabled solo turn with 30 ft Wings and Fly available, explicitly take off on Fly, land, use generic ascend to take off on Wings, and finish with 6 m of airborne travel."
    },
    {
      "acceptance_ids": [
        "B3",
        "B6"
      ],
      "actual": "The new takeoff gate is enabled solely by target height and the presence of PilotClimbGate. FlightApi supplies that gate for qualified Wings as well as Fly. A Wings-only high takeoff through TryTakeOff now rolls the steep-climb check and can be refused or record a failed maneuver, although its existing takeoff price remains unchanged.",
      "basis": {
        "consequence": "A previously valid Wings-only API takeoff can fail or block a subsequent climb on the same turn. This affects the existing developer override and harness callers that use high Wings takeoffs.",
        "evidence": "src/KingmakerFlight/Core/FlightControls.cs:365-377,407-408 and Native/FlightApi.cs:710-714,1151-1171. The pre-repair takeoff branch called Controller.TryTakeOff without the climb gate. FlightPilot.cs:217-224 applies the vertical climb check, and Maneuverability.cs:256 identifies Red Draconic Wings as qualified.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The R2-F3 correction introduced a shared high-takeoff gate without the spell-specific distinction already used for the extra climb price. The spell case is repaired, but the new Wings behavior conflicts with the preservation requirement.",
        "reference": "file:src/KingmakerFlight/Core/FlightControls.cs",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly preserves prior Wings-only behavior. The new refusal and failed-maneuver state are observable changes to an existing supported command path.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The spell's above-minimum takeoff portion receives its checked climb admission. Wings-only takeoffs retain their pre-repair admission and pricing behavior.",
      "id": "R3-F2",
      "location": {
        "file": "src/KingmakerFlight/Core/FlightControls.cs",
        "line": 365
      },
      "priority": "P2",
      "requested_correction": "Scope the new above-minimum takeoff gate to the spell-specific climb portion, preserving the existing Wings path and ordinary airborne climb checks.",
      "requested_evidence": "Add a Wings-only pilot regression using a high takeoff and a counting or refusing climb gate. Verify the original price, zero takeoff climb rolls and no new failed-maneuver state. Retain the minimum, successful high, failed high and blocked-retry spell cases.",
      "title": "The spell high-takeoff correction adds a new Wings climb check",
      "trigger": "During a qualified Red Draconic Wings flyer's own pilot-enabled turn, call FlightApi.TryTakeOff(unit, 1.5f) with no Fly effect and sufficient movement."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F11",
      "rationale": "The new full-move cases request the native boundary with only 1 mm of rounding allowance, retain the acting turn's final movement readings and reject deliberately shortened orders. Both speeds on both stacks and pilot settings reach the expected distance within that allowance."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The panel retains its pointer-down terms across redraws, and pending climb confirmations retain source, speed, flight and turn terms. Both-stack records show the same-price recast refusal, changed-speed climb re-preview without spend or roll, and fresh approval with the restriction still applied."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The repair adds useful native load-speed, exact and short budget, arrival, rendered-roll and fresh repeat-takeoff readings. The validator still ignores the actual slot owner and displayed mark and does not establish original-cast continuity. The new actor mutation changes a separate label."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "Airborne pricing now uses the engine's modified spell speed, with the corresponding restriction applied to prospective grounded takeoff. The supplied slowed cases show 3.048 m/s, approximately 0.99 seconds for 3 m and the 9.144 m pilot threshold. Unrestricted 60/40 ft and load cases remain covered."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F2",
      "rationale": "The Wings-only retakeoff now retains the original turn sample. Both travel records retain 9.144 m and the slow-flight forecast after the effective speed changes, and the offline test preserves prior distance. R3-F1 addresses the distinct transition back to Wings after a spell flight."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F3",
      "rationale": "The spell high-takeoff path now checks affordability and controller admission before applying the pilot climb gate. The records show minimum takeoff without a roll, a forced successful DC 20 high takeoff, a grounded uncharged failure and refusal of the same-turn retry. R3-F2 addresses the separate Wings regression introduced by the shared gate."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R2-F4",
      "rationale": "The repair correctly labels the full bar as unobserved on screen, supplies fresh drawn corner and sustain readouts, retains the changed speed for fresh approval and reports the stack-specific ground speeds. The revised mixed-source row still attributes rendered lights and hover text to internal observations."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r03-c631c7",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The recipient command, spell-source binding, held approvals, restricted-speed accounting, full-budget movement and spell-specific pilot checks have substantial implementation and recorded qualification coverage. Five pending findings are resolved. Two evidence obligations and two shared Wings regressions remain blocking.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Assess the provisional movement and pilot pricing choices during guarded playtesting.",
      "Observe physical keyboard, mouse and controller delivery, first-frame visuals, indicator presentation and possible mouse flashing."
    ],
    "scope_reviewed": "Reviewed the complete Stage B correction against the mission, all seven pending findings and the recorded gates. Adjacent paths included Wings and Fly source selection, toolbar rendering and held presses, panel confirmation, aimed orders, direct high takeoff, movement restrictions, turn tracking, sustain forecasting and settlement, Stop, corner checks, repeat casting and landing, runtime verdict dispatch and the supplied regression records. Stage C termination and Stage D persistence and combined qualification are outside this draft.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
