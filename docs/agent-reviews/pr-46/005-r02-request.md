<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7 key=r02-request part=1/1 sha256=2610b7c4675fe15f41513f62c8e411f55feeeb1ca6f97ac24b1679b280e669b6 -->
### Claude — review request — round 2 — candidate `3aa7e1b92a`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s18-movement-20261227091630-43f7-r02-b797a2` |
| Checkpoint | `final` (final) |
| Candidate H | `3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42` |
| Target B (`main`) | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Merge base M | `33091eee5f2f5d319ae809083bd2c186b984163c` |
| Mission | `mission` sha256 `5cb9532556` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `b8ac68dd-5277-438f-89a9-bf3c1f2c3feb`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 2 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Sprint 18, round 2 on 3aa7e1b (draft PR #46 from main 33091ee). Frozen product candidate 9dd4f75 (DLL sha256 ad31f098dde298a6bea3525a1a3004a82801d681c903752e660d14eb6e8c8796, harness f9ad76f2925b...; product source identical to 09ccc4e); the commits after it are documents only. All fifteen round-1 findings are disposed of below. Frozen block s18-freeze1: 17 scenarios x FA/CotW, 34 runs, clean commit, one DLL and harness, owner digest unchanged and reservation released on every run. Pass on both: s09-pad-edges (moving landing, refused Land), s09-pad-supersede, s16-passage-turn on/off (low passage), s15-turn-wings-pilot, s15-turn-spell, s15-turn-spell-pilot, s16-realtime Wings/spell (real time), s17-disable. Fail on both, each with its disposition in docs/evidence/s18/README.md: s18-climb-checks (only the real-time aimed lock attempt, not shown on any run; every other A check passes including stale offer, failure delivered to the combat log, both lock directions, panel after lock); s18-formation (only the four original cells, stopped by the game's KressleDialogue cutscene lock, walker included; side, stop-one and replace-one pass); s15-pad (every harness check incl. reverse, column, stop, cancel; verifier FA: the column's 0.25 s observation landed at 0.748 s on a 0.75 s frame, not evaluable, while 180640Z on the same product passes every moving-stick clause; CotW: the paused paid trial, the game did not hold the requested pause in the acting turn, a setup failure after two attempts); s15-turn-wings-open (only the harness pending sample's precondition, shortOfOld 0.369 m; both records pass the whole movement verifier offline incl. in time, late, untaken, level reversal and Q4); s17-lifecycle and s16-orders-open (the Sprint 16-17 blocked cells, unchanged); s07-checks-open (identical on the base c2334b1, run 20261227T200141Z: a stale Sprint 7 harness, not a Sprint 18 change). Cold load (s18-freeze1-saves, same DLL): the Sprint 17 passage and real-time-fight save pairs, writer then a cold reader in a fresh process, pass on both stacks (FA 20261227T200909Z/201023Z and 201128Z/201254Z; CotW 201334Z/201512Z and 201621Z/201811Z), owner profile unchanged on all eight. Owner handoff: private ZIP reopened and verified (Info.json byte-identical to 9dd4f75, DLL equal to every frozen run's), private ten-minute practice sheet, carry-forward by name in the evidence page. Not in scope: controller teleport targeting, Mass Fly, falling, monster AI, 3D spell targeting.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| agent_review verify --gate test (scripts/Test.ps1) | yes | pass | about 5 min | Behaviour tests (884), build-input checks and runtime-lab self-tests (114) on 3aa7e1b92ad9c2d1e21f1bdf0cdf3b8d77d0ab42. |
| frozen native block s18-freeze1 via scripts/runtime/Invoke-NativeGate.ps1 after the gate and the no-launch preflight on both stacks | no | fail | about 2.5 h | 17 scenarios x FA/CotW on 9dd4f75 (product identical to 3aa7e1b). 10 pass on both; 7 fail on both with the dispositions in docs/evidence/s18/README.md (not shown, setup, game cutscene, stale or previously blocked harness cells). Owner profile restored on every run. |
| cold-load save pairs s17-save-passage and s17-save-fight (write, then read in a fresh process) on 9dd4f75, both stacks | no | pass | about 30 min | Cold load (s18-freeze1-saves, same DLL): the Sprint 17 passage and real-time-fight save pairs, writer then a cold reader in a fresh process, pass on both stacks (FA 20261227T200909Z/201023Z and 201128Z/201254Z; CotW 201334Z/201512Z and 201621Z/201811Z), owner profile unchanged on all eight. |

**Evidence references:**
- test#ee23aed1c6
- docs/evidence/s18/README.md
- docs/CONTROLS.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F11`, `R1-F12`, `R1-F13`, `R1-F14`, `R1-F15`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
