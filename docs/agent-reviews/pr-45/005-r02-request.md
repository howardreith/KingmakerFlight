<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4 key=r02-request part=1/1 sha256=ceb68c509fa40c6c3d28559771aa543ee63ce41182eb23375a1e3eedffe20c8d -->
### Claude — review request — round 2 — candidate `c078fb430c`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s17-qualify-20261225210424-5bf4-r02-2f9074` |
| Checkpoint | `freeze-2` (intermediate) |
| Candidate H | `c078fb430c8aad717f45ef8d2985a3bf55ae3463` |
| Target B (`claude/flight-s16-playtest`) | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Merge base M | `92f49a0b48cb9f00d121940e49770bbf3bbb9e68` |
| Mission | `flight-s17-c2` sha256 `57063be9d5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 15 |

**Scope:** Stages 1-3 (R44-R50) and Stage 4 items 1-3: the second frozen candidate, three complete passes on both stacks, all published, status by owner item under rules 1 and 4-8, and 'What Howie should find' items 1-5.

**Exit conditions:**
- R44, R45 and R46: cause, fix, test and cell, each tied to a commit, with the cell read on the frozen candidate.
- R47 tried in every lab-drivable cell it names before any is called an owner check (rule 8); R48 preconditions each fixed, or blocked after two attempts with what was tried and what the game did.
- R49 page corrections made; each R50 item done or the reason it was not given in the handoff.
- One frozen commit with gate, candidate hashes and preflight recorded; three complete passes on both stacks (rule 6), all published; per-item status under rules 1 and 4-8 that the run records support.
- The private handoff has R29/Q4 at the top, per-item status, R44-R46 in four lines each, a shorter practice sheet, and what ran, what could not run and the commit of every result. Public evidence is sanitized.
- S17-2, S17-3 and S17-4 are recorded as pending, not as defects of this checkpoint.

**Developer summary:**

Checkpoint freeze-2 (continuation 2, Stages 1-3 and Stage 4 items 1-3). Second frozen candidate f5477ae: gate 822/7/111, preflight on both stacks, three complete passes on both stacks (82 launched runs a pass; 14 launch failures, all on Flight alone, each retried on the same commit to a reading; every cell has a reading in all three passes, rule 6). Published in docs/evidence/s17/FREEZE-2.md (01e3190) with every run ID. Status by owner item on f5477ae: items 1, 2 and 10 met; 3-9 not met, each with the cells that hold it back and their causes as far as the records show. R44-R46: cause, fix, test and cell (the R44 turn-based sill with the pilot off passes all six runs; R45's repeat open and grounded pass against the game's walker with Flight disabled; every reversal check passes in 24 runs, while the lab's Sprint 15 verdict fails on Q4's arrival overrun, up to 0.18 m in 15 of 24, and on the native inTime sample's quote 0.34-0.41 m over walk plus climb, not diagnosed). Six cells are blocked after two attempts (moving pad, lockout taken, turn-based arch, fallen wing hit, the R45 3 m control, the tavern start with the pilot on) and no third attempt was made. R29 and Q4 are the owner's and nothing is built for them. S17-2, S17-3 and S17-4 are pending (checkpoint final). Codex review was re-enabled by the owner's own message of 2026-12-25, quoted at the top of the mission file. Self-review: inspected the product and test diff since 4ec97f8 (FlightAim, FlightHandoff, FloorProbe, HeadroomSampling, RouteWindow, AimPlan, FlightDestinations, FlightPilot, FlightInput, TeleportAim, WingHits and their tests) and the new evidence page against the run records. Corrected: the teleport floor reading built a string on every aiming frame (now kept as parts and formatted when the lab reads it) and a misplaced doc summary (c078fb4, no behaviour change); on the page, a wrong scenario count, the formation range and the cost wording before commit. Limits: the native passes are on f5477ae (DLL ca720fb2); the candidate adds documents and the no-behaviour c078fb4, which no native run covers. The private handoff, practice sheet and night log are outside the repository by rule.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | 822 behaviour, 7 build-input and 111 runtime-lab self-tests on c078fb430c8aad717f45ef8d2985a3bf55ae3463. |
| Guarded native gate through the lab batch (scripts/runtime), three full passes, both stacks | no | fail | about 10 h 25 min (2026-12-25 15:22 to 2026-12-26 01:46 UTC) | On the frozen f5477ae (DLL ca720fb2...): 246 launched runs, 137 lab verdicts passed, 109 failed; per-item status and every run ID in docs/evidence/s17/FREEZE-2.md. The copy restored and the protected inventory unchanged after every run. No physical input. Not run on c078fb430c8aad717f45ef8d2985a3bf55ae3463 (documents and a no-behaviour diagnostic change since the freeze). |
| Test-NativePreflight.ps1 -WhatIf, both stacks, before the passes | no | pass | under 1 min | No-launch preflight on f5477ae; Flight alone and Call of the Wild 1.14.4c-2.1. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s17/FREEZE-2.md
- docs/evidence/s17/README.md
- docs/evidence/s17/DOCUMENT-MAP.md
- docs/VALIDATION.md

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
