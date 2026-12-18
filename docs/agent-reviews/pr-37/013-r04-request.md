<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r04-request part=1/1 sha256=9c9da72a91bc1c303f8732d1998630ffa16e7add68c2ef5780016959a574dc3d -->
### Claude — review request — round 4 — candidate `977f6b0235`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r04-1ed7ef` |
| Checkpoint | `final` (final) |
| Candidate H | `977f6b0235993381f0658398ffdd9cf75a2e1127` |
| Target B (`claude/flight-s13-spell`) | `8c8ec760dec27989367629fb58685555c5be5d50` |
| Merge base M | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Mission | `b-control` sha256 `689b740098` |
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

Stage B round 4: corrections for R1-F9, R2-F4, R3-F1 and R3-F2, on tested source 726c038 (product DLL f6b7592b, harness dbb9a348), requalified on both stacks for the cells it changes (pilot-on and pilot-off budgets, play, the Wings travel and prices). The cast, the boundary, s12-late-write, s03-hover-unload and s08-aim-steady-open stand from round 3 (41a47f8): they do not run the changed threshold or takeoff-check code. The later commit adds round 4's sanitized records as fixtures, the extended self-test, the evidence and docs, and one verdict correction found by a new negative (a missing cast effect made an if-expression yield null; positive runs unaffected).

Product: R3-F2 the takeoff's climb check applies only to a takeoff on the spell (its takeoff climb factor is set only then). R3-F1 a turn keeps the unit's own baseline (its own speed at the turn's start, as before Sprint 13) beside the current threshold, and any non-spell flight is judged at it, also after a spell flight in the same turn.

Harness and verdicts: R1-F9 the recipient's own drawn slot (its unit) and its drawn active mark off/on/off; the Wings toolbar's drawn marks for both icons in both states; the cast's own effect (blueprint, caster, caster level, instance, live, time not reset) through the landing and the second takeoff; a mixed-source pilot turn (Fly lands, Wings granted, a Wings takeoff to 1.5 m charged 1.5 m with no roll, 7 m on the Wings judged at the turn's own threshold: routine, no check). R2-F4: the Wings toolbar row separates UGUI clicks and drawn marks from the slots' hint text (internal) and the Fly command's own click; the caster's absence is the bar's slot lookup; the Wings icon's drawn tooltip is unobserved.

Kept: Flight alone's s07-budget-open on 726c038 failed once (10/11) with the Wings 40 ft several-pieces residual (10.8 mm), shown pre-existing (20261214T233727Z, before Sprint 13; 3 of 21 runs on this machine); it was not rerun on this build (the lab moved on to Stage D); the scenario passed on 41a47f8 and on Call of the Wild with 726c038.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 648 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on 977f6b0235993381f0658398ffdd9cf75a2e1127. |
| Invoke-NativeGate.ps1 s13-fly-budget-pilot-open, s13-fly-play-open, s13-fly-budget-open, s07-travel-open, s07-budget-open on both stacks | no | fail | about 35 min | 726c03800c0c243812dc8e3da8bd679b32e5cdf9. Every cell passes on both stacks except Flight alone's s07-budget-open (pre-existing Wings residual, kept). Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed, speed and Wings grants. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

**Repair diagnosis for R1-F1**
- underlying blocker — The Stage B verdicts accepted evidence whose identity they did not check: the UI actor was a self-declared field, the drawn mark was not read, and the cycle's effects were compared with each other rather than with the original cast.
- why repairs failed — Rounds 2 and 3 added measurements (budgets, arrival, drawn rolls, fresh readings) but kept identity implicit, so a record with the right numbers on the wrong slot, mark or caster still passed.
- required property — Every claimed UI observation is tied to the recipient's own drawn slot and its drawn state, and every spell reading after the cast is the cast's own effect (blueprint, caster, caster level, instance, live, time not reset).
- changed approach — The verdict reads the slot's unit and drawn active mark from the record (off, on in flight, off landed), both icons' drawn marks beside each other, and compares each cycle effect field by field with the cast's; a negative per identity field.
- new evidence — Round-4 records of both stacks with those fields; the self-test negatives (slot unit, mark removed or inverted, cast removed, another caster with the instance kept).

**Repair diagnosis for R1-F10**
- underlying blocker — The UI evidence described internal readings (a slot's IsActive, its hint text, the bar's slot lookup) and direct command clicks as drawn UI.
- why repairs failed — Round 3 relabelled the full bar but left the Wings toolbar row and the caster's absence described as drawn.
- required property — Each public UI claim names what was observed: drawn UI with UGUI events, the command path, an internal reading or the drawn readout; anything not observed is labelled unobserved.
- changed approach — The harness records the drawn active marks for the Wings toolbar row and the verdict requires them; the row separates UGUI clicks and drawn marks from hint text (internal), the Fly command's own click (command path) and the caster's slot lookup; the Wings tooltip is marked unobserved.
- new evidence — STAGE-B.md rows and the play records' wingsState/flyState marks on both stacks.

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Core/FlightControls.cs:366-367 (R3-F2) — The takeoff gate scoped to the spell.
- `source` src/KingmakerFlight/Core/TurnTravel.cs:119-129 (R3-F1) — A non-spell flight returns to the turn's own baseline.
- `source` src/KingmakerFlight/Native/FlyReadings.cs:147-165 (R3-F1) — The unit's own normal move without the spell.
- `source` scripts/runtime/FlightLab.Common.ps1:1870-1878 (R1-F9) — The cast's effect through the cycle.
- `source` scripts/runtime/FlightLab.Common.ps1:1783-1789 (R1-F9) — The slot owner and the drawn mark.

**Evidence delta (cited before (not new)):**
- `source` tools/RuntimeHarness/FlyBudgetRound2.cs:179-191 (R3-F1, R3-F2) — The mixed-source pilot turn.
- `observation` docs/evidence/s13/STAGE-B.md (R1-F9, R2-F4, R3-F1, R3-F2) — Round-4 native runs on both stacks, the relabelled rows and the failures kept.
- `gate` test#ee23aed1c6 (R1-F9, R3-F1, R3-F2) — Offline tests and the extended Stage B verdict self-test.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-B.md
- docs/evidence/s13/STAGE-B.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md

**Prior findings to assess:** `R1-F9`, `R2-F4`, `R3-F1`, `R3-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
