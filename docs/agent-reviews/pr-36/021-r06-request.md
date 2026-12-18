<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r06-request part=1/1 sha256=5dfa99c3607ea344b34e4ea60dcd2d305c087e1042d87fdba249c6585f57f181 -->
### Claude — review request — round 6 — candidate `bc2fa2c7ae`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r06-ba4047` |
| Checkpoint | `final` (final) |
| Candidate H | `bc2fa2c7ae020ace9da170ec9ea111a7edaf5873` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 6 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 6 (gate and fixtures only): corrections for R1-F7 and R5-F1. The product DLL (c288d92a) and harness are byte-identical to round 4's tested source 0ba27fc (no C# change), so the round 4 native records stand; the round 6 verdict was re-applied to all 14 unreduced private originals and each passes.

R1-F7: (1) Diagnostic content: every retained line must be typed and carry content after its type; the recorded load problem must be exactly the harness's own classification of the retained lines (Get-ExpectedLoadProblem mirrors SpellStateCheck.LoadProblem: its keywords or a 32-digit GUID; the first such line, cut to 200 characters), or null when none bears on the load; with the earlier count, cap and LoadGameException consistency. (2) Character state: every member of the writer's and every successful reader's party must carry a meaningful unrelated state (integer level, at least 1 hit point, all six ability scores, features and equipment present, on the ground; a level-0 member with 1 hit point is a real member of the fixture's party), and the absent writer's post-walk party is compared by unit with the party it loaded, including that state. (3) Spellbooks: the pinned Call of the Wild stack must show exactly its observed eight books on the Sorcerer/Wizard list (the five vanilla plus ArcanistMemorizationSpellbook, ArcanistSpellbook, CrossbloodedSorcererSpellbook), in both the inventory and the survey; Flight alone exactly the five. New negatives through Get-RunVerdict with every label passing: a reader with a missing-blueprint warning and a null load problem, lines reduced to their type prefixes, a refusal naming an unrelated retained line, a post-walk member whose unrelated state changed, an ungrounded post-walk member, post-walk states substituted between characters, a reader member without ability scores, and Call of the Wild inventory and survey reduced to the vanilla books (and the reverse on Flight alone); the earlier negatives are retained.

R5-F1: the sanitizer now reduces every logged line wherever a record repeats it (a check's data as well as the trial's diagnostics) to its type and the load-relevant words by the harness's own classification (plus NullReferenceException), so reduced lines classify as the originals did; it refuses to write a fixture containing engine text markers. A scan of all 14 fixtures finds no unreduced typed line and none of the markers (AssetBundle, StreamingAssets, stack frames, Kingmaker.Player, the engine messages, paths). Limit: round 5's commit 781e63c still contains the unreduced copies in its check data; branch history is not rewritten (no force-push), and the current head carries none.

Self-review: applied the new verdict to the unreduced originals before committing; it flagged a real level-0, 1-hit-point party member, and the meaningful-state floor was set to accept it rather than the record being changed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 631 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on bc2fa2c7ae020ace9da170ec9ea111a7edaf5873, including the fixture-based S13 verdict test. |
| Get-SpellProblems over the 14 unreduced round 4 native records (both stacks) | no | pass | seconds | Private originals of the committed fixtures; product and harness unchanged since 0ba27fc. |

**Repair diagnosis for R1-F7**
- underlying blocker — The verdict checked diagnostics, state and inventory for presence and self-consistency but not against the harness's own semantics (how a problem is chosen, what a meaningful member state is, which books the pinned stack has), so plausible but wrong records still passed.
- why repairs failed — Round 5 compared retained lines with counts and outcome and the walked party with the loaded one only for spellbooks and shortcuts; it accepted any retained line as the problem, did not read unrelated member state, and checked Call of the Wild books only as a superset of vanilla.
- required property — The recorded load problem is the harness's own classification of the retained lines; every member's unrelated state is meaningful and survives the absent writer's walk unchanged by unit; each stack shows exactly its observed spellbooks; a record violating any of these fails Get-RunVerdict with every label passing.
- changed approach — Mirror the harness's classification and truncation in the gate and derive the expected problem from the lines; validate member state by value and compare it by unit through the walk; pin the exact observed book sets per stack; check each against the unreduced originals before committing.
- new evidence — Round 6 candidate bc2fa2c7ae020ace9da170ec9ea111a7edaf5873: Get-ExpectedLoadProblem and the member-state checks in scripts/runtime/FlightLab.Common.ps1; the fixture-based self-test rejecting a reader with a missing-blueprint warning and null problem, type-prefix-only lines, a refusal naming an unrelated line, changed, ungrounded and substituted post-walk member states, and Call of the Wild inventories and surveys reduced to vanilla books; the 14 regenerated fixtures each passing Get-RunVerdict.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:1692-1706 (R1-F7) — The gate's mirror of the harness's load classification and truncation.
- `source` scripts/runtime/FlightLab.Common.ps1:1645-1655 (R1-F7) — Every member's unrelated state required, meaningful and on the ground.

**Evidence delta (cited before (not new)):**
- `gate` test#ee23aed1c6 (R1-F7, R5-F1) — The gate on the round 6 candidate with the regenerated fixtures and the new negatives.

**Evidence references:**
- test#ee23aed1c6
- scripts/runtime/FlightLab.Common.ps1
- tests/runtime/Test-RuntimeLab.ps1
- tests/runtime/fixtures/s13
- docs/evidence/s13/STAGE-A.md

**Prior findings to assess:** `R1-F7`, `R5-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
