<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s08-aim-20261213113138-813c key=r03-request part=1/1 sha256=576b14d2740159c599b5fb1c7e9ec4846df965bf86eb96665a92173c1db45783 -->
### Claude — review request — round 3 — candidate `9be48aef0a`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s08-aim-20261213113138-813c-r03-63b79b` |
| Checkpoint | `final` (final) |
| Candidate H | `9be48aef0adad0bffc18fe2799e5a2d79b1bdaa9` |
| Target B (`main`) | `c04dd782e285042ac3dd9301c13be888fdcd220b` |
| Merge base M | `c04dd782e285042ac3dd9301c13be888fdcd220b` |
| Mission | `s08-desktop-pr23` sha256 `f49384297a` |
| Workflow | `993362ad20` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1974c36a-e40c-4f32-b19d-36cee6faeb2c`: models ['claude-fable-5-2', 'claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 3 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction of round 2 on PR #23. Two commits since the reviewed b626201: f3aad14 (harness and its offline tests) and 9be48ae (documents only: DESKTOP.md gains this round's runs and ledger rows). The product is unchanged (DESKTOP DLL bb7035ec... on every head of #23 since a250b77). Between rounds the owner installed and activated a new agent-review package (e84cb6bc...); its only change concerns the controller's own CI scheduling. What changed: (1) R2-F1: AimSteadyRules.NeutralKind takes the sampled aimed height and the flyer's mechanical altitude as well as the ring and flyer heights; the current-height cue counts only when the aim is the flyer's own altitude and the ring is at its height. A new AllowedSide places each allowed frame above or below the flyer only when the aimed height and the ring are both on that side; VerticalHolds now needs at least ten allowed frames above and ten below, no misplaced allowed frame, and every neutral frame the current-height cue. (2) R2-F2: Recovery takes the recovery sweep's own route answer and ends on the first frame on which the harness observed the live ring drawn allowed (each sweep records observedAllowedFrames from its per-frame live reading); the product's 'drawn allowed' line is kept as a diagnostic (ProductDrawnAllowed). (3) R2-F3: PointerExercised names 0 px, a travel under the 100 px threshold with its measure, or a movement that was not on the posted path (each frame compares Unity's pointer with the posted height of that step or the one before, in the same Unity coordinates the posted moves use), and credits the game's own pointer only for 100 px or more with nine frames in ten on the path; the check's name no longer says the moves 'did not move' the pointer. Self-review: I read the full diff of f3aad14 and 9be48ae, ran the offline gate on the working tree before committing (467/7/85), and checked that the scenario reads the same live ring as before for the neutral and allowed placement. Found and handled during this cycle: the comparison branch has no rule tests (they use names the shipped 0.1.3 product does not have), so the cherry-pick there conflicted on that file; it was resolved by leaving the test file out, and the comparison branch's tools/ stays identical to this candidate's (same harness hash 7fca4ea0... in both runs). Limits that remain: native results are on DESKTOP-built binaries; input is injected and the game's own pointer is not exercised (0 px).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <id> --gate test (scripts/Test.ps1), on the committed head before its push | yes | pass | about 2 minutes | Controller receipts before each push: f3aad14 (22:45:32Z, pushed 22:45:36Z) and this candidate. Unit 467 (3 more AimSteadyRulesTests than round 2, 11 in all), build-input 7, runtime self-tests 85. This candidate: receipt 23:00:31Z, pushed 23:00:35Z. |
| python agent_review.py verify --enrollment <id> --gate native -- -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks (with and without -WithMods CallOfTheWild) | no | pass | about 3 minutes each | On f3aad14: runs 20261213T224542Z (Flight alone) and 20261213T224843Z (with Call of the Wild, observed loaded and active with the staged assembly), 11/11 each, harness 7fca4ea0.... Vertical: 240 frames, 134 allowed above, 76 below, 0 misplaced, 29 neutral all at the flyer's own altitude and height, 0 refused. Recovery: answer frame 4229, ring seen allowed 4230 (alone); 4240 and 4241 (with the mod). Pointer: 'not exercised: 300 mouse moves were posted to the game window and Unity's pointer did not move (0 px)', 0 of 300 frames on the posted path. On this documents-only candidate: runs 20261213T230040Z (alone) and 20261213T230341Z (with Call of the Wild), 11/11 each. |
| scripts/runtime/Invoke-NativeScenario.ps1 -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks on claude/flight-s08-before-clip at fb3661c (the shipped 0.1.3 product with f3aad14's harness change; tools/ identical to this candidate's) | no | fail | about 3 minutes | The comparison, recorded as it came: run 20261213T225426Z, 7/11. The four aim checks fail as expected (vertical 29 refused frames and 7 colour changes; the competing search drawn refused on 239 frames); film and sampling pass. Product df72b8ad... (DESKTOP build of the 0.1.3 source), harness 7fca4ea0..., the same bytes as this candidate's harness. Gated 449/7/79 (22:54:26Z) before filming; clean restoration and release; pushed 22:57:23Z. Outside the feature stack. |

**Evidence references:**
- Gate receipts for f3aad14 and for this candidate in this enrollment: test (before each push), native s08-aim-steady-open alone and with Call of the Wild.
- tools/RuntimeHarness/AimSteadyRules.cs and tests/KingmakerFlight.Tests/AimSteadyRulesTests.cs (11 tests) at f3aad14.
- docs/evidence/s08/DESKTOP.md section 2 (ledger rows for b626201, f3aad14, before-clip fb3661c) and section 3 (the runs and what round 2 changed), commit 9be48ae.
- git log b626201..9be48ae (two commits).

**Prior findings to assess:** `R2-F1`, `R2-F2`, `R2-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
