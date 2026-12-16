<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-s08-aim-20261213113138-813c key=r04-request part=1/1 sha256=92de9a399cf229129be00c5e00f10b98311d26f895fab79b8a9076408118de58 -->
### Claude — review request — round 4 — candidate `b2dfc42d86`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-s08-aim-20261213113138-813c-r04-000253` |
| Checkpoint | `final` (final) |
| Candidate H | `b2dfc42d8684ee0848eb055ceabcbb0e11ca2332` |
| Target B (`main`) | `c04dd782e285042ac3dd9301c13be888fdcd220b` |
| Merge base M | `c04dd782e285042ac3dd9301c13be888fdcd220b` |
| Mission | `s08-desktop-pr23` sha256 `f49384297a` |
| Workflow | `993362ad20` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `1974c36a-e40c-4f32-b19d-36cee6faeb2c`: models ['claude-fable-5-2', 'claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.2-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction of round 3 on PR #23. Three commits since the reviewed 9be48ae: 907e51c (harness and its offline tests), 18c20e8 (documents only: earlier pointer measurements stated at their recorded precision, the vertical axis only, in DESKTOP.md; the PR description was corrected the same way) and b2dfc42 (documents only: DESKTOP.md gains this round's runs, the comparison, and the launch failures). The product is unchanged (DESKTOP DLL bb7035ec... on every head of #23 since a250b77). What changed: (1) R3-F1: VerticalHolds takes the vertical sweep's undrawn frames and fails above two (the press's first frames; observed: 1), and keeps the earlier more-than-30 allowed frames in all beside the ten on each side and the placement checks. (2) R3-F2: ProductAccess.AimPreviewRing reads the preview marker's endpoint ring LineRenderer through reflection (present, enabled and active in the hierarchy, point count, painted startColor; the product paints the ring through LineRenderer.startColor/endColor in DestinationMarker.Paint). AimSteadyRules.RingState classifies it against the product's three colours (tolerance 0.06 per channel); each sweep records ringAllowedFrames and the ring's colour states; Recovery ends on the first frame at or after the sweep's own answer whose ring renderer read allowed. The product's reported state and its 'drawn allowed' line stay as diagnostics. (3) R2-F3: each frame compares both of Unity's pointer coordinates with the posted point (x = AimPointerX, y = the step's height, or the step before's), records gamePointerRangeX beside gamePointerRangeY, and PointerExercised reports both axes' travel and the frames at the posted point; it credits the game's own pointer only for 100 px of vertical travel with nine frames in ten at the posted point. Historical measurements are described as vertical-only where that was all that was recorded (DESKTOP.md and the PR description). Self-review: I read the full diff 9be48ae..b2dfc42, ran the offline gate on the working tree before committing (471/7/85), and checked the reflection path on both products (the shipped 0.1.3 comparison has the same previewMarker/ring fields: its run read the ring red on 29 vertical frames). Found during this cycle and recorded: two runs on 18c20e8 (and one earlier on #25) ended at start-up with no result because Unity could not load the copy's steam_api64.dll ('module could not be found'; the file present and unchanged, sha256 2197363b...); each restored cleanly, was kept in the record as a launch failure and repeated; the cause is not established. Limits: native results are on DESKTOP-built binaries; input is injected and the game's own pointer is not exercised (0 px on either axis).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <id> --gate test (scripts/Test.ps1), on the committed head before its push | yes | pass | about 2 minutes | Controller receipts before each push: 18c20e8 (23:31:33Z, pushed 23:31:37Z; 907e51c is its parent and was not pushed alone) and b2dfc42 (23:49:27Z, pushed 23:49:30Z). Unit 471 (AimSteadyRulesTests 14), build-input 7, runtime self-tests 85. |
| python agent_review.py verify --enrollment <id> --gate native -- -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks (with and without -WithMods CallOfTheWild) | no | pass | about 3 minutes each | On 18c20e8 (harness 598333d9...): 20261213T233202Z with Call of the Wild 11/11; Flight alone 20261213T233143Z and 20261213T234034Z ended at start-up (steam_api64.dll load failure, no result, lab restored), retry 20261213T234154Z 11/11. Vertical: 134 allowed above, 76 below, 0 misplaced, 29 neutral at the flyer's own altitude and height, 0 refused, 1 undrawn; ring renderer 210 green, 29 pale, 1 none. Recovery: answer 4234, ring painted green 4235 (product line 4235); recovery sweep ring 87 green, 2 pale, 1 none. Pointer: 0 px on either axis, at the posted point on 0 of 300 frames. On b2dfc42 (documents only): 20261213T234936Z alone and 20261213T235237Z with Call of the Wild, 11/11 each. Every run: clean restoration, lock and reservation released. |
| scripts/runtime/Invoke-NativeScenario.ps1 -Scenario s08-aim-steady-open -Fixture FLIGHT_FIXTURE_NO_MODS_FASTSTART_DESKTOP.master.zks on claude/flight-s08-before-clip at 3443629 (the shipped 0.1.3 product with 907e51c's harness; tools/ identical to this candidate's) | no | fail | about 3 minutes | The comparison, recorded as it came: run 20261213T233713Z, 7/11; the four aim checks fail as expected (vertical 29 frames with the ring's own renderer red, 0 neutral); film and sampling pass. Product df72b8ad..., harness 598333d9..., the same bytes as this candidate's. Gated 449/7/79 before filming; pushed 23:40:12Z. Outside the feature stack. |

**Evidence references:**
- Gate receipts for 18c20e8 and b2dfc42 in this enrollment (test before each push; native alone and with Call of the Wild, including the two start-up failures).
- tools/RuntimeHarness/AimSteadyRules.cs, AimSteadyScenario.cs, ProductAccess.cs and tests/KingmakerFlight.Tests/AimSteadyRulesTests.cs at 907e51c.
- docs/evidence/s08/DESKTOP.md sections 2 and 3 at b2dfc42 (ledger rows, runs, round 3, launch failures).
- PR #23 description (pointer ranges stated as vertical-only for the earlier runs).
- git log 9be48ae..b2dfc42 (three commits).

**Prior findings to assess:** `R2-F3`, `R3-F1`, `R3-F2`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
