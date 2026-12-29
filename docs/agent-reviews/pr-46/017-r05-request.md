<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r05-request part=1/1 sha256=01c0b690ec2875b5b61b2c96b678b1848a33e865f57b3dd7f8f5443ca58d1b54 -->
### Claude — review request — round 5 — candidate `63df18de09`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r05-756a98` |
| Checkpoint | `final` (final) |
| Candidate H | `63df18de093a2557d6cacd7a31b7bd79bdc3b8d4` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 5 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 5 on 63df18d (draft PR #46 from main 33091ee). Round-4 candidate: product source 77b3fddc (lab readings only since round 4: the retired walk named with its stop outcome, the individual order clover, the panel's candidate), DLL sha256 09bf0971c773ac377126f66f29e96d6c150a17e0d010256c7a5373cdbb112f71 in all 12 round-4 runs (s18-r4a 8, s18-r4b 4), all restored with the owner profile unchanged. Climb (20261228T024303Z / 024529Z): every check passes on both stacks except the controller cell, which is not shown because the controller's input is not available in that cell (GamepadAvailable false, no panel candidate); each aimed click raised the refusal count by one, issued no game move and left the flyer still for 0.5 s; A's clear 6.016 / 6.027 s after its carried round began. Pad (s18-r4b 031840Z / 032216Z): every moving-stick clause passes on both incl. the consumed target equal to the displayed and flown one, exploration throughout, final position equal to the last traced movement tick; stops at the paused trial (setup); attempt 1 in s18-r4a recorded no ticks (harness filter, corrected bd93d809). Formation (s18-r4a 025559Z / 025940Z, s18-r4b 033017Z): every one-member control passes with per-member issuance, one move each to its slot, the affected member's issued move the one at the intervention, two group orders, one replacement move, clover gone; one CotW off-side miss in r4a (the Fly recipient's move ended Interrupt 0.93 m short, no recorded cause) did not repeat in r4b; the take's own verifier fails as on every retained take except once (r4a CotW passed). Turn-Wings (r4a 030745Z CotW, r4b 032613Z FA): the whole movement verifier passes with the outbound named at the baseline, the held ticks and the retirement (stopped=1). Evidence page: original verifier results apart from replays (r3a formation: the shared verifier's reader was out of scope at a9b82611), the retained pad rows consistent, the round-4 register and receipts.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-4 negatives) on 63df18de093a2557d6cacd7a31b7bd79bdc3b8d4. |
| targeted native blocks s18-r4a (aed07425) and s18-r4b (bd93d809) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 1 h | 12 runs on DLL 09bf0971: climb, pad x2, formation x2, turn-Wings x2. Recorded as fail because some checks are not shown or fail with the dispositions in docs/evidence/s18/README.md (controller cell not shown; paused pad trial setup; formation cutscene cells; FormationTake's own verifier; one off-side miss not repeated). Owner profile unchanged and restoration clean on every run. |

**Repair diagnosis for R1-F11**
- underlying blocker — The movement-continuity checks still trusted harness-side or text-only readings where the decisive fact is a specific product event bound to a specific identity.
- why repairs failed — Round 4 checked a retirement's existence but not its identity or outcome; a click's refusal by its persistent text; the consumed press but not its target; the formation command after travel but not at issue.
- required property — Every decisive fact is a product event or counter observed at the moment it happens and bound to the identity it concerns: the retired walk and its stop, the refusal count of the click itself, the target approved at the consuming poll, each member's issued move.
- changed approach — Rather than adding more harness sampling, the product now names what it acts on in its own records (retired walk with stop outcome; order clover; panel candidate), the formation probe records each issued move as it is run, and every verdict compares identities and counter deltas instead of text or later samples; each false positive the review constructed is a rejecting fixture.
- new evidence — Rejecting fixtures in tests/runtime/Test-RuntimeLab.ps1 for a changed outboundCommand, a retirement of another command, a retirement that did not stop, the reverse's target on the column and a missing tick trace (all rejected; positives pass), and the round-4 native records: climb refused +1 / no moves / still, pad consumed target = displayed = flown with tick-reconciled final position, formation one move per member to its slot, turn-Wings retirement cmd = outbound with stopped=1.

**Repair diagnosis for R1-F12**
- underlying blocker — The register's historical rows still described replay outcomes as original results.
- why repairs failed — Round 4 corrected the counts and the not-reached lists but kept a self-contradicting pad row and described the r3a formation take failures from the replay, not from the verifier that ran.
- required property — Each run row states the harness result, the verifier's original first failure at that commit (including verifier crashes), what that left unevaluated, and any later replay with its commit, separately.
- changed approach — Every row was rechecked against the run summaries' recorded verdict problems at their own commit (e.g. r3a formation: 'Formation take: The term Read-FlightNumber is not recognized') before writing the replay beside it.
- new evidence — docs/evidence/s18/README.md rows for the retained pad records and the r3a formation records at 63df18d, and the round-4 table separating attempt 1 and 2 of each clause.

**Evidence delta (new since the previous review):**
- `source` src/KingmakerFlight/Native/FlightDestinations.cs:520-528 (R1-F11) — The retirement event names the retired walk and its stop outcome, after the stop.
- `source` scripts/runtime/FlightLab.Common.ps1:4583-4587 (R1-F11) — Baseline, held ticks and retirement bound to the recorded outbound, with the stop.
- `source` tests/runtime/Test-RuntimeLab.ps1:3666-3668 (R1-F11) — Rejecting fixtures for the demonstrated outbound-identity false positive and its neighbours.
- `source` scripts/runtime/FlightLab.Common.ps1:4316-4328 (R1-F6) — Consumed target equals displayed and flown; exploration; final position reconciled with ticks.
- `source` tests/runtime/Test-RuntimeLab.ps1:3307-3308 (R1-F6) — The contradictory column fixture now rejected; further negatives.
- `source` tools/RuntimeHarness/FormationScenario.cs:412-440 (R1-F8) — Per-member issuance from the probe bound to slots and to the intervention.
- `source` docs/evidence/s18/README.md:146 (R1-F12) — The r3a formation row with the original verifier result apart from the replay.

**Evidence delta (cited before (not new)):**
- `source` tools/RuntimeHarness/ClimbChecksScenario.cs:705-722 (R1-F5) — The click's own aftermath watched frame by frame.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F11`, `R1-F12`, `R1-F5`, `R1-F6`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
