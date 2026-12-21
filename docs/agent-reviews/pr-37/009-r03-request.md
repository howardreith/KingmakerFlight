<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa key=r03-request part=1/1 sha256=49eb811a6504c32a598f9416cec9b7050723338e4a4be49e905e6539f859218d -->
### Claude — review request — round 3 — candidate `eed63ac19c`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s13-control-20261218021101-a6fa-r03-c631c7` |
| Checkpoint | `final` (final) |
| Candidate H | `eed63ac19c4eed845ed7f33c7e98755e8503ab30` |
| Target B (`claude/flight-s13-spell`) | `8c8ec760dec27989367629fb58685555c5be5d50` |
| Merge base M | `4705f5fc43a24d645479a9070f2fc87abd595273` |
| Mission | `b-control` sha256 `689b740098` |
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

Stage B round 3: corrections for R1-F3, R1-F9, R1-F11 and R2-F1..F4, requalified on both stacks on tested source 41a47f8 (product DLL 97e11732, harness 1c60b09c). The later commits change no product, harness or verdict: Stage B's sanitized round-3 records as gate fixtures with the extended verdict self-test (set aside at the tested commit, whose fixtures predated the round-3 fields), the regenerated evidence and the corrected docs.

Product: R2-F1 the flight speed is the engine's effective speed (airborne on the spell ModifiedSpeedMps, the spell's 60/40 ft base times the unit's restrictions; on the ground for a spell takeoff the spell's base times the same restrictions). R2-F2 only a takeoff on the spell resets the turn's threshold (TurnTravel.FlightBegan(normal, onSpell)). R2-F3 a spell takeoff above 0.5 m meets the pilot's climb gate for the part above it, after the controller's precheck and before any charge. R1-F3 OrderTerms name the bound source while airborne and the prospective one on the ground; a panel press's view carries the terms (PanelView.Terms), so a press held across a redraw on changed terms does nothing; a climb key's pending confirmation carries its terms and previews again after a change.

Harness and verdicts: a restriction (the game's Slowed condition: both stacks' Fly make the flyer immune to difficult terrain) applied on the click's own frame for the stale approval, kept in force for the fresh order; the restricted takeoff and threshold; the climb key across a speed change; the minimum takeoff without a roll, the 1.5 m takeoff's DC 20 check, a forced failure and its refused retry; the whole-budget moves (budget less 1 mm) with the acting turn's last readings; the panel Confirm held across a same-price recast and redraw; the Wings retakeoff after a speed change in s07-travel-open; fresh caster and effect readings after the second takeoff; the UI actor; the engine's load speed; exact and short budgets and arrival; the drawn corner and sustain rolls. Docs: what each cell observed (drawn UI, command path, internal reading, drawn readout); the full bar is labelled as placement and the command's click, not the drawn bar; stack-specific ground speeds; the fresh-click conditions; restrictions; the takeoff check; the Wings threshold.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 2 min | 646 behavior, 7 build-input and 88 runtime-lab self-tests (87 at the tested commit; the extended Stage B verdict self-test at the head) on eed63ac19c4eed845ed7f33c7e98755e8503ab30. |
| Invoke-NativeGate.ps1 s13-fly-budget-pilot-open, s13-fly-budget-open, s13-fly-play-open, s07-travel-open, s13-spell-cast, s12-late-write, s03-hover-unload, s07-budget-open, s08-aim-steady-open on both stacks; s13-fly-unrequested-open on Call of the Wild | no | pass | about 95 min | 41a47f83b5646c630aa0ea16826c7cccf273f58e. Injected UGUI events, the command path and injected aiming input; forced dice; test-setup load, Slowed and speed changes. No physical input. Run IDs in docs/evidence/s13/STAGE-B.md and STAGE-B.json; failed attempts kept. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Native/FlightApi.cs:1292-1306 (R2-F1) — The effective speed, airborne and for a grounded spell takeoff.
- `source` src/KingmakerFlight/Core/TurnTravel.cs:104-107 (R2-F2) — Only a spell flight sets the threshold.
- `source` src/KingmakerFlight/Core/FlightControls.cs:365-377 (R2-F3) — The pilot's gate on the climb above 0.5 m, before any charge.
- `source` src/KingmakerFlight/Core/FlightPlan.cs:107-119 (R1-F3) — A panel press carries its terms.
- `source` src/KingmakerFlight/Native/FlightPilot.cs:230-234 (R1-F3) — A climb key confirmation carries its terms.
- `source` tools/RuntimeHarness/FlyBudgetRound2.cs:90-98 (R1-F3, R2-F1) — The restriction on the click's own frame.
- `source` tools/RuntimeHarness/FlyBudgetRound2.cs:176-178 (R1-F11) — The whole budget ordered.

**Evidence delta (cited before (not new)):**
- `source` scripts/runtime/FlightLab.Common.ps1:1861-1865 (R1-F9) — The effect and the caster read again after the second takeoff.
- `observation` docs/evidence/s13/STAGE-B.md (R1-F3, R1-F11, R2-F1, R2-F2, R2-F3, R2-F4) — Round-3 native runs on both stacks with run IDs, cell kinds and failures kept.
- `gate` test#ee23aed1c6 (R1-F9, R2-F2, R2-F3, R1-F3) — Offline tests and the extended Stage B verdict self-test.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s13/STAGE-B.md
- docs/evidence/s13/STAGE-B.json
- docs/FLY-SPELL.md
- docs/VALIDATION.md

**Prior findings to assess:** `R1-F11`, `R1-F3`, `R1-F9`, `R2-F1`, `R2-F2`, `R2-F3`, `R2-F4`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
