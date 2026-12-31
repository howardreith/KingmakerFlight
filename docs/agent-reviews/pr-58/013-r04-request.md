<!-- agent-review:v1 enrollment=kingmaker-flight-claude-flight-final-20261230212033-4e06 key=r04-request part=1/1 sha256=10ef990ab8263e08a1af997d439157968d5b42f3a56c15c3d185b1cee19d51a4 -->
### Claude — review request — round 4 — candidate `230b6630fd`

| Field | Value |
|---|---|
| Request ID | `kingmaker-flight-claude-flight-final-20261230212033-4e06-r04-eb1cfb` |
| Checkpoint | `final` (final) |
| Candidate H | `230b6630fdd60fc0c92e19d7a5b53bc7c35cd4f6` |
| Target B (`claude/flight-s28-pilots`) | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Merge base M | `2c05d55b5d9bba6a8232ac409c463a4407280bcf` |
| Mission | `final-qualification` sha256 `785c8d68f8` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `bd177f44-f6e4-4f55-9932-7aae77a80e92`: models ['claude-opus-5-5'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | 4 of 15 |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

FINAL round 4. Product unchanged since e1ee6e88 (the frozen DLL f582c0f5 on this host). R3-F1: the journeys now run on the frozen product: battery final-r4 (2436054c, 93 guarded runs, both stacks, every save chain writer -> reader) and block final-r4b (16 runs: the eight remaining table journeys), with final-r3b (confirm, lock) and final-k3e (practices) from round 3 on the same DLL. PLAYTEST's coverage table is rebuilt from those runs alone; the round-2 table is kept below it as history. Every failure repeats a retained failure; none is new; s16-indoor's arch turn passed once on Call of the Wild (an intermittent, kept open). R1-F6: the bend price check (debit within 0.35 m of the quote, the quote at least moved + 5 ft - 0.35 m) with both balances recorded, passing on both stacks; the rules moved to PriceRules with offline negative controls (missing fee, wrong debit, missing reading) and rerun at 25db0712 (final-r4c). R1-F7: records re-exported with the whole trial; the knock-out account rewritten from the records, repeated on the frozen product, with an in-combat next probe. R1-F9: AreaWatcher and FlyDescent in the disabled-work inventory. R1-F13: grounded Page Up, a reachable climb sequence, Fly's recipient. Performance now from the frozen product.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python agent_review.py verify --enrollment <final> --gate test (scripts/Test.ps1) | yes | pass | about 300 s | Offline gate on the candidate: 965 / 7 / 123 (the four PriceRulesTests included). The same gate passed on each block's exact commit: 961 / 7 / 123 at 2436054c (final-r4, final-r4b) and 965 / 7 / 123 at 25db0712 (final-r4c). |
| final-r4 (2436054c): 93 guarded runs, Flight alone and -WithMods CallOfTheWild; final-r4b (2436054c): 16 runs | no | fail | about 4 h 50 min | Every run on DLL f582c0f5, reservation released, no leak (109/109). 80 pass; each failing cell repeats a retained failure named in PLAYTEST (obstructed geometry, the real-time lockout, controller input, formation cells, brain-off interruptions, the arch setup, stale Sprint 2 cost cells, the gather teardown observation, the chandelier preview, Fly-boundary margins, the reversal samples, the S18 formation, the controller passage, the lifecycle knock-out prerequisites). Marked not required because retained failures remain by design. |
| final-r4c (25db0712): s16-orders-open, Flight alone and -WithMods CallOfTheWild | no | fail | about 15 min | Both runs on DLL f582c0f5 (harness 3a137c50), reservation released, no leak. 'orders bend price' passes on both stacks: 192824Z 13.295 -> 9.753 m (3.542 m charged), next turn 3.539 m; 193043Z 13.294 -> 9.718 m (3.576 m), next turn 3.537 m; shown 3.524 m. Each verdict fails only on the retained real-time lockout cell; marked not required for that reason. |

**Repair diagnosis for R1-F1**
- underlying blocker — K2 asks for qualification evidence bound to the one frozen product, with each claimed behavior gated by a check that can fail. The earlier rounds corrected wording, exports and single checks around a battery that ran on an earlier DLL, and round 3's product repair (R2-F3) moved the selected identity away from that battery.
- why repairs failed — Round 2 bound the table to 8adb27a0, then round 3 changed FlightPanel/FlightAim (f582c0f5) without rerunning the journeys, so the coverage stayed on the old DLL (R3-F1). The price check compared the debit with nothing and had no negative control (R1-F6). The record exporter kept a fixed subset of trial fields, dropping the follow-up actions (R1-F7). The disabled-work inventory was written from the timed systems, not from the subscriptions Main.cs installs (R1-F9).
- required property — Every K2 row in the handoff cites guarded runs on DLL f582c0f5 on both stacks; each claimed price is gated by rules that reject a missing fee or a wrong debit; each record carries the scenario's whole measured trial; the inventory lists every persistent subscription with its lifetime and guard.
- changed approach — Product frozen at e1ee6e88 (no product change since), then the journey battery rerun on it at 2436054c (final-r4, 93 runs; final-r4b, 16) and the price scenario at 25db0712 (final-r4c); the coverage table generated mechanically from those runs' results alone, the old table kept as history; the price rules extracted into PriceRules with offline counterexamples; the exporter emitting the whole sanitized trial; the inventory reconciled against Main.cs's subscriptions.
- new evidence — PriceRulesTests (four tests in the 965-test gate): the measured frozen-product turns pass, a missing fee in quote or debit, a debit 0.36 m off and missing readings fail; final-r4c 192824Z and 193043Z pass 'orders bend price' through PriceRules; the frozen-product coverage table at docs/PLAYTEST-CANDIDATE.md 190-254 from final-r4/r4b/r4c with final-r3b and final-k3e.

**Evidence delta (new since the previous review):**
- `source` tools/RuntimeHarness/PriceRules.cs:1-27 (R1-F6) — The bend price rules: debit within 0.35 m of the quote, the quote at least moved + 1.524 m - 0.35 m; used by s16-orders-open's 'orders bend price' check.
- `source` tests/KingmakerFlight.Tests/PriceRulesTests.cs:1-46 (R1-F6) — Negative controls: a missing fee (quote or debit), a debit 0.36 m off, twice the fee and missing readings fail; the four measured frozen-product turns pass.
- `source` docs/PLAYTEST-CANDIDATE.md:190-254 (R3-F1) — The coverage map bound to DLL f582c0f5: every journey row cites final-r4, final-r4b, final-r3b or final-k3e runs on both stacks.

**Evidence references:**
- docs/PLAYTEST-CANDIDATE.md
- docs/evidence/final/README.md
- docs/evidence/final/RECEIPTS.md
- docs/evidence/final/LEDGER.md
- docs/evidence/final/records
- tools/RuntimeHarness/PriceRules.cs
- tests/KingmakerFlight.Tests/PriceRulesTests.cs

**Prior findings to assess:** `R1-F13`, `R1-F6`, `R1-F7`, `R1-F9`, `R3-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
