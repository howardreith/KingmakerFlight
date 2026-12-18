<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r02-request part=1/1 sha256=42bfae101d8daca04ae52c2bb38449e241edf5544db4b38a7820492848418f45 -->
### Claude — review request — round 2 — candidate `9fc105b454`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r02-218b73` |
| Checkpoint | `final` (final) |
| Candidate H | `9fc105b4546ffc69ddd46bdfc886c4e286439486` |
| Target B (`claude/flight-s13-spell`) | `8c8ec760dec27989367629fb58685555c5be5d50` |
| Merge base M | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Mission | `b-control` sha256 `689b740098` |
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

Stage B round 2: corrections for R1-F1..F11, requalified on both stacks on tested source e1cc1f59b9db78a1bb65427ec1eb251fe26a3925 (product DLL a7bfffed, harness c7563472); 9fc105b4546ffc69ddd46bdfc886c4e286439486 adds only Stage B's sanitized native records as gate fixtures, the verdict self-test and the regenerated evidence and docs (product and harness unchanged).

Product (83548de, e1cc1f5): R1-F1 the turn budget's speed is the flight's (FlightApi.FlightSpeedMps: airborne on the spell its 60/40 ft, and for its takeoff from the ground the same; the Wings unchanged), a spell takeoff above 0.5 m is the 0.5 m takeoff plus the climb at the spell's rate (ControlContext.TakeoffClimbFactor), and TryTakeOff on the spell follows the command path (admission, overload, prices). R1-F2 the pilot's turn record samples the normal move at the flight's speed and resets it when a flight begins (TurnTravel.FlightBegan), keeping distance, failures and bends. R1-F3 aimed orders, held presses (Wings and Fly) and panel plans carry their terms (speed, the exact source instance, the flight serial and the turn serial: FlightApi.OrderTerms) and are refused when the terms changed (AimApproval.TermsChanged). R1-F4 the Wings action chooses among the Wings only, in its hint, press, click and delayed activation (FlightSourceRegistry.WithWingsOnly); it refuses a flight held by the spell ('Wings: refused: flying on the Fly spell; land with its own Fly command first'); its icon is lit only for a Wings flight; the panel's status names the bound source. R1-F5 the command moves to the next empty slot when a shortcut fills its place (the bar is redrawn on a change of place); on a bar with no empty slot (140) it is drawn over the last slot without touching that slot's stored shortcut, and drops onto it are refused. R1-F6 spell flight is admitted only in a lab run whose request was accepted (FlySpell.FlightAdmitted): elsewhere Call of the Wild's Fly stays an ordinary, verified, recognized spell with no command, no source and no resume, and the Wings work. R1-F7 the landing quote names the whole drop as the altitude and half of it as the cost, the same text as the execution. R1-F8 TrySetAltitude checks availability and the unit before the controller or the rates.

Native (harness 8326b7d..e1cc1f5), both stacks, as in docs/evidence/s13/STAGE-B.md: R1-F10 the command observed through the game's UI (the slot drawn for the recipient, the spell's own sprite, title, light, the drawn hover text, UGUI press and release for takeoff and landing, holds across an order, selection and effect change doing nothing, drag refused, unrelated shortcuts unchanged and usable, one-free and full bar), the Wings toolbar beside the spell, and the pilot's forced roll drawn ('Fly d20 20 +8 = 28 vs DC 15: success'). R1-F11 a full move at 60 and 40 ft (17.888 and 11.792 m travelled, 0.4 m left, engine movement time), a stopped order settling once, and under the pilot a priced right-angle corner. R1-F1/F2/F3 cells: the spell's takeoff from a ground-start turn charged 0.5/6.096 s (explicit and generic), exactly affordable and 10 cm short, overload refused, a 1.5 m takeoff charged 2.5 m at the spell's speed, the flight's threshold 18.288 m (pilot), a 6 m flight forecasting and rolling slow flight, a stale approval after a 60 to 40 ft change refused with nothing spent and a fresh one carried out, a hold across a turn doing nothing. R1-F6 the negative control s13-fly-unrequested-open on Call of the Wild.

R1-F9 the gate reads each scenario's own record (its stage record, complete at the end) for the stack: Get-FlyPlayProblems, Get-FlyBudgetProblems (pilot on and off distinguished by their own prices and rolls) and Get-FlyUnrequestedProblems; the positive fixtures are Stage B's native records of both stacks (tests/runtime/fixtures/s13b, sanitized as Stage A's), each passing Get-RunVerdict, and every named negative is rejected through Get-RunVerdict with all labels passing: removed or empty measurements, a mismatched actor or effect, exchanged pilot-mode payloads, wrong-stack identity, stale cycle state and contradictory numbers.

Self-review: re-read the product diff for the source choice, preferred and Wings-only scopes, the terms and the overlay; applied the new verdicts to the real records of both stacks before integrating them. Found and fixed during qualification (kept among the failures): an overload set three frames before the click was recomputed by the game (now set and clicked in one frame), a hold across a turn reached a rebuilt slot (judged by what happened), the threshold exists only under the pilot, Call of the Wild's sprites are unnamed (compared by reference), and the engine's walk overruns a level order's total by up to about 15 cm (level orders within 20 cm; reconciled orders within 15 cm). Limits: physical input, controller delivery and destination previews with Fly not observed natively; CL 6's +9 offline; spell flight stays lab-only until Stages C and D complete; s03-source-play fails identically on Stage A's build (the fast-start fixture's higher airspace is unverified): pre-existing, not a Stage B change.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 644 behavior, 7 build-input and 87+1 runtime-lab (88) self-tests on 9fc105b4546ffc69ddd46bdfc886c4e286439486. |
| Invoke-NativeGate.ps1 s13-spell-cast, s13-fly-play-open, s13-fly-budget-open, s13-fly-budget-pilot-open, both stacks; s13-fly-unrequested-open on Call of the Wild | no | pass | about 30 min | e1cc1f59b9db78a1bb65427ec1eb251fe26a3925. Injected game operations and UI events; no physical input. |
| Invoke-NativeGate.ps1 s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open, both stacks | no | pass | about 15 min | e1cc1f59b9db78a1bb65427ec1eb251fe26a3925. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Native/FlightApi.cs:1290-1300 (R1-F1) — The flight speed used by the turn budget, including a spell takeoff from the ground.
- `source` src/KingmakerFlight/Core/TurnTravel.cs:98-101 (R1-F2) — The threshold reset at the flight speed when a flight begins.
- `source` src/KingmakerFlight/Native/FlightApi.cs:1305-1320 (R1-F3) — The terms an order is shown and approved on.
- `source` src/KingmakerFlight/Native/FlightSourceRegistry.cs:250-256 (R1-F4) — The Wings action chooses among the Wings only.
- `source` src/KingmakerFlight/Native/FlyActionBar.cs:220-229 (R1-F5) — The command placement with the full-bar overlay.
- `source` src/KingmakerFlight/Native/FlySpell.cs:63-63 (R1-F6) — Spell flight admitted only after an accepted lab request.
- `source` tests/KingmakerFlight.Tests/FlySpellFlightTests.cs:149-163 (R1-F7) — The landing quote and execution name the whole drop and its half cost.
- `source` src/KingmakerFlight/Native/FlightApi.cs:907-916 (R1-F8) — Availability and the unit checked first.
- `source` scripts/runtime/FlightLab.Common.ps1:1760-1815 (R1-F9) — The play verdict reading the scenario record.

**Evidence delta (cited before (not new)):**
- `observation` docs/evidence/s13/STAGE-B.md (R1-F1, R1-F2, R1-F3, R1-F4, R1-F5, R1-F6, R1-F10, R1-F11) — Native round 2 on both stacks with run IDs and failures kept.
- `gate` test#ee23aed1c6 (R1-F1, R1-F2, R1-F3, R1-F4, R1-F7, R1-F9) — Offline tests and the Stage B verdict self-test.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-B.md
- docs/evidence/s13/STAGE-B.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F11`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
