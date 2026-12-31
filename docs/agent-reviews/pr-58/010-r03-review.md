<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r03-review part=1/1 sha256=c89579975304df07e115fce07b1788601db901c2bd06450b1db4f7157474bb7d -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `7f4bd918d7`

**Decision:** `changes_required` — The held-panel repair works in the supplied native controls, and the exact-commit offline gate passed. Final qualification remains incomplete. Most journey results belong to the earlier DLL, the sharp-turn gate does not verify the price, and the handoff leaves material continuity, observer and practice discrepancies unresolved.

Continuation for Claude

Preserve the verified interruption repair and the existing failure history. Establish the smallest permitted set of required journeys on the frozen product across both stacks, keeping older results explicitly historical. Add a discriminating price check and recover the missing sanitized save observations from existing records where possible. Reconcile the observed unconscious, still-owned character with the lifecycle disposition and design the next probe around the actual combat and recovery prerequisites. Complete the disabled-observer account and correct the practice steps to identify achievable heights and the right spell recipient.

Respect R29(b), Q4(b), the two-attempt and no-result rules, protected preflight, isolated fixture and reservation. Do not repeat exhausted trials, relax tolerances, manufacture missing measurements or treat an unobserved prerequisite as a pass. Where a required observation genuinely remains unavailable, state the precise impediment, risk and smallest lawful next probe. Keep the composite withheld and preserve the released fallback. No integration, installation or release action is authorized by this review.

#### Findings

**R3-F1** · P1 · evidence_gap · blocks readiness — The repaired DLL lacks the required frozen-candidate journey coverage
- Location: `docs/PLAYTEST-CANDIDATE.md:191`; acceptance: K2
- Basis: `regression` — file:docs/PLAYTEST-CANDIDATE.md; origin: repair_regression (Round two's journey battery matched its selected product. The round-three repair changes the product identity and the handoff's selected binary, leaving the mandatory frozen-candidate coverage behind on the previous DLL.)
- Consequence: The owner cannot establish that the frozen product preserves the required ordinary movement, combat, input, environment and performance behavior across both stacks. The preceding product demonstrably differs in command interruption behavior.
- Evidence: The repair changes FlightAim.FlightWorkOnList and FlightPanel.HoldsOrderPress. The previous handoff selected 8adb27a0. PLAYTEST-CANDIDATE.md lines 15 and 189-251 now select f582c0f5 while retaining the previous product's battery. The only matching records are final-r3b and final-k3e, including 132306Z and 132948Z with end.casts zero.
- Trigger: Use the coverage table to decide whether the selected f582c0f5 product has completed K2.
- Expected: Bind the required end-to-end journeys to the selected frozen product, including ordinary controls, representative spell play, both combat modes and both supported stacks.
- Actual: The handoff changes the candidate to f582c0f5. Its 12 native records comprise four interruption and lock runs and eight practice or writer runs. The coverage table explicitly attributes the broader journey battery to 8adb27a0. The new combat rehearsals record zero casts, and the hands-off practices establish setup and calm completion only.
- Why it blocks / does not: K2 explicitly requires the party journeys on the frozen candidate and permits reuse only under the exact-identity rules. Accurate disclosure of the mismatch preserves the evidence history but does not complete that requirement.
- Requested correction: Separate historical coverage from qualification of the selected product. Use the smallest permitted set of guarded journeys that covers the mission on the frozen identity. Keep genuinely unavailable cells open with their impediments and next probes. A blanket repetition of the previous battery is unnecessary.
- Requested evidence: An identity-bound coverage map and corresponding guarded records for the required journeys on both stacks, with actual actions and outcomes, retained failures, restoration and reservation release. Preserve exhausted-attempt restrictions.

**R1-F6** · P1 · evidence_gap · blocks readiness — The sharp-turn gate still accepts an incorrect price
- Location: `tools/RuntimeHarness/PlaytestOrdersScenario.cs:455`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The original finding required a script-gated risky-turn price and a successful retry. The retry and numerical observations are now supplied, while the original price-verification obligation remains.)
- Consequence: An order charged only its approximately 2 m horizontal travel, omitting the 1.524 m turn fee, could still pass the claimed price check.
- Evidence: 080115Z and 080333Z now expose drawnCost and spent. PlaytestOrdersScenario.cs lines 127-133, 378-383, 421 and 453-455 record the readings and use a positive-spend threshold. FlightLab.Common.ps1 lines 7268-7273 require the named check without a separate price comparison.
- Trigger: Run the bend check with a successful, logged turn whose debit omits the sharp-turn fee.
- Expected: Verify the required sharp-turn price against the displayed quote and measured resource change, with an assertion that rejects a missing fee or incorrect debit.
- Actual: The recovered records show the 3.524 m quote and debits within 0.04 m of it on both stacks. They also demonstrate a refused repeat followed by a valid straight order. The bend assertion still accepts any spend above 0.05 m with sufficient movement, one roll and one log. It never compares the debit with the quote or required sharp-turn fee. The exported rows contain the computed difference without both underlying balances.
- Why it blocks / does not: K2 requires a script-gated exact-identity check for each claimed price and the acceptance instructions require before-and-after resource observations.
- Requested correction: Apply the existing price rules and tolerances in a gate or identity-bound replay. Preserve the recovered forced-die and injected-pointer observations, the successful retry and the separate real-time lockout failure.
- Requested evidence: Per-stack actor and turn, before and after balance, quote, expected fee, debit, roll and log, plus a negative control in which a missing fee or wrong debit fails verification. Recover existing evidence wherever possible.

**R1-F7** · P1 · evidence_gap · blocks readiness — Continuity evidence omits post-load measurements and understates the observed knockout
- Location: `docs/PLAYTEST-CANDIDATE.md:275`; acceptance: K2
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The original finding covers auditable serialized-state claims, first subsequent legal actions, previous-slot preservation and the disposition of death or recovery. The recovered evidence resolves the archive-link portion and exposes remaining gaps in the same obligation.)
- Consequence: The handoff understates a credible continuity risk and directs the next investigation toward a condition previously unable to produce a knockout. Readers also cannot audit all claimed post-load actions and preservation checks.
- Evidence: 083142Z and 083450Z unconsciousInCombat record inCombatAtDecisiveHit true, stepAtDecisiveHit null, HP -2, knockedOut true, airborne true, recovered false, damageAfter 0 and canMoveAfter false. QualifyLifecycleScenario.cs lines 125-137 and 202-220 establish the sampling sequence. Both out-of-combat controls remain at 1 HP. Readers 105432Z and 105639Z omit trial.restored, newMove and takeoff from SaveTrialsS20.cs lines 118-138. Mass Fly readers 084429Z and 084702Z omit trial.moves. The slot and motion exports omit the detailed refusal probes.
- Trigger: Assess grounded recovery or read the save and lifecycle matrix to decide how an unconscious flyer and restored party behave.
- Expected: Preserve the successful archive bindings and expose the relevant restored state, subsequent action and previous-slot observations. Distinguish the missed walking prerequisite from the observed knockout and post-hit ownership. Give a viable next probe for the unresolved airborne and recovery behavior.
- Actual: The archive bindings are now auditable. Several exports still omit the scenario's measured follow-up actions or previous-slot checks. More importantly, both lifecycle records show an actual in-combat knockout, Flight still reporting ownership after the hit, and no recovery within six seconds after damage was cleared. The handoff treats knockout as unobserved and proposes an out-of-combat hit despite the recorded one-HP floor. The missing walking prerequisite prevents the walk assertion from passing but does not erase those diagnostic observations.
- Why it blocks / does not: Continuity, recovery and save evidence are explicit K2 requirements. The current record cannot establish the character's altitude at the decisive hit or explain the subsequent retained ownership and failed recovery.
- Requested correction: Recover the missing sanitized trial measurements where available and narrow any remaining claims. Document the actual knockout, ownership and recovery timeline without inferring an unmeasured at-hit altitude or permanent failure. Account for the observed HP floor when specifying a materially different lawful probe, with a grounded comparison where feasible. Keep the failed prerequisites and Overland gap visible.
- Requested evidence: Relevant first-action and slot-preservation measurements from the existing guarded chains. For knockout, an accurate disposition of both traces and a discriminating observation or concrete next probe covering at-hit ownership, release or persistence, recovery and the next legal action. Do not repeat indeterminate writes or exhausted setups.

**R1-F9** · P2 · evidence_gap · blocks readiness — The disabled-work inventory still omits two persistent event listeners
- Location: `docs/evidence/final/README.md:185`; acceptance: K2
- Basis: `required_evidence` — mission,exit:2; origin: first_review (The existing finding explicitly required the persistent observers, lifetimes and residual work. The correction accounts for the damage observers and host work while leaving these other global subscriptions undocumented.)
- Consequence: The residual-work inventory overlooks event paths that can still run during disabled play, including area transitions, despite their absence from the idle timing window.
- Evidence: Main.cs lines 50, 239-243 and 278-312 install the listeners and distinguish disable from unload. FlyDescent.cs lines 57-67, 102-113 and 177-180 show the buff-removal guard. FlightApi.cs lines 2010-2044 reset flight state, cancel work, attempt releases and record area-unload diagnostics independently of the controller marker.
- Trigger: Disable Flight after enabling it, then remove a buff, enter combat, change combat mode or unload the area.
- Expected: Account for the persistent area, combat-mode and buff-removal listeners, their disabled guards, and any work they can perform outside the measured idle controller call.
- Actual: The revised report correctly scopes the controller measurement, host calls and damage observers. It still omits the EventBus subscriptions for AreaWatcher and FlyDescent. Both remain installed after the mod switch is turned off. AreaWatcher can invoke combat, mode and scene handlers, including substantive unload cleanup, without an Active guard. FlyDescent's removal callback checks Active.
- Why it blocks / does not: K2 expressly requires recording persistent observers and residual work after disable. The omitted subscriptions have different guards and meaningful event behavior.
- Requested correction: Add the missing listeners to the source-linked inventory. Distinguish zero ownership in the measured window from possible pending releases and identify the untimed transition and callback work.
- Requested evidence: A reconciled account of the EventBus subscriptions, disable and unload lifetimes, and guards alongside the existing measurements. No additional timing threshold or exhaustive Harmony patch census is needed.

**R1-F13** · P2 · defect · blocks readiness — The practice checklist still describes unavailable actions and the wrong spell recipient
- Location: `docs/PLAYTEST-CANDIDATE.md:159`; acceptance: K3
- Basis: `requirement` — mission,exit:1; origin: first_review (The existing checklist finding requires achievable observations matched to the staged controls and actual character. The corrected approach instructions satisfy part of that obligation but the height and recipient instructions still do not.)
- Consequence: A player following the instructions can miss the promised preview, fail to reproduce the stated combat height or inspect the wrong party member during restoration and expiry.
- Evidence: PLAYTEST-CANDIDATE.md lines 142, 159-160, 175 and 178. FlightInput.cs lines 37-46 and FlightAim.cs line 1179 consume the grounded takeoff edge. Core/FlightControls.cs lines 325-334 and FlightDefaults.cs give 0.5 m takeoff and 1 m increments. CombatNextScenario.cs uses TrySetAltitude for the 5 m control. In 133752Z and 134457Z trial.first is the airborne recipient 6d7ff5bd, while the effect caster matches grounded trial.third, 0182c97d or 800949cb.
- Trigger: Follow the Aisle setup, repeatedly press Page Up in the default combat practice, or look for the caster hovering in the cold Fly session.
- Expected: Describe grounded takeoff separately from an airborne preview, give a reachable player-controlled height sequence, and identify the actual restored Fly recipient and caster.
- Actual: The revised checklist fixes the exploration price and airborne approach prerequisites. It still promises a height preview on the first grounded Page Up, directs the combat player to reach 5 m using 1 m Page Up steps from 0.5 m, and identifies the airborne recipient in the cold Fly practice as the caster. In both cold records the caster is a different grounded character.
- Why it blocks / does not: K3 requires a usable private playtest with accurate expected observations. The remaining discrepancies affect directly instructed player actions.
- Requested correction: Correct the Aisle Page Up sequence, distinguish the harness's 5 m control from a height reachable by the documented player inputs, and refer to the airborne main character as Fly's recipient in the cold practice.
- Requested evidence: A walkthrough reconciled with the direct-key and destination paths, combat fixture and both practice snapshots. Keep human delivery and subjective appearance explicitly untested.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The builds table now distinguishes the 94a37907 prototype, intervening S28 changes, actual 2c05d55b merge parent and corresponding product identities. Git ancestry and the release record support the corrected fallback tag and hash. Selection remains withheld.
- **R1-F10** — `fix_verified` — The reproduction correctly identifies different starting positions and routes. The two traces support the reported off-side and on-side differences. The fixed-start comparison preserves floor and clearance checks and leaves causation open.
- **R1-F12** — `fix_verified` — The external gate-e1ee6e8.txt path satisfies the clean-checkout and commit-derived filename requirements. The recipe includes stack-specific preflights and the writer binding. The recorded dry run and practice receipts support the corrected sequence.
- **R1-F13** — `fix_rejected` — The exploration price promise is removed and the approach test now requires flight, distance and remaining movement. The grounded preview, 5 m key sequence and cold-practice recipient still disagree with the staged behavior.
- **R1-F3** — `fix_verified` — The new scoped held-press check covers the actual Land and Lower paths missed previously. Both old-product pointer controls fail as predicted and both repaired stacks accept the empty interruption while retaining Stop refusal. Keyboard, displayed-climb and control-lock controls remain intact. The climb panel control uses direct invocation, while the discriminating held Confirm and Land cases use Unity pointer events.
- **R1-F6** — `fix_rejected` — The newly exported readings establish plausible actual charges, forced outcomes, one log and a valid straight retry after refusal on both stacks. The acceptance assertion still cannot detect an omitted turn fee, and the underlying before-and-after balances remain absent.
- **R1-F7** — `fix_rejected` — The writer bindings, archive digests, learned and airborne source records, provider-retained chain and Overland disposition substantially improve the evidence. Several claimed subsequent actions remain unexported. Both lifecycle records contain a knockout with subsequent ownership and failed recovery that the handoff does not account for.
- **R1-F8** — `fix_verified` — The revised instructions cover stationary refusal conditions, pending release, grounded-walk restrictions, defining-provider dependencies and disposable-profile use. The 095904Z to 100028Z to 100135Z chain confirms Flight removal and return with Call of the Wild retained.
- **R1-F9** — `fix_rejected` — The corrected timing scope, untimed host calls, damage observers and turn handling are supported. AreaWatcher and FlyDescent remain subscribed after disabling and are missing from the residual-work account.

#### Evidence assessment

- **Inspected:** Controller mission, developer report, foreground transcript guidance, gate artifacts, pending and resolved findings ledger, AGENTS.md, CLAUDE.md and applicable validation and native-contract guidance.; Round-two-to-H repair diff, Git ancestry, release and fallback references, selected wider feature history, evidence README, receipts, ledger and changed native records.; Product interruption hooks and panel approval state, harness pointer and lock scenarios, native gate assertions, save-transfer and lifecycle scenarios, performance observers, and player-facing practice and recovery guidance.
- **Executed verification:** Confirmed the controller's clean exact-commit scripts/Test.ps1 receipt for 7f4bd918, exit 0, with 961 behavior tests, 7 build tests and 123 runtime-lab tests. Recomputed the recorded log SHA-256 and matched d438e7b9cf1f65e17086028f6cfc72d575e9723808988fdad1c62283cc429575.; Matched the gate's product SHA-256 f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 to the 12 final-r3b and final-k3e native records. Verified that e1ee6e88 and H differ only in documentation and evidence.; Compared both stacks' old held-pointer failures at 124011Z and 124300Z with repaired runs 125149Z and 125437Z and lock controls 125746Z and 125900Z. Confirmed the recorded Lower and Land outcomes, preserved Stop refusal and subsequent legal climb.; Checked the eight final-k3e practice and writer records, including the two cold Fly restores, against the documented setup and identities. Inspected the recorded six successful no-launch practice preflights.; Examined the 299 sanitized native records and their safety fields. All 39 reader transfer links matched their successful writers' archive hashes, reader input hashes, build, harness, fixture and stack. The ledger separately retains prelaunch refusals and the no-result attempt.; Inspected the per-stack sharp-turn, recovery, lifecycle, formation and cost measurements, including failing and unshown cells. These are earlier-product observations.
- **Source inspection only:** Scoped command-list matching, prediction-list handling, genuine interruption handling and the absence of additional predicate execution.; The sharp-turn assertion's acceptance conditions, save trial fields omitted by the export, and the lifecycle sampling times.; Event subscription lifetimes, disabled guards and area-unload work outside the controller timing marker.; Grounded Page Up handling, destination preview admission, direct altitude increments and the distinction between the combat harness's altitude setter and player controls.
- **Required gaps:** Frozen-product K2 journey coverage beyond interruption controls and practice setup.; A script-gated comparison of sharp-turn quote, required fee and actual debit.; Complete subsequent-action and slot-preservation evidence for the claimed save chains, and an accurate disposition of the observed knockout and recovery failure.; Persistent area, combat-mode and buff-removal observers in the disabled-work account.; Achievable practice instructions for the initial Page Up action, combat height and cold-restored Fly recipient.
- **Limitations:** This was a read-only review. I did not execute builds, launch the game, inspect the live installation, access the network or modify the snapshot.; Native conclusions rely on supplied sanitized records and receipts. The foreground transcript points to those receipts. Private raw traces, saves, captures and the actual transferred archives were unavailable for independent inspection.; The pointer tests use injected Unity events. Physical controls, subjective appearance and owner play were not observed.; The broad round-two battery uses product 8adb27a0. Its results establish historical behavior and cannot independently establish the repaired product's full qualification.

#### Summary

- **Delivered behavior:** The repaired product preserves held Lower and Land approvals across empty AI interruptions while retaining genuine Stop and control-loss cancellation. The release provenance, save guidance, practice preflight and formation comparison are materially improved. The exact offline gate passed. The experimental composite remains withheld, with the released 0.1.6 retained as fallback.
- **Scope reviewed:** Reviewed the round-three product, harness, verifier, evidence and documentation changes against all nine pending findings. Adjacent paths included FlightAim command epochs and interruption filters, FlightPanel pointer lifetime, FlightPilot confirmation, keyboard and destination admission, combat approach and altitude controls, save writers and readers, removal and return, lifecycle damage and recovery, formation route sequencing, host timing, EventBus subscriptions, unload handling and protected practice preflight. Wider history was used to reconcile the selected binary with the earlier journey battery and integration graph.
- **Pending later-phase work:** none
- **Unresolved questions:** The decisive hit's airborne state, reason for retained ownership and cause of failed recovery remain undetermined.; Overland Flight save and restore, the formation failure's isolated cause and other explicitly unshown historical cells remain open.; Minor documentation discrepancies remain in the draft graph's latest-review row, the reported upper range of the formation passing routes and which identity fields appear in preflight versus the guarded run summary.
- **Remaining owner review:** Whether the parked predecessor drafts may be integrated and how to resolve the inherited 0.1.5 versus 0.1.6 version conflict.; Hands-on usability, physical controller delivery, visual appearance and subjective playtest judgment.; Any future packaging or release decision after qualification. No release is requested or approved here.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2cc6b-56ae-7590-a361-2693f2ad0720`, duration 826.7s, response sha256 `4837f9c2e353f7d47012439e6f2df5c77b347c5021c84f96160d196db0690632`, request `kingmaker-flight-claude-flight-final-20261230212033-4e06-r03-40044d`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "7f4bd918d7eade1d7f50d8b2cced4b2f9d2d2593",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The held-panel repair works in the supplied native controls, and the exact-commit offline gate passed. Final qualification remains incomplete. Most journey results belong to the earlier DLL, the sharp-turn gate does not verify the price, and the handoff leaves material continuity, observer and practice discrepancies unresolved.\n\nContinuation for Claude\n\nPreserve the verified interruption repair and the existing failure history. Establish the smallest permitted set of required journeys on the frozen product across both stacks, keeping older results explicitly historical. Add a discriminating price check and recover the missing sanitized save observations from existing records where possible. Reconcile the observed unconscious, still-owned character with the lifecycle disposition and design the next probe around the actual combat and recovery prerequisites. Complete the disabled-observer account and correct the practice steps to identify achievable heights and the right spell recipient.\n\nRespect R29(b), Q4(b), the two-attempt and no-result rules, protected preflight, isolated fixture and reservation. Do not repeat exhausted trials, relax tolerances, manufacture missing measurements or treat an unobserved prerequisite as a pass. Where a required observation genuinely remains unavailable, state the precise impediment, risk and smallest lawful next probe. Keep the composite withheld and preserve the released fallback. No integration, installation or release action is authorized by this review.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's clean exact-commit scripts/Test.ps1 receipt for 7f4bd918, exit 0, with 961 behavior tests, 7 build tests and 123 runtime-lab tests. Recomputed the recorded log SHA-256 and matched d438e7b9cf1f65e17086028f6cfc72d575e9723808988fdad1c62283cc429575.",
      "Matched the gate's product SHA-256 f582c0f52c63cc6a17066c583ab781acd73cf0308d381242cbc055c72591daa7 to the 12 final-r3b and final-k3e native records. Verified that e1ee6e88 and H differ only in documentation and evidence.",
      "Compared both stacks' old held-pointer failures at 124011Z and 124300Z with repaired runs 125149Z and 125437Z and lock controls 125746Z and 125900Z. Confirmed the recorded Lower and Land outcomes, preserved Stop refusal and subsequent legal climb.",
      "Checked the eight final-k3e practice and writer records, including the two cold Fly restores, against the documented setup and identities. Inspected the recorded six successful no-launch practice preflights.",
      "Examined the 299 sanitized native records and their safety fields. All 39 reader transfer links matched their successful writers' archive hashes, reader input hashes, build, harness, fixture and stack. The ledger separately retains prelaunch refusals and the no-result attempt.",
      "Inspected the per-stack sharp-turn, recovery, lifecycle, formation and cost measurements, including failing and unshown cells. These are earlier-product observations."
    ],
    "inspected": [
      "Controller mission, developer report, foreground transcript guidance, gate artifacts, pending and resolved findings ledger, AGENTS.md, CLAUDE.md and applicable validation and native-contract guidance.",
      "Round-two-to-H repair diff, Git ancestry, release and fallback references, selected wider feature history, evidence README, receipts, ledger and changed native records.",
      "Product interruption hooks and panel approval state, harness pointer and lock scenarios, native gate assertions, save-transfer and lifecycle scenarios, performance observers, and player-facing practice and recovery guidance."
    ],
    "limitations": [
      "This was a read-only review. I did not execute builds, launch the game, inspect the live installation, access the network or modify the snapshot.",
      "Native conclusions rely on supplied sanitized records and receipts. The foreground transcript points to those receipts. Private raw traces, saves, captures and the actual transferred archives were unavailable for independent inspection.",
      "The pointer tests use injected Unity events. Physical controls, subjective appearance and owner play were not observed.",
      "The broad round-two battery uses product 8adb27a0. Its results establish historical behavior and cannot independently establish the repaired product's full qualification."
    ],
    "required_gaps": [
      "Frozen-product K2 journey coverage beyond interruption controls and practice setup.",
      "A script-gated comparison of sharp-turn quote, required fee and actual debit.",
      "Complete subsequent-action and slot-preservation evidence for the claimed save chains, and an accurate disposition of the observed knockout and recovery failure.",
      "Persistent area, combat-mode and buff-removal observers in the disabled-work account.",
      "Achievable practice instructions for the initial Page Up action, combat height and cold-restored Fly recipient."
    ],
    "source_inspection_only": [
      "Scoped command-list matching, prediction-list handling, genuine interruption handling and the absence of additional predicate execution.",
      "The sharp-turn assertion's acceptance conditions, save trial fields omitted by the export, and the lifecycle sampling times.",
      "Event subscription lifetimes, disabled guards and area-unload work outside the controller timing marker.",
      "Grounded Page Up handling, destination preview admission, direct altitude increments and the distinction between the combat harness's altitude setter and player controls."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The handoff changes the candidate to f582c0f5. Its 12 native records comprise four interruption and lock runs and eight practice or writer runs. The coverage table explicitly attributes the broader journey battery to 8adb27a0. The new combat rehearsals record zero casts, and the hands-off practices establish setup and calm completion only.",
      "basis": {
        "consequence": "The owner cannot establish that the frozen product preserves the required ordinary movement, combat, input, environment and performance behavior across both stacks. The preceding product demonstrably differs in command interruption behavior.",
        "evidence": "The repair changes FlightAim.FlightWorkOnList and FlightPanel.HoldsOrderPress. The previous handoff selected 8adb27a0. PLAYTEST-CANDIDATE.md lines 15 and 189-251 now select f582c0f5 while retaining the previous product's battery. The only matching records are final-r3b and final-k3e, including 132306Z and 132948Z with end.casts zero.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "Round two's journey battery matched its selected product. The round-three repair changes the product identity and the handoff's selected binary, leaving the mandatory frozen-candidate coverage behind on the previous DLL.",
        "reference": "file:docs/PLAYTEST-CANDIDATE.md",
        "related_to": []
      },
      "blocking_rationale": "K2 explicitly requires the party journeys on the frozen candidate and permits reuse only under the exact-identity rules. Accurate disclosure of the mismatch preserves the evidence history but does not complete that requirement.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Bind the required end-to-end journeys to the selected frozen product, including ordinary controls, representative spell play, both combat modes and both supported stacks.",
      "id": "R3-F1",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 191
      },
      "priority": "P1",
      "requested_correction": "Separate historical coverage from qualification of the selected product. Use the smallest permitted set of guarded journeys that covers the mission on the frozen identity. Keep genuinely unavailable cells open with their impediments and next probes. A blanket repetition of the previous battery is unnecessary.",
      "requested_evidence": "An identity-bound coverage map and corresponding guarded records for the required journeys on both stacks, with actual actions and outcomes, retained failures, restoration and reservation release. Preserve exhausted-attempt restrictions.",
      "title": "The repaired DLL lacks the required frozen-candidate journey coverage",
      "trigger": "Use the coverage table to decide whether the selected f582c0f5 product has completed K2."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The recovered records show the 3.524 m quote and debits within 0.04 m of it on both stacks. They also demonstrate a refused repeat followed by a valid straight order. The bend assertion still accepts any spend above 0.05 m with sufficient movement, one roll and one log. It never compares the debit with the quote or required sharp-turn fee. The exported rows contain the computed difference without both underlying balances.",
      "basis": {
        "consequence": "An order charged only its approximately 2 m horizontal travel, omitting the 1.524 m turn fee, could still pass the claimed price check.",
        "evidence": "080115Z and 080333Z now expose drawnCost and spent. PlaytestOrdersScenario.cs lines 127-133, 378-383, 421 and 453-455 record the readings and use a positive-spend threshold. FlightLab.Common.ps1 lines 7268-7273 require the named check without a separate price comparison.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original finding required a script-gated risky-turn price and a successful retry. The retry and numerical observations are now supplied, while the original price-verification obligation remains.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 requires a script-gated exact-identity check for each claimed price and the acceptance instructions require before-and-after resource observations.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Verify the required sharp-turn price against the displayed quote and measured resource change, with an assertion that rejects a missing fee or incorrect debit.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/PlaytestOrdersScenario.cs",
        "line": 455
      },
      "priority": "P1",
      "requested_correction": "Apply the existing price rules and tolerances in a gate or identity-bound replay. Preserve the recovered forced-die and injected-pointer observations, the successful retry and the separate real-time lockout failure.",
      "requested_evidence": "Per-stack actor and turn, before and after balance, quote, expected fee, debit, roll and log, plus a negative control in which a missing fee or wrong debit fails verification. Recover existing evidence wherever possible.",
      "title": "The sharp-turn gate still accepts an incorrect price",
      "trigger": "Run the bend check with a successful, logged turn whose debit omits the sharp-turn fee."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The archive bindings are now auditable. Several exports still omit the scenario's measured follow-up actions or previous-slot checks. More importantly, both lifecycle records show an actual in-combat knockout, Flight still reporting ownership after the hit, and no recovery within six seconds after damage was cleared. The handoff treats knockout as unobserved and proposes an out-of-combat hit despite the recorded one-HP floor. The missing walking prerequisite prevents the walk assertion from passing but does not erase those diagnostic observations.",
      "basis": {
        "consequence": "The handoff understates a credible continuity risk and directs the next investigation toward a condition previously unable to produce a knockout. Readers also cannot audit all claimed post-load actions and preservation checks.",
        "evidence": "083142Z and 083450Z unconsciousInCombat record inCombatAtDecisiveHit true, stepAtDecisiveHit null, HP -2, knockedOut true, airborne true, recovered false, damageAfter 0 and canMoveAfter false. QualifyLifecycleScenario.cs lines 125-137 and 202-220 establish the sampling sequence. Both out-of-combat controls remain at 1 HP. Readers 105432Z and 105639Z omit trial.restored, newMove and takeoff from SaveTrialsS20.cs lines 118-138. Mass Fly readers 084429Z and 084702Z omit trial.moves. The slot and motion exports omit the detailed refusal probes.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The original finding covers auditable serialized-state claims, first subsequent legal actions, previous-slot preservation and the disposition of death or recovery. The recovered evidence resolves the archive-link portion and exposes remaining gaps in the same obligation.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "Continuity, recovery and save evidence are explicit K2 requirements. The current record cannot establish the character's altitude at the decisive hit or explain the subsequent retained ownership and failed recovery.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Preserve the successful archive bindings and expose the relevant restored state, subsequent action and previous-slot observations. Distinguish the missed walking prerequisite from the observed knockout and post-hit ownership. Give a viable next probe for the unresolved airborne and recovery behavior.",
      "id": "R1-F7",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 275
      },
      "priority": "P1",
      "requested_correction": "Recover the missing sanitized trial measurements where available and narrow any remaining claims. Document the actual knockout, ownership and recovery timeline without inferring an unmeasured at-hit altitude or permanent failure. Account for the observed HP floor when specifying a materially different lawful probe, with a grounded comparison where feasible. Keep the failed prerequisites and Overland gap visible.",
      "requested_evidence": "Relevant first-action and slot-preservation measurements from the existing guarded chains. For knockout, an accurate disposition of both traces and a discriminating observation or concrete next probe covering at-hit ownership, release or persistence, recovery and the next legal action. Do not repeat indeterminate writes or exhausted setups.",
      "title": "Continuity evidence omits post-load measurements and understates the observed knockout",
      "trigger": "Assess grounded recovery or read the save and lifecycle matrix to decide how an unconscious flyer and restored party behave."
    },
    {
      "acceptance_ids": [
        "K2"
      ],
      "actual": "The revised report correctly scopes the controller measurement, host calls and damage observers. It still omits the EventBus subscriptions for AreaWatcher and FlyDescent. Both remain installed after the mod switch is turned off. AreaWatcher can invoke combat, mode and scene handlers, including substantive unload cleanup, without an Active guard. FlyDescent's removal callback checks Active.",
      "basis": {
        "consequence": "The residual-work inventory overlooks event paths that can still run during disabled play, including area transitions, despite their absence from the idle timing window.",
        "evidence": "Main.cs lines 50, 239-243 and 278-312 install the listeners and distinguish disable from unload. FlyDescent.cs lines 57-67, 102-113 and 177-180 show the buff-removal guard. FlightApi.cs lines 2010-2044 reset flight state, cancel work, attempt releases and record area-unload diagnostics independently of the controller marker.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The existing finding explicitly required the persistent observers, lifetimes and residual work. The correction accounts for the damage observers and host work while leaving these other global subscriptions undocumented.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "K2 expressly requires recording persistent observers and residual work after disable. The omitted subscriptions have different guards and meaningful event behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Account for the persistent area, combat-mode and buff-removal listeners, their disabled guards, and any work they can perform outside the measured idle controller call.",
      "id": "R1-F9",
      "location": {
        "file": "docs/evidence/final/README.md",
        "line": 185
      },
      "priority": "P2",
      "requested_correction": "Add the missing listeners to the source-linked inventory. Distinguish zero ownership in the measured window from possible pending releases and identify the untimed transition and callback work.",
      "requested_evidence": "A reconciled account of the EventBus subscriptions, disable and unload lifetimes, and guards alongside the existing measurements. No additional timing threshold or exhaustive Harmony patch census is needed.",
      "title": "The disabled-work inventory still omits two persistent event listeners",
      "trigger": "Disable Flight after enabling it, then remove a buff, enter combat, change combat mode or unload the area."
    },
    {
      "acceptance_ids": [
        "K3"
      ],
      "actual": "The revised checklist fixes the exploration price and airborne approach prerequisites. It still promises a height preview on the first grounded Page Up, directs the combat player to reach 5 m using 1 m Page Up steps from 0.5 m, and identifies the airborne recipient in the cold Fly practice as the caster. In both cold records the caster is a different grounded character.",
      "basis": {
        "consequence": "A player following the instructions can miss the promised preview, fail to reproduce the stated combat height or inspect the wrong party member during restoration and expiry.",
        "evidence": "PLAYTEST-CANDIDATE.md lines 142, 159-160, 175 and 178. FlightInput.cs lines 37-46 and FlightAim.cs line 1179 consume the grounded takeoff edge. Core/FlightControls.cs lines 325-334 and FlightDefaults.cs give 0.5 m takeoff and 1 m increments. CombatNextScenario.cs uses TrySetAltitude for the 5 m control. In 133752Z and 134457Z trial.first is the airborne recipient 6d7ff5bd, while the effect caster matches grounded trial.third, 0182c97d or 800949cb.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The existing checklist finding requires achievable observations matched to the staged controls and actual character. The corrected approach instructions satisfy part of that obligation but the height and recipient instructions still do not.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "K3 requires a usable private playtest with accurate expected observations. The remaining discrepancies affect directly instructed player actions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Describe grounded takeoff separately from an airborne preview, give a reachable player-controlled height sequence, and identify the actual restored Fly recipient and caster.",
      "id": "R1-F13",
      "location": {
        "file": "docs/PLAYTEST-CANDIDATE.md",
        "line": 159
      },
      "priority": "P2",
      "requested_correction": "Correct the Aisle Page Up sequence, distinguish the harness's 5 m control from a height reachable by the documented player inputs, and refer to the airborne main character as Fly's recipient in the cold practice.",
      "requested_evidence": "A walkthrough reconciled with the direct-key and destination paths, combat fixture and both practice snapshots. Keep human delivery and subjective appearance explicitly untested.",
      "title": "The practice checklist still describes unavailable actions and the wrong spell recipient",
      "trigger": "Follow the Aisle setup, repeatedly press Page Up in the default combat practice, or look for the caster hovering in the cold Fly session."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The builds table now distinguishes the 94a37907 prototype, intervening S28 changes, actual 2c05d55b merge parent and corresponding product identities. Git ancestry and the release record support the corrected fallback tag and hash. Selection remains withheld."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The reproduction correctly identifies different starting positions and routes. The two traces support the reported off-side and on-side differences. The fixed-start comparison preserves floor and clearance checks and leaves causation open."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F12",
      "rationale": "The external gate-e1ee6e8.txt path satisfies the clean-checkout and commit-derived filename requirements. The recipe includes stack-specific preflights and the writer binding. The recorded dry run and practice receipts support the corrected sequence."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F13",
      "rationale": "The exploration price promise is removed and the approach test now requires flight, distance and remaining movement. The grounded preview, 5 m key sequence and cold-practice recipient still disagree with the staged behavior."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The new scoped held-press check covers the actual Land and Lower paths missed previously. Both old-product pointer controls fail as predicted and both repaired stacks accept the empty interruption while retaining Stop refusal. Keyboard, displayed-climb and control-lock controls remain intact. The climb panel control uses direct invocation, while the discriminating held Confirm and Land cases use Unity pointer events."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F6",
      "rationale": "The newly exported readings establish plausible actual charges, forced outcomes, one log and a valid straight retry after refusal on both stacks. The acceptance assertion still cannot detect an omitted turn fee, and the underlying before-and-after balances remain absent."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The writer bindings, archive digests, learned and airborne source records, provider-retained chain and Overland disposition substantially improve the evidence. Several claimed subsequent actions remain unexported. Both lifecycle records contain a knockout with subsequent ownership and failed recovery that the handoff does not account for."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "The revised instructions cover stationary refusal conditions, pending release, grounded-walk restrictions, defining-provider dependencies and disposable-profile use. The 095904Z to 100028Z to 100135Z chain confirms Flight removal and return with Call of the Wild retained."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The corrected timing scope, untimed host calls, damage observers and turn handling are supported. AreaWatcher and FlyDescent remain subscribed after disabling and are missing from the residual-work account."
    }
  ],
  "request_id": "kingmaker-flight-claude-flight-final-20261230212033-4e06-r03-40044d",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repaired product preserves held Lower and Land approvals across empty AI interruptions while retaining genuine Stop and control-loss cancellation. The release provenance, save guidance, practice preflight and formation comparison are materially improved. The exact offline gate passed. The experimental composite remains withheld, with the released 0.1.6 retained as fallback.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Whether the parked predecessor drafts may be integrated and how to resolve the inherited 0.1.5 versus 0.1.6 version conflict.",
      "Hands-on usability, physical controller delivery, visual appearance and subjective playtest judgment.",
      "Any future packaging or release decision after qualification. No release is requested or approved here."
    ],
    "scope_reviewed": "Reviewed the round-three product, harness, verifier, evidence and documentation changes against all nine pending findings. Adjacent paths included FlightAim command epochs and interruption filters, FlightPanel pointer lifetime, FlightPilot confirmation, keyboard and destination admission, combat approach and altitude controls, save writers and readers, removal and return, lifecycle damage and recovery, formation route sequencing, host timing, EventBus subscriptions, unload handling and protected practice preflight. Wider history was used to reconcile the selected binary with the earlier journey battery and integration graph.",
    "unresolved_questions": [
      "The decisive hit's airborne state, reason for retained ownership and cause of failed recovery remain undetermined.",
      "Overland Flight save and restore, the formation failure's isolated cause and other explicitly unshown historical cells remain open.",
      "Minor documentation discrepancies remain in the draft graph's latest-review row, the reported upper range of the formation passing routes and which identity fields appear in preflight versus the guarded run summary."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
