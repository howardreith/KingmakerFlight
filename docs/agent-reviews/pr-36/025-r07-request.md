<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-spell-20261217214137-e640 key=r07-request part=1/1 sha256=2e6f68baf2615a6cb9e1872f628f957b4cec9d2fe12ea4454649200fe127fa9c -->
### Claude — review request — round 7 — candidate `4705f5fc43`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-spell-20261217214137-e640-r07-e8d42a` |
| Checkpoint | `final` (final) |
| Candidate H | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Target B (`claude/flight-s12-unload`) | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Merge base M | `bc533af4ccc6a0fea5b4256b12794cdfd3981085` |
| Mission | `a-spell` sha256 `b13c6fae4c` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 7 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Round 7 (gate, tests and evidence text only): corrections for R1-F7 and R5-F1. Product DLL c288d92a and harness are byte-identical to round 4's tested source 0ba27fc; the round 7 verdict was re-applied to the 14 unreduced private originals and each passes.

R1-F7: the baseline (writer and every successful reader) now requires every member's identity, present and unique across the party, and in each member's state its current HP (an integer from 1 to its maximum) and both action inventories (abilities and toggles, present arrays, possibly empty), with the earlier level, maximum HP, six ability scores, features, equipment and grounding; a level-0 member with 1 hit point and an empty bar remain legitimate. New negatives through Get-RunVerdict with every label passing, on the Call of the Wild absent reader's non-caster member (empty bar, no effects): without its unit identity, without its current HP, without its abilities, without its toggles, and a repeated identity; all earlier negatives and the 14 positive fixtures are retained.

R5-F1: the five captured engine messages in SpellStateCheckTests.cs are replaced by synthetic lines of the same kinds that exercise the same classification (including a line saying a flag is 'missing', which is not a load word); STAGE-A.json's recorded load problem is reduced to its type and load words ('Exception|engine line (PostLoad, NullReferenceException, guid)') by the generator, the fixtures' rule. A scan of the current Sprint 13 tree (docs/evidence/s13, tests, scripts, the S13 harness files) finds none of the captured messages or stack frames; the remaining matches elsewhere in the repository are code identifiers (FogOfWarBlocker etc.), not diagnostics. The disclosure about round 5's commit 781e63c stands; history is not rewritten.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 631 behavior, 7 build-input and 86+1 runtime-lab (87) self-tests on 4705f5fc43a24d645479a9070f2fc87abd595273. |
| Get-SpellProblems over the 14 unreduced round 4 native records (both stacks) | no | pass | seconds | Private originals of the fixtures; product and harness unchanged since 0ba27fc. |

**Repair diagnosis for R1-F7**
- underlying blocker — The baseline enumerated the member fields it validated rather than requiring every field the per-member record defines, so a field never named (identity, current HP, the action inventories) could be missing on a member with nothing else to check, such as a non-caster with an empty bar.
- why repairs failed — Round 6 added meaningful-state checks for the fields the review named and kept per-unit comparisons keyed by an identity it did not itself require, so a missing or repeated identity, or a missing HP or inventory on an empty-bar member, still passed.
- required property — Every party member in every Sprint 13 save record carries a unique identity and the full recorded state (current and maximum HP, level, six ability scores, features, abilities, toggles, equipment, grounding), and a record missing any of these fails Get-RunVerdict with every label passing.
- changed approach — Check identity uniqueness across the party before per-member checks, require every field of the recorded member state (not only those previously named), and test the omissions on the non-caster, empty-bar member where nothing else would catch them.
- new evidence — Round 7 candidate 4705f5fc43a24d645479a9070f2fc87abd595273: the identity and state requirements in Get-SpellBaselineProblems and the five non-caster negatives (no unit, no hp, no abilities, no toggles, a repeated unit) rejected through Get-RunVerdict on the Call of the Wild absent-reader fixture; the 14 fixtures still pass.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:1644-1647 (R1-F7) — Every member identified, once, before the per-member checks.
- `source` tests/runtime/Test-RuntimeLab.ps1:2112-2117 (R1-F7) — The non-caster member's identity, current HP, abilities, toggles and a repeated identity rejected through Get-RunVerdict.
- `source` tests/KingmakerFlight.Tests/SpellStateCheckTests.cs:59-66 (R5-F1) — Synthetic engine lines exercising the same classification, in place of the captured messages.

**Evidence delta (cited before (not new)):**
- `gate` test#ee23aed1c6 (R1-F7, R5-F1) — The gate on the round 7 candidate.

**Evidence references:**
- test#ee23aed1c6
- scripts/runtime/FlightLab.Common.ps1
- tests/runtime/Test-RuntimeLab.ps1
- tests/KingmakerFlight.Tests/SpellStateCheckTests.cs
- docs/evidence/s13/STAGE-A.json

**Prior findings to assess:** `R1-F7`, `R5-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
