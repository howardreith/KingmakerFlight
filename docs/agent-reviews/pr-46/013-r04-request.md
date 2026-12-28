<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r04-request part=1/1 sha256=90acff32cc57cd7be81b1179587467b3f0e0b4c16bf02f2c4c31e15746da1b96 -->
### Claude — review request — round 4 — candidate `e075b8f6db`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r04-2920a9` |
| Checkpoint | `final` (final) |
| Candidate H | `e075b8f6db4026b4fcc45245c6f771fda69ceaa2` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 4 on e075b8f (draft PR #46 from main 33091ee). Round-3 candidate: product source e0325ac2 (lab readings only since round 3: a flyer's real-time round and lockout, each clear's game time, the Confirm Flight's pad poll consumed), DLL sha256 08c7f041adf9c4d8e9f885b16c3619d0dd90259be98ab7f5ac83473f16e86ab1 in every round-3 run; e075b8f adds the evidence page over 576de1cf. Ten runs (s18-r3a 8, s18-r3b 2), all restored with the owner profile unchanged. Climb (s18-r3b 20261228T020422Z FA, 020656Z CotW): every check passes on both stacks, including the real-time aimed climb under the lock, now shown for the first time (A alone selected: the Ctrl aim became active; label names the round; the click refused 'cannot fly there: a failed steep climb ... until this flyer completes a round of combat time'; no move, no height change, nothing committed) and lock to real time with the failure's zero balance and height change, A alone at the key, a genuine pause (16/16 samples paused, A's round unchanged), A locked when B confirms, and A's clear 6.038 / 6.021 s after the start of the round A carried. Attempt 1 (s18-r3a) failed on the harness (B still selected; the clock read after A's round rolled over). The controller cell remains not shown (blocked). Pad (s18-r3a 012649Z / 013032Z): every moving-stick clause passes on both incl. the Confirm as Flight consumed it, the decided hold and the delayed Stop's reconciliation; stops at the paused trial (setup). Formation (013443Z / 013845Z): stop one and replace one with destination controls off and on pass on both, bound to the group's command, party sources and heights kept, no marker or clover; FormationTake's own verifier, now applied here, fails as it does on every retained take back to 2026-12-25 (never met on this game and harness; bounds unchanged; carried forward). Turn-Wings (014301Z / 014714Z) passes the round-3 hold rules on both; the ten round-2 turn records replay clean under them. Evidence page: complete first-failure and not-reached accounting, register of 24 round-2 and 10 round-3 runs, new receipts.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 10 min | Behaviour tests (885), build-input checks and runtime-lab self-tests (114, incl. the round-3 negatives) on e075b8f6db4026b4fcc45245c6f771fda69ceaa2. |
| targeted native blocks s18-r3a (a9b82611) and s18-r3b (576de1cf) via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 50 min | 10 runs on DLL 08c7f041: climb x2 blocks, pad, formation, turn-Wings on FA and CotW. Recorded as fail because some checks are not shown or fail with the dispositions in docs/evidence/s18/README.md (controller cell not shown; paused pad trial setup; formation cutscene cells; FormationTake's own verifier). Owner profile unchanged and restoration clean on every run. |

**Repair diagnosis for R1-F11**
- underlying blocker — One obligation (the lab observations that qualify movement continuity) whose checks credited readings taken at the wrong moment or from the wrong source. R1-F11: The hold's baseline was its own first held reading, so a change at the review's entry was invisible, and expiry, cancellation and retirement were not told apart. R1-F5: The climb cell's switch verdicts credited readings taken at the wrong moment and for the wrong selection. R1-F6: The pad press was observed by the harness's first injected read, not where Flight consumed it. R1-F8: The one-member controls did not bind the intervention to the command the group's order issued.
- why repairs failed — R1-F11: Round 2's start moved to the review but still compared the hold to its first held event; any 'cancelled' passed as expiry; the in-time commit was accepted without the old command's retirement. R1-F5: Earlier repairs checked refusals and counts but read the clock after B's climb (after A's round could roll over) and never pinned the selection, the pause or A's lock state at B's confirmation; the real-time aim was attempted with both flyers selected, so it never started. R1-F6: OnFirstRead fires on any patched Rewired read, so a different consumer could satisfy it; the decided hold was recorded but not judged; the delayed Stop was accepted on order count and a miss from the new point, which an old order finishing at its own point also satisfies. R1-F8: UntilTravelling sampled before the selection change and never rechecked the command at Stop or replacement; party sources and heights were not checked in these cells; the take verifier ran only for s15-formation-open.
- required property — R1-F11: From the last outbound tick to the decision nothing moves or is charged; an expiry is the product's expiry; an in-time click retires the outbound before committing; the first moving tick after it runs the right command. R1-F5: For each direction: the failing input moves and charges nothing; the same flyer alone gets the refusal; a genuine pause stops its clock; the other flyer acts while it is still locked; the lock clears at that flyer's own round boundary; the first retry rolls once. R1-F6: The press Flight acts on is the one it consumed, for the selected flyer and the running order's leg; the hold lasts until decided; after a delayed Stop the flyer stays where the Stop found it, short of the old point. R1-F8: At the intervention the affected member still runs the group's own command to its own slot, untouched since; the party's sources and heights hold and the walker stays grounded; no marker or clover remains; the take is judged by its own verifier.
- changed approach — Each check now reads the product's own record at the moment that decides it (the last outbound tick and the expiry or retirement event; the Confirm Flight consumed; the command at the intervention after the selection change; the flyer's own round and lock), instead of the harness's nearest sample. R1-F11: Get-FlightHandoffHold's baseline is the last tick-end before the first held tick (position, movement, balance); the decision patterns are '^expired$' and '^commit '; the in-time verdict requires a 'retire native=1' event inside the hold. R1-F5: The product now exposes the flyer's own round (start, elapsed, lockout) and each clear's game time; the harness re-selects A until it holds, samples the pause, reads A's lock at B's confirm and judges the clear against the start of the round A carried (its last locked reading). R1-F6: Flight's own pad poll records the Confirm it consumes with the flyer, selection, command, owner, leg state, aim and approval; the verifier binds that record to the read frame and to first green's command and owner, requires decidedHeld, and reconciles the Stop's rest position and the old endpoint. R1-F8: AtIntervention reads the command identity after the selection change against the one recorded at the issue (and its target against the member's slot) and counts interruptions from the probe; PartyState compares sources and heights before and after; Assert-FormationTake is shared with s18-formation-open.
- new evidence — R1-F11: Test-RuntimeLab negatives for entry motion, entry debit, a cancellation as expiry and a missing retirement are rejected while the positives pass; the s18-r3a turn-wings records and ten round-2 turn records pass under it. R1-F5: s18-r3b climb runs 20261228T020422Z and 020656Z: lock to real time and the real-time aimed attempt pass on both stacks with clockQualifies, pauseGenuine, lockedAtBConfirm and selectedAtKey = A; s18-r3a 012103Z / 012346Z, under the same product, failed on exactly the two discriminating readings (both selected; clock read after the rollover). R1-F6: Test-RuntimeLab negatives (a foreign command, another owner, a stopped leg, a second flyer selected, an early frame, an unapproved press, no record, two consumptions, an undecided hold, a Stop that moved on or reached the old point) all rejected; s15-pad-open s18-r3a 012649Z / 013032Z pass every moving-stick clause. R1-F8: s18-r3a 013443Z / 013845Z: sameCommandAtIntervention true, interruptsBeforeIntervention 0, affectedTargetMiss < 0.5 m and PartyKept in all four one-member cells on both stacks; Assert-FormationTake on the same records and on every retained take back to 2026-12-25 rejects ('stationary member'), which is reported, not loosened.

**Repair diagnosis for R1-F12**
- underlying blocker — The register mixed partial records with absent ones and its counts did not match the runs.
- why repairs failed — Earlier corrections fixed the verifier order and the pending sample but described the retained pad records as holding no trials, listed no downstream checks for the failing turn records and miscounted the round-2 runs.
- required property — Each record names its original first failing predicate, the inputs it holds, the independent checks not reached in the verifier's order, and any later replay separately; every run ID in a table is counted.
- changed approach — The verifier's turn order was read from the source and applied to every failing turn record; the retained pad records were reopened and their single reverse row described; the register counted against the batch files.
- new evidence — docs/evidence/s18/README.md lines for the retained pad rows, the climbing-return and expired-hold rows and the round-2 register header (24 runs) at e075b8f.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/FlightLab.Common.ps1:4040-4084 (R1-F11) — The hold's baseline is the last tick-end before the review; Still and Retired are judged from it.
- `source` scripts/runtime/FlightLab.Common.ps1:4556-4562 (R1-F11) — Expiry only from the product's expiry event; an in-time click must retire the outbound before its commit.
- `source` tests/runtime/Test-RuntimeLab.ps1:3655-3665 (R1-F11) — Rejecting fixtures for entry motion, entry debit, cancellation as expiry and a missing retirement.
- `source` scripts/runtime/FlightLab.Common.ps1:4296-4306 (R1-F6) — The press bound to the Confirm Flight's own pad poll consumed.
- `source` tests/runtime/Test-RuntimeLab.ps1:3303-3309 (R1-F6) — Rejecting fixtures for each false positive of the press, the hold and the delayed Stop.
- `source` tools/RuntimeHarness/ClimbChecksScenario.cs:546-575 (R1-F5) — The per-flyer round boundary, genuine pause, B while A locked and A alone at the key in the lock-to-real-time verdict.
- `source` tools/RuntimeHarness/FormationScenario.cs:395-430 (R1-F8) — The intervention bound to the group's issued command and slot, and the party's sources and heights.
- `source` scripts/runtime/FlightLab.Common.ps1:7661-7664 (R1-F8) — FormationTake's own verifier applied to s18-formation-open.
- `source` docs/evidence/s18/README.md:162 (R1-F12) — The round-2 register counted against its blocks: 24 runs.

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F11`, `R1-F12`, `R1-F5`, `R1-F6`, `R1-F8`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
