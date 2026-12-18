<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r01-review part=1/1 sha256=7679ef313b685306b6777d8b949badb49dbf385e96e096637a19aea5b852a865 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `f378e27005`

**Decision:** `changes_required` — The casting evidence supports the main Stage A demonstration, but the unsafe spell remains accessible through normal settings. The inventory, registration boundaries and missing-mod verification also fall short of the enrolled requirements.

## Continuation for Claude

Keep Flight's unsafe Fly registration confined to the isolated lab and correct the recovery instructions. Complete the pre-registration inventory on both stacks, limit registration to the enrolled list and distinguish incompatible existing spells from absent ones. Strengthen the missing-mod observations and native verdicts so that missing evidence, changed character state and altered input archives cannot receive passing credit. Preserve the existing Wings validators, save protections and experimental defaults. Requalify affected cells with fresh matching writers through the established gates and publish sanitized results, including failures. The demonstrated Flight-absent load failure is an allowed Stage A limitation once properly contained and documented. Recipient controls, movement, descent and airborne spell persistence remain assigned to the subsequent drafts.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Confine unsafe Fly registration to the lab and correct recovery guidance
- Location: `src/KingmakerFlight/Main.cs:136`; acceptance: A5, A6
- Basis: `requirement` — mission,exit:1; origin: first_review (The exposure and recovery mismatch are present in the initial candidate.)
- Consequence: An ordinary player can learn the incomplete spell and create a save that the demonstrated removal path cannot load. Following the published recovery advice with default settings still leaves its references unresolved.
- Evidence: Main.cs lines 136–147 save the checkbox. FlySpell.cs lines 145–152 authorize registration from the setting or LabRequested. FlightApi.cs lines 259–262 set the latter unconditionally. STAGE-A.json records the Flight-absent refusal with six ability and four buff references. HarnessMain.cs lines 43–58 explicitly requests registration for the successful cold reader. docs/FLY-SPELL.md lines 48 and 75 distinguish the default-off registration table from the unconditional recovery claim.
- Trigger: Enable the new UMM checkbox, restart, learn and save Flight's Fly, then restart with the registration off or restore Flight with fresh default settings.
- Expected: Only the isolated lab can enable Flight's unfinished, unsafe spell. Normal sessions cannot opt into registration. Recovery instructions accurately describe the registration required to resolve the saved GUIDs and the retained pre-learning recovery fixture.
- Actual: Main exposes a persistent FlySpell checkbox to every player. Resolve accepts that setting independently of the lab request. The public lab request itself sets the flag without verifying the test environment. Disabling the option or reinstalling Flight with default settings leaves both project GUIDs unregistered, although the documentation says returning Flight recovers the save.
- Why it blocks / does not: The owner's Stage A fallback explicitly requires lab isolation after unsafe removal and defers exposure to normal saves. An off-by-default player option does not enforce that boundary.
- Requested correction: Remove the ordinary settings path to unsafe registration and make the lab request effective only in the authorized isolated environment. Document the exact tested recovery configuration and keep the pre-learning recovery save. Preserve Call of the Wild's existing assets.
- Requested evidence: Show that ordinary/default and stale-enabled settings cannot register Flight's Fly outside the lab, that an authorized lab request still works, and that a fresh matching writer loads under the documented recovery configuration. Retain the missing-mod refusal as a normal-use blocker.

**R1-F2** · P1 · evidence_gap · blocks readiness — Complete the required inventory before registering Flight's spell
- Location: `tools/RuntimeHarness/FlySpellSurvey.cs:51`; acceptance: A1
- Basis: `required_evidence` — mission,exit:1; origin: first_review (The initial survey and its recorded measurements omit the required baseline inventory.)
- Consequence: A differently named ability applying a flight effect can escape the survey. The evidence cannot establish the claimed absence of other genuine Fly sources or independently establish which original lists and effects existed before integration.
- Evidence: HarnessMain.cs line 43 arms every s13 scenario. FlySpellSurvey.cs lines 51–58 require registration, lines 77–95 filter list entries by Flight's GUID or names, and lines 100–113 inspect Flight's new objects. STAGE-A.json contains candidate counts and the newly registered graph on both stacks. The owner's Stage A instructions explicitly identify the prior name search as insufficient.
- Trigger: Run s13-spell-survey on either stack. The library has already been modified by the time the inventory executes.
- Expected: A gated read-only survey on both original stacks inventories relevant spell lists and their spellbooks, existing flight-granting actions and effects, ownership, project GUID availability and the excluded debug jumps before Flight registers its spell.
- Actual: The survey requests registration before the library loads and expects the Flight blueprints to exist. It scans other abilities and buffs by name, searches the Wizard level-three row for names containing Fly, and inspects the action graph of Flight's own newly registered spell. The product separately checks one known Call of the Wild identity. This does not inventory existing actions, applied effects and ownership independently of names or show the original lists before registration.
- Why it blocks / does not: The pre-registration inventory is an explicit Stage A prerequisite to deciding which spell to integrate. The post-registration survey proves useful properties of the resulting library but cannot establish that prerequisite.
- Requested correction: Separate the original-library inventory from the registration verification. Inspect actual action and effect relationships and ownership across the relevant lists, including candidates whose names do not contain flight terms. Record the debug exclusions and unresolved or unreadable candidates explicitly.
- Requested evidence: Provide gated results on both pinned stacks with Flight registration off during inventory, showing original GUID holders, relevant lists and spellbooks, action-to-effect identities, ownership and exclusions. Retain a separate post-registration uniqueness and graph check.

**R1-F3** · P2 · required_gap · blocks readiness — Honor the single-list registration boundary
- Location: `src/KingmakerFlight/Core/SpellSources.cs:81`; acceptance: A2
- Basis: `requirement` — mission,exit:1; origin: first_review (The first candidate deliberately expands the list set without an owner amendment to A2.)
- Consequence: Six independently stored lists receive a manual spell grant beyond the enrolled Stage A boundary. The tests enforce that expansion and would reject the expressly requested single-list implementation.
- Evidence: SpellSources.cs lines 78–87 enumerate seven separate assets. FlySpell.cs lines 290–299 mutate each. STAGE-A.json lines 59–67 record all seven resulting entries. SpellSourcesTests.cs lines 33–41 pin the expansion. A2 specifies the Sorcerer/Wizard list only, with no other list touched.
- Trigger: Request Flight's own Fly on the stack without Call of the Wild.
- Expected: Add Flight's own spell once to the shared Sorcerer/Wizard list. Inventory spellbooks that inherit that list without manually modifying additional lists.
- Actual: FlightFlyLists contains seven distinct blueprint GUIDs. List appends the ability to the Wizard list, the Transmutation specialist list and five Thassilonian lists, and clears each row's filtered cache. The offline and native checks require all seven mutations.
- Why it blocks / does not: The enrolled draft makes a narrower explicit commitment than the general sprint rule about unrelated lists. The specialist lists are separate assets even though they belong to Wizard variants.
- Requested correction: Restrict the manual grant to the enrolled shared list and align the registration tests, survey expectations and documentation. Leave the other lists untouched unless the owner changes the enrolled boundary.
- Requested evidence: Compare list membership before and after registration, showing one new level-three entry on the Wizard list, no changes elsewhere, no duplicate on reload, and successful Wizard and Sorcerer learning.

**R1-F4** · P1 · defect · blocks readiness — Fail closed on incompatible existing Fly graphs without creating duplicates
- Location: `src/KingmakerFlight/Native/FlySpell.cs:148`; acceptance: A2, A3
- Basis: `requirement` — mission,exit:1; origin: first_review (These are direct branches in the new registration and graph-verification code.)
- Consequence: An incompatible existing spell can be recognized as the supported spell, or an existing listed Fly can be accompanied by a second Fly after a graph mismatch. Both outcomes violate the integration refusal and uniqueness requirements.
- Evidence: FlySpell.cs lines 143–152 discard the distinction between present-but-incompatible and absent for planning. Lines 187–202 check the duration rate but omit the rank expression, ToCaster, CanTargetSelf and action timing. SpellSources.cs lines 122–126 choose Listed whenever genuineFlyPresent is false and the project GUIDs are free.
- Trigger: A Call of the Wild Fly remains on the Wizard list with its expected GUIDs but its application graph changes, for example to a fixed minute duration or a buff without AddFlying.
- Expected: Verify the behavior-critical graph and identity of the supported existing Fly. Distinguish absence from an incompatible existing integration and refuse the affected path with a useful reason while preserving unrelated sources and avoiding duplicates.
- Actual: The compatibility check accepts a minute-based application without checking that its duration scales by effective caster level, whether the action applies to the caster instead of the target, self-target legality or standard-action timing. Conversely, when a listed Call of the Wild Fly fails a check, Resolve passes only the false verification result to Plan, which treats it as absent and lists Flight's second Fly.
- Why it blocks / does not: Incompatible graphs are an explicitly required failure path. Successful casts with the pinned compatible graph do not cover this branch.
- Requested correction: Represent absence, verified compatibility and incompatibility separately. Validate the behavior-critical action, target, duration and ownership relationships before recognizing the spell. Prevent a second grant alongside a still-listed incompatible Fly and refuse an unavailable or incompatible target list without reporting successful listing.
- Requested evidence: Add controlled negative tests for a listed Fly with a missing required component, a fixed-minute duration, a caster-only application and incorrect action or targeting flags. Verify clear refusal, no duplicate grant and unchanged Wings recognition. Reconfirm both supported positive stacks.

**R1-F5** · P1 · evidence_gap · blocks readiness — Measure the state that the missing-mod experiment claims to preserve
- Location: `tools/RuntimeHarness/SpellTrial.cs:274`; acceptance: A5
- Basis: `required_evidence` — mission,exit:1,exit:2; origin: first_review (The initial cold-load comparison omits required observations on the successful removal and recovery paths.)
- Consequence: A lost unrelated selection replaced by another spell, a dead action with the same slot type, changed character state or a missing-reference warning can all coexist with difference=null and the published conclusion that everything survived.
- Evidence: SpellTrial.cs lines 48–53 exclude LogType.Warning. Lines 271–295 store counts and abbreviated actions. Lines 307–329 never compare the unrelated-character fields or verify shortcut usability. The sanitized removal records expose difference=null without the missing observations. A5 explicitly requires inspection of other actions, unrelated state, warnings, lost selections and dead slots.
- Trigger: Cold-load a successful writer or the absent writer's return save after an unrelated selection or action binding changes without changing its count or slot type.
- Expected: Compare the actual known and prepared spell identities, relevant slot availability and bindings, other actions, active effects and representative unrelated character state for each participant. Record relevant load warnings and identify unusable shortcuts or lost selections.
- Actual: SpellState records known-spell counts rather than identities and reduces non-spell toolbar entries to their index and runtime type. SpellDifference compares only the books, these reduced bar entries and Fly effect strings. It ignores the captured character level, HP, feature and buff information and FlyHeight. A shortcut's usable backing and the effect's active or suppressed state are not established. LoadLog discards warnings.
- Why it blocks / does not: The safe-representation conclusion is central to the early experiment. Equal counts and slot types cannot establish preservation of the selected actions and characters.
- Requested correction: Capture and compare stable spell and action identities and their usable backing, relevant unrelated state and grounded status for every participant. Collect missing-reference warnings throughout the load. Publish the measured comparisons and explicitly label anything that could not be observed.
- Requested evidence: Show the successful cold controls and Call of the Wild absent-write-return chain with per-character comparisons for both casters and the recipient, including unrelated spells/actions, shortcut usability and warning outcomes. Add negative comparisons that detect equal-count substitutions, invalid shortcuts and unrelated state changes.

**R1-F6** · P1 · defect · blocks readiness — Verify archive integrity on the expected missing-mod refusal
- Location: `tools/RuntimeHarness/SpellTrial.cs:146`; acceptance: A5
- Basis: `protected_guarantee` — guarantee:false_readiness,guarantee:untruthful_evidence,instruction:docs/VALIDATION.md; origin: first_review (The new expected-refusal branch bypasses the existing archive-content verification.)
- Consequence: The trial can credit an altered transfer archive as untouched and can classify another loading failure as the expected removal outcome. Zero save requests alone do not establish archive integrity or the cause of a load failure.
- Evidence: SpellTrial.cs lines 137–156 take the early return before the original-member comparison. FlightSaveTrials.ps1 lines 97–100 compare the initial input hash to the transfer and the final file to countedHash separately. ScenarioChecks.CountedOnce already compares every member on successful loads. STAGE-A.md reports nothing written and attributes the refusal to Player.PostLoad.
- Trigger: The Flight-absent reader encounters a load exception after the game has opened or changed the disposable transfer archive.
- Expected: A refused load verifies the transferred input against the original bytes, allowing only an explicitly observed and validated native load-counter change if applicable. Its diagnostic evidence supports the stated cause or records that cause as unobserved.
- Actual: On a refused load, SpellTrial stores the hash of whatever file remains as countedHash and exits before SaveBoundary.CheckLoad. Assert-SaveResult subsequently compares the file only to that newly observed hash. The refusal verdict also accepts a generic LoadGameException alongside unresolved references without requiring a diagnostic linking the failure to those references.
- Why it blocks / does not: The validation policy requires a refused load to leave its input intact. The current post-failure hash is a measurement without a comparison to the original archive.
- Requested correction: Verify the archive on the refusal branch against the original input and reject any unexplained difference. Bind the expected refusal to the relevant native failure observations, separating observed unresolved GUIDs from any unverified causal inference.
- Requested evidence: Provide a fresh refused-load record with the pre/post archive comparison, zero authorized writes and sanitized failure diagnostics. Demonstrate that a changed party member, extra archive mutation or unrelated load exception cannot qualify as the expected clean refusal.

**R1-F7** · P2 · required_gap · blocks readiness — Reject incomplete or mismatched S13 qualification evidence
- Location: `scripts/runtime/FlightLab.Common.ps1:3315`; acceptance: A1, A4, A5, A6
- Basis: `requirement` — mission,exit:2; origin: first_review (The new native gate registrations lack the evidence validation and safety coverage required by this mission.)
- Consequence: A result retaining passing labels but missing its survey graph, caster observations or cold-state measurements can pass replay. A successful absent-reader record can omit the walk check. A different staged Call of the Wild build can satisfy the generic loaded-versus-staged comparison for survey and cast.
- Evidence: FlightLab.Common.ps1 lines 3016–3054 register the new labels and lines 3272–3280 and 3309–3315 apply only the generic checks, reserving structured survey validation for s03-source-survey. Invoke-NativeScenario.ps1 lines 80–82 and 111 restrict the seed hash and Assert-SaveRoster to save trials. Test-RuntimeLab.ps1 line 2038 adds the two names to the admission test. The owner's verification instructions explicitly require rejecting missing, stale, empty, wrong-character and wrong-stack evidence.
- Trigger: Replay a new scenario result with valid generic metadata and passing check names but missing or contradictory scenario data.
- Expected: The normal gate validates the required structured observations for each S13 scenario and stack, including the correct participant, build, fixture and supported roster. Negative safety tests demonstrate rejection of incomplete or contradictory results.
- Actual: The new scenarios rely on check-name prefixes and passed flags in Get-RunVerdict. No S13-specific validation reads the persisted measurements. The absent-reader required list contains only four common checks, even for the successful Call of the Wild branch. The runtime test change checks scenario admission, with no corresponding negative tests for the new observations or verdict branches. The survey and cast also bypass the verified save-trial roster and fixture pins.
- Why it blocks / does not: The gate is the qualification boundary for this draft. A passing label without the required observation cannot establish a qualifying run.
- Requested correction: Add S13-specific verdict validation for the critical survey, cast and save measurements, including the distinct successful and refused absent-reader branches. Enforce the qualification fixture and supported Call of the Wild identity for the new scenarios. Exercise those checks with disposable negative records through the existing test gate.
- Requested evidence: Show gate tests rejecting passing labels with missing or empty measurements, a wrong caster or recipient, an unsupported stack or fixture, a successful absent load without its walk and a refusal without its archive proof. Include valid records for both stacks and rerun the required gate on the repaired head.

**R1-F8** · P2 · defect · blocks readiness — Keep spell-specific mutations out of the default and unloaded product
- Location: `src/KingmakerFlight/Native/FlySpell.cs:112`; acceptance: A6
- Basis: `requirement` — mission,exit:1; origin: first_review (The initial change introduces unconditional spell-specific side effects outside the enabled spell path.)
- Consequence: The default Wings-only configuration acquires permanent global behavior, and a successful full unload can leave Flight code executing against later language packs. The existing unload regressions do not measure these new hooks.
- Evidence: Main.cs line 51 installs FlySpell unconditionally and lines 214–228 remove the other product hooks only. FlySpell.cs lines 112–136 patch both methods and mutate localization without checking registration or activation. Its class documentation explicitly states both postfixes stay after unload.
- Trigger: Start with Fly registration off, successfully unload Flight, then load another localization pack.
- Expected: With Flight's own spell registration off, spell-specific localization writes are absent and a successful full unload leaves no unnecessary new callbacks active. Any retained lab behavior has a defined, verified lifetime.
- Actual: FlySpell.Install always patches the library and localization loaders and immediately adds spell strings to the current pack. The localization callback continues writing into subsequent packs when registration is off and after Main.OnUnload has reported success. Neither new hook participates in the existing removal sequence.
- Why it blocks / does not: A6 requires the registration-off product to preserve the previous Wings-only behavior. There is no registered spell requiring retained localization in that configuration.
- Requested correction: Scope localization changes to the authorized registration path and integrate unnecessary hook removal into the existing unload lifecycle. Preserve resolution of already registered lab blueprints where needed without retaining active spell hooks in ordinary sessions.
- Requested evidence: On both stacks with registration off, verify the localization pack is untouched by Flight's spell keys and inspect the new Harmony patch records after a successful unload. Repeat the late-write and hover-unload regressions on the repaired product.

#### Evidence assessment

- **Inspected:** The enrolled Stage A mission and owner's complete Sprint 13 instructions, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, the developer report, transcript guide and empty prior-findings ledger.; All 23 changed files, including the spell registration, recognition, settings, native scenarios, gate changes, offline tests and sanitized evidence.; The existing Wings source and persistence paths, native contract, save lifecycle, harness recruitment and spell-rule helpers, isolation and teardown, archive counter validation, native gate, transfer replay and runtime-lab safety tests.
- **Executed verification:** Confirmed the controller's test#ee23aed1c6 receipt for f378e27005f42f20c9620853d256d0baf75ebd55, exit code 0, unchanged worktree and matching log SHA-256. The log records 627/627 behavior tests, 7/7 build-input checks and 86/86 runtime-lab self-tests.; Verified the snapshot HEAD, merge base, mission digest, manifest digest and clean git diff --check result. The difference between tested source 5d4cb7c7302cd13984e6166559090aa842ddfb9e and the candidate consists of five documentation and evidence files.; Cross-checked the sanitized native records. All 16 completed records identify the tested source and the same harness hash, with 75 checks on Flight alone and 91 with Call of the Wild. The product DLL digest matches the controller build. All six recorded reader links identify writers on their respective stacks. Ten failed attempts are retained separately.
- **Source inspection only:** The existing Wings validators, takeoff source selection, persistence capture and resume checks remain unchanged. The new magical effect reader retains the actual Buff instance separately from Wings.; The native casting path uses level-up spell selection, memorization, rest and UnitUseAbility. The direct buff addition is confined to the negative control.; The save launcher retains fixed producer roles, distinct profiles, staged-roster checks, archive hashes, the reservation transaction and bounded save permissions. The new refusal branch and evidence checks have the gaps identified below.
- **Required gaps:** A1 needs an independent inventory of the unmodified libraries, including actions, applied effects and ownership.; A2 and A5 need corrected registration boundaries, incompatible-graph handling and evidence that ordinary sessions cannot enable the unsafe spell.; A5 needs observations of unrelated spell and action identities, shortcut viability, character state, missing-reference warnings and refused-load archive integrity.; The new scenario verdicts need evidence validation and negative safety tests beyond passing check names.
- **Limitations:** The controller withheld the foreground developer transcript. Only the test gate has a controller receipt in the supplied inputs. Native observations are assessed from committed sanitized records and their implementing checks. Private game logs, archives, screenshots and individual native gate receipts were unavailable.; The sandbox permitted source and evidence inspection only. I did not build, launch Kingmaker, access the installation or lab, or contact GitHub.; The controller build log prints the product digest but does not print the harness digest. The native records agree on the harness digest, and its source is unchanged between the tested commit and the candidate.; Both recorded cancellations occurred before the command started. Physical input and metamagic were unobserved. The dispel uses the native RuleCastSpell helper with injected ability data.

#### Summary

- **Delivered behavior:** The candidate adds separate magical effect recognition and a level-three Fly implementation. The sanitized records support injected Wizard learning, preparation and ally casting, Sorcerer learning and self casting, queued cancellation, approximately 299 and 359 seconds remaining at CL 5 and 6, exact-instance dispelling and the direct-injection negative control on both stacks. Flight's own learned save failed to load without Flight. The Call of the Wild chain completed, subject to the comparison limitations identified above. No spell takeoff route was added.
- **Scope reviewed:** Stage A requirements A1–A6 across the full feature diff. Adjacent paths included Main load, settings and unload, FlightSources and FlightSourceRegistry, FlightApi takeoff and source checks, FlightPersistence and ResumeLoad, harness recruitment, native cast and dispel helpers, scenario dispatch and cleanup, SaveBoundary and archive counter checks, producer replay, mod staging, isolation, restoration and gate verdicts.
- **Pending later-phase work:** Separate draft B covers recipient controls, source selection, movement pricing and pilot checks.; Separate draft C covers effect loss, controlled descent, interruptions and overlapping casts.; Separate draft D covers airborne spell persistence, mixed flyers, combined qualification, packaging and the consolidated owner handoff.
- **Unresolved questions:** none
- **Remaining owner review:** Physical controls, visual presentation, gameplay feel and the original flashing observation remain owner judgments when the playable candidate is available.; Final acceptance for ordinary campaign use and any release decision remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.177.4`, thread `01a28719-b0a0-7523-8aeb-cc0ff820c799`, duration 544.8s, response sha256 `58e84b04786d855eec2f53c5656b8f3d27294ed6e18ab69446801b45a3646719`, request `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r01-b71150`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "f378e27005f42f20c9620853d256d0baf75ebd55",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The casting evidence supports the main Stage A demonstration, but the unsafe spell remains accessible through normal settings. The inventory, registration boundaries and missing-mod verification also fall short of the enrolled requirements.\n\n## Continuation for Claude\n\nKeep Flight's unsafe Fly registration confined to the isolated lab and correct the recovery instructions. Complete the pre-registration inventory on both stacks, limit registration to the enrolled list and distinguish incompatible existing spells from absent ones. Strengthen the missing-mod observations and native verdicts so that missing evidence, changed character state and altered input archives cannot receive passing credit. Preserve the existing Wings validators, save protections and experimental defaults. Requalify affected cells with fresh matching writers through the established gates and publish sanitized results, including failures. The demonstrated Flight-absent load failure is an allowed Stage A limitation once properly contained and documented. Recipient controls, movement, descent and airborne spell persistence remain assigned to the subsequent drafts.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's test#ee23aed1c6 receipt for f378e27005f42f20c9620853d256d0baf75ebd55, exit code 0, unchanged worktree and matching log SHA-256. The log records 627/627 behavior tests, 7/7 build-input checks and 86/86 runtime-lab self-tests.",
      "Verified the snapshot HEAD, merge base, mission digest, manifest digest and clean git diff --check result. The difference between tested source 5d4cb7c7302cd13984e6166559090aa842ddfb9e and the candidate consists of five documentation and evidence files.",
      "Cross-checked the sanitized native records. All 16 completed records identify the tested source and the same harness hash, with 75 checks on Flight alone and 91 with Call of the Wild. The product DLL digest matches the controller build. All six recorded reader links identify writers on their respective stacks. Ten failed attempts are retained separately."
    ],
    "inspected": [
      "The enrolled Stage A mission and owner's complete Sprint 13 instructions, AGENTS.md, CLAUDE.md, docs/VALIDATION.md, the developer report, transcript guide and empty prior-findings ledger.",
      "All 23 changed files, including the spell registration, recognition, settings, native scenarios, gate changes, offline tests and sanitized evidence.",
      "The existing Wings source and persistence paths, native contract, save lifecycle, harness recruitment and spell-rule helpers, isolation and teardown, archive counter validation, native gate, transfer replay and runtime-lab safety tests."
    ],
    "limitations": [
      "The controller withheld the foreground developer transcript. Only the test gate has a controller receipt in the supplied inputs. Native observations are assessed from committed sanitized records and their implementing checks. Private game logs, archives, screenshots and individual native gate receipts were unavailable.",
      "The sandbox permitted source and evidence inspection only. I did not build, launch Kingmaker, access the installation or lab, or contact GitHub.",
      "The controller build log prints the product digest but does not print the harness digest. The native records agree on the harness digest, and its source is unchanged between the tested commit and the candidate.",
      "Both recorded cancellations occurred before the command started. Physical input and metamagic were unobserved. The dispel uses the native RuleCastSpell helper with injected ability data."
    ],
    "required_gaps": [
      "A1 needs an independent inventory of the unmodified libraries, including actions, applied effects and ownership.",
      "A2 and A5 need corrected registration boundaries, incompatible-graph handling and evidence that ordinary sessions cannot enable the unsafe spell.",
      "A5 needs observations of unrelated spell and action identities, shortcut viability, character state, missing-reference warnings and refused-load archive integrity.",
      "The new scenario verdicts need evidence validation and negative safety tests beyond passing check names."
    ],
    "source_inspection_only": [
      "The existing Wings validators, takeoff source selection, persistence capture and resume checks remain unchanged. The new magical effect reader retains the actual Buff instance separately from Wings.",
      "The native casting path uses level-up spell selection, memorization, rest and UnitUseAbility. The direct buff addition is confined to the negative control.",
      "The save launcher retains fixed producer roles, distinct profiles, staged-roster checks, archive hashes, the reservation transaction and bounded save permissions. The new refusal branch and evidence checks have the gaps identified below."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "A5",
        "A6"
      ],
      "actual": "Main exposes a persistent FlySpell checkbox to every player. Resolve accepts that setting independently of the lab request. The public lab request itself sets the flag without verifying the test environment. Disabling the option or reinstalling Flight with default settings leaves both project GUIDs unregistered, although the documentation says returning Flight recovers the save.",
      "basis": {
        "consequence": "An ordinary player can learn the incomplete spell and create a save that the demonstrated removal path cannot load. Following the published recovery advice with default settings still leaves its references unresolved.",
        "evidence": "Main.cs lines 136\u2013147 save the checkbox. FlySpell.cs lines 145\u2013152 authorize registration from the setting or LabRequested. FlightApi.cs lines 259\u2013262 set the latter unconditionally. STAGE-A.json records the Flight-absent refusal with six ability and four buff references. HarnessMain.cs lines 43\u201358 explicitly requests registration for the successful cold reader. docs/FLY-SPELL.md lines 48 and 75 distinguish the default-off registration table from the unconditional recovery claim.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The exposure and recovery mismatch are present in the initial candidate.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The owner's Stage A fallback explicitly requires lab isolation after unsafe removal and defers exposure to normal saves. An off-by-default player option does not enforce that boundary.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only the isolated lab can enable Flight's unfinished, unsafe spell. Normal sessions cannot opt into registration. Recovery instructions accurately describe the registration required to resolve the saved GUIDs and the retained pre-learning recovery fixture.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerFlight/Main.cs",
        "line": 136
      },
      "priority": "P1",
      "requested_correction": "Remove the ordinary settings path to unsafe registration and make the lab request effective only in the authorized isolated environment. Document the exact tested recovery configuration and keep the pre-learning recovery save. Preserve Call of the Wild's existing assets.",
      "requested_evidence": "Show that ordinary/default and stale-enabled settings cannot register Flight's Fly outside the lab, that an authorized lab request still works, and that a fresh matching writer loads under the documented recovery configuration. Retain the missing-mod refusal as a normal-use blocker.",
      "title": "Confine unsafe Fly registration to the lab and correct recovery guidance",
      "trigger": "Enable the new UMM checkbox, restart, learn and save Flight's Fly, then restart with the registration off or restore Flight with fresh default settings."
    },
    {
      "acceptance_ids": [
        "A1"
      ],
      "actual": "The survey requests registration before the library loads and expects the Flight blueprints to exist. It scans other abilities and buffs by name, searches the Wizard level-three row for names containing Fly, and inspects the action graph of Flight's own newly registered spell. The product separately checks one known Call of the Wild identity. This does not inventory existing actions, applied effects and ownership independently of names or show the original lists before registration.",
      "basis": {
        "consequence": "A differently named ability applying a flight effect can escape the survey. The evidence cannot establish the claimed absence of other genuine Fly sources or independently establish which original lists and effects existed before integration.",
        "evidence": "HarnessMain.cs line 43 arms every s13 scenario. FlySpellSurvey.cs lines 51\u201358 require registration, lines 77\u201395 filter list entries by Flight's GUID or names, and lines 100\u2013113 inspect Flight's new objects. STAGE-A.json contains candidate counts and the newly registered graph on both stacks. The owner's Stage A instructions explicitly identify the prior name search as insufficient.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial survey and its recorded measurements omit the required baseline inventory.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The pre-registration inventory is an explicit Stage A prerequisite to deciding which spell to integrate. The post-registration survey proves useful properties of the resulting library but cannot establish that prerequisite.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A gated read-only survey on both original stacks inventories relevant spell lists and their spellbooks, existing flight-granting actions and effects, ownership, project GUID availability and the excluded debug jumps before Flight registers its spell.",
      "id": "R1-F2",
      "location": {
        "file": "tools/RuntimeHarness/FlySpellSurvey.cs",
        "line": 51
      },
      "priority": "P1",
      "requested_correction": "Separate the original-library inventory from the registration verification. Inspect actual action and effect relationships and ownership across the relevant lists, including candidates whose names do not contain flight terms. Record the debug exclusions and unresolved or unreadable candidates explicitly.",
      "requested_evidence": "Provide gated results on both pinned stacks with Flight registration off during inventory, showing original GUID holders, relevant lists and spellbooks, action-to-effect identities, ownership and exclusions. Retain a separate post-registration uniqueness and graph check.",
      "title": "Complete the required inventory before registering Flight's spell",
      "trigger": "Run s13-spell-survey on either stack. The library has already been modified by the time the inventory executes."
    },
    {
      "acceptance_ids": [
        "A2"
      ],
      "actual": "FlightFlyLists contains seven distinct blueprint GUIDs. List appends the ability to the Wizard list, the Transmutation specialist list and five Thassilonian lists, and clears each row's filtered cache. The offline and native checks require all seven mutations.",
      "basis": {
        "consequence": "Six independently stored lists receive a manual spell grant beyond the enrolled Stage A boundary. The tests enforce that expansion and would reject the expressly requested single-list implementation.",
        "evidence": "SpellSources.cs lines 78\u201387 enumerate seven separate assets. FlySpell.cs lines 290\u2013299 mutate each. STAGE-A.json lines 59\u201367 record all seven resulting entries. SpellSourcesTests.cs lines 33\u201341 pin the expansion. A2 specifies the Sorcerer/Wizard list only, with no other list touched.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first candidate deliberately expands the list set without an owner amendment to A2.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The enrolled draft makes a narrower explicit commitment than the general sprint rule about unrelated lists. The specialist lists are separate assets even though they belong to Wizard variants.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Add Flight's own spell once to the shared Sorcerer/Wizard list. Inventory spellbooks that inherit that list without manually modifying additional lists.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerFlight/Core/SpellSources.cs",
        "line": 81
      },
      "priority": "P2",
      "requested_correction": "Restrict the manual grant to the enrolled shared list and align the registration tests, survey expectations and documentation. Leave the other lists untouched unless the owner changes the enrolled boundary.",
      "requested_evidence": "Compare list membership before and after registration, showing one new level-three entry on the Wizard list, no changes elsewhere, no duplicate on reload, and successful Wizard and Sorcerer learning.",
      "title": "Honor the single-list registration boundary",
      "trigger": "Request Flight's own Fly on the stack without Call of the Wild."
    },
    {
      "acceptance_ids": [
        "A2",
        "A3"
      ],
      "actual": "The compatibility check accepts a minute-based application without checking that its duration scales by effective caster level, whether the action applies to the caster instead of the target, self-target legality or standard-action timing. Conversely, when a listed Call of the Wild Fly fails a check, Resolve passes only the false verification result to Plan, which treats it as absent and lists Flight's second Fly.",
      "basis": {
        "consequence": "An incompatible existing spell can be recognized as the supported spell, or an existing listed Fly can be accompanied by a second Fly after a graph mismatch. Both outcomes violate the integration refusal and uniqueness requirements.",
        "evidence": "FlySpell.cs lines 143\u2013152 discard the distinction between present-but-incompatible and absent for planning. Lines 187\u2013202 check the duration rate but omit the rank expression, ToCaster, CanTargetSelf and action timing. SpellSources.cs lines 122\u2013126 choose Listed whenever genuineFlyPresent is false and the project GUIDs are free.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "These are direct branches in the new registration and graph-verification code.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "Incompatible graphs are an explicitly required failure path. Successful casts with the pinned compatible graph do not cover this branch.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Verify the behavior-critical graph and identity of the supported existing Fly. Distinguish absence from an incompatible existing integration and refuse the affected path with a useful reason while preserving unrelated sources and avoiding duplicates.",
      "id": "R1-F4",
      "location": {
        "file": "src/KingmakerFlight/Native/FlySpell.cs",
        "line": 148
      },
      "priority": "P1",
      "requested_correction": "Represent absence, verified compatibility and incompatibility separately. Validate the behavior-critical action, target, duration and ownership relationships before recognizing the spell. Prevent a second grant alongside a still-listed incompatible Fly and refuse an unavailable or incompatible target list without reporting successful listing.",
      "requested_evidence": "Add controlled negative tests for a listed Fly with a missing required component, a fixed-minute duration, a caster-only application and incorrect action or targeting flags. Verify clear refusal, no duplicate grant and unchanged Wings recognition. Reconfirm both supported positive stacks.",
      "title": "Fail closed on incompatible existing Fly graphs without creating duplicates",
      "trigger": "A Call of the Wild Fly remains on the Wizard list with its expected GUIDs but its application graph changes, for example to a fixed minute duration or a buff without AddFlying."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "SpellState records known-spell counts rather than identities and reduces non-spell toolbar entries to their index and runtime type. SpellDifference compares only the books, these reduced bar entries and Fly effect strings. It ignores the captured character level, HP, feature and buff information and FlyHeight. A shortcut's usable backing and the effect's active or suppressed state are not established. LoadLog discards warnings.",
      "basis": {
        "consequence": "A lost unrelated selection replaced by another spell, a dead action with the same slot type, changed character state or a missing-reference warning can all coexist with difference=null and the published conclusion that everything survived.",
        "evidence": "SpellTrial.cs lines 48\u201353 exclude LogType.Warning. Lines 271\u2013295 store counts and abbreviated actions. Lines 307\u2013329 never compare the unrelated-character fields or verify shortcut usability. The sanitized removal records expose difference=null without the missing observations. A5 explicitly requires inspection of other actions, unrelated state, warnings, lost selections and dead slots.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial cold-load comparison omits required observations on the successful removal and recovery paths.",
        "reference": "mission,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The safe-representation conclusion is central to the early experiment. Equal counts and slot types cannot establish preservation of the selected actions and characters.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Compare the actual known and prepared spell identities, relevant slot availability and bindings, other actions, active effects and representative unrelated character state for each participant. Record relevant load warnings and identify unusable shortcuts or lost selections.",
      "id": "R1-F5",
      "location": {
        "file": "tools/RuntimeHarness/SpellTrial.cs",
        "line": 274
      },
      "priority": "P1",
      "requested_correction": "Capture and compare stable spell and action identities and their usable backing, relevant unrelated state and grounded status for every participant. Collect missing-reference warnings throughout the load. Publish the measured comparisons and explicitly label anything that could not be observed.",
      "requested_evidence": "Show the successful cold controls and Call of the Wild absent-write-return chain with per-character comparisons for both casters and the recipient, including unrelated spells/actions, shortcut usability and warning outcomes. Add negative comparisons that detect equal-count substitutions, invalid shortcuts and unrelated state changes.",
      "title": "Measure the state that the missing-mod experiment claims to preserve",
      "trigger": "Cold-load a successful writer or the absent writer's return save after an unrelated selection or action binding changes without changing its count or slot type."
    },
    {
      "acceptance_ids": [
        "A5"
      ],
      "actual": "On a refused load, SpellTrial stores the hash of whatever file remains as countedHash and exits before SaveBoundary.CheckLoad. Assert-SaveResult subsequently compares the file only to that newly observed hash. The refusal verdict also accepts a generic LoadGameException alongside unresolved references without requiring a diagnostic linking the failure to those references.",
      "basis": {
        "consequence": "The trial can credit an altered transfer archive as untouched and can classify another loading failure as the expected removal outcome. Zero save requests alone do not establish archive integrity or the cause of a load failure.",
        "evidence": "SpellTrial.cs lines 137\u2013156 take the early return before the original-member comparison. FlightSaveTrials.ps1 lines 97\u2013100 compare the initial input hash to the transfer and the final file to countedHash separately. ScenarioChecks.CountedOnce already compares every member on successful loads. STAGE-A.md reports nothing written and attributes the refusal to Player.PostLoad.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The new expected-refusal branch bypasses the existing archive-content verification.",
        "reference": "guarantee:false_readiness,guarantee:untruthful_evidence,instruction:docs/VALIDATION.md",
        "related_to": []
      },
      "blocking_rationale": "The validation policy requires a refused load to leave its input intact. The current post-failure hash is a measurement without a comparison to the original archive.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A refused load verifies the transferred input against the original bytes, allowing only an explicitly observed and validated native load-counter change if applicable. Its diagnostic evidence supports the stated cause or records that cause as unobserved.",
      "id": "R1-F6",
      "location": {
        "file": "tools/RuntimeHarness/SpellTrial.cs",
        "line": 146
      },
      "priority": "P1",
      "requested_correction": "Verify the archive on the refusal branch against the original input and reject any unexplained difference. Bind the expected refusal to the relevant native failure observations, separating observed unresolved GUIDs from any unverified causal inference.",
      "requested_evidence": "Provide a fresh refused-load record with the pre/post archive comparison, zero authorized writes and sanitized failure diagnostics. Demonstrate that a changed party member, extra archive mutation or unrelated load exception cannot qualify as the expected clean refusal.",
      "title": "Verify archive integrity on the expected missing-mod refusal",
      "trigger": "The Flight-absent reader encounters a load exception after the game has opened or changed the disposable transfer archive."
    },
    {
      "acceptance_ids": [
        "A1",
        "A4",
        "A5",
        "A6"
      ],
      "actual": "The new scenarios rely on check-name prefixes and passed flags in Get-RunVerdict. No S13-specific validation reads the persisted measurements. The absent-reader required list contains only four common checks, even for the successful Call of the Wild branch. The runtime test change checks scenario admission, with no corresponding negative tests for the new observations or verdict branches. The survey and cast also bypass the verified save-trial roster and fixture pins.",
      "basis": {
        "consequence": "A result retaining passing labels but missing its survey graph, caster observations or cold-state measurements can pass replay. A successful absent-reader record can omit the walk check. A different staged Call of the Wild build can satisfy the generic loaded-versus-staged comparison for survey and cast.",
        "evidence": "FlightLab.Common.ps1 lines 3016\u20133054 register the new labels and lines 3272\u20133280 and 3309\u20133315 apply only the generic checks, reserving structured survey validation for s03-source-survey. Invoke-NativeScenario.ps1 lines 80\u201382 and 111 restrict the seed hash and Assert-SaveRoster to save trials. Test-RuntimeLab.ps1 line 2038 adds the two names to the admission test. The owner's verification instructions explicitly require rejecting missing, stale, empty, wrong-character and wrong-stack evidence.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new native gate registrations lack the evidence validation and safety coverage required by this mission.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The gate is the qualification boundary for this draft. A passing label without the required observation cannot establish a qualifying run.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The normal gate validates the required structured observations for each S13 scenario and stack, including the correct participant, build, fixture and supported roster. Negative safety tests demonstrate rejection of incomplete or contradictory results.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/FlightLab.Common.ps1",
        "line": 3315
      },
      "priority": "P2",
      "requested_correction": "Add S13-specific verdict validation for the critical survey, cast and save measurements, including the distinct successful and refused absent-reader branches. Enforce the qualification fixture and supported Call of the Wild identity for the new scenarios. Exercise those checks with disposable negative records through the existing test gate.",
      "requested_evidence": "Show gate tests rejecting passing labels with missing or empty measurements, a wrong caster or recipient, an unsupported stack or fixture, a successful absent load without its walk and a refusal without its archive proof. Include valid records for both stacks and rerun the required gate on the repaired head.",
      "title": "Reject incomplete or mismatched S13 qualification evidence",
      "trigger": "Replay a new scenario result with valid generic metadata and passing check names but missing or contradictory scenario data."
    },
    {
      "acceptance_ids": [
        "A6"
      ],
      "actual": "FlySpell.Install always patches the library and localization loaders and immediately adds spell strings to the current pack. The localization callback continues writing into subsequent packs when registration is off and after Main.OnUnload has reported success. Neither new hook participates in the existing removal sequence.",
      "basis": {
        "consequence": "The default Wings-only configuration acquires permanent global behavior, and a successful full unload can leave Flight code executing against later language packs. The existing unload regressions do not measure these new hooks.",
        "evidence": "Main.cs line 51 installs FlySpell unconditionally and lines 214\u2013228 remove the other product hooks only. FlySpell.cs lines 112\u2013136 patch both methods and mutate localization without checking registration or activation. Its class documentation explicitly states both postfixes stay after unload.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The initial change introduces unconditional spell-specific side effects outside the enabled spell path.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "A6 requires the registration-off product to preserve the previous Wings-only behavior. There is no registered spell requiring retained localization in that configuration.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "With Flight's own spell registration off, spell-specific localization writes are absent and a successful full unload leaves no unnecessary new callbacks active. Any retained lab behavior has a defined, verified lifetime.",
      "id": "R1-F8",
      "location": {
        "file": "src/KingmakerFlight/Native/FlySpell.cs",
        "line": 112
      },
      "priority": "P2",
      "requested_correction": "Scope localization changes to the authorized registration path and integrate unnecessary hook removal into the existing unload lifecycle. Preserve resolution of already registered lab blueprints where needed without retaining active spell hooks in ordinary sessions.",
      "requested_evidence": "On both stacks with registration off, verify the localization pack is untouched by Flight's spell keys and inspect the new Harmony patch records after a successful unload. Repeat the late-write and hover-unload regressions on the repaired product.",
      "title": "Keep spell-specific mutations out of the default and unloaded product",
      "trigger": "Start with Fly registration off, successfully unload Flight, then load another localization pack."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r01-b71150",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds separate magical effect recognition and a level-three Fly implementation. The sanitized records support injected Wizard learning, preparation and ally casting, Sorcerer learning and self casting, queued cancellation, approximately 299 and 359 seconds remaining at CL 5 and 6, exact-instance dispelling and the direct-injection negative control on both stacks. Flight's own learned save failed to load without Flight. The Call of the Wild chain completed, subject to the comparison limitations identified above. No spell takeoff route was added.",
    "pending_later_phase_work": [
      "Separate draft B covers recipient controls, source selection, movement pricing and pilot checks.",
      "Separate draft C covers effect loss, controlled descent, interruptions and overlapping casts.",
      "Separate draft D covers airborne spell persistence, mixed flyers, combined qualification, packaging and the consolidated owner handoff."
    ],
    "remaining_owner_review": [
      "Physical controls, visual presentation, gameplay feel and the original flashing observation remain owner judgments when the playable candidate is available.",
      "Final acceptance for ordinary campaign use and any release decision remain with the owner."
    ],
    "scope_reviewed": "Stage A requirements A1\u2013A6 across the full feature diff. Adjacent paths included Main load, settings and unload, FlightSources and FlightSourceRegistry, FlightApi takeoff and source checks, FlightPersistence and ResumeLoad, harness recruitment, native cast and dispel helpers, scenario dispatch and cleanup, SaveBoundary and archive counter checks, producer replay, mod staging, isolation, restoration and gate verdicts.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
