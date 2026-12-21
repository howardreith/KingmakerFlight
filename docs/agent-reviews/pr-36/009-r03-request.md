<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r03-request part=1/1 sha256=7809f0a462b4e61d80865114f067448bccd5814c70c681ed6c5332f2098684ee -->
### Claude — review request — round 3 — candidate `9d9162eb44`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r03-ca1efd` |
| Checkpoint | `final` (final) |
| Candidate H | `9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 3: corrections for the four findings the round 2 review kept open (R1-F2, R1-F4, R1-F5, R1-F7), requalified on both stacks with fresh matching writers on tested source fc187bdd2e9991d3c2d50ca61aef4785b83772d7 (product DLL c288d92a, harness 8e65e9ee); 9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b adds only the regenerated evidence and docs. R1-F1, F3, F6 and F8 were verified in round 2 and are unchanged.

R1-F2: the inventory now takes the Wings identities from the product's compiled declarations (FlightSourceToggles, the 14 FlightSources.Supported buff GUIDs), not the resolution report a fresh process may not have filled. It checks all 14 are declared and resolve to buffs in the library, that the detector recognizes each with the set (positive control), that Bull's Strength's own buff (read from that ability's effect) is rejected (negative control), and records how many the detector finds by effect alone with an empty set. An incomplete or empty set fails the check and the gate (self-test).

R1-F4: the compatibility facts now include the command timing (one standard action, not full-round: UnitCommand.CommandType.Standard and not IsFullRoundAction) and the duration's rank calculation: the cast's ranks start at its caster level, and a ContextRankConfig for the duration's rank replaces it, so only none, or one whose base value is the caster level as is (AsIs, no minimum or maximum), keeps minutes per caster level. FlyGraph.Problem refuses a swift, move, free or full-round Fly and minutes per another rank (offline negatives), and the product records the existing Fly's timing and rank configs; the inventory reconfirms Call of the Wild's Fly as a standard action of minutes per caster level as is, still Verified, with Flight's own unlisted beside it.

R1-F5: the load listener is attached before the archive is opened and records every warning, error, assert and exception with its type (counts by type kept); SpellStateCheck.LoadProblem decides which bear on the load, and a warning about a missing reference counts as an error does (offline negatives). Each shortcut now records what it is bound to (the spell, ability, toggle or item blueprint) and whether that binding belongs to the character (the slot's unit and the spellbook, caster or owner behind it), and each Fly effect its activity and suppression; the comparison rejects a same-type substitution, a misbound or invalid shortcut, and a suppressed or inactive effect (offline negatives). The writer's own baseline is validated by the gate: one Wizard and one Sorcerer with the stack's Fly bound and usable on their bars, the Wizard's two prepared slots (one spent), the Sorcerer's known Fly, and the two active, unsuppressed effects from the expected casters.

R1-F7: the S13 verdicts now require each critical measurement: the inventory's graph, Wings identities and existing-spell facts; the survey's graph; the cast's preparation, cancellation, main-character recipient and slot and use expenditure; the writer's baseline; the readers' affirmative comparison, GUID scan, load diagnostics and party state; and the refusal's comparison, hashes, diagnostics, exact unresolved set, archive references and zero writes. An absent field is distinguished from a present empty one. The fast-start fixture's bytes are pinned for every S13 scenario at launch and in Assert-SpellRun. The self-test covers each named negative and runs a complete cast record and the same record with its measurement removed through Get-RunVerdict. fc187bd narrows the load filter after the first requalification: the fast-start fixture's own load logs the same 4 engine warnings and 3 engine errors (asset bundles, fog of war, a particle mesh 'missing read/write flag', lightmaps); only blueprint, GUID (word or 32-digit), serialization and load-failure lines bear on a load, and those engine lines are a recorded offline negative. The refused run 20261218T042505Z is kept among the failures.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 631 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 9d9162eb44d9eaa432ad21ebfe050bd8e6523e3b. |
| Invoke-NativeGate.ps1 s13-spell-inventory, s13-spell-survey, s13-spell-cast, both stacks | no | pass | about 10 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7. Injected game operations. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent; with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7, fresh matching writers per stack. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | fc187bdd2e9991d3c2d50ca61aef4785b83772d7. |

**Evidence delta (cited before (not new)):**
- `observation` docs/evidence/s13/STAGE-A.md (R1-F2, R1-F4, R1-F5) — Fresh inventories with the Wings identity set and controls, the existing Fly's timing and rank facts, and the missing-mod chains with typed load diagnostics, shortcut bindings and effect states, both stacks, fresh writers.
- `gate` test#ee23aed1c6 (R1-F4, R1-F5, R1-F7) — Offline negatives for timing, rank, warnings, substitutions, misbinding and suppression; gate self-tests for each incomplete or contradictory S13 record and substituted fixture bytes.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-A.md
- docs/evidence/s13/STAGE-A.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md
- src/KingmakerFlight/Native/FlySpell.cs
- src/KingmakerFlight/Core/SpellSources.cs
- tools/RuntimeHarness/SpellTrial.cs
- tools/RuntimeHarness/SpellStateCheck.cs
- tools/RuntimeHarness/FlySpellInventory.cs
- scripts/runtime/FlightLab.Common.ps1
- tests/runtime/Test-RuntimeLab.ps1

**Prior findings to assess:** `R1-F2`, `R1-F4`, `R1-F5`, `R1-F7`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
