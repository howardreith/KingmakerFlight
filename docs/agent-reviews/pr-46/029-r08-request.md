<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r08-request part=1/1 sha256=24b8d67f14bee9da4fc58a95a7d895077959ac8298949fbe55d9d90617becd58 -->
### Claude — review request — round 8 — candidate `6681d9fb1c`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r08-48dc2f` |
| Checkpoint | `final` (final) |
| Candidate H | `6681d9fb1c1163ae67252d61bc73c4e3c04cd11b` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 8 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 8 on 6681d9f (draft PR #46 from main 33091ee). Product unchanged since round 5: source 77b3fddc, DLL 09bf0971 (the round-4 candidate; its private ZIP stands). Harness, verifier, fixtures and the evidence page only (01bc63b3, 0b38cb66, 03fe488a, 6681d9f). Three runs (s18-r7a 2, s18-r7b 1), each recording the Flight lab lock and the neutral reservation released after a clean restoration. Pad: every trial and the cancel measured for the movement actually debited, Flight's own total and the game's move-action increases, on every frame from before the old order's launch (71-132 frames each): zero of both on both stacks, no failed read, no combat, no turn, no settlement (20261228T054837Z FA, 060230Z CotW attempt 2); both stop at their first failing predicate 'bad combat pad pending' (the paused trial, setup). CotW attempt 1 (055217Z) took the stop trial's timing observation at 0.221 s, 0.42 m along; the observation is now the latest frame end inside the unchanged 0.20-0.30 s window (0.260-0.275 s in attempt 2). Every paused-trial row now names that predicate and the checks it left unevaluated; every native run since round 2 records the lock and reservation released.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-7 debit negatives) on 6681d9fb1c1163ae67252d61bc73c4e3c04cd11b. |
| targeted native blocks s18-r7a (0b38cb66) and s18-r7b (03fe488a) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 15 min | 3 runs on DLL 09bf0971: pad FA, CotW x2. Recorded as fail because every record stops at the paused trial (setup) and CotW attempt 1's timing observation came 0.42 m along (docs/evidence/s18/README.md). Lock and reservation released and restoration clean on every run. |

**Repair diagnosis for R1-F6**
- underlying blocker — The spend check observed the conditions under which movement can be charged rather than the amount charged.
- why repairs failed — Rounds 5 and 6 required a zero consumed quote, clean tick rows, no combat or turn frames and no settlement, all of which a positive debit could coexist with; failed reads also counted as clean frames.
- required property — The amount actually debited, by Flight and by the game, is measured over the whole trial and must be zero, with every frame's reading accounted for.
- changed approach — The sampler reads the two debit sources themselves (Flight's own debit total; the flyer's move-action cooldown increases, the game's own movement charge) on every frame from before the launch, and counts a frame only when all readings succeed.
- new evidence — Test-RuntimeLab rejects a 0.5 s Flight debit and a 0.3 s game debit with a zero quote and clean turns, a failed read and the cancel's debits; s18-r7a / r7b records show zero of both on every trial and the cancel.

**Repair diagnosis for R1-F12**
- underlying blocker — Repeated stops at a known setup failure were written as a label rather than as a verifier result.
- why repairs failed — Rows said 'stops at the paused trial (setup)' without the predicate that stopped them or what that left unevaluated.
- required property — Every stopped record names the exact predicate and lists the checks after it, here or by an unambiguous shared definition.
- changed approach — The phrase was replaced on every row by the predicate ('bad combat pad pending', controller turn 2's pending flag) and the checks after it in the paid-controller verifier (pause readings, edit origin and price, paid landing).
- new evidence — docs/evidence/s18/README.md at 6681d9f: every paused-trial row in rounds 4-7.

**Evidence delta (new since the previous review):**
- `source` tools/RuntimeHarness/ChargeSampler.cs:1-73 (R1-F6) — Flight's and the game's actual debit measured on every frame, failed reads apart.
- `source` scripts/runtime/FlightLab.Common.ps1:4349-4353 (R1-F6) — Zero actual debit of both kinds required per trial.
- `source` scripts/runtime/FlightLab.Common.ps1:4395-4399 (R1-F6) — The same for the required cancel.
- `source` tests/runtime/Test-RuntimeLab.ps1:3318-3319 (R1-F6) — A positive debit rejected with a zero quote and clean turn samples.
- `source` docs/evidence/s18/README.md:75-100 (R1-F12) — The round-7 register with the paused-trial predicate and skipped checks.
- `source` docs/evidence/s18/README.md:120-122 (R7-F1) — The lab lock and reservation release for every run since round 2.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F12`, `R1-F6`, `R7-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
