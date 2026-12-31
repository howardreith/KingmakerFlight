<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r02-request part=1/1 sha256=e1d948920cb6df19bcd94ce55a92499e7fdcef905daab749a65a0b6c37e78551 -->
### Claude — review request — round 2 — candidate `959b8d0fa9`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r02-0b366d` |
| Checkpoint | `final` (final) |
| Candidate H | `959b8d0fa9f43807d7ab2ee8c414df19085dbea7` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 2. Product: two corrections to S21's merged round-3 code. R1-F3 (94dda590): FlightPilot.ConfirmationWaiting counts a key climb offer still in its window, or the risk the panel shows, as Flight work, so the inactive brain's empty AI-only InterruptAll no longer bumps the epoch the offer is bound to (unit test AnOfferWaitsOnlyWithinItsWindowAndUntilItIsUsed). R1-F4 (58304fbc): CommandLockControls.OnRun only schedules the party's InterruptAll(c => !c.Cutscene) via Game.ScheduleAction; the predicated interruption is now genuine control loss while Game.CutsceneLock is held or within two frames of OnRun. New guarded cells final-confirm-open (key empty/Stop/lock, panel empty/Stop) and final-lock-open (empty, lock, release). Discrimination on both stacks: final-r1b (old product, corrected harness) fails key and panel empty and passes the controls; final-r1c (F3 only) passes but the lock's two scheduled interruptions were ignored as empty (emptyIgnored 2); final-r1d (F3+F4) passes with emptyIgnored 0; 3ed9ca9b then requires emptyIgnored == 0 in the key-lock cell. Round-2 product DLL 8adb27a0 on this host, identical in all 155 launched round-2 runs, each with its reservation released and the owner digest unchanged. Battery final-r2 (3ed9ca9b, 115 scheduled, 112 launched): every FINAL cell passes on both stacks; it added the R1-F6 journeys (s02 Grease hazard cells, s16-orders priced/rolled/logged sharp turn, s15-turn-wings-pilot, s16-passage-turn, s09 pad edges/supersede with moving and refused Land, r01-throne-crossing) and the R1-F7 continuity chains (save-motion refusals, walking save, s12 slots/absent/return/exit, s13 learn/air/air-absent-return, lifecycle, save-fight, mass-pair). It exposed harness faults, each corrected with the failed runs kept: the cost probe's flying window replaced every order before its route was answered (true of every flying window since S17: 18-20 orders, ~6.5 m) - now real flight (2 orders, ~22 m, 1 route per order); the practices landed during the takeoff's last leg (product refused 'wait for a safe height'); a fixed climb wait in the throne crossing; a product read added 21 Dec that threw in the absent trials; fixed landing waits in two cold readers; the walking save's companion outside the party (writer and reader). Follow-up blocks final-r2b..r2e (abe095b9, cde54100, a2b77088, d132b716; product unchanged): the cost probe, every save chain (Flight removed and returned, CotW removed and returned with Fly in the air, Fly in the air, exit hover, walking save writer->reader) and all four practices pass on both stacks. Retained/open: s19 obstructed target (no geometry), Fly-boundary margins, spent pair as per-stack setup margin (k2 FA walker 0.1078, CotW flyer 0.1039; r2 both pass), s22 formation with a deterministic reproduction (destinations on, the Wings outbound withheld by the passage planner's 'land ... no floor to land on'), Take intermittent on both stacks, S18 formation, s18-walk-owner placeholders (reversals credited to s20-passage within its scope), gather teardown, controller cells, indoor arch turn, brain-off cells, S20 arch turn loss (FA r2), s16-orders real-time lockout, lifecycle knock-out cells, and a new open cell: the throne-room chandelier refusal drew no preview within 0.9 s (nothing moved or charged; both attempts used). s02's movement-cost cells are stale (S2's synchronous charge). Documents: K1 withholds the qualified selection (draft graph with last reviewed heads and unreviewed commits, the integration account); the version conflict is an owner decision; saves and disabling narrowed to tested behavior; performance per window and per stack; the practice source d132b716 with identities matching the final-r2e rehearsal; RECEIPTS regenerated with the no-result launch, 14 pre-launch reader refusals and two operator-error stops; LEDGER of 296 attempts; 281 sanitized records. Self-review: diff 63d54615..959b8d0f read; product diff limited to ClimbConfirmations.Waiting, FlightPilot offer/panel tracking and FlightAim lock handling; every placeholder filled; run IDs checked against the batch summaries.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | 309 s | Offline gate on 959b8d0f: 961 / 7 / 123 (evidence test#ee23aed1c6). The same gate passed on each block's exact commit (961 / 7 / 123): 3ed9ca9b, abe095b9, cde54100, a2b77088, d132b716. |
| final-r1b/r1c/r1d discriminating blocks: final-confirm-open and final-lock-open, Flight alone and -WithMods CallOfTheWild | yes | pass | about 50 min | Old product fails key/panel empty (old result); F3 alone passes but ignores the lock's interrupts; F3+F4 passes with emptyIgnored 0. The lock is driven through the game's own CommandLockControls.Run on a constructed cutscene player, not a campaign cutscene. |
| battery final-r2 on 3ed9ca9b (115 scheduled runs, both stacks) through the guarded native gate | no | fail | about 5 h | 112 launched, 3 readers refused before launch (writers failed). Every FINAL cell passes; each other failure is retained with its history or was a harness fault corrected in a later block. Reservation released and owner digest unchanged on every launched run. |
| follow-up blocks final-r2b (abe095b9, 27), final-r2c (cde54100, 6), final-r2d (a2b77088, 8), final-r2e (d132b716, 4) | no | pass | about 2 h | Same product DLL. After each correction the corrected cell passes on both stacks; the failed attempts are kept in the ledger. r01-throne-crossing's chandelier refusal remains open (both attempts used). |

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/final/RECEIPTS.md
- docs/evidence/final/LEDGER.md
- docs/evidence/final/records
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F11`, `R1-F12`, `R1-F13`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
