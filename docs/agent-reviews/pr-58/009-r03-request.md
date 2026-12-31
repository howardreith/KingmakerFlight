<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r03-request part=1/1 sha256=99182c61f1f73d39f5910a36b82c76497d5a9fa1d33f7b7137dfd6477949ed75 -->
### Claude — review request — round 3 — candidate `7f4bd918d7`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r03-40044d` |
| Checkpoint | `final` (final) |
| Candidate H | `7f4bd918d7eade1d7f50d8b2cced4b2f9d2d2593` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 3. Product: R2-F3 (e1ee6e88) - FlightPanel.HoldsOrderPress counts a mouse press held on the panel's Land or Confirm (or ending this frame) as Flight work on the shown character's list, so an empty AI-only interruption leaves its order terms unchanged; a Stop, replacing command or control lock still changes them. Discriminating cells (67ed4c9b, in final-confirm-open): a real press through Unity pointer events on the panel's own button (down, the interruption 5 frames later, up and click in one frame), so ChangedSincePress runs, for Land and for Confirm of a planned step lower, each with an empty interruption and with the game's Stop. final-r3a (67ed4c9b, round-2 product 8adb27a0): both empty cells fail on both stacks with 'another order or combat mode began while the button was held; nothing was done' and emptyIgnored 0; both Stop cells pass. final-r3b (e1ee6e88, DLL f582c0f5): all ten confirm cells and final-lock-open pass on both stacks; held Lower descends to 0.5 m, held Land lands, emptyIgnored 1; Stop cells still refuse. Practice source moved to e1ee6e88: final-k3e rehearses world, combat and a new cold-restored Fly practice (s13-air-write -> s13-air-practice) on both stacks, 8/8 pass, harness 94f21d84; the printed recipe's no-launch part was run verbatim (clean before and after the gate, gate-e1ee6e8.txt outside the checkout, six preflights WhatIf PASS). Evidence recovered from existing runs: sharp turn shown 3.524 m (label 'move 6.6 ft + 90 deg sharp 5 ft = 11.6 ft, DC 15') vs charged 3.514/3.528 m (FA) and 3.487/3.540 m (CotW), forced dice 20/1, injected pointer resolved by the game's ground click; the failed turn clicked again refused without roll with its alternatives, then a straight order shown 2.000 m charged 1.975/2.023 m. Records re-exported with each save trial's transfer section (writer, transfer hash = reader input hash = writer archive hash, saved/loaded snapshots, loaded state, first actions) and the stage records the old export missed (s16-orders etc.). Documents: builds table distinguishes the earlier S28 prototype 94a37907 (final-1..3) from the merge parent 2c05d55b (product 85e27e43, only AerialShadow.cs differs, lab pilot only); tag v0.1.6 corrected in CONTROLS; save advice lists the guard's stationary refusal conditions and the grounded-walk qualification, stack-correct Fly labels, Flight removed with Call of the Wild retained; 0.1.6 fallback stated as disposable-profile; after-disable inventory separates the one timed call from untimed host work and installed observers (FallObserver 5 s window etc.); formation neighbours described with their different starts and routes (14.24 m/3 points vs 8.12 m/5 points) and a fixed-start next probe; checklist matches exploration (no price) and requires takeoff, distance check against the 10.1 m radius and move-action budget; Overland save/load and knock-out in air each with impediment, risk and smallest next probe. Ledger 314 attempts; receipts add k3d, r3a, r3b, k3e and the recipe dry run (and a second accidental dry run stopped in its gate, no preflight). Self-review: diff 959b8d0f..7f4bd918 read; product diff is FlightAim.FlightWorkOnList and FlightPanel.HoldsOrderPress only; every new number checked against its run record.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | 296 s | Offline gate on 7f4bd918: 961 / 7 / 123 (test#ee23aed1c6). The same gate passed on each block's exact commit (961 / 7 / 123): 67ed4c9b, e1ee6e88, and in the recipe dry run at e1ee6e88. |
| final-r3a (67ed4c9b) and final-r3b (e1ee6e88): final-confirm-open with the held-press cells, final-lock-open; Flight alone and -WithMods CallOfTheWild | yes | pass | about 25 min | r3a is the old-result block and fails as predicted (held empty cells); r3b passes every cell on both stacks. The press is in-process Unity pointer events, not hardware mouse input. |
| final-k3d (959b8d0f) and final-k3e (e1ee6e88): practice rehearsals including the cold-restored Fly practice, both stacks | no | pass | about 1 h 20 min | Certifies setup, timers, restored state and a calm end; no hands on the controls. |

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/final/RECEIPTS.md
- docs/evidence/final/LEDGER.md
- docs/evidence/final/records
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F12`, `R1-F13`, `R1-F3`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
