<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r05-request part=1/1 sha256=d8e26b652b8a57b0d842d16116c49dc372b57cf8a1f53c08d65d6cf522791e9b -->
### Claude — review request — round 5 — candidate `c09fcfcd87`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r05-7e71c9` |
| Checkpoint | `final` (final) |
| Candidate H | `c09fcfcd87b477d65121717d8ec9627a5cd1bb59` |
| Target B (`claude/flight-s13-spell`) | `8c8ec760dec27989367629fb58685555c5be5d50` |
| Merge base M | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Mission | `b-control` sha256 `689b740098` |
| Workflow | `9cf8767193` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1ef6fb4d-7ebd-49ee-b682-a9090e7f8a86`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Stage B round 5: corrections for R1-F9, R4-F1 and R4-F2 on tested source d1d2d40 (product DLL f6b7592b, harness 7b0dc227), with every Stage B scenario and regression requalified on both stacks on that one build (R4-F1). The later commit adds round 5's sanitized records as fixtures, the extended self-test, the evidence and docs (no product, harness or verdict change).

R1-F9: the verdict requires the cast and every cycle effect live (active, unsuppressed, time left, a non-empty caster and instance) and the takeoff, landing and second-takeoff clicks to name the recipient (the budget record now names it). R4-F2: the mixed-source cell ends the turn it inherits and runs in a fresh turn begun airborne on the spell, checked at the spell's 18.288 m (it had reused the restricted turn, whose threshold was 9.144 m). R4-F1: the full Stage B set on one build; the Wings several-pieces residual is documented precisely in STAGE-B.md: the earlier 2026-12-14 attribution was wrong (that run predates 472aae5) and is withdrawn; ProgressCharge is unchanged in Sprint 13 (all settlement commits are in main); the residual appears when the engine walks that 7.069 m route beyond about 7.25 m. On d1d2d40 both stacks' s07-budget-open passed (walks 7.063 and 7.108 m); the two kept failures (20261218T113759Z on 41a47f8, 132647Z on 726c038) walked 7.2629 and 7.2647 m. The residual stays an open Sprint 8 settlement limit for the owner (it overcharges about 1 cm, never undercharges).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 648 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on c09fcfcd87b477d65121717d8ec9627a5cd1bb59. |
| Invoke-NativeGate.ps1 every Stage B scenario and regression on both stacks (s13-fly-budget-pilot-open, s13-fly-budget-open, s13-fly-play-open, s07-travel-open, s13-spell-cast, s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open; s13-fly-unrequested-open on Call of the Wild) | no | pass | about 75 min | d1d2d408fccf6291701f25f3d3976692eb881981. Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed, speed and Wings grants. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

**Repair diagnosis for R1-F1**
- underlying blocker — The Stage B verdicts accepted evidence whose identity they did not check: the UI actor was a self-declared field, the drawn mark was not read, and the cycle's effects were compared with each other rather than with the original cast.
- why repairs failed — Rounds 2 to 4 added measurements and identity checks for the UI and the cast instance but still accepted a non-live effect, an empty caster matching throughout, and cycle clicks without a recipient; round 4 also left the qualification on two builds.
- required property — Every claimed UI observation is tied to the recipient's own drawn slot and its drawn state, and every spell reading after the cast is the cast's own effect (blueprint, caster, caster level, instance, live, time not reset).
- changed approach — Round 5 requires every cast and cycle effect live (active, unsuppressed, time left, caster and instance non-empty), binds the takeoff, landing and second-takeoff clicks to the recorded recipient, and requalifies every Stage B scenario on one build.
- new evidence — Round-5 fixtures of both stacks on d1d2d40 and the self-test negatives (suppressed, zero time, inactive cast, empty caster, other actors).

**Repair diagnosis for R1-F10**
- underlying blocker — The UI evidence described internal readings (a slot's IsActive, its hint text, the bar's slot lookup) and direct command clicks as drawn UI.
- why repairs failed — Round 4 labelled the UI cells; the remaining obligation was the regression set and the residual's attribution, which round 4 asserted without checking the run's commit against 472aae5.
- required property — Each public UI claim names what was observed: drawn UI with UGUI events, the command path, an internal reading or the drawn readout; anything not observed is labelled unobserved.
- changed approach — The full Stage B set ran on one build; the residual is documented from the settlement's own numbers and the run commits, and the wrong attribution is withdrawn.
- new evidence — STAGE-B.md: the residual table (walk, extra, residual, charged/quoted per run), the 0.1 m holdback, and the d1d2d40 runs.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:1878-1881 (R1-F9) — The cast and cycle effects must be live, with a caster.
- `source` scripts/runtime/FlightLab.Common.ps1:1870-1875 (R1-F9) — The cycle's clicks bound to the recipient.
- `source` tools/RuntimeHarness/FlyBudgetRound2.cs:182-190 (R4-F2) — The mixed-source cell in a fresh turn.

**Evidence delta (cited before (not new)):**
- `observation` docs/evidence/s13/STAGE-B.md (R1-F9, R4-F1, R4-F2) — Round-5 runs of every Stage B scenario on both stacks on one build, the residual investigation and the failures kept.
- `gate` test#ee23aed1c6 (R1-F9, R4-F2) — Offline tests and the extended Stage B verdict self-test.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-B.md
- docs/evidence/s13/STAGE-B.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md

**Prior findings to assess:** `R1-F9`, `R4-F1`, `R4-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
