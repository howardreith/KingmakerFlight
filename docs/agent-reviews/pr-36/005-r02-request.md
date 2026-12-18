<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r02-request part=1/1 sha256=eaa9b49fd38a73616668b6c2b7174834282d8ace60c3b2e7791c90d968fddc68 -->
### Claude — review request — round 2 — candidate `68f07577a6`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r02-609af8` |
| Checkpoint | `final` (final) |
| Candidate H | `68f07577a6259086b1b6035e6ca3d80d437e7020` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 2: corrections for R1-F1..F8, requalified on both stacks with fresh writers on tested source 9e16008b157554a296b86347b17e8823713936b9 (product DLL b0c7fd6d, harness ef730cec); 68f07577a6259086b1b6035e6ca3d80d437e7020 adds only the regenerated evidence and docs.

R1-F1: the player option is gone (FlightSettings.FlySpell and its UMM toggle removed; a stale Settings.xml element is ignored by the loader's deserializer). Flight's own Fly is registered only on a lab request accepted inside a process the lab launched in its isolated copy (the launcher's -kmfRequest argument and the copy's own company identity, FlySpell.RequestFromLab); every ordinary session registers nothing. Docs name the tested recovery configuration (Flight returned in the configuration that wrote the save: a lab run of the same build with the lab registration) and the fast-start fixture, never written by any trial, as the pre-learning recovery save; the missing-mod refusal stays a normal-use blocker for Flight's own Fly.
R1-F2: new s13-spell-inventory runs with no request (registration Off, Flight GUIDs unheld, text and hooks absent) and finds flight-granting abilities by their effect (AddFlying in any assembly, Wings identities, Airborne), with every list and level, the buff component assemblies (ownership) and unreadable blueprints; the debug jumps are recorded present, unlisted and excluded. The post-registration survey stays separate.
R1-F3: Flight's Fly joins only the Sorcerer/Wizard list (FlightFlyLists has one entry; survey, tests and docs aligned; specialist/Thassilonian lists untouched, documented).
R1-F4: ExistingFly Absent/Verified/Incompatible; FlyGraph.Problem verifies identity, spell type, harmless touch flags, school, list component and membership, one apply-buff action to the target (not the caster), minutes per caster level (rank, no fixed dice, not permanent, not seconds), dispellable spell effect and AddFlying from CallOfTheWild; any other listed Fly or a failed graph is Incompatible: Flight's own is Withheld and the other is not recognized; a missing or levelless Sorcerer/Wizard list gives ListUnavailable (never reported listed). Offline negative cases cover 22 single-fact defects.
R1-F5: the trials record every party member by identity (known spells by GUID per level, prepared slots with availability, spontaneous uses, bar entries with type, spell GUID and usability from their spellbook, Fly effects, and level, HP, six scores, features, abilities, toggles, equipment, ground) and compare it exactly with the producer's own record (SpellStateCheck.Difference, linked into the offline tests with equal-count substitution, dead shortcut, moved shortcut, unrelated change and lost effect negatives). Load warnings are collected throughout every load; every archive GUID that resolves to no blueprint is listed; successful loads require none.
R1-F6: the refused branch compares the input archive after the attempt with the original (byte-identical or the load counter only), requires zero writes, no control, the game's LoadGameException, Flight references in the archive and exactly Flight's two GUIDs unresolved (SpellStateCheck.RefusalProblem, with archive-mutation, foreign-unresolved, missing-exception, write and control negatives offline).
R1-F7: Get-SpellProblems reads the measurements of every S13 scenario (stack and owner, caster and recipient identities, CL and time left, the exact dispel, registration and list, hooks after unload, each trial's outcome, comparison, walk and refusal proof); Assert-SpellRun refuses any fixture but the fast-start master and any stack but none or the pinned Call of the Wild build for S13 scenarios. Runtime self-tests cover valid records on both stacks and the negatives Codex listed.
R1-F8: the localization hook is installed only when Flight's own Fly is registered; the library hook removes itself after its single pass; FlySpell.Remove joins the unload sequence. Natively on both stacks: no hook and no text in ordinary (inventory) runs, the localization hook only in registered (survey) runs, none after a successful loader unload; s12-late-write and s03-hover-unload pass on the repaired product. A defect found on the way (the loader's Harmony throws when asked about a never-patched method) is fixed in 9e16008.

Self-review: inspected the full round diff (FlySpell resolution order, RequestFromLab acceptance, Remove/Owned, Core FlyGraph and Plan, harness inventory, trial state and refusal, PS verdicts and guard). Limits unchanged: casting is driven by injected game operations; the cause of the refused load is bound to the observed unresolved GUIDs and the game's exception, the failing deserialization itself is not visible.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 630 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 68f07577a6259086b1b6035e6ca3d80d437e7020. |
| Invoke-NativeGate.ps1 s13-spell-inventory, s13-spell-survey, s13-spell-cast, both stacks | no | pass | about 10 min | 9e16008b157554a296b86347b17e8823713936b9. Injected game operations. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent; with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | 9e16008b157554a296b86347b17e8823713936b9, fresh matching writers per stack. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | 9e16008b157554a296b86347b17e8823713936b9 (the unload sequence now removes the spell hooks). |

**Evidence delta (new since the previous review):**
- `observation` docs/evidence/s13/STAGE-A.md (R1-F2, R1-F5, R1-F6, R1-F8) — Inventory by effect with registration off, identity-level missing-mod comparisons, the archive-proven clean refusal and the hooks before and after unload, both stacks, fresh writers.
- `source` tests/KingmakerFlight.Tests/SpellSourcesTests.cs (R1-F3, R1-F4) — One list; tri-state plan; 22 graph negatives.
- `source` tests/runtime/Test-RuntimeLab.ps1 (R1-F7) — Valid records on both stacks and the listed negatives rejected.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-A.md
- docs/evidence/s13/STAGE-A.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md
- src/KingmakerFlight/Native/FlySpell.cs
- src/KingmakerFlight/Core/SpellSources.cs
- tools/RuntimeHarness/SpellStateCheck.cs
- tools/RuntimeHarness/FlySpellInventory.cs
- scripts/runtime/FlightLab.Common.ps1

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
