<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r04-request part=1/1 sha256=246b634964fad174d4eea74adebbde211779bc23cc9dcdcbe34b83298ac974ae -->
### Claude — review request — round 4 — candidate `63c0947686`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r04-0e2eb9` |
| Checkpoint | `final` (final) |
| Candidate H | `63c094768609e6ac4a6a4d8c1e70f07ff686a055` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 4: corrections for the two findings round 3 kept open (R1-F5, R1-F7), requalified on both stacks with fresh matching writers on tested source 0ba27fcd0c03bb8d9569c87caca694255b7f7a51 (product DLL c288d92a, unchanged from round 3; harness f3fc9165); 63c0947 adds only the regenerated evidence and docs. R1-F1, F2, F3, F4, F6 and F8 are verified and unchanged.

R1-F5: each shortcut now also records, for a prepared spell, the exact slot it holds (level:index within its spellbook's own prepared slots:available or spent), and for every shortcut the engine's own reading: GetResource (for a prepared spell, the available prepared copies the engine pools for that spell) and the engine's availability (MechanicActionBarSlot.IsNotAvailable, with the reason when unavailable). The writer's baseline and every successful reader's party must have the Wizard's Fly shortcut holding its available copy with the engine offering exactly one use and counting it available. Offline negatives: the shortcut moved to the spent copy, the engine offering no use, and a stale copy outside the spellbook, each while the spellbook keeps the same two Fly entries. Observation, both stacks: in every writer and every successful cold reader (Flight alone: write/read; Call of the Wild: write/read/absent/absent-write/return), the Wizard's shortcut holds slot 3:0:available, the engine offers 1 use and counts it available; the spent copy 3:1 is not the one held.

R1-F7: the S13 gate now also validates the Wizard's and Sorcerer's level-up selections (class, class level, list level 3, Fly offered and chosen, caster level), the grounded control (source measurement present and null, height 0) and the injection control, the full survey graph (type, range, action, school, list, duration rate, spell and dispel flags, FX links) and both hook records (before, after present, unload returned), every successful reader's party against the same baseline as the writer's (roles and stack-specific spell identities), the typed load diagnostics (lines and counts present), and the refusal's affirmative archive comparison (archiveUnchanged true, archiveComparison byte-identical or load counter only, consistent with the input, after and counted hashes). The positive fixtures are complete records for both stacks; every named negative keeps all passing labels and is rejected through Get-RunVerdict: null level-up data, a graph reduced to its verdict, a missing hook-after measurement, four empty reader members and a wrong-stack returning reader, a reader whose prepared shortcut lost its use, missing load diagnostics, an absent or false archive comparison, a conflicting counted hash, and a byte-identical claim with differing hashes.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 631 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 63c094768609e6ac4a6a4d8c1e70f07ff686a055. |
| Invoke-NativeGate.ps1 s13-spell-inventory, s13-spell-survey, s13-spell-cast, both stacks | no | pass | about 10 min | 0ba27fcd0c03bb8d9569c87caca694255b7f7a51. Injected game operations. |
| Invoke-NativeGate.ps1 s13-learn-write -> s13-learn-read / s13-learn-absent; with CotW also s13-learn-absent-write -> s13-learn-return | no | pass | about 12 min | 0ba27fcd0c03bb8d9569c87caca694255b7f7a51, fresh matching writers per stack. |
| Invoke-NativeGate.ps1 s12-late-write and s03-hover-unload, both stacks | no | pass | about 6 min | 0ba27fcd0c03bb8d9569c87caca694255b7f7a51. |

**Repair diagnosis for R1-F5**
- underlying blocker — The Stage A missing-mod verdicts recorded labels and selected identities but not the engine-level facts that decide whether the restored state is actually usable or the record complete: which prepared copy a shortcut holds and whether the engine still offers its use, and, in the gate, whether each required measurement was present rather than merely not contradicted.
- why repairs failed — Each earlier repair added a measurement and a verdict for it but inferred usability from book membership and validated only the fields the previous review named; positive gate fixtures were abbreviated, so missing data still passed the scenario validator and the full verdict path was not exercised for each omission.
- required property — A save's restored prepared shortcut must demonstrably hold the available copy with the engine offering its use, on the writer and every successful reader of both stacks; and a Sprint 13 record lacking any critical measurement, or contradicting its own hashes, must fail Get-RunVerdict while all its labels pass.
- changed approach — Measure the engine's own view instead of inferring it: record the exact held slot (level:index:available/spent), GetResource and IsNotAvailable for every shortcut, and apply one baseline predicate to the writer and every reader. In the gate, require presence (not just absence of contradiction) of each measurement, record the refusal's archive comparison explicitly and check it against the hashes, and test complete fixtures plus each single omission through Get-RunVerdict.
- new evidence — Round 4 native series on 0ba27fc (Flight alone 20261218T051358Z..051917Z; Call of the Wild 20261218T051959Z..052912Z): the Wizard's shortcut holds slot 3:0:available with uses 1 and engine available in every writer and successful reader; refusal 051730Z records archiveComparison 'load counter only' consistent with its hashes. Gate self-test 'the Sprint 13 verdicts read the measurements...' now rejects 40+ single omissions through Get-RunVerdict with complete positive fixtures for both stacks.

**Evidence delta (new since the previous review):**
- `source` tools/RuntimeHarness/SpellTrial.cs:336-366 (R1-F5) — Each shortcut records the exact prepared slot it holds (level:index:available or spent), the engine's GetResource and IsNotAvailable; the measurement the restored-usability observation rests on.
- `source` scripts/runtime/FlightLab.Common.ps1:1779-1784 (R1-F7) — The refusal's affirmative archive comparison is required and checked against the input, after and counted hashes.

**Evidence delta (cited before (not new)):**
- `observation` docs/evidence/s13/STAGE-A.md (R1-F5) — The Wizard's restored shortcut holds the available prepared copy (3:0) with the engine offering one use, in every writer and successful reader on both stacks, fresh writers.
- `gate` test#ee23aed1c6 (R1-F5, R1-F7) — Offline shortcut negatives; gate self-tests with complete fixtures and every named negative rejected through Get-RunVerdict.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-A.md
- docs/evidence/s13/STAGE-A.json
- docs/VALIDATION.md
- tools/RuntimeHarness/SpellTrial.cs
- tools/RuntimeHarness/SpellStateCheck.cs
- scripts/runtime/FlightLab.Common.ps1
- tests/runtime/Test-RuntimeLab.ps1
- tests/KingmakerFlight.Tests/SpellStateCheckTests.cs

**Prior findings to assess:** `R1-F5`, `R1-F7`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
