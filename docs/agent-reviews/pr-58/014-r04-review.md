<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r04-review part=1/1 sha256=a637e9a0ad7ea9b74b60c8a7a55738142ec84ca874284a0cc1a2a9faac1ae54c -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `230b6630fd`

**Decision:** `changes_required` — The frozen-product coverage and sharp-turn price repairs are verified. The handoff still misstates several native observations, omits an independent formation verifier failure and does not reconcile repeated launches with the two-attempt rule.

Continuation for Claude
Correct the practice, knockout and disabled-work accounts against the existing records and source. Reconcile the frozen coverage table with both the harness checks and the independent verifier. Account for the additional attempts on previously blocked cells, identifying any recorded material setup differences or treating excess attempts as diagnostic only. Preserve the original failures, the qualification hold and the released fallback. These corrections can use existing evidence. Do not repeat exhausted setups, weaken checks, change the frozen product or undertake release or live-installation work.

#### Findings

**R1-F13** · P2 · defect · blocks readiness — The combat checklist still attributes a high-altitude spell cast to a melee-only control
- Location: `docs/PLAYTEST-CANDIDATE.md:160`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The original checklist finding requires the staged combat instructions to match the actual controls and observations. The repaired height sequence is achievable, but its accompanying claim about what the harness checked remains incorrect.)
- Consequence: The player is given a purportedly verified combat expectation that the cited scenario never exercised. An unexpected high-altitude result could be misclassified as a regression against a nonexistent control.
- Evidence: PLAYTEST-CANDIDATE.md lines 159-160. CombatNextScenario.cs lines 251-254 and 277-285 disable auto-use and set the height directly. Records 153153Z and 153617Z have cells.high.heightBefore 5, defaultAbility null and casts 0. Records 145529Z and 150446Z have AcidSplash, heightAtAct 0.5 and casts 1. Both combat practice rehearsals record zero casts.
- Trigger: Follow the combat practice instructions at 5.5 m or use their cited 5 m control to interpret the resulting Acid Splash action.
- Expected: Distinguish the 5 m melee and threat control, the observed low-altitude spell cast and the proposed high-altitude player experiment.
- Actual: The revised checklist correctly separates grounded takeoff from planning and gives an achievable climb sequence. It then says Acid Splash still connects at 5.5 m and was checked at 5 m in s19-height-open. That scenario explicitly clears the flyer's auto-use ability. Both frozen high cells use StandardFlail at 5 m and record zero casts. The recorded in-range Acid Splash casts occur at 0.5 m in s19-combat-open.
- Why it blocks / does not: K3 requires accurate expected observations in the private playtest, and K2 requires the cited native evidence to support the stated action.
- Requested correction: Remove the unsupported attribution to s19-height-open. Describe the 5.5 m spell click as an observation for the player to make, and identify precisely what the existing spell and height controls demonstrated. Retain the corrected takeoff sequence and Fly recipient instructions.
- Requested evidence: A reconciled walkthrough citing the existing high-cell and in-range cast records, with high-altitude Acid Splash explicitly unverified unless an existing matching record establishes it.

**R1-F7** · P1 · evidence_gap · blocks readiness — The knockout account attributes the preceding walk's interruption to the combat hit
- Location: `docs/PLAYTEST-CANDIDATE.md:348`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The original continuity finding explicitly requires an accurate knockout, ownership and recovery timeline. The expanded exports resolve the save-measurement portion and expose the mistaken attribution in the revised timeline.)
- Consequence: The handoff implies that knockout safely terminated an active course when that behavior was never observed. It obscures the unresolved interaction between incapacitation, retained flight ownership, combat ending and recovery.
- Evidence: Records 083142Z, 083450Z, 185933Z and 190242Z. In 185933Z-s17-lifecycle.json lines 295-397, the preceding walk and combat row both say Interrupt 7.35 m, while their drop deltas are 1 and 0 respectively. The corresponding frozen provider rows repeat Interrupt 7.43 m. QualifyLifecycleScenario.cs lines 109-140, 202-220 and 266-314 distinguish the counters, hit and later samples. FlightAim.cs lines 3850-3887 and 3948 expose the retained last-stage and walk-result fields.
- Trigger: Assess whether an incapacitated flyer automatically abandons an active course and can subsequently recover.
- Expected: Report the scripted knockout, missing walk prerequisite, zero new course drops, later ownership and bounded failed recovery as separate observations. Leave at-hit altitude, interruption of an active course and subsequent recovery unconfirmed.
- Actual: The recovered save measurements are present. The new knockout account nevertheless says the combat hit dropped the course and interrupted its walk. All four relevant combat cells have null steps at the event, firing and decisive hit, droppedDelta 0 and completedDelta 0. The quoted dropped stage and walk result repeat the immediately preceding out-of-combat cell, which actually recorded droppedDelta 1. The combat damage was generated by scripted RuleDealDamage calls. Ownership was sampled later, and combat was already false in the post-hit observation.
- Why it blocks / does not: K2 and acceptance items 2-4 require the actual observed outcome and the remaining recovery risk to be reported without turning a missed prerequisite into a successful interruption.
- Requested correction: Remove the claim that the combat knockout dropped the course. Identify the retained status fields and the scripted damage mechanism. Preserve the observed -2 HP, later ownership and six-second non-recovery. Make the proposed grounded comparison cover combat ending, revival and the first legal action, since combat can already have ended at the later sample.
- Requested evidence: An accurate account of the existing four lifecycle records, with the two adjacent cells and their deltas distinguished. Keep the airborne death and recovery cases open and describe the discriminating next probe without repeating the exhausted setup.

**R1-F9** · P2 · evidence_gap · blocks readiness — The disabled-work account places release retries outside their actual timer
- Location: `docs/evidence/final/README.md:204`; acceptance: K2
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The original residual-work finding requires distinguishing measured zero ownership from pending releases and identifying which work is timed. The new listener rows satisfy the subscription portion, while the new release account still misstates that distinction.)
- Consequence: The performance account assigns release work to the wrong timing boundary and implies an observed pre-disable landing. This can mislead diagnosis of residual work during a disabled transition.
- Evidence: README.md lines 185-206. QualifyCostScenario.cs lines 183-204 and records 171849Z and 172052Z show the pending landing and delayed disabledOwned sample. FlightApi.cs lines 1942-1957 and 2095-2115 enclose Tick in the controller marker. FlightController.cs lines 979-1000 retry pending releases through TickRecords.
- Trigger: Disable Flight while a landing or release may still be pending and use the performance report to interpret the subsequent controller cost.
- Expected: Describe the actual sample times and marker boundaries. Distinguish untimed disable and host cleanup from controller release retries that occur within the marker.
- Actual: The inventory now includes both missing listeners. Its pending-release paragraph says the flyer had landed before disable and later release retries run outside the controller marker. The probe records a pending landing at 2 m, waits two seconds, disables Flight, waits another two seconds and only then samples zero ownership. FlightHost.Update starts the controller marker before Tick, which calls Controller.Tick and retries releasing records inside that marker.
- Why it blocks / does not: K2 expressly requires an accurate account of persistent observers and residual work after disable. The incorrect timer attribution directly affects that account.
- Requested correction: Keep the repaired observer inventory and measured idle figures. State that ownership was zero at the post-disable sample, leave the completion time of the preceding landing unknown, and place controller-driven retry work inside its marker. Identify the transition itself and the host cleanup outside the marker separately.
- Requested evidence: A source-linked reconciliation of the two existing cost records with QualifyCostScenario, FlightHost.Update and FlightController.TickRecords. No additional timing threshold or native run is needed.

**R4-F1** · P1 · evidence_gap · blocks readiness — The frozen coverage table omits a formation verifier rejection and overstates scenario observations
- Location: `docs/PLAYTEST-CANDIDATE.md:224`; acceptance: K2, K3
- Basis: `regression` — file:docs/PLAYTEST-CANDIDATE.md; origin: repair_regression (The round-four repair introduced the frozen-product coverage table and its claims about the new runs. The product identity gap is repaired, but the new table omits a verifier rejection and overstates the specificity of its observations.)
- Consequence: The owner cannot distinguish the independently rejected mixed-selection behavior from a harness pass, or determine which input and refusal observations the frozen records actually establish.
- Evidence: PLAYTEST-CANDIDATE.md lines 196-207 and 224. Records 183857Z and 184237Z contain the additional verifier problem and a passing formation-take harness check. The recipient and walker moved approximately 0.080/0.064 m on Flight alone and 0/0 m with Call of the Wild between selected and level. FlightLab.Common.ps1 lines 4645-4694 and 8424-8426 require more than 0.2 m. FormationTake.cs lines 168-174 use a narrower harness assertion. DirectFlightScenario.cs lines 185 and 283 and DirectVerticalScenario.cs lines 218-234 and 278 show the input paths. Records 181309Z and 181403Z have null record data, and Crossing.cs lines 180-207 combines several refusal conditions.
- Trigger: Use the new coverage table to assess mixed selection, keyboard delivery or the cause of the chandelier refusal failure.
- Expected: Report both the harness and independent verifier results for the formation take. Attribute each input to the scenario that exercised it and restrict asserted failure causes to observations available for that run.
- Actual: The new coverage table promises to name failing cells but lists only off, off-held, on and on-held for S18 formation. Both frozen verdicts additionally reject Formation take: stationary member, even though the harness's formation-take check passes. The table also attributes height keys to s15-direct-open, whose vertical path uses injected Ctrl samples and direct altitude commands, and attributes the frozen chandelier failure to a missing preview even though the exported records contain only the composite refusal check.
- Why it blocks / does not: The mission explicitly requires separation of verifier, harness assertion and observed outcome, accurate input provenance and retained failures per stack.
- Requested correction: Reconcile the new coverage rows with verdict.problems as well as checks. Explicitly retain the S18 take verifier failure on both stacks, distinguish it from S22's separate take history, and correct the direct-control and chandelier descriptions. Identify injected key evidence from the appropriate existing scenarios. Recover existing sanitized refusal details if available or leave the frozen cause unconfirmed.
- Requested evidence: A corrected per-stack map identifying the formation-trail threshold failure alongside the passing harness assertion, accurate input provenance, and either the existing detailed crossing observations or a statement limited to the composite refusal failure. Preserve all original verdicts.

**R4-F2** · P1 · required_gap · blocks readiness — The new battery repeats exhausted setups without reconciling the attempt allowance
- Location: `docs/evidence/final/LEDGER.md:414`; acceptance: K2
- Basis: `requirement` — mission,exit:2,evidence:source:docs/PLAYTEST-CANDIDATE.md:190-254; origin: new_evidence (The newly submitted frozen-product coverage records additional launches of cells already described as exhausted or identically blocked. The mission requires a recorded discriminating difference for a materially new setup even when qualifying a successor product.)
- Consequence: The owner cannot audit compliance with the two-attempt limit or tell which observations are eligible for qualification. Reclassifying every battery as a fresh attempt count would allow an intermittent pass to displace an exhausted result.
- Evidence: PLAYTEST-CANDIDATE.md lines 192-207, 229, 363-368, 428-429 and 441-446. LEDGER.md lines 414-415 and 424-425 add 181309Z, 181403Z, 185136Z and 185304Z. Earlier crossing runs are 081708Z, 081759Z, 094018Z and 094110Z. Earlier controller-passage runs are 20261230T194914Z, 195041Z and 20261231T073940Z, 074106Z. All six controller records show one committed order, stage done and throughDoorway false. Crossing.cs is unchanged from abe095b9 to 2436054c. The intervening product change concerns a held Land or Confirm panel press. The S17 evidence precedent at FREEZE-2.md lines 1283 and 1293 retains an excess attempt as diagnostic only.
- Trigger: Count qualification attempts for the chandelier crossing and controller passage across the earlier FINAL blocks and final-r4b.
- Expected: Provide an auditable per-cell disposition of attempts across blocks and identify any materially different setup before treating a further run as eligible qualification evidence. Separate no-result launches from completed failed attempts.
- Actual: The handoff says both chandelier attempts were used and identifies a three-second logged probe as the next materially different setup. The new ledger nevertheless records another launch on each stack using the existing 0.9-second refusal observation. The unchanged controller-passage setup also ran again after matching failures in final-1 and final-r2. The report describes another battery on the new product but provides no case-specific discriminating difference for these blocked cells or disposition of the extra attempts.
- Why it blocks / does not: Acceptance item 3 expressly preserves the two-attempt rule. R3-F1 also requested the smallest permitted frozen-product journeys while preserving exhausted-attempt restrictions. A changed DLL identity alone does not explain how these particular blocked prerequisites changed.
- Requested correction: Reconcile the repeated blocked cells against their earlier attempts and the two-attempt rule. Cite the actual recorded discriminating difference where one exists. Otherwise disclose the excess attempts, preserve them as diagnostic observations, keep the affected qualification cells open and correct the blanket attempt-compliance statement. Do not launch the same setups again.
- Requested evidence: An attempt history connecting the relevant run IDs, affected prerequisites, actual setup differences and qualification eligibility on each stack, including the chandelier and controller-passage examples. Existing records are sufficient to document a deviation honestly.

#### Prior finding assessments

- **R1-F13** — `fix_rejected` — The grounded Page Up instruction, achievable 0.5-to-5.5 m sequence and grounded caster versus airborne recipient are corrected. The revised combat instruction still claims a high-altitude Acid Splash observation from a scenario that clears auto-use and records zero casts.
- **R1-F6** — `fix_verified` — Both orders contracts now require the price check. The recorded balances, quote, movement, one roll and one log support the measured bends. The new offline tests reject the previously identified missing-fee and quote-versus-debit failures. Frozen runs 154105Z, 154322Z, 192824Z and 193043Z pass the price assertion. The failed turn, unchanged balances, legal straight retry and separate real-time lockout failure remain visible.
- **R1-F7** — `fix_rejected` — The recovered walking-reader, Mass Fly, motion-refusal and previous-slot measurements resolve the export gaps. The combat knockout and six-second recovery limitation are now acknowledged. The revised account still attributes an earlier walk's retained result to a combat cell with zero new drops and no observed walk at the hit.
- **R1-F9** — `fix_rejected` — The AreaWatcher and FlyDescent subscriptions, lifetimes and guards are now correctly inventoried. The pending-release explanation still contradicts the measured sample sequence and the controller marker's actual scope.
- **R3-F1** — `fix_verified` — The required journey families now have records on frozen DLL f582c0f5 across both stacks, with the earlier 8adb27a0 product separated as history. The additional records include actual movement, casts, threat, input, environmental, continuity and cost observations. The remaining reporting and attempt-accounting problems are separately identified in R4-F1 and R4-F2.

#### Evidence assessment

- **Inspected:** The enrolled mission, developer report, foreground transcript guide, prior findings ledger, AGENTS.md, CLAUDE.md, validation policy, native contract and reservation rules.; The repair from 7f4bd918d7eade1d7f50d8b2cced4b2f9d2d2593 through the candidate, including the harness price rules, tests, gate contracts, expanded transfer exports, qualification records and handoff.; Frozen coverage and retained failures across ordinary controls, spell-enabled play, both combat modes and stacks, formation, gamepad, passage, surface and volume effects, continuity, practice and performance.; The relevant earlier scenario records and adjacent implementations for combat height and auto-use, direct and injected input, damage and recovery, course counters, save restoration, formation verification, observer lifetimes and release timing.
- **Executed verification:** Confirmed the detached snapshot HEAD, the round-three-to-round-four repair diff and a clean git diff --check. The product source is unchanged since e1ee6e88.; Verified the controller's exact-candidate scripts/Test.ps1 receipt and independently matched its log SHA-256. The recorded gate exited successfully with 965/965, 7/7 and 123/123 tests, including all four new PriceRules tests.; Cross-checked all 123 frozen-product records against the attempt ledger, their build and harness identities, stack, fixture, restoration and reservation-release fields. The records contain 92 passing and 31 failing verdicts, including 111 new round-four runs.; Cross-checked the 22 frozen-product writer-to-reader transfers against their writer IDs, stack, build, archive hash and reader input hash.; Recomputed the selection-to-level displacement of the three formation members from both frozen S18 records and compared it with the independent verifier threshold.
- **Source inspection only:** Traced the sharp-turn price assertion through PlaytestOrdersScenario, PriceRules and the two FlightLab gate contracts.; Traced FlightController release retries through FlightApi.Tick and FlightHost.Update, and inspected the AreaWatcher and FlyDescent subscription and removal paths.; Compared the combat, lifecycle, crossing, formation and direct-control harness implementations with their exported checks and observations. These source inspections do not independently establish engine behavior.
- **Required gaps:** Correct the unsupported high-altitude Acid Splash attribution and the knockout course-drop account.; Reconcile pending-release timing and the limits of the disabled ownership observation.; Report the independent formation verifier rejection and distinguish observed input and failure causes from broader scenario labels.; Reconcile the additional launches of exhausted cells with the mission's attempt restrictions.
- **Limitations:** The review was read-only. I did not execute builds, game sessions, installation workflows or native gates.; The foreground developer session's full transcript is withheld. Native verification relies on the committed sanitized records and receipts. Private traces, archives, protected inventories and clips were unavailable for independent inspection.; Several sanitized records retain verdicts and checks without their detailed scenario data. They establish the reported check result but cannot independently establish every claimed cause.; Physical controls, appearance and subjective playability remain unverified. The existing version conflict and withheld integration status remain explicit.

#### Summary

- **Delivered behavior:** The product remains frozen at f582c0f5, with the released 0.1.6 fallback preserved and composite qualification withheld. The repair adds substantial two-stack evidence, auditable save follow-ups, a gated sharp-turn debit comparison and negative controls, and a more complete disabled-work inventory. The recorded native failures remain material limitations on party play.
- **Scope reviewed:** Reviewed the complete final mission through the round-four repair and five pending findings. Inspected adjacent pricing and resource accounting, keyboard and pointer delivery, combat auto-use and threat, formation harness and verifier paths, passage refusal, lifecycle damage and course counters, save transfer and recovery, disabled host work and observer lifetimes. Checked the frozen coverage map, historical distinctions, attempt ledger, restoration receipts and exact-candidate offline gate.
- **Pending later-phase work:** none
- **Unresolved questions:** The mixed-party formation failures, controller passage, obstructed approach, arch-turn intermittence and real-time sharp-turn retry remain open. The frozen sharp-turn records show no commit or roll after the round completed, which does not establish free movement.; Airborne death and subsequent recovery, cold Overland Flight restoration and actual campaign-cutscene behavior remain unqualified.; The price assertion establishes a minimum fee and agreement between the quote and debit. It does not independently exclude an identical overcharge in both readings. The recorded single-bend prices themselves match the expected 5 ft fee.; The evidence README still labels the FINAL review as round one and describes all successors of e1ee6e88 as document-only, although the later harness, verifier and test changes are separately recorded.
- **Remaining owner review:** Decide whether integration of the parked drafts is acceptable and resolve the inherited version conflict before any installation or distribution.; Judge physical input delivery, visual appearance and subjective usability on the isolated practice fixture.; Decide the intended behavior of an unconscious airborne character and the eventual play-or-hold disposition.; Any release decision remains exclusively with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cd9e-bfa2-7731-9cdd-16f84a6acc32`, duration 851.0s, response sha256 `daa006b533492464ced895d3529dd8030f88f93b7db9e633d47ca0d0ae0fa4f7`, request `kingmaker-flight-claude-flight-final-20261230212033-4e06-r04-eb1cfb`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "230b6630fdd60fc0c92e19d7a5b53bc7c35cd4f6",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The frozen-product coverage and sharp-turn price repairs are verified. The handoff still misstates several native observations, omits an independent formation verifier failure and does not reconcile repeated launches with the two-attempt rule.\n\nContinuation for Claude\nCorrect the practice, knockout and disabled-work accounts against the existing records and source. Reconcile the frozen coverage table with both the harness checks and the independent verifier. Account for the additional attempts on previously blocked cells, identifying any recorded material setup differences or treating excess attempts as diagnostic only. Preserve the original failures, the qualification hold and the released fallback. These corrections can use existing evidence. Do not repeat exhausted setups, weaken checks, change the frozen product or undertake release or live-installation work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached snapshot HEAD, the round-three-to-round-four repair diff and a clean git diff --check. The product source is unchanged since e1ee6e88.",
      "Verified the controller's exact-candidate scripts/Test.ps1 receipt and independently matched its log SHA-256. The recorded gate exited successfully with 965/965, 7/7 and 123/123 tests, including all four new PriceRules tests.",
      "Cross-checked all 123 frozen-product records against the attempt ledger, their build and harness identities, stack, fixture, restoration and reservation-release fields. The records contain 92 passing and 31 failing verdicts, including 111 new round-four runs.",
      "Cross-checked the 22 frozen-product writer-to-reader transfers against their writer IDs, stack, build, archive hash and reader input hash.",
      "Recomputed the selection-to-level displacement of the three formation members from both frozen S18 records and compared it with the independent verifier threshold."
    ],
    "inspected": [
      "The enrolled mission, developer report, foreground transcript guide, prior findings ledger, AGENTS.md, CLAUDE.md, validation policy, native contract and reservation rules.",
      "The repair from 7f4bd918d7eade1d7f50d8b2cced4b2f9d2d2593 through the candidate, including the harness price rules, tests, gate contracts, expanded transfer exports, qualification records and handoff.",
      "Frozen coverage and retained failures across ordinary controls, spell-enabled play, both combat modes and stacks, formation, gamepad, passage, surface and volume effects, continuity, practice and performance.",
      "The relevant earlier scenario records and adjacent implementations for combat height and auto-use, direct and injected input, damage and recovery, course counters, save restoration, formation verification, observer lifetimes and release timing."
    ],
    "limitations": [
      "The review was read-only. I did not execute builds, game sessions, installation workflows or native gates.",
      "The foreground developer session's full transcript is withheld. Native verification relies on the committed sanitized records and receipts. Private traces, archives, protected inventories and clips were unavailable for independent inspection.",
      "Several sanitized records retain verdicts and checks without their detailed scenario data. They establish the reported check result but cannot independently establish every claimed cause.",
      "Physical controls, appearance and subjective playability remain unverified. The existing version conflict and withheld integration status remain explicit."
    ],
    "required_gaps": [
      "Correct the unsupported high-altitude Acid Splash attribution and the knockout course-drop account.",
      "Reconcile pending-release timing and the limits of the disabled ownership observation.",
      "Report the independent formation verifier rejection and distinguish observed input and failure causes from broader scenario labels.",
      "Reconcile the additional launches of exhausted cells with the mission's attempt restrictions."
    ],
    "source_inspection_only": [
      "Traced the sharp-turn price assertion through PlaytestOrdersScenario, PriceRules and the two FlightLab gate contracts.",
      "Traced FlightController release retries through FlightApi.Tick and FlightHost.Update, and inspected the AreaWatcher and FlyDescent subscription and removal paths.",
      "Compared the combat, lifecycle, crossing, formation and direct-control harness implementations with their exported checks and observations. These source inspections do not independently establish engine behavior."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The revised checklist correctly separates grounded takeoff from planning and gives an achievable climb sequence. It then says Acid Splash still connects at 5.5 m and was checked at 5 m in s19-height-open. That scenario explicitly clears the flyer's auto-use ability. Both frozen high cells use StandardFlail at 5 m and record zero casts. The recorded in-range Acid Splash casts occur at 0.5 m in s19-combat-open.",
      "basis": {
        "consequence": "The player is given a purportedly verified combat expectation that the cited scenario never exercised. An unexpected high-altitude result could be misclassified as a regression against a nonexistent control.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 159-160. CombatNextScenario.cs lines 251-254 and 277-285 disable auto-use and set the height directly. Records 153153Z and 153617Z have cells.high.heightBefore 5, defaultAbility null and casts 0. Records 145529Z and 150446Z have AcidSplash, heightAtAct 0.5 and casts 1. Both combat practice rehearsals record zero casts.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The original checklist finding requires the staged combat instructions to match the actual controls and observations. The repaired height sequence is achievable, but its accompanying claim about what the harness checked remains incorrect.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "K3 requires accurate expected observations in the private playtest, and K2 requires the cited native evidence to support the stated action.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Distinguish the 5 m melee and threat control, the observed low-altitude spell cast and the proposed high-altitude player experiment.",
      "id": "R1-F13",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 160
      },
      "priority": "P2",
      "requested_correction": "Remove the unsupported attribution to s19-height-open. Describe the 5.5 m spell click as an observation for the player to make, and identify precisely what the existing spell and height controls demonstrated. Retain the corrected takeoff sequence and Fly recipient instructions.",
      "requested_evidence": "A reconciled walkthrough citing the existing high-cell and in-range cast records, with high-altitude Acid Splash explicitly unverified unless an existing matching record establishes it.",
      "title": "The combat checklist still attributes a high-altitude spell cast to a melee-only control",
      "trigger": "Follow the combat practice instructions at 5.5 m or use their cited 5 m control to interpret the resulting Acid Splash action."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The recovered save measurements are present. The new knockout account nevertheless says the combat hit dropped the course and interrupted its walk. All four relevant combat cells have null steps at the event, firing and decisive hit, droppedDelta 0 and completedDelta 0. The quoted dropped stage and walk result repeat the immediately preceding out-of-combat cell, which actually recorded droppedDelta 1. The combat damage was generated by scripted RuleDealDamage calls. Ownership was sampled later, and combat was already false in the post-hit observation.",
      "basis": {
        "consequence": "The handoff implies that knockout safely terminated an active course when that behavior was never observed. It obscures the unresolved interaction between incapacitation, retained flight ownership, combat ending and recovery.",
        "evidence": "Records 083142Z, 083450Z, 185933Z and 190242Z. In 185933Z-s17-lifecycle.json lines 295-397, the preceding walk and combat row both say Interrupt 7.35 m, while their drop deltas are 1 and 0 respectively. The corresponding frozen provider rows repeat Interrupt 7.43 m. QualifyLifecycleScenario.cs lines 109-140, 202-220 and 266-314 distinguish the counters, hit and later samples. FlightAim.cs lines 3850-3887 and 3948 expose the retained last-stage and walk-result fields.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original continuity finding explicitly requires an accurate knockout, ownership and recovery timeline. The expanded exports resolve the save-measurement portion and expose the mistaken attribution in the revised timeline.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 and acceptance items 2-4 require the actual observed outcome and the remaining recovery risk to be reported without turning a missed prerequisite into a successful interruption.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Report the scripted knockout, missing walk prerequisite, zero new course drops, later ownership and bounded failed recovery as separate observations. Leave at-hit altitude, interruption of an active course and subsequent recovery unconfirmed.",
      "id": "R1-F7",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 348
      },
      "priority": "P1",
      "requested_correction": "Remove the claim that the combat knockout dropped the course. Identify the retained status fields and the scripted damage mechanism. Preserve the observed -2 HP, later ownership and six-second non-recovery. Make the proposed grounded comparison cover combat ending, revival and the first legal action, since combat can already have ended at the later sample.",
      "requested_evidence": "An accurate account of the existing four lifecycle records, with the two adjacent cells and their deltas distinguished. Keep the airborne death and recovery cases open and describe the discriminating next probe without repeating the exhausted setup.",
      "title": "The knockout account attributes the preceding walk's interruption to the combat hit",
      "trigger": "Assess whether an incapacitated flyer automatically abandons an active course and can subsequently recover."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The inventory now includes both missing listeners. Its pending-release paragraph says the flyer had landed before disable and later release retries run outside the controller marker. The probe records a pending landing at 2 m, waits two seconds, disables Flight, waits another two seconds and only then samples zero ownership. FlightHost.Update starts the controller marker before Tick, which calls Controller.Tick and retries releasing records inside that marker.",
      "basis": {
        "consequence": "The performance account assigns release work to the wrong timing boundary and implies an observed pre-disable landing. This can mislead diagnosis of residual work during a disabled transition.",
        "evidence": "README.md lines 185-206. QualifyCostScenario.cs lines 183-204 and records 171849Z and 172052Z show the pending landing and delayed disabledOwned sample. FlightApi.cs lines 1942-1957 and 2095-2115 enclose Tick in the controller marker. FlightController.cs lines 979-1000 retry pending releases through TickRecords.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original residual-work finding requires distinguishing measured zero ownership from pending releases and identifying which work is timed. The new listener rows satisfy the subscription portion, while the new release account still misstates that distinction.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 expressly requires an accurate account of persistent observers and residual work after disable. The incorrect timer attribution directly affects that account.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Describe the actual sample times and marker boundaries. Distinguish untimed disable and host cleanup from controller release retries that occur within the marker.",
      "id": "R1-F9",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 204
      },
      "priority": "P2",
      "requested_correction": "Keep the repaired observer inventory and measured idle figures. State that ownership was zero at the post-disable sample, leave the completion time of the preceding landing unknown, and place controller-driven retry work inside its marker. Identify the transition itself and the host cleanup outside the marker separately.",
      "requested_evidence": "A source-linked reconciliation of the two existing cost records with QualifyCostScenario, FlightHost.Update and FlightController.TickRecords. No additional timing threshold or native run is needed.",
      "title": "The disabled-work account places release retries outside their actual timer",
      "trigger": "Disable Flight while a landing or release may still be pending and use the performance report to interpret the subsequent controller cost."
    },
    {
      "acceptance_ids": [
        "K2",
        "K3"
      ],
      "actual": "The new coverage table promises to name failing cells but lists only off, off-held, on and on-held for S18 formation. Both frozen verdicts additionally reject Formation take: stationary member, even though the harness's formation-take check passes. The table also attributes height keys to s15-direct-open, whose vertical path uses injected Ctrl samples and direct altitude commands, and attributes the frozen chandelier failure to a missing preview even though the exported records contain only the composite refusal check.",
      "basis": {
        "consequence": "The owner cannot distinguish the independently rejected mixed-selection behavior from a harness pass, or determine which input and refusal observations the frozen records actually establish.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 196-207 and 224. Records 183857Z and 184237Z contain the additional verifier problem and a passing formation-take harness check. The recipient and walker moved approximately 0.080/0.064 m on Flight alone and 0/0 m with Call of the Wild between selected and level. FlightLab.Common.ps1 lines 4645-4694 and 8424-8426 require more than 0.2 m. FormationTake.cs lines 168-174 use a narrower harness assertion. DirectFlightScenario.cs lines 185 and 283 and DirectVerticalScenario.cs lines 218-234 and 278 show the input paths. Records 181309Z and 181403Z have null record data, and Crossing.cs lines 180-207 combines several refusal conditions.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The round-four repair introduced the frozen-product coverage table and its claims about the new runs. The product identity gap is repaired, but the new table omits a verifier rejection and overstates the specificity of its observations.",
        "reference": "file:docs/PLAYTEST-CANDIDATE.md",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires separation of verifier, harness assertion and observed outcome, accurate input provenance and retained failures per stack.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Report both the harness and independent verifier results for the formation take. Attribute each input to the scenario that exercised it and restrict asserted failure causes to observations available for that run.",
      "id": "R4-F1",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 224
      },
      "priority": "P1",
      "requested_correction": "Reconcile the new coverage rows with verdict.problems as well as checks. Explicitly retain the S18 take verifier failure on both stacks, distinguish it from S22's separate take history, and correct the direct-control and chandelier descriptions. Identify injected key evidence from the appropriate existing scenarios. Recover existing sanitized refusal details if available or leave the frozen cause unconfirmed.",
      "requested_evidence": "A corrected per-stack map identifying the formation-trail threshold failure alongside the passing harness assertion, accurate input provenance, and either the existing detailed crossing observations or a statement limited to the composite refusal failure. Preserve all original verdicts.",
      "title": "The frozen coverage table omits a formation verifier rejection and overstates scenario observations",
      "trigger": "Use the new coverage table to assess mixed selection, keyboard delivery or the cause of the chandelier refusal failure."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The handoff says both chandelier attempts were used and identifies a three-second logged probe as the next materially different setup. The new ledger nevertheless records another launch on each stack using the existing 0.9-second refusal observation. The unchanged controller-passage setup also ran again after matching failures in final-1 and final-r2. The report describes another battery on the new product but provides no case-specific discriminating difference for these blocked cells or disposition of the extra attempts.",
      "basis": {
        "consequence": "The owner cannot audit compliance with the two-attempt limit or tell which observations are eligible for qualification. Reclassifying every battery as a fresh attempt count would allow an intermittent pass to displace an exhausted result.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 192-207, 229, 363-368, 428-429 and 441-446. LEDGER.md lines 414-415 and 424-425 add 181309Z, 181403Z, 185136Z and 185304Z. Earlier crossing runs are 081708Z, 081759Z, 094018Z and 094110Z. Earlier controller-passage runs are 20261230T194914Z, 195041Z and 20261231T073940Z, 074106Z. All six controller records show one committed order, stage done and throughDoorway false. Crossing.cs is unchanged from abe095b9 to 2436054c. The intervening product change concerns a held Land or Confirm panel press. The S17 evidence precedent at FREEZE-2.md lines 1283 and 1293 retains an excess attempt as diagnostic only.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The newly submitted frozen-product coverage records additional launches of cells already described as exhausted or identically blocked. The mission requires a recorded discriminating difference for a materially new setup even when qualifying a successor product.",
        "reference": "mission,exit:2,evidence:source:docs/PLAYTEST-CANDIDATE.md:190-254",
        "related_to": []
      },
      "blocking_rationale": "Acceptance item 3 expressly preserves the two-attempt rule. R3-F1 also requested the smallest permitted frozen-product journeys while preserving exhausted-attempt restrictions. A changed DLL identity alone does not explain how these particular blocked prerequisites changed.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Provide an auditable per-cell disposition of attempts across blocks and identify any materially different setup before treating a further run as eligible qualification evidence. Separate no-result launches from completed failed attempts.",
      "id": "R4-F2",
      "location": {
        "file": "docs/evidence/final/LEDGER.md",
        "line": 414
      },
      "priority": "P1",
      "requested_correction": "Reconcile the repeated blocked cells against their earlier attempts and the two-attempt rule. Cite the actual recorded discriminating difference where one exists. Otherwise disclose the excess attempts, preserve them as diagnostic observations, keep the affected qualification cells open and correct the blanket attempt-compliance statement. Do not launch the same setups again.",
      "requested_evidence": "An attempt history connecting the relevant run IDs, affected prerequisites, actual setup differences and qualification eligibility on each stack, including the chandelier and controller-passage examples. Existing records are sufficient to document a deviation honestly.",
      "title": "The new battery repeats exhausted setups without reconciling the attempt allowance",
      "trigger": "Count qualification attempts for the chandelier crossing and controller passage across the earlier FINAL blocks and final-r4b."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "The grounded Page Up instruction, achievable 0.5-to-5.5 m sequence and grounded caster versus airborne recipient are corrected. The revised combat instruction still claims a high-altitude Acid Splash observation from a scenario that clears auto-use and records zero casts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "Both orders contracts now require the price check. The recorded balances, quote, movement, one roll and one log support the measured bends. The new offline tests reject the previously identified missing-fee and quote-versus-debit failures. Frozen runs 154105Z, 154322Z, 192824Z and 193043Z pass the price assertion. The failed turn, unchanged balances, legal straight retry and separate real-time lockout failure remain visible."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The recovered walking-reader, Mass Fly, motion-refusal and previous-slot measurements resolve the export gaps. The combat knockout and six-second recovery limitation are now acknowledged. The revised account still attributes an earlier walk's retained result to a combat cell with zero new drops and no observed walk at the hit."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The AreaWatcher and FlyDescent subscriptions, lifetimes and guards are now correctly inventoried. The pending-release explanation still contradicts the measured sample sequence and the controller marker's actual scope."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R3-F1",
      "rationale": "The required journey families now have records on frozen DLL f582c0f5 across both stacks, with the earlier 8adb27a0 product separated as history. The additional records include actual movement, casts, threat, input, environmental, continuity and cost observations. The remaining reporting and attempt-accounting problems are separately identified in R4-F1 and R4-F2."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-final-20261230212033-4e06-r04-eb1cfb",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The product remains frozen at f582c0f5, with the released 0.1.6 fallback preserved and composite qualification withheld. The repair adds substantial two-stack evidence, auditable save follow-ups, a gated sharp-turn debit comparison and negative controls, and a more complete disabled-work inventory. The recorded native failures remain material limitations on party play.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether integration of the parked drafts is acceptable and resolve the inherited version conflict before any installation or distribution.",
      "Judge physical input delivery, visual appearance and subjective usability on the isolated practice fixture.",
      "Decide the intended behavior of an unconscious airborne character and the eventual play-or-hold disposition.",
      "Any release decision remains exclusively with the owner."
    ],
    "scope_reviewed": "Reviewed the complete final mission through the round-four repair and five pending findings. Inspected adjacent pricing and resource accounting, keyboard and pointer delivery, combat auto-use and threat, formation harness and verifier paths, passage refusal, lifecycle damage and course counters, save transfer and recovery, disabled host work and observer lifetimes. Checked the frozen coverage map, historical distinctions, attempt ledger, restoration receipts and exact-candidate offline gate.",
    "unresolved_questions": [
      "The mixed-party formation failures, controller passage, obstructed approach, arch-turn intermittence and real-time sharp-turn retry remain open. The frozen sharp-turn records show no commit or roll after the round completed, which does not establish free movement.",
      "Airborne death and subsequent recovery, cold Overland Flight restoration and actual campaign-cutscene behavior remain unqualified.",
      "The price assertion establishes a minimum fee and agreement between the quote and debit. It does not independently exclude an identical overcharge in both readings. The recorded single-bend prices themselves match the expected 5 ft fee.",
      "The evidence README still labels the FINAL review as round one and describes all successors of e1ee6e88 as document-only, although the later harness, verifier and test changes are separately recorded."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
