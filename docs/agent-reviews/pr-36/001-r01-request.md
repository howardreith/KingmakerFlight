<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r01-request part=1/1 sha256=e618614bdf738f41b9e84157931ce296307a3c016c90e4fada2aa7b15742a5d5 -->
### Claude — review request — round 1 — candidate `f378e27005`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r01-b71150` |
| Checkpoint | `final` (final) |
| Candidate H | `f378e27005f42f20c9620853d256d0baf75ebd55` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 1 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 13 stage A of four (contract A1-A6 in the mission's first section): the Fly spell learned, prepared and cast through the game's own systems, with the early missing-mod experiment.

Product: Core/SpellSources.cs adds the magical spell identities apart from the unchanged Wings sources (Flight's own Fly with project-owned GUIDs 5c121d81.../eae06c42..., and Call of the Wild 1.14.4c's FlyAbility/FlyBuff), the lists Flight's Fly joins (Wizard, Transmutation specialist, five non-opposing Thassilonian, as the game lists Bull's Strength) and FlySpellRules (registration plan: off unless the option asks; refused on a taken GUID; registered-but-unlisted beside a genuine Fly; 1 min per CL). Native/FlySpell.cs runs in a LoadDictionary postfix at Priority.Last: verifies Call of the Wild's Fly by identity and graph (harmless touch level 3 Sorcerer/Wizard transmutation, one ContextActionApplyBuff of FlyBuff for minutes from a dispellable spell, AddFlying from the CallOfTheWild assembly, listed at level 3); registers Flight's own Fly only under the new off-by-default option (FlightSettings.FlySpell; lab request via FlightApi.RequestFlySpellForLab before library load), shaped like Bull's Strength, with empty buff FX links. A Fly effect is recognized only when the buff is the recognized blueprint and its context's SourceAbility is that spell's own ability (excludes CotW Mass Fly/Overland/copies and buffs added without a cast). Stage A gives no flight: a Fly effect is not a flight source (FlightSourceRegistry unchanged). Docs: docs/FLY-SPELL.md (rules table tabletop vs adaptation, recognition, missing-mod result), VALIDATION.md S13 section, FLIGHT-SOURCE.md note.

Native (isolated copy, both stacks, docs/evidence/s13/STAGE-A.md/json on tested source 5d4cb7c, same DLL 2b90cb7b and harness fd85fde2 as f378e27 which adds only docs): s13-spell-survey 13/13 both; s13-spell-cast 13/13 both (Wizard learns at level 5 from the level-up's own offer, prepares, a cancelled cast spends nothing, the cast on the main character spends one slot and applies CL 5 / 299 s, not a flight source, target grounded; Sorcerer learns at 6 and self-casts spending one use, CL 6 / 359 s; real Dispel Magic removes the exact instance with failed rolls recorded; injected buff not recognized). Missing-mod: Flight alone writer 12/12, cold read 6/6 identical, Flight-absent load REFUSED (archive holds 6+4 Flight GUID refs; game LoadGameException) = candidate blocker for ordinary use of Flight's own Fly, kept off by default, recovery is returning Flight; Call of the Wild chain write/read/absent/absent-write/return all pass with identical spellbooks, slots, bars, effects (archive holds only CotW GUIDs). Regressions on the same build: s12-late-write 20/20 and s03-hover-unload 6/6 both stacks. A product defect found by the experiment (null buff FX links broke loading a save holding the active buff even with Flight) is fixed in b847dec. Failed attempts are preserved and listed.

Self-review: inspected the full diff (Core, FlySpell registration and verification order, SourceOf recognition, FlightApi additions, Main option and install, harness scenarios and trial wiring, lab script changes for Flight-absent trials and transfer of a writer without a position record). Corrected during development: buff FX links (product), Flight-absent detection, ordinary walk check. Limits: casting is driven by injected game operations (level-up controller, memorize, rest, UnitUseAbility), not physical input; Extend/metamagic not exercised; the Wizard body's Intelligence is set to 16 as labelled test setup; the two FlySpell postfixes stay after unload (documented: the library one is inert after its single pass; the localization one keeps text across a language change). Takeoff, pricing, descent and airborne saves are Stages B-D.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | 118 s | 627 behavior, 7 build-input and 86 runtime-lab self-tests on f378e27. |
| scripts/runtime/Invoke-NativeGate.ps1 -Scenario s13-spell-survey\|s13-spell-cast -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks [-WithMods CallOfTheWild], lab driver on the isolated copy | no | pass | about 8 min | 5d4cb7c: survey 13/13 and cast 13/13 on both stacks (one Steam start-up abort retried). Injected game operations, not physical input. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent (-WriterRunId); with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | 5d4cb7c, fresh matching writers per stack. Flight alone: Flight-absent load refused as expected (the finding); Call of the Wild: loads identical without Flight. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | 5d4cb7c with the Fly registration off: 20/20 and 6/6 each. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-A.md
- docs/evidence/s13/STAGE-A.json
- docs/FLY-SPELL.md
- src/KingmakerFlight/Core/SpellSources.cs
- src/KingmakerFlight/Native/FlySpell.cs
- tests/KingmakerFlight.Tests/SpellSourcesTests.cs
- tools/RuntimeHarness/FlySpellCast.cs
- tools/RuntimeHarness/SpellTrial.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
